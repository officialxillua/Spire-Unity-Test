// Pieces of different sets on one person: the breastplate of one, the trousers of another, the gloves, boots and the cape of others again.
//
// Such a mix is an outfit like any other (WearData), put together once and kept: Dyes.Seat has written on every triangle where it belongs, so each piece of armour gives its own triangles and leaves the rest at home.
// Its name lists the sets: "steel+wool,,tide," is the steel breastplate with woollen trousers, the gloves of the steel armour, the boots of the tide and no other cape than that of the steel ("chest+legs,hands,feet,back";
// nothing there: the same set as the chest). "under" stands for nothing worn. Whoever wears one whole set gets no mix and is dressed as ever.
//
// Where two pieces meet, one goes over the other: gloves over sleeves and boots over trousers, unless these are the wider ones, the coat over the trousers, the skirt of the legs over the hem of a shirt, the cape over all.
// What lies deep beneath is left out, what lies beneath the rim is drawn in. Where the one set had its trousers hidden in high boots and the new boots are low, the trousers go on down in their own cloth.
using System;
using System.Collections.Generic;
using UnityEngine;

namespace SpireTest
{
    public static class Mix
    {
        public const char Plus = '+'; /// the pieces of a triangle: the first five in the order of the name. Skirt: what hangs from the waist
        public const int Chest = 0, Legs = 1, Hands = 2, Feet = 3, Back = 4, Skirt = 5;
        /// where the dyes of each piece stand in Rig.Outfit (Dyes.cs), and how long that is
        public static readonly int[] Dye = { 6, 12, 15, 18, 21 }; public const int Long = 24;
        /// the place in the bag for each of them
        public static readonly int[] Place = { 1, 3, 2, 4, 5 };

        // ---- the name ----
        public static string Name(string chest, string legs, string hands, string feet, string back)
        {
            Func<string, string> q = s => string.IsNullOrEmpty(s) || s == chest ? "" : s; legs = q(legs); hands = q(hands); feet = q(feet); back = q(back); return legs == "" && hands == "" && feet == "" && back == "" ? chest : chest + Plus + legs + "," + hands + "," + feet + "," + back;
        }
        public static bool Is(string id) { return id != null && id.IndexOf(Plus) >= 0; }
        /// the five sets of a name, with ^ or without
        public static string[] Of(string id)
        {
            var o = new string[5]; int cut = id.IndexOf('^'); if (cut >= 0) id = id.Substring(0, cut); int p = id.IndexOf(Plus); string first = p < 0 ? id : id.Substring(0, p); o[0] = first; var q = p < 0 ? null : id.Substring(p + 1).Split(','); for (int i = 1; i < 5; i++) o[i] = q == null || i > q.Length || q[i - 1] == "" ? first : q[i - 1]; return o;
        }
        public static string First(string id) { int p = id.IndexOf(Plus); if (p < 0) p = id.IndexOf('^'); return p < 0 ? id : id.Substring(0, p); }
        /// is something of this set in it?
        public static bool Holds(string id, string set) { return id == set || Is(id) && Array.IndexOf(Of(id), set) >= 0; }

        // ---- kept as long as they are worn now and then ----
        static readonly Dictionary<string, WearData> all = new Dictionary<string, WearData>(); static readonly List<string> order = new List<string>(); const int Most = 6;
        static readonly Dictionary<string, System.Threading.Tasks.Task<WearData>> early = new Dictionary<string, System.Threading.Tasks.Task<WearData>>();
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void Begin() { Forget(); }
        public static void Forget() { all.Clear(); order.Clear(); early.Clear(); lock (gate) bares.Clear(); flesh[0] = flesh[1] = null; }
        static WearData Keep(string k, WearData d) { all[k] = d; order.Remove(k); order.Add(k); if (order.Count > Most) { WearData old; if (all.TryGetValue(order[0], out old) && old != null && old.from != null) { Weave.Drop(old); Parts.Drop(old); } all.Remove(order[0]); order.RemoveAt(0); } return d; }
        /// called by WearData.Get
        public static WearData Get(string id, bool fem)
        {
            string k = id + (fem ? "_f" : "_m"); WearData d; if (all.TryGetValue(k, out d)) { if (order[order.Count - 1] != k) { order.Remove(k); order.Add(k); } return d; } System.Threading.Tasks.Task<WearData> t; if (early.TryGetValue(k, out t)) { early.Remove(k); try { d = t.Result; } catch (Exception e) { Debug.LogException(e); } if (d != null) return Keep(k, d); }
            var s = Sets(id, fem); try { d = s == null ? null : Make(id, s, People.Body(fem)); } catch (Exception e) { Debug.LogException(e); } return Keep(k, d ?? WearData.Get(Lead(id), fem));
        }
        static string Lead(string id) { var q = Of(id); return q[0] == "under" && q[1] != "under" ? q[1] : q[0]; }
        static WearData[] Sets(string id, bool fem) { var q = Of(id); var s = new WearData[5]; for (int i = 0; i < 5; i++) s[i] = WearData.Get(q[i], fem); return s[0] == null || s[1] == null ? null : s; }
        /// ahead of time, beside the game (WearData.Warm). True: ready
        public static bool Warm(string id, bool fem)
        {
            string k = id + (fem ? "_f" : "_m"); if (all.ContainsKey(k)) return true; System.Threading.Tasks.Task<WearData> t; if (early.TryGetValue(k, out t)) return t.IsCompleted; bool ok = true; foreach (var q in Of(id)) ok &= WearData.Warm(q, fem); if (!ok) return false;
            var s = Sets(id, fem); if (s == null) return true; var b = People.Body(fem); Of(b); if (early.Count > 20) early.Clear(); early[k] = System.Threading.Tasks.Task.Run(() => Make(id, s, b)); return false;
        }

