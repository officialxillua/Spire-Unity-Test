// The second and third way of every class: what all their skills share. Things that stand, fly and fall; what an enemy remembers; the store each way gathers (Weights, Gusts, Feathers, Verses ...).
// The skills themselves lie in WaySkillsA to WaySkillsD, their movements in SpireData/waymotions.txt, their numbers in SpireData/otherways.json and waymoves.json.
using System;
using System.Collections.Generic;
using UnityEngine;
using Ev = System.Collections.Generic.List<System.Collections.Generic.KeyValuePair<float, System.Action>>;

namespace SpireTest
{
    // something solid that a skill puts into the world for a while
    public class Thing { public GameObject g; public Transform tr; public MeshRenderer r; public float t, l, s = 1, grow = .14f, shrink = .22f; public Vector3 p; public Quaternion q = Quaternion.identity; public Vector3 size = Vector3.one; public Action<Thing> f; public bool Gone { get { return g == null; } } public void End(float a = .2f) { l = Mathf.Min(l, t + a); } }

    // small bodies made of turned and boxed pieces, painted like everything else
    public class Forge
    {
        readonly List<Vector3> P = new List<Vector3>(), N = new List<Vector3>(); readonly List<Color32> C = new List<Color32>(); readonly List<int> I = new List<int>();
        static Color32 K(Color c, float glow) { return new Color(c.r, c.g, c.b, glow); }
        void Tri(int a, int b, int c) { I.Add(a); I.Add(b); I.Add(c); }
        // a row of points turned round an axis; smooth all the way
        public Forge Turn(Color c, float glow, Vector3 at, Quaternion q, int seg, params float[] row)
        {
            int n = row.Length / 2, k = P.Count; var col = K(c, glow); for (int i = 0; i < n; i++)
            {
                int a = Mathf.Max(0, i - 1), b = Mathf.Min(n - 1, i + 1); var e = new Vector2(row[b * 2] - row[a * 2], row[b * 2 + 1] - row[a * 2 + 1]).normalized;
                for (int j = 0; j <= seg; j++) { float g = j * Mathf.PI * 2 / seg, s = Mathf.Sin(g), o = Mathf.Cos(g); P.Add(at + q * new Vector3(s * row[i * 2], row[i * 2 + 1], o * row[i * 2])); N.Add(q * new Vector3(s * e.y, -e.x, o * e.y).normalized); C.Add(col); }
            }
            for (int i = 0; i + 1 < n; i++) for (int j = 0; j < seg; j++) { int a = k + i * (seg + 1) + j, b = a + seg + 1; Tri(a, a + 1, b + 1); Tri(a, b + 1, b); } return this;
        }
        public Forge Turn(Color c, float glow, Vector3 at, int seg, params float[] row) { return Turn(c, glow, at, Quaternion.identity, seg, row); }
        public Forge Rod(Color c, float glow, Vector3 a, Vector3 b, float ra, float rb, int seg = 8) { var d = b - a; float l = d.magnitude; return Turn(c, glow, a, Quaternion.FromToRotation(Vector3.up, d), seg, 0, 0, ra * .8f, 0, ra, ra * .25f, rb, l - rb * .25f, rb * .8f, l, 0, l); }
        public Forge Ball(Color c, float glow, Vector3 at, float r, float sq = 1, int seg = 14) { var row = new float[18]; for (int i = 0; i < 9; i++) { float a = i * Mathf.PI / 8; row[i * 2] = Mathf.Sin(a) * r; row[i * 2 + 1] = -Mathf.Cos(a) * r * sq; } return Turn(c, glow, at, seg, row); }
        public Forge Hoop(Color c, float glow, Vector3 at, Quaternion q, float R, float r, int seg = 28)
        {
            int k = P.Count; var col = K(c, glow); const int M = 7; for (int i = 0; i <= seg; i++) for (int j = 0; j <= M; j++) { float g = i * Mathf.PI * 2 / seg, h = j * Mathf.PI * 2 / M; var o = new Vector3(Mathf.Sin(g), 0, Mathf.Cos(g)); var n = o * Mathf.Cos(h) + Vector3.up * Mathf.Sin(h); P.Add(at + q * (o * R + n * r)); N.Add(q * n); C.Add(col); }
            for (int i = 0; i < seg; i++) for (int j = 0; j < M; j++) { int a = k + i * (M + 1) + j, b = a + M + 1; Tri(a, b, b + 1); Tri(a, b + 1, a + 1); } return this;
        }
        // a flat outline (seen from the front, against the clock) given thickness, its rim cut slant
        public Forge Slab(Color c, float glow, Vector3 at, Quaternion q, float thick, float bevel, params float[] o)
        {
            int n = o.Length / 2; var mid = Vector2.zero; for (int i = 0; i < n; i++) mid += new Vector2(o[i * 2], o[i * 2 + 1]) / n; var col = K(c, glow); float area = 0; for (int i = 0; i < n; i++) { int j = (i + 1) % n; area += o[i * 2] * o[j * 2 + 1] - o[j * 2] * o[i * 2 + 1]; } bool turn = area > 0;
            Func<int, float, float, Vector3> at_ = (i, z, inn) => { var v = new Vector2(o[(i % n) * 2], o[(i % n) * 2 + 1]); var d = mid - v; float m = d.magnitude; if (m > 1e-4f) v += d / m * Mathf.Min(inn, m * .8f); return new Vector3(v.x, v.y, z); };
            Action<Vector3, Vector3, Vector3> tri = (a, b, e) => { var nn = Vector3.Cross(b - a, e - a).normalized; int k = P.Count; foreach (var v in new[] { a, b, e }) { P.Add(at + q * v); N.Add(q * nn); C.Add(col); } Tri(k, k + 1, k + 2); };
            float h = thick / 2; for (int s = -1; s <= 1; s += 2) for (int i = 0; i < n; i++)
            {
                Vector3 c0 = new Vector3(mid.x, mid.y, s * h), a = at_(i, s * h, bevel), b = at_(i + 1, s * h, bevel), A = at_(i, s * (h - bevel * .7f), 0), B = at_(i + 1, s * (h - bevel * .7f), 0); bool f = s < 0 == turn;
                if (f) { tri(c0, b, a); tri(a, b, B); tri(a, B, A); } else { tri(c0, a, b); tri(b, a, A); tri(b, A, B); }
            }
            for (int i = 0; i < n; i++) { Vector3 a = at_(i, -h + bevel * .7f, 0), b = at_(i + 1, -h + bevel * .7f, 0), A = at_(i, h - bevel * .7f, 0), B = at_(i + 1, h - bevel * .7f, 0); if (turn) { tri(a, b, B); tri(a, B, A); } else { tri(b, a, A); tri(b, A, B); } }
            return this;
        }
        public Forge Box(Color c, float glow, Vector3 at, Vector3 s, Quaternion q, float bevel = .02f) { float x = s.x / 2, y = s.y / 2; return Slab(c, glow, at, q, s.z, bevel, -x, -y, x, -y, x, y, -x, y); }
        public Forge Box(Color c, float glow, Vector3 at, Vector3 s, float bevel = .02f) { return Box(c, glow, at, s, Quaternion.identity, bevel); }
        // a skin of n by m patches, seen from both sides
        public Forge Sheet(int n, int m, Func<float, float, Vector3> f, Func<float, float, Color> c, float glow)
        {
            for (int side = 0; side < 2; side++) { int k = P.Count; for (int i = 0; i <= n; i++) for (int j = 0; j <= m; j++) { float u = i / (float)n, v = j / (float)m, e = .004f; var p = f(u, v); var nn = Vector3.Cross(f(u, Mathf.Min(1, v + e)) - f(u, Mathf.Max(0, v - e)), f(Mathf.Min(1, u + e), v) - f(Mathf.Max(0, u - e), v)).normalized; P.Add(p); N.Add(side == 0 ? nn : -nn); C.Add(K(c(u, v), glow)); } for (int i = 0; i < n; i++) for (int j = 0; j < m; j++) { int a = k + i * (m + 1) + j, b = a + m + 1; if (side == 0) { Tri(a, a + 1, b + 1); Tri(a, b + 1, b); } else { Tri(a, b + 1, a + 1); Tri(a, b, b + 1); } } } return this;
        }
        public Mesh Done(string name) { var m = new Mesh { name = name, indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 }; m.SetVertices(P); m.SetNormals(N); m.SetColors(C); var flat = new List<Vector3>(P.Count); foreach (var p in P) flat.Add(p * .15f); m.SetUVs(1, flat); /* the grain of the paint drawn large, or a wall looks knitted */ m.SetUVs(2, N); m.SetTriangles(I, 0); m.RecalculateBounds(); return m; }
    }

