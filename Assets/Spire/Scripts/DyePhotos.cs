// Pictures of the dye table: the word "dyes" in Self-test/menus/list.txt. Outfits in several colours, kept, looked at in the menus and in the city. Only in the editor, and no save is touched (Menus.Showing).
#if UNITY_EDITOR
using System;
using UnityEngine;

namespace SpireTest
{
    public static partial class Menus
    {
        /// the dye table with this outfit on it, in colours that depend on the number. 0: as it was made
        public static string DyeBench(int set, int look)
        {
            Preview("clothes"); dye = 0; string body, head; Dyes.Seen(Id, Suit.Set(Id, set), out body, out head); tab = 1; top = 0; robe = body; Gather(set); Take(body); if (spots == null) return body + ": NO SPOTS";
            tint = new byte[Dyes.Kinds]; for (int i = 0; look > 0 && i < spots.kinds.Length; i++) { int k = spots.kinds[i]; bool metal = k == 12 || k == 13; tint[k] = (byte)(look == 1 ? metal ? Dyes.Metals : 11 : look == 2 ? metal ? Dyes.Metals + 1 : 14 : 1 + (i * 5 + look * 3 + set) % Dyes.Count); }
            changed = look > 0; string s = body + ", " + spots.kinds.Length + " spots:"; foreach (int k in spots.kinds) s += " " + Dyes.Spot[k] + "=" + Dyes.Name(tint[k]); return s;
        }
        /// what "Dye it" does, for an outfit that is put on with it, and the window closed
        public static string DyeKeep() { var b = Bag.Me; int k = on_.kind; string id = robe; Dyes.Store(b, id, k, tint); Bag.WearSet(k, Dyes.Main(id, P.female, tint), true); var back = Dyes.Kept(b, id); bool ok = true; for (int i = 0; i < back.Length; i++) ok &= back[i] == tint[i]; var again = JsonUtility.FromJson<BagS>(JsonUtility.ToJson(b)); var read = Dyes.Kept(again, id); for (int i = 0; i < read.Length; i++) ok &= read[i] == tint[i]; Suit.Try = null; page = Pg.Hero; tab = 0; sel = 1; return "kept " + ok; }
        public static void DyeOut() { win = SpireTest.Win.None; Suit.Try = null; }
    }
}
#endif
