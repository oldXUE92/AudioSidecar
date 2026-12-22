using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;

namespace Sidecar
{
    public class MainForm : Form
    {
        private readonly AppSettings _settings;
        private HotkeyManager _hotkey;
        private HotkeyManager _hotkeyMirror;
        private MirrorEngine _mirror;
        private List<AudioDevice> _devices = new List<AudioDevice>();
        private NotifyIcon _tray;
        private bool _allowClose;
        private uint _capturedKey;
        private uint _capturedMirrorKey;
        private bool _updatingList;
        private Timer _defaultPollTimer;
        private string _lastDefaultId;
        private string _mirrorSourceId;
        private bool _updatingStartup;
        private bool _trayHintShown;

        private CheckedListBox _listDevices;
        private CheckBox _chkCtrl, _chkAlt, _chkShift, _chkWin;
        private TextBox _txtKey;
        private CheckBox _chkMCtrl, _chkMAlt, _chkMShift, _chkMWin;
        private TextBox _txtMKey;
        private CheckedListBox _listMirrorTargets;
        private TrackBar _trackVolume;
        private Label _lblVolumeValue;
        private ComboBox _cmbLatency;
        private CheckBox _chkMirror;
        private CheckBox _chkStartup;
        private Label _lblStatus;
        private Label _lblMirrorStatus;

        private static readonly int[] LatencyValues = { 20, 50, 120 };

        public MainForm(AppSettings settings)
        {
            _settings = settings;
            _capturedKey = settings.HotkeyKey;
            _capturedMirrorKey = settings.MirrorHotkeyKey;

            _mirror = new MirrorEngine();
            _mirror.Log += OnMirrorLog;

            BuildUi();
            Resize += OnFormResize;
            _hotkey = new HotkeyManager(Handle, 1);
            _hotkey.HotkeyPressed += OnSwitchHotkey;
            _hotkeyMirror = new HotkeyManager(Handle, 2);
            _hotkeyMirror.HotkeyPressed += OnMirrorHotkey;
            LoadHotkeyUi();
            LoadMirrorHotkeyUi();
            ApplyHotkey();
            ApplyMirrorHotkey();
            _updatingStartup = true;
            _chkStartup.Checked = _settings.StartWithWindows;
            _updatingStartup = false;

            _trackVolume.Value = _settings.MirrorVolume;
            _lblVolumeValue.Text = _settings.MirrorVolume + "%";
            _cmbLatency.SelectedIndex = (_settings.MirrorLatency >= 0 && _settings.MirrorLatency < LatencyValues.Length) ? _settings.MirrorLatency : 1;

            RefreshDevices();

            var d0 = DeviceManager.GetDefaultRenderDevice();
            _lastDefaultId = (d0 != null) ? d0.Id : null;

            _defaultPollTimer = new Timer();
            _defaultPollTimer.Interval = 1500;
            _defaultPollTimer.Tick += OnPollTick;
            _defaultPollTimer.Start();
        }

        public void SetTray(NotifyIcon tray) { _tray = tray; }

        public void ShowWindow()
        {
            WindowState = FormWindowState.Normal;
            Show();
            Activate();
        }

        public void SwitchNow() { CycleDevice(); }

        public void ToggleMirror() { _chkMirror.Checked = !_chkMirror.Checked; }

        public void ExitApp()
        {
            _allowClose = true;
            Close();
        }

        // ---------- UI ----------

