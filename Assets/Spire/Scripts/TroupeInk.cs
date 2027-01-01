// What the classes of the Troupe leave in the air and on the ground (TroupeCast.cs says who they are, Troupe.cs has the movement): this file has the tools, one file for each class has its pictures (SteelInk.cs: the Two Hander).
// The pictures hang on the recordings (marks), with the game's own places, lengths and targets. Nothing in here hurts, heals, waits or aims. A movement leaves nothing behind: only attacks and skills do.
using System;
using System.Collections.Generic;
using UnityEngine;
using V3 = UnityEngine.Vector3;

namespace SpireTest
{
    public partial class TroupeInk
    {
        // ---- the switch ----
        /// off: every light is the one there was before
        public static bool Look = true; static bool mine;
        public static bool On { get { var P = Fight.P; return Look && P != null && P.rig != null && P.rig.troupe != null && Has(P.c.id); } }
        static bool Has(string cls) { return cls == "blade" || cls == "wizard" || cls == "brawl" || cls == "necro"; }
        /// the game's own things of a skill that are not to be seen, because these pictures have their own; casks, bottles and everybody who was called stay
        public static bool Hides(Mesh m) { if (!Mute) return false; string c = Fight.P.c.id, n = m ? m.name : ""; return c == "blade" || c == "wizard" || c == "brawl" && n == "shard"; }
        /// while a skill of theirs runs, what it used to draw by itself stays out of the way: everything it would draw comes past here (Fx.cs, Flow.cs)
        public static bool Mute { get { var x = Fight.cx; return x != null && !mine && x.s != null && On && Troupe.Skill(x.s.move) != null; } }
        /// is this a blow of the hero, who has pictures of his own
        public static bool Mine(Color c) { return On && (Fight.cx != null && Fight.cx.s != null && Troupe.Skill(Fight.cx.s.move) != null || c == Fight.P.col); }
        static void Free(Action f) { bool was = mine; mine = true; try { f(); } finally { mine = was; } }

        // ---- colours and small sums ----
        static Color VI, DK, LT; static Color[][] pals = { new[] { new Color(.30f, .64f, 1), new Color(.02f, .06f, .17f), new Color(.93f, .98f, 1) }, new[] { new Color(1, .56f, .14f), new Color(.15f, .07f, .03f), new Color(1, .94f, .74f) }, new[] { new Color(.36f, .90f, .84f), new Color(.02f, .15f, .18f), new Color(.93f, 1, .98f) },
            new[] { new Color(.60f, .42f, 1), new Color(.09f, .04f, .24f), new Color(1, .96f, .84f) }, new[] { new Color(1, .46f, .10f), new Color(.26f, .05f, .05f), new Color(1, .93f, .60f) }, new[] { new Color(.40f, .78f, 1), new Color(.05f, .14f, .34f), new Color(.94f, 1, 1) }, new[] { new Color(.66f, .62f, 1), new Color(.10f, .07f, .34f), new Color(1, 1, .90f) }, new[] { new Color(.16f, .66f, .94f), new Color(.03f, .22f, .46f), new Color(.88f, 1, 1) }, new[] { new Color(.96f, .72f, .26f), new Color(.09f, .07f, .22f), new Color(1, .96f, .78f) }, new[] { new Color(.50f, .20f, .90f), new Color(.05f, .01f, .13f), new Color(.90f, .76f, 1) },
            new[] { new Color(1.0f, 0.68f, 0.17f), new Color(0.3f, 0.12f, 0.03f), new Color(1.0f, 0.95f, 0.78f) }, new[] { new Color(1.0f, 0.34f, 0.06f), new Color(0.28f, 0.04f, 0.02f), new Color(1.0f, 0.86f, 0.34f) }, new[] { new Color(0.16f, 0.74f, 0.6f), new Color(0.02f, 0.2f, 0.18f), new Color(0.88f, 1.0f, 0.84f) }, new[] { new Color(0.5f, 0.25f, 0.08f), new Color(0.16f, 0.06f, 0.02f), new Color(0.96f, 0.66f, 0.3f) }, new[] { new Color(1.0f, 0.78f, 0.22f), new Color(0.4f, 0.2f, 0.03f), new Color(1.0f, 0.98f, 0.76f) }, new[] { new Color(0.52f, 0.72f, 1.0f), new Color(0.07f, 0.12f, 0.34f), new Color(0.96f, 0.98f, 1.0f) }, new[] { new Color(1.0f, 0.5f, 0.1f), new Color(0.16f, 0.06f, 0.03f), new Color(1.0f, 0.94f, 0.72f) }, new[] { new Color(0.22f, 0.96f, 0.5f), new Color(0.02f, 0.13f, 0.09f), new Color(0.86f, 1.0f, 0.9f) }, new[] { new Color(0.66f, 0.88f, 0.22f), new Color(0.26f, 0.33f, 0.07f), new Color(0.93f, 1.0f, 0.62f) } }; static int palNow;
        static void Pal(int i) { palNow = i = Mathf.Clamp(i, 0, pals.Length - 1); var p = pals[i]; VI = p[0]; DK = p[1]; LT = p[2]; }
        const float Pi2 = 6.2832f, Pi = 3.1416f; static float C(float x) { return Mathf.Clamp01(x); } static float Es(float x) { x = C(x); return x * x * (3 - 2 * x); } static float Eo(float x) { x = 1 - C(x); return 1 - x * x * x; } static float Sin(float x) { return Mathf.Sin(x); } static float Cos(float x) { return Mathf.Cos(x); } static float Frac(float x) { return x - Mathf.Floor(x); }
        static V3 V(float x, float y, float z) { return new V3(x, y, z); } static V3 Up(float y) { return new V3(0, y, 0); } static V3 Dir(float a, float r = 1) { return new V3(Sin(a) * r, 0, Cos(a) * r); } static V3 At(V3 p, float a, float r, float y = 0) { return new V3(p.x + Sin(a) * r, p.y + y, p.z + Cos(a) * r); } static float R(float a, float b) { return UnityEngine.Random.Range(a, b); } static float Seed { get { return R(0, 40); } }
        static V3 Nz(V3 v) { float l = v.magnitude; return l > 1e-6f ? v / l : V3.zero; } static Color Mx(Color a, Color b, float u) { return Color.Lerp(a, b, u); } static Color Sh(Color c, float k) { return new Color(c.r * k, c.g * k, c.b * k, c.a); } static V3 L3(V3 a, V3 b, float u) { return a + (b - a) * u; }
        static float H(float s, float i) { float x = Sin((s * 13.13f + i * 7.77f) * 1.271f + 311.7f) * 4375.85453f; return x - Mathf.Floor(x); }
        static V3 Ball(float s, float i) { float z = H(s, i) * 2 - 1, a = H(s, i + .3f) * 6.283f, r = Mathf.Sqrt(Mathf.Max(0, 1 - z * z)); return V(r * Cos(a), z, r * Sin(a)); }
        static void Side(V3 f, out V3 s, out V3 v) { s = V3.Cross(f, V(0, 1, .0013f)).normalized; v = V3.Cross(s, f); }
        static V3 Eye { get { return Cam.C ? Cam.C.transform.position : V(0, 2, -5); } } static float T { get { return Fight.T; } } static V3 ToEye(V3 p) { return Nz(Eye - p); }
        static V3 Bez(V3 a, V3 b, V3 c, float u) { float v = 1 - u; return a * (v * v) + b * (2 * u * v) + c * (u * u); }
        static V3 Lay(V3 p, float h = 0) { p.y = Wild.Y(p.x, p.z) + h; return p; }
        static Func<float, float, float, V3> Place(V3 p, float yaw, float z, float pi = 0) { float c = Cos(yaw), s = Sin(yaw), K = Cos(pi), S = Sin(pi); return (x, y, w) => { float Y = (y * K - w * S) * z, W = (y * S + w * K) * z; x *= z; return V(p.x + x * c + W * s, p.y + Y, p.z - x * s + W * c); }; }

