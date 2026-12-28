// Keys and mouse. Works with Unity's new Input System and with the old one, whichever the project uses.
using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace SpireTest
{
    public enum Act { Fwd, Back, Left, Right, Sprint, Dodge, Jump, Parry, Launch, ClassMove, Use, LockOn, Tree, Pause, Test, S1, S2, S3, S4, S5, S6, S7, S8, S9, S10, Photo }

    public static class In
    {
        // the self-test plays through these instead of a keyboard
        public static bool Robot; public static readonly bool[] RHeld = new bool[26], RDown = new bool[26]; public static bool RFire, RFireDown, RAim; public static Vector2 RLook;

#if ENABLE_INPUT_SYSTEM
        static readonly Key[] Keys = { Key.W, Key.S, Key.A, Key.D, Key.LeftShift, Key.Space, Key.X, Key.F, Key.C, Key.Z, Key.E, Key.Q, Key.L, Key.Escape, Key.F1,
            Key.Digit1, Key.Digit2, Key.Digit3, Key.Digit4, Key.Digit5, Key.Digit6, Key.Digit7, Key.Digit8, Key.Digit9, Key.Digit0, Key.F2 };
        static bool KHeld(int i) { var k = Keyboard.current; return k != null && k[Keys[i]].isPressed; }
        static bool KDown(int i) { var k = Keyboard.current; return k != null && (k[Keys[i]].wasPressedThisFrame || i == (int)Act.Test && k[Key.Backquote].wasPressedThisFrame); }
        public static bool Fire { get { return Robot ? RFire : Mouse.current != null && Mouse.current.leftButton.isPressed; } }
        public static bool FireDown { get { return Robot ? RFireDown : Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame; } }
        public static bool Aim { get { return Robot ? RAim : Mouse.current != null && Mouse.current.rightButton.isPressed; } }
        public static Vector2 Look { get { return Robot ? RLook : Mouse.current != null ? Mouse.current.delta.ReadValue() * .05f : Vector2.zero; } }
        public static float Wheel { get { return Robot || Mouse.current == null ? 0 : Mathf.Clamp(Mouse.current.scroll.ReadValue().y, -1, 1); } }
        public static Vector2 Pointer { get { return Mouse.current != null ? Mouse.current.position.ReadValue() : Vector2.zero; } }
#else
        static readonly KeyCode[] Keys = { KeyCode.W, KeyCode.S, KeyCode.A, KeyCode.D, KeyCode.LeftShift, KeyCode.Space, KeyCode.X, KeyCode.F, KeyCode.C, KeyCode.Z, KeyCode.E, KeyCode.Q, KeyCode.L, KeyCode.Escape, KeyCode.F1,
            KeyCode.Alpha1, KeyCode.Alpha2, KeyCode.Alpha3, KeyCode.Alpha4, KeyCode.Alpha5, KeyCode.Alpha6, KeyCode.Alpha7, KeyCode.Alpha8, KeyCode.Alpha9, KeyCode.Alpha0, KeyCode.F2 };
        static bool KHeld(int i) { return Input.GetKey(Keys[i]); }
        static bool KDown(int i) { return Input.GetKeyDown(Keys[i]) || i == (int)Act.Test && Input.GetKeyDown(KeyCode.BackQuote); }
        public static bool Fire { get { return Robot ? RFire : Input.GetMouseButton(0); } }
        public static bool FireDown { get { return Robot ? RFireDown : Input.GetMouseButtonDown(0); } }
        public static bool Aim { get { return Robot ? RAim : Input.GetMouseButton(1); } }
        public static Vector2 Look { get { return Robot ? RLook : new Vector2(Input.GetAxisRaw("Mouse X"), Input.GetAxisRaw("Mouse Y")); } }
        public static float Wheel { get { return Robot ? 0 : Mathf.Clamp(Input.mouseScrollDelta.y, -1, 1); } }
        public static Vector2 Pointer { get { return Input.mousePosition; } }
#endif
        public static bool Held(Act a) { return Robot ? RHeld[(int)a] : KHeld((int)a); }
        public static bool Down(Act a) { return Robot ? RDown[(int)a] : KDown((int)a); }
    }
}
