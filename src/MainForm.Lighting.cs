// Main window: the Lighting page.
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;

namespace Hydra
{
    public partial class MainForm
    {
        // ---------- Lighting ----------

        Control MakeLighting()
        {
            effects.NameOf = EffectName;
            effects.Dock = preview.Dock = DockStyle.Fill;
            effects.Margin = new Padding(0);
            preview.Margin = new Padding(0, 0, 14, 0);
            preview.Light = delegate(double x, double y) { return Fx.At(effects.Selected, x, y, effectClock, wantBright[effects.Selected] / 4.0, Tint(effects.Selected)); };
            effects.TintOf = Tint;
            colour.NameOf = ColourName;
            LoadSwatches();
            colour.Changed += delegate { wantColour[effects.Selected] = colour.Value; Edited(); };
            colour.EditAsked += EditSwatch;
            effects.Picked += SelectEffect;
            effects.Confirmed += delegate(int m) { SelectEffect(m); if (cfg.LightingAccepted) ApplyLights(); else { ReadLights(); applyAgain = busy; } };
            effects.RenameAsked += Rename;
            bright.Changed += delegate { wantBright[effects.Selected] = bright.Value; Edited(); };
            speed.Changed += delegate { wantSpeed[effects.Selected] = speed.Value; Edited(); };
            for (int i = 1; i < 21; i++) { wantBright[i] = 4; wantSpeed[i] = 2; }
            for (int i = 0; i < 21; i++) wantColour[i] = 7;

            effectName.AutoSize = true;
            effectName.Font = new Font("Segoe UI", 15f, FontStyle.Bold);
            effectName.Margin = new Padding(0, 0, 0, 6);
            instant.Checked = cfg.InstantApply;
            instant.Margin = new Padding(0, 2, 0, 6);
            instant.CheckedChanged += delegate { cfg.InstantApply = instant.Checked; Save(); if (instant.Checked) Edited(); };
            apply = Theme.Btn("APPLY TO KEYBOARD", true, delegate { MainButton(); });
            apply.Dock = DockStyle.Fill;
            apply.Font = new Font("Segoe UI", 10f, FontStyle.Bold);
            apply.Margin = new Padding(0, 2, 0, 8);
            read = Theme.Btn("Refresh", false, delegate { ReadLights(); });
            restore = Theme.Btn("Restore backup...", false, delegate { RestoreLights(); });
            restore.Margin = new Padding(0);
            lightInfo.Dock = DockStyle.Fill;
            lightInfo.ForeColor = Theme.Muted;
            lightInfo.Margin = new Padding(0);
            lightInfo.TextAlign = ContentAlignment.MiddleRight;

            var side = new TableLayoutPanel { Dock = DockStyle.Fill, BackColor = Theme.Panel, Padding = new Padding(16, 12, 16, 8), Margin = new Padding(0), ColumnCount = 1, RowCount = 7 }; // last row is empty space
            side.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            Control[] rows = { effectName, colour, bright, speed, instant, apply, new Label() };
            for (int i = 0; i < rows.Length; i++)
            {
                side.RowStyles.Add(i == 6 ? new RowStyle(SizeType.Percent, 100) : i >= 1 && i <= 3 ? new RowStyle(SizeType.Absolute, 62) : new RowStyle(SizeType.AutoSize));
                side.Controls.Add(rows[i], 0, i);
            }

            var t = new TableLayoutPanel { ColumnCount = 2, RowCount = 4 };
            t.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            t.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 310));
            t.RowStyles.Add(new RowStyle(SizeType.Absolute, 330));
            t.RowStyles.Add(new RowStyle(SizeType.Absolute, 48));
            t.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            t.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            t.Controls.Add(preview, 0, 0);
            t.Controls.Add(side, 1, 0);
            var h = new Label { Text = "CHOOSE AN EFFECT", AutoSize = true, ForeColor = Theme.Muted, Font = new Font("Segoe UI", 9f, FontStyle.Bold), Margin = new Padding(0, 12, 0, 8) };
            var strip = new TableLayoutPanel { Dock = DockStyle.Fill, Height = 44, Margin = new Padding(0, 6, 0, 2), ColumnCount = 4, RowCount = 1 };
            strip.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            strip.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            strip.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            h.Anchor = AnchorStyles.Left;
            h.Margin = new Padding(0, 0, 20, 0);
            strip.Controls.Add(h, 0, 0);
            strip.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            strip.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            lightInfo.Margin = new Padding(0, 0, 14, 0);
            strip.Controls.Add(lightInfo, 1, 0);
            strip.Controls.Add(read, 2, 0);
            strip.Controls.Add(restore, 3, 0);
            t.Controls.Add(strip, 0, 1);
            t.SetColumnSpan(strip, 2);
            t.Controls.Add(effects, 0, 2);
            t.SetColumnSpan(effects, 2);
            Label note = Theme.Note("Animations are approximate. Double-click a tile to apply it, or right-click a tile or colour to correct it. Lights stay on the keyboard after you close this app. Unofficial; see About and safety.");
            t.Controls.Add(note, 0, 3);
            t.SetColumnSpan(note, 2);

