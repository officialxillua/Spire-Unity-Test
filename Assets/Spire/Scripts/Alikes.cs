// Who looks like whom (Owen, 30 December: the same model must not be in the same place twice). The people of the streets had their clothes and hair by chance, each for himself, and two alike walked the same village.
// Here all of them are looked at together, once, when the towns begin: whoever has a name of his own keeps his look, the nameless walkers get what nobody has whom one can see at the same time. Always the same for the same people.
using System;
using System.Collections.Generic;

namespace SpireTest
{
    public static class Alikes
    {
        /// one of them: the ground he covers, and how he looks (hair: 0xRRGGBB)
        public class Man { public string n; public bool fem, free; public float x0, x1, z0, z1; public string wear; public int hair, style; }
        // the clothes of townspeople (Gowns.Town), hair that people have here, and the cuts for him and for her
        public static readonly string[] Wears = { "tunic", "robe", "wool", "leather", "quilted", "archer1", "wizard2", "shield2", "blade1", "healer1" };
        static readonly int[] Hairs = { 0xe9dcc4, 0x3f9a72, 0x231c2a, 0xc9cbe0, 0xf0cf7a, 0xe87f9e, 0xb8432c, 0x34508f, 0xe08a4a, 0x4a3a86, 0x4fa8c9, 0x8a4a2a, 0xa65fb8, 0x6d2036 };
        static readonly int[] His = { 0, 1, 5, 8, 24, 25, 27, 28, 30, 31, 32, 33, 37, 39, 41 }, Hers = { 2, 3, 4, 5, 7, 8, 9, 10, 11, 14, 15, 20, 22, 23 };
        /// so far apart nobody sees both well (people are there up to 58 m)
        public const float Far = 60;
        static readonly Dictionary<string, Man> all = new Dictionary<string, Man>();
        public static string Wear(string who) { Man m; return who != null && all.TryGetValue(who, out m) && m.free ? m.wear : null; }
        public static bool Head(string who, out int hair, out int style) { Man m; hair = style = 0; if (who == null || !all.TryGetValue(who, out m) || !m.free) return false; hair = m.hair; style = m.style; return true; }
        public static void Clear() { all.Clear(); }
        public static float Apart(Man a, Man b) { float x = Math.Max(0, Math.Max(a.x0 - b.x1, b.x0 - a.x1)), z = Math.Max(0, Math.Max(a.z0 - b.z1, b.z0 - a.z1)); return (float)Math.Sqrt(x * x + z * z); }
        /// two colours of hair that look the same from some steps away
        public static bool Alike(int a, int b) { int r = (a >> 16) - (b >> 16), g = (a >> 8 & 255) - (b >> 8 & 255), c = (a & 255) - (b & 255); return r * r + g * g + c * c < 3600; }
        public static bool Twins(Man a, Man b) { return a.fem == b.fem && a.wear == b.wear && Alike(a.hair, b.hair); }
        public static void Set(List<Man> men)
        {
            all.Clear(); var done = new List<Man>(); foreach (var m in men) if (!m.free) done.Add(m); var near = new List<Man>(); int turn = 0;
            foreach (var m in men)
            {
                if (!m.free) continue; near.Clear(); foreach (var o in done) if (Apart(m, o) < Far) near.Add(o); int was = Array.IndexOf(Wears, m.wear); int best = int.MaxValue, bw = 0, bh = m.hair; turn++;
                for (int i = 0; i < Wears.Length; i++) for (int k = -1; k < Hairs.Length; k++)
                    {
                        int w = (Math.Max(0, was) + i) % Wears.Length, h = k < 0 ? m.hair : Hairs[(k + turn * 5) % Hairs.Length], cost = (i > 0 ? 2 : 0) + (k >= 0 ? 3 : 0);
                        foreach (var o in near) { bool cut = o.wear == Wears[w], hue = Alike(o.hair, h); if (cut && hue) cost += o.fem == m.fem ? 1000 : 60; else if (cut) cost += o.fem == m.fem ? 8 : 2; else if (hue) cost += o.fem == m.fem ? 6 : 2; }
                        if (cost < best) { best = cost; bw = w; bh = h; }
                    }
                m.wear = Wears[bw]; m.hair = bh; var cuts = m.fem ? Hers : His; best = int.MaxValue; int bs = m.style;
                for (int i = -1; i < cuts.Length; i++) { int s = i < 0 ? m.style : cuts[(i + turn * 4) % cuts.Length], cost = i < 0 ? 0 : 1; foreach (var o in near) if (o.style == s && o.fem == m.fem) cost += Alike(o.hair, m.hair) ? 20 : 3; if (cost < best) { best = cost; bs = s; } }
                m.style = bs; done.Add(m);
            }
            foreach (var m in men) if (m.n != "") all[m.n] = m;
        }
    }
}
