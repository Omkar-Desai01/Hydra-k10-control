// Window for adding or editing a key rule.
using System;
using System.Drawing;
using System.Windows.Forms;

namespace Hydra
{
    public class RuleDialog : Form
    {
        static readonly int[] MediaKeys = { 0xAF, 0xAE, 0xAD, 0xB3, 0xB0, 0xB1 };
        readonly Engine engine;
        readonly ComboBox kind = new ComboBox(), media = new ComboBox();
        readonly TextBox text = new TextBox();
        readonly Button trigger, target, browse;
        readonly Label detail = new Label();
        readonly FlowLayoutPanel targetRow = new FlowLayoutPanel();
        readonly TableLayoutPanel textRow = new TableLayoutPanel();
        Combo triggerCombo = new Combo(), targetCombo = new Combo();
        readonly bool enabled = true;
        public Rule Result;

        public RuleDialog(Rule r, Engine engine)
        {
            this.engine = engine;
            Text = r == null ? "Add rule" : "Edit rule";
            Font = new Font("Segoe UI", 9.75f);
            AutoScaleMode = AutoScaleMode.Dpi;
            AutoScaleDimensions = new SizeF(96, 96);
            ClientSize = new Size(560, 310);
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = MinimizeBox = ShowInTaskbar = false;
            StartPosition = FormStartPosition.CenterParent;

            trigger = Capturer(delegate(Combo c) { triggerCombo = c; });
            target = Capturer(delegate(Combo c) { targetCombo = c; });

            kind.DropDownStyle = media.DropDownStyle = ComboBoxStyle.DropDownList;
            kind.Dock = DockStyle.Fill;
            kind.Items.AddRange(new object[] { "Press another key or shortcut", "Type text", "Open an app, file or website", "Do nothing (block the key)" });
            media.Width = 170;
            media.Items.Add("or a media key...");
            foreach (int k in MediaKeys) media.Items.Add(KeyNames.Get(k));
            media.SelectedIndex = 0;
            media.SelectedIndexChanged += delegate
            {
                if (media.SelectedIndex < 1) return;
                targetCombo = new Combo(MediaKeys[media.SelectedIndex - 1], Mods.None);
                target.Text = targetCombo.ToString();
            };
            targetRow.AutoSize = true;
            targetRow.Margin = new Padding(0);
            targetRow.Controls.Add(target);
            targetRow.Controls.Add(media);

            text.Multiline = true;
            text.AcceptsReturn = true;
            text.ScrollBars = ScrollBars.Vertical;
            text.Dock = DockStyle.Fill;
            browse = Theme.Btn("Browse...", false, null);
            browse.Click += delegate
            {
                using (var d = new OpenFileDialog { Filter = "All files|*.*", DereferenceLinks = false })
                    if (d.ShowDialog(this) == DialogResult.OK) text.Text = d.FileName;
            };
            textRow.Dock = DockStyle.Fill;
            textRow.ColumnCount = 2;
            textRow.Margin = new Padding(0);
            textRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            textRow.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            textRow.Controls.Add(text, 0, 0);
            textRow.Controls.Add(browse, 1, 0);

            Button ok = Theme.Btn("Save", true, null);
            ok.Click += delegate { Accept(); };
            Button cancel = Theme.Btn("Cancel", false, null);
            cancel.DialogResult = DialogResult.Cancel;
            CancelButton = cancel;
            var buttons = new FlowLayoutPanel { FlowDirection = FlowDirection.RightToLeft, Dock = DockStyle.Fill, AutoSize = true };
            buttons.Controls.Add(cancel);
            buttons.Controls.Add(ok);

            var t = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 5, Padding = new Padding(12) };
            t.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            t.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            for (int i = 0; i < 5; i++) t.RowStyles.Add(i == 3 ? new RowStyle(SizeType.Percent, 100) : new RowStyle(SizeType.AutoSize));
            t.Controls.Add(Lbl("When I press"), 0, 0);
            t.Controls.Add(trigger, 1, 0);
            t.Controls.Add(Lbl("Do this"), 0, 1);
            t.Controls.Add(kind, 1, 1);
            detail.AutoSize = true;
            detail.Margin = new Padding(3, 8, 10, 3);
            t.Controls.Add(detail, 0, 2);
            t.Controls.Add(targetRow, 1, 2);
            t.Controls.Add(textRow, 1, 3);
            t.Controls.Add(buttons, 0, 4);
            t.SetColumnSpan(buttons, 2);
            Controls.Add(t);
            BackColor = Theme.Back;
            ForeColor = Theme.Text;
            Theme.Apply(this);

            kind.SelectedIndexChanged += delegate { ShowFields(); };
            if (r != null)
            {
                enabled = r.Enabled;
                triggerCombo = r.Trigger;
                targetCombo = r.Target;
                text.Text = r.Text;
                trigger.Text = r.Trigger.ToString();
                if (r.Target.Vk != 0) target.Text = r.Target.ToString();
            }
            kind.SelectedIndex = r == null ? 0 : (int)r.Kind;
            Deactivate += delegate { engine.Capture(null); ResetLabels(); };
            FormClosed += delegate { engine.Capture(null); };
        }

        protected override void OnHandleCreated(EventArgs e) { base.OnHandleCreated(e); Theme.DarkTitle(this); }

        static Label Lbl(string s) { return new Label { Text = s, AutoSize = true, Margin = new Padding(3, 8, 10, 3) }; }

        void ResetLabels()
        {
            trigger.Text = triggerCombo.Vk == 0 ? "Click, then press a key" : triggerCombo.ToString();
            target.Text = targetCombo.Vk == 0 ? "Click, then press a key" : targetCombo.ToString();
        }

        Button Capturer(Action<Combo> store)
        {
            var b = Theme.Btn("Click, then press a key", false, null);
            b.MinimumSize = new Size(210, 0);
            b.Click += delegate
            {
                ResetLabels();
                b.Text = "Press a key now...";
                engine.Capture(delegate(Combo c)
                {
                    if (!IsHandleCreated || IsDisposed) return;
                    BeginInvoke((Action)delegate { store(c); ResetLabels(); });
                });
            };
            return b;
        }

        void ShowFields()
        {
            var k = (ActionKind)kind.SelectedIndex;
            targetRow.Visible = k == ActionKind.PressKeys;
            textRow.Visible = k == ActionKind.TypeText || k == ActionKind.Open;
            browse.Visible = k == ActionKind.Open;
            detail.Text = k == ActionKind.PressKeys ? "Key" : k == ActionKind.TypeText ? "Text" : k == ActionKind.Open ? "Path or link" : "";
        }

        void Accept()
        {
            var k = (ActionKind)kind.SelectedIndex;
            string problem = null;
            if (triggerCombo.Vk == 0) problem = "Choose the key to press first.";
            else if (k == ActionKind.PressKeys && targetCombo.Vk == 0) problem = "Choose the key it should send.";
            else if ((k == ActionKind.TypeText || k == ActionKind.Open) && text.Text.Trim() == "") problem = "Fill in the text or path.";
            if (problem != null) { MessageBox.Show(this, problem, "Hydra Control"); return; }
            Result = new Rule
            {
                Enabled = enabled, Trigger = triggerCombo, Kind = k, Target = targetCombo,
                Text = k == ActionKind.Open ? text.Text.Trim() : text.Text
            };
            DialogResult = DialogResult.OK;
        }
    }
}
