// Lighting for the Hydra 10 over its USB cable.
// Every change starts from the keyboard's own current settings and may alter only the
// effect number and that effect's colour slot and speed/brightness byte. Anything unexpected stops the write.
using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.InteropServices;
using System.Threading;
using Microsoft.Win32.SafeHandles;

namespace Hydra
{
    public interface ILightPort
    {
        byte[] Read();
        void Write(byte[] settings);
    }

    public class LightState
    {
        public const int Length = 1032, ModeAt = 0x15, PerKeyAt = 0x14, MaxMode = 20;
        public readonly byte[] Raw;

        // Names come from OpenRGB's code for a similar keyboard, so some may not match exactly.
        public static readonly string[] Effects = {
            "Off", "Static", "Breathing", "Rainbow", "Flash away", "Raindrops", "Rainbow wheel", "Ripples", "Twinkling stars",
            "Fading shadow", "Snake", "Neon stream", "Reaction", "Sine wave", "Scanning", "Rotating windmill",
            "Colorful waterfall", "Blossoming", "Rotating storm", "Collision", "Perfect"
        };

        public LightState(byte[] raw)
        {
            string p = Problem(raw);
            if (p != null) throw new InvalidDataException("The keyboard's settings are not in the expected format (" + p + "). Nothing was changed.");
            Raw = (byte[])raw.Clone();
        }

        static string Problem(byte[] b)
        {
            if (b == null || b.Length != Length) return "length";
            if (b[0] != 0x06 || b[1] != 0x83 || b[2] != 0xB6 || b[3] != 0) return "header";
            if (b[0x0E] != 0x5A || b[0x0F] != 0xA5 || b[0x10] != 0x03 || b[0x11] != 0x03) return "marker";
            if (b[PerKeyAt] != 0) return "per-key mode";
            if (b[ModeAt] > MaxMode) return "effect number";
            for (int m = 1; m <= MaxMode; m++)
                if ((b[LevelAt(m)] & 15) > 4 || (b[LevelAt(m)] >> 4) > 4) return "level of effect " + m;
            return null;
        }

        // Speed in the high four bits, brightness in the low four bits
        public static int LevelAt(int mode) { return 0x27 + (mode - 1) * 2; }
        // Low three bits: colour slot 0-6, or 7 for multicolour. This is what Fn + Enter steps through.
        public static int ColourAt(int mode) { return 0x26 + (mode - 1) * 2; }
        public int Colour(int mode) { return mode == 0 ? 7 : Raw[ColourAt(mode)] & 7; }
        public int Mode { get { return Raw[ModeAt]; } }
        public int Brightness(int mode) { return mode == 0 ? 0 : Raw[LevelAt(mode)] & 15; }
        public int Speed(int mode) { return mode == 0 ? 0 : Raw[LevelAt(mode)] >> 4; }

        public byte[] Change(int mode, int brightness, int speed, int colour)
        {
            if (mode < 0 || mode > MaxMode || brightness < 0 || brightness > 4 || speed < 0 || speed > 4 || colour < 0 || colour > 7)
                throw new ArgumentOutOfRangeException();
            var b = (byte[])Raw.Clone();
            b[ModeAt] = (byte)mode;
            if (mode > 0)
            {
                b[LevelAt(mode)] = (byte)(speed << 4 | brightness);
                b[ColourAt(mode)] = (byte)(b[ColourAt(mode)] & ~7 | colour); // other bits stay as they are
            }
            return b;
        }
    }

    public class Lights
    {
        readonly ILightPort port;
        readonly int settle;
        public Lights(ILightPort port, int settleMs) { this.port = port; settle = settleMs; }

        public LightState Read() { return new LightState(port.Read()); }

        public LightState Apply(int mode, int brightness, int speed, int colour)
        {
            return Send(Read().Change(mode, brightness, speed, colour));
        }

        public LightState Restore(byte[] backup) { return Send(new LightState(backup).Raw); }

        // Writes only if something differs, then reads back to confirm.
        LightState Send(byte[] wanted)
        {
            new LightState(wanted); // same format checks again on what is about to go out
            LightState now = Read();
            if (Same(now.Raw, wanted)) return now;
            var packet = (byte[])wanted.Clone();
            packet[1] = 0x03; // marks this as a write
            port.Write(packet);
            Thread.Sleep(settle);
            LightState after = Read();
            if (!Same(after.Raw, wanted))
                throw new IOException("The change was sent, but the keyboard reports different settings. Check the lights before trying again.");
            return after;
        }

        static bool Same(byte[] a, byte[] b)
        {
            for (int i = 0; i < a.Length; i++) if (a[i] != b[i]) return false;
            return true;
        }
    }

