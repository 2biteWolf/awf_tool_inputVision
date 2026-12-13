using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace AwToolInputVision
{
    sealed class Piece
    {
        public StripToken Token;
        public string Text;
        public int Width;
    }

    static class StripPainter
    {
        public const int IdleAlpha = 51;
        public const int SolidAlpha = 235;

        public static Bitmap Render(StripModel model, AppSettings settings, float activity, long nowMs, float dpiScale, out int triangle)
        {
            float scale = dpiScale * (settings.ScalePercent / 100f);
            if (scale < 0.5f) scale = 0.5f;
            int weight = Math.Max(1, settings.Weight);
            Color contrast = settings.ContrastColor();
            int border = Math.Max(1, (int)Math.Round(weight * scale));
            int padX = Math.Max(6, (int)Math.Round(10 * scale));
            int padY = Math.Max(4, (int)Math.Round(7 * scale));
            int gap = Math.Max(4, (int)Math.Round(8 * scale));
            triangle = Math.Max(12, (int)Math.Round(16 * scale));
            float fontPx = Math.Max(12f, 18f * scale);
            FontStyle style = weight >= 3 ? FontStyle.Bold : FontStyle.Regular;

            Font font = null;
            Bitmap measureBmp = null;
            try
            {
                font = CreateFont(fontPx, style);
                measureBmp = new Bitmap(1, 1, PixelFormat.Format32bppPArgb);
                var pieces = new List<Piece>();
                int content = 0;
                using (Graphics measure = Graphics.FromImage(measureBmp))
                {
                    IReadOnlyList<StripToken> tokens = model.Tokens;
                    for (int i = 0; i < tokens.Count; i++)
                    {
                        StripToken token = tokens[i];
                        string text = TextOf(token);
                        SizeF size = measure.MeasureString(text, font);
                        int width = token.Kind == TokenKind.Key
                            ? Math.Max((int)Math.Ceiling(size.Width) + padX * 2, (int)Math.Round(36 * scale))
                            : Math.Max((int)Math.Ceiling(size.Width) + 2, (int)Math.Round(16 * scale));
                        pieces.Add(new Piece { Token = token, Text = text, Width = width });
                        content += width;
                        if (i > 0) content += gap;
                    }

                    int textH = (int)Math.Ceiling(measure.MeasureString("Mg", font).Height);
                    int rowH = textH + padY * 2 + border * 2;
                    int height = Math.Max(rowH + 2, triangle * 2 + 8);
                    int minW = Math.Max((int)Math.Round(128 * scale), triangle + padX * 3);
                    int widthPx = Math.Max(minW, padX + content + triangle + padX);
                    if (widthPx > 4000) widthPx = 4000;
                    if (height > 400) height = 400;

                    var bitmap = new Bitmap(widthPx, height, PixelFormat.Format32bppPArgb);
                    using (Graphics g = Graphics.FromImage(bitmap))
                    {
                        g.SmoothingMode = SmoothingMode.AntiAlias;
                        g.PixelOffsetMode = PixelOffsetMode.HighQuality;
                        g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
                        g.Clear(Color.Transparent);

                        float shown = activity;
                        if (shown < 0f) shown = 0f;
                        if (shown > 1f) shown = 1f;
                        int barA = IdleAlpha + (int)Math.Round((SolidAlpha - IdleAlpha) * shown);
                        using (var bar = new SolidBrush(Color.FromArgb(barA, 0x2B, 0x2B, 0x2F)))
                            g.FillRectangle(bar, 0, 0, widthPx, height);

                        float edge = Math.Max(1f, scale);
                        using (var edgePen = new Pen(Color.FromArgb(Math.Max(barA, 90), contrast), edge))
                            g.DrawRectangle(edgePen, edge * 0.5f, edge * 0.5f, widthPx - edge - 1f, height - edge - 1f);
                        if (settings.BlackOutline)
                        {
                            using (var black = new Pen(Color.FromArgb(Math.Min(255, barA + 80), Color.Black), Math.Max(1f, scale)))
                                g.DrawRectangle(black, 1f, 1f, widthPx - 3f, height - 3f);
                        }
                        if (settings.WhiteOutline)
                        {
                            using (var white = new Pen(Color.FromArgb(Math.Min(255, barA + 80), Color.White), Math.Max(1f, scale)))
                                g.DrawRectangle(white, 2f, 2f, widthPx - 5f, height - 5f);
                        }

                        var format = new StringFormat
                        {
                            Alignment = StringAlignment.Center,
                            LineAlignment = StringAlignment.Center,
                            FormatFlags = StringFormatFlags.NoWrap
                        };
                        int x = padX;
                        int inset = Math.Max(4, border + 3);
                        for (int i = 0; i < pieces.Count; i++)
                        {
                            Piece piece = pieces[i];
                            float alpha = piece.Token.Kind == TokenKind.Key
                                ? model.KeyAlpha(piece.Token, nowMs)
                                : NeighborAlpha(model, i, nowMs);
                            int a = (int)Math.Round(255f * (alpha < 0f ? 0f : (alpha > 1f ? 1f : alpha)));
                            if (a >= 2)
                            {
                                var box = new RectangleF(x, inset, piece.Width, height - inset * 2);
                                if (piece.Token.Kind == TokenKind.Key)
                                    DrawChip(g, piece, box, border, a, weight, settings.WhiteOutline, settings.BlackOutline, contrast, font, format, scale);
                                else
                                    DrawMark(g, piece.Text, box, a, weight, settings.WhiteOutline, settings.BlackOutline, contrast, font, format);
                            }
                            x += piece.Width + gap;
                            if (x > widthPx) break;
                        }
                        format.Dispose();

                        int triA = Math.Max(barA, 210);
                        using (var accent = new SolidBrush(Color.FromArgb(triA, contrast)))
                        using (var gripGray = new SolidBrush(Color.FromArgb(triA, 0x8A, 0x8A, 0x8E)))
                        using (var gripPen = new Pen(Color.FromArgb(triA, contrast), Math.Max(1.5f, scale)))
                        {
                            Point[] move =
                            {
                                new Point(widthPx - 2, 2),
                                new Point(widthPx - 2, triangle),
                                new Point(widthPx - triangle, 2)
                            };
                            g.FillPolygon(accent, move);
                            Point[] scaleGrip =
                            {
                                new Point(widthPx - 4, height - 4),
                                new Point(widthPx - 4, height - triangle),
                                new Point(widthPx - triangle, height - 4)
                            };
                            g.FillPolygon(gripGray, scaleGrip);
                            g.DrawPolygon(gripPen, scaleGrip);
                            if (settings.BlackOutline)
                            {
                                using (var blackPen = new Pen(Color.Black, Math.Max(2f, scale + 1f)))
                                {
                                    g.DrawPolygon(blackPen, move);
                                    g.DrawPolygon(blackPen, scaleGrip);
                                }
                            }
                            if (settings.WhiteOutline)
                            {
                                using (var whitePen = new Pen(Color.White, Math.Max(1f, scale)))
                                {
                                    g.DrawPolygon(whitePen, move);
                                    g.DrawPolygon(whitePen, scaleGrip);
                                }
                            }
                        }
                    }
                    return bitmap;
                }
            }
            finally
            {
                if (font != null) font.Dispose();
                if (measureBmp != null) measureBmp.Dispose();
            }
        }

        static void DrawChip(Graphics g, Piece piece, RectangleF box, int border, int alpha, int weight, bool whiteOutline, bool blackOutline, Color contrast, Font font, StringFormat format, float scale)
        {
            bool held = piece.Token.Held;
            Color fill = held
                ? Color.FromArgb(alpha, 0xC2, 0xC2, 0xC6)
                : Color.FromArgb(alpha, 0x2B, 0x2B, 0x2F);
            Color glyph = held
                ? Color.FromArgb(alpha, 0x14, 0x14, 0x14)
                : Color.FromArgb(alpha, contrast);
            Color edge = Color.FromArgb(alpha, contrast);
            int penW = border;
            if (piece.Token.IsMouse) penW += Math.Max(2, (int)Math.Round(2 * scale));

            if (blackOutline)
            {
                float grow = whiteOutline ? 4f : 2f;
                using (var black = new Pen(Color.FromArgb(alpha, Color.Black), penW + grow))
                    g.DrawRectangle(black, box.X - 1f, box.Y - 1f, box.Width + 2f, box.Height + 2f);
            }
            if (whiteOutline)
            {
                using (var white = new Pen(Color.FromArgb(alpha, Color.White), penW + 2f))
                    g.DrawRectangle(white, box.X + 1f, box.Y + 1f, Math.Max(1f, box.Width - 2f), Math.Max(1f, box.Height - 2f));
            }
            using (var brush = new SolidBrush(fill))
                g.FillRectangle(brush, box.X, box.Y, box.Width, box.Height);
            using (var pen = new Pen(edge, penW))
                g.DrawRectangle(pen, box.X + penW * 0.5f, box.Y + penW * 0.5f, Math.Max(1f, box.Width - penW), Math.Max(1f, box.Height - penW));
            DrawGlyph(g, piece.Text, font, box, glyph, weight, whiteOutline, blackOutline, alpha, format);
        }

        static void DrawMark(Graphics g, string text, RectangleF box, int alpha, int weight, bool whiteOutline, bool blackOutline, Color contrast, Font font, StringFormat format)
        {
            DrawGlyph(g, text, font, box, Color.FromArgb(alpha, contrast), weight, whiteOutline, blackOutline, alpha, format);
        }

        static void DrawGlyph(Graphics g, string text, Font font, RectangleF box, Color color, int weight, bool whiteOutline, bool blackOutline, int alpha, StringFormat format)
        {
            if (blackOutline)
                StampOutline(g, text, font, box, Color.FromArgb(alpha, Color.Black), whiteOutline ? 2 : 1, format);
            if (whiteOutline)
                StampOutline(g, text, font, box, Color.FromArgb(alpha, Color.White), 1, format);

            using (var brush = new SolidBrush(color))
            {
                int stamps = Math.Max(1, weight);
                float span = stamps - 1;
                for (int i = 0; i < stamps; i++)
                {
                    float ox = span <= 0f ? 0f : (i - span / 2f) * 0.55f;
                    var shifted = new RectangleF(box.X + ox, box.Y, box.Width, box.Height);
                    g.DrawString(text, font, brush, shifted, format);
                }
            }
        }

        static void StampOutline(Graphics g, string text, Font font, RectangleF box, Color color, int radius, StringFormat format)
        {
            using (var brush = new SolidBrush(color))
            {
                for (int ox = -radius; ox <= radius; ox++)
                {
                    for (int oy = -radius; oy <= radius; oy++)
                    {
                        if (ox == 0 && oy == 0) continue;
                        var shifted = new RectangleF(box.X + ox, box.Y + oy, box.Width, box.Height);
                        g.DrawString(text, font, brush, shifted, format);
                    }
                }
            }
        }

        static float NeighborAlpha(StripModel model, int index, long nowMs)
        {
            IReadOnlyList<StripToken> tokens = model.Tokens;
            float left = 1f;
            float right = 1f;
            if (index > 0 && tokens[index - 1].Kind == TokenKind.Key)
                left = model.KeyAlpha(tokens[index - 1], nowMs);
            if (index + 1 < tokens.Count && tokens[index + 1].Kind == TokenKind.Key)
                right = model.KeyAlpha(tokens[index + 1], nowMs);
            return left < right ? left : right;
        }

        static string TextOf(StripToken token)
        {
            switch (token.Kind)
            {
                case TokenKind.Plus: return "+";
                case TokenKind.Pause: return "\u2026";
                case TokenKind.Break: return "|";
                default: return token.Label ?? "?";
            }
        }

        static Font CreateFont(float size, FontStyle style)
        {
            try
            {
                return new Font("Segoe UI", size, style, GraphicsUnit.Pixel);
            }
            catch (ArgumentException)
            {
                return new Font(FontFamily.GenericSansSerif, size, style, GraphicsUnit.Pixel);
            }
        }
    }

    sealed class OverlayForm : Form
    {
        const int WmNcHitTest = 0x84;
        const int WmSetCursor = 0x20;
        const int WmEnterSizeMove = 0x0231;
        const int WmExitSizeMove = 0x0232;
        const int WmMove = 0x0003;
        const int WmDpiChanged = 0x02E0;
        const int HtTransparent = -1;
        const int HtClient = 1;
        const int HtCaption = 2;
        const int WmLButtonDown = 0x0201;
        const int WmLButtonUp = 0x0202;
        const int WmMouseMove = 0x0200;
        const int SwShowNoActivate = 4;
        const int IdcSizeAll = 32646;
        const int IdcSizeNwSe = 32642;

        readonly AppSettings _settings;
        readonly StripModel _model;
        readonly Timer _timer;
        long _lastInputMs;
        float _activity;
        float _riseFrom;
        long _riseStartMs = -1;
        bool _dragging;
        bool _scaling;
        int _scaleStart = 100;
        int _scaleStartY;
        float _pxPerPercent = 2f;
        bool _placing;
        bool _paintedIdle;
        int _triangle = 16;
        int _hitW;
        int _hitH;

        public event Action AnchorChanged;
        public event Action ScaleChanged;
        public event Action TaskbarCreated;

        static readonly int TaskbarMessage = RegisterWindowMessage("TaskbarCreated");

        public OverlayForm(AppSettings settings, StripModel model)
        {
            _settings = settings;
            _model = model;
            FormBorderStyle = FormBorderStyle.None;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.Manual;
            TopMost = true;
            AutoScaleMode = AutoScaleMode.None;
            Text = "aw_tool_inputVision";
            BackColor = Color.Black;
            _lastInputMs = -100000000;
            _timer = new Timer();
            _timer.Interval = 33;
            _timer.Tick += delegate { OnTick(); };
        }

        protected override bool ShowWithoutActivation
        {
            get { return true; }
        }

        protected override CreateParams CreateParams
        {
            get
            {
                const int wsExNoActivate = 0x08000000;
                const int wsExToolWindow = 0x00000080;
                const int wsExLayered = 0x00080000;
                const int wsExTopmost = 0x00000008;
                CreateParams cp = base.CreateParams;
                cp.ExStyle |= wsExNoActivate | wsExToolWindow | wsExLayered | wsExTopmost;
                return cp;
            }
        }

        public void Start()
        {
            CreateHandle();
            EnsureAnchor();
            ShowWindow(Handle, SwShowNoActivate);
            Present(true);
            _timer.Start();
        }

        public void NoteInput(long nowMs)
        {
            _lastInputMs = nowMs;
            _riseFrom = _activity;
            _riseStartMs = nowMs;
            _paintedIdle = false;
        }

        public void ApplySettings()
        {
            _paintedIdle = false;
            Present(true);
        }

        public void ResetPosition()
        {
            Rectangle area = Screen.PrimaryScreen.WorkingArea;
            _settings.AnchorRight = area.Right - 24;
            _settings.AnchorTop = area.Top + 24;
            _paintedIdle = false;
            Present(true);
            Action changed = AnchorChanged;
            if (changed != null) changed();
        }

        public void EnsureAnchor()
        {
            if (_settings.HasAnchor && AnchorIsReachable(_settings.AnchorRight, _settings.AnchorTop)) return;
            Rectangle area = Screen.PrimaryScreen.WorkingArea;
            _settings.AnchorRight = area.Right - 24;
            _settings.AnchorTop = area.Top + 24;
        }

        void OnTick()
        {
            long now = AppClock.NowMs;
            _model.Tick(now);
            Animate(now);
            Present(false);
        }

        void Animate(long now)
        {
            float target;
            if (_model.AnyHeld)
            {
                target = 1f;
            }
            else
            {
                float u = (now - _lastInputMs) / (float)Math.Max(1, _model.ClearMs);
                if (u < 0f) u = 0f;
                if (u > 1f) u = 1f;
                target = 1f - u;
            }

            if (target > _activity + 0.001f)
            {
                if (_riseStartMs < 0) _riseStartMs = now;
                float u = (now - _riseStartMs) / 100f;
                if (u >= 1f) _activity = target;
                else _activity = _riseFrom + (target - _riseFrom) * u;
            }
            else
            {
                _activity = target;
                _riseFrom = _activity;
                _riseStartMs = now;
            }
        }

        void Present(bool force)
        {
            bool idle = _activity <= 0.001f && _model.Tokens.Count == 0 && !_dragging;
            if (!force && idle && _paintedIdle) return;

            int triangle;
            Bitmap bitmap = null;
            try
            {
                bitmap = StripPainter.Render(_model, _settings, _activity, AppClock.NowMs, DpiScale(), out triangle);
                _triangle = triangle;
                _hitW = bitmap.Width;
                _hitH = bitmap.Height;
                if (!_dragging && (Width != bitmap.Width || Height != bitmap.Height || Left != _settings.AnchorRight - bitmap.Width || Top != _settings.AnchorTop))
                {
                    _placing = true;
                    Bounds = new Rectangle(_settings.AnchorRight - bitmap.Width, _settings.AnchorTop, bitmap.Width, bitmap.Height);
                    _placing = false;
                }
                LayeredBlit.Update(Handle, bitmap, Left, Top);
                _paintedIdle = idle;
            }
            finally
            {
                if (bitmap != null) bitmap.Dispose();
            }
        }

        float DpiScale()
        {
            uint dpi = GetDpiForWindow(Handle);
            if (dpi < 96) return 1f;
            return dpi / 96f;
        }

        static bool AnchorIsReachable(int right, int top)
        {
            Rectangle screen = SystemInformation.VirtualScreen;
            return right >= screen.Left + 16 && right <= screen.Right + 8
                && top >= screen.Top - 8 && top <= screen.Bottom - 16;
        }

        void ReadAnchor()
        {
            _settings.AnchorRight = Right;
            _settings.AnchorTop = Top;
        }

        bool HitMove(Point local)
        {
            return _hitW > 0 && Grip.Hit(local.X, local.Y, _hitW, _triangle);
        }

        bool HitScale(Point local)
        {
            return _hitW > 0 && _hitH > 0 && Grip.HitScale(local.X, local.Y, _hitW, _hitH, _triangle);
        }

        void BeginScale(int screenY)
        {
            _scaling = true;
            _scaleStart = _settings.ScalePercent;
            _scaleStartY = screenY;
            _pxPerPercent = Math.Max(1.2f, _hitH / (float)Math.Max(70, _settings.ScalePercent));
        }

        void MoveScale(int screenY)
        {
            int next = _scaleStart + (int)Math.Round((screenY - _scaleStartY) / _pxPerPercent);
            if (next < 70) next = 70;
            if (next > 180) next = 180;
            if (next == _settings.ScalePercent) return;
            _settings.ScalePercent = next;
            _settings.Clamp();
            _paintedIdle = false;
            Present(true);
            Action changed = ScaleChanged;
            if (changed != null) changed();
        }

        Point ScreenToLocal(IntPtr lParam)
        {
            int packed = lParam.ToInt32();
            int sx = (short)(packed & 0xFFFF);
            int sy = (short)((packed >> 16) & 0xFFFF);
            return PointToClient(new Point(sx, sy));
        }

        static Point ClientPoint(IntPtr lParam)
        {
            int packed = lParam.ToInt32();
            return new Point((short)(packed & 0xFFFF), (short)((packed >> 16) & 0xFFFF));
        }

        protected override void WndProc(ref Message m)
        {
            if (m.Msg == TaskbarMessage)
            {
                Action created = TaskbarCreated;
                if (created != null) created();
            }
            else if (m.Msg == WmDpiChanged)
            {
                _paintedIdle = false;
            }
            else if (m.Msg == WmEnterSizeMove)
            {
                _dragging = true;
            }
            else if (m.Msg == WmExitSizeMove)
            {
                _dragging = false;
                ReadAnchor();
                Action changed = AnchorChanged;
                if (changed != null) changed();
            }
            else if (m.Msg == WmMove && _dragging && !_placing)
            {
                ReadAnchor();
            }
            else if (m.Msg == WmNcHitTest)
            {
                Point local = ScreenToLocal(m.LParam);
                if (HitMove(local))
                    m.Result = (IntPtr)HtCaption;
                else if (HitScale(local))
                    m.Result = (IntPtr)HtClient;
                else
                    m.Result = (IntPtr)HtTransparent;
                return;
            }
            else if (m.Msg == WmLButtonDown && HitScale(ClientPoint(m.LParam)))
            {
                BeginScale(Cursor.Position.Y);
                SetCapture(Handle);
                m.Result = IntPtr.Zero;
                return;
            }
            else if (m.Msg == WmMouseMove && _scaling)
            {
                MoveScale(Cursor.Position.Y);
                return;
            }
            else if (m.Msg == WmLButtonUp && _scaling)
            {
                _scaling = false;
                ReleaseCapture();
                Action changed = ScaleChanged;
                if (changed != null) changed();
                return;
            }
            else if (m.Msg == WmSetCursor)
            {
                Point local = PointToClient(Cursor.Position);
                if (HitMove(local))
                {
                    SetCursor(LoadCursor(IntPtr.Zero, IdcSizeAll));
                    m.Result = (IntPtr)1;
                    return;
                }
                if (HitScale(local))
                {
                    SetCursor(LoadCursor(IntPtr.Zero, IdcSizeNwSe));
                    m.Result = (IntPtr)1;
                    return;
                }
            }
            base.WndProc(ref m);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) _timer.Dispose();
            base.Dispose(disposing);
        }

        [DllImport("user32.dll")]
        static extern bool ShowWindow(IntPtr hWnd, int nCmdShow);

        [DllImport("user32.dll")]
        static extern uint GetDpiForWindow(IntPtr hwnd);

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        static extern int RegisterWindowMessage(string msg);

        [DllImport("user32.dll")]
        static extern IntPtr LoadCursor(IntPtr hInstance, int lpCursorName);

        [DllImport("user32.dll")]
        static extern IntPtr SetCursor(IntPtr cursor);

        [DllImport("user32.dll")]
        static extern IntPtr SetCapture(IntPtr hwnd);

        [DllImport("user32.dll")]
        static extern bool ReleaseCapture();
    }

    static class LayeredBlit
    {
        const byte AcSrcOver = 0;
        const byte AcSrcAlpha = 1;
        const int UlwAlpha = 2;

        public static bool Update(IntPtr hwnd, Bitmap bitmap, int x, int y)
        {
            IntPtr screen = GetDC(IntPtr.Zero);
            IntPtr mem = IntPtr.Zero;
            IntPtr dib = IntPtr.Zero;
            IntPtr old = IntPtr.Zero;
            try
            {
                mem = CreateCompatibleDC(screen);
                var info = new BitmapInfo();
                info.bmiHeader.biSize = Marshal.SizeOf(typeof(BitmapInfoHeader));
                info.bmiHeader.biWidth = bitmap.Width;
                info.bmiHeader.biHeight = -bitmap.Height;
                info.bmiHeader.biPlanes = 1;
                info.bmiHeader.biBitCount = 32;
                info.bmiHeader.biCompression = 0;
                IntPtr bits;
                dib = CreateDIBSection(screen, ref info, 0, out bits, IntPtr.Zero, 0);
                if (dib == IntPtr.Zero || bits == IntPtr.Zero) return false;

                var rect = new Rectangle(0, 0, bitmap.Width, bitmap.Height);
                BitmapData data = bitmap.LockBits(rect, ImageLockMode.ReadOnly, PixelFormat.Format32bppPArgb);
                try
                {
                    int rowBytes = bitmap.Width * 4;
                    var row = new byte[rowBytes];
                    for (int line = 0; line < bitmap.Height; line++)
                    {
                        IntPtr src = new IntPtr(data.Scan0.ToInt64() + line * data.Stride);
                        Marshal.Copy(src, row, 0, rowBytes);
                        Marshal.Copy(row, 0, new IntPtr(bits.ToInt64() + line * rowBytes), rowBytes);
                    }
                }
                finally
                {
                    bitmap.UnlockBits(data);
                }

                old = SelectObject(mem, dib);
                var dst = new WinPoint { X = x, Y = y };
                var srcPoint = new WinPoint { X = 0, Y = 0 };
                var size = new WinSize { Cx = bitmap.Width, Cy = bitmap.Height };
                var blend = new BlendFunction
                {
                    BlendOp = AcSrcOver,
                    BlendFlags = 0,
                    SourceConstantAlpha = 255,
                    AlphaFormat = AcSrcAlpha
                };
                return UpdateLayeredWindow(hwnd, screen, ref dst, ref size, mem, ref srcPoint, 0, ref blend, UlwAlpha);
            }
            finally
            {
                if (old != IntPtr.Zero && mem != IntPtr.Zero) SelectObject(mem, old);
                if (dib != IntPtr.Zero) DeleteObject(dib);
                if (mem != IntPtr.Zero) DeleteDC(mem);
                if (screen != IntPtr.Zero) ReleaseDC(IntPtr.Zero, screen);
            }
        }

        [StructLayout(LayoutKind.Sequential)]
        struct WinPoint
        {
            public int X;
            public int Y;
        }

        [StructLayout(LayoutKind.Sequential)]
        struct WinSize
        {
            public int Cx;
            public int Cy;
        }

        [StructLayout(LayoutKind.Sequential)]
        struct BlendFunction
        {
            public byte BlendOp;
            public byte BlendFlags;
            public byte SourceConstantAlpha;
            public byte AlphaFormat;
        }

        [StructLayout(LayoutKind.Sequential)]
        struct BitmapInfoHeader
        {
            public int biSize;
            public int biWidth;
            public int biHeight;
            public short biPlanes;
            public short biBitCount;
            public int biCompression;
            public int biSizeImage;
            public int biXPelsPerMeter;
            public int biYPelsPerMeter;
            public int biClrUsed;
            public int biClrImportant;
        }

        [StructLayout(LayoutKind.Sequential)]
        struct BitmapInfo
        {
            public BitmapInfoHeader bmiHeader;
            public uint bmiColors;
        }

        [DllImport("user32.dll", SetLastError = true)]
        static extern bool UpdateLayeredWindow(IntPtr hwnd, IntPtr hdcDst, ref WinPoint pptDst, ref WinSize psize, IntPtr hdcSrc, ref WinPoint pptSrc, int crKey, ref BlendFunction pblend, int dwFlags);

        [DllImport("user32.dll")]
        static extern IntPtr GetDC(IntPtr hwnd);

        [DllImport("user32.dll")]
        static extern int ReleaseDC(IntPtr hwnd, IntPtr hdc);

        [DllImport("gdi32.dll", SetLastError = true)]
        static extern IntPtr CreateCompatibleDC(IntPtr hdc);

        [DllImport("gdi32.dll")]
        static extern bool DeleteDC(IntPtr hdc);

        [DllImport("gdi32.dll")]
        static extern IntPtr SelectObject(IntPtr hdc, IntPtr obj);

        [DllImport("gdi32.dll")]
        static extern bool DeleteObject(IntPtr obj);

        [DllImport("gdi32.dll", SetLastError = true)]
        static extern IntPtr CreateDIBSection(IntPtr hdc, ref BitmapInfo pbmi, uint usage, out IntPtr bits, IntPtr section, uint offset);
    }
}
