// Self-test. Uses F13-F24, which no physical key here sends, so it does not disturb typing.
using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;

namespace Hydra
{
    static class Test
    {
        static readonly List<string> log = new List<string>();
        static int failures;

        static void Check(string name, string expected)
        {
            Pump(250);
            string got = string.Join(" ", log.ToArray());
            log.Clear();
            bool ok = got == expected;
            if (!ok) failures++;
            Console.WriteLine((ok ? "PASS " : "FAIL ") + name + (ok ? "" : "  expected [" + expected + "] got [" + got + "]"));
        }

        static void Pump(int ms)
        {
            DateTime end = DateTime.Now.AddMilliseconds(ms);
            while (DateTime.Now < end) { Application.DoEvents(); Thread.Sleep(5); }
        }

        static void Key(int vk, bool up)
        {
            var i = Native.Key(vk, up);
            i.Extra = IntPtr.Zero; // looks like ordinary input to the engine
            Native.Send(i);
            Pump(20);
        }

        static void Tap(int vk) { Key(vk, false); Key(vk, true); }

        static Control Find(Control root, string text)
        {
            foreach (Control c in root.Controls)
            {
                if (c.Text == text && (c is Button || c is Label)) return c;
                Control r = Find(c, text);
                if (r != null) return r;
            }
            return null;
        }

        static void Shot(Form f, string path)
        {
            f.StartPosition = FormStartPosition.Manual;
            f.Location = new Point(-4000, -4000);
            f.Show();
            Pump(400);
            using (var b = new Bitmap(f.Width, f.Height)) { f.DrawToBitmap(b, new Rectangle(Point.Empty, f.Size));
                // Only the inside of the window: Windows draws an outdated frame here
                Point o = f.PointToScreen(Point.Empty);
                using (var inside = b.Clone(new Rectangle(o.X - f.Left, o.Y - f.Top, f.ClientSize.Width, f.ClientSize.Height), b.PixelFormat)) inside.Save(path);
            }
        }

        // Simulated keyboard: replies like the real one and records every write.
        class FakePort : ILightPort
        {
            public byte[] Mem; public List<byte[]> Writes = new List<byte[]>(); public bool Ignore;
            public int Reads;
            public byte[] Read() { Reads++; return (byte[])Mem.Clone(); }
            public void Write(byte[] b) { Writes.Add((byte[])b.Clone()); if (Ignore) return; Mem = (byte[])b.Clone(); Mem[1] = 0x83; }
        }

        static void Is(string name, bool ok) { if (!ok) failures++; Console.WriteLine((ok ? "PASS " : "FAIL ") + name); }
        static bool Throws(Action a) { try { a(); return false; } catch (Exception) { return true; } }
        static string Diff(byte[] a, byte[] b)
        {
            var l = new List<string>();
            for (int i = 0; i < a.Length; i++) if (a[i] != b[i]) l.Add(i.ToString("X2") + "=" + b[i].ToString("X2"));
            return string.Join(" ", l.ToArray());
        }