    public class HidLightPort : ILightPort
    {
        [StructLayout(LayoutKind.Sequential)] struct DID { public int Size; public Guid Class; public int Flags; public IntPtr Reserved; }
        [StructLayout(LayoutKind.Sequential)]
        struct CAPS
        {
            public ushort Usage, UsagePage, In, Out, Feature;
            [MarshalAs(UnmanagedType.ByValArray, SizeConst = 27)] public ushort[] Rest;
        }
        [DllImport("hid.dll")] static extern void HidD_GetHidGuid(out Guid g);
        [DllImport("hid.dll", SetLastError = true)] static extern bool HidD_SetFeature(SafeFileHandle h, byte[] b, int n);
        [DllImport("hid.dll", SetLastError = true)] static extern bool HidD_GetFeature(SafeFileHandle h, byte[] b, int n);
        [DllImport("hid.dll")] static extern bool HidD_GetPreparsedData(SafeFileHandle h, out IntPtr p);
        [DllImport("hid.dll")] static extern bool HidD_FreePreparsedData(IntPtr p);
        [DllImport("hid.dll")] static extern int HidP_GetCaps(IntPtr p, out CAPS c);
        [DllImport("setupapi.dll", CharSet = CharSet.Unicode)] static extern IntPtr SetupDiGetClassDevs(ref Guid g, IntPtr e, IntPtr h, int f);
        [DllImport("setupapi.dll")] static extern bool SetupDiEnumDeviceInterfaces(IntPtr s, IntPtr d, ref Guid g, int i, ref DID o);
        [DllImport("setupapi.dll", CharSet = CharSet.Unicode)] static extern bool SetupDiGetDeviceInterfaceDetail(IntPtr s, ref DID d, IntPtr b, int n, out int need, IntPtr x);
        [DllImport("setupapi.dll")] static extern bool SetupDiDestroyDeviceInfoList(IntPtr s);
        [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        static extern SafeFileHandle CreateFile(string n, uint access, uint share, IntPtr x, uint mode, uint flags, IntPtr t);

        static List<string> Paths()
        {
            var found = new List<string>();
            Guid g;
            HidD_GetHidGuid(out g);
            IntPtr set = SetupDiGetClassDevs(ref g, IntPtr.Zero, IntPtr.Zero, 0x12);
            try
            {
                for (int i = 0; ; i++)
                {
                    var d = new DID();
                    d.Size = Marshal.SizeOf(typeof(DID));
                    if (!SetupDiEnumDeviceInterfaces(set, IntPtr.Zero, ref g, i, ref d)) break;
                    int need;
                    SetupDiGetDeviceInterfaceDetail(set, ref d, IntPtr.Zero, 0, out need, IntPtr.Zero);
                    IntPtr b = Marshal.AllocHGlobal(need);
                    try
                    {
                        Marshal.WriteInt32(b, 8); // structure size on 64-bit Windows
                        if (!SetupDiGetDeviceInterfaceDetail(set, ref d, b, need, out need, IntPtr.Zero)) continue;
                        string path = Marshal.PtrToStringUni(new IntPtr(b.ToInt64() + 4));
                        if (path.ToLowerInvariant().Contains("vid_258a&pid_0049&mi_01")) found.Add(path);
                    }
                    finally { Marshal.FreeHGlobal(b); }
                }
            }
            finally { SetupDiDestroyDeviceInfoList(set); }
            return found;
        }

        static SafeFileHandle Open(int featureLength)
        {
            SafeFileHandle match = null;
            bool stranger = false;
            foreach (string path in Paths())
            {
                using (SafeFileHandle look = CreateFile(path, 0, 3, IntPtr.Zero, 3, 0, IntPtr.Zero))
                {
                    IntPtr p;
                    if (look.IsInvalid || !HidD_GetPreparsedData(look, out p)) continue;
                    CAPS c;
                    HidP_GetCaps(p, out c);
                    HidD_FreePreparsedData(p);
                    if (c.UsagePage != 0xFF00 || c.Feature != featureLength) continue;
                }
                // Other brands use the same USB ID, and commands like these have broken some of them.
                if (!Devices.IsHydraName(Devices.ProductName(path))) { stranger = true; continue; }
                if (match != null) { match.Dispose(); throw new IOException("More than one keyboard with this USB ID is connected. Unplug the other one."); }
                match = CreateFile(path, 0xC0000000, 3, IntPtr.Zero, 3, 0, IntPtr.Zero);
                if (match.IsInvalid) throw new System.ComponentModel.Win32Exception();
            }
            if (match == null && stranger) throw new IOException("The connected keyboard has the same USB ID but does not call itself a Hydra 10. To protect it, nothing was sent.");
            if (match == null) throw new IOException("Hydra 10 not found on the USB cable. Set the switch on the back to Wired Mode and plug the cable in.");
            return match;
        }

        // Opens both channels without sending anything.
        public static void CheckChannels() { Open(6).Dispose(); Open(LightState.Length).Dispose(); }

        public byte[] Read()
        {
            using (SafeFileHandle cmd = Open(6))
            using (SafeFileHandle data = Open(LightState.Length))
            {
                var reply = new byte[LightState.Length];
                reply[0] = 6;
                if (!HidD_SetFeature(cmd, new byte[] { 5, 0x83, 0xB6, 0, 0, 0 }, 6)) throw new System.ComponentModel.Win32Exception();
                if (!HidD_GetFeature(data, reply, reply.Length)) throw new System.ComponentModel.Win32Exception();
                return reply;
            }
        }

        public void Write(byte[] b)
        {
            if (b.Length != LightState.Length || b[0] != 6 || b[1] != 3 || b[2] != 0xB6) throw new InvalidDataException("Refused to send unexpected data.");
            using (SafeFileHandle data = Open(LightState.Length))
                if (!HidD_SetFeature(data, b, b.Length)) throw new System.ComponentModel.Win32Exception();
        }
    }
}
