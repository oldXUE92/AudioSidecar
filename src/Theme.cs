using System;
using System.Drawing;
using Microsoft.Win32;

namespace Sidecar
{
    public enum ThemeMode { System = 0, Light = 1, Dark = 2 }

    // Central color palette. Colors are evaluated lazily so that a mode switch
    // just needs a repaint (see Theme.Changed).
    public static class Theme
    {
        public static ThemeMode Mode = ThemeMode.System;
        private static bool _lastSystemDark;
        public static event Action Changed;

        public static bool IsDark
        {
            get
            {
                if (Mode == ThemeMode.Dark) return true;
                if (Mode == ThemeMode.Light) return false;
                return SystemIsDark();
            }
        }

        public static bool SystemIsDark()
        {
            try
            {
                using (var key = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize"))
                {
                    if (key != null)
                    {
                        object v = key.GetValue("AppsUseLightTheme");
                        if (v is int) return ((int)v) == 0;
                    }
                }
            }
            catch { }
            return false;
        }

        public static void Init()
        {
            _lastSystemDark = SystemIsDark();
        }

        public static void SetMode(ThemeMode mode)
        {
            Mode = mode;
            _lastSystemDark = SystemIsDark();
            var h = Changed;
            if (h != null) h();
        }

        // Called periodically to follow Windows' light/dark switch while in System mode.
        public static void CheckSystemChanged()
        {
            if (Mode != ThemeMode.System) return;
            bool d = SystemIsDark();
            if (d == _lastSystemDark) return;
            _lastSystemDark = d;
            var h = Changed;
            if (h != null) h();
        }

        // Palette
        public static Color Back { get { return IsDark ? Color.FromArgb(22, 24, 29) : Color.FromArgb(244, 245, 247); } }
        public static Color Card { get { return IsDark ? Color.FromArgb(32, 35, 41) : Color.White; } }
        public static Color CardBorder { get { return IsDark ? Color.FromArgb(52, 56, 64) : Color.FromArgb(220, 223, 228); } }
        public static Color Divider { get { return IsDark ? Color.FromArgb(45, 49, 56) : Color.FromArgb(232, 234, 238); } }
        public static Color Text { get { return IsDark ? Color.FromArgb(234, 237, 242) : Color.FromArgb(28, 31, 36); } }
        public static Color TextDim { get { return IsDark ? Color.FromArgb(148, 154, 164) : Color.FromArgb(108, 114, 124); } }
        public static Color TextMuted { get { return IsDark ? Color.FromArgb(95, 100, 110) : Color.FromArgb(160, 165, 174); } }
        public static Color Accent { get { return Color.FromArgb(46, 125, 246); } }
        public static Color Green { get { return Color.FromArgb(30, 190, 120); } }
        public static Color Yellow { get { return Color.FromArgb(232, 176, 44); } }
        public static Color Red { get { return Color.FromArgb(224, 84, 76); } }
        public static Color SwitchOff { get { return IsDark ? Color.FromArgb(66, 70, 80) : Color.FromArgb(200, 204, 210); } }
        public static Color Hover { get { return IsDark ? Color.FromArgb(46, 50, 58) : Color.FromArgb(233, 235, 239); } }
    }
}
