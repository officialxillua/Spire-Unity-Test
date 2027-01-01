// Everything that shines or lies on the ground: cuts, sparks, rings, beams, dust, petals. Two meshes, built anew every frame; the drawing itself is done by the shader Spire/Light.
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace SpireTest
{
    public class Spark { public Vector3 p, v; public float g, t, l, s, drag, grow, turn; public Color c; public bool add; public int kind; }
    public class Glyph { public Hue hue; /* MASTERY */ public float t, l; public Action<float> draw; }   // draw gets 0..1

    // the light a blade leaves: its way through the air, a little of it
    public class Trail
    {
        struct Cut { public Vector3 a, b; public float t, m; } readonly List<Cut> L = new List<Cut>(); public Color c = Color.white; public float seed, life = .34f; public bool heavy; public int element; float crumb, wide_ = 1, stay = 1; /* MASTERY */
        public void Put(Vector3 a, Vector3 b) { wide_ = Hue.Now.W; stay = Hue.Now.T; /* MASTERY */ if (L.Count == 0) seed = UnityEngine.Random.value * 40; float m = L.Count == 0 ? 0 : L[L.Count - 1].m + (b - L[L.Count - 1].b).magnitude; if (L.Count > 0) { var went = b - L[L.Count - 1].b; crumb += went.magnitude; int ink = element == 6 || element == 8 ? 6 : element; Flow.Line(ink, Vector3.Lerp(a, b, ink == 6 ? .85f : .45f), Vector3.Lerp(a, b, 1.04f), went.normalized * (heavy ? 4.2f : 3f), .05f, .9f, (int)(went.magnitude * (heavy ? 260 : 170) * (ink == 6 ? .22f : 1)), c); while (crumb > .30f) { crumb -= .30f; Fx.Crumb(element, Vector3.Lerp(a, b, UnityEngine.Random.Range(.55f, 1.05f)), went.normalized * 2.4f, c); } } L.Add(new Cut { a = a, b = b, m = m }); if (L.Count > 90) L.RemoveAt(0); }
        public void Clear() { L.Clear(); }
        static Vector3 Mid(Vector3 a, Vector3 b, Vector3 c, Vector3 d, float u) { return .5f * (2 * b + (c - a) * u + (2 * a - 5 * b + 4 * c - d) * u * u + (3 * b - a - 3 * c + d) * u * u * u); }
        public void Tick(float dt) { for (int i = 0; i < L.Count; i++) { var q = L[i]; q.t += dt; L[i] = q; } while (L.Count > 0 && L[0].t > life * stay) L.RemoveAt(0); }
        public void Draw()
        {
            int n = L.Count; if (n < 3) return; float len = 0; for (int i = 1; i < n; i++) len += (L[i].b - L[i - 1].b).magnitude; if (len < .5f) return; float s = 0, wide = (heavy ? 1.25f : 1.08f) * (element == 6 ? .50f : element == 8 ? .62f : 1) * wide_, life = this.life * stay /* MASTERY */; Vector3 pa = Vector3.zero, pb = Vector3.zero; float py = 0, pk = 0, since = 0, step = Mathf.Max(.055f, len / 44); bool first = true; Vector3 lb = Vector3.zero;
            for (int i = 0; i + 1 < n; i++) for (int j = 0; j < 4; j++)
            {
                float u = j / 4f; Cut q0 = L[Mathf.Max(0, i - 1)], q1 = L[i], q2 = L[i + 1], q3 = L[Mathf.Min(n - 1, i + 2)]; var a = Mid(q0.a, q1.a, q2.a, q3.a, u); var d = Mid(q0.b - q0.a, q1.b - q1.a, q2.b - q2.a, q3.b - q3.a, u); float r = Mathf.Lerp((q1.b - q1.a).magnitude, (q2.b - q2.a).magnitude, u); d = d.normalized * r; float k = 1 - Mathf.Lerp(q1.t, q2.t, u) / life, old = 1 - k, y = Mathf.Lerp(q1.m, q2.m, u);
                // what the blade has let go drifts outwards, rises and rolls, and is thin at both ends
                float end = Mathf.Min(1, Mathf.Min(i + u, (n - 1 - i - u) * .7f) / 3f + .15f); if (!first) { since = (a + d - lb).magnitude; if (since < step && !(i + 2 >= n && j == 3)) continue; } lb = a + d; var o = d.normalized; var b = a + d * (1.10f + old * .30f); a = b - d * (wide * (.35f + .65f * end) * (1 - old * .25f)); var roll = Vector3.up * ((Mathf.Sin(y * 3.4f + seed) * .16f + .22f) * old); a += roll * .5f; b += roll + o * (Mathf.Sin(y * 5 + seed) * .06f);
                if (!first) Fx.Paint(element, pa, pb, a, b, py, y, c, pk, k, seed); pa = a; pb = b; py = y; pk = k; first = false; s += r;
            }
        }
    }

    public static class Fx
    {
        class Batch
        {
            public readonly List<Vector3> p = new List<Vector3>(); public readonly List<Color> c = new List<Color>(); public readonly List<Vector4> uv = new List<Vector4>(); public readonly List<int> i = new List<int>(); public Mesh m; public GameObject go;
            public Batch(string n, Material mat)
            {
                go = new GameObject(n); m = new Mesh { name = n, indexFormat = IndexFormat.UInt32 }; m.MarkDynamic(); go.AddComponent<MeshFilter>().sharedMesh = m; var r = go.AddComponent<MeshRenderer>(); r.sharedMaterial = mat; r.shadowCastingMode = ShadowCastingMode.Off; r.receiveShadows = false;
            }
            // a and b lie beside each other at the start, d and e at the end: a-b-d-e round about
            public void Quad(Vector3 a, Vector3 b, Vector3 d, Vector3 e, Color ca, Color cb, int kind, float seed = 0, float y0 = 0, float y1 = 1)
            {
                int n = p.Count; p.Add(a); p.Add(b); p.Add(d); p.Add(e); c.Add(ca); c.Add(ca); c.Add(cb); c.Add(cb); uv.Add(new Vector4(0, y0, kind, seed)); uv.Add(new Vector4(1, y0, kind, seed)); uv.Add(new Vector4(1, y1, kind, seed)); uv.Add(new Vector4(0, y1, kind, seed)); i.Add(n); i.Add(n + 1); i.Add(n + 2); i.Add(n); i.Add(n + 2); i.Add(n + 3);
            }
            public void Flush() { m.Clear(); if (p.Count > 0) { m.SetVertices(p); m.SetColors(c); m.SetUVs(0, uv); m.SetTriangles(i, 0); m.bounds = new Bounds(Vector3.zero, Vector3.one * 4000); } p.Clear(); c.Clear(); uv.Clear(); i.Clear(); }
        }
        // bodies: the same, with a direction for every corner
        class Body
        {
            public readonly List<Vector3> p = new List<Vector3>(), n = new List<Vector3>(); public readonly List<Color> c = new List<Color>(); public readonly List<Vector4> uv = new List<Vector4>(); public readonly List<int> i = new List<int>(); public Mesh m; public GameObject go;
            public Body(string name, Material mat) { go = new GameObject(name); m = new Mesh { name = name, indexFormat = IndexFormat.UInt32 }; m.MarkDynamic(); go.AddComponent<MeshFilter>().sharedMesh = m; var r = go.AddComponent<MeshRenderer>(); r.sharedMaterial = mat; r.shadowCastingMode = ShadowCastingMode.Off; r.receiveShadows = false; }
            public void Flush() { m.Clear(); if (p.Count > 0) { m.SetVertices(p); m.SetNormals(n); m.SetColors(c); m.SetUVs(0, uv); m.SetTriangles(i, 0); m.bounds = new Bounds(Vector3.zero, Vector3.one * 4000); } p.Clear(); n.Clear(); c.Clear(); uv.Clear(); i.Clear(); }
        }
        static Body solid;
        // what a sweep looks like when it is cut across: x towards its edge, y its thickness, as shares of its width
        static readonly Vector2[] Wave = { new Vector2(0, 0), new Vector2(.24f, .06f), new Vector2(.50f, .13f), new Vector2(.72f, .25f), new Vector2(.86f, .39f), new Vector2(1.00f, .42f), new Vector2(1.10f, .32f), new Vector2(1.09f, .20f), new Vector2(1.00f, .17f), new Vector2(.95f, .06f), new Vector2(.82f, -.09f), new Vector2(.50f, -.10f), new Vector2(.22f, -.045f) };
        static readonly Vector2[] Lick = { new Vector2(0, 0), new Vector2(.18f, .12f), new Vector2(.42f, .19f), new Vector2(.70f, .13f), new Vector2(.90f, .055f), new Vector2(1.04f, 0), new Vector2(.90f, -.055f), new Vector2(.70f, -.13f), new Vector2(.42f, -.19f), new Vector2(.18f, -.12f) };
        static readonly Vector2[] Rope = { new Vector2(1, 0), new Vector2(.31f, .95f), new Vector2(-.81f, .59f), new Vector2(-.81f, -.59f), new Vector2(.31f, -.95f) };
        static void Loft(Vector2[] S, Vector3 a0, Vector3 b0, Vector3 a1, Vector3 b1, float t0, float t1, float g0, float g1, Vector4 u0, Vector4 u1, Color x, Color y)
        {
            int m = S.Length, k = solid.p.Count; for (int e = 0; e < 2; e++)
            {
                Vector3 a = e == 0 ? a0 : a1, o = (e == 0 ? b0 : b1) - a, al = (a1 + b1 - a0 - b0); var nn = Vector3.Cross(o, al).normalized; float w = o.magnitude, th = w * (e == 0 ? t0 : t1), gr = e == 0 ? g0 : g1; var od = w > 1e-5f ? o / w : Vector3.right; var u = e == 0 ? u0 : u1;
                for (int j = 0; j < m; j++) { var q = S[j]; float X = q.x < .55f ? q.x : .55f + (q.x - .55f) * gr; Vector2 d = S[(j + 1) % m] - S[(j + m - 1) % m]; d.y *= t0; solid.p.Add(a + od * (X * w) + nn * (q.y * th)); solid.n.Add((-od * d.y + nn * d.x).normalized * (S == Rope ? 1 : 1)); solid.c.Add(e == 0 ? x : y); solid.uv.Add(new Vector4(q.x, u.y, u.z, u.w)); }
            }
            for (int j = 0; j < m; j++) { int j2 = (j + 1) % m; solid.i.Add(k + j); solid.i.Add(k + j2); solid.i.Add(k + m + j2); solid.i.Add(k + j); solid.i.Add(k + m + j2); solid.i.Add(k + m + j); }
        }
        // a thin rope from a to b
        static void Cord(Vector3 a, Vector3 b, float ra, float rb, Vector4 u0, Vector4 u1, Color x, Color y)
        {
            var d = (b - a).normalized; var s = Vector3.Cross(d, Mathf.Abs(d.y) > .9f ? Vector3.right : Vector3.up).normalized; var q = Vector3.Cross(s, d); int k = solid.p.Count, m = Rope.Length; for (int e = 0; e < 2; e++) for (int j = 0; j < m; j++) { var n = s * Rope[j].x + q * Rope[j].y; solid.p.Add((e == 0 ? a : b) + n * (e == 0 ? ra : rb)); solid.n.Add(n); solid.c.Add(e == 0 ? x : y); solid.uv.Add(e == 0 ? u0 : u1); }
            for (int j = 0; j < m; j++) { int j2 = (j + 1) % m; solid.i.Add(k + j); solid.i.Add(k + j2); solid.i.Add(k + m + j2); solid.i.Add(k + j); solid.i.Add(k + m + j2); solid.i.Add(k + m + j); }
        }
        // a spike of an element that shoots out of a blow and curls over
        static void Spike(int e, Vector3 p, Vector3 d, Vector3 bend, float len, float r, Color c, float life, float seed)
        {
            c.a = life; const int R = 9; Vector3 a = p; float ra = r * .35f; for (int i = 1; i <= R; i++)
            {
                float t = i / (float)R; var b = p + d * (len * t) + bend * (len * t * t); if (e == 3) b += new Vector3(Noise(seed + i * 3.1f), Noise(seed + i * 5.3f), Noise(seed + i * 7.7f)) * (len * .16f); float rb = i == R ? 0 : r * (e == 0 ? Mathf.Sin(Mathf.Pow(t, .7f) * Mathf.PI) * .8f + .22f * (1 - t) : e == 3 ? .28f * (1 - t) + .05f : Mathf.Pow(1 - t, .8f) * (.75f + .5f * Mathf.Sin(t * 5 + seed)));
                Cord(a, b, ra, rb, new Vector4((t - 1f / R) * .95f, (t - 1f / R) * len * 1.4f, e, seed), new Vector4(t * .95f, t * len * 1.4f, e, seed), c, c); a = b; ra = rb;
            }
        }
        static float Noise(float x) { return Mathf.PerlinNoise(x, 3.3f + Mathf.Floor(Fight.T * 16) * 1.7f) * 2 - 1; }
        class Shine { public Vector3 p; public float r, t, l; public Color c; } class Ghost { public Mesh m; public Matrix4x4 at; public float t, l; public Color c; }
        static Batch add, over, floorAdd, floorOver; static readonly List<Spark> sparks = new List<Spark>(); static readonly List<Glyph> glyphs = new List<Glyph>(); static readonly List<Shine> shines = new List<Shine>(); static readonly List<Ghost> ghosts = new List<Ghost>(); static Vector3 right = Vector3.right, up = Vector3.up, look = Vector3.forward, eye; static readonly Vector4[] LP = new Vector4[8], LC = new Vector4[8]; static MaterialPropertyBlock gb;
        public static readonly List<Trail> Trails = new List<Trail>();
        public static readonly Color White = new Color(1, .97f, .88f), Gold = new Color(1, .72f, .3f), Teal = new Color(.35f, 1, .88f), Fire = new Color(1, .45f, .2f), Ice = new Color(.55f, .85f, 1), Hex = new Color(.95f, .3f, .7f), Soul = new Color(.45f, 1, .6f), Leaf = new Color(.6f, .95f, .4f), Bone = new Color(.95f, .9f, .75f), Void = new Color(.6f, .4f, 1);
        static readonly Color silk = new Color(1, .5f, .6f); public static Color Silk { get { return Crimson.On ? Crimson.Blood : silk; } } // the first way of the Blade Dancer is black and red (Crimson.cs)
        // every class cuts in its own colour
        public static Color Of(string cls) { switch (cls) { case "blade": return new Color(.30f, .66f, 1); case "shield": return new Color(1, .70f, .22f); case "archer": return new Color(.30f, .85f, .55f); case "wizard": return new Color(.62f, .50f, 1); case "warlock": return new Color(.92f, .26f, .72f); case "necro": return new Color(.20f, .95f, .50f); case "dance": return new Color(1, .30f, .44f); case "healer": return new Color(.55f, .95f, .72f); case "brawl": return new Color(1, .55f, .16f); case "ironfist": return new Color(1, .40f, .16f); case "cleric": return new Color(.56f, .76f, 1); default: return new Color(.68f, .88f, .32f); } }

        public static void Init() { Flow.Init(); sparks.Clear(); glyphs.Clear(); shines.Clear(); Trails.Clear(); foreach (var g in ghosts) if (g.m) UnityEngine.Object.Destroy(g.m); ghosts.Clear(); if (add != null && add.go) return; solid = new Body("fx bodies", Mats.Get("SpireSolid")); over = new Batch("fx over", Mats.Over); add = new Batch("fx add", Mats.Add); floorOver = new Batch("fx floor over", OnFloor(Mats.Over, 2900)); floorAdd = new Batch("fx floor add", OnFloor(Mats.Add, 2901)); }
        public static void Clear() { Flow.Clear(); sparks.Clear(); glyphs.Clear(); shines.Clear(); foreach (var t in Trails) t.Clear(); }
        public static int Count { get { return sparks.Count + glyphs.Count; } }

        // ---- single strokes ----
        /// one soft cloud of dust, for a single picture
        public static void Smoke(Vector3 p, float s, Color c, float a, float turn) { Vector3 r = right * s, u = up * s; c.a = a; over.Quad(p - r - u, p + r - u, p + r + u, p - r + u, c, c, 4, turn); }
        public static void Dot(Vector3 p, float s, Color c, float a, bool lit = true) { if (TroupeInk.Mute) return; s *= Hue.Now.Z; a *= Hue.Now.A; /* MASTERY */ Vector3 r = right * s, u = up * s; c.a = a; (lit ? add : over).Quad(p - r - u, p + r - u, p + r + u, p - r + u, c, c, 0); }
        public static void Star(Vector3 p, float s, float spin, Color c, float a) { if (TroupeInk.Mute) return; s *= Hue.Now.Z; /* MASTERY */ float x = Mathf.Cos(spin), y = Mathf.Sin(spin); Vector3 r = (right * x + up * y) * s, u = (up * x - right * y) * s; c.a = a; over.Quad(p - r - u, p + r - u, p + r + u, p - r + u, c, c, 3); }
        static Vector3 Side(Vector3 a, Vector3 b) { var s = Vector3.Cross(b - a, (a + b) * .5f - eye); return s.sqrMagnitude > 1e-9f ? s.normalized : right; }
        public static void Strip(Vector3 a, Vector3 b, float wa, float wb, Color c, float aa, float ab, bool lit = true) { if (TroupeInk.Mute) return; if (wa == .3f && wb == .2f && Crimson.Mine(c)) return; /* the pillars of Mirage trio: images stand there instead */ wa *= Hue.Now.W; wb *= Hue.Now.W; /* MASTERY */ var s = Side(a, b); Color x = c, y = c; x.a = aa; y.a = ab; (lit ? add : over).Quad(a - s * wa, a + s * wa, b + s * wb, b - s * wb, x, y, lit ? 6 : 1); }
        // a streak that covers what is behind it
        public static void Needle(Vector3 a, Vector3 b, float wa, float wb, Color c, float al) { if (TroupeInk.Mute) return; wa *= Hue.Now.W; wb *= Hue.Now.W; /* MASTERY */ var s = Side(a, b); c.a = al; over.Quad(a - s * wa, a + s * wa, b + s * wb, b - s * wb, c, c, 6); }
        // ---- what lies on the ground ----
        // the same paint, drawn a hand's breadth nearer to the eye, so that paving, edges and grass do not cut through it
        static Material OnFloor(Material m, int queue) { var q = new Material(m); q.SetFloat("_Near", .30f); q.renderQueue = queue; return q; }
        // heights of the ground, remembered: a ring asks for hundreds of them in every picture
        struct Spotted { public int x, z, day; public float y; } static readonly Spotted[] known = new Spotted[8192]; static int day = 1; static bool wasWild, wasCave; const float Cell = .5f;
        static float Known(int x, int z) { int k = (x * 73856093 ^ z * 19349663) & 8191; var q = known[k]; if (q.day == day && q.x == x && q.z == z) return q.y; q.x = x; q.z = z; q.day = day; q.y = Wild.Y(x * Cell, z * Cell); known[k] = q; return q.y; }
        static float Under(float x, float z) { float u = x / Cell, v = z / Cell; int i = Mathf.FloorToInt(u), j = Mathf.FloorToInt(v); u -= i; v -= j; return Mathf.Lerp(Mathf.Lerp(Known(i, j), Known(i + 1, j), u), Mathf.Lerp(Known(i, j + 1), Known(i + 1, j + 1), u), v); }
        // how far a mark lies above the ground under its middle; NaN: it does not lie on the ground at all (in the air, on water, on another storey)
        static float Lie(Vector3 at) { if (wasWild != Wild.On || wasCave != Cave.On) { wasWild = Wild.On; wasCave = Cave.On; day++; } if (Afloat.On) return float.NaN; float h = at.y - Wild.Y(at.x, at.z); return h > -.25f && h < .55f ? Mathf.Max(h, .04f) : float.NaN; }
        // a corner of a mark, laid on the ground. Where the ground breaks off it stays at the height of its middle
        static Vector3 Lay(Vector3 p, float lie, float mid) { if (float.IsNaN(lie)) return p; float y = Under(p.x, p.z) + lie; if (y > mid + 1.6f || y < mid - 1.6f) return p; p.y = y; return p; }
        public static void Flat(Vector3 a, Vector3 b, float w, Color c, float aa, float ab, bool lit = true)
        { if (TroupeInk.Mute) return;
            var d = (b - a).normalized; var s = new Vector3(d.z, 0, -d.x) * w; float lie = Lie(a); var q = float.IsNaN(lie) ? (lit ? add : over) : lit ? floorAdd : floorOver; float l = (b - a).magnitude; Color x = c, y = c; x.a = aa; y.a = ab; if (float.IsNaN(lie)) { q.Quad(a - s, a + s, b + s, b - s, x, y, 1); return; }
            int n = Mathf.Clamp(Mathf.CeilToInt(l / .8f), 1, 24); float mid = a.y; Vector3 p0 = Lay(a - s, lie, mid), p1 = Lay(a + s, lie, mid); for (int i = 1; i <= n; i++) { var m = Vector3.Lerp(a, b, (float)i / n); m.y = mid; Vector3 q0 = Lay(m - s, lie, mid), q1 = Lay(m + s, lie, mid); mid = (q0.y + q1.y) * .5f; q.Quad(p0, p1, q1, q0, Color.Lerp(x, y, (i - 1f) / n), Color.Lerp(x, y, (float)i / n), 1); p0 = q0; p1 = q1; }
        }
        public static void Cut(Vector3 a0, Vector3 b0, Vector3 a1, Vector3 b1, float y0, float y1, Color c, float k0, float k1, float seed) { Color x = c, y = c; x.a = Mathf.Clamp01(k0 * 1.15f); y.a = Mathf.Clamp01(k1 * 1.15f); over.Quad(a0, b0, b1, a1, x, y, 2, seed, y0, y1); x.a *= .16f; y.a *= .16f; add.Quad(a0, b0, b1, a1, x, y, 1); }
        // a piece of an element between two places of its way: water 0, fire 1, wind 2, lightning 3, ghost fire 4
        // Otto 4/04: the small formulas in here were made as objects anew for every piece of every trail in every picture (up to 13 for one piece of wind). Written as helpers of the method they cost nothing; the numbers are the same
        public static void Paint(int e, Vector3 a0, Vector3 b0, Vector3 a1, Vector3 b1, float y0, float y1, Color c, float k0, float k1, float seed)
        {
            Color x = c, y = c; x.a = Mathf.Clamp01(k0); y.a = Mathf.Clamp01(k1); float T = Fight.T; Vector4 u0 = new Vector4(0, y0, e, seed), u1 = new Vector4(0, y1, e, seed); if (solid.p.Count > 90000) return;
            if (e == 0) { float g(float v) { return .92f + .34f * Mathf.Abs(Mathf.Sin(v * 3.4f - T * 5 + seed)) * Mathf.PerlinNoise(v * 1.3f, seed) + .10f * Mathf.Sin(v * 9 + seed); } Loft(Wave, a0, b0, a1, b1, .55f + .35f * k0, .55f + .35f * k1, g(y0), g(y1), u0, u1, x, y); }
            else if (e == Crimson.Element) { float th = Crimson.Style == 1 ? .34f : Crimson.Style == 2 ? .19f : .13f, tk = Crimson.Style == 1 ? .30f : Crimson.Style == 2 ? .16f : .12f; float g(float v) { return .78f + .75f * Mathf.Pow(Mathf.PerlinNoise(v * 1.9f + seed, seed + T * .7f), 2); } Loft(Lick, a0, b0, a1, b1, th + tk * k0, th + tk * k1, g(y0), g(y1), u0, u1, x, y); float aa = Crimson.Style == 1 ? .15f : Crimson.Style == 2 ? .10f : .08f; x.a *= aa; y.a *= aa; add.Quad(a0, b0, b1, a1, x, y, 1); }
            else if (e == 1 || e == 4) { float g(float v) { return .62f + 1.35f * Mathf.Pow(Mathf.PerlinNoise(v * 2.6f + T * 2.4f + seed, seed + T * 1.1f), 1.5f); } Loft(Lick, a0, b0, a1, b1, .55f + .45f * k0, .55f + .45f * k1, g(y0), g(y1), u0, u1, x, y); x.a *= .10f; y.a *= .10f; add.Quad(a0, b0, b1, a1, x, y, 1); }
            else if (e == 2)
            {
                Vector3 n0 = Vector3.Cross(b0 - a0, a1 - a0 + b1 - b0).normalized; for (int j = 0; j < 4; j++) { float q = .34f + j * .215f, w = (b0 - a0).magnitude; float f(float v) { return q + .10f * Mathf.Sin(v * 2.1f + j * 2 + seed); } float z(float v) { return .10f * w * Mathf.Sin(v * 2.7f - T * 3 + j * 1.9f + seed); } float rr(float v) { return w * (.012f + .030f * Mathf.PerlinNoise(v * 1.1f + j * 7, seed)) * (.4f + .6f * j / 3); } u0.x = q; u1.x = q; Cord(Vector3.LerpUnclamped(a0, b0, f(y0)) + n0 * z(y0), Vector3.LerpUnclamped(a1, b1, f(y1)) + n0 * z(y1), rr(y0) * k0, rr(y1) * k1, u0, u1, x, y); }
            }
            else
            {
                Vector3 n0 = Vector3.Cross(b0 - a0, a1 - a0 + b1 - b0).normalized; float w = (b0 - a0).magnitude; for (int j = 0; j < 3; j++) { float q = .30f + j * .32f; float f(float v) { return q + .20f * Noise(v * 4 + j * 9 + seed); } float z(float v) { return .16f * w * Noise(v * 3.3f + j * 5 + seed + 40); } u0.x = q; u1.x = q; float th = w * (j == 2 ? .030f : .018f); Cord(Vector3.LerpUnclamped(a0, b0, f(y0)) + n0 * z(y0), Vector3.LerpUnclamped(a1, b1, f(y1)) + n0 * z(y1), th * k0, th * k1, u0, u1, x, y); } x.a *= .14f; y.a *= .14f; add.Quad(a0, b0, b1, a1, x, y, 1);
            }
        }
        public static int ElementOf(string cls) { switch (cls) { case "blade": case "brawl": return 0; case "shield": case "dance": case "ironfist": return 1; case "archer": case "healer": case "druid": return 2; case "wizard": return 1; /* his plain magic burns; lightning belongs to the spells that throw it */ case "cleric": return 3; default: return 4; } }
        // the element a colour stands for. The hero's own colour is always his own element
        public static readonly List<KeyValuePair<Color, int>> Kinds = new List<KeyValuePair<Color, int>>(); // colours that stand for something else than their hue says
        public static int ElementOf(Color c)
        {
            if (Crimson.Mine(c)) return Crimson.Element; foreach (var q in Kinds) if (q.Key == c) return q.Value; var P = Fight.P; if (P != null && Mathf.Abs(P.col.r - c.r) + Mathf.Abs(P.col.g - c.g) + Mathf.Abs(P.col.b - c.b) < .08f) return P.element; float h, s, v; Color.RGBToHSV(c, out h, out s, out v); h *= 360; return s < .22f ? 2 : h < 62 || h > 335 ? 1 : h < 175 ? 2 : h < 238 ? 0 : h < 275 ? 3 : 4;
        }
        // what comes off an element
        public static void Crumb(int e, Vector3 at, Vector3 v, Color c)
        { if (TroupeInk.Mute) return;
            if (e == Crimson.Element) { Crimson.Crumb(at, v); return; } if (sparks.Count > 1500 || Hue.N(1) < 1 /* MASTERY */) return; var r = UnityEngine.Random.insideUnitSphere; var s = new Spark { p = at, v = v + r * 1.6f, l = UnityEngine.Random.Range(.35f, .7f), c = c, turn = UnityEngine.Random.value * 30 };
            switch (e) { case 0: s.g = 9; s.v += Vector3.up * 1.6f; s.s = UnityEngine.Random.Range(.025f, .060f); s.kind = 8; if (UnityEngine.Random.value < .4f) s.c = Color.Lerp(c, Color.white, .7f); break; case 1: s.g = -5; s.drag = 2; s.s = UnityEngine.Random.Range(.03f, .055f); s.kind = 8; s.c = Color.Lerp(c, new Color(1, .85f, .4f), UnityEngine.Random.value * .7f); s.grow = -.7f; break; case 2: s.g = .8f; s.drag = 1.4f; s.l *= 2; s.s = UnityEngine.Random.Range(.045f, .075f); s.kind = 7; break; case 3: s.g = 2; s.drag = 5; s.v *= 2.4f; s.l *= .5f; s.s = .06f; s.kind = 6; s.add = true; break; default: s.g = -3.5f; s.drag = 2.5f; s.s = UnityEngine.Random.Range(.035f, .065f); s.kind = 8; s.c = UnityEngine.Random.value < .5f ? c : c * .25f; s.grow = -.6f; break; } sparks.Add(s);
        }
        // a splash of an element: spikes thrown out from a blow, away from the eye's line so that all of them show
        public static void Splash(Vector3 p, float s, Color c, int e, float life, float seed)
        { if (TroupeInk.Mute) return;
            float k = 1 - life, grow = 1 - Mathf.Pow(1 - Mathf.Clamp01(k * 1.7f + .22f), 3); int n = s > 1 ? 13 : 8; s *= Hue.Now.Z; /* MASTERY */ for (int i = 0; i < n; i++) { float g = (i + .7f * Mathf.PerlinNoise(i * 3.7f, seed)) / n * 6.283f, l = s * (.55f + .75f * Mathf.PerlinNoise(i * 1.9f + 4, seed)) * grow, z = Mathf.PerlinNoise(i * 2.3f, seed + 9) - .5f; var d = (right * Mathf.Cos(g) + up * Mathf.Sin(g) - look * z * 1.3f).normalized; var side = Vector3.Cross(d, look); Spike(e, p + d * (l * .9f * Mathf.Clamp01(k * 1.5f - .25f)), d, (e == 0 ? Vector3.down * .55f : e == 1 || e == 4 ? Vector3.up * .45f : Vector3.zero) + side * (z * .9f), l * (1 - k * .35f), s * (e == 0 ? .070f : .085f) * (.6f + .8f * Mathf.PerlinNoise(i * 4.1f, seed + 3)) * (1 - k * .5f), c, life, seed); }
        }
        // a ring on the ground (or a piece of one), from r0 to r1
        public static void Ring(Vector3 at, float r0, float r1, Color c, float in_, float out_, bool lit = true, float from = 0, float arc = Mathf.PI * 2)
        { if (TroupeInk.Mute) return;
            r0 = Mathf.Max(0, r0); int n = Mathf.Clamp((int)(arc * Mathf.Sqrt(r1) * 6), 6, 72); Color a = c, b = c; a.a = in_; b.a = out_; float lie = Lie(at); var q = float.IsNaN(lie) ? (lit ? add : over) : lit ? floorAdd : floorOver; Vector3 u = new Vector3(Mathf.Sin(from), 0, Mathf.Cos(from));
            int m = float.IsNaN(lie) ? 1 : Mathf.Clamp(Mathf.CeilToInt((r1 - r0) / .8f), 1, 8);
            for (int i = 0; i < n; i++)
            {
                float h = from + arc * (i + 1) / n; var v = new Vector3(Mathf.Sin(h), 0, Mathf.Cos(h)); Vector3 p0 = Lay(at + u * r0, lie, at.y), p1 = Lay(at + v * r0, lie, at.y);
                for (int j = 1; j <= m; j++) { float k0 = (j - 1f) / m, k1 = (float)j / m, w = Mathf.Lerp(r0, r1, k1); Vector3 q0 = Lay(at + u * w, lie, at.y), q1 = Lay(at + v * w, lie, at.y); q.Quad(p0, p1, q1, q0, Color.Lerp(a, b, k0), Color.Lerp(a, b, k1), 1); p0 = q0; p1 = q1; }
                u = v;
            }
        }
        // a ring whose inside is torn: what a heavy blow drives over the ground
        public static void Torn(Vector3 at, float r0, float r1, Color c, float life, float seed, float lift = 0)
        { if (TroupeInk.Mute) return;
            int e = ElementOf(c), n = Mathf.Clamp((int)(Mathf.Sqrt(r1) * 24), 20, 60); r0 = Mathf.Max(r0, r1 - 1.5f); float lie = Lie(at); Vector3 u = Vector3.forward; float m = 0; for (int i = 0; i < n; i++) { float h = -Mathf.PI * 2 * (i + 1) / n; var v = new Vector3(Mathf.Sin(h), 0, Mathf.Cos(h)); float m1 = m + Mathf.PI * 2 * r1 / n; Paint(e, Lay(at + u * r0, lie, at.y), Lay(at + u * r1, lie, at.y) + Vector3.up * lift, Lay(at + v * r0, lie, at.y), Lay(at + v * r1, lie, at.y) + Vector3.up * lift, m, m1, c, life, life, seed); u = v; m = m1; }
        }
        // a blade's sweep standing in the air: tail to head
        public static void Arc(Vector3 at, float yaw, float r, float arc, float tilt, Color c, float a, float lead, float seed = 3, float thick = .46f)
        { if (TroupeInk.Mute) return;
            thick *= Hue.Now.W; // MASTERY: broader inwards; its outer edge stays where it strikes
            int e = ElementOf(c); var q = Quaternion.Euler(0, yaw * Mathf.Rad2Deg, tilt * Mathf.Rad2Deg); float s = tilt >= 0 ? 1 : -1; int n = 26; Vector3 pa = Vector3.zero, pb = Vector3.zero; float py = 0;
            for (int i = 0; i <= n; i++) { float y = i / (float)n, g = (y * lead - .5f) * arc * s, w = thick * Mathf.Sin(Mathf.Clamp01(y * .92f + .06f) * Mathf.PI); var d = q * new Vector3(Mathf.Sin(g), 0, Mathf.Cos(g)); float wave = Mathf.Sin(y * 9 + seed) * .05f + Mathf.Sin(y * 17 + seed * 2) * .025f; Vector3 lift = q * Vector3.up * (r * wave * 1.4f), x = at + d * r * (1 - w * 1.25f) + lift * .4f, z = at + d * r * (1.04f + wave) + lift; float m = y * arc * r; if (i > 0) Paint(e, pa, pb, x, z, py, m, c, a, a, seed); pa = x; pb = z; py = m; }
        }

        // ---- things that last a moment ----
        public static void Light(Vector3 p, float r, Color c, float l = .25f, float power = 1.4f) { if (TroupeInk.Mute) return; if (shines.Count > 16) shines.RemoveAt(0); shines.Add(new Shine { p = p, r = r, l = l, c = c * (power * Hue.Now.L /* MASTERY */) }); }
        public static void Add(float life, Action<float> draw) { if (TroupeInk.Mute) return; glyphs.Add(new Glyph { l = life, draw = draw, hue = Hue.Now /* MASTERY */ }); }
        static float Out(float k) { return 1 - Mathf.Pow(1 - k, 3); }
        public static void Shock(Vector3 at, float r, Color c, float l = .45f)
        {
            if (Hue.Now.step > 2) Grades.More(at, r); // MASTERY
            if (Crimson.Mine(c)) { Crimson.Shock(at, r, l); return; } if (UmbraInk.Mine(c)) { UmbraInk.Shock(at, r, l); return; } if (GraceInk.Mine(c)) { GraceInk.Shock(at, r, l); return; } if (!Wild.On && !Cave.On) at.y = Mathf.Max(at.y, .08f); float seed = UnityEngine.Random.value * 50; Light(at + Vector3.up * .8f, r * 1.5f, c, l); Add(l * 1.15f, k => { float e = Out(k), R = r * e; Torn(at, R * .45f, R, c, 1 - k * k, seed, .22f * r * .3f * (1 - k)); Ring(at, 0, R * .8f, c, 0, (1 - k) * .16f); });
            { int e = ElementOf(c); Flow.Ring(e, at, r * .30f, r * 2.6f, r * 1.1f, (int)(r * r * 42 + 120), c, 1.15f); Flow.Ring(e, at, r * .12f, r * .9f, r * 2.4f, (int)(r * 60), c, 1.3f, 1.2f); Flow.Blast(at, r * 1.6f, 34 * Mathf.Sqrt(r), r > 3 ? 10 : 0); if (r > 2.4f) { var G = Game.Now == Mode.Spire ? Fight.FloorCol : new Color(.8f, .72f, .6f); Flow.Stones(at, r * .3f, r * 1.7f, (int)(r * 16), Color.Lerp(new Color(.55f, .50f, .52f), G, .25f)); Flow.Smoke(at, r * .35f, r * 1.1f, (int)(r * 14), new Color(.96f, .92f, .88f)); } }
            if (r > 3) { int m_ = Hue.N(12); /* MASTERY */ for (int i = 0; i < m_; i++) { float a = UnityEngine.Random.value * 6.28f, w = UnityEngine.Random.Range(.7f, 1f) * r * 2.4f; sparks.Add(new Spark { p = at + new Vector3(Mathf.Sin(a), .1f, Mathf.Cos(a)) * r * .25f, v = new Vector3(Mathf.Sin(a) * w, UnityEngine.Random.Range(1f, 5f), Mathf.Cos(a) * w), g = 13, l = .55f, s = .085f, c = c, add = true, drag = 2.4f, kind = 6 }); } Dust(at, 7, r * 1.3f); }
        }
        public static void Flash(Vector3 at, float s, Color c) { float z = UnityEngine.Random.value * 1.5f; Light(at, 2.5f + s * 1.6f, c, .16f, 1.1f); Add(.15f, k => { Star(at, s * 1.35f * (1 - k * .35f), z + k * .3f, c, 1 - k * .7f); Dot(at, s * .8f * (1 - k), c, .7f * (1 - k)); }); }
        public static void Sweep(Vector3 at, float yaw, float r, float arc, float tilt, Color c, float l = .22f) { if (Hue.Now.step > 2) Grades.More(at, yaw, r, arc, tilt); /* MASTERY */ if (Crimson.Mine(c) || c == Ice && Crimson.On && Fight.P.evadeT > Fight.T) { Crimson.Sweep(at, yaw, r, arc, tilt, l); return; } if (UmbraInk.Mine(c)) { UmbraInk.Sweep(at, yaw, r, arc, tilt, l); return; } if (GraceInk.Mine(c)) { GraceInk.Sweep(at, yaw, r, arc, tilt, l); return; } float seed = UnityEngine.Random.value * 40; Light(at + new Vector3(Mathf.Sin(yaw), 0, Mathf.Cos(yaw)) * r * .6f, r * 1.3f, c, l, .8f); int e = ElementOf(c); Flow.Arc(e, at, yaw, r, arc, Mathf.Sin(tilt) , 2.2f, tilt >= 0 ? 5.5f : -5.5f, (int)(r * arc * 60), c); for (int i = 0; i < 12; i++) { float g = yaw + (i / 11f - .5f) * arc; var d = new Vector3(Mathf.Sin(g), 0, Mathf.Cos(g)); Crumb(e, at + d * r * UnityEngine.Random.Range(.8f, 1.05f), d * 1.6f, c); } Add(l * 1.7f, k => Arc(at, yaw, r * (1 + .05f * k), arc, tilt, c, k < .3f ? 1 : 1 - (k - .3f) / .7f, Mathf.Min(1, k * 4.5f + .25f), seed)); }
        public static void Pillar(Vector3 at, float r, Color c, float l = .6f)
        {
            if (Hue.Now.step > 2) Grades.More(at, r * 1.4f); /* MASTERY */ if (GraceInk.Mine(c)) { GraceInk.Pillar(at, r, l); return; }
            Light(at + Vector3.up, r * 5, c, l, 1.6f); { int e = ElementOf(c); Flow.Line(e, at, at + Vector3.up * 3, Vector3.up * 7, r * .8f, 1.4f, (int)(420 * r), c, 1.2f, 1.2f); Flow.Blast(at + Vector3.up * 1.2f, r * 3.2f, 0, 38, .5f, Vector3.up * 14); } float seed = UnityEngine.Random.value * 50; Add(l, k => { float a = (1 - k), w = r * (k < .12f ? k / .12f : 1 - (k - .12f) * .8f); Strip(at, at + Vector3.up * 11, w, w * .75f, c, a * .75f, 0); Needle(at, at + Vector3.up * 11, w * .42f, w * .2f, Color.Lerp(c, White, .35f), a); { int pe = ElementOf(c); float top = Mathf.Min(1, k * 3.2f) * 5.2f; for (int q = 0; q < 2; q++) { Vector3 pa = Vector3.zero, pb = Vector3.zero; float py = 0; for (int i = 0; i <= 26; i++) { float y = i / 26f, g = y * 7.5f + q * Mathf.PI + k * 7 + seed, R = r * (1.05f - .45f * y) * (1 + k * .3f); var d = new Vector3(Mathf.Sin(g), 0, Mathf.Cos(g)); var b = at + d * R + Vector3.up * (y * top); var o = at + d * R * .45f + Vector3.up * (y * top + r * .15f); float yy = y * (top + 7 * r); if (i > 0) Paint(pe, pa, pb, o, b, py, yy, c, a * Mathf.Clamp01((1.08f - y) * 4), a * Mathf.Clamp01((1.04f - y) * 4), seed + q * 9); pa = o; pb = b; py = yy; } } } foreach (int s in new[] { -1, 1 }) Strip(at + right * s * r * (1 + k * .5f), at + right * s * r * (.7f + k * .4f) + Vector3.up * 8, .05f, .02f, c, a, 0); Torn(at + Vector3.up * .08f, r * .5f, r * (1.2f + 1.3f * Out(k)), c, a, seed); });
            int m_ = Hue.N(12); /* MASTERY */ for (int i = 0; i < m_; i++) { float a = UnityEngine.Random.value * 6.28f; sparks.Add(new Spark { p = at + new Vector3(Mathf.Sin(a), .1f, Mathf.Cos(a)) * r, v = Vector3.up * UnityEngine.Random.Range(3f, 9f), g = -2, l = l * UnityEngine.Random.Range(.8f, 1.5f), s = .06f, c = c, add = true, drag = 1.2f, kind = 6 }); }
        }
        public static void Beam(Func<Vector3> a, Func<Vector3> b, Color c, float l, float w = .09f) { if (Crimson.Mine(c)) { Crimson.Ribbon(a, b, l); return; } if (UmbraInk.Mine(c)) { UmbraInk.Beam(a, b, l); return; } if (GraceInk.Mine(c)) { GraceInk.Beam(a, b, l, w); return; } Light(b(), 4, c, l); Add(l, k => { Vector3 p = a(), q = b(); Strip(p, q, w * 2.4f, w * 2.4f, c, .5f * (1 - k), .5f * (1 - k)); Needle(p, q, w * (1 - k * .6f), w * (1 - k * .6f), c, 1 - k); Dot(q, w * 6 * (1 - k), c, .8f * (1 - k)); }); }
        public static void Bolt(Vector3 a, Vector3 b, Color c)
        { if (TroupeInk.Zap(a, b)) return; if (TroupeInk.Mute) return;
            var P = new Vector3[10]; for (int i = 0; i < 10; i++) P[i] = Vector3.Lerp(a, b, i / 9f) + (i > 0 && i < 9 ? UnityEngine.Random.insideUnitSphere * .34f : Vector3.zero); Light(b, 5, c, .22f, 2); for (int i = 0; i < 9; i++) Flow.Line(3, P[i], P[i + 1], Vector3.zero, .05f, 3.5f, 26, c); Flow.Puff(3, b, Vector3.up * 2, .15f, 9, 140, c, 1.2f);
            Add(.26f, k => { float w = 1 - k; for (int i = 0; i < 9; i++) { Strip(P[i], P[i + 1], .26f * w, .26f * w, c, .6f * w, .6f * w); Needle(P[i], P[i + 1], .065f * w, .065f * w, c, 1); } Star(b, 1.1f * w, k * 2, c, w); });
        }
        // the mark of a hit: a cross of needles along the blow, streaks thrown on, a thin ring for a heavy one
        public static void Hit(Vector3 at, float yaw, bool big, Color c)
        { if (TroupeInk.Mine(c)) { TroupeInk.Hit(at, yaw, big); return; }
            if (Crimson.Mine(c)) { Crimson.Hit(at, yaw, big); return; } if (WarlockLook.Soft(at, big)) return; if (UmbraInk.Mine(c)) { UmbraInk.Hit(at, yaw, big); return; } if (GraceInk.Mine(c)) { GraceInk.Hit(at, yaw, big); return; } float an = UnityEngine.Random.Range(-.6f, .6f), S = big ? 1.55f : .95f; Light(at, big ? 6 : 3.4f, c, big ? .28f : .16f, big ? 2 : 1.2f); Vector3 f = new Vector3(Mathf.Sin(yaw), 0, Mathf.Cos(yaw)); int n = big ? 9 : 4, el = ElementOf(c); float seed = UnityEngine.Random.value * 40; Flow.Puff(el, at, f * (big ? 7f : 4.5f) + Vector3.up * (big ? 1.6f : .8f), .12f, big ? 6.5f : 3.4f, big ? 420 : 130, c, big ? 1.2f : 1); Flow.Puff(el == 3 ? 1 : el, at, f * 6, .05f, 8, big ? 60 : 22, White, .8f, .8f); if (big) Flow.Blast(at, 2.4f, 40, 0, .12f, f * 30); for (int i = 0; i < (big ? 12 : 6); i++) Crumb(el, at, (f + UnityEngine.Random.insideUnitSphere * .9f + Vector3.up * .4f) * UnityEngine.Random.Range(2.5f, big ? 8f : 5f), c); Add(big ? .42f : .28f, k => { var E = eye - at; Splash(at + E.normalized * Mathf.Min(.5f, E.magnitude * .3f), S * 1.15f, c, el, 1 - k, seed); });
            Add(big ? .26f : .17f, k => { var E = eye - at; var p = at + E.normalized * Mathf.Min(.45f, E.magnitude * .3f); float th = Mathf.Pow(1 - k, 1.1f), z = S * (k < .15f ? .75f + k * 2.6f : 1.12f - k * .1f); for (int j = 0; j < 4; j++) { float g = an + j * Mathf.PI / 2, l = z * (j % 2 == 0 ? .85f : .35f); var d = right * Mathf.Cos(g) + up * Mathf.Sin(g); Needle(p, p + d * l, .13f * S * th, .004f, c, 1); } Dot(p, z * .7f, c, .55f * th); if (big) { float R = S * (.4f + 1.05f * Out(k)); int m = 26; for (int j = 0; j < m; j++) { float g = j * 6.283f / m, h = (j + 1) * 6.283f / m; Vector3 u = right * Mathf.Cos(g) + up * Mathf.Sin(g), v = right * Mathf.Cos(h) + up * Mathf.Sin(h); var q = c; q.a = th; over.Quad(p + u * (R - .05f * S * th), p + u * R, p + v * R, p + v * (R - .05f * S * th), q, q, 1); } } });
            n = Hue.N(n); /* MASTERY */ for (int i = 0; i < n && sparks.Count < 1600; i++) { var d = (f + UnityEngine.Random.insideUnitSphere * .85f + Vector3.up * .2f).normalized; sparks.Add(new Spark { p = at, v = d * UnityEngine.Random.Range(6f, big ? 19f : 12f), g = 10, l = UnityEngine.Random.Range(.16f, .42f), s = big ? .085f : .06f, c = i % 3 == 0 ? White : c, add = true, drag = 4.5f, kind = 6 }); }
        }
        public static void Burst(Vector3 at, int n, Color c, float v = 6, float g = 5, float l = .6f, float s = .07f, bool lit = true, float spread = 1)
        { if (TroupeInk.Mute) return;
            if (Crimson.Mine(c)) { Crimson.Burst(at, n, v, l); return; } if (UmbraInk.Mine(c)) { UmbraInk.Burst(at, n, v, l); return; } if (GraceInk.Mine(c)) { GraceInk.Burst(at, Hue.N(n), v, l); return; } if (n > 7) Light(at, 3.2f, c, .3f, .8f); Flow.Puff(ElementOf(c), at, Vector3.up * v * .25f, .15f, v * .75f, n * 9, c, 1, Mathf.Clamp(l * 1.5f, .5f, 2)); n = Hue.N(n); /* MASTERY */ for (int i = 0; i < n && sparks.Count < 1600; i++) { var d = UnityEngine.Random.onUnitSphere; d.y = Mathf.Abs(d.y) * spread + .1f; bool streak = lit && v > 3 && i % 3 > 0; sparks.Add(new Spark { p = at, v = d * v * UnityEngine.Random.Range(.4f, 1), g = g, l = l * UnityEngine.Random.Range(.6f, 1.1f), s = s * UnityEngine.Random.Range(.6f, 1.3f) * (streak ? .9f : i % 5 == 0 ? 2.6f : 1.2f), c = c, add = lit, drag = 1.5f, kind = streak ? 6 : i % 5 == 0 ? 3 : 0, turn = UnityEngine.Random.value * 6 }); }
        }
        public static void Toward(Vector3 at, float yaw, int n, Color c, float v = 10, float l = .35f) { if (TroupeInk.Mute) return; n = Hue.N(n); /* MASTERY */ for (int i = 0; i < n && sparks.Count < 1600; i++) { float a = yaw + UnityEngine.Random.Range(-.55f, .55f), w = v * UnityEngine.Random.Range(.4f, 1.1f); sparks.Add(new Spark { p = at, v = new Vector3(Mathf.Sin(a) * w, UnityEngine.Random.Range(-1f, 4f), Mathf.Cos(a) * w), g = 9, l = l * UnityEngine.Random.Range(.6f, 1.2f), s = .07f, c = c, add = true, drag = 2.6f, kind = 6 }); } }
        public static void Dust(Vector3 at, int n = 6, float v = 3, float k = 1) { if (TroupeInk.Mute) return; for (int i = 0; i < n && sparks.Count < 1600; i++) { float a = UnityEngine.Random.value * 6.28f, w = v * UnityEngine.Random.Range(.3f, 1); sparks.Add(new Spark { p = new Vector3(at.x, k < 1 ? at.y + .10f : .18f, at.z), v = new Vector3(Mathf.Sin(a) * w, UnityEngine.Random.Range(.4f, 1.3f), Mathf.Cos(a) * w), g = -.6f, l = UnityEngine.Random.Range(.4f, .75f), s = UnityEngine.Random.Range(.16f, .30f) * k, c = Color.Lerp(new Color(.97f, .92f, .84f), Game.Now == Mode.Spire ? Fight.FloorCol : White, .22f), add = false, drag = 3.4f, grow = 1.5f, kind = 4, turn = UnityEngine.Random.value * 30 }); } }
        /// a few drops or grains, nothing round them
        public static void Bits(Vector3 at, int n, Color c, float v = 1, float g = 4, float l = .6f, float s = .035f) { if (TroupeInk.Mute) return; n = Hue.N(n); /* MASTERY */ for (int i = 0; i < n && sparks.Count < 1600; i++) { var d = UnityEngine.Random.onUnitSphere; d.y = Mathf.Abs(d.y) + .3f; sparks.Add(new Spark { p = at, v = d * v * UnityEngine.Random.Range(.5f, 1.1f), g = g, l = l * UnityEngine.Random.Range(.7f, 1.2f), s = s, c = c, add = true, drag = .4f }); } }
        public static void Petal(Vector3 at, Color c, Vector3 v, float l) { if (TroupeInk.Mute) return; if (sparks.Count < 1500) sparks.Add(new Spark { p = at, v = v, g = .35f, l = l, s = .055f, c = c, add = false, drag = .25f, kind = 7, turn = UnityEngine.Random.value * 30 }); }
        /// a picture that is handed in ready made; it is thrown away afterwards
        public static void Leave(Mesh m, Matrix4x4 at, Color c, float l) { ghosts.Add(new Ghost { m = m, at = at, l = l, c = c }); }
        // to and yaw: the same picture somewhere else
        public static void Shade(Rig r, Color c, float l = .28f, Vector3? to = null, float yaw = 0) { if (TroupeInk.Mute) return; Matrix4x4 at, mv = Matrix4x4.identity; if (to.HasValue) mv = Matrix4x4.TRS(to.Value, Quaternion.Euler(0, yaw * Mathf.Rad2Deg - r.root.eulerAngles.y, 0), Vector3.one) * Matrix4x4.TRS(-r.root.position, Quaternion.identity, Vector3.one); var m = r.Shot(out at); if (m == null) return; at = mv * at; if (ghosts.Count > 14) { UnityEngine.Object.Destroy(ghosts[0].m); ghosts.RemoveAt(0); } ghosts.Add(new Ghost { m = m, at = at, l = l, c = c }); m = r.Veil(out at); at = mv * at; if (m != null) ghosts.Add(new Ghost { m = m, at = at, l = l, c = c }); }

        public static void Tick(float dt)
        {
            Flow.Tick(dt); for (int i = sparks.Count - 1; i >= 0; i--) { var s = sparks[i]; s.t += dt; if (s.t >= s.l) { sparks[i] = sparks[sparks.Count - 1]; sparks.RemoveAt(sparks.Count - 1); continue; } s.v.y -= s.g * dt; s.v *= Mathf.Exp(-s.drag * dt); if (s.kind == 7) s.v += new Vector3(Mathf.Sin(s.t * 2 + s.turn), Mathf.Sin(s.t * 3.1f + s.turn) * .4f, Mathf.Cos(s.t * 1.7f + s.turn)) * dt * 1.6f; s.p += s.v * dt; if (s.p.y < .04f && s.g > 0) { s.p.y = .04f; s.v.y *= -.35f; if (s.kind == 7) s.v = Vector3.zero; } }
            for (int i = glyphs.Count - 1; i >= 0; i--) { glyphs[i].t += dt; if (glyphs[i].t >= glyphs[i].l) glyphs.RemoveAt(i); } for (int i = shines.Count - 1; i >= 0; i--) { shines[i].t += dt; if (shines[i].t >= shines[i].l) shines.RemoveAt(i); }
            for (int i = ghosts.Count - 1; i >= 0; i--) { ghosts[i].t += dt; if (ghosts[i].t >= ghosts[i].l) { UnityEngine.Object.Destroy(ghosts[i].m); ghosts.RemoveAt(i); } } foreach (var t in Trails) t.Tick(dt);
        }
        public static void Draw(Camera cam)
        {
            if (cam) { right = cam.transform.right; up = cam.transform.up; look = cam.transform.forward; eye = cam.transform.position; }
            for (int i = 0; i < glyphs.Count; i++) { Hue.Now = glyphs[i].hue; glyphs[i].draw(Mathf.Clamp01(glyphs[i].t / glyphs[i].l)); } Hue.Now = Hue.Usual; /* MASTERY: each as its ability was */ foreach (var t in Trails) t.Draw();
            foreach (var s in sparks)
            {
                float k = 1 - s.t / s.l; if (s.kind == 6) { float v = s.v.magnitude; Strip(s.p - s.v * Mathf.Min(.05f, .5f / Mathf.Max(v, .1f)), s.p + s.v * .012f, s.s * .25f * k, s.s * k, s.c, k, 1); }
                else if (s.kind == 3) Star(s.p, s.s * 2.2f * (.6f + .4f * Mathf.Sin(s.t * 22 + s.turn)), s.turn, s.c, k);
                else if (s.kind == 4) { float z = s.s * (1 + s.grow * (1 - k)); Vector3 r = right * z, u = up * z; var c = s.c; c.a = k; over.Quad(s.p - r - u, s.p + r - u, s.p + r + u, s.p - r + u, c, c, 4, s.turn); }
                else if (s.kind == 8) { float z = s.s * (1 + s.grow * (1 - k)); Vector3 r = right * z, u = up * z; if (s.g > 5) { var m = Vector3.ProjectOnPlane(s.v, look); float w = Mathf.Min(m.magnitude * .05f, .9f); if (w > .05f) { m = m.normalized; u = m * z * (1 + w); r = Vector3.Cross(m, look) * z * (1 - w * .3f); } } var c = s.c; c.a = Mathf.Clamp01(k * 3); over.Quad(s.p - r - u, s.p + r - u, s.p + r + u, s.p - r + u, c, c, 14); }
                else if (s.kind == 7) { float g = s.t * 3 + s.turn; Vector3 r = (right * Mathf.Cos(g) + up * Mathf.Sin(g)) * s.s, u = (up * Mathf.Cos(g) - right * Mathf.Sin(g)) * s.s * (.35f + .65f * Mathf.Abs(Mathf.Sin(g * 1.3f))); var c = s.c; c.a = Mathf.Clamp01(k * 4) * Mathf.Clamp01(s.t * 2); over.Quad(s.p - r - u, s.p + r - u, s.p + r + u, s.p - r + u, c, c, 7); }
                else Dot(s.p, s.s * (1 + s.grow * (1 - k)), s.c, (s.add ? 1 : s.c.a) * k, s.add);
            }
            UmbraInk.Flush(); GraceInk.Flush(); TroupeInk.Flush(); solid.Flush(); floorOver.Flush(); floorAdd.Flush(); over.Flush(); add.Flush(); Flow.Draw(); int n = 0; for (int i = shines.Count - 1; i >= 0 && n < 8; i--, n++) { var s = shines[i]; float k = 1 - s.t / s.l; LP[n] = new Vector4(s.p.x, s.p.y, s.p.z, s.r); LC[n] = s.c * k; } n = Weather.Lamps(LP, LC, n); n = Cave.Lamps(LP, LC, n); Shader.SetGlobalVectorArray("_SpireLampP", LP); Shader.SetGlobalVectorArray("_SpireLampC", LC); Shader.SetGlobalFloat("_SpireLampN", n);
            if (ghosts.Count > 0) { if (gb == null) gb = new MaterialPropertyBlock(); var mat = Mats.Get("SpireGhost"); foreach (var g in ghosts) { var c = g.c; c.a = Mathf.Pow(1 - g.t / g.l, 1.4f) * .8f; gb.SetColor("_Color", c); Graphics.DrawMesh(g.m, g.at, Crimson.Style != 1 && Crimson.Mine(g.c) ? Mats.Get("SpireShadow") : mat, 0, null, 0, gb, false, false); } }
        }
    }
}
