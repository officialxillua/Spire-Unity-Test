// What the Warlock leaves in the air: dark violet ink with a burning magenta edge, runes, cracks in the ground, threads, pages out of the book. One look for her attacks and all three ways (Umbra.cs has the movement).
// The pictures hang on the recordings (marks) or are called up by the game where it hurts, binds or marks somebody, with the game's own places, lengths and targets. Nothing in here hurts, heals, waits or aims.
// Her pets, the fiend over her shoulder, Gullet, the blood mirror, the thick hide and the illness are Owen's and stay as he made them: this file draws none of them.
using System;
using System.Collections.Generic;
using UnityEngine;
using V3 = UnityEngine.Vector3;

namespace SpireTest
{
    public partial class UmbraInk // EVOLVE: EvolveInk.cs
    {
        // ---- the switch ----
        /// off: every light is the one there was before
        public static bool Look = true;
        public static bool On { get { var P = Fight.P; return Look && Umbra.On_ && P != null && P.c.id == "warlock" && P.rig != null && P.rig.umbra != null; } }
        /// is this her own colour, in her hands just now
        public static bool Mine(Color c) { if (!On) return false; if (c == Fx.Hex) return true; var k = Fight.P.col; return c == k; }
        /// these lights of Owen's have a counterpart here
        public static bool Leads(string m) { if (!On) return false; switch (m) { case "xk0": case "xT5": case "xT3": case "xT4": case "xT6": case "x3": case "xk1": case "xT7": case "xT9": return true; } return false; }
        /// asked where a beam strikes: true, it has been drawn
        public static bool Draws(string m, Hero p, Foe f) { if (!Leads(m) || m == "xT3") return false; if (f != null && (m == "xk0" || m == "xT5")) { Beat(m, p, f); WarlockLook.Small(); } return true; }

        // ---- colours and small sums ----
        static readonly Color VI = new Color(.86f, .13f, .62f), DK = new Color(.045f, .012f, .075f), LT = new Color(1, .72f, .95f), Glow = new Color(1, .18f, .72f), Straw = new Color(.42f, .27f, .20f); static int E { get { return Crimson.Element; } }
        const float Pi2 = 6.2832f; static float C(float x) { return Mathf.Clamp01(x); } static float Es(float x) { x = C(x); return x * x * (3 - 2 * x); } static float Eo(float x) { x = 1 - C(x); return 1 - x * x * x; } static float Sin(float x) { return Mathf.Sin(x); } static float Cos(float x) { return Mathf.Cos(x); } static float Ex(float x) { return Mathf.Exp(x); }
        static V3 V(float x, float y, float z) { return new V3(x, y, z); } static V3 Up(float y) { return new V3(0, y, 0); } static V3 Dir(float a, float r = 1) { return new V3(Sin(a) * r, 0, Cos(a) * r); } static float R(float a, float b) { return UnityEngine.Random.Range(a, b); } static float Seed { get { return R(0, 40); } }
        static V3 Nz(V3 v) { float l = v.magnitude; return l > 1e-6f ? v / l : V3.zero; }
        // chance that stays the same for the same thing in every picture
        static float H(float s, float i) { float x = Sin((s * 13.13f + i * 7.77f) * 1.271f + 311.7f) * 4375.85453f; return x - Mathf.Floor(x); }
        static V3 Ball(float s, float i) { float z = H(s, i) * 2 - 1, a = H(s, i + .3f) * 6.283f, r = Mathf.Sqrt(Mathf.Max(0, 1 - z * z)); return V(r * Cos(a), z, r * Sin(a)); }
        static void Side(V3 f, out V3 s, out V3 v) { s = V3.Cross(f, V(0, 1, .0013f)).normalized; v = V3.Cross(s, f); }
        static V3 Eye { get { return Cam.C ? Cam.C.transform.position : V(0, 2, -5); } } static float T { get { return Fight.T; } }
        static V3 Bez(V3 a, V3 b, V3 c, float u) { float v = 1 - u; return a * (v * v) + b * (2 * u * v) + c * (u * u); }
        static V3 Lay(V3 p, float h = .03f) { p.y = Wild.Y(p.x, p.z) + h; return p; }

        // ---- strokes ----
        static void Wedge(V3 a, V3 b, float wa, float wb, Color c, float k) { if (k > .01f) Fx.Strip(a, b, wa, wb, c, C(k), C(k), false); }
        static void Spike(V3 p, V3 d, float l, float w, float k = 1) { Wedge(p, p + d * l, w, .002f, DK, k); Wedge(p + d * (l * .1f), p + d * (l * .98f), w * .42f, .001f, VI, k * .9f); }
        /// a ribbon of ink along any line; it turns about itself on the way
        public static void Band(Func<float, V3> at, Func<float, float> wide, float a, float seed, int n)
        {
            if (a <= .02f) return; a = C(a); V3 pa = V3.zero, pb = pa, q = pa, p0 = at(0), p1 = p0; float L = 0, py = 0; for (int i = 0; i <= n; i++)
            {
                float u = i / (float)n; var p = p1; var nx = i < n ? at((i + 1f) / n) : p; var w = (nx - p0).normalized; p0 = p; p1 = nx; var s = V3.Cross(w, V(0, 1, .001f)).normalized; var y = V3.Cross(s, w); float g = u * 4.2f + seed; if (i > 0) L += (p - q).magnitude; q = p; var e = (y * (Cos(g) * .9f + .35f) + s * Sin(g)) * (wide(u) * Hue.Now.W /* MASTERY */); var x = p - e; var z = p + e; if (i > 0) Fx.Paint(E, pa, pb, x, z, py, L, VI, a, a, seed); pa = x; pb = z; py = L;
            }
        }
        static void Ring(V3 p, float r, float w, float k, float sd, float spin = 0, float tl = 0, int n = 22) { if (k > .02f && r > .01f) Band(u => { float g = u * Pi2 + spin; return p + V(Sin(g) * r, Sin(g + sd) * r * tl, Cos(g) * r); }, u => w, k, sd, n); }
        static void Link(V3 a, V3 b, float w, float k, float sd, float amp, int n = 2) { var f = b - a; float D = f.magnitude; if (D < .05f) return; V3 s, v; Side(f / D, out s, out v); for (int i = 0; i < n; i++) { int j = i; Band(u => { float g = u * D * 1.3f - T * 7 + j * 6.283f / n + sd, e = amp * Sin(u * Mathf.PI); return V3.Lerp(a, b, u) + s * (Cos(g) * e) + v * (Sin(g) * e); }, u => w * (.55f + .45f * Sin(u * Mathf.PI)), k, sd + i * 4, Mathf.Min(30, 8 + Mathf.RoundToInt(D * 3.4f))); } }
        // one of the flying bits, drawn anew in every picture: 5 smoke, 6 spark, 8 drop
        static void Bit(int kind, V3 p, V3 v, float size, float u, float al = 1)
        {
            if (u >= 1 || u < 0) return; if (kind == 5) { Fx.Dot(p, size * (.5f + 1.6f * u), DK, al * .85f * Sin(Mathf.Min(1, u * 1.1f + .1f) * Mathf.PI), false); return; }
            var F = (p - Eye); float D = F.magnitude; F /= Mathf.Max(.01f, D); var m = v - F * V3.Dot(v, F); float sp = m.magnitude; var d = sp > .05f ? m / sp : V3.up; if (kind == 6) { float s = Mathf.Min(size * .34f * (1 - u * u), D * .0045f), l = s * (3.2f + Mathf.Min(sp * .55f, 7)); Fx.Strip(p - d * l, p + d * l, s * .3f, s, u < .3f ? LT : VI, al, al, true); }
            else { float s = Mathf.Min(size * .62f * (1 - u * u * .75f), D * .012f), l = s * (1.7f + Mathf.Min(sp * .22f, 3)); Wedge(p - d * l, p + d * l * .8f, s * .35f, s, VI, al); Wedge(p - d * l * .7f, p + d * l * .6f, s * .15f, s * .6f, DK, al); }
        }
        static void Wisps(V3 p, float r0, float r1, int n, float t, float l, float sd, float h = .6f) { for (int i = 0; i < n; i++) { float L = .5f + .4f * H(sd, i), t0 = H(sd, i + .4f) * Mathf.Max(.01f, l - L), k = (t - t0) / L; if (k < 0 || k > 1) continue; float g = H(sd, i + .7f) * 6.28f + k * 1.9f, r = r0 + (r1 - r0) * k, y = h * H(sd, i + .2f) * (r1 < r0 ? 1 : k); Bit(i % 3 > 0 ? 6 : 5, p + V(Sin(g) * r, .06f + y, Cos(g) * r), V(Cos(g) * 2 + Sin(g) * (r1 - r0), 0, -Sin(g) * 2 + Cos(g) * (r1 - r0)), i % 3 > 0 ? .055f : .18f, k, i % 3 > 0 ? 1 : .45f); } }
        // a cloud out of the particle simulation: once, in the first picture in which t is not before its time
        static float DT; static void Puff(int e, V3 at, V3 v, float rad, float spread, int n, float t, float size, float life, float a = 1) { if (t < 0 || t - DT >= 0) return; Flow.Puff(e, at, v, rad, spread, e == 6 ? n * 2 : n, e == 5 ? DK : VI, e == 5 ? size * 15.5f : size / .056f, life / (e == 5 ? .9f : e == 8 ? .52f : .85f), e == 5 ? Mathf.Min(a, .46f) : a); } /* smoke of more than one half is drawn as solid balls (SpireFlow.shader) */
        static void Shine(V3 p, float r, float t, float l = .3f, float k = .7f) { if (t < 0 || t - DT >= 0) return; Fx.Light(p, r, Glow, l, k); }
        static void Disc(V3 p, float r, float a, float rim = .55f) { if (a <= .02f || r < .03f) return; var g = p + Up(.02f); Fx.Ring(g, 0, r * .72f, new Color(.03f, .004f, .045f), a, a, false); Fx.Ring(g, r * .70f, r, new Color(.30f, .03f, .24f), a, a * rim, false); }

        // round bodies: a mesh of their own, dark, with her light on the rim
        static readonly List<V3> tp = new List<V3>(); static readonly List<Color> tc = new List<Color>(); static readonly List<Vector4> tu = new List<Vector4>(); static readonly List<int> ti = new List<int>(); static Mesh tm; static GameObject tg;
        static void Face(V3 a, V3 b, V3 c, Color ka, Color kb, Color kc, float A) { if (tp.Count > 60000) return; int n = tp.Count; ka.a = kb.a = kc.a = A; tp.Add(a); tp.Add(b); tp.Add(c); tc.Add(ka); tc.Add(kb); tc.Add(kc); var u = new Vector4(.5f, .5f, 1, 0); tu.Add(u); tu.Add(u); tu.Add(u); ti.Add(n); ti.Add(n + 1); ti.Add(n + 2); }
        /// at the end of everything that is drawn in a picture (Fx.Draw)
        public static void Flush()
        {
            if (tp.Count == 0) { if (tm && tm.vertexCount > 0) tm.Clear(); return; } if (!tg) { tg = new GameObject("fx umbra"); tm = new Mesh { name = "fx umbra", indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 }; tm.MarkDynamic(); tg.AddComponent<MeshFilter>().sharedMesh = tm; var r = tg.AddComponent<MeshRenderer>(); r.sharedMaterial = new Material(Mats.Over) { name = "umbra", renderQueue = 2999 }; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.receiveShadows = false; }
            tm.Clear(); tm.SetVertices(tp); tm.SetColors(tc); tm.SetUVs(0, tu); tm.SetTriangles(ti, 0); tm.bounds = new Bounds(V3.zero, V3.one * 4000); tp.Clear(); tc.Clear(); tu.Clear(); ti.Clear();
        }
        static V3[] rowA = new V3[16], rowB = new V3[16]; static Color[] colA = new Color[16], colB = new Color[16]; static float[] seeA = new float[16], seeB = new float[16];
        static void Tube(Func<float, V3> at, Func<float, float> rad, int n, int m, float A = 1, Color? bas = null, Color? rim = null, float pw = 2.2f)
        {
            Color B = bas ?? DK, K = rim ?? VI; var eye = Eye; V3 s0 = V3.zero; for (int i = 0; i <= n; i++)
            {
                float u = i / (float)n; var p = at(u); var d = Nz(at(Mathf.Min(1, u + .02f)) - at(Mathf.Max(0, u - .02f))); var s = i > 0 ? Nz(s0 - d * V3.Dot(s0, d)) : Mathf.Abs(d.y) > .8f ? Nz(V3.Cross(d, V(0, .0013f, 1))) : Nz(V3.Cross(d, V(0, 1, .0013f))); s0 = s; var v = V3.Cross(s, d); float r = rad(u);
                for (int j = 0; j < m; j++) { float g = j * Pi2 / m; var nn = s * Cos(g) + v * Sin(g); var q = p + nn * r; float f = V3.Dot(nn, Nz(eye - q)), k = Mathf.Pow(C(1 - f), pw) * (.75f + .35f * nn.y); rowB[j] = q; colB[j] = Color.Lerp(B, K, C(k)); seeB[j] = f; }
                if ((i == 0 || i == n) && r > .004f) { var c = p + d * ((i > 0 ? 1 : -1) * r * .75f); var kc = Color.Lerp(B, K, .1f); for (int j = 0; j < m; j++) { int j2 = (j + 1) % m; if (seeB[j] + seeB[j2] < -.9f) continue; Face(c, rowB[j], rowB[j2], kc, colB[j], colB[j2], A); } }
                if (i > 0) for (int j = 0; j < m; j++) { int j2 = (j + 1) % m; if (seeA[j] + seeA[j2] + seeB[j] + seeB[j2] < -.35f) continue; Face(rowA[j], rowA[j2], rowB[j2], colA[j], colA[j2], colB[j2], A); Face(rowA[j], rowB[j2], rowB[j], colA[j], colB[j2], colB[j], A); }
                var ta = rowA; rowA = rowB; rowB = ta; var tb = colA; colA = colB; colB = tb; var te = seeA; seeA = seeB; seeB = te;
            }
        }

