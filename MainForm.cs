using System;
using System.Collections.Generic;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using Microsoft.Win32;

namespace TrueStretchToggle
{
    public class MainForm : Form
    {
        // Pure Near-Black OLED Dark Palette (#0A0A0C)
        private static readonly Color BgWindow = Color.FromArgb(10, 10, 12);
        private static readonly Color BgCard = Color.FromArgb(17, 17, 20);
        private static readonly Color BgSurface = Color.FromArgb(10, 10, 12);
        private static readonly Color BorderSubtle = Color.FromArgb(30, 30, 34);

        private static readonly Color TextPrimary = Color.FromArgb(245, 245, 248);
        private static readonly Color TextSecondary = Color.FromArgb(160, 160, 172);
        private static readonly Color TextTertiary = Color.FromArgb(102, 102, 114);

        // Unified Vivid Electric Blue (#1E90FF)
        private static readonly Color Win11Blue = Color.FromArgb(30, 144, 255);
        private static readonly Color Win11BlueLight = Color.FromArgb(30, 144, 255);

        // Soft Dark-Tinted Button Palettes
        private static readonly Color GreenBg = Color.FromArgb(16, 30, 22);
        private static readonly Color GreenHover = Color.FromArgb(22, 41, 30);
        private static readonly Color GreenPress = Color.FromArgb(12, 24, 18);
        private static readonly Color GreenBorder = Color.FromArgb(30, 61, 43);
        private static readonly Color GreenHoverBorder = Color.FromArgb(42, 86, 60);
        private static readonly Color GreenText = Color.FromArgb(62, 196, 114);

        private static readonly Color RedBg = Color.FromArgb(30, 18, 21);
        private static readonly Color RedHover = Color.FromArgb(42, 24, 28);
        private static readonly Color RedPress = Color.FromArgb(24, 14, 17);
        private static readonly Color RedBorder = Color.FromArgb(62, 32, 38);
        private static readonly Color RedHoverBorder = Color.FromArgb(88, 44, 52);
        private static readonly Color RedText = Color.FromArgb(201, 82, 82);

        private static readonly Color GrayBg = Color.FromArgb(26, 28, 33);
        private static readonly Color GrayHover = Color.FromArgb(35, 38, 45);
        private static readonly Color GrayPress = Color.FromArgb(21, 23, 27);
        private static readonly Color GrayBorder = Color.FromArgb(43, 46, 54);
        private static readonly Color GrayHoverBorder = Color.FromArgb(58, 62, 74);
        private static readonly Color GrayText = Color.FromArgb(216, 222, 233);

        // Win11 Semantic Status Colors
        private static readonly Color StatusGreen = Color.FromArgb(62, 196, 114);
        private static readonly Color StatusRed = Color.FromArgb(201, 82, 82);
        private static readonly Color StatusYellow = Color.FromArgb(229, 192, 80);

        // DWM Windows 11 APIs
        private const int DWMWA_USE_IMMERSIVE_DARK_MODE_BEFORE_20H1 = 19;
        private const int DWMWA_USE_IMMERSIVE_DARK_MODE = 20;
        private const int DWMWA_WINDOW_CORNER_PREFERENCE = 33;
        private const int DWMWA_CAPTION_COLOR = 35;
        private const int DWMWA_SYSTEMBACKDROP_TYPE = 38;
        private const int DWMWCP_ROUND = 2;

        [DllImport("dwmapi.dll")]
        private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int attrValue, int attrSize);

        // State
        private AppConfig _config;
        private readonly List<ResolutionPreset> _presets = new List<ResolutionPreset>();
        private readonly Dictionary<string, int> _presetHzCache = new Dictionary<string, int>();
        private DisplayModeInfo _currentMode;
        private DisplayModeInfo _nativeMode;
        private List<MonitorInfo> _monitors = new List<MonitorInfo>();
        private bool _busy;

        // Controls
        private StatusPill _statePill;
        private RoundedCard _statusCard;
        private RoundedCard _presetCard;
        private RoundedCard _outputCard;
        private Label _lblActiveRes;
        private Label _lblNativeRes;
        private Label _lblMonitorsSummary;
        private FlowLayoutPanel _monitorsPanel;

        private ModernPresetList _lstPresets;
        private FluentInput _inWidth;
        private FluentInput _inHeight;
        private FluentInput _inHz;
        private FluentInput _inLabel;
        private ModernButton _btnSavePreset;
        private ModernButton _btnDeletePreset;

        private ModernButton _btnApply;
        private ModernButton _btnRestore;
        private ModernButton _btnRefresh;

        private ModernLogBox _logBox;
        private ModernButton _btnClearLog;

