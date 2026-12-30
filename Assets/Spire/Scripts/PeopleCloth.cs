// Cloth that hangs from an outfit: capes, skirts, coats, sashes. It moves like the hair (PeopleHair.cs): in the space of the body, in small even steps, with weight and without stretching.
// The file of an outfit holds every hanging piece as a panel of corners. Each panel gets a regular net of its own (Weave: found once, from the corners themselves), and the panel is then laid as one smooth
// surface through its net, both of its sides together. So a fold runs on without a break, and slits between panels can open. What is sewn onto a panel, pockets, seams, buckles, rides on it.
// It lies on what is really there: how far skin and armour reach is measured from the shaped body and the shaped outfit, for chest and hips as for the hair (Shells), for legs and arms all round (Limb walls). Hair that lies on a cape holds it down.
using System;
using System.Collections.Generic;
using Unity.Burst;
using Unity.Collections;
using Unity.Jobs;
using UnityEngine;

namespace SpireTest
{
    // how a kind of cloth behaves. gap: how far apart the points of its net lie (metres). hold: how firmly it keeps the way it was cut, up: how much of its weight that cut carries while it hangs in its place. air: how much the air gets hold of it. bend, skew: how much it resists being bent and pulled askew. calm: how soon a swing dies. wave: how much it flutters in a fast wind
    public struct Stuff { public float gap, hold, up, air, bend, skew, calm, wave; public Stuff(float gap, float hold, float up, float air, float bend, float skew, float calm, float wave) { this.gap = gap; this.hold = hold; this.up = up; this.air = air; this.bend = bend; this.skew = skew; this.calm = calm; this.wave = wave; } }

    // the nets of one outfit, the same for all who wear it
    public class Weave
    {
        public enum Kind { Cape, Skirt, Coat, Sash, Sleeve, Wing, Collar }
        public static readonly Stuff[] Feel = { new Stuff(.070f, 1.6f, .70f, .9f, .40f, .60f, 4, 1), new Stuff(.075f, 9, .80f, .6f, .25f, .35f, 3.5f, .5f), new Stuff(.075f, 7, .93f, .62f, .25f, .40f, 3, .7f), new Stuff(.060f, 1.5f, .5f, 1.4f, .15f, .4f, .9f, 1), new Stuff(.060f, 6, .7f, .9f, .25f, .35f, 1.5f, .4f), new Stuff(.090f, 900, 1, .10f, .9f, .9f, 9, 0), new Stuff(.070f, 14, .85f, .5f, .30f, .40f, 3.5f, .3f) };
        public class Panel { public int C, R, at, over = -1; public Kind kind; public float wide, tall, most, sign = 1; public bool ring; /* goes all the way round: a sleeve, a collar */ public int first; /* cape: rows of its upper half */ public bool tier; /* a short upper layer that lies on the skirt and goes with it */ }
        public readonly List<Panel> panels = new List<Panel>(); public int n, evals; // n: points of all nets, evals: places that are laid
        // every point of a net lies between three corners of the outfit (weld places). fre: how free it hangs, 0 held by the body. hang: the place of another panel that a top row hangs from, or -1
        public int[] tri3, sheet, hang; public float[] mix3, fre; public BoneWeight[] W;
        // laying: 16 points of the net for every place, and how much of each: for the place itself, across, and down. held: how much it follows the body instead
        public int[] ei, on; public float[] ew, ea, ed, held; public int[] weldOf, eSheet; // on: which place a corner of the cloth belongs to
        static readonly Dictionary<WearData, Weave> all = new Dictionary<WearData, Weave>();
        /// null: this one stays with the older cloth
        public static Weave Get(WearData d, BodyData body) { Weave w; if (all.TryGetValue(d, out w)) return w; if (all.Count > 40) all.Clear(); try { w = new Weave(d, body); if (w.panels.Count == 0) w = null; } catch (Exception x) { Debug.LogException(x); w = null; } return all[d] = w; }