        static Color Lit(Color c, V3 n, float k = .45f) { return Sh(c, 1 - k + k * Mathf.Max(0, V3.Dot(n, Sun)) * 1.35f); }
        // where a thrown thing is after t seconds
        static V3 Fly(V3 p, V3 v, float t, float g, float d, out V3 w) { float x = Mathf.Exp(-d * t), e = (1 - x) / d; w = new V3(v.x * x, v.y * x - g * t, v.z * x); return p + new V3(v.x * e, v.y * e - .5f * g * t * t, v.z * e); }
        // ---- everything with a surface goes into one mesh, the far things first ----
        static readonly List<V3> tp = new List<V3>(); static readonly List<Color> tc = new List<Color>(); static readonly List<Vector4> tu = new List<Vector4>(); static Mesh tm; static GameObject tg; static int[] ti = new int[0]; static float[] key = new float[0];
        static void Face(V3 a, V3 b, V3 c, Color ka, Color kb, Color kc, float A) { if (tp.Count > 72000 || A <= .01f) return; ka.a = kb.a = kc.a = A; tp.Add(a); tp.Add(b); tp.Add(c); tc.Add(ka); tc.Add(kb); tc.Add(kc); var u = new Vector4(.5f, .5f, 1, 0); tu.Add(u); tu.Add(u); tu.Add(u); }
        /// how many corners were drawn in the last picture, for tests
        public static int Corners;
        /// at the end of everything that is drawn in a picture (Fx.Draw)
        public static void Flush()
        {
            Corners = tp.Count; if (tp.Count == 0) { if (tm && tm.vertexCount > 0) tm.Clear(); return; } if (!tg) { tg = new GameObject("fx troupe"); tm = new Mesh { name = "fx troupe", indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 }; tm.MarkDynamic(); tg.AddComponent<MeshFilter>().sharedMesh = tm; var r = tg.AddComponent<MeshRenderer>(); r.sharedMaterial = new Material(Mats.Over) { name = "troupe", renderQueue = 2999 }; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.receiveShadows = false; }
            int n = tp.Count / 3; if (key.Length != n) { key = new float[n]; ti = new int[n * 3]; } var ord = new int[n]; var e = Eye; for (int i = 0; i < n; i++) { ord[i] = i * 3; key[i] = -((tp[i * 3] + tp[i * 3 + 1] + tp[i * 3 + 2]) / 3 - e).sqrMagnitude; } Array.Sort(key, ord); for (int i = 0; i < n; i++) { int o = ord[i]; ti[i * 3] = o; ti[i * 3 + 1] = o + 1; ti[i * 3 + 2] = o + 2; }
            tm.Clear(); tm.SetVertices(tp); tm.SetColors(tc); tm.SetUVs(0, tu); tm.SetTriangles(ti, 0, false); tm.bounds = new Bounds(V3.zero, V3.one * 4000); tp.Clear(); tc.Clear(); tu.Clear();
        }