        // ---- what a set is made of ----
        public class Share { public sbyte[] piece; /* for every corner */ public sbyte[] tri; /* for every triangle: the still ones, then those of the cloth */ public int[] many = new int[6]; /* triangles */ public sbyte[] own; /* for every point of the skin it covers: which piece does it */ public float[] far; /* and how far off that lies */ public bool robe; public int[] hung; /* for every triangle of the cloth: the hanging piece it is part of, with its lining and its trimmings */ }
        static readonly object gate = new object();
        /// has this set such a piece at all? (Chest to Back)
        public static bool Has(string id, bool fem, int piece) { var d = WearData.Get(id, fem); return d != null && Cut(d, People.Body(fem)).many[piece] >= 60; }
        /// a robe or a long coat: the trousers of another set lie beneath it and their skirts stay at home
        public static bool Robe(string id, bool fem) { var d = WearData.Get(id, fem); return d != null && Cut(d, People.Body(fem)).robe; }
        static float Waist(BodyData b) { return b.J[b.Bone("Spine")].y; }
        static Share Cut(WearData d, BodyData b)
        {
            Share u = d.share; if (u != null) return u; u = new Share(); int n = d.n; var part = new sbyte[n]; for (int i = 0; i < n; i++) part[i] = Parts.Seated(d, i); var alone = (sbyte[])part.Clone(); Parts.With(d, alone);
            var T = Worn(d); u.tri = new sbyte[T.Length / 3]; var up = new int[d.nw]; for (int i = 0; i < up.Length; i++) up[i] = i; Func<int, int> of = v => { while (up[v] != v) v = up[v] = up[up[v]]; return v; }; for (int i = 0; i < T.Length; i += 3) { int a = of(d.weld[T[i]]); up[of(d.weld[T[i + 1]])] = a; up[of(d.weld[T[i + 2]])] = a; }
            var hi = new float[d.nw]; var lo = new float[d.nw]; var sum = new float[d.nw]; var cn = new int[d.nw]; for (int i = 0; i < hi.Length; i++) { hi[i] = -9; lo[i] = 9; } foreach (int v in T) { int c = of(d.weld[v]); float y = d.P[d.weld[v]].y; hi[c] = Mathf.Max(hi[c], y); lo[c] = Mathf.Min(lo[c], y); sum[c] += y; cn[c]++; }
            float w = Waist(b), belt = w - .085f; bool hem; { /* what hangs from the waist but ends at the hips is the hem of a jacket, no skirt */ float at = b.J[b.Bone("LeftUpperLeg")].y - .17f; int a = 0, all = 0; foreach (int v in T) { int c = of(d.weld[v]); if (Seat(d, v) != 4 || hi[c] > w + .10f) continue; all++; if (lo[c] > at) a++; } hem = a * 2 > all; }
            u.piece = new sbyte[n]; bool boots = false; int nb = 0; foreach (int v in T) if (Seat(d, v) == 6) nb++; boots = nb >= 180;
            for (int i = 0; i < n; i++)
            {
                int s = Seat(d, i), p = Chest; if (alone[i] >= 0 && part[i] < 0) p = alone[i] == 0 ? Back : alone[i] == 1 ? Hands : alone[i] == 2 ? Feet : Chest; else if (s == 5) p = Back; else if (s == 7) p = Hands; else if (s == 6) p = Feet; else if (s == 3) { int c = of(d.weld[i]); float y = d.P[d.weld[i]].y; p = Legs; if (hi[c] > w + .10f) /* a suit in one piece is cut at the belt, a strap with its bag goes with the chest */ p = (lo[c] < .75f ? y : sum[c] / cn[c]) > belt ? Chest : Legs; if (p == Legs && !boots && y < .30f && d.id != "under") p = Feet; } else if (s == 4) p = hem || hi[of(d.weld[i])] > w + .10f ? Chest : Skirt; u.piece[i] = (sbyte)p;
            }
            for (int i = 0; i < T.Length; i += 3) u.tri[i / 3] = u.piece[T[i]] == Chest && Seat(d, T[i]) == 3 && (u.piece[T[i + 1]] != Chest || u.piece[T[i + 2]] != Chest) ? (sbyte)Legs : u.piece[T[i]];
            // what hangs is one piece of cloth, and one net carries it: it goes with one part of the set, all of it. Cut through, it would lose its edges, and the net that is found for the rest would be nonsense
            if (d.net != null)
            {
                int[] own; u.hung = Hung(d, out own); int s0 = d.still.Length / 3; Func<int[], Dictionary<int, int[]>> votes = id => { var o = new Dictionary<int, int[]>(); for (int i = 0; i < id.Length; i++) { int[] q; if (!o.TryGetValue(id[i], out q)) o[id[i]] = q = new int[7]; q[u.tri[s0 + i]]++; q[6]++; } return o; }; Func<int[], int> first = q => { int m = 0; for (int k = 1; k < 6; k++) if (q[k] > q[m]) m = k; return m; };
                // a sheet that plainly belongs to one part goes with that part, also where its net hangs together with others
                var all = votes(u.hung); var each = votes(own); for (int i = 0; i < u.hung.Length; i++) { var q = each[own[i]]; int m = first(q); if (q[m] < q[6] * .8f) m = first(all[u.hung[i]]); u.tri[s0 + i] = (sbyte)m; }
            }
            foreach (sbyte q in u.tri) u.many[q]++;
            // which piece covers the skin
            var P = new List<Vector3>(T.Length / 2); var O = new List<sbyte>(T.Length / 2); var had = new bool[n]; for (int i = 0; i < T.Length; i += 3) { sbyte p = u.tri[i / 3]; Vector3 x = d.P[d.weld[T[i]]], y = d.P[d.weld[T[i + 1]]], z = d.P[d.weld[T[i + 2]]]; for (int k = 0; k < 3; k++) { int v = T[i + k]; if (had[v]) continue; had[v] = true; if (v % 3 != 0) continue; P.Add(d.P[d.weld[v]]); O.Add(p); } if ((x - y).sqrMagnitude > .0004f || (x - z).sqrMagnitude > .0004f) { P.Add((x + y + z) / 3); O.Add(p); } }
            u.own = new sbyte[d.hid.Length]; u.far = new float[d.hid.Length]; if (P.Count > 0) { var near = new Parts.Near(P, O); for (int i = 0; i < u.own.Length; i++) { u.own[i] = -1; if (!d.hid[i]) continue; var q = b.uv[i].Skin(); int k = near.Of(q, .12f, -2); if (k >= 0) { u.own[i] = O[k]; u.far[i] = (P[k] - q).magnitude; } } } else for (int i = 0; i < u.own.Length; i++) u.own[i] = -1;
            // does something of the chest go all the way round at the height of the thighs?
            { var on = new bool[24]; foreach (int v in T) { int p = u.piece[v]; if (p != Chest && p != Skirt) continue; var q = d.P[d.weld[v]]; if (q.y < .52f || q.y > .60f) continue; on[(int)((Mathf.Atan2(q.x, q.z) / (2 * Mathf.PI) + 1) * 24) % 24] = true; } int m = 0; foreach (bool q in on) if (q) m++; u.robe = m >= 17; }
            return d.share = u;
        }
        // the pieces that hang: what touches, and what the same points of the net carry
        static int[] Hung(WearData d, out int[] sheet)
        {
            var c = d.net; int m = d.corner.Length, G = d.groups; var up = new int[G + c.n]; for (int i = 0; i < up.Length; i++) up[i] = i; Func<int, int> of = v => { while (up[v] != v) v = up[v] = up[up[v]]; return v; };
            for (int i = 0; i < d.free.Length; i += 3) { up[of(d.group[d.free[i + 1]])] = of(d.group[d.free[i]]); up[of(d.group[d.free[i + 2]])] = of(d.group[d.free[i]]); } sheet = new int[d.free.Length / 3]; for (int i = 0; i < sheet.Length; i++) sheet[i] = of(d.group[d.free[i * 3]]);
            for (int i = 0; i < m; i++) { int o = d.own[i]; if (o < 0) continue; int g = of(d.group[i]); for (int k = 0; k < 4; k++) if (c.vw[o * 4 + k] > 25) up[of(G + c.vn[o * 4 + k])] = g = of(g); }
             var o_ = new int[d.free.Length / 3]; for (int i = 0; i < o_.Length; i++) o_[i] = of(d.group[d.free[i * 3]]); return o_;
        }
        static int Seat(WearData d, int v) { return (int)(d.uv[v].z + .5f) / 32; }
        // all triangles that are drawn, by their corners
        static int[] Worn(WearData d) { if (d.net == null) return d.still; var o = new int[d.still.Length + d.free.Length]; Array.Copy(d.still, o, d.still.Length); for (int i = 0; i < d.free.Length; i++) o[d.still.Length + i] = d.corner[d.free[i]]; return o; }
        static Vector3 Skin(this Vector4 q) { return new Vector3(-q.x, q.y, q.z); }

