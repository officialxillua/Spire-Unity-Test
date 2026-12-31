// The two women who serve beer in The Gilded Magpie (Owen, 30 December). They walk their round with a tray, take an empty mug back, hand a full one over, and fill the tray again at the serving bar. The guests put the mug on the table and drink now and then.
// They belong to the people of the room (Folk.cs): they come and go with it, nobody walks through them, and they are drawn, eased and dressed like all the others. Everything they do is worked out here; nothing is recorded but their steps.
// Where they may walk, where they stand beside a guest and where his mug stands is worked out beforehand: Resources/SpireRooms/serve.txt, one row for each room that has servers.
//   28 | b bar x z a | m a mug to take from the bar, x y z | w a place to wait, x z a | s guest x z a, her place x z a, his mug on the table x y z (0 0 0: he keeps it in the hand), his hand (0 right, 1 left) | g left, front, size of a cell, how many across and back, then the rows | t the same for the middle of the tray, at its height
using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

namespace SpireTest
{
    public partial class Folk
    {
        // ---- what can be tuned ----
        const float Pace = .95f, Tight = .72f /* nearer than this to somebody before her she stops */, High = .36f /* how far she lifts the tray past people */, Pass = .54f /* unless she passes him at this distance */, Round_ = .62f /* and so far she goes round */; const int Slots = 5, Load_ = 4 /* mugs on a full tray: one place stays free for an empty one */, Sips = 4;
        static readonly Vector2 Between = new Vector2(7, 15), Thirst = new Vector2(8, 22); // seconds from one sip to the next, and from the empty mug to the wish for another
        static readonly Color wood = new Color(.70f, .44f, .26f), board = new Color(.59f, .38f, .26f), hoop = new Color(.87f, .69f, .32f), foam = new Color(1, .97f, .90f), dark = new Color(.30f, .19f, .13f);

        // ---- a mug: 0 none, 1 full, 2 empty. h: which way its handle points ----
        class Cup
        {
            public GameObject g; public int what; public Vector3 at, h = Vector3.right, up = Vector3.up; public Cup(Transform home) { g = Geo.Put(Thing_("full"), home, Vector3.zero); g.SetActive(false); }
            public void Is(int w) { if (w == what) return; what = w; if (w > 0) g.GetComponent<MeshFilter>().sharedMesh = Thing_(w == 1 ? "full" : "empty"); g.SetActive(w > 0); }
            public void Lay() { if (what == 0) return; var x = h - up * Vector3.Dot(h, up); if (x.sqrMagnitude < 1e-5f) x = Vector3.right; g.transform.SetPositionAndRotation(at, Quaternion.LookRotation(Vector3.Cross(x, up), up)); }
        }
        class Seat_ { public One o; public Vector3 rest; public bool table; public int side, sips, act; public Vector2 stand; public float t, next, arm; public Cup cup; public Maid by; public Vector3 meet, from, away; public float lean, fromTilt, tilt, look; public int had; public bool Holds { get { return act == 2 || act == 3 || act == 4 || act == 6 || act == 7 || !table && cup != null && cup.what > 0 && act < 8; } } }
        class Maid { public One o; public int n, state, step, slot, last; public float t, v, aside, lift, spin, spinTo, arm, still, again, held, nod, twist, bow; public Vector2 goal, mark; public float face, markT, stay, hang = 35, hangTo = 35; public readonly List<Vector2> way = new List<Vector2>(); public Seat_ s; public GameObject tray; public readonly Cup[] cup = new Cup[Slots]; public Cup hand; public Vector3 palm, h, from, meet; public bool bar, out_; }
        readonly List<Seat_> seats = new List<Seat_>(); readonly List<Maid> maids = new List<Maid>(); readonly List<Vector3> bars = new List<Vector3>(), waits = new List<Vector3>(); Vector3 bar; Walks walks, above; Vector2 heroAt, heroV; bool heroHere; static Dictionary<int, string> serve;

        // ---- made with the room ----
        void Serving(int room, Func<float, float, Vector3> place, float turn)
        {
            if (serve == null) { serve = new Dictionary<int, string>(); var t = Resources.Load<TextAsset>("SpireRooms/serve"); if (t) foreach (var l in t.text.Split('\n')) { int k = l.IndexOf('|'); if (k > 0) serve[int.Parse(l.Substring(0, k))] = l.Trim(); } } string row; if (!serve.TryGetValue(room, out row) || !WearData.Has("magpie")) return;
            foreach (var part in row.Split('|'))
            {
                var w = part.Split(' '); if (w.Length < 4) continue; Func<int, float> f = k => float.Parse(w[k], CultureInfo.InvariantCulture); Func<int, Vector3> spot = k => { var p = place(f(k), f(k + 1)); return new Vector3(p.x, p.z, turn - f(k + 2)); };
                if (w[0] == "b") bar = spot(1); else if (w[0] == "w") waits.Add(spot(1)); else if (w[0] == "m") { var p = place(f(1), f(3)); bars.Add(new Vector3(p.x, f(2), p.z)); } else if (w[0] == "g") walks = new Walks(w, place); else if (w[0] == "t") above = new Walks(w, place);
                else if (w[0] == "s") { var p = place(f(1), f(2)); One who = null; foreach (var o in all) if (o.kind == 's' && (o.p - new Vector2(p.x, p.z)).magnitude < .2f) who = o; if (who == null) continue; var h = spot(4); var r = place(f(7), f(9)); seats.Add(new Seat_ { o = who, stand = new Vector2(h.x, h.y), table = f(8) > .1f, rest = new Vector3(r.x, f(8), r.z), side = (int)f(10), had = f(8) > .1f && seats.Count % 3 != 1 ? 1 + seats.Count % 3 : 0 }); }
            }
            if (walks == null || above == null || seats.Count == 0 || bars.Count == 0 || waits.Count < 2) { seats.Clear(); return; }
            for (int i = 0; i < seats.Count; i++) seats[i].next = i % 3 == 1 ? 0 : UnityEngine.Random.Range(0f, 14f);
            // two grown women of the house: hair up, the same dress. One begins at the bar, the other at the far side of the round
            for (int i = 0; i < 2; i++)
            {
                var L = Looks.Fresh("healer", true).Copy(); L.skin = Looks.Hex(Looks.Skins[i == 0 ? 1 : 4]); L.hair = L.tip = Looks.Hex(Looks.Hairs[i == 0 ? 2 : 1]); L.eye = Looks.Hex(Looks.Eyes[i == 0 ? 3 : 0]); L.style = i == 0 ? 8 : 5; /* knot, ponytail */ L.hat = 0; L.height = i == 0 ? .1f : .3f; L.fat = i == 0 ? .25f : .1f; L.eyes = i == 0 ? 2 : 0; L.brows = i == 0 ? 2 : 0;
                int from = i * seats.Count / 2; var at = i == 0 ? bar : new Vector3(seats[from].stand.x, seats[from].stand.y, 0); var o = new One { kind = 'b', p = new Vector2(at.x, at.y), a = at.z, turn = at.z, a0 = at.z, home = new Vector2(at.x, at.y), cls = "healer", fem = true, look = L, seed = i * 3.7f + 1 }; if (i == 1) { var d = seats[from].o.p - o.p; o.turn = Mathf.Atan2(d.x, d.y); } all.Add(o); maids.Add(new Maid { o = o, n = i, last = from - 1, slot = -1 });
            }
        }
        /// said before she is dressed (Tick): the dress of the house in place of the clothes of the city
        static void Uniform(One o, Rig r) { if (o.kind == 'b') r.Gown = "magpie"; }

