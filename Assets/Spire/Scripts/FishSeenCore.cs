// The others see you fish: the word that says it, without Unity so that it can be tried over real lines (Felix, 30 December). FishSeen.cs draws it.
//   fish|phase|nr|pole|x|z|y|kind|cm|bits     phase 0 idle, 1 casting, 2 waiting, 3 a bite, 4 reeling, 5 got one, 6 lost it (Angler.Ph); "fish|-1" he stopped.
//   nr goes up by one whenever a phase begins (so the same phase twice is seen twice). pole 0 to 7 as in the bag. x z y: where the float lies, in cm.
//   kind: the place of the fish in the game's list, -1 none; cm its length. bits: 1 the fish pulls, 2 he holds the line tight.
using System.Globalization;

namespace SpireTest
{
    public struct FishWord
    {
        public int phase, nr, pole, x, z, y, kind, cm, bits;
        static int In(int v, int lo, int hi) { return v < lo ? lo : v > hi ? hi : v; }
        public string Write() { return phase < 0 ? "fish|-1" : "fish|" + In(phase, 0, 6) + "|" + nr + "|" + pole + "|" + x + "|" + z + "|" + y + "|" + kind + "|" + cm + "|" + bits; }
        public static bool Is(string m) { return m != null && m.StartsWith("fish|"); }
        /// read with care, whatever came. false: not understood
        public static bool Read(string m, out FishWord w)
        {
            w = new FishWord { phase = -1, kind = -1 }; if (!Is(m) || m.Length > 110) return false; if (m == "fish|-1") return true; var q = m.Split('|'); if (q.Length != 10) return false; var v = new int[9]; for (int i = 0; i < 9; i++) if (!int.TryParse(q[i + 1], NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out v[i])) return false;
            if (v[0] < 0 || v[0] > 6) return false; w.phase = v[0]; w.nr = In(v[1], 0, 999); w.pole = In(v[2], 0, 7); w.x = In(v[3], -200000, 200000); w.z = In(v[4], -200000, 200000); w.y = In(v[5], -5000, 200000); w.kind = In(v[6], -1, 500); w.cm = In(v[7], 0, 2000); w.bits = v[8] & 3; return true;
        }
    }
}