    // what the skills of the other ways leave on an enemy
    public class Mind
    {
        public float caught, wet, feathersT, lureT, weakT, weak = 1, seam, yawnT, asleep, crackT, scrT, scrN, rotN, charmT, charmN, bog, tieT, tieK, stopT, stopSum; public int feather, rot, yawn, crack, scr; public Func<Vector3?> lure; public List<Foe> tie; public Cast tieCx; public bool held; public int rotTick;
    }

    public static partial class WaySkills
    {
        static WaySkills() { foreach (var q in new[] { new KeyValuePair<Color, int>(Wind, 0), new KeyValuePair<Color, int>(Grave, 4), new KeyValuePair<Color, int>(Rot, 4), new KeyValuePair<Color, int>(Mirage, 4), new KeyValuePair<Color, int>(Dream, 4), new KeyValuePair<Color, int>(Rubble, 1), new KeyValuePair<Color, int>(Bud, 1), new KeyValuePair<Color, int>(Pale, 1) }) Fx.Kinds.Add(q); }
        static Ev E; static Hero P; static readonly List<Thing> things = new List<Thing>(); static readonly Dictionary<string, Mesh> shapes = new Dictionary<string, Mesh>(); static readonly Dictionary<Foe, Mind> minds = new Dictionary<Foe, Mind>();
        class Run { public float t, l; public Action<float> f; public Action end; public Cast cx; } static readonly List<Run> runs = new List<Run>();
        public static readonly Color Rubble = new Color(.88f, .80f, .68f), Iron = new Color(.46f, .60f, .86f), Wind = new Color(.56f, .96f, .90f), Water = new Color(.30f, .72f, 1), Hour = new Color(1, .82f, .42f), Rot = new Color(.62f, .86f, .24f), Poppy = new Color(1, .36f, .34f), Thread = new Color(1, .80f, .40f), Ember = new Color(1, .42f, .12f), Honey = new Color(1, .70f, .20f), Moon = new Color(.72f, .84f, 1), Bud = new Color(1, .72f, .86f), Hawk = new Color(1, .78f, .40f), Trap = new Color(.86f, .74f, .46f), Grave = new Color(.42f, .92f, .62f), Red = new Color(1, .28f, .26f), Blue = new Color(.34f, .58f, 1), Pale = new Color(1, .96f, .84f);
        // the Blade Dancer has one colour, whatever she does (Crimson.cs)
        public static Color Mirage { get { return Crimson.On ? Crimson.Blood : new Color(.62f, .32f, .86f); } } public static Color Rose { get { return Crimson.On ? Crimson.Blood : new Color(1, .46f, .62f); } } public static Color Dream { get { return Crimson.On ? Crimson.Blood : new Color(.74f, .60f, 1); } }
        static readonly Color steel = new Color(.70f, .77f, .88f), dark = new Color(.30f, .34f, .44f), gold = new Color(.96f, .74f, .30f), wood = new Color(.58f, .38f, .22f), dwood = new Color(.38f, .25f, .17f), stone = new Color(.62f, .62f, .70f), bone = new Color(.94f, .89f, .76f), leaf = new Color(.42f, .72f, .30f);

