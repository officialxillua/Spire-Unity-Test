// Three new horses to choose from: A Courser, B Warhorse, C Highlander. Nothing changes for players: they keep the old horse (h0 to h6) until one is chosen. By Terry.
// In the editor: the menu Spire > Horse. The choice is remembered. Your own horse goes away and comes in the new shape when you call it; the ones before the stable and the carts change when they are made anew (leave the place and come back).
// Every body has all seven coats under the numbers the players own (0 Bay ... 6 Paint) and its own gaits in coat 0, so Quad.cs plays them unchanged.
using UnityEngine;

namespace SpireTest
{
    public static class HorseLook
    {
        static readonly string[] Bodies = { "h", "ha", "hb", "hc" };
        // when Owen has chosen: put the number here (0 old, 1 Courser, 2 Warhorse, 3 Highlander) and take the files of the others away
        const int Players = 0;
#if UNITY_EDITOR
        static int now = -1;
        public static int Which { get { if (now < 0) now = Mathf.Clamp(PlayerPrefs.GetInt("spire.dev.horse", 0), 0, 3); return now; } }
#else
        public static int Which { get { return Players; } }
#endif
        /// the body for a coat, and whose gaits it takes
        public static string Body(int coat) { string n = Bodies[Which] + Mathf.Clamp(coat, 0, 6); return Which > 0 && !Quad.There(n) ? "h" + Mathf.Clamp(coat, 0, 6) : n; }
        public static string Gaits { get { string n = Bodies[Which] + "0"; return Which > 0 && !Quad.There(n) ? "h0" : n; } }
#if UNITY_EDITOR
        const string M0 = "Spire/Horse/The old one", M1 = "Spire/Horse/A Courser", M2 = "Spire/Horse/B Warhorse", M3 = "Spire/Horse/C Highlander";
        static void Turn(int i) { now = i; PlayerPrefs.SetInt("spire.dev.horse", i); PlayerPrefs.Save(); if (Application.isPlaying) { Steed.Drop(); Debug.Log("Horse: " + (i == 0 ? "the old one" : i == 1 ? "A Courser" : i == 2 ? "B Warhorse" : "C Highlander") + ". Call yours again with the horse key; the stable and the carts change when you come back to them"); } }
        static bool Tick(string m, int i) { UnityEditor.Menu.SetChecked(m, Which == i); return true; }
        [UnityEditor.MenuItem(M0, priority = 150)] static void T0() { Turn(0); } [UnityEditor.MenuItem(M0, true)] static bool C0() { return Tick(M0, 0); }
        [UnityEditor.MenuItem(M1, priority = 151)] static void T1() { Turn(1); } [UnityEditor.MenuItem(M1, true)] static bool C1() { return Tick(M1, 1); }
        [UnityEditor.MenuItem(M2, priority = 152)] static void T2() { Turn(2); } [UnityEditor.MenuItem(M2, true)] static bool C2() { return Tick(M2, 2); }
        [UnityEditor.MenuItem(M3, priority = 153)] static void T3() { Turn(3); } [UnityEditor.MenuItem(M3, true)] static bool C3() { return Tick(M3, 3); }
#endif
    }
}
