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
        // the keys are those of the browser game: ten abilities on 1 2 3 R G 5 6 T V B, 4 to eat, H for the weapon
        public static readonly string[] SlotKey = { "1", "2", "3", "R", "G", "5", "6", "T", "V", "B" };
        // Ctrl lets the mouse go: then it neither turns the camera nor strikes
        public static bool Loose;
        // somebody writes in the chat: no key and no click reaches the game, but everything else goes on (Robot would also stop the clock, the weather and the saving)
        public static bool Chat;
        // the self-test plays through these instead of a keyboard
        public static bool Robot; public static readonly bool[] RHeld = new bool[27], RDown = new bool[27]; public static bool RFire, RFireDown, RAim; public static Vector2 RLook;

#if ENABLE_INPUT_SYSTEM
        static readonly Key[] Keys = { Key.W, Key.S, Key.A, Key.D, Key.LeftShift, Key.Space, Key.X, Key.F, Key.C, Key.Z, Key.E, Key.Q, Key.L, Key.Escape, Key.F1,
            Key.Digit1, Key.Digit2, Key.Digit3, Key.R, Key.G, Key.Digit5, Key.Digit6, Key.T, Key.V, Key.B, Key.F2, Key.M };
        static bool KHeld(int i) { var k = Keyboard.current; return k != null && k[Keys[i]].isPressed; }
        static bool KDown(int i) { var k = Keyboard.current; return k != null && (k[Keys[i]].wasPressedThisFrame || i == (int)Act.Test && k[Key.Backquote].wasPressedThisFrame) || i == (int)Act.Launch && !Loose && !Chat && Mouse.current != null && Mouse.current.middleButton.wasPressedThisFrame; }
        public static bool Fire { get { return Robot ? RFire : !Loose && !Chat && Mouse.current != null && Mouse.current.leftButton.isPressed; } }
        public static bool FireDown { get { return Robot ? RFireDown : !Loose && !Chat && Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame; } }
        public static bool Aim { get { return Robot ? RAim : !Loose && !Chat && Mouse.current != null && Mouse.current.rightButton.isPressed; } }
        public static Vector2 Look { get { return Robot ? RLook : Loose || Chat ? Vector2.zero : Mouse.current != null ? Mouse.current.delta.ReadValue() * .05f : Vector2.zero; } }
        public static float Wheel { get { return Robot || Chat || Mouse.current == null ? 0 : Mathf.Clamp(Mouse.current.scroll.ReadValue().y, -1, 1); } }
        public static Vector2 Pointer { get { return Mouse.current != null ? Mouse.current.position.ReadValue() : Vector2.zero; } }
#else
        static readonly KeyCode[] Keys = { KeyCode.W, KeyCode.S, KeyCode.A, KeyCode.D, KeyCode.LeftShift, KeyCode.Space, KeyCode.X, KeyCode.F, KeyCode.C, KeyCode.Z, KeyCode.E, KeyCode.Q, KeyCode.L, KeyCode.Escape, KeyCode.F1,
            KeyCode.Alpha1, KeyCode.Alpha2, KeyCode.Alpha3, KeyCode.R, KeyCode.G, KeyCode.Alpha5, KeyCode.Alpha6, KeyCode.T, KeyCode.V, KeyCode.B, KeyCode.F2, KeyCode.M };
        static bool KHeld(int i) { return Input.GetKey(Keys[i]); }
        static bool KDown(int i) { return Input.GetKeyDown(Keys[i]) || i == (int)Act.Test && Input.GetKeyDown(KeyCode.BackQuote) || i == (int)Act.Launch && !Loose && !Chat && Input.GetMouseButtonDown(2); }
        public static bool Fire { get { return Robot ? RFire : !Loose && !Chat && Input.GetMouseButton(0); } }
        public static bool FireDown { get { return Robot ? RFireDown : !Loose && !Chat && Input.GetMouseButtonDown(0); } }
        public static bool Aim { get { return Robot ? RAim : !Loose && !Chat && Input.GetMouseButton(1); } }
        public static Vector2 Look { get { return Robot ? RLook : Loose || Chat ? Vector2.zero : new Vector2(Input.GetAxisRaw("Mouse X"), Input.GetAxisRaw("Mouse Y")); } }
        public static float Wheel { get { return Robot || Chat ? 0 : Mathf.Clamp(Input.mouseScrollDelta.y, -1, 1); } }
        public static Vector2 Pointer { get { return Input.mousePosition; } }
#endif
        public static bool Held(Act a) { return Chat ? false : Robot ? RHeld[(int)a] : KHeld((int)a); }
        public static bool Down(Act a) { if (a == Act.Test && !Dev.Allowed) return false; return Chat ? false : Robot ? RDown[(int)a] : KDown((int)a); }
    }
}
