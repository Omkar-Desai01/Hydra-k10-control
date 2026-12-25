// Low-level keyboard hook: remapping, macros and shortcuts. Never writes to the keyboard hardware.
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;

namespace Hydra
{
    public class Engine : IDisposable
    {
        static readonly int[] ModKeys = { 0xA2, 0xA3, 0xA4, 0xA5, 0xA0, 0xA1, 0x5B, 0x5C };

        volatile Rule[] rules = new Rule[0];
        volatile bool on = true, suspended;
        volatile Action<Combo> capture;
        int pendingModifier;
        readonly bool[] physical = new bool[256]; // modifiers really held by the user, or by a key remapped to one

        // Keys whose press we swallowed. Value: key we are holding in its place, or 0.
        readonly Dictionary<int, int> held = new Dictionary<int, int>();
        readonly BlockingCollection<Rule> queue = new BlockingCollection<Rule>();
        readonly Native.HookProc proc;
        IntPtr hook;
        ApplicationContext context;

        public event Action<string> Failed;
        public event Action PanicPressed;

        public Engine()
        {
            proc = OnKey;
            var ready = new ManualResetEvent(false);
            int error = 0;
            var t = new Thread(delegate()
            {
                context = new ApplicationContext();
                hook = Native.SetWindowsHookEx(13, proc, Native.GetModuleHandle(null), 0);
                if (hook == IntPtr.Zero) error = Marshal.GetLastWin32Error();
                ready.Set();
                if (hook == IntPtr.Zero) return;
                Application.Run(context);
                Native.UnhookWindowsHookEx(hook);
            });
            t.IsBackground = true;
            t.Priority = ThreadPriority.Highest;
            t.SetApartmentState(ApartmentState.STA);
            t.Start();
            ready.WaitOne();
            if (error != 0) throw new System.ComponentModel.Win32Exception(error);

            var worker = new Thread(Work);
            worker.IsBackground = true;
            worker.SetApartmentState(ApartmentState.STA);
            worker.Start();
        }

        public void SetRules(IEnumerable<Rule> r) { rules = new List<Rule>(r).ToArray(); }
        public bool On { get { return on; } set { on = value; } }
        public bool Suspended { get { return suspended; } set { suspended = value; } }

        // The next key combination goes to the callback instead of to Windows. Null cancels.
        public void Capture(Action<Combo> callback) { pendingModifier = 0; capture = callback; }

        public static Mods ModOf(int vk)
        {
            switch (vk)
            {
                case 0xA2: case 0xA3: return Mods.Ctrl;
                case 0xA4: case 0xA5: return Mods.Alt;
                case 0xA0: case 0xA1: return Mods.Shift;
                case 0x5B: case 0x5C: return Mods.Win;
                default: return Mods.None;
            }
        }

        static bool Down(int vk) { return (Native.GetAsyncKeyState(vk) & 0x8000) != 0; }

        static Mods CurrentMods()
        {
            Mods m = Mods.None;
            foreach (int k in ModKeys) if (Down(k)) m |= ModOf(k);
            return m;
        }

        static bool IsPlainRemap(Rule r)
        {
            return r.Kind == ActionKind.PressKeys && r.Trigger.Mods == Mods.None && r.Target.Mods == Mods.None;
        }

        Rule Find(int vk, Mods mods)
        {
            Rule plain = null;
            foreach (Rule r in rules)
            {
                if (!r.Enabled || r.Trigger.Vk != vk) continue;
                if (r.Trigger.Mods == mods) return r;
                if (plain == null && IsPlainRemap(r)) plain = r; // still applies while Shift, Ctrl etc. are held
            }
            return plain;
        }

        IntPtr OnKey(int code, IntPtr w, IntPtr l)
        {
            if (code == 0)
            {
                var k = (Native.KBD)Marshal.PtrToStructure(l, typeof(Native.KBD));
                if ((uint)k.Extra.ToInt64() != Native.Marker && Handle((int)k.Vk, (k.Flags & 0x80) != 0))
                    return new IntPtr(1);
            }
            return Native.CallNextHookEx(hook, code, w, l);
        }

