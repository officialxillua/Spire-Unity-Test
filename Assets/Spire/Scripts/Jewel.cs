// Necklaces, rings and earrings of the Spire. Nobody sees them on a hero: they are places in the gear menu that make him hit faster and harder.
// A piece is one number like all gear: Gear.Code(place, kind), place 9 to 11, kind 1 to 10: five of the first set, common to legendary, then five of the second.
// To balance: Speeds (per cent for each piece) and Flats (damage added to every hit, for each piece), and the chances below.
using System;
using System.Collections.Generic;
using UnityEngine;

namespace SpireTest
{
    public static class Jewel
    {
        public const int First = 9, Kinds = 3;
        static readonly string[] Sets = { "Kestrel", "Stormglass" }, Parts = { "necklace", "ring", "earrings" }, Grade = { "Worn", "Bright", "Fine", "Noble", "Royal" };
        static readonly float[] Speeds = { 1.5f, 1.75f, 2, 2.25f, 2.5f, 2.25f, 2.6f, 3, 3.4f, 3.75f }, Flats = { 3, 3.5f, 4, 4.5f, 5, 4.5f, 5.25f, 6, 6.75f, 7.5f };
        /// how often a lord leaves one behind, and what it then is: the deeper within the five floors of a set, the better
        const float Chance = .45f; static readonly float[][] Odds = { new[] { .50f, .28f, .14f, .06f, .02f }, new[] { .26f, .28f, .24f, .14f, .08f } };

        public static bool Is(int c) { int s = Gear.Place(c); return s >= First && s < First + Kinds; }
        static int At(int c) { return Mathf.Clamp(Gear.Kind(c) - 1, 0, 9); }
        public static int Code(int part, int set, int rare) { return Gear.Code(First + part, 1 + set * 5 + rare); }
        public static int Set(int c) { return At(c) / 5; } public static int Rare(int c) { return At(c) % 5; } public static string SetName(int c) { return Sets[Set(c)]; }
        public static float Speed(int c) { return Is(c) ? (float)RefineRules.Up(Speeds[At(c)], Gear.Plus(c), 0) : 0; } public static float Flat(int c) { return Is(c) ? (float)RefineRules.Up(Flats[At(c)], Gear.Plus(c), 0) : 0; }
        public static int Rank(int c) { return 1 + Set(c) * 4 + Rare(c); }
        public static int Worth(int c) { return (20 + 18 * Rare(c)) * (Set(c) + 2) / 2; }
        public static string Name(int c) { return Grade[Rare(c)] + " " + Sets[Set(c)] + " " + Parts[Gear.Place(c) - First]; }
        public static string Say(int c) { return "Attacks " + Speed(c).ToString("0.##") + "% faster"; }
        public static string Text(int c) { return Set(c) == 0 ? "Copper feathers and a drop of amber. Whoever wears it is quick to strike." : "Cold silver round a splinter of blue glass. Lightning went into it once and never came out."; }
        public static int Pic(int c) { return Set(c) * 15 + (Gear.Place(c) - First) * 5 + Rare(c); }
        /// floors one to five leave the first set, the others the second
        public static int Roll(int floor) { if (UnityEngine.Random.value >= Chance) return 0; int set = floor > 5 ? 1 : 0; float deep = (floor - 1) % 5 / 4f, x = UnityEngine.Random.value; int r = 0; for (; r < 4; r++) { x -= Mathf.Lerp(Odds[0][r], Odds[1][r], deep); if (x < 0) break; } return Code(UnityEngine.Random.Range(0, Kinds), set, r); }

        // Older versions of the game know nine places and none of these pieces. In the save they lie apart, so that an older one neither trips over them nor throws away what else is worn
        public static void Apart(BagS b, out int[] w, out int[] e, out int[] c)
        {
            w = b.w; e = b.e; c = b.c; b.jw = new int[Kinds]; for (int i = 0; i < Kinds; i++) if (w.Length > First + i) b.jw[i] = w[First + i]; if (w.Length > First) { b.w = new int[First]; Array.Copy(w, b.w, First); }
            b.je = Array.FindAll(e, Is); b.jc = Array.FindAll(c, Is); b.e = Array.FindAll(e, v => !Is(v)); b.c = Array.FindAll(c, v => !Is(v));
        }
        public static void Together(BagS b)
        {
            if (b.w == null || b.w.Length != First && b.w.Length != First + Kinds) return; if (b.w.Length == First) Array.Resize(ref b.w, First + Kinds); if (b.jw != null) for (int i = 0; i < Kinds && i < b.jw.Length; i++) if (b.jw[i] != 0 && Gear.Place(b.jw[i]) == First + i) b.w[First + i] = b.jw[i];
            b.e = Join(b.e, b.je); b.c = Join(b.c, b.jc); b.jw = b.je = b.jc = null;
        }
        static int[] Join(int[] a, int[] b) { if (a == null) a = new int[0]; if (b == null || b.Length == 0) return a; var o = new List<int>(a); foreach (int v in b) if (Is(v)) o.Add(v); return o.ToArray(); }
    }