        class Patch { public List<int> v = new List<int>(), t = new List<int>(); public List<int> loop; public float[] a, b; public int[] corner; public int twin = -1, ride = -1, panel = -1; public float low = 9, cut = 1; public int below = -1, above = -1; public bool turned, whole, ring; public float up, down, high; /* whole: one side of a closed sheet. ring: open above and below; how far round up there and at the hem, and how long */ }
        Weave(WearData d, BodyData body)
        {
            var body0 = Vector3.zero; { int k = 0; for (int i = 0; i < d.nw; i++) if (d.P[i].y > 1.0f && d.P[i].y < 1.2f && Mathf.Abs(d.P[i].x) < .3f) { body0 += d.P[i]; k++; } if (k > 0) body0 /= k; }
            int m = d.corner.Length, G = d.groups; weldOf = new int[G]; for (int i = 0; i < m; i++) weldOf[d.group[i]] = d.weld[d.corner[i]]; var P = new Vector3[G]; for (int i = 0; i < G; i++) P[i] = d.P[weldOf[i]];
            // how free every place hangs, as the file says it; and whether it belongs to a cape
            var c = d.net; var f = new float[G]; var cape = new bool[G]; var arm = new bool[G]; for (int i = 0; i < m; i++) { int o = d.own[i], g = d.group[i]; if (o < 0) continue; float s = 0; for (int k = 0; k < 4; k++) s += c.vw[o * 4 + k] / 255f * (1 - c.pin[c.vn[o * 4 + k]] / 255f); f[g] = Mathf.Max(f[g], s); cape[g] = c.kind[c.vn[o * 4]] != 0; }
            // the pieces that hang together
            var up = new int[G]; for (int i = 0; i < G; i++) up[i] = i; Func<int, int> of = v => { while (up[v] != v) v = up[v] = up[up[v]]; return v; }; var T = new int[d.free.Length]; for (int i = 0; i < T.Length; i++) T[i] = d.group[d.free[i]]; for (int i = 0; i < T.Length; i += 3) { up[of(T[i + 1])] = of(T[i]); up[of(T[i + 2])] = of(T[i]); }
            var id = new int[G]; var byRoot = new Dictionary<int, int>(); var L = new List<Patch>(); for (int i = 0; i < G; i++) { int r = of(i), k; if (!byRoot.TryGetValue(r, out k)) { byRoot[r] = k = L.Count; L.Add(new Patch()); } id[i] = k; L[k].v.Add(i); L[k].low = Mathf.Min(L[k].low, f[i]); } for (int i = 0; i < T.Length; i += 3) { var q = L[id[T[i]]].t; q.Add(T[i]); q.Add(T[i + 1]); q.Add(T[i + 2]); }
            // a quick way to the nearest place
            const float cell = .03f; var box = new Dictionary<long, List<int>>(); Func<float, long> I = x => (long)Mathf.Floor(x / cell) + 1000; for (int i = 0; i < G; i++) { long k = I(P[i].x) * 4000000 + I(P[i].y) * 2000 + I(P[i].z); List<int> l; if (!box.TryGetValue(k, out l)) box[k] = l = new List<int>(); l.Add(i); }
            Func<Vector3, float, Func<int, bool>, int> near = (p, far, ok) => { int best = -1; float bd = far * far; int r = Mathf.CeilToInt(far / cell); long x = I(p.x), y = I(p.y), z = I(p.z); for (long a = -r; a <= r; a++) for (long b = -r; b <= r; b++) for (long e = -r; e <= r; e++) { List<int> l; if (!box.TryGetValue((x + a) * 4000000 + (y + b) * 2000 + z + e, out l)) continue; foreach (int i in l) { float q = (P[i] - p).sqrMagnitude; if (q < bd && ok(i)) { bd = q; best = i; } } } return best; };
            // newer outfits: a hanging part is one closed skin, outside and inside in one. It is taken apart into its two sides
            for (int k = L.Count - 1; k >= 0; k--) Halve(L, k, id, P, near); foreach (var p in L) if (p.whole ? p.v.Count >= 20 && !p.ring : p.v.Count >= 60) { if (!p.whole || !Held(p, f)) Corners(p, P, f); }
            for (int i = 0; i < L.Count; i++) if (L[i].whole && L[i].twin >= 0 && L[i].corner == null && !L[i].ring) L[i].twin = -1;
            // the two sides of one cloth belong together
            for (int i = 0; i < L.Count; i++) { if (L[i].corner == null || L[i].twin >= 0 || L[i].whole) continue; for (int j = i + 1; j < L.Count; j++) { if (L[j].corner == null || L[j].twin >= 0 || L[j].whole || Mathf.Abs(L[j].v.Count - L[i].v.Count) > .2f * L[i].v.Count) continue; int hit = 0, all_ = 0; for (int k = 0; k < L[i].v.Count; k += 5) { all_++; if (near(P[L[i].v[k]], .016f, q => id[q] == j) >= 0) hit++; } for (int k = 0; k < L[j].v.Count; k += 5) { all_++; if (near(P[L[j].v[k]], .016f, q => id[q] == i) >= 0) hit++; } if (hit > all_ * .9f) { L[j].twin = i; break; } } }
            var list = new List<int>(); for (int i = 0; i < L.Count; i++) if ((L[i].corner != null || L[i].ring) && L[i].twin < 0) list.Add(i); list.Sort((a, b) => L[a].low != L[b].low ? L[a].low.CompareTo(L[b].low) : a.CompareTo(b)); if (list.Count == 0) return;
            foreach (int i in list) if (L[i].ring) Round(L[i], G, P, f); else Flat(L[i], G);
            // the lower half of a cape is the same cloth as the upper one: one net for both, from the shoulders to the hem
            foreach (int i in list) { var p = L[i]; if (p.low < .12f || p.ring || p.whole) continue; foreach (int j in list) { var q = L[j]; if (j == i || q.ring || q.low > .05f || q.below >= 0) continue; int hit = 0, n_ = 0, capes = 0; float b = 0, turn = 0; for (int k = 0; k <= p.corner[1]; k++) { int v = p.loop[k]; n_++; if (cape[v]) capes++; int o = near(P[v], .07f, g => id[g] == j); if (o < 0 || f[o] < .2f || !cape[o]) continue; hit++; b += q.b[o]; turn += (q.a[o] - .5f) * (p.a[v] - .5f); } if (hit < n_ * .7f || capes < n_ / 2) continue; q.below = i; p.above = j; q.cut = Mathf.Clamp(b / hit, .5f, 1); p.turned = turn < 0; break; } }
            // the nets
            // many small panels (leaves, strips) get coarser nets each, so that the whole stays about as dear as a plain cape and skirt
            float wider = 1; { float all_ = 0; foreach (int i in list) { float w, h; Size(L[i], P, out w, out h); all_ += Mathf.Max(4, w / .073f + 1) * Mathf.Max(4, h / .073f + 1); } wider = Mathf.Clamp(Mathf.Sqrt(all_ / 480), 1, 1.8f); } int least = wider > 1.15f ? 3 : 4;
            var tri_ = new List<int>(); var mix = new List<float>(); var sh = new List<int>(); foreach (int i in list)
            {
                var p = L[i]; if (p.above >= 0) continue; float wide, tall, more = 0; Size(p, P, out wide, out tall); var low = p.below >= 0 ? L[p.below] : null; if (low != null) { var c_ = low.corner; more = (Way(low, P, c_[1], c_[2]) + Way(low, P, c_[3], c_[0])) / 2; wide = Mathf.Max(wide, Way(low, P, c_[2], c_[3]) * .9f); } int capes = 0; float lowest = 9, highest = -9; foreach (int v in p.v) { if (cape[v]) capes++; lowest = Mathf.Min(lowest, P[v].y); highest = Mathf.Max(highest, P[v].y); }
                var kind = wide < .16f ? Kind.Sash : capes > p.v.Count / 2 && highest > 1.13f ? Kind.Cape : highest - lowest > .45f ? Kind.Coat : Kind.Skirt; { int arms = 0; foreach (int v in p.v) if (Mathf.Abs(P[v].x) > .30f && P[v].y > 1.2f) arms++; if (arms > p.v.Count * .6f) kind = Kind.Sleeve; } if (p.ring) { float x_ = 0; foreach (int v in p.v) x_ += P[v].x / p.v.Count; kind = Mathf.Abs(x_) > .2f ? Kind.Sleeve : lowest > 1.15f ? Kind.Collar : kind; } else if (p.whole && kind == Kind.Skirt && lowest > 1.25f) kind = Kind.Collar; else if (p.whole && kind == Kind.Sash && tall > .4f) { /* the file holds it as far as its tip: no cloth but a wing */ float free_ = 0; foreach (int v in p.v) free_ = Mathf.Max(free_, f[v]); if (free_ < .75f) kind = Kind.Wing; }
                float gap = Feel[(int)kind].gap * wider; var s = new Panel { kind = kind, wide = wide, tall = tall, ring = p.ring, C = p.ring ? Mathf.Clamp(Mathf.RoundToInt(wide / gap), 6, 20) : Mathf.Clamp(Mathf.RoundToInt(wide / gap) + 1, p.whole && wide < .05f ? 2 : least, p.whole ? 24 : 11), R = Mathf.Clamp(Mathf.RoundToInt(tall / gap) + 1, least, 14), at = sh.Count }; int first = 0; if (low != null) { first = Mathf.Clamp(Mathf.RoundToInt(tall * p.cut / gap), 3, 9); s.R = first + Mathf.Clamp(Mathf.RoundToInt(more / gap) + 1, 4, 12); s.tall = tall * p.cut + more; s.first = first; low.panel = panels.Count; } { foreach (int v in p.v) s.most = Mathf.Max(s.most, f[v]); } p.panel = panels.Count; panels.Add(s);
                float cols = s.ring ? s.C : s.C - 1f; for (int a = 0; a < s.C; a++) for (int b = 0; b < s.R; b++) { int t = 0; Vector3 w = Vector3.zero; var z = p; if (low == null) Find(p, a / cols, b / (s.R - 1f), ref t, ref w); else if (b < first) Find(p, a / (s.C - 1f), b / (float)first * p.cut, ref t, ref w); else { z = low; Find(low, low.turned ? 1 - a / (s.C - 1f) : a / (s.C - 1f), (b - first) / (s.R - 1f - first), ref t, ref w); } for (int k = 0; k < 3; k++) { tri_.Add(z.t[t + k]); mix.Add(k == 0 ? w.x : k == 1 ? w.y : w.z); } sh.Add(p.panel); }
            }
            var own_ = new bool[panels.Count]; /* these come with weights that were made for hanging cloth: they stay as they are */ foreach (int i in list) own_[L[i].panel] = L[i].whole; n = sh.Count; sheet = sh.ToArray(); mix3 = mix.ToArray(); tri3 = new int[n * 3]; fre = new float[n]; hang = new int[n]; W = new BoneWeight[n]; for (int i = 0; i < n * 3; i++) { tri3[i] = weldOf[tri_[i]]; fre[i / 3] += f[tri_[i]] * mix3[i]; }
            for (int i = 0; i < n; i++) { hang[i] = -1; W[i] = Blend(d, i, body, !own_[sheet[i]] && (panels[sheet[i]].kind == Kind.Skirt || panels[sheet[i]].kind == Kind.Coat) ? .8f : 0); }
            var list_ = new Dictionary<int, int>();
            // what is laid: the places of every panel. The other side and what is sewn on share them
            var place = new int[G]; for (int i = 0; i < G; i++) place[i] = -1; int ne = 0; foreach (int i in list) foreach (int v in L[i].v) { list_[ne] = v; place[v] = ne++; } evals = ne; ei = new int[ne * 16]; ew = new float[ne * 16]; ea = new float[ne * 16]; ed = new float[ne * 16]; held = new float[ne]; eSheet = new int[ne]; eWeld = new int[ne];
            var R0 = new Vector3[n]; for (int i = 0; i < n * 3; i++) R0[i / 3] += P[tri_[i]] * mix3[i];
            foreach (int i in list) { var p = L[i]; var s = panels[p.panel]; foreach (int v in p.v) { int e = place[v]; eWeld[e] = weldOf[v]; eSheet[e] = p.panel; if (s.first > 0) { if (p.above >= 0) { if (p.turned) p.a[v] = 1 - p.a[v]; p.b[v] = (s.first + p.b[v] * (s.R - 1f - s.first)) / (s.R - 1f); } else p.b[v] = (p.b[v] < p.cut ? p.b[v] / p.cut * s.first : s.first + (p.b[v] - p.cut) * 6) / (s.R - 1f); } Settle(s, R0, P[v], ref p.a[v], ref p.b[v]); Stencil(s, p.a[v], p.b[v], e); } }
            // a panel whose top does not hang from the body (the lower half of a cape) hangs from the panel above it, or it is sewn to the belt after all
            foreach (int i in list)
            {
                var p = L[i]; if (p.above >= 0) { foreach (int v in p.v) held[place[v]] = 0; continue; } var s = panels[p.panel]; for (int a = 0; a < s.C; a++) { int q = s.at + a * s.R; if (fre[q] < .12f) { fre[q] = 0; continue; } var x = Vector3.zero; for (int k = 0; k < 3; k++) x += P[tri_[q * 3 + k]] * mix3[q * 3 + k]; int o = near(x, .09f, g => { int z = L[id[g]].twin >= 0 ? L[id[g]].twin : id[g]; return z != i && L[z].panel >= 0 && L[z].panel < p.panel && place[g] >= 0; }); if (o >= 0 && f[o] > .12f) { hang[q] = place[o]; s.over = Mathf.Max(s.over, L[id[o]].panel); } fre[q] = 0; }
                foreach (int v in p.v) { float h = Mathf.Clamp01(1 - f[v] / .10f); held[place[v]] = s.over >= 0 ? 0 : h * h * (3 - 2 * h); }
                // sewn to the belt though the file lets it swing there: from the seam downwards it gets free
                if (p.low > .12f && s.over < 0) { for (int a = 0; a < s.C; a++) for (int b = 1; b < s.R; b++) fre[s.at + a * s.R + b] = Mathf.Max(.05f, Mathf.Min(fre[s.at + a * s.R + b], b / (s.R - 1f) * 1.8f)); foreach (int v in p.v) { float h = Mathf.Clamp01(1 - p.b[v] * 14); held[place[v]] = h * h * (3 - 2 * h); } }
            }
            // a short piece that lies on a taller skirt from the belt down (a flap, a yoke, an upper tier) is one garment with it: every point of it goes with the skirt right beneath it
            foreach (int i in list)
            {
                var p = L[i]; var s = panels[p.panel]; if (s.kind == Kind.Cape || s.kind == Kind.Sash || s.kind == Kind.Sleeve || s.kind == Kind.Collar || s.kind == Kind.Wing || p.low > .05f) continue; int hit = 0; float under = 0; Func<int, bool> skirt = g => { int z = L[id[g]].twin >= 0 ? L[id[g]].twin : id[g]; return z != i && place[g] >= 0 && L[z].panel >= 0 && !panels[L[z].panel].tier && panels[L[z].panel].kind != Kind.Cape && panels[L[z].panel].kind != Kind.Sash && panels[L[z].panel].tall > s.tall * 1.35f && f[g] >= 0; };
                foreach (int v in p.v) { int o = near(P[v], .08f, skirt); if (o < 0) continue; hit++; var q = P[v]; var x = P[o]; under += (q.x * q.x + q.z * q.z) - (x.x * x.x + x.z * x.z); } bool rides = hit > p.v.Count * .65f && under > 0;
                // or one that lies nearly whole on a single other one, a small apron on a large one
                if (!rides) foreach (int z0 in list) { var t = panels[L[z0].panel]; if (z0 == i || t.tier || L[z0].above >= 0 || t.kind != Kind.Coat && t.kind != Kind.Skirt || t.wide * t.tall < s.wide * s.tall * 1.1f) continue; Func<int, bool> one = g => id[g] == z0; hit = 0; under = 0; foreach (int v in p.v) { int o = near(P[v], .06f, one); if (o < 0) continue; hit++; var q = P[v]; var x = P[o]; under += (q.x * q.x + q.z * q.z) - (x.x * x.x + x.z * x.z); } if (hit > p.v.Count * .8f && under > 0) { rides = true; skirt = one; break; } }
                if (!rides) continue; s.tier = true;
                for (int a = 0; a < s.C; a++) for (int b = 0; b < s.R; b++) { int q = s.at + a * s.R + b, o = near(R0[q], .06f, skirt); if (o < 0) o = near(R0[q], .16f, skirt); if (o >= 0) { hang[q] = place[o]; fre[q] = 0; } }
            }
            Order(R0, body0);
            // where the edge of one panel lies on another they are sewn together: the edge goes with the cloth it lies on. A short skirt all the way down, a long one as far as the hip, so that its slits still open
            foreach (int i in list)
            {
                var s = panels[L[i].panel]; if (L[i].above >= 0 || s.ring || s.tier || s.kind != Kind.Skirt && s.kind != Kind.Coat) continue; int me = L[i].panel; Func<int, bool> before = g => { int z = L[id[g]].twin >= 0 ? L[id[g]].twin : id[g]; int q = L[z].panel; return place[g] >= 0 && q >= 0 && q < me && !panels[q].tier && (panels[q].kind == Kind.Skirt || panels[q].kind == Kind.Coat); };
                for (int e = 0; e < 2; e++) for (int b = 1; b < s.R; b++) { if (s.tall > .45f && b / (s.R - 1f) > .34f) break; int q = s.at + (e == 0 ? 0 : s.C - 1) * s.R + b, o = near(R0[q], .035f, before); if (o < 0) break; sew.Add(q); sew.Add(place[o]); }
            }
            var gone = new bool[G]; var ride = new int[L.Count]; for (int k = 0; k < L.Count; k++) { ride[k] = -1; if (L[k].panel >= 0) continue; if (L[k].twin >= 0) { ride[k] = L[k].twin; continue; } var near_ = new float[panels.Count]; foreach (int z in list) { /* the panel that lies near to most of it, and of two such the outer one */ float q = 0; foreach (int v in L[k].v) { int o = near(P[v], .06f, g => id[g] == z); if (o >= 0) q += 1 / (.02f + (P[o] - P[v]).magnitude); } near_[L[z].panel] = Mathf.Max(near_[L[z].panel], q); }
                float best = 0; foreach (int z in list) { int y = L[z].panel; float q = near_[y]; if (q <= 0) continue; bool half = L[z].above >= 0 || L[z].below >= 0; if (half) { q = 0; foreach (int v in L[k].v) { int o = near(P[v], .06f, g => id[g] == z); if (o >= 0) q += 1 / (.02f + (P[o] - P[v]).magnitude); } } for (int x = 0; x < panels.Count; x++) if (x != y && over[x * panels.Count + y] && near_[x] > .75f * near_[y]) q *= .6f; if (q > best) { best = q; ride[k] = z; } } if (ride[k] >= 0 && Coarse(L[k], L[ride[k]], P)) foreach (int v in L[k].v) gone[v] = true; }
            on = new int[m]; for (int i = 0; i < G; i++) if (place[i] < 0) { int z = ride[id[i]], o = -1; for (float far = .03f; o < 0 && z >= 0 && far < .4f; far *= 2) o = near(P[i], far, g => id[g] == z && place[g] >= 0); place[i] = o >= 0 ? -2 - place[o] : -1; }
            // and the very edges, as they are laid, close the last crack: pairs of places that touch
            foreach (int i in list) { var s = panels[L[i].panel]; if (s.tier || s.kind != Kind.Skirt && s.kind != Kind.Coat) continue; int me = L[i].panel; if (L[i].ring) continue; foreach (int v in L[i].loop) { float row = L[i].b[v]; if (row < .02f || s.tall > .45f && row > .34f || L[i].a[v] > .03f && L[i].a[v] < .97f) continue; int o = near(P[v], .022f, g => { int q = place[g] >= 0 ? L[id[g]].panel : -1; return q >= 0 && q != me && !panels[q].tier && (panels[q].kind == Kind.Skirt || panels[q].kind == Kind.Coat); }); if (o >= 0) { seal.Add(place[v]); seal.Add(place[o]); } } }
            More(d, gone, (p, g) => { int z = ride[id[g]], o = -1; for (float far = .03f; o < 0 && z >= 0 && far < .4f; far *= 2) o = near(p, far, q => id[q] == z && place[q] >= 0); return o < 0 ? -1 : place[o]; }, P); var on_ = on; on = new int[m + (extra != null ? extra.Length / 3 : 0)]; for (int i = m; i < on.Length; i++) on[i] = on_[i];
            for (int i = 0; i < m; i++) { int q = place[d.group[i]]; on[i] = q >= 0 ? q : q == -1 ? -1 : -2 - q; }
            lap = new float[on.Length]; lie = new float[on.Length]; for (int i = 0; i < m; i++) { int g = d.group[i], z = L[id[g]].twin >= 0 ? L[id[g]].twin : id[g]; if (L[z].panel < 0 || on[i] < 0) continue; var s = panels[L[z].panel]; if (s.first == 0) continue; int v = L[id[g]].twin >= 0 ? list_[on[i]] : g; float row = L[z].b[v] * (s.R - 1f), far = Mathf.Abs(row - s.first - .3f) * s.tall / (s.R - 1f); lap[i] = Mathf.Clamp01((.11f - far) / .05f); var n_ = d.low[weldOf[g]]; var x = P[g] - body0; x.y = 0; bool outer = Vector3.Dot(d.N[d.corner[i]], x) > 0; lie[i] = (L[z].above >= 0 ? .005f : 0) - (outer ? 0 : .004f); }
        }
        public bool[] collars; public bool collared; public int[] eWeld; public float[] lap; /* where the two halves of a cape lie on one another: how much a corner is laid flat there; and in lie, how far out it lies then */ public float[] lie;
        // which panels lie over which, inside to outside, and which way out of each is. A cape lies over everything that hangs from the belt
        public bool[] over; public readonly List<int> sew = new List<int>(), seal = new List<int>(); // pairs: a point of a net at the edge of its panel, and the place of another panel that it is sewn to
        void Order(Vector3[] R0, Vector3 hip)
        {
            int k = panels.Count; over = new bool[k * k]; for (int p = 0; p < k; p++) { var s = panels[p]; float o = 0; for (int a = 0; a + 1 < s.C; a++) for (int b = 0; b + 1 < s.R; b++) { int i = s.at + a * s.R + b; var x = R0[i] - hip; x.y = 0; o += Vector3.Dot(Vector3.Cross(R0[i + s.R] - R0[i], R0[i + 1] - R0[i]), x); } s.sign = o < 0 ? -1 : 1; }
            for (int p = 0; p < k; p++) for (int q = 0; q < k; q++)
            {
                if (p == q) continue; var s = panels[p]; var t = panels[q]; bool cp = s.kind == Kind.Cape, cq = t.kind == Kind.Cape; if (s.kind == Kind.Sash || t.kind == Kind.Sash || s.kind == Kind.Wing || t.kind == Kind.Wing || s.kind == Kind.Sleeve || t.kind == Kind.Sleeve || s.kind == Kind.Collar || t.kind == Kind.Collar || cq && !cp) continue; if (cp && !cq) { over[p * k + q] = t.first == 0; continue; } if (cp && cq || t.tier) continue; if (s.tier) { over[p * k + q] = t.kind == Kind.Skirt || t.kind == Kind.Coat; continue; }
                // two panels of a skirt: the one whose points lie further out where they meet
                int hit = 0; float d = 0; for (int i = s.at; i < s.at + s.C * s.R; i++) { float bd = .05f * .05f; int o = -1; for (int j = t.at; j < t.at + t.C * t.R; j++) { float x = (R0[j] - R0[i]).sqrMagnitude; if (x < bd) { bd = x; o = j; } } if (o < 0) continue; hit++; var u = R0[i] - hip; var v = R0[o] - hip; d += Mathf.Sqrt(u.x * u.x + u.z * u.z) - Mathf.Sqrt(v.x * v.x + v.z * v.z); } over[p * k + q] = hit >= 4 && d > 0 && !over[q * k + p];
            }
            // loose pieces: a sleeve hangs outside of whatever is on the hips, a scarf or a sash outside of the skirt or cape it falls over, a shoulder cape over sleeves and scarves' beginnings
            for (int p = 0; p < k; p++) for (int q = 0; q < k; q++)
            {
                if (p == q || over[p * k + q] || over[q * k + p]) continue; var s = panels[p]; var t = panels[q]; if (s.tier || t.tier) continue; bool low = t.kind == Kind.Skirt || t.kind == Kind.Coat; if (s.kind == Kind.Sleeve && (low || t.kind == Kind.Sash) || s.kind == Kind.Collar && t.kind == Kind.Sleeve) { over[p * k + q] = true; continue; } if (s.kind != Kind.Sash || !(low && s.wide < t.wide || t.kind == Kind.Sash && p < q)) continue;
                // where they touch as they were cut, that tells it; two tails of one knot: one of them
                int hit = 0; float d = 0; for (int i = s.at; i < s.at + s.C * s.R; i++) { float bd = .06f * .06f; int o = -1; for (int j = t.at; j < t.at + t.C * t.R; j++) { float x = (R0[j] - R0[i]).sqrMagnitude; if (x < bd) { bd = x; o = j; } } if (o < 0) continue; hit++; var u = R0[i] - hip; var v = R0[o] - hip; d += Mathf.Sqrt(u.x * u.x + u.z * u.z) - Mathf.Sqrt(v.x * v.x + v.z * v.z); }
                if (t.kind == Kind.Sash) { if (hit > 0) { if (d >= 0) over[p * k + q] = true; else over[q * k + p] = true; } } else if (hit > 1 && d < 0) over[q * k + p] = true; else over[p * k + q] = true;
            }
        }
        // a second lining made of a few large pieces, as big as the panel it lies on: it could not follow a fold and would stick out of it. So it is cut finer: every one of its triangles into sixteen.
        // extra: the three corners that each new one lies between, how: how near to each. tri: all triangles of the cloth then
        public int[] extra, tri; public float[] how;
        void More(WearData d, bool[] cut, Func<Vector3, int, int> place, Vector3[] P)
        {
            bool any = false; foreach (bool b in cut) any |= b; if (!any) return; int m = d.corner.Length; const int Q = 4; var T = new List<int>(); var ex = new List<int>(); var hw = new List<float>(); var seat = new List<int>(); var made = new Dictionary<long, int>(); var id = new int[(Q + 1) * (Q + 1)];
            for (int t = 0; t < d.free.Length; t += 3)
            {
                int a = d.free[t], b = d.free[t + 1], c = d.free[t + 2]; if (!cut[d.group[a]]) { T.Add(a); T.Add(b); T.Add(c); continue; }
                for (int i = 0; i <= Q; i++) for (int j = 0; j <= Q - i; j++)
                {
                    int k = Q - i - j, o; if (i == Q) o = b; else if (j == Q) o = c; else if (k == Q) o = a; else
                    {
                        // on an edge two triangles share it
                        int x = i == 0 ? a : b, y = i == 0 ? c : j == 0 ? a : c, n_ = i == 0 ? k : i; long key = -1; if (i == 0 || j == 0 || k == 0) { if (x > y) { int z = x; x = y; y = z; n_ = Q - n_; } key = ((long)x << 34) | ((long)y << 4) | (long)n_; } if (key < 0 || !made.TryGetValue(key, out o))
                        { o = m + ex.Count / 3; ex.Add(a); ex.Add(b); ex.Add(c); hw.Add(k / (float)Q); hw.Add(i / (float)Q); hw.Add(j / (float)Q); var p = (P[d.group[a]] * k + P[d.group[b]] * i + P[d.group[c]] * j) / Q; seat.Add(place(p, d.group[a])); if (key >= 0) made[key] = o; }
                    } id[i * (Q + 1) + j] = o;
                }
                for (int i = 0; i < Q; i++) for (int j = 0; j < Q - i; j++) { int u = id[i * (Q + 1) + j], v = id[(i + 1) * (Q + 1) + j], w = id[i * (Q + 1) + j + 1]; T.Add(u); T.Add(v); T.Add(w); if (i + j < Q - 1) { T.Add(v); T.Add(id[(i + 1) * (Q + 1) + j + 1]); T.Add(w); } }
            }
            extra = ex.ToArray(); how = hw.ToArray(); tri = T.ToArray(); var all_ = new int[m + seat.Count]; for (int i = 0; i < seat.Count; i++) all_[m + i] = seat[i]; on = all_;
        }
        static bool Coarse(Patch a, Patch b, Vector3[] P) { if (a.v.Count > b.v.Count / 6 || a.v.Count < 9) return false; Vector3 lo = P[a.v[0]], hi = lo, l2 = P[b.v[0]], h2 = l2; foreach (int v in a.v) { lo = Vector3.Min(lo, P[v]); hi = Vector3.Max(hi, P[v]); } foreach (int v in b.v) { l2 = Vector3.Min(l2, P[v]); h2 = Vector3.Max(h2, P[v]); } return (hi - lo).magnitude > .8f * (h2 - l2).magnitude; }
        BoneWeight Blend(WearData d, int i, BodyData body, float belt) // belt: so much of what the legs would carry hangs from the hips instead. The legs push a skirt, they do not pull it apart
        {
            int hip = body.Bone("Hips"), l0 = body.Bone("LeftUpperLeg"), l1 = body.Bone("RightUpperLeg"), l2 = body.Bone("LeftLowerLeg"), l3 = body.Bone("RightLowerLeg");
            var s = new Dictionary<int, float>(); Action<int, float> add = (b, w) => { if (w <= 0) return; float o; if (belt > 0 && (b == l0 || b == l1 || b == l2 || b == l3)) { s.TryGetValue(hip, out o); s[hip] = o + w * belt; w *= 1 - belt; } s.TryGetValue(b, out o); s[b] = o + w; }; for (int k = 0; k < 3; k++) { var w = d.W[d.rep[tri3[i * 3 + k]]]; float q = mix3[i * 3 + k]; add(w.boneIndex0, w.weight0 * q); add(w.boneIndex1, w.weight1 * q); add(w.boneIndex2, w.weight2 * q); add(w.boneIndex3, w.weight3 * q); }
            var l = new List<KeyValuePair<int, float>>(s); l.Sort((a, b) => b.Value.CompareTo(a.Value)); while (l.Count < 4) l.Add(new KeyValuePair<int, float>(0, 0)); float all_ = 1 / Mathf.Max(1e-6f, l[0].Value + l[1].Value + l[2].Value + l[3].Value); return new BoneWeight { boneIndex0 = l[0].Key, boneIndex1 = l[1].Key, boneIndex2 = l[2].Key, boneIndex3 = l[3].Key, weight0 = l[0].Value * all_, weight1 = l[1].Value * all_, weight2 = l[2].Value * all_, weight3 = l[3].Value * all_ };
        }
        static float Turn1(float x) { return x - Mathf.Floor(x + .5f); }
        static void Size(Patch p, Vector3[] P, out float wide, out float tall) { if (p.ring) { wide = (p.up + p.down) / 2; tall = p.high; return; } var c = p.corner; wide = (Way(p, P, c[0], c[1]) + Way(p, P, c[2], c[3])) / 2; tall = (Way(p, P, c[1], c[2]) + Way(p, P, c[3], c[0])) / 2; }
        // the rims of a piece: its edges that only one triangle has, as closed loops. null: they are no plain loops
        static List<List<int>> Rims(Patch p)
        {
            var count = new Dictionary<long, int>(); for (int i = 0; i < p.t.Count; i += 3) for (int k = 0; k < 3; k++) { int a = p.t[i + k], b = p.t[i + (k + 1) % 3]; long e = a < b ? (long)a << 32 | (uint)b : (long)b << 32 | (uint)a; int o; count.TryGetValue(e, out o); count[e] = o + 1; }
            var next = new Dictionary<int, List<int>>(); foreach (var e in count) if (e.Value == 1) { int a = (int)(e.Key >> 32), b = (int)(e.Key & 0xffffffff); List<int> l; if (!next.TryGetValue(a, out l)) next[a] = l = new List<int>(); l.Add(b); if (!next.TryGetValue(b, out l)) next[b] = l = new List<int>(); l.Add(a); }
            var o_ = new List<List<int>>(); foreach (var l in next.Values) if (l.Count != 2) return null; var seen = new HashSet<int>(); foreach (int first in next.Keys) { if (seen.Contains(first)) continue; var loop = new List<int>(); int was = -1, at = first; do { loop.Add(at); seen.Add(at); var l = next[at]; int to = l[0] == was ? l[1] : l[0]; was = at; at = to; } while (at != first && loop.Count <= next.Count); o_.Add(loop); } return o_;
        }
        // a closed skin: every point has one opposite it on the other side. What joins such two is the narrow band round the edge; without it two equal sides are left. If that does not come out exactly, the piece is left as it is
        static void Halve(List<Patch> L, int k, int[] id, Vector3[] P, Func<Vector3, float, Func<int, bool>, int> near)
        {
            var p = L[k]; if (p.v.Count < 40 || p.v.Count % 2 != 0) return; var r0 = Rims(p); if (r0 == null || r0.Count > 0) return; var N = new Dictionary<int, Vector3>(); foreach (int v in p.v) N[v] = Vector3.zero; for (int i = 0; i < p.t.Count; i += 3) { int a = p.t[i], b = p.t[i + 1], c = p.t[i + 2]; var q = Vector3.Cross(P[b] - P[a], P[c] - P[a]); N[a] += q; N[b] += q; N[c] += q; }
            var other = new Dictionary<int, int>(); var far = new List<float>(); foreach (int v in p.v) { var nv = N[v]; int o = near(P[v], .05f, g => id[g] == k && g != v && Vector3.Dot(N[g], nv) < 0); other[v] = o; if (o >= 0) far.Add((P[o] - P[v]).magnitude); } if (far.Count < p.v.Count * .8f) return; far.Sort(); float mid = far[far.Count / 2];
            // each only once: the closest pairs first
            var once = new Dictionary<int, int>(); { var can = new List<KeyValuePair<float, long>>(); for (int i = 0; i < p.v.Count; i++) for (int j = i + 1; j < p.v.Count; j++) { int a = p.v[i], b = p.v[j]; float q = (P[a] - P[b]).sqrMagnitude; if (q < mid * mid * 16 && Vector3.Dot(N[a], N[b]) < 0) can.Add(new KeyValuePair<float, long>(q * (1.5f + Vector3.Dot(N[a], N[b]) / Mathf.Max(1e-12f, N[a].magnitude * N[b].magnitude)), (long)a << 32 | (uint)b)); } can.Sort((x, y) => x.Key.CompareTo(y.Key)); foreach (var c in can) { int a = (int)(c.Value >> 32), b = (int)(c.Value & 0xffffffff); if (once.ContainsKey(a) || once.ContainsKey(b)) continue; once[a] = b; once[b] = a; } var rest_ = new List<int>(); foreach (int v in p.v) if (!once.ContainsKey(v)) rest_.Add(v); if (rest_.Count <= p.v.Count / 20) while (rest_.Count > 1) { int a = rest_[0], b = 1; for (int i = 2; i < rest_.Count; i++) if ((P[rest_[i]] - P[a]).sqrMagnitude < (P[rest_[b]] - P[a]).sqrMagnitude) b = i; once[a] = rest_[b]; once[rest_[b]] = a; rest_.RemoveAt(b); rest_.RemoveAt(0); } }
            // or by its sharp edges: a side goes on only where the skin does not turn round a corner
            var face = new Vector3[p.t.Count / 3]; for (int i = 0; i < face.Length; i++) { var q = Vector3.Cross(P[p.t[i * 3 + 1]] - P[p.t[i * 3]], P[p.t[i * 3 + 2]] - P[p.t[i * 3]]); face[i] = q / Mathf.Max(1e-12f, q.magnitude); } var edge = new Dictionary<long, int>(); var pairs = new List<int>(); for (int i = 0; i < p.t.Count; i++) { int a = p.t[i], b = p.t[i / 3 * 3 + (i + 1) % 3], o; long e = a < b ? (long)a << 32 | (uint)b : (long)b << 32 | (uint)a; if (edge.TryGetValue(e, out o)) { pairs.Add(o); pairs.Add(i / 3); } else edge[e] = i / 3; }
            foreach (float most in new[] { 1.6f, 2.5f, 1.2f, 4, -.5f, -.35f, -.65f, -.2f, -.8f, 10, 9.5f, 9.3f, 9.1f, 9.7f })
            {
                var up = new Dictionary<int, int>(); foreach (int v in p.v) up[v] = v; Func<int, int> of = v => { while (up[v] != v) v = up[v] = up[up[v]]; return v; }; var keep = new List<int>();
                if (most > 0 && most < 9) { Func<int, int, bool> pair = (a, b) => (other[a] == b || other[b] == a) && (P[a] - P[b]).magnitude < mid * most; for (int i = 0; i < p.t.Count; i += 3) if (!pair(p.t[i], p.t[i + 1]) && !pair(p.t[i + 1], p.t[i + 2]) && !pair(p.t[i], p.t[i + 2])) keep.Add(i); }
                else
                {
                    Func<int, bool> band = i => { if (most < 0) return false; int a = p.t[i * 3], b = p.t[i * 3 + 1], c = p.t[i * 3 + 2], o; return once.TryGetValue(a, out o) && (o == b || o == c) || once.TryGetValue(b, out o) && o == c; }; float bend = most < 0 ? -most : most == 10 ? -2 : most - 9; var g = new int[face.Length]; for (int i = 0; i < g.Length; i++) g[i] = i; Func<int, int> top = i => { while (g[i] != i) i = g[i] = g[g[i]]; return i; }; for (int i = 0; i < pairs.Count; i += 2) if (Vector3.Dot(face[pairs[i]], face[pairs[i + 1]]) > bend && !band(pairs[i]) && !band(pairs[i + 1])) g[top(pairs[i])] = top(pairs[i + 1]); var n = new Dictionary<int, int>(); for (int i = 0; i < g.Length; i++) { int q, h = top(i); n.TryGetValue(h, out q); n[h] = q + 1; } int m0 = -1, m1 = -1; foreach (int h in n.Keys) if (m0 < 0 || n[h] > n[m0]) { m1 = m0; m0 = h; } else if (m1 < 0 || n[h] > n[m1]) m1 = h; for (int i = 0; i < g.Length; i++) { int h = top(i); if (h == m0 || h == m1) keep.Add(i * 3); }
                }
                foreach (int i in keep) { up[of(p.t[i + 1])] = of(p.t[i]); up[of(p.t[i + 2])] = of(p.t[i]); }
                var size = new Dictionary<int, int>(); foreach (int v in p.v) { int q; size.TryGetValue(of(v), out q); size[of(v)] = q + 1; } int s0 = -1, s1 = -1; foreach (int h in size.Keys) if (s0 < 0 || size[h] > size[s0]) { s1 = s0; s0 = h; } else if (s1 < 0 || size[h] > size[s1]) s1 = h; if (s1 < 0 || size[s0] + size[s1] < p.v.Count * .85f) continue;
                // the few that stand alone: opposite their partner. Then every triangle with all three corners on one side belongs to it
                var sideOf = new Dictionary<int, int>(); foreach (int v in p.v) sideOf[v] = of(v) == s0 ? 0 : of(v) == s1 ? 1 : -1; foreach (int v in p.v) { int o; if (sideOf[v] < 0 && once.TryGetValue(v, out o) && sideOf[o] >= 0) sideOf[v] = 1 - sideOf[o]; } var tell = new Dictionary<int, int>(); for (int i = 0; i < p.t.Count; i += 3) for (int c = 0; c < 3; c++) { int v = p.t[i + c]; if (sideOf[v] >= 0) continue; for (int e = 1; e < 3; e++) { int o = sideOf[p.t[i + (c + e) % 3]], q; if (o < 0) continue; tell.TryGetValue(v, out q); tell[v] = q + (o == 0 ? 1 : -1); } } foreach (var c in tell) { int o; if (sideOf[c.Key] >= 0 || !once.TryGetValue(c.Key, out o)) continue; int q; tell.TryGetValue(o, out q); bool first = c.Value > q; sideOf[c.Key] = first ? 0 : 1; sideOf[o] = first ? 1 : 0; } int n0 = 0; bool two = true; foreach (int v in p.v) { if (sideOf[v] == 0) n0++; if (sideOf[v] < 0) two = false; } if (!two || n0 * 2 != p.v.Count) continue;
                var A = new Patch { low = p.low, whole = true }; var B = new Patch { low = p.low, whole = true, twin = k }; foreach (int v in p.v) (sideOf[v] == 0 ? A : B).v.Add(v); for (int i = 0; i < p.t.Count; i += 3) { int o = sideOf[p.t[i]]; if (sideOf[p.t[i + 1]] != o || sideOf[p.t[i + 2]] != o) continue; var q = o == 0 ? A : B; q.t.Add(p.t[i]); q.t.Add(p.t[i + 1]); q.t.Add(p.t[i + 2]); } var ra = Rims(A); var rb = Rims(B); if (ra == null || rb == null || ra.Count != rb.Count || ra.Count < 1 || ra.Count > 2) continue; A.ring = B.ring = ra.Count == 2; A.loop = ra[0]; B.loop = rb[0]; foreach (int v in B.v) id[v] = L.Count; L[k] = A; L.Add(B); return;
            }
            Failed++;
        }
        public static int Failed; // closed skins that could not be taken apart, for tests
        // the corners of such a side: the row that is held is the upper edge, and the sides are equally long
        static bool Held(Patch p, float[] f)
        {
            var l = p.loop; int N = l.Count; if (N < 8 || N % 2 != 0) return false; int from = -1, most = 0; for (int i = 0; i < N; i++) { if (f[l[i]] > p.low + .02f || f[l[(i + N - 1) % N]] <= p.low + .02f) continue; int n = 0; while (n < N && f[l[(i + n) % N]] <= p.low + .02f) n++; if (n > most) { most = n; from = i; } } if (from < 0 || most < 2 || most > N / 2 - 1) return false;
            var o = new List<int>(); for (int i = 0; i < N; i++) o.Add(l[(from + i) % N]); p.loop = o; p.corner = new[] { 0, most - 1, N / 2, N / 2 + most - 1 }; return true;
        }
        // the same as Flat for what goes all the way round: a runs round it, b from the seam to the hem
        static void Round(Patch p, int G, Vector3[] P, float[] f)
        {
            p.a = new float[G]; p.b = new float[G]; var r = Rims(p); Func<List<int>, float> mean = l => { float s = 0; foreach (int v in l) s += f[v] / l.Count; return s; }; var U = r[0]; var D = r[1]; if (mean(U) > mean(D)) { U = r[1]; D = r[0]; } Func<List<int>, Vector3> mid = l => { var s = Vector3.zero; foreach (int v in l) s += P[v] / l.Count; return s; }; Func<List<int>, float> len = l => { float s = 0; for (int i = 0; i < l.Count; i++) s += (P[l[(i + 1) % l.Count]] - P[l[i]]).magnitude; return s; };
            Vector3 cu = mid(U), cd = mid(D), ax = (cd - cu) / Mathf.Max(1e-5f, (cd - cu).magnitude), ex = Vector3.Cross(ax, Mathf.Abs(ax.z) < .8f ? new Vector3(0, 0, 1) : new Vector3(0, 1, 0)); ex /= ex.magnitude; var ey = Vector3.Cross(ax, ex); Func<int, float> ang = v => { float y = Vector3.Dot(P[v] - cu, ax); var c = cu + (cd - cu) * Mathf.Clamp01(y / Mathf.Max(1e-5f, (cd - cu).magnitude)); return Mathf.Atan2(Vector3.Dot(P[v] - c, ey), Vector3.Dot(P[v] - c, ex)) / (2 * Mathf.PI); };
            Func<List<int>, float> way = l => { float s = 0; for (int i = 0; i < l.Count; i++) s += Turn1(ang(l[(i + 1) % l.Count]) - ang(l[i])); return s; }; if (way(U) < 0) U.Reverse(); if (way(D) < 0) D.Reverse(); int K = U.Count; for (int i = 0; i < K; i++) { p.a[U[i]] = i / (float)K; p.b[U[i]] = 0; }
            // the angle, told in the measure of the upper rim
            Func<int, float> told = v => { float x = ang(v); int best = 0; float bd = 9; for (int i = 0; i < K; i++) { float q = Mathf.Abs(Turn1(ang(U[i]) - x)); if (q < bd) { bd = q; best = i; } } return best / (float)K; };
            float sx = 0, sy = 0; for (int i = 0; i < D.Count; i++) { float q = (told(D[i]) - i / (float)D.Count) * 2 * Mathf.PI; sx += Mathf.Cos(q); sy += Mathf.Sin(q); } float off = Mathf.Atan2(sy, sx) / (2 * Mathf.PI); if (D.Count == K) off = Mathf.Round(off * K) / K; for (int i = 0; i < D.Count; i++) { float x = off + i / (float)D.Count; p.a[D[i]] = x - Mathf.Floor(x); p.b[D[i]] = 1; }
            var rim = new HashSet<int>(U); foreach (int v in D) rim.Add(v); var by = new Dictionary<int, HashSet<int>>(); for (int i = 0; i < p.t.Count; i += 3) for (int k = 0; k < 3; k++) { int a = p.t[i + k]; HashSet<int> s; if (!by.TryGetValue(a, out s)) by[a] = s = new HashSet<int>(); s.Add(p.t[i + (k + 1) % 3]); s.Add(p.t[i + (k + 2) % 3]); } var inn = new List<int>(); foreach (int v in p.v) if (!rim.Contains(v)) { inn.Add(v); p.a[v] = told(v); p.b[v] = .5f; }
            for (int it = 0; it < 500; it++) { float top = 0; foreach (int v in inn) { float a = 0, b = 0; int c = 0; foreach (int q in by[v]) { a += Turn1(p.a[q] - p.a[v]); b += p.b[q]; c++; } a = a / c * 1.6f; b = (b / c - p.b[v]) * 1.6f; p.a[v] += a; p.b[v] += b; top = Mathf.Max(top, Mathf.Max(Mathf.Abs(a), Mathf.Abs(b))); } if (top < 1e-5f) break; } foreach (int v in inn) p.a[v] -= Mathf.Floor(p.a[v]);
            p.loop = U; p.up = len(U); p.down = len(D); float h = 0; foreach (int v in U) { float bd = 9; foreach (int q in D) if (Mathf.Abs(Turn1(p.a[q] - p.a[v])) < .5f / K + 1e-4f) bd = Mathf.Min(bd, (P[q] - P[v]).magnitude); h += (bd < 9 ? bd : (cd - cu).magnitude) / K; } p.high = h;
        }
        // the rim of a piece, and its four corners: first those of the side that is held most
        static void Corners(Patch p, Vector3[] P, float[] f)
        {
            var count = new Dictionary<long, int>(); Func<int, int, long> E = (a, b) => a < b ? (long)a << 32 | (uint)b : (long)b << 32 | (uint)a; var ang = new Dictionary<int, float>(); for (int i = 0; i < p.t.Count; i += 3) for (int k = 0; k < 3; k++) { int a = p.t[i + k], b = p.t[i + (k + 1) % 3], c = p.t[i + (k + 2) % 3]; int o; count.TryGetValue(E(a, b), out o); count[E(a, b)] = o + 1; Vector3 u = P[b] - P[a], v = P[c] - P[a]; float q; ang.TryGetValue(a, out q); ang[a] = q + Mathf.Acos(Mathf.Clamp(Vector3.Dot(u, v) / Mathf.Max(1e-9f, u.magnitude * v.magnitude), -1, 1)); }
            var next = new Dictionary<int, List<int>>(); foreach (var e in count) if (e.Value == 1) { int a = (int)(e.Key >> 32), b = (int)(e.Key & 0xffffffff); List<int> l; if (!next.TryGetValue(a, out l)) next[a] = l = new List<int>(); l.Add(b); if (!next.TryGetValue(b, out l)) next[b] = l = new List<int>(); l.Add(a); }
            if (next.Count < 12) return; foreach (var l in next.Values) if (l.Count != 2) return; int first = -1; foreach (int k in next.Keys) { first = k; break; } var loop = new List<int> { first }; int was = -1, at = first; while (true) { var l = next[at]; int to = l[0] == was ? l[1] : l[0]; if (to == first) break; loop.Add(to); was = at; at = to; if (loop.Count > next.Count) return; } if (loop.Count != next.Count) return; // more than one rim: a tube, a ring
            int N = loop.Count; var can = new List<int>(); for (int i = 0; i < N; i++) can.Add(i); can.Sort((a, b) => ang[loop[a]].CompareTo(ang[loop[b]])); if (can.Count > 14) can.RemoveRange(14, can.Count - 14); can.Sort(); float bs = 1e9f; int[] best = null; for (int a = 0; a < can.Count; a++) for (int b = a + 1; b < can.Count; b++) for (int c = b + 1; c < can.Count; c++) for (int e = c + 1; e < can.Count; e++) { int s1 = can[b] - can[a], s2 = can[c] - can[b], s3 = can[e] - can[c], s4 = N - can[e] + can[a]; float s = (ang[loop[can[a]]] + ang[loop[can[b]]] + ang[loop[can[c]]] + ang[loop[can[e]]]) / 1.57f + 3 * (Mathf.Abs(s1 - s3) + Mathf.Abs(s2 - s4)) / (float)N + (Mathf.Min(Mathf.Min(s1, s2), Mathf.Min(s3, s4)) < N * .06f ? 9 : 0); if (s < bs) { bs = s; best = new[] { can[a], can[b], can[c], can[e] }; } }
            if (best == null || bs > 9) return; int top = 0; float low = 9; for (int k = 0; k < 4; k++) { float s = 0; int q = 0, a = best[k], b = best[(k + 1) % 4]; for (int i = a; ; i = (i + 1) % N) { s += f[loop[i]] - P[loop[i]].y * .01f; q++; if (i == b) break; } s /= q; if (s < low) { low = s; top = k; } }
            p.loop = new List<int>(); for (int i = 0; i < N; i++) p.loop.Add(loop[(best[top] + i) % N]); p.corner = new int[4]; for (int k = 0; k < 4; k++) p.corner[k] = (best[(top + k) % 4] - best[top] + N) % N;
        }
        static float Way(Patch p, Vector3[] P, int a, int b) { float s = 0; int N = p.loop.Count; for (int i = a; i != b; i = (i + 1) % N) s += (P[p.loop[(i + 1) % N]] - P[p.loop[i]]).magnitude; return s; }
        // spreads a piece out flat: a runs from side to side, b from the seam to the hem, as evenly as its corners lie
        static void Flat(Patch p, int G)
        {
            p.a = new float[G]; p.b = new float[G]; int N = p.loop.Count; var rim = new HashSet<int>(p.loop); for (int k = 0; k < 4; k++) { int a = p.corner[k], b = p.corner[(k + 1) % 4], l = (b - a + N) % N; for (int i = 0; i < l; i++) { float u = i / (float)l; int v = p.loop[(a + i) % N]; p.a[v] = k == 0 ? u : k == 1 ? 1 : k == 2 ? 1 - u : 0; p.b[v] = k == 0 ? 0 : k == 1 ? u : k == 2 ? 1 : 1 - u; } }
            var by = new Dictionary<int, HashSet<int>>(); for (int i = 0; i < p.t.Count; i += 3) for (int k = 0; k < 3; k++) { int a = p.t[i + k]; HashSet<int> s; if (!by.TryGetValue(a, out s)) by[a] = s = new HashSet<int>(); s.Add(p.t[i + (k + 1) % 3]); s.Add(p.t[i + (k + 2) % 3]); } var inn = new List<int>(); foreach (int v in p.v) if (!rim.Contains(v)) { inn.Add(v); p.a[v] = p.b[v] = .5f; } var nb = new int[inn.Count][]; for (int i = 0; i < nb.Length; i++) { nb[i] = new int[by[inn[i]].Count]; by[inn[i]].CopyTo(nb[i]); }
            for (int it = 0; it < 400; it++) { float most = 0; for (int i = 0; i < nb.Length; i++) { float a = 0, b = 0; var l = nb[i]; for (int k = 0; k < l.Length; k++) { a += p.a[l[k]]; b += p.b[l[k]]; } int v = inn[i]; float da = (a / l.Length - p.a[v]) * 1.8f, db = (b / l.Length - p.b[v]) * 1.8f; p.a[v] += da; p.b[v] += db; most = Mathf.Max(most, Mathf.Max(Mathf.Abs(da), Mathf.Abs(db))); } if (most < 1e-5f) break; }
        }
        static void Find(Patch p, float a, float b, ref int at, ref Vector3 w)
        {
            float best = 1e9f; for (int t = 0; t < p.t.Count; t += 3) { int i = p.t[t], j = p.t[t + 1], k = p.t[t + 2]; float ai = p.a[i], aj = p.a[j], ak = p.a[k]; if (p.ring) { ai = a + Turn1(ai - a); aj = ai + Turn1(aj - ai); ak = ai + Turn1(ak - ai); } float x1 = aj - ai, y1 = p.b[j] - p.b[i], x2 = ak - ai, y2 = p.b[k] - p.b[i], D = x1 * y2 - x2 * y1; if (Mathf.Abs(D) < 1e-9f) continue; float x = a - ai, y = b - p.b[i], u = (x * y2 - x2 * y) / D, v = (x1 * y - x * y1) / D, off = Mathf.Max(0, -u) + Mathf.Max(0, -v) + Mathf.Max(0, u + v - 1); if (off < best) { best = off; at = t; w = new Vector3(1 - u - v, u, v); } }
            w = new Vector3(Mathf.Max(0, w.x), Mathf.Max(0, w.y), Mathf.Max(0, w.z)); w /= w.x + w.y + w.z;
        }
        // how much each point of the net adds to a place: a smooth surface, that ends exactly at its rim
        static void Row(float x, int n, int[] at, float[] w, float[] g, bool ring = false)
        {
            if (ring) { int k_ = Mathf.FloorToInt(x); float t_ = x - k_, s_ = 1 - t_; w[0] = s_ * s_ * s_ / 6; w[1] = (3 * t_ * t_ * t_ - 6 * t_ * t_ + 4) / 6; w[2] = (3 * s_ * s_ * s_ - 6 * s_ * s_ + 4) / 6; w[3] = t_ * t_ * t_ / 6; g[0] = -s_ * s_ / 2; g[1] = (3 * t_ * t_ - 4 * t_) / 2; g[2] = (-3 * s_ * s_ + 4 * s_) / 2; g[3] = t_ * t_ / 2; for (int i = 0; i < 4; i++) at[i] = ((k_ - 1 + i) % n + n) % n; return; }
            int k = Mathf.Clamp((int)x, 0, n - 2); float t = x - k, s = 1 - t; float[] W_ = { s * s * s / 6, (3 * t * t * t - 6 * t * t + 4) / 6, (3 * s * s * s - 6 * s * s + 4) / 6, t * t * t / 6 }, G_ = { -s * s / 2, (3 * t * t - 4 * t) / 2, (-3 * s * s + 4 * s) / 2, t * t / 2 }; for (int i = 0; i < 4; i++) { at[i] = Mathf.Clamp(k - 1 + i, 0, n - 1); w[i] = g[i] = 0; }
            Action<int, float, float> put = (q, a, b) => { for (int i = 0; i < 4; i++) if (at[i] == q) { w[i] += a; g[i] += b; return; } }; for (int i = 0; i < 4; i++) { int q = k - 1 + i; if (q < 0) { put(0, 2 * W_[i], 2 * G_[i]); put(1, -W_[i], -G_[i]); } else if (q >= n) { put(n - 1, 2 * W_[i], 2 * G_[i]); put(n - 2, -W_[i], -G_[i]); } else put(q, W_[i], G_[i]); }
        }
        // the spot of the smooth surface that a place really lies on, where its rim is notched or its rows are pressed together
        static void Settle(Panel s, Vector3[] R, Vector3 p, ref float a, ref float b)
        {
            lock (ia) for (int it = 0; it < 7; it++)
            {
                Row(a * (s.ring ? s.C : s.C - 1), s.C, ia, wa, ga, s.ring); Row(b * (s.R - 1), s.R, ib, wb, gb); Vector3 x = Vector3.zero, u = x, v = x; for (int i = 0; i < 4; i++) for (int j = 0; j < 4; j++) { var q = R[s.at + ia[i] * s.R + ib[j]]; x += q * (wa[i] * wb[j]); u += q * (ga[i] * wb[j]); v += q * (wa[i] * gb[j]); }
                var d = p - x; float uu = Vector3.Dot(u, u) + 1e-6f, vv = Vector3.Dot(v, v) + 1e-6f, uv = Vector3.Dot(u, v), D = uu * vv - uv * uv; if (D < 1e-9f) return; float du = Vector3.Dot(d, u), dv = Vector3.Dot(d, v), da = Mathf.Clamp((du * vv - dv * uv) / D, -.6f, .6f) / (s.ring ? s.C : s.C - 1), db = Mathf.Clamp((dv * uu - du * uv) / D, -.6f, .6f) / (s.R - 1); a = s.ring ? a + da - Mathf.Floor(a + da) : Mathf.Clamp01(a + da); b = Mathf.Clamp01(b + db); if (Mathf.Abs(da) + Mathf.Abs(db) < .002f) return;
            }
        }
        static readonly int[] ia = new int[4], ib = new int[4]; static readonly float[] wa = new float[4], wb = new float[4], ga = new float[4], gb = new float[4];
        void Stencil(Panel s, float a, float b, int e) { lock (ia) { Row(s.ring ? a * s.C : Mathf.Clamp01(a) * (s.C - 1), s.C, ia, wa, ga, s.ring); Row(Mathf.Clamp01(b) * (s.R - 1), s.R, ib, wb, gb); for (int i = 0; i < 4; i++) for (int j = 0; j < 4; j++) { int q = e * 16 + i * 4 + j; ei[q] = s.at + ia[i] * s.R + ib[j]; ew[q] = wa[i] * wb[j]; ea[q] = ga[i] * wb[j]; ed[q] = wa[i] * gb[j]; } } }
    }

