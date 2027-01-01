// Costumes, and the parts of an outfit that can be left off.
//
// A costume is a class outfit that lies over the armour: one sees it instead, and the armour below keeps all its numbers. Any class outfit may be one as long as every piece of it is one's own
// (worn, in the bag or in the bank: Bag.Owns). BagS.cs says which (1 up: worn, below 0: chosen but switched off), BagS.ch which parts of it are off, BagS.ah which parts of the armour
// are off beyond what BagS.hd (the pieces) and BagS.mk (the mask) say already.
//
// Which parts are off travels in the code of the headgear, behind the place, where Gear has nothing (Parts.All; the server lets 24 bits through): so it goes with the look to the other players
// and a change of it is seen like any other change of clothes. In the name of the outfit it stands behind a ^: "steel^6|steel" is the steel armour without gloves and boots.
using System;
using System.Collections.Generic;
using UnityEngine;

namespace SpireTest
{
    public static class Costume
    {
        /// the class outfit that is worn as a costume, or -1. With one hero for all weapons it may be that of another one: Open (WieldCore.Suit)
        public static void Open(ref string cls, ref int set) { WieldCore.OpenSuit(ref cls, ref set); }
        public static int On(string cls, BagS b) { int s = b == null ? -1 : b.cs - 1; return s >= 0 && Own(cls, b, s) ? s : -1; }
        /// the same as Bag.Owns, for any bag. Asked in every picture, so it makes nothing
        public static bool Own(string cls, BagS b, int set)
        {
            Open(ref cls, ref set); if (b == null || b.w == null || set < 0 || set >= MD.Wear(cls).sets.Length) return false; bool any = false;
            for (int s = 0; s < 6; s++) { if (!Gear.Has(cls, set, s)) continue; any = true; if (Mine(cls, b, Gear.Code(s, set)) == 0) return false; } return any;
        }
        // the very piece one owns, with its old dye, or 0
        static int Mine(string cls, BagS b, int c) { c = Wield.Tag(cls, c); int s = Gear.Place(c); if (Gear.Same(b.w[s], c)) return b.w[s]; int v = In(b.e, c); if (v == 0) v = In(b.c, c); return v != 0 ? v : Bank.Holds(cls, c) ? c : 0; } // WEAPON
        static int In(int[] L, int c) { if (L != null) for (int i = 0; i < L.Length; i++) if (Gear.Same(L[i], c)) return L[i]; return 0; }

        /// what is seen of a hero: his costume, or else his armour, without the parts that are switched off
        public static int[] Of(string cls, BagS b, bool fem)
        {
            int set = On(cls, b); if (set >= 0) { Open(ref cls, ref set); var q = Suit.Set(cls, set); for (int i = 0; i < 6; i++) if (q[i] != 0) q[i] = Gear.Plain(Mine(cls, b, q[i])); if (b.ca != 0) Armed(cls, b, set, q); Head(cls, q, (b.ch & 1) == 0, (b.ch & 2) == 0, fem); Parts.Off(q, b.ch >> 2); return q; }
            // every piece shows its own set (Mix.cs). Chest and legs cannot be hidden
            var w = Gear.Plain(b.w); /* nobody sees how fine it is */ var o = new int[6]; for (int i = 0; i < 6; i++) o[i] = i != 1 && i != 3 && (b.hd >> i & 1) == 1 ? 0 : w[i]; int lead = o[1], off = b.ah; if (w[0] != 0 && Masks.Has(cls, w[0], fem)) { o[0] = w[0]; Head(cls, o, (b.hd & 1) == 0, b.mk == 0, fem); }
            // a piece that is hidden or not worn at all is not to be seen, if the set on the chest has such a piece
            for (int p = 0; p < 3; p++) if (lead != 0 && o[Parts.Place[p]] == 0 && Piece(cls, lead, Parts.Place[p])) off |= 1 << p; Parts.Off(o, off); return o;
        }
        // the parts of the costume where he would rather see his armour. Each piece shows its own set (Mix.cs)
        static void Armed(string cls, BagS b, int set, int[] q)
        {
            bool chest = Arm(b, Chest); for (int i = 0; i < Name.Length; i++) if (Arm(b, i)) q[At[i]] = Gear.Plain(b.w[At[i]]); if (!chest) return;
            // what the costume has no piece for comes from the set on the chest, and there lies the armour now: so the costume is named for it. No headgear at all: then no hood of the armour either
            for (int p = 2; p < 6; p++) if (p != 3 && q[p] == 0) q[p] = Gear.Code(p, set); if (q[0] == 0) q[0] = Crowned(cls, set) ? Gear.Code(0, set) : Parts.None | Parts.Bald;
        }
        static bool Crowned(string cls, int set) { string body, head; Dyes.Seen(cls, Suit.Set(cls, set), out body, out head); return head != ""; }
        static bool Arm(BagS b, int i) { return At[i] >= 0 && (b.ca >> i & 1) == 1 && b.w[At[i]] != 0; }

