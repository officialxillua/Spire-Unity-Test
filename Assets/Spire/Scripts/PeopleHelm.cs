using System;
using System.Collections.Generic;
using UnityEngine;

namespace SpireTest
{
    // Helmets, hats and hoods over hair. Seen from the middle of the head, every direction has a wall: the inside of what is worn there. Hair in that direction is pressed until it fits beneath,
    // near the rim it comes out from under it little by little, and what hangs below stays as it is and swings. All of this is reckoned once for a hairstyle, a body and a helmet, on the resting figure.
    // Circlets, bands and ribbons are open above: they flatten nothing. There the band grows wider until it lies on the hair, and only presses a shallow furrow into it.
    public class HelmData
    {
        const int A = 72, B = 36; const float Gap = .005f, Slope = .30f, Far = .45f, Keep = .62f;
        public readonly WearData d; public readonly int[] corner, tris; readonly float[] wall = new float[A * B], cover = new float[A * B], shell = new float[A * B]; readonly Vector3 mid; readonly float[] near = new float[A * B], off = new float[A * B]; /* off: how far a cell is from the shell, as an angle */ readonly Vector3[] W = new Vector3[A * B]; public readonly bool open; readonly int[] put; public int[] Put { get { return put; } } /* the places of the outfit that belong to it */
        static readonly Dictionary<string, HelmData> all = new Dictionary<string, HelmData>(); static readonly Dictionary<string, Pressed> done = new Dictionary<string, Pressed>(); static readonly List<string> order = new List<string>();
        public static void Forget() { all.Clear(); done.Clear(); order.Clear(); welds.Clear(); }
        public static HelmData Get(string id, bool fem) { string k = id + fem; HelmData h; if (all.TryGetValue(k, out h)) return h; char how = ' '; string own = id; int tail = id.IndexOf('~'); if (tail >= 0) { how = id[tail + 1]; id = id.Substring(0, tail); } var d = WearData.Get(id, fem); h = null; if (d != null) foreach (var p in d.parts) if (p.name == "helmet" && p.n > 0) { int solid; var t = Masks.Cut(d, p, id, fem, how, out solid); if (t != null) h = new HelmData(d, t, People.Body(fem), own, how == 'm', solid); break; } return all[k] = h; }
        static int Cell(Vector3 v) { float r = v.magnitude; if (r < 1e-6f) return 0; int a = (int)((Mathf.Atan2(v.x, v.z) / (2 * Mathf.PI) + .5f) * A), b = (int)(Mathf.Acos(Mathf.Clamp(v.y / r, -1, 1)) / Mathf.PI * B); return Mathf.Clamp(b, 0, B - 1) * A + Mathf.Clamp(a, 0, A - 1); }
        static Vector3 Way(int c) { float a = ((c % A + .5f) / A - .5f) * 2 * Mathf.PI, b = (c / A + .5f) / B * Mathf.PI; return new Vector3(Mathf.Sin(b) * Mathf.Sin(a), Mathf.Cos(b), Mathf.Sin(b) * Mathf.Cos(a)); }
        // between the cells it runs smoothly
        static float Read(float[] m, Vector3 v) { float r = Mathf.Max(1e-6f, v.magnitude), x = (Mathf.Atan2(v.x, v.z) / (2 * Mathf.PI) + .5f) * A - .5f, y = Mathf.Acos(Mathf.Clamp(v.y / r, -1, 1)) / Mathf.PI * B - .5f; int a = Mathf.FloorToInt(x), b = Mathf.FloorToInt(y); float u = x - a, w = y - b; Func<int, int, float> g = (i, j) => m[Mathf.Clamp(j, 0, B - 1) * A + (i % A + A) % A]; return Mathf.Lerp(Mathf.Lerp(g(a, b), g(a + 1, b), u), Mathf.Lerp(g(a, b + 1), g(a + 1, b + 1), u), w); }

        readonly string own; /* its name, with what is left out of it */ readonly int solid; /* so many corners are the hood; the mask comes after them */ readonly bool face; /* only a mask: the hair stays as it is */
        HelmData(WearData d, int[] part, BodyData body, string own, bool face, int solid)
        {
            this.d = d; this.own = own; this.face = face; this.solid = solid; mid = body.J[body.Bone("Head")] + new Vector3(0, .125f, -.012f); var C = new List<int>(); var at = new Dictionary<int, int>(); tris = new int[part.Length]; for (int i = 0; i < part.Length; i++) { int v = part[i], w; if (!at.TryGetValue(v, out w)) { at[v] = w = C.Count; C.Add(v); } tris[i] = w; } corner = C.ToArray(); { var has = new HashSet<int>(); foreach (int v in corner) has.Add(d.weld[v]); put = new List<int>(has).ToArray(); }
            // the inner wall in every direction in which there is one
            Wall(d.P, near);
            // from there it opens like a cone
            var on = new List<int>(); for (int i = 0; i < near.Length; i++) if (near[i] < 8) { on.Add(i); shell[i] = 1; } for (int i = 0; i < W.Length; i++) W[i] = Way(i);
            for (int i = 0; i < W.Length; i++) { float best = 9, close = 9; foreach (int j in on) { float k = Vector3.Dot(W[i], W[j]); if (k < .2f) continue; float a = Mathf.Acos(Mathf.Min(1, k)), r = near[j] - Gap + Mathf.Max(0, a - .06f) * Slope; if (r < best) best = r; if (a < close) close = a; } wall[i] = best; off[i] = close; float u = Mathf.Clamp01(1 - (close - .07f) / Far); cover[i] = u * u * (3 - 2 * u); }
            float roof = 0, whole = 0; for (int i = 0; i < W.Length; i++) if (W[i].y > .70f) { float k = Mathf.Sqrt(1 - W[i].y * W[i].y); whole += k; roof += shell[i] * k; } open = !face && roof < whole * .5f; if (!face) { Columns(); if (!full && !open) Brim(); }
        }
        /// the brim of a hat: how high it lies on the resting figure and how far it reaches (0: it has none). Hair that hangs below it is not thrown up through it
        public float brimY, brimR;
        void Brim()
        {
            const int M = 16; var lo = new float[M]; for (int i = 0; i < M; i++) lo[i] = 9; float far = 0; foreach (int w in put) { var p = d.P[w] - mid; float q = Mathf.Sqrt(p.x * p.x + p.z * p.z); if (q < .165f || p.y < -.06f) continue; int i = Mathf.Clamp((int)((Mathf.Atan2(p.x, p.z) / (2 * Mathf.PI) + .5f) * M), 0, M - 1); lo[i] = Mathf.Min(lo[i], p.y); far = Mathf.Max(far, q); }
            int n = 0; float y = 0; foreach (float v in lo) if (v < 8) { n++; y += v; } if (n < M * 3 / 4) return; Array.Sort(lo); brimY = mid.y + lo[2]; brimR = far;
        }
        // a full hood: closed at the sides and behind from the crown to below the chin. Beneath it no hair hangs out at all: whatever is longer is gathered inside. floor: how far down (an angle from straight up) hair may go in every direction
        public bool full; readonly float[] floor = new float[A]; readonly float[] shut = new float[A];
        void Columns()
        {
            const float Step = Mathf.PI / B; var low = new List<float>(); for (int a = 0; a < A; a++)
            {
                int last = -1, gap = 0, b = 0; for (; b < B; b++) { if (shell[b * A + a] > 0) { last = b; gap = 0; } else if (last >= 0 && ++gap > 2 || last < 0 && b > B / 3) break; } float end = (last + 1) * Step; bool closed = end > 120 * Mathf.Deg2Rad; shut[a] = closed ? 1 : 0;
                if (!closed) { /* the opening for the face: down to the collar, if there is one */ end = 146 * Mathf.Deg2Rad; for (b = Mathf.Max(last + 3, B / 2); b < B; b++) if (shell[b * A + a] > 0) { end = Mathf.Min(end, b * Step); break; } }
                floor[a] = end; if (Mathf.Abs((a + .5f) / A - .5f) * 360 > 75) low.Add(closed ? end : 0);
            }
            low.Sort(); full = /* open above or not: a crown with a veil is one too */ low[low.Count / 10] > 128 * Mathf.Deg2Rad && low[low.Count / 2] > 133 * Mathf.Deg2Rad; if (!full) return;
            foreach (var m in new[] { floor, shut }) { var o = (float[])m.Clone(); for (int a = 0; a < A; a++) { float t = 0, k = 9; for (int i = -2; i <= 2; i++) { float v = o[(a + i + A) % A]; t += v / 5; k = Mathf.Min(k, v); } m[a] = m == floor ? Mathf.Min(t, k + .05f) : t; } }
        }
        // where a point of the hair goes that has to stay inside: its direction is held above the rim, the deeper it hung the closer to it, and there it lies between the skull and the cloth
        Vector3 Tuck(Vector3 v, float s, float f, float q)
        {
            float r = v.magnitude, t = Mathf.Acos(Mathf.Clamp(v.y / r, -1, 1)), x = (Mathf.Atan2(v.x, v.z) / (2 * Mathf.PI) + .5f) * A - .5f; int a = Mathf.FloorToInt(x); float u = x - a; int i = (a % A + A) % A, j = (i + 1) % A; float end = Mathf.Lerp(floor[i], floor[j], u) - .10f, side = Mathf.Lerp(shut[i], shut[j], u), from = end - .50f;
            if (t > from) t = from + (end - from) * (1 - Mathf.Exp(-(t - from) / (end - from))); float fl = Mathf.Sqrt(v.x * v.x + v.z * v.z); Vector3 way = fl > 1e-5f ? new Vector3(v.x / fl * Mathf.Sin(t), Mathf.Cos(t), v.z / fl * Mathf.Sin(t)) : new Vector3(0, Mathf.Cos(t), -Mathf.Sin(t));
            // near the rim it keeps further from the cloth: head and shoulders do not turn as one there
            float w = Read(wall, way), deep = Mathf.Clamp01((t - from) / (end - from)); w = Mathf.Min(w, Mathf.Lerp(.30f, w, side)) - .004f - .018f * deep; var back = way * Mathf.Min(Squeeze(r, Mathf.Min(s, w - .003f), Mathf.Max(f, r), w), w); if (side > .99f) return back; v *= q / r; /* pressed beneath the brow already */
            // in the opening the locks beside the face hang as they were cut, only not further than to the collar, nor out over the shoulders
            float y = v.y, low = -.175f, top = -.095f; if (y < top) y = top - (top - low) * (1 - Mathf.Exp((y - top) / (top - low))); float x_ = Mathf.Abs(v.x), hold = Mathf.Clamp01((-.045f - v.y) / .06f); if (x_ > .060f) x_ = Mathf.Lerp(x_, .060f + .018f * (1 - Mathf.Exp((.060f - x_) / .018f)), hold); float z_ = v.z; if (z_ > .075f) z_ = Mathf.Lerp(z_, .075f + .018f * (1 - Mathf.Exp((.075f - z_) / .018f)), hold); return Vector3.Lerp(new Vector3(v.x < 0 ? -x_ : x_, y, z_), back, side);
        }

