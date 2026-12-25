using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace Sidecar
{
    internal static class Ui
    {
        public static GraphicsPath RoundRect(Rectangle r, int radius)
        {
            var path = new GraphicsPath();
            if (r.Width <= 0 || r.Height <= 0) { path.AddRectangle(r); return path; }
            int d = radius * 2;
            if (d > r.Width) d = r.Width;
            if (d > r.Height) d = r.Height;
            if (d <= 0) { path.AddRectangle(r); return path; }
            path.AddArc(r.X, r.Y, d, d, 180, 90);
            path.AddArc(r.Right - d, r.Y, d, d, 270, 90);
            path.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
            path.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
            path.CloseFigure();
            return path;
        }

        public static Color Lighten(Color c, double t)
        {
            int r = (int)(c.R + (255 - c.R) * t);
            int g = (int)(c.G + (255 - c.G) * t);
            int b = (int)(c.B + (255 - c.B) * t);
            return Color.FromArgb(c.A, Clamp(r), Clamp(g), Clamp(b));
        }

        public static Color Darken(Color c, double t)
        {
            int r = (int)(c.R * (1 - t));
            int g = (int)(c.G * (1 - t));
            int b = (int)(c.B * (1 - t));
            return Color.FromArgb(c.A, Clamp(r), Clamp(g), Clamp(b));
        }

        private static int Clamp(int v) { if (v < 0) return 0; if (v > 255) return 255; return v; }
    }

    // ---------- Toggle switch ----------

    public class ToggleSwitch : Control
    {
        private bool _checked;
        private Color _onColor = Color.Empty;

        public bool Checked
        {
            get { return _checked; }
            set
            {
                if (_checked == value) return;
                _checked = value;
                Invalidate();
                var h = CheckedChanged;
                if (h != null) h(this, EventArgs.Empty);
            }
        }

        public Color OnColor
        {
            get { return _onColor == Color.Empty ? Theme.Accent : _onColor; }
            set { _onColor = value; Invalidate(); }
        }

        public event EventHandler CheckedChanged;

        public ToggleSwitch()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer
                | ControlStyles.ResizeRedraw | ControlStyles.Selectable, true);
            Size = new Size(42, 22);
            Cursor = Cursors.Hand;
            TabStop = true;
        }

        public void SetCheckedSilent(bool v)
        {
            if (_checked == v) return;
            _checked = v;
            Invalidate();
        }

        protected override void OnClick(EventArgs e)
        {
            if (Enabled)
            {
                bool v = !_checked;
                SetCheckedSilent(v);
                var h = CheckedChanged;
                if (h != null) h(this, EventArgs.Empty);
            }
            base.OnClick(e);
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            if ((e.KeyCode == Keys.Space || e.KeyCode == Keys.Enter) && Enabled)
            {
                bool v = !_checked;
                SetCheckedSilent(v);
                var h = CheckedChanged;
                if (h != null) h(this, EventArgs.Empty);
                e.Handled = true;
            }
            base.OnKeyDown(e);
        }

        protected override void OnEnabledChanged(EventArgs e) { Invalidate(); base.OnEnabledChanged(e); }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            Color bg = Parent != null ? Parent.BackColor : Theme.Card;
            g.Clear(bg);

            int h = Height;
            int trackH = h - 6;
            if (trackH < 12) trackH = 12;
            int trackY = (h - trackH) / 2;
            Rectangle track = new Rectangle(0, trackY, Width, trackH);

            Color tc = _checked ? OnColor : Theme.SwitchOff;
            if (!Enabled) tc = Color.FromArgb(90, tc);

            using (GraphicsPath p = Ui.RoundRect(track, trackH / 2))
            using (SolidBrush b = new SolidBrush(tc))
                g.FillPath(b, p);

            int knob = trackH - 4;
            if (knob < 8) knob = 8;
            int kx = _checked ? (Width - knob - 2) : 2;
            Rectangle kr = new Rectangle(kx, (h - knob) / 2, knob, knob);
            Color kc = (_checked && Enabled) ? Color.White : Color.FromArgb(240, 243, 247);
            using (SolidBrush kb = new SolidBrush(kc))
                g.FillEllipse(kb, kr);
        }
    }

    // ---------- Flat button ----------

    public class FlatButton : Control
    {
        public enum ButtonKind { Primary, Secondary, Ghost }

        private ButtonKind _kind = ButtonKind.Ghost;
        private bool _hover;
        private bool _down;

        public ButtonKind Kind
        {
            get { return _kind; }
            set { _kind = value; Invalidate(); }
        }

        public FlatButton()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer
                | ControlStyles.ResizeRedraw | ControlStyles.Selectable, true);
            Cursor = Cursors.Hand;
            TabStop = true;
            Size = new Size(80, 32);
        }

        protected override void OnMouseEnter(EventArgs e) { _hover = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { _hover = false; _down = false; Invalidate(); base.OnMouseLeave(e); }
        protected override void OnMouseDown(MouseEventArgs e) { if (e.Button == MouseButtons.Left) { _down = true; Invalidate(); } base.OnMouseDown(e); }
        protected override void OnMouseUp(MouseEventArgs e) { _down = false; Invalidate(); base.OnMouseUp(e); }
        protected override void OnEnabledChanged(EventArgs e) { Invalidate(); base.OnEnabledChanged(e); }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(Parent != null ? Parent.BackColor : Theme.Back);

            Color back, fore, border;
            if (_kind == ButtonKind.Primary) { back = Theme.Accent; fore = Color.White; border = Color.Empty; }
            else if (_kind == ButtonKind.Secondary) { back = Theme.Card; fore = Theme.Text; border = Theme.CardBorder; }
            else { back = Theme.Back; fore = Theme.TextDim; border = Color.Empty; }

            if (_hover && Enabled)
            {
                if (_kind == ButtonKind.Primary) back = Ui.Lighten(back, 0.12);
                else back = Theme.Hover;
            }
            if (_down && Enabled)
            {
                if (_kind == ButtonKind.Primary) back = Ui.Darken(back, 0.15);
                else back = Theme.Divider;
            }
            if (!Enabled) fore = Theme.TextMuted;

            Rectangle r = new Rectangle(0, 0, Width - 1, Height - 1);
            using (GraphicsPath p = Ui.RoundRect(r, 8))
            {
                using (SolidBrush b = new SolidBrush(back)) g.FillPath(b, p);
                if (border != Color.Empty)
                {
                    using (Pen pen = new Pen(border)) g.DrawPath(pen, p);
                }
            }

            TextRenderer.DrawText(g, Text, Font, ClientRectangle, fore,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
        }
    }

    // ---------- Rounded card ----------

    public class CardPanel : Panel
    {
        public int Radius = 10;
        public bool ShowBorder = true;

        public CardPanel()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            BackColor = Theme.Card;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            Color parentBg = Parent != null ? Parent.BackColor : Theme.Back;
            g.Clear(parentBg);
            Rectangle r = new Rectangle(0, 0, Width - 1, Height - 1);
            using (GraphicsPath p = Ui.RoundRect(r, Radius))
            {
                using (SolidBrush b = new SolidBrush(Theme.Card)) g.FillPath(b, p);
                if (ShowBorder)
                {
                    using (Pen pen = new Pen(Theme.CardBorder)) g.DrawPath(pen, p);
                }
            }
        }
    }

    // ---------- Segmented selector ----------

    public class Segmented : Control
    {
        private string[] _items = new string[0];
        private int _selected;

        public int SelectedIndex
        {
            get { return _selected; }
            set { SetSelected(value, true); }
        }

        public event EventHandler SelectedChanged;

        public Segmented()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer
                | ControlStyles.ResizeRedraw | ControlStyles.Selectable, true);
            Cursor = Cursors.Hand;
            TabStop = true;
        }

        public void SetItems(string[] items)
        {
            _items = items == null ? new string[0] : items;
            if (_selected >= _items.Length) _selected = Math.Max(0, _items.Length - 1);
            Invalidate();
        }

        public void SetSelectedSilent(int v) { SetSelected(v, false); }

        private void SetSelected(int v, bool raise)
        {
            if (v < 0) v = 0;
            if (_items.Length > 0 && v >= _items.Length) v = _items.Length - 1;
            if (_selected == v) return;
            _selected = v;
            Invalidate();
            if (raise)
            {
                var h = SelectedChanged;
                if (h != null) h(this, EventArgs.Empty);
            }
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left && _items.Length > 0)
            {
                int idx = e.X * _items.Length / Math.Max(1, Width);
                if (idx < 0) idx = 0;
                if (idx >= _items.Length) idx = _items.Length - 1;
                SelectedIndex = idx;
            }
            base.OnMouseDown(e);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(Parent != null ? Parent.BackColor : Theme.Back);

            using (GraphicsPath p = Ui.RoundRect(new Rectangle(0, 0, Width - 1, Height - 1), Height / 2))
            {
                using (SolidBrush b = new SolidBrush(Theme.Card)) g.FillPath(b, p);
                using (Pen pen = new Pen(Theme.CardBorder)) g.DrawPath(pen, p);
            }

            int n = _items.Length;
            if (n == 0) return;
            for (int i = 0; i < n; i++)
            {
                int x0 = i * Width / n;
                int x1 = (i + 1) * Width / n;
                Rectangle r = new Rectangle(x0, 2, Math.Max(1, x1 - x0 - 2), Height - 4);
                if (i == _selected)
                {
                    using (GraphicsPath sp = Ui.RoundRect(r, Math.Max(1, (Height - 4) / 2)))
                    using (SolidBrush sb = new SolidBrush(Theme.Hover)) g.FillPath(sb, sp);
                }
                Color fc = i == _selected ? Theme.Text : Theme.TextDim;
                TextRenderer.DrawText(g, _items[i], Font, r, fc,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
            }
        }
    }

    // ---------- Flat slider ----------

    public class FlatSlider : Control
    {
        private int _min = 0, _max = 100, _value = 100;
        private bool _drag;

        public int Minimum { get { return _min; } set { _min = value; Invalidate(); } }
        public int Maximum { get { return _max; } set { _max = value; Invalidate(); } }

        public int Value
        {
            get { return _value; }
            set
            {
                int v = value;
                if (v < _min) v = _min;
                if (v > _max) v = _max;
                if (_value == v) return;
                _value = v;
                Invalidate();
                var h = ValueChanged;
                if (h != null) h(this, EventArgs.Empty);
            }
        }

        public event EventHandler ValueChanged;

        public FlatSlider()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer
                | ControlStyles.ResizeRedraw | ControlStyles.Selectable, true);
            Height = 24;
            Cursor = Cursors.Hand;
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left) { _drag = true; SetFromX(e.X); }
            base.OnMouseDown(e);
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            if (_drag) SetFromX(e.X);
            base.OnMouseMove(e);
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            _drag = false;
            base.OnMouseUp(e);
        }

        private void SetFromX(int x)
        {
            int pad = 8;
            int w = Width - pad * 2;
            if (w <= 0) return;
            double r = (x - pad) / (double)w;
            if (r < 0) r = 0;
            if (r > 1) r = 1;
            Value = _min + (int)Math.Round(r * (_max - _min));
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(Parent != null ? Parent.BackColor : Theme.Card);

            int pad = 8;
            int trackH = 4;
            int cy = Height / 2;
            Rectangle track = new Rectangle(pad, cy - trackH / 2, Width - pad * 2, trackH);

            using (GraphicsPath p = Ui.RoundRect(track, trackH / 2))
            using (SolidBrush b = new SolidBrush(Theme.SwitchOff))
                g.FillPath(b, p);

            double ratio = (_max == _min) ? 0 : (_value - _min) / (double)(_max - _min);
            int fw = (int)Math.Round(track.Width * ratio);
            if (fw > 0)
            {
                Rectangle fill = new Rectangle(track.X, track.Y, fw, trackH);
                using (GraphicsPath p = Ui.RoundRect(fill, trackH / 2))
                using (SolidBrush b = new SolidBrush(Theme.Green))
                    g.FillPath(b, p);
            }

            int knob = 14;
            int kx = track.X + fw - knob / 2;
            if (kx < 0) kx = 0;
            if (kx > Width - knob) kx = Width - knob;
            using (SolidBrush kb = new SolidBrush(Color.White))
                g.FillEllipse(kb, kx, cy - knob / 2, knob, knob);
            using (Pen kp = new Pen(Theme.Green, 2f))
                g.DrawEllipse(kp, kx + 1, cy - knob / 2 + 1, knob - 2, knob - 2);
        }
    }

    // ---------- Status chip (dot + text) ----------

    public class StatusChip : Control
    {
        private Color _dotColor = Color.Gray;

        public Color DotColor
        {
            get { return _dotColor; }
            set { _dotColor = value; Invalidate(); }
        }

        public StatusChip()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            Height = 24;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(Parent != null ? Parent.BackColor : Theme.Card);

            int d = 10;
            int cy = Height / 2;
            using (SolidBrush b = new SolidBrush(_dotColor))
                g.FillEllipse(b, 0, cy - d / 2, d, d);

            Rectangle r = new Rectangle(d + 8, 0, Width - d - 8, Height);
            TextRenderer.DrawText(g, Text, Font, r, Theme.Text,
                TextFormatFlags.VerticalCenter | TextFormatFlags.Left | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
        }
    }

    // ---------- Device row ----------

    public class DeviceRow : Control
    {
        private readonly ToggleSwitch _cycle;
        private readonly ToggleSwitch _mirror;
        private bool _isDefault;
        private bool _mirrorActive;
        private readonly string _deviceId;
        private readonly string _deviceName;

        public event EventHandler CycleChanged;
        public event EventHandler MirrorChanged;

        public string DeviceId { get { return _deviceId; } }
        public string DeviceName { get { return _deviceName; } }

        public bool IsDefault
        {
            get { return _isDefault; }
            set { _isDefault = value; Invalidate(); }
        }

        public bool MirrorActive
        {
            get { return _mirrorActive; }
            set { if (_mirrorActive != value) { _mirrorActive = value; Invalidate(); } }
        }

        public bool CycleChecked
        {
            get { return _cycle.Checked; }
            set { _cycle.SetCheckedSilent(value); }
        }

        public bool MirrorChecked
        {
            get { return _mirror.Checked; }
            set { _mirror.SetCheckedSilent(value); }
        }

        public bool MirrorEnabled
        {
            get { return _mirror.Enabled; }
            set { _mirror.Enabled = value; }
        }

        public DeviceRow(string id, string name)
        {
            _deviceId = id;
            _deviceName = name;
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            BackColor = Theme.Card;

            _cycle = new ToggleSwitch();
            _cycle.OnColor = Theme.Accent;
            _cycle.Size = new Size(42, 22);
            _cycle.CheckedChanged += delegate { var h = CycleChanged; if (h != null) h(this, EventArgs.Empty); };
            Controls.Add(_cycle);

            _mirror = new ToggleSwitch();
            _mirror.OnColor = Theme.Green;
            _mirror.Size = new Size(42, 22);
            _mirror.CheckedChanged += delegate { var h = MirrorChanged; if (h != null) h(this, EventArgs.Empty); };
            Controls.Add(_mirror);

            Height = 48;
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            if (_cycle == null || _mirror == null) return;
            int y = (Height - _cycle.Height) / 2;
            _mirror.Location = new Point(Width - 56, y);
            _cycle.Location = new Point(Width - 118, y);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(Theme.Card);

            if (_mirrorActive)
            {
                using (SolidBrush b = new SolidBrush(Theme.Green))
                    g.FillRectangle(b, 0, 8, 3, Height - 16);
            }
            else if (_isDefault)
            {
                using (SolidBrush b = new SolidBrush(Theme.Accent))
                    g.FillRectangle(b, 0, 8, 3, Height - 16);
            }

            int maxNameW = Width - 200;
            if (maxNameW < 60) maxNameW = 60;
            Rectangle nameRect = new Rectangle(16, 0, maxNameW, Height);
            TextRenderer.DrawText(g, _deviceName, Font, nameRect, Theme.Text,
                TextFormatFlags.VerticalCenter | TextFormatFlags.Left | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);

            if (_isDefault)
            {
                string badge = Loc.T("default_badge");
                Font bf = DeviceTable.SmallFont;
                Size bs = TextRenderer.MeasureText(badge, bf);
                int nw = TextRenderer.MeasureText(_deviceName, Font).Width;
                if (nw > maxNameW) nw = maxNameW;
                int bx = 16 + nw + 8;
                Rectangle br = new Rectangle(bx, (Height - 18) / 2, bs.Width + 12, 18);
                using (GraphicsPath p = Ui.RoundRect(br, 9))
                using (SolidBrush b = new SolidBrush(Theme.Accent))
                    g.FillPath(b, p);
                TextRenderer.DrawText(g, badge, bf, br, Color.White,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
            }

            using (Pen pen = new Pen(Theme.Divider))
                g.DrawLine(pen, 16, Height - 1, Width - 16, Height - 1);
        }
    }

    // ---------- Device table (card with header + scrollable rows) ----------

    public class DeviceTable : CardPanel
    {
        public readonly Panel Rows;
        public int HeaderHeight = 26;
        public int RowHeight = 48;
        public static readonly Font SmallFont = new Font("Segoe UI", 8.25f, FontStyle.Regular);
        private int _count;

        public DeviceTable()
        {
            Size = new Size(300, 300);
            Rows = new Panel();
            Rows.BackColor = Theme.Card;
            Rows.AutoScroll = true;
            Rows.Location = new Point(0, HeaderHeight);
            Rows.Size = new Size(Width, Height - HeaderHeight);
            Rows.Resize += delegate { LayoutRows(); };
            Controls.Add(Rows);
        }

        public void ClearRows()
        {
            while (Rows.Controls.Count > 0)
            {
                Control c = Rows.Controls[0];
                Rows.Controls.Remove(c);
                c.Dispose();
            }
            _count = 0;
            Rows.AutoScrollMinSize = new Size(0, 0);
            Rows.AutoScrollPosition = new Point(0, 0);
        }

        public void AddRow(DeviceRow row)
        {
            row.Width = Rows.ClientSize.Width;
            row.Location = new Point(0, _count * RowHeight);
            Rows.Controls.Add(row);
            _count++;
            Rows.AutoScrollMinSize = new Size(0, _count * RowHeight);
        }

        public void LayoutRows()
        {
            int w = Rows.ClientSize.Width;
            for (int i = 0; i < Rows.Controls.Count; i++)
            {
                Rows.Controls[i].Width = w;
                Rows.Controls[i].Location = new Point(0, i * RowHeight);
            }
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            if (Rows == null) return;
            Rows.Size = new Size(Width, Height - HeaderHeight);
            LayoutRows();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            Graphics g = e.Graphics;
            int rw = Rows != null ? Rows.ClientSize.Width : Width;
            int cycCenter = rw - 118 + 21;
            int mirCenter = rw - 56 + 21;
            Font f = SmallFont;
            TextFormatFlags left = TextFormatFlags.VerticalCenter | TextFormatFlags.Left | TextFormatFlags.NoPrefix;
            TextFormatFlags center = TextFormatFlags.VerticalCenter | TextFormatFlags.HorizontalCenter | TextFormatFlags.NoPrefix;
            TextRenderer.DrawText(g, Loc.T("col_devices"), f, new Rectangle(16, 0, 200, HeaderHeight), Theme.TextDim, left);
            TextRenderer.DrawText(g, Loc.T("col_cycle"), f, new Rectangle(cycCenter - 50, 0, 100, HeaderHeight), Theme.TextDim, center);
            TextRenderer.DrawText(g, Loc.T("col_mirror"), f, new Rectangle(mirCenter - 50, 0, 100, HeaderHeight), Theme.TextDim, center);
        }
    }

    // ---------- Hotkey box ----------

    public class HotkeyBox : Control
    {
        private string _prefix = "";
        private string _keyText = "";
        private bool _capturing;

        [DllImport("user32.dll")]
        private static extern short GetAsyncKeyState(int vKey);

        public event Action<uint, uint> Captured;
        public event Action NeedModifier;

        public HotkeyBox()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer
                | ControlStyles.ResizeRedraw | ControlStyles.Selectable, true);
            Cursor = Cursors.Hand;
            TabStop = true;
            Height = 36;
        }

        public void SetPrefix(string s) { _prefix = s; Invalidate(); }

        public void SetKeyText(string s)
        {
            _keyText = s;
            _capturing = false;
            Invalidate();
        }

        public static string Format(uint mods, uint key)
        {
            var parts = new List<string>();
            if ((mods & 0x2) != 0) parts.Add("Ctrl");
            if ((mods & 0x1) != 0) parts.Add("Alt");
            if ((mods & 0x4) != 0) parts.Add("Shift");
            if ((mods & 0x8) != 0) parts.Add("Win");
            parts.Add(((Keys)key).ToString());
            return string.Join(" + ", parts.ToArray());
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left)
            {
                Focus();
                _capturing = true;
                Invalidate();
            }
            base.OnMouseDown(e);
        }

        protected override void OnLostFocus(EventArgs e)
        {
            if (_capturing) { _capturing = false; Invalidate(); }
            base.OnLostFocus(e);
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            if (!_capturing) { base.OnKeyDown(e); return; }

            e.SuppressKeyPress = true;
            e.Handled = true;

            Keys k = e.KeyCode;
            if (k == Keys.Escape)
            {
                _capturing = false;
                Invalidate();
                return;
            }
            if (IsModifier(k)) return;

            uint mods = 0;
            if ((e.Modifiers & Keys.Control) != 0) mods |= 0x2;
            if ((e.Modifiers & Keys.Alt) != 0) mods |= 0x1;
            if ((e.Modifiers & Keys.Shift) != 0) mods |= 0x4;
            if (IsWinDown()) mods |= 0x8;

            if (mods == 0)
            {
                var nh = NeedModifier;
                if (nh != null) nh();
                return;
            }

            _capturing = false;
            _keyText = Format(mods, (uint)k);
            Invalidate();

            var h = Captured;
            if (h != null) h(mods, (uint)k);
        }

        private static bool IsModifier(Keys k)
        {
            return k == Keys.None || k == Keys.ControlKey || k == Keys.LControlKey || k == Keys.RControlKey ||
                   k == Keys.Menu || k == Keys.LMenu || k == Keys.RMenu ||
                   k == Keys.ShiftKey || k == Keys.LShiftKey || k == Keys.RShiftKey ||
                   k == Keys.LWin || k == Keys.RWin;
        }

        private static bool IsWinDown()
        {
            return (GetAsyncKeyState(0x5B) & 0x8000) != 0 || (GetAsyncKeyState(0x5C) & 0x8000) != 0;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(Parent != null ? Parent.BackColor : Theme.Card);

            Rectangle r = new Rectangle(0, 0, Width - 1, Height - 1);
            using (GraphicsPath p = Ui.RoundRect(r, 8))
            {
                using (SolidBrush b = new SolidBrush(Theme.Back)) g.FillPath(b, p);
                using (Pen pen = new Pen(_capturing ? Theme.Accent : Theme.CardBorder)) g.DrawPath(pen, p);
            }

            string keyText = _capturing ? Loc.T("hotkey_capturing") : _keyText;
            Color keyColor = _capturing ? Theme.TextDim : Theme.Text;

            TextRenderer.DrawText(g, _prefix, Font, new Rectangle(12, 0, 60, Height), Theme.TextDim,
                TextFormatFlags.VerticalCenter | TextFormatFlags.Left | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);

            Rectangle kr = new Rectangle(74, 6, Width - 74 - 10, Height - 12);
            using (GraphicsPath kp = Ui.RoundRect(kr, 6))
            using (SolidBrush kb = new SolidBrush(Theme.Card))
                g.FillPath(kb, kp);
            TextRenderer.DrawText(g, keyText, Font, kr, keyColor,
                TextFormatFlags.VerticalCenter | TextFormatFlags.Left | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
        }
    }

    // ---------- Frameless title bar (draggable) ----------

    public class TitleBar : Panel
    {
        public TitleBar()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            BackColor = Theme.Back;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.Clear(Theme.Back);
            using (Pen pen = new Pen(Theme.Divider))
                g.DrawLine(pen, 0, Height - 1, Width, Height - 1);
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left) DragForm();
            base.OnMouseDown(e);
        }

        public void DragForm()
        {
            Form f = FindForm();
            if (f == null) return;
            ReleaseCapture();
            SendMessage(f.Handle, 0x00A1, (IntPtr)0x2, IntPtr.Zero);
        }

        [DllImport("user32.dll")] private static extern bool ReleaseCapture();
        [DllImport("user32.dll")] private static extern IntPtr SendMessage(IntPtr hWnd, int msg, IntPtr wParam, IntPtr lParam);
    }
}
