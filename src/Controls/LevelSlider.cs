// Brightness and speed slider.
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace Hydra
{
    // Five-step slider: 0 to 4
    public class LevelSlider : Control
    {
        readonly string[] names;
        int value;
        public event Action Changed; // only when the user moves it

        public LevelSlider(string caption, string[] names)
        {
            this.names = names;
            Text = AccessibleName = caption;
            AccessibleRole = AccessibleRole.Slider;
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.Selectable, true);
            TabStop = true;
            Height = 58;
            Dock = DockStyle.Fill;
            Margin = new Padding(0, 4, 0, 4);
        }

        public int Value { get { return value; } set { this.value = Math.Max(0, Math.Min(4, value)); Invalidate(); } }

        public void Pick(int v)
        {
            v = Math.Max(0, Math.Min(4, v));
            if (v == value || !Enabled) return;
            Value = v;
            if (Changed != null) Changed();
        }

        float Left0 { get { return 10; } }
        float Span { get { return Math.Max(1, Width - 20); } }
        protected override bool IsInputKey(Keys k) { return k == Keys.Left || k == Keys.Right || base.IsInputKey(k); }
        protected override void OnKeyDown(KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Left) Pick(value - 1);
            if (e.KeyCode == Keys.Right) Pick(value + 1);
            base.OnKeyDown(e);
        }
        protected override void OnMouseDown(MouseEventArgs e) { Focus(); FromMouse(e); base.OnMouseDown(e); }
        protected override void OnMouseMove(MouseEventArgs e) { FromMouse(e); base.OnMouseMove(e); }
        void FromMouse(MouseEventArgs e) { if (e.Button == MouseButtons.Left) Pick((int)Math.Round((e.X - Left0) / Span * 4)); }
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
            TextRenderer.DrawText(g, Enabled ? names[value] : "-", Font, top, Enabled ? Theme.Accent : Theme.Muted, TextFormatFlags.Right | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
            float y = top.Bottom + (Height - top.Bottom) / 2f, x = Left0 + Span * value / 4f;
            Color on = Enabled ? Theme.Accent : Theme.Line;
            using (var back = new Pen(Theme.Line, 4) { StartCap = LineCap.Round, EndCap = LineCap.Round })
            using (var fore = new Pen(on, 4) { StartCap = LineCap.Round, EndCap = LineCap.Round })
            using (var dot = new SolidBrush(Theme.Line))
            using (var knob = new SolidBrush(Enabled ? Color.White : Theme.Muted))
            using (var ring = new Pen(on, Focused ? 4 : 2))
            {
                g.DrawLine(back, Left0, y, Left0 + Span, y);
                for (int i = 0; i < 5; i++) g.FillEllipse(dot, Left0 + Span * i / 4f - 4, y - 4, 8, 8);
                if (value > 0) g.DrawLine(fore, Left0, y, x, y);
                g.FillEllipse(knob, x - 7, y - 7, 14, 14);
                g.DrawEllipse(ring, x - 7, y - 7, 14, 14);
            }
        }
    }
}