        // the nearest place of what is worn in every direction (9: nothing there). at: where the points of the outfit lie
        void Wall(Vector3[] at, float[] near)
        {
            for (int i = 0; i < near.Length; i++) near[i] = 9; var weld = d.weld; for (int i = 0; i < solid; i += 3)
            {
                Vector3 a = at[weld[corner[tris[i]]]], b = at[weld[corner[tris[i + 1]]]], c = at[weld[corner[tris[i + 2]]]]; int n = Mathf.Clamp(Mathf.CeilToInt(Mathf.Max((b - a).magnitude, Mathf.Max((c - a).magnitude, (c - b).magnitude)) / .005f), 1, 40);
                for (int x = 0; x <= n; x++) for (int y = 0; y <= n - x; y++) { var p = a + (b - a) * (x / (float)n) + (c - a) * (y / (float)n) - mid; if (p.y < -.16f) continue; float r = p.magnitude; int k = Cell(p); if (r < near[k]) near[k] = r; }
            }
        }
        // the cells of the band itself: close to the head, and neither what dangles from it nor what covers the face
        List<int> Band(float[] near, float[] bone, float[] more) { var o = new List<int>(); for (int i = 0; i < near.Length; i++) if (near[i] < 8 && W[i].y > -.38f && near[i] < bone[i] + (more != null ? more[i] : 0) + .06f) o.Add(i); return o; }
        static float Smooth(float u) { u = Mathf.Clamp01(u); return u * u * (3 - 2 * u); }
        // how deep a point of the hair lies when what reached from the skull (s) to f has to fit beneath w. What reaches further, a tail or a lock that hangs down, comes along as it is
        static float Squeeze(float r, float s, float f, float w) { if (f <= w) return r; float low = Mathf.Min(s, w - .003f); return r <= low ? r : r <= f ? low + (r - low) * Mathf.Clamp01((w - low) / Mathf.Max(1e-4f, f - low)) : r - (f - w); }
        // a circlet over this hair: o.off says how much further out every direction of it lies, dent and wall how the hair beneath gives way
        void Lay(HairData h, int k, float[] bone, Pressed o, out float[] wall, out float[] dent)
        {
            wall = new float[A * B]; dent = new float[A * B]; var thick = new float[A * B]; foreach (var r0 in h.P[k]) { var p = r0 - mid; int c = Cell(p); thick[c] = Mathf.Max(thick[c], p.magnitude); } Fill(thick, false); var on = Band(near, bone, null); if (on.Count == 0) return;
            var need = new float[on.Count]; for (int i = 0; i < need.Length; i++) { int c = on[i]; float t = Mathf.Min(thick[c], bone[c] + .06f); need[i] = t > bone[c] + .002f ? Mathf.Max(0, bone[c] + Mathf.Max(.007f, Keep * (t - bone[c])) + Gap - near[c]) : 0; }
            // a tail at the back must not pull it out of shape
            var sorted = (float[])need.Clone(); Array.Sort(sorted); float top = sorted[sorted.Length / 2] + .010f; var way = o.wide = new float[A * B];
            for (int i = 0; i < way.Length; i++) { float s = 0, all = 0; for (int j = 0; j < need.Length; j++) { float g = Mathf.Exp((Vector3.Dot(W[i], W[on[j]]) - 1) * 22.2f) + 1e-7f; s += g * Mathf.Min(top, need[j]); all += g; } way[i] = s / all; }
            var at = (Vector3[])d.P.Clone(); Widen(way, d.P, at); var next = new float[A * B]; Wall(at, next); on = Band(next, bone, way);
            for (int i = 0; i < wall.Length; i++) { float s = 0, all = 0, close = -1; foreach (int j in on) { float c = Vector3.Dot(W[i], W[j]); if (c > close) close = c; if (c < .82f) continue; float g = Mathf.Exp((c - 1) * 247) + 1e-9f; s += g * (next[j] - Gap); all += g; } wall[i] = all > 0 ? s / all : 9; dent[i] = Smooth(1 - (Mathf.Acos(Mathf.Clamp(close, -1, 1)) - .06f) / .38f); }
        }
        void Widen(float[] way, Vector3[] rest, Vector3[] at) { foreach (int i in put) { var p = rest[i] - mid; float r = p.magnitude; if (r > 1e-5f) at[i] += p * (Read(way, p) / r); } }
        /// moves the points of a circlet out onto this hair (null: a bald head, nothing moves)
        public void Widen(HairData hair, BodyData body, Vector3[] at) { if (open && hair != null) { var o = Press(hair, body); if (o.wide != null) Widen(o.wide, d.P, at); } }
        /// how far a point sticks out of the shell (metres; 0: beneath it, or not under it at all). For tests
        public float Out(Vector3 p) { p -= mid; int c = Cell(p); return shell[c] > 0 ? Mathf.Max(0, p.magnitude - wall[c] - Gap) : 0; }