        // ---- something that lives for a while and is drawn from its age ----
        class Ob { public float l = 1, r = 1, z = 1, y, w, h, len, sd, prev = -1, yaw, a; public int n; public bool big; public V3 p, to; public Func<V3> from, live, tgt; public List<V3> S; public List<float> ST; public List<V3> tos; }
        static Ob Run(float life, Ob o, Action<Ob, float> f) { if (o.sd == 0) o.sd = Seed; Fx.Add(life, k => { float t = k * life; DT = t - o.prev; o.prev = t; f(o, t); }); return o; }

        // ================ the pictures ================
        static void Glyphs(V3 p, float r, int n, float A, float spin, float h = .09f, bool up = true)
        {
            if (A < .03f) return; for (int i = 0; i < n; i++)
            {
                float a = spin + i * Pi2 / n; var c = p + Dir(a, r); V3 s = V(Cos(a), 0, -Sin(a)), u = up ? V3.up : Dir(a); var col = i % 3 > 0 ? VI : LT; var L = Runes[i % 6]; for (int j = 0; j < L.Length; j += 4) { V3 q0 = c + s * (L[j] * h) + u * (L[j + 1] * h), q1 = c + s * (L[j + 2] * h) + u * (L[j + 3] * h); if (up) Wedge(q0, q1, h * .17f, h * .07f, col, A); else Fx.Flat(q0, q1, h * .14f, col, A, A, false); }
            }
        }
        // six signs, line by line
        static readonly float[][] Runes = { new[] { 0, -.9f, 0, .9f, 0, .25f, .42f, .62f, 0, -.25f, -.42f, .12f }, new[] { 0, .85f, .34f, .35f, .34f, .35f, 0, -.1f, 0, -.1f, -.34f, .35f, -.34f, .35f, 0, .85f, 0, -.1f, 0, -.9f }, new[] { 0, -.9f, 0, .15f, 0, .15f, .42f, .85f, 0, .15f, -.42f, .85f, -.22f, -.45f, .22f, -.6f }, new[] { .3f, .85f, -.25f, .35f, -.25f, .35f, .25f, -.15f, .25f, -.15f, -.12f, -.9f, -.4f, -.35f, -.28f, -.35f }, new[] { -.4f, -.75f, .4f, .75f, -.1f, .55f, -.38f, .15f, .1f, -.55f, .38f, -.15f }, new[] { -.05f, .9f, .32f, .45f, .32f, .45f, .32f, -.35f, .32f, -.35f, -.05f, -.8f, -.34f, .05f, .02f, .05f } };
        static void Crack(V3 o, float r0, int n, float sd, float t, float l)
        {
            float k = t / l; if (k >= 1 || k < 0) return; float A = 1 - k * k, g = Eo(t * 7), w = Mathf.Sqrt(r0); for (int i = 0; i < n; i++) { float a = sd + i * Pi2 / n + .4f * H(sd, i), r = r0 * (.6f + .5f * H(sd, i + .3f)) * g; var q = o + Up(.03f); for (int j = 0; j < 4; j++) { float h = a + (H(sd, i + j * .17f) - .5f) * 1.1f; var e = q + Dir(h, r / 4); Fx.Flat(q, e, .042f * (1 - (j + .5f) / 4) * w + .002f, DK, A, A, false); Fx.Flat(q + Up(.008f), e + Up(.008f), .016f * (1 - (j + .5f) / 4) * w + .001f, VI, A * (1 - k * .6f), A * (1 - k * .6f), false); q = e; } }
        }
        static void Crackle(V3 p, float r, float sd, float t, int n = 9) { if (t < 0) return; Crack(p, r, n, sd, t, 1.1f); Puff(8, p + Up(.05f), Up(2.4f), .3f * r, 2.6f * r, Mathf.RoundToInt(16 * r), t, .040f, .7f); Puff(6, p + Up(.05f), Up(2.2f), .3f * r, 2.4f * r, Mathf.RoundToInt(18 * r), t, .055f, .6f); Shine(p + Up(.6f), 2.5f + r * 1.6f, t, .35f, .6f); }
        static void Bloom(V3 p, bool big, float sd, float t)
        {
            const float l = .55f; float k = t / l, z = big ? 1.25f : .8f; if (k < 0 || k >= 1) return; for (int i = 0; i < (big ? 9 : 6); i++) { var b = Nz(Ball(sd, i) + Up(.25f)); V3 s, v; Side(b, out s, out v); int j = i; Band(u => { float r = z * (.12f + .85f * u * Eo(t * 6)) + .25f * k, g = u * 1.9f * (j % 2 > 0 ? 1 : -1); return p + b * (r * Cos(g * .6f)) + s * (r * Sin(g * .6f)); }, u => .040f * z * (1 - u) + .003f, 1 - k * k, sd + i * 3, 10); }
            Ring(p, z * (.25f + .9f * Eo(k * 1.3f)), .030f * z * (1 - k), 1 - k, sd, t * 3, .35f); Bit(5, p, V3.zero, .5f * z, k, .6f); Shine(p, big ? 4.5f : 3, t, .25f, big ? .9f : .5f);
        }
        static void Slash(V3 at, bool big, float sd, float t)
        {
            float L = big ? .30f : .20f; if (t < 0 || t >= L) return; float k = t / L, th = Mathf.Pow(1 - k, .9f), z = (big ? 1.25f : .8f) * (k < .14f ? .6f + k * 4 : 1.16f + k * .12f); var cam = Cam.C ? Cam.C.transform : null; if (!cam) return; var e = Nz(cam.position - at); var p = at + e * .5f; float an = (H(sd, 1) - .5f) * 1.5f + (H(sd, 2) < .5f ? 0 : Mathf.PI / 2);
            for (int j = 0; j < (big ? 2 : 1); j++) for (int s = -1; s < 2; s += 2) { float g = an + j * 1.35f; var d = (cam.right * Cos(g) + cam.up * Sin(g)) * s; float w = (j > 0 ? .055f : .105f) * z * th; Wedge(p, p + d * z, w * 1.42f, .003f, VI, .95f * th); Wedge(p + e * .02f, p + d * (z * .96f) + e * .02f, w * .98f, .002f, DK, 1); if (j == 0) Wedge(p + e * .04f, p + d * (z * .55f) + e * .04f, w * .2f, .002f, LT, th); }
        }
        static void Struck(V3 p, float yaw, bool big, float sd, float t) { if (t < 0) return; var f = Dir(yaw); Puff(8, p, f * (big ? 7.5f : 4.6f) + Up(big ? 2.4f : 1.4f), .1f, big ? 5 : 2.8f, big ? 60 : 20, t, .030f, .6f); Puff(8, p, f * (big ? 5 : 3) + Up(big ? 2.2f : 1.2f), .08f, big ? 3.6f : 2, big ? 14 : 5, t, .078f, .7f); Puff(6, p, f * (big ? 6.5f : 4.2f), .12f, big ? 6 : 3.2f, big ? 40 : 16, t, .06f, .42f); Puff(5, p, f * 1.6f, .1f, .8f, big ? 6 : 3, t, .34f, .5f, .25f); Slash(p, big, sd, t); Bloom(p, big, sd + 1, t); }

        // ---- asked by Fx where something of hers flashes ----
        public static void Hit(V3 at, float yaw, bool big) { Run(.6f, new Ob(), (o, t) => Struck(at, yaw, big, o.sd, t)); }
        public static void Burst(V3 at, int n, float v, float l) { if (n > 7) Fx.Light(at, 2.8f, Glow, .3f, .45f); Flow.Puff(6, at, Up(v * .25f), .15f, v * .75f, n * 6, VI, 1, Mathf.Clamp(l * 1.5f, .5f, 2)); Flow.Puff(8, at, Up(v * .3f), .12f, v * .6f, n * 2, VI, .8f); if (n > 3) Flow.Puff(5, at, Up(.4f), .2f, .7f, Mathf.Min(8, n / 3), DK, 6, .6f, .3f); }
        public static void Shock(V3 at, float r, float l = .45f)
        {
            Fx.Light(at + Up(.8f), r * 1.3f, Glow, l, .5f); Flow.Ring(6, at, r * .3f, r * 2.4f, r, (int)(r * r * 12 + 40), VI, 1.1f); Flow.Ring(8, at + Up(.1f), r * .3f, r * 1.9f, r * 1.4f, (int)(r * 18), VI, .9f); Flow.Smoke(at, r * .35f, r, (int)(r * 9), DK, .32f); Flow.Blast(at, r * 1.6f, 30 * Mathf.Sqrt(r), r > 3 ? 10 : 0);
            Run(l * 1.25f, new Ob { r = r, p = at + Up(.05f) }, (o, t) => { float k = t / (l * 1.25f), W = r * Eo(k); int n = r > 3 ? 5 : 3; for (int i = 0; i < n; i++) { float g = o.sd + i * 6.283f / n + .35f * Sin(o.sd * 3 + i * 5), z = .8f + .2f * Sin(o.sd + i * 2.6f); Fx.Arc(o.p + Up(.05f), g + k * .5f, W * z, 6.283f / n * (.62f + .18f * Sin(o.sd * 2 + i)), i % 2 > 0 ? -.05f : .05f, VI, 1 - k * k, Mathf.Min(1, k * 5 + .3f), o.sd + i * 3, Mathf.Min(.20f, .4f / Mathf.Max(.6f, W))); } });
        }
        public static void Sweep(V3 at, float yaw, float r, float arc, float tilt, float l) { Claw(at, yaw, r * .8f, tilt >= 0 ? -1 : 1, .35f, 4, false); Fx.Light(at + Dir(yaw, r * .6f), r * 1.2f, Glow, l, .5f); }
        public static void Beam(Func<V3> a, Func<V3> b, float l) { Run(l, new Ob(), (o, t) => { V3 p = a(), q = b(); float k = 1 - t / l; Link(p, q, .045f, k, o.sd, .12f, 2); Bit(5, q, V3.zero, .3f, .4f, k); }); }