    // what holds two points of a net together. k: how firmly. only: 0 always, 1 only when too far apart, -1 only when too near
    public struct Stitch { public int a, b, only; public float l, k; }
    // a wall seen from its middle (chest, hips), or all round and along a limb. The rest is where it was and is
    public struct Solid { public Vector3 c0, c1, c, cw; public Quaternion q0, q1; public Vector3 x, y, z, xw, yw, zw; public float len, big; public int at, limb; } /* big: no part of it lies further out than this */
    public struct Bead { public float hold, up, air, calm, bend, wave, a, b, line, fre; public Vector3 rest, outw; public int right, left, above, below, root, hang, sheet, lids; public uint walls; public float limit, side, sway, lr, lb, outer, inner, sign, web, down, carry; public bool tier, collar, under; public float bust; /* of a shoulder cape: how much it lies over the bust, which swings by itself */ }

    [BurstCompile(FloatMode = FloatMode.Fast, DisableSafetyChecks = true)]
    public struct Folding : IJob
    {
        public const int Nt = 7, Na = 16;
        public int n, steps, evals, corners, rounds, ahead; public float H, clock, wind, floor, speed, bob; public bool lay, fine; public Vector3 down, windTo, goes; // goes: how the body moves on, evenly
        [ReadOnly] public NativeArray<Bead> B; [ReadOnly] public NativeArray<Stitch> K; public NativeArray<Solid> S; [ReadOnly] public NativeArray<Vector4> wall; [ReadOnly] public NativeArray<float> tube, clear; [ReadOnly] public NativeArray<Vector3> T0, T1; public NativeArray<Vector3> X, V, Y, N, hitN, hitV; public NativeArray<byte> hit; [ReadOnly] public NativeArray<byte> inner;
        public NativeArray<Vector4> lid; public int hairs; // hair that lies on it: it may not come out further than this
        // laying
        [ReadOnly] public NativeArray<int> ei, on; [ReadOnly] public NativeArray<float> ew, ea, ed, held; public NativeArray<Vector3> E, Ea, Ed, En; [ReadOnly] public NativeArray<Vector3> off, face, hangOff, cp, cn, bx, by, bz, bt, hair; [ReadOnly] public NativeArray<int> ji; [ReadOnly] public NativeArray<float> jw, hairThick; public NativeArray<Vector3> op, no; [ReadOnly] public NativeArray<uint> eWalls; [ReadOnly] public NativeArray<byte> over; public int sheets; [ReadOnly] public NativeArray<int> link, span, sheetOf, sew; [ReadOnly] public NativeArray<int> seal; [ReadOnly] public NativeArray<Vector3> sewOff, sealOff; public NativeArray<Vector4> mid; // link: left, right, above, below. span: where the net of a panel begins, its columns and rows. thick: outwards, inwards, how free, of an upper tier. way: which side of a face is out
         public NativeArray<uint> act; /* the walls each point can reach in this picture */ public NativeArray<int> contact; public NativeArray<Vector3> Lp; [ReadOnly] public NativeArray<float> thick, way; [ReadOnly] public NativeArray<int> dom; // contact: for every point the face it lies on, the face of a cape above it, the face of another panel above it; -1 none
        static float Sq(float x) { return (float)Math.Sqrt(x); } static float Dot(Vector3 a, Vector3 b) { return a.x * b.x + a.y * b.y + a.z * b.z; } static float Cl(float x) { return x < 0 ? 0 : x > 1 ? 1 : x; } static float Abs(float x) { return x < 0 ? -x : x; } static float Sin(float x) { return (float)Math.Sin(x); }
        static Vector3 V3(float x, float y, float z) { return new Vector3(x, y, z); } static Vector3 Cross(Vector3 u, Vector3 v) { return V3(u.y * v.z - u.z * v.y, u.z * v.x - u.x * v.z, u.x * v.y - u.y * v.x); } static Vector3 Unit(Vector3 v) { float m = Dot(v, v); return m > 1e-14f ? v * (1 / Sq(m)) : V3(0, 0, 0); }
        public void Execute()
        {
            for (int i = 0; i < n; i++) act[i] = ahead > 0 ? ~0u : 0; Near(); Lids(); Vector3 g0 = goes; if (ahead > 0) { /* just put on: it has long come to rest when it is first seen */ float h = H; H = 1 / 90f; goes = V3(0, 0, 0); for (int j = 0; j < S.Length; j++) { var k = S[j]; k.cw = k.c = k.c1; k.xw = k.x = k.q1 * V3(1, 0, 0); k.yw = k.y = k.q1 * V3(0, 1, 0); k.zw = k.z = k.q1 * V3(0, 0, 1); S[j] = k; } for (int s = 0; s < ahead; s++) { if (s % 4 == 0) Near(); Step(1, clock); for (int i = 0; i < n; i++) V[i] = V[i] * .93f; } H = h; goes = g0; }
            Reach();
            for (int s = 1; s <= steps; s++)
            {
                float u = s / (float)steps; for (int j = 0; j < S.Length; j++) { var k = S[j]; if (s == 1) { k.cw = k.c0; k.xw = k.q0 * V3(1, 0, 0); k.yw = k.q0 * V3(0, 1, 0); k.zw = k.q0 * V3(0, 0, 1); } else { k.cw = k.c; k.xw = k.x; k.yw = k.y; k.zw = k.z; } var q = Q3.Mix(k.q0, k.q1, u); k.c = k.c0 + (k.c1 - k.c0) * u; k.x = q * V3(1, 0, 0); k.y = q * V3(0, 1, 0); k.z = q * V3(0, 0, 1); S[j] = k; }
                if (s > 1 && s % 3 == 1) Near(); Step(u, clock + s * H);
            }
            if (steps == 0) for (int j = 0; j < S.Length; j++) { var k = S[j]; k.c = k.c1; k.x = k.q1 * V3(1, 0, 0); k.y = k.q1 * V3(0, 1, 0); k.z = k.q1 * V3(0, 0, 1); S[j] = k; }
            if (lay) Lay();
        }
        // how deep a place lies in a wall, and which way is out. far: more than this away does not matter
        bool In(ref Solid b, Vector3 p, float more, out float deep, out Vector3 way, out Vector3 l)
        {
            var d = p - b.c; l = V3(Dot(d, b.x), Dot(d, b.y), Dot(d, b.z)); deep = 0; way = V3(0, 0, 0);
            if (b.limb == 0)
            {
                if (Dot(l, l) > .30f) return false; float m = Abs(l.x) + Abs(l.y) + Abs(l.z) + 1e-9f, a = l.x / m, c = l.z / m; if (l.y < 0) { float e = (1 - Abs(c)) * (a < 0 ? -1 : 1); c = (1 - Abs(a)) * (c < 0 ? -1 : 1); a = e; }
                const int M = Shells.N + 2; a = (a + 1) * .5f * Shells.N + .5f; c = (c + 1) * .5f * Shells.N + .5f; int i = (int)a, j = (int)c; i = i > Shells.N ? Shells.N : i; j = j > Shells.N ? Shells.N : j; a -= i; c -= j; int o = b.at + j * M + i; Vector4 p0 = wall[o], p1 = wall[o + 1], p2 = wall[o + M], p3 = wall[o + M + 1]; float w0 = (1 - a) * (1 - c), w1 = a * (1 - c), w2 = (1 - a) * c, w3 = a * c, x = p0.x * w0 + p1.x * w1 + p2.x * w2 + p3.x * w3, y = p0.y * w0 + p1.y * w1 + p2.y * w2 + p3.y * w3, z = p0.z * w0 + p1.z * w1 + p2.z * w2 + p3.z * w3, w = p0.w * w0 + p1.w * w1 + p2.w * w2 + p3.w * w3, nl = 1 / Sq(x * x + y * y + z * z + 1e-9f);
                deep = (w - (x * l.x + y * l.y + z * l.z)) * nl + more; if (deep <= 0) return false; way = (b.x * x + b.y * y + b.z * z) * nl; return true;
            }
            // along a limb: y runs along it
            float t = l.y / b.len; if (t < -.02f && b.limb == 1 || t > 1.25f) return false; float tc = Cl(t), ax = l.y - tc * b.len, r2 = l.x * l.x + l.z * l.z + ax * ax; if (r2 > .05f) return false; float rr = Abs(l.x) + Abs(l.z) + 1e-9f, g = l.x / rr; g = l.z < 0 ? 2 - g : g; g = (g < 0 ? g + 4 : g) * (Na / 4f); int gi = (int)g; g -= gi; gi = gi >= Na ? gi - Na : gi; int gj = gi + 1 >= Na ? 0 : gi + 1; float tt = tc * (Nt - 1); int ti = (int)tt; ti = ti > Nt - 2 ? Nt - 2 : ti; tt -= ti; int q = b.at + ti * Na; float R = (tube[q + gi] * (1 - g) + tube[q + gj] * g) * (1 - tt) + (tube[q + Na + gi] * (1 - g) + tube[q + Na + gj] * g) * tt; float D = Sq(r2); deep = R + more - D; if (deep <= 0 || D < 1e-5f) return false; way = (b.x * l.x + b.y * ax + b.z * l.z) * (1 / D); return true;
        }
        // most walls are nowhere near most of the cloth: asked once a picture, with room for how fast both move
        void Reach()
        {
            int ns = S.Length; float dt = steps * H; for (int i = 0; i < n; i++)
            {
                var b = B[i]; if (b.fre <= 0) { act[i] = b.walls; continue; } var x = X[i]; var x1 = x + V[i] * dt; float room = .045f + Sq(Dot(V[i], V[i])) * dt * .5f; uint a = 0; for (int j = 0; j < ns; j++) { if ((b.walls >> j & 1) == 0) continue; var s = S[j]; if (s.len < 0) continue; float far = s.big + room; var way = s.c1 - s.c0; far += Sq(Dot(way, way)); if (s.limb == 0) { var d = x1 - s.c1; if (Dot(d, d) < far * far) a |= 1u << j; } else { var y = s.q1 * V3(0, 1, 0); var d = x1 - s.c1; float t = Dot(d, y); t = t < 0 ? 0 : t > s.len ? s.len : t; d -= y * t; float turn = 1 - Dot(y, s.q0 * V3(0, 1, 0)); far += s.len * Sq(turn > 0 ? 2 * turn : 0); if (Dot(d, d) < far * far) a |= 1u << j; } } act[i] = a;
            }
        }
        void Step(float u, float clock)
        {
            float gust = .55f + .30f * Sin(clock * .83f) + .22f * Sin(clock * 1.9f + 1.3f), blow = wind * gust; int m = K.Length; const float g = 9.8f;
            // which way every place of the cloth faces: the air pushes against that
            for (int i = 0; i < n; i++) { var b = B[i]; N[i] = Unit(Cross(X[b.right] - X[b.left], X[b.below] - X[b.above])); }
            for (int i = 0; i < n; i++)
            {
                var b = B[i]; var goal = T0[i] + (T1[i] - T0[i]) * u; hit[i] = 0; Y[i] = X[i]; if (b.fre <= 0) { if (b.hang >= 0) goal = Hung(b.hang, i); V[i] = (goal - X[i]) * (1 / H); X[i] = goal; continue; }
                var x = X[i]; var v = V[i]; if (contact[i * 4 + 1] >= 0) { b.air *= .4f; b.wave = 0; b.calm *= 1.6f; } var to = goal - x; float d2 = Dot(to, to), near = 1 / (1 + d2 * 90); near *= near;
                // its weight; while it hangs where it was cut to hang, the cut carries most of it
                var a = down * (g * (1 - b.up * near)) + to * b.hold; var rel = windTo * blow - v - goes * b.carry; float sp = Sq(Dot(rel, rel)), push = Dot(rel, N[i]);
                // a wave that runs down the cloth, the quicker and stronger the faster the air goes by
                float fl = b.wave * (sp < 7 ? sp : 7) * (Sin(clock * 5.3f - b.line * 8 + b.a * 2.1f) + .7f * Sin(clock * 8.9f - b.line * 13 - b.a * 4.7f + b.sheet)) * .16f;
                a += N[i] * (push * 3.4f / (1 + Abs(push) * .36f) * b.air + fl) + rel * (.8f * b.air / (1 + sp * .12f));
                // it does not turn over and stand on its head
                { float over = -Dot(x - X[b.root], down) - .10f * b.line; if (over > 0) a += (down + Out(i)) * (over * 90); }
                // nor does it drift off to one side for long
                if (b.side > 0) { var sx = S[1].x; a += sx * (Dot(to, sx) * b.side); } v += a * H; v += (goes * (1 - b.carry) - v) * (1 - (float)Math.Exp(-b.calm * H)); float s2 = Dot(v, v); if (s2 > 81) v *= 9 / Sq(s2); X[i] = x + v * H + goes * (b.carry * H); Y[i] = Y[i] + goes * (b.carry * H); /* a skirt goes with the body for a part, and lags behind for the rest */
            }
            // held together. From the seam downwards, so that the pull goes through in one go
            for (int it = 0; it < rounds; it++)
            {
                for (int k = 0; k < m; k++) { var t = K[k]; Vector3 p = X[t.a], q = X[t.b], d = q - p; float l = Sq(Dot(d, d)) + 1e-9f, f = l - t.l; if (t.only > 0 && f <= 0 || t.only < 0 && f >= 0) continue; bool A = B[t.a].fre <= 0, C = B[t.b].fre <= 0; if (A && C) continue; d *= f / l * t.k; if (A) X[t.b] = q - d; else if (C) X[t.a] = p + d; else { X[t.a] = p + d * .5f; X[t.b] = q - d * .5f; } }
                // inside stays inside: the skirt beneath the cape, whole faces of both
                if (it >= rounds - 2) Layers(); if (it >= rounds - 3) Sew();
                for (int i = 0; i < n; i++) { var b = B[i]; if (b.fre <= 0) continue; var x = X[i]; var d = x - X[b.root]; float l = Dot(d, d), most = b.line * 1.02f; if (l > most * most) { l = most / Sq(l); d *= l; x = X[b.root] + d; }
                    // and it swings only so far from the way it hangs
                    var w = T0[i] + (T1[i] - T0[i]) * u - T0[b.root] - (T1[b.root] - T0[b.root]) * u; var e = d - w; l = Dot(e, e); most = b.limit; if (l > most * most) { l = Sq(l); x -= e * ((l - most) / l * .5f); } if (b.sway > 0) { /* a cape held at both shoulders swings back and up, but hardly to one side */ var sx = S[1].x; float o = Dot(e, sx), z = o > b.sway ? o - b.sway : o < -b.sway ? o + b.sway : 0; x -= sx * (z * .4f); } X[i] = x; }
                if (it >= rounds - 2) Keep();
            }
            float back_ = .20f * H * 120; for (int i = 0; i < n; i++)
            {
                var b = B[i]; if (b.fre <= 0) continue; var v = (X[i] - Y[i]) * (1 / H);
                // being pushed out is no swing: it goes with the wall, and rubs on it
                if (hit[i] != 0) { var w = hitV[i]; float sp = Dot(w, w); if (sp > 16) w *= 4 / Sq(sp); var r = v - w; float o = Dot(r, hitN[i]); r -= hitN[i] * o; v = w + r * (contact[i * 4] >= 0 || contact[i * 4 + 1] >= 0 ? .75f : .90f) + hitN[i] * (o < 0 ? 0 : o > .25f ? .25f : o); } V[i] = v;
            }
            // where layers lie on one another small trembling is rubbed away
            for (int i = 0; i < n; i++) if (contact[i * 4] >= 0 || contact[i * 4 + 1] >= 0 || contact[i * 4 + 2] >= 0) { var q = V[i] - goes * (1 - B[i].carry); float l = Dot(q, q); if (l < .36f) V[i] = V[i] - q * (.30f * (1 - l / .36f)); }
            // neighbours take each other along: that makes it look heavy
            for (int i = 0; i < n; i++) { var b = B[i]; if (b.fre <= 0) { Y[i] = V[i]; continue; } var s = (V[b.right] + V[b.left] + V[b.above] + V[b.below]) * .25f; Y[i] = V[i] + (s - V[i]) * back_; } for (int i = 0; i < n; i++) V[i] = Y[i]; for (int i = 0; i < n; i++) if (B[i].hang >= 0) X[i] = Hung(B[i].hang, i);
        }
        // the face of a net that lies nearest to a place, starting from face q and going on to its neighbours. x: the spot on it, o: which way is out. false: the place is beyond the rim
        float rim; // 1 upon the face, down to 0 a little beyond the edge of the net: so nothing jumps there
        bool Face(NativeArray<Vector3> Z, int q, Vector3 p, out Vector3 x, out Vector3 o, out float g, out float h, out int at)
        {
            x = o = V3(0, 0, 0); g = h = 0; at = q; for (int it = 0; it < 4; it++)
            {
                int l4 = q * 4, r = link[l4 + 1], d = link[l4 + 3], e = link[d * 4 + 1]; Vector3 a0 = Z[q], a1 = Z[r], a2 = Z[d], a3 = Z[e]; float ux = (a1.x - a0.x + a3.x - a2.x) * .5f, uy = (a1.y - a0.y + a3.y - a2.y) * .5f, uz = (a1.z - a0.z + a3.z - a2.z) * .5f, wx = (a2.x - a0.x + a3.x - a1.x) * .5f, wy = (a2.y - a0.y + a3.y - a1.y) * .5f, wz = (a2.z - a0.z + a3.z - a1.z) * .5f, mx = p.x - (a0.x + a1.x + a2.x + a3.x) * .25f, my = p.y - (a0.y + a1.y + a2.y + a3.y) * .25f, mz = p.z - (a0.z + a1.z + a2.z + a3.z) * .25f;
                float uu = ux * ux + uy * uy + uz * uz + 1e-9f, ww = wx * wx + wy * wy + wz * wz + 1e-9f, uw = ux * wx + uy * wy + uz * wz, D = uu * ww - uw * uw; if (D < uu * ww * .02f) return false; float mu = mx * ux + my * uy + mz * uz, mw = mx * wx + my * wy + mz * wz; g = (mu * ww - mw * uw) / D + .5f; h = (mw * uu - mu * uw) / D + .5f; at = q; bool go = false;
                if (it < 3) { if (g < 0 && link[l4] != q) { q = link[l4]; go = true; } else if (g > 1 && link[r * 4 + 1] != r) { q = r; go = true; } int t = link[q * 4 + 2], y = link[q * 4 + 3]; if (h < 0 && t != q) { q = t; go = true; } else if (h > 1 && link[y * 4 + 3] != y) { q = y; go = true; } }
                if (go) continue; { float a = g < 0 ? -g : g > 1 ? g - 1 : 0, b = h < 0 ? -h : h > 1 ? h - 1 : 0; a = a > b ? a : b; if (a >= .35f) return false; rim = 1 - a / .35f; } g = Cl(g); h = Cl(h); float w0 = (1 - g) * (1 - h), w1 = g * (1 - h), w2 = (1 - g) * h, w3 = g * h; x = V3(a0.x * w0 + a1.x * w1 + a2.x * w2 + a3.x * w3, a0.y * w0 + a1.y * w1 + a2.y * w2 + a3.y * w3, a0.z * w0 + a1.z * w1 + a2.z * w2 + a3.z * w3); float cx = uy * wz - uz * wy, cy = uz * wx - ux * wz, cz = ux * wy - uy * wx, k = way[q] / Sq(cx * cx + cy * cy + cz * cz + 1e-14f); o = V3(cx * k, cy * k, cz * k); return true;
            } return false;
        }
        // for every point: which face of another layer it has to do with just now
        void Near()
        {
            for (int i = 0; i < n * 4; i++) contact[i] = -1; for (int z = 0; z < sheets; z++)
            {
                // the middles of the faces of one layer, and the ball that they fill
                bool any = false; for (int p = 0; p < sheets; p++) any |= over[z * sheets + p] != 0 || over[p * sheets + z] != 0; if (!any) continue; int at = span[z * 3], C = span[z * 3 + 1], R = span[z * 3 + 2], m = 0; Vector3 lo = V3(9, 9, 9), hi = V3(-9, -9, -9); for (int a = 0; a + 1 < C; a++) for (int b = 0; b + 1 < R; b++) { int q = at + a * R + b; var c = (X[q] + X[q + R + 1]) * .5f; mid[m++] = new Vector4(c.x, c.y, c.z, q); if (c.x < lo.x) lo.x = c.x; if (c.y < lo.y) lo.y = c.y; if (c.z < lo.z) lo.z = c.z; if (c.x > hi.x) hi.x = c.x; if (c.y > hi.y) hi.y = c.y; if (c.z > hi.z) hi.z = c.z; }
                const float far = .15f; lo -= V3(far, far, far); hi += V3(far, far, far); for (int p = 0; p < sheets; p++)
                {
                    if (p == z) continue; int up = over[z * sheets + p], down_ = over[p * sheets + z]; if (up == 0 && down_ == 0) continue; int slot = up == 2 ? 1 : up == 0 ? 0 : thick[at * 4 + 3] > 0 ? 3 : 2, end = span[p * 3] + span[p * 3 + 1] * span[p * 3 + 2]; for (int i = span[p * 3]; i < end; i++)
                    {
                        var x = X[i]; if (x.x < lo.x || x.y < lo.y || x.z < lo.z || x.x > hi.x || x.y > hi.y || x.z > hi.z) continue; float best = far * far; int was = contact[i * 4 + slot]; if (was >= 0) { var c = (X[was] + X[was + span[sheetOf[was] * 3 + 2] + 1]) * .5f - x; best = Dot(c, c); } int got = -1; for (int k = 0; k < m; k++) { var c = mid[k]; float dx = c.x - x.x, dy = c.y - x.y, dz = c.z - x.z, l = dx * dx + dy * dy + dz * dz; if (l < best) { best = l; got = k; } } if (got >= 0) contact[i * 4 + slot] = (int)mid[got].w;
                    }
                }
            }
        }
        void Layers()
        {
            for (int i = 0; i < n; i++) for (int k = 0; k < 3; k++)
            {
                int q = contact[i * 4 + k]; if (q < 0) continue; bool fi = thick[i * 4 + 2] > 0; if (thick[q * 4 + 3] > 0 && k > 0 || thick[i * 4 + 3] > 0 && over[sheetOf[i] * sheets + sheetOf[q]] == 1 || (k == 0 ? over[sheetOf[i] * sheets + sheetOf[q]] : over[sheetOf[q] * sheets + sheetOf[i]]) == 3) continue; /* sewn together: only laid in order */ Vector3 x, o; float g, h; var p = X[i]; if (!Face(X, q, p, out x, out o, out g, out h, out q)) continue; float s = Dot(p - x, o), need; if (k > 0) { o = V3(-o.x, -o.y, -o.z); need = thick[i * 4] + thick[q * 4 + 1] + .004f + s; } else need = thick[i * 4 + 1] + thick[q * 4] + .004f - s; if (need <= 0 || need > .11f) continue;
                { /* two layers of a skirt part softly: once slipped through one another they would only fight. The cape is kept off firmly */ bool cape = (k == 0 ? over[sheetOf[i] * sheets + sheetOf[q]] : over[sheetOf[q] * sheets + sheetOf[i]]) == 2; need = (need - .001f) * (cape ? .55f : .35f) * rim; if (need <= 0) continue; float most = cape ? .016f : .003f; if (need > most) need = most; } int r = link[q * 4 + 1], d = link[q * 4 + 3], e = link[d * 4 + 1]; bool fq = thick[q * 4 + 2] > 0 || thick[d * 4 + 2] > 0 || thick[e * 4 + 2] > 0; if (!fi && !fq) continue; if (!fi || !fq) need *= .25f; /* against what is held fast at the waist: gently, or it shakes there */ float w = !fq ? 1 : !fi ? 0 : k == 0 ? .45f : .55f; if (fi) { var m = o * (need * w); X[i] = p + m; Y[i] = Y[i] + m; if (hit[i] == 0) { hit[i] = 1; hitN[i] = o; hitV[i] = V[q]; } }
                if (w < 1) { float a0 = (1 - g) * (1 - h), a1 = g * (1 - h), a2 = (1 - g) * h, a3 = g * h, j = -(1 - w) * need / (a0 * a0 + a1 * a1 + a2 * a2 + a3 * a3); Give(q, o * (j * a0)); Give(r, o * (j * a1)); Give(d, o * (j * a2)); Give(e, o * (j * a3)); }
            }
        }
        void Give(int i, Vector3 m) { if (thick[i * 4 + 2] <= 0) return; X[i] = X[i] + m; Y[i] = Y[i] + m; }
        // edge and neighbour meet half way, wherever the seam is drawn to
        void Sew()
        {
            for (int s = 0; s + 1 < sew.Length; s += 2)
            {
                int i = sew[s], e = sew[s + 1]; var o = sewOff[s / 2]; Vector3 p = V3(0, 0, 0), a = p, d = p; float ww = 0; for (int k = e * 16; k < e * 16 + 16; k++) { var x = X[ei[k]]; float w = ew[k]; p += x * w; a += x * ea[k]; d += x * ed[k]; if (thick[ei[k] * 4 + 2] > 0) ww += w * w; } var c = Unit(Cross(a, d)); a = Unit(a); var m = p + a * o.x + Cross(c, a) * o.y + c * o.z - X[i]; bool free = thick[i * 4 + 2] > 0; float mine = !free ? 0 : ww > .02f ? .5f : 1; if (free) X[i] = X[i] + m * mine; if (mine < 1 && ww > .02f) { float j = -(1 - mine) / ww; for (int k = e * 16; k < e * 16 + 16; k++) if (thick[ei[k] * 4 + 2] > 0) X[ei[k]] = X[ei[k]] + m * (j * ew[k]); }
            }
        }
        // a limb has got in between two neighbours: rather let the cloth slip through it for a moment than stretch it round both sides
        bool Torn(int i, Vector3 x, ref Bead b) { float l; Vector3 d; if (b.right != i) { d = X[b.right] - x; l = b.lr * 1.5f + .025f; if (Dot(d, d) > l * l) return true; } if (b.left != i) { d = X[b.left] - x; l = B[b.left].lr * 1.5f + .025f; if (Dot(d, d) > l * l) return true; } if (b.below != i) { d = X[b.below] - x; l = b.lb * 1.4f + .02f; if (Dot(d, d) > l * l) return true; } if (b.above != i) { d = X[b.above] - x; l = B[b.above].lb * 1.4f + .02f; if (Dot(d, d) > l * l) return true; } return false; }
        // a leg as far down as the cloth reaches there
        Vector3 Leg(int j, float down) { var u = S[j]; if (down < u.len) return u.c + u.y * down; var l = S[j + 2]; down -= u.len; return l.c + l.y * (down < l.len ? down : l.len); }
        void Keep()
        {
            // what hangs behind the legs does not come forward between them, nor what hangs before them back
            var ahead_ = S[1].z; ahead_.y = 0; ahead_ = Unit(ahead_); if (S[2].len > 0 && S[4].len > 0) for (int i = 0; i < n; i++)
            {
                var b = B[i]; if (b.web == 0 || b.fre <= 0) continue; Vector3 l = Leg(2, b.down), e = Leg(3, b.down) - l, x = X[i]; float ee = Dot(e, e); if (ee < .0004f) continue; var side = b.web > 0 ? ahead_ : V3(-ahead_.x, 0, -ahead_.z); side -= e * (Dot(side, e) / ee); float sl = Dot(side, side); if (sl < .05f) continue; side *= 1 / Sq(sl); var d = x - l; float t = Dot(d, e) / ee; if (t < 0 || t > 1) continue; float need = .040f - Dot(d, side); if (need <= 0 || need > .40f) continue; need *= .4f; if (need > .015f) need = .015f; X[i] = x + side * need; Y[i] = Y[i] + side * (need * .9f);
            }
            int ns = S.Length; float bent = ns > 1 ? .07f * (1 - Dot(S[0].y, S[1].y)) : 0; if (bent > .035f) bent = .035f; /* bowed forward, the belt stands out between chest and hips: the cape keeps a little more off */ for (int i = 0; i < n; i++)
            {
                var b = B[i]; if (b.fre <= 0) continue; var x = X[i]; uint wl = b.walls & act[i]; bool torn = wl == 0 || Torn(i, x, ref b); for (int j = torn ? ns : 0; j < ns && wl >> j != 0; j++)
                {
                    if ((wl >> j & 1) == 0) continue; var s = S[j]; float deep; Vector3 way, l; float c = clear[i * ns + j]; if (j < 2 && b.sway > 0) c += bent; if (j == 0) c += b.bust * bob; if (!In(ref s, x, c, out deep, out way, out l) || s.limb == 3 && l.y < -.02f * s.len && !b.collar) continue; if (s.limb == 3 && b.collar) { if (deep > .03f) deep = .03f; } else if (s.limb != 0) { /* out of a leg, and rather outwards than between them */ var o = s.x; way = Unit(way + Out(i) * .35f); if (deep > .045f) deep = .045f; } else if (deep > .06f) deep = .06f; x += way * deep; hit[i] = 1; hitN[i] = way; hitV[i] = (s.c + s.x * l.x + s.y * l.y + s.z * l.z - (s.cw + s.xw * l.x + s.yw * l.y + s.zw * l.z)) * (1 / H);
                }
                var q = lid[i]; if (q.w < 90) { float o = q.x * x.x + q.y * x.y + q.z * x.z - q.w; if (o > 0) { if (b.collar) { /* gently: the chest is right beneath it, and between the two it would tremble */ o = (o > .016f ? .016f : o) * (o < .003f ? o * 117 : .35f); var m = V3(q.x, q.y, q.z) * o; x -= m; Y[i] = Y[i] - m; } else { o = o > .02f ? .02f : o; x -= V3(q.x, q.y, q.z) * (o * .5f); } } }
                if (x.y < floor) { x.y = floor; if (hit[i] == 0) { hit[i] = 1; hitN[i] = V3(0, 1, 0); hitV[i] = V3(0, 0, 0); } } X[i] = x;
            }
            // the middle between four points: a knee may not come through there either
            if (fine) for (int i = 0; i < n; i++)
            {
                var b = B[i]; if (b.right == i || b.below == i) continue; int r = b.right, d = b.below, e = B[d].right; var x = (X[i] + X[r] + X[d] + X[e]) * .25f; uint w = (b.walls | B[e].walls) & (act[i] | act[r] | act[d] | act[e]); w &= ~3u; for (int j = 2; j < ns && w >> j != 0; j++) { if ((w >> j & 1) == 0) continue; var s = S[j]; if (s.limb == 0) continue; float deep; Vector3 way, l; if (!In(ref s, x, .006f, out deep, out way, out l) || s.limb == 3 && l.y < -.02f * s.len && !b.collar) continue; if (deep > .03f) deep = .03f; var o = way * (deep * .9f); if (b.fre > 0) X[i] = X[i] + o; if (B[r].fre > 0) X[r] = X[r] + o; if (B[d].fre > 0) X[d] = X[d] + o; if (B[e].fre > 0) X[e] = X[e] + o; x += o; }
            }
        }
        Vector3 Out(int i) { var o = B[i].outw; var s = S[1]; return s.x * o.x + s.y * o.y + s.z * o.z; }
        Vector3 Hung(int e, int i) { Vector3 p = V3(0, 0, 0), a = p, d = p; for (int k = e * 16; k < e * 16 + 16; k++) { var x = X[ei[k]]; p += x * ew[k]; a += x * ea[k]; d += x * ed[k]; } var o = hangOff[i]; var c = Unit(Cross(a, d)); a = Unit(a); return p + a * o.x + Cross(c, a) * o.y + c * o.z; }
        // the skin's way: where the body carries a corner
        void Body(int i, out Vector3 o, out Vector3 k) { Vector3 p = cp[i], q = cn[i]; o = V3(0, 0, 0); k = o; for (int c = 0; c < 4; c++) { float w = jw[i * 4 + c]; if (w <= 0) continue; int b = ji[i * 4 + c]; Vector3 x = bx[b], y = by[b], z = bz[b]; o += (x * p.x + y * p.y + z * p.z + bt[b]) * w; k += (x * q.x + y * q.y + z * q.z) * w; } }
        void Lids()
        {
            var c = S.Length > 0 ? S[0].c0 : V3(0, 0, 0); for (int i = 0; i < n; i++)
            {
                lid[i] = new Vector4(0, 0, 0, 99); if (hairs == 0 || B[i].fre <= 0 || B[i].lids == 0) continue; var b = B[i]; var x = X[i]; var nn = Unit(Cross(X[b.right] - X[b.left], X[b.below] - X[b.above])); var o = x - c; o.y = 0; if (Dot(nn, o) < 0) nn = V3(-nn.x, -nn.y, -nn.z); float best = 99; for (int k = 0; k < hairs; k++) { var d = hair[k] - x; float d2 = Dot(d, d); if (d2 > .0064f) continue; float s = Dot(d, nn); if (s > .05f || s < -.05f || d2 - s * s > .0020f) continue; s -= hairThick[k] * .6f + .006f; if (s < best) best = s; }
                if (best < 90) lid[i] = new Vector4(nn.x, nn.y, nn.z, Dot(x, nn) + (best < -.03f ? -.03f : best));
            }
        }
        uint Reached(int e) { int k = dom[e]; return act[k] | act[link[k * 4]] | act[link[k * 4 + 1]] | act[link[k * 4 + 2]] | act[link[k * 4 + 3]]; }
        // the same for what is laid: a thigh begins softly at the hip, or the cloth would jump there
        bool Soft(ref Solid s, Vector3 p, float more, out float deep, out Vector3 way, out Vector3 l) { if (!In(ref s, p, more, out deep, out way, out l)) return false; if (s.limb == 1) deep *= Cl((l.y / s.len + .02f) * 7); return deep > 0; }
        void Lay()
        {
            // where the smooth surface passes each point of the net
            for (int i = 0; i < n; i++) { var b = B[i]; var x = X[i]; int l = b.left, r = b.right; bool su = l != i && r != i; bool sv = b.above != i && b.below != i; var c = su ? (X[l] + x * 4 + X[r]) * (1 / 6f) : x; if (sv) { int a = b.above, d = b.below; var ca = su ? (X[B[a].left] + X[a] * 4 + X[B[a].right]) * (1 / 6f) : X[a]; var cd = su ? (X[B[d].left] + X[d] * 4 + X[B[d].right]) * (1 / 6f) : X[d]; c = (ca + c * 4 + cd) * (1 / 6f); } Lp[i] = c; } Near();
            int ns = S.Length; for (int e = 0; e < evals; e++)
            {
                float hx = 0, hy = 0, hz = 0, ax = 0, ay = 0, az = 0, dx = 0, dy = 0, dz = 0; for (int k = e * 16, q = k + 16; k < q; k++) { var x = X[ei[k]]; float w = ew[k], a = ea[k], d = ed[k]; hx += x.x * w; hy += x.y * w; hz += x.z * w; ax += x.x * a; ay += x.y * a; az += x.z * a; dx += x.x * d; dy += x.y * d; dz += x.z * d; } var p = V3(hx, hy, hz); var A = V3(ax, ay, az); var D = V3(dx, dy, dz); var nn = Unit(Cross(A, D)); A = Unit(A); D = Cross(nn, A); /* square to one another: then nothing that sits a little way off can be thrown far */
                if (fine) { uint w = eWalls[e] & Reached(e); for (int j = 0; w >> j != 0; j++) { if ((w >> j & 1) == 0) continue; var s = S[j]; float deep; Vector3 way, l; if (Soft(ref s, p, s.limb == 3 ? .012f : .005f, out deep, out way, out l)) { if (s.limb == 3) deep = deep < .014f ? deep * deep / .028f : deep - .007f; /* round, no edge */ p += way * (deep < .04f ? deep : .04f); } } }
                E[e] = p; Ea[e] = A; Ed[e] = D; En[e] = nn;
            }
            for (int k = 0; k + 1 < seal.Length; k += 2) { int a = seal[k], b = seal[k + 1]; var o = sealOff[k / 2]; var m = E[b] + Ea[b] * o.x + Ed[b] * o.y + En[b] * o.z - E[a]; float l = Dot(m, m); if (l > .0009f) m *= .03f / Sq(l); E[a] = E[a] + m * .5f; E[b] = E[b] - m * .5f; }
            for (int i = 0; i < corners; i++) { int e = on[i]; Vector3 bp, bn; if (e < 0) { Body(i, out bp, out bn); op[i] = bp; no[i] = Unit(bn); continue; } var o = off[i]; Vector3 A = Ea[e], D = Ed[e], nn = En[e], p = E[e] + A * o.x + D * o.y + nn * o.z; uint may = fine ? eWalls[e] & Reached(e) : 0; if (fine && inner[i] != 0) { uint w = may; for (int j = 2; w >> j != 0; j++) { if ((w >> j & 1) == 0) continue; var s = S[j]; float deep; Vector3 way, l; if (Soft(ref s, p, .004f, out deep, out way, out l)) { /* back towards the outer side, which lies free */ p -= nn * (o.z * (deep < .012f ? deep / .012f : 1)); break; } } } { /* and the last of a pleat that would still show through the layer above */ int c_ = dom[e] * 4; for (int k = 3; k > 0; k--) { int u = contact[c_ + k]; if (u < 0) continue; Vector3 x, q_; float g_, h_; if (!Face(Lp, u, p, out x, out q_, out g_, out h_, out u)) continue; float s = Dot(p - x, q_) + thick[u * 4 + 1] + (face[i].z * way[dom[e]] < 0 ? .0075f : .003f); /* its lining stays behind it */ float far = k == 2 && sheetOf[dom[e]] != sheetOf[u] && over[sheetOf[u] * sheets + sheetOf[dom[e]]] == 3 ? .5f : 1; if (s > 0 && s < .09f * far) p -= q_ * ((s < .045f * far ? s : (.09f * far - s)) * rim); } } if (fine && B[dom[e]].collar) { /* nor an arm or the chest through a shoulder cape: the outer side a little further off than the lining */ uint w_ = may; float off_ = face[i].z * way[dom[e]] > 0 ? .007f : .003f; for (int j = 0; j < 8; j = j == 0 ? 6 : j + 1) { if ((w_ >> j & 1) == 0) continue; var s = S[j]; float deep; Vector3 go, l; if (Soft(ref s, p, j == 0 ? off_ - .002f + B[dom[e]].bust * (.006f + bob) : off_, out deep, out go, out l)) p += go * (deep < .03f ? deep : .03f); } } else if (fine && face[i].z * way[dom[e]] > 0 && thick[dom[e] * 4 + 3] <= 0) { /* and no thigh shows between two pleats */ uint w_ = may; for (int j = 2; j < 4; j++) { if ((w_ >> j & 1) == 0) continue; var s = S[j]; float deep; Vector3 go, l; if (Soft(ref s, p, .003f, out deep, out go, out l)) { p += go * (deep < .025f ? deep : .025f); break; } } } float h = held[e]; var f = face[i]; var q = Unit(A * f.x + D * f.y + nn * f.z); if (h > 0) { Body(i, out bp, out bn); p += (bp - p) * h; q = Unit(q + (Unit(bn) - q) * h); } op[i] = p; no[i] = q; }
        }
    }

