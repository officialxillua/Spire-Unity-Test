// Dev build only: every outfit of the class, and its dyes, put on by a click (F1, page Outfit). Nothing is bought, kept or changed in the bag: it is only held up before the mirror, like at the tailor's.
#if UNITY_EDITOR
using UnityEngine;

namespace SpireTest
{
    public class DevOutfit : MonoBehaviour
    {
        public static int Set = -1, Dye; static string cls = ""; static int[] on;
        static DevOutfit I;
        // the six new ones of the Blade Dancer, for the female body only (Resources/SpireWear/pack_nova_f). No set of the game yet: put on by their own names, here alone
        public static readonly string[] New = { "Dark bodysuit", "Hooded ranger", "Split coat and scarf", "Red half hood", "Black coat and mask", "Red scarf assassin" };
        static readonly string[] gowns = { "nova1", "nova2|nova2", "nova3", "nova4|nova4", "nova5", "nova6" }; public static int Extra = -1;
        public static void WearNew(int k) { Wear("", -1, 0); Extra = k; Other(); if (k < 0) Game.I.Redress(); }
        static bool Fits { get { var P = Game.I.hero; return P.c.id == "dance" && P.female; } }
        static void KeepNew() { if (!Fits) { Extra = -1; return; } if (Other()) { WearNew(-1); Hud.Note("Your own outfit is on again", 1.6f); return; } var r = Game.I.hero.rig; if (r.Gown == gowns[Extra]) return; r.Gown = gowns[Extra]; r.Again(); }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)] static void Boot() { Set = Extra = -1; Dye = 0; cls = ""; on = null; Suit.Try = null; if (I || Application.isBatchMode) return; var g = new GameObject("Dev outfit"); DontDestroyOnLoad(g); I = g.AddComponent<DevOutfit>(); }
        public static void Wear(string c, int set, int dye) { cls = c; Set = set; Dye = dye; on = set < 0 ? null : Dyes.With(c, Suit.Set(c, set, dye), Game.I.female, null); Suit.Try = on; Other(); }
        // what he really wears, hides and has dyed. True: it is not what it was when this was asked the last time
        static readonly int[] was = new int[11]; static string[] dyed;
        static bool Other() { var b = Bag.Me; bool o = dyed != b.dy; dyed = b.dy; for (int i = 0; i < 11; i++) { int v = i < 6 ? b.w[i] : i == 6 ? b.hd : i == 7 ? b.mk : i == 8 ? b.cs : i == 9 ? b.ch + (b.ca << 12) : b.ah; o |= was[i] != v; was[i] = v; } return o; }
        // every menu that opens or closes takes it off again: put it back, but never over what the tailor holds up. As soon as he puts on, takes off, hides or dyes something of his own it is gone for good, or his own armour would never be seen
        void LateUpdate() { if (Extra >= 0 && Game.I != null && Game.I.hero != null) KeepNew(); if (on == null || Game.I == null || Game.I.hero == null) return; if (Game.I.hero.c.id != cls) { Wear("", -1, 0); return; } if (Other()) { bool tailor = Suit.Try != on; var held = Suit.Try; Wear("", -1, 0); if (tailor) Suit.Try = held; Hud.Note("Your own outfit is on again", 1.6f); return; } if (Suit.Try == null) Suit.Try = on; }
    }
    public static partial class Hud
    {
        static void DevOutfits(Hero P, float X, ref float y, float ww)
        {
            var S = MD.Wear(P.c.id); if (S == null) return; bool mine = DevOutfit.Set < 0;
            Title(X, ref y, "Outfits of the " + P.c.name); int q = Row(X, ref y, ww, S.sets, DevOutfit.Set, 2); if (q >= 0) { if (DevOutfit.Extra >= 0) DevOutfit.WearNew(-1); DevOutfit.Wear(P.c.id, q, 0); }
            if (P.c.id == "dance") { Title(X, ref y, P.female ? "New outfits" : "New outfits: only for the female body"); if (P.female) { q = Row(X, ref y, ww, DevOutfit.New, DevOutfit.Extra, 2); if (q >= 0) DevOutfit.WearNew(q); } }
            var D = new string[MD.F.dyeNames.Length + 1]; D[0] = "As made"; for (int i = 1; i < D.Length; i++) D[i] = MD.F.dyeNames[i - 1];
            Title(X, ref y, mine ? "Dye: choose an outfit first" : "Dye"); q = Row(X, ref y, ww, D, mine ? -1 : DevOutfit.Dye, 4); if (q >= 0 && !mine) DevOutfit.Wear(P.c.id, DevOutfit.Set, q);
            Title(X, ref y, "Body"); q = Row(X, ref y, ww, new[] { "Male", "Female" }, P.female ? 1 : 0, 2); if (q >= 0 && q == 1 != P.female) { bool fem = q == 1; Game.Next = () => Game.I.Become(Game.I.classI, fem); }
            y += 8; if (Btn(X, y, ww, 40, mine && DevOutfit.Extra < 0 ? "You wear your own outfit" : "Back to my own outfit", false, !mine || DevOutfit.Extra >= 0, 18)) { if (DevOutfit.Extra >= 0) DevOutfit.WearNew(-1); DevOutfit.Wear("", -1, 0); } y += 48;
            Text(X, y, ww, 60, "Only you see it. Nothing is bought or kept. It comes off when you change your own gear. Another class: page Hero.", 16, Dim, TextAnchor.UpperLeft, false, true);
        }
    }
}
#endif
