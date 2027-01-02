// What the skills of the Blade Dancer leave in the air: black ink with a red edge. The cuts lie exactly where her sabres went (Waltz, the rims of every cut are recorded with the movement).
// It hangs on the figure and not on the hero, so other players see the same. What belongs to an enemy (ties, charms, images that strike) is called up by the skill itself (WaySkillsWaltz.cs).
using System;
using System.Collections.Generic;
using UnityEngine;

namespace SpireTest
{
    public class WaltzInk
    {
        static readonly Color Blood = Crimson.Blood, Dark = Crimson.Dark, Hot = Crimson.Hot; static int E { get { return Crimson.Element; } }
        static float C01(float x) { return Mathf.Clamp01(x); } static Vector3 Dir(float a) { return new Vector3(Mathf.Sin(a), 0, Mathf.Cos(a)); } static Vector3 Up(float y) { return new Vector3(0, y, 0); } static float R(float a, float b) { return UnityEngine.Random.Range(a, b); }

        // ---- shapes others use too ----
        /// a wedge that is not see-through
        public static void Wedge(Vector3 a, Vector3 b, float wa, float wb, Color c, float k) { Fx.Strip(a, b, wa, wb, c, k, k, false); }
        /// a ribbon along any line; it turns about itself on the way
        public static void Band(Func<float, Vector3> at, Func<float, float> wide, float a, float seed, int n)
        {
            if (a <= .01f) return; Vector3 pa = Vector3.zero, pb = pa, q = pa; float L = 0, py = 0; for (int i = 0; i <= n; i++)
            {
                float u = i / (float)n; var p = at(u); var w = (at(Mathf.Min(1, u + .01f)) - at(Mathf.Max(0, u - .01f))).normalized; var s = Vector3.Cross(w, new Vector3(0, 1, .001f)).normalized; var y = Vector3.Cross(s, w); float g = u * 4.2f + seed; if (i > 0) L += (p - q).magnitude; q = p; var e = (y * (Mathf.Cos(g) * .9f + .35f) + s * Mathf.Sin(g)) * (wide(u) * Hue.Now.W /* MASTERY */); var x = p - e; var z = p + e; if (i > 0) Fx.Paint(E, pa, pb, x, z, py, L, Blood, a, a, seed); pa = x; pb = z; py = L;
            }
        }
        /// two bands that run round somebody
        public static void Orbit(Func<Vector3> on, float r, float h, float l, int n) { float sd = R(0, 20); Fx.Add(l, k => { float t = k * l, a = C01((l - t) * 5) * C01(t * 8); var p = on(); for (int i = 0; i < n; i++) { int j = i; Band(u => { float g = -t * 7.5f + j * 6.283f / n + u * 2.5f + sd, q = r * C01(.45f + t * 5) * (1 + .07f * Mathf.Sin(u * 7 + t * 5)); return p + new Vector3(Mathf.Sin(g) * q, h + .30f * Mathf.Sin(u * 3.1f + t * 4 + j * 2.2f), Mathf.Cos(g) * q); }, u => .035f + .085f * Mathf.Sin(u * Mathf.PI), a, sd + j * 5, 26); } }); }
        /// a slack ribbon from one to another that is pulled tight
        public static void Tie(Vector3 a, Vector3 b, float t, float k, float tight, float sd) { float L = (b - a).magnitude; if (L < .2f) return; var w = (b - a) / L; var s = Vector3.Cross(w, Vector3.up).normalized; float go = C01(t * 9), tt = tight > 0 ? C01(t / tight) : 0; Band(u => { float x = u * go, wv = Mathf.Sin(x * Mathf.PI) * (1 - tt * .85f); return Vector3.Lerp(a, b, x) + s * (.16f * wv * Mathf.Sin(x * 6 - t * 6 + sd)) + Up((-.30f * (1 - tt) + .10f * Mathf.Sin(x * 8 + t * 7 + sd)) * wv); }, u => .035f + .055f * Mathf.Sin(u * Mathf.PI), k, sd, Mathf.Clamp(Mathf.RoundToInt(L * 5), 10, 24)); }
        /// she goes dark: a puff of shadow with embers in it
        public static void Shadow(Vector3 at, float r) { Flow.Puff(5, at + Up(.9f), Up(.4f), .45f * r, 1.1f * r, (int)(9 + 6 * r), Dark, 6.5f, .65f, .42f); Flow.Puff(6, at + Up(1), Up(.8f), .4f, 2.6f * r, (int)(30 * r + 10), Blood, 1.1f); Flow.Puff(8, at + Up(.8f), Up(1.4f), .3f, 2.4f * r, (int)(14 * r + 6), Blood); }
        /// a stab: one long black needle, red about it
        public static void Stab(Vector3 at, float yaw) { var f = Dir(yaw); Fx.Light(at + f, 3, Crimson.Red, .2f, .3f); Fx.Add(.24f, k => { var b = at + f * (2.6f * Mathf.Min(1, k * 5 + .3f)); var m = Vector3.Lerp(at, b, .35f); float w = 1 - k; Wedge(m, b, .15f * w, .002f, Blood, w); Wedge(m, at, .15f * w, .002f, Blood, w); Wedge(m, b, .095f * w, .002f, Dark, 1); Wedge(m, at, .095f * w, .002f, Dark, 1); Wedge(m, b, .022f * w, .002f, Hot, w); }); }
        public static void Pulse(Vector3 at, float yaw, float r) { float sd = R(0, 30); Flow.Puff(6, at + Up(1.1f), Dir(yaw) * 4 + Up(.2f), .3f, 2.2f, 26, Blood, 1.1f); Fx.Add(.62f, k => { for (int e = 0; e < 3; e++) Fx.Arc(at + Up(.95f + .28f * e), yaw + (e - 1) * .12f, (.8f + (r + 2.2f) * (1 - Mathf.Pow(1 - k, 1.8f))) * (1 - .07f * Mathf.Abs(e - 1)), 1.9f - .25f * Mathf.Abs(e - 1), (e - 1) * .10f + .03f, Blood, 1 - k * k, Mathf.Min(1, k * 6 + .3f), sd + e * 5, .10f); }); }
        public static void Spiral(Vector3 at, float h, float l) { float sd = R(0, 30); Fx.Add(l, k => { float t = k * l, A = C01(t * 8) * C01((l - t) * 4), up = C01(t * 3.2f); for (int i = 0; i < 2; i++) { int j = i; Band(u => { float g = -t * 6 + j * Mathf.PI + u * 7.5f, q = .95f - .35f * u + .05f * Mathf.Sin(u * 9 + t * 5); return at + new Vector3(Mathf.Sin(g) * q, .08f + h * u * up, Mathf.Cos(g) * q); }, u => .04f + .12f * Mathf.Sin(u * Mathf.PI), A, sd + j * 6, 30); } }); }
        public static void Rain(Vector3 at, float r, float l) { float next = 0; Fx.Add(l * .6f, k => { float t = k * l * .6f; while (next < t) { next += .03f; float g = R(0, 6.283f), q = r * Mathf.Sqrt(UnityEngine.Random.value); var p = at + Dir(g) * q + Up(R(2.6f, 3.2f)); Flow.Puff(8, p, Dir(g + 1.57f) * .7f + Up(-1.6f), .05f, .3f, 1, Blood, R(.9f, 2.4f), 1.4f); Flow.Puff(6, p, Up(-1.4f), .08f, .4f, 2, Blood, 1, 1.2f); } }); }
        /// a pool of shadow with ribbons in it, on the ground
        public static void Floor(Vector3 at, float r, float A, float t, float sd) { for (int e = 0; e < 4; e++) { int j = e; Band(u => { float g = j * 1.571f + t * .9f + u * 3.4f, q = r * C01(t * 5) * (.18f + .78f * u); return at + new Vector3(Mathf.Sin(g) * q, .10f + .13f * (1 + Mathf.Sin(u * 8 - t * 4 + j)), Mathf.Cos(g) * q); }, u => .05f + .10f * Mathf.Sin(u * Mathf.PI), A, sd + j * 3, 24); } Rim(at, r * C01(t * 5), A, t, sd, 3); }
        /// the edge of such a place: torn black strokes with a red rim that wander about it
        public static void Rim(Vector3 at, float r, float A, float t, float sd, int n) { for (int i = 0; i < n; i++) Fx.Arc(at + Up(.06f + .03f * i), sd + i * 6.283f / n + t * (i % 2 == 0 ? .6f : .8f), r, 4.8f / n, i % 2 == 0 ? .04f : -.04f, Blood, A * .9f, 1, sd + i * 7, Mathf.Min(.09f, .25f / Mathf.Max(.5f, r))); }
        /// somebody who is under her spell
        public static void Collar(Vector3 at, float t, float A) { for (int i = 0; i < 2; i++) Fx.Arc(at + Up(-.12f + .12f * i), t * (i == 0 ? 5 : -5) + i * 2, .42f + .05f * i, 2.3f, i == 0 ? -.18f : .18f, Blood, A, 1, 3 + i * 4, .20f); }
        /// threads between places, slack at first
        public static void Threads(List<Vector3> P, float l) { Fx.Add(l, k => { for (int i = 0; i < P.Count; i++) for (int j = i + 1; j < P.Count; j++) for (int e = 0; e < 2; e++) { Vector3 a = P[i] + Up(1 + .25f * e), b = P[j] + Up(1 + .25f * e), q = a; float go = C01(k * 3); for (int n = 1; n <= 12; n++) { float u = n / 12f * go; var p = Vector3.Lerp(a, b, u) + Up(-.9f * (1 - k) * Mathf.Sin(u * Mathf.PI)); Wedge(q, p, .015f, .015f, Dark, 1); Wedge(q + Up(.006f), p + Up(.006f), .006f, .006f, Crimson.Red, .95f); q = p; } } }); }
        /// and how they go through everything between
        public static void Snap(Vector3 a, Vector3 b) { float L = (b - a).magnitude; Flow.Line(6, a + Up(1.1f), b + Up(1.1f), Up(.4f), .1f, 2.6f, (int)(L * 16), Blood, 1.1f); Flow.Line(8, a + Up(1.1f), b + Up(1.1f), Up(.8f), .1f, 2.6f, (int)(L * 9), Blood); Fx.Light((a + b) / 2 + Up(1), 3 + L * .4f, Crimson.Red, .25f, .3f); Fx.Add(.35f, k => { for (int e = 0; e < 3; e++) { Vector3 p = a + Up(.8f + .3f * e), q = b + Up(.8f + .3f * e), m = (p + q) / 2; float w = (e == 1 ? .105f : .06f) * (1 - k); foreach (var z in new[] { p, q }) { Wedge(m, z, w, .006f, Blood, 1 - k * .6f); Wedge(m, z, w * .62f, .003f, Dark, 1); } } }); }