        // ---- small words ----
        static void At(float t, Action f) { E.Add(new KeyValuePair<float, Action>(t, f)); }
        static void L(float t, Action f) { Fight.Later(t, f); }
        static float T { get { return Fight.T; } }
        static Vector3 Dir(float a, float r = 1) { return new Vector3(Mathf.Sin(a) * r, 0, Mathf.Cos(a) * r); }
        static Vector3 Up(float y) { return new Vector3(0, y, 0); }
        static float YawTo(Vector3 from, Vector3 to) { return Mathf.Atan2(to.x - from.x, to.z - from.z); }
        static float YawTo(Foe f) { return YawTo(P.pos, f.pos); }
        static Quaternion Q(float yaw, float x = 0, float z = 0) { return Quaternion.Euler(x, yaw * Mathf.Rad2Deg, z); }
        static float R(float a, float b) { return UnityEngine.Random.Range(a, b); }
        static bool Ok(Foe f) { return f != null && f.Hittable; }
        static bool Soft(Foe f) { return !f.boss && f.r <= 1.2f && !(f is Duelist); }
        static float Ground(float x, float z) { return Wild.Y(x, z); }
        static Vector3 On(Vector3 p) { p.y = Ground(p.x, p.z); return p; }
        static void Say(string s, float t = 1.1f) { Hud.Note(s, t); }
        static void Boom(float v = .8f) { Sfx.Play("boom", v); Fight.Shake(v); }
        static float Ease(float k) { k = Mathf.Clamp01(k); return k * k * (3 - 2 * k); }
        static float Pop(float k) { k = Mathf.Clamp01(k); float u = k - 1; return 1 + 2.4f * u * u * u + 1.4f * u * u; }
        static float Dist(Vector3 a, Vector3 b) { a.y = b.y = 0; return (a - b).magnitude; }
        static List<Foe> Those(Vector3 at, float r) { var o = new List<Foe>(); foreach (var f in Fight.Foes) if (f.Hittable && Dist(f.pos, at) - f.r < r) o.Add(f); o.Sort((a, b) => Dist(a.pos, at).CompareTo(Dist(b.pos, at))); return o; }
        static Foe Target(float R = 14, float arc = 1.5f) { return P.Mark(R, arc) ?? (Combat.For(P) ? null : Fight.Near(P.pos, R, P.a, 4)); }
        static Vector3 Spot(float max = 13) { Foe f; var q = P.Aim(out f, max); return On(Ok(f) ? f.pos : q); }
        static void For(float l, Action<float> f, Action end = null) { runs.Add(new Run { l = l, f = f, end = end, cx = Fight.cx }); }
        static void Pull(Foe f, Vector3 to, float s) { if (!Soft(f)) return; var from = f.pos; float t = 0; For(s, dt => { t += dt; if (f.Hittable) { var q = Vector3.Lerp(from, to, Ease(t / s)); f.pos = new Vector3(q.x, f.pos.y, q.z); } }); }
        static void Face(Foe f) { if (Ok(f)) P.a = YawTo(f); }
        public static Mind Of(Foe f) { Mind m; if (!minds.TryGetValue(f, out m)) minds[f] = m = new Mind(); return m; }
        static void Weaken(Foe f, float by, float s) { var m = Of(f); m.weak = m.weakT > T ? Mathf.Min(m.weak, by) : by; m.weakT = T + s; }
        static void Mark(Foe f, float d, float s) { f.markD = f.markUntil > T ? Mathf.Max(f.markD, d) : d; f.markUntil = Mathf.Max(f.markUntil, T + s); }
        static void Lure(Foe f, float s, Func<Vector3?> to) { if (f is Duelist || f.boss) { f.Slow(.35f, s); return; } var m = Of(f); m.lure = to; m.lureT = T + s; }
        // damage that goes on by itself (bleeding, rot): no blow, no halt, no store is filled by it
        static void Quiet(Foe f, float dmg, float a, float kb = 0) { if (!Ok(f)) return; bool o = quiet_; quiet_ = true; try { Fight.Soft(() => f.Hurt(dmg * P.Might(), a, kb, 0, false)); } finally { quiet_ = o; } }

