using System;
using System.Drawing;
using System.Windows.Forms;

namespace Sidecar
{
    internal static class Program
    {
        [STAThread]
        private static int Main()
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);

            var settings = AppSettings.Load();
            var form = new MainForm(settings);

            var tray = new NotifyIcon();
            tray.Icon = LoadAppIcon();
            tray.Text = "Sidecar";
            tray.Visible = true;

            var menu = new ContextMenuStrip();
            menu.Items.Add("打开设置", null, delegate { form.ShowWindow(); });
            menu.Items.Add("立即切换", null, delegate { form.SwitchNow(); });
            menu.Items.Add("开关镜像", null, delegate { form.ToggleMirror(); });
            menu.Items.Add("-");
            menu.Items.Add("退出", null, delegate { form.ExitApp(); });
            tray.ContextMenuStrip = menu;
            tray.DoubleClick += delegate { form.ShowWindow(); };

            form.SetTray(tray);
            form.FormClosed += delegate { tray.Visible = false; tray.Dispose(); };

            // First run (no devices configured): show the window, otherwise start in tray.
            if (settings.SwitchDeviceIds.Count == 0)
                form.Show();

            Application.Run(form);
            return 0;
        }

        private static Icon LoadAppIcon()
        {
            try
            {
                var asm = System.Reflection.Assembly.GetExecutingAssembly();
                using (var stream = asm.GetManifestResourceStream("app.ico"))
                {
                    if (stream != null) return new Icon(stream);
                }
            }
            catch { }
            return SystemIcons.Application;
        }
    }
}