    // Masks on their own: which triangles of the headgear of an outfit lie on the face (Resources/SpireWear/masks.txt). So a hood can be worn without its mask, and a mask without its hood.
    // A name of a helmet may end in "~h" (without the mask) or "~m" (only the mask).
    public static class Masks
    {
        class Part { public int all; public int[] span; } static Dictionary<string, Part> by; static readonly Dictionary<int, bool> has = new Dictionary<int, bool>(); static string hasFor = "";
        /// on a code of the head: no mask, or nothing but the mask
        public const int NoMask = 1 << 20, Only = 1 << 21;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void Begin() { by = null; has.Clear(); hasFor = ""; }
        static void Load() { if (by != null) return; by = new Dictionary<string, Part>(); var t = Resources.Load<TextAsset>("SpireWear/masks"); if (t == null) return; foreach (var l in t.text.Split('\n')) { var q = l.Trim().Split(' '); int n; if (q.Length < 4 || q[0].StartsWith("#") || !int.TryParse(q[2], out n)) continue; var L = new List<int>(); for (int i = 3; i < q.Length; i++) { var p = q[i].Split(','); int a, c; if (p.Length == 2 && int.TryParse(p[0], out a) && int.TryParse(p[1], out c)) { L.Add(a); L.Add(c); } } by[q[0] + (q[1] == "f")] = new Part { all = n, span = L.ToArray() }; } }
        public static bool Has(string id, bool fem) { Load(); return by.ContainsKey(id + fem); }
        /// has the piece on the head a mask? cls: whose bag it is
        public static bool Has(string cls, int code, bool fem) { if (code == 0) return false; if (hasFor != cls + fem) { hasFor = cls + fem; has.Clear(); } bool b; if (has.TryGetValue(code, out b)) return b; string g = Gowns.Of(cls, new[] { code, 0, 0, 0, 0, 0 }); int bar = g.IndexOf('|'); return has[code] = bar >= 0 && Has(g.Substring(bar + 1), fem); }
        /// the triangles of a helmet that are shown: all, those without the mask, or the mask alone. null: there is nothing of the kind
        public static int[] Cut(WearData d, WearData.Part p, string id, bool fem, char how, out int solid) // solid: how many of them press on the hair (a mask does not)
        {
            solid = p.n; int n = p.n / 3; Part m; Load(); if (!by.TryGetValue(id + fem, out m)) return how == 'm' ? null : Take(d, p, null, true);
            // a hood that was cut out of the robe comes first, then what the file calls the helmet
            int from = n - m.all; if (from < 0 || from > 0 && !d.Hooded) return how == 'm' ? null : Take(d, p, null, true); var on = new bool[n]; for (int i = 0; i < m.span.Length; i += 2) for (int k = 0; k < m.span[i + 1]; k++) { int t = from + m.span[i] + k; if (t < n) on[t] = true; }
            var o = Take(d, p, on, how == 'm'); solid = o.Length; if (how == ' ') { var m2 = Take(d, p, on, true); if (o.Length == 0) solid = m2.Length; var all = new int[o.Length + m2.Length]; o.CopyTo(all, 0); m2.CopyTo(all, o.Length); return all; } return o.Length == 0 ? null : o;
        }
        static int[] Take(WearData d, WearData.Part p, bool[] on, bool want) { var o = new List<int>(p.n); for (int t = 0; t < p.n / 3; t++) if (on == null || on[t] == want) for (int k = 0; k < 3; k++) o.Add(d.tri[p.from + t * 3 + k]); return o.ToArray(); }
        /// the outfit by its name when hood and mask are not worn together. null: nothing special, the codes say it all
        public static string Gown(string cls, int[] worn) { if (worn == null || worn.Length == 0 || (worn[0] & (NoMask | Only | Parts.All)) == 0) return null; string g = Gowns.Of(cls, worn); if ((worn[0] & (NoMask | Only)) != 0 && g.IndexOf('|') >= 0) g += (worn[0] & Only) != 0 ? "~m" : "~h"; return Parts.Into(g, worn[0]); }
    }
}
