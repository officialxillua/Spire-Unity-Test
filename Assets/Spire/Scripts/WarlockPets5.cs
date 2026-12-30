// Cinder in Nettle's place (pet 1, key 8). Nettle is not gone: this switch chooses between the two. By Jimmy.
// In the editor: the menu Spire > Warlock > Cinder instead of Nettle. For players: "wlpet_cinder" in SpireData/abelpets.json, off for now.
// Until she has abilities of her own she uses Nettle's, with her own movements (CinderBody.Show in WarlockBodies5.cs).
using UnityEngine;

namespace SpireTest
{
    public static partial class WarlockWays
    {
        const string CinderId = "wlpet_cinder";
#if UNITY_EDITOR
        static bool? cinderNow; public static bool CinderOn { get { if (ClassQuests.PetsOn && !ClassQuests.EveryPet) return true; if (cinderNow == null) cinderNow = PlayerPrefs.GetInt("spire.dev.cinder", 1) == 1; return cinderNow.Value; } }
        const string CinderMenu = "Spire/Warlock/Cinder instead of Nettle";
        [UnityEditor.MenuItem(CinderMenu, priority = 140)] public static void CinderTurn()
        {
            bool v = !CinderOn; cinderNow = v; PlayerPrefs.SetInt("spire.dev.cinder", v ? 1 : 0); PlayerPrefs.Save(); PetNames(); if (!Application.isPlaying) return;
            var w = Main; if (w != null && w.kind == 1) { Mind(w); Gone(w); } // Tend calls the other one at once
        }
        [UnityEditor.MenuItem(CinderMenu, true)] static bool CinderTick() { UnityEditor.Menu.SetChecked(CinderMenu, CinderOn); return true; }
#else
        public static bool CinderOn { get { return ClassQuests.PetsOn || Chosen.Contains(CinderId); } }
#endif
        /// the name of pet 1, how tall it is and where its bar hangs: said anew whenever one is called
        static void PetNames() { bool c = CinderOn; Pets[1].name = c ? "Cinder" : "Nettle"; Pets[1].size = c ? 1.45f : 1.25f; BarOver[1] = c ? 2.1f : 1.35f; }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)] static void PetNamesFirst() { PetNames(); }
        /// where a thorn of this pet starts, and in which colour it flies
        static Vector3 FireFrom(Fiend w) { return w.body is CinderBody ? w.body.Muzzle : w.p + Vector3.up * .55f; } static Color FireOf(Fiend w) { return w.body is CinderBody ? CinderBody.Fire : Thorn; }
    }
}
