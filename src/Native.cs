// Windows keyboard functions shared by the engine and the window.
using System;
using System.Runtime.InteropServices;
using System.Text;

namespace Hydra
{
    public static class Native
    {
        public const uint Marker = 0x48594452; // tags input we generate, so the hook ignores it
        public const int WM_INPUT = 0xFF, WM_INPUT_DEVICE_CHANGE = 0xFE;

        [StructLayout(LayoutKind.Explicit, Size = 40)]
        public struct INPUT
        {
            [FieldOffset(0)] public int Type;
            [FieldOffset(8)] public ushort Vk;
            [FieldOffset(10)] public ushort Scan;
            [FieldOffset(12)] public uint Flags;
            [FieldOffset(16)] public uint Time;
            [FieldOffset(24)] public IntPtr Extra;
        }

        [StructLayout(LayoutKind.Sequential)]
        public struct KBD { public uint Vk, Scan, Flags, Time; public IntPtr Extra; }

        [StructLayout(LayoutKind.Sequential)]
        public struct RIDLIST { public IntPtr Device; public uint Type; }

        [StructLayout(LayoutKind.Sequential)]
        public struct RID { public ushort UsagePage, Usage; public uint Flags; public IntPtr Hwnd; }

        public delegate IntPtr HookProc(int code, IntPtr w, IntPtr l);

        [DllImport("user32.dll", SetLastError = true)] public static extern IntPtr SetWindowsHookEx(int id, HookProc p, IntPtr mod, uint thread);
        [DllImport("user32.dll")] public static extern bool UnhookWindowsHookEx(IntPtr h);
        [DllImport("user32.dll")] public static extern IntPtr CallNextHookEx(IntPtr h, int c, IntPtr w, IntPtr l);
        [DllImport("kernel32.dll", CharSet = CharSet.Unicode)] public static extern IntPtr GetModuleHandle(string n);
        [DllImport("user32.dll", SetLastError = true)] public static extern uint SendInput(uint n, INPUT[] i, int size);
        [DllImport("user32.dll")] public static extern short GetAsyncKeyState(int vk);
        [DllImport("user32.dll")] public static extern uint MapVirtualKey(uint code, uint type);
        [DllImport("user32.dll")] public static extern bool SetProcessDPIAware();
        [DllImport("user32.dll")] public static extern IntPtr GetForegroundWindow();
        [DllImport("user32.dll", SetLastError = true)] public static extern uint GetRawInputDeviceList([Out] RIDLIST[] l, ref uint n, uint size);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] public static extern uint GetRawInputDeviceInfo(IntPtr d, uint cmd, StringBuilder s, ref uint n);
        [DllImport("user32.dll", SetLastError = true)] public static extern bool RegisterRawInputDevices(RID[] d, uint n, uint size);
        [DllImport("user32.dll")] public static extern uint GetRawInputData(IntPtr h, uint cmd, byte[] b, ref uint size, uint header);

        public static INPUT Key(int vk, bool up)
        {
            uint sc = MapVirtualKey((uint)vk, 4); // VK to scan code, including the E0 prefix
            var i = new INPUT();
            i.Type = 1;
            i.Vk = (ushort)vk;
            i.Scan = (ushort)(sc & 0xFF);
            i.Flags = (up ? 2u : 0u) | ((sc & 0xFF00) != 0 ? 1u : 0u);
            i.Extra = new IntPtr(Marker);
            return i;
        }

        public static INPUT Char(char c, bool up)
        {
            var i = new INPUT();
            i.Type = 1;
            i.Scan = c;
            i.Flags = 4u | (up ? 2u : 0u);
            i.Extra = new IntPtr(Marker);
            return i;
        }

        public static void Send(params INPUT[] list)
        {
            SendInput((uint)list.Length, list, Marshal.SizeOf(typeof(INPUT)));
        }
    }
}
