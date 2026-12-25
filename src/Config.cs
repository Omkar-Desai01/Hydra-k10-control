// Saved settings and where they live.
using System;
using System.Collections.Generic;
using System.IO;
using System.Xml.Serialization;

namespace Hydra
{
    public static class AppFiles
    {
        // Per-user folder, so settings and the keyboard backup survive updates. Tests point it elsewhere.
        public static string Folder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "HydraControl");
        public static string Settings { get { return Path.Combine(Folder, "settings.xml"); } }
        public static string Backup { get { return Path.Combine(Folder, "keyboard-backup.bin"); } }

        // Early versions kept these next to the program. Copy them once; never overwrite.
        public static void ImportOldFiles(string programFolder)
        {
            Copy(Path.Combine(programFolder, "hydra-rules.xml"), Settings);
            Copy(Path.Combine(programFolder, "hydra-settings-backup.bin"), Backup);
        }

        static void Copy(string from, string to)
        {
            if (!File.Exists(from) || File.Exists(to)) return;
            Directory.CreateDirectory(Folder);
            File.Copy(from, to);
        }

        // Keeps the very first settings ever read from the keyboard. Throws if it cannot, so nothing gets changed without a backup.
        public static void KeepFirstBackup(byte[] settings)
        {
            if (File.Exists(Backup)) return;
            Directory.CreateDirectory(Folder);
            string tmp = Backup + ".tmp";
            File.WriteAllBytes(tmp, settings);
            File.Move(tmp, Backup);
        }
    }

    public class EffectAlias { public int Effect; public string Name; }

    public class Config
    {
        public bool RulesOn = true;
        public List<Rule> Rules = new List<Rule>();
        public bool LightingAccepted; // the user has read the warning and turned lighting control on
        public bool InstantApply;
        public List<EffectAlias> EffectNames = new List<EffectAlias>();
        public List<EffectAlias> SwatchColours = new List<EffectAlias>(); // Effect = slot, Name = #RRGGBB

        public static Config Load()
        {
            if (!File.Exists(AppFiles.Settings)) return new Config();
            using (var s = File.OpenRead(AppFiles.Settings))
                return (Config)new XmlSerializer(typeof(Config)).Deserialize(s);
        }

        public void Save()
        {
            Directory.CreateDirectory(AppFiles.Folder);
            string tmp = AppFiles.Settings + ".tmp";
            using (var s = File.Create(tmp))
                new XmlSerializer(typeof(Config)).Serialize(s, this);
            if (File.Exists(AppFiles.Settings)) File.Replace(tmp, AppFiles.Settings, null);
            else File.Move(tmp, AppFiles.Settings);
        }
    }
}