        // ---- the page, while a costume is on: each part is left out, or shows the armour, or the costume ----
        public const int None = 0, Armour = 1, Dress = 2, Chest = 7, Legs = 8; /// the place of each part among the pieces of armour, -1: it belongs to the chest or to the headpiece
        static readonly int[] At = { 0, -1, 5, 2, 4, -1, -1, 1, 3 };
        /// which of the three there are for this part: bit 0 nothing, bit 1 the armour, bit 2 the costume. Mask, belt and collar go with the piece they are on: there bit 2 only says that they are seen
        public static int Can(string cls, BagS b, bool fem, int i)
        {
            int set = On(cls, b); if (set < 0) return 0; Open(ref cls, ref set); if (i >= Chest) return b.w[At[i]] != 0 ? 6 : 4; var q = Suit.Set(cls, set);
            if (i == 1) { int c = Arm(b, 0) ? Gear.Plain(b.w[0]) : q[0]; return c != 0 && Masks.Has(cls, c, fem) ? 5 : 0; }
            if (i == 0) return (b.w[0] != 0 ? 3 : 0) | (Crowned(cls, set) ? 5 : 0);
            string own = Gowns.One(cls, Gear.Code(1, set)); if (At[i] < 0) return Parts.Can(Arm(b, Chest) ? Gowns.One(cls, Gear.Plain(b.w[1])) : own, fem, i - 2) ? 5 : 0;
            int o = Parts.Can(own, fem, i - 2) ? 5 : 0; if (b.w[At[i]] != 0) { o |= 2; if (Parts.Can(Gowns.One(cls, Gear.Plain(b.w[At[i]])), fem, i - 2)) o |= 1; } return o;
        }
        public static int State(BagS b, int i, int can) { if (i < Chest && (b.ch >> i & 1) == 1) return None; if (Arm(b, i)) return Armour; return (can & 4) != 0 ? Dress : None; }
        public static void Pick(BagS b, int i, int to) { int m = 1 << i; if (to == None) { b.ch |= m; return; } b.ch &= ~m; if (to == Armour) b.ca |= m; else b.ca &= ~m; }

        static bool Piece(string cls, int lead, int place) { Wield.Open(ref cls, ref lead); int k = Gear.Kind(lead); return k > 19 || Gear.Has(cls, k, place); } // WEAPON
        static void Head(string cls, int[] o, bool hood, bool mask, bool fem) { int c = o[0]; if (c != 0 && Masks.Has(cls, c, fem)) { if (hood && mask) return; if (hood || mask) { o[0] = c | (hood ? Masks.NoMask : Masks.Only); return; } } else if (hood) return; o[0] = Parts.None | Parts.Bald; }

