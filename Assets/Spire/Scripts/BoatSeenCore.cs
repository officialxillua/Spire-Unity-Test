// The others see you in your boat: the word that says it, without Unity so that it can be tried over real lines (Felix, 30 December). BoatSeen.cs lays it on.
//   boat|state|which|x|z|turn|speed|veer     state 1: I am aboard it, 0: I left it there. which: 0 to 5, the boats of the Broadmere in the order every game has them
//   (so the kind, sail or oars, need not be said). Place in cm, turn in hundredths, speed in cm/s, veer (how fast it turns) in hundredths a second.
// The six boats are there on every PC; the word moves the same one on the others' PCs, so a boat lies for everybody where it was left.
// A boat with somebody aboard is drawn under him: his place (the seat's, bit 64 of the flags says "aboard") comes twenty times a second with everything else.
using System.Globalization;

namespace SpireTest
{
    public struct BoatWord
    {
        public const int Aboard = 64, Boats = 6; // the bit in NetSnap.flags; how many boats there are
        public int state, which, x, z, turn, speed, veer;
        static int In(int v, int lo, int hi) { return v < lo ? lo : v > hi ? hi : v; }
        public string Write() { return "boat|" + In(state, 0, 1) + "|" + which + "|" + x + "|" + z + "|" + turn + "|" + speed + "|" + veer; }
        public static bool Is(string m) { return m != null && m.StartsWith("boat|"); }
        /// read with care, whatever came. false: not understood
        public static bool Read(string m, out BoatWord w)
        {
            w = new BoatWord(); if (!Is(m) || m.Length > 100) return false; var q = m.Split('|'); if (q.Length != 8) return false; var v = new int[7]; for (int i = 0; i < 7; i++) if (!int.TryParse(q[i + 1], NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out v[i])) return false;
            if (v[0] < 0 || v[0] > 1 || v[1] < 0 || v[1] >= Boats) return false; w.state = v[0]; w.which = v[1]; w.x = In(v[2], -200000, 200000); w.z = In(v[3], -200000, 200000); w.turn = In(v[4], -700, 700); w.speed = In(v[5], 0, 2000); w.veer = In(v[6], -300, 300); return true;
        }
    }
}
