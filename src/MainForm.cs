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
        private bool _trayUnavailable;
        private uint _capturedKey;
        private uint _capturedMirrorKey;
        private bool _updatingList;
        private Timer _defaultPollTimer;
        private string _lastDefaultId;
        private string _mirrorSourceId;
        private bool _updatingStartup;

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
        private Label _lblDevices;
        private GroupBox _gbHotkey;
        private Label _lblKey;
        private Button _btnApplyHotkey;
        private GroupBox _gbMirrorHotkey;
        private Label _lblMKey;
        private Button _btnApplyMirrorHotkey;
        private GroupBox _gbMirror;
        private Label _lblTarget;
        private Label _lblVolume;
        private Label _lblLatency;
        private Button _btnSwitch;
        private Button _btnRefresh;
        private Button _btnExit;
        private Label _lblLanguage;
        private ComboBox _cmbLanguage;
        private bool _updatingLanguage;

        public event Action MenuChanged;

        private static readonly int[] LatencyValues = { 20, 50, 120 };

        public MainForm(AppSettings settings)
        {
            _settings = settings;
            _capturedKey = settings.HotkeyKey;
            _capturedMirrorKey = settings.MirrorHotkeyKey;

            _mirror = new MirrorEngine();
            _mirror.Log += OnMirrorLog;

            BuildUi();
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

            _updatingLanguage = true;
            _cmbLanguage.SelectedIndex = (_settings.Language == "en") ? 1 : 0;
            _updatingLanguage = false;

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

        // Called when the shell tray icon could not be registered (blocked by a
        // security product etc.). In that case closing the window exits the app
        // instead of hiding to the tray, so the app never becomes unreachable.
        public void SetTrayUnavailable(int error)
        {
            _trayUnavailable = true;
        }

        public void ShowWindow()
        {
            WindowState = FormWindowState.Normal;
            Show();
            Activate();
        }

        public void SwitchNow() { CycleDevice(); }

        public void SwitchToDevice(string id)
        {
            bool ok = DeviceManager.SetDefaultDevice(id);
            string name = DeviceName(id);
            SetStatus(ok ? (Loc.T("switched_to") + name) : (Loc.T("switch_failed") + name));
            RefreshDevices();
            UpdateTrayTooltip();
            SyncMirrorState();
        }

        public List<AudioDevice> GetSwitchDevices()
        {
            var list = new List<AudioDevice>();
            foreach (var d in _devices)
                if (_settings.SwitchDeviceIds.Contains(d.Id))
                    list.Add(d);
            return list;
        }

        public string CurrentDefaultId()
        {
            var def = DeviceManager.GetDefaultRenderDevice();
            return (def != null) ? def.Id : null;
        }

        public void ToggleMirror() { _chkMirror.Checked = !_chkMirror.Checked; }

        public void ExitApp()
        {
            _allowClose = true;
            Close();
        }

        // ---------- UI ----------

        private void BuildUi()
        {
            Text = "AudioSidecar";
            ClientSize = new Size(460, 706);
            MinimumSize = new Size(460, 706);
            MaximizeBox = false;
            StartPosition = FormStartPosition.CenterScreen;

            _lblDevices = new Label();
            _lblDevices.Text = Loc.T("devices_title");
            _lblDevices.Location = new Point(12, 10);
            _lblDevices.AutoSize = true;

            _listDevices = new CheckedListBox();
            _listDevices.Location = new Point(12, 32);
            _listDevices.Size = new Size(436, 124);
            _listDevices.IntegralHeight = false;
            _listDevices.CheckOnClick = true;
            _listDevices.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            _listDevices.ItemCheck += OnDeviceItemCheck;

            _gbHotkey = new GroupBox();
            _gbHotkey.Text = Loc.T("switch_hotkey");
            _gbHotkey.Location = new Point(12, 162);
            _gbHotkey.Size = new Size(436, 96);
            _gbHotkey.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;

            _chkCtrl = new CheckBox(); _chkCtrl.Text = "Ctrl"; _chkCtrl.Location = new Point(12, 32); _chkCtrl.AutoSize = true;
            _chkAlt = new CheckBox(); _chkAlt.Text = "Alt"; _chkAlt.Location = new Point(72, 32); _chkAlt.AutoSize = true;
            _chkShift = new CheckBox(); _chkShift.Text = "Shift"; _chkShift.Location = new Point(120, 32); _chkShift.AutoSize = true;
            _chkWin = new CheckBox(); _chkWin.Text = "Win"; _chkWin.Location = new Point(182, 32); _chkWin.AutoSize = true;

            _lblKey = new Label(); _lblKey.Text = Loc.T("key"); _lblKey.Location = new Point(244, 35); _lblKey.AutoSize = true;
            _txtKey = new TextBox(); _txtKey.Location = new Point(284, 32); _txtKey.Size = new Size(76, 23); _txtKey.ReadOnly = true;
            _txtKey.KeyDown += OnKeyCapture;

            _btnApplyHotkey = new Button(); _btnApplyHotkey.Text = Loc.T("apply"); _btnApplyHotkey.Location = new Point(366, 31); _btnApplyHotkey.Size = new Size(58, 25);
            _btnApplyHotkey.Click += OnApplyHotkey;

            _gbHotkey.Controls.AddRange(new Control[] { _chkCtrl, _chkAlt, _chkShift, _chkWin, _lblKey, _txtKey, _btnApplyHotkey });

            _gbMirrorHotkey = new GroupBox();
            _gbMirrorHotkey.Text = Loc.T("mirror_hotkey");
            _gbMirrorHotkey.Location = new Point(12, 266);
            _gbMirrorHotkey.Size = new Size(436, 96);
            _gbMirrorHotkey.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;

            _chkMCtrl = new CheckBox(); _chkMCtrl.Text = "Ctrl"; _chkMCtrl.Location = new Point(12, 32); _chkMCtrl.AutoSize = true;
            _chkMAlt = new CheckBox(); _chkMAlt.Text = "Alt"; _chkMAlt.Location = new Point(72, 32); _chkMAlt.AutoSize = true;
            _chkMShift = new CheckBox(); _chkMShift.Text = "Shift"; _chkMShift.Location = new Point(120, 32); _chkMShift.AutoSize = true;
            _chkMWin = new CheckBox(); _chkMWin.Text = "Win"; _chkMWin.Location = new Point(182, 32); _chkMWin.AutoSize = true;

            _lblMKey = new Label(); _lblMKey.Text = Loc.T("key"); _lblMKey.Location = new Point(244, 35); _lblMKey.AutoSize = true;
            _txtMKey = new TextBox(); _txtMKey.Location = new Point(284, 32); _txtMKey.Size = new Size(76, 23); _txtMKey.ReadOnly = true;
            _txtMKey.KeyDown += OnMirrorKeyCapture;

            _btnApplyMirrorHotkey = new Button(); _btnApplyMirrorHotkey.Text = Loc.T("apply"); _btnApplyMirrorHotkey.Location = new Point(366, 31); _btnApplyMirrorHotkey.Size = new Size(58, 25);
            _btnApplyMirrorHotkey.Click += OnApplyMirrorHotkey;

            _gbMirrorHotkey.Controls.AddRange(new Control[] { _chkMCtrl, _chkMAlt, _chkMShift, _chkMWin, _lblMKey, _txtMKey, _btnApplyMirrorHotkey });

            _gbMirror = new GroupBox();
            _gbMirror.Text = Loc.T("mirror_group");
            _gbMirror.Location = new Point(12, 370);
            _gbMirror.Size = new Size(436, 236);
            _gbMirror.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;

            _lblTarget = new Label(); _lblTarget.Text = Loc.T("mirror_target"); _lblTarget.Location = new Point(12, 20); _lblTarget.AutoSize = true;
            _listMirrorTargets = new CheckedListBox(); _listMirrorTargets.Location = new Point(12, 40); _listMirrorTargets.Size = new Size(410, 84);
            _listMirrorTargets.IntegralHeight = false; _listMirrorTargets.CheckOnClick = true;
            _listMirrorTargets.ItemCheck += OnMirrorTargetCheck;

            _lblVolume = new Label(); _lblVolume.Text = Loc.T("volume"); _lblVolume.Location = new Point(12, 132); _lblVolume.AutoSize = true;
            _trackVolume = new TrackBar(); _trackVolume.Location = new Point(58, 128); _trackVolume.Size = new Size(220, 45);
            _trackVolume.Minimum = 0; _trackVolume.Maximum = 100; _trackVolume.TickFrequency = 10; _trackVolume.SmallChange = 5; _trackVolume.LargeChange = 10;
            _trackVolume.ValueChanged += OnVolumeChanged;
            _trackVolume.MouseDown += OnTrackMouseDown;
            _lblVolumeValue = new Label(); _lblVolumeValue.Location = new Point(286, 134); _lblVolumeValue.AutoSize = true; _lblVolumeValue.Text = "100%";

            _lblLatency = new Label(); _lblLatency.Text = Loc.T("latency"); _lblLatency.Location = new Point(12, 174); _lblLatency.AutoSize = true;
            _cmbLatency = new ComboBox(); _cmbLatency.Location = new Point(84, 170); _cmbLatency.Size = new Size(112, 23); _cmbLatency.DropDownStyle = ComboBoxStyle.DropDownList;
            _cmbLatency.Items.AddRange(new object[] { Loc.T("latency_fast"), Loc.T("latency_bal"), Loc.T("latency_stable") });
            _cmbLatency.SelectedIndexChanged += OnLatencyChanged;

            _chkMirror = new CheckBox(); _chkMirror.Text = Loc.T("enable_mirror"); _chkMirror.Location = new Point(200, 172); _chkMirror.AutoSize = true;
            _chkMirror.CheckedChanged += OnMirrorToggle;

            _lblMirrorStatus = new Label(); _lblMirrorStatus.Location = new Point(12, 202); _lblMirrorStatus.Size = new Size(410, 20); _lblMirrorStatus.ForeColor = Color.Gray;

            _gbMirror.Controls.AddRange(new Control[] { _lblTarget, _listMirrorTargets, _lblVolume, _trackVolume, _lblVolumeValue, _lblLatency, _cmbLatency, _chkMirror, _lblMirrorStatus });

            _chkStartup = new CheckBox();
            _chkStartup.Text = Loc.T("start_with_windows");
            _chkStartup.Location = new Point(12, 614);
            _chkStartup.AutoSize = true;
            _chkStartup.CheckedChanged += OnStartupChanged;

            _lblLanguage = new Label(); _lblLanguage.Text = Loc.T("language"); _lblLanguage.Location = new Point(246, 616); _lblLanguage.AutoSize = true;
            _cmbLanguage = new ComboBox(); _cmbLanguage.Location = new Point(322, 612); _cmbLanguage.Size = new Size(98, 23); _cmbLanguage.DropDownStyle = ComboBoxStyle.DropDownList;
            _cmbLanguage.Items.AddRange(new object[] { "中文", "English" });
            _cmbLanguage.SelectedIndexChanged += OnLanguageChanged;

            _btnSwitch = new Button(); _btnSwitch.Text = Loc.T("switch_now"); _btnSwitch.Location = new Point(12, 646); _btnSwitch.Size = new Size(96, 30);
            _btnSwitch.Click += delegate { CycleDevice(); };
            _btnRefresh = new Button(); _btnRefresh.Text = Loc.T("refresh"); _btnRefresh.Location = new Point(114, 646); _btnRefresh.Size = new Size(96, 30);
            _btnRefresh.Click += delegate { RefreshDevices(); };
            _btnExit = new Button(); _btnExit.Text = Loc.T("exit"); _btnExit.Location = new Point(352, 646); _btnExit.Size = new Size(96, 30);
            _btnExit.Click += delegate { ExitApp(); };

            _lblStatus = new Label();
            _lblStatus.Location = new Point(12, 682);
            _lblStatus.Size = new Size(420, 18);
            _lblStatus.AutoEllipsis = true;
            _lblStatus.Anchor = AnchorStyles.Top | AnchorStyles.Left;

            Controls.AddRange(new Control[] { _lblDevices, _listDevices, _gbHotkey, _gbMirrorHotkey, _gbMirror, _chkStartup, _lblLanguage, _cmbLanguage, _btnSwitch, _btnRefresh, _btnExit, _lblStatus });
        }

        private void OnLanguageChanged(object sender, EventArgs e)
        {
            if (_updatingLanguage) return;
            Loc.English = (_cmbLanguage.SelectedIndex == 1);
            _settings.Language = Loc.English ? "en" : "zh";
            _settings.Save();
            ApplyLanguage();
        }

        private void ApplyLanguage()
        {
            _lblDevices.Text = Loc.T("devices_title");
            _gbHotkey.Text = Loc.T("switch_hotkey");
            _lblKey.Text = Loc.T("key");
            _btnApplyHotkey.Text = Loc.T("apply");
            _gbMirrorHotkey.Text = Loc.T("mirror_hotkey");
            _lblMKey.Text = Loc.T("key");
            _btnApplyMirrorHotkey.Text = Loc.T("apply");
            _gbMirror.Text = Loc.T("mirror_group");
            _lblTarget.Text = Loc.T("mirror_target");
            _lblVolume.Text = Loc.T("volume");
            _lblLatency.Text = Loc.T("latency");
            _chkMirror.Text = Loc.T("enable_mirror");
            _chkStartup.Text = Loc.T("start_with_windows");
            _lblLanguage.Text = Loc.T("language");
            _btnSwitch.Text = Loc.T("switch_now");
            _btnRefresh.Text = Loc.T("refresh");
            _btnExit.Text = Loc.T("exit");

            int sel = _cmbLatency.SelectedIndex;
            _cmbLatency.Items.Clear();
            _cmbLatency.Items.AddRange(new object[] { Loc.T("latency_fast"), Loc.T("latency_bal"), Loc.T("latency_stable") });
            if (sel >= 0 && sel < _cmbLatency.Items.Count) _cmbLatency.SelectedIndex = sel;

            RefreshDevices();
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
                    if (defId != null && d.Id == defId) label = d.Name + Loc.T("default_marker");
                    _listDevices.Items.Add(label, _settings.SwitchDeviceIds.Contains(d.Id));
                }

                _listMirrorTargets.Items.Clear();
                foreach (var d in _devices)
                {
                    string label = d.Name;
                    if (defId != null && d.Id == defId) label = d.Name + Loc.T("default_marker");
                    _listMirrorTargets.Items.Add(label, _settings.MirrorTargetIds.Contains(d.Id));
                }
            }
            finally
            {
                _updatingList = false;
            }
            UpdateStatus();
            RaiseMenuChanged();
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
            RaiseMenuChanged();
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
            if (ids.Count == 0) { SetStatus(Loc.T("check_devices_first")); return; }

            string current = null;
            var def = DeviceManager.GetDefaultRenderDevice();
            if (def != null) current = def.Id;

            int pos = ids.IndexOf(current);
            int next = (pos < 0) ? 0 : ((pos + 1) % ids.Count);
            string target = ids[next];

            bool ok = DeviceManager.SetDefaultDevice(target);
            string name = DeviceName(target);
            SetStatus(ok ? (Loc.T("switched_to") + name) : (Loc.T("switch_failed") + name));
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
            if (!ok) SetStatus(Loc.T("hotkey_reg_failed"));
        }

        private void ApplyMirrorHotkey()
        {
            uint mods = ReadModifiers(_chkMCtrl, _chkMAlt, _chkMShift, _chkMWin);
            bool ok = _hotkeyMirror.Register(mods, _capturedMirrorKey);
            _settings.MirrorHotkeyModifiers = mods;
            _settings.MirrorHotkeyKey = _capturedMirrorKey;
            _settings.Save();
            if (!ok) SetStatus(Loc.T("mirror_hotkey_reg_failed"));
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
            RaiseMenuChanged();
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
                SetMirrorStatus(Loc.T("mirror_paused"));
                return;
            }

            if (!_mirror.IsRunning || (_mirrorSourceId != null && _mirrorSourceId != defId))
            {
                var specs = BuildMirrorSpecs();
                if (specs.Count == 0)
                {
                    _chkMirror.Checked = false;
                    SetMirrorStatus(Loc.T("check_mirror_target"));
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
                        Loc.T("startup_failed"),
                        "AudioSidecar", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                }
                _settings.Save();
            }
            finally
            {
                _updatingStartup = false;
            }
        }

        // ---------- Status / tray ----------

        private void RaiseMenuChanged()
        {
            var h = MenuChanged;
            if (h != null) h();
        }

        private void SetStatus(string msg) { _lblStatus.Text = msg; }

        private void UpdateStatus()
        {
            var def = DeviceManager.GetDefaultRenderDevice();
            _lblStatus.Text = (def != null) ? (Loc.T("current_default") + def.Name) : Loc.T("no_default");
        }

        private void UpdateTrayTooltip()
        {
            if (_tray == null) return;
            var def = DeviceManager.GetDefaultRenderDevice();
            _tray.Text = "AudioSidecar - " + (def != null ? def.Name : Loc.T("none"));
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

        // ---------- Window lifecycle ----------

        protected override void WndProc(ref Message m)
        {
            if (m.Msg == Program.ShowWindowMessage && Program.ShowWindowMessage != 0)
            {
                ShowWindow();
                return;
            }
            if (_hotkey != null && _hotkey.HandleMessage(m.Msg, m.WParam, m.LParam)) return;
            if (_hotkeyMirror != null && _hotkeyMirror.HandleMessage(m.Msg, m.WParam, m.LParam)) return;
            base.WndProc(ref m);
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            if (!_allowClose && !_trayUnavailable)
            {
                e.Cancel = true;
                Hide();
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