        // of the body only what a patch of cloth may need, in plain arrays: the mix is put together beside the game
        class Flesh { public Vector3[] nor; public int[][] at; public Vector3[][] v; } static readonly Flesh[] flesh = new Flesh[2];
        static Flesh Of(BodyData b)
        {
            int k = b.female ? 0 : 1; if (flesh[k] != null) return flesh[k]; var o = new Flesh { nor = b.nor.ToArray(), at = new int[b.morphs.Length][], v = new Vector3[b.morphs.Length][] }; float top = Waist(b) + .32f; var may = new bool[b.n]; for (int i = 0; i < b.n; i++) { string n = b.names[b.W[i].boneIndex0]; may[i] = n.EndsWith("Arm", StringComparison.Ordinal) || n.Contains("Leg") || b.uv[i].y < top && Mathf.Abs(b.uv[i].x) < .3f; }
            for (int m = 0; m < o.at.Length; m++) { var at = new List<int>(); var v = new List<Vector3>(); for (int i = b.start[m]; i < b.start[m + 1]; i++) if (may[b.mi[i]]) { at.Add(b.mi[i]); v.Add(b.mv[i] * b.morphs[m].s); } o.at[m] = at.ToArray(); o.v[m] = v.ToArray(); } return flesh[k] = o;
        }

        // ---- putting it together ----
        class Work
        {
            public BodyData b; public readonly List<int> weld = new List<int>(), fol = new List<int>(); public readonly List<Vector3> P = new List<Vector3>(), N = new List<Vector3>(); public readonly List<Vector4> uv = new List<Vector4>(); public readonly List<BoneWeight> W = new List<BoneWeight>(); public readonly List<byte> src = new List<byte>(); public readonly List<sbyte> piece = new List<sbyte>(), at = new List<sbyte>(); /* at: the piece of a place */
            public readonly List<int> tri = new List<int>(); public readonly List<bool> hangs = new List<bool>(); public readonly List<int> hung = new List<int>(); /* the hanging piece of every triangle, -1: none */ // hangs: for every triangle, whether it is cloth
            public Vector3 X(int corner) { return P[weld[corner]]; }
        }
        static WearData Make(string id, WearData[] set, BodyData b)
        {
            // the same set twice is one: one paint, one draw
            var slot = new int[5]; for (int i = 0; i < 5; i++) { slot[i] = i; for (int k = 0; k < i; k++) if (set[k] == set[i]) { slot[i] = k; break; } } var cut = new Share[5]; for (int i = 0; i < 5; i++) cut[i] = set[i] == null ? null : Cut(set[i], b);
            Func<int, bool> Bare = p => set[p] == null || set[p].id == "under"; // whose is the skirt
            int skirt = slot[Chest] == slot[Legs] ? Chest : cut[Chest].robe ? Chest : cut[Legs].many[Skirt] >= 60 ? Legs : Chest;
            var w = new Work { b = b }; var from = new List<WearData>(); var slots = new List<int>(); var fols = new List<int>(); var folOf = new List<int>(); // fols: which follower of its net, folOf: of which set
            var where = new int[5][]; for (int s = 0; s < 5; s++)
            {
                if (slot[s] != s || set[s] == null) continue; var d = set[s]; var c = cut[s]; var keep = new bool[6]; for (int p = 0; p < 5; p++) if (slot[p] == s) keep[p] = true; keep[Skirt] = slot[skirt] == s; int me = from.Count; from.Add(d); slots.Add(s); var to = new int[d.n]; for (int i = 0; i < to.Length; i++) to[i] = -1; var tw = new int[d.nw]; for (int i = 0; i < tw.Length; i++) tw[i] = -1;
                Func<int, int, sbyte, int> corner = (v, own, p) => { if (to[v] >= 0) { if (own >= 0) w.fol[to[v]] = own + me * 100000; return to[v]; } int q = d.weld[v]; if (tw[q] < 0) { tw[q] = w.P.Count; w.P.Add(d.P[q]); w.at.Add(p); } w.weld.Add(tw[q]); w.N.Add(d.N[v]); w.uv.Add(d.uv[v]); w.W.Add(d.W[v]); w.src.Add((byte)me); w.piece.Add(p); w.fol.Add(own < 0 ? -1 : own + me * 100000); return to[v] = w.weld.Count - 1; };
                bool girdle = Bare(Chest) && s == slot[Legs]; /* nothing on the chest: then the trousers keep their belt */ for (int i = 0; i < d.still.Length; i += 3) { sbyte p = c.tri[i / 3]; if (girdle && p == Chest && Seat(d, d.still[i]) == 8 && d.P[d.weld[d.still[i]]].y < Waist(b) - .045f) p = Legs; else if (!keep[p]) continue; for (int k = 0; k < 3; k++) w.tri.Add(corner(d.still[i + k], -1, p)); w.hangs.Add(false); w.hung.Add(-1); }
                if (d.net != null) for (int i = 0; i < d.free.Length; i += 3) { sbyte p = c.tri[(d.still.Length + i) / 3]; if (!keep[p]) continue; for (int k = 0; k < 3; k++) { int v = d.free[i + k]; w.tri.Add(corner(d.corner[v], d.own[v], p)); } w.hangs.Add(true); w.hung.Add(me * 1000000 + c.hung[i / 3]); }
                where[s] = tw;
            }
            var dead = new bool[w.hangs.Count];
            // ---- where they meet
            Func<int, int, bool> other = (p, q) => slot[p] != slot[q];
            // each side by itself: many a set has one wide sleeve and one narrow one
            var limb = new Tube[4]; for (int s = 0; s < 2; s++) { string side = s == 0 ? "Left" : "Right"; limb[s] = new Tube(b.J[b.Bone(side + "LowerArm")], b.J[b.Bone(side + "Hand")], -.22f, .16f, .11f); limb[2 + s] = new Tube(b.J[b.Bone(side + "LowerLeg")], b.J[b.Bone(side + "Foot")], -.40f, .10f, .17f); }
            for (int s = 0; s < 2; s++)
            {
                int k = s * 2, up = s == 0 ? Chest : Legs, end = s == 0 ? Hands : Feet; if (!other(up, end)) continue; float x0 = s == 0 ? 0 : limb[2].a.x, x1 = s == 0 ? 0 : limb[3].a.x; for (int q = 0; q < 2; q++) { float x = q == 0 ? x0 : x1; Tube A = limb[k + q], B = A.Again(); Fill(w, dead, A, up, x); Fill(w, dead, B, end, x); bool wide = Wider(A, B); Meet(w, dead, wide ? end : up, wide ? A : B, x); }
            }
            if (other(Chest, Legs))
            {
                float y = Waist(b); var c = b.J[b.Bone("Hips")]; if (skirt == Legs) Meet(w, dead, Chest, Of_(w, dead, Skirt, new Tube(new Vector3(0, y + .25f, c.z), new Vector3(0, y, c.z), .27f, .60f, .5f)), 0);
                if (!Bare(Chest) && !Bare(Legs)) { var coat = Of_(w, dead, Chest, new Tube(new Vector3(0, y + .25f, c.z), new Vector3(0, y, c.z), -.02f, .60f, .5f)); Meet(w, dead, Legs, coat, 0); if (skirt == Legs) { coat.End(.33f); Meet(w, dead, Skirt, coat, 0); } }
            }
            if (other(Chest, Back) && set[Back] != null && !Bare(Chest)) Over(w, dead, b.J[b.Bone("UpperChest")]);
            // ---- the skin: hidden where the piece that hid it is still there
            int ns = b.n; var hid = new bool[ns]; var far = new float[ns]; for (int s = 0; s < 5; s++) { if (set[s] == null || slot[s] != s) continue; var c = cut[s]; var d = set[s]; for (int i = 0; i < ns; i++) { if (hid[i] || !d.hid[i] || c.own[i] < 0) continue; int p = c.own[i]; hid[i] = p == Skirt ? slot[skirt] == s : slot[p] == s; if (hid[i]) far[i] = Mathf.Max(far[i], c.far[i]); } }
            Check(w, dead, hid, far, b);
            var sewn = Patch(w, dead, hid, set, slot, cut, b, slots);
            return Done(id, w, dead, hid, from, slots, where, set, b, sewn);
        }