        public class Pressed { public Vector3[] P, N, S, E; public BoneWeight[] W; public bool[] stiff; public float[] wide; /* beneath a full hood: the pieces of the locks that come out at the front, where they hang then, and the triangles without the web to what stays inside */ public bool[] front; public Vector3[] home; public int[] tris; /* made anew: where the paint of the hair sees them */ public Vector4[] U; }
        // ---- long hair in a full hood: the locks at the front come out of the opening, beside the face, and hang down before the chest. They keep their length and swing
        // the edge of the opening at the height y: how far round from the front, and how far out
        void Edge(int side, float y, out float az, out float rad)
        {
            float t = Mathf.Acos(Mathf.Clamp(y / Mathf.Sqrt(y * y + .0121f), -1, 1)); int b = Mathf.Clamp((int)(t / Mathf.PI * B), 0, B - 1); az = 75; rad = .12f; for (int k = -1; k <= 1; k++) { int row = Mathf.Clamp(b + k, 0, B - 1); for (int i = 3; i < A / 4; i++) { int c = row * A + (side > 0 ? A / 2 + i : A / 2 - 1 - i); if (shell[c] <= 0) continue; float a = (i + .5f) * 360f / A; if (a < az) { az = a; rad = near[c]; } break; } }
        }
        // how low the two lower tips of the hood hang in front
        float tip = 9; float Tip() { if (tip < 8) return tip; tip = -.215f; foreach (int i in put) { var v = d.P[i] - mid; if (v.z > .02f && Mathf.Abs(v.x) < .13f && v.y < tip) tip = v.y; } tip = Mathf.Max(tip, -.34f); return tip; }
        // the way of such a lock. lane: 0 beside the face, 1 along the edge of the hood
        Vector3 Path(int side, float lane, float y, float[] bone)
        {
            // beside the cheek, a little closer together at the collar, and there inside the two tips of the hood
            float low = Mathf.Max(y, -.215f), az, rad; Edge(side, low, out az, out rad); float x = low > -.10f ? .078f : Mathf.Lerp(.076f, .044f, Smooth((-.09f - low) / .10f)); x = Mathf.Min(x, Mathf.Max(.042f, Mathf.Sin(az * Mathf.Deg2Rad) * rad / Mathf.Sqrt(1 + low * low / .0121f) - .018f)) - (1 - lane) * .008f;
            float z = Mathf.Lerp(.058f, .095f, Smooth((-.02f - low) / .13f)); { /* outwards only below the two lower tips of the hood */ float from = Mathf.Min(low, Tip() - .012f); if (y < from) x += Mathf.Min(.044f, (from - y) * .42f); } return new Vector3(side * x, y, z);
        }
        // the part of the curtain at the side that comes along: a strip from its front edge on, some 7 cm wide. rim: how far round that edge is, for each side and height
        float[,] rim, fromTop, fromLow; static int Row(float y) { return Mathf.Clamp((int)((-.05f - y) / .02f), 0, 39); }
        void Rim(HairData h, int k, int[] dom, bool[] own)
        {
            var L = new List<float>[2, 40]; for (int q = 0; q < 2; q++) for (int n = 0; n < 40; n++) L[q, n] = new List<float>(); for (int i = 0; i < h.n; i++) { var v = h.P[k][i] - mid; if (v.y > -.055f || dom[i] >= 0 && own[dom[i]]) continue; float a = Mathf.Abs(Mathf.Atan2(v.x, v.z)) * Mathf.Rad2Deg; if (a > 58) L[v.x < 0 ? 0 : 1, Row(v.y)].Add(a); }
            fromTop = new float[2, 40]; fromLow = new float[2, 40]; for (int q = 0; q < 2; q++) { float was = 999; for (int n = 39; n >= 0; n--) { var l = L[q, n]; float a = 999; if (l.Count >= 6) { l.Sort(); a = l[l.Count / 20]; } if (was < 900) a = a > 900 ? was : Mathf.Max(a, was - 9); else if (a > 128) a = 999; fromLow[q, n] = was = a; } }
            rim = fromTop; for (int q = 0; q < 2; q++) { float was = 0; for (int n = 0; n < 40; n++) { var l = L[q, n]; float a = 999; if (l.Count >= 6) { l.Sort(); a = l[l.Count / 20]; if (n > 0 && was < 900) a = Mathf.Clamp(a, was - 6, was + 24); } if (a > 140) a = 999; if (n > 0 && was > 900) a = 999; rim[q, n] = was = a; } }
        }
        bool Strip(Vector3 v, int[] dom, bool[] own, int i) { if (v.y > -.055f || dom[i] >= 0 && own[dom[i]]) return false; float m = Mathf.Sqrt(v.x * v.x + v.z * v.z), a = Mathf.Abs(Mathf.Atan2(v.x, v.z)) * Mathf.Rad2Deg, e = rim[v.x < 0 ? 0 : 1, Row(v.y)] + shift; return e < 900 && a > e - 8 && a < e + .100f / Mathf.Max(.06f, m) * Mathf.Rad2Deg && m < .30f; }
        // some cuts have loose locks of full length beneath the curtain: one at each side is the best there is
        bool ribbon; bool Ribbon(HairData h, int k, bool[] own, int[] dom, int[] into, int[] count, float[] low)
        {
            var w = Weld(h, k); var up = new int[h.n]; for (int i = 0; i < h.n; i++) up[i] = i; Func<int, int> of = i => { while (up[i] != i) i = up[i] = up[up[i]]; return i; }; for (int i = 0; i < h.tris.Length; i += 3) { int a = of(w[h.tris[i]]); up[of(w[h.tris[i + 1]])] = a; up[of(w[h.tris[i + 2]])] = a; }
            var n = new Dictionary<int, int>(); var lo = new Dictionary<int, float>(); var hi = new Dictionary<int, float>(); var x = new Dictionary<int, float>(); for (int i = 0; i < h.n; i++) { int c = of(w[i]); var v = h.P[k][i] - mid; if (!n.ContainsKey(c)) { n[c] = 0; lo[c] = 9; hi[c] = -9; x[c] = 0; } n[c]++; lo[c] = Mathf.Min(lo[c], v.y); hi[c] = Mathf.Max(hi[c], v.y); x[c] += v.x; }
            var best = new[] { -1, -1 }; foreach (int c in n.Keys) { if (n[c] < 60 || n[c] > 600 || lo[c] > -.36f || hi[c] < -.08f) continue; float at = x[c] / n[c]; if (Mathf.Abs(at) < .012f) continue; int q = at < 0 ? 0 : 1; if (best[q] < 0 || lo[c] < lo[best[q]]) best[q] = c; } if (best[0] < 0 || best[1] < 0) return false;
            for (int i = 0; i < h.n; i++) { if (h.P[k][i].y - mid.y > -.055f) continue; int c = of(w[i]); for (int q = 0; q < 2; q++) if (c == best[q]) { into[i] = q + 1; count[q]++; low[q] = lo[c]; } } return count[0] > 40 && count[1] > 40;
        }
        int[] Weld(HairData h, int k) { int[] w; string key = h.style + k; if (!welds.TryGetValue(key, out w)) { var seen = new Dictionary<Vector3, int>(); w = new int[h.n]; for (int i = 0; i < h.n; i++) { int j; if (!seen.TryGetValue(h.P[k][i], out j)) seen[h.P[k][i]] = j = i; w[i] = j; } welds[key] = w; } return w; }
        float shift; int[] strip; static readonly Dictionary<string, int[]> welds = new Dictionary<string, int[]>();
        // the strip that begins shift further round: only what hangs together with its upper end, for each side how much and how far down
        void Hang(HairData h, int k, int[] dom, bool[] own, out int[] m, out int[] count, out float[] low)
        {
            var w = Weld(h, k);
            m = new int[h.n]; count = new int[2]; low = new float[2]; var up = new int[h.n]; for (int i = 0; i < h.n; i++) { up[i] = i; var v = h.P[k][i] - mid; if (Strip(v, dom, own, i)) m[i] = v.x < 0 ? 1 : 2; } Func<int, int> of = i => { while (up[i] != i) i = up[i] = up[up[i]]; return i; };
            for (int i = 0; i < h.tris.Length; i += 3) { int a = h.tris[i], b = h.tris[i + 1], c = h.tris[i + 2]; if (m[a] > 0 && m[a] == m[b]) up[of(w[a])] = of(w[b]); if (m[b] > 0 && m[b] == m[c]) up[of(w[b])] = of(w[c]); if (m[a] > 0 && m[a] == m[c]) up[of(w[a])] = of(w[c]); }
            var top = new HashSet<int>(); for (int i = 0; i < h.n; i++) if (m[i] > 0 && h.P[k][i].y - mid.y > -.095f) top.Add(of(w[i])); for (int i = 0; i < h.n; i++) { if (m[i] == 0) continue; if (!top.Contains(of(w[i]))) { m[i] = 0; continue; } int q = m[i] - 1; count[q]++; low[q] = Mathf.Min(low[q], h.P[k][i].y - mid.y); }
            // and the two rows of corners next to it: they are laid on its edge, so the edge comes out straight
            for (int ring = 0; ring < 3; ring++) { var add = new Dictionary<int, int>(); for (int i = 0; i < h.tris.Length; i += 3) { int g = 0; for (int c = 0; c < 3; c++) if (m[h.tris[i + c]] > 0) g = m[h.tris[i + c]]; if (g == 0) continue; for (int c = 0; c < 3; c++) { int v = h.tris[i + c]; var x = h.P[k][v] - mid; if (m[v] == 0 && x.y < -.055f && (g == 1) == (x.x < 0) && !(dom[v] >= 0 && own[dom[v]])) add[w[v]] = g; } } for (int v = 0; v < h.n; v++) { int g; if (m[v] == 0 && add.TryGetValue(w[v], out g)) m[v] = g; } }
        }
        // the pieces of a strand from i on, always along the branch that reaches lowest
        static List<int> Chain(HairData h, Vector3[] E, int i) { var l = new List<int>(); while (i >= 0) { l.Add(i); int next = -1; float low = 9; for (int j = i + 1; j < h.nb; j++) if (h.par[j] == i) { float y = Low(h, E, j); if (y < low) { low = y; next = j; } } i = next; } return l; }
        static float Low(HairData h, Vector3[] E, int i) { float y = E[i].y; for (int j = i + 1; j < h.nb; j++) if (h.par[j] == i) y = Mathf.Min(y, Low(h, E, j)); return y; }
        // ---- the same for every cut, whatever its own strands do: all of the long hair is gathered in the hood, and out of it at each side comes one flat lock, broad at the cheek, pointed at its end.
        // It borrows its corners from hair that nobody sees in there, the lowest at the back, and its joints from the two longest strands
        const int Rows = 17, Round = 8;
        bool Locks(HairData h, int k, int[] root, float[] bone, float bottom, Pressed o)
        {
            int nb = h.nb; var P = h.P[k]; Vector3[] S = (Vector3[])h.start[k].Clone(), E = (Vector3[])h.end[k].Clone(); var chain = new List<int>[2]; var one = new[] { -1, -1 }; for (int q = 0; q < 2; q++) { int best = 2; for (int c = 0; c < nb; c++) { if (root[c] != c || q == 1 && c == one[0]) continue; var l = Chain(h, h.end[k], c); if (l.Count > best) { best = l.Count; one[q] = c; chain[q] = l; } } if (one[q] < 0) return false; if (chain[q].Count > 9) chain[q].RemoveRange(9, chain[q].Count - 9); }
            // the corners: the lowest of the hair, both sides of the parting
            var order_ = new List<int>(); for (int i = 0; i < h.n; i++) if (P[i].y - mid.y < -.13f && P[i].z < mid.z + .02f) order_.Add(i); if (order_.Count < Rows * Round * 2) return false; order_.Sort((a, b) => { int c = P[a].y.CompareTo(P[b].y); return c != 0 ? c : a.CompareTo(b); }); var mine = new bool[h.n]; var front = new bool[nb]; var idle = new bool[nb];
            o.S = S; o.E = E; o.N = (Vector3[])h.N[k].Clone(); o.U = new Vector4[h.n]; for (int i = 0; i < h.n; i++) o.U[i] = new Vector4(-P[i].x, P[i].y, P[i].z, h.grow[i] / 255f); var T = new List<int>(h.tris.Length); var made = new List<int>(); int next = 0; for (int q = 0; q < 2; q++)
            {
                // its way, in even steps
                int side = q == 0 ? -1 : 1, n = chain[q].Count; var way = new List<Vector3>(); for (float y = -.03f; ; y -= .005f) { way.Add(Path(side, 1, y, bone)); if (y <= bottom) break; } float all = 0; for (int i = 1; i < way.Count; i++) all += (way[i] - way[i - 1]).magnitude; Func<float, Vector3> at = l => { for (int i = 1; i < way.Count; i++) { float m = (way[i] - way[i - 1]).magnitude; if (l <= m || i == way.Count - 1) return Vector3.Lerp(way[i - 1], way[i], l / Mathf.Max(1e-6f, m)); l -= m; } return way[0]; };
                /* the first piece is held by the hood, down to where the lock leaves it; the others share the rest */ float fast = 0; for (int i = 1; i < way.Count && way[i].y > -.112f; i++) fast += (way[i] - way[i - 1]).magnitude; Func<int, float> joint = i => i == 0 ? 0 : fast + (all - fast) * (i - 1) / (n - 1); for (int i = 0; i < n; i++) { int j = chain[q][i]; S[j] = mid + at(joint(i)); E[j] = mid + at(joint(i + 1)); front[j] = true; }
                int first = next; for (int a = 0; a < Rows; a++)
                {
                    float u = a / (Rows - 1f), l = all * u; Vector3 c = at(l), down = (at(Mathf.Min(all, l + .02f)) - at(Mathf.Max(0, l - .02f))).normalized; float to = side * Mathf.Lerp(48, 12, Smooth((-.10f - c.y) / .13f)) * Mathf.Deg2Rad; var ahead = new Vector3(Mathf.Sin(to), 0, Mathf.Cos(to)); ahead = (ahead - down * Vector3.Dot(ahead, down)).normalized; var over = Vector3.Cross(down, ahead);
                    float end = Mathf.Sqrt(Mathf.Max(0, 1 - Mathf.Pow(Mathf.Clamp01((u - .62f) / .38f), 1.7f))), wide = Mathf.Lerp(.015f, .021f, Smooth(u / .4f)) * Mathf.Max(.07f, end), thin = Mathf.Lerp(.0065f, .0075f, u) * Mathf.Max(.16f, end), on = l < fast ? l / fast : 1 + (l - fast) / (all - fast) * (n - 1); int z = Mathf.Clamp((int)on, 0, n - 1), z2 = Mathf.Clamp(on - z < .5f ? z - 1 : z + 1, 0, n - 1); float mix = z2 == z ? 0 : Mathf.Abs(on - z - .5f);
                    for (int b = 0; b < Round; b++)
                    {
                        int v = order_[next++]; float g = b * 2 * Mathf.PI / Round, co = Mathf.Cos(g), si = Mathf.Sin(g); mine[v] = true; var p = c + over * (co * wide) + ahead * (si * thin * (si < 0 ? .5f : 1)); o.P[v] = mid + p; o.N[v] = (over * (co * thin / wide) + ahead * si).normalized; o.U[v] = new Vector4(-o.P[v].x, o.P[v].y, o.P[v].z, Mathf.Lerp(.40f, 1, u)); o.W[v] = new BoneWeight { boneIndex0 = chain[q][z] + 1, weight0 = 1 - mix, boneIndex1 = chain[q][z2] + 1, weight1 = mix };
                    }
                }
                for (int a = 0; a + 1 < Rows; a++) for (int b = 0; b < Round; b++) { int c0 = order_[first + a * Round + b], c1 = order_[first + a * Round + (b + 1) % Round], d0 = order_[first + (a + 1) * Round + b], d1 = order_[first + (a + 1) * Round + (b + 1) % Round]; Action<int, int, int> tri = (x, y, w) => { if (Vector3.Dot(Vector3.Cross(o.P[y] - o.P[x], o.P[w] - o.P[x]), o.N[x] + o.N[y] + o.N[w]) < 0) { int t = y; y = w; w = t; } made.Add(x); made.Add(y); made.Add(w); }; tri(c0, c1, d0); tri(c1, d1, d0); }
            }
            // what the two strands hang from holds still, and what branches off them is folded onto them
            for (int q = 0; q < 2; q++) { for (int p = h.par[chain[q][0]]; p >= 0; p = h.par[p]) if (!front[p]) o.stiff[p] = true; foreach (int i in chain[q]) o.stiff[i] = i == chain[q][0]; } for (int i = 0; i < nb; i++) { int p = h.par[i]; if (p < 0 || front[i] || !(front[p] || idle[p])) continue; idle[i] = true; o.stiff[i] = true; S[i] = E[p]; E[i] = S[i] + new Vector3(0, -.01f, 0); }
            // everything else goes with the head, and with none of the pieces that go out
            Func<int, float, float> stay = (x, w) => x > 0 && (front[x - 1] || idle[x - 1]) ? 0 : w; for (int i = 0; i < h.n; i++) { if (mine[i]) continue; var g = o.W[i]; float w0 = stay(g.boneIndex0, g.weight0), w1 = stay(g.boneIndex1, g.weight1), w2 = stay(g.boneIndex2, g.weight2), w3 = stay(g.boneIndex3, g.weight3), rest = w0 + w1 + w2 + w3; if (rest < .999f) { if (rest < .05f) g = new BoneWeight { boneIndex0 = 0, weight0 = 1 }; else { g.weight0 = w0 / rest; g.weight1 = w1 / rest; g.weight2 = w2 / rest; g.weight3 = w3 / rest; g = Sort(g); } o.W[i] = g; } Low(i, P, o); }
            for (int i = 0; i < h.tris.Length; i += 3) { int a = h.tris[i], b = h.tris[i + 1], c = h.tris[i + 2]; if (mine[a] || mine[b] || mine[c]) continue; T.Add(a); T.Add(b); T.Add(c); } T.AddRange(made); o.front = front; o.home = (Vector3[])E.Clone(); o.tris = T.ToArray(); return true;
        }
        // what is left of the long hair beside the face, and was gathered in there, ends inside the hood above the collar, not in it
        void Low(int i, Vector3[] P, Pressed o) { if (P[i].y - mid.y > -.20f) return; var v = o.P[i] - mid; if (v.y > -.085f || v.z < -.02f) return; float u = Mathf.Clamp01((-.085f - v.y) / .09f), y_ = -.085f - .038f * u, k_ = 1 - .16f * u; o.P[i] = mid + new Vector3(v.x * k_, y_, v.z * (1 - .10f * u)); }
        void Front(HairData h, int k, float[] bone, float[] full_, Pressed o)
        {
            int nb = h.nb; var P = h.P[k]; Vector3[] S = h.start[k], E = h.end[k]; var root = new int[nb]; var kids = new int[nb]; for (int i = 0; i < nb; i++) { int p = h.par[i]; /* the net branches: a lock begins with the piece that comes down past the chin */ root[i] = p >= 0 && root[p] >= 0 ? root[p] : E[i].y - mid.y < -.10f && !h.top[i] ? i : -1; }
            // each strand: which side it is on at the height of the chin, how far round, and how far down it reaches
            var az = new float[nb]; var lo = new float[nb]; var seen = new bool[nb]; for (int i = 0; i < nb; i++) { lo[i] = 9; az[i] = 999; } for (int i = 0; i < nb; i++) { int c = root[i]; if (c < 0) continue; var a = S[i] - mid; var b = E[i] - mid; lo[c] = Mathf.Min(lo[c], b.y); if (i == c) { seen[c] = true; var q = a.y > -.10f ? Vector3.Lerp(a, b, (a.y + .10f) / Mathf.Max(1e-4f, a.y - b.y)) : a; az[c] = Mathf.Atan2(q.x, q.z) * Mathf.Rad2Deg; } }
            // what hangs on them: a real lock is narrow, a curtain goes round half the head
            var dom = new int[h.n]; var sum = new Vector3[nb]; var wide_ = new float[nb]; var many = new int[nb]; for (int i = 0; i < h.n; i++) { var w = h.W[i]; int x = w.boneIndex0 > 0 ? w.boneIndex0 : w.weight1 > 0 ? w.boneIndex1 : 0; dom[i] = x > 0 && root[x - 1] >= 0 ? root[x - 1] : -1; var v = P[i] - mid; if (dom[i] < 0 || v.y > -.10f || v.y < -.24f) continue; float m = Mathf.Sqrt(v.x * v.x + v.z * v.z); if (m > .01f) { sum[dom[i]] += new Vector3(v.x / m, 0, v.z / m); many[dom[i]]++; wide_[dom[i]] += m; } }
            var tail = new bool[nb]; /* tied hair that stands away from the head: too thick for the opening, it stays inside */ var front = new bool[nb]; float reach0 = 999, reach1 = 0, deep = 0; for (int c = 0; c < nb; c++)
            {
                if (root[c] != c || many[c] < 12) continue; var m = sum[c] / many[c]; float close = m.magnitude, a = Mathf.Atan2(m.x, m.z) * Mathf.Rad2Deg; az[c] = a; a = Mathf.Abs(a); tail[c] = wide_[c] / many[c] > .150f; if (tail[c] || close < .94f || a > 82 || a < 14 || lo[c] > -.20f) continue; front[c] = true; reach0 = Mathf.Min(reach0, a); reach1 = Mathf.Max(reach1, a); deep = Mathf.Min(deep, lo[c]);
            }
            var own = new bool[nb]; for (int c = 0; c < nb; c++) own[c] = front[c] || tail[c]; Rim(h, k, dom, own);
            // where those are short, but long hair hangs at both sides, a strand of that comes along: a strip of the curtain, gathered, on the best chain of its side
            var carry = new[] { -1, -1 }; var bottom = new float[2]; if (deep > -.29f) { var count = new int[2]; var best_ = new float[2]; strip = new int[h.n]; ribbon = Ribbon(h, k, own, dom, strip, count, bottom); if (!ribbon) foreach (float off in new[] { 0f, 9, 18, 27, 36, 50, 62 }) { rim = off < 40 ? fromTop : fromLow; shift = off < 40 ? off : off - 50; int[] m; int[] cn; float[] bt; Hang(h, k, dom, own, out m, out cn, out bt); for (int q = 0; q < 2; q++) { float good = -bt[q] - off * .0009f; if (cn[q] < 60 || good < best_[q] + .01f) continue; best_[q] = good; count[q] = cn[q]; bottom[q] = bt[q]; for (int i = 0; i < h.n; i++) if (m[i] == q + 1) strip[i] = q + 1; else if (strip[i] == q + 1) strip[i] = 0; } }
                if ((ribbon || count[0] > 60 && count[1] > 60) && Mathf.Max(bottom[0], bottom[1]) < -.185f && Mathf.Min(bottom[0], bottom[1]) < -.22f) for (int q = 0; q < 2; q++) { /* any strand that stays inside can lend its bones: the more it has the better */ int best = 3; for (int c = 0; c < nb; c++) { if (root[c] != c || front[c] || q == 1 && c == carry[0]) continue; int n = Chain(h, E, c).Count; if (n > best) { best = n; carry[q] = c; } } } if (carry[0] < 0 || carry[1] < 0) carry[0] = carry[1] = -1; }
            for (int i = 0; i < nb; i++) if (root[i] >= 0 && front[root[i]]) front[i] = true; var idle = new bool[nb]; var chain = new List<int>[2]; if (carry[0] >= 0) for (int q = 0; q < 2; q++) { chain[q] = Chain(h, E, carry[q]); foreach (int i in chain[q]) front[i] = true; } bool any = false; foreach (bool q in front) any |= q;  if (!any) return;
            { float least = 0; for (int c = 0; c < nb; c++) if (root[c] == c && front[c] && (carry[0] < 0 || c != carry[0] && c != carry[1])) least = Mathf.Min(least, lo[c]); if (carry[0] >= 0) least = Mathf.Min(bottom[0], bottom[1]); if (least < -.285f && Locks(h, k, root, bone, Mathf.Max(least, -.46f), o)) return; }
            // each strand is laid along its way by its own length: from where it grows round the head inside the hood to the opening, and down from there
            if (carry[0] >= 0)
            {
                S = (Vector3[])S.Clone(); E = (Vector3[])E.Clone(); o.S = S; o.E = E; for (int q = 0; q < 2; q++)
                {
                    int side = q == 0 ? -1 : 1, n = chain[q].Count; float all = -.03f - bottom[q], y = -.03f; var at = Path(side, 1, y, bone); float step = all / n, left = step; S[chain[q][0]] = mid + at; for (int i = 0; i < n; i++) { left = step; while (left > 1e-5f) { var to = Path(side, 1, y - .01f, bone); float d = (to - at).magnitude; if (d <= left) { at = to; y -= .01f; left -= d; } else { float u = left / d; at = Vector3.Lerp(at, to, u); y -= .01f * u; left = 0; } } E[chain[q][i]] = mid + at; if (i + 1 < n) S[chain[q][i + 1]] = mid + at; }
                }
            }
            // the side branches of a strand that lends its bones carry nothing now: they are folded onto it, or they would swing about like levers
            if (carry[0] >= 0) for (int i = 0; i < nb; i++) { int p = h.par[i]; if (p < 0 || chain[0].Contains(i) || chain[1].Contains(i) || !(chain[0].Contains(p) || chain[1].Contains(p) || idle[p])) continue; idle[i] = true; o.stiff[i] = true; S[i] = E[p]; E[i] = S[i] + new Vector3(0, -.01f, 0); }
            var home = (Vector3[])E.Clone(); var went = new float[nb]; var ways = new Dictionary<int, Vector3[]>(); for (int i = 0; i < nb; i++)
            {
                if (!front[i]) continue; if (carry[0] >= 0 && (chain[0].Contains(i) || chain[1].Contains(i))) { o.stiff[i] = E[i].y - mid.y > -.095f; continue; } int c = root[i], pa = h.par[i], side = az[c] < 0 ? -1 : 1; Vector3[] L; if (!ways.TryGetValue(c, out L))
                {
                    float lane = reach1 - reach0 < 4 ? .5f : (Mathf.Abs(az[c]) - reach0) / (reach1 - reach0); var p0 = S[c] - mid; float a0 = Mathf.Abs(Mathf.Atan2(p0.x, p0.z)) * Mathf.Rad2Deg; if (p0.x * side < 0) a0 = 0; var first = Path(side, lane, -.075f, bone); float a1 = Mathf.Atan2(first.x * side, first.z) * Mathf.Rad2Deg, r1 = Mathf.Sqrt(first.x * first.x + first.z * first.z), r0 = Mathf.Sqrt(p0.x * p0.x + p0.z * p0.z), y0 = Mathf.Max(p0.y, -.05f); var l = new List<Vector3>(); const int N = 12;
                    for (int n = 0; n < N; n++) { float u = n / (float)N, y = Mathf.Lerp(y0, first.y, u), a = Mathf.Lerp(a0, a1, Smooth(u)) * Mathf.Deg2Rad; var w = new Vector3(side * Mathf.Sin(a), y / .105f, Mathf.Cos(a)); float m = w.magnitude, inner = (Read(wall, w) - .012f) / m, q = Mathf.Max(Mathf.Lerp(r0, r1, u), (Read(bone, w) + .008f) / m); l.Add(new Vector3(w.x * Mathf.Min(q, inner), y, w.z * Mathf.Min(q, inner))); }
                    for (float y = first.y; y > -1.1f; y -= .02f) l.Add(Path(side, lane, y, bone)); ways[c] = L = l.ToArray();
                }
                float far = (pa >= 0 && front[pa] && root[pa] == c ? went[pa] : 0) + (E[i] - S[i]).magnitude, left = far; went[i] = far; int j = 0; for (; j < L.Length - 2; j++) { float d = (L[j + 1] - L[j]).magnitude; if (d >= left) break; left -= d; } var way = L[j] + (L[j + 1] - L[j]) * (left / Mathf.Max(1e-5f, (L[j + 1] - L[j]).magnitude)); home[i] = mid + way; o.stiff[i] = way.y > -.095f;
            }
            // whose corner is whose: a corner between a lock that comes out and one that stays in goes with the one that holds more of it
            var lent = new bool[nb]; if (carry[0] >= 0) foreach (var l in chain) foreach (int i in l) lent[i] = true; var mine = new float[h.n]; o.N = (Vector3[])h.N[k].Clone(); var mean = new Vector3[2, 40]; var got = new int[2, 40]; Func<float, int> row = Row;
            if (carry[0] >= 0)
            {
                for (int i = 0; i < h.n; i++) { var v = P[i] - mid; if (strip[i] == 0) continue; int q = strip[i] - 1, n = row(v.y); mean[q, n] += v; got[q, n]++; } for (int q = 0; q < 2; q++) for (int n = 0; n < 40; n++) if (got[q, n] > 0) mean[q, n] /= got[q, n]; else if (n > 0) mean[q, n] = mean[q, n - 1];
            }
            for (int i = 0; i < h.n; i++)
            {
                var b = h.W[i]; var v = P[i]; var rel = v - mid; if (carry[0] >= 0 && strip[i] > 0)
                {
                    int q = strip[i] - 1, side = q == 0 ? -1 : 1, n = row(rel.y); float u = Mathf.Clamp01((-.05f - rel.y) / .02f - n - .5f); var m = Vector3.Lerp(mean[q, n], mean[q, Mathf.Min(39, n + 1)], u); var d = rel - m; float ma = Mathf.Atan2(m.x, m.z); Vector3 tang = new Vector3(Mathf.Cos(ma), 0, -Mathf.Sin(ma)), outw = new Vector3(Mathf.Sin(ma), 0, Mathf.Cos(ma)); float wide = Vector3.Dot(d, tang), thin = Vector3.Dot(d, outw);
                    float along = -.03f - rel.y, run = 0, part = 0; int here = 0; for (; here < chain[q].Count; here++) { float len = (E[chain[q][here]] - S[chain[q][here]]).magnitude; if (run + len >= along || here == chain[q].Count - 1) { part = Mathf.Min(1.4f, (along - run) / Mathf.Max(1e-4f, len)); break; } run += len; }
                    int z0 = chain[q][here]; float to = side * Mathf.Lerp(44, 9, Smooth((-.10f - rel.y) / .13f)) * Mathf.Deg2Rad, end_ = ribbon ? 1 : Mathf.Lerp(.30f, 1, Smooth((rel.y - bottom[q]) / .11f)), tight = Mathf.Lerp(.42f, .62f, Smooth((-.16f - rel.y) / .16f)); Vector3 t2 = new Vector3(Mathf.Cos(to), 0, -Mathf.Sin(to)), o2 = new Vector3(Mathf.Sin(to), 0, Mathf.Cos(to)); o.P[i] = S[z0] + (E[z0] - S[z0]) * part + t2 * (end_ * (ribbon ? Mathf.Clamp(wide, -.040f, .040f) : 1.75f * Mathf.Clamp(wide, -.020f, .020f)) * (ribbon ? Mathf.Lerp(.70f, 1.1f, Smooth((-.25f - rel.y) / .14f)) : Mathf.Lerp(.38f, .95f, Smooth((-.25f - rel.y) / .16f)))) + o2 * (Mathf.Clamp(thin, -.03f, .03f) * .7f);
                    float turn = to - ma, cs = Mathf.Cos(turn), sn = Mathf.Sin(turn); var nn = h.N[k][i]; o.N[i] = new Vector3(cs * nn.x + sn * nn.z, nn.y, cs * nn.z - sn * nn.x);
                    int other = part < .5f ? (here > 0 ? chain[q][here - 1] : z0) : (here + 1 < chain[q].Count ? chain[q][here + 1] : z0); float mix = Mathf.Clamp01(Mathf.Abs(part - .5f)) * (other == z0 ? 0 : 1); o.W[i] = new BoneWeight { boneIndex0 = z0 + 1, weight0 = 1 - mix, boneIndex1 = other + 1, weight1 = mix }; mine[i] = 1; continue;
                }
                float a = 0, zz = 0; for (int j = 0; j < 4; j++) { int x = j == 0 ? b.boneIndex0 : j == 1 ? b.boneIndex1 : j == 2 ? b.boneIndex2 : b.boneIndex3; float w = j == 0 ? b.weight0 : j == 1 ? b.weight1 : j == 2 ? b.weight2 : b.weight3; if (x == 0 || w <= 0) continue; if (front[x - 1] && !lent[x - 1]) a += w; else zz += w; }
                Func<int, float, float> stay = (x, w) => x > 0 && front[x - 1] ? 0 : w; if (a <= zz)
                {
                    // it stays inside: with the head, and with none of the pieces that go out
                    var g = o.W[i]; float w0 = stay(g.boneIndex0, g.weight0), w1 = stay(g.boneIndex1, g.weight1), w2 = stay(g.boneIndex2, g.weight2), w3 = stay(g.boneIndex3, g.weight3), rest = w0 + w1 + w2 + w3; if (rest < .999f) { if (rest < .05f) g = new BoneWeight { boneIndex0 = 0, weight0 = 1 }; else { g.weight0 = w0 / rest; g.weight1 = w1 / rest; g.weight2 = w2 / rest; g.weight3 = w3 / rest; g = Sort(g); } o.W[i] = g; } continue;
                }
                mine[i] = a; int main = -1; float top = 0; Action<int, float> look = (x, w) => { if (x > 0 && front[x - 1] && !lent[x - 1] && w > top) { top = w; main = x - 1; } }; look(b.boneIndex0, b.weight0); look(b.boneIndex1, b.weight1); look(b.boneIndex2, b.weight2); look(b.boneIndex3, b.weight3);
                // it is gathered where it passes the opening, and opens out again further down
                { Vector3 d = E[main] - S[main], on = S[main] + d * Mathf.Clamp(Vector3.Dot(v - S[main], d) / Mathf.Max(1e-8f, d.sqrMagnitude), -.5f, 1.5f); float y = rel.y, tight = Mathf.Lerp(.85f, .48f, Smooth((.02f - y) / .08f)); tight = Mathf.Lerp(tight, .92f, Smooth((-.25f - y) / .14f)); v = on + (v - on) * tight; }
                { float all = 0; Func<int, float, float> keep = (x, w) => { float u = x == 0 || front[x - 1] && !lent[x - 1] ? w : 0; all += u; return u; }; b.weight0 = keep(b.boneIndex0, b.weight0); b.weight1 = keep(b.boneIndex1, b.weight1); b.weight2 = keep(b.boneIndex2, b.weight2); b.weight3 = keep(b.boneIndex3, b.weight3); b.weight0 /= all; b.weight1 /= all; b.weight2 /= all; b.weight3 /= all; float head = 1 - a / all; o.P[i] = Vector3.Lerp(v, o.P[i], head); o.W[i] = Sort(b); }
            }
            for (int i = 0; i < h.n; i++) if (mine[i] <= 0) Low(i, P, o);
            var T = new List<int>(h.tris.Length); for (int i = 0; i < h.tris.Length; i += 3) { int a = h.tris[i], b = h.tris[i + 1], c = h.tris[i + 2]; int n = (mine[a] > 0 ? 1 : 0) + (mine[b] > 0 ? 1 : 0) + (mine[c] > 0 ? 1 : 0); if (n == 3 && ((o.P[a].x > mid.x) != (o.P[b].x > mid.x) || (o.P[a].x > mid.x) != (o.P[c].x > mid.x))) continue; if (n > 0 && n < 3 && Mathf.Min(P[a].y, Mathf.Min(P[b].y, P[c].y)) - mid.y < -.045f) continue; T.Add(a); T.Add(b); T.Add(c); }
            o.front = front; o.home = home; o.tris = T.ToArray();
        }
        /// the hair of this style as it lies under this helmet
        public Pressed Press(HairData h, BodyData body)
        {
            string key = h.style + own + body.female; Pressed o; if (done.TryGetValue(key, out o)) return o; int k = body.female ? 0 : 1; var P = h.P[k]; o = new Pressed { P = new Vector3[h.n], W = new BoneWeight[h.n], stiff = new bool[h.nb] }; if (face) { Array.Copy(P, o.P, h.n); Array.Copy(h.W, o.W, h.n); done[key] = o; order.Add(key); return o; }
            // how thick skull and hair are in every direction
            var bone = new float[A * B]; var full_ = new float[A * B]; for (int i = 0; i < body.n; i++) { var p = new Vector3(-body.uv[i].x, body.uv[i].y, body.uv[i].z) - mid; if (p.y < -.12f || p.magnitude > .16f) continue; int c = Cell(p); bone[c] = Mathf.Max(bone[c], p.magnitude); } foreach (var r0 in P) { var p = r0 - mid; int c = Cell(p); full_[c] = Mathf.Max(full_[c], p.magnitude); } Fill(bone, false); Fill(full_, true); var cover = this.cover; float[] ring = null; if (open) Lay(h, k, bone, o, out ring, out cover);
            for (int i = 0; i < h.n; i++)
            {
                var v = P[i] - mid; float r = v.magnitude; if (r < 1e-4f) { o.P[i] = P[i]; o.W[i] = h.W[i]; continue; } float s = Read(bone, v), f = Read(full_, v), c = Read(cover, v), w, q;
                // the locks keep their order, one above the other, only closer together
                if (open) { w = Mathf.Max(Read(ring, v), s + .006f); /* never into the skin */ q = c > 0 ? r + (Squeeze(r, s, Mathf.Min(f, s + .06f), w) - r) * c : r; }
                else
                {
                    w = Read(wall, v); /* below the rim it lies on the skin, not in it */ w = Mathf.Max(w, Mathf.Lerp(w, s + .009f, Mathf.Clamp01((.75f - Read(shell, v)) * 2.5f)));
                    if (d.Hooded) { q = f > w ? Mathf.Min(Squeeze(r, s, f, w), w) : r; }
                    // what hangs out below a helmet is not drawn up to it: down there only what lies close to the head gives way
                    else { float down = Mathf.Clamp01((-.15f - v.y / r) / .3f); f = Mathf.Lerp(f, Mathf.Min(f, Mathf.Max(s + .07f, w + .01f)), down); q = Squeeze(r, s, f, w); q = Mathf.Lerp(q, r, down * (1 - Smooth((.55f - Read(off, v)) / .40f))); }
                }
                o.P[i] = mid + v * (q / r); if (full) { var to = Tuck(v, s, f, q); float far = (to - v).magnitude; o.P[i] = mid + to; /* what was gathered in goes with the head */ c = Mathf.Max(c, Smooth(far / .02f)); }
                var b = h.W[i]; if (c > .003f) { float u = 1 - c; b.weight0 *= u; b.weight1 *= u; b.weight2 *= u; b.weight3 *= u; if (b.boneIndex0 == 0) b.weight0 += c; else if (b.boneIndex1 == 0) b.weight1 += c; else if (b.boneIndex2 == 0) b.weight2 += c; else { b.boneIndex3 = 0; b.weight3 = c; } float all = b.weight0 + b.weight1 + b.weight2 + b.weight3; b.weight0 /= all; b.weight1 /= all; b.weight2 /= all; b.weight3 /= all; b = Sort(b); } o.W[i] = b;
            }
            for (int i = 0; i < h.nb; i++) { var e = h.end[k][i] - mid; o.stiff[i] = Read(cover, e) > .55f || full && (Tuck(e, Read(bone, e), Read(full_, e), e.magnitude) - e).magnitude > .012f; } if (full) Front(h, k, bone, full_, o); done[key] = o; order.Add(key); if (order.Count > 40) { done.Remove(order[0]); order.RemoveAt(0); } return o;
        }
        static BoneWeight Sort(BoneWeight b) { for (int n = 0; n < 3; n++) { if (b.weight1 > b.weight0) { float w = b.weight0; int i = b.boneIndex0; b.weight0 = b.weight1; b.boneIndex0 = b.boneIndex1; b.weight1 = w; b.boneIndex1 = i; } if (b.weight2 > b.weight1) { float w = b.weight1; int i = b.boneIndex1; b.weight1 = b.weight2; b.boneIndex1 = b.boneIndex2; b.weight2 = w; b.boneIndex2 = i; } if (b.weight3 > b.weight2) { float w = b.weight2; int i = b.boneIndex2; b.weight2 = b.weight3; b.boneIndex2 = b.boneIndex3; b.weight3 = w; b.boneIndex3 = i; } } return b; }
        // cells in which nothing lies take over from their neighbours. wide: the greatest of the neighbours counts too
        static void Fill(float[] m, bool wide) { for (int n = 0; n < 6; n++) { var o = (float[])m.Clone(); for (int i = 0; i < m.Length; i++) { if (o[i] > 0 && !(wide && n == 0)) continue; float s = 0; int c = 0; float top = o[i]; for (int y = -1; y <= 1; y++) for (int x = -1; x <= 1; x++) { int b = i / A + y; if (b < 0 || b >= B) continue; float v = o[b * A + (i % A + x + A) % A]; if (v > 0) { s += v; c++; top = Mathf.Max(top, v); } } if (c > 0) m[i] = wide ? top : s / c; } } }
    }