        // ---- things ----
        public static Mesh Shape(string n, Func<Forge> make) { Mesh m; if (shapes.TryGetValue(n, out m) && m) return m; return shapes[n] = make().Done(n); }
        static Thing Put(Mesh m, Vector3 at, float life, Quaternion q, Action<Thing> f = null, float s = 1)
        {
            var g = Geo.Put(m, null, at); var r = g.GetComponent<MeshRenderer>(); r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On; var t = new Thing { g = g, r = r, tr = g.transform, l = life, p = at, q = q, f = f, s = s }; g.transform.localScale = Vector3.one * .001f; g.transform.localRotation = q; if (TroupeInk.Hides(m)) g.SetActive(false); /* he has pictures of his own for it */ things.Add(t); if (things.Count > 160) { UnityEngine.Object.Destroy(things[0].g); things[0].g = null; things.RemoveAt(0); } return t;
        }
        static Thing Put(Mesh m, Vector3 at, float life, float yaw = 0, Action<Thing> f = null, float s = 1) { return Put(m, at, life, Q(yaw), f, s); }
        // thrown in an arc from the hand; what happens when it lands
        static Thing Toss(Mesh m, Vector3 to, float s, Action land, float high = 2, float size = 1, float stay = 0, float spin = 700) { var a = P.Chest + P.Fwd * .5f; float x = R(0, 360); var th = Put(m, a, s + stay, Quaternion.identity, t => { float k = Mathf.Clamp01(t.t / s); t.p = Vector3.Lerp(a, to, k) + Up(high * 4 * k * (1 - k)); t.q = k < 1 ? Quaternion.Euler(x + spin * t.t, spin * .4f * t.t, 0) : Quaternion.Euler(0, x, 0); if (k < 1 && UnityEngine.Random.value < .5f) Flow.Puff(P.element, t.p, Vector3.zero, .06f, .4f, 4, P.col); }, size); th.shrink = stay > 0 ? .25f : .02f; if (land != null) L(s, land); return th; }