        static FakePort LightTests(string backup)
        {
            byte[] orig = File.ReadAllBytes(backup);
            var f = new FakePort { Mem = (byte[])orig.Clone() };
            var l = new Lights(f, 0);
            LightState s = l.Read();
            Is("lights: read decodes backup", s.Mode == 16 && s.Brightness(16) == 4 && s.Speed(16) == 4 && f.Writes.Count == 0);
            l.Apply(16, 2, 4, 7);
            Is("lights: same bytes as the write that worked", f.Writes.Count == 1 && Diff(orig, f.Writes[0]) == "01=03 45=42");
            l.Apply(16, 2, 4, 7);
            Is("lights: no write when nothing changes", f.Writes.Count == 1);
            l.Restore(orig);
            Is("lights: restore returns the original", Diff(orig, f.Mem) == "");
            bool only = true;
            for (int m = 0; m <= 20; m++) for (int b = 0; b <= 4; b++) for (int v = 0; v <= 4; v++) for (int k = 0; k <= 7; k++)
            {
                byte[] c = new LightState(orig).Change(m, b, v, k);
                for (int i = 0; i < c.Length; i++) if (c[i] != orig[i] && i != 0x15 && !(m > 0 && (i == LightState.LevelAt(m) || i == LightState.ColourAt(m)))) only = false;
            }
            byte[] fn = (byte[])orig.Clone();
            fn[0x15] = 4; fn[0x2C] = 0; // what Fn + Enter did on the real keyboard
            Is("lights: colour 0 on Flash away matches Fn + Enter", Diff(fn, new LightState(orig).Change(4, 4, 4, 0)) == "");
            Is("lights: every choice touches only effect, colour and level", only);
            Is("lights: out of range refused", Throws(delegate { l.Apply(21, 1, 1, 1); }) && Throws(delegate { l.Apply(1, 5, 1, 1); }) && Throws(delegate { l.Apply(1, 1, 1, 8); }));
            int n = f.Writes.Count;
            byte[] good = f.Mem;
            foreach (int at in new[] { 1, 2, 0x0E, 0x14, 0x45 })
            {
                f.Mem = (byte[])good.Clone(); f.Mem[at] = 0x77;
                if (!Throws(delegate { l.Apply(3, 2, 2, 2); })) failures++;
            }
            Is("lights: unexpected format blocks the write", f.Writes.Count == n);
            f.Mem = good; f.Ignore = true;
            Is("lights: unconfirmed write is reported", Throws(delegate { l.Apply(3, 1, 1, 1); }));
            f.Ignore = false;
            BluetoothState bt = BluetoothState.Read();
            Is("battery: Bluetooth check runs (connected " + bt.Connected + ", battery " + bt.Battery + ")", bt.Connected || bt.Battery == -1);
            byte[] table = File.ReadAllBytes(Path.Combine(Path.GetDirectoryName(backup), "colours.bin"));
            bool match = true;
            for (int m = 1; m <= 20; m++) for (int k = 0; k < 7; k++)
            {
                int o = 8 + m * 21 + k * 3;
                Color c = MainForm.UsualColours[k];
                if (table[o] != c.R || table[o + 1] != c.G || table[o + 2] != c.B) match = false;
            }
            Is("colours: app matches the keyboard's own table for all 20 effects", match);
            Is("name check: only a Hydra 10 is accepted", Devices.IsHydraName("Hydra 10") && !Devices.IsHydraName("Gaming Keyboard") && !Devices.IsHydraName("Hydra 100") && !Devices.IsHydraName("") && !Devices.IsHydraName(null));
            if (Devices.Connected().Contains("Hydra 10 (USB cable)"))
            {
                HidLightPort.CheckChannels();
                Is("lights: real channels found and opened, nothing sent", true);
            }
            else Console.WriteLine("SKIP real keyboard channels (no Hydra 10 on a USB cable)");
            return f;
        }

        static void Walk(Control root, Action<Control> f) { foreach (Control c in root.Controls) { f(c); Walk(c, f); } }

