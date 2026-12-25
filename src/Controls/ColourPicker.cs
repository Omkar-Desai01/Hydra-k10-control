// Colour buttons.
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace Hydra
{
    // Seven colour slots plus multicolour
    public class ColourPicker : Control
    {
        public readonly Color[] Swatches = new Color[7];
        public Func<int, string> NameOf = delegate(int i) { return i.ToString(); };
        int value = 7;
        public event Action Changed;
        public event Action<int> EditAsked;

        public ColourPicker()
        {
            Text = AccessibleName = "Colour";
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.Selectable, true);
            TabStop = true;
            Dock = DockStyle.Fill;
            Margin = new Padding(0, 4, 0, 4);
        }

        public int Value { get { return value; } set { this.value = value; Invalidate(); } }
        public void Pick(int v)
        {
            if (v < 0 || v > 7 || v == value || !Enabled) return;
            Value = v;
            if (Changed != null) Changed();
        }

        RectangleF Spot(int i)
        {
            float top = Font.Height + 8, step = Width / 8f, d = Math.Min(step - 10, Height - top - 9);
            return new RectangleF(step * i + (step - d) / 2, top + (Height - top - d) / 2, d, d);
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            Focus();
            int i = e.Y < Font.Height + 4 ? -1 : Math.Min(7, (int)(e.X / (Width / 8f)));
            if (i >= 0 && e.Button == MouseButtons.Left) Pick(i);
            if (i >= 0 && i < 7 && e.Button == MouseButtons.Right && EditAsked != null) EditAsked(i);
            base.OnMouseDown(e);
        }
        protected override bool IsInputKey(Keys k) { return k == Keys.Left || k == Keys.Right || base.IsInputKey(k); }
        protected override void OnKeyDown(KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Left) Pick(value - 1);
            if (e.KeyCode == Keys.Right) Pick(value + 1);
            if (e.KeyCode == Keys.F2 && value < 7 && EditAsked != null) EditAsked(value);
            base.OnKeyDown(e);
        }
        protected override void OnGotFocus(EventArgs e) { base.OnGotFocus(e); Invalidate(); }
        protected override void OnLostFocus(EventArgs e) { base.OnLostFocus(e); Invalidate(); }
        protected override void OnEnabledChanged(EventArgs e) { base.OnEnabledChanged(e); Invalidate(); }
        protected override void OnResize(EventArgs e) { base.OnResize(e); Invalidate(); }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(Parent.BackColor);
            var top = new Rectangle(0, 0, Width, Font.Height + 6);
            TextRenderer.DrawText(g, Text, Font, top, Theme.Muted, TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
            TextRenderer.DrawText(g, Enabled ? NameOf(value) : "-", Font, top, Enabled ? Theme.Accent : Theme.Muted, TextFormatFlags.Right | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
            for (int i = 0; i < 8; i++)
            {
                RectangleF r = Spot(i);
                if (r.Width < 4) return;
                if (i < 7) using (var b = new SolidBrush(Enabled ? Swatches[i] : Theme.Card)) g.FillEllipse(b, r);
                else for (int k = 0; k < 12; k++) using (var b = new SolidBrush(Enabled ? Fx.Hsv(k / 12.0, 1) : Theme.Card)) g.FillPie(b, r.X, r.Y, r.Width, r.Height, k * 30 - 90, 31);
                if (i == value && Enabled)
                {
                    r.Inflate(3, 3);
                    using (var pen = new Pen(Focused ? Color.White : Theme.Accent, 2)) g.DrawEllipse(pen, r);
                }
            }
        }
    }
}