        // ---- every picture ----
        public static void Tick(float dt)
        {
            P = Fight.P; for (int i = 0; i < runs.Count; i++) { var r = runs[i]; r.t += dt; Fight.In(r.cx, () => r.f(dt)); if (i >= runs.Count) break; if (r.t >= r.l) { runs.Remove(r); i--; if (r.end != null) Fight.In(r.cx, r.end); } }
            for (int i = things.Count - 1; i >= 0; i--) { if (i >= things.Count) continue; var t = things[i]; if (t.g == null) { things.RemoveAt(i); continue; } t.t += dt; if (t.t >= t.l) { UnityEngine.Object.Destroy(t.g); t.g = null; things.Remove(t); continue; } if (t.f != null) t.f(t); if (t.g == null) continue; float k = Pop(t.t / Mathf.Max(.01f, t.grow)) * Ease((t.l - t.t) / Mathf.Max(.01f, t.shrink)); t.tr.localPosition = t.p; t.tr.localRotation = t.q; t.tr.localScale = t.size * Mathf.Max(.001f, t.s * k); if (t.r && Cam.C) t.r.shadowCastingMode = t.r.bounds.SqrDistance(Cam.C.transform.position) < 1.7f ? UnityEngine.Rendering.ShadowCastingMode.ShadowsOnly : UnityEngine.Rendering.ShadowCastingMode.On; /* what stands right before the eye would hide the fight */ }
            if (P == null) return; foreach (var f in new List<Foe>(minds.Keys)) { if (!f.Alive || !Fight.Foes.Contains(f)) { if (f.st == "die") Fell(f, minds[f]); minds.Remove(f); continue; } if (f.Hittable) Brood(f, minds[f], dt); }
            if (!P.down) for (int w = 1; w < 3; w++) if (OneTree.Walks(P, w)) Store(dt, w); // the big tree may walk both
        }
        public static void Clear() { veiledNow = false; foreach (var r in veil) if (r) r.enabled = true; veil.Clear(); foreach (var t in things) if (t.g != null) UnityEngine.Object.Destroy(t.g); things.Clear(); runs.Clear(); minds.Clear(); Empty(); }
        // where an enemy believes the hero to be
        public static Vector3 Goal(Foe f, Vector3 hero) { Mind m; if (minds.TryGetValue(f, out m) && m.lureT > Fight.T && m.lure != null) { var q = m.lure(); if (q.HasValue) return q.Value; m.lureT = 0; } if (goneT > Fight.T) return goneAt; return hero; }
        static bool Fooled(Foe f) { if (f == null) return false; Mind m; if (minds.TryGetValue(f, out m) && (m.lureT > T && m.lure != null || m.charmT > T)) return true; return goneT > T && !(f is Duelist); }