        public MainForm()
        {
            Text = "True Stretch Toggler";
            StartPosition = FormStartPosition.CenterScreen;
            FormBorderStyle = FormBorderStyle.FixedSingle;
            MaximizeBox = false;
            BackColor = BgWindow;
            ForeColor = TextPrimary;
            Font = FluentFonts.Body(9.5f);
            ClientSize = new Size(612, 758);
            DoubleBuffered = true;

            BuildUi();
            Load += OnFormLoad;
            Shown += OnFormShown;
            FormClosed += OnFormClosed;
            SystemEvents.DisplaySettingsChanged += OnDisplaySettingsChanged;
        }

        private void OnFormClosed(object sender, FormClosedEventArgs e)
        {
            SystemEvents.DisplaySettingsChanged -= OnDisplaySettingsChanged;
        }

        private void OnDisplaySettingsChanged(object sender, EventArgs e)
        {
            if (_busy || IsDisposed || !IsHandleCreated) return;
            try
            {
                BeginInvoke((Action)(async () =>
                {
                    if (_busy || IsDisposed || !IsHandleCreated) return;
                    await RefreshStatusAsync(false);
                }));
            }
            catch { }
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            ApplyWindows11Chrome(Handle);
        }

        private static void ApplyWindows11Chrome(IntPtr handle)
        {
            try
            {
                int dark = 1;
                if (DwmSetWindowAttribute(handle, DWMWA_USE_IMMERSIVE_DARK_MODE, ref dark, sizeof(int)) != 0)
                {
                    DwmSetWindowAttribute(handle, DWMWA_USE_IMMERSIVE_DARK_MODE_BEFORE_20H1, ref dark, sizeof(int));
                }

                int corner = DWMWCP_ROUND;
                DwmSetWindowAttribute(handle, DWMWA_WINDOW_CORNER_PREFERENCE, ref corner, sizeof(int));

                // Match Windows 11 titlebar seamlessly to #0A0A0C (COLORREF = 0x00BBGGRR)
                int captionColor = 0x000C0A0A;
                DwmSetWindowAttribute(handle, DWMWA_CAPTION_COLOR, ref captionColor, sizeof(int));
            }
            catch { }
        }

