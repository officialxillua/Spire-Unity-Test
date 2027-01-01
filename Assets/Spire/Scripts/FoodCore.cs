// Food in rarities (Owen, 31 December): the rules, without Unity, so that they can be tested alone. What the game does with them stands in Food.cs.
// The rarity is a part of the name in the bag: "meat" is boar meat as it always was, "meat~2" is rare boar meat. So old saves are right as they are, and every rarity lies in a pile of its own.
using System;

namespace SpireTest
{
    public static class FoodCore
    {
        // ==== THE NUMBERS, all in one place. From left to right: common, uncommon, rare, epic, legendary (as Gear.Rare) ====
        /// of a thousand finds in the wild so many are of this rarity. One throw for each find, not for each piece
        public static readonly int[] Chance = { 700, 200, 70, 25, 5 };
        /// health, seconds and what shops give, times this
        public static readonly float[] Health = { 1, 1.1f, 1.2f, 1.3f, 1.4f }, Seconds = { 1, 1, 1.1f, 1.2f, 1.3f }, Price = { 1, 1.5f, 2.5f, 4, 7 };
        // A dish is as good as the average of the food that goes in, rounded down. Every piece counts as one (common 0 to legendary 4). Wood and the like do not count.
        // ==== end of the numbers ====

        public const int Rares = 5; public const char Mark = '~';
        /// how dear it is to use up a piece: the plan below takes the cheapest pieces that reach what is wanted
        public static readonly int[] Dear = { 10, 15, 25, 40, 70 };

        // ---- names ----
        public static bool Marked(string k) { return k != null && k.Length > 2 && k[k.Length - 2] == Mark && k[k.Length - 1] > '0' && k[k.Length - 1] <= '9'; }
        public static string Base(string k) { return Marked(k) ? k.Substring(0, k.Length - 2) : k; }
        /// low: what a plain one counts as. A trout is an uncommon fish by birth, all other food is common
        public static int Rare(string k, int low = 0) { return Marked(k) ? Math.Max(low, Math.Min(Rares - 1, k[k.Length - 1] - '0')) : low; }
        public static string Key(string plain, int r, int low = 0) { return r <= low ? plain : plain + Mark + Math.Min(r, Rares - 1); }
        /// is q some marked pile of this plain thing? Makes no garbage
        static bool Of(string q, string plain) { return q != null && q.Length == plain.Length + 2 && Marked(q) && string.CompareOrdinal(q, 0, plain, 0, plain.Length) == 0; }

        // ---- in the bag: K names, N how many. None of these makes garbage ----
        /// exactly this pile
        public static int Own(string[] K, int[] N, string k) { int i = Array.IndexOf(K, k); return i < 0 ? 0 : N[i]; }
        /// a plain name: of all rarities together. A marked name: that pile alone
        public static int All(string[] K, int[] N, string k) { int o = Own(K, N, k); if (!Marked(k)) for (int i = 0; i < K.Length; i++) if (Of(K[i], k)) o += N[i]; return o; }
        /// the least pile of it that is there, null when there is none. This one is used up first, so that nobody gives away his best by accident
        public static string Least(string[] K, int[] N, string k) { if (Own(K, N, k) > 0) return k; string o = null; if (!Marked(k)) for (int i = 0; i < K.Length; i++) if (N[i] > 0 && Of(K[i], k) && (o == null || K[i][K[i].Length - 1] < o[o.Length - 1])) o = K[i]; return o; }

        // ---- finding: u from 0 to 1 ----
        public static int Roll(double u) { int all = 0; foreach (int c in Chance) all += c; double x = u * all; for (int r = 0; r < Rares; r++) { x -= Chance[r]; if (x < 0) return r; } return 0; }

        // ---- the numbers of a better one. up: how rare it is, low: how rare the plain one is ----
        public static int HealthOf(int h, int up, int low) { return (int)Math.Round(h * Health[up] / Health[low] + .001, MidpointRounding.AwayFromZero); }
        public static int SecondsOf(int s, int up, int low) { return (int)Math.Round(s * Seconds[up] / Seconds[low] + .001, MidpointRounding.AwayFromZero); }
        /// at least one mark more for every step
        public static int PriceOf(int v, int up, int low) { return Math.Max(v + up - low, (int)Math.Round(v * Price[up] / Price[low] + .001, MidpointRounding.AwayFromZero)); }
    }

    /// what a dish takes and what it becomes. For each rarity the cheapest pieces out of the bag are worked out, so that a player can choose the dish and sees what it costs. Works again only when the bag changed
    public class FoodPlan
    {
        public string[] kind = new string[0]; public int[] need = new int[0], low = new int[0]; public bool[] food = new bool[0];
        public int[,] have = new int[0, 0];                 // of each kind, of each rarity
        public int[,,] use = new int[0, 0, 0];              // for a dish of this rarity: of each kind, of each rarity
        public readonly bool[] can = new bool[FoodCore.Rares]; public int Pieces, Least = -1, Most = -1;
        int[,] now; readonly int[] best = new int[FoodCore.Rares]; object was; long seen = -1;

