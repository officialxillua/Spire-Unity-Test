// The mastery of every single ability (Dalton, 1 January): it is used, it hits, and it gets a little better, from level 1 to 100. ONE place for all of its numbers.
//   Full      the experience for level 100. Every use that hits gives about as much as the ability rests in seconds, so abilities with a long rest climb as fast as quick ones. It is made for forty hours of fighting and more
//   Steps     10, 20, 30 ... 90: one of three may be chosen. 25, 50, 75: the three upgrades every ability always had. 100: a fourth one, only for masters
//   Deck      what can be chosen; which three lie at a step is dealt once for every ability by its name, and is the same on every computer
//   Crowns    which fourth upgrade an ability gets, and whether it is one that helps (a star): those hit nobody, so they learn when they are used in a fight
// No Unity in here, so that it can be tested without the game. Mastery.cs is what the game calls.
using System;
using System.Collections.Generic;
using System.Globalization;

namespace SpireTest
{
    public static class MasteryRules
    {
        public const int Top = 100; public const float Full = 130000, Curve = 2.2f, Another = .1f, Weak = .25f; public const int Far = 8; /* enemies so many levels below the hero teach only Weak */
        public static readonly int[] Steps = { 10, 20, 25, 30, 40, 50, 60, 70, 75, 80, 90, 100 };
        /// which of the four fixed upgrades it is, or -1: something to choose
        public static int Fixed(int step) { return step == 25 ? 0 : step == 50 ? 1 : step == 75 ? 2 : step == 100 ? 3 : -1; }
        public static int Choice(int step) { return step / 10 - 1; } public const int Choices = 9;
        public static float From(int level) { return level < 2 ? 0 : (float)(Full * Math.Pow((level - 1) / 99.0, Curve)); }
        public static int Level(float xp) { if (xp <= 0) return 1; int l = 1 + (int)(99 * Math.Pow(Math.Min(1, xp / (double)Full), 1 / (double)Curve)); while (l < Top && xp >= From(l + 1)) l++; while (l > 1 && xp < From(l)) l--; return Math.Min(Top, l); }
        /// how much one use teaches. nth: the first enemy it hits, the second ...
        public static float Gain(float cd, int nth) { float s = Math.Max(3, Math.Min(30, cd)); return nth <= 1 ? s : nth <= 4 ? s * Another : 0; }
        public static int Price(int step) { return 40 + 4 * step; }