        private void BuildUi()
        {
            int pad = 20;
            int contentW = ClientSize.Width - (pad * 2);

            // Header with Segoe Fluent Icon
            var lblHeaderIcon = new Label
            {
                Text = "\uE7F4",
                Font = FluentFonts.Icon(16f),
                ForeColor = Win11Blue,
                Location = new Point(pad, 18),
                Size = new Size(28, 28),
                TextAlign = ContentAlignment.MiddleLeft
            };
            Controls.Add(lblHeaderIcon);

            var lblTitle = new Label
            {
                Text = "True Stretch Toggler",
                Font = FluentFonts.Display(14f, FontStyle.Bold),
                ForeColor = TextPrimary,
                Location = new Point(pad + 32, 13),
                AutoSize = true
            };
            Controls.Add(lblTitle);

            var lblSub = new Label
            {
                Text = "Display & Monitor Settings",
                UseMnemonic = false,
                Font = FluentFonts.Body(8.5f),
                ForeColor = TextTertiary,
                Location = new Point(pad + 33, 39),
                AutoSize = true
            };
            Controls.Add(lblSub);

            _statePill = new StatusPill
            {
                Text = "Checking",
                Font = FluentFonts.Body(8.2f, FontStyle.Bold),
                ForeColor = GrayText,
                PillBackColor = GrayBg,
                PillBorderColor = GrayBorder,
                Size = new Size(96, 26),
                Location = new Point(ClientSize.Width - pad - 96, 22)
            };
            Controls.Add(_statePill);

            // 1. Display & Monitors Settings Card
            _statusCard = new RoundedCard
            {
                Location = new Point(pad, 68),
                Size = new Size(contentW, 136),
                FillColor = BgCard,
                StrokeColor = BorderSubtle,
                CornerRadius = 8
            };
            Controls.Add(_statusCard);

            AddStatusRow(_statusCard, "Active resolution", 14, out _lblActiveRes, Win11BlueLight);
            AddStatusRow(_statusCard, "Native resolution", 38, out _lblNativeRes, TextPrimary);
            AddStatusRow(_statusCard, "Present monitors", 62, out _lblMonitorsSummary, TextPrimary);

            _monitorsPanel = new FlowLayoutPanel
            {
                Location = new Point(14, 86),
                Size = new Size(contentW - 28, 42),
                FlowDirection = FlowDirection.TopDown,
                WrapContents = false,
                AutoScroll = false,
                BackColor = BgCard
            };
            _statusCard.Controls.Add(_monitorsPanel);

            // 2. Presets & Custom Card
            _presetCard = new RoundedCard
            {
                Location = new Point(pad, 214),
                Size = new Size(contentW, 320),
                FillColor = BgCard,
                StrokeColor = BorderSubtle,
                CornerRadius = 8
            };
            Controls.Add(_presetCard);

            AddSectionHeader(_presetCard, "\uE799", "Stretched resolution presets", 14, 11);

            var listFrame = new RoundedCard
            {
                Location = new Point(14, 34),
                Size = new Size(contentW - 28, 218),
                FillColor = BgSurface,
                StrokeColor = BorderSubtle,
                CornerRadius = 6
            };
            _presetCard.Controls.Add(listFrame);

            _lstPresets = new ModernPresetList
            {
                Location = new Point(4, 4),
                Size = new Size(listFrame.Width - 8, 210),
                BgColor = BgSurface
            };
            _lstPresets.SelectedIndexChanged += OnPresetSelected;
            _lstPresets.ItemDoubleClicked += (s, e) => { if (!_busy) OnApplyClick(s, e); };
            listFrame.Controls.Add(_lstPresets);

            // Mini Field Captions above Custom Inputs
            int capY = 259;
            var capFont = FluentFonts.Body(7.5f);
            _presetCard.Controls.Add(new Label { Text = "Width", Font = capFont, ForeColor = TextTertiary, Location = new Point(65, capY), AutoSize = true });
            _presetCard.Controls.Add(new Label { Text = "Height", Font = capFont, ForeColor = TextTertiary, Location = new Point(141, capY), AutoSize = true });
            _presetCard.Controls.Add(new Label { Text = "Rate (Hz)", Font = capFont, ForeColor = TextTertiary, Location = new Point(220, capY), AutoSize = true });
            _presetCard.Controls.Add(new Label { Text = "Preset name", Font = capFont, ForeColor = TextTertiary, Location = new Point(278, capY), AutoSize = true });

            // Custom Input Row (Width × Height @ Hz + Optional Label + Save/Delete)
            int rowY = 275;
            var lblCustom = new Label
            {
                Text = "Custom",
                Font = FluentFonts.Body(8.6f),
                ForeColor = TextSecondary,
                Location = new Point(14, rowY + 7),
                AutoSize = true
            };
            _presetCard.Controls.Add(lblCustom);

            _inWidth = new FluentInput(58, "1280", "W") { Location = new Point(64, rowY) };
            _presetCard.Controls.Add(_inWidth);

            var lblX = new Label
            {
                Text = "×",
                Font = FluentFonts.Body(10f),
                ForeColor = TextTertiary,
                Location = new Point(124, rowY + 5),
                AutoSize = true
            };
            _presetCard.Controls.Add(lblX);

            _inHeight = new FluentInput(58, "882", "H") { Location = new Point(140, rowY) };
            _presetCard.Controls.Add(_inHeight);

            var lblAt = new Label
            {
                Text = "@",
                Font = FluentFonts.Body(9f),
                ForeColor = TextTertiary,
                Location = new Point(201, rowY + 6),
                AutoSize = true
            };
            _presetCard.Controls.Add(lblAt);

            _inHz = new FluentInput(52, "", "Max") { Location = new Point(219, rowY) };
            _presetCard.Controls.Add(_inHz);

            _inLabel = new FluentInput(112, "", "Optional") { Location = new Point(277, rowY) };
            _presetCard.Controls.Add(_inLabel);

            var tip = new ToolTip();
            tip.SetToolTip(_inWidth.InnerBox, "Horizontal resolution in pixels (e.g. 1280)");
            tip.SetToolTip(_inHeight.InnerBox, "Vertical resolution in pixels (e.g. 882)");
            tip.SetToolTip(_inHz.InnerBox, "Refresh rate in Hz (leave blank for highest available)");
            tip.SetToolTip(_inLabel.InnerBox, "Optional name for saving this as a custom preset");

            _btnSavePreset = new ModernButton
            {
                Text = "Save",
                IconGlyph = "\uE74E",
                Location = new Point(395, rowY),
                Size = new Size(76, 32),
                NormalColor = GreenBg,
                HoverColor = GreenHover,
                PressedColor = GreenPress,
                BorderColor = GreenBorder,
                HoverBorderColor = GreenHoverBorder,
                TopHighlightColor = Color.Transparent,
                ForeColor = GreenText,
                Font = FluentFonts.Body(8.6f, FontStyle.Bold),
                CornerRadius = 6
            };
            _btnSavePreset.Click += OnSaveCustomPresetClick;
            _presetCard.Controls.Add(_btnSavePreset);

            _btnDeletePreset = new ModernButton
            {
                Text = "Delete",
                IconGlyph = "\uE74D",
                Location = new Point(477, rowY),
                Size = new Size(81, 32),
                NormalColor = RedBg,
                HoverColor = RedHover,
                PressedColor = RedPress,
                DisabledColor = Color.FromArgb(24, 16, 18),
                DisabledForeColor = Color.FromArgb(117, 61, 64),
                DisabledBorderColor = Color.FromArgb(46, 27, 31),
                BorderColor = RedBorder,
                HoverBorderColor = RedHoverBorder,
                TopHighlightColor = Color.Transparent,
                ForeColor = RedText,
                Font = FluentFonts.Body(8.8f, FontStyle.Bold),
                CornerRadius = 6,
                Enabled = false
            };
            _btnDeletePreset.Click += OnDeleteCustomPresetClick;
            _presetCard.Controls.Add(_btnDeletePreset);

            // 3. Action Buttons Row (Apply = Green, Restore & Refresh = Gray)
            int btnY = 544;
            _btnApply = new ModernButton
            {
                Text = "Apply True Stretch",
                IconGlyph = "\uE799",
                Location = new Point(pad, btnY),
                Size = new Size(216, 38),
                NormalColor = GreenBg,
                HoverColor = GreenHover,
                PressedColor = GreenPress,
                BorderColor = GreenBorder,
                HoverBorderColor = GreenHoverBorder,
                TopHighlightColor = Color.Transparent,
                ForeColor = GreenText,
                Font = FluentFonts.Body(9.5f, FontStyle.Bold),
                CornerRadius = 6
            };
            _btnApply.Click += OnApplyClick;
            Controls.Add(_btnApply);

            _btnRestore = new ModernButton
            {
                Text = "Restore Native Resolution",
                IconGlyph = "\uE7A7",
                Location = new Point(pad + 226, btnY),
                Size = new Size(236, 38),
                NormalColor = GrayBg,
                HoverColor = GrayHover,
                PressedColor = GrayPress,
                BorderColor = GrayBorder,
                HoverBorderColor = GrayHoverBorder,
                TopHighlightColor = Color.Transparent,
                ForeColor = GrayText,
                Font = FluentFonts.Body(9.3f, FontStyle.Bold),
                CornerRadius = 6
            };
            _btnRestore.Click += OnRestoreClick;
            Controls.Add(_btnRestore);

            _btnRefresh = new ModernButton
            {
                Text = "Refresh",
                IconGlyph = "\uE72C",
                Location = new Point(pad + 472, btnY),
                Size = new Size(contentW - 472, 38),
                NormalColor = GrayBg,
                HoverColor = GrayHover,
                PressedColor = GrayPress,
                BorderColor = GrayBorder,
                HoverBorderColor = GrayHoverBorder,
                TopHighlightColor = Color.Transparent,
                ForeColor = GrayText,
                Font = FluentFonts.Body(9f, FontStyle.Bold),
                CornerRadius = 6
            };
            _btnRefresh.Click += (s, e) => RefreshStatus(true);
            Controls.Add(_btnRefresh);

            // 4. Output Log Card
            _outputCard = new RoundedCard
            {
                Location = new Point(pad, 594),
                Size = new Size(contentW, 144),
                FillColor = BgCard,
                StrokeColor = BorderSubtle,
                CornerRadius = 8
            };
            Controls.Add(_outputCard);

            AddSectionHeader(_outputCard, "\uE756", "Output", 14, 10);

            _btnClearLog = new ModernButton
            {
                Text = "Clear",
                Location = new Point(contentW - 68, 7),
                Size = new Size(54, 22),
                NormalColor = GrayBg,
                HoverColor = GrayHover,
                PressedColor = GrayPress,
                BorderColor = GrayBorder,
                HoverBorderColor = GrayHoverBorder,
                TopHighlightColor = Color.Transparent,
                ForeColor = GrayText,
                Font = FluentFonts.Body(8f, FontStyle.Bold),
                CornerRadius = 5
            };
            _btnClearLog.Click += (s, e) => _logBox.ClearLog();
            _outputCard.Controls.Add(_btnClearLog);

            var logFrame = new RoundedCard
            {
                Location = new Point(14, 34),
                Size = new Size(contentW - 28, 98),
                FillColor = BgSurface,
                StrokeColor = BorderSubtle,
                CornerRadius = 6
            };
            _outputCard.Controls.Add(logFrame);

            _logBox = new ModernLogBox
            {
                Location = new Point(6, 5),
                Size = new Size(logFrame.Width - 10, logFrame.Height - 10)
            };
            logFrame.Controls.Add(_logBox);
        }

