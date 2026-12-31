// The others see your horse: the word that says it, without Unity so that it can be tried over real lines (Felix, 30 December). SteedSeen.cs draws it.
//   horse|state|coat|cloth|own|x|z|y|turn|jumps|graze     state 0 it comes or stands, 1 ridden, 2 getting on, 3 getting off; "horse|-1" it is gone.
//   coat 0 to 6 and cloth 0 to 5 as in the bag; own 1: the horse of the class (Lull). Place in cm, turn in hundredths, jumps goes up by one with each jump.
// A ridden horse is drawn under its rider, whose place comes twenty times a second with everything else (NetPlay; bit 32 of the flags says "rides"),
// so this word is only said when something changes, and once a second for those who come later.
using System.Globalization;

namespace SpireTest
{
    public struct SteedWord
    {
        public const int Rides = 32; // the bit in NetSnap.flags
        public int state, coat, cloth, own, x, z, y, turn, jumps, graze;
        static int In(int v, int lo, int hi) { return v < lo ? lo : v > hi ? hi : v; }
        public string Write() { return state < 0 ? "horse|-1" : "horse|" + In(state, 0, 3) + "|" + coat + "|" + cloth + "|" + own + "|" + x + "|" + z + "|" + y + "|" + turn + "|" + jumps + "|" + graze; }
        public static bool Is(string m) { return m != null && m.StartsWith("horse|"); }
        /// read with care, whatever came. false: not understood
        public static bool Read(string m, out SteedWord w)
        {
            w = new SteedWord { state = -1 }; if (!Is(m) || m.Length > 120) return false; if (m == "horse|-1") return true; var q = m.Split('|'); if (q.Length != 11) return false; var v = new int[10];
            for (int i = 0; i < 10; i++) if (!int.TryParse(q[i + 1], NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out v[i])) return false; if (v[0] < 0 || v[0] > 3) return false;
            w.state = v[0]; w.coat = In(v[1], 0, 6); w.cloth = In(v[2], 0, 5); w.own = v[3] == 1 ? 1 : 0; w.x = In(v[4], -200000, 200000); w.z = In(v[5], -200000, 200000); w.y = In(v[6], -5000, 200000); w.turn = In(v[7], -700, 700); w.jumps = In(v[8], 0, 999); w.graze = v[9] == 1 ? 1 : 0; return true;
        }
    }
}
