// Dev build only: every outfit of the class, and its dyes, put on by a click (F1, page Outfit). Nothing is bought, kept or changed in the bag: it is only held up before the mirror, like at the tailor's.
#if UNITY_EDITOR
using UnityEngine;

namespace SpireTest
{
    public class DevOutfit : MonoBehaviour
    {
        public static int Set = -1, Dye; static string cls = ""; static int[] on;
        static DevOutfit I;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)] static void Boot() { Set = -1; Dye = 0; cls = ""; on = null; Suit.Try = null; if (I || Application.isBatchMode) return; var g = new GameObject("Dev outfit"); DontDestroyOnLoad(g); I = g.AddComponent<DevOutfit>(); }
        public static void Wear(string c, int set, int dye) { cls = c; Set = set; Dye = dye; on = set < 0 ? null : Dyes.With(c, Suit.Set(c, set, dye), Game.I.female, null); Suit.Try = on; }
        // every menu that opens or closes takes it off again: put it back, but never over what the tailor holds up
        void LateUpdate() { if (on == null || Game.I == null || Game.I.hero == null) return; if (Game.I.hero.c.id != cls) { Wear("", -1, 0); return; } if (Suit.Try == null) Suit.Try = on; }
    }
    public static partial class Hud
    {
        static void DevOutfits(Hero P, float X, ref float y, float ww)
        {
            var S = MD.Wear(P.c.id); if (S == null) return; bool mine = DevOutfit.Set < 0;
            Title(X, ref y, "Outfits of the " + P.c.name); int q = Row(X, ref y, ww, S.sets, DevOutfit.Set, 2); if (q >= 0) DevOutfit.Wear(P.c.id, q, 0);
            var D = new string[MD.F.dyeNames.Length + 1]; D[0] = "As made"; for (int i = 1; i < D.Length; i++) D[i] = MD.F.dyeNames[i - 1];
            Title(X, ref y, mine ? "Dye: choose an outfit first" : "Dye"); q = Row(X, ref y, ww, D, mine ? -1 : DevOutfit.Dye, 4); if (q >= 0 && !mine) DevOutfit.Wear(P.c.id, DevOutfit.Set, q);
            Title(X, ref y, "Body"); q = Row(X, ref y, ww, new[] { "Male", "Female" }, P.female ? 1 : 0, 2); if (q >= 0 && q == 1 != P.female) { bool fem = q == 1; Game.Next = () => Game.I.Become(Game.I.classI, fem); }
            y += 8; if (Btn(X, y, ww, 40, mine ? "You wear your own outfit" : "Back to my own outfit", false, !mine, 18)) DevOutfit.Wear("", -1, 0); y += 48;
            Text(X, y, ww, 60, "Only you see it. Nothing is bought or kept. Another class: page Hero.", 16, Dim, TextAnchor.UpperLeft, false, true);
        }
    }
}
#endif