        private void AddSectionHeader(Control parent, string glyph, string text, int x, int y)
        {
            var icon = new Label
            {
                Text = glyph,
                Font = FluentFonts.Icon(9.5f),
                ForeColor = TextSecondary,
                Location = new Point(x, y + 1),
                Size = new Size(18, 18)
            };
            parent.Controls.Add(icon);

            var lbl = new Label
            {
                Text = text,
                Font = FluentFonts.Body(9f, FontStyle.Bold),
                ForeColor = TextPrimary,
                Location = new Point(x + 20, y - 1),
                AutoSize = true
            };
            parent.Controls.Add(lbl);
        }

        private void AddStatusRow(Control parent, string label, int y, out Label valueLabel, Color valueColor)
        {
            var lbl = new Label
            {
                Text = label,
                Font = FluentFonts.Body(9.2f),
                ForeColor = TextSecondary,
                Location = new Point(16, y),
                Size = new Size(135, 20)
            };
            parent.Controls.Add(lbl);

            valueLabel = new Label
            {
                Text = "...",
                Font = FluentFonts.Body(9.2f, FontStyle.Bold),
                ForeColor = valueColor,
                Location = new Point(156, y),
                Size = new Size(parent.Width - 172, 20)
            };
            parent.Controls.Add(valueLabel);
        }