        // ---- where one can walk ----
        // cells of a tenth of a metre: '#' closed, '+' free but close to something, '.' free. People are looked at when the way is sought
        class Walks
        {
            readonly float x0, z0, c; readonly int nx, nz; readonly string[] row; Vector3 o, ex, ez; readonly float[] cost, best; readonly int[] prev, heap; int n; readonly List<Vector2> pull = new List<Vector2>();
            public Walks(string[] w, Func<float, float, Vector3> place) { x0 = float.Parse(w[1], CultureInfo.InvariantCulture); z0 = float.Parse(w[2], CultureInfo.InvariantCulture); c = float.Parse(w[3], CultureInfo.InvariantCulture); nx = int.Parse(w[4]); nz = int.Parse(w[5]); row = new string[nz]; Array.Copy(w, 6, row, 0, nz); o = place(0, 0); ex = place(1, 0) - o; ez = place(0, 1) - o; cost = new float[nx * nz]; best = new float[nx * nz]; prev = new int[nx * nz]; heap = new int[nx * nz * 8 + 8]; }
            void Cell(Vector2 p, out int i, out int j) { var d = new Vector3(p.x - o.x, 0, p.y - o.z); i = Mathf.FloorToInt((Vector3.Dot(d, ex) - x0) / c); j = Mathf.FloorToInt((Vector3.Dot(d, ez) - z0) / c); }
            Vector2 At(int k) { float x = x0 + (k % nx + .5f) * c, z = z0 + (k / nx + .5f) * c; var p = o + ex * x + ez * z; return new Vector2(p.x, p.z); }
            char Of(int i, int j) { return i < 0 || j < 0 || i >= nx || j >= nz ? '#' : row[j][i]; } public bool Free(Vector2 p) { int i, j; Cell(p, out i, out j); return Of(i, j) != '#'; }
            public bool Clear(Vector2 a, Vector2 b) { int m = Mathf.CeilToInt((b - a).magnitude / .04f); for (int i = 0; i <= m; i++) if (!Free(a + (b - a) * (i / (float)Mathf.Max(1, m)))) return false; return true; }
            int Near(Vector2 p) { int i, j; Cell(p, out i, out j); int at = -1; float bd = 9e9f; for (int a = -4; a <= 4; a++) for (int b = -4; b <= 4; b++) if (Of(i + a, j + b) != '#') { int k = (j + b) * nx + i + a; float d = (At(k) - p).sqrMagnitude; if (d < bd) { bd = d; at = k; } } return at; }
            /// the middle of the nearest free cell
            public Vector2 Snap(Vector2 p) { int k = Near(p); return k < 0 ? p : At(k); }
            // people: x, z and how far round them
            void Weigh(List<Vector3> who, Vector2 from) { for (int k = 0; k < cost.Length; k++) { char h = row[k / nx][k % nx]; cost[k] = h == '#' ? -1 : h == '+' ? 1.7f : 1; } foreach (var w in who) { int i, j; Cell(new Vector2(w.x, w.y), out i, out j); int r = Mathf.CeilToInt((w.z + .35f) / c); float was = (from - new Vector2(w.x, w.y)).magnitude; for (int a = -r; a <= r; a++) for (int b = -r; b <= r; b++) if (Of(i + a, j + b) != '#') { int k = (j + b) * nx + i + a; float d = (At(k) - new Vector2(w.x, w.y)).magnitude; if (d < Mathf.Min(w.z, was - .02f)) cost[k] = -1; else if (d < w.z + .3f && cost[k] > 0) cost[k] += 1.5f; } } }
            /// the way from a to b round everybody in the list. false: there is none
            public bool Find(Vector2 a, Vector2 b, List<Vector3> who, List<Vector2> way)
            {
                way.Clear(); Weigh(who, a); int s = Near(a), e = Near(b); if (s < 0 || e < 0 || cost[e] < 0) return false; if (!Reach(s, e)) return false; pull.Clear(); for (int k = e; k != s; k = prev[k]) pull.Add(At(k)); pull.Add(a); pull.Reverse(); pull.Add(b);
                // drawn straight wherever one can see from one corner to the next
                int q = 0; while (q < pull.Count - 1) { int m = Mathf.Min(pull.Count - 1, q + 60); while (m > q + 1 && !Line(pull[q], pull[m])) m--; way.Add(pull[m]); q = m; } return true;
            }
            bool Line(Vector2 a, Vector2 b) { int m = Mathf.CeilToInt((b - a).magnitude / .04f); float most = 1; { int i, j; Cell(a, out i, out j); if (Of(i, j) == '+') most = 2; Cell(b, out i, out j); if (Of(i, j) == '+') most = 2; } for (int k = 0; k <= m; k++) { int i, j; Cell(a + (b - a) * (k / (float)Mathf.Max(1, m)), out i, out j); if (Of(i, j) == '#' || cost[j * nx + i] < 0 || cost[j * nx + i] > most) return false; } return true; }
            bool Reach(int s, int e)
            {
                for (int k = 0; k < best.Length; k++) best[k] = 9e9f; n = 0; best[s] = 0; prev[s] = s; cost_ = e; Put(s); while (n > 0) { int k = Take(); if (k == e) return true; int i = k % nx, j = k / nx; for (int a = -1; a <= 1; a++) for (int b = -1; b <= 1; b++) { if (a == 0 && b == 0 || Of(i + a, j + b) == '#') continue; int q = k + b * nx + a; if (cost[q] < 0 || a != 0 && b != 0 && (Of(i + a, j) == '#' || Of(i, j + b) == '#')) continue; float g = best[k] + (a != 0 && b != 0 ? 1.414f : 1) * cost[q]; if (g < best[q] - 1e-4f && n < heap.Length - 1) { best[q] = g; prev[q] = k; Put(q); } } } return false;
            }
            int cost_; float Key(int k) { int a = Math.Abs(k % nx - cost_ % nx), b = Math.Abs(k / nx - cost_ / nx); return best[k] + Math.Max(a, b) + .414f * Math.Min(a, b); }
            void Put(int k) { int i = n++; heap[i] = k; while (i > 0) { int u = (i - 1) / 2; if (Key(heap[u]) <= Key(heap[i])) break; int t = heap[u]; heap[u] = heap[i]; heap[i] = t; i = u; } }
            int Take() { int o_ = heap[0]; heap[0] = heap[--n]; int i = 0; while (true) { int l = i * 2 + 1; if (l >= n) break; if (l + 1 < n && Key(heap[l + 1]) < Key(heap[l])) l++; if (Key(heap[i]) <= Key(heap[l])) break; int t = heap[l]; heap[l] = heap[i]; heap[i] = t; i = l; } return o_; }
            /// a free place near by, away from somebody who comes along a line: there she lets him pass
            public bool Aside(Vector2 at, Vector2 him, Vector2 along, List<Vector3> who, List<Vector2> way) { float bd = 0; Vector2 to = at; along.Normalize(); for (int r = 1; r <= 3; r++) for (int k = 0; k < 16; k++) { float g = k * Mathf.PI / 8; var p = at + new Vector2(Mathf.Sin(g), Mathf.Cos(g)) * r * .4f; if (!Free(p) || !Clear(at, p)) continue; bool ok = true; foreach (var w in who) if ((new Vector2(w.x, w.y) - p).magnitude < .60f) ok = false; if (!ok) continue; var d = p - him; float f = Vector2.Dot(d, along), side = Mathf.Abs(d.x * along.y - d.y * along.x); if (f < 0) side = 1; float s = Mathf.Min(side, .85f) - r * .08f; if (s > bd) { bd = s; to = p; } } if (bd < .5f) return false; way.Clear(); way.Add(to); return true; }
        }