        private void BuildUi()
        {
            Text = "Sidecar";
            ClientSize = new Size(460, 706);
            MinimumSize = new Size(460, 706);
            MaximizeBox = false;
            StartPosition = FormStartPosition.CenterScreen;

            var lblDevices = new Label();
            lblDevices.Text = "热键循环切换的设备（勾选）:";
            lblDevices.Location = new Point(12, 10);
            lblDevices.AutoSize = true;

            _listDevices = new CheckedListBox();
            _listDevices.Location = new Point(12, 32);
            _listDevices.Size = new Size(436, 124);
            _listDevices.IntegralHeight = false;
            _listDevices.CheckOnClick = true;
            _listDevices.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            _listDevices.ItemCheck += OnDeviceItemCheck;

            var gbHotkey = new GroupBox();
            gbHotkey.Text = "切换热键";
            gbHotkey.Location = new Point(12, 162);
            gbHotkey.Size = new Size(436, 96);
            gbHotkey.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;

            _chkCtrl = new CheckBox(); _chkCtrl.Text = "Ctrl"; _chkCtrl.Location = new Point(12, 32); _chkCtrl.AutoSize = true;
            _chkAlt = new CheckBox(); _chkAlt.Text = "Alt"; _chkAlt.Location = new Point(72, 32); _chkAlt.AutoSize = true;
            _chkShift = new CheckBox(); _chkShift.Text = "Shift"; _chkShift.Location = new Point(120, 32); _chkShift.AutoSize = true;
            _chkWin = new CheckBox(); _chkWin.Text = "Win"; _chkWin.Location = new Point(182, 32); _chkWin.AutoSize = true;

            var lblKey = new Label(); lblKey.Text = "按键:"; lblKey.Location = new Point(244, 35); lblKey.AutoSize = true;
            _txtKey = new TextBox(); _txtKey.Location = new Point(284, 32); _txtKey.Size = new Size(76, 23); _txtKey.ReadOnly = true;
            _txtKey.KeyDown += OnKeyCapture;

            var btnApplyHotkey = new Button(); btnApplyHotkey.Text = "应用"; btnApplyHotkey.Location = new Point(366, 31); btnApplyHotkey.Size = new Size(58, 25);
            btnApplyHotkey.Click += OnApplyHotkey;

            gbHotkey.Controls.AddRange(new Control[] { _chkCtrl, _chkAlt, _chkShift, _chkWin, lblKey, _txtKey, btnApplyHotkey });

            var gbMirrorHotkey = new GroupBox();
            gbMirrorHotkey.Text = "镜像热键（开关声音镜像）";
            gbMirrorHotkey.Location = new Point(12, 266);
            gbMirrorHotkey.Size = new Size(436, 96);
            gbMirrorHotkey.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;

            _chkMCtrl = new CheckBox(); _chkMCtrl.Text = "Ctrl"; _chkMCtrl.Location = new Point(12, 32); _chkMCtrl.AutoSize = true;
            _chkMAlt = new CheckBox(); _chkMAlt.Text = "Alt"; _chkMAlt.Location = new Point(72, 32); _chkMAlt.AutoSize = true;
            _chkMShift = new CheckBox(); _chkMShift.Text = "Shift"; _chkMShift.Location = new Point(120, 32); _chkMShift.AutoSize = true;
            _chkMWin = new CheckBox(); _chkMWin.Text = "Win"; _chkMWin.Location = new Point(182, 32); _chkMWin.AutoSize = true;

            var lblMKey = new Label(); lblMKey.Text = "按键:"; lblMKey.Location = new Point(244, 35); lblMKey.AutoSize = true;
            _txtMKey = new TextBox(); _txtMKey.Location = new Point(284, 32); _txtMKey.Size = new Size(76, 23); _txtMKey.ReadOnly = true;
            _txtMKey.KeyDown += OnMirrorKeyCapture;

            var btnApplyMirrorHotkey = new Button(); btnApplyMirrorHotkey.Text = "应用"; btnApplyMirrorHotkey.Location = new Point(366, 31); btnApplyMirrorHotkey.Size = new Size(58, 25);
            btnApplyMirrorHotkey.Click += OnApplyMirrorHotkey;

            gbMirrorHotkey.Controls.AddRange(new Control[] { _chkMCtrl, _chkMAlt, _chkMShift, _chkMWin, lblMKey, _txtMKey, btnApplyMirrorHotkey });

            var gbMirror = new GroupBox();
            gbMirror.Text = "声音镜像（让旁边的人听到）";
            gbMirror.Location = new Point(12, 370);
            gbMirror.Size = new Size(436, 236);
            gbMirror.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;

            var lblTarget = new Label(); lblTarget.Text = "镜像到（可多选，勿选当前默认）:"; lblTarget.Location = new Point(12, 20); lblTarget.AutoSize = true;
            _listMirrorTargets = new CheckedListBox(); _listMirrorTargets.Location = new Point(12, 40); _listMirrorTargets.Size = new Size(410, 84);
            _listMirrorTargets.IntegralHeight = false; _listMirrorTargets.CheckOnClick = true;
            _listMirrorTargets.ItemCheck += OnMirrorTargetCheck;

            var lblVolume = new Label(); lblVolume.Text = "音量:"; lblVolume.Location = new Point(12, 132); lblVolume.AutoSize = true;
            _trackVolume = new TrackBar(); _trackVolume.Location = new Point(58, 128); _trackVolume.Size = new Size(220, 45);
            _trackVolume.Minimum = 0; _trackVolume.Maximum = 100; _trackVolume.TickFrequency = 10; _trackVolume.SmallChange = 5; _trackVolume.LargeChange = 10;
            _trackVolume.ValueChanged += OnVolumeChanged;
            _trackVolume.MouseDown += OnTrackMouseDown;
            _lblVolumeValue = new Label(); _lblVolumeValue.Location = new Point(286, 134); _lblVolumeValue.AutoSize = true; _lblVolumeValue.Text = "100%";

            var lblLatency = new Label(); lblLatency.Text = "延迟:"; lblLatency.Location = new Point(12, 174); lblLatency.AutoSize = true;
            _cmbLatency = new ComboBox(); _cmbLatency.Location = new Point(58, 170); _cmbLatency.Size = new Size(120, 23); _cmbLatency.DropDownStyle = ComboBoxStyle.DropDownList;
            _cmbLatency.Items.AddRange(new object[] { "最快 20ms", "平衡 50ms", "最稳 120ms" });
            _cmbLatency.SelectedIndexChanged += OnLatencyChanged;

            _chkMirror = new CheckBox(); _chkMirror.Text = "启用镜像"; _chkMirror.Location = new Point(200, 172); _chkMirror.AutoSize = true;
            _chkMirror.CheckedChanged += OnMirrorToggle;

            _lblMirrorStatus = new Label(); _lblMirrorStatus.Location = new Point(12, 202); _lblMirrorStatus.Size = new Size(410, 20); _lblMirrorStatus.ForeColor = Color.Gray;

            gbMirror.Controls.AddRange(new Control[] { lblTarget, _listMirrorTargets, lblVolume, _trackVolume, _lblVolumeValue, lblLatency, _cmbLatency, _chkMirror, _lblMirrorStatus });

            _chkStartup = new CheckBox();
            _chkStartup.Text = "开机自动启动";
            _chkStartup.Location = new Point(12, 614);
            _chkStartup.AutoSize = true;
            _chkStartup.CheckedChanged += OnStartupChanged;

            var btnSwitch = new Button(); btnSwitch.Text = "立即切换"; btnSwitch.Location = new Point(12, 646); btnSwitch.Size = new Size(96, 30);
            btnSwitch.Click += delegate { CycleDevice(); };
            var btnRefresh = new Button(); btnRefresh.Text = "刷新设备"; btnRefresh.Location = new Point(114, 646); btnRefresh.Size = new Size(96, 30);
            btnRefresh.Click += delegate { RefreshDevices(); };
            var btnExit = new Button(); btnExit.Text = "退出"; btnExit.Location = new Point(352, 646); btnExit.Size = new Size(96, 30);
            btnExit.Click += delegate { ExitApp(); };

            _lblStatus = new Label();
            _lblStatus.Location = new Point(12, 682);
            _lblStatus.AutoSize = true;
            _lblStatus.Anchor = AnchorStyles.Top | AnchorStyles.Left;

            Controls.AddRange(new Control[] { lblDevices, _listDevices, gbHotkey, gbMirrorHotkey, gbMirror, _chkStartup, btnSwitch, btnRefresh, btnExit, _lblStatus });
        }

