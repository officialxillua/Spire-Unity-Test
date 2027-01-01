// Refinement (Dalton, 1 January): gear is made finer with refinement stones at the smiths, up to +10. ONE place for its numbers. No Unity in here, so that it can be tested without the game.
//   Chances    how often it works, in per cent, for +1 to +10. One row for each floor: put the row of the next floor below the one of floor one
//   Gain       how much better a piece is for every step
//   FromGear   how often a stone comes out of a piece that is taken apart
using System;

namespace SpireTest
{
    public static class RefineRules
    {
        public const int Most = 10; public const double FromGear = .25, Gain = .06;
        static readonly int[][] Chances =
        {
            //     +1  +2  +3  +4  +5  +6  +7  +8  +9  +10
            new[] { 100, 95, 90, 80, 70, 62, 55, 48, 41, 35 }   // floor one
        };
        /// per cent. from: what the piece has now
        public static int Chance(int floor, int from) { if (from < 0 || from >= Most) return 0; return Chances[Math.Max(0, Math.Min(Chances.Length, floor) - 1)][from]; }
        /// a number of the piece after so many steps. least: what every step gives at the very least
        public static double Up(double plain, int plus, double least) { return plain <= 0 ? plain : plain + plus * Math.Max(least, plain * Gain); }
        /// which pieces a counter works on: places 0 to 5 armour, 7 weapon, 8 off hand, 9 to 11 necklace, ring and earrings. Nobody refines a lantern
        public static bool Takes(string shop, int place) { if (place < 0 || place == 6 || place > 11) return false; bool arms = place == 7 || place == 8; return shop == "smith" || shop == "weapon" && arms || shop == "armour" && !arms; }
        /// of so many goods a piece was made of, this many come back
        public static int Back(int n) { return Math.Max(1, n / 2); }
    }
}