        private void OnFormLoad(object sender, EventArgs e)
        {
            string cfgErr;
            _config = ConfigManager.Load(out cfgErr);
            if (!string.IsNullOrEmpty(cfgErr))
            {
                Log("!", "Config load warning: " + cfgErr, StatusYellow);
            }
            else
            {
                Log("*", "Config loaded: " + ConfigManager.ConfigPath, TextTertiary);
            }

            RebuildPresetList();
            _inWidth.InnerBox.Text = _config.LastWidth.ToString();
            _inHeight.InnerBox.Text = _config.LastHeight.ToString();
            _inHz.InnerBox.Text = _config.LastHz > 0 ? _config.LastHz.ToString() : "";
            SelectMatchingPreset(_config.LastWidth, _config.LastHeight);
        }

        private async void OnFormShown(object sender, EventArgs e)
        {
            await RefreshStatusAsync(false);
        }

        private bool IsPresetActive(ResolutionPreset preset)
        {
            if (!_currentMode.Valid || _monitors.Count == 0) return false;
            foreach (var m in _monitors)
            {
                if (!m.IsDisabled) return false;
            }
            return _currentMode.Width == preset.Width && _currentMode.Height == preset.Height;
        }

        private void RebuildPresetList()
        {
            _presets.Clear();

            var builtIns = ConfigManager.GetBuiltInPresets();
            builtIns.Sort((a, b) =>
            {
                int cmpW = b.Width.CompareTo(a.Width);
                if (cmpW != 0) return cmpW;
                return b.Height.CompareTo(a.Height);
            });

            _presets.Add(ResolutionPreset.Header("DEFAULT PRESETS"));
            _presets.AddRange(builtIns);

            if (_config != null && _config.CustomPresets != null && _config.CustomPresets.Count > 0)
            {
                var customs = new List<ResolutionPreset>();
                foreach (var cp in _config.CustomPresets)
                {
                    customs.Add(new ResolutionPreset(cp.Name, cp.Width, cp.Height, false, cp.Hz));
                }
                customs.Sort((a, b) =>
                {
                    int cmpW = b.Width.CompareTo(a.Width);
                    if (cmpW != 0) return cmpW;
                    int cmpH = b.Height.CompareTo(a.Height);
                    if (cmpH != 0) return cmpH;
                    return string.Compare(a.Name, b.Name, StringComparison.OrdinalIgnoreCase);
                });

                _presets.Add(ResolutionPreset.Header("CUSTOM PRESETS"));
                _presets.AddRange(customs);
            }

            _lstPresets.SetData(_presets, _presetHzCache, IsPresetActive);
            UpdateDeleteButtonState();
        }

        private void UpdateDeleteButtonState()
        {
            bool canDelete = !_busy &&
                             _lstPresets.SelectedIndex >= 0 &&
                             _lstPresets.SelectedIndex < _presets.Count &&
                             !_presets[_lstPresets.SelectedIndex].IsHeader &&
                             !_presets[_lstPresets.SelectedIndex].IsBuiltIn;
            _btnDeletePreset.Enabled = canDelete;
        }

        private void SelectMatchingPreset(int w, int h)
        {
            for (int i = 0; i < _presets.Count; i++)
            {
                if (!_presets[i].IsHeader && _presets[i].Width == w && _presets[i].Height == h)
                {
                    _lstPresets.SelectedIndex = i;
                    UpdateDeleteButtonState();
                    return;
                }
            }
        }

        private void SelectCustomPreset(int w, int h, string name)
        {
            for (int i = 0; i < _presets.Count; i++)
            {
                if (!_presets[i].IsHeader && !_presets[i].IsBuiltIn &&
                    _presets[i].Width == w && _presets[i].Height == h && _presets[i].Name == name)
                {
                    _lstPresets.SelectedIndex = i;
                    UpdateDeleteButtonState();
                    return;
                }
            }
        }