        // ---------- Device switching ----------

        private void RefreshDevices()
        {
            _updatingList = true;
            try
            {
                _devices = DeviceManager.GetRenderDevices();
                string defId = null;
                var def = DeviceManager.GetDefaultRenderDevice();
                if (def != null) defId = def.Id;

                _listDevices.Items.Clear();
                foreach (var d in _devices)
                {
                    string label = d.Name;
                    if (defId != null && d.Id == defId) label = d.Name + "  (当前默认)";
                    _listDevices.Items.Add(label, _settings.SwitchDeviceIds.Contains(d.Id));
                }

                _listMirrorTargets.Items.Clear();
                foreach (var d in _devices)
                {
                    string label = d.Name;
                    if (defId != null && d.Id == defId) label = d.Name + "  (当前默认)";
                    _listMirrorTargets.Items.Add(label, _settings.MirrorTargetIds.Contains(d.Id));
                }
            }
            finally
            {
                _updatingList = false;
            }
            UpdateStatus();
        }

        private void OnDeviceItemCheck(object sender, ItemCheckEventArgs e)
        {
            if (_updatingList) return;
            if (e.Index < 0 || e.Index >= _devices.Count) return;
            string id = _devices[e.Index].Id;
            if (e.NewValue == CheckState.Checked)
            {
                if (!_settings.SwitchDeviceIds.Contains(id)) _settings.SwitchDeviceIds.Add(id);
            }
            else
            {
                _settings.SwitchDeviceIds.Remove(id);
            }
            _settings.Save();
        }

