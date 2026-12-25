using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;

namespace Sidecar
{
    internal static class Program
    {
        private static Mutex _singleInstance;
        private const string MutexName = "Local\\AudioSidecar.SingleInstance";

        // Registered window message used by a second launch to ask the running
        // instance to bring its window to the front.
        private static readonly uint ShowWindowMsg = RegisterWindowMessage("AudioSidecar.ShowWindow");

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        private static extern uint RegisterWindowMessage(string lpString);

        [DllImport("user32.dll")]
        private static extern bool PostMessage(IntPtr hWnd, uint msg, IntPtr wParam, IntPtr lParam);

        public static uint ShowWindowMessage { get { return ShowWindowMsg; } }

        [STAThread]
        private static int Main(string[] args)
        {
            bool startMinimized = false;
            if (args != null)
            {
                foreach (var a in args)
                    if (a == "--minimized" || a == "-m") startMinimized = true;
            }

            if (!AcquireSingleInstance())
            {
                // Another instance is already running: ask it to show itself.
                if (ShowWindowMsg != 0)
                    PostMessage((IntPtr)0xFFFF, ShowWindowMsg, IntPtr.Zero, IntPtr.Zero);
                return 0;
            }

            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.Run(new TrayAppContext(startMinimized));

            ReleaseSingleInstance();
            return 0;
        }

        private static bool AcquireSingleInstance()
        {
            bool createdNew;
            _singleInstance = new Mutex(true, MutexName, out createdNew);
            if (createdNew) return true;

            // The mutex already exists. It may have been left behind (abandoned)
            // by a crashed/force-killed instance, in which case we can still own it.
            try
            {
                if (_singleInstance.WaitOne(0, false)) return true; // abandoned: we own it now
            }
            catch (AbandonedMutexException)
            {
                return true; // abandoned: we own it now
            }

            _singleInstance.Dispose();
            _singleInstance = null;
            return false; // a live instance already owns it
        }

        private static void ReleaseSingleInstance()
        {
            try { if (_singleInstance != null) _singleInstance.ReleaseMutex(); } catch { }
            try { if (_singleInstance != null) _singleInstance.Dispose(); } catch { }
            _singleInstance = null;
        }
    }

    // Tray-app host: keeps the main form (and, when available, the NotifyIcon)
    // alive, running the message loop until the form is actually closed.
    internal class TrayAppContext : ApplicationContext
    {
        private NotifyIcon _tray;
        private readonly MainForm _form;

        public TrayAppContext(bool startMinimized)
        {
            var settings = AppSettings.Load();
            Loc.English = (settings.Language == "en");
            _form = new MainForm(settings);

            // Probe the shell tray once to decide whether tray mode is usable.
            int trayError;
            bool trayOk = ShellTray.CanAddIcon(_form.Handle, out trayError);

            if (trayOk)
            {
                _tray = new NotifyIcon();
                _tray.Icon = AppIcon.Create();
                _tray.Text = "AudioSidecar";
                _tray.Visible = true;
                _tray.ContextMenuStrip = BuildMenu();
                _tray.DoubleClick += delegate { _form.ShowWindow(); };
                _form.SetTray(_tray);
            }
            else
            {
                _tray = null;
                _form.SetTrayUnavailable(trayError);

                // Inform the user once the window is actually on screen.
                _form.Shown += delegate
                {
                    MessageBox.Show(
                        string.Format(Loc.T("tray_unavailable_hint"), trayError),
                        "AudioSidecar", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                };
            }

            _form.MenuChanged += delegate { if (_tray != null) _tray.ContextMenuStrip = BuildMenu(); };
            _form.FormClosed += delegate
            {
                if (_tray != null) { _tray.Visible = false; _tray.Dispose(); }
                ExitThread();
            };

            // Start hidden to the tray only when launched with --minimized AND the
            // tray is actually available; otherwise show the window so the app is
            // never unreachable.
            if (!(startMinimized && trayOk))
                _form.ShowWindow();
        }

        private ContextMenuStrip BuildMenu()
        {
            var menu = new ContextMenuStrip();

            // List the devices selected for cycling; clicking one switches the
            // default output to it (a check mark marks the current default).
            string currentId = _form.CurrentDefaultId();
            foreach (var d in _form.GetSwitchDevices())
            {
                var item = new ToolStripMenuItem(d.Name);
                item.Checked = (d.Id == currentId);
                string id = d.Id;
                item.Click += delegate { _form.SwitchToDevice(id); };
                menu.Items.Add(item);
            }

            menu.Items.Add("-");
            menu.Items.Add(Loc.T("open_settings"), null, delegate { _form.ShowWindow(); });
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