        // ---- what her hands and her body leave ----
        static void Halo(Ob o, float t) { float A = C(t * 6) * C((o.l - t) * 5), R = o.r * (.7f + .3f * Eo(t * 4)); var p = o.live() + Up(o.y); Glyphs(p, R, o.n, A * .95f, t * o.w, .095f); Ring(p - Up(.1f), R, .016f, A * .9f, o.sd, t * 2, .04f); }
        static void Howlring(Ob o, float t) { float k = t / .45f; if (k < 1) { var f = Dir(o.yaw); V3 a, u; Side(f, out a, out u); for (int i = 0; i < 3; i++) { float r = o.r * (.15f + Eo(k * 1.2f - i * .12f) * (1 - .2f * i)); var c = o.p + f * (.15f + .35f * i * Eo(k)); int j = i; if (r > .02f) Band(x => { float g = x * Pi2 + j + t * 4; return c + a * (Cos(g) * r) + u * (Sin(g) * r); }, x => .040f * (1 - k) * o.r, 1 - k * k, o.sd + i * 3, 24); } } Puff(6, o.p, Dir(o.yaw, 4), .1f, 4, 26, t, .055f, .45f); Puff(8, o.p, Dir(o.yaw, 3), .1f, 4, 16, t, .040f, .5f); Shine(o.p, 3, t, .25f, .7f); }
        static V3 Past(Ob o, float x) { int i = o.S.Count - 1; while (i > 0 && o.ST[i - 1] > x) i--; var b = o.S[i]; if (i == 0) return b; float t0 = o.ST[i - 1], t1 = o.ST[i], u = t1 > t0 ? C((x - t0) / (t1 - t0)) : 1; return V3.Lerp(o.S[i - 1], b, u); }
        static void Trail(Ob o, float t)
        {
            if (o.S == null) { o.S = new List<V3>(); o.ST = new List<float>(); } if (t <= o.l + .02f && (o.S.Count == 0 || t > o.ST[o.ST.Count - 1])) { var q = o.from(); if (o.S.Count > 0 && (q - o.S[o.S.Count - 1]).magnitude > 1.2f) { o.S.Clear(); o.ST.Clear(); } var was = o.S.Count > 0 ? o.S[o.S.Count - 1] : q; o.S.Add(q); o.ST.Add(t); var way = q - was; if (way.magnitude > .03f) { Flow.Line(6, was, q, Nz(way) * 2, .03f, 1, Mathf.Clamp((int)(way.magnitude * 26), 1, 9), VI, .9f, .6f); if (H(o.sd, t) < .3f) Flow.Puff(8, q, Nz(way) * 2.4f, .03f, .9f, 1, VI, 1, .9f); } }
            float e = Mathf.Min(t, o.l), s0 = Mathf.Max(o.ST[0], e - o.len), k = t > o.l ? 1 - (t - o.l) / .30f : 1; if (k <= 0 || e - s0 < .012f || o.S.Count < 2) return; for (int i = 0; i < o.n; i++) { float q = i - (o.n - 1) / 2f; Band(u => { float x = s0 + (e - s0) * u; var p = Past(o, x); var d = Nz(Past(o, x + .02f) - Past(o, x - .02f)); V3 s, v; Side(d, out s, out v); return p + s * (q * .035f * o.z) + v * (q * .050f * o.z); }, u => (.004f + .034f * Mathf.Pow(Sin(C(u * .94f + .03f) * Mathf.PI), .8f)) * (1 - .15f * Mathf.Abs(q)) * o.z, k * k, o.sd + i * 3, 16); }
        }
        static void Gather(Ob o, float t) { float l = o.l; if (t >= l + .1f) return; var p = o.from(); float k = C(t / l), z = o.z; for (int i = 0; i < 24; i++) { float t0 = i / 24f * l * .9f, tt = t - t0, L = .22f + .1f * H(o.sd, i); if (tt < 0 || tt > L) continue; var b = Ball(o.sd, i); float r = .55f * z * Mathf.Pow(1 - tt / L, 1.3f); Bit(i % 3 > 0 ? 6 : 5, p + b * r, b * -3, i % 3 > 0 ? .042f : .12f, tt / L * .7f, i % 3 > 0 ? 1 : .4f); } for (int i = 0; i < 3; i++) { int j = i; Band(u => { float g = t * 11 + j * 2.094f + u * 2.6f, r = (.05f + .1f * k) * z * (1 - .35f * u); return p + V(Sin(g) * r, (u - .5f) * .13f * z, Cos(g) * r); }, u => .006f + .020f * z * k * Sin(u * Mathf.PI), C(t * 8) * C((l + .1f - t) * 10), o.sd + i * 3, 10); } Bit(5, p, V3.zero, .2f * z * (.4f + .6f * k), .35f, .7f); Fx.Dot(p, .10f * z * k, Glow, .5f * k); }
        static void Lift(V3 p, float r, float sd, float t) { const float l = .95f; float k = t / l; if (k < 1) for (int i = 0; i < 4; i++) { int j = i; Band(u => { float g = sd + j * 1.571f + u * 2.6f + t * 2.2f, R = r * (.72f - .34f * u) * (1 - .25f * k); return p + V(Sin(g) * R, .04f + 1.35f * u * C(t * 3) + .35f * t, Cos(g) * R); }, u => .012f + .035f * Sin(u * Mathf.PI), (1 - k * k) * C(t * 9), sd + i * 4, 16); } Puff(6, p + Up(.1f), Up(2.4f), .4f, 1, 16, t, .045f, .8f); }
        static void Shade(V3 p, float r, bool low) { float y = low ? .12f : .85f; Flow.Puff(5, p + Up(y), Up(.25f), .35f * r, low ? .8f : 1.2f * r, low ? 9 : 16, DK, low ? 4 : 5.2f, .65f, low ? .42f : .40f); Flow.Puff(6, p + Up(y), Up(.9f), .25f, 2.6f * r, low ? 14 : 34, VI, .9f, .7f); Flow.Puff(8, p + Up(y), Up(1), .2f, 2.2f * r, low ? 5 : 12, VI, .65f, 1); }
        static void Sigil(V3 p, float r, float l, float sd, float t)
        {
            if (t >= l) return; float A = C(t * 6) * C((l - t) * 4), R = r * (.55f + .45f * (1 - Ex(-7 * t))); var c = p + Up(.05f); Action<V3, V3, float> ln = (a, b, w) => { Fx.Flat(a, b, w, VI, A * .9f, A * .9f, false); Fx.Flat(a + Up(.004f), b + Up(.004f), w * .35f, LT, A, A, false); }; float z = Mathf.Clamp(r, .7f, 2.2f);
            foreach (var q in new[] { V(1, .011f, 40), V(.8f, .007f, 34), V(.36f, .006f, 20) }) for (int i = 0; i < q.z; i++) ln(c + Dir(i / q.z * Pi2, R * q.x), c + Dir((i + 1.03f) / q.z * Pi2, R * q.x), q.y * z); for (int i = 0; i < 7; i++) { float g = t * .8f + i * Pi2 / 7; ln(c + Dir(g, R * .8f), c + Dir(g + 3 * Pi2 / 7, R * .8f), .006f * z); } for (int i = 0; i < 14; i++) { float g = -t * .6f + i * Pi2 / 14; ln(c + Dir(g, R * .85f), c + Dir(g + (i % 3 - 1) * .05f, R * .96f), .007f * z); } for (int i = 0; i < 18; i++) { float tt = Mathf.Repeat(t + i * .071f, .9f); if (t > tt * .5f) Bit(6, c + Dir(H(sd, i) * 6.28f, R * H(sd, i + .4f)) + Up(tt * .9f), Up(.9f), .035f, tt / .9f, A); }
        }
        static void Claw(V3 p, float yaw, float r, float dir, float tilt, int n, bool up) { var f = Dir(yaw); var s = V(f.z, 0, -f.x); Run(.42f, new Ob(), (o, t) => { float k = t / .42f, go = C(t * 9), A = 1 - k * k; for (int i = 0; i < n; i++) { float q = i - (n - 1) / 2f, c = q * .17f * r; Band(u => { float g = (u * go - .5f) * 2.1f, x = Sin(g) * r * dir, y = (up ? Sin(g) * .9f : (u - .5f) * -tilt) * r + (up ? 0 : c), z = Cos(g) * r * .75f + .25f; return p + s * (up ? c * 1.3f : x) + f * (z * (1 - .12f * Mathf.Abs(q))) + Up(y); }, u => .006f + (.040f - .006f * Mathf.Abs(q)) * r * Sin(C(u * 1.05f) * Mathf.PI), A, o.sd + i * 3, 18); } }); }
        /// dark talons that come up out of the ground round a place and close over it
        public static void Rise(V3 p, float r, float h, int n, float yaw, bool shock = true) { if (shock) Shock(p, r * 1.25f, .4f); Run(.95f, new Ob(), (o, t) => { for (int i = 0; i < n; i++) { float d0 = i * .022f, tt = C((t - d0) * 7), bk = C((t - .45f - d0) * 3.2f), q = 1 - tt, hh = (1 - q * q * q) * (1 - bk * bk), g = yaw + i * Pi2 / n + .3f * H(o.sd, i), R = r * (.62f + .1f * H(o.sd, i + .3f)), Hh = h * (.8f + .4f * H(o.sd, i + .6f)) * hh; if (Hh > .03f) Band(u => { float w = R * (1 - .95f * u * u * u) - .1f * r * Sin(u * 3); return p + V(Sin(g) * w, Hh * u, Cos(g) * w); }, u => (.105f * Mathf.Pow(1 - u, .8f) + .004f) * r * (.5f + .5f * hh), 1, o.sd + i * 3, 12); } }); }
        static void Pages(Ob o, float t)
        {
            float l = o.l; if (o.S == null) { o.S = new List<V3>(); o.ST = new List<float>(); } for (int i = o.S.Count; i < o.n && t >= i / (float)o.n * l * .45f; i++) { o.S.Add(o.from()); o.ST.Add(t); } for (int i = 0; i < o.S.Count; i++)
            {
                float tt = t - o.ST[i]; if (tt > l * .9f) continue; float g = o.sd + i * 2.4f + tt * (5.2f - 2 * tt), r = o.r * (.25f + .75f * (1 - Ex(-3 * tt))); var c = o.S[i] + V(Sin(g) * r, .1f + tt * (.55f + .5f * H(o.sd, i)), Cos(g) * r); float A = C((l * .9f - tt) * 5), a = tt * 9 + i; var U = Nz(V(Cos(g) * Cos(a), Sin(a), -Sin(g) * Cos(a))); var W = Nz(V3.Cross(U, V(Sin(g), .4f, Cos(g)))); var N = Nz(V3.Cross(U, W)); float li = .62f + .38f * Mathf.Abs(N.y * .7f + N.x * .3f); Func<float, float, V3> q = (x, y) => c + U * (x * .058f) + W * (y * .080f) + N * (.02f * Cos(x * 1.5f + i)); Action<float, float, float, float, Color, float, float> quad = (x0, x1, y0, y1, co, k, e) => { V3 p0 = q(x0, y0) + N * e, p1 = q(x1, y0) + N * e, p2 = q(x1, y1) + N * e, p3 = q(x0, y1) + N * e; Face(p0, p1, p2, co, co, co, k); Face(p0, p2, p3, co, co, co, k); };
                var paper = new Color(.93f * li, .84f * li, .76f * li); var words = new Color(.36f * A, .08f * A, .34f * A); for (float x = -1; x < 1; x += .5f) quad(x, x + .5f, -1, 1, paper, A, 0); float side = V3.Dot(N, Eye - c) > 0 ? .002f : -.002f; for (int y = 0; y < 5; y++) quad(-.72f, .72f - .4f * H(o.sd + i, y), -.66f + y * .3f, -.6f + y * .3f, words, A * .85f, side);
            }
        }
        static void Howl(V3 c, float r, float sd, float t)
        {
            var h = c + Up(1.45f); for (int i = 0; i < 5; i++) { float tt = t - i * .085f, k = tt / .62f; if (k < 0 || k > 1) continue; float q = r * Eo(k), a = 1 - k * k; Fx.Arc(c + Up(.35f + .25f * i), sd + i * 2.1f + k * .6f, q * (.72f + .07f * i), 4.9f, (i % 2 > 0 ? 1 : -1) * .07f, VI, a, Mathf.Min(1, k * 6 + .3f), sd + i * 3, Mathf.Min(.13f, .35f / Mathf.Max(.5f, q))); }
            for (int i = 0; i < 16; i++) { float g = sd + i * .3927f, k = t / .75f; if (k >= 1) break; int j = i; Band(u => { float q = .35f + r * Eo(k * 1.2f) * (.35f + .65f * u), w = .1f * Sin(u * 9 + t * 20); return h + V(Sin(g) * q + Cos(g) * w, (H(sd, j) - .65f) * q * .55f + .06f * Sin(u * 7 + j), Cos(g) * q - Sin(g) * w); }, u => .045f * Sin(u * 3.1f) + .003f, 1 - k * k, sd + i * 3, 12); }
            Puff(5, h, Up(.2f), .2f, 5.2f, 26, t, .36f, .8f, .55f); Puff(8, h, Up(.8f), .3f, 8, 40, t, .040f, .7f); Puff(6, h, Up(.4f), .3f, 8, 44, t, .06f, .6f); Crack(c, Mathf.Min(2.4f, r), 11, sd, t, 1); Shine(h, r * 1.6f, t, .4f, 1);
        }

