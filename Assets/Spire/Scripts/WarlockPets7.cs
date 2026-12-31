// What the abilities of Fiendcaller are called: like what they do, the names go with the pet that is out (what they do is in WarlockPets3.cs, Cinder's in WarlockPets6.cs). By Jerry Jr, for Owen.
using System.Collections.Generic;
using UnityEngine;

namespace SpireTest
{
    public static partial class WarlockWays
    {
        // Cinder, Nettle, Grudge, Cairn, Hush
        static readonly Dictionary<string, string[]> Called_ = new Dictionary<string, string[]>
        {
            { "wl1_0", new[] { "Three fireballs", "Thorn volley", "Axe drop", "Chest beat", "Hush now" } },
            { "wl1_1", new[] { "Burn mark", "Thorn chase", "Break it", "Come here", "Behind you" } },
            { "wl1_2", new[] { "Fire line", "Thorn breath", "Axe sweep", "Dust stamp", "Deep breath" } },
            { "wl1_3", new[] { "Swap and burn", "Swap and sprout", "Swap and split", "Swap and stamp", "Swap and linger" } },
            { "wl1_4", new[] { "Feed the fire", "Feed the thorns", "Feed the rage", "Feed the stone", "Feed the light" } },
            { "wl1_5", new[] { "Fire leash", "Thorn leash", "Axe leash", "Stone leash", "Pale leash" } },
            { "wl1_6", new[] { "Hush on embers", "Two guests", "Call the others", "Call for Grudge", "Three of her" } },
            { "wl1_7", new[] { "Ring of fire", "Bristle", "Hold a grudge", "Stone hide", "Veil" } },
            { "wl1_8", new[] { "Fire, come home", "Thorns, come home", "Two leaps home", "Fly apart", "At your side" } },
            { "wl1_9", new[] { "Pit of fire", "Pit of thorns", "The last bite", "Cairn's pit", "The deep pit" } },
            { "wl1_10", new[] { "Gullet, alight", "Gullet, spitting", "Gullet, starving", "Gullet, the wall", "Gullet, mended" } }
        };
        /// the name of this ability with pet k beside him; null: it keeps the one it has
        static string CalledWith(string move, int k) { string[] n; return k > 0 && k < Pets.Length && Called_.TryGetValue(move, out n) ? n[k == Nettle_ ? CinderOn ? 0 : 1 : k] : null; }
        // ---- and their pictures: Resources/SpireMenus/peticons, one row for each pet as above, one column for each ability wl1_0 to wl1_10, 128 points each ----
        static readonly System.Collections.Generic.Dictionary<string, int> petCol = new System.Collections.Generic.Dictionary<string, int>(); static Texture2D petSheet; static readonly Texture2D[] petPics = new Texture2D[55];
        /// the picture of this ability with the pet that is out (or rests and comes back); null: it keeps its own
        public static Texture2D PetPic(string move)
        {
            if (move == null || !PetsOwn || !move.StartsWith("wl1_", System.StringComparison.Ordinal) || Fight.P == null || Fight.P.c.id != Cls) return null; int k = PetOut > 0 ? PetOut : wish > 0 && PetRests(wish) > 0 ? wish : -1, col; if (k < 1) return null; if (!petCol.TryGetValue(move, out col)) petCol[move] = col = int.TryParse(move.Substring(4), out col) ? col : -1; /* HUD-LAY: ten times in every picture */ if ( col < 0 || col > 10) return null;
            int row = k == Nettle_ ? CinderOn ? 0 : 1 : k, i = row * 11 + col; if (petPics[i]) return petPics[i]; if (!petSheet) { var a = Resources.Load<TextAsset>("SpireMenus/peticons"); if (!a) return null; petSheet = new Texture2D(2, 2, TextureFormat.RGBA32, false, Mx.Linear) { hideFlags = HideFlags.HideAndDontSave }; petSheet.LoadImage(a.bytes, false); Resources.UnloadAsset(a); }
            const int S = 128; if (petSheet.width < 11 * S || petSheet.height < 5 * S) return null; var t = new Texture2D(S, S, TextureFormat.RGBA32, true, Mx.Linear) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Trilinear, hideFlags = HideFlags.HideAndDontSave }; t.SetPixels(petSheet.GetPixels(col * S, petSheet.height - (row + 1) * S, S, S)); t.Apply(true, true); return petPics[i] = t;
        }
        /// is it one of those that go with the pet, and is there one out?
        public static bool GoesWithPet(string move) { return PetOut > 0 && PetsOwn && move != null && Called_.ContainsKey(move); }
    }
}
