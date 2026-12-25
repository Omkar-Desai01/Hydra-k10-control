// Asks Windows whether the Hydra 10 is connected over Bluetooth and what battery level it reports.
// Windows gets this from the standard Bluetooth battery service; nothing is sent to the keyboard here.
using System;
using System.Runtime.InteropServices;
using System.Text;

namespace Hydra
{
    public class BluetoothState
    {
        public bool Connected;
        public int Battery = -1; // percent, or -1 when not reported

        [StructLayout(LayoutKind.Sequential)] struct DevInfo { public int Size; public Guid Class; public uint Inst; public IntPtr Reserved; }
        [StructLayout(LayoutKind.Sequential)] struct PropKey { public Guid Fmt; public uint Pid; }
        [DllImport("setupapi.dll", CharSet = CharSet.Unicode)] static extern IntPtr SetupDiGetClassDevs(IntPtr g, string enumerator, IntPtr h, int f);
        [DllImport("setupapi.dll")] static extern bool SetupDiEnumDeviceInfo(IntPtr s, int i, ref DevInfo d);
        [DllImport("setupapi.dll")] static extern bool SetupDiDestroyDeviceInfoList(IntPtr s);
        [DllImport("setupapi.dll", CharSet = CharSet.Unicode)]
        static extern bool SetupDiGetDevicePropertyW(IntPtr s, ref DevInfo d, ref PropKey k, out uint type, byte[] b, int n, out int need, int flags);

        static readonly PropKey Name = new PropKey { Fmt = new Guid("a45c254e-df1c-4efd-8020-67d146a850e0"), Pid = 14 };
        static readonly PropKey Battery2 = new PropKey { Fmt = new Guid("104ea319-6ee2-4701-bd47-8ddbf425bbe5"), Pid = 2 };
        static readonly PropKey IsConnected = new PropKey { Fmt = new Guid("83da6326-97a6-4088-9453-a1923f573b29"), Pid = 15 };

        static byte[] Prop(IntPtr set, ref DevInfo d, PropKey k)
        {
            var b = new byte[512];
            uint type;
            int need;
            if (!SetupDiGetDevicePropertyW(set, ref d, ref k, out type, b, b.Length, out need, 0) || need <= 0 || need > b.Length) return null;
            Array.Resize(ref b, need);
            return b;
        }

        public static BluetoothState Read()
        {
            var r = new BluetoothState();
            foreach (string bus in new[] { "BTHLE", "BTHENUM" })
            {
                IntPtr set = SetupDiGetClassDevs(IntPtr.Zero, bus, IntPtr.Zero, 6); // present, all classes
                if (set == new IntPtr(-1)) continue;
                try
                {
                    for (int i = 0; ; i++)
                    {
                        var d = new DevInfo();
                        d.Size = Marshal.SizeOf(typeof(DevInfo));
                        if (!SetupDiEnumDeviceInfo(set, i, ref d)) break;
                        byte[] n = Prop(set, ref d, Name);
                        if (n == null || Encoding.Unicode.GetString(n).IndexOf("Hydra 10", StringComparison.OrdinalIgnoreCase) < 0) continue;
                        byte[] c = Prop(set, ref d, IsConnected), b = Prop(set, ref d, Battery2);
                        if (c != null && c[0] != 0) r.Connected = true;
                        if (b != null && b[0] <= 100) r.Battery = b[0];
                    }
                }
                finally { SetupDiDestroyDeviceInfoList(set); }
            }
            if (!r.Connected) r.Battery = -1; // an old reading would mislead
            return r;
        }
    }
}