        // ---- between her and somebody else ----
        class Tie { public string m; public Hero p; public Foe f; public float last, sd, born; } static readonly List<Tie> links = new List<Tie>();
        // a blow of a beam (Soul siphon, Life tether): the thread is there as long as such blows come
        static void Beat(string m, Hero p, Foe f)
        {
            links.RemoveAll(q => T > q.last + .7f || T < q.last || q.p != Fight.P); if (m == "xk0") foreach (var q in links) if (q.m == m && q.f != f) q.last = Mathf.Min(q.last, T - .3f); var o = links.Find(q => q.m == m && q.f == f && T < q.last + .5f); if (o != null) { o.last = T; return; }
            o = new Tie { m = m, p = p, f = f, last = T, born = T, sd = Seed }; links.Add(o); bool calm = m == "xT5"; var b = o; float hold = calm ? .55f : .28f; Run(30, new Ob { sd = b.sd }, (ob, t) =>
            {
                float g = Eo(t / .16f) * (1 - Es((T - b.last - hold) / .28f)); if (g <= .01f || b.p != Fight.P) return; var foe = Chest(b.f); if (calm)
                {
                    for (int q = 0; q < 2; q++) { var h = Hand(b.p.rig, q); Link(h, V3.Lerp(h, foe, g), .040f, C(g * 2), b.sd + q * 3, .12f + .04f * Sin(t * 8), 2); Ring(h, .11f, .020f, g, b.sd, t * 10, .5f, 12); }
                    for (int i = 0; i < 4; i++) Ring(foe + Up(-.55f + .34f * i), b.f.r * .6f + .14f + .05f * Sin(t * 8 + i), .030f, g, b.sd + i * 3, t * (i % 2 > 0 ? 4 : -4), .16f, 18); for (int i = 0; i < 3; i++) { float k = Mathf.Repeat(t / .42f + i / 3f, 1); var h = Hand(b.p.rig, i % 2); var p1 = V3.Lerp(foe, h, Es(k)); for (int j = 0; j < 4; j++) Bit(j % 2 > 0 ? 6 : 8, p1 + Ball(i, j) * .07f, Nz(h - foe) * 5, .055f, .2f + .12f * j, g); Ring(p1, .13f, .022f, Sin(k * 3.14f) * g, i, t * 9, .5f, 12); } Loop(foe, .8f, .15f, 14, t, b.sd, g);
                }
                else
                {
                    var h = Hand(b.p.rig, 0); var e = V3.Lerp(h, foe, g); Link(h, e, .055f, C(g * 2), b.sd, .16f, 3); Link(h, e, .022f, C(g * 2), b.sd + 9, .30f, 2); var w = Nz(h - foe); if (t > .18f) for (int i = 0; i < 5; i++) { float k = Mathf.Repeat(t / .5f + i / 5f, 1); var q = V3.Lerp(foe, h, Es(k)) + V(.14f * Sin(k * 9 + i), .14f * Cos(k * 8 + i * 2), 0); Tube(u => q + w * ((u - .5f) * .26f), u => .055f * Sin(u * 3.1416f) + .002f, 5, 7, .95f * g, new Color(.3f, .03f, .24f), LT, 1.2f); for (int j = 0; j < 3; j++) Bit(6, q - w * (.12f * j), w * 4, .05f, .2f + j * .2f, g); }
                    Loop(foe, .15f, .75f, 14, t, b.sd, g); for (int i = 0; i < 3; i++) Ring(foe + Up(-.4f + .4f * i), b.f.r * .6f + .2f + .06f * Sin(t * 6 + i * 2), .026f, C(g * 2) * .9f, b.sd + i, t * 5 * (i % 2 > 0 ? 1 : -1), .12f, 18); for (int i = 0; i < 2; i++) Ring(h, .15f + .05f * i, .018f, g, b.sd + i * 5, t * 9, .4f, 14);
                }
                if (Mathf.Repeat(t, .25f) < DT) Fx.Light(foe, 3, Glow, .3f, .45f);
            });
        }
        // wisps without a beginning and an end
        static void Loop(V3 p, float r0, float r1, int n, float t, float sd, float A) { for (int i = 0; i < n; i++) { float k = Mathf.Repeat(t / (.5f + .4f * H(sd, i)) + H(sd, i + .4f), 1), g = H(sd, i + .7f) * 6.28f + k * 1.9f, r = r0 + (r1 - r0) * k; Bit(i % 3 > 0 ? 6 : 5, p + V(Sin(g) * r, (H(sd, i + .2f) - .5f) * 1.1f, Cos(g) * r), V(Cos(g) * 2, 0, -Sin(g) * 2), i % 3 > 0 ? .055f : .18f, k, A * (i % 3 > 0 ? 1 : .45f)); } }
        static V3 Chest(Foe f) { return f.Chest + Up(f.height); }
        public static V3 Hand(Rig r, int s) { if (r != null && r.umbra != null && r.man != null) { var fwd = r.root.rotation * V3.forward; return r.root.position + Quaternion.Euler(0, Mathf.Atan2(fwd.x, fwd.z) * Mathf.Rad2Deg, 0) * r.umbra.Palm(s) * r.man.size; } return r != null && r.root ? r.root.position + Up(1.3f) : V3.zero; }