        // ---- who stands in the way ----
        readonly List<Vector3> others = new List<Vector3>(); void Others(Maid m, float r) { others.Clear(); foreach (var e in all) if (e != m.o && (e.walks || e.kind == 'b') && (e.p - m.o.p).magnitude < 5) others.Add(new Vector3(e.p.x, e.p.y, r)); if (heroHere && (heroAt - m.o.p).magnitude < 5) others.Add(new Vector3(heroAt.x, heroAt.y, r)); }
        /// a guest on his way stops when one of them crosses it (Stroll)
        bool Crossed(One o, Vector2 way) 
        {
            foreach (var m in maids) { var d = m.o.p - o.p; float l = d.magnitude; if (l >= .80f || Vector2.Dot(d, way) <= .2f * l) continue; float t; patience.TryGetValue(o, out t); if (t > 2) { t = 0; o.to = o.p; o.rest = 1; /* he thinks of another way */ } patience[o] = t + Time.deltaTime; return true; } patience[o] = 0; return false;
        }
        readonly Dictionary<One, float> patience = new Dictionary<One, float>();
        static float Ease(float x) { return Mathf.SmoothStep(0, 1, x); } static Vector3 In3(Vector2 p, float y) { return new Vector3(p.x, y, p.y); } static float Toward(float a, float b, float s) { return a + Mathf.Clamp(Mathf.DeltaAngle(a * Mathf.Rad2Deg, b * Mathf.Rad2Deg) * Mathf.Deg2Rad, -s, s); } static float Turned(float a, float b) { return Mathf.DeltaAngle(a * Mathf.Rad2Deg, b * Mathf.Rad2Deg) * Mathf.Deg2Rad; }

        /// before all others, every picture
        void Serve(Hero H, float dt) { if (maids.Count == 0) return; var at = new Vector2(H.pos.x, H.pos.z); if (dt > 0) { heroV = Vector2.Lerp(heroV, (at - heroAt) / dt, .2f); if (heroV.magnitude > 9) heroV = Vector2.zero; } heroAt = at; heroHere = Mathf.Abs(H.pos.y - Floor) < 1.6f && Inside.On; foreach (var m in maids) if (m.o.rig != null && m.o.rig.Dressed) Think(m, dt); }