        private void OnMirrorTargetCheck(object sender, ItemCheckEventArgs e)
        {
            if (_updatingList) return;
            if (e.Index < 0 || e.Index >= _devices.Count) return;
            string id = _devices[e.Index].Id;
            if (e.NewValue == CheckState.Checked)
            {
                if (!_settings.MirrorTargetIds.Contains(id)) _settings.MirrorTargetIds.Add(id);
            }
            else
            {
                _settings.MirrorTargetIds.Remove(id);
            }
            _settings.Save();
        }

        private List<string> GetCheckedIds()
        {
            var ids = new List<string>();
            for (int i = 0; i < _listDevices.Items.Count; i++)
            {
                if (_listDevices.GetItemChecked(i) && i < _devices.Count)
                    ids.Add(_devices[i].Id);
            }
            return ids;
        }

        private void CycleDevice()
        {
            var ids = GetCheckedIds();
            if (ids.Count == 0) { SetStatus("请先勾选要切换的设备"); return; }

            string current = null;
            var def = DeviceManager.GetDefaultRenderDevice();
            if (def != null) current = def.Id;

            int pos = ids.IndexOf(current);
            int next = (pos < 0) ? 0 : ((pos + 1) % ids.Count);
            string target = ids[next];

            bool ok = DeviceManager.SetDefaultDevice(target);
            string name = DeviceName(target);
            SetStatus(ok ? ("已切换到: " + name) : ("切换失败: " + name));
            RefreshDevices();
            UpdateTrayTooltip();
            SyncMirrorState();
        }

        private bool IsMirrorTarget(string deviceId)
        {
            for (int i = 0; i < _listMirrorTargets.Items.Count; i++)
                if (_listMirrorTargets.GetItemChecked(i) && i < _devices.Count && _devices[i].Id == deviceId)
                    return true;
            return false;
        }

        private string DeviceName(string id)
        {
            foreach (var d in _devices) if (d.Id == id) return d.Name;
            return id;
        }

        // ---------- Hotkeys ----------

        private void OnSwitchHotkey() { CycleDevice(); }

        private void OnMirrorHotkey() { _chkMirror.Checked = !_chkMirror.Checked; }

        private static uint ReadModifiers(CheckBox ctrl, CheckBox alt, CheckBox shift, CheckBox win)
        {
            uint m = 0;
            if (ctrl.Checked) m |= 0x2;
            if (alt.Checked) m |= 0x1;
            if (shift.Checked) m |= 0x4;
            if (win.Checked) m |= 0x8;
            return m;
        }

        private static void WriteModifiers(uint mods, CheckBox ctrl, CheckBox alt, CheckBox shift, CheckBox win)
        {
            ctrl.Checked = (mods & 0x2) != 0;
            alt.Checked = (mods & 0x1) != 0;
            shift.Checked = (mods & 0x4) != 0;
            win.Checked = (mods & 0x8) != 0;
        }

        private static bool IsModifierKey(Keys k)
        {
            return k == Keys.None || k == Keys.ControlKey || k == Keys.Menu ||
                   k == Keys.ShiftKey || k == Keys.LWin || k == Keys.RWin;
        }

        private void OnKeyCapture(object sender, KeyEventArgs e)
        {
            if (IsModifierKey(e.KeyCode)) return;
            _capturedKey = (uint)e.KeyCode;
            _txtKey.Text = ((Keys)_capturedKey).ToString();
            e.SuppressKeyPress = true;
        }

        private void OnMirrorKeyCapture(object sender, KeyEventArgs e)
        {
            if (IsModifierKey(e.KeyCode)) return;
            _capturedMirrorKey = (uint)e.KeyCode;
            _txtMKey.Text = ((Keys)_capturedMirrorKey).ToString();
            e.SuppressKeyPress = true;
        }