        static int LightingPart(string dir, string backup)
        {
            FakePort fake = LightTests(backup);
            using (var e = new Engine())
            {
                var demo = new Config();
                demo.Rules.Add(new Rule { Trigger = new Combo(0x14, Mods.None), Target = new Combo(0xA2, Mods.None) });
                demo.Rules.Add(new Rule { Trigger = new Combo(0x4D, Mods.Ctrl | Mods.Alt), Kind = ActionKind.Open, Text = "https://www.wikipedia.org" });
                demo.Rules.Add(new Rule { Trigger = new Combo(0x53, Mods.Ctrl | Mods.Alt), Kind = ActionKind.TypeText, Text = "Kind regards" });
                e.SetRules(new Rule[0]);
                fake.Mem = File.ReadAllBytes(backup);
                fake.Writes.Clear();
                Is("backup: none before the first read", !File.Exists(AppFiles.Backup));
                using (var m = new MainForm(demo, e) { Port = fake, Settle = 50, AskToTurnOn = delegate { return false; } })
                {
                    e.SetRules(new Rule[0]);
                    fake.Reads = 0;
                    Shot(m, Path.Combine(dir, "ui-off.png"));
                    m.SelectEffect(6); m.ApplyLights(); m.ReadLights(); Pump(500);
                    Is("consent: nothing at all is sent until lighting is turned on", fake.Reads == 0 && fake.Writes.Count == 0 && !File.Exists(AppFiles.Backup));
                    Control big = Find(m, "TURN ON LIGHTING CONTROL");
                    Is("off: the big button is clickable and says what to do", big != null && big.Enabled);
                    m.MainButton(); Pump(200);
                    Is("off: saying no sends nothing", fake.Reads == 0 && big.Text == "TURN ON LIGHTING CONTROL");
                    m.AskToTurnOn = delegate { return true; };
                    m.MainButton(); Pump(500);
                    Is("consent: turning it on reads and is remembered", fake.Reads == 1 && fake.Writes.Count == 0 && Config.Load().LightingAccepted);
                    Is("on: the effect picked in the preview is kept, ready to apply", big.Text == "APPLY TO KEYBOARD" && big.Enabled);
                    m.MainButton(); Pump(500);
                    Is("on: the same button then applies it once", fake.Writes.Count == 1 && fake.Mem[0x15] == 6);
                    fake.Mem = File.ReadAllBytes(backup);
                    fake.Writes.Clear();
                    Is("backup: made at the first read", File.Exists(AppFiles.Backup) && Diff(File.ReadAllBytes(backup), File.ReadAllBytes(AppFiles.Backup)) == "");
                }
                using (var m = new MainForm(demo, e) { Port = fake, Settle = 50 })
                {
                    e.SetRules(new Rule[0]); // pictures only, never live
                    Shot(m, Path.Combine(dir, "ui-lighting.png"));
                    Pump(300);
                    Is("UI: opening the app only reads", fake.Writes.Count == 0);
                    m.SelectEffect(6); m.SelectEffect(13); Pump(900);
                    Is("UI: choosing a tile is preview only", fake.Writes.Count == 0);
                    Shot(m, Path.Combine(dir, "ui-lighting2.png"));
                    m.ApplyLights(); Pump(500);
                    Is("UI: Apply writes the chosen effect once", fake.Writes.Count == 1 && fake.Mem[0x15] == 13);
                    m.ApplyLights(); Pump(300);
                    Is("UI: Apply again without changes writes nothing", fake.Writes.Count == 1);

                    LevelSlider b = null; Switch inst = null;
                    Walk(m, delegate(Control c) { if (c is LevelSlider && c.Text == "Brightness") b = (LevelSlider)c; if (c is Switch && c.Text.StartsWith("Apply as")) inst = (Switch)c; });
                    int was = b.Value;
                    b.Pick(1); m.ApplyLights(); Pump(500);
                    Is("UI: brightness slider reaches the keyboard", fake.Writes.Count == 2 && (fake.Mem[LightState.LevelAt(13)] & 15) == 1);
                    inst.Checked = true; Pump(800);
                    Is("UI: turning on instant apply alone writes nothing", fake.Writes.Count == 2);
                    b.Pick(2); Pump(100); b.Pick(3); Pump(100); b.Pick(4); Pump(1300);
                    Is("UI: dragging with instant apply writes once", fake.Writes.Count == 3 && (fake.Mem[LightState.LevelAt(13)] & 15) == 4);
                    ColourPicker cp = null;
                    Walk(m, delegate(Control c) { if (c is ColourPicker) cp = (ColourPicker)c; });
                    byte[] beforeColour = (byte[])fake.Mem.Clone();
                    cp.Pick(2); Pump(1300);
                    Is("UI: colour button changes only the colour", fake.Writes.Count == 4 && Diff(beforeColour, fake.Mem) == LightState.ColourAt(13).ToString("X2") + "=02");
                    Shot(m, Path.Combine(dir, "ui-colour.png"));
                    fake.Writes.RemoveAt(0);
                    m.Settle = 600;
                    m.SelectEffect(3); Pump(750); m.SelectEffect(8); Pump(2600);
                    Is("UI: choice made while applying is applied next", fake.Writes.Count == 5 && fake.Mem[0x15] == 8);
                    m.Settle = 50;
                    byte[] good = fake.Mem;
                    fake.Mem = (byte[])good.Clone(); fake.Mem[2] = 0x55;
                    m.SelectEffect(5); Pump(1300); m.SelectEffect(9); Pump(1300);
                    Is("UI: after an error nothing more is written", fake.Writes.Count == 5);
                    Shot(m, Path.Combine(dir, "ui-error.png"));
                    fake.Mem = good; m.ReadLights(); Pump(400);
                    m.SelectEffect(0); Pump(1300);
                    Is("UI: works again after Refresh, and Off works", fake.Writes.Count == 6 && fake.Mem[0x15] == 0);
                    m.Page = 1; Shot(m, Path.Combine(dir, "ui-keys.png"));
                    m.Page = 2; Shot(m, Path.Combine(dir, "ui-tester.png"));
                    m.Page = 3; Shot(m, Path.Combine(dir, "ui-guide.png"));
                    m.Page = 4; Shot(m, Path.Combine(dir, "ui-about.png"));
                    Is("backup: later changes never replace the first one", Diff(File.ReadAllBytes(backup), File.ReadAllBytes(AppFiles.Backup)) == "");
                    m.Page = 0; m.Size = m.MinimumSize; m.SelectEffect(16); Pump(200); Shot(m, Path.Combine(dir, "ui-small.png"));
                }
                using (NoticeDialog d = MainForm.Warning()) Shot(d, Path.Combine(dir, "ui-warning.png"));
                using (var d = new RuleDialog(demo.Rules[0], e)) Shot(d, Path.Combine(dir, "ui-dialog1.png"));
                string old = Path.Combine(dir, "old-version");
                Directory.CreateDirectory(old);
                File.WriteAllText(Path.Combine(old, "hydra-settings-backup.bin"), "older");
                AppFiles.ImportOldFiles(old);
                Is("import: never overwrites an existing backup", new FileInfo(AppFiles.Backup).Length == LightState.Length);
                File.Delete(AppFiles.Backup);
                AppFiles.ImportOldFiles(old);
                Is("import: brings over a backup from an early version", File.ReadAllText(AppFiles.Backup) == "older");
                using (var d = new RuleDialog(demo.Rules[1], e)) Shot(d, Path.Combine(dir, "ui-dialog2.png"));
            }
            return Done();
        }

