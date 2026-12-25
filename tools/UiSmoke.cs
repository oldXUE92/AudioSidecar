using System;
using System.Windows.Forms;

namespace Sidecar
{
    // Smoke test for the new UI: construct and show MainForm without the tray host.
    internal static class UiSmoke
    {
        [STAThread]
        private static int Main()
        {
            try
            {
                var s = AppSettings.Load();
                Console.WriteLine("settings loaded");
                var f = new MainForm(s);
                Console.WriteLine("ctor OK");
                f.Show();
                Application.DoEvents();
                Console.WriteLine("show OK visible=" + f.Visible + " bounds=" + f.Bounds);
                f.ExitApp();
                Application.DoEvents();
                Console.WriteLine("closed OK");
                return 0;
            }
            catch (Exception ex)
            {
                Console.WriteLine("EXCEPTION: " + ex);
                return 1;
            }
        }
    }
}