        /// a thread of a knot flies out and winds itself round where it arrives (WarlockHexes.cs, instead of its old line)
        public static void Thread(Func<V3> a, Func<V3> b, float l) { float L = Mathf.Max(l, .3f) + .35f; Run(L, new Ob(), (o, t) => { V3 p = a(), q = b(); var f = q - p; if (f.sqrMagnitude < .01f) return; V3 s, v; Side(f.normalized, out s, out v); float g = Eo(t / .18f), k = 1 - Es((t - l * .6f) / (L - l * .6f)); Band(u => V3.Lerp(p, q, u * g) + s * (.30f * Sin(u * 7 - t * 16) * (1 - g * .8f) * u) + v * (.22f * Cos(u * 6 - t * 14) * (1 - g * .8f) * u + .1f * Sin(u * 3.14f)), u => .013f + .010f * u, k, o.sd, 24); Band(u => V3.Lerp(p, q, u * g) + s * (.12f * Sin(u * 16 - t * 20) * (1 - g * .6f)) + v * (.12f * Cos(u * 16 - t * 20) * (1 - g * .6f)), u => .007f, k, o.sd + 4, 24); if (t > .14f) for (int i = 0; i < 2; i++) Ring(q + Up(-.2f + .4f * i), 1 - .62f * Es((t - .14f) / .2f), .022f, k, o.sd + i * 3, t * (i % 2 > 0 ? 9 : -9), .3f, 20); }); }
        /// the knots on somebody: as many of them circle him as he has, each a real knot, on one cord
        public static void Knots(Foe f, int n, float until, float pop) { float P = C(1 - (T - pop) * 4), late = until - T < 2 ? .45f + .55f * Mathf.Abs(Sin(T * 7)) : 1, r = f.r + .26f + .25f * P, z = .075f * (1 + .6f * P); var o = f.pos + Up(f.height + .95f * f.d.s); Ring(o, r, .014f, late * .8f, 3, T * 1.5f, .10f, 24); for (int i = 0; i < n; i++) { float g = T * 1.5f + i * 6.283f / n; var K = o + Dir(g, r) + Up(Sin(g - T * 1.5f + 3) * r * .1f); var c = Nz(Eye - K); V3 a, w; Side(c, out a, out w); K += c * .06f; Band(u => { float h = u * Pi2; return K + a * ((Sin(h) + 2 * Sin(2 * h)) * z * .33f) + w * ((Cos(h) - 2 * Cos(2 * h)) * z * .33f); }, u => .013f, late, i * 3 + 1, 22); } }
        /// Cat's cradle: the strings between two of them
        public static void String(V3 a, V3 b, float A, int no) { for (int j = 0; j < 4; j++) { V3 p = a + Up(new[] { -.65f, -.15f, .35f, .7f }[j]), q = b + Up(new[] { -.65f, -.15f, .35f, .7f }[3 - j]), w = Up(.02f * Sin(T * 22 + j * 2 + no)); Band(u => V3.Lerp(p, q, u) + w - Up(.06f * Sin(u * 3.14f)), u => .016f, A, no * 5 + j, 12); var q2 = b + Up(new[] { -.65f, -.15f, .35f, .7f }[j]); Wedge(p, q2, .007f, .007f, LT, A * .8f); Bit(6, V3.Lerp(p, q, Mathf.Repeat(T * 1.4f + j * .25f, 1)), (q - p) * 1.5f, .075f, .1f, A); } }
        /// Sic them, and wherever else somebody is marked: teeth that point at him, and runes
        public static void Mark(Foe f, float l) { Run(l, new Ob(), (o, t) => { if (!f.Hittable) return; float A = C(t * 7) * C((l - t) * 4), R = f.r, z = 1 + .8f * (1 - Eo(t * 5)); var g0 = f.pos + Up(f.height); var p = g0 + Up(2.15f * f.d.s + .28f + .05f * Sin(t * 4)); for (int q = -1; q < 2; q += 2) for (int i = 0; i < 4; i++) { float g = t * 1.4f + i * 1.5708f; Spike(p + V(Sin(g) * .32f * z, q * .2f * z, Cos(g) * .32f * z), Nz(V(-Sin(g) * .55f, -q, -Cos(g) * .55f)), .22f, .036f, A); } Ring(p, .36f * z, .024f, A, o.sd, t * 3, .05f, 22); Ring(g0 + Up(.08f), (R + .35f) * z, .030f, A, o.sd + 1, -t * 2, .01f, 28); Glyphs(g0 + Up(.06f), (R + .55f) * z, 14, A * .9f, t, .10f, false); float k = Mathf.Repeat(t, .9f) / .9f; if (t < 3 || t > l - 1) Ring(g0 + Up(2.1f * k * f.d.s), R + .12f, .018f, A * Sin(k * 3.14f) * .8f, o.sd + 3, t * 4, .05f, 20); }); }
        /// Bad breath
        public static void Breath(V3 at, float yaw, float reach)
        {
            var o0 = at + Up(1.3f); Flow.Puff(5, o0, Dir(yaw, reach * 1.6f), .2f, 1.6f, 34, DK, 6.5f, .8f, .5f); Fx.Light(o0 + Dir(yaw, reach * .4f), reach, Glow, .5f, .7f); Run(1.1f, new Ob(), (o, t) =>
            {
                const float l = .5f; for (int i = 0; i < 90; i++) { float t0 = i / 90f * l, tt = t - t0, L = .5f + .25f * H(o.sd, i); if (tt < 0 || tt > L) continue; float Y = yaw + (H(o.sd, i + .2f) - .5f) * 1.2f, sp = reach / L * (.75f + .4f * H(o.sd, i + .4f)), e = Eo(tt / L * .9f); var p = o0 + V(Sin(Y) * sp * L * e, (H(o.sd, i + .6f) - .62f) * 1.5f * e, Cos(Y) * sp * L * e); if (p.y < at.y + .05f) p.y = at.y + .05f; Bit(i % 3 == 0 ? 5 : i % 3 == 1 ? 6 : 8, p, V(Sin(Y) * sp, -.6f, Cos(Y) * sp), i % 3 == 0 ? .3f + .35f * e : .060f, tt / L, i % 3 == 0 ? .55f : 1); }
                for (int i = 0; i < 9; i++) { float t0 = i / 9f * l * .8f, tt = t - t0, k = tt / .5f; if (k < 0 || k > 1) continue; float Y = yaw + (i % 5 - 2) * .22f; int j = i; Band(u => { float r = reach * Eo(k) * (.25f + .75f * u), w = .22f * u * Sin(u * 9 + t * 14 + j); return o0 + V(Sin(Y) * r + Cos(Y) * w, -.55f * u * Eo(k) + .12f * Cos(u * 8 + t * 12 + j), Cos(Y) * r - Sin(Y) * w); }, u => .012f + .26f * u * (1 - u), 1 - k * k, o.sd + i * 3, 16); }
            });
        }
        /// Short leash: a chain of ink with a hook at its end
        public static void Chain(Func<V3> a, Func<V3> b, float l) { Fx.Light(b(), 3, Glow, .3f, .5f); Run(l, new Ob(), (o, t) => { float g = Eo(t / .16f), A = C((l - t) * 5); V3 h = a(), end = V3.Lerp(h, b(), Mathf.Max(.02f, g)), f = end - h; float L = f.magnitude; if (L < .1f) return; f /= L; V3 s, v; Side(f, out s, out v); int n = Mathf.Min(60, Mathf.RoundToInt(L * 7.5f)); float sag = .22f * (1 - g) + .10f * Sin(t * 20) * Ex(-(t - .2f) * 6) * (t > .2f ? 1 : 0); Func<float, V3> w = x => V3.Lerp(h, end, x) + v * (-sag * Sin(x * 3.14f) + .05f * Sin(x * 14 - t * 26) * (1 - g * .8f)) + s * (.05f * Cos(x * 12 - t * 22) * (1 - g * .8f)); for (int j = 0; j < n; j++) { V3 p = w(j / (float)n), q = w(Mathf.Min(1, (j + 1.25f) / n)), x = j % 2 > 0 ? s : v, m = (p + q) / 2; for (int e = -1; e < 2; e += 2) { var M = m + x * (.034f * e); Wedge(p, M, .010f, .017f, DK, A); Wedge(M, q, .017f, .010f, DK, A); Wedge(p + x * (.004f * e), M, .003f, .006f, VI, A); Wedge(M, q, .006f, .003f, j % 5 > 0 ? VI : LT, A); } } for (int j = 0; j < 3; j++) { float q = j * 2.094f + t * 3; var x = s * Cos(q) + v * Sin(q); V3 p1 = end + f * .17f + x * .15f, p2 = end + f * .02f + x * .21f; Tube(u => Bez(end, p1, p2, u), u => .022f * (1 - u) + .002f, 6, 6, A); } if (t > .16f) { for (int j = 0; j < 2; j++) Ring(end + Up(.25f * j - .1f), .34f, .028f, A, o.sd + j, t * 3, .15f, 20); Bloom(b(), false, o.sd, t - .16f); } }); }
        /// The pit: a hole with fangs that opens (open 0 to 1) and snaps (bite 0 to 1)
        public static void Mouth(V3 at, float r, float open, float bite)
        {
            float R = r * open, t = T; if (R < .05f) return; Disc(at, R, .97f); for (int i = 0; i < 3; i++) Ring(at + Up(.05f), R * (1.02f + .1f * i), .040f - .010f * i, open, 3 + i, t * (i % 2 > 0 ? -1.2f : 1.2f), .012f, 34);
            for (int i = 0; i < 20; i++) { float g = i * .31416f + .05f * Sin(t * 5 + i); var s = Dir(g); var b = at + s * (R * .98f); float L = (.42f + .18f * (i % 2)) * open * (1 + .7f * bite) * Mathf.Max(1, r * .35f); var d = Nz(-s * (.35f + 1.15f * bite) + Up(1.25f - .55f * bite)); Tube(u => b + d * (L * u) - s * (.1f * u * u * L), u => .080f * open * (1 - u * .98f) + .003f, 4, 6, 1); }
            Band(u => at + V(Sin(t * 2.2f + u * 2) * .35f * u, (.15f + .9f * u) * open * (.75f + .25f * Sin(t * 4)), Cos(t * 1.9f + u * 3) * .45f * u), u => .10f * (1 - u) + .012f, open, 7, 14); Loop(at + Up(.6f), r * 1.3f, .2f, 26, t, 5, open);
        }
        /// Two left feet: his own footprints run round him and trip him
        public static void Feet(Foe f, float l) { Run(l, new Ob(), (o, t) => { if (!f.Hittable) return; var p = f.pos; float A = C((l - t) * 4), q = Es(t / .22f), z = f.r + .35f; Disc(p, z * 1.15f * q, A * .6f); for (int i = 0; i < 3; i++) { float R = z * (1.25f - .55f * Es((t - .05f * i) / .25f)); Ring(p + Up(.06f + .13f * i), R, .024f, A * q, o.sd + i, t * (i % 2 > 0 ? 6 : -6), .12f, 22); } for (int i = 0; i < 24; i++) { float k = t - .1f - i * .09f; if (k < 0 || k > .9f) continue; float g = o.sd + i * .6283f, r = z * (.95f + .22f * Sin(i * 2.6f)); var c = p + Dir(g, r) + Up(.03f); float h = g + 1.57f + (i % 2 > 0 ? .5f : -.5f), a = C((.9f - k) * 3) * A; var d = Dir(h); var s = V(d.z, 0, -d.x); Fx.Flat(c - d * .02f, c + d * .13f, .052f, VI, a, a, false); Fx.Flat(c - d * .11f, c - d * .05f, .037f, VI, a, a, false); for (int j = 0; j < 4; j++) Fx.Flat(c + d * .15f + s * ((j - 1.5f) * .026f), c + d * .2f + s * ((j - 1.5f) * .03f), .008f, LT, a, a, false); } Crackle(p, .95f, o.sd, t - .02f); }); }
        /// Straw doll: bound straw with a face, and as many pins as have struck
        public static void Doll(V3 at, int pins, float a)
        {
            float z = Es(a), t = T, y = Cam.Yaw + Mathf.PI; if (z < .04f) return; var c = at + V(pins > 0 ? .012f * Sin(t * 60) * Ex(-Mathf.Repeat(t, .12f) * 20) : 0, .02f * Sin(t * 3), 0); float cs = Cos(y), sn = Sin(y); Func<float, float, float, V3> L = (x, h, w) => c + V((x * cs + w * sn) * z, h * z, (-x * sn + w * cs) * z); Action<V3, V3, float, float> B = (p, q, r0, r1) => Tube(u => V3.Lerp(p, q, u), u => z * (r0 + (r1 - r0) * u + .004f * Sin(u * 30)), 6, 8, 1, Straw, new Color(.95f, .62f, .66f), 1.6f);
            B(L(0, -.07f, 0), L(0, .05f, 0), .034f, .030f); Tube(u => L(0, .05f + .095f * u, 0), u => z * .046f * Mathf.Pow(Sin(C(u * .96f + .03f) * 3.1416f), .6f), 7, 9, 1, Straw, new Color(.95f, .62f, .66f), 1.6f); foreach (int x in new[] { -1, 1 }) { B(L(x * .02f, .035f, 0), L(x * .1f, .045f, 0), .013f, .010f); B(L(x * .018f, -.065f, 0), L(x * .035f, -.155f, 0), .015f, .011f); var e = L(x * .018f, .105f, .05f); for (int q = -1; q < 2; q += 2) Wedge(e + V(.007f, q * .007f, 0), e - V(.007f, q * .007f, 0), .003f, .003f, DK, 1); }
            Ring(L(0, .048f, 0), .036f * z, .006f, 1, 1, 0, .1f, 12); for (int i = 0; i < pins; i++) { float g = i * 2.4f; var q = L(.025f * Sin(g), -.03f + .02f * (i % 5), .02f); var d = Nz(V(Sin(g + y), .35f * Cos(g * 1.7f), Cos(g + y))); Wedge(q, q + d * .1f, .003f, .003f, LT, 1); Bit(6, q + d * .1f, V3.zero, .018f, .2f); } Ring(c, .24f, .010f, z, 2, t * 5, .3f, 18);
        }
        /// a pin on its way into somebody, as long as a knife there
        public static void Pin(V3 s, V3 o) { var d = Nz(s - o); Run(.75f, new Ob(), (q, t) => { float k = t < .14f ? 1 - t / .14f * (t / .14f) : 0, A = C((.75f - t) * 5); var p = o + d * (2.2f * k + .08f); var e = p + d * .95f; Tube(u => V3.Lerp(p, e, u), u => .015f + .007f * u - (u < .12f ? .012f * (1 - u / .12f) : 0), 5, 6, A, DK, LT, 1.4f); Tube(u => e + d * ((u - .5f) * .12f), u => .048f * Sin(u * 3.1416f) + .002f, 5, 8, A, new Color(.3f, .03f, .24f), LT, 1.3f); if (k > 0) Band(u => e + d * (1.1f * u), u => .05f * (1 - u), k, q.sd, 8); Slash(o, false, q.sd, t - .14f); }); }
        /// Evil eye: it hangs over its place, looks about and blinks
        public static void Eyeball(V3 at, float r, float open, V3 look, bool blink)
        {
            float t = T, W = Es(open * 1.5f), op = blink ? .05f : Es(open); if (W < .03f) return; var c = at + Up(3.5f + .06f * Sin(t * 2)); var n0 = Nz(Eye - c - Up(1.2f)); V3 a, u; Side(n0, out a, out u); Func<float, float, float, V3> Q = (x, y, z) => c + a * x + u * y + n0 * z; Func<float, float> Hh = x => Mathf.Max(.012f, .5f * op * Mathf.Pow(Mathf.Max(0, Cos(C(Mathf.Abs(x) / W) * 1.5708f)), 1.1f)); Color K0 = new Color(.52f, .10f, .42f), K1 = new Color(.10f, .02f, .13f), Kr = new Color(.05f, .01f, .08f); const int N = 22;
            for (int i = 0; i < N; i++) { float x = (i / (float)N * 2 - 1) * W, x2 = ((i + 1f) / N * 2 - 1) * W, h = Hh(x), h2 = Hh(x2); Color k = Color.Lerp(K0, K1, C(Mathf.Abs(x) / W * 1.15f)), k2 = Color.Lerp(K0, K1, C(Mathf.Abs(x2) / W * 1.15f)); for (int q = -1; q < 2; q += 2) { Face(Q(x, 0, 0), Q(x2, 0, 0), Q(x, h * q, 0), k, k2, Kr, .96f); Face(Q(x2, 0, 0), Q(x2, h2 * q, 0), Q(x, h * q, 0), k2, Kr, Kr, .96f); Wedge(Q(x, h * q, .01f), Q(x2, h2 * q, .01f), .042f, .042f, DK, 1); Wedge(Q(x, h * q, .015f), Q(x2, h2 * q, .015f), .017f, .017f, VI, 1); } }
            float lx = Mathf.Clamp(V3.Dot(look, a) * 1.6f, -.3f, .3f) + .04f * Sin(t * 1.7f), ly = Mathf.Clamp(V3.Dot(look, u) * 1.2f, -.12f, .10f), rr = Mathf.Min(.36f, .46f * op); if (op > .1f)
            {
                Func<float, float, V3> p = (g, R) => { float x = lx + Cos(g) * R, y = ly + Sin(g) * R, h = Hh(x) * .98f; return Q(x, Mathf.Clamp(y, -h, h), .02f); }; for (int i = 0; i < 26; i++) { float g = i / 26f * Pi2, g2 = (i + 1) / 26f * Pi2, w = .75f + .25f * Sin(i * 5.1f); var iris = new Color(.86f * w, .13f, .62f * w); Face(p(g, rr * .3f), p(g, rr), p(g2, rr), LT, iris, iris, 1); Face(p(g, rr * .3f), p(g2, rr), p(g2, rr * .3f), LT, iris, LT, 1); Wedge(p(g, rr), p(g2, rr), .018f, .018f, DK, 1); }
                float ph = Mathf.Min(Hh(lx) * .9f, rr * .92f); for (int q = -1; q < 2; q += 2) Wedge(Q(lx, ly * op, .03f), Q(lx, ly * op + q * ph, .03f), .065f * op, .003f, DK, 1); Wedge(Q(lx + .09f, ly + .13f * op, .035f), Q(lx + .14f, ly + .17f * op, .035f), .022f, .012f, Color.white, .9f * op);
            }
            for (int i = 0; i < 11; i++) { float x = (i / 10f * 2 - 1) * W * .92f; for (int q = -1; q < 2; q += 2) Spike(Q(x, Hh(x) * q, 0), Nz(u * q + a * (x * .9f)), .16f + .07f * Cos(x * 1.5f), .024f, W); }
            float B = op * .15f; if (op > .1f) for (int i = 0; i < 22; i++) { float x = i / 22f * Pi2 + t * .4f, x2 = x + .2856f; Face(Q(lx, 0, 0), at + Dir(x, r), at + Dir(x2, r), new Color(.8f, .3f, .7f), new Color(.55f, .07f, .42f), new Color(.55f, .07f, .42f), B * (.7f + .3f * Sin(i * 2.1f + t * 3))); } for (int i = 0; i < 24; i++) { float k = Mathf.Repeat(t * 1.1f + H(4, i), 1), x = H(4, i + .3f) * 6.28f; Bit(6, V3.Lerp(Q(lx, 0, 0), at + Dir(x, r * Mathf.Sqrt(H(4, i + .6f))), k), Up(-5), .055f, .25f, op); }
            Ring(at + Up(.06f), r, .034f, open, 3, t * .6f, .01f, 36); Glyphs(at + Up(.05f), r * .86f, 18, open * .9f, -t * .5f, .13f, false);
        }
        static void Rope_(Func<float, V3> at, float w, float A, float sd, int n) { for (int i = 0; i < 2; i++) { int j = i; Band(u => { var p = at(u); float g = u * n * 1.9f + j * 3.14f; var d = Nz(at(Mathf.Min(1, u + .01f)) - at(Mathf.Max(0, u - .01f))); V3 s, v; Side(d, out s, out v); return p + s * (Cos(g) * w * .55f) + v * (Sin(g) * w * .55f); }, u => w * .62f, A, sd + i * 5, n * 3); } }
        /// The last knot: a noose that lies round her and closes
        public static void Rope(V3 at, float R_, float l)
        {
            float close = l - .3f; var P = Fight.P; var rig = P != null ? P.rig : null; Run(l + .35f, new Ob(), (o, t) =>
            {
                float a = Es(t / .3f), A = C((l + .35f - t) * 5), k = Es((t - close) / .3f), r = R_ * (.35f + .65f * a) * (1 - k * .82f), y = 1.5f * (1 - a) + .08f + k * .95f; Rope_(u => { float g = u * Pi2 + t * (6 * (1 - a) + .6f); return at + V(Sin(g) * r, y + .1f * (1 - a) * Sin(g * 2 + t * 8) + .02f * Sin(g * 6 + t * 5), Cos(g) * r); }, .075f, A, o.sd, 34);
                if (rig != null && rig == (Fight.P != null ? Fight.P.rig : null) && t < l) { var h = Hand(rig, 0); var d = h - at; d.y = 0; d = d.magnitude > .05f ? d.normalized : V3.forward; var e = at + d * r + Up(y); Rope_(u => V3.Lerp(h, e, u) - Up(.3f * (1 - k) * Sin(u * 3.14f)), .045f, A * .9f, o.sd + 5, 12); }
                if (a > .6f) { Glyphs(at + Up(.04f), r * .90f, 26, A * (1 - k) * a, -t * .8f, .2f, false); Glyphs(at + Up(.32f), r * 1.01f, 22, A * (1 - k) * a, t * .5f, .14f); float pu = Mathf.Max(0, Sin((t - .3f) * 9)); Ring(at + Up(.06f), r * (1 + .03f * pu), .045f * pu, A * (1 - k), o.sd + 2, 0, .01f, 40); Loop(at + Up(.4f), R_ * 1.05f, R_ * .3f, 30, t, o.sd, A * (1 - k)); for (int i = 0; i < 12; i++) { float g = i * .5236f + t * .6f, h = .6f * A * (1 - k); Band(u => at + V(Sin(g + u * .4f) * r * (1 - .12f * u), h * Sin(u * 2), Cos(g + u * .4f) * r * (1 - .12f * u)), u => .045f * (1 - u) + .003f, A * (1 - k), o.sd + i, 10); } }
                if (t > l) { float s = t - l; Bloom(at + Up(1), true, o.sd, s); Puff(8, at + Up(1), Up(2), .3f, 7, 46, s, .050f, .8f); Puff(6, at + Up(1), Up(1), .3f, 7, 40, s, .060f, .7f); } if (t - DT < l && t >= l) { Shock(at, R_ * .5f, .5f); }
            });
        }
        /// Bad penny: a real coin that spins, with a tail of ink
        public static void Coin(V3 c, V3 from, V3 to, float k)
        {
            float t = T; var ax = Nz(V(Sin(t * 30), Cos(t * 34), .3f)); V3 s, v; Side(ax, out s, out v); const float r = .13f; const int n = 14; float sh = .55f + .45f * Mathf.Abs(V3.Dot(ax, Nz(Eye - c))); Color ci = new Color(.34f * sh, .07f, .32f * sh), co = new Color(.5f * sh, .12f, .44f * sh); for (int i = 0; i < n; i++) { float a = i / (float)n * Pi2, b = (i + 1f) / n * Pi2; V3 p = s * Cos(a) + v * Sin(a), q = s * Cos(b) + v * Sin(b); Face(c, c + p * r * .8f, c + q * r * .8f, ci, co, co, 1); Wedge(c + p * r * .9f, c + q * r * .9f, r * .13f, r * .13f, i % 2 > 0 ? LT : VI, 1); } Wedge(c - v * r * .45f, c + v * r * .45f, r * .09f, r * .03f, DK, 1);
            Func<float, V3> f = x => V3.Lerp(from, to, x) + Up(3.2f * x * (1 - x)); Band(u => f(Mathf.Max(0, k - .55f * (1 - u))), u => .008f + .055f * u, 1, 3, 16); Band(u => f(Mathf.Max(0, k - .38f * (1 - u))) + Up(.05f * Sin(u * 9 + t * 20)), u => .004f + .024f * u, 1, 7, 12);
        }

