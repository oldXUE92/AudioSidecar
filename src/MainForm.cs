using System;
using System.Collections.Generic;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace Sidecar
{
    public class MainForm : Form
    {
        private enum MirrorUi { Off, Running, Paused, Error }

        private readonly AppSettings _settings;
        private HotkeyManager _hotkey;
        private HotkeyManager _hotkeyMirror;
        private MirrorEngine _mirror;
        private List<AudioDevice> _devices = new List<AudioDevice>();
        private List<DeviceRow> _rows = new List<DeviceRow>();
        private NotifyIcon _tray;
        private bool _allowClose;
        private bool _trayUnavailable;
        private uint _switchMods;
        private uint _switchKey;
        private uint _mirrorMods;
        private uint _mirrorKey;
        private bool _updatingList;
        private Timer _defaultPollTimer;
        private string _lastDefaultId;
        private string _mirrorSourceId;
        private bool _updatingStartup;
        private bool _updatingLanguage;
        private bool _updatingTheme;
        private bool _updatingMirror;
        private MirrorUi _mirrorUi = MirrorUi.Off;
        private int _latencyIndex = 1;

        // Controls
        private TitleBar _titleBar;
        private Label _lblTitle;
        private PictureBox _picIcon;
        private Segmented _segLang;
        private FlatButton _btnRefresh, _btnMin, _btnClose;
        private CardPanel _statusCard;
        private StatusChip _chipMirror;
        private Label _lblVolume;
        private FlatSlider _sliderVolume;
        private Label _lblVolumePct;
        private FlatButton _btnLatency;
        private Label _lblMirrorToggle;
        private ToggleSwitch _swMirror;
        private DeviceTable _deviceTable;
        private CardPanel _hotkeyCard;
        private HotkeyBox _hkCycle, _hkMirror;
        private Label _lblHotkeyHint;
        private Panel _bottomBar;
        private ToggleSwitch _swStartup;
        private Label _lblStartup;
        private Segmented _segTheme;
        private FlatButton _btnExit, _btnSwitch;
        private Label _lblStatus;
        private ToolTip _tips;

        public event Action MenuChanged;

        private static readonly int[] LatencyValues = { 20, 50, 120 };

        public MainForm(AppSettings settings)
        {
            _settings = settings;
            _switchMods = settings.HotkeyModifiers;
            _switchKey = settings.HotkeyKey;
            _mirrorMods = settings.MirrorHotkeyModifiers;
            _mirrorKey = settings.MirrorHotkeyKey;
            _latencyIndex = (settings.MirrorLatency >= 0 && settings.MirrorLatency < LatencyValues.Length) ? settings.MirrorLatency : 1;

            Theme.Mode = ParseTheme(settings.Theme);
            Theme.Init();

            _mirror = new MirrorEngine();
            _mirror.Log += OnMirrorLog;

            BuildUi();

            Theme.Changed += OnThemeChangedGlobal;

            _hotkey = new HotkeyManager(Handle, 1);
            _hotkey.HotkeyPressed += OnSwitchHotkey;
            _hotkeyMirror = new HotkeyManager(Handle, 2);
            _hotkeyMirror.HotkeyPressed += OnMirrorHotkey;

            _updatingStartup = true;
            _swStartup.SetCheckedSilent(_settings.StartWithWindows);
            _updatingStartup = false;

            _updatingLanguage = true;
            _segLang.SetSelectedSilent(Loc.English ? 1 : 0);
            _updatingLanguage = false;

            _updatingTheme = true;
            _segTheme.SetSelectedSilent((int)Theme.Mode);
            _updatingTheme = false;

            _sliderVolume.Value = _settings.MirrorVolume;
            _lblVolumePct.Text = _settings.MirrorVolume + "%";

            UpdateLatencyButton();
            UpdateHotkeyBoxes();

            ApplyHotkey();
            ApplyMirrorHotkey();

            RefreshDevices();
            ApplyTheme();
            ApplyMirrorUi();

            var d0 = DeviceManager.GetDefaultRenderDevice();
            _lastDefaultId = (d0 != null) ? d0.Id : null;

            _defaultPollTimer = new Timer();
            _defaultPollTimer.Interval = 1500;
            _defaultPollTimer.Tick += OnPollTick;
            _defaultPollTimer.Start();
        }

        private static ThemeMode ParseTheme(string s)
        {
            if (s == "dark") return ThemeMode.Dark;
            if (s == "light") return ThemeMode.Light;
            return ThemeMode.System;
        }

        // ---------- Public API used by the tray host ----------

        public void SetTray(NotifyIcon tray) { _tray = tray; }

        public void SetTrayUnavailable(int error)
        {
            _trayUnavailable = true;
        }

        public void ShowWindow()
        {
            WindowState = FormWindowState.Normal;
            Show();
            BringToFront();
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

        public void ToggleMirror() { _swMirror.Checked = !_swMirror.Checked; }

        public void ExitApp()
        {
            _allowClose = true;
            Close();
        }

        // ---------- UI construction ----------

        private void BuildUi()
        {
            Text = "AudioSidecar";
            try { Icon = AppIcon.Create(); } catch { }
            FormBorderStyle = FormBorderStyle.None;
            ClientSize = new Size(540, 576);
            MinimumSize = new Size(540, 576);
            MaximumSize = new Size(540, 576);
            MaximizeBox = false;
            StartPosition = FormStartPosition.CenterScreen;
            ShowInTaskbar = true;
            AutoScaleMode = AutoScaleMode.None;
            Font = new Font("Segoe UI", 9.5f);
            BackColor = Theme.Back;

            int margin = 14;
            int cardW = 512;

            // Title bar
            _titleBar = new TitleBar();
            _titleBar.Location = new Point(0, 0);
            _titleBar.Size = new Size(540, 44);
            Controls.Add(_titleBar);

            _picIcon = new PictureBox();
            _picIcon.Location = new Point(14, 11);
            _picIcon.Size = new Size(22, 22);
            _picIcon.SizeMode = PictureBoxSizeMode.Zoom;
            _picIcon.BackColor = Theme.Back;
            try { _picIcon.Image = AppIcon.Create().ToBitmap(); } catch { }
            _picIcon.MouseDown += OnTitleDrag;
            _titleBar.Controls.Add(_picIcon);

            _lblTitle = new Label();
            _lblTitle.Text = "AudioSidecar";
            _lblTitle.Font = new Font("Segoe UI", 11.5f, FontStyle.Bold);
            _lblTitle.AutoSize = false;
            _lblTitle.Location = new Point(44, 0);
            _lblTitle.Size = new Size(300, 44);
            _lblTitle.TextAlign = ContentAlignment.MiddleLeft;
            _lblTitle.BackColor = Theme.Back;
            _lblTitle.MouseDown += OnTitleDrag;
            _titleBar.Controls.Add(_lblTitle);

            _segLang = new Segmented();
            _segLang.Font = new Font("Segoe UI", 8.5f);
            _segLang.SetItems(new string[] { "中", "EN" });
            _segLang.Location = new Point(362, 9);
            _segLang.Size = new Size(64, 26);
            _segLang.SelectedChanged += OnLanguageSegChanged;
            _titleBar.Controls.Add(_segLang);

            _btnRefresh = new FlatButton();
            _btnRefresh.Kind = FlatButton.ButtonKind.Ghost;
            _btnRefresh.Font = new Font("Segoe UI", 12f);
            _btnRefresh.Text = "↻";
            _btnRefresh.Location = new Point(432, 8);
            _btnRefresh.Size = new Size(32, 28);
            _btnRefresh.Click += delegate { RefreshDevices(); };
            _titleBar.Controls.Add(_btnRefresh);

            _btnMin = new FlatButton();
            _btnMin.Kind = FlatButton.ButtonKind.Ghost;
            _btnMin.Font = new Font("Segoe UI", 11f);
            _btnMin.Text = "–";
            _btnMin.Location = new Point(468, 8);
            _btnMin.Size = new Size(28, 28);
            _btnMin.Click += delegate { WindowState = FormWindowState.Minimized; };
            _titleBar.Controls.Add(_btnMin);

            _btnClose = new FlatButton();
            _btnClose.Kind = FlatButton.ButtonKind.Ghost;
            _btnClose.Font = new Font("Segoe UI", 11f);
            _btnClose.Text = "×";
            _btnClose.Location = new Point(500, 8);
            _btnClose.Size = new Size(28, 28);
            _btnClose.Click += delegate { Close(); };
            _titleBar.Controls.Add(_btnClose);

            // Status card
            _statusCard = new CardPanel();
            _statusCard.Location = new Point(margin, 52);
            _statusCard.Size = new Size(cardW, 56);
            Controls.Add(_statusCard);

            _chipMirror = new StatusChip();
            _chipMirror.Font = new Font("Segoe UI", 9f);
            _chipMirror.Location = new Point(12, 16);
            _chipMirror.Size = new Size(118, 24);
            _statusCard.Controls.Add(_chipMirror);

            _lblVolume = new Label();
            _lblVolume.Text = Loc.T("volume_label");
            _lblVolume.Font = new Font("Segoe UI", 8.25f);
            _lblVolume.AutoSize = false;
            _lblVolume.Location = new Point(134, 0);
            _lblVolume.Size = new Size(48, 56);
            _lblVolume.TextAlign = ContentAlignment.MiddleLeft;
            _lblVolume.BackColor = Theme.Card;
            _statusCard.Controls.Add(_lblVolume);

            _sliderVolume = new FlatSlider();
            _sliderVolume.Minimum = 0;
            _sliderVolume.Maximum = 100;
            _sliderVolume.Location = new Point(186, 16);
            _sliderVolume.Size = new Size(96, 24);
            _sliderVolume.ValueChanged += OnVolumeChanged;
            _statusCard.Controls.Add(_sliderVolume);

            _lblVolumePct = new Label();
            _lblVolumePct.Text = "100%";
            _lblVolumePct.AutoSize = false;
            _lblVolumePct.Location = new Point(286, 0);
            _lblVolumePct.Size = new Size(38, 56);
            _lblVolumePct.TextAlign = ContentAlignment.MiddleLeft;
            _lblVolumePct.BackColor = Theme.Card;
            _statusCard.Controls.Add(_lblVolumePct);

            _btnLatency = new FlatButton();
            _btnLatency.Kind = FlatButton.ButtonKind.Secondary;
            _btnLatency.Font = new Font("Segoe UI", 8.25f);
            _btnLatency.Location = new Point(326, 14);
            _btnLatency.Size = new Size(84, 28);
            _btnLatency.Click += OnLatencyButtonClick;
            _statusCard.Controls.Add(_btnLatency);

            _lblMirrorToggle = new Label();
            _lblMirrorToggle.Text = Loc.T("mirror_label");
            _lblMirrorToggle.Font = new Font("Segoe UI", 9f);
            _lblMirrorToggle.AutoSize = false;
            _lblMirrorToggle.Location = new Point(416, 0);
            _lblMirrorToggle.Size = new Size(42, 56);
            _lblMirrorToggle.TextAlign = ContentAlignment.MiddleRight;
            _lblMirrorToggle.BackColor = Theme.Card;
            _statusCard.Controls.Add(_lblMirrorToggle);

            _swMirror = new ToggleSwitch();
            _swMirror.OnColor = Theme.Green;
            _swMirror.Location = new Point(462, 17);
            _swMirror.Size = new Size(40, 22);
            _swMirror.CheckedChanged += OnMirrorToggle;
            _statusCard.Controls.Add(_swMirror);

            // Device table
            _deviceTable = new DeviceTable();
            _deviceTable.Location = new Point(margin, 118);
            _deviceTable.Size = new Size(cardW, 274);
            Controls.Add(_deviceTable);

            // Hotkey card
            _hotkeyCard = new CardPanel();
            _hotkeyCard.Location = new Point(margin, 402);
            _hotkeyCard.Size = new Size(cardW, 84);
            Controls.Add(_hotkeyCard);

            _hkCycle = new HotkeyBox();
            _hkCycle.Location = new Point(12, 12);
            _hkCycle.Size = new Size(239, 36);
            _hkCycle.SetPrefix(Loc.T("hotkey_cycle_prefix"));
            _hkCycle.Captured += OnCycleHotkeyCaptured;
            _hkCycle.NeedModifier += OnHotkeyNeedModifier;
            _hotkeyCard.Controls.Add(_hkCycle);

            _hkMirror = new HotkeyBox();
            _hkMirror.Location = new Point(261, 12);
            _hkMirror.Size = new Size(239, 36);
            _hkMirror.SetPrefix(Loc.T("hotkey_mirror_prefix"));
            _hkMirror.Captured += OnMirrorHotkeyCaptured;
            _hkMirror.NeedModifier += OnHotkeyNeedModifier;
            _hotkeyCard.Controls.Add(_hkMirror);

            _lblHotkeyHint = new Label();
            _lblHotkeyHint.Text = Loc.T("hotkey_hint");
            _lblHotkeyHint.Font = new Font("Segoe UI", 8.25f);
            _lblHotkeyHint.AutoSize = false;
            _lblHotkeyHint.Location = new Point(12, 52);
            _lblHotkeyHint.Size = new Size(488, 20);
            _lblHotkeyHint.TextAlign = ContentAlignment.MiddleLeft;
            _lblHotkeyHint.BackColor = Theme.Card;
            _hotkeyCard.Controls.Add(_lblHotkeyHint);

            // Bottom bar
            _bottomBar = new Panel();
            _bottomBar.Location = new Point(margin, 496);
            _bottomBar.Size = new Size(cardW, 46);
            _bottomBar.BackColor = Theme.Back;
            Controls.Add(_bottomBar);

            _swStartup = new ToggleSwitch();
            _swStartup.OnColor = Theme.Accent;
            _swStartup.Location = new Point(6, 12);
            _swStartup.Size = new Size(38, 22);
            _swStartup.CheckedChanged += OnStartupChanged;
            _bottomBar.Controls.Add(_swStartup);

            _lblStartup = new Label();
            _lblStartup.Text = Loc.T("start_with_windows");
            _lblStartup.AutoSize = false;
            _lblStartup.Location = new Point(50, 0);
            _lblStartup.Size = new Size(132, 46);
            _lblStartup.TextAlign = ContentAlignment.MiddleLeft;
            _lblStartup.BackColor = Theme.Back;
            _bottomBar.Controls.Add(_lblStartup);

            _segTheme = new Segmented();
            _segTheme.Font = new Font("Segoe UI", 8.25f);
            _segTheme.SetItems(new string[] { Loc.T("theme_auto"), Loc.T("theme_light"), Loc.T("theme_dark") });
            _segTheme.Location = new Point(190, 11);
            _segTheme.Size = new Size(146, 26);
            _segTheme.SelectedChanged += OnThemeSegChanged;
            _bottomBar.Controls.Add(_segTheme);

            _btnExit = new FlatButton();
            _btnExit.Kind = FlatButton.ButtonKind.Ghost;
            _btnExit.Text = Loc.T("exit");
            _btnExit.Location = new Point(348, 8);
            _btnExit.Size = new Size(62, 30);
            _btnExit.Click += delegate { ExitApp(); };
            _bottomBar.Controls.Add(_btnExit);

            _btnSwitch = new FlatButton();
            _btnSwitch.Kind = FlatButton.ButtonKind.Primary;
            _btnSwitch.Text = Loc.T("switch_now");
            _btnSwitch.Location = new Point(416, 8);
            _btnSwitch.Size = new Size(96, 30);
            _btnSwitch.Click += delegate { CycleDevice(); };
            _bottomBar.Controls.Add(_btnSwitch);

            // Status line
            _lblStatus = new Label();
            _lblStatus.Location = new Point(margin, 548);
            _lblStatus.Size = new Size(cardW, 18);
            _lblStatus.AutoSize = false;
            _lblStatus.AutoEllipsis = true;
            _lblStatus.TextAlign = ContentAlignment.MiddleLeft;
            _lblStatus.BackColor = Theme.Back;
            Controls.Add(_lblStatus);

            _tips = new ToolTip();
            _tips.SetToolTip(_btnRefresh, Loc.T("refresh"));
            _tips.SetToolTip(_btnLatency, Loc.T("latency"));
            _tips.SetToolTip(_swMirror, Loc.T("toggle_mirror"));
        }

        private void OnTitleDrag(object sender, MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left && _titleBar != null) _titleBar.DragForm();
        }

        // ---------- Language / theme ----------

        private void OnLanguageSegChanged(object sender, EventArgs e)
        {
            if (_updatingLanguage) return;
            Loc.English = (_segLang.SelectedIndex == 1);
            _settings.Language = Loc.English ? "en" : "zh";
            _settings.Save();
            ApplyLanguage();
        }

        private void ApplyLanguage()
        {
            _lblVolume.Text = Loc.T("volume_label");
            _lblMirrorToggle.Text = Loc.T("mirror_label");
            _lblStartup.Text = Loc.T("start_with_windows");
            _lblHotkeyHint.Text = Loc.T("hotkey_hint");
            _btnExit.Text = Loc.T("exit");
            _btnSwitch.Text = Loc.T("switch_now");
            _hkCycle.SetPrefix(Loc.T("hotkey_cycle_prefix"));
            _hkMirror.SetPrefix(Loc.T("hotkey_mirror_prefix"));
            _segTheme.SetItems(new string[] { Loc.T("theme_auto"), Loc.T("theme_light"), Loc.T("theme_dark") });
            if (_tips != null)
            {
                _tips.SetToolTip(_btnRefresh, Loc.T("refresh"));
                _tips.SetToolTip(_btnLatency, Loc.T("latency"));
                _tips.SetToolTip(_swMirror, Loc.T("toggle_mirror"));
            }
            UpdateLatencyButton();
            RefreshDevices();
            ApplyMirrorUi();
            _deviceTable.Invalidate();
        }

        private void OnThemeSegChanged(object sender, EventArgs e)
        {
            if (_updatingTheme) return;
            ThemeMode m = (ThemeMode)_segTheme.SelectedIndex;
            Theme.SetMode(m);
            _settings.Theme = m == ThemeMode.Light ? "light" : (m == ThemeMode.Dark ? "dark" : "system");
            _settings.Save();
        }

        private void OnThemeChangedGlobal()
        {
            ApplyTheme();
        }

        private void ApplyTheme()
        {
            BackColor = Theme.Back;

            if (_titleBar != null)
            {
                _titleBar.BackColor = Theme.Back;
                _lblTitle.ForeColor = Theme.Text;
                _lblTitle.BackColor = Theme.Back;
                _picIcon.BackColor = Theme.Back;
            }
            if (_statusCard != null)
            {
                _statusCard.BackColor = Theme.Card;
                _lblVolume.ForeColor = Theme.TextDim; _lblVolume.BackColor = Theme.Card;
                _lblVolumePct.ForeColor = Theme.Text; _lblVolumePct.BackColor = Theme.Card;
                _lblMirrorToggle.ForeColor = Theme.TextDim; _lblMirrorToggle.BackColor = Theme.Card;
            }
            if (_deviceTable != null)
            {
                _deviceTable.BackColor = Theme.Card;
                if (_deviceTable.Rows != null) _deviceTable.Rows.BackColor = Theme.Card;
                foreach (var r in _rows) { r.BackColor = Theme.Card; r.Invalidate(); }
                _deviceTable.Invalidate();
            }
            if (_hotkeyCard != null)
            {
                _hotkeyCard.BackColor = Theme.Card;
                _lblHotkeyHint.ForeColor = Theme.TextDim;
                _lblHotkeyHint.BackColor = Theme.Card;
            }
            if (_bottomBar != null)
            {
                _bottomBar.BackColor = Theme.Back;
                _lblStartup.ForeColor = Theme.Text;
                _lblStartup.BackColor = Theme.Back;
            }
            if (_lblStatus != null)
            {
                _lblStatus.ForeColor = Theme.TextDim;
                _lblStatus.BackColor = Theme.Back;
            }

            Invalidate(true);
        }

        // ---------- Device list ----------

        private void RefreshDevices()
        {
            _updatingList = true;
            try
            {
                _devices = DeviceManager.GetRenderDevices();
                string defId = null;
                var def = DeviceManager.GetDefaultRenderDevice();
                if (def != null) defId = def.Id;

                _deviceTable.ClearRows();
                _rows.Clear();

                foreach (var d in _devices)
                {
                    var row = new DeviceRow(d.Id, d.Name);
                    bool isDef = (defId != null && d.Id == defId);
                    row.IsDefault = isDef;
                    row.CycleChecked = _settings.SwitchDeviceIds.Contains(d.Id);
                    row.MirrorChecked = _settings.MirrorTargetIds.Contains(d.Id);
                    row.CycleChanged += OnRowCycleChanged;
                    row.MirrorChanged += OnRowMirrorChanged;
                    _deviceTable.AddRow(row);
                    _rows.Add(row);
                }
                _deviceTable.LayoutRows();
            }
            finally
            {
                _updatingList = false;
            }
            UpdateStatus();
            UpdateActiveBars();
            RaiseMenuChanged();
        }

        private void OnRowCycleChanged(object sender, EventArgs e)
        {
            if (_updatingList) return;
            var row = (DeviceRow)sender;
            if (row.CycleChecked)
            {
                if (!_settings.SwitchDeviceIds.Contains(row.DeviceId)) _settings.SwitchDeviceIds.Add(row.DeviceId);
            }
            else
            {
                _settings.SwitchDeviceIds.Remove(row.DeviceId);
            }
            _settings.Save();
            RaiseMenuChanged();
        }

        private void OnRowMirrorChanged(object sender, EventArgs e)
        {
            if (_updatingList) return;
            var row = (DeviceRow)sender;
            if (row.MirrorChecked)
            {
                if (!_settings.MirrorTargetIds.Contains(row.DeviceId)) _settings.MirrorTargetIds.Add(row.DeviceId);
            }
            else
            {
                _settings.MirrorTargetIds.Remove(row.DeviceId);
            }
            _settings.Save();
            OnMirrorTargetsChanged();
        }

        private void OnMirrorTargetsChanged()
        {
            if (_mirror != null && _mirror.IsRunning) { _mirror.Stop(); _mirrorSourceId = null; }
            SyncMirrorState();
            UpdateActiveBars();
        }

        private void UpdateActiveBars()
        {
            bool active = (_mirrorUi == MirrorUi.Running) && (_mirror != null && _mirror.IsRunning);
            foreach (var r in _rows)
                r.MirrorActive = active && !r.IsDefault && _settings.MirrorTargetIds.Contains(r.DeviceId);
        }

        private List<string> GetCheckedIds()
        {
            var ids = new List<string>();
            foreach (var d in _devices)
                if (_settings.SwitchDeviceIds.Contains(d.Id))
                    ids.Add(d.Id);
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
            if (deviceId == null) return false;
            return _settings.MirrorTargetIds.Contains(deviceId);
        }

        private string DeviceName(string id)
        {
            foreach (var d in _devices) if (d.Id == id) return d.Name;
            return id;
        }

        // ---------- Hotkeys ----------

        private void OnSwitchHotkey() { CycleDevice(); }

        private void OnMirrorHotkey() { ToggleMirror(); }

        private void OnCycleHotkeyCaptured(uint mods, uint key)
        {
            _switchMods = mods;
            _switchKey = key;
            ApplyHotkey();
        }

        private void OnMirrorHotkeyCaptured(uint mods, uint key)
        {
            _mirrorMods = mods;
            _mirrorKey = key;
            ApplyMirrorHotkey();
        }

        private void OnHotkeyNeedModifier()
        {
            SetStatus(Loc.T("hotkey_need_modifier"));
        }

        private void UpdateHotkeyBoxes()
        {
            _hkCycle.SetKeyText(HotkeyBox.Format(_switchMods, _switchKey));
            _hkMirror.SetKeyText(HotkeyBox.Format(_mirrorMods, _mirrorKey));
        }

        private void ApplyHotkey()
        {
            bool ok = _hotkey.Register(_switchMods, _switchKey);
            _settings.HotkeyModifiers = _switchMods;
            _settings.HotkeyKey = _switchKey;
            _settings.Save();
            if (!ok) SetStatus(Loc.T("hotkey_reg_failed"));
            UpdateHotkeyBoxes();
        }

        private void ApplyMirrorHotkey()
        {
            bool ok = _hotkeyMirror.Register(_mirrorMods, _mirrorKey);
            _settings.MirrorHotkeyModifiers = _mirrorMods;
            _settings.MirrorHotkeyKey = _mirrorKey;
            _settings.Save();
            if (!ok) SetStatus(Loc.T("mirror_hotkey_reg_failed"));
            UpdateHotkeyBoxes();
        }

        // ---------- Mirror ----------

        private void OnVolumeChanged(object sender, EventArgs e)
        {
            _lblVolumePct.Text = _sliderVolume.Value + "%";
            _settings.MirrorVolume = _sliderVolume.Value;
            _settings.Save();
            if (_mirror != null) _mirror.SetVolume(_sliderVolume.Value / 100f);
        }

        private void OnLatencyButtonClick(object sender, EventArgs e)
        {
            var menu = new ContextMenuStrip();
            for (int i = 0; i < LatencyValues.Length; i++)
            {
                int idx = i;
                menu.Items.Add(Loc.T(LatencyKey(idx)), null, delegate { SetLatency(idx); });
            }
            menu.Show(_btnLatency, new Point(0, _btnLatency.Height));
        }

        private static string LatencyKey(int i)
        {
            if (i == 0) return "latency_fast";
            if (i == 2) return "latency_stable";
            return "latency_bal";
        }

        private void SetLatency(int idx)
        {
            if (idx < 0 || idx >= LatencyValues.Length) idx = 1;
            _latencyIndex = idx;
            _settings.MirrorLatency = idx;
            _settings.Save();
            UpdateLatencyButton();
        }

        private void UpdateLatencyButton()
        {
            if (_btnLatency != null) _btnLatency.Text = Loc.T(LatencyKey(_latencyIndex));
        }

        private int LatencyMs()
        {
            if (_latencyIndex < 0 || _latencyIndex >= LatencyValues.Length) return LatencyValues[1];
            return LatencyValues[_latencyIndex];
        }

        private void OnMirrorToggle(object sender, EventArgs e)
        {
            if (_updatingMirror) return;
            SyncMirrorState();
        }

        private void OnMirrorLog(string msg)
        {
            if (!IsHandleCreated) return;
            BeginInvoke(new Action(delegate { SetStatus(msg); }));
        }

        private void OnPollTick(object sender, EventArgs e)
        {
            Theme.CheckSystemChanged();

            var def = DeviceManager.GetDefaultRenderDevice();
            string defId = (def != null) ? def.Id : null;
            if (defId == _lastDefaultId) return;
            _lastDefaultId = defId;
            RefreshDevices();
            UpdateTrayTooltip();
            SyncMirrorState();
            RaiseMenuChanged();
        }

        private void SyncMirrorState()
        {
            var def = DeviceManager.GetDefaultRenderDevice();
            string defId = (def != null) ? def.Id : null;

            if (!_swMirror.Checked)
            {
                if (_mirror.IsRunning) _mirror.Stop();
                _mirrorSourceId = null;
                SetMirrorUi(MirrorUi.Off, null);
                UpdateActiveBars();
                return;
            }

            if (IsMirrorTarget(defId))
            {
                if (_mirror.IsRunning) _mirror.Stop();
                _mirrorSourceId = null;
                SetMirrorUi(MirrorUi.Paused, Loc.T("mirror_paused"));
                UpdateActiveBars();
                return;
            }

            if (!_mirror.IsRunning || (_mirrorSourceId != null && _mirrorSourceId != defId))
            {
                var specs = BuildMirrorSpecs();
                if (specs.Count == 0)
                {
                    SetMirrorSwitchSilent(false);
                    SetMirrorUi(MirrorUi.Off, Loc.T("check_mirror_target"));
                    UpdateActiveBars();
                    return;
                }
                if (_mirror.IsRunning) _mirror.Stop();
                if (_mirror.Start(specs, LatencyMs()))
                {
                    _mirrorSourceId = defId;
                    SetMirrorUi(MirrorUi.Running, null);
                }
                else
                {
                    SetMirrorSwitchSilent(false);
                    SetMirrorUi(MirrorUi.Error, Loc.T("mirror_start_failed"));
                }
                UpdateActiveBars();
                return;
            }

            SetMirrorUi(MirrorUi.Running, null);
            UpdateActiveBars();
        }

        private void SetMirrorSwitchSilent(bool v)
        {
            _updatingMirror = true;
            _swMirror.SetCheckedSilent(v);
            _updatingMirror = false;
        }

        private void SetMirrorUi(MirrorUi st, string detail)
        {
            _mirrorUi = st;
            ApplyMirrorUi();
            if (detail != null) SetStatus(detail);
        }

        private void ApplyMirrorUi()
        {
            if (_chipMirror == null) return;
            switch (_mirrorUi)
            {
                case MirrorUi.Running:
                    _chipMirror.DotColor = Theme.Green;
                    _chipMirror.Text = Loc.T("mirror_state_running");
                    break;
                case MirrorUi.Paused:
                    _chipMirror.DotColor = Theme.Yellow;
                    _chipMirror.Text = Loc.T("mirror_state_paused");
                    break;
                case MirrorUi.Error:
                    _chipMirror.DotColor = Theme.Red;
                    _chipMirror.Text = Loc.T("mirror_state_error");
                    break;
                default:
                    _chipMirror.DotColor = Theme.TextMuted;
                    _chipMirror.Text = Loc.T("mirror_state_off");
                    break;
            }
            _chipMirror.Invalidate();
        }

        private List<MirrorEngine.TargetSpec> BuildMirrorSpecs()
        {
            var specs = new List<MirrorEngine.TargetSpec>();
            string defId = null;
            var def = DeviceManager.GetDefaultRenderDevice();
            if (def != null) defId = def.Id;

            foreach (var d in _devices)
            {
                if (!_settings.MirrorTargetIds.Contains(d.Id)) continue;
                if (d.Id == defId) continue;
                specs.Add(new MirrorEngine.TargetSpec { DeviceId = d.Id, Volume = _sliderVolume.Value / 100f });
            }
            return specs;
        }

        // ---------- Startup ----------

        private void OnStartupChanged(object sender, EventArgs e)
        {
            if (_updatingStartup) return;
            _updatingStartup = true;
            try
            {
                bool enabled = _swStartup.Checked;
                bool ok = StartupManager.SetEnabled(enabled);
                if (ok)
                {
                    _settings.StartWithWindows = enabled;
                }
                else
                {
                    _swStartup.SetCheckedSilent(!enabled);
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
            if (_tray.Text.Length > 63) _tray.Text = _tray.Text.Substring(0, 60) + "...";
        }

        // ---------- Window lifecycle ----------

        protected override CreateParams CreateParams
        {
            get
            {
                CreateParams cp = base.CreateParams;
                cp.ClassStyle |= 0x20000; // CS_DROPSHADOW
                return cp;
            }
        }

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