    // the cloth of one outfit on one person. FigureWear makes it, asks it to move, and gives it the mesh to lay the cloth into
    public class FigureCloth
    {
        /// which outfits hang by this. For now a sample: the cape of the steel armour, and a long split coat
        public static readonly HashSet<string> Mine = new HashSet<string> { "steel", "healer6", "tide", "night", "sshield", "swizard", "sdance", "dance3 f", "dance10 f", "brawl12 f" }; /* a name alone: women and men; with f or m behind it: only hers or only his. The men's dance and brawl sets are still the old ones */ public static bool On = true, All = false; public static float Near = 9;
        /// null: the older cloth does it
        static bool Takes(WearData d, bool fem) { return On && d.net != null && (All || Mine.Contains(d.id) || Mine.Contains(d.id + (fem ? " f" : " m"))); }
        public static FigureCloth For(Figure f, WearData d) { if (!Takes(d, f.body.female)) return null; var w = Weave.Get(d, f.body); return w == null ? null : new FigureCloth(f, d, w); }

        readonly Figure f; readonly WearData d; readonly Weave w; const Allocator Al = Allocator.Persistent; const int Walls = 12; readonly int n, m, c0;
        NativeArray<Bead> B; NativeArray<Stitch> K; NativeArray<Solid> S; NativeArray<Vector4> wall, lid; NativeArray<float> tube, clear, ew, ea, ed, held, jw, hairThick; NativeArray<Vector3> T0, T1, X, V, Y, N, hitN, hitV, E, Ea, Ed, En, off, face, hangOff, op, no, cp, cn, bx, by, bz, bt, hair; NativeArray<byte> hit, inner; NativeArray<int> ei, on, ji; NativeArray<uint> eWalls, act; NativeArray<byte> over; NativeArray<int> contact, dom, link, span, sheetOf, sew; NativeArray<Vector3> sewOff, sealOff; NativeArray<int> seal; NativeArray<Vector3> Lp; NativeArray<Vector4> mid_; NativeArray<float> thick, way;
        Vector3 goes; readonly int[] bone = new int[Walls]; readonly Quaternion[] rest = new Quaternion[Walls]; readonly Vector3[] mid = new Vector3[Walls]; bool fresh = true, into; HairData cut; float clock; Matrix4x4 was; Quaternion wasQ;
        static readonly string[,] Limbs = { { "LeftUpperLeg", "LeftLowerLeg" }, { "RightUpperLeg", "RightLowerLeg" }, { "LeftLowerLeg", "LeftFoot" }, { "RightLowerLeg", "RightFoot" }, { "LeftUpperArm", "LeftLowerArm" }, { "RightUpperArm", "RightLowerArm" }, { "LeftLowerArm", "LeftHand" }, { "RightLowerArm", "RightHand" }, { "LeftFoot", "LeftToes" }, { "RightFoot", "RightToes" } };

