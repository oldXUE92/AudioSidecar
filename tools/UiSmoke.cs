using System;
using System.Drawing;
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
                var asm = typeof(AppIcon).Assembly;
                Console.WriteLine("resources: " + string.Join(" | ", asm.GetManifestResourceNames()));
                try
                {
                    Icon ic = AppIcon.Create();
                    Console.WriteLine("icon: " + ic.Width + "x" + ic.Height);
                    Bitmap bmp = ic.ToBitmap();
                    Console.WriteLine("bitmap: " + bmp.Width + "x" + bmp.Height);
                    bmp.Save("dist\\icon_test.png");
                }
                catch (Exception iex)
                {
                    Console.WriteLine("icon error: " + iex);
                }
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
