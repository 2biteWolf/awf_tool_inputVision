using System.Globalization;

namespace AwToolInputVision
{
    static class KeyNames
    {
        public static string Label(uint vk)
        {
            if (vk >= 0x41 && vk <= 0x5A) return ((char)vk).ToString();
            if (vk >= 0x30 && vk <= 0x39) return ((char)vk).ToString();
            if (vk >= 0x70 && vk <= 0x87) return "F" + (vk - 0x6F).ToString(CultureInfo.InvariantCulture);

            switch (vk)
            {
                case 0x08: return "Back";
                case 0x09: return "Tab";
                case 0x0D: return "Enter";
                case 0x10: return "Shift";
                case 0x11: return "Ctrl";
                case 0x12: return "Alt";
                case 0x13: return "Pause";
                case 0x14: return "Caps";
                case 0x1B: return "Esc";
                case 0x20: return "Space";
                case 0x21: return "PgUp";
                case 0x22: return "PgDn";
                case 0x23: return "End";
                case 0x24: return "Home";
                case 0x25: return "Left";
                case 0x26: return "Up";
                case 0x27: return "Right";
                case 0x28: return "Down";
                case 0x2C: return "PrtSc";
                case 0x2D: return "Ins";
                case 0x2E: return "Del";
                case 0x5B: return "Win";
                case 0x5C: return "Win";
                case 0x5D: return "Menu";
                case 0x60: return "N0";
                case 0x61: return "N1";
                case 0x62: return "N2";
                case 0x63: return "N3";
                case 0x64: return "N4";
                case 0x65: return "N5";
                case 0x66: return "N6";
                case 0x67: return "N7";
                case 0x68: return "N8";
                case 0x69: return "N9";
                case 0x6A: return "N*";
                case 0x6B: return "N+";
                case 0x6D: return "N-";
                case 0x6E: return "N.";
                case 0x6F: return "N/";
                case 0x90: return "Num";
                case 0x91: return "Scroll";
                case 0xA0: return "Shift";
                case 0xA1: return "Shift";
                case 0xA2: return "Ctrl";
                case 0xA3: return "Ctrl";
                case 0xA4: return "Alt";
                case 0xA5: return "Alt";
                case 0xBA: return ";";
                case 0xBB: return "=";
                case 0xBC: return ",";
                case 0xBD: return "-";
                case 0xBE: return ".";
                case 0xBF: return "/";
                case 0xC0: return "`";
                case 0xDB: return "[";
                case 0xDC: return "\\";
                case 0xDD: return "]";
                case 0xDE: return "'";
                default:
                    return "K" + vk.ToString("X", CultureInfo.InvariantCulture);
            }
        }
    }
}
