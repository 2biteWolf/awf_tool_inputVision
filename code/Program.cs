using System;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;
using Microsoft.Win32.SafeHandles;

namespace AwToolInputVision
{
    static class Program
    {
        const int AttachParentProcess = -1;
        const int StdOutputHandle = -11;

        internal static string ProductVersion()
        {
            try
            {
                FileVersionInfo info = FileVersionInfo.GetVersionInfo(Application.ExecutablePath);
                string v = info.ProductVersion;
                if (string.IsNullOrEmpty(v)) return "1.0.0";
                int plus = v.IndexOf('+');
                if (plus >= 0) v = v.Substring(0, plus);
                return v.Trim();
            }
            catch
            {
                return "1.0.0";
            }
        }

        [STAThread]
        static int Main(string[] args)
        {
            if (Has(args, "--selftest"))
            {
                EnsureConsole();
                return StripModel.RunSelfTest();
            }
            if (Has(args, "--preview"))
            {
                return WritePreview(PreviewPath(args));
            }

            Mutex mutex = null;
            bool owned = false;
            try
            {
                mutex = new Mutex(false, @"Local\aw_tool_inputVision");
                try
                {
                    owned = mutex.WaitOne(0);
                }
                catch (AbandonedMutexException)
                {
                    owned = true;
                }
                if (!owned)
                {
                    SignalSettings();
                    return 0;
                }

                using (var show = new EventWaitHandle(false, EventResetMode.AutoReset, @"Local\aw_tool_inputVision.show"))
                {
                    Application.EnableVisualStyles();
                    Application.SetCompatibleTextRenderingDefault(false);
                    try
                    {
                        Application.Run(new TrayApp(show));
                    }
                    catch (Exception ex)
                    {
                        MessageBox.Show(ex.ToString(), "aw_tool_inputVision");
                        return 1;
                    }
                }
                return 0;
            }
            finally
            {
                if (mutex != null)
                {
                    if (owned)
                    {
                        try { mutex.ReleaseMutex(); }
                        catch (ApplicationException) { }
                    }
                    mutex.Dispose();
                }
            }
        }

        static void SignalSettings()
        {
            try
            {
                using (EventWaitHandle ev = EventWaitHandle.OpenExisting(@"Local\aw_tool_inputVision.show"))
                    ev.Set();
            }
            catch (WaitHandleCannotBeOpenedException)
            {
            }
        }

        static bool Has(string[] args, string name)
        {
            if (args == null) return false;
            for (int i = 0; i < args.Length; i++)
            {
                if (string.Equals(args[i], name, StringComparison.OrdinalIgnoreCase)) return true;
            }
            return false;
        }

        static string PreviewPath(string[] args)
        {
            for (int i = 0; i < args.Length - 1; i++)
            {
                if (string.Equals(args[i], "--preview", StringComparison.OrdinalIgnoreCase))
                    return args[i + 1];
            }
            return Path.Combine(Path.GetTempPath(), "aw_tool_inputVision_preview.png");
        }

        static int WritePreview(string path)
        {
            try
            {
                return WritePreviewCore(path);
            }
            catch (Exception ex)
            {
                File.WriteAllText(path + ".err", ex.ToString());
                return 1;
            }
        }

        static int WritePreviewCore(string path)
        {
            StripModel model = Sample();
            var settings = new AppSettings();
            settings.ScalePercent = 140;
            settings.Weight = 3;
            settings.WhiteOutline = false;
            int triangle;
            using (var bitmap = StripPainter.Render(model, settings, 1f, 1710, 1f, out triangle))
                bitmap.Save(path, ImageFormat.Png);

            string outlinePath = Path.Combine(
                Path.GetDirectoryName(path) ?? Path.GetTempPath(),
                Path.GetFileNameWithoutExtension(path) + "_outline.png");
            settings.WhiteOutline = true;
            settings.BlackOutline = false;
            settings.Weight = 4;
            using (var bitmap = StripPainter.Render(model, settings, 0.35f, 1710, 1f, out triangle))
                bitmap.Save(outlinePath, ImageFormat.Png);

            string dir = Path.GetDirectoryName(path) ?? Path.GetTempPath();
            string stem = Path.GetFileNameWithoutExtension(path);
            string blackPath = Path.Combine(dir, stem + "_black.png");
            settings.WhiteOutline = false;
            settings.BlackOutline = true;
            using (var bitmap = StripPainter.Render(model, settings, 1f, 1710, 1f, out triangle))
                bitmap.Save(blackPath, ImageFormat.Png);

            string bothPath = Path.Combine(dir, stem + "_both.png");
            settings.WhiteOutline = true;
            settings.BlackOutline = true;
            using (var bitmap = StripPainter.Render(model, settings, 1f, 1710, 1f, out triangle))
                bitmap.Save(bothPath, ImageFormat.Png);

            string contrastPath = Path.Combine(dir, stem + "_contrast.png");
            settings.WhiteOutline = false;
            settings.BlackOutline = false;
            settings.ContrastR = 0x00;
            settings.ContrastG = 0xE5;
            settings.ContrastB = 0xFF;
            using (var bitmap = StripPainter.Render(model, settings, 1f, 1710, 1f, out triangle))
                bitmap.Save(contrastPath, ImageFormat.Png);
            return 0;
        }

        static StripModel Sample()
        {
            var model = new StripModel();
            model.VisibleKeys = 8;
            model.KeyFadeMs = 500;
            model.ClearMs = 1000;
            model.KeyDown("a", "A", false, 0);
            model.KeyUp("a", 10);
            model.KeyDown("b", "B", false, 20);
            model.KeyUp("b", 30);
            model.KeyDown("ctrl", "Ctrl", false, 600);
            model.KeyDown("c", "C", false, 650);
            model.KeyUp("ctrl", 700);
            model.KeyUp("c", 710);
            model.KeyDown("lmb", "LMB", true, 1710);
            model.KeyFadeMs = 60000;
            return model;
        }

        static void EnsureConsole()
        {
            if (!AttachConsole(AttachParentProcess)) AllocConsole();
            IntPtr handle = GetStdHandle(StdOutputHandle);
            var safe = new SafeFileHandle(handle, false);
            var writer = new StreamWriter(new FileStream(safe, FileAccess.Write)) { AutoFlush = true };
            Console.SetOut(writer);
            Console.SetError(writer);
        }

        [DllImport("kernel32.dll", SetLastError = true)]
        static extern bool AttachConsole(int processId);

        [DllImport("kernel32.dll", SetLastError = true)]
        static extern bool AllocConsole();

        [DllImport("kernel32.dll", SetLastError = true)]
        static extern IntPtr GetStdHandle(int handle);
    }
}