        // ---- the switches of the page ----
        /// 0 headpiece, 1 mask, 2 up: the parts. Is there such a thing on what is seen now?
        public static bool Has(string cls, BagS b, bool fem, int i)
        {
            int set = On(cls, b); int[] w; if (set >= 0) { Open(ref cls, ref set); w = Suit.Set(cls, set); } else { w = new int[6]; Array.Copy(Gear.Plain(b.w), w, 6); }
            if (i == 1) return w[0] != 0 && Masks.Has(cls, w[0], fem); string body, head; Dyes.Seen(cls, w, out body, out head); if (i == 0) return head != ""; if (body == "" || !Parts.Can(body, fem, i - 2)) return false; if (set >= 0 || i > 4) return true; int s = Parts.Place[i - 2]; return w[s] != 0 || w[1] != 0 && !Piece(cls, w[1], s);
        }
        public static bool Shown(string cls, BagS b, int i) { if (On(cls, b) >= 0) return (b.ch >> i & 1) == 0; if (i == 0) return (b.hd & 1) == 0; if (i == 1) return b.mk == 0; int p = i - 2; return (b.ah >> p & 1) == 0 && !(p < 3 && b.w[Parts.Place[p]] != 0 && (b.hd >> Parts.Place[p] & 1) == 1); }
        public static void Turn(string cls, BagS b, int i)
        {
            if (On(cls, b) >= 0) { b.ch ^= 1 << i; return; } if (i == 0) { b.hd ^= 1; return; } if (i == 1) { b.mk = b.mk == 0 ? 1 : 0; return; }
            int p = i - 2; bool shown = Shown(cls, b, i); b.ah &= ~(1 << p); if (p < 3 && b.w[Parts.Place[p]] != 0) { int m = 1 << Parts.Place[p]; b.hd = shown ? b.hd | m : b.hd & ~m; } else if (shown) b.ah |= 1 << p;
        }
        public static readonly string[] Name = { "Headpiece", "Mask", "Cape", "Gloves", "Boots", "Belt", "Collar", "Chest", "Legs" };
    }

    // An outfit without some of its parts. Dyes.Seat has written on every triangle where it belongs; here those of a part are left out, and the skin that only this part had covered is shown again.
    public static class Parts
    {
        /// how many there are: cape, gloves, boots, belt, collar. Place: the piece of armour that goes with each of the first three
        public const int Count = 5; public static readonly int[] Place = { 5, 2, 4 }; static readonly int[] Seat = { 5, 7, 6, 8, 9 };
        const int At = 14; /// no headgear at all, although a code stands there; and: the hood that is sewn to the outfit is down too
        public const int None = 1 << 13 | 1 << 22, Bald = 1 << 19, All = 63 << At | 1 << 22;
        public static bool Headless(int code) { return code == 0 || (code & 1 << 22) != 0; }
        public static void Off(int[] w, int off) { off &= (1 << Count) - 1; if (off == 0) return; if (w[0] == 0) w[0] = None; w[0] |= off << At; }
        /// the name of the outfit with what is off. code: that of the headgear
        public static string Into(string gown, int code) { if ((code & All) == 0) return gown; int bar = gown.IndexOf('|'); string body = bar < 0 ? gown : gown.Substring(0, bar), head = bar < 0 || (code & Bald) != 0 ? "" : gown.Substring(bar); int off = code >> At & (1 << Count) - 1; return (off != 0 && body != "" ? body + "^" + off : body) + head; }