    // What hangs from a headpiece and swings: the ends of a headband, the cloth strips of a cap, the tip of a hat. Each has a few joints of its own; the corners go along with those. Nothing here changes a triangle
    public class Dangle
    {
        public int[] corner; public float[] t; public int n; /* pieces */ public bool lies; /* it lies on the hair behind the head, and not in it */ public float hold, damp, air, most;
        public static List<Dangle> Of(HelmData h)
        {
            var o = new List<Dangle>(); string id = h.d.id; var P = h.d.P; int m = h.corner.Length; if (id == "swizard")
            {
                // above y 2.03 the hat bends. How far along: by its height, the tip leans over
                var c = new List<int>(); var t = new List<float>(); for (int i = 0; i < m; i++) { float y = P[h.d.weld[h.corner[i]]].y; if (y > 2.03f) { c.Add(i); t.Add(Mathf.Clamp01((y - 2.03f) / .125f)); } } if (c.Count > 20) o.Add(new Dangle { corner = c.ToArray(), t = t.ToArray(), n = 2, hold = 420, damp = 7, air = 1.2f, most = .035f }); return o;
            }
            if (id != "sbrawl" && id != "start_cleric") return o;
            // every piece that hangs together, long and narrow, behind the head
            var up = new Dictionary<int, int>(); Func<int, int> of = i => { while (up[i] != i) i = up[i] = up[up[i]]; return i; }; foreach (int v in h.corner) up[h.d.weld[v]] = h.d.weld[v]; for (int i = 0; i < h.tris.Length; i += 3) { int a = of(h.d.weld[h.corner[h.tris[i]]]); for (int k = 1; k < 3; k++) up[of(h.d.weld[h.corner[h.tris[i + k]]])] = a; }
            var all = new Dictionary<int, List<int>>(); for (int i = 0; i < m; i++) { int g = of(h.d.weld[h.corner[i]]); List<int> l; if (!all.TryGetValue(g, out l)) all[g] = l = new List<int>(); l.Add(i); }
            foreach (var l in all.Values)
            {
                float top = -9, low = 9, front = -9; foreach (int i in l) { var p = P[h.d.weld[h.corner[i]]]; top = Mathf.Max(top, p.y); low = Mathf.Min(low, p.y); front = Mathf.Max(front, p.z); } if (front > -.12f || top - low < .10f) continue;
                var t = new float[l.Count]; for (int k = 0; k < t.Length; k++) t[k] = (top - P[h.d.weld[h.corner[l[k]]]].y) / (top - low); bool stiff = id == "start_cleric"; o.Add(new Dangle { corner = l.ToArray(), t = t, n = 4, lies = true, hold = stiff ? 95 : 60, damp = stiff ? 8 : 6.5f, air = 0, most = 9 });
            }
            return o;
        }
    }