        // ---- strokes ----
        static void Wedge(V3 a, V3 b, float wa, float wb, Color c, float k) { if (k <= .01f) return; var s = Nz(V3.Cross(b - a, Eye - a)); V3 A = a - s * wa, B = a + s * wa, D = b + s * wb, E = b - s * wb; k = C(k); Face(A, B, D, c, c, c, k); Face(A, D, E, c, c, c, k); }
        static void Band(Func<float, V3> at, Func<float, float> wide, float a, float seed, int n) { if (a <= .02f) return; a = C(a); V3 pa = V3.zero, pm = pa, pb = pa, p0 = at(0), p1 = p0; for (int i = 0; i <= n; i++) { float u = i / (float)n; var p = p1; var nx = i < n ? at((i + 1f) / n) : p; var w = Nz(nx - p0); p0 = p; p1 = nx; var s = Nz(V3.Cross(w, V(0, 1, .001f))); var y = V3.Cross(s, w); float g = u * 4.2f + seed; var e = (y * (Cos(g) * .9f + .35f) + s * Sin(g)) * wide(u); V3 x = p - e, z = p + e; if (i > 0) { Face(pa, x, p, VI, VI, LT, a * .85f); Face(pa, p, pm, VI, LT, LT, a * .85f); Face(pm, p, z, LT, LT, VI, a * .85f); Face(pm, z, pb, LT, VI, VI, a * .85f); } pa = x; pm = p; pb = z; } }
        static void RingB(V3 p, float r, float w, float k, float sd, float spin = 0, float tl = 0, int n = 26) { if (k > .02f && r > .01f) Band(u => { float g = u * Pi2 + spin; return p + V(Sin(g) * r, Sin(g + sd) * r * tl, Cos(g) * r); }, u => w, k, sd, n); }
        static V3[] rowA = new V3[16], rowB = new V3[16]; static Color[] colA = new Color[16], colB = new Color[16]; static float[] seeA = new float[16], seeB = new float[16];
        static void Tube(Func<float, V3> at, Func<float, float> rad, int n, int m, float A, Color B, Color K, float pw = 2.2f)
        {
            var eye = Eye; V3 s0 = V3.zero; for (int i = 0; i <= n; i++)
            {
                float u = i / (float)n; var p = at(u); var d = Nz(at(Mathf.Min(1, u + .02f)) - at(Mathf.Max(0, u - .02f))); var s = i > 0 ? Nz(s0 - d * V3.Dot(s0, d)) : Mathf.Abs(d.y) > .8f ? Nz(V3.Cross(d, V(0, .0013f, 1))) : Nz(V3.Cross(d, V(0, 1, .0013f))); s0 = s; var v = V3.Cross(s, d); float r = rad(u);
                for (int j = 0; j < m; j++) { float g = j * Pi2 / m; var nn = s * Cos(g) + v * Sin(g); var q = p + nn * r; float f = V3.Dot(nn, Nz(eye - q)), k = Mathf.Pow(C(1 - f), pw) * (.75f + .35f * nn.y); rowB[j] = q; colB[j] = Mx(B, K, C(k)); seeB[j] = f; }
                if ((i == 0 || i == n) && r > .004f) { var c = p + d * ((i > 0 ? 1 : -1) * r * .75f); var kc = Mx(B, K, .1f); for (int j = 0; j < m; j++) { int j2 = (j + 1) % m; if (seeB[j] + seeB[j2] < -.9f) continue; Face(c, rowB[j], rowB[j2], kc, colB[j], colB[j2], A); } }
                if (i > 0) for (int j = 0; j < m; j++) { int j2 = (j + 1) % m; if (seeA[j] + seeA[j2] + seeB[j] + seeB[j2] < -.35f) continue; Face(rowA[j], rowA[j2], rowB[j2], colA[j], colA[j2], colB[j2], A); Face(rowA[j], rowB[j2], rowB[j], colA[j], colB[j2], colB[j], A); }
                var ta = rowA; rowA = rowB; rowB = ta; var tb = colA; colA = colB; colB = tb; var te = seeA; seeA = seeB; seeB = te;
            }
        }
        static void Silk(Func<float, V3> at, Func<float, float> w, int n, float A, Color ca, Color cb) { if (A <= .02f) return; V3 a0 = V3.zero, b0 = a0, U = V3.up; for (int i = 0; i <= n; i++) { float u = i / (float)n; var p = at(u); var d = Nz(at(Mathf.Min(1, u + .015f)) - at(Mathf.Max(0, u - .015f))); var s = Nz(U - d * V3.Dot(U, d)); float h = w(u); V3 a = p + s * h, b = p - s * h; if (i > 0) { float k = .84f + .16f * Mathf.Abs(V3.Dot(Nz(V3.Cross(s, d)), Sun)); Color x = Sh(ca, k), y = Sh(cb, k); Face(a0, a, b0, y, y, x, A); Face(b0, a, b, x, y, x, A); } a0 = a; b0 = b; } }
        static readonly V3 Sun = new V3(.45f, .8f, .35f).normalized;
        static void Thr(Func<float, V3> at, float w, int n, float A, Color? c = null, Color? c2 = null) { if (A <= .02f) return; Color a = c ?? VI, b = c2 ?? LT; var p = at(0); for (int i = 1; i <= n; i++) { var q = at(i / (float)n); Wedge(p, q, w, w, a, A); var e = ToEye(p) * .004f; Wedge(p + e, q + e, w * .4f, w * .4f, b, A); p = q; } }
        static void Ring3(V3 p, float r, float w, float A, Color? c = null, int n = 36, V3? up = null) { V3 s, v; Side(up ?? V3.up, out s, out v); Thr(u => p + s * (Cos(u * Pi2) * r) + v * (Sin(u * Pi2) * r), w, n, A, c ?? VI); }
        static void Tri(V3 a, V3 b, V3 c, Color k, float A = 1) { var n = Nz(V3.Cross(b - a, c - a)); if (V3.Dot(n, Eye - a) < 0) n = -n; var q = Lit(k, n); Face(a, b, c, q, q, q, A); }
        static void Quad(V3 a, V3 b, V3 c, V3 d, Color k, float A = 1) { var n = Nz(V3.Cross(b - a, c - a)); if (V3.Dot(n, Eye - a) < 0) n = -n; var q = Lit(k, n); Face(a, b, c, q, q, q, A); Face(a, c, d, q, q, q, A); }
        static void Orb(V3 c, float r, int n, int m, Color a, Color b, float pw = 1.4f, float A = 1) { Tube(u => c + Up((u - .5f) * 1.96f * r), u => r * Mathf.Sqrt(Mathf.Max(.015f, 1 - (2 * u - 1) * (2 * u - 1))), n, m, A, a, b, pw); }
        static readonly V3[] bc = new V3[4];
        /// a bar with four edges, if wished with a point
        static void Bar(V3 a, V3 b, float r, Color k, float A = 1, float pt = 0) { if (A < .02f) return; var d = Nz(b - a); V3 s, v; Side(d, out s, out v); bc[0] = (s + v) * r; bc[1] = (v - s) * r; bc[2] = (s + v) * -r; bc[3] = (s - v) * r; for (int i = 0; i < 4; i++) { var p = bc[i]; var q = bc[(i + 1) % 4]; Quad(a + p, a + q, b + q, b + p, k, A); if (pt > 0) Tri(b + p, b + q, b + d * pt, k, A); } }
        static readonly Color Dust_ = new Color(.80f, .75f, .68f), RK = new Color(.60f, .57f, .55f), RD_ = new Color(.30f, .28f, .31f), RL_ = new Color(.80f, .77f, .72f), IR = new Color(.20f, .21f, .26f), IL = new Color(.52f, .55f, .63f), INK_ = new Color(.05f, .05f, .08f);
        static void Smoke(V3 p, float size, float u, float sd, float al, Color? c = null) { if (u < 0 || u >= 1) return; var k = c ?? Dust_; Fx.Smoke(p, size * (.5f + 1.6f * u), k, al * Mathf.Min(1, (1 - u) * 1.6f), sd * 30); }
        /// a flash with many points, turned to whoever watches
        static void Star(V3 c, float z, float k, float sd, float A = 1)
        {
            if (k < 0 || k >= 1) return; var n = ToEye(c); V3 s, v; Side(n, out s, out v); float g0 = sd * 2.1f; var o = c + n * .45f; float grow = .30f + .70f * Eo(k * 4), th = Mathf.Pow(1 - k, 1.4f); for (int i = 0; i < 10; i++) { float g = g0 + i * .6283f, l = z * (i % 5 == 0 ? 1.5f : i % 2 > 0 ? .55f : .85f) * (.8f + .4f * H(sd, i)) * grow; var e = s * Cos(g) + v * Sin(g); V3 a = o + e * (z * .10f + l * .75f * k), b = o + e * l; Wedge(a, b, z * .13f * th, .002f, DK, A); Wedge(a + n * .01f, b + n * .01f, z * .095f * th, .001f, i % 2 > 0 ? VI : LT, A); }
            if (k < .40f) { float r = z * .15f * Eo(.35f + k * 3) * (1 - k * 2.5f); var q = o + n * .22f; for (int i = 0; i < 10; i++) { float g = i * .6283f, h = g + .6283f; Face(q, q + s * (Cos(g) * r) + v * (Sin(g) * r), q + s * (Cos(h) * r) + v * (Sin(h) * r), LT, LT, LT, A); } }
        }
        static void Sparks(V3 p, int n, float t, float l, float sd, float R = 1, float v = 2) { float gy = Wild.Y(p.x, p.z) + .02f; for (int i = 0; i < n; i++) { float L = l * (.5f + .5f * H(sd, i)), k = t / L; if (k >= 1) continue; var b = Ball(sd + 1, i); V3 w; var q = Fly(p, V(b.x * 7 * R, (Mathf.Abs(b.y) * 4 + v) * R, b.z * 7 * R), t, 11, 2.2f, out w); if (q.y < gy) q.y = gy; Wedge(q - Nz(w) * (.05f + .16f * (1 - k)), q, .004f, .016f * (1 - k) + .003f, i % 3 > 0 ? VI : LT, 1); } }
        static readonly V3[] ch = new V3[5]; static readonly int[] cf = { 0, 2, 3, 0, 3, 4, 0, 4, 2, 1, 2, 3, 1, 3, 4, 1, 4, 2 };
        static void Chips(V3 p, int n, float t, float l, float sd, float R = 1, Color? ca = null, Color? cb = null, float z = .10f)
        {
            Color c0 = ca ?? RD_, c1 = cb ?? RK; float gy = Wild.Y(p.x, p.z) + .03f; for (int i = 0; i < n; i++) { float L = l * (.6f + .4f * H(sd, i)), k = t / L; if (k >= 1) continue; var b = Ball(sd, i); V3 w; var q = Fly(p, V(b.x * 4.4f * R, (Mathf.Abs(b.y) * 3.6f + 1.8f) * Mathf.Sqrt(R), b.z * 4.4f * R), t, 10.5f, 1.3f, out w); float e = H(sd, i + .6f), Z = z * (.5f + .9f * e * e) * (1 - k * k * k * k); if (q.y < gy) q.y = gy; float a = t * 11 * (H(sd, i + .2f) - .3f) + i * 2; var u = Nz(V(Sin(a), Cos(a * 1.1f), Cos(a))); V3 s, v; Side(u, out s, out v); u *= Z; s *= Z; v *= Z; ch[0] = q + u * .9f; ch[1] = q - u * .8f + s * .1f; ch[2] = q + s * .6f + v * .1f; ch[3] = q + u * .1f - s * .5f + v * .35f; ch[4] = q - u * .1f - s * .1f - v * .6f; var K = i % 3 > 0 ? c0 : c1; for (int j = 0; j < 18; j += 3) Tri(ch[cf[j]], ch[cf[j + 1]], ch[cf[j + 2]], K); }
        }
        /// dust that rolls out along the ground
        static void Dust(V3 p, int n, float t, float l, float sd, float R = 1, float h = .35f, float al = .62f) { for (int i = 0; i < n; i++) { float L = l * (.6f + .4f * H(sd, i)), k = t / L; if (k >= 1 || k < 0) continue; float g = i * Pi2 / n + H(sd, i + .3f) * .8f, r = R * (.22f + .95f * Eo(k * 1.2f) * (.6f + .5f * H(sd, i + .5f))); Smoke(At(p, g, r, .10f + h * k * (.5f + H(sd, i + .7f))), (.17f + .13f * H(sd, i + .2f)) * (.6f + .4f * R), .12f + .88f * k, H(sd, i), al); } }
        /// a crack that runs on
        static void Jag(V3 p, float a, float l, float t, float sd, float w, float A, int n = 6) { if (A < .02f) return; var q = p + Up(.022f); float r = l * Eo(t * 9); for (int j = 0; j < n; j++) { float h = a + (H(sd, j * .37f) - .5f); V3 e = q + Dir(h, r / n); float x = w * (1 - j / (float)n), y = w * (1 - (j + 1) / (float)n) + .002f; Wedge(q, e, x, y, INK_, A); Wedge(q + Up(.006f), e + Up(.006f), x * .42f, y * .42f, VI, A * (1 - C(t * 1.3f))); if (j < n - 1 && H(sd, j + 9) > .5f) Wedge(e, e + Dir(h + (H(sd, j + 4) > .5f ? .8f : -.8f), l * .16f * Eo(t * 7)), y * .8f, .002f, INK_, A); q = e; } }
        /// the ground broken up: slabs that stand on edge round the blow
        static void Slabs(V3 p, float r, float t, float l, float sd, int n = 9, float h = .42f, float gap = 0)
        {
            float u = Eo(t * 15) * (1 + .10f * Sin(C(t * 7) * Pi)) * (1 - Es((t - l + .45f) / .45f)); if (u <= .01f || t > l) return; for (int i = 0; i < n; i++) { float g = sd * 1.7f + i * Pi2 / n + (H(sd, i) - .5f) * .4f; if (gap != 0) { float e = Mathf.Repeat(g - gap, Pi2); if (e < .75f || e > Pi2 - .75f) continue; } float m = .75f + .5f * H(sd, i + .4f), r0 = r * .36f, r1 = r * (.70f + .42f * H(sd, i + .2f)), w0 = r * 1.3f / n, w1 = r * 2.7f / n * (.8f + .4f * H(sd, i + .6f)), y1 = Mathf.Min(r * h, .34f + .05f * r) * m * u, dp = Mathf.Min(.20f, .13f * r); V3 f = Dir(g), s = V(f.z, 0, -f.x);
                Func<float, float, float, V3> P = (x, y, z) => p + f * x + s * y + Up(z); V3 a = P(r0, -w0, -.02f), b = P(r0, w0, -.02f), c = P(r1, w1, y1), d = P(r1 * 1.05f, -w1 * .7f, y1 * .88f), c0 = P(r1 * 1.06f, w1, y1 - dp), d0 = P(r1 * 1.10f, -w1 * .7f, y1 * .88f - dp); Quad(a, b, c, d, RL_); Quad(c, d, d0, c0, RD_); Quad(b, c, c0, P(r0, w0, -.15f * r), RK); Quad(a, d, d0, P(r0, -w0, -.15f * r), RK); Wedge(d + Up(.004f), c + Up(.004f), .010f, .010f, LT, C(1 - t * 3)); }
        }
        static void Wave(V3 p, float r, float t, float l, float sd) { float k = t / l; if (k >= 1 || k < 0) return; float R = r * Eo(k * 1.1f), w = r * .13f * Mathf.Pow(1 - k, 1.2f); const int n = 30; for (int i = 0; i < n; i++) { float a = i * Pi2 / n, b = a + Pi2 / n, q = R * (1 + .02f * Sin(i * 5 + sd)); V3 a0 = At(p, a, q - w, .04f), b0 = At(p, b, q - w, .04f), a1 = At(p, a, q, .04f + w * .55f), b1 = At(p, b, q, .04f + w * .55f), a2 = At(p, a, q + w * .4f, .04f), b2 = At(p, b, q + w * .4f, .04f); float x = .9f * (1 - k), y = 1 - k * k; Face(a0, b0, b1, DK, DK, VI, x); Face(a0, b1, a1, DK, VI, VI, x); Face(a1, b1, b2, LT, LT, VI, y); Face(a1, b2, a2, LT, VI, VI, y); } }
        /// where something heavy comes down
        static void Crash(V3 p, float r, float t, float sd, float l = 1.5f, bool big = false, float h = .36f, float gap = 0)
        {
            if (t > l || t < 0) return; Shine(p + Up(.6f), 2 + r * 1.6f, t, .28f, .5f + .25f * r); int n = Mathf.RoundToInt(6 + r * 2.4f); for (int i = 0; i < n; i++) Jag(p, sd + i * Pi2 / n + .5f * H(sd, i), r * (1.15f + .8f * H(sd, i + .3f)), t, sd + i * 3, .045f * Mathf.Sqrt(r) + .02f, C((l - t) * 2.5f)); Slabs(p, r, t, l - .1f, sd, Mathf.RoundToInt(5 + r * 4.2f), h, gap); Dust(p, Mathf.RoundToInt(10 + 9 * r), t, .9f + .15f * r, sd, r * 1.5f, .35f + .2f * r); Chips(p + Up(.06f), Mathf.RoundToInt(6 + 7 * r), t, .9f, sd, .55f + .28f * r, RD_, RK, .06f + .05f * Mathf.Sqrt(r)); Wave(p, r * 2, t, .42f, sd); if (big) Wave(p, r * 3, t - .05f, .60f, sd + 1); Sparks(p + Up(.1f), Mathf.RoundToInt(6 + 5 * r), t, .45f, sd, .6f + .2f * r);
        }
        /// where a blow lands on somebody
        static void Bloom(V3 p, bool big, float sd, float t)
        {
            float z = big ? 1.25f : .85f; if (t < 0) return; Shine(p, big ? 5 : 3, t, .2f, big ? .9f : .5f); Star(p, z, t / .26f, sd); Sparks(p, big ? 16 : 9, t, .42f, sd, z, 1.5f); if (t < .24f) { var n = ToEye(p); V3 s, v; Side(n, out s, out v); float g = sd * 1.3f, k = t / .24f, l = z * 1.5f * Eo(k * 5); var d = s * Cos(g) + v * Sin(g); var q = p + n * .3f; Wedge(q - d * l, q, .002f, .075f * z * (1 - k), LT, 1); Wedge(q, q + d * l, .075f * z * (1 - k), .002f, LT, 1); } if (big) Chips(p, 7, t, .6f, sd, .7f, Mx(DK, VI, .5f), LT, .06f);
        }