        // ---- her picture, somewhere else and if need be in another pose ----
        static readonly List<CombineInstance> L = new List<CombineInstance>();
        public static void Image(Rig r, Vector3 to, float yaw, float life, string pose = null, int frame = 0)
        {
            if (r == null || r.man == null || !r.root) return; FigureWear.FinishAll(); /* KIT-CORES: her hair and cloth of this picture */ var root = r.root; var back = root.worldToLocalMatrix; var man = r.man; var hang = man.wear != null ? man.wear.hang : null; var hd = Matrix4x4.identity; var was = pose != null && r.waltz != null ? r.waltz.Lend(pose, frame, out hd) : null; L.Clear();
            foreach (var q in root.GetComponentsInChildren<SkinnedMeshRenderer>()) { if (!q.enabled || !q.sharedMesh) continue; var m = new Mesh(); q.BakeMesh(m, true); var at = back * q.transform.localToWorldMatrix; if (q == hang && was != null) at = back * man.root.localToWorldMatrix * hd * man.root.worldToLocalMatrix * q.transform.localToWorldMatrix; for (int i = 0; i < m.subMeshCount; i++) L.Add(new CombineInstance { mesh = m, subMeshIndex = i, transform = at }); }
            if (was != null) was(); else foreach (int k in new[] { 11, 15 }) foreach (var q in r.b[k].GetComponentsInChildren<MeshFilter>()) { var mr = q.GetComponent<Renderer>(); if (mr && mr.enabled && q.sharedMesh && q.sharedMesh.isReadable) for (int i = 0; i < q.sharedMesh.subMeshCount; i++) L.Add(new CombineInstance { mesh = q.sharedMesh, subMeshIndex = i, transform = back * q.transform.localToWorldMatrix }); }
            if (L.Count == 0) return; var all = new Mesh { name = "Image", indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 }; all.CombineMeshes(L.ToArray(), true, true, false); foreach (var c in L) if (c.mesh.name == "") UnityEngine.Object.Destroy(c.mesh); Fx.Leave(all, Matrix4x4.TRS(to, Quaternion.Euler(0, yaw * Mathf.Rad2Deg, 0), root.lossyScale), Blood, life);
        }
        static readonly string[] poses = { "s_waltz", "s_crescents", "s_waltz" }; static readonly int[] frames = { 18, 12, 54 };
        /// one of her images strikes at a place: from where it stands, turned to g
        public static void Striker(Rig r, Vector3 ground, float g, int i, float life) { var d = Dir(g); Image(r, ground - d * 1.45f, g, life, poses[i % 3], frames[i % 3]); Crimson.Sweep(ground - d * 1.1f + Up(1.05f), g, 2, 2.4f, i % 2 > 0 ? .6f : -.6f, .26f); }