        // ---- what she does next. state 0: chooses, 1: walks, 2: with a guest, 3: at the bar, 4: stands and looks round ----
        int Count(Maid m, int what) { int n = 0; foreach (var c in m.cup) if (c != null && c.what == what) n++; return n; }
        void Think(Maid m, float dt)
        {
            var o = m.o; if (m.tray == null) { var home = o.rig.root; m.tray = Geo.Put(Thing_("tray"), home, Vector3.zero); for (int i = 0; i < Slots; i++) { m.cup[i] = new Cup(home); if (i < Load_) m.cup[i].Is(1); } m.hand = new Cup(home); } m.t += dt; m.nod = Mathf.MoveTowards(m.nod, 0, dt * 1.6f);
            if (m.state == 0) Choose(m);
            if (m.state == 1) Go(m, dt); else { o.sp = Mathf.Lerp(o.sp, 0, 1 - Mathf.Exp(-10 * dt)); m.v = 0; o.turn = Toward(o.turn, m.face, dt * Mathf.Min(3.4f, .6f + 5 * Mathf.Abs(Turned(o.turn, m.face)))); if (m.state == 2) With(m); else if (m.state == 3) Fill(m); else if (m.t > m.held) m.state = 0; }
            bool near = m.state == 2 || m.state == 3; m.aside = Mathf.MoveTowards(m.aside, m.state == 2 ? 1 : 0, dt / .45f); Hang(m, dt, near && !(m.state == 2 && m.step == 6)); m.spin = Toward(m.spin, m.spinTo, dt * 3.6f); if (!near) { m.twist = Mathf.MoveTowards(m.twist, 0, dt); m.bow = Mathf.MoveTowards(m.bow, 0, dt * .5f); }
        }
        // the tray is held where nobody is: from before her (5 degrees) round to her left side (105)
        void Hang(Maid m, float dt, bool busy)
        {
            var o = m.o; float like = m.state == 2 ? 85 : m.state == 3 ? 62 : 35, best = 99, to = like, need = Mathf.Lerp(.50f, .38f, m.lift / High), next = 9; for (float g = 5; g < 106; g += 10)
            {
                float a = o.turn - g * Mathf.Deg2Rad, bad = Mathf.Abs(g - like) * .004f + (Mathf.Abs(g - m.hangTo) < 1 ? -.03f : 0); var c = o.p + new Vector2(Mathf.Sin(a), Mathf.Cos(a)) * Far(g); var on = c + new Vector2(Mathf.Sin(o.turn), Mathf.Cos(o.turn)) * o.sp * .4f; if (!above.Free(c)) bad += 1.2f; if (o.sp > .1f && !above.Free(on)) bad += .8f;
                foreach (var e in all) { if (e == o || (e.p - o.p).sqrMagnitude > 2.6f) continue; next = Mathf.Min(next, (e.p - o.p).magnitude); bad += 9 * Mathf.Max(0, need - Mathf.Min((e.p - c).magnitude, (e.p - on).magnitude)); if (e.kind == 'b') foreach (var w in maids) if (w.o == e) { float q = e.turn - w.hang * Mathf.Deg2Rad; bad += 9 * Mathf.Max(0, .47f - (e.p + new Vector2(Mathf.Sin(q), Mathf.Cos(q)) * Far(w.hang) - c).magnitude); } } if (heroHere) bad += 9 * Mathf.Max(0, .50f - Mathf.Min((heroAt - c).magnitude, (heroAt - on).magnitude));
                if (bad < best) { best = bad; to = g; }
            }
            // past people who sit she lifts it over their shoulders, and over the mugs that stand on the bar
            float up = m.bar && (o.p - new Vector2(bar.x, bar.y)).magnitude < 1.1f ? .075f : !busy && next < 1.35f ? High : 0; m.lift = Mathf.MoveTowards(m.lift, up, dt * .65f); m.hangTo = to; m.hang = Mathf.MoveTowards(m.hang, to, dt * Mathf.Min(150, 20 + 5 * Mathf.Abs(to - m.hang)));
        }
        static float Far(float g) { return g < 20 ? .43f : .41f; }
        void Choose(Maid m)
        {
            m.s = null; m.bar = m.out_ = false; int full = Count(m, 1); bool free = true; foreach (var e in maids) if (e != m && e.bar) free = false; Seat_ s = null; int at = 0;
            if (full > 0) for (int k = 1; k <= seats.Count && s == null; k++) { at = (m.last + k + seats.Count) % seats.Count; var q = seats[at]; if (q.by == null && q.next <= 0 && (q.cup == null || q.cup.what != 1) && q.act == 0 && q.o.rig != null && q.o.rig.Dressed && Room_(m, q.stand)) s = q; }
            if (s != null) { m.last = at; m.s = s; s.by = m; m.goal = s.stand; var d = s.o.p - s.stand; m.face = Mathf.Atan2(d.x, d.y) - .45f; /* the guest a little to her right, the tray away from him */ Spin(m); }
            else if (full < Load_ && free && (full == 0 || Count(m, 2) > 0 || UnityEngine.Random.value < .3f)) { m.bar = true; m.goal = new Vector2(bar.x, bar.y); m.face = bar.z; }
            else { var w = waits[m.n]; if ((m.o.p - new Vector2(w.x, w.y)).magnitude < .2f) { m.state = 4; m.t = 0; m.held = 2.5f; m.face = w.z; return; } m.goal = new Vector2(w.x, w.y); m.face = w.z; }
            Others(m, Round_); m.state = 1; m.t = m.still = 0; m.again = .5f; if (walks.Find(m.o.p, m.goal, others, m.way)) return; Leave(m); m.state = 4; m.held = .8f; m.face = m.o.turn;
            // no way at all: she makes room for whoever is nearest
            float bd = 1.6f; Vector2 him = Vector2.zero; foreach (var w in others) { float r = (new Vector2(w.x, w.y) - m.o.p).magnitude; if (r < bd) { bd = r; him = new Vector2(w.x, w.y); } } if (bd < 1.6f) { Others(m, .5f); if (walks.Aside(m.o.p, him, m.o.p - him, others, m.way)) { m.state = 1; m.out_ = true; } }
        }
        bool Room_(Maid m, Vector2 at) { if (heroHere && (heroAt - at).magnitude < .7f) return false; foreach (var e in all) if (e != m.o && (e.walks || e.kind == 'b') && (e.p - at).magnitude < .65f) return false; return true; }
        void Leave(Maid m) { if (m.s != null && m.s.by == m) m.s.by = null; m.s = null; m.bar = m.out_ = false; m.t = 0; }
        void Go(Maid m, float dt)
        {
            var o = m.o; if (m.way.Count == 0) { m.t = 0; m.step = 0; if (m.out_) { m.state = 4; m.held = 1.1f; m.face = o.turn; m.out_ = false; Leave(m); } else m.state = m.s != null ? 2 : m.bar ? 3 : 4; m.held = m.state == 4 && m.held < 1 ? 2.5f : m.held; return; }
            // she aims at a point a little ahead on her way, so that corners are walked round
            float left = (m.way[0] - o.p).magnitude; for (int i = 1; i < m.way.Count; i++) left += (m.way[i] - m.way[i - 1]).magnitude; if (m.way.Count > 1) { float d0 = (m.way[0] - o.p).magnitude; const float Ahead = .38f; if (d0 < Ahead) { var d1 = m.way[1] - m.way[0]; float l1 = d1.magnitude; var q = l1 < .02f ? m.way[1] : m.way[0] + d1 * Mathf.Min(1, (Ahead - d0) / l1); if (walks.Clear(o.p, q)) { m.way[0] = q; if ((q - m.way[1]).sqrMagnitude < 1e-4f) m.way.RemoveAt(0); } else if (d0 < .06f) m.way.RemoveAt(0); } } var aim = m.way[0];
            var d = aim - o.p; float l = d.magnitude; if (m.way.Count == 1 && l < .03f) { m.way.Clear(); return; } var u = l > 1e-4f ? d * (1 / l) : new Vector2(0, 1);
            // is somebody there?
            bool stop = false, stuck = false; Vector2 him = Vector2.zero, his = Vector2.zero; bool hero = false; foreach (var e in all) if (e != o && (e.walks || e.kind == 'b')) { var q = e.p - o.p; float r = q.magnitude; if (r < Tight + .10f * o.sp && Vector2.Dot(q, u) > (r < .5f ? 0 : .25f * r) && Mathf.Abs(q.x * u.y - q.y * u.x) < Pass) { stop = true; him = e.p; his = e.sp > .1f ? new Vector2(Mathf.Sin(e.turn), Mathf.Cos(e.turn)) : -u; } }
            if (heroHere) { var q = heroAt - o.p; float r = q.magnitude; if (r < .80f && Vector2.Dot(q, u) > .1f * r) { stop = hero = true; him = heroAt; his = heroV.magnitude > .3f ? heroV : -u; } if (r < 1.5f && r > .01f && heroV.magnitude > .4f && Vector2.Dot(heroV, q * -1) > .88f * r * heroV.magnitude && !m.out_) { Others(m, .5f); if (walks.Aside(o.p, heroAt, heroV, others, m.way)) { m.out_ = true; if (m.s != null) { m.s.by = null; m.s = null; } m.bar = false; m.still = 0; return; } } }
            float turn = Mathf.Abs(Turned(o.turn, Mathf.Atan2(u.x, u.y))), want = stop ? 0 : Mathf.Min(Pace, .25f + left * 1.5f) * (turn > 1.9f ? 0 : 1 - .55f * Mathf.Clamp01((turn - .4f) / 1.2f)); m.v = Mathf.MoveTowards(m.v, want, dt * (want < m.v ? 3.2f : 1.7f)); o.sp = m.v; float s = Mathf.Min(m.v * dt, l); var p = o.p + u * s; if (!walks.Free(p) && left > .45f) { var q = walks.Snap(p) - o.p; float g = q.magnitude; p = g < .01f ? o.p : o.p + q * (Mathf.Min(s, g) / g); } o.p = p;
            float w = left < .5f && !m.out_ ? Mathf.Clamp01(1 - left / .5f) : 0; float to = Mathf.Atan2(u.x, u.y); to += Turned(to, m.face) * w * .7f; o.turn = Toward(o.turn, to, dt * Mathf.Min(4.2f, 5.5f * Mathf.Abs(Turned(o.turn, to)) + .2f));
            if ((o.p - m.mark).magnitude > .12f) { m.mark = o.p; m.markT = m.stay = 0; } else if (!m.out_ && (m.stay += dt) > 5) { m.stay = 0; Leave(m); m.way.Clear(); m.state = 4; m.held = 1; m.face = o.turn; return; } else if ((m.markT += dt) > 1.6f && !stop && !m.out_) { m.markT = 0; m.again = 0; stuck = true; } if (stop || m.v < .05f) m.still += dt; else m.still = Mathf.Max(0, m.still - dt * 2); m.again -= dt; if (m.out_) { if (m.still > .7f) m.way.Clear(); return; }
            // somebody stands there: round him, or she lets him pass, or she goes to another guest
            if (m.again <= 0 && (stop || stuck || Blocked(m))) { m.again = .45f; Others(m, Round_); var old = new List<Vector2>(m.way); if (!walks.Find(o.p, m.goal, others, m.way)) { m.way.Clear(); m.way.AddRange(old); if (m.still > 1.2f && (hero || m.n == 1 || m.still > 3)) { Others(m, .5f); if (walks.Aside(o.p, him, his, others, m.way)) { m.out_ = true; if (m.s != null) { m.s.by = null; m.s = null; } m.bar = false; m.still = 0; } else if (m.still > 4) { Leave(m); m.way.Clear(); m.state = 4; m.held = 1; m.face = o.turn; } } } }
        }
        // does somebody who stands still lie on what is left of the way?
        bool Blocked(Maid m) { Others(m, 0); var a = m.o.p; foreach (var b in m.way) { var d = b - a; foreach (var w in others) { var q = new Vector2(w.x, w.y); if ((q - m.o.p).magnitude > 2.2f) continue; float t = Mathf.Clamp01(Vector2.Dot(q - a, d) / Mathf.Max(1e-4f, d.sqrMagnitude)); if ((a + d * t - q).magnitude < Round_ - .03f) return true; } a = b; } return false; }