        // a way round a limb or the body: how far out something lies, by the height along it and the direction
        class Tube
        {
            public const int Ways = 48; public const float Step = .008f; public readonly Vector3 a, ax, e1, e2; public readonly float len, lo, wide; public readonly int n; public readonly float[] near, far; // near: the inner side of what is there, 9: nothing
            public Tube(Vector3 a, Vector3 b, float lo, float past, float wide) { this.a = a; ax = b - a; len = ax.magnitude; ax /= len; e1 = Vector3.Cross(ax, Mathf.Abs(ax.z) < .8f ? new Vector3(0, 0, 1) : new Vector3(1, 0, 0)).normalized; e2 = Vector3.Cross(ax, e1); this.lo = lo; this.wide = wide; n = (int)((len + past - lo) / Step) + 1; near = new float[n * Ways]; far = new float[n * Ways]; Clear(); }
            public void Clear() { for (int i = 0; i < near.Length; i++) { near[i] = 9; far[i] = 0; } }
            /// nothing beyond this any more (metres past the end)
            public void End(float past) { for (int i = Mathf.Max(0, (int)((len + past - lo) / Step) + 1) * Ways; i < near.Length; i++) { near[i] = 9; far[i] = 0; } }
            public Tube Again() { return new Tube(this); } Tube(Tube o) { a = o.a; ax = o.ax; e1 = o.e1; e2 = o.e2; len = o.len; lo = o.lo; wide = o.wide; n = o.n; near = new float[n * Ways]; far = new float[n * Ways]; Clear(); }
            /// -1: out of it. r: how far out
            public int At(Vector3 p, out float r) { var q = p - a; float t = Vector3.Dot(q, ax); q -= ax * t; r = q.magnitude; int i = (int)Mathf.Floor((t - lo) / Step); if (i < 0 || i >= n || r > wide) return -1; int k = (int)((Mathf.Atan2(Vector3.Dot(q, e2), Vector3.Dot(q, e1)) / (2 * Mathf.PI) + 1) * Ways) % Ways; return i * Ways + k; }
            /// may a triangle with this corner reach into it?
            public bool Close(Vector3 p) { var q = p - a; float t = Vector3.Dot(q, ax); if (t < lo - .08f || t > lo + n * Step + .08f) return false; q -= ax * t; return q.sqrMagnitude < (wide + .08f) * (wide + .08f); }
            public void Add(Vector3 p) { float r; int i = At(p, out r); if (i < 0) return; if (r < near[i]) near[i] = r; if (r > far[i]) far[i] = r; }
            public void Add(Vector3 x, Vector3 y, Vector3 z) { float m = Mathf.Sqrt(Mathf.Max((x - y).sqrMagnitude, Mathf.Max((x - z).sqrMagnitude, (y - z).sqrMagnitude))); int k = Mathf.Clamp((int)(m / .006f) + 1, 1, 24); for (int i = 0; i <= k; i++) for (int j = 0; j <= k - i; j++) Add(x + (y - x) * (i / (float)k) + (z - x) * (j / (float)k)); }
            public Vector3 To(Vector3 p, float r) { var q = p - a; float t = Vector3.Dot(q, ax); q -= ax * t; float m = q.magnitude; return m < 1e-5f ? p : a + ax * t + q * (r / m); }
            /// what is covered so far inside that nobody can look in: rows this many away and the neighbouring ways are covered as well
            public bool[] Deep(int rows) { var h = new int[near.Length]; var o = new bool[near.Length]; for (int k = 0; k < Ways; k++) { int run = 0; for (int i = 0; i <= n; i++) { bool on = i < n && near[i * Ways + k] < 9; if (on) { run++; continue; } for (int j = i - run; j < i; j++) h[j * Ways + k] = Mathf.Min(j - (i - run) == j ? 999 : j - (i - run), i == n ? 999 : i - 1 - j); run = 0; } } for (int i = 0; i < n; i++) for (int k = 0; k < Ways; k++) { bool all = true; for (int d = -2; d <= 2 && all; d++) all = h[i * Ways + (k + d + Ways) % Ways] >= rows; o[i * Ways + k] = all; } return o; }
        }
        /* piece -1: all but the back */ static void Fill(Work w, bool[] dead, Tube t, int piece, float x) { for (int i = 0; i < dead.Length; i++) { int a = w.tri[i * 3]; if (dead[i] || (piece >= 0 ? w.piece[a] != piece : w.piece[a] == Back)) continue; Vector3 p = w.X(a); if (!t.Close(p)) continue; Vector3 q = w.X(w.tri[i * 3 + 1]), r = w.X(w.tri[i * 3 + 2]); if (x != 0 && p.x * x < 0) continue; t.Add(p, q, r); } }
        static Tube Of_(Work w, bool[] dead, int piece, Tube t) { Fill(w, dead, t, piece, 0); return t; }
        static bool Wider(Tube A, Tube B) { var L = new List<float>(); for (int i = 0; i < A.near.Length; i++) if (A.near[i] < 9 && B.near[i] < 9) L.Add(A.near[i] - B.far[i]); if (L.Count < 30) return false; L.Sort(); return L[L.Count / 2] > .018f; }
        // how far out the skin lies, for the same tubes always the same
        static readonly Dictionary<string, float[]> bares = new Dictionary<string, float[]>();
        static float[] Bare_(BodyData b, Tube A, float x)
        {
            string key = (b.female ? "f" : "m") + A.a.x + " " + A.lo + " " + A.n; float[] o; lock (gate) if (bares.TryGetValue(key, out o)) return o; var S = A.Again(); var tr = b.tris; for (int i = 0; i < tr.Length; i += 3) { var p = b.uv[tr[i]].Skin(); if (x != 0 && p.x * x < 0) continue; float q; if (S.At(p, out q) < 0) continue; S.Add(p, b.uv[tr[i + 1]].Skin(), b.uv[tr[i + 2]].Skin()); } lock (gate) bares[key] = S.far; return S.far;
        }
        /// "under" goes beneath "over". x: only on this side of the body
        static void Meet(Work w, bool[] dead, int under, Tube B, float x)
        {
            var S = Bare_(w.b, B, x);
            var deep = B.Deep(4); var move = new Dictionary<int, float>(); var place = w.at; int nw = w.P.Count; var cell = new int[nw]; var rad = new float[nw]; for (int i = 0; i < nw; i++) { cell[i] = -1; if (place[i] != under || x != 0 && w.P[i].x * x < 0) continue; cell[i] = B.At(w.P[i], out rad[i]); }
            // what hangs is left out as a whole, or not at all. And what falls from further up, the tail of a scarf, does not go beneath: it lies on the outside
            var count = new Dictionary<int, int[]>(); var high = new Dictionary<int, float>(); for (int i = 0; i < dead.Length; i++)
            {
                if (dead[i] || w.piece[w.tri[i * 3]] != under) continue; bool all = true; for (int k = 0; k < 3 && all; k++) { int c = cell[w.weld[w.tri[i * 3 + k]]]; all = c >= 0 && deep[c]; } int h = w.hung[i]; if (h < 0) { if (all) dead[i] = true; continue; }
                int[] q; float y = w.X(w.tri[i * 3]).y, y0; if (!count.TryGetValue(h, out q)) count[h] = q = new int[2]; q[0]++; if (all) q[1]++; if (!high.TryGetValue(h, out y0) || y > y0) high[h] = y;
            }
            var falls = new bool[nw]; bool any = false; if (count.Count > 0) { float top = Waist(w.b) + .10f; bool trunk = Mathf.Abs(B.ax.y) > .99f && x == 0; for (int i = 0; i < dead.Length; i++) { int h = w.hung[i]; int[] q; if (dead[i] || h < 0 || w.piece[w.tri[i * 3]] != under || !count.TryGetValue(h, out q)) continue; if (trunk && under == Chest && high[h] > top) { any = true; for (int k = 0; k < 3; k++) falls[w.weld[w.tri[i * 3 + k]]] = true; } else if (q[1] > q[0] * .85f) dead[i] = true; } }
            if (any) Outside(w, dead, B, falls);
            const float Gap = .0025f, Off = .0015f; for (int i = 0; i < nw; i++)
            {
                int c = cell[i]; if (c < 0 || B.near[c] >= 9 || falls[i]) continue; float to = 9; int row = c / Tube.Ways, k0 = c % Tube.Ways; for (int a = -1; a <= 1; a++) for (int k = -1; k <= 1; k++) { int r = row + a; if (r < 0 || r >= B.n) continue; to = Mathf.Min(to, B.near[r * Tube.Ways + (k0 + k + Tube.Ways) % Tube.Ways]); } if (to >= 9) continue; to -= Gap; if (rad[i] <= to) continue;
                float skin = S[c]; if (skin > 0) to = Mathf.Max(to, skin + Off); if (rad[i] > to) move[i] = to;
            }
            foreach (var q in move) w.P[q.Key] = B.To(w.P[q.Key], q.Value);
        }