        /// for the hair (PeopleHair.cs): which places of an outfit are a shoulder cape. It lies a little higher than it was drawn, and hair falls over it. null: none
        public static bool[] Collars(WearData d, BodyData b) { if (!Takes(d, b.female)) return null; var w = Weave.Get(d, b); if (w == null) return null; if (w.collars == null) { w.collars = new bool[d.nw]; for (int i = 0; i < d.corner.Length; i++) if (w.on[i] >= 0 && w.panels[w.eSheet[w.on[i]]].kind == Weave.Kind.Collar) { w.collars[d.weld[d.corner[i]]] = true; w.collared = true; } } return w.collared ? w.collars : null; }
        FigureCloth(Figure f, WearData d, Weave w)
        {
            this.f = f; this.d = d; this.w = w; n = w.n; m = w.on.Length; c0 = d.corner.Length; int nb = f.J.Length, ne = w.evals;
            B = new NativeArray<Bead>(n, Al); S = new NativeArray<Solid>(Walls, Al); wall = new NativeArray<Vector4>(2 * Shells.Size, Al); lid = new NativeArray<Vector4>(n, Al); tube = new NativeArray<float>(Walls * Folding.Nt * Folding.Na, Al); clear = new NativeArray<float>(n * Walls, Al); ew = new NativeArray<float>(w.ew, Al); ea = new NativeArray<float>(w.ea, Al); ed = new NativeArray<float>(w.ed, Al); held = new NativeArray<float>(w.held, Al); ei = new NativeArray<int>(w.ei, Al); on = new NativeArray<int>(w.on, Al); eWalls = new NativeArray<uint>(ne, Al); int k_ = w.panels.Count; over = new NativeArray<byte>(k_ * k_, Al); for (int i = 0; i < k_ * k_; i++) over[i] = (byte)(!w.over[i] ? 0 : w.panels[i / k_].kind == Weave.Kind.Cape ? 2 : w.panels[i / k_].kind == Weave.Kind.Skirt && w.panels[i % k_].kind == Weave.Kind.Skirt ? 3 : 1); contact = new NativeArray<int>(n * 4, Al); dom = new NativeArray<int>(ne, Al); act = new NativeArray<uint>(n, Al); for (int e = 0; e < ne; e++) { int b = e * 16; for (int q = b; q < e * 16 + 16; q++) if (w.ew[q] > w.ew[b]) b = q; dom[e] = w.ei[b]; } Lp = V3(n); link = new NativeArray<int>(n * 4, Al); span = new NativeArray<int>(k_ * 3, Al); sheetOf = new NativeArray<int>(w.sheet, Al); sew = new NativeArray<int>(w.sew.ToArray(), Al); sewOff = V3(Mathf.Max(1, w.sew.Count / 2)); seal = new NativeArray<int>(w.seal.ToArray(), Al); sealOff = V3(Mathf.Max(1, w.seal.Count / 2)); mid_ = new NativeArray<Vector4>(n, Al); thick = new NativeArray<float>(n * 4, Al); way = new NativeArray<float>(n, Al); for (int i = 0; i < k_; i++) { span[i * 3] = w.panels[i].at; span[i * 3 + 1] = w.panels[i].C; span[i * 3 + 2] = w.panels[i].R; }
            T0 = V3(n); T1 = V3(n); X = V3(n); V = V3(n); Y = V3(n); N = V3(n); hitN = V3(n); hitV = V3(n); hangOff = V3(n); hit = new NativeArray<byte>(n, Al); inner = new NativeArray<byte>(m, Al); E = V3(ne); Ea = V3(ne); Ed = V3(ne); En = V3(ne); off = V3(m); face = V3(m); op = V3(m); no = V3(m); cp = V3(m); cn = V3(m); bx = V3(nb); by = V3(nb); bz = V3(nb); bt = V3(nb);
            ji = new NativeArray<int>(m * 4, Al); jw = new NativeArray<float>(m * 4, Al); for (int i = 0; i < m; i++) { int k = i; if (i >= c0) { k = (i - c0) * 3; k = w.extra[w.how[k] >= w.how[k + 1] && w.how[k] >= w.how[k + 2] ? k : w.how[k + 1] >= w.how[k + 2] ? k + 1 : k + 2]; } var q = d.W[d.corner[k]]; ji[i * 4] = q.boneIndex0; ji[i * 4 + 1] = q.boneIndex1; ji[i * 4 + 2] = q.boneIndex2; ji[i * 4 + 3] = q.boneIndex3; jw[i * 4] = q.weight0; jw[i * 4 + 1] = q.weight1; jw[i * 4 + 2] = q.weight2; jw[i * 4 + 3] = q.weight3; }
        }
        static NativeArray<Vector3> V3(int n) { return new NativeArray<Vector3>(n, Al); }