        // No observer hook here: it would slow the engine's own events and give false alarms.
        static int StressPart()
        {
            int stuck = 0;
            using (var e = new Engine())
            {
                e.SetRules(new[] { new Rule { Trigger = new Combo(0x81, Mods.Shift), Target = new Combo(0x85, Mods.None) } });
                for (int n = 0; n < 200; n++)
                {
                    var q = new[] { Native.Key(0xA0, false), Native.Key(0x81, false), Native.Key(0x81, true), Native.Key(0xA0, true) };
                    for (int i = 0; i < 4; i++) q[i].Extra = IntPtr.Zero;
                    Native.Send(q[0], q[1], q[2]);
                    Thread.SpinWait(n * 300); // release Shift at a different moment each time
                    Native.Send(q[3]);
                    Pump(30);
                    if ((Native.GetAsyncKeyState(0xA0) & 0x8000) != 0) { stuck++; Native.Send(q[3]); Pump(10); }
                }
            }
            Is("Shift never sticks in 200 fast shortcuts (stuck " + stuck + ")", stuck == 0);
            return Done();
        }

        static int Done()
        {
            Console.WriteLine(failures == 0 ? "ALL PASSED" : failures + " FAILED");
            return failures;
        }

        static bool ModifierDown()
        {
            foreach (int k in new[] { 0xA0, 0xA1, 0xA2, 0xA3, 0xA4, 0xA5, 0x5B, 0x5C }) if ((Native.GetAsyncKeyState(k) & 0x8000) != 0) return true;
            return false;
        }