        // ---- the tray ----
        // the place on the tray that is needed next is turned to her right hand
        Vector3 Slot(Maid m, int i, out Vector3 h) { float g = m.o.turn + m.spin + i * Mathf.PI * 2 / Slots; h = new Vector3(Mathf.Sin(g), 0, Mathf.Cos(g)); return m.tray.transform.position + h * .105f + Vector3.up * .012f; }
        void Spin(Maid m) { int want = m.s != null && m.s.cup != null && m.s.cup.what == 2 ? 0 : 1; m.slot = Array.FindIndex(m.cup, c => c.what == want); if (m.slot >= 0) Bring(m); } void Bring(Maid m) { m.spinTo = 1.25f - m.slot * Mathf.PI * 2 / Slots; }
        // the hand on the handle: where the palm lies when the mug stands at a place
        static Vector3 Grip(Vector3 at, Vector3 h) { return at + h * .080f + Vector3.up * .066f; }
        // hand to a place. from where it was when the step began; up: how high the arc is
        void Hand(Maid m, Vector3 to, Vector3 h, float k, float up, float before = 0) { k = Ease(k); m.palm = Vector3.Lerp(m.from, to, k) + (Vector3.up * up + m.o.rig.root.forward * before) * Mathf.Sin(k * Mathf.PI); m.h = Vector3.Lerp(m.h, h, k); m.h.y = 0; m.h = m.h.sqrMagnitude < 1e-4f ? h : m.h.normalized; }
        void Next(Maid m, int s) { m.step = s; m.t = 0; m.from = m.palm; }