        /// after the shape of the body or the outfit has changed. at: where every weld place of the outfit lies now; P, Nn: its corners and which way they face
        public void Shape(Vector3[] at, Vector3[] P, Vector3[] Nn)
        {
            for (int i = 0; i < c0; i++) { cp[i] = P[d.corner[i]]; cn[i] = Nn[d.corner[i]]; } for (int i = c0; i < m; i++) { int k = (i - c0) * 3; cp[i] = cp[w.extra[k]] * w.how[k] + cp[w.extra[k + 1]] * w.how[k + 1] + cp[w.extra[k + 2]] * w.how[k + 2]; cn[i] = Facing.Unit(cn[w.extra[k]] * w.how[k] + cn[w.extra[k + 1]] * w.how[k + 1] + cn[w.extra[k + 2]] * w.how[k + 2]); } if (m > c0 && !into && f.wear != null && f.wear.hang) { var mf = f.wear.hang.GetComponent<MeshFilter>(); if (mf && mf.sharedMesh) Lay(mf.sharedMesh, cp, cn); } var R = new Vector3[n]; for (int i = 0; i < n; i++) R[i] = at[w.tri3[i * 3]] * w.mix3[i * 3] + at[w.tri3[i * 3 + 1]] * w.mix3[i * 3 + 1] + at[w.tri3[i * 3 + 2]] * w.mix3[i * 3 + 2];
            Measure(at); float hip = f.J[f.body.Bone("Hips")].y; Vector3 pel = f.J[f.body.Bone("Hips")];
            var T = new List<Stitch>(); foreach (var s in w.panels)
            {
                var q = Weave.Feel[(int)s.kind]; bool wing = s.kind == Weave.Kind.Wing, strap = s.kind == Weave.Kind.Sash && s.most < .6f; /* a strap across the back, no loose end */ int C = s.C, r = s.R; Action<int, int, float, int> tie = (a, b, k, only) => T.Add(new Stitch { a = a, b = b, k = k, only = only, l = (R[a] - R[b]).magnitude * (only < 0 ? .97f : 1) });
                for (int b = 0; b < r; b++) for (int a = 0; a < C; a++)
                {
                    int i = s.at + a * r + b; float t = b / (r - 1f); float line = 0; for (int k = b; k > 0; k--) line += (R[s.at + a * r + k] - R[s.at + a * r + k - 1]).magnitude; float fre = w.fre[i] * (strap ? .4f : 1); if (s.kind == Weave.Kind.Skirt || s.kind == Weave.Kind.Coat) { /* firm at the belt, and freer little by little towards the hem */ float g = Mathf.Clamp01(line / Mathf.Min(.95f * s.tall, .42f)); if (fre > 0) fre = Mathf.Min(fre, .05f + .95f * g * g * (3 - 2 * g)); } float tight = Mathf.Pow(Mathf.Clamp01(1 - fre / .8f), 2) * (s.kind == Weave.Kind.Cape ? 1 : 2); var o = R[i] - pel; o.y = 0;
                    B[i] = new Bead { fre = b == 0 ? 0 : fre < .035f ? 0 : fre, hold = wing ? q.hold * (1 - .45f * t) : q.hold * (1 - .75f * t * Mathf.Clamp01(fre)) + 160 * tight + (strap ? 350 : 0), lr = a + 1 < C ? (R[i + r] - R[i]).magnitude : s.ring ? (R[s.at + b] - R[i]).magnitude : 0, lb = b + 1 < r ? (R[i + 1] - R[i]).magnitude : 0, carry = s.kind == Weave.Kind.Skirt || s.kind == Weave.Kind.Coat ? (R[i].z > pel.z + .04f ? .55f : .30f) : 0, web = s.kind == Weave.Kind.Sash || s.kind == Weave.Kind.Sleeve || Mathf.Abs(R[i].x) > .24f || R[i].y > hip - .15f || Mathf.Abs(R[i].z - pel.z) < .04f ? 0 : R[i].z > pel.z ? 1 : -1, down = Mathf.Max(0, f.J[f.body.Bone("LeftUpperLeg")].y - R[i].y), sign = s.sign, tier = s.tier && w.hang[i] >= 0, collar = s.kind == Weave.Kind.Collar, bust = s.kind == Weave.Kind.Collar && f.body.female ? Bust(R[i] - f.J[f.body.Bone("UpperChest")] + f.body.J[f.body.Bone("UpperChest")]) : 0, limit = wing ? .004f + .085f * line * t : line * (s.kind == Weave.Kind.Cape ? .56f + .70f * Mathf.Clamp01((line - .40f) / .7f) : R[i].z > pel.z + .04f ? .62f : .70f), side = s.kind == Weave.Kind.Cape ? 16 : strap ? 60 : 0, sway = s.kind == Weave.Kind.Cape ? .03f + line * (.16f + .26f * Mathf.Clamp01((line - .35f) / .6f)) : 0, up = q.up, air = q.air * (1 - .25f * Mathf.Max(0, t * 5 - 4)) * Mathf.Clamp01(.25f + fre * 1.2f) * (strap ? .3f : 1), calm = q.calm, bend = q.bend, wave = q.wave * Mathf.Clamp01(fre * 1.5f), a = a / (C - 1f), b = t, line = line, rest = R[i], outw = o / Mathf.Max(1e-4f, o.magnitude), left = a > 0 ? i - r : s.ring ? i + (C - 1) * r : i, right = a + 1 < C ? i + r : s.ring ? s.at + b : i, above = b > 0 ? i - 1 : i, below = b + 1 < r ? i + 1 : i, root = s.at + a * r, hang = w.hang[i], sheet = w.sheet[i], lids = (s.kind == Weave.Kind.Cape || s.kind == Weave.Kind.Collar || s.kind == Weave.Kind.Sash && R[s.at].y > hip + .30f) && R[i].y > hip - .15f ? 1 : 0, walls = Which(R[i], hip, s.kind) };
                    if (b > 0) tie(i - 1, i, 1, 0); if (a > 0) tie(i - r, i, .9f, 0); if (a > 0 && b > 0) { tie(i - r - 1, i, q.skew, 0); tie(i - 1, i - r, q.skew, 0); } if (b > 1) tie(i - 2, i, q.bend, -1); if (a > 1) tie(i - 2 * r, i, q.bend * .8f, -1); if (s.ring && a == C - 1) { int g0 = s.at + b; tie(i, g0, .9f, 0); if (b > 0) { tie(i - 1, g0, q.skew, 0); tie(g0 - 1, i, q.skew, 0); } tie(i - r, g0, q.bend * .8f, -1); tie(i, g0 + r, q.bend * .8f, -1); }
                }
            }
            if (K.IsCreated) K.Dispose(); K = new NativeArray<Stitch>(T.ToArray(), Al);
            for (int e = 0; e < w.evals; e++) { uint u = 0; for (int k = 0; k < 16; k++) if (w.ew[e * 16 + k] > .02f) u |= B[w.ei[e * 16 + k]].walls; if (w.held[e] > .5f) u = 0; var k_ = w.panels[w.eSheet[e]].kind; eWalls[e] = k_ == Weave.Kind.Collar || k_ == Weave.Kind.Sleeve ? u : u & ~(240u << 2); }
            // the shape in between: how every corner lies on the smooth surface
            for (int i = 0; i < n; i++) { X[i] = R[i]; } for (int e = 0; e < w.evals; e++) { Vector3 p = Vector3.zero, a = p, b = p; for (int k = e * 16; k < e * 16 + 16; k++) { var x = R[w.ei[k]]; p += x * w.ew[k]; a += x * w.ea[k]; b += x * w.ed[k]; } E[e] = p; var c = Vector3.Cross(a, b); c /= Mathf.Max(1e-9f, c.magnitude); a /= Mathf.Max(1e-9f, a.magnitude); Ea[e] = a; En[e] = c; Ed[e] = Vector3.Cross(c, a); }
            for (int i = 0; i < m; i++) { int e = w.on[i]; if (e < 0) continue; var o = In(e, cp[i] - E[e]); if (w.lap[i] > 0) o.z += (w.lie[i] * (Vector3.Dot(En[e], B[dom[e]].outw) < 0 ? -1 : 1) - o.z) * w.lap[i]; if (w.panels[w.eSheet[e]].kind == Weave.Kind.Collar) { /* it was cut over raised arms: that bump goes when they hang down */ float h_ = Mathf.Abs(o.z), arm_ = 0; for (int k = 0; k < 4; k++) { int b_ = ji[i * 4 + k]; if (b_ == bone[6] || b_ == bone[7]) arm_ += jw[i * 4 + k]; } arm_ = Mathf.Max(arm_ * 3, (Mathf.Abs(cp[i].x) - Mathf.Abs(mid[6].x) * .72f) * 25); if (h_ > .005f && arm_ > 0) o.z = Mathf.Lerp(o.z, Mathf.Sign(o.z) * (.005f + .003f * (1 - Mathf.Exp((.005f - h_) / .003f))), Mathf.Clamp01(arm_)); } off[i] = o; face[i] = In(e, cn[i]); } 
            // where walls are: as near as it was cut, or as near as its thickness allows, linings and what is sewn on the inside with it
            var deep = new float[n]; var high = new float[n]; for (int i = 0; i < m; i++) { int e = w.on[i]; if (e < 0) continue; int b = dom[e]; float q = off[i].z * (Vector3.Dot(En[e], B[b].outw) < 0 ? 1 : -1); high[b] = Mathf.Max(high[b], Mathf.Min(-q, .020f)); inner[i] = (byte)(q > .006f ? 1 : 0); if (q > deep[b]) deep[b] = Mathf.Min(q, .06f); }
            // a shoulder cape that something is worn over, a chain, a brooch all round: it stays beneath, as it was cut
            var below = new int[w.panels.Count]; for (int i = 0; i < n; i++) if (B[i].collar && R[i].z > mid[0].z && Gap(0, R[i]) < -.004f) below[w.sheet[i]]++; for (int i = 0; i < n; i++) if (B[i].collar && below[w.sheet[i]] > 3) { var b = B[i]; b.bust = 0; b.under = true; B[i] = b; }
            for (int i = 0; i < n; i++) for (int j = 0; j < Walls; j++) { float gap = Gap(j, R[i]); clear[i * Walls + j] = Mathf.Min((j < 2 ? .008f : .011f) + deep[i], gap - .001f); if (j == 0 && B[i].collar && !B[i].under && gap > .003f) clear[i * Walls + j] = .010f + deep[i] + .010f * B[i].bust; } for (int i = 0; i < n; i++) { var b = B[i]; b.outer = high[i]; b.inner = Mathf.Min(deep[i], .015f); B[i] = b; link[i * 4] = b.left; link[i * 4 + 1] = b.right; link[i * 4 + 2] = b.above; link[i * 4 + 3] = b.below; thick[i * 4] = b.outer; thick[i * 4 + 1] = b.inner; thick[i * 4 + 2] = b.fre > 0 ? 1 : 0; thick[i * 4 + 3] = b.tier ? 1 : 0; way[i] = b.sign; }
            // chest and hips push only what is cut to lie outside them
            for (int e = 0; e < w.evals; e++) for (int j = 0; j < 2; j++) if ((eWalls[e] >> j & 1) != 0 && (w.panels[w.eSheet[e]].kind != Weave.Kind.Cape && !(w.panels[w.eSheet[e]].kind == Weave.Kind.Collar && j == 0) || Gap(j, E[e]) < (w.panels[w.eSheet[e]].kind == Weave.Kind.Collar ? below[w.eSheet[e]] > 3 ? 9 : .005f : .008f))) eWalls[e] = eWalls[e] & ~(1u << j);
            // what hangs from or is sewn to another panel: where it sits on it
            for (int i = 0; i < n; i++) { int e = w.hang[i]; if (e < 0) continue; var o = In(e, R[i] - E[e]); if (w.panels[w.sheet[i]].tier) { /* flat on the skirt beneath */ float u = Vector3.Dot(En[e], B[i].outw) < 0 ? -1 : 1, t_ = Mathf.Min(.018f, thick[dom[e] * 4]) + .006f, h = Mathf.Clamp(o.z * u, t_, t_ + .008f); o = new Vector3(Mathf.Clamp(o.x, -.08f, .08f), Mathf.Clamp(o.y, -.08f, .08f), h * u); } hangOff[i] = o; } for (int i = 0; i + 1 < w.sew.Count; i += 2) sewOff[i / 2] = In(w.sew[i + 1], R[w.sew[i]] - E[w.sew[i + 1]]); for (int i = 0; i + 1 < w.seal.Count; i += 2) sealOff[i / 2] = In(w.seal[i + 1], E[w.seal[i]] - E[w.seal[i + 1]]);
            fresh = true;
        }
        Vector3 In(int e, Vector3 v) { return new Vector3(Vector3.Dot(v, Ea[e]), Vector3.Dot(v, Ed[e]), Vector3.Dot(v, En[e])); }
        static float Bust(Vector3 p) { if (p.z < .02f) return 0; float x = (Mathf.Abs(p.x) - .08f) / .11f, y = (p.y - 1.42f) / .13f, q = Mathf.Clamp01((1.25f - Mathf.Sqrt(x * x + y * y)) * 2); return q * q * (3 - 2 * q); }
        static uint Which(Vector3 p, float hip, Weave.Kind k) { uint u = 0; if (k == Weave.Kind.Sleeve) return 3 | 15 << 6; if (k == Weave.Kind.Collar) return 1 | 3 << 6; if (p.y > hip - .05f) u |= 1; if (p.y < hip + .35f && p.y > hip - .45f) u |= 2; if (p.y < hip + .10f) u |= 3 << 2; if (p.y < hip - .22f) u |= 3 << 4; if (p.y > hip + .05f) u |= 3 << 6; if (p.y < hip + .30f && p.y > hip - .35f) u |= 3 << 8; if (p.y < hip - .40f) u |= 3 << 10; return u; }