        /// what an ability can do with a choice. reach, last: whether it knows that. help: it hits nobody
        public struct Can { public bool reach, last, help; public float cd; public string res; }
        public struct Pick { public char k; public float v; public string n, t; }
        const string Speed = "qce", Power = "dxobyrl", Curse = "BFSWAG", Gift = "LHVTERPK", HelpPower = "rl", HelpCurse = "SWA";
        // S speed, P power, C curse, G gift
        static readonly string[] Shape = { "SSP", "CCG", "PPG", "CGG", "SPC", "GGC", "PCG", "SPG", "PCG" }, HelpShape = { "SSG", "CGG", "PGG", "CGS", "SPG", "GGC", "PCG", "SPG", "GCG" };
        static uint Hash(string s) { uint h = 2166136261; foreach (char c in s) { h ^= c; h *= 16777619; } h ^= h >> 15; h *= 2246822519; h ^= h >> 13; return h == 0 ? 1 : h; }
        class Pile { readonly char[] a; int at; uint r; public Pile(string s, uint seed) { a = s.ToCharArray(); r = seed; Mix(); } uint Next() { r ^= r << 13; r ^= r >> 17; r ^= r << 5; return r; } void Mix() { for (int i = a.Length - 1; i > 0; i--) { int j = (int)(Next() % (uint)(i + 1)); var t = a[i]; a[i] = a[j]; a[j] = t; } at = 0; } public char Draw(string not) { for (int i = 0; i < 2 * a.Length; i++) { if (at >= a.Length) Mix(); char c = a[at++]; if (not.IndexOf(c) < 0) return c; } return '\0'; } }
        /// the three things at each of the nine steps
        public static string[] Deal(string move, Can can)
        {
            uint h = Hash(move); string p = can.help ? HelpPower : Power; if (!can.reach) p = p.Replace("r", ""); if (!can.last) p = p.Replace("l", ""); var S = new Pile(Speed, h); var G = new Pile(Gift, h * 31 + 7); var C = new Pile(can.help ? HelpCurse : Curse, h * 17 + 3); var P = p == "" ? null : new Pile(p, h * 13 + 5); var o = new string[Choices]; var shape = can.help ? HelpShape : Shape;
            for (int i = 0; i < Choices; i++) { string s = ""; foreach (char w in shape[i]) { char c = w == 'S' ? S.Draw(s) : w == 'C' ? C.Draw(s) : w == 'P' && P != null ? P.Draw(s) : '\0'; if (c == '\0') c = G.Draw(s); s += c; } o[i] = s; } return o;
        }
        static string N(double v) { return v.ToString("0.##", CultureInfo.InvariantCulture); }
        /// the later the step, the more it gives
        public static float Grows(int choice) { return choice < 3 ? 1 : choice < 6 ? 1.25f : 1.5f; }
        // whole percents, half points: nobody wants to read 18.75%
        static float Neat(double v, double step) { return (float)(Math.Round(v / step + 1e-6) * step); }
        public static Pick Of(char k, int choice, Can c)
        {
            float g = Grows(choice); string on = c.help ? "When you use it, " : "When it hits, ", near = c.help ? "When you use it, enemies close to you " : "Enemies it hits ", res = c.res ?? "energy"; var p = new Pick { k = k };
            switch (k)
            {
                case 'q': p.v = Neat(.10f * g, .01); p.n = "Quick hands"; p.t = N(p.v * 100) + "% faster animation."; break;
                case 'c': p.v = Neat((c.cd >= 6 ? 1 : .5f) * g, .1); p.n = "Short rest"; p.t = "Ready again " + N(p.v) + (p.v == 1 ? " second" : " seconds") + " sooner."; break;
                case 'e': p.v = Neat(.16f * g, .01); p.n = "Light touch"; p.t = "Costs " + N(p.v * 100) + "% less " + res + "."; break;
                case 'd': p.v = Neat(.08f * g, .01); p.n = "Practised blow"; p.t = N(p.v * 100) + "% more damage."; break;
                case 'x': p.v = Neat(.24f * g, .01); p.n = "Finisher"; p.t = N(p.v * 100) + "% more damage to enemies below 30% health."; break;
                case 'o': p.v = Neat(.20f * g, .01); p.n = "Opening blow"; p.t = N(p.v * 100) + "% more damage to enemies above 80% health."; break;
                case 'b': p.v = Neat(.12f * g, .01); p.n = "Lord hunter"; p.t = N(p.v * 100) + "% more damage to lords and chiefs."; break;
                case 'y': p.v = Neat(.10f * g, .01); p.n = "Lucky strike"; p.t = N(p.v * 100) + "% chance to hit for double damage."; break;
                case 'r': p.v = Neat(.12f * g, .01); p.n = "Longer arm"; p.t = "Reaches " + N(p.v * 100) + "% further."; break;
                case 'l': p.v = Neat(.16f * g, .01); p.n = "Staying power"; p.t = "Lasts " + N(p.v * 100) + "% longer."; break;
                case 'B': p.v = Neat(.06f * g, .005); p.n = "Deep cut"; p.t = "Enemies it hits bleed for 2 seconds: " + N(p.v * 200) + "% of the damage once more."; break;
                case 'F': p.v = Neat(.04f * g, .005); p.n = "Slow fire"; p.t = "Enemies it hits burn for 3 seconds: " + N(p.v * 300) + "% of the damage once more."; break;
                case 'S': p.v = Neat(.20f * g, .01); p.n = "Heavy legs"; p.t = near + "walk " + N(p.v * 100) + "% slower for 2 seconds."; break;
                case 'W': p.v = Neat(.12f * g, .01); p.n = "Weak arms"; p.t = near + "hit you " + N(p.v * 100) + "% softer for 3 seconds."; break;
                case 'A': p.v = Neat(.08f * g, .01); p.n = "Broken armour"; p.t = near + "take " + N(p.v * 100) + "% more damage for 3 seconds."; break;
                case 'G': p.v = Neat(.24f * g, .01); p.n = "Guard breaker"; p.t = "Wears down the guard of lords " + N(p.v * 100) + "% faster."; break;
                case 'L': p.v = Neat(.05f * g, .01); p.n = "Life steal"; p.t = on + "your blows heal you for " + N(p.v * 100) + "% of their damage for 2 seconds."; break;
                case 'H': p.v = Neat(6 * g, .5); p.n = "Small shield"; p.t = on + "a shield takes the next " + N(p.v) + " damage, for 3 seconds."; break;
                case 'V': p.v = Neat(.16f * g, .01); p.n = "Fleet feet"; p.t = on + "you run " + N(p.v * 100) + "% faster for 2 seconds."; break;
                case 'T': p.v = Neat(.08f * g, .01); p.n = "Thick skin"; p.t = on + "you take " + N(p.v * 100) + "% less damage for 3 seconds."; break;
                case 'E': p.v = Neat((c.help ? 6 : 3) * g, .5); p.n = "Second breath"; p.t = c.help ? "Gives back " + N(p.v) + " " + res + " when you use it." : "Gives back " + N(p.v) + " " + res + " for each enemy hit, up to five."; break;
                case 'R': p.v = Neat(.06f * g, .01); p.n = "Rage"; p.t = on + "you do " + N(p.v * 100) + "% more damage for 3 seconds."; break;
                case 'P': p.v = Neat(3 * g, .5); p.n = "Mending"; p.t = on + "you get " + N(p.v) + " health back."; break;
                case 'K': p.v = Neat(.08f * g, .01); p.n = "Frenzy"; p.t = on + "you strike " + N(p.v * 100) + "% faster for 3 seconds."; break;
            }
            return p;
        }