        // these places go over what the tube holds, softly: their neighbours go along
        static void Outside(Work w, bool[] dead, Tube B, bool[] mine)
        {
            int nw = w.P.Count; var need = new float[nw]; for (int i = 0; i < nw; i++) { if (!mine[i]) continue; float r; int c = B.At(w.P[i], out r); if (c < 0) continue; float f = 0; int row = c / Tube.Ways, k0 = c % Tube.Ways; for (int a = -2; a <= 2; a++) for (int k = -1; k <= 1; k++) { int q = row + a; if (q >= 0 && q < B.n) f = Mathf.Max(f, B.far[q * Tube.Ways + (k0 + k + Tube.Ways) % Tube.Ways]); } if (f > 0) need[i] = Mathf.Max(0, f + .008f - r); }
            var o = (float[])need.Clone(); for (int z = 0; z < 10; z++) { var sum = new float[nw]; var c = new int[nw]; for (int i = 0; i < dead.Length; i++) { if (dead[i] || w.hung[i] < 0) continue; int a = w.weld[w.tri[i * 3]], b = w.weld[w.tri[i * 3 + 1]], e = w.weld[w.tri[i * 3 + 2]]; if (!mine[a]) continue; float s = o[a] + o[b] + o[e]; sum[a] += s; sum[b] += s; sum[e] += s; c[a] += 3; c[b] += 3; c[e] += 3; } for (int i = 0; i < nw; i++) if (c[i] > 0) o[i] = Mathf.Max(need[i], sum[i] / c[i]); }
            for (int i = 0; i < nw; i++) if (o[i] > 1e-5f) { float r; if (B.At(w.P[i], out r) >= 0) w.P[i] = B.To(w.P[i], r + o[i]); }
        }

        // the cape of another set over this chest: where the chest reaches further out than the cape was cut for, the cape is laid over it
        static void Over(Work w, bool[] dead, Vector3 mid)
        {
            const int A = 96, B = 48; var far = new float[A * B]; var arm = new bool[w.b.names.Length]; for (int i = 0; i < arm.Length; i++) arm[i] = w.b.names[i].EndsWith("Arm", StringComparison.Ordinal); Func<Vector3, int> at = q => { float m = q.magnitude; int a = (int)((Mathf.Atan2(q.x, -q.z) / (2 * Mathf.PI) + .5f) * A), b = (int)(Mathf.Acos(Mathf.Clamp(q.y / Mathf.Max(1e-6f, m), -1, 1)) / Mathf.PI * B); return Mathf.Clamp(b, 0, B - 1) * A + Mathf.Clamp(a, 0, A - 1); };
            for (int i = 0; i < dead.Length; i++) { int a = w.tri[i * 3]; if (dead[i] || w.piece[a] != Chest || w.hangs[i] || arm[w.W[a].boneIndex0]) continue; Vector3 p = w.X(a) - mid, q = w.X(w.tri[i * 3 + 1]) - mid, r = w.X(w.tri[i * 3 + 2]) - mid; if (p.y < -.45f || Mathf.Abs(p.x) > .34f) continue; for (int k = 0; k < 7; k++) { var m = k == 0 ? p : k == 1 ? q : k == 2 ? r : k == 3 ? (p + q) / 2 : k == 4 ? (q + r) / 2 : k == 5 ? (r + p) / 2 : (p + q + r) / 3; int c = at(m); far[c] = Mathf.Max(far[c], m.magnitude); } }
            int nw = w.P.Count; var need = new float[nw]; bool any = false; for (int i = 0; i < nw; i++) { if (w.at[i] != Back) continue; var q = w.P[i] - mid; if (q.y < -.45f) continue; int c = at(q); float f = 0; int b0 = c / A, a0 = c % A; for (int b = -1; b <= 1; b++) for (int a = -1; a <= 1; a++) { int bb = b0 + b; if (bb < 0 || bb >= B) continue; f = Mathf.Max(f, far[bb * A + (a0 + a + A) % A]); } float m = q.magnitude; if (f <= 0) continue; float n = f + .005f - m; if (n > 0 && n < .035f) { need[i] = n; any = true; } /* a thick shoulder plate lies on the cape, not under it */ } if (!any) return;
            // softly: the neighbours go along
            var o = (float[])need.Clone(); for (int k = 0; k < 8; k++) { var sum = new float[nw]; var c = new int[nw]; for (int i = 0; i < dead.Length; i++) { int a = w.tri[i * 3]; if (dead[i] || w.piece[a] != Back) continue; int x = w.weld[a], y = w.weld[w.tri[i * 3 + 1]], z = w.weld[w.tri[i * 3 + 2]]; float s = o[x] + o[y] + o[z]; sum[x] += s; sum[y] += s; sum[z] += s; c[x] += 3; c[y] += 3; c[z] += 3; } for (int i = 0; i < nw; i++) if (c[i] > 0) o[i] = Mathf.Max(need[i], sum[i] / c[i]); }
            for (int i = 0; i < nw; i++) if (o[i] > 1e-5f) { var q = w.P[i] - mid; w.P[i] += q.normalized * o[i]; }
        }