        bool Handle(int vk, bool up)
        {
            if (ModOf(vk) != Mods.None) Volatile.Write(ref physical[vk], !up);
            int replacement;
            if (up)
            {
                if (held.TryGetValue(vk, out replacement))
                {
                    held.Remove(vk);
                    if (replacement != 0)
                    {
                        if (ModOf(replacement) != Mods.None) Volatile.Write(ref physical[replacement], false);
                        Native.Send(Native.Key(replacement, true));
                    }
                    return true;
                }
                Action<Combo> cb = capture;
                if (cb != null && pendingModifier == vk)
                {
                    capture = null; // a modifier tapped on its own
                    cb(new Combo(vk, Mods.None));
                }
                return false;
            }

            Action<Combo> callback = capture;
            if (callback != null)
            {
                if (ModOf(vk) != Mods.None) { pendingModifier = vk; return false; }
                capture = null;
                held[vk] = 0;
                callback(new Combo(vk, CurrentMods()));
                return true;
            }

            bool repeat = held.TryGetValue(vk, out replacement);
            if (repeat && replacement != 0) { Native.Send(Native.Key(replacement, false)); return true; }

            Mods mods = CurrentMods();
            if (vk == 0x08 && mods == (Mods.Ctrl | Mods.Alt | Mods.Shift))
            {
                on = false; // emergency stop
                held[vk] = 0;
                if (PanicPressed != null) PanicPressed();
                return true;
            }

            if (!on || suspended) return repeat;
            Rule r = Find(vk, mods);
            if (r == null) return repeat;

            if (IsPlainRemap(r))
            {
                held[vk] = r.Target.Vk;
                if (ModOf(r.Target.Vk) != Mods.None) Volatile.Write(ref physical[r.Target.Vk], true);
                Native.Send(Native.Key(r.Target.Vk, false));
                return true;
            }
            held[vk] = 0;
            if (r.Kind != ActionKind.Block && (!repeat || r.Kind == ActionKind.PressKeys)) queue.Add(r);
            return true;
        }

        void Work()
        {
            foreach (Rule r in queue.GetConsumingEnumerable())
            {
                try
                {
                    if (r.Kind == ActionKind.Open)
                    {
                        var info = new ProcessStartInfo(r.Text);
                        info.UseShellExecute = true;
                        Process.Start(info);
                    }
                    else
                    {
                        List<int> mods = HeldModKeys();
                        Native.Send(BuildInput(r, mods));
                        // If a modifier was let go while we were sending, restoring it would leave it stuck
                        foreach (int k in mods)
                            if (!Volatile.Read(ref physical[k])) Native.Send(Native.Key(k, true));
                    }
                }
                catch (Exception e)
                {
                    if (Failed != null) Failed(r.Trigger + ": " + e.Message);
                }
            }
        }

        static List<int> HeldModKeys()
        {
            var l = new List<int>();
            foreach (int k in ModKeys) if (Down(k)) l.Add(k);
            return l;
        }

        // Lift the modifiers being held, send the action, then restore them. One batch, so it cannot interleave with typing.
        public static Native.INPUT[] BuildInput(Rule r, List<int> heldMods)
        {
            var o = new List<Native.INPUT>();
            if (heldMods.Count > 0)
            {
                // Unassigned key: stops a lone Alt or Win release from opening a menu
                o.Add(Native.Key(0xE8, false)); o.Add(Native.Key(0xE8, true));
                foreach (int k in heldMods) o.Add(Native.Key(k, true));
            }
            if (r.Kind == ActionKind.TypeText)
            {
                foreach (char c in r.Text.Replace("\r\n", "\n"))
                {
                    if (c == '\n') { o.Add(Native.Key(0x0D, false)); o.Add(Native.Key(0x0D, true)); }
                    else { o.Add(Native.Char(c, false)); o.Add(Native.Char(c, true)); }
                }
            }
            else
            {
                var m = new List<int>();
                if ((r.Target.Mods & Mods.Ctrl) != 0) m.Add(0xA2);
                if ((r.Target.Mods & Mods.Alt) != 0) m.Add(0xA4);
                if ((r.Target.Mods & Mods.Shift) != 0) m.Add(0xA0);
                if ((r.Target.Mods & Mods.Win) != 0) m.Add(0x5B);
                foreach (int k in m) o.Add(Native.Key(k, false));
                o.Add(Native.Key(r.Target.Vk, false)); o.Add(Native.Key(r.Target.Vk, true));
                m.Reverse();
                foreach (int k in m) o.Add(Native.Key(k, true));
            }
            if (heldMods.Count > 0)
            {
                foreach (int k in heldMods) o.Add(Native.Key(k, false));
                o.Add(Native.Key(0xE8, false)); o.Add(Native.Key(0xE8, true));
            }
            return o.ToArray();
        }

        public void Dispose()
        {
            if (context != null) context.ExitThread();
        }
    }
}