        // ---- what she throws ----
        /// her bolts: an open maw of dark fire with ink that spirals behind it. Their way, their reach and their harm stay as they are
        public static void Dress(Hero p, Shot s)
        {
            if (!Mine(s.c) || s.look != null || s.bare) return; s.bare = true; float sd = Seed, z = .62f + .30f * s.s, shed = 0; if (p.move != null && p.MoveName.StartsWith("x") && p.rig.umbra != null) { var h = Hand(p.rig, 0); if ((h - s.p).magnitude < 1.3f) s.p = V(s.p.x, Mathf.Lerp(s.p.y, h.y, .7f), s.p.z); } var way = new List<V3> { s.p }; var a0 = s.p; Flow.Puff(6, s.p, Up(.3f), .05f, 2.6f, 24, VI, .8f, .5f); Fx.Light(s.p, 2.6f, Glow, .2f, .7f); Run(.3f, new Ob { p = s.p }, (o, t) => { float k = t / .3f; Ring(o.p, .10f + .42f * z * Eo(k), .030f * z * (1 - k), 1 - k, o.sd, t * 9, .5f, 18); });
            s.look = q =>
            {
                if ((q.p - way[way.Count - 1]).sqrMagnitude > .01f) way.Add(q.p); if (way.Count > 26) way.RemoveAt(0); var c = q.p; float gone = (c - a0).magnitude, K = C((q.life - q.t) / .1f), t = q.t; var f = way.Count > 1 ? Nz(c - way[Mathf.Max(0, way.Count - 3)]) : Dir(q.a); if (f == V3.zero) f = Dir(q.a); V3 u, v; Side(f, out u, out v); Func<float, V3> back = d => { var pr = c; for (int i = way.Count - 1; i >= 0; i--) { float e = (way[i] - pr).magnitude; if (e >= d && e > 1e-4f) return V3.Lerp(pr, way[i], d / e); d -= e; pr = way[i]; } return pr; };
                float L = Mathf.Min(gone, 1.7f * z); Band(x => back((1 - x) * L), x => .012f + .095f * z * x * x, K, sd, 16); Band(x => back((1 - x) * L * .65f) + v * (.07f * z * Sin(x * 9 + t * 30)), x => .006f + .045f * z * x, K, sd + 5, 12); for (int i = 0; i < 3; i++) { int j = i; Band(x => { float g = x * 5 + t * 22 + j * 2.094f, r = .17f * z * Sin(x * 3.1f) + .02f; return back((1 - x) * L * .8f) + u * (Cos(g) * r) + v * (Sin(g) * r); }, x => .004f + .022f * z * x, K, sd + i * 5, 12); }
                for (int i = 0; i < 5; i++) { float g = t * 13 + i * 1.2566f + sd; var d = u * Cos(g) + v * Sin(g); Wedge(c + d * (.055f * z), c + f * (.21f * z) + d * (.10f * z), .034f * z, .002f, VI, .95f * K); Wedge(c + d * (.05f * z), c + f * (.15f * z) + d * (.075f * z), .020f * z, .001f, DK, K); } for (int i = 0; i < 4; i++) Bit(5, c - f * (i * .16f * z), V3.zero, .2f * z, .25f + i * .12f, .6f * K); Fx.Dot(c, .12f * z, Glow, .55f * K);
                shed += q.sp * Time.deltaTime; if (shed > .35f) { shed = 0; Flow.Puff(6, c, f * 1.6f, .05f, 1, 3, VI, .8f, .7f); Flow.Puff(8, c, f * 1.2f, .04f, .9f, 1, VI, .8f, 1); if (H(sd, t) < .4f) Flow.Puff(5, c, Up(.2f), .05f, .3f, 1, DK, 2.4f, .7f, .35f); }
            };
            var end = s.gone; s.gone = q => { if (end != null) end(q); var c = q.p; bool big = q.big || q.s > 2; Run(.6f, new Ob(), (o, t) => { Bloom(c, big, o.sd, t); Puff(8, c, Up(.6f), .08f, 2.6f, 14, t, .034f, .6f); }); };
        }