        private async Task RefreshStatusAsync(bool logAction)
        {
            DisplaySnapshot snap = null;
            List<MonitorInfo> mons = null;
            await Task.Run(() =>
            {
                snap = DisplayService.GetSnapshot();
                mons = MonitorService.GetPresentMonitors();
            });
            ApplySnapshot(snap, mons, logAction);
        }

        private void RefreshStatus(bool logAction)
        {
            var snap = DisplayService.GetSnapshot();
            var mons = MonitorService.GetPresentMonitors();
            ApplySnapshot(snap, mons, logAction);
        }

        private void ApplySnapshot(DisplaySnapshot snap, List<MonitorInfo> mons, bool logAction)
        {
            if (IsDisposed || !IsHandleCreated || snap == null) return;
            _currentMode = snap.CurrentMode;
            _nativeMode = snap.NativeMode;
            _monitors = mons ?? new List<MonitorInfo>();

            _presetHzCache.Clear();
            foreach (var kv in snap.MaxHzByRes)
            {
                _presetHzCache[kv.Key] = kv.Value;
            }

            _lblActiveRes.Text = _currentMode.ToString();
            _lblNativeRes.Text = _nativeMode.ToString();

            int disabledCount = 0;
            foreach (var m in _monitors)
            {
                if (m.IsDisabled) disabledCount++;
            }

            if (_monitors.Count == 0)
            {
                _lblMonitorsSummary.Text = "None Detected";
                _lblMonitorsSummary.ForeColor = StatusRed;
            }
            else if (disabledCount == _monitors.Count)
            {
                _lblMonitorsSummary.Text = string.Format("All Disabled ({0}/{1})", disabledCount, _monitors.Count);
                _lblMonitorsSummary.ForeColor = StatusRed;
            }
            else if (disabledCount == 0)
            {
                _lblMonitorsSummary.Text = string.Format("All Enabled ({0}/{1})", _monitors.Count, _monitors.Count);
                _lblMonitorsSummary.ForeColor = StatusGreen;
            }
            else
            {
                _lblMonitorsSummary.Text = string.Format("Mixed ({0} Disabled / {1} Enabled)", disabledCount, _monitors.Count - disabledCount);
                _lblMonitorsSummary.ForeColor = StatusYellow;
            }

            bool allDisabled = _monitors.Count > 0 && disabledCount == _monitors.Count;
            bool allEnabled = _monitors.Count > 0 && disabledCount == 0;
            bool isNativeRes = _currentMode.Valid && _nativeMode.Valid &&
                               _currentMode.Width == _nativeMode.Width &&
                               _currentMode.Height == _nativeMode.Height;

            if (allDisabled && !isNativeRes)
            {
                _statePill.Text = "Stretched";
                _statePill.ForeColor = GreenText;
                _statePill.PillBackColor = GreenBg;
                _statePill.PillBorderColor = GreenBorder;
            }
            else if (allEnabled && isNativeRes)
            {
                _statePill.Text = "Native";
                _statePill.ForeColor = Color.FromArgb(56, 166, 255);
                _statePill.PillBackColor = Color.FromArgb(15, 43, 82);
                _statePill.PillBorderColor = Color.FromArgb(30, 144, 255);
            }
            else
            {
                _statePill.Text = "Mixed";
                _statePill.ForeColor = StatusYellow;
                _statePill.PillBackColor = Color.FromArgb(36, 31, 16);
                _statePill.PillBorderColor = Color.FromArgb(68, 58, 28);
            }
            _statePill.Invalidate();

            // Dynamically fit any number of detected monitors (1, 2, 3, 4+)
            int visibleMonitors = Math.Max(1, Math.Min(_monitors.Count, 6));
            int monPanelH = visibleMonitors * 21;
            int newStatusH = 94 + monPanelH;
            if (_statusCard.Height != newStatusH)
            {
                int delta = newStatusH - _statusCard.Height;
                _statusCard.Height = newStatusH;
                _monitorsPanel.Height = monPanelH;
                _presetCard.Top += delta;
                _btnApply.Top += delta;
                _btnRestore.Top += delta;
                _btnRefresh.Top += delta;
                _outputCard.Top += delta;
                ClientSize = new Size(ClientSize.Width, ClientSize.Height + delta);
            }

            _monitorsPanel.SuspendLayout();
            foreach (Control oldCtrl in _monitorsPanel.Controls)
            {
                oldCtrl.Dispose();
            }
            _monitorsPanel.Controls.Clear();
            foreach (var m in _monitors)
            {
                var row = new Label
                {
                    AutoSize = true,
                    Font = FluentFonts.Body(8.5f),
                    ForeColor = m.IsDisabled ? StatusRed : StatusGreen,
                    Text = string.Format("  ●  {0}  —  {1}", m.Name, m.IsDisabled ? "Disabled" : "Enabled"),
                    Margin = new Padding(0, 1, 0, 1)
                };
                _monitorsPanel.Controls.Add(row);
            }
            _monitorsPanel.ResumeLayout();

            _lstPresets.RefreshVisuals();

            if (logAction)
            {
                Log("*", string.Format("Refreshed: Active {0}, Native {1}, Monitors {2}/{3} disabled.",
                    _currentMode, _nativeMode, disabledCount, _monitors.Count), Win11BlueLight);
            }
        }

