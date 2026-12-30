// The horses: seven breeds, one for every coat the stable sells, each with its own body, tack and gaits in one file. By Terry. h0 to h6 are the horses of before.
// In the editor: the menu Spire > Horse shows one breed for every horse. The choice is remembered. Your own horse goes away and comes in the new shape when you call it; the ones before the stable and the carts change when you come back to them.
// A breed exists only in the coat it is sold in: the letter is the body, the number the coat the players own (0 Bay ... 6 Paint). Its names are in SpireMenus/menus.json, its picture in SpireMenus/beasts.
using UnityEngine;

namespace SpireTest
{
    public static class HorseLook
    {
        // Strider, Courser, Warhorse, Highlander, Courtier, Sandrunner, Rover: which body belongs to which coat
        static readonly string[] Bodies = { "hd0", "ha1", "hb2", "hc3", "he4", "hf5", "hg6" };
#if UNITY_EDITOR
        // to look at one breed: 0: as in the game, 1 to 7: every horse is this one
        static int now = -1; public static int Which { get { if (now < 0) now = Mathf.Clamp(PlayerPrefs.GetInt("spire.dev.horse3", 0), 0, 7); return now; } }
#else
        public const int Which = 0;
#endif
        /// the body for a coat. Its gaits lie in the same file
        public static string Body(int coat) { string n = Bodies[Which > 0 ? Which - 1 : Mathf.Clamp(coat, 0, 6)]; return Quad.There(n) ? n : "h0"; }
        public static string Gaits(int coat) { return Body(coat); }
#if UNITY_EDITOR
        const string M = "Spire/Horse/", M0 = M + "As in the game, every coat its breed", M1 = M + "All as Strider", M2 = M + "All as Courser", M3 = M + "All as Warhorse", M4 = M + "All as Highlander", M5 = M + "All as Courtier", M6 = M + "All as Sandrunner", M7 = M + "All as Rover";
        static void Turn(int i) { now = i; PlayerPrefs.SetInt("spire.dev.horse3", i); PlayerPrefs.Save(); if (Application.isPlaying) { Steed.Drop(); Debug.Log("Horses changed. Call yours again with the horse key; the stable and the carts change when you come back to them"); } }
        static bool Tick(string m, int i) { UnityEditor.Menu.SetChecked(m, Which == i); return true; }
        [UnityEditor.MenuItem(M0, priority = 150)] static void T0() { Turn(0); } [UnityEditor.MenuItem(M0, true)] static bool C0() { return Tick(M0, 0); }
        [UnityEditor.MenuItem(M1, priority = 151)] static void T1() { Turn(1); } [UnityEditor.MenuItem(M1, true)] static bool C1() { return Tick(M1, 1); }
        [UnityEditor.MenuItem(M2, priority = 152)] static void T2() { Turn(2); } [UnityEditor.MenuItem(M2, true)] static bool C2() { return Tick(M2, 2); }
        [UnityEditor.MenuItem(M3, priority = 153)] static void T3() { Turn(3); } [UnityEditor.MenuItem(M3, true)] static bool C3() { return Tick(M3, 3); }
        [UnityEditor.MenuItem(M4, priority = 154)] static void T4() { Turn(4); } [UnityEditor.MenuItem(M4, true)] static bool C4() { return Tick(M4, 4); }
        [UnityEditor.MenuItem(M5, priority = 155)] static void T5() { Turn(5); } [UnityEditor.MenuItem(M5, true)] static bool C5() { return Tick(M5, 5); }
        [UnityEditor.MenuItem(M6, priority = 156)] static void T6() { Turn(6); } [UnityEditor.MenuItem(M6, true)] static bool C6() { return Tick(M6, 6); }
        [UnityEditor.MenuItem(M7, priority = 157)] static void T7() { Turn(7); } [UnityEditor.MenuItem(M7, true)] static bool C7() { return Tick(M7, 7); }
#endif
    }
}