        static readonly Dictionary<WearData, WearData[]> all = new Dictionary<WearData, WearData[]>(); static readonly Dictionary<WearData, Under> under = new Dictionary<WearData, Under>(); class Under { public int can; public sbyte[] own; /* for every point of the skin that is covered: which part lies nearest to it, -1: something that stays */ public sbyte[] part; /* the part every corner belongs to */ }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void Begin() { all.Clear(); under.Clear(); } public static void Drop(WearData d) { all.Remove(d); under.Remove(d); }
        /// "steel^6": called by WearData.Get. cut: where the ^ is
        public static WearData Get(string id, int cut, bool fem)
        {
            int off; int.TryParse(id.Substring(cut + 1), out off); var d = WearData.Get(id.Substring(0, cut), fem); if (d == null || off <= 0 || off >= 1 << Count) return d; off &= Can(d, People.Body(fem)); if (off == 0) return d; WearData[] l; if (!all.TryGetValue(d, out l)) { if (all.Count > 30) all.Clear(); all[d] = l = new WearData[1 << Count]; }
            if (l[off] == null) try { l[off] = Less(d, off, People.Body(fem)); } catch (Exception e) { Debug.LogException(e); l[off] = d; } return l[off];
        }
        public static bool Can(string id, bool fem, int part) { var d = WearData.Get(id, fem); return d != null && (Can(d, People.Body(fem)) >> part & 1) == 1; }
        // a part can come off if it is there and leaves no hole where the outfit ought to cover somebody
        static int Can(WearData d, BodyData b) { return Look(d, b).can; }
        static Under Look(WearData d, BodyData b)
        {
            Under u; if (under.TryGetValue(d, out u)) return u; u = new Under(); var part = new sbyte[d.n]; for (int i = 0; i < d.n; i++) part[i] = (sbyte)Of(d, i); With(d, part); u.part = part; var many = new int[Count]; var P = new List<Vector3>(d.tri.Length / 2); var O = new List<sbyte>(d.tri.Length / 2); var had = new bool[d.n];
            Action<int, int, int> tri = (x, y, z) => { sbyte p = part[x]; if (p >= 0) many[p]++; Vector3 a = d.P[d.weld[x]], c = d.P[d.weld[y]], e = d.P[d.weld[z]]; if (!had[x]) { had[x] = true; P.Add(a); O.Add(p); } if (!had[y]) { had[y] = true; P.Add(c); O.Add(p); } if (!had[z]) { had[z] = true; P.Add(e); O.Add(p); } if ((a - c).sqrMagnitude > .0004f || (a - e).sqrMagnitude > .0004f) { P.Add((a + c + e) / 3); O.Add(p); } };
            for (int i = 0; i < d.still.Length; i += 3) tri(d.still[i], d.still[i + 1], d.still[i + 2]); if (d.net != null) for (int i = 0; i < d.free.Length; i += 3) tri(d.corner[d.free[i]], d.corner[d.free[i + 1]], d.corner[d.free[i + 2]]);
            var near = new Near(P, O); u.own = new sbyte[d.hid.Length]; var bad = new int[Count]; for (int i = 0; i < u.own.Length; i++) { u.own[i] = -1; if (!d.hid[i]) continue; var q = b.rest[i]; int k = near.Of(q, .09f, -2); if (k < 0 || O[k] < 0) continue; if (Free(b.names[b.W[i].boneIndex0], q.y, O[k])) u.own[i] = O[k]; else if (near.Of(q, .022f, O[k]) < 0) bad[O[k]]++; /* nothing else lies close beneath it: a hole */ }
            for (int p = 0; p < Count; p++) if (many[p] >= 40 && bad[p] < 25) u.can |= 1 << p; if (under.Count > 60) under.Clear(); return under[d] = u;
        }
        static int Of(WearData d, int v) { return Array.IndexOf(Seat, (int)(d.uv[v].z + .5f) / 32); } public static sbyte Seated(WearData d, int v) { return (sbyte)Of(d, v); }