        // ---- with a guest ----
        void With(Maid m)
        {
            var s = m.s; var o = m.o; float t = m.t; Vector3 h; if (s == null) { m.state = 0; return; } var line = new Vector3(s.o.p.x - o.p.x, 0, s.o.p.y - o.p.y).normalized; var side = new Vector3(line.z, 0, -line.x); var mine = (side * .75f - line * .66f).normalized; m.twist = Mathf.MoveTowards(m.twist, .28f, Time.deltaTime * .8f); m.bow = Mathf.MoveTowards(m.bow, .15f, Time.deltaTime * .3f);
            if (m.step == 0) { if (t < .15f || Mathf.Abs(Turned(o.turn, m.face)) > .12f || m.aside < .95f || m.lift > .04f) return; var gr = s.o.rig.root; m.meet = gr.position + gr.right * (s.side == 0 ? .42f : -.42f) + gr.forward * .02f; m.meet.y = Floor + 1.04f; { var hers = o.rig.b[3].position; var d = m.meet - hers; const float Most = .60f; if (d.magnitude > Most) m.meet = hers + d.normalized * Most; } s.meet = m.meet; s.away = line; if (s.cup != null && s.cup.what == 2) { s.act = s.table ? 1 : 6; s.t = 0; s.from = s.cup.at; Next(m, 1); } else { s.act = 8; s.t = -.75f; Next(m, 4); } return; }
            // an empty mug comes back first
            if (m.step == 1) { if (s.act == 1) { m.t = 0; return; } Hand(m, Grip(m.meet, mine), mine, t / .7f, 0); m.arm = Mathf.Max(m.arm, Ease(t / .45f)); if (t > .85f && s.act == 7) { m.hand.Is(2); m.hand.at = s.cup.at; s.cup.Is(0); s.act = 9; s.t = 0; m.nod = .5f; Next(m, 2); } }
            else if (m.step == 2) { var p = Slot(m, m.slot, out h); Hand(m, Grip(p, h), h, t / .75f, .07f, .17f); if (t > .80f) { m.cup[m.slot].Is(2); m.hand.Is(0); m.slot = Array.FindIndex(m.cup, c => c.what == 1); if (m.slot < 0) { Next(m, 6); return; } Bring(m); Next(m, 3); } }
            else if (m.step == 3) { m.arm = 1; m.palm = m.from + Vector3.up * .05f * Ease(t / .2f) + side * .05f * Ease(t / .3f); if (t > .45f) { s.act = 8; s.t = -.55f; Next(m, 4); } }
            // a full one is taken from the tray, carried over and let go
            else if (m.step == 4) { var p = Slot(m, m.slot, out h); if (m.arm < .01f) m.h = h; Hand(m, Grip(p, h), h, t / .45f, .03f, .12f); m.arm = Mathf.Max(m.arm, Ease(t / .42f)); if (t > .55f) { m.cup[m.slot].Is(0); m.hand.Is(1); m.hand.at = p; Next(m, 5); } }
            else if (m.step == 5) { Hand(m, Grip(m.meet, mine), mine, t / .8f, .06f, .19f); if (t > 1.05f && s.act == 8 && s.t > .7f) { if (s.cup == null) s.cup = new Cup(s.o.rig.root); s.cup.Is(1); s.cup.at = m.hand.at; s.cup.h = m.hand.h; m.hand.Is(0); s.sips = Sips; s.act = 2; s.t = -.12f; s.from = m.meet; s.fromTilt = 0; m.nod = 1; Next(m, 6); } }
            else { m.palm = m.from + (side * .08f - line * .10f) * Ease(t / .4f); m.arm = 1 - Ease((t - .1f) / .55f); if (t > .8f) { m.arm = 0; s.by = null; m.s = null; m.state = 0; } }
        }
        // ---- at the bar: empty mugs down, full ones up, until four stand on the tray ----
        void Fill(Maid m)
        {
            float t = m.t; Vector3 h; var o = m.o; m.twist = Mathf.MoveTowards(m.twist, 0, Time.deltaTime); m.bow = Mathf.MoveTowards(m.bow, .22f, Time.deltaTime * .5f); var fwd = new Vector3(Mathf.Sin(bar.z), 0, Mathf.Cos(bar.z)); var rt = new Vector3(fwd.z, 0, -fwd.x); var mug = bars[m.slot >= 0 ? m.slot % bars.Count : 0]; mug.y += Floor; var bh = (rt * .75f - fwd * .66f).normalized;
            if (m.step == 0) { if (Mathf.Abs(Turned(o.turn, m.face)) > .06f) return; m.slot = Array.FindIndex(m.cup, c => c.what == 2); if (m.slot < 0 && Count(m, 1) < Load_) m.slot = Array.FindIndex(m.cup, c => c.what == 0); if (m.slot < 0) { m.arm = 0; m.bar = false; m.state = 0; return; } Bring(m); m.from = m.palm; Next(m, m.cup[m.slot].what == 2 ? 1 : 3); return; }
            if (m.step == 1) { var p = Slot(m, m.slot, out h); if (m.arm < .01f) m.h = h; Hand(m, Grip(p, h), h, t / .45f, .04f); m.arm = Mathf.Max(m.arm, Ease(t / .42f)); if (t > .52f && Mathf.Abs(Turned(m.spin, m.spinTo)) < .03f) { m.cup[m.slot].Is(0); m.hand.Is(2); Next(m, 2); } }
            else if (m.step == 2) { Hand(m, Grip(mug, bh), bh, t / .7f, .07f); if (t > .8f) { m.hand.Is(0); if (Count(m, 1) >= Load_) Next(m, 6); else Next(m, 4); } }
            else if (m.step == 3) { if (m.arm < .01f) m.h = bh; Hand(m, Grip(mug, bh), bh, t / .6f, .06f); m.arm = Mathf.Max(m.arm, Ease(t / .5f)); if (t > .7f) Next(m, 4); }
            else if (m.step == 4) { m.arm = 1; m.palm = m.from; if (t > .25f) { m.hand.Is(1); Next(m, 5); } }
            else if (m.step == 5) { var p = Slot(m, m.slot, out h); Hand(m, Grip(p, h), h, t / .75f, .09f); if (t > .85f && Mathf.Abs(Turned(m.spin, m.spinTo)) < .03f) { m.cup[m.slot].Is(1); m.hand.Is(0); Next(m, Count(m, 1) >= Load_ && Count(m, 2) == 0 ? 6 : 0); m.palm = m.from; } }
            else { m.palm = m.from + (rt * .10f - fwd * .14f) * Ease(t / .4f); m.arm = 1 - Ease((t - .05f) / .5f); if (t > .6f) { m.arm = 0; m.step = 0; m.bar = false; m.state = 0; m.last = m.n == 0 ? m.last : m.last; } }
        }

        // ---- her body: the steps are the recorded ones, the arms are led ----
        void Carries(One o, float T, float dt)
        {
            Maid m = null; foreach (var e in maids) if (e.o == o) m = e; if (m == null || m.tray == null) return; var r = o.rig; var p = new float[29]; float s = Mathf.Sin(T * 1.6f + o.seed), slow = Mathf.Sin(T * .37f + o.seed), go = Mathf.Clamp01(o.sp / .8f), ph = r.man != null && r.man.walk != null ? r.man.walk.ph * Mathf.PI * 2 : 0, c = Mathf.Cos(ph);
            p[0] = -.004f * (1 + s); p[4] = .02f + .012f * s + m.bow; p[5] = -m.twist + .05f * go * c; p[7] = -.02f + .10f * Ease(m.nod < .5f ? m.nod * 2 : 2 - m.nod * 2) - m.bow * .3f; p[8] = (m.state == 4 ? .40f * slow : .06f * slow * go) - m.twist * .7f - (m.state == 2 ? .38f * Ease(m.aside) : 0); p[7] += m.state == 2 ? .12f * Ease(m.aside) : 0; p[10] = .03f + -.24f * go * c; p[12] = -.13f; p[13] = -.24f - .12f * go * Mathf.Max(0, c); p[16] = .14f; p[14] = -.35f; p[17] = -1.1f; p[20] = -.04f; p[24] = .04f; p[26] = 1.45f;
            r.Steps = true; r.Free = false; r.Set(In3(o.p, Floor), o.turn, p, 15, dt); var R = r.root; Vector3 f = R.forward, x = R.right;
            // the tray lies on the left hand, level, before the shoulder; with a guest it goes to the side
            float a = Mathf.Clamp01(m.hang / 90), top = r.b[0].localPosition.y + r.b[1].localPosition.y + r.b[5].localPosition.y; var hand = R.position + Vector3.up * (top - .235f + m.lift + .004f * go * Mathf.Cos(ph * 2)) + (f * Mathf.Cos(m.hang * Mathf.Deg2Rad) - x * Mathf.Sin(m.hang * Mathf.Deg2Rad)) * Far(m.hang); bool skip = Skipped(r); if (!skip) { Lead(r, 1, hand, -x * .55f - f * .6f - Vector3.up, (-x * (1 - a) - f * a - x * .2f).normalized, .06f, 1);
            if (m.arm > 0) Lead(r, 0, m.palm, x * .7f - f * .5f - Vector3.up, Vector3.up, m.step == 6 && m.state != 1 ? .3f : m.hand.what > 0 ? .85f : .45f, m.arm); else m.palm = r.b[11].position; }
            r.After(dt); if (!skip) Under(r); Mark(r); var under = r.b[15].position; m.tray.transform.SetPositionAndRotation(under + Vector3.up * .018f, Quaternion.Euler(0, (o.turn + m.spin) * Mathf.Rad2Deg, 0)); for (int i = 0; i < Slots; i++) { Vector3 h; var c1 = m.cup[i]; c1.at = Slot(m, i, out h); c1.h = h; c1.Lay(); }
            if (m.hand.what > 0) { m.hand.h = m.h; m.hand.at = r.b[11].position - m.h * .080f - Vector3.up * .066f; m.hand.Lay(); }
        }