        // cloth for the skin that nobody covers any more: where the sleeves of this set ran on into its long gloves, and the new gloves are short, or none. It lies on the skin like a stocking, in the cloth of the sleeve
        // a piece can have hidden skin that a neighbour of its own set covered. What has nothing over it now comes out again
        static void Check(Work w, bool[] dead, bool[] hid, float[] far, BodyData b)
        {
            float lo = Waist(b) - .30f, hi = Waist(b) + .15f; /* only between belly and thighs can that be */ var P = new List<Vector3>(); var had = new bool[w.weld.Count]; for (int i = 0; i < dead.Length; i++) { if (dead[i]) continue; Vector3 x = w.X(w.tri[i * 3]), y = w.X(w.tri[i * 3 + 1]), z = w.X(w.tri[i * 3 + 2]); if (x.y < lo - .1f || x.y > hi + .1f) continue; for (int k = 0; k < 3; k++) { int v = w.tri[i * 3 + k]; if (had[v]) continue; had[v] = true; if (v % 3 == 0) P.Add(w.X(v)); } if ((x - y).sqrMagnitude > .0002f || (x - z).sqrMagnitude > .0002f) P.Add((x + y + z) / 3); } if (P.Count == 0) P.Add(new Vector3(0, 9, 0));
            var near = new Parts.Near(P, new List<sbyte>(new sbyte[P.Count])); for (int i = 0; i < hid.Length; i++) if (hid[i] && b.uv[i].y > lo && b.uv[i].y < hi && near.Of(b.uv[i].Skin(), far[i] + .016f, -2) < 0) hid[i] = false;
            // and on arms and legs, where cuffs end close to one another, looked at from the limb itself
            for (int s = 0; s < 4; s++)
            {
                bool arm = s < 2; string side = s % 2 == 0 ? "Left" : "Right"; Vector3 a = b.J[b.Bone(side + (arm ? "LowerArm" : "LowerLeg"))], e = b.J[b.Bone(side + (arm ? "Hand" : "Foot"))]; float x = arm ? 0 : a.x; var T = new Tube(a, e, arm ? -.16f : -.30f, -.015f, arm ? .11f : .17f); Fill(w, dead, T, -1, x);
                for (int i = 0; i < hid.Length; i++) { if (!hid[i]) continue; var q = b.uv[i].Skin(); if (x != 0 && q.x * x < 0) continue; float r; int c = T.At(q, out r); if (c < 0) continue; int row = c / Tube.Ways, k0 = c % Tube.Ways; bool on = false; for (int d = -1; d <= 1 && !on; d++) for (int k = -1; k <= 1 && !on; k++) { int rr = row + d; if (rr < 0 || rr >= T.n) { on = true; break; } on = T.far[rr * Tube.Ways + (k0 + k + Tube.Ways) % Tube.Ways] > r - .004f; } if (!on) hid[i] = false; }
            }
        }

