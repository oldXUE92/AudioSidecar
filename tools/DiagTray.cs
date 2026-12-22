using System;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace Sidecar
{
    // 托盘诊断：直接调用 Shell_NotifyIcon，报告返回值和错误码，并显示一个绿色测试图标。
    internal static class DiagTray
    {
        [DllImport("shell32.dll", SetLastError = true)]
        private static extern bool Shell_NotifyIcon(uint dwMessage, ref NOTIFYICONDATA lpData);

        [DllImport("user32.dll")] private static extern bool DestroyIcon(IntPtr hIcon);

        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
        private struct NOTIFYICONDATA
        {
            public int cbSize;
            public IntPtr hWnd;
            public uint uID;
            public uint uFlags;
            public uint uCallbackMessage;
            public IntPtr hIcon;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)]
            public string szTip;
        }

        private const uint NIM_ADD = 0;
        private const uint NIM_DELETE = 2;
        private const uint NIF_MESSAGE = 0x1;
        private const uint NIF_ICON = 0x2;
        private const uint NIF_TIP = 0x4;

        [STAThread]
        private static int Main()
        {
            using (var form = new Form())
            {
                form.CreateControl();

                IntPtr hIcon;
                using (var bmp = new Bitmap(16, 16))
                using (var g = Graphics.FromImage(bmp))
                {
                    g.Clear(Color.LimeGreen);
                    g.FillEllipse(Brushes.Yellow, 3, 3, 10, 10);
                    hIcon = bmp.GetHicon();
                }

                var nid = new NOTIFYICONDATA();
                nid.cbSize = Marshal.SizeOf(typeof(NOTIFYICONDATA));
                nid.hWnd = form.Handle;
                nid.uID = 777001;
                nid.uFlags = NIF_MESSAGE | NIF_ICON | NIF_TIP;
                nid.uCallbackMessage = 0x0400 + 77;
                nid.hIcon = hIcon;
                nid.szTip = "DiagTray-Test";

                bool ok = Shell_NotifyIcon(NIM_ADD, ref nid);
                int err = Marshal.GetLastWin32Error();

                MessageBox.Show(
                    "Shell_NotifyIcon(NIM_ADD) 结果: " + (ok ? "成功(TRUE)" : "失败(FALSE)") + "\n" +
                    "GetLastError = " + err + "   (0=成功, 5=拒绝访问)\n\n" +
                    "请现在看右下角托盘/『↑』里有没有一个【绿色圆点】图标(名为 DiagTray-Test)。\n" +
                    "点【确定】后图标会删除并退出。",
                    "Sidecar 托盘诊断", MessageBoxButtons.OK, MessageBoxIcon.Information);

                if (ok)
                    Shell_NotifyIcon(NIM_DELETE, ref nid);

                DestroyIcon(hIcon);
            }
            return 0;
        }
    }
}