        private void OnPresetSelected(object sender, EventArgs e)
        {
            if (_lstPresets.SelectedIndex < 0 || _lstPresets.SelectedIndex >= _presets.Count || _presets[_lstPresets.SelectedIndex].IsHeader)
            {
                _btnDeletePreset.Enabled = false;
                return;
            }

            var preset = _presets[_lstPresets.SelectedIndex];
            _inWidth.InnerBox.Text = preset.Width.ToString();
            _inHeight.InnerBox.Text = preset.Height.ToString();
            _inHz.InnerBox.Text = preset.RefreshRate > 0 ? preset.RefreshRate.ToString() : "";
            UpdateDeleteButtonState();
        }

        private void OnSaveCustomPresetClick(object sender, EventArgs e)
        {
            int w, h, hz;
            if (!TryParseCustomInput(out w, out h, out hz)) return;

            string label = _inLabel.InnerBox.Text.Trim();
            if (string.IsNullOrEmpty(label))
            {
                label = hz > 0
                    ? string.Format("Custom ({0}x{1} @{2}Hz)", w, h, hz)
                    : string.Format("Custom ({0}x{1})", w, h);
            }

            bool duplicate = _config.CustomPresets.Exists(p =>
                p.Width == w && p.Height == h && p.Hz == hz &&
                string.Equals(p.Name, label, StringComparison.OrdinalIgnoreCase));
            if (duplicate)
            {
                Log("-", string.Format("Preset {0}x{1} ({2}) already exists.", w, h, label), StatusYellow);
                SelectCustomPreset(w, h, label);
                return;
            }

            _config.CustomPresets.Add(new SavedPresetDto { Name = label, Width = w, Height = h, Hz = hz });
            _config.LastWidth = w;
            _config.LastHeight = h;
            _config.LastHz = hz;

            string err;
            if (ConfigManager.Save(_config, out err))
            {
                _inLabel.InnerBox.Text = "";
                RebuildPresetList();
                RefreshStatus(false);
                SelectCustomPreset(w, h, label);
                string hzNote = hz > 0 ? (" @" + hz + "Hz") : " (Max Hz)";
                Log("+", string.Format("Saved custom preset: {0}x{1}{2} ({3}).", w, h, hzNote, label), StatusGreen);
            }
            else
            {
                Log("!", "Failed to save config.json: " + err, StatusRed);
            }
        }

        private void OnDeleteCustomPresetClick(object sender, EventArgs e)
        {
            if (_lstPresets.SelectedIndex < 0 || _lstPresets.SelectedIndex >= _presets.Count) return;
            var preset = _presets[_lstPresets.SelectedIndex];
            if (preset.IsHeader || preset.IsBuiltIn) return;

            int customIdx = _config.CustomPresets.FindIndex(p =>
                p.Width == preset.Width && p.Height == preset.Height && p.Hz == preset.RefreshRate && p.Name == preset.Name);
            if (customIdx >= 0)
            {
                _config.CustomPresets.RemoveAt(customIdx);
                string err;
                if (ConfigManager.Save(_config, out err))
                {
                    RebuildPresetList();
                    RefreshStatus(false);
                    Log("-", string.Format("Deleted custom preset: {0}x{1} ({2}).", preset.Width, preset.Height, preset.Name), StatusYellow);
                }
                else
                {
                    Log("!", "Failed to update config.json: " + err, StatusRed);
                }
            }
        }

        private bool TryParseCustomInput(out int w, out int h, out int hz)
        {
            w = 0;
            h = 0;
            hz = 0;
            if (!int.TryParse(_inWidth.InnerBox.Text.Trim(), out w) || !int.TryParse(_inHeight.InnerBox.Text.Trim(), out h) || w < 320 || h < 200)
            {
                Log("!", "Invalid resolution. Enter numeric Width (>= 320) and Height (>= 200).", StatusRed);
                return false;
            }
            string hzText = _inHz.InnerBox.Text.Trim();
            if (!string.IsNullOrEmpty(hzText))
            {
                if (!int.TryParse(hzText, out hz) || hz < 24 || hz > 1000)
                {
                    Log("!", "Invalid refresh rate. Leave blank for Max Hz, or enter a number between 24 and 1000.", StatusRed);
                    return false;
                }
            }
            return true;
        }