        [STAThread]        static int Main(string[] a)
        {
            string dir = a[0];
            AppFiles.Folder = Path.Combine(dir, "data-" + a[2]); // never the user's real settings
            if (Directory.Exists(AppFiles.Folder)) Directory.Delete(AppFiles.Folder, true);
            Native.SetProcessDPIAware();
            Application.EnableVisualStyles();
            Console.WriteLine("Detected: " + string.Join(", ", Devices.Connected().ToArray()));

            AppDomain.CurrentDomain.UnhandledException += delegate(object o, UnhandledExceptionEventArgs x) { Console.WriteLine("CRASH " + x.ExceptionObject); };
            if (a[2] == "core") { LightTests(a[1]); return Done(); }
            if (a[2] == "ui") return LightingPart(dir, a[1]);
            for (int i = 0; i < 100 && ModifierDown(); i++) Pump(100);
            if (ModifierDown()) { Console.WriteLine("A modifier key is being held; cannot test."); return 99; }
            if (a[2] == "stress") return StressPart();
            // Installed before the engine, so it sees only what the engine lets through.
            IntPtr h = IntPtr.Zero;
            Native.HookProc p = delegate(int c, IntPtr w, IntPtr l)
            {
                var k = (Native.KBD)Marshal.PtrToStructure(l, typeof(Native.KBD));
                if (c == 0 && k.Vk >= 0x7C && k.Vk <= 0x87) log.Add(((Keys)k.Vk) + ((k.Flags & 0x80) != 0 ? "-up" : "-dn"));
                return Native.CallNextHookEx(h, c, w, l);
            };
            h = Native.SetWindowsHookEx(13, p, Native.GetModuleHandle(null), 0);

            string marker = Path.Combine(dir, "opened.txt"), cmd = Path.Combine(dir, "open-test.cmd");
            File.Delete(marker);
            File.WriteAllText(cmd, "@echo ok> \"" + marker + "\"\r\n");

            var cfg = new Config();
            cfg.Rules.Add(new Rule { Trigger = new Combo(0x83, Mods.None), Target = new Combo(0x84, Mods.None) });            // F20 -> F21
            cfg.Rules.Add(new Rule { Trigger = new Combo(0x82, Mods.None), Kind = ActionKind.Block });                        // F19 blocked
            cfg.Rules.Add(new Rule { Trigger = new Combo(0x81, Mods.Shift), Target = new Combo(0x85, Mods.None) });           // Shift+F18 -> F22
            cfg.Rules.Add(new Rule { Trigger = new Combo(0x80, Mods.None), Kind = ActionKind.Open, Text = cmd });             // F17 opens
            cfg.Rules.Add(new Rule { Trigger = new Combo(0x7F, Mods.None), Kind = ActionKind.TypeText, Text = "Hi \u20B9 5" }); // F16 types
            cfg.Rules.Add(new Rule { Trigger = new Combo(0x7D, Mods.None), Target = new Combo(0x7E, Mods.None), Enabled = false });

            using (var e = new Engine())
            {
                e.SetRules(cfg.Rules);
                Tap(0x83); Check("remap holds and releases", "F21-dn F21-up");
                Key(0x83, false); Key(0x83, false); Key(0x83, true); Check("remap auto-repeats", "F21-dn F21-dn F21-up");
                Tap(0x82); Check("blocked key", "");
                Tap(0x81); Check("shortcut needs its modifier", "F18-dn F18-up");
                Key(0xA0, false); Tap(0x81); Key(0xA0, true); Check("shortcut with modifier", "F22-dn F22-up");
                bool shift = (Native.GetAsyncKeyState(0xA0) & 0x8000) != 0;
                if (shift) failures++;
                Console.WriteLine((shift ? "FAIL" : "PASS") + " Shift is not left stuck");
                Tap(0x7D); Check("disabled rule is ignored", "F14-dn F14-up");
                e.On = false; Tap(0x83); Check("master switch off", "F20-dn F20-up"); e.On = true;
                Key(0x83, false); e.On = false; Key(0x83, true); Check("turning off mid-press releases the key", "F21-dn F21-up"); e.On = true;

                Combo got = null;
                e.Capture(delegate(Combo c) { got = c; });
                Tap(0x86); Check("capture swallows the key", "");
                bool cap = got != null && got.Vk == 0x86;
                if (!cap) failures++;
                Console.WriteLine((cap ? "PASS" : "FAIL") + " capture returns the key");

                Tap(0x80); Pump(2500);
                bool opened = File.Exists(marker);
                if (!opened) failures++;
                Console.WriteLine((opened ? "PASS" : "FAIL") + " open action");
                log.Clear();

                using (var f = new Form { TopMost = true, Text = "Hydra self-test" })
                {
                    var box = new TextBox { Dock = DockStyle.Fill };
                    f.Controls.Add(box);
                    f.Show(); f.Activate(); box.Focus(); Pump(300);
                    if (Native.GetForegroundWindow() == f.Handle)
                    {
                        Tap(0x7F); Pump(300);
                        bool ok = box.Text == "Hi \u20B9 5";
                        if (!ok) failures++;
                        Console.WriteLine((ok ? "PASS" : "FAIL") + " type text");
                    }
                    else Console.WriteLine("SKIP type text (test window could not take focus)");
                }

                cfg.RulesOn = false;
                cfg.Save();
                Config back = Config.Load();
                bool same = back.Rules.Count == 6 && !back.RulesOn && back.Rules[4].Text == "Hi \u20B9 5" && back.Rules[2].Trigger.Mods == Mods.Shift;
                if (!same) failures++;
                Console.WriteLine((same ? "PASS" : "FAIL") + " save and load");

            }
            Native.UnhookWindowsHookEx(h);
            GC.KeepAlive(p); // Windows calls this delegate; without this it can be collected mid-test
            Console.WriteLine(failures == 0 ? "ALL PASSED" : failures + " FAILED");
            return failures;
        }
    }
}
