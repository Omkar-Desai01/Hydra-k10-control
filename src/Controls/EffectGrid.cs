// The grid of light effects.
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace Hydra
{
    // One clickable, animated tile per effect.
    public class EffectGrid : Control
    {
        const int Cols = 7, Rows = 3;
        public Func<int, string> NameOf = delegate(int i) { return i.ToString(); };
        public Func<int, Color?> TintOf = delegate(int i) { return null; };
        public double Clock;
        public event Action<int> Picked, Confirmed, RenameAsked;
        int selected = 1, active = -1, hot = -1;

        public EffectGrid()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.Selectable, true);
            TabStop = true;
            AccessibleName = "Light effects";
        }

        public int Selected { get { return selected; } set { selected = value; AccessibleDescription = NameOf(value); Invalidate(); } }
        public int Active { get { return active; } set { active = value; Invalidate(); } } // what the keyboard last reported

        static int ModeAt(int cell) { return cell == 20 ? 0 : cell + 1; } // Off goes last
        static int CellOf(int mode) { return mode == 0 ? 20 : mode - 1; }

        Rectangle Cell(int i)
        {
            int c = i % Cols, r = i / Cols, x = Width * c / Cols, y = Height * r / Rows;
            return new Rectangle(x, y, Width * (c + 1) / Cols - x - 8, Height * (r + 1) / Rows - y - 8);
        }

        int Hit(Point p)
        {
            for (int i = 0; i < 21; i++) if (Cell(i).Contains(p)) return ModeAt(i);
            return -1;
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            int h = Hit(e.Location);
            if (h != hot) { hot = h; Cursor = h >= 0 ? Cursors.Hand : Cursors.Default; Invalidate(); }
            base.OnMouseMove(e);
        }
        protected override void OnMouseLeave(EventArgs e) { hot = -1; Invalidate(); base.OnMouseLeave(e); }
        protected override void OnMouseDown(MouseEventArgs e)
        {
            Focus();
            int m = Hit(e.Location);
            if (m >= 0 && e.Button == MouseButtons.Left && Picked != null) Picked(m);
            if (m >= 0 && e.Button == MouseButtons.Right && RenameAsked != null) RenameAsked(m);
            base.OnMouseDown(e);
        }
        protected override void OnMouseDoubleClick(MouseEventArgs e)
        {
            int m = Hit(e.Location);
            if (m >= 0 && e.Button == MouseButtons.Left && Confirmed != null) Confirmed(m);
            base.OnMouseDoubleClick(e);
        }

        protected override bool IsInputKey(Keys k) { return (k >= Keys.Left && k <= Keys.Down) || k == Keys.Enter || base.IsInputKey(k); }
        protected override void OnKeyDown(KeyEventArgs e)
        {
            int c = CellOf(selected), n = c;
            if (e.KeyCode == Keys.Left) n--;
            if (e.KeyCode == Keys.Right) n++;
            if (e.KeyCode == Keys.Up) n -= Cols;
            if (e.KeyCode == Keys.Down) n += Cols;
            if (n != c && n >= 0 && n < 21 && Picked != null) Picked(ModeAt(n));
            if (e.KeyCode == Keys.Enter && Confirmed != null) Confirmed(selected);
            if (e.KeyCode == Keys.F2 && RenameAsked != null) RenameAsked(selected);
            base.OnKeyDown(e);
        }
        protected override void OnGotFocus(EventArgs e) { base.OnGotFocus(e); Invalidate(); }
        protected override void OnLostFocus(EventArgs e) { base.OnLostFocus(e); Invalidate(); }
        protected override void OnResize(EventArgs e) { base.OnResize(e); Invalidate(); }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.Clear(Parent.BackColor);
            using (var led = new SolidBrush(Color.Black))
                for (int i = 0; i < 21; i++)
                {
                    int m = ModeAt(i);
                    Rectangle r = Cell(i);
                    if (r.Width < 20 || r.Height < 30) continue;
                    bool sel = m == selected;
                    g.SmoothingMode = SmoothingMode.AntiAlias;
                    using (var p = Theme.Round(new RectangleF(r.X + 1, r.Y + 1, r.Width - 2, r.Height - 2), 5))
                    using (var b = new SolidBrush(sel ? Color.FromArgb(30, 48, 27) : m == hot ? Theme.Line : Theme.Card))
                    using (var pen = new Pen(sel ? Theme.Accent : Theme.Line, sel ? 2 : 1)) { g.FillPath(b, p); g.DrawPath(pen, p); }
                    int label = Font.Height + 8;
                    var art = new Rectangle(r.X + 9, r.Y + 9, r.Width - 18, r.Height - label - 12);
                    g.SmoothingMode = SmoothingMode.None;
                    float w = art.Width / 14f, h = art.Height / 4f;
                    Color? tint = TintOf(m);
                    for (int y = 0; y < 4; y++) for (int x = 0; x < 14; x++)
                    {
                        Color c = Fx.At(m, (x + 0.5) / 14, (y + 0.5) / 4, Clock, 1, tint);
                        led.Color = Color.FromArgb(Math.Max((int)c.R, 20), Math.Max((int)c.G, 20), Math.Max((int)c.B, 22));
                        g.FillRectangle(led, art.X + x * w, art.Y + y * h, w - 1.5f, h - 1.5f);
                    }
                    var text = new Rectangle(r.X + 8, r.Bottom - label - 1, r.Width - 16, label);
                    TextRenderer.DrawText(g, NameOf(m), Font, text, sel ? Color.White : Theme.Text, TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPadding);
                    if (m == active)
                    {
                        g.SmoothingMode = SmoothingMode.AntiAlias;
                        led.Color = Theme.Accent;
                        g.FillEllipse(led, r.Right - 17, r.Bottom - label / 2 - 5, 8, 8);
                    }
                }
        }
    }
}