        // ================ the marks of a recording ================
        Umbra.Clip now; float at = -1, wake, mist; Hero own; V3 aim; Foe aimed;
        public void Stop() { now = null; at = -1; wake = 0; }
        /// one picture. g: where she stands, yaw: where she looks
        public void Tick(Rig r, Umbra w, V3 g, float yaw, float dt)
        {
            if (!Look) return; var c = w.Doing; float t = w.Frame; if (c != now || c != null && t < at - 2) { now = c; at = -1; var P = Fight.P; own = P != null && P.rig == r ? P : null; if (own != null && c != null && c.skill) aim = own.Aim(out aimed, 14); }
            if (c != null) { foreach (var e in c.fx) if (e.t > at && e.t <= t && !Evolved_(own, e, c.id) /* EVOLVE */) Call(r, e, g, yaw, c); at = t; }
            // drifting, the ground under her smokes a little; in a rush she is hardly more than that smoke
            wake -= dt; mist -= dt; if ((w.Drifts && w.Weight >= 1 || wake > 0) && mist <= 0 && dt > 0) { mist = w.Pace > 2 ? .05f : .12f; if (wake > 0) { Flow.Puff(5, g + Up(.8f), Up(.2f), .25f, .3f, 4, DK, 5.4f, .6f, .5f); Flow.Puff(6, g + Up(.85f), Up(.6f), .3f, .7f, 3, VI, .9f, .7f); } else { var b = g + Up(Mathf.Max(0, w.Up) + .06f); Flow.Puff(5, b, Up(.13f), .14f, .16f, 2, DK, 2.1f, .9f, .42f); if (R(0, 1) < .38f) Flow.Puff(6, b, Up(.55f), .15f, .1f, 1, VI, .55f, 1); } }
        }
        static readonly string[] AtTarget = { "xLA", "wl2_5", "wl2_3", "wl1_1", "wl1_8", "xT4" };
        void Call(Rig r, Umbra.Mark e, V3 g, float yaw, Umbra.Clip c)
        {
            int hd = (int)e.V("hd", 0); Func<V3> live = () => r.root ? r.root.position : g, hand = () => hd == 2 ? Tome(r) : Hand(r, hd); float R0 = e.V("r", 1), l = e.V("l", 1), z = e.V("z", 1), sd = Seed; var p = own; float mR = p != null ? p.mR : 1; bool self = e.V("self") > 0; var f = Dir(yaw);
            // where something happens that is not at her own feet
            Func<V3> spot = () => { if (p == null) return g + f * 5; string m = p.MoveName; bool foe = Array.IndexOf(AtTarget, m) >= 0; var tg = foe ? p.target : aimed; return tg != null && tg.Hittable ? new V3(tg.pos.x, tg.pos.y, tg.pos.z) : foe && p.target == null ? p.pos + f * 5 : Lay(aim, 0); };
            switch (e.k)
            {
                case "gather": Run(l + .1f, new Ob { l = l, z = z, from = hand }, Gather); break;
                case "trail": Run(l + .32f, new Ob { l = l, z = z, len = e.V("len", .20f), n = (int)e.V("n", 4), from = hand }, Trail); break;
                case "halo": Run(l, new Ob { l = l, r = e.V("r", .85f), n = (int)e.V("n", 14), y = e.V("y", 1.15f), w = e.V("w", 1.5f), live = live }, Halo); break;
                case "howlring": Run(.5f, new Ob { r = R0, p = hand(), yaw = yaw }, Howlring); break;
                case "pages": Run(l * 1.4f, new Ob { l = l, n = (int)e.V("n", 14), r = R0, from = () => Tome(r) }, Pages); break;
                case "lift_": Run(1, new Ob(), (o, t) => Lift(g, R0, o.sd, t)); break; case "shade": Shade(g, R0, e.V("low") > 0); break; case "wake": wake = l; break;
                case "claw": Claw(g + f * e.V("f", .55f) + Up(e.V("y", 1.25f)), yaw, R0, e.V("dir", 1), e.V("tilt", .5f), (int)e.V("n", 4), e.V("up") > 0); break;
                case "crackle": { var q = self ? g : spot(); if (p == null && !self) break; Run(1.15f, new Ob(), (o, t) => Crackle(q, R0, o.sd, t)); } break;
                case "shock": { bool far = c.id == "s_xk1" || c.id == "s_xT9" || c.id == "s_wl1_6" || c.id == "s_wl1_9" || c.id == "s_wl2_9"; if (far) break; /* the game sends its own there */ Shock(g, R0, .4f); } break;
                case "sigil": if (e.V("z") > 0) { if (p != null) { var q = spot(); Run(l, new Ob(), (o, t) => Sigil(q, R0, l, o.sd, t)); } } else Run(l, new Ob(), (o, t) => Sigil(live() , R0, l, o.sd, t)); break;
                case "bloom": { var q = c.id == "s_xT4" && p != null ? g + f * 1.4f + Up(1.1f) : c.id == "s_xk0" ? hand() : p != null ? spot() + Up(1.1f) : hand(); bool big = e.V("big") > 0; Run(.6f, new Ob(), (o, t) => Bloom(q, big, o.sd, t)); } break;
                case "howl": Run(1.05f, new Ob(), (o, t) => Howl(g, c.id == "s_xT7" ? 5 * mR : R0, o.sd, t)); break;
                case "rise": if (e.V("at_") > 0) Rise(g + f * z, R0, e.V("h", 1.7f), (int)e.V("n", 6), yaw); else if (p == null || c.id == "s_xla") { if (p == null) Rise(g + f * 5, R0, e.V("h", 1.7f), (int)e.V("n", 6), yaw); } else Rise(c.id == "s_xT4" ? g + f * 1.5f : spot(), R0 * (c.id == "s_xR3" ? 1.35f * mR : 1), e.V("h", 1.7f), (int)e.V("n", 6), yaw, c.id != "s_wl1_6"); break;
                case "bolt": if (p == null) { var h = hand(); float a = yaw + e.V("sp_"), v = e.V("v", 15), zz = z; Run(.5f, new Ob(), (o, t) => { var d = Dir(a); var q = h + d * (v * t); float K = C((.5f - t) * 8); Band(u => q - d * ((1 - u) * Mathf.Min(v * t, 1.7f * zz)), u => .012f + .095f * zz * u * u, K, o.sd, 14); for (int i = 0; i < 5; i++) { float w = t * 13 + i * 1.2566f; var x = V(d.z, 0, -d.x) * Cos(w) + Up(Sin(w)); Wedge(q + x * (.055f * zz), q + d * (.21f * zz) + x * (.1f * zz), .034f * zz, .002f, VI, K); } }); } break;
                case "drops": { Run(l + 1, new Ob { from = hand, l = l }, (o, t) => { if (o.S == null) { o.S = new List<V3>(); o.ST = new List<float>(); } while (o.S.Count < 22 && t < l && t >= o.S.Count / 22f * l) { o.S.Add(o.from()); o.ST.Add(t); } float gy = g.y; for (int i = 0; i < o.S.Count; i++) { float tt = t - o.ST[i], y = o.S[i].y - 4.9f * tt * tt - .2f * tt, ti_ = Mathf.Sqrt(Mathf.Max(0, o.S[i].y - gy) / 4.9f); var q = o.S[i]; int j = i; if (y > gy + .03f) Tube(u => V(q.x + .03f * Sin(j * 3), y + .075f * u, q.z + .03f * Cos(j * 3)), u => .024f * (1 - u) + .001f, 4, 6, 1, new Color(.4f, .03f, .28f), LT, 1.1f); else { float k = tt - ti_; if (k < .5f) Ring(V(q.x, gy + .04f, q.z), .06f + .55f * k, .018f * (1 - k * 2), 1 - k * 2, i, 0, .01f, 14); } } if (t < l) Ring(o.from(), .13f, .020f, C(t * 5) * C((l + .1f - t) * 8), o.sd, t * 8, .4f, 14); }); } break;
                case "hex": if (p != null) { var q = Lay(aim, 0); float rr = 3.2f * mR, L = 5 * p.mL + .1f; Fight.Later(.12f, () => { foreach (var zo in Fight.Zones) if ((zo.p - q).sqrMagnitude < 1 && zo.t < .3f && zo.c == Fx.Hex) zo.quiet = true; }); Run(L, new Ob(), (o, t) => Hex(q, rr, L, o.sd, t)); } break;
                case "maw": if (p != null) { var q = Lay(aim, 0); float rr = 2.4f * mR * .82f; Run(1.5f, new Ob { live = live }, (o, t) => Maw(q, rr, yaw, .50f, o, t)); } break;
                case "rift": if (p != null) { var o0 = p.Front(1.2f); float ya = p.a, L = 4 * p.mL, len = 9 * mR; Run(L + .25f, new Ob(), (o, t) => Rift(o0, ya, len, L, o.sd, t)); } break;
                case "swarm": if (p != null) { var tg = p.target != null && p.target.Hittable ? p.target : p.Mark(); if (tg != null) { var h = hand(); Run(2, new Ob(), (o, t) => { if (!tg.gone) Swarm(h, Chest(tg), tg.r, 2, o.sd, t); }); } } break;
                case "unravel": if (p != null) { var L = WarlockWays.Tied(14); Run(1, new Ob(), (o, t) => { int i = 0; foreach (var q in L) Unravel(r, q, i++, o.sd, t); for (int s = 0; s < 2; s++) Ring(Hand(r, s), .14f, .022f, C(t * 6) * C((1 - t) * 5), o.sd, t * 12, .5f, 14); }); } break;
                case "gossip": if (p != null) { var L = WarlockWays.Tied(18); if (L.Count > 0) { var tg = L[0]; Run(1.9f, new Ob(), (o, t) => Gossip(live() + f * .3f + Up(1.5f), tg, o.sd, t)); } } break;
                case "cradle": { float k0 = e.V("open", .6f); Run(k0 + .12f, new Ob(), (o, t) => { V3 a = Hand(r, 0), b = Hand(r, 1); float A = C(t * 6) * C((k0 + .12f - t) * 8); for (int i = 0; i < 5; i++) { float y = (i - 2) * .055f, y2 = (2 - i) * .055f + .03f * Sin(t * 12 + i); Wedge(a + Up(y), b + Up(y2), .007f, .007f, i % 2 > 0 ? VI : LT, A); Wedge(a + Up(y), b + Up(y), .006f, .006f, VI, A); } for (int i = 0; i < 6; i++) Bit(6, V3.Lerp(a, b, (i + .5f) / 6), Up(1.5f), .05f, .3f, A); }); } break;
                case "loan": { var L = p != null ? WarlockWays.Tied(12) : new List<Foe>(); Run(1.2f, new Ob(), (o, t) => { var q = live() + Up(1.2f); int i = 0; foreach (var fo in L) { var s = Chest(fo); for (int j = 0; j < 4; j++) { float k = (t - j * .1f - i * .02f) / .52f; if (k < 0 || k > 1) continue; float e_ = Es(k), tl = Mathf.Max(0, e_ - .38f); int jj = j, ii = i; Band(u => { float x = tl + (e_ - tl) * u, g_ = x * 5 + jj * 1.6f + ii; return V3.Lerp(s, q, x) + V(Sin(g_) * .5f * (1 - x), .55f * Sin(x * 3.14f) + Cos(g_) * .3f * (1 - x), Cos(g_) * .5f * (1 - x)); }, u => .008f + .036f * u, Mathf.Pow(Sin(C(k * 1.05f) * 3.14f), .4f), o.sd + i * 4 + j, 18); } i++; } if (t > .5f) Bloom(q, true, o.sd, t - .5f); }); } break;
                    // siphon, tether, mark, breath, chains, thread, feet, doll, pit, evil, coin and noose are called by the game where they happen
            }
        }
        static V3 Tome(Rig r) { V3 p; if (r.umbra != null && r.Book_(out p)) return p; return Hand(r, 1); }

