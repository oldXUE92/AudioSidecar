using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;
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
            Application.Run(new TrayAppContext());
            return 0;
        }
    }

    // Canonical tray-app host: keeps both the main form and the NotifyIcon alive,
    // and runs the message loop until the form is actually closed.
    internal class TrayAppContext : ApplicationContext
    {
        private readonly NotifyIcon _tray;
        private readonly MainForm _form;

        public TrayAppContext()
        {
            var settings = AppSettings.Load();
            Loc.English = (settings.Language == "en");
            _form = new MainForm(settings);

            _tray = new NotifyIcon();
            _tray.Icon = AppIcon.Create();
            _tray.Text = "Sidecar";
            _tray.Visible = true;
            _tray.ContextMenuStrip = BuildMenu();
            _tray.DoubleClick += delegate { _form.ShowWindow(); };

            _form.SetTray(_tray);
            _form.LanguageChanged += delegate { _tray.ContextMenuStrip = BuildMenu(); };
            _form.FormClosed += delegate
            {
                _tray.Visible = false;
                _tray.Dispose();
                ExitThread();
            };

            // Always show the window: the tray icon is unreliable on systems where a
            // security product blocks Shell_NotifyIcon, so never start hidden.
            _form.Show();

            // Re-assert the tray icon shortly after startup: some security/tray
            // managers can swallow the first Shell_NotifyIcon registration.
            var retry = new Timer();
            retry.Interval = 2000;
            retry.Tick += delegate
            {
                _tray.Visible = false;
                _tray.Visible = true;
                retry.Stop();
                retry.Dispose();
            };
            retry.Start();
        }

        private ContextMenuStrip BuildMenu()
        {
            var menu = new ContextMenuStrip();
            menu.Items.Add(Loc.T("open_settings"), null, delegate { _form.ShowWindow(); });
            menu.Items.Add(Loc.T("switch_now"), null, delegate { _form.SwitchNow(); });
            menu.Items.Add(Loc.T("toggle_mirror"), null, delegate { _form.ToggleMirror(); });
            menu.Items.Add("-");
            menu.Items.Add(Loc.T("exit"), null, delegate { _form.ExitApp(); });
            return menu;
        }
    }

    // Produces a valid tray icon. Prefers the embedded app.ico; falls back to a
    // runtime-drawn icon so the tray entry always has a real handle.
    internal static class AppIcon
    {
        [DllImport("user32.dll")] private static extern bool DestroyIcon(IntPtr hIcon);

        public static Icon Create()
        {
            try
            {
                var asm = System.Reflection.Assembly.GetExecutingAssembly();
                using (var stream = asm.GetManifestResourceStream("app.ico"))
                {
                    if (stream != null && stream.Length > 0)
                        return new Icon(stream);
                }
            }
            catch { }
            return DrawIcon();
        }

        private static Icon DrawIcon()
        {
            var bmp = new Bitmap(16, 16);
            using (var g = Graphics.FromImage(bmp))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.Clear(Color.Transparent);
                using (var b = new SolidBrush(Color.FromArgb(31, 118, 220)))
                    g.FillEllipse(b, 0, 0, 15, 15);
                using (var p = new Pen(Color.White, 2))
                {
                    g.DrawArc(p, 3, 3, 9, 9, 300, 120);
                    g.DrawArc(p, 6, 6, 9, 9, 300, 120);
                }
            }
            IntPtr h = bmp.GetHicon();
            try { return (Icon)Icon.FromHandle(h).Clone(); }
            finally { DestroyIcon(h); }
        }
    }
}