        class Sewn { public readonly Dictionary<int, int> on = new Dictionary<int, int>(); /* a point of the skin: its place in the outfit */ public readonly List<bool> hangs = new List<bool>(); }
        static Sewn Patch(Work w, bool[] dead, bool[] hid, WearData[] set, int[] slot, Share[] cut, BodyData b, List<int> slots)
        {
            var o = new Sewn(); int ns = b.n; string[] names = b.names; float waist = Waist(b); Func<int, bool> bare = p => set[p] == null || set[p].id == "under";
            for (int s = 0; s < 4; s++)
            {
                bool arm = s < 2; string side = s % 2 == 0 ? "Left" : "Right"; int up = arm ? Chest : Legs, end = arm ? Hands : Feet; if (slot[up] == slot[end] || bare(up)) continue; int j0 = b.Bone(side + (arm ? "LowerArm" : "LowerLeg")), j1 = b.Bone(side + (arm ? "Hand" : "Foot")); var A = b.J[j0]; var ax = b.J[j1] - A; float len = ax.magnitude; ax /= len;
                var d = set[up]; var c = cut[up]; var t = new float[ns]; var on = new bool[ns]; for (int i = 0; i < ns; i++) { string n = names[b.W[i].boneIndex0]; if (!n.StartsWith(side, StringComparison.Ordinal)) continue; bool leg = n.Contains("Leg") || n.Contains("Foot") || n.Contains("Toe"); if (leg == arm || n.EndsWith("Eye", StringComparison.Ordinal) || n.EndsWith("Shoulder", StringComparison.Ordinal)) continue; on[i] = true; t[i] = Vector3.Dot(b.uv[i].Skin() - A, ax); }
                // did the cloth run on into the glove? Bare arms stay bare
                const int B = 60; var g = new int[B]; var k = new int[B]; var all_ = new int[B]; for (int i = 0; i < ns; i++) if (on[i]) { int q = (int)((t[i] + .30f) / .01f); if (q < 0 || q >= B) continue; all_[q]++; if (d.hid[i]) { if (c.own[i] == end) g[q]++; else if (c.own[i] >= 0) k[q]++; } } int rim = 0; while (rim < B && !(all_[rim] > 3 && g[rim] > all_[rim] * .5f)) rim++; if (rim >= B) continue; int have = 0, of = 0; for (int q = Math.Max(0, rim - 4); q < rim; q++) { have += k[q] + g[q]; of += all_[q]; } if (of == 0 || have < of * .6f) continue;
                float last = len - (arm ? .012f : .03f); var fill = new bool[ns]; int many = 0; for (int i = 0; i < ns; i++) if (on[i] && !hid[i] && d.hid[i] && t[i] < last) { fill[i] = true; many++; }
                // it was never sewn to an end beneath the glove: there it gets a straight one, where it still goes all the way round
                var T = new Tube(b.J[j0], b.J[j1], -.40f, .20f, arm ? .11f : .17f); float side_ = arm ? 0 : b.J[j0].x; Fill(w, dead, T, up, side_); int row = -1, last_ = -1; for (int q = 0; q < T.n; q++) { int n = 0; for (int z = 0; z < Tube.Ways; z++) if (T.near[q * Tube.Ways + z] < 9) n++; if (n > 0) last_ = q; if (n >= Tube.Ways * 19 / 20) row = q; }
                if (row >= 0 && row < last_ && (last_ - row) * Tube.Step < .22f && T.lo + row * Tube.Step > -.25f)
                {
                    float to = T.lo + row * Tube.Step; var cell = new Dictionary<int, float>(); for (int i = 0; i < dead.Length; i++) { int v = w.tri[i * 3]; if (dead[i] || w.hangs[i] || w.piece[v] != up || !arm && w.X(v).x * side_ < 0) continue; int past = 0; bool inside = true; for (int z = 0; z < 3; z++) { float r; var x = w.X(w.tri[i * 3 + z]); if (T.At(x, out r) < 0) inside = false; else if (Vector3.Dot(x - T.a, ax) > to) past++; } if (!inside || past == 0) continue; if (past == 3) { dead[i] = true; continue; } for (int z = 0; z < 3; z++) { int p = w.weld[w.tri[i * 3 + z]]; float h = Vector3.Dot(w.P[p] - T.a, ax) - to; if (h > 0) cell[p] = h; } } foreach (var q in cell) w.P[q.Key] -= ax * q.Value;
                    var e = set[end]; for (int i = 0; i < ns; i++) if (on[i] && d.hid[i] && c.own[i] == up && t[i] > to - .012f && t[i] < last && !(e != null && e.hid[i] && cut[end].own[i] == end)) { fill[i] = true; many++; }
                }
                if (many >= 12) Sew(w, dead, o, hid, fill, T, up, 1, slots.IndexOf(slot[up]), b);
            }
            if (slot[Chest] != slot[Legs] && !bare(Chest) && !bare(Legs))
            {
                // the hips, which the trousers left to the coat they were cut for, and the belly, which the shirt left to its own trousers
                var c = b.J[b.Bone("Hips")]; for (int s = 0; s < 2; s++)
                {
                    int p = s == 0 ? Legs : Chest; var d = set[p]; var fill = new bool[ns]; int many = 0; for (int i = 0; i < ns; i++) { if (hid[i] || !d.hid[i]) continue; string n = names[b.W[i].boneIndex0]; bool side = n.StartsWith("Left", StringComparison.Ordinal) || n.StartsWith("Right", StringComparison.Ordinal); if (side && !n.EndsWith("UpperLeg", StringComparison.Ordinal)) continue; float y = b.uv[i].y; if (s == 0 ? y < waist - .24f || y > waist - .10f /* no higher than the belt: a bare belly stays bare */ : y < waist - .06f || y > waist + .30f) continue; fill[i] = true; many++; }
                    if (many >= 12) Sew(w, dead, o, hid, fill, new Tube(new Vector3(0, waist + .5f, c.z), new Vector3(0, waist, c.z), 0, .60f, .5f), p, s == 0 ? -1 : 1, slots.IndexOf(slot[p]), b);
                }
            }
            return o;
        }
        // way: the cloth lies before the hole (1) or behind it (-1), as the tube runs
        static void Sew(Work w, bool[] dead, Sewn o, bool[] hid, bool[] fill, Tube T, int piece, int way, int src, BodyData b)
        {
            var nor = Of(b).nor;
            const float Fold = .07f, Off = .0028f; int n0 = w.hangs.Count - o.hangs.Count; T.Clear(); Fill(w, dead, T, piece, 0); var mid = new List<Vector3>(); var which = new List<int>(); var kind = new List<sbyte>(); for (int i = 0; i < n0; i++) { int a = w.tri[i * 3]; if (w.piece[a] != piece || w.src[a] != src) continue; var m = (w.X(a) + w.X(w.tri[i * 3 + 1]) + w.X(w.tri[i * 3 + 2])) / 3; float r; if (T.At(m, out r) < 0) continue; int z = (int)(w.uv[a].z + .5f) % 8; if (z > 1) continue; /* cloth and leather, no metal, no stones */ mid.Add(m); which.Add(i); kind.Add(0); } if (mid.Count < 30) return; var near = new Parts.Near(mid, kind);
            // where the cloth ends, in every direction
            var end = new float[Tube.Ways]; for (int k = 0; k < Tube.Ways; k++) { int at = -1; for (int i = 0; i < T.n; i++) { int r = way > 0 ? T.n - 1 - i : i; if (T.near[r * Tube.Ways + k] < 9) { at = r; break; } } end[k] = at < 0 ? float.NaN : T.lo + at * Tube.Step; } float sum = 0; int c_ = 0; foreach (float e in end) if (!float.IsNaN(e)) { sum += e; c_++; } if (c_ == 0) return; for (int k = 0; k < Tube.Ways; k++) if (float.IsNaN(end[k])) end[k] = sum / c_;
            // two rings more than the hole, so that its rim lies beneath the rest
            var tr = b.tris; var grow = (bool[])fill.Clone(); for (int g = 0; g < 2; g++) { var was = (bool[])grow.Clone(); for (int i = 0; i < tr.Length; i += 3) if (was[tr[i]] || was[tr[i + 1]] || was[tr[i + 2]]) grow[tr[i]] = grow[tr[i + 1]] = grow[tr[i + 2]] = true; }
            Func<Vector3, float, int, Vector3> back = (p, turn, k) => { var q = p - T.a; float t = Vector3.Dot(q, T.ax); q -= T.ax * t; float x = (t - turn) * way; x = x < 0 ? -x : x; int fold = (int)(x / Fold); x -= fold * Fold; if ((fold & 1) == 1) x = Fold - x; float t2 = turn - way * (x + .012f); int row = Mathf.Clamp((int)((t2 - T.lo) / Tube.Step), 0, T.n - 1); float r = T.far[row * Tube.Ways + k]; float m = q.magnitude; return T.a + T.ax * t2 + (m < 1e-5f ? q : q * ((r > 0 ? r : m) / m)); };
            var sewn = new bool[tr.Length / 3]; var body = new Vector3[3]; var to = new Vector3[3]; for (int i = 0; i < tr.Length; i += 3)
            {
                if (!grow[tr[i]] || !grow[tr[i + 1]] || !grow[tr[i + 2]]) continue; var m = Vector3.zero; for (int k = 0; k < 3; k++) { body[k] = b.uv[tr[i + k]].Skin(); m += body[k] / 3; } float r0; int cell = T.At(m, out r0); if (cell < 0) continue; int kw = cell % Tube.Ways; float turn = end[kw]; var look = back(m, turn, kw); int hit = near.Of(look, .06f, -2); if (hit < 0) hit = near.Of(look, .25f, -2); if (hit < 0) continue; int q0 = which[hit] * 3; int a = w.tri[q0], b1 = w.tri[q0 + 1], c1 = w.tri[q0 + 2]; Vector3 A = w.X(a), U = w.X(b1) - A, V = w.X(c1) - A; float uu = Vector3.Dot(U, U), uv_ = Vector3.Dot(U, V), vv = Vector3.Dot(V, V), det = uu * vv - uv_ * uv_; if (det < 1e-14f) continue; Vector4 ta = w.uv[a], tb = w.uv[b1], tc = w.uv[c1]; for (int k = 0; k < 3; k++) to[k] = back(body[k], turn, kw);
                int first = w.weld.Count; for (int k = 0; k < 3; k++)
                {
                    int v = tr[i + k], place; if (!o.on.TryGetValue(v, out place)) { o.on[v] = place = w.P.Count; w.P.Add(body[k] + nor[v] * Off); w.at.Add((sbyte)piece); } var x = to[k] - A; float xu = Vector3.Dot(x, U), xv = Vector3.Dot(x, V), f = Mathf.Clamp((vv * xu - uv_ * xv) / det, -3, 4), h = Mathf.Clamp((uu * xv - uv_ * xu) / det, -3, 4); var tx = new Vector4(ta.x + (tb.x - ta.x) * f + (tc.x - ta.x) * h, ta.y + (tb.y - ta.y) * f + (tc.y - ta.y) * h, ta.z, ta.w > 0 ? 2.8f : 0); w.weld.Add(place); w.N.Add(nor[v]); w.uv.Add(tx); w.W.Add(b.W[v]); w.src.Add((byte)src); w.piece.Add((sbyte)piece); w.fol.Add(-1); w.tri.Add(first + k);
                }
                w.hangs.Add(false); w.hung.Add(-1); o.hangs.Add(false); sewn[i / 3] = true;
            }
            // only where the patch really is the skin goes
            var open = new bool[fill.Length]; for (int i = 0; i < tr.Length; i += 3) if (!sewn[i / 3]) open[tr[i]] = open[tr[i + 1]] = open[tr[i + 2]] = true; for (int i = 0; i < fill.Length; i++) if (fill[i] && !open[i]) hid[i] = true;
        }

