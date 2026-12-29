// Grudge's wilder look: bare chest and arms, spiked iron, a half helm, torn cloth, all of it violet. The first look is not gone: this switch chooses between the two. By Terry.
// In the editor: the menu Spire > Warlock > Grudge, the wild look. For players: "wlpet_grudge_wild" in SpireData/abelpets.json, off for now.
// Only the shape and the colour of his light change. Bones, moves, size and numbers are the same (DemonBody in WarlockBodies3.cs).
using UnityEngine;

namespace SpireTest
{
    public static partial class WarlockWays
    {
        const string GrudgeId = "wlpet_grudge_wild";
#if UNITY_EDITOR
        static bool? grudgeNow; public static bool GrudgeWild { get { if (grudgeNow == null) grudgeNow = PlayerPrefs.GetInt("spire.dev.grudge", 1) == 1; return grudgeNow.Value; } }
        const string GrudgeMenu = "Spire/Warlock/Grudge, the wild look";
        [UnityEditor.MenuItem(GrudgeMenu, priority = 141)] public static void GrudgeTurn()
        {
            bool v = !GrudgeWild; grudgeNow = v; PlayerPrefs.SetInt("spire.dev.grudge", v ? 1 : 0); PlayerPrefs.Save(); if (!Application.isPlaying) return;
            var w = Main; if (w != null && w.kind == 2) { Mind(w); Gone(w); } // Tend calls him again at once, in the other look
        }
        [UnityEditor.MenuItem(GrudgeMenu, true)] static bool GrudgeTick() { UnityEditor.Menu.SetChecked(GrudgeMenu, GrudgeWild); return true; }
#else
        public static bool GrudgeWild { get { return Chosen.Contains(GrudgeId); } }
#endif
    }
}
