// Main window: header, pages, key rules and key tester.
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;

namespace Hydra
{
    public partial class MainForm : Form
    {
        public const int LightingPage = 0, KeysPage = 1, TesterPage = 2, GuidePage = 3, AboutPage = 4;
        readonly Config cfg;
        readonly Engine engine;
        readonly Label status = new Label(), lastKey = new Label();
        readonly Switch master = new Switch { Text = "Rules on" };
        readonly DataGridView list = Theme.Grid();
        readonly KeyboardView board = new KeyboardView();
        readonly NotifyIcon tray = new NotifyIcon();
        readonly NavBtn[] nav = new NavBtn[5];
        readonly Control[] pages = new Control[5];
        int page;
        bool loading = true;

        // Lighting page
        readonly KeyboardView preview = new KeyboardView();
        readonly EffectGrid effects = new EffectGrid();
        readonly LevelSlider bright = new LevelSlider("Brightness", new[] { "Off", "25%", "50%", "75%", "100%" });
        readonly LevelSlider speed = new LevelSlider("Speed", new[] { "Slowest", "Slow", "Medium", "Fast", "Fastest" });
        readonly ColourPicker colour = new ColourPicker();
        readonly Switch instant = new Switch { Text = "Apply as soon as I choose" };
        readonly Label effectName = new Label(), lightInfo = new Label();
        readonly System.Windows.Forms.Timer frame = new System.Windows.Forms.Timer { Interval = 50 }, settleTimer = new System.Windows.Forms.Timer { Interval = 600 }, batteryTimer = new System.Windows.Forms.Timer { Interval = 60000 };
        readonly int[] wantBright = new int[21], wantSpeed = new int[21], wantColour = new int[21];
        Button read, apply, restore;
        LightState light;       // last settings the keyboard reported; null until read
        bool busy, applyAgain;
        int edits;              // counts the user's choices, so a slow reply never overwrites a newer one
        double effectClock;
        DateTime lastFrame = DateTime.Now;
        public ILightPort Port = new HidLightPort();
        public int Settle = 1000;

        public MainForm(Config cfg, Engine engine)
        {
            this.cfg = cfg;
            this.engine = engine;
            Text = "Hydra Control";
            Font = new Font("Segoe UI", 9.75f);
            BackColor = Theme.Back;
            ForeColor = Theme.Text;
            AutoScaleMode = AutoScaleMode.Dpi;
            AutoScaleDimensions = new SizeF(96, 96);
            ClientSize = new Size(1120, 760);
            MinimumSize = new Size(960, 690);
            StartPosition = FormStartPosition.CenterScreen;
            Icon = Theme.AppIcon();

            var head = new TableLayoutPanel { Dock = DockStyle.Top, Height = 58, BackColor = Theme.Panel, ColumnCount = 7, RowCount = 1, Padding = new Padding(18, 0, 18, 0) };
            head.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            var title = new Label { Text = "HYDRA CONTROL", AutoSize = true, Anchor = AnchorStyles.Left, ForeColor = Theme.Accent, Font = new Font("Segoe UI", 13f, FontStyle.Bold), Margin = new Padding(0, 0, 24, 0) };
            head.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            head.Controls.Add(title, 0, 0);
            string[] names = { "LIGHTING", "KEYS AND MACROS", "KEY TESTER", "KEYBOARD GUIDE", "ABOUT AND SAFETY" };
            for (int i = 0; i < 5; i++)
            {
                int n = i;
                nav[i] = new NavBtn { Text = names[i], Dock = DockStyle.Fill, Margin = new Padding(0), Font = new Font("Segoe UI", 9f, FontStyle.Bold) };
                nav[i].Width = TextRenderer.MeasureText(names[i], nav[i].Font).Width + 22;
                nav[i].Click += delegate { Page = n; };
                head.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
                head.Controls.Add(nav[i], i + 1, 0);
            }
            status.Dock = DockStyle.Fill;
            status.TextAlign = ContentAlignment.MiddleRight;
            status.AutoEllipsis = true;
            head.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            head.Controls.Add(status, 6, 0);

            var body = new Panel { Dock = DockStyle.Fill, Padding = new Padding(18, 14, 18, 12) };
            pages[LightingPage] = MakeLighting();
            pages[KeysPage] = MakeKeys();
            pages[TesterPage] = MakeTester();
            pages[GuidePage] = MakeGuide();
            pages[AboutPage] = MakeAbout();
            foreach (Control p in pages) { p.Dock = DockStyle.Fill; body.Controls.Add(p); }
            Controls.Add(body);
            Controls.Add(head);

            Activated += delegate { UpdateSuspend(); };
            Deactivate += delegate { engine.Suspended = false; };
            tray.Icon = Icon;
            tray.Text = "Hydra Control";
            tray.DoubleClick += delegate { Restore(); };
            var menu = new ContextMenuStrip();
            menu.Items.Add("Open", null, delegate { Restore(); });
            menu.Items.Add("Exit", null, delegate { Close(); });
            tray.ContextMenuStrip = menu;
            Resize += delegate { if (WindowState == FormWindowState.Minimized) { Hide(); tray.Visible = true; } };
            FormClosed += delegate { frame.Stop(); settleTimer.Stop(); batteryTimer.Stop(); tray.Dispose(); };
            Shown += delegate { if (cfg.LightingAccepted) ReadLights(); else ShowLightingOff(); };
            batteryTimer.Tick += delegate { RefreshStatus(); };
            batteryTimer.Start();

            engine.On = cfg.RulesOn;
            engine.SetRules(cfg.Rules);
            engine.PanicPressed += delegate { Post(delegate { master.Checked = false; }); };
            engine.Failed += delegate(string m) { Post(delegate { MessageBox.Show(this, m, "This rule did not work"); }); };
            RefreshList();
            RefreshStatus();
            Page = LightingPage;
            loading = false;
        }