        private void LoadHotkeyUi()
        {
            WriteModifiers(_settings.HotkeyModifiers, _chkCtrl, _chkAlt, _chkShift, _chkWin);
            _txtKey.Text = ((Keys)_settings.HotkeyKey).ToString();
        }

        private void LoadMirrorHotkeyUi()
        {
            WriteModifiers(_settings.MirrorHotkeyModifiers, _chkMCtrl, _chkMAlt, _chkMShift, _chkMWin);
            _txtMKey.Text = ((Keys)_settings.MirrorHotkeyKey).ToString();
        }

        private void ApplyHotkey()
        {
            uint mods = ReadModifiers(_chkCtrl, _chkAlt, _chkShift, _chkWin);
            bool ok = _hotkey.Register(mods, _capturedKey);
            _settings.HotkeyModifiers = mods;
            _settings.HotkeyKey = _capturedKey;
            _settings.Save();
            if (!ok) SetStatus("切换热键注册失败（可能已被占用）");
        }

        private void ApplyMirrorHotkey()
        {
            uint mods = ReadModifiers(_chkMCtrl, _chkMAlt, _chkMShift, _chkMWin);
            bool ok = _hotkeyMirror.Register(mods, _capturedMirrorKey);
            _settings.MirrorHotkeyModifiers = mods;
            _settings.MirrorHotkeyKey = _capturedMirrorKey;
            _settings.Save();
            if (!ok) SetStatus("镜像热键注册失败（可能已被占用）");
        }

        private void OnApplyHotkey(object sender, EventArgs e) { ApplyHotkey(); UpdateStatus(); }
        private void OnApplyMirrorHotkey(object sender, EventArgs e) { ApplyMirrorHotkey(); UpdateStatus(); }

        // ---------- Mirror ----------

        private void OnVolumeChanged(object sender, EventArgs e)
        {
            _lblVolumeValue.Text = _trackVolume.Value + "%";
            _settings.MirrorVolume = _trackVolume.Value;
            _settings.Save();
            if (_mirror != null) _mirror.SetVolume(_trackVolume.Value / 100f);
        }

        private void OnLatencyChanged(object sender, EventArgs e)
        {
            _settings.MirrorLatency = _cmbLatency.SelectedIndex;
            _settings.Save();
        }

        private int LatencyMs()
        {
            int idx = _cmbLatency.SelectedIndex;
            if (idx < 0 || idx >= LatencyValues.Length) idx = 1;
            return LatencyValues[idx];
        }

        private void OnMirrorToggle(object sender, EventArgs e)
        {
            SyncMirrorState();
        }

        private void OnMirrorLog(string msg)
        {
            if (!IsHandleCreated) return;
            BeginInvoke(new Action(delegate { _lblMirrorStatus.Text = msg; }));
        }

        private void OnPollTick(object sender, EventArgs e)
        {
            var def = DeviceManager.GetDefaultRenderDevice();
            string defId = (def != null) ? def.Id : null;
            if (defId == _lastDefaultId) return;
            _lastDefaultId = defId;
            UpdateStatus();
            UpdateTrayTooltip();
            SyncMirrorState();
        }

        private void SyncMirrorState()
        {
            var def = DeviceManager.GetDefaultRenderDevice();
            string defId = (def != null) ? def.Id : null;

            if (!_chkMirror.Checked)
            {
                if (_mirror.IsRunning) _mirror.Stop();
                _mirrorSourceId = null;
                return;
            }

            if (IsMirrorTarget(defId))
            {
                if (_mirror.IsRunning) _mirror.Stop();
                _mirrorSourceId = null;
                SetMirrorStatus("已暂停（默认设备 = 镜像目标）");
                return;
            }

            if (!_mirror.IsRunning || (_mirrorSourceId != null && _mirrorSourceId != defId))
            {
                var specs = BuildMirrorSpecs();
                if (specs.Count == 0)
                {
                    _chkMirror.Checked = false;
                    SetMirrorStatus("请先勾选镜像目标");
                    return;
                }
                if (_mirror.IsRunning) _mirror.Stop();
                if (_mirror.Start(specs, LatencyMs()))
                    _mirrorSourceId = defId;
                else
                    _chkMirror.Checked = false;
            }
        }