        // ---- what is in its way ----
        void Measure(Vector3[] at)
        {
            var b = f.body; Func<string, Vector3> J = q => f.J[b.Bone(q)]; bone[0] = b.Bone("UpperChest"); bone[1] = b.Bone("Hips"); mid[0] = new Vector3(0, J("LeftUpperArm").y - .06f, J("UpperChest").z); mid[1] = new Vector3(0, J("Hips").y + .04f, J("Hips").z); rest[0] = rest[1] = Quaternion.identity;
            int nb = f.J.Length; var to = new int[nb]; var bar = new int[nb]; for (int i = 0; i < nb; i++) bar[i] = -1; for (int k = 0; k < 10; k++) { int a = b.Bone(Limbs[k, 0]), e = b.Bone(Limbs[k, 1]); bone[k + 2] = a; var s = S[k + 2]; if (a < 0 || e < 0) { s.limb = 0; s.len = -1; S[k + 2] = s; continue; } bar[a] = k + 2; mid[k + 2] = f.J[a]; Vector3 y = f.J[e] - f.J[a]; s.len = y.magnitude; s.limb = k < 2 ? 1 : k == 4 || k == 5 ? 3 : 2; /* 3: an upper arm, with the round of the shoulder */ s.at = (k + 2) * Folding.Nt * Folding.Na; S[k + 2] = s; y /= s.len; var x = Vector3.Cross(y, Mathf.Abs(y.z) < .8f ? new Vector3(0, 0, 1) : new Vector3(0, 1, 0)); x /= x.magnitude; rest[k + 2] = Turn(x, y, Vector3.Cross(x, y)); }
            for (int i = 0; i < nb; i++) { string q = b.names[i]; to[i] = q == "UpperChest" || q.EndsWith("Shoulder") ? 1 : q == "Chest" || q == "Spine" ? 3 : q == "Hips" ? 2 : 0; if (q.StartsWith("LeftHand")) bar[i] = bar[b.Bone("LeftLowerArm")]; if (q.StartsWith("RightHand")) bar[i] = bar[b.Bone("RightLowerArm")]; }
            const int M = Shells.Size, Nt = Folding.Nt, Na = Folding.Na; var r = new[] { new float[M], new float[M] }; var dress = new[] { new float[M], new float[M] }; var sk = r; var tb = new float[Walls * Nt * Na];
            Action<Vector3, int> add = (p, k) => { int t = to[k]; if ((t & 1) != 0) Shells.Add(sk[0], p - mid[0], .34f); if ((t & 2) != 0) Shells.Add(sk[1], p - mid[1], .34f); int j = bar[k]; if (j < 0) return; var l = Q3.Back(rest[j]) * (p - mid[j]); float u = l.y / S[j].len, m_ = Mathf.Sqrt(l.x * l.x + l.z * l.z); if (u < -.1f || u > 1.15f || m_ > .16f) return; float rr = Mathf.Abs(l.x) + Mathf.Abs(l.z) + 1e-9f, g = l.x / rr; g = l.z < 0 ? 2 - g : g; g = (g < 0 ? g + 4 : g) * (Na / 4f); int a = Mathf.RoundToInt(g) % Na, c = Mathf.RoundToInt(Mathf.Clamp01(u) * (Nt - 1)), o = S[j].at + c * Na + a; if (m_ > tb[o]) tb[o] = m_; };
            var v = f.Places; for (int i = 0; i < v.Length; i += 3) add(v[i], b.W[i].boneIndex0); sk = dress; var used = new bool[d.nw]; foreach (int i in d.still) used[d.weld[i]] = true; for (int i = 0; i < d.nw; i++) if (used[i]) add(at[i], d.W[d.rep[i]].boneIndex0);
            // under a shoulder cape: the shoulder as it is when the arm hangs down, skin and clothes that go half with the arm
            bool capes = false; foreach (var q in w.panels) capes |= q.kind == Weave.Kind.Collar; if (capes) for (int j = 6; j < 8; j++)
            {
                int ab = bone[j]; var jt = mid[j]; float cs = Mathf.Cos(1.13f), sn = Mathf.Sin(1.13f) * (jt.x > 0 ? -1 : 1); float[] bare = null; /* the skin alone: spikes and pads on a shoulder add no more than a finger's breadth */ Action<Vector3, BoneWeight> put = (p, q) => { float w_ = (q.boneIndex0 == ab ? q.weight0 : 0) + (q.boneIndex1 == ab ? q.weight1 : 0) + (q.boneIndex2 == ab ? q.weight2 : 0) + (q.boneIndex3 == ab ? q.weight3 : 0); if (w_ < .15f || w_ > .98f) return; Vector3 d_ = p - jt, back = new Vector3(cs * d_.x + sn * d_.y, -sn * d_.x + cs * d_.y, d_.z), l = Q3.Back(rest[j]) * (d_ * w_ + back * (1 - w_)); float u = l.y / S[j].len, m_ = Mathf.Sqrt(l.x * l.x + l.z * l.z); if (u < -.25f || u > .55f || m_ > .12f) return; /* not down at the elbow */ float rr = Mathf.Abs(l.x) + Mathf.Abs(l.z) + 1e-9f, g = l.x / rr; g = l.z < 0 ? 2 - g : g; g = (g < 0 ? g + 4 : g) * (Na / 4f); int a = Mathf.RoundToInt(g) % Na, c = Mathf.RoundToInt(Mathf.Clamp01(u) * (Nt - 1)), o = S[j].at + c * Na + a; if (u < 0) m_ = Mathf.Sqrt(m_ * m_ + l.y * l.y); if (bare != null) m_ = Mathf.Min(m_, bare[o] + .010f); if (m_ > tb[o]) tb[o] = m_; };
                for (int i = 0; i < v.Length; i += 3) put(v[i], b.W[i]); bare = (float[])tb.Clone(); for (int i = 0; i < d.nw; i++) if (used[i]) put(at[i], d.W[d.rep[i]]);
            }
            for (int j = 0; j < 2; j++) { Shells.Lay(r[j], dress[j], wall, j * M); var s = S[j]; s.at = j * M; s.limb = 0; s.len = 1; S[j] = s; }
            // round the limbs: what was not hit takes the mean of its neighbours, and single points that stick out are taken back
            for (int j = 2; j < Walls; j++) { if (S[j].len < 0) continue; int o = S[j].at; for (int it = 0; it < 12; it++) { bool all_ = true; var c = (float[])tb.Clone(); for (int t = 0; t < Nt; t++) for (int a = 0; a < Na; a++) { if (c[o + t * Na + a] > 0) continue; float q = 0; int k = 0; for (int y = -1; y <= 1; y++) for (int x = -1; x <= 1; x++) { int t2 = t + y; if (t2 < 0 || t2 >= Nt) continue; float z = c[o + t2 * Na + (a + x + Na) % Na]; if (z > 0) { q += z; k++; } } if (k > 0) tb[o + t * Na + a] = q / k; else all_ = false; } if (all_) break; }
                for (int t = 0; t < Nt; t++) for (int a = 0; a < Na; a++) { float q = tb[o + t * Na + a], l = tb[o + t * Na + (a + Na - 1) % Na], h = tb[o + t * Na + (a + 1) % Na]; tube[o + t * Na + a] = Mathf.Min(q, Mathf.Max(l, h) + .015f); }
 }
            for (int j = 0; j < Walls; j++) { var s = S[j]; if (s.len < 0) continue; float q = 0; if (s.limb == 0) for (int i = 0; i < M; i++) q = Mathf.Max(q, Mathf.Max(r[j][i], dress[j][i])); else for (int i = 0; i < Nt * Na; i++) q = Mathf.Max(q, tube[s.at + i]); s.big = Mathf.Min(q, .42f) + .02f; S[j] = s; }
            for (int j = 0; j < Walls; j++) { var s = S[j]; s.c = mid[j]; s.x = rest[j] * new Vector3(1, 0, 0); s.y = rest[j] * new Vector3(0, 1, 0); s.z = rest[j] * new Vector3(0, 0, 1); S[j] = s; }
        }
        // how far a place of the shaped outfit lies outside a wall
        float Gap(int j, Vector3 p)
        {
            var s = S[j]; if (s.len < 0) return -9; if (s.limb == 0) return Shells.Out(wall, s.at, p - s.c); var l = Q3.Back(rest[j]) * (p - s.c); float t = Mathf.Clamp01(l.y / s.len), ax = l.y - t * s.len, rr = Mathf.Abs(l.x) + Mathf.Abs(l.z) + 1e-9f, g = l.x / rr; g = l.z < 0 ? 2 - g : g; g = (g < 0 ? g + 4 : g) * (Folding.Na / 4f); int gi = (int)g; g -= gi; gi %= Folding.Na; int gj = (gi + 1) % Folding.Na; float tt = t * (Folding.Nt - 1); int ti = Mathf.Min((int)tt, Folding.Nt - 2); tt -= ti; int q = s.at + ti * Folding.Na; float R = (tube[q + gi] * (1 - g) + tube[q + gj] * g) * (1 - tt) + (tube[q + Folding.Na + gi] * (1 - g) + tube[q + Folding.Na + gj] * g) * tt; return Mathf.Sqrt(l.x * l.x + l.z * l.z + ax * ax) - R;
        }
        static Quaternion Turn(Vector3 x, Vector3 y, Vector3 z)
        {
            float t = x.x + y.y + z.z; Quaternion q; if (t > 0) { float s = Mathf.Sqrt(t + 1) * 2; q = new Quaternion((y.z - z.y) / s, (z.x - x.z) / s, (x.y - y.x) / s, s / 4); } else if (x.x > y.y && x.x > z.z) { float s = Mathf.Sqrt(1 + x.x - y.y - z.z) * 2; q = new Quaternion(s / 4, (y.x + x.y) / s, (z.x + x.z) / s, (y.z - z.y) / s); } else if (y.y > z.z) { float s = Mathf.Sqrt(1 + y.y - x.x - z.z) * 2; q = new Quaternion((y.x + x.y) / s, s / 4, (z.y + y.z) / s, (z.x - x.z) / s); } else { float s = Mathf.Sqrt(1 + z.z - x.x - y.y) * 2; q = new Quaternion((z.x + x.z) / s, (z.y + y.z) / s, s / 4, (x.y - y.x) / s); }
            float l = 1 / Mathf.Sqrt(q.x * q.x + q.y * q.y + q.z * q.z + q.w * q.w); return new Quaternion(q.x * l, q.y * l, q.z * l, q.w * l);
        }

