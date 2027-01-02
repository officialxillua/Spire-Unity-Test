// Keys and mouse. Works with Unity's new Input System and with the old one, whichever the project uses.
using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace SpireTest
{
    public enum Act { Fwd, Back, Left, Right, Sprint, Dodge, Jump, Parry, Launch, ClassMove, Use, LockOn, Tree, Pause, Test, S1, S2, S3, S4, S5, S6, S7, S8, S9, S10, Photo, Map }

    public static class In
    {
        // ten abilities on 1 to 0 (Owen, 29 December; the browser game had 1 2 3 R G 5 6 T V B), T to eat, H for the weapon. The Warlock's pets: WarlockPets2.KeyName
        public static readonly string[] SlotKey = { "1", "2", "3", "4", "5", "6", "7", "8", "9", "0" };
        // Ctrl lets the mouse go: then it neither turns the camera nor strikes
        public static bool Loose;
        // somebody writes in the chat: no key and no click reaches the game, but everything else goes on (Robot would also stop the clock, the weather and the saving)
        static bool chat; public static bool Chat { get { return chat || Loading.On || Cine.On; } set { chat = value; } } // the loading screen holds the keys in the same way
        // the self-test plays through these instead of a keyboard
        public static bool Robot; public static readonly bool[] RHeld = new bool[27], RDown = new bool[27]; public static bool RFire, RFireDown, RAim; public static Vector2 RLook;

#if ENABLE_INPUT_SYSTEM
        internal static readonly int[] Keys = System.Array.ConvertAll(new[] { Key.W, Key.S, Key.A, Key.D, Key.LeftShift, Key.Space, Key.X, Key.F, Key.C, Key.Z, Key.E, Key.Q, Key.L, Key.Escape, Key.F1,
            Key.Digit1, Key.Digit2, Key.Digit3, Key.Digit4, Key.Digit5, Key.Digit6, Key.Digit7, Key.Digit8, Key.Digit9, Key.Digit0, Key.F2, Key.M }, k => (int)k);
        // a key as a number: that of Unity, and beyond it the two side buttons of a mouse
        const int Side1 = 1000, Side2 = 1001; internal const string DigitWord = "Digit";
        internal static bool Is(int c, bool held) { if (c >= Side1) { var m = Mouse.current; if (m == null) return false; var b = c == Side1 ? m.backButton : m.forwardButton; return held ? b.isPressed : b.wasPressedThisFrame; } var k = Keyboard.current; return k != null && c > 0 && (held ? k[(Key)c].isPressed : k[(Key)c].wasPressedThisFrame); }
        /// the key that went down in this frame, whichever it is; 0: none
        internal static int AnyKey() { if (Is(Side1, false)) return Side1; if (Is(Side2, false)) return Side2; var k = Keyboard.current; if (k != null) foreach (var q in k.allKeys) if (q != null && q.wasPressedThisFrame) return (int)q.keyCode; return 0; }
        internal static string KeyWord(int c) { return c == Side1 ? "Mouse3" : c == Side2 ? "Mouse4" : ((Key)c).ToString(); }
        internal static int KeyOf(string w) { Key k; return w == "Mouse3" ? Side1 : w == "Mouse4" ? Side2 : w.Length > 0 && !char.IsDigit(w[0]) && System.Enum.TryParse(w, out k) ? (int)k : 0; }
        static bool KHeld(int i) { return Is(Now((Act)i), true); }
        static bool KDown(int i) { var k = Keyboard.current; return k != null && i == (int)Act.Test && k[Key.Backquote].wasPressedThisFrame || Is(Now((Act)i), false) || i == (int)Act.Launch && !Loose && !Chat && Mouse.current != null && Mouse.current.middleButton.wasPressedThisFrame; }
        public static bool Fire { get { return Robot ? RFire : !Loose && !Chat && Mouse.current != null && Mouse.current.leftButton.isPressed; } }
        public static bool FireDown { get { return Robot ? RFireDown : !Loose && !Chat && Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame; } }
        public static bool Aim { get { return Robot ? RAim : Right && !Combat.Takes; } }
        /// the right button itself, whatever it is for
        public static bool Right { get { return !Robot && !Loose && !Chat && Mouse.current != null && Mouse.current.rightButton.isPressed; } }
        public static bool RightDown { get { return !Robot && !Loose && !Chat && Mouse.current != null && Mouse.current.rightButton.wasPressedThisFrame; } }
        public static Vector2 Look { get { return Robot ? RLook : Loose || Chat ? Vector2.zero : Mouse.current != null ? Mouse.current.delta.ReadValue() * .05f : Vector2.zero; } }
        /// X, for the marker on the map
        public static bool MarkDown { get { var k = Keyboard.current; return k != null && !Robot && !Chat && k.xKey.wasPressedThisFrame; } }
        public static float Wheel { get { return Robot || Chat || Mouse.current == null ? 0 : Mathf.Clamp(Mouse.current.scroll.ReadValue().y, -1, 1); } }
        public static Vector2 Pointer { get { return Mouse.current != null ? Mouse.current.position.ReadValue() : Vector2.zero; } }
#else
        internal static readonly int[] Keys = System.Array.ConvertAll(new[] { KeyCode.W, KeyCode.S, KeyCode.A, KeyCode.D, KeyCode.LeftShift, KeyCode.Space, KeyCode.X, KeyCode.F, KeyCode.C, KeyCode.Z, KeyCode.E, KeyCode.Q, KeyCode.L, KeyCode.Escape, KeyCode.F1,
            KeyCode.Alpha1, KeyCode.Alpha2, KeyCode.Alpha3, KeyCode.Alpha4, KeyCode.Alpha5, KeyCode.Alpha6, KeyCode.Alpha7, KeyCode.Alpha8, KeyCode.Alpha9, KeyCode.Alpha0, KeyCode.F2, KeyCode.M }, k => (int)k);
        internal const string DigitWord = "Alpha"; internal static bool Is(int c, bool held) { return c > 0 && (held ? Input.GetKey((KeyCode)c) : Input.GetKeyDown((KeyCode)c)); }
        internal static int AnyKey() { if (!Input.anyKeyDown) return 0; foreach (KeyCode k in System.Enum.GetValues(typeof(KeyCode))) if ((k < KeyCode.Mouse0 || k == KeyCode.Mouse3 || k == KeyCode.Mouse4) && k != KeyCode.None && Input.GetKeyDown(k)) return (int)k; return 0; }
        internal static string KeyWord(int c) { return ((KeyCode)c).ToString(); }
        internal static int KeyOf(string w) { KeyCode k; return w.Length > 0 && !char.IsDigit(w[0]) && System.Enum.TryParse(w, out k) ? (int)k : 0; }
        static bool KHeld(int i) { return Is(Now((Act)i), true); }
        static bool KDown(int i) { return Is(Now((Act)i), false) || i == (int)Act.Test && Input.GetKeyDown(KeyCode.BackQuote) || i == (int)Act.Launch && !Loose && !Chat && Input.GetMouseButtonDown(2); }
        public static bool Fire { get { return Robot ? RFire : !Loose && !Chat && Input.GetMouseButton(0); } }
        public static bool FireDown { get { return Robot ? RFireDown : !Loose && !Chat && Input.GetMouseButtonDown(0); } }
        public static bool Aim { get { return Robot ? RAim : Right && !Combat.Takes; } }
        public static bool Right { get { return !Robot && !Loose && !Chat && Input.GetMouseButton(1); } }
        public static bool RightDown { get { return !Robot && !Loose && !Chat && Input.GetMouseButtonDown(1); } }
        public static Vector2 Look { get { return Robot ? RLook : Loose || Chat ? Vector2.zero : new Vector2(Input.GetAxisRaw("Mouse X"), Input.GetAxisRaw("Mouse Y")); } }
        public static bool MarkDown { get { return !Robot && !Chat && Input.GetKeyDown(KeyCode.X); } }
        public static float Wheel { get { return Robot || Chat ? 0 : Mathf.Clamp(Input.mouseScrollDelta.y, -1, 1); } }
        public static Vector2 Pointer { get { return Input.mousePosition; } }
#endif
        /// the key an act lies on just now: in the action style the dash is on Alt and the jump on the space bar, but not while a window is open
        public static int Now(Act a) { if (a == Act.Dodge || a == Act.Jump) if (Combat.On && !Hud.Open) return a == Act.Jump ? Keys[(int)Act.Dodge] : alt != 0 ? alt : alt = KeyOf("LeftAlt"); return Keys[(int)a]; }
        static int alt; public static string Name(Act a) { return (a == Act.Dodge || a == Act.Jump) && Combat.On ? a == Act.Jump ? KeyText(Keys[(int)Act.Dodge]) : "Alt" : KeyText(Keys[(int)a]); }
        /// a key of the boxes that somebody added, and the plain numbers 1 to 0 whatever lies on them
        public static bool Code(int c) { return !Chat && !Robot && Is(c, false); }
        public static bool Digit(int i) { return Robot ? !Chat && RDown[(int)Act.S1 + i] : Code(KeyOf(DigitWord + (i + 1) % 10)); }
        // as short as it has to be on a key cap
        public static string KeyText(int c)
        {
            string w = KeyWord(c); if (w.StartsWith("Digit") || w.StartsWith("Alpha")) return w.Substring(5); if (w.StartsWith("Numpad")) return "N" + Short(w.Substring(6)); if (w.StartsWith("Keypad")) return "N" + Short(w.Substring(6)); return w == "Mouse3" ? "M4" : w == "Mouse4" ? "M5" : Short(w);
        }
        static string Short(string w)
        {
            switch (w) { case "Minus": return "-"; case "Equals": return "="; case "Plus": return "+"; case "Multiply": return "*"; case "Divide": case "Slash": return "/"; case "LeftBracket": return "["; case "RightBracket": return "]"; case "Semicolon": return ";"; case "Quote": return "'"; case "Backslash": return "\\"; case "Backquote": case "BackQuote": return "`"; case "Period": return "."; case "Comma": return ","; case "Insert": return "Ins"; case "Delete": return "Del"; case "PageUp": return "PgUp"; case "PageDown": return "PgDn"; case "Backspace": return "Back"; case "Enter": case "Return": return "Enter"; case "LeftShift": case "RightShift": return "Shift"; case "LeftCtrl": case "RightCtrl": case "LeftControl": case "RightControl": return "Ctrl"; case "LeftAlt": case "RightAlt": return "Alt"; } return w.Length > 6 ? w.Substring(0, 6) : w;
        }
        public static bool Held(Act a) { return Chat ? false : Robot ? RHeld[(int)a] : KHeld((int)a); }
        public static bool Down(Act a) { if (a == Act.Test && !Dev.Allowed) return false; return Chat ? false : Robot ? RDown[(int)a] : KDown((int)a); }
    }
}