        private List<MirrorEngine.TargetSpec> BuildMirrorSpecs()
        {
            var specs = new List<MirrorEngine.TargetSpec>();
            string defId = null;
            var def = DeviceManager.GetDefaultRenderDevice();
            if (def != null) defId = def.Id;

            for (int i = 0; i < _listMirrorTargets.Items.Count; i++)
            {
                if (!_listMirrorTargets.GetItemChecked(i) || i >= _devices.Count) continue;
                if (_devices[i].Id == defId) continue;
                specs.Add(new MirrorEngine.TargetSpec { DeviceId = _devices[i].Id, Volume = _trackVolume.Value / 100f });
            }
            return specs;
        }

        private void SetMirrorStatus(string msg)
        {
            if (!IsHandleCreated) return;
            BeginInvoke(new Action(delegate { _lblMirrorStatus.Text = msg; }));
        }

        // ---------- Startup ----------

        private void OnStartupChanged(object sender, EventArgs e)
        {
            if (_updatingStartup) return;
            _updatingStartup = true;
            try
            {
                bool enabled = _chkStartup.Checked;
                bool ok = StartupManager.SetEnabled(enabled);
                if (ok)
                {
                    _settings.StartWithWindows = enabled;
                }
                else
                {
                    _chkStartup.Checked = !enabled;
                    _settings.StartWithWindows = !enabled;
                    MessageBox.Show(
                        "开机自启设置失败：Windows 安全策略或杀毒软件阻止了修改（与软件是否签名无关）。\n\n" +
                        "你可以尝试：\n1. 在杀毒/安全软件中放行本程序；\n2. 或手动把 Sidecar 的快捷方式放入「启动」文件夹（Win+R 输入 shell:startup）。",
                        "Sidecar", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                }
                _settings.Save();
            }
            finally
            {
                _updatingStartup = false;
            }
        }

        // ---------- Status / tray ----------

        private void SetStatus(string msg) { _lblStatus.Text = msg; }

        private void UpdateStatus()
        {
            var def = DeviceManager.GetDefaultRenderDevice();
            _lblStatus.Text = (def != null) ? ("当前默认输出: " + def.Name) : "未检测到默认输出设备";
        }

        private void UpdateTrayTooltip()
        {
            if (_tray == null) return;
            var def = DeviceManager.GetDefaultRenderDevice();
            _tray.Text = "Sidecar - " + (def != null ? def.Name : "无");
        }

        private void OnTrackMouseDown(object sender, MouseEventArgs e)
        {
            if (e.Button != MouseButtons.Left) return;
            var tb = (TrackBar)sender;
            double usable = tb.Width - 20.0;
            if (usable <= 0) return;
            double ratio = (e.X - 10.0) / usable;
            if (ratio < 0) ratio = 0;
            if (ratio > 1) ratio = 1;
            tb.Value = tb.Minimum + (int)Math.Round(ratio * (tb.Maximum - tb.Minimum));
        }

        private void OnFormResize(object sender, EventArgs e)
        {
            if (WindowState == FormWindowState.Minimized)
                HideToTray();
        }

        private void HideToTray()
        {
            Hide();
            if (_tray != null && !_trayHintShown)
            {
                _trayHintShown = true;
                _tray.ShowBalloonTip(3000, "Sidecar", "已最小化到托盘。若图标收在“^”里，可把它拖到任务栏常驻。", ToolTipIcon.Info);
            }
        }

        // ---------- Window lifecycle ----------

        protected override void WndProc(ref Message m)
        {
            if (_hotkey != null && _hotkey.HandleMessage(m.Msg, m.WParam, m.LParam)) return;
            if (_hotkeyMirror != null && _hotkeyMirror.HandleMessage(m.Msg, m.WParam, m.LParam)) return;
            base.WndProc(ref m);
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            if (!_allowClose)
            {
                e.Cancel = true;
                HideToTray();
                return;
            }
            if (_defaultPollTimer != null) _defaultPollTimer.Stop();
            if (_hotkey != null) _hotkey.Unregister();
            if (_hotkeyMirror != null) _hotkeyMirror.Unregister();
            if (_mirror != null) _mirror.Stop();
            base.OnFormClosing(e);
        }
    }
}