        // the left hand is bent at the wrist until it lies flat under the tray, whatever the forearm does. The body is laid out already (Rig.Drive), so its bones are set once more
        static void Under(Rig r)
        {
            var f = r.man; if (f == null) return; int h = f.body.Bone("LeftHand"), mid = f.body.Bone("LeftMiddleProximal"); Quaternion R = r.root.rotation, w = R * f.rot[h]; var along = (f.J[mid] - f.J[h]).normalized; Vector3 d = w * along, n = w * Vector3.down, to = d - n; to.y = 0; if (to.sqrMagnitude < 1e-4f) return; to.Normalize();
            var q = Quaternion.LookRotation(to, Vector3.down) * Quaternion.Inverse(Quaternion.LookRotation(new Vector3(along.x, 0, along.z), Vector3.up)); float bend = Quaternion.Angle(w, q); if (bend > 80) q = Quaternion.Slerp(w, q, 80 / bend); f.rot[h] = Quaternion.Inverse(R) * q;
            for (int i = h; i < f.rot.Length; i++) { int u = i; while (u > h) u = f.body.up[u]; if (u != h) continue; if (i > h) { if (f.walk.IsFinger(i)) f.rot[i] = f.rot[f.body.up[i]] * f.walk.Bend(i); f.Chain(i); } if (i < f.bones.Length) f.bones[i].SetLocalPositionAndRotation(f.at[i], f.rot[i]); }
            r.b[15].position = r.root.TransformPoint((f.at[h] + f.rot[h] * ((f.J[mid] - f.J[h]) * .8f + new Vector3(0, -.024f / f.size, 0))) * f.size);
        }

        // ---- the guest. act 0: nothing, 1: reaches for his mug, 2: lifts it to the mouth, 3: drinks, 4: sets it down, 5: lets go, 6: holds it out to her, 7: waits so, 8: reaches for the one she brings, 9: takes the hand back ----
        // in Tick, in place of the plain pose
        float[] Seated(One o, float T, float dt)
        {
            var p = Sit(o.sit, T, o.seed); Seat_ q = null; foreach (var s in seats) if (s.o == o) q = s; if (q == null) return p; if (q.had > 0) { q.cup = new Cup(o.rig.root) { at = q.rest + Vector3.up * Floor, h = o.rig.root.right * (q.side == 0 ? 1 : -1) }; q.cup.Is(1); q.cup.Lay(); q.sips = q.had; q.had = 0; } q.t += dt; if (q.act == 0 && q.next > 0) q.next -= dt; float t = q.t; bool has = q.cup != null && q.cup.what > 0;
            if (q.act == 0) { if (has && q.cup.what == 1 && q.next <= 0 && q.by == null) { q.act = q.table ? 1 : 2; q.t = 0; q.from = q.cup.at; } }
            else if (q.act == 1) { q.arm = Ease(t / .55f); if (t > .62f) { q.act = q.cup.what == 2 ? 6 : 2; q.t = 0; q.from = q.cup.at; } }
            else if (q.act == 2 && t > .95f) { q.act = 3; q.t = 0; } else if (q.act == 3 && t > 1.0f) { q.act = 4; q.t = 0; q.from = q.cup.at; q.fromTilt = q.tilt; if (--q.sips <= 0) q.cup.Is(2); }
            else if (q.act == 4 && t > .95f) { if (q.table) { q.cup.at = q.rest + Vector3.up * Floor; q.cup.up = Vector3.up; q.cup.Lay(); q.act = 5; } else q.act = 0; q.t = 0; q.next = q.cup.what == 1 ? UnityEngine.Random.Range(Between.x, Between.y) : UnityEngine.Random.Range(Thirst.x, Thirst.y); }
            else if (q.act == 5) { q.arm = 1 - Ease(t / .55f); if (t > .55f) { q.act = 0; q.arm = 0; } } else if (q.act == 6 && t > .75f) q.act = 7; else if (q.act == 8) q.arm = Ease(t / .6f); else if (q.act == 9) { q.arm = 1 - Ease(t / .6f); if (t > .6f) { q.act = 0; q.arm = 0; q.next = 0; } }
            // he turns to her while she is with him
            float look = q.by != null && q.by.state == 2 && q.by.s == q ? 1 : 0, back = q.act > 5 ? 1 : 0; q.look = Mathf.MoveTowards(q.look, look, dt * 1.8f); q.lean = Mathf.MoveTowards(q.lean, back, dt * 1.8f); float sd = q.side == 0 ? -1 : 1; p[5] += sd * .42f * Ease(q.lean); p[8] = Mathf.Lerp(p[8], sd * .85f, Ease(q.look)); p[7] -= .20f * Ease(q.look); float dr = q.act == 3 ? 1 : q.act == 2 ? Ease((t - .45f) / .5f) : q.act == 4 ? 1 - Ease(t / .45f) : 0; p[7] -= .14f * dr; if (dr > 0) p[8] *= 1 - dr; if (q.arm > 0 || has && !q.table) { /* the arm that is led does not talk */ int a = q.side == 0 ? 10 : 14; p[a] = -.62f; p[a + 3] = -1.02f; } return p;
        }
        // in Tick, between Set and After, and once more behind it
        Vector3 Mouth(One o) { return o.rig.b[2].TransformPoint(new Vector3(0, .062f, .118f)); }
        void Drinks(One o, bool after)
        {
            Seat_ q = null; foreach (var s in seats) if (s.o == o) q = s; if (q == null) return; var r = o.rig; bool has = q.cup != null && q.cup.what > 0; if (has && !q.table && q.act == 0) q.arm = 1; if (q.arm <= 0) return; var R = r.root; Vector3 f = R.forward, x = R.right * (q.side == 0 ? 1 : -1); int hand = q.side == 0 ? 11 : 15, arm = q.side == 0 ? 3 : 5; float t = q.t;
            Vector3 lap = R.position + f * .30f + x * .16f + Vector3.up * (o.sit + .27f), at = has ? q.cup.at : q.meet, up = Vector3.up; float tilt = 0; if (q.act == 0) at = lap; else if (q.act == 1 || q.act == 5) at = q.table ? q.rest + Vector3.up * Floor : lap;
            else if (q.act == 2 || q.act == 3) { float k = q.act == 3 ? 1 : Ease(t / .9f); tilt = 52 * (q.act == 3 ? 1 : Ease((t - .5f) / .45f)) + (q.act == 3 ? 10 * Mathf.Sin(t * Mathf.PI) : 0); var u = Quaternion.AngleAxis(-tilt, R.right); var m = Mouth(o) - u * new Vector3(0, .118f, 0) + u * f * .046f; at = Vector3.Lerp(q.from, m, k); up = u * Vector3.up; } else if (q.act == 4) { float k = Ease(t / .9f); tilt = q.fromTilt * (1 - Ease(t / .5f)); up = Quaternion.AngleAxis(-tilt, R.right) * Vector3.up; at = Vector3.Lerp(q.from, q.table ? q.rest + Vector3.up * Floor : lap, k) + Vector3.up * .05f * Mathf.Sin(k * Mathf.PI); }
            else if (q.act == 6) at = Vector3.Lerp(q.from, q.meet, Ease(t / .75f)) + Vector3.up * .08f * Mathf.Sin(Mathf.PI * Ease(t / .75f)); else at = q.act == 9 ? q.meet - Vector3.up * .05f * Ease(t / .5f) : q.meet;
            var h = Beside(r.b[arm].position, at) * (q.side == 0 ? 1 : -1); float n = Ease(q.lean); if (n > 0) h = Vector3.Lerp(h, (h * .75f + q.away * .66f).normalized, n).normalized; h -= up * Vector3.Dot(h, up); h.Normalize();
            if (!after) { q.tilt = tilt; if (Skipped(r)) return; Lead(r, q.side, at + h * .062f + up * .06f, x * Mathf.Lerp(.05f, .5f, tilt / 40) - f * .25f - Vector3.up * (1.1f - .5f * (tilt / 60)), up, has ? .62f : .35f, q.arm); return; }
            Mark(r); if (!q.Holds || !has) return; q.cup.at = r.b[hand].position - h * .062f - up * .06f; q.cup.up = up; var to_ = -h; q.cup.h = Vector3.Lerp(q.cup.h, to_, 1 - Mathf.Exp(-5 * Time.deltaTime)); if (q.cup.h.sqrMagnitude < .05f) q.cup.h = Vector3.Cross(up, h); q.cup.h.Normalize(); q.cup.Lay();
        }
        // level, square to the way from a shoulder to a place, on the right
        static Vector3 Beside(Vector3 from, Vector3 to) { return new Vector3(to.z - from.z, 0, from.x - to.x).normalized; }