        private void SetBusy(bool busy)
        {
            if (IsDisposed || !IsHandleCreated) return;
            _busy = busy;
            ActiveControl = null;
            _btnApply.Enabled = !busy;
            _btnRestore.Enabled = !busy;
            _btnRefresh.Enabled = !busy;
            _btnSavePreset.Enabled = !busy;
            _lstPresets.Enabled = !busy;
            _inWidth.Enabled = !busy;
            _inHeight.Enabled = !busy;
            _inHz.Enabled = !busy;
            _inLabel.Enabled = !busy;
            UpdateDeleteButtonState();
            if (!busy) ActiveControl = null;
            Cursor = busy ? Cursors.WaitCursor : Cursors.Default;
        }

        private async void OnApplyClick(object sender, EventArgs e)
        {
            int targetW, targetH, targetHz;
            if (!TryParseCustomInput(out targetW, out targetH, out targetHz)) return;

            // Pre-check mode availability before touching monitors
            string checkErr;
            if (!DisplayService.CheckModeAvailable(targetW, targetH, targetHz, out checkErr))
            {
                Log("!", checkErr, StatusRed);
                return;
            }

            _config.LastWidth = targetW;
            _config.LastHeight = targetH;
            _config.LastHz = targetHz;
            string cfgErr;
            ConfigManager.Save(_config, out cfgErr);

            SetBusy(true);
            string hzLabel = targetHz > 0 ? (targetHz + "Hz") : "highest Hz";
            Log("*", string.Format("Applying True Stretch ({0}x{1} @ {2})...", targetW, targetH, hzLabel), Win11BlueLight);

            await Task.Run(() =>
            {
                bool anyChanged;
                var monResults = MonitorService.SetAllPresentMonitors(false, out anyChanged);
                foreach (var r in monResults)
                {
                    LogAsync(r.Level == "OK" ? "+" : (r.Level == "SKIP" ? "-" : "!"), r.Message,
                        r.Level == "OK" ? StatusGreen : (r.Level == "SKIP" ? StatusYellow : StatusRed));
                }

                if (anyChanged) Thread.Sleep(500);

                string resMsg;
                bool ok = DisplayService.SetResolution(targetW, targetH, targetHz, true, out resMsg);
                LogAsync(ok ? "+" : "!", resMsg, ok ? StatusGreen : StatusRed);

                // Auto-rollback monitors if switching resolution failed after disabling them
                if (!ok && anyChanged)
                {
                    LogAsync("*", "Rolling back: re-enabling monitors...", StatusYellow);
                    bool rbChanged;
                    var rbResults = MonitorService.SetAllPresentMonitors(true, out rbChanged);
                    foreach (var r in rbResults)
                    {
                        LogAsync(r.Level == "OK" ? "+" : (r.Level == "SKIP" ? "-" : "!"), r.Message,
                            r.Level == "OK" ? StatusGreen : (r.Level == "SKIP" ? StatusYellow : StatusRed));
                    }
                }
            });

            if (!IsDisposed && IsHandleCreated)
            {
                RefreshStatus(false);
                SetBusy(false);
            }
        }

        private async void OnRestoreClick(object sender, EventArgs e)
        {
            SetBusy(true);
            Log("*", "Restoring monitors and native resolution...", Win11BlueLight);

            await Task.Run(() =>
            {
                bool anyChanged;
                var monResults = MonitorService.SetAllPresentMonitors(true, out anyChanged);
                foreach (var r in monResults)
                {
                    LogAsync(r.Level == "OK" ? "+" : (r.Level == "SKIP" ? "-" : "!"), r.Message,
                        r.Level == "OK" ? StatusGreen : (r.Level == "SKIP" ? StatusYellow : StatusRed));
                }

                if (anyChanged) Thread.Sleep(800);

                var native = DisplayService.GetNativeMode();
                if (!native.Valid)
                {
                    LogAsync("!", "Could not auto-detect native resolution.", StatusRed);
                    return;
                }

                string resMsg;
                bool ok = DisplayService.SetResolution(native.Width, native.Height, 0, false, out resMsg);
                LogAsync(ok ? "+" : "!", resMsg, ok ? StatusGreen : StatusRed);
            });

            if (!IsDisposed && IsHandleCreated)
            {
                RefreshStatus(false);
                SetBusy(false);
            }
        }

        private void LogAsync(string tag, string message, Color color)
        {
            if (IsDisposed || !IsHandleCreated) return;
            try
            {
                if (InvokeRequired)
                {
                    BeginInvoke((Action)(() =>
                    {
                        if (!IsDisposed && IsHandleCreated) Log(tag, message, color);
                    }));
                }
                else
                {
                    Log(tag, message, color);
                }
            }
            catch { }
        }

        private void Log(string tag, string message, Color color)
        {
            _logBox.AppendEntry(DateTime.Now.ToString("HH:mm:ss"), tag, message, color, TextTertiary, TextPrimary);
        }
    }
}