        // ---- the great ones ----
        static void Hex(V3 p, float r, float l, float sd, float t)
        {
            float A = C(t * 4) * C((l - t) * 4), g = Eo(t * 3); if (A <= .01f) return; Disc(p, r * .62f * g, A * .72f); Sigil(p, r, l, sd, t); Glyphs(p + Up(.32f + .05f * Sin(t * 3)), r * .98f * g, 22, A, -t * .7f, .13f); for (int i = 0; i < 13; i++) { float q = sd + i * .4833f + t * .55f, h = (.95f + .5f * H(sd, i)) * A * (.85f + .15f * Sin(t * 4 + i)); int j = i; Band(u => { float R = r * (.92f - .62f * u * u), x = q + u * (.7f + .25f * Sin(t * 3 + j)); return p + V(Sin(x) * R, h * Sin(u * 2.1f), Cos(x) * R); }, u => .066f * Mathf.Pow(1 - u, .8f) + .004f, A, sd + i * 3, 12); }
            Loop(p + Up(.5f), r * 1.4f, .15f, 34, t, sd, A); float k = Mathf.Repeat(t, .75f) / .75f; Ring(p + Up(.09f), r * 1.35f * (1 - Es(k)) + .1f, .035f, A * Sin(k * 3.1f), sd, 0, .01f, 30); if (Mathf.Repeat(t, .5f) < DT) Fx.Light(p + Up(.6f), r * 1.5f, Glow, .55f, .4f);
        }
        static void Jaws(V3 p, float yaw, float r, float g, float A) { const int n = 10; for (int q = -1; q < 2; q += 2) { float a = (1 - g) * -.1f + g * 1.5f, c = Cos(yaw), s = Sin(yaw); int qq = q; Func<float, V3> L = u => { float h = (u - .5f) * 3.05f, x = Sin(h) * r, w = Cos(h) * r, Y = w * Sin(a), W = qq * (w * Cos(a) + .04f); return V(p.x + x * c + W * s, p.y + .05f + Y, p.z - x * s + W * c); }; Tube(L, u => r * (.075f + .055f * Sin(u * Mathf.PI)), 14, 7, A); for (int i = 1; i < n; i++) { float u = i / (float)n; var b = L(u); var t = Nz(V(p.x - b.x, r * (1.25f - 1.1f * g), p.z - b.z)); Spike(b, t, r * (.3f + .13f * (i % 2)) * (.6f + .4f * Sin(u * Mathf.PI)), r * .05f, A); } } }
        static void Maw(V3 p, float r, float yaw, float shut, Ob o, float t)
        {
            float l = shut + .97f, g = t < shut - .1f ? 0 : t < shut ? (t - shut + .1f) / .1f * ((t - shut + .1f) / .1f) : 1, up = Es(t / .2f), dn = Es((t - shut - .62f) / .33f); if (t > l) return; Disc(p, r * 1.15f * up * (1 - dn), .85f); if (up > .05f && dn < .98f) Jaws(p + Up(-.55f * (1 - up) - 1.5f * dn * r), yaw + 1.2f, r * (.65f + .35f * up), g, 1); Ring(p + Up(.05f), r * 1.2f * up, .05f * (1 - dn), 1 - dn, o.sd, t * 2, .01f, 30); if (t < shut) Wisps(p, r * 1.6f, .3f, 20, t, shut, o.sd, .8f);
            float h = t - shut + .02f; if (h > 0) { Crackle(p, r * 1.2f, o.sd, h); Bloom(p + Up(.8f), true, o.sd + 3, h); Puff(5, p + Up(.6f), Up(.8f), .4f, 2, 12, h, .32f, .6f, .6f); } if (t > shut + .15f) for (int i = 0; i < 9; i++) { float k = (t - shut - .15f - i * .05f) / .45f; if (k > 0 && k < 1) { var b = o.live() + Up(1.15f); Bit(6, V3.Lerp(p + Up(.9f), b, Es(k)) + V(.2f * Sin(i * 2 + k * 5), .3f * Sin(k * 3.1f), 0), Nz(b - p) * 6, .075f, .15f); } }
        }
        static void Rift(V3 o, float yaw, float len, float l, float sd, float t)
        {
            var f = Dir(yaw); var s = V(f.z, 0, -f.x); float go = Eo(t / .24f), A = C((l + .2f - t) * 4), op = C(t * 5) * (.85f + .15f * Sin(t * 7)); const int n = 30; Func<int, int, V3> X = (i, q) => { float u = i / (float)n, w = .40f * Mathf.Pow(Mathf.Max(0, Sin(C(u * .96f + .02f) * 3.1416f)), .6f) * (.6f + .7f * H(sd, i)) * op * C((go - u) * 8), jg = (H(sd, i + .5f) - .5f) * .35f; return Lay(o + f * (u * len) + s * (jg + q * w), .05f); };
            for (int i = 0; i < n; i++) { V3 a = X(i, -1), b = X(i, 1), c = X(i + 1, -1), d = X(i + 1, 1); if ((a - b).magnitude + (c - d).magnitude < .02f) continue; V3 m1 = (a + b) / 2, m2 = (c + d) / 2; Color K = new Color(.03f, .004f, .045f), M = new Color(.4f, .05f, .32f); Fx.Flat(m1, m2, ((a - b).magnitude + (c - d).magnitude) / 4, K, A * .95f, A * .95f, false); Fx.Flat(a + Up(.01f), c + Up(.01f), .030f, VI, A, A, false); Fx.Flat(b + Up(.01f), d + Up(.01f), .030f, VI, A, A, false); Fx.Flat(a + Up(.015f), c + Up(.015f), .011f, LT, A, A, false); }
            for (int i = 0; i < 20; i++) { float u = (i + .5f) / 20; if (go < u) continue; float tt = t - u * .24f; int q = i % 2 > 0 ? 1 : -1; var b = X(Mathf.RoundToInt(u * n), q); float cy = Mathf.Repeat(t * .9f + H(sd, i), 1), h = (.55f + .75f * H(sd, i + .2f)) * Eo(tt * 5) * (.55f + .45f * Sin(cy * 3.1416f)) * A; int j = i; Band(v => b + Up(h * Sin(v * 2)) + s * (-q * .42f * v * v + .06f * Sin(v * 7 + t * 6 + j)) + f * (.1f * Sin(v * 5 + t * 4 + j)), v => .060f * Mathf.Pow(1 - v, .7f) + .004f, A, sd + i * 3, 11); }
            for (int i = 0; i < 40; i++) { float k = Mathf.Repeat(t / .7f + H(sd, i), 1), u = H(sd, i + .3f), q = (H(sd, i + .6f) - .5f) * 3.2f * (1 - Es(k)); if (go < u) continue; Bit(i % 3 > 0 ? 6 : 5, o + f * (u * len) + s * q + Up(.08f + k * .7f * (i % 3 > 0 ? 1.6f : .6f)), s * (-Mathf.Sign(q) * 2), i % 3 > 0 ? .06f : .24f, k, A * (i % 3 > 0 ? 1 : .5f)); } for (int i = 0; i < 6; i++) { float tt = t - i * .04f; if (tt > 0) Puff(8, o + f * ((i + .5f) / 6 * len), Up(3.4f), .3f, 2.4f, 9, tt, .044f, .7f); } if (Mathf.Repeat(t, .4f) < DT) for (int i = 0; i < 2; i++) Fx.Light(o + f * (len * (.25f + .5f * i)) + Up(.5f), 4, Glow, .45f, .5f);
        }
        // moths out of the page that settle on somebody
        static void Swarm(V3 a, V3 b, float r, float l, float sd, float t)
        {
            for (int i = 0; i < 40; i++)
            {
                float t0 = H(sd, i) * .35f, tt = t - t0; if (tt < 0 || t > l - .25f * H(sd, i + .9f)) continue; float v = .55f + .25f * H(sd, i + .2f), sp = 5 + 3 * H(sd, i + .3f), Rr = r + .3f - .2f * H(sd, i + .5f); int j = i; Func<float, V3> path = x => { float kk = Es((x - t0) / v), g = x * sp + j; var q = b + V(Sin(g) * Rr * kk, (H(sd, j + .4f) - .55f) * 1.4f + .12f * Sin(g * 2.3f), Cos(g) * Rr * kk); return V3.Lerp(a, q, kk) + Up(.55f * Sin(kk * Mathf.PI) * (H(sd, j + .7f) - .2f)); }; var p = path(t); var d = Nz(path(t + .02f) - p); if (d == V3.zero) continue; V3 s, u; Side(d, out s, out u); float f = Sin(t * 46 + i * 2), z = .085f + .05f * H(sd, i + .8f); for (int q = -1; q < 2; q += 2) { var w = s * (q * Cos(f)) + u * Sin(f); Face(p, p + w * (z * 1.5f) + d * (z * .8f), p + w * (z * 1.2f) - d * z, DK, i % 4 > 0 ? VI : LT, DK, 1); } if (i % 4 == 0) Bit(5, p - d * .08f, V3.zero, .1f, .4f, .35f);
            }
            if (t > .6f) { float A = C((t - .6f) * 4) * C((l - t) * 4); Loop(b, .2f, .6f, 10, t, sd, A); for (int i = 0; i < 2; i++) Ring(b + Up(-.5f + .7f * i), r + .1f, .018f, A * .8f, sd + i, t * 4, .2f, 20); }
        }
        static void Unravel(Rig r, Foe f, int i, float sd, float t)
        {
            var b = Chest(f); float d0 = .03f * i; for (int j = 0; j < 6; j++) { float k = (t - d0 - j * .055f) / .62f; if (k < 0 || k > 1) continue; var h = Hand(r, j % 2); float e = Es(k), tl = Mathf.Max(0, e - .34f); int jj = j; Band(u => { float x = tl + (e - tl) * u, y = .5f * Sin(x * 3.14f) * (jj % 3 - 1), w = (1 - x) * .45f, g = x * 13 + jj * 2 + i; return V3.Lerp(b, h, x) + V(Sin(g) * w, y + Cos(g) * w * .5f + (jj - 2.5f) * .16f * (1 - x), Cos(g) * w); }, u => .010f + .034f * u, 1 - k * k * .6f, sd + i * 5 + j * 2, 22); }
            Bloom(b, true, sd + i, t - d0); Puff(8, b, Up(1.5f), .2f, 5, 20, t - d0, .045f, .6f); for (int j = 0; j < 3; j++) { float k = (t - d0 - j * .05f) / .4f; if (k > 0 && k < 1) Ring(b + Up(-.4f + .4f * j), .35f + .9f * Eo(k), .030f * (1 - k), 1 - k, sd + j, -t * 12, .25f, 22); }
        }
        static void Lips(V3 c, float z, float op, float A) { var n = Nz(Eye - c); V3 a, u; Side(n, out a, out u); for (int q = -1; q < 2; q += 2) { Func<float, V3> f = x => c + a * ((x - .5f) * z) + u * (q * (Sin(x * 3.1416f) * z * (.16f + .26f * op) - (q > 0 ? Ex(-Mathf.Pow((x - .5f) / .1f, 2)) * z * .06f : 0))); for (int i = 0; i < 8; i++) Wedge(f(i / 8f), f((i + 1) / 8f), z * .075f * Sin((i + .3f) / 8 * 3.1f) + .003f, z * .075f * Mathf.Max(0, Sin((i + 1.3f) / 8 * 3.1f)) + .003f, VI, A); } for (int i = 0; i < 4; i++) Spike(c + a * ((i - 1.5f) * z * .16f) + u * (z * (.1f + .22f * op)), -u, z * .13f, z * .03f, A); }
        static void Gossip(V3 h, Foe f, float sd, float t)
        {
            var b = Chest(f); for (int i = 0; i < 6; i++) { float k = (t - i * .075f) / .5f; if (k < 0 || k > 1) continue; float g = i * 2.4f + sd, e = Es(k), A = Mathf.Sqrt(Mathf.Max(0, Sin(k * 3.14f))); Func<float, V3> m = x => V3.Lerp(h, b, x) + V(.28f * Sin(x * 3.14f) * Sin(g), .3f * Sin(x * 3.14f) * Cos(g) + .1f * Sin(x * 9), .28f * Sin(x * 3.14f) * Cos(g + 1)); Band(u => m(Mathf.Max(0, e - .3f * (1 - u))), u => .006f + .030f * u, A, sd + i, 12); Lips(m(e), .17f, .5f + .5f * Sin(t * 26 + i * 2), A); }
            if (t > .5f) { float A = C((t - .5f) * 5) * C((1.9f - t) * 4); for (int i = 0; i < 5; i++) { float g = t * 2 + i * 1.2566f; Lips(b + V(Sin(g) * (f.r + .25f), .25f + .2f * Sin(t * 4 + i), Cos(g) * (f.r + .25f)), .24f, .5f + .5f * Sin(t * 24 + i * 1.7f), A); } }
        }
    }

    public static partial class WarlockWays
    {
        /// everybody with a knot on him within reach of the hero (for the pictures in UmbraInk.cs)
        public static List<Foe> Tied(float reach) { var L = new List<Foe>(); var P = Fight.P; if (P != null) foreach (var q in ties) if (q.k > 0 && q.f.Hittable && Far(q.f.pos, P.pos) - q.f.r < reach) L.Add(q.f); return L; }
    }

    public partial class Rig
    {
        /// where the middle of the open book is
        public bool Book_(out Vector3 p) { p = Vector3.zero; if (tome == null || man == null) return false; p = tome.skin.transform.TransformPoint(new Vector3(0, .08f, 0)); return true; }
    }
}