        // ---- the fourth upgrade ----
        const string Crowns = "S0:f S1:r S2:s bT3:e bT4:b bT5:w* bT6:e bT7:g* bT8:s bT9:x sk0:r sk1:g sk2:c sT3:c sT4:f sT5:w* sT6:g* sT7:x sT8:w* sT9:e sk_call:g* ak0:e ak1:x ak2:r aT3:s aT4:c aT5:c aT6:g* aT7:f aT8:b aT9:e wk0:s wk1:c wk2:x wT3:f wT4:e wT5:c wT6:f wT7:s wT8:w* wT9:e w3:r "
            + "xk0:b xk1:f xk2:g* xT3:c xT4:r xT5:b xT6:x xT7:s xT8:w* xT9:e x3:e gk0:g* gk1:s gk2:b gT3:x gT4:c gT5:w* gT6:r gT7:f gT8:s gT9:g* nk0:f nk1:b nk2:r nT3:c nT4:e nT5:w* nT6:e nT7:g* nT8:s nT9:x hk0:n* hk1:g* hk2:w* hT3:c hT4:s hT5:c hT6:g* hT7:g* hT8:s hT9:w* h3:e "
            + "dk0:f dk1:c dk2:b dT3:s dT4:r dT5:w* dT6:x dT7:g* dT8:f dT9:n* ik0:f ik1:r ik2:s iT3:e iT4:x iT5:c iT6:b iT7:g* iT8:e iT9:x cl0_0:g* cl0_1:f cl0_2:r cl0_3:w* cl0_4:g* cl0_5:c cl0_6:x cl0_7:g* cl0_8:g* cl0_9:e dr0_0:f dr0_1:s dr0_2:w* dr0_3:s dr0_4:e dr0_5:n* dr0_6:b dr0_7:g* dr0_8:c dr0_9:g* "
            + "bl1_0:?* bl1_4:?* bl1_5:?* bl1_7:?* bl2_4:?* bl2_7:?* sh1_4:?* sh2_2:?* sh2_3:?* sh2_4:?* sh2_5:?* sh2_8:?* ar1_5:?* ar2_2:?* ar2_5:?* ar2_7:?* wz1_2:?* wz1_8:?* wz2_2:?* wz2_3:?* wz2_4:?* wl1_0:?* wl1_4:?* wl1_7:?* wl1_10:?* wl2_7:?* gn1_0:?* gn1_3:?* gn1_4:?* gn1_5:?* gn2_7:?* dn1_0:?* dn1_2:?* dn1_5:?* dn1_7:?* dn2_1:?* dn2_4:?* dn2_7:?* hn1_0:?* hn1_2:?* hn1_3:?* hn1_6:?* hn2_3:?* hn2_4:?* hn2_7:?* br1_0:?* br1_4:?* br1_7:?* br1_5:?* br2_1:?* br2_3:?* br2_7:?* br2_9:?* if1_2:?* if1_5:?* if1_7:?* if2_4:?* if2_8:?* cl1_6:?* cl2_0:?* cl2_3:?* cl2_5:?* cl2_7:?* cl2_9:?* dr1_0:?* dr1_4:?* dr1_6:?* dr1_9:?* dr2_4:?*";
        static Dictionary<string, string> crowns; static string Crowned(string move) { if (crowns == null) { crowns = new Dictionary<string, string>(); foreach (var q in Crowns.Split(' ')) { int i = q.IndexOf(':'); if (i > 0) crowns[q.Substring(0, i)] = q.Substring(i + 1); } } string s; return crowns.TryGetValue(move, out s) ? s : null; }
        public static bool Helps(string move) { var s = Crowned(move); return s != null && s.EndsWith("*", StringComparison.Ordinal); }
        public static char Crown(string move, bool help) { var s = Crowned(move); if (s != null && s[0] != '?') return s[0]; string a = help ? "gwn" : "erxcfbs"; return a[(int)(Hash(move) % (uint)a.Length)]; }
        public static Pick Crown(string move, Can c)
        {
            var p = new Pick { k = Crown(move, c.help) }; string res = c.res ?? "energy"; switch (p.k)
            {
                case 'e': p.v = .35f; p.n = "Echo"; p.t = "Every hit lands a second time half a moment later, for 35% of its damage."; break;
                case 'r': p.v = .25f; p.n = "Again!"; p.t = "When it hits, there is a 25% chance that it is ready again at once."; break;
                case 'x': p.v = .40f; p.n = "Last word"; p.t = "Enemies below 20% health fall at once. Lords and chiefs take 40% more damage instead."; break;
                case 'c': p.v = .50f; p.n = "Leaping blow"; p.t = "Every hit leaps on to the next enemy close by, for half of its damage."; break;
                case 'f': p.v = .03f; p.n = "Momentum"; p.t = "Every hit makes you 3% stronger for 5 seconds, up to ten times."; break;
                case 'b': p.v = .12f; p.n = "Feast"; p.t = "When it hits, your blows heal you for 12% of their damage for 4 seconds."; break;
                case 's': p.v = 1; p.n = "Breaker"; p.t = "Wears down the guard of lords twice as fast, and stunned enemies take 30% more damage from it."; break;
                case 'w': p.v = 25; p.n = "Master's ward"; p.t = "When you use it, a shield takes the next 25 damage, for 4 seconds."; break;
                case 'n': p.v = 1; p.n = "Second nature"; p.t = "Costs no " + res + " at all."; break;
                default: p.k = 'g'; p.v = .5f; p.n = "Lasting grace"; p.t = c.last ? "Lasts 50% longer and is ready 20% sooner." : "Ready again 35% sooner."; break;
            }
            return p;
        }
    }
}
