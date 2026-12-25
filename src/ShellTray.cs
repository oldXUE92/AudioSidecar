using System;
using System.Drawing;
using System.Runtime.InteropServices;

namespace Sidecar
{
    // Raw Shell_NotifyIcon wrapper used to detect whether the shell tray is
    // actually available on this machine. Some security products (and a few
    // system configurations) block Shell_NotifyIcon with ERROR_ACCESS_DENIED,
    // which the managed NotifyIcon silently swallows.
    internal static class ShellTray
    {
        private const uint NIM_ADD = 0x00000000;
        private const uint NIM_DELETE = 0x00000002;
        private const uint NIF_MESSAGE = 0x00000001;
        private const uint NIF_ICON = 0x00000002;
        private const uint NIF_TIP = 0x00000004;

        [DllImport("shell32.dll", SetLastError = true)]
        private static extern bool Shell_NotifyIcon(uint dwMessage, ref NOTIFYICONDATA lpData);

        [DllImport("user32.dll")] private static extern bool DestroyIcon(IntPtr hIcon);

        // Full Vista+ structure (NOTIFYICONDATAW with guidItem + hBalloonIcon).
        // Using the complete layout (cbSize == 976 on x64) avoids the errors that
        // the shorter legacy layout can produce on Windows 10/11.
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
            public uint dwState;
            public uint dwStateMask;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 256)]
            public string szInfo;
            public uint uTimeoutOrVersion;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 64)]
            public string szInfoTitle;
            public uint dwInfoFlags;
            public Guid guidItem;
            public IntPtr hBalloonIcon;
        }

        // Adds then immediately removes a test icon. Returns true if the shell
        // accepted the registration (i.e. tray icons work on this machine);
        // otherwise returns false and puts the Win32 error in `error`.
        public static bool CanAddIcon(IntPtr hwnd, out int error)
        {
            error = 0;
            using (var icon = CreateProbeIcon())
            {
                var nid = new NOTIFYICONDATA();
                nid.cbSize = Marshal.SizeOf(typeof(NOTIFYICONDATA));
                nid.hWnd = hwnd;
                nid.uID = 0x5EED;
                nid.uFlags = NIF_MESSAGE | NIF_ICON | NIF_TIP;
                nid.uCallbackMessage = 0x0400 + 0x5EED;
                nid.hIcon = icon.Handle;
                nid.szTip = "AudioSidecar probe";

                if (!Shell_NotifyIcon(NIM_ADD, ref nid))
                {
                    error = Marshal.GetLastWin32Error();
                    return false;
                }
                Shell_NotifyIcon(NIM_DELETE, ref nid);
                return true;
            }
        }

        private static Icon CreateProbeIcon()
        {
            var bmp = new Bitmap(16, 16);
            using (var g = Graphics.FromImage(bmp))
            {
                g.Clear(Color.Transparent);
                using (var b = new SolidBrush(Color.FromArgb(31, 118, 220)))
                    g.FillEllipse(b, 0, 0, 15, 15);
            }
            IntPtr h = bmp.GetHicon();
            try { return (Icon)Icon.FromHandle(h).Clone(); }
            finally { DestroyIcon(h); }
        }
    }
}
