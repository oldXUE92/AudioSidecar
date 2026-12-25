using System.Collections.Generic;

namespace Sidecar
{
    // Simple runtime localization. Each key maps to [中文, English].
    public static class Loc
    {
        public static bool English = false;

        private static readonly Dictionary<string, string[]> M = new Dictionary<string, string[]>()
        {
            // Main UI
            {"devices_title",         new[]{"热键循环切换的设备（勾选）:", "Devices to cycle through (checked):"}},
            {"switch_hotkey",         new[]{"切换热键", "Switch hotkey"}},
            {"mirror_hotkey",         new[]{"镜像热键（开关声音镜像）", "Mirror hotkey (toggle mirror)"}},
            {"mirror_group",          new[]{"声音镜像（让旁边的人听到）", "Sound mirror (for the person next to you)"}},
            {"mirror_target",         new[]{"镜像到（可多选，勿选当前默认）:", "Mirror to (multi-select, skip current default):"}},
            {"volume",                new[]{"音量:", "Volume:"}},
            {"latency",               new[]{"延迟:", "Latency:"}},
            {"enable_mirror",         new[]{"启用镜像", "Enable mirror"}},
            {"start_with_windows",    new[]{"开机自动启动", "Start with Windows"}},
            {"switch_now",            new[]{"立即切换", "Switch now"}},
            {"refresh",               new[]{"刷新设备", "Refresh devices"}},
            {"exit",                  new[]{"退出", "Exit"}},
            {"key",                   new[]{"按键:", "Key:"}},
            {"apply",                 new[]{"应用", "Apply"}},
            {"language",              new[]{"语言:", "Language:"}},
            {"latency_fast",          new[]{"最快 20ms", "Fastest 20ms"}},
            {"latency_bal",           new[]{"平衡 50ms", "Balanced 50ms"}},
            {"latency_stable",        new[]{"最稳 120ms", "Stable 120ms"}},
            {"default_marker",        new[]{"  (当前默认)", "  (current)"}},
            {"none",                  new[]{"无", "None"}},

            // New UI (v2)
            {"volume_label",          new[]{"音量", "Volume"}},
            {"col_devices",           new[]{"设备列表", "Devices"}},
            {"col_cycle",             new[]{"切换音频", "Cycle"}},
            {"col_mirror",            new[]{"镜像音频", "Mirror"}},
            {"default_badge",         new[]{"默认", "Default"}},
            {"mirror_label",          new[]{"镜像", "Mirror"}},
            {"mirror_state_off",      new[]{"镜像已关闭", "Mirror off"}},
            {"mirror_state_running",  new[]{"镜像运行中", "Mirror running"}},
            {"mirror_state_paused",   new[]{"镜像已暂停", "Mirror paused"}},
            {"mirror_state_error",    new[]{"镜像启动失败", "Mirror failed"}},
            {"mirror_no_usable_target", new[]{"没有可用的镜像目标（默认设备不接收镜像）", "No usable mirror target (the default device doesn't receive mirror)"}},
            {"hotkey_cycle_prefix",   new[]{"切换", "Cycle"}},
            {"hotkey_mirror_prefix",  new[]{"镜像", "Mirror"}},
            {"hotkey_hint",           new[]{"点击框直接按组合键（Esc 取消）", "Click a box, then press a combo (Esc to cancel)"}},
            {"hotkey_capturing",      new[]{"请按组合键…", "Press a combo…"}},
            {"hotkey_need_modifier",  new[]{"请至少按住 Ctrl / Alt / Shift / Win 之一", "Hold at least one of Ctrl / Alt / Shift / Win"}},
            {"theme_auto",            new[]{"自动", "Auto"}},
            {"theme_light",           new[]{"浅", "Light"}},
            {"theme_dark",            new[]{"深", "Dark"}},

            // Status
            {"current_default",       new[]{"当前默认输出: ", "Current default output: "}},
            {"no_default",            new[]{"未检测到默认输出设备", "No default output device detected"}},
            {"check_devices_first",   new[]{"请先勾选要切换的设备", "Please check devices to switch first"}},
            {"switched_to",           new[]{"已切换到: ", "Switched to: "}},
            {"switch_failed",         new[]{"切换失败: ", "Switch failed: "}},
            {"hotkey_reg_failed",     new[]{"切换热键注册失败（可能已被占用）", "Switch hotkey registration failed (may be in use)"}},
            {"mirror_hotkey_reg_failed", new[]{"镜像热键注册失败（可能已被占用）", "Mirror hotkey registration failed (may be in use)"}},
            {"check_mirror_target",   new[]{"请先勾选镜像目标", "Please check mirror targets first"}},
            {"mirror_paused",         new[]{"已暂停（默认设备 = 镜像目标）", "Paused (default = mirror target)"}},
            {"tray_unavailable_hint", new[]{"系统托盘不可用（错误码 {0}）。点窗口的「关闭」按钮会直接退出软件，不会缩到托盘；点「最小化」仍会留在任务栏。", "System tray is unavailable (error {0}). Closing the window will exit the app instead of hiding to the tray; minimizing still keeps it on the taskbar."}},

            // Tray menu
            {"open_settings",         new[]{"打开设置", "Open settings"}},
            {"toggle_mirror",         new[]{"开关镜像", "Toggle mirror"}},

            // Mirror engine
            {"mirror_no_target_sel",  new[]{"未选择镜像目标设备", "No mirror target selected"}},
            {"mirror_start_failed",   new[]{"镜像启动失败", "Mirror failed to start"}},
            {"mirror_started",        new[]{"镜像已启动", "Mirror started"}},
            {"mirror_stopped",        new[]{"镜像已停止", "Mirror stopped"}},
            {"mirror_no_default",     new[]{"镜像：无法获取默认输出设备", "Mirror: cannot get default output device"}},
            {"mirror_act_cap_fail",   new[]{"镜像：激活采集客户端失败", "Mirror: activate capture client failed"}},
            {"mirror_src_fmt_fail",   new[]{"镜像：获取源格式失败", "Mirror: get source format failed"}},
            {"mirror_cap_init_fail",  new[]{"镜像：采集初始化失败", "Mirror: capture init failed"}},
            {"mirror_cap_svc_fail",   new[]{"镜像：获取采集服务失败", "Mirror: get capture service failed"}},
            {"mirror_cap_err",        new[]{"镜像采集错误", "Mirror capture error"}},
            {"mirror_no_target",      new[]{"镜像：找不到目标设备", "Mirror: target device not found"}},
            {"mirror_act_ren_fail",   new[]{"镜像：激活渲染客户端失败", "Mirror: activate render client failed"}},
            {"mirror_dst_fmt_fail",   new[]{"镜像：获取目标格式失败", "Mirror: get target format failed"}},
            {"mirror_ren_init_fail",  new[]{"镜像：渲染初始化失败", "Mirror: render init failed"}},
            {"mirror_buf_fail",       new[]{"镜像：获取渲染缓冲大小失败", "Mirror: get render buffer size failed"}},
            {"mirror_ren_svc_fail",   new[]{"镜像：获取渲染服务失败", "Mirror: get render service failed"}},
            {"mirror_ren_start_fail", new[]{"镜像：渲染启动失败", "Mirror: render start failed"}},
            {"mirror_ren_err",        new[]{"镜像渲染错误", "Mirror render error"}},
            {"mirror_tgt_init_err",   new[]{"镜像目标初始化错误", "Mirror target init error"}},

            // Startup MessageBox
            {"startup_failed",        new[]{
                "开机自启设置失败：Windows 安全策略或杀毒软件阻止了修改（与软件是否签名无关）。\n\n你可以尝试：\n1. 在杀毒/安全软件中放行本程序；\n2. 或手动把 AudioSidecar 的快捷方式放入「启动」文件夹（Win+R 输入 shell:startup）。",
                "Failed to enable auto-start: a security policy or antivirus blocked the change (not related to code signing).\n\nYou can try:\n1. Allow this program in your antivirus/security software;\n2. Or manually put an AudioSidecar shortcut in the Startup folder (Win+R, type shell:startup)."
            }},
        };

        public static string T(string key)
        {
            string[] v;
            if (M.TryGetValue(key, out v)) return English ? v[1] : v[0];
            return key;
        }
    }
}
