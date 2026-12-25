// Finds the Hydra 10. The USB IDs are shared by other brands, so its own name must match too.
using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using Microsoft.Win32.SafeHandles;

namespace Hydra
{
    public static class Devices
    {
        [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        static extern SafeFileHandle CreateFile(string n, uint access, uint share, IntPtr x, uint mode, uint flags, IntPtr t);
        [DllImport("hid.dll")] static extern bool HidD_GetProductString(SafeFileHandle h, byte[] b, int n);

        static readonly Dictionary<string, string> names = new Dictionary<string, string>();

        public static bool IsHydraName(string product)
        {
            return product != null && string.Equals(product.Trim(), "Hydra 10", StringComparison.OrdinalIgnoreCase);
        }

        // The name the device gives itself. Read from Windows; sends no command to the keyboard.
        public static string ProductName(string path)
        {
            lock (names)
            {
                string known;
                if (names.TryGetValue(path, out known)) return known;
                using (SafeFileHandle h = CreateFile(path, 0, 3, IntPtr.Zero, 3, 0, IntPtr.Zero))
                {
                    var b = new byte[254];
                    if (h.IsInvalid || !HidD_GetProductString(h, b, b.Length)) return null; // not remembered, so it is tried again
                    return names[path] = Encoding.Unicode.GetString(b).Split('\0')[0];
                }
            }
        }

        public static void Forget() { lock (names) names.Clear(); } // a different keyboard may now be on the same port

        public static string Label(string path)
        {
            string p = (path ?? "").ToUpperInvariant();
            bool cable = p.Contains("VID_258A&PID_0049"), receiver = p.Contains("VID_25A7&PID_FA70");
            if (!(cable || receiver) || !IsHydraName(ProductName(path))) return null;
            return cable ? "Hydra 10 (USB cable)" : "Hydra 10 (2.4 GHz receiver)";
        }

        public static string Path(IntPtr device)
        {
            uint n = 0;
            Native.GetRawInputDeviceInfo(device, 0x20000007, null, ref n);
            if (n == 0) return "";
            var sb = new StringBuilder((int)n + 1);
            Native.GetRawInputDeviceInfo(device, 0x20000007, sb, ref n);
            return sb.ToString();
        }

        public static List<string> Connected()
        {
            var found = new List<string>();
            uint size = (uint)Marshal.SizeOf(typeof(Native.RIDLIST)), n = 0;
            Native.GetRawInputDeviceList(null, ref n, size);
            var list = new Native.RIDLIST[n];
            uint got = Native.GetRawInputDeviceList(list, ref n, size);
            if (got == uint.MaxValue) return found;
            for (int i = 0; i < got; i++)
            {
                string label = Label(Path(list[i].Device));
                if (label != null && !found.Contains(label)) found.Add(label);
            }
            return found;
        }
    }
}