        static WearData Done(string id, Work w, bool[] dead, bool[] hid, List<WearData> from, List<int> slots, int[][] where, WearData[] set, BodyData b, Sewn sewn)
        {
            var o = new WearData(id); int n = w.weld.Count, nw = w.P.Count; o.n = n; o.nw = nw; o.from = from.ToArray(); o.slot = slots.ToArray(); o.src = w.src.ToArray(); o.paint = from[0].paint; o.Hooded = set[Chest].Hooded; foreach (var d in from) o.arm = Mathf.Max(o.arm, d.arm); o.arm = set[Chest].arm; if (set[Hands] != null) o.arm = Mathf.Max(o.arm, set[Hands].arm); o.parts = new WearData.Part[0]; o.weld = w.weld.ToArray(); o.P = w.P.ToArray(); o.N = w.N.ToArray(); o.uv = w.uv.ToArray(); o.W = w.W.ToArray(); o.hid = hid;
            // the sliders of the body: each set brings its own, and what was sewn on goes with the skin
            var M = new List<WearData.Morph>(); foreach (int s in slots) { var tw = where[s]; foreach (var m in set[s].morphs) { var at_ = new List<int>(); var v = new List<Vector3>(); for (int i = 0; i < m.at.Length; i++) if (tw[m.at[i]] >= 0) { at_.Add(tw[m.at[i]]); v.Add(m.v[i]); } if (at_.Count > 0) M.Add(new WearData.Morph { id = m.id, s = m.s, at = at_.ToArray(), v = v.ToArray() }); } }
            var flesh_ = Of(b); if (sewn.on.Count > 0) for (int m = 0; m < b.morphs.Length; m++) { var at_ = new List<int>(); var v = new List<Vector3>(); var fa = flesh_.at[m]; for (int i = 0; i < fa.Length; i++) { int q; if (sewn.on.TryGetValue(fa[i], out q)) { at_.Add(q); v.Add(flesh_.v[m][i]); } } if (at_.Count > 0) M.Add(new WearData.Morph { id = b.morphs[m].id, s = b.morphs[m].s, at = at_.ToArray(), v = v.ToArray() }); } o.morphs = M.ToArray();
            var A = new List<int>(w.tri.Count); var F = new List<int>(); var C = new List<int>(); var own = new List<int>(); var G = new List<int>(); var g = new Dictionary<int, int>(); var at = new int[n]; for (int i = 0; i < n; i++) at[i] = -1; for (int i = 0; i < w.hangs.Count; i++)
            {
                if (i < dead.Length && dead[i]) continue; for (int k = 0; k < 3; k++) { int v = w.tri[i * 3 + k]; if (!w.hangs[i]) { A.Add(v); continue; } if (at[v] < 0) { at[v] = C.Count; C.Add(v); own.Add(w.fol[v]); int q; if (!g.TryGetValue(w.weld[v], out q)) g[w.weld[v]] = q = g.Count; G.Add(q); } F.Add(at[v]); }
            }
            o.still = A.ToArray(); var T = new List<int>(A); foreach (int v in F) T.Add(C[v]); o.tri = T.ToArray(); o.rep = new int[nw]; for (int i = n - 1; i >= 0; i--) o.rep[o.weld[i]] = i; o.low = new Vector3[nw]; o.Normals(o.P, o.low);
            var S = new List<int>(b.tris.Length); for (int i = 0; i < b.tris.Length; i += 3) { int x = b.tris[i], y = b.tris[i + 1], z = b.tris[i + 2]; if (hid[x] && hid[y] && hid[z]) continue; S.Add(x); S.Add(y); S.Add(z); } o.skin = S.ToArray();
            if (F.Count > 0)
            {   // the nets of all of them, one behind the other, only as far as somebody hangs on them
                var net = new WearData.Net(); var ids = new Dictionary<int, int>(); var L = new List<int>(); foreach (int f in own) if (f >= 0 && !ids.ContainsKey(f)) { ids[f] = L.Count; L.Add(f); } var pts = new Dictionary<int, int>(); var pin = new List<byte>(); var kind = new List<byte>(); var vn = new List<ushort>(); var vw = new List<byte>(); var vi = new List<int>(); var plist = new List<int>();
                foreach (int f in L) { int s = f / 100000, q = f % 100000; var c = from[s].net; vi.Add(0); for (int k = 0; k < 4; k++) { int p = c.vn[q * 4 + k], key = s * 100000 + p, i; if (!pts.TryGetValue(key, out i)) { pts[key] = i = plist.Count; plist.Add(key); pin.Add(c.pin[p]); kind.Add(c.kind[p]); } vn.Add((ushort)i); vw.Add(c.vw[q * 4 + k]); } }
                net.n = plist.Count; net.pin = pin.ToArray(); net.kind = kind.ToArray(); net.vn = vn.ToArray(); net.vw = vw.ToArray(); net.vi = vi.ToArray(); var la = new List<int>(); var lb = new List<int>(); var lt = new List<byte>(); for (int s = 0; s < from.Count; s++) { var c = from[s].net; if (c == null) continue; for (int i = 0; i < c.la.Length; i++) { int x, y; if (pts.TryGetValue(s * 100000 + c.la[i], out x) && pts.TryGetValue(s * 100000 + c.lb[i], out y)) { la.Add(x); lb.Add(y); lt.Add(c.lt[i]); } } } net.la = la.ToArray(); net.lb = lb.ToArray(); net.lt = lt.ToArray();
                // where each point of the older net rests: at the corner of ours that lies nearest
                net.nv = new int[net.n * 4]; net.nw = new byte[net.n * 4]; for (int i = 0; i < net.n; i++) { int s = plist[i] / 100000, p = plist[i] % 100000; var d = from[s]; var x = Vector3.zero; for (int k = 0; k < 4; k++) x += d.P[d.weld[d.net.nv[p * 4 + k]]] * (d.net.nw[p * 4 + k] / 255f); float best = 99; int at_ = C[0]; for (int k = 0; k < C.Count; k++) { if (w.src[C[k]] != s) continue; float m = (w.X(C[k]) - x).sqrMagnitude; if (m < best) { best = m; at_ = C[k]; } } net.nv[i * 4] = net.nv[i * 4 + 1] = net.nv[i * 4 + 2] = net.nv[i * 4 + 3] = at_; net.nw[i * 4] = 255; }
                var ow = new int[own.Count]; for (int i = 0; i < ow.Length; i++) ow[i] = own[i] < 0 ? -1 : ids[own[i]]; o.net = net; o.free = F.ToArray(); o.corner = C.ToArray(); o.own = ow; o.group = G.ToArray(); o.groups = g.Count;
            }
            return o;
        }
    }
}
