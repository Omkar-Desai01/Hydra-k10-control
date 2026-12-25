// The on-screen Hydra 10.
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace Hydra
{
    // On-screen keyboard: shows the light effect, or key presses on the tester page.
    public class KeyboardView : Control
    {
        const float Cols = 16, Rows = 5;
        class Cap { public int Vk, FnVk; public string Text, FnText; public float X, Y, W; }
        readonly List<Cap> caps = new List<Cap>();
        readonly HashSet<int> down = new HashSet<int>(), seen = new HashSet<int>();
        public Func<double, double, Color> Light;

        public KeyboardView()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer, true);
            // The Hydra 10's own 68 keys. After the width: what the key gives together with Fn.
            Row(0, "Esc:1B:1:` ~:C0 1:31:1:F1:70 2:32:1:F2:71 3:33:1:F3:72 4:34:1:F4:73 5:35:1:F5:74 6:36:1:F6:75 7:37:1:F7:76 8:38:1:F8:77 9:39:1:F9:78 0:30:1:F10:79 -:BD:1:F11:7A =:BB:1:F12:7B Bksp:8:2 Home:24:1:Ins:2D".Replace("` ~", "`~"));
            Row(1, "Tab:9:1.5 Q:51:1:BT1 W:57:1:BT2 E:45:1:BT3 R:52:1:RF T:54:1 Y:59:1 U:55:1:PrtSc:2C I:49:1:ScrLk:91 O:4F:1:Pause:13 P:50:1:Win/Mac [:DB:1 ]:DD:1 \\:DC:1.5:Effect Del:2E:1:End:23");
            Row(2, "Caps:14:1.75 A:41:1 S:53:1 D:44:1 F:46:1 G:47:1 H:48:1 J:4A:1 K:4B:1 L:4C:1 ;:BA:1 ':DE:1 Enter:D:2.25:Colour PgUp:21:1");
            Row(3, "Shift:A0:2.25 Z:5A:1 X:58:1 C:43:1 V:56:1 B:42:1 N:4E:1 M:4D:1 ,:BC:1 .:BE:1 /:BF:1 Shift:A1:1.75 \u2191:26:1:Light+ PgDn:22:1");
            Row(4, "Ctrl:A2:1.25 Win:5B:1.25:Lock Alt:A4:1.25 Space:20:6.25 Alt:A5:1 Fn:0:1 Ctrl:A3:1 \u2190:25:1:Speed \u2193:28:1:Light- \u2192:27:1:Speed");
        }
        void Row(float y, string spec)
        {
            float x = 0;
            foreach (string s in spec.Split(' '))
            {
                string[] p = s.Split(':');
                float w = float.Parse(p[2], System.Globalization.CultureInfo.InvariantCulture);
                caps.Add(new Cap
                {
                    Vk = Convert.ToInt32(p[1], 16), Text = p[0], X = x, Y = y, W = w,
                    FnText = p.Length > 3 ? p[3] : null, FnVk = p.Length > 4 ? Convert.ToInt32(p[4], 16) : 0
                });
                x += w;
            }
        }
        public void Set(int vk, bool isDown)
        {
            if (isDown) { down.Add(vk); seen.Add(vk); } else down.Remove(vk);
            Invalidate();
        }

        public void Reset() { down.Clear(); seen.Clear(); Invalidate(); }
        protected override void OnResize(EventArgs e) { base.OnResize(e); Invalidate(); }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(Parent == null ? Theme.Back : Parent.BackColor);
            float u = Math.Min((Width - 26) / Cols, (Height - 26) / Rows);
            if (u < 4) return;
            float ox = (Width - u * Cols) / 2, oy = (Height - u * Rows) / 2;
            using (var shell = Theme.Round(new RectangleF(ox - 11, oy - 11, u * Cols + 20, u * Rows + 20), 9))
            using (var b = new SolidBrush(Color.FromArgb(10, 10, 11)))
            using (var pen = new Pen(Theme.Line)) { g.FillPath(b, shell); g.DrawPath(pen, shell); }
            using (var font = new Font("Segoe UI", u * 0.26f, FontStyle.Bold, GraphicsUnit.Pixel))
            using (var tiny = new Font("Segoe UI", u * 0.19f, FontStyle.Regular, GraphicsUnit.Pixel))
            using (var fmt = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center, FormatFlags = StringFormatFlags.NoWrap })
                foreach (Cap c in caps)
                {
                    var r = new RectangleF(ox + c.X * u, oy + c.Y * u, c.W * u - u * 0.1f, u * 0.9f);
                    Color fill, edge, ink;
                    if (Light != null)
                    {
                        Color l = Light((c.X + c.W / 2) / Cols, (c.Y + 0.5) / Rows);
                        fill = Mix(Color.FromArgb(24, 24, 26), l, 0.38);
                        edge = Mix(Color.FromArgb(48, 48, 52), l, 0.85);
                        ink = Mix(Color.FromArgb(110, 110, 116), l, 0.8);
                    }
                    else
                    {
                        bool d = down.Contains(c.Vk) || (c.FnVk != 0 && down.Contains(c.FnVk)), s = seen.Contains(c.Vk) || (c.FnVk != 0 && seen.Contains(c.FnVk));
                        fill = d ? Theme.Accent : s ? Color.FromArgb(32, 70, 26) : Theme.Card;
                        edge = d || s ? Theme.Accent : Theme.Line;
                        ink = d ? Color.Black : Theme.Text;
                    }
                    using (var path = Theme.Round(r, u * 0.13f))
                    using (var b = new SolidBrush(fill))
                    using (var pen = new Pen(edge, Math.Max(1, u * 0.035f)))
                    using (var t = new SolidBrush(ink))
                    {
                        g.FillPath(b, path);
                        g.DrawPath(pen, path);
                        if (c.FnText == null) g.DrawString(c.Text, font, t, r, fmt);
                        else
                        {
                            g.DrawString(c.Text, font, t, new RectangleF(r.X, r.Y + r.Height * 0.06f, r.Width, r.Height * 0.52f), fmt);
                            g.DrawString(c.FnText, tiny, t, new RectangleF(r.X - 4, r.Y + r.Height * 0.55f, r.Width + 8, r.Height * 0.38f), fmt);
                        }
                    }
                }
        }

        static Color Mix(Color a, Color b, double k)
        {
            return Color.FromArgb((int)(a.R + (b.R - a.R) * k), (int)(a.G + (b.G - a.G) * k), (int)(a.B + (b.B - a.B) * k));
        }
    }
}