        static WearData Less(WearData d, int off, BodyData b)
        {
            var o = d.Copy(); var look = Look(d, b); var part = look.part; Func<int, bool> on = v => { int p = part[v]; return p < 0 || (off >> p & 1) == 0; }; var A = new List<int>(d.still.Length); for (int i = 0; i < d.still.Length; i += 3) if (on(d.still[i])) { A.Add(d.still[i]); A.Add(d.still[i + 1]); A.Add(d.still[i + 2]); } o.still = A.ToArray();
            if (d.net != null)
            {   // the corners of the cloth are numbered anew, so that nothing is worked out for what is not there
                var at = new int[d.corner.Length]; for (int i = 0; i < at.Length; i++) at[i] = -1; var B = new List<int>(d.free.Length); var C = new List<int>(); var W = new List<int>(); var G = new List<int>(); var g = new Dictionary<int, int>();
                for (int i = 0; i < d.free.Length; i += 3) { if (!on(d.corner[d.free[i]])) continue; for (int k = 0; k < 3; k++) { int v = d.free[i + k]; if (at[v] < 0) { at[v] = C.Count; C.Add(d.corner[v]); W.Add(d.own[v]); int q; if (!g.TryGetValue(d.group[v], out q)) g[d.group[v]] = q = g.Count; G.Add(q); } B.Add(at[v]); } }
                o.free = B.ToArray(); o.corner = C.ToArray(); o.own = W.ToArray(); o.group = G.ToArray(); o.groups = g.Count; if (B.Count == 0) o.net = null;
            }
            // the skin that only these parts had covered comes out
            var own = look.own; var hid = (bool[])d.hid.Clone(); bool any = false; for (int i = 0; i < hid.Length; i++) if (own[i] >= 0 && (off >> own[i] & 1) == 1) { hid[i] = false; any = true; } if (any) for (int s = 0; s < 4; s++) if ((off >> (s < 2 ? 1 : 2) & 1) == 1) Hem(o, b, s, part, hid); if (any)
            {
                o.hid = hid;
                var S = new List<int>(b.tris.Length); for (int i = 0; i < b.tris.Length; i += 3) { int x = b.tris[i], y = b.tris[i + 1], z = b.tris[i + 2]; if (hid[x] && hid[y] && hid[z]) continue; S.Add(x); S.Add(y); S.Add(z); } o.skin = S.ToArray();
            }
            return o;
        }

        // buckles, pouches and teeth that hang on a part go with it, or they would float in the air
        public static void With(WearData d, sbyte[] part)
        {
            var up = new int[d.nw]; for (int i = 0; i < up.Length; i++) up[i] = i; Func<int, int> of = v => { while (up[v] != v) v = up[v] = up[up[v]]; return v; }; var T = new List<int>(d.still); if (d.net != null) foreach (int i in d.free) T.Add(d.corner[i]); for (int i = 0; i < T.Count; i += 3) { int a = of(d.weld[T[i]]); up[of(d.weld[T[i + 1]])] = a; up[of(d.weld[T[i + 2]])] = a; }
            var seen = new bool[d.nw]; var how = new sbyte[d.nw]; var size = new int[d.nw]; foreach (int v in T) { int w = d.weld[v]; if (seen[w]) continue; seen[w] = true; how[w] = part[v]; size[of(w)]++; } const int Big = 900; var P = new List<Vector3>(); var O = new List<sbyte>(); for (int w = 0; w < d.nw; w++) if (seen[w] && size[of(w)] >= Big) { P.Add(d.P[w]); O.Add(how[w]); } if (P.Count == 0) return; var near = new Near(P, O);
            var votes = new Dictionary<int, int[]>(); for (int w = 0; w < d.nw; w++) { int c = of(w); if (!seen[w] || size[c] >= Big || how[w] >= 0) continue; int k = near.Of(d.P[w], .04f, -2); int[] n; if (!votes.TryGetValue(c, out n)) votes[c] = n = new int[Count + 1]; n[k < 0 || O[k] < 0 ? Count : O[k]]++; }
            var to = new Dictionary<int, sbyte>(); foreach (var q in votes) { int all = 0; foreach (int n in q.Value) all += n; for (int p = 0; p < Count; p++) if (q.Value[p] > all * .6f) to[q.Key] = (sbyte)p; } if (to.Count > 0) for (int v = 0; v < d.n; v++) { sbyte p; if (part[v] < 0 && to.TryGetValue(of(d.weld[v]), out p)) part[v] = p; }
        }

