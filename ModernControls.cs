using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace TrueStretchToggle
{
    internal static class NativeCursor
    {
        private const int IDC_HAND = 32649;

        [DllImport("user32.dll", CharSet = CharSet.Auto)]
        private static extern IntPtr LoadCursor(IntPtr hInstance, int lpCursorName);

        [DllImport("user32.dll")]
        private static extern IntPtr SetCursor(IntPtr hCursor);

        private static readonly IntPtr SystemHand = LoadCursor(IntPtr.Zero, IDC_HAND);

        public static void ApplyHand()
        {
            if (SystemHand != IntPtr.Zero)
            {
                SetCursor(SystemHand);
            }
        }
    }

    internal static class FluentFonts
    {
        private static readonly string BodyFamily = PickFamily("Segoe UI Variable Text", "Segoe UI");
        private static readonly string DisplayFamily = PickFamily("Segoe UI Variable Display", "Segoe UI");
        private static readonly string IconFamily = PickFamily("Segoe Fluent Icons", "Segoe MDL2 Assets");

        private static string PickFamily(string preferred, string fallback)
        {
            try
            {
                using (var f = new FontFamily(preferred))
                {
                    return f.Name;
                }
            }
            catch
            {
                return fallback;
            }
        }

        public static Font Display(float size, FontStyle style = FontStyle.Bold)
        {
            return new Font(DisplayFamily, size, style);
        }

        public static Font Body(float size, FontStyle style = FontStyle.Regular)
        {
            return new Font(BodyFamily, size, style);
        }

        public static Font Icon(float size)
        {
            return new Font(IconFamily, size, FontStyle.Regular);
        }
    }

    internal static class DrawUtils
    {
        public static GraphicsPath RoundedRect(Rectangle bounds, int radius)
        {
            int d = radius * 2;
            var path = new GraphicsPath();
            if (radius <= 0 || bounds.Width <= 0 || bounds.Height <= 0)
            {
                path.AddRectangle(bounds);
                return path;
            }
            if (d > bounds.Width) d = bounds.Width;
            if (d > bounds.Height) d = bounds.Height;
            path.AddArc(bounds.X, bounds.Y, d, d, 180, 90);
            path.AddArc(bounds.Right - d, bounds.Y, d, d, 270, 90);
            path.AddArc(bounds.Right - d, bounds.Bottom - d, d, d, 0, 90);
            path.AddArc(bounds.X, bounds.Bottom - d, d, d, 90, 90);
            path.CloseFigure();
            return path;
        }
    }

    internal class RoundedCard : Panel
    {
        public Color FillColor { get; set; }
        public Color StrokeColor { get; set; }
        public int CornerRadius { get; set; }

        public RoundedCard()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.SupportsTransparentBackColor, true);
            FillColor = Color.FromArgb(17, 17, 20);
            StrokeColor = Color.FromArgb(30, 30, 34);
            CornerRadius = 8;
            BackColor = Color.Transparent;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            var rect = new Rectangle(0, 0, Width - 1, Height - 1);
            using (var path = DrawUtils.RoundedRect(rect, CornerRadius))
            using (var brush = new SolidBrush(FillColor))
            using (var pen = new Pen(StrokeColor, 1f))
            {
                e.Graphics.FillPath(brush, path);
                e.Graphics.DrawPath(pen, path);
            }
        }
    }

    // Windows 11 Fluent TextBox with bottom focus accent bar + native placeholder cue
    internal class FluentInput : Panel
    {
        private const int EM_SETCUEBANNER = 0x1501;

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        private static extern IntPtr SendMessage(IntPtr hWnd, int msg, IntPtr wParam, string lParam);

        public TextBox InnerBox { get; private set; }
        public Color AccentColor { get; set; }
        private bool _focused;
        private readonly string _placeholder;

        public FluentInput(int width, string initialText, string placeholder = "")
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.SupportsTransparentBackColor, true);
            Size = new Size(width, 32);
            BackColor = Color.Transparent;
            AccentColor = Color.FromArgb(30, 144, 255);
            _placeholder = placeholder ?? "";

            InnerBox = new TextBox
            {
                Location = new Point(9, 7),
                Size = new Size(width - 18, 18),
                BackColor = Color.FromArgb(12, 12, 15),
                ForeColor = Color.FromArgb(245, 245, 248),
                BorderStyle = BorderStyle.None,
                Font = FluentFonts.Body(9.5f),
                Text = initialText
            };
            InnerBox.HandleCreated += (s, e) =>
            {
                if (!string.IsNullOrEmpty(_placeholder))
                {
                    SendMessage(InnerBox.Handle, EM_SETCUEBANNER, (IntPtr)1, _placeholder);
                }
            };
            InnerBox.GotFocus += (s, e) => { _focused = true; InnerBox.BackColor = Color.FromArgb(8, 8, 10); Invalidate(); };
            InnerBox.LostFocus += (s, e) => { _focused = false; InnerBox.BackColor = Color.FromArgb(12, 12, 15); Invalidate(); };
            Controls.Add(InnerBox);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            var rect = new Rectangle(0, 0, Width - 1, Height - 1);
            Color fill = _focused ? Color.FromArgb(8, 8, 10) : Color.FromArgb(12, 12, 15);
            Color border = Color.FromArgb(30, 30, 34);

            using (var path = DrawUtils.RoundedRect(rect, 5))
            using (var brush = new SolidBrush(fill))
            using (var pen = new Pen(border, 1f))
            {
                e.Graphics.FillPath(brush, path);
                e.Graphics.DrawPath(pen, path);
            }

            // Fluent bottom accent line
            int lineH = _focused ? 2 : 1;
            Color lineColor = _focused ? AccentColor : Color.FromArgb(148, 148, 148);
            using (var lineBrush = new SolidBrush(lineColor))
            {
                e.Graphics.FillRectangle(lineBrush, 2, Height - lineH - 1, Width - 4, lineH);
            }
        }
    }

    internal class StatusPill : Control
    {
        public Color PillBackColor { get; set; }
        public Color PillBorderColor { get; set; }

        public StatusPill()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.SupportsTransparentBackColor, true);
            PillBackColor = Color.FromArgb(38, 46, 54);
            PillBorderColor = Color.FromArgb(60, 74, 88);
            BackColor = Color.Transparent;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            var rect = new Rectangle(0, 0, Width - 1, Height - 1);
            int radius = Math.Max(4, (Height - 2) / 2);
            using (var path = DrawUtils.RoundedRect(rect, radius))
            using (var brush = new SolidBrush(PillBackColor))
            using (var pen = new Pen(PillBorderColor, 1f))
            {
                e.Graphics.FillPath(brush, path);
                e.Graphics.DrawPath(pen, path);
            }
            TextRenderer.DrawText(e.Graphics, Text, Font, rect, ForeColor,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
        }
    }

    internal class ModernButton : Control
    {
        private const int WM_SETCURSOR = 0x0020;

        public Color NormalColor { get; set; }
        public Color HoverColor { get; set; }
        public Color PressedColor { get; set; }
        public Color DisabledColor { get; set; }
        public Color DisabledForeColor { get; set; }
        public Color DisabledBorderColor { get; set; }
        public Color BorderColor { get; set; }
        public Color HoverBorderColor { get; set; }
        public Color TopHighlightColor { get; set; }
        public string IconGlyph { get; set; }
        public int CornerRadius { get; set; }

        private static readonly Font ButtonIconFont = FluentFonts.Icon(10f);

        private bool _hovered;
        private bool _pressed;

        public ModernButton()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.SupportsTransparentBackColor | ControlStyles.Selectable, true);
            NormalColor = Color.FromArgb(50, 50, 50);
            HoverColor = Color.FromArgb(60, 60, 60);
            PressedColor = Color.FromArgb(42, 42, 42);
            DisabledColor = Color.FromArgb(42, 42, 42);
            DisabledForeColor = Color.FromArgb(120, 120, 120);
            DisabledBorderColor = Color.FromArgb(56, 56, 56);
            BorderColor = Color.FromArgb(64, 64, 64);
            HoverBorderColor = Color.Empty;
            TopHighlightColor = Color.Transparent;
            ForeColor = Color.White;
            CornerRadius = 6;
            BackColor = Color.Transparent;
        }

        protected override void WndProc(ref Message m)
        {
            if (m.Msg == WM_SETCURSOR && Enabled)
            {
                NativeCursor.ApplyHand();
                m.Result = (IntPtr)1;
                return;
            }
            base.WndProc(ref m);
        }

        protected override void OnMouseEnter(EventArgs e) { _hovered = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { _hovered = false; _pressed = false; Invalidate(); base.OnMouseLeave(e); }
        protected override void OnMouseDown(MouseEventArgs e) { if (e.Button == MouseButtons.Left && Enabled) { _pressed = true; Invalidate(); } base.OnMouseDown(e); }
        protected override void OnMouseUp(MouseEventArgs e) { if (_pressed) { _pressed = false; Invalidate(); } base.OnMouseUp(e); }
        protected override void OnEnabledChanged(EventArgs e) { if (!Enabled) { _hovered = false; _pressed = false; } Invalidate(); base.OnEnabledChanged(e); }

        protected override void OnPaint(PaintEventArgs e)
        {
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            var rect = new Rectangle(0, 0, Width - 1, Height - 1);

            Color fill = !Enabled ? DisabledColor : (_pressed ? PressedColor : (_hovered ? HoverColor : NormalColor));
            Color textCol = Enabled ? ForeColor : DisabledForeColor;
            Color activeBorder = !Enabled ? DisabledBorderColor : ((_hovered && HoverBorderColor != Color.Empty) ? HoverBorderColor : BorderColor);

            using (var path = DrawUtils.RoundedRect(rect, CornerRadius))
            using (var brush = new SolidBrush(fill))
            {
                e.Graphics.FillPath(brush, path);
                if (activeBorder != Color.Transparent)
                {
                    using (var pen = new Pen(activeBorder, 1f))
                    {
                        e.Graphics.DrawPath(pen, path);
                    }
                }
                if (Enabled && !_pressed && TopHighlightColor != Color.Transparent)
                {
                    using (var hiPen = new Pen(TopHighlightColor, 1f))
                    {
                        e.Graphics.DrawLine(hiPen, CornerRadius, 0, Width - CornerRadius - 1, 0);
                    }
                }
            }

            if (!string.IsNullOrEmpty(IconGlyph))
            {
                var iconFont = ButtonIconFont;
                Size iconSz = TextRenderer.MeasureText(IconGlyph, iconFont, Size.Empty, TextFormatFlags.NoPadding);
                Size textSz = TextRenderer.MeasureText(Text, Font, Size.Empty, TextFormatFlags.NoPadding);
                int gap = string.IsNullOrEmpty(Text) ? 0 : 7;
                int totalW = iconSz.Width + gap + textSz.Width;
                int startX = (Width - totalW) / 2;

                var iconRect = new Rectangle(startX, 0, iconSz.Width + 2, Height);
                TextRenderer.DrawText(e.Graphics, IconGlyph, iconFont, iconRect, textCol,
                    TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);

                if (!string.IsNullOrEmpty(Text))
                {
                    var textRect = new Rectangle(startX + iconSz.Width + gap, 0, textSz.Width + 4, Height);
                    TextRenderer.DrawText(e.Graphics, Text, Font, textRect, textCol,
                        TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
                }
            }
            else
            {
                TextRenderer.DrawText(e.Graphics, Text, Font, rect, textCol,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine);
            }
        }
    }

    // Windows 11-style thin rounded vertical scrollbar
    internal class Win11ScrollBar : Control
    {
        public event EventHandler ScrollChanged;

        public Color TrackColor { get; set; }
        public Color ThumbColor { get; set; }
        public Color ThumbHoverColor { get; set; }
        public Color ThumbDragColor { get; set; }

        private int _maximum = 100;
        private int _largeChange = 10;
        private int _value = 0;

        private bool _hovered;
        private bool _dragging;
        private int _dragStartY;
        private int _dragStartVal;

        public int Maximum
        {
            get { return _maximum; }
            set { _maximum = Math.Max(0, value); ClampValue(); Invalidate(); }
        }

        public int LargeChange
        {
            get { return _largeChange; }
            set { _largeChange = Math.Max(1, value); ClampValue(); Invalidate(); }
        }

        public int Value
        {
            get { return _value; }
            set
            {
                int old = _value;
                _value = value;
                ClampValue();
                if (_value != old)
                {
                    Invalidate();
                    if (ScrollChanged != null) ScrollChanged(this, EventArgs.Empty);
                }
            }
        }

        public int MaxScrollValue
        {
            get { return Math.Max(0, _maximum - _largeChange); }
        }

        public Win11ScrollBar()
        {
            TrackColor = Color.FromArgb(10, 10, 12);
            ThumbColor = Color.FromArgb(46, 46, 54);
            ThumbHoverColor = Color.FromArgb(69, 69, 82);
            ThumbDragColor = Color.FromArgb(92, 92, 110);
            Width = 10;
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, true);
        }

        private void ClampValue()
        {
            if (_value < 0) _value = 0;
            int maxVal = MaxScrollValue;
            if (_value > maxVal) _value = maxVal;
        }

        private Rectangle GetThumbRect()
        {
            int trackH = Height - 6;
            if (trackH <= 0 || _maximum <= _largeChange) return Rectangle.Empty;

            float ratio = (float)_largeChange / (float)_maximum;
            int thumbH = Math.Max(22, (int)(trackH * ratio));
            if (thumbH > trackH) thumbH = trackH;

            int maxThumbY = trackH - thumbH;
            int thumbY = 3 + (MaxScrollValue > 0 ? (int)((float)_value / MaxScrollValue * maxThumbY) : 0);

            int barW = (_hovered || _dragging) ? 6 : 4;
            int barX = (Width - barW) / 2;
            return new Rectangle(barX, thumbY, barW, thumbH);
        }

        protected override void OnMouseEnter(EventArgs e) { _hovered = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { _hovered = false; Invalidate(); base.OnMouseLeave(e); }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            if (e.Button != MouseButtons.Left || MaxScrollValue <= 0) return;
            var thumb = GetThumbRect();
            if (thumb.Contains(e.Location) || (e.Y >= thumb.Top && e.Y <= thumb.Bottom))
            {
                _dragging = true;
                _dragStartY = e.Y;
                _dragStartVal = _value;
                Invalidate();
            }
            else
            {
                int trackH = Math.Max(1, Height - 6 - thumb.Height);
                float pct = (float)(e.Y - 3 - thumb.Height / 2) / trackH;
                Value = (int)Math.Round(pct * MaxScrollValue);
            }
            base.OnMouseDown(e);
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            if (_dragging && MaxScrollValue > 0)
            {
                var thumb = GetThumbRect();
                int trackH = Math.Max(1, Height - 6 - thumb.Height);
                int deltaY = e.Y - _dragStartY;
                int deltaVal = (int)Math.Round((float)deltaY / trackH * MaxScrollValue);
                Value = _dragStartVal + deltaVal;
            }
            base.OnMouseMove(e);
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            if (_dragging)
            {
                _dragging = false;
                Invalidate();
            }
            base.OnMouseUp(e);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            using (var bg = new SolidBrush(TrackColor))
            {
                e.Graphics.FillRectangle(bg, ClientRectangle);
            }

            if (MaxScrollValue <= 0) return;

            var thumb = GetThumbRect();
            if (thumb.IsEmpty) return;

            Color c = _dragging ? ThumbDragColor : (_hovered ? ThumbHoverColor : ThumbColor);
            using (var path = DrawUtils.RoundedRect(thumb, thumb.Width / 2))
            using (var brush = new SolidBrush(c))
            {
                e.Graphics.FillPath(brush, path);
            }
        }
    }

    // Windows 11 Settings-style preset list with 3px left accent indicator + rounded scrollbar
    internal class ModernPresetList : Control
    {
        private const int WM_SETCURSOR = 0x0020;

        public event EventHandler SelectedIndexChanged;
        public event EventHandler ItemDoubleClicked;

        public Color BgColor { get; set; }
        public Color SelectedBgColor { get; set; }
        public Color HoverBgColor { get; set; }
        public Color AccentBarColor { get; set; }
        public Color PrimaryTextColor { get; set; }
        public Color SecondaryTextColor { get; set; }
        public Color DimTextColor { get; set; }
        public Color CustomLabelColor { get; set; }
        public Color HzBadgeColor { get; set; }
        public Color ActiveBadgeColor { get; set; }

        public int ItemHeight { get; set; }

        private List<ResolutionPreset> _items = new List<ResolutionPreset>();
        private Dictionary<string, int> _hzCache = new Dictionary<string, int>();
        private Func<ResolutionPreset, bool> _isCurrentCheck;

        private static readonly Font BoldResFont = new Font("Consolas", 9.5f, FontStyle.Bold);
        private static readonly Font DescItemFont = FluentFonts.Body(8.8f);
        private static readonly Font HeaderItemFont = FluentFonts.Body(7.8f, FontStyle.Bold);
        private static readonly Font BadgeItemFont = new Font("Consolas", 8.2f, FontStyle.Bold);

        private int _selectedIndex = -1;
        private int _hoverIndex = -1;
        private int _scrollOffset = 0;

        private readonly Win11ScrollBar _scrollBar;

        public int SelectedIndex
        {
            get { return _selectedIndex; }
            set
            {
                if (value < -1 || value >= _items.Count) value = -1;
                if (value >= 0 && _items[value].IsHeader) return;
                if (_selectedIndex != value)
                {
                    _selectedIndex = value;
                    EnsureVisible(_selectedIndex);
                    Invalidate();
                    if (SelectedIndexChanged != null) SelectedIndexChanged(this, EventArgs.Empty);
                }
            }
        }

        public ModernPresetList()
        {
            BgColor = Color.FromArgb(10, 10, 12);
            SelectedBgColor = Color.FromArgb(26, 26, 31);
            HoverBgColor = Color.FromArgb(20, 20, 24);
            AccentBarColor = Color.FromArgb(30, 144, 255);
            PrimaryTextColor = Color.FromArgb(245, 245, 248);
            SecondaryTextColor = Color.FromArgb(154, 154, 166);
            DimTextColor = Color.FromArgb(94, 94, 106);
            CustomLabelColor = Color.FromArgb(30, 144, 255);
            HzBadgeColor = Color.FromArgb(30, 144, 255);
            ActiveBadgeColor = Color.FromArgb(108, 203, 95);
            ItemHeight = 30;

            BackColor = BgColor;
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.Selectable, true);

            _scrollBar = new Win11ScrollBar
            {
                Dock = DockStyle.Right,
                Width = 10,
                TrackColor = BgColor
            };
            _scrollBar.ScrollChanged += (s, e) =>
            {
                _scrollOffset = _scrollBar.Value;
                Invalidate();
            };
            Controls.Add(_scrollBar);
        }

        public void SetData(List<ResolutionPreset> items, Dictionary<string, int> hzCache, Func<ResolutionPreset, bool> isCurrentCheck)
        {
            _items = items ?? new List<ResolutionPreset>();
            _hzCache = hzCache ?? new Dictionary<string, int>();
            _isCurrentCheck = isCurrentCheck;
            if (_selectedIndex >= _items.Count || (_selectedIndex >= 0 && _items[_selectedIndex].IsHeader))
            {
                _selectedIndex = -1;
            }
            UpdateScrollBar();
            Invalidate();
        }

        public void RefreshVisuals()
        {
            UpdateScrollBar();
            Invalidate();
        }

        private void UpdateScrollBar()
        {
            int totalH = _items.Count * ItemHeight;
            _scrollBar.Maximum = totalH;
            _scrollBar.LargeChange = Math.Max(1, Height);
            _scrollOffset = _scrollBar.Value;
        }

        private void EnsureVisible(int index)
        {
            if (index < 0 || index >= _items.Count) return;
            int top = index * ItemHeight;
            int bottom = top + ItemHeight;
            if (top < _scrollOffset) _scrollBar.Value = top;
            else if (bottom > _scrollOffset + Height) _scrollBar.Value = bottom - Height;
        }

        protected override void OnResize(EventArgs e) { base.OnResize(e); UpdateScrollBar(); }

        protected override void WndProc(ref Message m)
        {
            if (m.Msg == WM_SETCURSOR && Enabled && _hoverIndex >= 0)
            {
                NativeCursor.ApplyHand();
                m.Result = (IntPtr)1;
                return;
            }
            base.WndProc(ref m);
        }

        protected override void OnMouseWheel(MouseEventArgs e)
        {
            if (_scrollBar.MaxScrollValue > 0)
            {
                int step = ItemHeight * 2;
                _scrollBar.Value = _scrollBar.Value - (e.Delta > 0 ? step : -step);
            }
            base.OnMouseWheel(e);
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            int idx = (e.Y + _scrollOffset) / ItemHeight;
            if (idx < 0 || idx >= _items.Count || e.X >= Width - _scrollBar.Width || _items[idx].IsHeader) idx = -1;
            if (_hoverIndex != idx) { _hoverIndex = idx; Invalidate(); }
            base.OnMouseMove(e);
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            if (_hoverIndex != -1) { _hoverIndex = -1; Invalidate(); }
            base.OnMouseLeave(e);
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            Focus();
            if (e.Button == MouseButtons.Left && e.X < Width - _scrollBar.Width)
            {
                int idx = (e.Y + _scrollOffset) / ItemHeight;
                if (idx >= 0 && idx < _items.Count && !_items[idx].IsHeader) SelectedIndex = idx;
            }
            base.OnMouseDown(e);
        }

        protected override void OnMouseDoubleClick(MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left && _selectedIndex >= 0 && !_items[_selectedIndex].IsHeader && e.X < Width - _scrollBar.Width)
            {
                if (ItemDoubleClicked != null) ItemDoubleClicked(this, EventArgs.Empty);
            }
            base.OnMouseDoubleClick(e);
        }

        protected override bool IsInputKey(Keys keyData)
        {
            if (keyData == Keys.Up || keyData == Keys.Down) return true;
            return base.IsInputKey(keyData);
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Down && _items.Count > 0)
            {
                int next = _selectedIndex + 1;
                while (next < _items.Count && _items[next].IsHeader) next++;
                if (next < _items.Count) SelectedIndex = next;
                e.Handled = true;
            }
            else if (e.KeyCode == Keys.Up && _items.Count > 0)
            {
                int prev = _selectedIndex - 1;
                while (prev >= 0 && _items[prev].IsHeader) prev--;
                if (prev >= 0) SelectedIndex = prev;
                e.Handled = true;
            }
            base.OnKeyDown(e);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            using (var bg = new SolidBrush(BgColor))
            {
                e.Graphics.FillRectangle(bg, ClientRectangle);
            }

            int rightEdge = Width - _scrollBar.Width - 2;
            var boldFont = BoldResFont;
            var descFont = DescItemFont;
            var headerFont = HeaderItemFont;
            var badgeFont = BadgeItemFont;
            for (int i = 0; i < _items.Count; i++)
            {
                int top = (i * ItemHeight) - _scrollOffset;
                if (top + ItemHeight < 0 || top > Height) continue;

                var preset = _items[i];
                if (preset.IsHeader)
                {
                    if (i > 0)
                    {
                        using (var sepPen = new Pen(Color.FromArgb(28, 28, 32), 1f))
                        {
                            e.Graphics.DrawLine(sepPen, 10, top + 3, rightEdge - 10, top + 3);
                        }
                    }
                    var hdrRect = new Rectangle(12, top + 3, rightEdge - 24, ItemHeight - 3);
                    TextRenderer.DrawText(e.Graphics, preset.Name, headerFont, hdrRect, DimTextColor,
                        TextFormatFlags.VerticalCenter | TextFormatFlags.Left | TextFormatFlags.NoPadding);
                    continue;
                }

                var rowRect = new Rectangle(2, top + 1, rightEdge - 4, ItemHeight - 2);
                if (i == _selectedIndex || i == _hoverIndex)
                {
                    Color fill = (i == _selectedIndex) ? SelectedBgColor : HoverBgColor;
                    using (var path = DrawUtils.RoundedRect(rowRect, 5))
                    using (var brush = new SolidBrush(fill))
                    {
                        e.Graphics.FillPath(brush, path);
                    }
                }

                // Signature Windows 11 3px vertical accent pill on selected item
                if (i == _selectedIndex)
                {
                    var pillRect = new Rectangle(4, top + 7, 3, ItemHeight - 14);
                    using (var pillPath = DrawUtils.RoundedRect(pillRect, 1))
                    using (var pillBrush = new SolidBrush(AccentBarColor))
                    {
                        e.Graphics.FillPath(pillBrush, pillPath);
                    }
                }

                string resStr = preset.Width + "x" + preset.Height;
                int hz = 0;
                _hzCache.TryGetValue(resStr, out hz);
                bool isCurrent = _isCurrentCheck != null && _isCurrentCheck(preset);

                var resRect = new Rectangle(14, top, 90, ItemHeight);
                TextRenderer.DrawText(e.Graphics, resStr, boldFont, resRect, PrimaryTextColor,
                    TextFormatFlags.VerticalCenter | TextFormatFlags.Left | TextFormatFlags.NoPadding);

                string badgeText;
                Color badgeColor;
                if (hz <= 0)
                {
                    badgeText = "Not Added";
                    badgeColor = DimTextColor;
                }
                else if (preset.RefreshRate > 0)
                {
                    badgeText = string.Format("{0}Hz", preset.RefreshRate);
                    badgeColor = HzBadgeColor;
                }
                else
                {
                    badgeText = string.Format("{0}Hz", hz);
                    badgeColor = HzBadgeColor;
                }
                Size badgeSize = TextRenderer.MeasureText(badgeText, badgeFont, Size.Empty, TextFormatFlags.NoPadding);
                int badgeX = rightEdge - badgeSize.Width - 10;
                var badgeRect = new Rectangle(badgeX, top, badgeSize.Width + 2, ItemHeight);
                TextRenderer.DrawText(e.Graphics, badgeText, badgeFont, badgeRect, badgeColor,
                    TextFormatFlags.VerticalCenter | TextFormatFlags.Right | TextFormatFlags.NoPadding);

                int descRight = badgeX - 10;
                if (isCurrent)
                {
                    string curText = "ACTIVE";
                    Size curSize = TextRenderer.MeasureText(curText, badgeFont, Size.Empty, TextFormatFlags.NoPadding);
                    int curX = badgeX - curSize.Width - 10;
                    var curRect = new Rectangle(curX, top, curSize.Width + 2, ItemHeight);
                    TextRenderer.DrawText(e.Graphics, curText, badgeFont, curRect, ActiveBadgeColor,
                        TextFormatFlags.VerticalCenter | TextFormatFlags.Right | TextFormatFlags.NoPadding);
                    descRight = curX - 10;
                }

                string label = preset.Name;
                var descRect = new Rectangle(108, top, Math.Max(40, descRight - 108), ItemHeight);
                TextRenderer.DrawText(e.Graphics, label, descFont, descRect,
                    preset.IsBuiltIn ? SecondaryTextColor : CustomLabelColor,
                    TextFormatFlags.VerticalCenter | TextFormatFlags.Left | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPadding);
            }
        }
    }

    // Read-only dark output log with Windows 11 rounded scrollbar
    internal class ModernLogBox : Panel
    {
        private const int EM_GETFIRSTVISIBLELINE = 0x00CE;
        private const int EM_LINESCROLL = 0x00B6;
        private const int EM_GETLINECOUNT = 0x00BA;

        [DllImport("user32.dll")]
        private static extern int SendMessage(IntPtr hWnd, int msg, IntPtr wParam, IntPtr lParam);

        private readonly RichTextBox _rtb;
        private readonly Win11ScrollBar _scrollBar;
        private bool _syncing;

        public ModernLogBox()
        {
            BackColor = Color.FromArgb(10, 10, 12);

            _scrollBar = new Win11ScrollBar
            {
                Dock = DockStyle.Right,
                Width = 10,
                TrackColor = BackColor
            };
            _scrollBar.ScrollChanged += OnScrollBarChanged;

            _rtb = new RichTextBox
            {
                Dock = DockStyle.Fill,
                BackColor = BackColor,
                ForeColor = Color.FromArgb(245, 245, 245),
                BorderStyle = BorderStyle.None,
                ReadOnly = true,
                Font = new Font("Consolas", 8.6f, FontStyle.Regular),
                ScrollBars = RichTextBoxScrollBars.None,
                WordWrap = true
            };
            _rtb.MouseWheel += OnRtbMouseWheel;
            _rtb.TextChanged += (s, e) => SyncScrollBar();
            _rtb.Resize += (s, e) => SyncScrollBar();

            Controls.Add(_rtb);
            Controls.Add(_scrollBar);
        }

        private int VisibleLineCount()
        {
            int lineH = Math.Max(12, _rtb.Font.Height + 2);
            return Math.Max(1, _rtb.ClientSize.Height / lineH);
        }

        private void SyncScrollBar()
        {
            if (_syncing || !_rtb.IsHandleCreated) return;
            _syncing = true;
            try
            {
                int totalLines = SendMessage(_rtb.Handle, EM_GETLINECOUNT, IntPtr.Zero, IntPtr.Zero);
                int firstLine = SendMessage(_rtb.Handle, EM_GETFIRSTVISIBLELINE, IntPtr.Zero, IntPtr.Zero);
                int vis = VisibleLineCount();

                _scrollBar.Maximum = totalLines;
                _scrollBar.LargeChange = vis;
                _scrollBar.Value = Math.Min(firstLine, _scrollBar.MaxScrollValue);
            }
            finally
            {
                _syncing = false;
            }
        }

        private void OnScrollBarChanged(object sender, EventArgs e)
        {
            if (_syncing || !_rtb.IsHandleCreated) return;
            _syncing = true;
            try
            {
                int currentFirst = SendMessage(_rtb.Handle, EM_GETFIRSTVISIBLELINE, IntPtr.Zero, IntPtr.Zero);
                int delta = _scrollBar.Value - currentFirst;
                if (delta != 0) SendMessage(_rtb.Handle, EM_LINESCROLL, IntPtr.Zero, (IntPtr)delta);
            }
            finally
            {
                _syncing = false;
            }
        }

        private void OnRtbMouseWheel(object sender, MouseEventArgs e)
        {
            int deltaLines = e.Delta > 0 ? -2 : 2;
            SendMessage(_rtb.Handle, EM_LINESCROLL, IntPtr.Zero, (IntPtr)deltaLines);
            SyncScrollBar();
        }

        public void AppendEntry(string time, string tag, string message, Color tagColor, Color dimColor, Color textColor)
        {
            _rtb.SelectionStart = _rtb.TextLength;
            _rtb.SelectionLength = 0;

            _rtb.SelectionColor = dimColor;
            _rtb.AppendText("[" + time + "] ");

            _rtb.SelectionColor = tagColor;
            _rtb.AppendText("[" + tag + "] ");

            _rtb.SelectionColor = textColor;
            _rtb.AppendText(message + Environment.NewLine);

            _rtb.SelectionStart = _rtb.TextLength;
            _rtb.ScrollToCaret();
            SyncScrollBar();
        }

        public void ClearLog()
        {
            _rtb.Clear();
            SyncScrollBar();
        }
    }
}
