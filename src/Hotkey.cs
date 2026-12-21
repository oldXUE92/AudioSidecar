using System;
using System.Runtime.InteropServices;

namespace Sidecar
{
    // Modifier bits for RegisterHotKey:
    //   Alt = 0x1, Ctrl = 0x2, Shift = 0x4, Win = 0x8
    public class HotkeyManager
    {
        private const int WM_HOTKEY = 0x0312;

        [DllImport("user32.dll", SetLastError = true)]
        private static extern bool RegisterHotKey(IntPtr hWnd, int id, uint fsModifiers, uint vk);

        [DllImport("user32.dll", SetLastError = true)]
        private static extern bool UnregisterHotKey(IntPtr hWnd, int id);

        public event Action HotkeyPressed;

        private readonly IntPtr _hwnd;
        private readonly int _id;
        private bool _registered;

        public HotkeyManager(IntPtr hwnd, int id)
        {
            _hwnd = hwnd;
            _id = id;
        }

        public bool Register(uint modifiers, uint key)
        {
            Unregister();
            _registered = RegisterHotKey(_hwnd, _id, modifiers, key);
            return _registered;
        }

        public void Unregister()
        {
            if (_registered)
            {
                UnregisterHotKey(_hwnd, _id);
                _registered = false;
            }
        }

        public bool HandleMessage(int msg, IntPtr wParam, IntPtr lParam)
        {
            if (msg == WM_HOTKEY && wParam.ToInt64() == _id)
            {
                var handler = HotkeyPressed;
                if (handler != null) handler();
                return true;
            }
            return false;
        }
    }
}