        // ---- moving ----
        public void Still() { fresh = true; }
// how much work this one is worth: 0 the few nearest, 1 the others near by, 2 far off or one of a great crowd. Whoever stands far outside the world, for a picture, has no others beside him
        public static int Many = 4, Crowd = 12; static readonly List<FigureCloth> live = new List<FigureCloth>(); static int turn; int mine_; float away; float owed, calm_; bool idle, rests; Vector3[] last; float lastDt = 1;
        int Grade(Matrix4x4 M)
        {
            if (!Lean.On || !Cam.C) return 0; float q = (new Vector3(M.m03, M.m13, M.m23) - Cam.C.transform.position).sqrMagnitude; if (q > 200 * 200) return 0; away = q; mine_ = ++turn; if (!live.Contains(this)) { if (live.Count > 300) live.Clear(); live.Add(this); }
            int rank = 0, old = turn - 3 * live.Count - 3; foreach (var o in live) if (o != this && o.away < q && o.mine_ > old) rank++; return q > 256 || rank >= Crowd ? 2 : q > Near * Near || rank >= Many ? 1 : 0;
        }
        /// the end of a picture, when all bones are where they belong
        public JobHandle Swing(float dt)
        {
            // far off, and on somebody not quite near who stands still, every second picture is enough; at 30 pictures a second or less none is left out
            var M = f.root.localToWorldMatrix; int grade = Grade(M); idle = false; if (!fresh && dt > 0 && (grade == 2 || grade == 1 && rests) && owed + dt < .032f) { owed += dt; idle = true; return default(JobHandle); } dt += owed; owed = 0;
            float z = f.root.lossyScale.y; Vector3 mx = new Vector3(M.m00, M.m10, M.m20) / z, my = new Vector3(M.m01, M.m11, M.m21) / z, mz = new Vector3(M.m02, M.m12, M.m22) / z; var Q = Turn(mx, my, mz); var I = Q3.Back(Q); bool begin = fresh || dt > .25f, far = grade == 2, less = grade > 0;
            for (int i = 0; i < bx.Length; i++) { var r = f.rot[i]; bx[i] = r * new Vector3(1, 0, 0); by[i] = r * new Vector3(0, 1, 0); bz[i] = r * new Vector3(0, 0, 1); bt[i] = f.at[i] - r * f.J[i]; }
            // the body has moved on, and the cloth stays where it was in the world: its old places as they are seen from the body now
            Quaternion bq = I * wasQ; Vector3 bo = I * (new Vector3(was.m03 - M.m03, was.m13 - M.m13, was.m23 - M.m23) / z); float most = 0; if (!begin) for (int i = 0; i < n; i++) T0[i] = bq * T1[i] + bo;
            for (int i = 0; i < n; i++) { var W = w.W[i]; var p = B[i].rest; var s = Skin(W.boneIndex0, p) * W.weight0; if (W.weight1 > 0) s += Skin(W.boneIndex1, p) * W.weight1; if (W.weight2 > 0) s += Skin(W.boneIndex2, p) * W.weight2; if (W.weight3 > 0) s += Skin(W.boneIndex3, p) * W.weight3; T1[i] = s; if (!begin && B[i].fre <= 0) most = Mathf.Max(most, (s - T0[i]).sqrMagnitude); }
            // a leap across the world, or into another dance: it is simply there. Faster than any run: only so much of it is felt
            most = Mathf.Sqrt(most); if (most > 1.4f) begin = true; float with = !begin && dt > 0 && most > 9 * dt ? 1 - 9 * dt / most : 0;
            if (begin) for (int i = 0; i < n; i++) { X[i] = T0[i] = T1[i]; V[i] = Vector3.zero; } else for (int i = 0; i < n; i++) { var x = bq * X[i] + bo; if (with > 0) { x += (T1[i] - T0[i]) * with; T0[i] = T0[i] + (T1[i] - T0[i]) * with; } X[i] = x; V[i] = bq * V[i]; }
            for (int j = 0; j < Walls; j++) { var s = S[j]; if (s.len < 0) continue; int b = bone[j]; Vector3 c = Skin(b, mid[j]); var q = f.rot[b] * rest[j]; if (begin) { s.c0 = c; s.q0 = q; } else { s.c0 = bq * s.c1 + bo; s.q0 = bq * s.q1; if (with > 0) { s.c0 += (c - s.c0) * with; s.q0 = Q3.Mix(s.q0, q, with); } } s.c1 = c; s.q1 = q; S[j] = s; }
            { var h = S[1]; goes = begin ? Vector3.zero : bq * goes; if (!begin && dt > 0) goes += ((h.c1 - h.c0) / dt - goes) * (1 - Mathf.Exp(-9 * dt)); }
            float bob_ = 0; if (f.body.female && f.skins.Length > f.J.Length + 3) { /* how far the bust has just swung out (PeopleSoft.cs) */ int uc = bone[0]; var ahead = f.rot[uc] * new Vector3(0, 0, 1); for (int i = 0; i < 2; i++) bob_ = Mathf.Max(bob_, Vector3.Dot(f.skins[f.J.Length + i * 2].localPosition - f.at[uc], ahead)); bob_ = Mathf.Min(bob_, .03f); }
            int hairs = 0; if (f.hair != null && !far) { hairs = f.hair.d.nb; if (!hair.IsCreated || cut != f.hair.d) { if (hair.IsCreated) { hair.Dispose(); hairThick.Dispose(); } hair = V3(hairs); hairThick = new NativeArray<float>(f.hair.d.thick, Al); cut = f.hair.d; } for (int i = 0; i < hairs; i++) hair[i] = f.hair.End(i); } if (!hair.IsCreated) { hair = V3(1); hairThick = new NativeArray<float>(1, Al); }
            // does it rest? The body hardly moves, and neither does the cloth
            if (grade != 1) { rests = false; calm_ = 0; } else { if (last == null) last = new Vector3[n]; if (!begin && dt > 0) { int go_ = 0; float far_ = (rests ? .09f : .06f) * lastDt; far_ *= far_; for (int i = 0; i < n; i++) if ((X[i] - last[i]).sqrMagnitude > far_) go_++; calm_ = go_ <= n / 40 && most < .10f * dt ? calm_ + dt : 0; } else calm_ = 0; rests = calm_ > .3f; for (int i = 0; i < n; i++) last[i] = X[i]; lastDt = dt; }
            was = M; wasQ = Q; fresh = false; dt = Mathf.Min(dt, .10f); int steps = dt > 0 ? Mathf.Max(1, Mathf.CeilToInt(dt * (far ? 60 : less ? 90 : 120) - .01f)) : 0; clock += dt; float wa = .6f + .3f * Mathf.Sin(clock * .27f);
            return new Folding { n = n, steps = steps, evals = w.evals, corners = m, H = steps > 0 ? dt / steps : 0, goes = goes, bob = bob_, clock = clock - dt, wind = 1.5f * Mathf.Max(.2f, Dev.Wind), floor = .012f - f.over / z, lay = true, fine = !far, rounds = less ? 3 : 4, ahead = begin ? (far ? 20 : 70) : 0, down = I * new Vector3(0, -1 / z, 0), windTo = I * new Vector3(Mathf.Cos(wa), .06f, Mathf.Sin(wa)), hairs = hairs, hair = hair, hairThick = hairThick, B = B, K = K, S = S, wall = wall, tube = tube, clear = clear, T0 = T0, T1 = T1, X = X, V = V, Y = Y, N = N, hitN = hitN, hitV = hitV, hit = hit, inner = inner, lid = lid, ei = ei, on = on, ew = ew, ea = ea, ed = ed, held = held, E = E, Ea = Ea, Ed = Ed, En = En, off = off, face = face, hangOff = hangOff, op = op, no = no, eWalls = eWalls, over = over, sheets = w.panels.Count, contact = contact, link = link, span = span, sheetOf = sheetOf, sew = sew, sewOff = sewOff, seal = seal, sealOff = sealOff, mid = mid_, thick = thick, way = way, dom = dom, act = act, Lp = Lp, cp = cp, cn = cn, bx = bx, by = by, bz = bz, bt = bt, ji = ji, jw = jw }.Schedule();
        }
        /// when the work is done: into the mesh
        public void Into(Mesh cloth) { if (idle) return; if (m > c0 && !into) { Lay(cloth, op, no); return; } cloth.SetVertices(op); cloth.SetNormals(no); }
        // its own triangles are laid in once, before anybody sees the cloth: a mesh that gets other triangles while the rays look at it stops the graphics card
        void Lay(Mesh cloth, NativeArray<Vector3> op, NativeArray<Vector3> no) { into = true; var uv = new Vector4[m]; for (int i = 0; i < m; i++) if (i < c0) uv[i] = d.uv[d.corner[i]]; else { int k = (i - c0) * 3; Vector4 a = uv[w.extra[k]], b = uv[w.extra[k + 1]], c = uv[w.extra[k + 2]], q = a * w.how[k] + b * w.how[k + 1] + c * w.how[k + 2]; q.z = a.z; q.w = a.w; uv[i] = q; } cloth.Clear(); cloth.SetVertices(op); cloth.SetNormals(no); cloth.SetUVs(0, uv); cloth.triangles = w.tri; cloth.bounds = new Bounds(new Vector3(0, 1, 0), new Vector3(4, 4, 4)); }
        Vector3 Skin(int b, Vector3 p) { return bx[b] * p.x + by[b] * p.y + bz[b] * p.z + bt[b]; }
        public void Free()
        {
            live.Remove(this); if (!B.IsCreated) return; B.Dispose(); if (K.IsCreated) K.Dispose(); S.Dispose(); wall.Dispose(); lid.Dispose(); hit.Dispose(); inner.Dispose(); eWalls.Dispose(); over.Dispose(); link.Dispose(); span.Dispose(); sheetOf.Dispose(); sew.Dispose(); sewOff.Dispose(); seal.Dispose(); sealOff.Dispose(); mid_.Dispose(); thick.Dispose(); way.Dispose(); contact.Dispose(); dom.Dispose(); act.Dispose(); Lp.Dispose(); if (hair.IsCreated) { hair.Dispose(); hairThick.Dispose(); } foreach (var a in new[] { tube, clear, ew, ea, ed, held, jw }) a.Dispose(); foreach (var a in new[] { ei, on, ji }) a.Dispose(); foreach (var a in new[] { T0, T1, X, V, Y, N, hitN, hitV, E, Ea, Ed, En, off, face, hangOff, op, no, cp, cn, bx, by, bz, bt }) a.Dispose(); B = default(NativeArray<Bead>);
        }
        // for tests
        public int Points { get { return n; } } public int[] Tri { get { return w.tri; } } public Vector3 Place(int i) { return X[i]; } public Weave Net { get { return w; } }
    }
}
