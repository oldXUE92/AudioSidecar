using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

namespace Sidecar
{
    public class AppSettings
    {
        public List<string> SwitchDeviceIds = new List<string>();
        public uint HotkeyModifiers = 0x1;       // Alt
        public uint HotkeyKey = 0x4C;            // 'L'
        public uint MirrorHotkeyModifiers = 0x1; // Alt
        public uint MirrorHotkeyKey = 0x4D;      // 'M'
        public List<string> MirrorTargetIds = new List<string>();
        public int MirrorVolume = 100;           // 0..100
        public int MirrorLatency = 1;            // 0=低 1=中 2=高
        public bool StartWithWindows = false;

        // 便携式：设置存在 exe 同目录（避免 %APPDATA% 被安全软件拦截写入）。
        private static string Dir
        {
            get { return AppDomain.CurrentDomain.BaseDirectory; }
        }

        private static string SettingsFile
        {
            get { return Path.Combine(Dir, "settings.ini"); }
        }

        private static void Log(string msg)
        {
            try
            {
                File.AppendAllText(Path.Combine(Dir, "sidecar.log"),
                    DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + "  " + msg + "\r\n");
            }
            catch { }
        }

        public static AppSettings Load()
        {
            var s = new AppSettings();
            try
            {
                if (!File.Exists(SettingsFile)) { Log("LOAD 文件不存在: " + SettingsFile); return s; }
                foreach (var line in File.ReadAllLines(SettingsFile))
                {
                    string t = line.Trim();
                    if (t.Length == 0 || t.StartsWith("#")) continue;
                    int eq = t.IndexOf('=');
                    if (eq < 0) continue;
                    string k = t.Substring(0, eq).Trim();
                    string v = t.Substring(eq + 1).Trim();

                    if (k == "hotkey_mod") { uint m; if (uint.TryParse(v, out m)) s.HotkeyModifiers = m; }
                    else if (k == "hotkey_key") { uint kk; if (uint.TryParse(v, out kk)) s.HotkeyKey = kk; }
                    else if (k == "mirror_hotkey_mod") { uint m; if (uint.TryParse(v, out m)) s.MirrorHotkeyModifiers = m; }
                    else if (k == "mirror_hotkey_key") { uint kk; if (uint.TryParse(v, out kk)) s.MirrorHotkeyKey = kk; }
                    else if (k == "mirror_target_ids") { s.MirrorTargetIds = new List<string>(v.Split(new char[] { '|' }, StringSplitOptions.RemoveEmptyEntries)); }
                    else if (k == "mirror_volume") { int vol; if (int.TryParse(v, out vol)) s.MirrorVolume = vol; }
                    else if (k == "mirror_latency") { int l; if (int.TryParse(v, out l)) s.MirrorLatency = l; }
                    else if (k == "startup") { s.StartWithWindows = (v == "1"); }
                    else if (k == "switch_ids") { s.SwitchDeviceIds = new List<string>(v.Split(new char[] { '|' }, StringSplitOptions.RemoveEmptyEntries)); }
                }
                Log("LOAD OK switch=" + string.Join(",", s.SwitchDeviceIds.ToArray()) + " mirror=" + string.Join(",", s.MirrorTargetIds.ToArray()));
            }
            catch (Exception ex) { Log("LOAD FAIL: " + ex); }
            return s;
        }

        public void Save()
        {
            try
            {
                var sb = new StringBuilder();
                sb.AppendLine("# Sidecar settings");
                sb.AppendLine("hotkey_mod=" + HotkeyModifiers);
                sb.AppendLine("hotkey_key=" + HotkeyKey);
                sb.AppendLine("mirror_hotkey_mod=" + MirrorHotkeyModifiers);
                sb.AppendLine("mirror_hotkey_key=" + MirrorHotkeyKey);
                sb.AppendLine("mirror_target_ids=" + string.Join("|", MirrorTargetIds.ToArray()));
                sb.AppendLine("mirror_volume=" + MirrorVolume);
                sb.AppendLine("mirror_latency=" + MirrorLatency);
                sb.AppendLine("startup=" + (StartWithWindows ? "1" : "0"));
                sb.AppendLine("switch_ids=" + string.Join("|", SwitchDeviceIds.ToArray()));
                File.WriteAllText(SettingsFile, sb.ToString());
                Log("SAVE OK switch=" + string.Join(",", SwitchDeviceIds.ToArray()) + " mirror=" + string.Join(",", MirrorTargetIds.ToArray()));
            }
            catch (Exception ex)
            {
                Log("SAVE FAIL: " + ex);
            }
        }
    }
}