        /// recipe: what tells two recipes apart
        public void Set(object recipe, string[] kinds, int[] needs, int[] lows, bool[] foods)
        {
            if (ReferenceEquals(was, recipe)) return; was = recipe; seen = -1; kind = kinds; need = needs; low = lows; food = foods; int n = kind.Length; have = new int[n, FoodCore.Rares]; now = new int[n, FoodCore.Rares]; use = new int[FoodCore.Rares, n, FoodCore.Rares]; Pieces = 0; for (int i = 0; i < n; i++) if (food[i]) Pieces += need[i];
        }
        public bool For(object recipe) { return ReferenceEquals(was, recipe); }
        /// look into the bag
        public void Look(string[] K, int[] N)
        {
            long h = 17; for (int i = 0; i < kind.Length; i++) for (int j = 0; j < K.Length; j++) if (Is(K[j], i)) h = h * 1000003 + i * 104729 + j * 7919 + K[j][K[j].Length - 1] * 31 + N[j]; if (h == seen) return; seen = h;
            Array.Clear(have, 0, have.Length); Array.Clear(use, 0, use.Length); Array.Clear(now, 0, now.Length); for (int i = 0; i < kind.Length; i++) for (int j = 0; j < K.Length; j++) if (N[j] > 0 && Is(K[j], i)) have[i, FoodCore.Rare(K[j], low[i])] += N[j];
            for (int r = 0; r < FoodCore.Rares; r++) { can[r] = false; best[r] = int.MaxValue; } Least = Most = -1; Try(0, 0, kind.Length > 0 ? need[0] : 0, 0, 0); for (int r = 0; r < FoodCore.Rares; r++) if (can[r]) { if (Least < 0) Least = r; Most = r; }
        }
        bool Is(string q, int i) { return q == kind[i] || q != null && q.Length == kind[i].Length + 2 && FoodCore.Marked(q) && string.CompareOrdinal(q, 0, kind[i], 0, kind[i].Length) == 0; }
        // every way to put the pieces together. The greatest recipe has three kinds, so these are few
        void Try(int i, int r, int left, int sum, int cost)
        {
            if (i == kind.Length) { int to = Pieces > 0 ? sum / Pieces : 0; if (cost < best[to]) { best[to] = cost; can[to] = true; for (int a = 0; a < kind.Length; a++) for (int b = 0; b < FoodCore.Rares; b++) use[to, a, b] = now[a, b]; } return; }
            if (left == 0) { Try(i + 1, 0, i + 1 < kind.Length ? need[i + 1] : 0, sum, cost); return; } if (r == FoodCore.Rares) return;
            for (int c = Math.Min(left, have[i, r]); c >= 0; c--) { now[i, r] = c; Try(i, r + 1, left - c, sum + (food[i] ? c * r : 0), cost + c * FoodCore.Dear[r]); } now[i, r] = 0;
        }
        /// what is chosen, or the nearest that can be made. -1: something is missing
        public int Choose(int want) { if (Least < 0) return -1; if (want < 0) return Least; for (int d = 0; d < FoodCore.Rares; d++) { if (want - d >= 0 && can[want - d]) return want - d; if (want + d < FoodCore.Rares && can[want + d]) return want + d; } return Least; }

        /// all at once: the pieces out, the dish in. False, and nothing is changed, when a piece is missing or the dish has no place. others: places taken by gear
        public bool Cook(ref string[] K, ref int[] N, int r, string dish, int n, int stack, int others, int cap)
        {
            Look(K, N); if (r < 0 || r >= FoodCore.Rares || !can[r]) return false; var k = new System.Collections.Generic.List<string>(K); var m = new System.Collections.Generic.List<int>(N); int before = others, after = others; foreach (int q in N) before += (q + stack - 1) / stack;
            for (int i = 0; i < kind.Length; i++) for (int b = 0; b < FoodCore.Rares; b++) { int take = use[r, i, b]; for (int j = 0; j < k.Count && take > 0; j++) if (Is(k[j], i) && FoodCore.Rare(k[j], low[i]) == b && m[j] > 0) { int c = Math.Min(take, m[j]); m[j] -= c; take -= c; } if (take > 0) return false; }
            int at = k.IndexOf(dish); if (at < 0) { k.Add(dish); m.Add(n); } else m[at] += n; for (int j = k.Count - 1; j >= 0; j--) if (m[j] <= 0) { k.RemoveAt(j); m.RemoveAt(j); } foreach (int q in m) after += (q + stack - 1) / stack; if (after > cap && after > before) return false; K = k.ToArray(); N = m.ToArray(); return true;
        }
    }
}
