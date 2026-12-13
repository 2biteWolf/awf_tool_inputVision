using System;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;

namespace AwToolInputVision
{
    sealed class AppSettings
    {
        public int AnchorRight = int.MinValue;
        public int AnchorTop = int.MinValue;
        public double ClearSeconds = 1.5;
        public double KeyFadeSeconds = 0.7;
        public int VisibleKeys = 8;
        public int ScalePercent = 100;
        public int Weight = 2;
        public bool WhiteOutline;
        public bool BlackOutline;
        public const int DefaultContrastR = 0xB6;
        public const int DefaultContrastG = 0xFF;
        public const int DefaultContrastB = 0x00;
        public int ContrastR = DefaultContrastR;
        public int ContrastG = DefaultContrastG;
        public int ContrastB = DefaultContrastB;
        public bool DarkMode = true;

        public bool HasAnchor
        {
            get { return AnchorRight != int.MinValue && AnchorTop != int.MinValue; }
        }

        public void Clamp()
        {
            ClearSeconds = ClampD(ClearSeconds, 0.3, 4.0);
            KeyFadeSeconds = ClampD(KeyFadeSeconds, 0.15, 2.0);
            VisibleKeys = ClampI(VisibleKeys, 1, 16);
            ScalePercent = ClampI(ScalePercent, 70, 180);
            Weight = ClampI(Weight, 1, 5);
            ContrastR = ClampI(ContrastR, 0, 255);
            ContrastG = ClampI(ContrastG, 0, 255);
            ContrastB = ClampI(ContrastB, 0, 255);
        }

        public Color ContrastColor()
        {
            return Color.FromArgb(ClampI(ContrastR, 0, 255), ClampI(ContrastG, 0, 255), ClampI(ContrastB, 0, 255));
        }

        public static double SliderToClear(int slider)
        {
            double t = ClampI(slider, 0, 100) / 100.0;
            return 4.0 - (4.0 - 0.3) * t;
        }

        public static int ClearToSlider(double seconds)
        {
            double t = (4.0 - ClampD(seconds, 0.3, 4.0)) / (4.0 - 0.3);
            return ClampI((int)Math.Round(t * 100.0), 0, 100);
        }

        public static double SliderToFade(int slider)
        {
            double t = ClampI(slider, 0, 100) / 100.0;
            return 2.0 - (2.0 - 0.15) * t;
        }

        public static int FadeToSlider(double seconds)
        {
            double t = (2.0 - ClampD(seconds, 0.15, 2.0)) / (2.0 - 0.15);
            return ClampI((int)Math.Round(t * 100.0), 0, 100);
        }

        static double ClampD(double value, double lo, double hi)
        {
            if (value < lo) return lo;
            if (value > hi) return hi;
            return value;
        }

        static int ClampI(int value, int lo, int hi)
        {
            if (value < lo) return lo;
            if (value > hi) return hi;
            return value;
        }
    }

    static class SettingsStore
    {
        static readonly Regex Pair = new Regex(
            "\"(?<k>anchorRight|anchorTop|clearSeconds|keyFadeSeconds|visibleKeys|scalePercent|weight|whiteOutline|blackOutline|contrastR|contrastG|contrastB|darkMode)\"\\s*:\\s*(?<v>-?\\d+(?:\\.\\d+)?|true|false)",
            RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

        public static string FilePath
        {
            get { return Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "settings.json"); }
        }

        public static AppSettings Load()
        {
            var settings = new AppSettings();
            try
            {
                if (File.Exists(FilePath))
                    Parse(File.ReadAllText(FilePath), settings);
            }
            catch
            {
                settings = new AppSettings();
            }
            settings.Clamp();
            return settings;
        }

        public static void Save(AppSettings settings)
        {
            settings.Clamp();
            var inv = CultureInfo.InvariantCulture;
            var text = new StringBuilder();
            text.AppendLine("{");
            text.AppendLine("  \"anchorRight\": " + settings.AnchorRight.ToString(inv) + ",");
            text.AppendLine("  \"anchorTop\": " + settings.AnchorTop.ToString(inv) + ",");
            text.AppendLine("  \"clearSeconds\": " + settings.ClearSeconds.ToString("0.###", inv) + ",");
            text.AppendLine("  \"keyFadeSeconds\": " + settings.KeyFadeSeconds.ToString("0.###", inv) + ",");
            text.AppendLine("  \"visibleKeys\": " + settings.VisibleKeys.ToString(inv) + ",");
            text.AppendLine("  \"scalePercent\": " + settings.ScalePercent.ToString(inv) + ",");
            text.AppendLine("  \"weight\": " + settings.Weight.ToString(inv) + ",");
            text.AppendLine("  \"whiteOutline\": " + (settings.WhiteOutline ? "true" : "false") + ",");
            text.AppendLine("  \"blackOutline\": " + (settings.BlackOutline ? "true" : "false") + ",");
            text.AppendLine("  \"contrastR\": " + settings.ContrastR.ToString(inv) + ",");
            text.AppendLine("  \"contrastG\": " + settings.ContrastG.ToString(inv) + ",");
            text.AppendLine("  \"contrastB\": " + settings.ContrastB.ToString(inv) + ",");
            text.AppendLine("  \"darkMode\": " + (settings.DarkMode ? "true" : "false"));
            text.AppendLine("}");
            File.WriteAllText(FilePath, text.ToString(), new UTF8Encoding(false));
        }

        static void Parse(string json, AppSettings settings)
        {
            foreach (Match match in Pair.Matches(json))
            {
                string key = match.Groups["k"].Value;
                string value = match.Groups["v"].Value;
                switch (key)
                {
                    case "anchorRight":
                        settings.AnchorRight = int.Parse(value, CultureInfo.InvariantCulture);
                        break;
                    case "anchorTop":
                        settings.AnchorTop = int.Parse(value, CultureInfo.InvariantCulture);
                        break;
                    case "clearSeconds":
                        settings.ClearSeconds = double.Parse(value, CultureInfo.InvariantCulture);
                        break;
                    case "keyFadeSeconds":
                        settings.KeyFadeSeconds = double.Parse(value, CultureInfo.InvariantCulture);
                        break;
                    case "visibleKeys":
                        settings.VisibleKeys = int.Parse(value, CultureInfo.InvariantCulture);
                        break;
                    case "scalePercent":
                        settings.ScalePercent = int.Parse(value, CultureInfo.InvariantCulture);
                        break;
                    case "weight":
                        settings.Weight = int.Parse(value, CultureInfo.InvariantCulture);
                        break;
                    case "whiteOutline":
                        settings.WhiteOutline = value.Equals("true", StringComparison.OrdinalIgnoreCase);
                        break;
                    case "blackOutline":
                        settings.BlackOutline = value.Equals("true", StringComparison.OrdinalIgnoreCase);
                        break;
                    case "contrastR":
                        settings.ContrastR = int.Parse(value, CultureInfo.InvariantCulture);
                        break;
                    case "contrastG":
                        settings.ContrastG = int.Parse(value, CultureInfo.InvariantCulture);
                        break;
                    case "contrastB":
                        settings.ContrastB = int.Parse(value, CultureInfo.InvariantCulture);
                        break;
                    case "darkMode":
                        settings.DarkMode = value.Equals("true", StringComparison.OrdinalIgnoreCase);
                        break;
                }
            }
        }
    }
}
