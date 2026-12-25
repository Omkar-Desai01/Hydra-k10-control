// A dark message window with two choices.
using System.Drawing;
using System.Windows.Forms;

namespace Hydra
{
    public class NoticeDialog : Form
    {
        public NoticeDialog(string title, string text, string yes, string no)
        {
            Text = title;
            Font = new Font("Segoe UI", 10f);
            BackColor = Theme.Back;
            ForeColor = Theme.Text;
            AutoScaleMode = AutoScaleMode.Dpi;
            AutoScaleDimensions = new SizeF(96, 96);
            ClientSize = new Size(580, 380);
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = MinimizeBox = ShowInTaskbar = false;
            StartPosition = FormStartPosition.CenterParent;
            var body = new Label { Text = text, Dock = DockStyle.Fill, Padding = new Padding(20, 18, 20, 6) };
            Button ok = Theme.Btn(yes, true, null), cancel = Theme.Btn(no, false, null);
            ok.DialogResult = DialogResult.OK;
            cancel.DialogResult = DialogResult.Cancel;
            var row = new FlowLayoutPanel { Dock = DockStyle.Bottom, Height = 62, FlowDirection = FlowDirection.RightToLeft, Padding = new Padding(12, 8, 12, 8) };
            row.Controls.Add(ok);
            row.Controls.Add(cancel);
            Controls.Add(body);
            Controls.Add(row);
            CancelButton = cancel;
            ActiveControl = cancel; // Enter does not accept by accident
        }

        protected override void OnHandleCreated(System.EventArgs e) { base.OnHandleCreated(e); Theme.DarkTitle(this); }
    }
}