        // sleeves and trousers were never sewn to an end beneath gloves and boots. There they get a straight hem, at the height down to which they reach all the way round. s: left arm, right arm, left leg, right leg
        static readonly string[,] Limb = { { "LeftLowerArm", "LeftHand" }, { "RightLowerArm", "RightHand" }, { "LeftLowerLeg", "LeftFoot" }, { "RightLowerLeg", "RightFoot" } };
        static void Hem(WearData o, BodyData b, int s, sbyte[] part, bool[] hid)
        {
            int ja = b.Bone(Limb[s, 0]), jb = b.Bone(Limb[s, 1]); if (ja < 0 || jb < 0) return; Vector3 A = b.J[ja], ax = b.J[jb] - A; float len = ax.magnitude; ax /= len; float wide = s < 2 ? .075f : .17f, begin = s < 2 ? -.02f : -.03f; const float Bin = .01f; const int Way = 16; Vector3 e1 = Vector3.Cross(ax, Mathf.Abs(ax.z) < .8f ? new Vector3(0, 0, 1) : new Vector3(1, 0, 0)).normalized, e2 = Vector3.Cross(ax, e1);
            int bins = (int)((len + .03f - begin) / Bin) + 1; var full = new int[bins]; Func<int, float> far = v => Vector3.Dot(o.P[o.weld[v]] - A, ax); Func<int, bool> at = v => { var q = o.P[o.weld[v]] - A; return (q - ax * Vector3.Dot(q, ax)).sqrMagnitude < wide * wide && (s < 2 || A.x * o.P[o.weld[v]].x > 0 && (int)(o.uv[v].z + .5f) / 32 == 3); }; Func<int, bool> mine = i => part[o.still[i]] < 0 && at(o.still[i]) && at(o.still[i + 1]) && at(o.still[i + 2]);
            for (int i = 0; i < o.still.Length; i += 3)
            {
                if (!mine(i)) continue; Vector3 p = o.P[o.weld[o.still[i]]] - A, q = o.P[o.weld[o.still[i + 1]]] - A, r = o.P[o.weld[o.still[i + 2]]] - A; for (int k = 0; k < 7; k++) { var m = k == 0 ? p : k == 1 ? q : k == 2 ? r : k == 3 ? (p + q) / 2 : k == 4 ? (q + r) / 2 : k == 5 ? (r + p) / 2 : (p + q + r) / 3; int n = (int)Mathf.Floor((Vector3.Dot(m, ax) - begin) / Bin); if (n < 0 || n >= bins) continue; int w = (int)((Mathf.Atan2(Vector3.Dot(m, e2), Vector3.Dot(m, e1)) / (2 * Mathf.PI) + 1) * Way) % Way; full[n] |= 1 << w; }
            }
            int cut = 0; for (; cut < bins; cut++) { int m = full[cut] | (cut + 1 < bins ? full[cut + 1] : 0), n = 0; for (int k = 0; k < Way; k++) n += m >> k & 1; if (n < Way - 1) break; } if (cut >= bins) return; float to = begin + cut * Bin; var L = new List<int>(o.still.Length); Vector3[] P = null; int gone = 0;
            for (int i = 0; i < o.still.Length; i += 3)
            {
                if (mine(i)) { int past = 0; for (int k = 0; k < 3; k++) if (far(o.still[i + k]) > to) past++; if (past == 3) { gone++; continue; } } L.Add(o.still[i]); L.Add(o.still[i + 1]); L.Add(o.still[i + 2]);
            }
            if (gone > 0) { var moved = new List<int>(); for (int i = 0; i < L.Count; i += 3) if (part[L[i]] < 0 && at(L[i]) && at(L[i + 1]) && at(L[i + 2])) for (int k = 0; k < 3; k++) if (far(L[i + k]) > to) moved.Add(o.weld[L[i + k]]); if (moved.Count > 0) { P = (Vector3[])o.P.Clone(); foreach (int w in moved) { float t = Vector3.Dot(P[w] - A, ax) - to; if (t > 0) P[w] -= ax * t; } o.P = P; } o.still = L.ToArray(); }
            for (int i = 0; i < hid.Length; i++) if (hid[i]) { var q = b.rest[i] - A; float t = Vector3.Dot(q, ax); if (t > to - .012f && t < len + .30f && (q - ax * t).sqrMagnitude < .14f * .14f && b.names[b.W[i].boneIndex0].StartsWith(s % 2 == 0 ? "Left" : "Right", StringComparison.Ordinal)) hid[i] = false; }
        }

