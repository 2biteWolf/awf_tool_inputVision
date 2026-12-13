using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;

namespace AwToolInputVision
{
    sealed class TrayApp : ApplicationContext
    {
        readonly AppSettings _settings;
        readonly StripModel _model;
        readonly OverlayForm _overlay;
        readonly InputHook _hook;
        readonly NotifyIcon _icon;
        readonly System.Windows.Forms.Timer _poll;
        readonly EventWaitHandle _showEvent;
        SettingsForm _settingsForm;

        public TrayApp(EventWaitHandle showEvent)
        {
            _showEvent = showEvent;
            _settings = SettingsStore.Load();
            _model = new StripModel();
            ApplyModel();
            _overlay = new OverlayForm(_settings, _model);
            _overlay.AnchorChanged += delegate { SaveQuiet(); };
            _overlay.ScaleChanged += delegate
            {
                SaveQuiet();
                if (_settingsForm != null && !_settingsForm.IsDisposed) _settingsForm.Reload();
            };
            _overlay.TaskbarCreated += delegate
            {
                _icon.Visible = false;
                _icon.Visible = true;
            };
            _hook = new InputHook();
            _hook.Down += OnDown;
            _hook.Up += OnUp;

            _icon = new NotifyIcon();
            _icon.Icon = LoadTrayIcon();
            _icon.Text = "aw_tool_inputVision";
            _icon.Visible = true;
            var menu = new ContextMenuStrip();
            menu.Items.Add("Settings", null, delegate { ShowSettings(); });
            menu.Items.Add("Reset position", null, delegate { _overlay.ResetPosition(); });
            menu.Items.Add("Exit", null, delegate { ExitThread(); });
            _icon.ContextMenuStrip = menu;
            _icon.DoubleClick += delegate { ShowSettings(); };

            _overlay.Start();
            if (!_hook.Install())
            {
                _icon.ShowBalloonTip(3000, "aw_tool_inputVision", "Input hook was not installed.", ToolTipIcon.Warning);
            }
            SaveQuiet();

            _poll = new System.Windows.Forms.Timer();
            _poll.Interval = 200;
            _poll.Tick += delegate
            {
                if (_showEvent.WaitOne(0)) ShowSettings();
            };
            _poll.Start();
        }

        void OnDown(string id, string label, bool mouse)
        {
            long now = AppClock.NowMs;
            _model.KeyDown(id, label, mouse, now);
            _overlay.NoteInput(now);
        }

        void OnUp(string id)
        {
            long now = AppClock.NowMs;
            _model.KeyUp(id, now);
            _overlay.NoteInput(now);
        }

        void ApplyModel()
        {
            _model.VisibleKeys = _settings.VisibleKeys;
            _model.KeyFadeMs = (int)Math.Round(_settings.KeyFadeSeconds * 1000.0);
            _model.ClearMs = (int)Math.Round(_settings.ClearSeconds * 1000.0);
        }

        void ShowSettings()
        {
            if (_settingsForm == null || _settingsForm.IsDisposed)
            {
                _settingsForm = new SettingsForm(_settings);
                _settingsForm.Changed += delegate
                {
                    ApplyModel();
                    _overlay.ApplySettings();
                };
                _settingsForm.Show();
            }
            else
            {
                if (_settingsForm.WindowState == FormWindowState.Minimized)
                    _settingsForm.WindowState = FormWindowState.Normal;
                _settingsForm.Show();
                _settingsForm.Activate();
            }
        }

        static Icon LoadTrayIcon()
        {
            var assembly = Assembly.GetExecutingAssembly();
            using (var stream = assembly.GetManifestResourceStream("aw_tool_inputVision.wolf.png"))
            {
                if (stream == null) return SystemIcons.Application;
                using (var source = new Bitmap(stream))
                using (var frame = new Bitmap(32, 32, PixelFormat.Format32bppArgb))
                using (var graphics = Graphics.FromImage(frame))
                {
                    graphics.InterpolationMode = InterpolationMode.NearestNeighbor;
                    graphics.PixelOffsetMode = PixelOffsetMode.Half;
                    graphics.DrawImage(source, new Rectangle(0, 0, 32, 32));
                    IntPtr handle = frame.GetHicon();
                    try
                    {
                        using (Icon temp = Icon.FromHandle(handle))
                            return (Icon)temp.Clone();
                    }
                    finally
                    {
                        DestroyIcon(handle);
                    }
                }
            }
        }

        [DllImport("user32.dll", SetLastError = true)]
        static extern bool DestroyIcon(IntPtr handle);

        void SaveQuiet()
        {
            try
            {
                SettingsStore.Save(_settings);
            }
            catch
            {
            }
        }

        protected override void ExitThreadCore()
        {
            _poll.Stop();
            _poll.Dispose();
            _hook.Dispose();
            _icon.Visible = false;
            _icon.Dispose();
            if (_settingsForm != null && !_settingsForm.IsDisposed) _settingsForm.Dispose();
            _overlay.Dispose();
            base.ExitThreadCore();
        }
    }
}