        // what goes on in an enemy by itself: rot, bleeding, sleep, ropes
        static void Brood(Foe f, Mind m, float dt)
        {
            var top = f.pos + Up(f.height + 2.15f * f.d.s); if (m.caught > T && UnityEngine.Random.value < dt * 9) Fx.Bits(f.pos + Dir(R(0, 6.28f), f.r) + Up(.4f), 1, Trap, .6f, 1);
            if (m.wet > T && UnityEngine.Random.value < dt * 14) Fx.Bits(f.Chest + Dir(R(0, 6.28f), f.r * .8f) + Up(R(-.4f, .5f)), 1, Water, .3f, 7, .5f, .045f);
            if (m.feathersT < T) m.feather = 0; for (int i = 0; i < m.feather; i++) { float g = T * 1.6f + i * 2.094f; var q = top + Dir(g, .34f); Fx.Strip(q - Up(.13f), q + Up(.17f) + Dir(g + 1.6f, .06f), .015f, .055f, Hawk, 1, .9f, false); }
            if (m.crackT < T) m.crack = 0; for (int i = 0; i < m.crack; i++) { var q = f.Chest + Up(.35f - i * .28f) + (Cam.Eye - f.Chest).normalized * (f.r + .15f); for (int j = 0; j < 3; j++) Fx.Strip(q + new Vector3(-.2f + j * .14f, (j % 2) * .12f, 0), q + new Vector3(-.06f + j * .14f, ((j + 1) % 2) * .12f, 0), .022f, .022f, Ember, .9f, .9f); }
            if (m.scrT < T) m.scr = 0; if (m.scr > 0 && T > m.scrN) { m.scrN = T + 1; Quiet(f, 2.2f * m.scr, f.a); Fx.Bits(f.Chest, 6, Red, 2, 8, .5f, .04f); }
            if (m.yawnT < T) m.yawn = 0; for (int i = 0; i < m.yawn; i++) Fx.Dot(top + new Vector3((i - 1) * .22f, .05f * Mathf.Sin(T * 3 + i), 0), .11f, Dream, 1);
            if (m.asleep > T) { if (f.st == "stun") { if (UnityEngine.Random.value < dt * 3) { var s = top; float w = R(-.2f, .2f); Fx.Add(1.4f, k => { var q = s + new Vector3(w + .3f * k, k * .9f, 0); float z = .10f + .06f * k; Fx.Strip(q + new Vector3(-z, z, 0), q + new Vector3(z, z, 0), .02f, .02f, Dream, 1 - k, 1 - k); Fx.Strip(q + new Vector3(z, z, 0), q + new Vector3(-z, -z, 0), .02f, .02f, Dream, 1 - k, 1 - k); Fx.Strip(q + new Vector3(-z, -z, 0), q + new Vector3(z, -z, 0), .02f, .02f, Dream, 1 - k, 1 - k); }); } } else m.asleep = 0; }
            if (m.seam > T && UnityEngine.Random.value < dt * 10) { var q = f.Chest + Up(R(-.5f, .5f)); Fx.Bits(q, 1, Thread, .8f, 3, .5f, .03f); }
            if (m.rot > 0) { for (int i = 0; i < m.rot; i++) { float g = i * 2.4f + T * .6f; var q = f.pos + Dir(g, f.r * .85f) + Up((.35f + (i * .37f % 1.2f)) * f.d.s + f.height); Fx.Dot(q, .075f + .02f * Mathf.Sin(T * 4 + i), Rot, .95f, false); } if (T > m.rotN) { m.rotN = T + (m.bog > T ? .5f : 1); Quiet(f, .9f + .8f * m.rot, f.a); if (++m.rotTick % 3 == 0) m.rot = Mathf.Min(10, m.rot + 1); } }
            if (m.tieT > T && m.tie != null) { foreach (var o in m.tie) if (o != f && Ok(o) && o.GetHashCode() > f.GetHashCode()) { Vector3 a = f.Chest, b = o.Chest; if (Crimson.On) { WaltzInk.Tie(a, b, T, 1, .01f, 3); continue; } var mid = (a + b) / 2 - Up(.25f) + Up(.06f * Mathf.Sin(T * 7)); Fx.Strip(a, mid, .05f, .05f, Rose, .9f, .9f); Fx.Strip(mid, b, .05f, .05f, Rose, .9f, .9f); } }
            if (m.charmT > T) { if (Crimson.On) WaltzInk.Collar(f.Chest, T, 1); else if (UnityEngine.Random.value < dt * 5) Heart(top, Rose); Foe b = null; float bd = 99; foreach (var o in Fight.Foes) if (o != f && o.Hittable) { float d = Dist(o.pos, f.pos) - o.r - f.r; if (d < bd) { bd = d; b = o; } } if (b != null) { var g = b; m.lure = () => g.Hittable ? g.pos : (Vector3?)null; m.lureT = T + .5f; if (bd < 2 && T > m.charmN) { m.charmN = T + 1.1f; float a = YawTo(f.pos, b.pos); f.a = a; Fx.Sweep(f.Chest, a, 1.9f, 1.8f, .2f, Rose, .22f); Sfx.Play("whoosh", .6f, 1, f.pos); L(.12f, () => { if (Ok(g)) Quiet(g, 12, a, 4); }); } } else { m.lure = () => f.pos + Dir(f.a, 1); m.lureT = T + .5f; } }
        }
        static void Heart(Vector3 p, Color c) { if (GraceInk.On) { GraceInk.Heart_(p); return; } Fx.Add(.9f, k => { var q = p + Up(.7f * k) + Vector3.right * .12f * Mathf.Sin(k * 7); float s = .13f * (1 - k * .4f), a = 1 - k; Fx.Dot(q + new Vector3(-s * .5f, s * .4f, 0), s * .8f, c, a, false); Fx.Dot(q + new Vector3(s * .5f, s * .4f, 0), s * .8f, c, a, false); Fx.Strip(q + Up(s * .35f), q - Up(s), s * .95f, .01f, c, a, a, false); }); }
        static void Nap(Foe f, float s) { if (!Ok(f)) return; var m = Of(f); m.yawn = 0; bool great = !Soft(f); f.Stun(great ? .8f : s); m.asleep = T + (great ? .8f : s); Fx.Burst(f.Chest + Up(.6f), 14, Dream, 2.4f, -2, .9f); Pops.Say(f.pos + Up(2.5f * f.d.s), "Asleep", Pops.Good); }
        static void Yawn(Foe f, int n = 1) { if (!Ok(f)) return; var m = Of(f); if (m.asleep > T) return; m.yawn += n; m.yawnT = T + 9; if (m.yawn >= 3) Nap(f, 4); }
        static void Infect(Foe f, int n) { if (!Ok(f) || n <= 0) return; var m = Of(f); if (m.rot == 0) m.rotN = T + 1; m.rot = Mathf.Min(10, m.rot + n); Fx.Bits(f.Chest, 5 + n, Rot, 1.6f, 3, .6f, .05f); }
        static void Feather(Foe f, int n) { if (!Ok(f)) return; var m = Of(f); m.feather = Mathf.Min(3, m.feather + n); m.feathersT = T + 10; }
        static void Crack(Foe f, int n = 1) { if (!Ok(f)) return; var m = Of(f); m.crack = Mathf.Min(3, m.crack + n); m.crackT = T + 8; Fx.Bits(f.Chest, 8, Ember, 3, 9, .5f, .05f); Sfx.Play("metal", .35f, 1.2f, f.pos); }
        static void Scratch(Foe f, int n = 1) { if (!Ok(f)) return; var m = Of(f); if (m.scr == 0) m.scrN = T + 1; m.scr = Mathf.Min(5, m.scr + n); m.scrT = T + 6; }
        static void Catch(Foe f, float s) { if (Ok(f)) { var m = Of(f); m.caught = Mathf.Max(m.caught, T + s); } }
        static void Charm(Foe f, float s) { if (!Ok(f)) return; if (!Soft(f) || Fight.Foes.Count < 2) { f.Slow(.4f, s); Weaken(f, .67f, s); } else Of(f).charmT = T + s; if (!Crimson.On) Heart(f.pos + Up(2.1f * f.d.s), Rose); }
        static void Fell(Foe f, Mind m) { if (m.rot > 0) { Fx.Burst(f.Chest, 30, Rot, 6); Fx.Shock(f.pos, 2.6f, Rot); int n = m.rot; foreach (var o in Those(f.pos, 3.4f)) if (o != f) Infect(o, Mathf.Max(2, n / 2)); } }