        // where bare skin may be seen for each of the parts: arms and hands, feet and lower legs, the neck
        static bool Free(string bone, float y, int part)
        {
            bool side = bone.StartsWith("Left", StringComparison.Ordinal) || bone.StartsWith("Right", StringComparison.Ordinal), leg = bone.Contains("Leg") || bone.Contains("Foot") || bone.Contains("Toe"), shoulder = bone.EndsWith("Shoulder", StringComparison.Ordinal);
            if (part == 1 && side && !leg && !shoulder && !bone.EndsWith("Eye", StringComparison.Ordinal)) return true; if (part == 2 && leg && y < .72f) return true; if (part == 4 && (bone == "Neck" || bone == "Head" || y > 1.42f)) return true; return false;
        }

        // the nearest of many points, by boxes of two and a half centimetres
        public class Near
        {
            const float Box = .025f; readonly Vector3 low; readonly int nx, ny, nz; readonly int[] from, list; readonly List<Vector3> P; readonly List<sbyte> O; int I(float v, float l, int n) { int i = (int)Mathf.Floor((v - l) / Box); return i < 0 ? 0 : i >= n ? n - 1 : i; }
            public Near(List<Vector3> P, List<sbyte> O)
            {
                this.P = P; this.O = O; low = new Vector3(9, 9, 9); var high = -low; foreach (var p in P) { low = Vector3.Min(low, p); high = Vector3.Max(high, p); } nx = (int)((high.x - low.x) / Box) + 1; ny = (int)((high.y - low.y) / Box) + 1; nz = (int)((high.z - low.z) / Box) + 1; if (P.Count == 0) nx = ny = nz = 1;
                from = new int[nx * ny * nz + 1]; var c = new int[P.Count]; for (int i = 0; i < c.Length; i++) { c[i] = (I(P[i].x, low.x, nx) * ny + I(P[i].y, low.y, ny)) * nz + I(P[i].z, low.z, nz); from[c[i] + 1]++; } for (int i = 1; i < from.Length; i++) from[i] += from[i - 1]; list = new int[c.Length]; var at = (int[])from.Clone(); for (int i = 0; i < c.Length; i++) list[at[c[i]]++] = i;
            }
            /// which one it is, or -1 when none is within far. but: a part that does not count
            public int Of(Vector3 p, float far, int but)
            {
                int best = -1; float d = far * far; int x = (int)Mathf.Floor((p.x - low.x) / Box), y = (int)Mathf.Floor((p.y - low.y) / Box), z = (int)Mathf.Floor((p.z - low.z) / Box), R = (int)(far / Box) + 1; for (int r = 0; r <= R; r++)
                {
                    if (r > 0 && d <= (r - 1) * Box * ((r - 1) * Box)) break; for (int a = Math.Max(0, x - r); a <= x + r && a < nx; a++) for (int b = Math.Max(0, y - r); b <= y + r && b < ny; b++)
                    {
                        bool shell = a == x - r || a == x + r || b == y - r || b == y + r; for (int c = z - r; c <= z + r; c += shell || r == 0 ? 1 : 2 * r) { if (c < 0 || c >= nz) continue; int k = (a * ny + b) * nz + c; for (int j = from[k]; j < from[k + 1]; j++) { if (O[list[j]] == but) continue; var q = P[list[j]]; float ex = q.x - p.x, ey = q.y - p.y, ez = q.z - p.z, m = ex * ex + ey * ey + ez * ez; if (m < d) { d = m; best = list[j]; } } }
                    }
                }
                return best;
            }
        }
    }
}