        // ---- something that lives for a while and is drawn from its age ----
        class Ob { public float l = 1, r = 1, z = 1, y, w, h, len, sd, prev = -1, yaw, dir, v = 17, tilt, lag; public int n, pl, dd = 1; public bool big, self, soft, lite; public V3 p, g, g0, to, way; public Func<V3> from, live, tip, hilt; public Func<float> now; public List<V3> tos, A, B; public List<float> ST; public V3 c { get { return live != null ? live() : g0; } } public Ob Copy() { return (Ob)MemberwiseClone(); } }
        static float DT; static Ob Run(float life, Ob o, Action<Ob, float> f) { if (o.sd == 0) o.sd = Seed; Free(() => Fx.Add(life, k => { float t = k * life; DT = t - o.prev; o.prev = t; Pal(o.pl); Free(() => f(o, t)); })); return o; }
        static void Shine(V3 p, float r, float t, float l = .3f, float k = .7f) { if (t < 0 || t - DT >= 0) return; Fx.Light(p, r, VI, l, k); }
        static V3 Body(Foe f) { return f.Chest + Up(f.height); }

        // ---- the way of the weapon: its point and its guard, as they were ----
        static void Trace(Ob o, float t) { if (o.A == null) { o.A = new List<V3>(); o.B = new List<V3>(); o.ST = new List<float>(); } if (o.ST.Count > 0 && t <= o.ST[o.ST.Count - 1] + .003f) return; V3 a = o.tip(), b = o.hilt(); if (o.ST.Count > 0 && (a - o.A[o.A.Count - 1]).magnitude > 3.2f) { o.A.Clear(); o.B.Clear(); o.ST.Clear(); } o.A.Add(a); o.B.Add(b); o.ST.Add(t); }
        static V3 Was(List<V3> L, List<float> T, float x) { int n = L.Count, i = n - 1; while (i > 0 && T[i - 1] > x) i--; if (i == 0) return L[0]; float u = C((x - T[i - 1]) / Mathf.Max(1e-4f, T[i] - T[i - 1])); V3 a = L[Mathf.Max(0, i - 2)], b = L[i - 1], c = L[i], d = L[Mathf.Min(n - 1, i + 1)]; return .5f * (2 * b + (c - a) * u + (2 * a - 5 * b + 4 * c - d) * (u * u) + (3 * b - a - 3 * c + d) * (u * u * u)); }
        struct Layer { public float a, b, k; public Color x, y; public Layer(float a, float b, Color x, Color y, float k) { this.a = a; this.b = b; this.x = x; this.y = y; this.k = k; } }
        /// the cut itself: a broad blade of light along the way, hard at its edge
        static void Cut(Ob o, float t, float z = 1, bool soft = false)
        {
            if (t <= o.l + .02f) Trace(o, t); if (o.ST == null || o.ST.Count < 2) return; float e = Mathf.Min(t, o.ST[o.ST.Count - 1]), L = o.len > 0 ? o.len : .17f, s0 = Mathf.Max(o.ST[0], e - L), k = t > o.l ? 1 - (t - o.l) / .20f : 1; if (k <= 0 || e - s0 < .012f) return; var M = Mx(DK, VI, .55f); var J = soft ? new[] { new Layer(.35f, .75f, M, VI, .10f), new Layer(.75f, .95f, VI, LT, .30f), new Layer(.95f, 1, LT, LT, .60f) } : new[] { new Layer(0, .36f, DK, M, .26f), new Layer(.36f, .68f, M, VI, .62f), new Layer(.68f, .88f, VI, Mx(VI, LT, .6f), .96f), new Layer(.88f, .985f, LT, LT, 1), new Layer(.985f, 1.015f, DK, DK, 1) };
            const int n = 34; V3 a0 = V3.zero, b0 = a0; float w0 = 0; for (int i = 0; i <= n; i++) { float u = i / (float)n, q = s0 + (e - s0) * u; V3 a = Was(o.A, o.ST, q), b = Was(o.B, o.ST, q); float w = (.42f + .36f * z) * Mathf.Pow(C(u * 1.04f), .75f) * k; if (i > 0) foreach (var j in J) { V3 p0 = Edge_(a0, b0, w0, j.a), p1 = Edge_(a0, b0, w0, j.b), q0 = Edge_(a, b, w, j.a), q1 = Edge_(a, b, w, j.b); Face(p0, p1, q1, j.x, j.y, j.y, j.k * k); Face(p0, q1, q0, j.x, j.y, j.x, j.k * k); } a0 = a; b0 = b; w0 = w; }
            if (soft) return; float s1 = Mathf.Max(o.ST[0], e - L * 1.9f); if (e - s1 > .03f) for (int i = 0; i < 7; i++) { float j = .30f + .66f * H(o.sd, i), a = s1 + (e - s1) * H(o.sd, i + .3f) * .5f, b = a + (e - a) * (.45f + .4f * H(o.sd, i + .6f)); var p = V3.zero; for (int q = 0; q <= 12; q++) { float y = a + (b - a) * q / 12; var x = L3(Was(o.B, o.ST, y), Was(o.A, o.ST, y), j + .05f); if (q > 0) Wedge(p, x, .013f * z * Sin((q - 1) / 12f * Pi) + .001f, .013f * z * Sin(q / 12f * Pi) + .001f, i % 2 > 0 ? LT : VI, k); p = x; } }
        }
        static V3 Edge_(V3 a, V3 b, float w, float j) { var m = L3(b, a, .10f); return L3(m, a, 1 - (1 - j) * w) + (j > 1 ? Nz(a - b) * ((j - 1) * .9f * w) : V3.zero); }