        public int Page
        {
            get { return page; }
            set
            {
                page = value;
                for (int i = 0; i < 5; i++) { pages[i].Visible = i == value; nav[i].Selected = i == value; }
                lastFrame = DateTime.Now;
                frame.Enabled = value == LightingPage;
                UpdateSuspend();
            }
        }

        void Post(Action a) { if (IsHandleCreated && !IsDisposed) BeginInvoke(a); }
        void Restore() { Show(); WindowState = FormWindowState.Normal; Activate(); tray.Visible = false; }
        void UpdateSuspend() { engine.Suspended = page == TesterPage && ActiveForm == this; }

        void Save()
        {
            engine.SetRules(cfg.Rules);
            try { cfg.Save(); }
            catch (Exception e) { MessageBox.Show(this, "Could not save your settings: " + e.Message, "Hydra Control"); }
        }

        bool RefreshStatus()
        {
            List<string> c = Devices.Connected();
            bool cable = false;
            var parts = new List<string>();
            foreach (string s in c)
            {
                if (s.Contains("cable")) { cable = true; parts.Add("USB cable"); }
                else parts.Add("2.4 GHz receiver");
            }
            BluetoothState bt = BluetoothState.Read();
            if (bt.Connected) parts.Add("Bluetooth");
            status.Text = parts.Count == 0 ? "Keyboard not found" : "\u25CF  Connected: " + string.Join(", ", parts.ToArray()) + (bt.Battery >= 0 ? "   Battery " + bt.Battery + "%" : "");
            status.ForeColor = parts.Count == 0 || (bt.Battery >= 0 && bt.Battery <= 20) ? Theme.Warn : Theme.Accent;            return cable;
        }

        static TableLayoutPanel Stack(params Control[] rows) // the second row stretches
        {
            var t = new TableLayoutPanel { ColumnCount = 1, RowCount = rows.Length };
            t.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            for (int i = 0; i < rows.Length; i++)
            {
                t.RowStyles.Add(i == 1 ? new RowStyle(SizeType.Percent, 100) : new RowStyle(SizeType.AutoSize));
                t.Controls.Add(rows[i], 0, i);
            }
            return t;
        }

        // ---------- Keys and macros ----------

