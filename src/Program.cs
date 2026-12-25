// Starts the app. Only one copy runs at a time.
using System;
using System.Threading;
using System.Windows.Forms;

namespace Hydra
{
    public static class Program
    {
        [STAThread]
        public static void Main()
        {
            bool first;
            using (new Mutex(true, "HydraControl.SingleInstance", out first))
            {
                if (!first)
                {
                    MessageBox.Show("Hydra Control is already running. Look for its icon near the clock.", "Hydra Control");
                    return;
                }
                Native.SetProcessDPIAware();
                Application.EnableVisualStyles();
                Application.SetCompatibleTextRenderingDefault(false);
                Config cfg;
                try { AppFiles.ImportOldFiles(AppDomain.CurrentDomain.BaseDirectory); cfg = Config.Load(); }
                catch (Exception e)
                {
                    MessageBox.Show("Your saved rules could not be read, so nothing was changed.\n\n" + AppFiles.Settings + "\n" + e.Message, "Hydra Control");
                    return;
                }
                using (var engine = new Engine())
                using (var form = new MainForm(cfg, engine))
                    Application.Run(form);
            }
        }
    }
}