        // ================ the marks of a recording ================
        static readonly List<KeyValuePair<float, V3>> Was_ = new List<KeyValuePair<float, V3>>(); float open; Troupe.Clip now; float at = -1; Hero own; V3 aim; Foe aimed;
        public void Stop() { now = null; at = -1; }
        static V3 Place_(Rig r, V3 v) { var fwd = r.root.rotation * V3.forward; return r.root.position + Quaternion.Euler(0, Mathf.Atan2(fwd.x, fwd.z) * Mathf.Rad2Deg, 0) * v * r.man.size; }
        static V3 Tool(Rig r, V3 v) { return r != null && r.troupe != null && r.man != null && r.root ? Place_(r, r.troupe.On_Weapon(v)) : r != null && r.root ? r.root.position + Up(1.3f) : V3.zero; }
        static V3 Palm(Rig r, int s) { return r != null && r.troupe != null && r.man != null && r.root ? Place_(r, r.troupe.Palm(s)) : r != null && r.root ? r.root.position + Up(1.3f) : V3.zero; }
        public void Tick(Rig r, Troupe w, V3 g, float yaw, float dt)
        {
            if (!Look || !Has(w.S_.cls)) return; var c = w.Doing; if (c != null && !c.skill) c = null; float t = w.Frame; if (c != now || c != null && t < at - 2) { now = c; at = c != null ? t - 1.5f : -1; if (at < 1) at = -1; var P = Fight.P; own = P != null && P.rig == r ? P : null; if (own != null && c != null) aim = own.Aim(out aimed, 14); }
            if (w.S_.cls == "wizard") { was = own != null && Was_.Count > 0 ? Was_[0].Value : g; if (Fight.P != null && Fight.P.rig == r) { Was_.Add(new KeyValuePair<float, V3>(T, g)); while (Was_.Count > 1 && Was_[0].Key < T - 3) Was_.RemoveAt(0); } open = Mathf.MoveTowards(open, c == null && w.Awake && w.Going < 2.5f && w.Up <= .02f ? 1 : 0, dt * 5); if (open > .02f && r.man != null && !r.man.plain) Palmseal(r, open); }
            if (c != null) { foreach (var e in c.fx) if (e.t > at && e.t <= t) { var q = e; Free(() => { Pal((int)q.V("pl")); if (w.S_.cls == "blade") Steel(r, q, g, yaw, c); else if (w.S_.cls == "wizard") Spark(r, q, g, yaw, c); else if (w.S_.cls == "brawl") Reel(r, q, g, yaw, c); else if (w.S_.cls == "necro") Grave(r, q, g, yaw, c); }); } at = t; }
        }
        Foe Held { get { var p = own; return p == null ? null : p.target != null && p.target.Hittable ? p.target : aimed != null && aimed.Hittable ? aimed : null; } }

