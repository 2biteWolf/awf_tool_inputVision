using System;
using System.Globalization;
using System.Runtime.InteropServices;

namespace AwToolInputVision
{
    /// <summary>
    /// Low-level hooks stay on the UI thread and only enqueue. The hook
    /// procedure must return immediately or Windows removes it.
    /// </summary>
    sealed class InputHook : IDisposable
    {
        const int WhKeyboardLl = 13;
        const int WhMouseLl = 14;
        const int WmKeyDown = 0x0100;
        const int WmKeyUp = 0x0101;
        const int WmSysKeyDown = 0x0104;
        const int WmSysKeyUp = 0x0105;
        const int WmLButtonDown = 0x0201;
        const int WmLButtonUp = 0x0202;
        const int WmRButtonDown = 0x0204;
        const int WmRButtonUp = 0x0205;
        const int WmMButtonDown = 0x0207;
        const int WmMButtonUp = 0x0208;
        const int WmMouseWheel = 0x020A;
        const int WmXButtonDown = 0x020B;
        const int WmXButtonUp = 0x020C;
        const uint LlkfUp = 0x80;

        delegate IntPtr HookProc(int nCode, IntPtr wParam, IntPtr lParam);

        readonly HookProc _keyboardProc;
        readonly HookProc _mouseProc;
        IntPtr _keyboard;
        IntPtr _mouse;
        bool _disposed;

        public event Action<string, string, bool> Down;
        public event Action<string> Up;

        public InputHook()
        {
            _keyboardProc = KeyboardProc;
            _mouseProc = MouseProc;
        }

        public bool Install()
        {
            _keyboard = SetWindowsHookEx(WhKeyboardLl, _keyboardProc, IntPtr.Zero, 0);
            _mouse = SetWindowsHookEx(WhMouseLl, _mouseProc, IntPtr.Zero, 0);
            return _keyboard != IntPtr.Zero && _mouse != IntPtr.Zero;
        }

        public void Dispose()
        {
            if (_disposed) return;
            _disposed = true;
            if (_keyboard != IntPtr.Zero) UnhookWindowsHookEx(_keyboard);
            if (_mouse != IntPtr.Zero) UnhookWindowsHookEx(_mouse);
            _keyboard = IntPtr.Zero;
            _mouse = IntPtr.Zero;
        }

        IntPtr KeyboardProc(int nCode, IntPtr wParam, IntPtr lParam)
        {
            if (nCode >= 0 && lParam != IntPtr.Zero)
            {
                try
                {
                    var data = Marshal.PtrToStructure<KbdLlHook>(lParam);
                    int msg = wParam.ToInt32();
                    bool up = msg == WmKeyUp || msg == WmSysKeyUp || (data.flags & LlkfUp) != 0;
                    bool down = msg == WmKeyDown || msg == WmSysKeyDown;
                    string id = "k" + data.vkCode.ToString(CultureInfo.InvariantCulture);
                    if (up)
                    {
                        Action<string> handler = Up;
                        if (handler != null) handler(id);
                    }
                    else if (down)
                    {
                        Action<string, string, bool> handler = Down;
                        if (handler != null) handler(id, KeyNames.Label(data.vkCode), false);
                    }
                }
                catch
                {
                }
            }
            return CallNextHookEx(_keyboard, nCode, wParam, lParam);
        }

        IntPtr MouseProc(int nCode, IntPtr wParam, IntPtr lParam)
        {
            if (nCode >= 0 && lParam != IntPtr.Zero)
            {
                try
                {
                    var data = Marshal.PtrToStructure<MsLlHook>(lParam);
                    int msg = wParam.ToInt32();
                    if (msg == WmMouseWheel)
                    {
                        short delta = (short)((data.mouseData >> 16) & 0xFFFF);
                        string id = delta >= 0 ? "msU" : "msD";
                        string label = delta >= 0 ? "Up" : "Dn";
                        Action<string, string, bool> down = Down;
                        Action<string> up = Up;
                        if (down != null) down(id, label, true);
                        if (up != null) up(id);
                    }
                    else
                    {
                        string id;
                        string label;
                        bool isDown;
                        bool isUp;
                        if (!MouseButton(msg, data.mouseData, out id, out label, out isDown, out isUp))
                        {
                            return CallNextHookEx(_mouse, nCode, wParam, lParam);
                        }
                        if (isDown)
                        {
                            Action<string, string, bool> handler = Down;
                            if (handler != null) handler(id, label, true);
                        }
                        else if (isUp)
                        {
                            Action<string> handler = Up;
                            if (handler != null) handler(id);
                        }
                    }
                }
                catch
                {
                }
            }
            return CallNextHookEx(_mouse, nCode, wParam, lParam);
        }

        static bool MouseButton(int msg, uint mouseData, out string id, out string label, out bool isDown, out bool isUp)
        {
            id = null;
            label = null;
            isDown = false;
            isUp = false;
            switch (msg)
            {
                case WmLButtonDown: id = "msL"; label = "LMB"; isDown = true; return true;
                case WmLButtonUp: id = "msL"; label = "LMB"; isUp = true; return true;
                case WmRButtonDown: id = "msR"; label = "RMB"; isDown = true; return true;
                case WmRButtonUp: id = "msR"; label = "RMB"; isUp = true; return true;
                case WmMButtonDown: id = "msM"; label = "MMB"; isDown = true; return true;
                case WmMButtonUp: id = "msM"; label = "MMB"; isUp = true; return true;
                case WmXButtonDown:
                case WmXButtonUp:
                    int which = (int)((mouseData >> 16) & 0xFFFF);
                    id = which == 2 ? "msX2" : "msX1";
                    label = which == 2 ? "X2" : "X1";
                    isDown = msg == WmXButtonDown;
                    isUp = msg == WmXButtonUp;
                    return true;
                default:
                    return false;
            }
        }

        [StructLayout(LayoutKind.Sequential)]
        struct KbdLlHook
        {
            public uint vkCode;
            public uint scanCode;
            public uint flags;
            public uint time;
            public UIntPtr extra;
        }

        [StructLayout(LayoutKind.Sequential)]
        struct MsLlHook
        {
            public int ptX;
            public int ptY;
            public uint mouseData;
            public uint flags;
            public uint time;
            public UIntPtr extra;
        }

        [DllImport("user32.dll", SetLastError = true)]
        static extern IntPtr SetWindowsHookEx(int idHook, HookProc lpfn, IntPtr hMod, uint dwThreadId);

        [DllImport("user32.dll", SetLastError = true)]
        static extern bool UnhookWindowsHookEx(IntPtr hhk);

        [DllImport("user32.dll")]
        static extern IntPtr CallNextHookEx(IntPtr hhk, int nCode, IntPtr wParam, IntPtr lParam);
    }
}
