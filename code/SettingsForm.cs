using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Globalization;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace AwToolInputVision
{
    sealed class SettingsForm : Form
    {
        const int CaptionColor = 35;
        const int CaptionText = 36;
        const int CaptionBorder = 34;
        const int ImmersiveDark = 20;
        const int ImmersiveDarkOld = 19;
        const int ColorDefault = unchecked((int)0xFFFFFFFF);

        readonly AppSettings _settings;
        readonly AccentSlider _clear = new AccentSlider();
        readonly AccentSlider _fade = new AccentSlider();
        readonly AccentSlider _visible = new AccentSlider();
        readonly AccentSlider _scale = new AccentSlider();
        readonly AccentSlider _weight = new AccentSlider();
        readonly AccentCheck _outline = new AccentCheck();
        readonly AccentCheck _blackOutline = new AccentCheck();
        readonly ThemeSwitch _mode = new ThemeSwitch();
        readonly Panel _swatch = new Panel();
        readonly Button _palette = new Button();
        readonly Button _acid = new Button();
        readonly Label _rgb = new Label();
        readonly Label _clearValue = new Label();
        readonly Label _fadeValue = new Label();
        readonly Label _visibleValue = new Label();
        readonly Label _scaleValue = new Label();
        readonly Label _weightValue = new Label();
        readonly Label _legend = new Label();
        bool _loading;

        public event Action Changed;

        public SettingsForm(AppSettings settings)
        {
            _settings = settings;
            Text = "aw_tool_inputVision " + Program.ProductVersion();
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            ShowInTaskbar = true;
            TopMost = true;
            StartPosition = FormStartPosition.CenterScreen;
            AutoScaleMode = AutoScaleMode.None;
            Font = new Font("Segoe UI", 9f, FontStyle.Regular, GraphicsUnit.Point);
            BackColor = Color.Black;
            ForeColor = Color.White;

            int y = 16;
            AddRow("Clear speed", "How fast the bar returns to idle. Also the break gap.", _clear, _clearValue, 0, 100, ref y);
            AddRow("Key fade", "How fast a released button disappears. Also the pause gap.", _fade, _fadeValue, 0, 100, ref y);
            AddRow("Visible keys", "How many buttons stay on the bar at once.", _visible, _visibleValue, 1, 16, ref y);
            AddRow("Scale", "Drag the gray corner triangle, or use this slider.", _scale, _scaleValue, 70, 180, ref y);
            AddRow("Weight", "Border thickness and glyph weight.", _weight, _weightValue, 1, 5, ref y);

            var contrastTitle = new Label();
            contrastTitle.AutoSize = true;
            contrastTitle.Text = "Contrast";
            contrastTitle.Font = new Font(Font, FontStyle.Bold);
            contrastTitle.Left = 16;
            contrastTitle.Top = y;
            Controls.Add(contrastTitle);

            var contrastNote = new Label();
            contrastNote.AutoSize = true;
            contrastNote.MaximumSize = new Size(488, 0);
            contrastNote.Text = "RGB palette for frames, glyphs, and the move triangle.";
            contrastNote.Tag = "hint";
            contrastNote.Left = 16;
            contrastNote.Top = contrastTitle.Bottom + 2;
            Controls.Add(contrastNote);

            _swatch.Left = 16;
            _swatch.Top = contrastNote.Bottom + 6;
            _swatch.Width = 48;
            _swatch.Height = 24;
            _swatch.BorderStyle = BorderStyle.FixedSingle;
            _swatch.Cursor = Cursors.Hand;
            _swatch.Click += OnPalette;
            Controls.Add(_swatch);

            StyleButton(_palette, "Palette…", 72, contrastNote.Bottom + 4, 100);
            _palette.Click += OnPalette;
            StyleButton(_acid, "Acid green", 180, contrastNote.Bottom + 4, 112);
            _acid.Click += OnAcid;

            _rgb.AutoSize = true;
            _rgb.Left = 300;
            _rgb.Top = contrastNote.Bottom + 8;
            Controls.Add(_rgb);
            y = _palette.Bottom + 14;

            _outline.Text = "White outline";
            _outline.Left = 16;
            _outline.Top = y;
            _outline.CheckedChanged += OnChanged;
            Controls.Add(_outline);
            _outline.Fit();

            _blackOutline.Text = "Black outline";
            _blackOutline.Left = 180;
            _blackOutline.Top = y;
            _blackOutline.CheckedChanged += OnChanged;
            Controls.Add(_blackOutline);
            _blackOutline.Fit();
            y = Math.Max(_outline.Bottom, _blackOutline.Bottom) + 14;

            _legend.AutoSize = false;
            _legend.Left = 16;
            _legend.Top = y;
            _legend.Width = 488;
            _legend.Text =
                "Sequential     A B\r\n" +
                "Pause          A \u2026 B     gap \u2265 key fade\r\n" +
                "Break          A | B      gap \u2265 clear time\r\n" +
                "Held together  A + B";
            FitLegend();
            Controls.Add(_legend);
            y = _legend.Bottom + 24;
            ClientSize = new Size(520, y);

            _mode.Width = 44;
            _mode.Height = 22;
            _mode.Toggled += OnMode;
            Controls.Add(_mode);
            PlaceSwitch();

            _clear.ValueChanged += OnChanged;
            _fade.ValueChanged += OnChanged;
            _visible.ValueChanged += OnChanged;
            _scale.ValueChanged += OnChanged;
            _weight.ValueChanged += OnChanged;

            LoadValues();
        }

        void StyleButton(Button button, string text, int left, int top, int width)
        {
            button.Text = text;
            button.Left = left;
            button.Top = top;
            button.Width = width;
            button.Height = 28;
            button.FlatStyle = FlatStyle.Flat;
            button.UseVisualStyleBackColor = false;
            button.FlatAppearance.BorderSize = 1;
            Controls.Add(button);
        }

        void AddRow(string title, string hint, AccentSlider bar, Label value, int min, int max, ref int y)
        {
            var label = new Label();
            label.AutoSize = true;
            label.Text = title;
            label.Font = new Font(Font, FontStyle.Bold);
            label.Left = 16;
            label.Top = y;
            Controls.Add(label);

            var note = new Label();
            note.AutoSize = true;
            note.MaximumSize = new Size(488, 0);
            note.Text = hint;
            note.Tag = "hint";
            note.Left = 16;
            note.Top = label.Bottom + 2;
            Controls.Add(note);

            bar.Minimum = min;
            bar.Maximum = max;
            bar.Value = min;
            bar.Left = 12;
            bar.Top = note.Bottom + 2;
            bar.Width = 380;
            bar.Height = 28;
            Controls.Add(bar);

            value.AutoSize = true;
            value.Left = 400;
            value.Top = bar.Top + 4;
            Controls.Add(value);
            y = bar.Bottom + 10;
        }

        public void Reload()
        {
            if (IsDisposed) return;
            LoadValues();
        }

        void FitLegend()
        {
            Size measured = TextRenderer.MeasureText(
                _legend.Text,
                _legend.Font,
                new Size(_legend.Width, 0),
                TextFormatFlags.WordBreak);
            _legend.Height = measured.Height + 16;
        }

        void PlaceSwitch()
        {
            _mode.Left = ClientSize.Width - _mode.Width - 14;
            _mode.Top = 12;
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            ApplyCaption();
        }

        protected override void OnLoad(EventArgs e)
        {
            base.OnLoad(e);
            FitLegend();
            int bottom = 0;
            foreach (Control control in Controls)
            {
                if (control == _mode) continue;
                if (control.Bottom > bottom) bottom = control.Bottom;
            }
            ClientSize = new Size(ClientSize.Width, bottom + 24);
            PlaceSwitch();
            ApplyCaption();
        }

        void LoadValues()
        {
            _loading = true;
            _clear.Value = AppSettings.ClearToSlider(_settings.ClearSeconds);
            _fade.Value = AppSettings.FadeToSlider(_settings.KeyFadeSeconds);
            _visible.Value = _settings.VisibleKeys;
            _scale.Value = _settings.ScalePercent;
            _weight.Value = _settings.Weight;
            _outline.Checked = _settings.WhiteOutline;
            _blackOutline.Checked = _settings.BlackOutline;
            _mode.Dark = _settings.DarkMode;
            PaintSwatch();
            ApplyTheme();
            _loading = false;
            WriteLabels();
        }

        void ApplyTheme()
        {
            bool dark = _settings.DarkMode;
            Color bg = dark ? Color.Black : Color.White;
            Color fg = dark ? Color.White : Color.Black;
            Color hint = dark ? Color.FromArgb(0x9B, 0x9B, 0xA1) : Color.DimGray;
            Color accent = dark ? Color.FromArgb(0xB6, 0xFF, 0x00) : Color.FromArgb(0x00, 0x78, 0xD7);
            Color track = dark ? Color.FromArgb(0x2A, 0x2A, 0x2E) : Color.FromArgb(0xDC, 0xDC, 0xE0);
            Color buttonBg = dark ? Color.FromArgb(0x16, 0x16, 0x18) : Color.White;
            Color buttonEdge = dark ? Color.FromArgb(0x3C, 0x3C, 0x42) : Color.FromArgb(0xC6, 0xC6, 0xCA);
            Color mark = dark ? Color.FromArgb(0x14, 0x14, 0x14) : Color.White;
            Color box = dark ? Color.FromArgb(0x8E, 0x8E, 0x94) : Color.FromArgb(0x6E, 0x6E, 0x74);
            Color hover = dark ? Color.FromArgb(0x2A, 0x2A, 0x2E) : Color.FromArgb(0xF2, 0xF2, 0xF4);
            Color down = dark ? Color.FromArgb(0x32, 0x32, 0x36) : Color.FromArgb(0xE6, 0xE6, 0xEA);

            BackColor = bg;
            ForeColor = fg;
            _mode.BackColor = bg;
            _mode.Dark = dark;
            _mode.AccentOn = accent;
            _mode.AccentOff = Color.FromArgb(0x00, 0x78, 0xD7);
            _mode.KnobOn = mark;
            _mode.KnobOff = Color.White;

            foreach (Control control in Controls)
            {
                Label label = control as Label;
                if (label != null)
                {
                    label.BackColor = bg;
                    label.ForeColor = (label.Tag as string) == "hint" ? hint : fg;
                    continue;
                }
                AccentSlider slider = control as AccentSlider;
                if (slider != null)
                {
                    slider.BackColor = bg;
                    slider.Accent = accent;
                    slider.TrackColor = track;
                    continue;
                }
                AccentCheck check = control as AccentCheck;
                if (check != null)
                {
                    check.BackColor = bg;
                    check.ForeColor = fg;
                    check.Accent = accent;
                    check.Mark = mark;
                    check.BoxColor = box;
                    continue;
                }
                Button button = control as Button;
                if (button != null)
                {
                    button.BackColor = buttonBg;
                    button.ForeColor = fg;
                    button.FlatAppearance.BorderColor = buttonEdge;
                    button.FlatAppearance.MouseOverBackColor = hover;
                    button.FlatAppearance.MouseDownBackColor = down;
                }
            }
            ApplyCaption();
            Invalidate(true);
        }

        void ApplyCaption()
        {
            if (!IsHandleCreated) return;
            int dark = _settings.DarkMode ? 1 : 0;
            DwmSetWindowAttribute(Handle, ImmersiveDark, ref dark, 4);
            DwmSetWindowAttribute(Handle, ImmersiveDarkOld, ref dark, 4);
            if (_settings.DarkMode)
            {
                int caption = ColorRef(Color.Black);
                int text = ColorRef(Color.White);
                int border = ColorRef(Color.FromArgb(0x1A, 0x1A, 0x1E));
                DwmSetWindowAttribute(Handle, CaptionColor, ref caption, 4);
                DwmSetWindowAttribute(Handle, CaptionText, ref text, 4);
                DwmSetWindowAttribute(Handle, CaptionBorder, ref border, 4);
            }
            else
            {
                int restore = ColorDefault;
                DwmSetWindowAttribute(Handle, CaptionColor, ref restore, 4);
                DwmSetWindowAttribute(Handle, CaptionText, ref restore, 4);
                DwmSetWindowAttribute(Handle, CaptionBorder, ref restore, 4);
            }
        }

        static int ColorRef(Color color)
        {
            return color.R | (color.G << 8) | (color.B << 16);
        }

        void PaintSwatch()
        {
            Color color = _settings.ContrastColor();
            _swatch.BackColor = color;
            _rgb.Text = string.Format(CultureInfo.InvariantCulture, "#{0:X2}{1:X2}{2:X2}    {0} {1} {2}", color.R, color.G, color.B);
        }

        void OnPalette(object sender, EventArgs e)
        {
            if (_loading) return;
            using (var dialog = new ColorDialog())
            {
                dialog.FullOpen = true;
                dialog.AnyColor = true;
                dialog.Color = _settings.ContrastColor();
                dialog.CustomColors = new int[]
                {
                    ColorTranslator.ToOle(Color.FromArgb(AppSettings.DefaultContrastR, AppSettings.DefaultContrastG, AppSettings.DefaultContrastB))
                };
                if (dialog.ShowDialog(this) != DialogResult.OK) return;
                _settings.ContrastR = dialog.Color.R;
                _settings.ContrastG = dialog.Color.G;
                _settings.ContrastB = dialog.Color.B;
            }
            PaintSwatch();
            OnChanged(sender, e);
        }

        void OnAcid(object sender, EventArgs e)
        {
            if (_loading) return;
            _settings.ContrastR = AppSettings.DefaultContrastR;
            _settings.ContrastG = AppSettings.DefaultContrastG;
            _settings.ContrastB = AppSettings.DefaultContrastB;
            PaintSwatch();
            OnChanged(sender, e);
        }

        void OnMode(object sender, EventArgs e)
        {
            if (_loading) return;
            _settings.DarkMode = _mode.Dark;
            ApplyTheme();
            OnChanged(sender, e);
        }

        void OnChanged(object sender, EventArgs e)
        {
            if (_loading) return;
            _settings.ClearSeconds = AppSettings.SliderToClear(_clear.Value);
            _settings.KeyFadeSeconds = AppSettings.SliderToFade(_fade.Value);
            _settings.VisibleKeys = _visible.Value;
            _settings.ScalePercent = _scale.Value;
            _settings.Weight = _weight.Value;
            _settings.WhiteOutline = _outline.Checked;
            _settings.BlackOutline = _blackOutline.Checked;
            _settings.Clamp();
            WriteLabels();
            Action changed = Changed;
            if (changed != null) changed();
            try
            {
                SettingsStore.Save(_settings);
            }
            catch
            {
            }
        }

        void WriteLabels()
        {
            var culture = CultureInfo.CurrentCulture;
            _clearValue.Text = _settings.ClearSeconds.ToString("0.0", culture) + " s";
            _fadeValue.Text = _settings.KeyFadeSeconds.ToString("0.0", culture) + " s";
            _visibleValue.Text = _settings.VisibleKeys.ToString(culture);
            _scaleValue.Text = _settings.ScalePercent.ToString(culture) + "%";
            _weightValue.Text = _settings.Weight.ToString(culture);
        }

        [DllImport("dwmapi.dll")]
        static extern int DwmSetWindowAttribute(IntPtr hwnd, int attribute, ref int value, int size);
    }

    sealed class AccentSlider : Control
    {
        int _min;
        int _max = 100;
        int _value;
        bool _drag;

        public Color Accent = Color.FromArgb(0xB6, 0xFF, 0x00);
        public Color TrackColor = Color.FromArgb(0x2A, 0x2A, 0x2E);
        public event EventHandler ValueChanged;

        public AccentSlider()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            Height = 28;
            Cursor = Cursors.Hand;
            TabStop = true;
        }

        public int Minimum
        {
            get { return _min; }
            set
            {
                _min = value;
                if (_value < _min) Value = _min;
                else Invalidate();
            }
        }

        public int Maximum
        {
            get { return _max; }
            set
            {
                _max = value < _min ? _min : value;
                if (_value > _max) Value = _max;
                else Invalidate();
            }
        }

        public int Value
        {
            get { return _value; }
            set
            {
                int next = value;
                if (next < _min) next = _min;
                if (next > _max) next = _max;
                if (next == _value) return;
                _value = next;
                Invalidate();
                EventHandler handler = ValueChanged;
                if (handler != null) handler(this, EventArgs.Empty);
            }
        }

        Rectangle TrackRect()
        {
            return new Rectangle(10, Height / 2 - 2, Math.Max(1, Width - 20), 4);
        }

        int ThumbCenter(Rectangle track)
        {
            float span = _max <= _min ? 0f : (_value - _min) / (float)(_max - _min);
            return track.Left + (int)Math.Round(span * (track.Width - 1));
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(BackColor);
            Rectangle track = TrackRect();
            int center = ThumbCenter(track);
            using (var brush = new SolidBrush(TrackColor))
                ThemePaint.FillRound(g, brush, track.X, track.Y, track.Width, track.Height, 2);
            int fill = Math.Max(4, center - track.X + 2);
            if (fill > track.Width) fill = track.Width;
            using (var brush = new SolidBrush(Accent))
                ThemePaint.FillRound(g, brush, track.X, track.Y, fill, track.Height, 2);
            int radius = 7;
            using (var brush = new SolidBrush(Accent))
                g.FillEllipse(brush, center - radius, Height / 2 - radius, radius * 2, radius * 2);
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (e.Button != MouseButtons.Left) return;
            _drag = true;
            Capture = true;
            Focus();
            SetFromX(e.X);
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            if (_drag) SetFromX(e.X);
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            _drag = false;
            Capture = false;
        }

        protected override bool IsInputKey(Keys keyData)
        {
            if (keyData == Keys.Left || keyData == Keys.Right) return true;
            return base.IsInputKey(keyData);
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);
            int step = Math.Max(1, (_max - _min) / 20);
            if (e.KeyCode == Keys.Left) Value -= step;
            else if (e.KeyCode == Keys.Right) Value += step;
        }

        void SetFromX(int x)
        {
            Rectangle track = TrackRect();
            float t = (x - track.Left) / (float)Math.Max(1, track.Width - 1);
            if (t < 0f) t = 0f;
            if (t > 1f) t = 1f;
            Value = _min + (int)Math.Round(t * (_max - _min));
        }
    }

    sealed class AccentCheck : Control
    {
        bool _checked;
        public Color Accent = Color.FromArgb(0xB6, 0xFF, 0x00);
        public Color Mark = Color.FromArgb(0x14, 0x14, 0x14);
        public Color BoxColor = Color.FromArgb(0x8E, 0x8E, 0x94);
        public event EventHandler CheckedChanged;

        public AccentCheck()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            Cursor = Cursors.Hand;
            Height = 22;
            TabStop = true;
        }

        public bool Checked
        {
            get { return _checked; }
            set
            {
                if (_checked == value) return;
                _checked = value;
                Invalidate();
                EventHandler handler = CheckedChanged;
                if (handler != null) handler(this, EventArgs.Empty);
            }
        }

        public void Fit()
        {
            Size size = TextRenderer.MeasureText(Text, Font);
            Width = 26 + size.Width;
            Height = Math.Max(22, size.Height);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(BackColor);
            var box = new Rectangle(1, (Height - 16) / 2, 16, 16);
            if (_checked)
            {
                using (var brush = new SolidBrush(Accent))
                    ThemePaint.FillRound(g, brush, box.X, box.Y, box.Width, box.Height, 3);
                using (var pen = new Pen(Mark, 2f))
                {
                    g.DrawLines(pen, new Point[]
                    {
                        new Point(box.X + 3, box.Y + 8),
                        new Point(box.X + 6, box.Y + 12),
                        new Point(box.X + 12, box.Y + 4)
                    });
                }
            }
            else
            {
                using (var pen = new Pen(BoxColor, 1.5f))
                    ThemePaint.DrawRound(g, pen, box.X, box.Y, box.Width - 1, box.Height - 1, 3);
            }
            TextRenderer.DrawText(
                g,
                Text,
                Font,
                new Rectangle(24, 0, Math.Max(1, Width - 24), Height),
                ForeColor,
                TextFormatFlags.VerticalCenter | TextFormatFlags.Left | TextFormatFlags.NoPadding | TextFormatFlags.EndEllipsis);
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            if (e.Button == MouseButtons.Left) Checked = !Checked;
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);
            if (e.KeyCode == Keys.Space)
            {
                Checked = !Checked;
                e.Handled = true;
            }
        }
    }

    sealed class ThemeSwitch : Control
    {
        bool _dark = true;
        public Color AccentOn = Color.FromArgb(0xB6, 0xFF, 0x00);
        public Color AccentOff = Color.FromArgb(0x00, 0x78, 0xD7);
        public Color KnobOn = Color.FromArgb(0x14, 0x14, 0x14);
        public Color KnobOff = Color.White;
        public event EventHandler Toggled;

        public ThemeSwitch()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            Width = 44;
            Height = 22;
            Cursor = Cursors.Hand;
            TabStop = true;
        }

        public bool Dark
        {
            get { return _dark; }
            set
            {
                if (_dark == value)
                {
                    Invalidate();
                    return;
                }
                _dark = value;
                Invalidate();
                EventHandler handler = Toggled;
                if (handler != null) handler(this, EventArgs.Empty);
            }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(BackColor);
            Color track = _dark ? AccentOn : AccentOff;
            Color knob = _dark ? KnobOn : KnobOff;
            using (var brush = new SolidBrush(track))
                ThemePaint.FillRound(g, brush, 0, 0, Width - 1, Height - 1, (Height - 1) / 2);
            int d = Height - 6;
            int x = _dark ? Width - d - 4 : 3;
            using (var brush = new SolidBrush(knob))
                g.FillEllipse(brush, x, 3, d, d);
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            if (e.Button == MouseButtons.Left) Dark = !Dark;
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);
            if (e.KeyCode == Keys.Space)
            {
                Dark = !Dark;
                e.Handled = true;
            }
        }
    }

    static class ThemePaint
    {
        public static void FillRound(Graphics g, Brush brush, int x, int y, int w, int h, int r)
        {
            if (w < 2 || h < 2) return;
            using (GraphicsPath path = Round(x, y, w, h, r))
                g.FillPath(brush, path);
        }

        public static void DrawRound(Graphics g, Pen pen, int x, int y, int w, int h, int r)
        {
            if (w < 2 || h < 2) return;
            using (GraphicsPath path = Round(x, y, w, h, r))
                g.DrawPath(pen, path);
        }

        static GraphicsPath Round(int x, int y, int w, int h, int r)
        {
            if (r < 1) r = 1;
            if (r * 2 > w) r = w / 2;
            if (r * 2 > h) r = h / 2;
            int d = Math.Max(1, r * 2);
            var path = new GraphicsPath();
            path.AddArc(x, y, d, d, 180, 90);
            path.AddArc(x + w - d, y, d, d, 270, 90);
            path.AddArc(x + w - d, y + h - d, d, d, 0, 90);
            path.AddArc(x, y + h - d, d, d, 90, 90);
            path.CloseFigure();
            return path;
        }
    }
}