        Control MakeKeys()
        {
            master.Checked = cfg.RulesOn;
            master.Margin = new Padding(16, 3, 0, 0);
            master.CheckedChanged += delegate
            {
                engine.On = cfg.RulesOn = master.Checked;
                master.Text = master.Checked ? "Rules on" : "Rules off";
                if (!loading) Save();
            };
            list.Columns.Add(new DataGridViewCheckBoxColumn { HeaderText = "On", Width = 60, FlatStyle = FlatStyle.Flat });
            list.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "When I press", Width = 260 });
            list.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Do this", AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill });
            foreach (DataGridViewColumn c in list.Columns) c.SortMode = DataGridViewColumnSortMode.NotSortable;
            list.CellClick += delegate(object s, DataGridViewCellEventArgs e) { if (e.RowIndex >= 0 && e.ColumnIndex == 0) Toggle(); };
            list.CellDoubleClick += delegate(object s, DataGridViewCellEventArgs e) { if (e.RowIndex >= 0 && e.ColumnIndex > 0) Edit(Selected); };
            list.KeyDown += delegate(object s, KeyEventArgs e) { if (e.KeyCode == Keys.Space) { Toggle(); e.Handled = true; } };
            var buttons = new FlowLayoutPanel { AutoSize = true, Dock = DockStyle.Fill, Margin = new Padding(0, 10, 0, 0) };
            buttons.Controls.Add(Theme.Btn("Add rule...", true, delegate { Edit(null); }));
            buttons.Controls.Add(Theme.Btn("Edit...", false, delegate { if (Selected != null) Edit(Selected); }));
            buttons.Controls.Add(Theme.Btn("Remove", false, delegate
            {
                if (Selected == null) return;
                cfg.Rules.Remove(Selected);
                Save();
                RefreshList();
            }));
            buttons.Controls.Add(master);
            return Stack(
                Theme.Note("Rules apply to every keyboard on this PC while this app runs. Emergency stop: Ctrl + Alt + Shift + Backspace."),
                list, buttons);
        }

        Rule Selected { get { return list.SelectedRows.Count == 0 ? null : (Rule)list.SelectedRows[0].Tag; } }

        void Toggle()
        {
            if (Selected == null) return;
            Selected.Enabled = !Selected.Enabled;
            list.SelectedRows[0].Cells[0].Value = Selected.Enabled;
            Save();
        }

        void Edit(Rule r)
        {
            using (var d = new RuleDialog(r, engine))
            {
                if (d.ShowDialog(this) != DialogResult.OK) return;
                Rule clash = cfg.Rules.Find(delegate(Rule x)
                {
                    return x != r && x.Trigger.Vk == d.Result.Trigger.Vk && x.Trigger.Mods == d.Result.Trigger.Mods;
                });
                if (clash != null)
                {
                    MessageBox.Show(this, d.Result.Trigger + " already has a rule. Edit or remove that one first.", "Hydra Control");
                    return;
                }
                if (r == null) cfg.Rules.Add(d.Result);
                else cfg.Rules[cfg.Rules.IndexOf(r)] = d.Result;
                Save();
                RefreshList();
            }
        }

        void RefreshList()
        {
            list.Rows.Clear();
            foreach (Rule r in cfg.Rules) list.Rows[list.Rows.Add(r.Enabled, r.Trigger.ToString(), r.Describe())].Tag = r;
        }

        // ---------- Key tester and Fn shortcuts ----------

        Control MakeTester()
        {
            board.Dock = DockStyle.Fill;
            lastKey.AutoSize = true;
            lastKey.Text = "Press any key";
            lastKey.Font = new Font("Segoe UI", 12f);
            lastKey.Margin = new Padding(8, 5, 0, 0);
            var bottom = new FlowLayoutPanel { AutoSize = true, Dock = DockStyle.Fill, Margin = new Padding(0, 10, 0, 0) };
            bottom.Controls.Add(Theme.Btn("Reset", false, delegate { board.Reset(); lastKey.Text = "Press any key"; }));
            bottom.Controls.Add(lastKey);
            return Stack(
                Theme.Note("Press each key to check it works. Rules pause here so you see the real key. Fn itself cannot be detected, but Fn combinations such as Fn + 1 (F1) light the same key. Nothing is recorded."),
                board, bottom);
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            Theme.DarkTitle(this);
            var rid = new Native.RID { UsagePage = 1, Usage = 6, Flags = 0x2000, Hwnd = Handle }; // key events only while focused
            Native.RegisterRawInputDevices(new[] { rid }, 1, (uint)Marshal.SizeOf(typeof(Native.RID)));
        }

        protected override void WndProc(ref Message m)
        {
            if (m.Msg == Native.WM_INPUT_DEVICE_CHANGE && !loading)
            {
                Devices.Forget();
                bool cable = RefreshStatus();
                if (!cable && !busy) { light = null; effects.Active = -1; UpdateLightButtons(); }
            }
            if (m.Msg == Native.WM_INPUT && page == TesterPage) OnRaw(m.LParam);
            base.WndProc(ref m);
        }

        void OnRaw(IntPtr handle)
        {
            var b = new byte[64];
            uint size = (uint)b.Length;
            uint got = Native.GetRawInputData(handle, 0x10000003, b, ref size, 24);
            if (got == uint.MaxValue || got < 40 || BitConverter.ToInt32(b, 0) != 1) return;
            int scan = BitConverter.ToUInt16(b, 24), flags = BitConverter.ToUInt16(b, 26), vk = BitConverter.ToUInt16(b, 30);
            if (vk == 0 || vk >= 0xFF) return;
            bool e0 = (flags & 2) != 0;
            if (vk == 0x10) vk = scan == 0x36 ? 0xA1 : 0xA0;
            if (vk == 0x11) vk = e0 ? 0xA3 : 0xA2;
            if (vk == 0x12) vk = e0 ? 0xA5 : 0xA4;
            bool up = (flags & 1) != 0;
            board.Set(vk, !up);
            if (up) return;
            string from = Devices.Label(Devices.Path(new IntPtr(BitConverter.ToInt64(b, 8))));
            lastKey.Text = KeyNames.Get(vk) + "   from " + (from ?? "another keyboard");
        }

        // On the tester page, stop Tab, arrows, Alt and so on from moving around the window.
        protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
        {
            if (page == TesterPage && keyData != (Keys.Alt | Keys.F4)) return true;
            return base.ProcessCmdKey(ref msg, keyData);
        }
    }
}