    // a helmet on a head: a piece of its own, so that it can come from another set than the rest
    public class FigureHelm
    {
        public readonly HelmData h; readonly Figure f; readonly GameObject g; readonly Mesh mesh; readonly Material mat; public readonly SkinnedMeshRenderer skin; readonly Vector3[] low; Vector3[] at, now; /* KIT-POOL: these two may be longer than the helmet asks (Hand.cs) */ HairData hair; /// where its places are on this body
        public Vector3[] Places { get { return at; } }
        public FigureHelm(Figure f, HelmData h)
        {
            hangs = Dangle.Of(h); foreach (var q in hangs) joints += q.n; own = new Transform[joints]; J = new Vector3[joints + hangs.Count]; X = new Vector3[J.Length]; V = new Vector3[J.Length]; for (int i = 0; i < joints; i++) own[i] = f.Bone("Dangle " + i);
            this.f = f; this.h = h; var d = h.d; int n = h.corner.Length; at = Hand.Take<Vector3>(d.nw); now = Hand.Take<Vector3>(d.nw); low = d.low; var W = Hand.Take<BoneWeight>(n, true); var uv = Hand.Take<Vector4>(n); /* KIT-POOL */ for (int i = 0; i < n; i++) { W[i] = d.W[h.corner[i]]; uv[i] = d.uv[h.corner[i]]; uv[i].z = (int)uv[i].z & 7; } Bind(W); mat = new Material(Mats.Get("SpireWear")) { name = "Helmet " + d.id }; var t = d.Paint; mat.SetFloat("_Pic", t ? 1 : 0); if (t) mat.SetTexture("_MainTex", t);
            mesh = new Mesh { name = "Helmet " + d.id }; mesh.MarkDynamic(); var none = Hand.Take<Vector3>(n); mesh.SetVertices(none, 0, n); mesh.SetNormals(none, 0, n); mesh.SetUVs(0, uv, 0, n); mesh.boneWeights = W; Hand.Back(ref none); Hand.Back(ref uv); Hand.Back(ref W); /* KIT-POOL */ mesh.triangles = h.tris; g = new GameObject("Helmet " + d.id); g.transform.SetParent(f.root, false); skin = g.AddComponent<SkinnedMeshRenderer>(); skin.sharedMaterial = mat;
        }
        /// the hair it is worn over (null: none). A circlet lies on the hair
        public void Over(HairData d) { if (hair == d) return; hair = d; if (h.open) Shape(); }
        public void Shape()
        {
            var d = h.d; int n = h.corner.Length; d.Place(f.look, at); h.Widen(hair, f.body, at); d.Normals(at, now); var P = Hand.Take<Vector3>(n); var N = Hand.Take<Vector3>(n); var T = Hand.Take<Vector4>(n); /* KIT-POOL */ for (int i = 0; i < n; i++) { int v = h.corner[i], w = d.weld[v]; P[i] = at[w]; N[i] = Facing.Unit(d.N[v] + now[w] - low[w]); T[i] = new Vector4(now[w].x, now[w].y, now[w].z, 1); }
            mesh.SetVertices(P, 0, n); mesh.SetNormals(N, 0, n); mesh.SetTangents(T, 0, n); if (joints == 0) { mesh.bindposes = f.soft.Rest(); mesh.RecalculateBounds(); skin.bones = f.skins; } else Joints(P); skin.sharedMesh = mesh; f.Soft(skin); Hand.Back(ref P); Hand.Back(ref N); Hand.Back(ref T); /* KIT-POOL */
        }
        // ---- what hangs from it and swings
        readonly List<Dangle> hangs; readonly int joints; readonly Transform[] own; readonly Vector3[] J, X, V; bool still = true; Vector3 rootWas; Quaternion turnWas = Quaternion.identity; Vector3 headWas; Vector3[] over = new Vector3[0];
        // the corners share themselves out between the two joints next to them; up at the knot they stay with the head
        void Bind(BoneWeight[] W)
        {
            int first = f.skins.Length, b0 = first; foreach (var q in hangs) { for (int i = 0; i < q.corner.Length; i++) { float u = q.t[i] * q.n; int a = Mathf.Clamp((int)u, 0, q.n - 1); float w = u - a - .5f; int c = Mathf.Clamp(w < 0 ? a - 1 : a + 1, -1, q.n - 1); w = Mathf.Abs(w); if (c == a) w = 0; W[q.corner[i]] = new BoneWeight { boneIndex0 = b0 + a, weight0 = 1 - w, boneIndex1 = c < 0 ? f.Head : b0 + c, weight1 = w }; } b0 += q.n; }
        }
        void Joints(Vector3[] P)
        {
            // where the joints are on this head: the middle of the strip at that height
            int j = 0; foreach (var q in hangs) { for (int k = 0; k <= q.n; k++) { Vector3 sum = Vector3.zero; float all = 0; for (int i = 0; i < q.corner.Length; i++) { float w = 1 - Mathf.Abs(q.t[i] * q.n - k) * 1.6f; if (w <= 0) continue; sum += P[q.corner[i]] * w; all += w; } J[j + k] = all > 0 ? sum / all : k > 0 ? J[j + k - 1] : f.J[f.Head]; } j += q.n + 1; }
            var B = f.soft.Rest(); int first = B.Length; Array.Resize(ref B, first + joints); var T = new Transform[first + joints]; Array.Copy(f.skins, T, first); int b = first; j = 0; foreach (var q in hangs) { for (int k = 0; k < q.n; k++) { B[b] = Matrix4x4.Translate(-J[j + k]); T[b] = own[b - first]; b++; } j += q.n + 1; } mesh.bindposes = B; mesh.RecalculateBounds(); skin.bones = T; still = true; Lay();
        }
        static Quaternion Between(Vector3 a, Vector3 b) { float c = 1 + Vector3.Dot(a, b); if (c < .02f) c = .02f; var x = Vector3.Cross(a, b); float m = 1 / Mathf.Sqrt(x.x * x.x + x.y * x.y + x.z * x.z + c * c); return new Quaternion(x.x * m, x.y * m, x.z * m, c * m); }
        static bool Sound(Vector3 v) { return v.sqrMagnitude < 100; } // neither endless nor no number at all
        void Lay()
        {
            if (joints == 0) return; var r = f.rot[f.Head]; var at_ = f.at[f.Head] - r * f.J[f.Head]; int j = 0, b = 0; foreach (var q in hangs) { for (int k = 0; k < q.n; k++) { Vector3 was = J[j + k + 1] - J[j + k], is_ = still ? r * was : X[j + k + 1] - X[j + k]; var turn = Between((r * was).normalized, is_.normalized) * r; own[b++].SetLocalPositionAndRotation(still ? r * J[j + k] + at_ : X[j + k], turn); } j += q.n + 1; }
        }
        /// moves what hangs. After the hair, for it lies on that
        public void Swing(float dt)
        {
            if (joints == 0) return; var r = f.rot[f.Head]; var t = f.at[f.Head] - r * f.J[f.Head]; var root = f.root; Vector3 now_ = root.position; Quaternion turn = root.rotation; float size = Mathf.Max(.1f, f.size); var head = r * J[0] + t;
            // it keeps its own place in the world while the body moves on
            var back = Quaternion.Inverse(turn); var q0 = back * turnWas; var o0 = back * (rootWas - now_) / size; bool begin = still || dt > .25f || !((q0 * headWas + o0 - head).sqrMagnitude < 1); rootWas = now_; turnWas = turn; headWas = head;
            if (begin) { for (int i = 0; i < X.Length; i++) { X[i] = r * J[i] + t; V[i] = Vector3.zero; } still = false; Lay(); return; }
            for (int i = 0; i < X.Length; i++) { X[i] = q0 * X[i] + o0; V[i] = q0 * V[i]; } if (dt <= 0) { Lay(); return; }
            int lies = 0; if (hangs[0].lies && f.hair != null) lies = f.hair.Surface(ref over); var inv = Quaternion.Inverse(r); for (int i = 0; i < lies; i++) over[i] = inv * (over[i] - t);
            int steps = Mathf.Clamp(Mathf.CeilToInt(dt * 120 - .01f), 1, 12); float h = dt / steps; var down = new Vector3(0, -9.8f, 0); var chest = f.at[f.body.Bone("UpperChest")] + f.rot[f.body.Bone("UpperChest")] * new Vector3(0, .02f, 0); int j = 0; foreach (var q in hangs)
            {
                var knot = r * J[j] + t; var from = X[j]; var ride = (knot - from) / dt; if (ride.sqrMagnitude > 100) ride *= 10 / ride.magnitude; for (int s = 1; s <= steps; s++)
                {
                    float u = s / (float)steps; X[j] = from + (knot - from) * u; for (int k = 1; k <= q.n; k++)
                    {
                        int i = j + k; var goal = r * J[i] + t; var x = X[i]; var v = V[i]; float loose = k / (float)q.n; /* the tip follows least */ v += (down * .75f - r * down * (q.lies ? .25f : .75f)) * h + (goal - x) * (q.hold * (1.6f - .6f * loose) * h); { /* a part of the air goes along with the head */ var with = ride * .80f; v = with + (v - with) * Mathf.Exp(-(q.damp + q.air) * h); } var x1 = x + v * h;
                        // held together, from the knot down
                        float len = (J[i] - J[i - 1]).magnitude; var d = (x1 - X[i - 1]).normalized; /* and it bends round, never sharply: only so far from the way the piece above goes on */
                        { var last = k == 1 ? r * (J[i] - J[i - 1]).normalized : Between((J[i - 1] - J[i - 2]).normalized, (J[i] - J[i - 1]).normalized) * (X[i - 1] - X[i - 2]).normalized; float cs = Vector3.Dot(d, last), least = k == 1 ? .62f : .90f; if (cs < least) { var e = d - last * cs; float em = e.magnitude; e = em > 1e-4f ? e / em : r * new Vector3(0, 0, -1); d = (last * least + e * Mathf.Sqrt(1 - least * least)).normalized; } }
                        x1 = X[i - 1] + d * len; if (q.most < 1) { var e = x1 - goal; float m = e.magnitude, most = q.most * loose; if (m > most) x1 = goal + e * (most / m); }
                        if (q.lies)
                        {
                            // behind the head it lies on the hair, or on the head as it was sewn
                            var l = inv * (x1 - t); float need = -J[i].z - .004f; float side = J[i].x - l.x; if (side > .05f || side < -.05f) l.x += side > 0 ? side - .05f : side + .05f; for (int p = 0; p < lies; p++) { var w = over[p]; float ax = Mathf.Abs(w.x - l.x), ay = Mathf.Abs(w.y - l.y); if (ax < .022f && ay < .024f) need = Mathf.Max(need, -w.z + .007f); }
                            if (l.y < J[i].y + .05f && -l.z < need) { float o = need + l.z; l.z -= o; } x1 = r * l + t; var c = x1 - chest; float cm = c.magnitude; if (cm < .115f) { c -= r * new Vector3(0, 0, .5f * (.115f - cm)); x1 = chest + c * (Mathf.Min(cm + .004f, .115f) / Mathf.Max(1e-5f, c.magnitude)); } /* nor into the back */
                        }
                        V[i] = (x1 - x) / h; float sp = V[i].magnitude; if (sp > 12) V[i] *= 12 / sp; X[i] = x1;
                    }
                }
                j += q.n + 1;
            }
            foreach (var x in X) if (!Sound(x)) { still = true; break; } Lay(); /* something went wrong before it: as it was sewn, and from there anew */
        }
        public void Still() { still = true; }
        public void Destroy() { foreach (var b in own) f.Unbone(b); UnityEngine.Object.Destroy(g); UnityEngine.Object.Destroy(mesh); UnityEngine.Object.Destroy(mat); Hand.Back(ref at); Hand.Back(ref now); /* KIT-POOL */ }
    }
}
