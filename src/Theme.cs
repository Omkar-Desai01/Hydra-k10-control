// Dark theme shared by every window.
using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace Hydra
{
    public static class Theme
    {
        public static readonly Color Back = Color.FromArgb(16, 16, 17), Panel = Color.FromArgb(26, 26, 28), Card = Color.FromArgb(37, 37, 40),
            Line = Color.FromArgb(58, 58, 62), Text = Color.FromArgb(236, 236, 238), Muted = Color.FromArgb(160, 160, 166),
            Accent = Color.FromArgb(68, 214, 44), Warn = Color.FromArgb(255, 176, 64);

        [DllImport("dwmapi.dll")] static extern int DwmSetWindowAttribute(IntPtr h, int attr, ref int v, int size);

        public static void DarkTitle(Form f)
        {
            int on = 1;
            try { DwmSetWindowAttribute(f.Handle, 20, ref on, 4); } catch (DllNotFoundException) { }
        }

        public static GraphicsPath Round(RectangleF r, float a)
        {
            var p = new GraphicsPath();
            float d = Math.Max(1, a * 2);
            p.AddArc(r.X, r.Y, d, d, 180, 90);
            p.AddArc(r.Right - d, r.Y, d, d, 270, 90);
            p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
            p.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
            p.CloseFigure();
            return p;
        }

        public static Button Btn(string text, bool primary, EventHandler click)
        {
            var b = new FlatBtn { Text = text, Primary = primary, AutoSize = true, Padding = new Padding(12, 5, 12, 5), Margin = new Padding(0, 0, 8, 0) };
            b.Click += click;
            return b;
        }

        public static Label Note(string text)
        {
            return new Label { Text = text, Dock = DockStyle.Fill, AutoSize = true, ForeColor = Muted, Margin = new Padding(0, 6, 0, 8) };
        }

        public static DataGridView Grid()
        {
            var g = new DataGridView
            {
                Dock = DockStyle.Fill, BackgroundColor = Panel, GridColor = Line, BorderStyle = BorderStyle.None, ReadOnly = true,
                AllowUserToAddRows = false, AllowUserToDeleteRows = false, AllowUserToResizeRows = false, RowHeadersVisible = false,
                MultiSelect = false, SelectionMode = DataGridViewSelectionMode.FullRowSelect, EnableHeadersVisualStyles = false,
                CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal, ColumnHeadersBorderStyle = DataGridViewHeaderBorderStyle.None,
                AutoSizeRowsMode = DataGridViewAutoSizeRowsMode.AllCells, ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.AutoSize
            };
            g.DefaultCellStyle.BackColor = Panel;
            g.DefaultCellStyle.ForeColor = Text;
            g.DefaultCellStyle.SelectionBackColor = Color.FromArgb(38, 68, 34);
            g.DefaultCellStyle.SelectionForeColor = Text;
            g.DefaultCellStyle.Padding = new Padding(6, 7, 6, 7);
            g.DefaultCellStyle.WrapMode = DataGridViewTriState.True;
            g.ColumnHeadersDefaultCellStyle.BackColor = g.ColumnHeadersDefaultCellStyle.SelectionBackColor = Card;
            g.ColumnHeadersDefaultCellStyle.ForeColor = g.ColumnHeadersDefaultCellStyle.SelectionForeColor = Muted;
            g.ColumnHeadersDefaultCellStyle.Padding = new Padding(6, 6, 6, 6);
            return g;
        }

        // Dark colours for the ordinary controls in dialogs
        public static void Apply(Control root)
        {
            foreach (Control c in root.Controls)
            {
                if (c is TextBox || c is ComboBox) { c.BackColor = Card; c.ForeColor = Text; }
                var cb = c as ComboBox;
                if (cb != null)
                {
                    cb.FlatStyle = FlatStyle.Flat;
                    cb.DrawMode = DrawMode.OwnerDrawFixed;
                    cb.ItemHeight = cb.Font.Height + 4;
                    cb.DrawItem += delegate(object s, DrawItemEventArgs e)
                    {
                        bool pick = (e.State & DrawItemState.Selected) != 0 && (e.State & DrawItemState.ComboBoxEdit) == 0;
                        using (var b = new SolidBrush(pick ? Color.FromArgb(38, 68, 34) : Card)) e.Graphics.FillRectangle(b, e.Bounds);
                        if (e.Index >= 0) TextRenderer.DrawText(e.Graphics, cb.Items[e.Index].ToString(), cb.Font, e.Bounds, Text, TextFormatFlags.Left | TextFormatFlags.VerticalCenter);
                    };
                }
                var tb = c as TextBox;
                if (tb != null) tb.BorderStyle = BorderStyle.FixedSingle;
                Apply(c);
            }
        }

        public static Icon AppIcon()
        {
            using (var b = new Bitmap(32, 32))
            using (Graphics g = Graphics.FromImage(b))
            using (var p = Round(new RectangleF(1, 6, 30, 20), 4))
            using (var back = new SolidBrush(Back))
            using (var pen = new Pen(Accent, 2))
            using (var key = new SolidBrush(Accent))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.FillPath(back, p);
                g.DrawPath(pen, p);
                for (int y = 0; y < 2; y++) for (int x = 0; x < 5; x++) g.FillRectangle(key, 6 + x * 4.4f, 11 + y * 4, 2.6f, 2.4f);
                g.FillRectangle(key, 10, 19, 12, 2.4f);
                return Icon.FromHandle(b.GetHicon());
            }
        }
    }
}