        // ---- a blow of the hero: what the ways add to it ----
        public static float Deal(Foe f, float dmg, bool plain)
        {
            var c = P.c.id; Mind m; minds.TryGetValue(f, out m); if (m != null)
            {
                if (m.caught > T) dmg *= 1.25f; if (m.feather > 0) dmg *= 1 + .08f * m.feather; if (m.wet > T && c == "wizard" && !plain) dmg *= 1.15f; if (m.seam > T) dmg *= 1.15f; if (m.crack > 0 && c == "ironfist") dmg *= 1 + .08f * m.crack; if (m.asleep > T && !gentle && f.st == "stun") { dmg *= 1.45f; m.asleep = 0; f.dur = Mathf.Min(f.dur, f.t + .15f); Pops.Say(f.pos + Up(2.6f * f.d.s), "Rudely awakened", Pops.Big); Fx.Burst(f.Chest, 18, Dream, 7); }
            }
            if (c == "dance" && OneTree.Walks(P, 1)) { bool back = behind || Mathf.Abs(Mathf.DeltaAngle(f.a * Mathf.Rad2Deg, YawTo(P.pos, f.pos) * Mathf.Rad2Deg)) < 70 || Fooled(f); if (back) { dmg *= 1.33f; if (quietT > T && T > quietN) { quietN = T + .1f; P.Gain(quietBy); P.HealQuiet(2); } } if (goneT > T && first) { dmg *= 1.5f; if (!veiled && !unbroken) { first = false; L(.02f, () => { goneT = 0; }); } } }
            if (slipT > T) { slipT = 0; dmg *= 1.6f; Fx.Flash(f.Chest, 1.4f, Moon); } return dmg;
        }
        public static void Dealt(Foe f, float dmg, bool plain, bool big)
        {
            var c = P.c.id; Mind m; minds.TryGetValue(f, out m); if (m != null)
            {
                if (m.stopT > T) m.stopSum += dmg; if (m.tieT > T && m.tie != null && !sharing) { sharing = true; try { foreach (var o in m.tie) if (o != f && Ok(o)) { o.Hurt(dmg * m.tieK, YawTo(f.pos, o.pos), 0, 0, false); Fx.Beam(() => f.Chest, () => o.Chest, Rose, .18f, .05f); } } finally { sharing = false; } }
            }
            if (carrierT > T && !quiet_) Infect(f, 1); if (plain && (OneTree.Walks(P, 1) || OneTree.Walks(P, 2))) Struck(f, dmg, big);
        }
        static bool sharing, gentle, behind, veiled, unbroken, first, quiet_; static float goneT, slipT, quietT, quietN, quietBy, carrierT; static Vector3 goneAt;
        static void Soft_(Action f) { gentle = true; try { f(); } finally { gentle = false; } }
        static void Vanish(float s, Vector3 at) { goneT = Mathf.Max(goneT, T + s); goneAt = at; first = true; if (Crimson.On) WaltzInk.Shadow(P.pos, .6f); else Fx.Burst(P.Chest, 24, Mirage, 4, -1, .8f); }