        // somebody further off is not worked out in every picture (Lean): then the arms stay as they are. The joint of a cape, which nobody here wears, tells it: Rig.Set turns it anew whenever it works the body out
        static readonly Quaternion mark = new Quaternion(1, 0, 0, 0); static void Mark(Rig r) { r.b[12].localRotation = mark; } static bool Skipped(Rig r) { return r.b[12].localRotation.Equals(mark); }
        // a hand to a place in the world, after Set and before After: which way its elbow points, where the thumb lies, how far the fist is closed, and how much of it counts
        static void Lead(Rig r, int side, Vector3 to, Vector3 pole, Vector3 thumb, float fist, float k)
        {
            Transform A = r.b[3 + 2 * side], E = r.b[4 + 2 * side], H = r.b[side == 0 ? 11 : 15]; Quaternion a0 = A.rotation, e0 = E.rotation; pole = r.root.InverseTransformDirection(pole); var at = to; for (int n = 0; n < 3; n++)
            {
                r.Reach(side, at, pole); Vector3 u = (E.position - A.position).normalized, f = (H.position - E.position).normalized, z = f - u * Vector3.Dot(f, u); if (z.sqrMagnitude > 1e-4f) A.rotation = Quaternion.LookRotation(z, -u); var w = thumb - f * Vector3.Dot(thumb, f); if (w.sqrMagnitude < 1e-4f) w = Vector3.Cross(f, r.root.right); E.rotation = Quaternion.LookRotation(w, -f); at = to + E.right * (side == 0 ? .024f : -.024f);
            }
            if (k < 1) { Quaternion a1 = A.rotation, e1 = E.rotation; A.rotation = Quaternion.Slerp(a0, a1, k); E.rotation = Quaternion.Slerp(e0, e1, k); } if (r.man != null && r.man.walk != null) r.man.walk.Hold(1 - side, Mathf.Lerp(.38f, fist, k), 1);
        }

        // ---- the things ----
        static readonly Dictionary<string, Mesh> things = new Dictionary<string, Mesh>();
        static Mesh Thing_(string n)
        {
            Mesh m; if (things.TryGetValue(n, out m) && m) return m; var L = new List<CombineInstance>(); Action<Color, float, float[]> turn = (c, y, q) => { var row = new Vector2[q.Length / 2]; for (int i = 0; i < row.Length; i++) row[i] = new Vector2(q[i * 2], q[i * 2 + 1]); L.Add(new CombineInstance { mesh = Geo.Lathe(row, 14, c), transform = Matrix4x4.TRS(new Vector3(0, y, 0), Quaternion.identity, Vector3.one) }); };
            Action<Vector3, Vector3, Vector3, float, Color> stick = (a, b, wide, r, c) => L.Add(new CombineInstance { mesh = Geo.Lathe(new[] { new Vector2(0, 0), new Vector2(r, 0), new Vector2(r, 1), new Vector2(0, 1) }, 6, c), transform = Matrix4x4.TRS(a, Quaternion.FromToRotation(Vector3.up, b - a), new Vector3(1, (b - a).magnitude, 1)) });
            if (n == "tray") turn(board, 0, new[] { .001f, 0, .20f, 0, .215f, .034f, .203f, .034f, .192f, .012f, .001f, .012f });
            else
            {
                turn(wood, 0, new[] { .001f, 0, .048f, 0, .051f, .118f, .043f, .118f, .041f, .020f, .001f, .020f }); turn(hoop, 0, new[] { .0485f, .022f, .0525f, .026f, .0528f, .036f, .0492f, .040f }); turn(hoop, 0, new[] { .0500f, .082f, .0540f, .086f, .0542f, .096f, .0508f, .100f });
                Vector3 a = new Vector3(.046f, .028f, 0), b = new Vector3(.080f, .036f, 0), c = new Vector3(.084f, .086f, 0), d = new Vector3(.046f, .096f, 0); stick(a, b, a, .0075f, wood); stick(b, c, a, .0085f, wood); stick(c, d, a, .0075f, wood); if (n == "full") turn(foam, 0, new[] { .043f, .108f, .046f, .122f, .036f, .134f, .001f, .138f }); else turn(dark, 0, new[] { .0425f, .024f, .001f, .024f });
            }
            m = new Mesh { name = n }; m.CombineMeshes(L.ToArray(), true, true); m.RecalculateBounds(); things[n] = m; return m;
        }
    }
}
