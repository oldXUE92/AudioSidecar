using System;
using System.IO;
using System.Text;
using System.Windows.Forms;

namespace Sidecar
{
    // Standalone tray diagnostic. Runs Shell_NotifyIcon (full v4 struct), writes
    // the result to tray_diag.txt next to itself and shows it in a dialog.
    internal static class DiagTray2
    {
        [STAThread]
        private static int Main()
        {
            var sb = new StringBuilder();
            sb.AppendLine("AudioSidecar tray diagnostic");
            sb.AppendLine("OS: " + Environment.OSVersion);
            sb.AppendLine("SessionId: " + System.Diagnostics.Process.GetCurrentProcess().SessionId);
            sb.AppendLine("UserInteractive: " + Environment.UserInteractive);
            sb.AppendLine("64-bit process: " + Environment.Is64BitProcess);

            using (var form = new Form())
            {
                form.CreateControl();
                int err;
                bool ok = ShellTray.CanAddIcon(form.Handle, out err);
                sb.AppendLine("Shell_NotifyIcon (v4) result: " + (ok ? "TRUE (success)" : "FALSE (failed)"));
                sb.AppendLine("GetLastError: " + err + "   (0=成功/success, 5=拒绝访问/access denied)");
                sb.AppendLine("ErrorText: " + (err != 0 ? new System.ComponentModel.Win32Exception(err).Message : "(none)"));
            }

            string path = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "tray_diag.txt");
            try { File.WriteAllText(path, sb.ToString(), Encoding.UTF8); }
            catch { }

            MessageBox.Show(sb.ToString() + "\n\n结果已写入: " + path,
                "AudioSidecar 托盘诊断", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return 0;
        }
    }
}
