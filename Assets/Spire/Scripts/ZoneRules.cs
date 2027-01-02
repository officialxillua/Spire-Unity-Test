// The levels of the game (Dalton, 1 January): how high a hero can climb, how strong each part of Floor One is, and what falls there. ONE place for all of it.
//   Top        the highest level of a hero. The trees of talents still give their points up to TreeTop only
//   One        Floor One is for levels 1 to 20: the camps and their enemies have their levels in Resources/SpireCamps/zones.txt (CampZones.cs), and Zones.cs brings them here; the land between them gets its level from how near they are. What is written below counts only if that list is missing
//   Force      how much stronger somebody is at a level: hit points and blows
//   Odds       how often a piece of armour or a weapon falls, and of which colour
// No Unity in here, so that it can be tested without the game. Zones.cs is what the game calls.
using System;

namespace SpireTest
{
    public static class ZoneRules
    {
        public const int Top = 250, TreeTop = 50, FloorTop = 20;
        public class Zone { public string id, name; public float x, z, r; public int lo, hi; public Zone(string i, string n, float X, float Z, float R, int a, int b) { id = i; name = n; x = X; z = Z; r = R; lo = a; hi = b; } }
        /// in the order one meets them, out of the gate of the city
        public static readonly Zone[] One =
        {
            new Zone("kob", "Kobold Mine", 174, -523, 110, 4, 6), new Zone("bandit", "Bandit Fort", 450, -980, 130, 6, 8), new Zone("poach", "Poachers' Camp", -558, -1272, 130, 8, 10), new Zone("gnoll", "Gnoll War Camp", -334, -980, 130, 10, 12),
            new Zone("liz", "Lizardfolk Village", 489, -1545, 130, 12, 14), new Zone("cult", "Cult of the Spider", -696, -572, 130, 15, 17), new Zone("ogre", "Ogre Camp", 653, -250, 130, 18, 20)
        };
        const float GateX = 0, GateZ = -150;
        static double Sq(double a) { return a * a; }
        public static Zone At(float x, float z) { foreach (var q in One) if (Sq(x - q.x) + Sq(z - q.z) < q.r * q.r) return q; return null; }
        /// the level of the land: 1 before the gate, and nearer to a camp it comes up to the lowest level of that camp
        public static int Land(float x, float z)
        {
            var c = At(x, z); if (c != null) return c.lo; double w = 1 / Math.Pow(Sq(x - GateX) + Sq(z - GateZ) + 400, 1.5), sum = w, v = w; foreach (var q in One) { double k = 1 / Math.Pow(Sq(x - q.x) + Sq(z - q.z), 1.5); sum += k; v += k * q.lo; } int l = (int)Math.Round(v / sum); return l < 1 ? 1 : l > FloorTop ? FloorTop : l;
        }
        /// .06 is what a hero gains with a level (Hero.DamagePerLevel), the rest stands for his gear and his points
        static double Base(int l) { l = Math.Max(1, l); return (1 + .06 * (l - 1)) * (1 + .015 * (l - 1)); }
        public static float Force(int from, int to) { return (float)(Base(to) / Base(from)); }
        public static float Learned(int from, int to) { return (float)Math.Pow(Need(to) / Need(from), .85); } static double Need(int l) { return 120 + 110 * Math.Pow(Math.Max(0, l - 1), 1.1); }
        public static float Purse(int from, int to) { return (float)Math.Max(.5, 1 + .08 * (to - from)); }

        // Common, Uncommon, Rare, Epic, Legendary: from which level on, and how often at level 20 for an ordinary enemy
        static readonly int[] From = { 1, 3, 8, 14, 17 }; static readonly double[] Odds_ = { .03, .018, .006, .0012, .0002 };
        public const double Strong = 2.5, Chief = 8, Animal = .25;
        /// how often one of this colour falls. times: Strong, Chief or Animal, 1 for everybody else
        public static double Odds(int rare, int level, double times) { if (rare < 0 || rare > 4 || level < From[rare]) return 0; double up = rare == 0 ? 1 : Math.Min(1, .35 + .65 * (level - From[rare]) / Math.Max(1.0, FloorTop - From[rare])); return Math.Min(.6, Odds_[rare] * up * times); }
        /// dice: 0 to 1. The best colours are asked first. -1: nothing falls
        public static int Fall(int level, double times, double dice) { for (int r = 4; r >= 0; r--) { double o = Odds(r, level, times); if (dice < o) return r; dice -= o; } return -1; }
    }
}
