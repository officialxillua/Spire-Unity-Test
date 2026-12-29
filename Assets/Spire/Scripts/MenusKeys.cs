// The keys of the menus. In.cs holds the keys of the fight and is left as it is; these come on top and work with both input systems too.
using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace SpireTest
{
    public enum MKey { Hero, Bag, Skills, Quests, Map, Book, People, Set, Menu, Emote, Chat, Eat, Use, Yes, No, Up, Down, Left, Right, Ok, Back, Prev, Next, Mute, Walk, Weapon, Next1, Pointer, BagToo, Self, Walk2, Talk, Arrange }

    public static class MKeys
    {
        // for tests, like In.Robot
        public static readonly bool[] RDown = new bool[33]; public static Vector2 RMouse = new Vector2(-99, -99); public static bool RHeld, RClick; public static float RWheel; static float stickT;
        public static readonly string[] Names = { "O", "I", "L", "N", "M", "J", "", "F10", "Tab", "K", "Enter", "T", "E", "Y", "N", "Up", "Down", "Left", "Right", "Enter", "Esc", "Q", "E", ",", ".", "H", "Alt", "Ctrl", "B", "P", "Caps", "Enter", "U" };
#if ENABLE_INPUT_SYSTEM
        internal static readonly int[] K = System.Array.ConvertAll(new[] { Key.O, Key.I, Key.L, Key.N, Key.M, Key.J, Key.F9, Key.F10, Key.Tab, Key.K, Key.Enter, Key.T, Key.E, Key.Y, Key.N, Key.UpArrow, Key.DownArrow, Key.LeftArrow, Key.RightArrow, Key.Enter, Key.Escape, Key.Q, Key.E, Key.Comma, Key.Period, Key.H, Key.LeftAlt, Key.LeftCtrl, Key.B, Key.P, Key.CapsLock, Key.Enter, Key.U }, k => (int)k);
        public static bool Fine { get { return !In.Robot && !In.Chat && Keyboard.current != null && Keyboard.current.altKey.isPressed; } }
        static bool Key_(MKey a) { return In.Is(K[(int)a], false); }
        static bool Pad(MKey a)
        {
            var g = Gamepad.current; if (g == null) return false; switch (a) { case MKey.Up: return g.dpad.up.wasPressedThisFrame || Stick(0, 1); case MKey.Down: return g.dpad.down.wasPressedThisFrame || Stick(0, -1); case MKey.Left: return g.dpad.left.wasPressedThisFrame || Stick(-1, 0); case MKey.Right: return g.dpad.right.wasPressedThisFrame || Stick(1, 0); case MKey.Ok: return g.buttonSouth.wasPressedThisFrame; case MKey.Back: return g.buttonEast.wasPressedThisFrame; case MKey.Prev: return g.leftShoulder.wasPressedThisFrame; case MKey.Next: return g.rightShoulder.wasPressedThisFrame; case MKey.Menu: return g.startButton.wasPressedThisFrame; case MKey.Map: return g.selectButton.wasPressedThisFrame; } return false;
        }
        static bool Stick(int x, int y) { var v = Gamepad.current.leftStick.ReadValue(); if (v.magnitude < .6f || Time.unscaledTime < stickT || v.x * x + v.y * y < .6f) return false; stickT = Time.unscaledTime + .2f; return true; }
#else
        internal static readonly int[] K = System.Array.ConvertAll(new[] { KeyCode.O, KeyCode.I, KeyCode.L, KeyCode.N, KeyCode.M, KeyCode.J, KeyCode.F9, KeyCode.F10, KeyCode.Tab, KeyCode.K, KeyCode.Return, KeyCode.T, KeyCode.E, KeyCode.Y, KeyCode.N, KeyCode.UpArrow, KeyCode.DownArrow, KeyCode.LeftArrow, KeyCode.RightArrow, KeyCode.Return, KeyCode.Escape, KeyCode.Q, KeyCode.E, KeyCode.Comma, KeyCode.Period, KeyCode.H, KeyCode.LeftAlt, KeyCode.LeftControl, KeyCode.B, KeyCode.P, KeyCode.CapsLock, KeyCode.Return, KeyCode.U }, k => (int)k);
        public static bool Fine { get { return !In.Robot && !In.Chat && Input.GetKey(KeyCode.LeftAlt); } }
        static bool Key_(MKey a) { return In.Is(K[(int)a], false); }
        static bool Pad(MKey a) { switch (a) { case MKey.Ok: return Input.GetKeyDown(KeyCode.JoystickButton0); case MKey.Back: return Input.GetKeyDown(KeyCode.JoystickButton1); case MKey.Prev: return Input.GetKeyDown(KeyCode.JoystickButton4); case MKey.Next: return Input.GetKeyDown(KeyCode.JoystickButton5); case MKey.Menu: return Input.GetKeyDown(KeyCode.JoystickButton7); case MKey.Map: return Input.GetKeyDown(KeyCode.JoystickButton6); } return false; }
#endif
        public static bool Down(MKey a) { return In.Chat ? false : In.Robot ? RDown[(int)a] : Key_(a) || Pad(a); }
        public static Vector2 Mouse { get { return In.Chat ? new Vector2(-99, -99) : In.Robot ? RMouse : In.Pointer; } } public static bool Held { get { return In.Robot ? RHeld : In.Fire; } } public static bool Click { get { return In.Robot ? RClick : In.FireDown; } } public static float Wheel { get { return In.Robot ? RWheel : In.Wheel; } }
    }
}