        // ================ what the game calls by itself ================
        public static void Hit(V3 at, float yaw, bool big) { int pl = Way_(); if (Fight.P.c.id == "wizard") Run(pl == Mg + 1 || pl == Mg + 2 || pl == Mg + 4 ? 1.7f : 1.1f, new Ob { pl = pl }, (o, t) => BloomS(at, false, o.sd, t, big ? 1.35f : 1)); else if (Fight.P.c.id == "brawl") Run(big ? 2.2f : 1, new Ob { pl = pl }, (o, t) => BloomB(at, big, o.sd, t)); else if (Fight.P.c.id == "necro") Run(big ? 1.6f : 1, new Ob { pl = pl }, (o, t) => BloomN(at, big, o.sd, t)); else Run(.9f, new Ob { pl = pl }, (o, t) => Bloom(at, big, o.sd, t)); }
        /// the colours of the skill that is at work, or of the blow that is being struck
        static int Way_() { var P = Fight.P; if (P == null) return 0; Troupe.Clip c = Fight.cx != null && Fight.cx.s != null ? Troupe.Skill(Fight.cx.s.move) : P.rig != null && P.rig.troupe != null ? P.rig.troupe.Doing : null; int b = P.c.id == "wizard" ? Mg : P.c.id == "brawl" ? Br : P.c.id == "necro" ? Ne : 0; if (c == null) return b; if (b == Ne) { foreach (var e in c.fx) if (e.V("rot") > 0) return Ne + 1; return b; } if (b >= Br) { foreach (var e in c.fx) if (e.k == "hit_") return b + (int)e.V("hpl", e.V("pl")); return b; } for (int i = c.fx.Length - 1; i >= 0; i--) if (c.fx[i].k != "cushion") return b + (int)c.fx[i].V("pl"); return b; }
        public static void Dress(Hero p, Shot s) { if (!On) return; if (p.c.id == "wizard") { SparkShot(p, s); return; } if (p.c.id == "necro" && GraveShot(p, s)) return; if (!Mute) return; if (p.c.id == "blade") SteelShot(p, s); else if (p.c.id == "brawl") ReelShot(p, s); }
    }
}
