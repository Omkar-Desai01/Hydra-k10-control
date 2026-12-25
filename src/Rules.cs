// Key rules: what to press, and what happens.
using System;
using System.Collections.Generic;
using System.Text;
using System.Windows.Forms;

namespace Hydra
{
    [Flags]
    public enum Mods { None = 0, Ctrl = 1, Alt = 2, Shift = 4, Win = 8 }

    public enum ActionKind { PressKeys, TypeText, Open, Block }

    public class Combo
    {
        public int Vk;
        public Mods Mods;
        public Combo() { }
        public Combo(int vk, Mods mods) { Vk = vk; Mods = mods; }

        public override string ToString()
        {
            if (Vk == 0) return "(not set)";
            var sb = new StringBuilder();
            if ((Mods & Mods.Ctrl) != 0) sb.Append("Ctrl + ");
            if ((Mods & Mods.Alt) != 0) sb.Append("Alt + ");
            if ((Mods & Mods.Shift) != 0) sb.Append("Shift + ");
            if ((Mods & Mods.Win) != 0) sb.Append("Win + ");
            return sb.Append(KeyNames.Get(Vk)).ToString();
        }
    }

    public class Rule
    {
        public bool Enabled = true;
        public Combo Trigger = new Combo();
        public ActionKind Kind = ActionKind.PressKeys;
        public Combo Target = new Combo();
        public string Text = "";

        public string Describe()
        {
            switch (Kind)
            {
                case ActionKind.PressKeys: return "Press " + Target;
                case ActionKind.TypeText: return "Type \"" + Text.Replace("\r", "").Replace("\n", " / ") + "\"";
                case ActionKind.Open: return "Open " + Text;
                default: return "Do nothing (key blocked)";
            }
        }
    }

    public static class KeyNames
    {
        static readonly Dictionary<int, string> Special = new Dictionary<int, string> {
            {0x08,"Backspace"},{0x09,"Tab"},{0x0D,"Enter"},{0x13,"Pause"},{0x14,"Caps Lock"},{0x1B,"Esc"},{0x20,"Space"},
            {0x21,"Page Up"},{0x22,"Page Down"},{0x23,"End"},{0x24,"Home"},{0x25,"Left"},{0x26,"Up"},{0x27,"Right"},{0x28,"Down"},
            {0x2C,"Print Screen"},{0x2D,"Insert"},{0x2E,"Delete"},{0x5B,"Left Win"},{0x5C,"Right Win"},{0x5D,"Menu"},
            {0x90,"Num Lock"},{0x91,"Scroll Lock"},{0xA0,"Left Shift"},{0xA1,"Right Shift"},{0xA2,"Left Ctrl"},{0xA3,"Right Ctrl"},
            {0xA4,"Left Alt"},{0xA5,"Right Alt"},{0xAD,"Mute"},{0xAE,"Volume Down"},{0xAF,"Volume Up"},{0xB0,"Next Track"},
            {0xB1,"Previous Track"},{0xB2,"Stop"},{0xB3,"Play / Pause"},{0xBA,";"},{0xBB,"="},{0xBC,","},{0xBD,"-"},{0xBE,"."},
            {0xBF,"/"},{0xC0,"`"},{0xDB,"["},{0xDC,"\\"},{0xDD,"]"},{0xDE,"'"}
        };

        public static string Get(int vk)
        {
            string s;
            if (Special.TryGetValue(vk, out s)) return s;
            if ((vk >= 0x30 && vk <= 0x39) || (vk >= 0x41 && vk <= 0x5A)) return ((char)vk).ToString();
            return ((Keys)vk).ToString();
        }
    }
}