        // ---- a blow against the hero: 0 nothing came of it ----
        public static bool Miss(Foe f, float dmg, bool big, Vector3 at)
        {
            if (Fooled(f)) return true; if (missT > T) { missT = big && missMany ? missT : missMany ? missT : 0; Pops.Say(P.pos + Up(2), "Missed", Pops.Good); if (missed != null && Ok(f)) missed(f); Doze(1); return true; }
            if (swayT > T && UnityEngine.Random.value < .45f) { Pops.Say(P.pos + Up(2), "Missed", Pops.Good); P.push = Dir(P.a + Mathf.PI / 2 * (UnityEngine.Random.value < .5f ? 1 : -1), 4); Doze(1); return true; } return false;
        }
        static float missT, swayT; static bool missMany; static Action<Foe> missed;
        public static float Taken(Foe f, float dmg, ref bool big)
        {
            Mind m; if (f != null && minds.TryGetValue(f, out m) && m.weakT > T) dmg *= m.weak; if (!OneTree.Walks(P, 1) && !OneTree.Walks(P, 2)) return dmg; return Guarded(f, dmg, ref big);
        }
        // an ordinary blow is on its way (Weathercock sends a cut along)
        public static void Swing() { P = Fight.P; if (P.c.id == "blade" && OneTree.Walks(P, 2) && cockT > T) { var c = cockC; Fight.In(c, () => Cut_(8, 0, 1.0f, .30f)); } }
        // a spade in the hand of a digger
        public static void Spade(Minion m) { var h = m.rig.Hand(.1f); Orbiter("spade" + m.GetHashCode(), Spade_, m.t < m.life - .1f, h, Quaternion.Euler(m.swing > 0 ? 70 * Mathf.Sin(m.swing * 6.28f) : 14, m.a * Mathf.Rad2Deg, 8), 1); }
        public static string Count { get { return things.Count + "/" + runs.Count + "/" + minds.Count; } }
        public static bool Carries(Foe f) { return f != null && f == held; }
        // nothing is to be seen of the hero for a moment
        static readonly List<Renderer> veil = new List<Renderer>(); static bool veiledNow;
        public static void Veil(Hero h) { bool on = Hidden && !h.down; if (on == veiledNow) return; veiledNow = on; if (on) { veil.Clear(); foreach (var r in h.rig.root.GetComponentsInChildren<Renderer>()) if (r.enabled) { veil.Add(r); r.enabled = false; } } else { foreach (var r in veil) if (r) r.enabled = true; veil.Clear(); } }
        // the sounds of the ways, made of those that are there
        static class Sfx
        {
            public static void Play(string n, float v = 1, float p = 1, Vector3? at = null)
            {
                switch (n)
                {
                    case "wood": n = "block"; v *= .9f; p *= .72f; break; case "glass": n = "ice"; v *= .7f; p *= 1.25f; break; case "drink": n = "gulp"; break; case "clap": n = "parry"; p *= .7f; break; case "steam": n = "whoosh"; p *= .55f; SpireTest.Sfx.Play("fire", v * .4f, .6f); break; case "punch": n = "big"; break; case "horn": n = "toll"; p *= 1.3f; break; case "drum": n = "boom"; v *= .5f; p *= 1.4f; break; case "hawk": n = "whinny"; v *= .22f; p *= 2.6f; break; case "hawkhit": n = "whoosh"; break; case "sing": n = "hum"; break; case "snore": n = "roar"; v *= .35f; p *= .42f; break; case "purr": n = "roar"; v *= .22f; p *= .55f; break;
                    case "sheep": n = "dodge"; v *= .7f; break; case "cough": n = "roar"; v *= .25f; p *= .8f; break; case "whistle": n = "hum"; p *= 2; break; case "wind": n = "whoosh"; p *= .6f; break; case "rain": n = "splash"; v *= .6f; p *= 1.3f; break; case "leaf": case "bloom": n = "heal"; v *= .5f; p *= 1.3f; break;
                }
                SpireTest.Sfx.Play(n, v, p, at);
            }
        }
        public static bool Has(string move) { return move.Length > 3 && move[2] >= '1' && move[2] <= '2' && move[3] == '_'; }
        public static Ev Events(Hero p, string m)
        {
            P = p; E = new Ev(); { var own = new Ev(); if (WarlockWays.Events(p, m, own)) return own; } /* the Warlock's two other ways, the fox and the call of the Paladin come in by their own door. They were looked for in here, not found, and did nothing (31 December) */ var tg = p.target; switch (m.Substring(0, 2)) { case "bl": Blade(m, tg); break; case "sh": Shield(m, tg); break; case "ar": Archer(m, tg); break; case "wz": Wizard(m, tg); break; case "gn": Necro(m, tg); break; case "dn": Dance(m, tg); break; case "hn": Healer(m, tg); break; case "br": Brawl(m, tg); break; case "if": Ironfist(m, tg); break; case "cl": Cleric(m, tg); break; case "dr": Druid(m, tg); break; } return E;
        }
    }
}
