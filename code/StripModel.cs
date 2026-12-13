using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace AwToolInputVision
{
    enum TokenKind
    {
        Key,
        Plus,
        Pause,
        Break
    }

    sealed class StripToken
    {
        public TokenKind Kind;
        public string Id;
        public string Label;
        public bool IsMouse;
        public bool Held;
        public long ReleasedAtMs;
    }

    /// <summary>
    /// Visible key strip. A key still held joins the open group with "+".
    /// After every key is up, the gap until the next press picks the mark:
    /// shorter than the key fade is sequential, at least the key fade is "…",
    /// at least the clear time is "|". Pause is clamped just under the break.
    /// </summary>
    sealed class StripModel
    {
        readonly List<StripToken> _tokens = new List<StripToken>();
        readonly HashSet<string> _held = new HashSet<string>();
        long _lastReleaseMs;
        int _visible = 8;
        int _keyFadeMs = 700;
        int _clearMs = 1500;

        public IReadOnlyList<StripToken> Tokens
        {
            get { return _tokens; }
        }

        public int VisibleKeys
        {
            get { return _visible; }
            set
            {
                _visible = Clamp(value, 1, 16);
                ApplyCap();
                CleanupSeparators();
            }
        }

        public int KeyFadeMs
        {
            get { return _keyFadeMs; }
            set { _keyFadeMs = Math.Max(1, value); }
        }

        public int ClearMs
        {
            get { return _clearMs; }
            set { _clearMs = Math.Max(1, value); }
        }

        public int BreakMs
        {
            get { return _clearMs; }
        }

        public int PauseMs
        {
            get { return Math.Min(_keyFadeMs, Math.Max(0, _clearMs - 50)); }
        }

        public bool AnyHeld
        {
            get { return _held.Count > 0; }
        }

        public void KeyDown(string id, string label, bool isMouse, long nowMs)
        {
            if (string.IsNullOrEmpty(id) || _held.Contains(id)) return;

            bool chord = _held.Count > 0;
            _held.Add(id);

            if (!chord)
            {
                if (_tokens.Count > 0)
                {
                    long gap = nowMs - _lastReleaseMs;
                    if (gap >= BreakMs)
                        _tokens.Add(Mark(TokenKind.Break));
                    else if (gap >= PauseMs)
                        _tokens.Add(Mark(TokenKind.Pause));
                }
            }
            else if (EndsWithKey())
            {
                _tokens.Add(Mark(TokenKind.Plus));
            }

            _tokens.Add(new StripToken
            {
                Kind = TokenKind.Key,
                Id = id,
                Label = string.IsNullOrEmpty(label) ? "?" : label,
                IsMouse = isMouse,
                Held = true
            });
            ApplyCap();
            CleanupSeparators();
        }

        public void KeyUp(string id, long nowMs)
        {
            if (!_held.Remove(id)) return;
            _lastReleaseMs = nowMs;
            for (int i = _tokens.Count - 1; i >= 0; i--)
            {
                StripToken token = _tokens[i];
                if (token.Kind == TokenKind.Key && token.Held && token.Id == id)
                {
                    token.Held = false;
                    token.ReleasedAtMs = nowMs;
                    break;
                }
            }
        }

        public void Tick(long nowMs)
        {
            bool removed = false;
            for (int i = _tokens.Count - 1; i >= 0; i--)
            {
                StripToken token = _tokens[i];
                if (token.Kind != TokenKind.Key || token.Held) continue;
                if (nowMs - token.ReleasedAtMs >= _keyFadeMs)
                {
                    _tokens.RemoveAt(i);
                    removed = true;
                }
            }
            if (removed) CleanupSeparators();
        }

        public float KeyAlpha(StripToken token, long nowMs)
        {
            if (token == null || token.Kind != TokenKind.Key || token.Held) return 1f;
            float u = (nowMs - token.ReleasedAtMs) / (float)_keyFadeMs;
            if (u <= 0f) return 1f;
            if (u >= 1f) return 0f;
            return 1f - u;
        }

        public string ToDisplay()
        {
            var text = new StringBuilder();
            for (int i = 0; i < _tokens.Count; i++)
            {
                if (i > 0) text.Append(' ');
                StripToken token = _tokens[i];
                switch (token.Kind)
                {
                    case TokenKind.Key:
                        text.Append(token.Label);
                        break;
                    case TokenKind.Plus:
                        text.Append('+');
                        break;
                    case TokenKind.Pause:
                        text.Append('\u2026');
                        break;
                    case TokenKind.Break:
                        text.Append('|');
                        break;
                }
            }
            return text.ToString();
        }

        static StripToken Mark(TokenKind kind)
        {
            return new StripToken { Kind = kind, Label = "" };
        }

        bool EndsWithKey()
        {
            return _tokens.Count > 0 && _tokens[_tokens.Count - 1].Kind == TokenKind.Key;
        }

        void ApplyCap()
        {
            while (CountKeys() > _visible)
            {
                int index = -1;
                for (int i = 0; i < _tokens.Count; i++)
                {
                    if (_tokens[i].Kind == TokenKind.Key)
                    {
                        index = i;
                        break;
                    }
                }
                if (index < 0) break;
                _tokens.RemoveAt(index);
            }
        }

        int CountKeys()
        {
            int count = 0;
            for (int i = 0; i < _tokens.Count; i++)
            {
                if (_tokens[i].Kind == TokenKind.Key) count++;
            }
            return count;
        }

        void CleanupSeparators()
        {
            bool changed = true;
            while (changed)
            {
                changed = false;
                for (int i = _tokens.Count - 1; i >= 0; i--)
                {
                    if (_tokens[i].Kind == TokenKind.Key) continue;
                    bool left = i > 0 && _tokens[i - 1].Kind == TokenKind.Key;
                    bool right = i + 1 < _tokens.Count && _tokens[i + 1].Kind == TokenKind.Key;
                    if (!left || !right)
                    {
                        _tokens.RemoveAt(i);
                        changed = true;
                    }
                }
            }
        }

        static int Clamp(int value, int lo, int hi)
        {
            if (value < lo) return lo;
            if (value > hi) return hi;
            return value;
        }

        public static int RunSelfTest()
        {
            int fails = 0;
            fails += Expect("chord", Chord(), "Ctrl + C");
            fails += Expect("sequence", Sequence(), "A B");
            fails += Expect("pause", Pause(), "A \u2026 B");
            fails += Expect("break", Break(), "A | B");
            fails += Expect("fresh", FreshAfterClear(), "B");
            fails += Expect("cap", Cap(), "B C");
            fails += Expect("mouse", MouseLabel(), "LMB");
            fails += MouseFlag();
            fails += PauseClamp();
            fails += Expect("orphan", OrphanPlus(), "C");
            fails += Expect("row", SampleRow(), "A B \u2026 Ctrl + C | LMB");
            fails += Triangle();
            if (fails == 0)
            {
                Console.WriteLine("PASS all");
                return 0;
            }
            Console.WriteLine("FAIL " + fails.ToString(CultureInfo.InvariantCulture));
            return 1;
        }

        static StripModel Model()
        {
            return new StripModel
            {
                VisibleKeys = 8,
                KeyFadeMs = 700,
                ClearMs = 1500
            };
        }

        static string Chord()
        {
            StripModel model = Model();
            model.KeyDown("ctrl", "Ctrl", false, 0);
            model.KeyDown("c", "C", false, 10);
            return model.ToDisplay();
        }

        static string Sequence()
        {
            StripModel model = Model();
            model.KeyDown("a", "A", false, 0);
            model.KeyUp("a", 0);
            model.KeyDown("b", "B", false, 100);
            return model.ToDisplay();
        }

        static string Pause()
        {
            StripModel model = Model();
            model.KeyDown("a", "A", false, 0);
            model.KeyUp("a", 0);
            model.KeyDown("b", "B", false, 700);
            return model.ToDisplay();
        }

        static string Break()
        {
            StripModel model = Model();
            model.KeyDown("a", "A", false, 0);
            model.KeyUp("a", 0);
            model.KeyDown("b", "B", false, 1500);
            return model.ToDisplay();
        }

        static string FreshAfterClear()
        {
            StripModel model = Model();
            model.KeyDown("a", "A", false, 0);
            model.KeyUp("a", 0);
            model.Tick(700);
            model.KeyDown("b", "B", false, 5000);
            return model.ToDisplay();
        }

        static string Cap()
        {
            StripModel model = Model();
            model.VisibleKeys = 2;
            model.KeyDown("a", "A", false, 0);
            model.KeyUp("a", 10);
            model.KeyDown("b", "B", false, 20);
            model.KeyUp("b", 30);
            model.KeyDown("c", "C", false, 40);
            return model.ToDisplay();
        }

        static string MouseLabel()
        {
            StripModel model = Model();
            model.KeyDown("m", "LMB", true, 0);
            return model.ToDisplay();
        }

        static int MouseFlag()
        {
            StripModel model = Model();
            model.KeyDown("m", "LMB", true, 0);
            bool ok = model.Tokens.Count == 1 && model.Tokens[0].IsMouse;
            Console.WriteLine(ok ? "PASS mouse flag" : "FAIL mouse flag");
            return ok ? 0 : 1;
        }

        static int PauseClamp()
        {
            var model = new StripModel { KeyFadeMs = 2000, ClearMs = 500, VisibleKeys = 8 };
            bool limits = model.PauseMs == 450 && model.BreakMs == 500 && model.PauseMs < model.BreakMs;
            model.KeyDown("a", "A", false, 0);
            model.KeyUp("a", 0);
            model.KeyDown("b", "B", false, 400);
            bool sequence = model.ToDisplay() == "A B";

            model = new StripModel { KeyFadeMs = 2000, ClearMs = 500, VisibleKeys = 8 };
            model.KeyDown("a", "A", false, 0);
            model.KeyUp("a", 0);
            model.KeyDown("b", "B", false, 450);
            bool pause = model.ToDisplay() == "A \u2026 B";

            model = new StripModel { KeyFadeMs = 2000, ClearMs = 500, VisibleKeys = 8 };
            model.KeyDown("a", "A", false, 0);
            model.KeyUp("a", 0);
            model.KeyDown("b", "B", false, 500);
            bool brk = model.ToDisplay() == "A | B";

            bool ok = limits && sequence && pause && brk;
            if (!ok)
            {
                Console.WriteLine("FAIL pause clamp limits=" + limits + " seq=" + sequence + " pause=" + pause + " break=" + brk);
                return 1;
            }
            Console.WriteLine("PASS pause clamp");
            return 0;
        }

        static string SampleRow()
        {
            StripModel model = Model();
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
            return model.ToDisplay();
        }

        static string OrphanPlus()
        {
            StripModel model = Model();
            model.KeyDown("ctrl", "Ctrl", false, 0);
            model.KeyDown("c", "C", false, 10);
            model.KeyUp("ctrl", 20);
            model.Tick(20 + model.KeyFadeMs);
            return model.ToDisplay();
        }

        static int Triangle()
        {
            bool corner = Grip.Hit(98, 2, 100, 16);
            bool body = Grip.Hit(40, 20, 100, 16);
            bool scale = Grip.HitScale(98, 98, 100, 100, 16);
            bool notScale = Grip.HitScale(40, 40, 100, 100, 16);
            bool ok = corner && !body && scale && !notScale;
            Console.WriteLine(ok ? "PASS triangle" : "FAIL triangle corner=" + corner + " body=" + body);
            return ok ? 0 : 1;
        }

        static int Expect(string name, string actual, string expected)
        {
            if (actual == expected)
            {
                Console.WriteLine("PASS " + name);
                return 0;
            }
            Console.WriteLine("FAIL " + name + " got [" + actual + "] want [" + expected + "]");
            return 1;
        }
    }

    static class Grip
    {
        public static bool Hit(int x, int y, int width, int tri)
        {
            int dx = (width - 1) - x;
            int dy = y - 1;
            if (dx < -6 || dy < -6) return false;
            if (dx > tri + 6 || dy > tri + 6) return false;
            return dx + dy <= tri + 8;
        }

        public static bool HitScale(int x, int y, int width, int height, int tri)
        {
            int dx = (width - 1) - x;
            int dy = (height - 1) - y;
            if (dx < -6 || dy < -6) return false;
            if (dx > tri + 6 || dy > tri + 6) return false;
            return dx + dy <= tri + 8;
        }
    }

    static class AppClock
    {
        static readonly long Start = System.Diagnostics.Stopwatch.GetTimestamp();

        public static long NowMs
        {
            get { return (System.Diagnostics.Stopwatch.GetTimestamp() - Start) * 1000L / System.Diagnostics.Stopwatch.Frequency; }
        }
    }
}