            settleTimer.Tick += delegate { settleTimer.Stop(); if (instant.Checked) ApplyLights(); };
            frame.Tick += delegate
            {
                DateTime now = DateTime.Now;
                double dt = Math.Min(0.2, (now - lastFrame).TotalSeconds);
                lastFrame = now;
                if (!Visible || WindowState == FormWindowState.Minimized) return;
                effects.Clock += dt;
                effectClock += dt * (0.35 + 0.4 * wantSpeed[effects.Selected]);
                effects.Invalidate();
                preview.Invalidate();
            };
            ShowEffect();
            UpdateLightButtons();
            AddTips();
            firstEdit = edits;
            return t;
        }

        // Read from a real Hydra 10's colour table; the same seven for every effect.
        public static readonly Color[] UsualColours = { Color.FromArgb(255, 0, 0), Color.FromArgb(255, 255, 0), Color.FromArgb(0, 255, 0), Color.FromArgb(0, 255, 255), Color.FromArgb(0, 0, 255), Color.FromArgb(255, 0, 255), Color.FromArgb(255, 255, 255) };
        static readonly string[] Names = { "Red", "Yellow", "Green", "Blue", "Cyan (light blue)", "Magenta", "White", "Orange", "Purple", "Pink" };
        static readonly Color[] NameColours = { Color.Red, Color.Yellow, Color.Lime, Color.Blue, Color.Cyan, Color.Magenta, Color.White, Color.FromArgb(255, 128, 0), Color.FromArgb(128, 0, 255), Color.FromArgb(255, 150, 190) };
        void LoadSwatches()
        {
            for (int i = 0; i < 7; i++) colour.Swatches[i] = UsualColours[i];
            foreach (EffectAlias a in cfg.SwatchColours)
                if (a.Effect >= 0 && a.Effect < 7) try { colour.Swatches[a.Effect] = ColorTranslator.FromHtml(a.Name); } catch (Exception) { }
            colour.Invalidate();
        }

        string ColourName(int i)
        {
            if (i == 7) return "Multicolour";
            Color c = colour.Swatches[i];
            int best = 0, far = int.MaxValue;
            for (int k = 0; k < Names.Length; k++)
            {
                int r = c.R - NameColours[k].R, g = c.G - NameColours[k].G, b = c.B - NameColours[k].B, d = r * r + g * g + b * b;
                if (d < far) { far = d; best = k; }
            }
            return Names[best];
        }

        Color? Tint(int m) { return m == 0 || wantColour[m] == 7 ? (Color?)null : colour.Swatches[wantColour[m]]; }

        // Changes only how the button looks in this app, never the keyboard.
        void EditSwatch(int i)
        {
            using (var d = new ColorDialog { Color = colour.Swatches[i], FullOpen = true })
            {
                if (d.ShowDialog(this) != DialogResult.OK) return;
                cfg.SwatchColours.RemoveAll(delegate(EffectAlias a) { return a.Effect == i; });
                cfg.SwatchColours.Add(new EffectAlias { Effect = i, Name = string.Format("#{0:X2}{1:X2}{2:X2}", d.Color.R, d.Color.G, d.Color.B) });
                Save();
                LoadSwatches();
                effects.Invalidate();
            }
        }

        string EffectName(int i)
        {
            foreach (EffectAlias a in cfg.EffectNames) if (a.Effect == i) return a.Name;
            return LightState.Effects[i];
        }

        void Rename(int i)
        {
            using (var d = new Form { Text = "Rename effect", ClientSize = new Size(360, 110), FormBorderStyle = FormBorderStyle.FixedDialog, MaximizeBox = false, MinimizeBox = false, ShowInTaskbar = false, StartPosition = FormStartPosition.CenterParent, BackColor = Theme.Back, ForeColor = Theme.Text, Font = Font })
            {
                var box = new TextBox { Text = EffectName(i), Left = 16, Top = 16, Width = 328, MaxLength = 30 };
                Button ok = Theme.Btn("Save", true, null), cancel = Theme.Btn("Cancel", false, null);
                ok.DialogResult = DialogResult.OK;
                cancel.DialogResult = DialogResult.Cancel;
                var f = new FlowLayoutPanel { Dock = DockStyle.Bottom, Height = 50, FlowDirection = FlowDirection.RightToLeft, Padding = new Padding(8, 4, 8, 4) };
                f.Controls.Add(cancel);
                f.Controls.Add(ok);
                d.Controls.Add(box);
                d.Controls.Add(f);
                d.AcceptButton = ok;
                d.CancelButton = cancel;
                Theme.Apply(d);
                Theme.DarkTitle(d);
                if (d.ShowDialog(this) != DialogResult.OK) return;
                cfg.EffectNames.RemoveAll(delegate(EffectAlias a) { return a.Effect == i; });
                string name = box.Text.Trim(); // empty puts the original name back
                if (name != "" && name != LightState.Effects[i]) cfg.EffectNames.Add(new EffectAlias { Effect = i, Name = name });
                Save();
                ShowEffect();
            }
        }

        public void SelectEffect(int m)
        {
            if (m == effects.Selected) return;
            effects.Selected = m;
            effectClock = 0;
            ShowEffect();
            Edited();
        }

        void ShowEffect()
        {
            int m = effects.Selected;
            effectName.Text = EffectName(m);
            bright.Value = wantBright[m];
            speed.Value = wantSpeed[m];
            colour.Value = wantColour[m];
            bright.Enabled = speed.Enabled = colour.Enabled = m > 0;
            effects.Invalidate();
        }

        void Edited()
        {
            edits++;
            UpdateLightButtons();
            if (light != null && !busy) Info(Pending ? "Preview only. Not on the keyboard yet." : "This is what the keyboard is set to.", Theme.Muted);
            settleTimer.Stop();
            if (instant.Checked && light != null && Pending) settleTimer.Start(); // waits until you stop moving the slider
        }

        bool Pending
        {
            get
            {
                int m = effects.Selected;
                return light != null && (m != light.Mode || (m > 0 && (wantBright[m] != light.Brightness(m) || wantSpeed[m] != light.Speed(m) || wantColour[m] != light.Colour(m))));
            }
        }

        void Info(string s, Color c) { lightInfo.Text = s; lightInfo.ForeColor = c; }

        void UpdateLightButtons()
        {
            read.Enabled = !busy && cfg.LightingAccepted;
            restore.Enabled = !busy && cfg.LightingAccepted && System.IO.File.Exists(AppFiles.Backup);
            // Never a dead button: when nothing can be applied yet, it offers the step that is missing.
            apply.Text = !cfg.LightingAccepted ? "TURN ON LIGHTING CONTROL" : busy || light != null ? "APPLY TO KEYBOARD" : "TRY AGAIN";
            apply.Enabled = !busy && (light == null || Pending);
            instant.Enabled = cfg.LightingAccepted;
        }

        // Replaced in tests, where nobody is there to answer.
        public Func<bool> AskToTurnOn;

        int firstEdit;
        bool keepChoice;

        // The big button: turns lighting on, reads again after an error, or applies.
        public void MainButton()
        {
            if (light == null) ReadLights(); else ApplyLights();
        }

        void ShowLightingOff()
        {
            light = null;
            effects.Active = -1;
            Info("Preview only. Lighting control is off. Turn it on to change your keyboard.", Theme.Warn);
            UpdateLightButtons();
        }

        // Nothing is sent to the keyboard, not even a read, until this has been accepted.
        bool LightingAllowed()
        {
            if (cfg.LightingAccepted) return true;
            if (!(AskToTurnOn ?? WarnAndAsk)()) return false;
            cfg.LightingAccepted = true;
            Save();
            return true;
        }

        bool WarnAndAsk()
        {
            using (NoticeDialog d = Warning()) return d.ShowDialog(this) == DialogResult.OK;
        }

        public static NoticeDialog Warning()
        {
            return new NoticeDialog("Before you turn on lighting control",
                "This app is unofficial. It changes lights by writing settings to the keyboard, using commands that Portronics has not published.\n\n" +
                "Similar commands have permanently broken some other keyboards that use the same USB ID. This app sends nothing unless the keyboard calls itself \"Hydra 10\". It then reads the settings, saves a backup, and changes nothing unless they look exactly as expected. That lowers the risk but does not remove it.\n\n" +
                "Use it only with a Portronics Hydra 10, connected by USB cable with the switch on the back set to Wired Mode. You use it at your own risk.\n\n" +
                "Key rules, macros and the key tester work without this.", "I understand, turn it on", "Not now");
        }

        public void ReadLights()
        {
            bool turningOn = !cfg.LightingAccepted;
            if (!LightingAllowed()) return;
            keepChoice = turningOn && edits != firstEdit; // do not lose what was picked during the preview
            RunLights("Reading the keyboard...", "This is what the keyboard is set to.", true, delegate
            {
                LightState s = new Lights(Port, Settle).Read();
                AppFiles.KeepFirstBackup(s.Raw); // before anything can be changed
                return s;
            });
        }

        public void ApplyLights()
        {
            settleTimer.Stop();
            if (busy) { applyAgain = true; return; }
            if (!Pending) return;
            int m = effects.Selected, b = wantBright[m], s = wantSpeed[m], c = wantColour[m];
            RunLights("Applying...", "Applied. The keyboard confirmed it.", false, delegate { return new Lights(Port, Settle).Apply(m, b, s, c); });
        }

        void RestoreLights()
        {
            if (MessageBox.Show(this, "Put back the lighting settings that were on the keyboard the first time this app read it?", "Hydra Control", MessageBoxButtons.OKCancel) != DialogResult.OK) return;
            RunLights("Restoring...", "Backup restored.", true, delegate { return new Lights(Port, Settle).Restore(System.IO.File.ReadAllBytes(AppFiles.Backup)); });
        }

        // Runs off the window's thread so the app stays responsive. One job at a time.
        void RunLights(string working, string done, bool reload, Func<LightState> job)
        {
            if (busy || !cfg.LightingAccepted) return;
            busy = true;
            int started = edits;
            bool keep = keepChoice;
            keepChoice = false;
            UpdateLightButtons();
            Info(working, Theme.Text);
            ThreadPool.QueueUserWorkItem(delegate
            {
                LightState result = null;
                string error = null;
                try { result = job(); }
                catch (Exception e) { error = e.Message; }
                Post(delegate
                {
                    busy = false;
                    light = result; // after an error a fresh read is needed before anything can be applied
                    effects.Active = result == null ? -1 : result.Mode;
                    bool again = applyAgain;
                    applyAgain = false;
                    if (error != null)
                    {
                        settleTimer.Stop();
                        Info(error + " Click Try again when ready.", Theme.Warn);
                    }
                    else
                    {
                        bool changedMeanwhile = keep || edits != started;
                        for (int m = 1; m < 21; m++)
                            if (reload && !(changedMeanwhile && m == effects.Selected)) { wantBright[m] = result.Brightness(m); wantSpeed[m] = result.Speed(m); wantColour[m] = result.Colour(m); }
                        if (reload && !changedMeanwhile) effects.Selected = result.Mode;
                        ShowEffect();
                        Info(Pending ? "Preview only. Not on the keyboard yet." : done, Pending ? Theme.Muted : Theme.Accent);
                    }
                    UpdateLightButtons();
                    if (error == null && Pending && (again || (instant.Checked && edits != started))) ApplyLights();
                });
            });
        }

        void AddTips()
        {
            var tips = new ToolTip { InitialDelay = 400, AutoPopDelay = 12000 };
            tips.SetToolTip(colour, "The keyboard's seven built-in colours, or multicolour. Same as Fn + Enter. Some effects may ignore it.");
            tips.SetToolTip(bright, "Each effect remembers its own brightness and speed.");
            tips.SetToolTip(speed, "Each effect remembers its own brightness and speed.");
            tips.SetToolTip(instant, "When on, the keyboard changes shortly after you stop choosing. When off, nothing is sent until you apply.");
            tips.SetToolTip(apply, "Saves the effect, colour, brightness and speed in the keyboard. You can close the app afterwards.");
            tips.SetToolTip(read, "Reads the keyboard's current settings, for example after using Fn shortcuts.");
            tips.SetToolTip(restore, "Puts back the settings from the first time this app read your keyboard.");
        }
    }
}