        // ---- what hangs on the figure while she does a skill ----
        class Live { public Waltz.Cut c; public Vector3[] a, b; public int done; public float lead, sd, len; public bool shown; }
        readonly List<Live> live = new List<Live>(); Waltz.Clip now; float at = -1;
        /// one picture. ground: where she stands, yaw: where she looks
        public void Tick(Rig r, Waltz.Clip clip, float t, Vector3 ground, float yaw, bool mine)
        {
            if (clip == null || !Crimson.Is("dance", 0)) { foreach (var l in live) l.lead = 1; live.Clear(); now = null; at = -1; return; } if (clip != now || t < at - 2) { foreach (var l in live) l.lead = 1; live.Clear(); now = clip; at = -1; foreach (var c in clip.cuts) live.Add(new Live { c = c, a = new Vector3[c.a.Length], b = new Vector3[c.a.Length], sd = R(0, 40) }); }
            var Y = Quaternion.Euler(0, yaw * Mathf.Rad2Deg, 0); var way = clip.Way(t); float S = r.man.size; Func<Vector3, Vector3> W = p => ground + Y * new Vector3((p.x - way.x) * S, p.y * S, (p.z - way.y) * S);
            foreach (var l in live)
            {
                if (t < l.c.t) continue; int N = l.a.Length, k = Mathf.Min(N, Mathf.Max(0, (int)(t - l.c.t) + 1)); for (int j = l.done; j < N; j++) { l.a[j] = W(l.c.a[j]); l.b[j] = W(l.c.b[j]); } l.done = k; l.lead = Mathf.Clamp((t - l.c.t) / (N - 1), .06f, 1); if (!l.shown) { l.shown = true; Begin(l); }
            }
            foreach (var e in clip.fx) if (e.t > at && e.t <= t) Call(r, e, ground, yaw); at = t;
        }
        static Vector3 Pick(Vector3[] A, float s) { int N = A.Length; float x = s * (N - 1); int i = Mathf.Min(N - 2, (int)x); float u = x - i; Vector3 p0 = A[Mathf.Max(0, i - 1)], p1 = A[i], p2 = A[i + 1], p3 = A[Mathf.Min(N - 1, i + 2)]; return .5f * (2 * p1 + (p2 - p0) * u + (2 * p0 - 5 * p1 + 4 * p2 - p3) * (u * u) + (3 * p1 - p0 - 3 * p2 + p3) * (u * u * u)); }
        static void Begin(Live o)
        {
            int N = o.a.Length; float dur = (N - 1) / 60f, l = o.c.heavy ? .46f : .34f, all = dur + l, shed = 0; Fx.Light(o.b[N / 2], 3.2f, Crimson.Red, all * .6f, o.c.heavy ? .32f : .22f);
            Fx.Add(all, k =>
            {
                float t = k * all, fade = t < dur + .08f ? 1 : 1 - (t - dur - .08f) / (l - .08f); float L = 0; for (int i = 1; i < N; i++) L += (o.b[i] - o.b[i - 1]).magnitude; Draw(o, L, 1, C01(fade), o.sd, .52f, 0); float q = C01((t - .05f) / (all - .05f)); if (q > 0) Draw(o, L, .84f, .9f * (1 - q * q) * C01(fade + .2f), o.sd + 9, .24f, -.07f);
                // drops and hairs of ink that fly on along the way of the edge
                while (shed < o.lead) { shed += o.c.heavy ? .05f : .09f; var b = Pick(o.b, Mathf.Min(1, shed)); var way = (Pick(o.b, Mathf.Min(1, shed + .04f)) - Pick(o.b, Mathf.Max(0, shed - .04f))).normalized; Flow.Puff(6, b, way * R(3, 7), .05f, 1.1f, o.c.heavy ? 5 : 3, Blood, 1.1f); Flow.Puff(8, b, way * R(3, 7.5f), .05f, 1.1f, 2, Blood, UnityEngine.Random.value < .25f ? 2.3f : .9f); if (UnityEngine.Random.value < .3f) Flow.Puff(5, Vector3.Lerp(Pick(o.a, Mathf.Min(1, shed)), b, .7f), Up(.3f), .05f, .2f, 1, Dark, 5, .6f, .16f); }
            });
        }
        static void Draw(Live o, float L, float sh, float a, float sd, float lw, float dn)
        {
            if (a <= .01f) return; int n = Mathf.Clamp((int)(L * 11), 18, 44); Vector3 pa = Vector3.zero, pb = pa; float py = 0; for (int i = 0; i <= n; i++) { float y = i / (float)n, s = y * o.lead, f = Mathf.Sin(C01(y * .92f + .06f) * Mathf.PI); var b = Pick(o.b, s); var a0 = Pick(o.a, s); if (sh < 1) b = Vector3.Lerp(a0, b, sh); float wv = Mathf.Sin(y * 9 + sd) * .05f + Mathf.Sin(y * 17 + sd * 2) * .025f; var A = Vector3.Lerp(b, a0, C01(f * lw * Hue.Now.W /* MASTERY */)) + Up(dn); var B = b + Up(dn + wv * .9f); float x = s * L; if (i > 0) Fx.Paint(E, pa, pb, A, B, py, x, Blood, a, a, sd); pa = A; pb = B; py = x; }
        }
        static void Call(Rig r, Waltz.Mark e, Vector3 ground, float yaw)
        {
            Func<Vector3> on = () => r.root ? r.root.position : ground; switch (e.k)
            {
                case "ghost": Image(r, r.root.position, yaw, .30f); break;
                case "shock": Crimson.Shock(ground, e.V("r", 2) * .8f, .45f); break;
                case "tempo": Crimson.Shock(ground, 1.8f, .45f); break;
                case "flick": Flow.Puff(8, ground + Up(.75f), Dir(yaw + 2.2f) * 4 + Up(.6f), .2f, 1.4f, 22, Blood, 1.2f, .9f); break;
                case "haze": { float n = 0, l = e.V("l", 1); Fx.Add(l, k => { if (k * l > n) { n += .05f; var q = on() + Up(.25f); Flow.Puff(5, q, Up(.8f), .22f, .5f, 2, Dark, 6, .8f, .36f); Flow.Puff(6, q, Up(1.2f), .30f, .8f, 3, Blood, .9f); } }); } break;
                case "dark": Shadow(ground, e.V("r", 1)); break;
                case "orbit": Orbit(on, e.V("r", 1.5f), e.V("h", 1), e.V("l", 1), (int)e.V("n", 2)); break;
                case "pulse": Pulse(ground, yaw, e.V("r", 1.5f)); break;
                case "spiral": Spiral(ground, e.V("h", 3), e.V("l", 1)); break;
                case "rain": Rain(ground, e.V("r", 2), e.V("l", 1.4f)); break;
                case "stab": Stab(ground + Dir(yaw) * .5f + Up(1.15f), r.waltz != null ? yaw + r.waltz.Facing : yaw); break;
            }
        }
    }
}
