// Buttons and the on/off switch.
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace Hydra
{
    public class FlatBtn : Button
    {
        public bool Primary;
        bool hot;
        public FlatBtn() { SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer, true); }
        protected override void OnMouseEnter(EventArgs e) { hot = true; base.OnMouseEnter(e); Invalidate(); }
        protected override void OnMouseLeave(EventArgs e) { hot = false; base.OnMouseLeave(e); Invalidate(); }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(Parent == null ? Theme.Back : Parent.BackColor);
            Color fill = !Enabled ? Theme.Panel : Primary ? (hot ? Color.FromArgb(104, 232, 82) : Theme.Accent) : hot ? Theme.Line : Theme.Card;
            Color ink = !Enabled ? Color.FromArgb(105, 105, 110) : Primary ? Color.Black : Theme.Text;
            using (var p = Theme.Round(new RectangleF(1, 1, Width - 3, Height - 3), 4))
            using (var b = new SolidBrush(fill))
            using (var pen = new Pen(Focused && ShowFocusCues ? Color.White : Primary && Enabled ? fill : Theme.Line))
            {
                g.FillPath(b, p);
                g.DrawPath(pen, p);
            }
            TextRenderer.DrawText(g, Text, Font, ClientRectangle, ink, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
        }
    }

    public class NavBtn : Button
    {
        bool selected, hot;
        public bool Selected { get { return selected; } set { selected = value; Invalidate(); } }
        public NavBtn() { SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer, true); }
        protected override void OnMouseEnter(EventArgs e) { hot = true; base.OnMouseEnter(e); Invalidate(); }
        protected override void OnMouseLeave(EventArgs e) { hot = false; base.OnMouseLeave(e); Invalidate(); }

        protected override void OnPaint(PaintEventArgs e)
        {
            e.Graphics.Clear(Theme.Panel);
            Color ink = selected ? Theme.Accent : hot ? Theme.Text : Theme.Muted;
            TextRenderer.DrawText(e.Graphics, Text, Font, ClientRectangle, ink, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
            using (var b = new SolidBrush(Theme.Accent)) if (selected) e.Graphics.FillRectangle(b, 0, Height - 3, Width, 3);
            if (Focused && ShowFocusCues) ControlPaint.DrawFocusRectangle(e.Graphics, Rectangle.Inflate(ClientRectangle, -4, -6), Theme.Text, Theme.Panel);
        }
    }

    public class Switch : CheckBox
    {
        public Switch() { SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer, true); AutoSize = true; }

        public override Size GetPreferredSize(Size s)
        {
            Size t = TextRenderer.MeasureText(Text, Font);
            return new Size(t.Width + t.Height * 2 + 14, t.Height + 10);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(Parent == null ? Theme.Back : Parent.BackColor);
            float h = Font.Height, w = h * 1.9f, y = (Height - h) / 2f;
            using (var p = Theme.Round(new RectangleF(1, y, w, h), h / 2 - 0.5f))
            using (var b = new SolidBrush(Checked ? Theme.Accent : Theme.Card))
            using (var pen = new Pen(Focused && ShowFocusCues ? Color.White : Checked ? Theme.Accent : Theme.Line))
            using (var knob = new SolidBrush(Checked ? Color.Black : Theme.Muted))
            {
                g.FillPath(b, p);
                g.DrawPath(pen, p);
                g.FillEllipse(knob, Checked ? w - h + 4 : 4, y + 3, h - 6, h - 6);
            }
            var r = new Rectangle((int)w + 10, 0, Width - (int)w - 10, Height);
            TextRenderer.DrawText(g, Text, Font, r, Enabled ? Theme.Text : Theme.Muted, TextFormatFlags.Left | TextFormatFlags.VerticalCenter);
        }
    }
}
