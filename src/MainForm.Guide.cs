// Main window: the Keyboard guide and About pages.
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
        static void Section(DataGridView t, string name)
        {
            DataGridViewRow r = t.Rows[t.Rows.Add(name, "")];
            r.DefaultCellStyle.ForeColor = r.DefaultCellStyle.SelectionForeColor = Theme.Accent;
            r.DefaultCellStyle.BackColor = r.DefaultCellStyle.SelectionBackColor = Theme.Back;
            r.DefaultCellStyle.Font = new Font("Segoe UI", 9f, FontStyle.Bold);
            r.DefaultCellStyle.WrapMode = DataGridViewTriState.False;
        }

        static Control MakeGuide()
        {
            DataGridView t = Theme.Grid();
            t.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Press on the keyboard", Width = 300 });
            t.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "What it does", AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill });
            foreach (DataGridViewColumn c in t.Columns) c.SortMode = DataGridViewColumnSortMode.NotSortable;
            Section(t, "LIGHTS");
            t.Rows.Add("Fn + \\", "Next light effect");
            t.Rows.Add("Fn + Enter", "Next colour for the current effect");
            t.Rows.Add("Fn + Up / Down", "Brighter / dimmer");
            t.Rows.Add("Fn + Left / Right", "Change the speed of the effect");
            Section(t, "BATTERY");
            t.Rows[t.Rows.Count - 1].Cells[1].Value = "Light meanings come from online guides and have not been confirmed";
            t.Rows.Add("Space key flashes red", "Battery low, at around 10%. Charge the keyboard");
            t.Rows.Add("Space key is blue", "Charging");
            t.Rows.Add("Space key is green", "Fully charged");
            t.Rows.Add("Battery percentage", "Shown at the top of this app over Bluetooth, if the keyboard reports it. This app cannot read it over the cable or 2.4 GHz receiver");
            t.Rows.Add("Battery care", "Avoid running it flat often. Charge to about 50% before storing it for a long time");
            Section(t, "CONNECTION");
            t.Rows.Add("Switch on the back", "Wired Mode or BT Mode (BT Mode is also used for the 2.4 GHz receiver)");
            t.Rows.Add("Fn + Q / W / E", "Bluetooth device 1 / 2 / 3. Hold 3-5 seconds to pair");
            t.Rows.Add("Fn + R", "2.4 GHz receiver");
            Section(t, "KEYS");
            t.Rows.Add("Fn + 1 ... 0, -, =", "F1 ... F10, F11, F12");
            t.Rows.Add("Fn + Esc", "` and ~");
            t.Rows.Add("Fn + U / I / O", "Print Screen / Scroll Lock / Pause");
            t.Rows.Add("Fn + Home / Del", "Insert / End");
            t.Rows.Add("Fn + P", "Switch between Windows and Mac layout");
            t.Rows.Add("Fn + Win", "Padlock symbol: most likely locks the Windows key");
            t.Rows.Add("Fn + Tab, X, Ctrl, Space", "These keys have extra symbols, but the manual does not explain them");
            Section(t, "SPECIFICATIONS");
            t.Rows.Add("Model", "Portronics Hydra 10, POR-1607, 68 keys, linear red switches");
            t.Rows.Add("Battery", "1000 mAh lithium polymer, USB Type-C");
            t.Rows.Add("Warranty", "1 year from purchase, manufacturing defects");
            t.ClearSelection();
            return Stack(Theme.Note("From Portronics' guide, an online manual, the symbols printed on the keys, and tests on a real Hydra 10. Fn shortcuts work without this app."), t);
        }

        Control MakeAbout()
        {
            DataGridView t = Theme.Grid();
            t.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Topic", Width = 230 });
            t.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Details", AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill });
            foreach (DataGridViewColumn c in t.Columns) c.SortMode = DataGridViewColumnSortMode.NotSortable;
            Section(t, "HYDRA CONTROL " + Application.ProductVersion);
            t.Rows.Add("What it is", "A free, open-source app for the Portronics Hydra 10. It is a community project, not made, supported or endorsed by Portronics.");
            t.Rows.Add("What you need", "64-bit Windows 10 or 11. Lighting control needs the USB cable and the switch on the back set to Wired Mode.");
            Section(t, "QUICK START");
            t.Rows.Add("Set the lights", "Lighting page > Turn on lighting control (once) > choose an effect, colour, brightness and speed > Apply to keyboard. Then you can close the app.");
            t.Rows.Add("Change what a key does", "Keys and macros > Add rule. Rules work only while the app is running. Minimize it to keep it near the clock.");
            t.Rows.Add("Check the keys", "Key tester > press each key.");
            Section(t, "SAFETY");
            t.Rows.Add("Risk to the keyboard", "Changing lights writes to the keyboard with unpublished commands. Similar commands have permanently broken other keyboards with the same USB ID. The risk is lowered by the checks below, but it is not zero.");
            t.Rows.Add("What the app checks", "The keyboard must call itself \"Hydra 10\", its settings must look exactly as expected, and only the effect, colour, brightness and speed can change. It then reads the settings back to confirm.");
            t.Rows.Add("Backup", "Saved the first time the app reads your keyboard. Restore can undo lighting changes, but cannot revive a keyboard that has stopped responding.");
            t.Rows.Add("If something looks wrong", "Stop applying changes, unplug the cable, wait 10 seconds and plug it back in.");
            t.Rows.Add("No writing to the keyboard", "Key rules, macros and the key tester never write to it.");
            Section(t, "PRIVACY");
            t.Rows.Add("Your typing", "Key rules need to see key presses while the app runs. They are never saved or sent anywhere.");
            t.Rows.Add("Internet", "The app has no accounts, tracking or update checks, and does not go online. An Open rule can open a website in your browser.");
            t.Rows.Add("Passwords", "Do not put passwords in a Type text rule. Rules are saved as readable text.");
            Section(t, "FILES");
            t.Rows.Add("Settings and backup", AppFiles.Folder);
            t.Rows.Add("Remove the app", "Restore the backup if you want the old lights back, close the app, then delete HydraControl.exe and the folder above.");
            t.ClearSelection();
            var buttons = new FlowLayoutPanel { AutoSize = true, Dock = DockStyle.Fill, Margin = new Padding(0, 10, 0, 0) };
            buttons.Controls.Add(Theme.Btn("Open settings folder", false, delegate
            {
                try
                {
                    System.IO.Directory.CreateDirectory(AppFiles.Folder);
                    System.Diagnostics.Process.Start("explorer.exe", "\"" + AppFiles.Folder + "\"");
                }
                catch (Exception e) { MessageBox.Show(this, e.Message, "Hydra Control"); }
            }));
            buttons.Controls.Add(Theme.Btn("Turn lighting control off", false, delegate
            {
                if (busy) { MessageBox.Show(this, "The keyboard is being updated. Try again in a moment.", "Hydra Control"); return; }
                cfg.LightingAccepted = false;
                instant.Checked = false;
                Save();
                ShowLightingOff();
                MessageBox.Show(this, "Lighting control is off. The app sends nothing to the keyboard until you turn it on again.", "Hydra Control");
            }));
            return Stack(Theme.Note("Please read the safety section before changing any lights."), t, buttons);
        }
    }
}
