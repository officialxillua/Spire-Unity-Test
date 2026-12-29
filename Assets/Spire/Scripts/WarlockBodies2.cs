// Two more pets for the Warlock, beside Whelp, Nettle and Scruff (WarlockPets.cs). By Jimmy.
// Cairn: an old giant of stone that was broken once, with roots grown through him and an iron cage where his chest is open. No bones: those belong to the Necromancer (Owen). The Warlock's light holds the pieces together, and not all of them were found. When he is beaten he falls to pieces, lies there a while and gathers himself again, the head last.
// Hush: a torn shape without legs behind a mask without a mouth. She fades out and is behind you.
// Every movement here is made, none of it is left to physics. The bodies are single pieces side by side under one root; where each of them belongs is worked out anew in every picture.
using System;
using System.Collections.Generic;
using UnityEngine;

namespace SpireTest
{
    // ---- shapes: hewn stones with flat faces, bent tubes. A colour whose alpha is 1 shines (SpirePaint) ----
    class Hewn
    {
        readonly List<Vector3> P = new List<Vector3>(), N = new List<Vector3>(); readonly List<Color32> C = new List<Color32>(); readonly List<int> I = new List<int>();
        static Color32 Hex(string s, bool shine) { Color c; ColorUtility.TryParseHtmlString(s, out c); c.a = shine ? 1 : 0; return c; }
        static Color32 Mix(Color32 a, Color32 b, float t) { return Color32.Lerp(a, b, Mathf.Clamp01(t)); }
        void Tri(Vector3 a, Vector3 b, Vector3 c, Vector3 n, Color32 x, Color32 y, Color32 z) { int o = P.Count; P.Add(a); P.Add(b); P.Add(c); N.Add(n); N.Add(n); N.Add(n); C.Add(x); C.Add(y); C.Add(z); bool turn = Vector3.Dot(Vector3.Cross(b - a, c - a), n) < 0; I.Add(o); I.Add(turn ? o + 2 : o + 1); I.Add(turn ? o + 1 : o + 2); }
        /// a hewn block: a box whose faces lean a little, with corners and edges struck off. moss: what lies on top of it
        public Hewn Stone(Vector3 at, Quaternion q, Vector3 size, int seed, int cuts, string low, string high, string moss = null, bool shine = false)
        {
            var R = new System.Random(seed); Func<float, float> r = k => ((float)R.NextDouble() * 2 - 1) * k; var n = new List<Vector3>(); var d = new List<float>();
            foreach (var a in new[] { Vector3.right, -Vector3.right, Vector3.up, -Vector3.up, Vector3.forward, -Vector3.forward }) { n.Add((a + new Vector3(r(.13f), r(.13f), r(.13f))).normalized); d.Add(.5f); }
            for (int i = 0; i < cuts; i++) { var a = new Vector3(R.Next(2) * 2 - 1, R.Next(2) * 2 - 1, R.Next(2) * 2 - 1); int e = R.Next(4); if (e == 0) a.x *= .12f; else if (e == 1) a.y *= .12f; else if (e == 2) a.z *= .12f; a = (a + new Vector3(r(.35f), r(.35f), r(.35f))).normalized; n.Add(a); d.Add(.5f * (Mathf.Abs(a.x) + Mathf.Abs(a.y) + Mathf.Abs(a.z)) * (.80f + r(.08f))); }
            Color32 lo = Hex(low, shine), hi = Hex(high, shine), gr = Hex(moss ?? low, false);
            for (int i = 0; i < n.Count; i++)
            {
                var up = Mathf.Abs(n[i].y) > .8f ? Vector3.right : Vector3.up; var u = Vector3.Cross(up, n[i]).normalized; var v = Vector3.Cross(n[i], u); var o = n[i] * d[i]; var poly = new List<Vector3> { o + u * 3 + v * 3, o - u * 3 + v * 3, o - u * 3 - v * 3, o + u * 3 - v * 3 };
                for (int j = 0; j < n.Count && poly.Count > 2; j++) { if (j == i) continue; var next = new List<Vector3>(); for (int k = 0; k < poly.Count; k++) { Vector3 a = poly[k], b = poly[(k + 1) % poly.Count]; float da = Vector3.Dot(a, n[j]) - d[j], db = Vector3.Dot(b, n[j]) - d[j]; if (da <= 0) next.Add(a); if (da < 0 != db < 0 && Mathf.Abs(da - db) > 1e-6f) next.Add(a + (b - a) * (da / (da - db))); } poly = next; }
                if (poly.Count < 3) continue; var nn = q * new Vector3(n[i].x / size.x, n[i].y / size.y, n[i].z / size.z).normalized; float own = r(.16f); bool green = moss != null && nn.y > .62f; Func<Vector3, Color32> c = p => green ? Mix(gr, hi, .12f + own) : Mix(lo, hi, .35f + p.y * .75f + own + nn.y * .15f);
                Func<Vector3, Vector3> w = p => at + q * new Vector3(p.x * size.x, p.y * size.y, p.z * size.z); for (int k = 1; k + 1 < poly.Count; k++) Tri(w(poly[0]), w(poly[k]), w(poly[k + 1]), nn, c(poly[0]), c(poly[k]), c(poly[k + 1]));
            }
            return this;
        }
        public Hewn Stone(float x, float y, float z, float sx, float sy, float sz, int seed, int cuts, string low, string high, string moss = null, float rx = 0, float ry = 0, float rz = 0) { return Stone(new Vector3(x, y, z), Quaternion.Euler(rx, ry, rz), new Vector3(sx, sy, sz), seed, cuts, low, high, moss); }
        /// a bent tube through these points, x y z and radius each
        public Hewn Tube(float[] f, int m, string from, string to, bool shine = false)
        {
            int k = f.Length / 4; Color32 a = Hex(from, shine), b = Hex(to, shine); var c = new Vector3[k]; for (int i = 0; i < k; i++) c[i] = new Vector3(f[i * 4], f[i * 4 + 1], f[i * 4 + 2]); int o = P.Count; var side = Vector3.zero;
            for (int i = 0; i < k; i++)
            {
                var d = (c[Mathf.Min(k - 1, i + 1)] - c[Mathf.Max(0, i - 1)]).normalized; if (i == 0) side = Vector3.Cross(d, Mathf.Abs(d.y) > .8f ? Vector3.right : Vector3.up).normalized; else side = (side - d * Vector3.Dot(side, d)).normalized; var w = Vector3.Cross(d, side);
                for (int j = 0; j < m; j++) { float g = j * Mathf.PI * 2 / m; var n = side * Mathf.Cos(g) + w * Mathf.Sin(g); P.Add(c[i] + n * f[i * 4 + 3]); N.Add(n); C.Add(Mix(a, b, i / (float)(k - 1))); }
            }
            for (int i = 0; i < k - 1; i++) for (int j = 0; j < m; j++) { int A = o + i * m + j, B = o + i * m + (j + 1) % m, D = A + m, E = B + m; I.Add(A); I.Add(D); I.Add(B); I.Add(B); I.Add(D); I.Add(E); } return this;
        }
        /// an egg, for eyes and buds
        public Hewn Egg(Vector3 at, Vector3 r, string low, string high, bool shine = false, int m = 10)
        {
            Color32 a = Hex(low, shine), b = Hex(high, shine); int o = P.Count, k = m / 2 + 1; for (int i = 0; i <= k; i++) for (int j = 0; j < m; j++) { float g = (i / (float)k - .5f) * Mathf.PI, h = j * Mathf.PI * 2 / m; var n = new Vector3(Mathf.Cos(g) * Mathf.Sin(h), Mathf.Sin(g), Mathf.Cos(g) * Mathf.Cos(h)); P.Add(at + new Vector3(n.x * r.x, n.y * r.y, n.z * r.z)); N.Add(new Vector3(n.x / r.x, n.y / r.y, n.z / r.z).normalized); C.Add(Mix(a, b, i / (float)k)); }
            for (int i = 0; i < k; i++) for (int j = 0; j < m; j++) { int A = o + i * m + j, B = o + i * m + (j + 1) % m, D = A + m, E = B + m; I.Add(A); I.Add(B); I.Add(D); I.Add(B); I.Add(E); I.Add(D); } return this;
        }
        /// the middle of all of it
        public Vector3 Middle { get { Vector3 a = P[0], b = P[0]; foreach (var p in P) { a = new Vector3(Mathf.Min(a.x, p.x), Mathf.Min(a.y, p.y), Mathf.Min(a.z, p.z)); b = new Vector3(Mathf.Max(b.x, p.x), Mathf.Max(b.y, p.y), Mathf.Max(b.z, p.z)); } return (a + b) / 2; } }
        public Mesh Made(string name)
        {
            // the ink line runs along one common direction where faces meet, or it would tear at every edge
            var all = new Dictionary<long, Vector3>(); Func<Vector3, long> key = p => ((long)Mathf.RoundToInt(p.x * 2000) + 40000) * 6400000000L + ((long)Mathf.RoundToInt(p.y * 2000) + 40000) * 80000L + Mathf.RoundToInt(p.z * 2000) + 40000; for (int i = 0; i < P.Count; i++) { Vector3 s; all.TryGetValue(key(P[i]), out s); all[key(P[i])] = s + N[i]; }
            var T = new List<Vector4>(); var U = new List<Vector4>(); for (int i = 0; i < P.Count; i++) { var t = all[key(P[i])].normalized; T.Add(new Vector4(t.x, t.y, t.z, 1)); U.Add(Vector4.zero); } var m = new Mesh { name = name }; m.SetVertices(P); m.SetNormals(N); m.SetTangents(T); m.SetColors(C); m.SetUVs(0, U); m.SetUVs(1, P); m.SetUVs(2, N); m.SetTriangles(I, 0); m.RecalculateBounds(); return m;
        }
    }

    /// what both of them have in common: pieces under one root, and a farewell that ends by itself
    public abstract class PetBody2 : FiendBody
    {
        protected Transform root; protected readonly List<Renderer> own = new List<Renderer>(); protected float clock = UnityEngine.Random.value * 9, hurt; bool lit; static MaterialPropertyBlock block;
        class Farewell : MonoBehaviour { public Action<float> go; void Update() { if (go != null) go(Time.deltaTime); } }
        protected Transform Put(Mesh m, Material mat) { var g = new GameObject(m.name); g.transform.SetParent(root, false); g.AddComponent<MeshFilter>().sharedMesh = m; var r = g.AddComponent<MeshRenderer>(); r.sharedMaterial = mat; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; own.Add(r); return g.transform; }
        public override Vector3 Place { get { return root ? root.position : Vector3.zero; } }
        protected void Blink(float dt) { hurt -= dt; bool on = hurt > 0; if (on == lit) return; lit = on; if (block == null) block = new MaterialPropertyBlock(); block.SetColor(Mats.Flash, on ? new Color(1, 1, 1, .6f) : Color.clear); foreach (var r in own) if (r) r.SetPropertyBlock(on ? block : null); }
        protected Vector3 World(Vector3 p) { return root.position + root.rotation * new Vector3(p.x * root.localScale.x, p.y * root.localScale.y, p.z * root.localScale.z); }
        /// goes on by itself for this long, and is gone
        protected void Last(float s, Action<float> go) { if (!root) return; float t = 0; root.gameObject.AddComponent<Farewell>().go = dt => { t += dt; if (t >= s) Destroy(); else go(dt); }; }
        public override void Destroy() { if (root) UnityEngine.Object.Destroy(root.gameObject); root = null; }
        protected static float S(float a, float b, float x) { x = Mathf.Clamp01((x - a) / (b - a)); return x * x * (3 - 2 * x); }
        protected static Quaternion E(float x, float y = 0, float z = 0) { return Quaternion.Euler(x, y, z); }
    }

    public class GolemBody : PetBody2
    {
        // the joints. Each piece hangs on one of them
        const int Hips = 0, Chest = 1, Head = 2, Jaw = 3, ArmL = 4, ForeL = 5, HandL = 6, ArmR = 7, ForeR = 8, HandR = 9, LegL = 10, FootL = 11, LegR = 12, FootR = 13, Heart = 14, Joints = 15;
        class Piece { public int joint; public Vector3 at; public float drift, late; public Vector3 heap; public Quaternion lies = Quaternion.identity; public float eye; public Transform t; public Vector3 p, p0; public Quaternion q = Quaternion.identity, q0 = Quaternion.identity; }
        static readonly List<Mesh> meshes = new List<Mesh>(); static readonly List<Piece> plan = new List<Piece>(); readonly Piece[] parts;
        const string Lo = "#444a78", Hi = "#9aa5d2", Lo2 = "#5d4f7a", Hi2 = "#b3a3c6", Root = "#3d3040", Root2 = "#7d6470", Pale = "#6f7fae", Pale2 = "#bcc8ea", Moss = "#6d9c55", Glow = "#ff4fb8", Glow2 = "#ffc4ec", Iron = "#34323f", Iron2 = "#6a6878";

        // j: joint. x y z: where it sits on it. hx hz: where it lies in the heap, hy how high; turned by hr. late: when it comes back, 0 first, 1 last
        static void Add(string n, int j, Hewn h, float x, float y, float z, float hx, float hy, float hz, float rx, float ry, float rz, float late, float drift = 0, float eye = 0) { bool head = j == Head; meshes.Add(h.Made("cairn " + n)); var lie = E(rx, ry, rz); plan.Add(new Piece { joint = j, at = new Vector3(x, y, z), heap = new Vector3(hx, hy, hz) - (head ? lie * new Vector3(-x, -y, -z) : lie * h.Middle), lies = lie, late = late, drift = drift, eye = eye }); }
        static void Make()
        {
            meshes.Clear(); plan.Clear();
            // the trunk: whole on the left, open on the right, where an iron cage holds what shines behind it
            Add("hips", Hips, new Hewn().Stone(-.04f, 0, 0, .60f, .27f, .44f, 3, 9, Lo2, Hi2).Stone(.24f, .03f, .02f, .20f, .20f, .30f, 5, 6, Lo2, Hi2, null, 0, 14, 10), 0, 0, 0, -.12f, .15f, -.30f, 8, 40, 4, .30f);
            Add("chest", Chest, new Hewn().Stone(-.25f, .02f, .02f, .56f, .74f, .62f, 11, 14, Lo, Hi, Moss, 2, -4, 3).Tube(new[] { -.05f, .30f, .325f, .012f, -.10f, .17f, .345f, .015f, -.04f, .06f, .345f, .014f, -.13f, -.06f, .345f, .012f, -.09f, -.20f, .335f, .004f }, 5, Glow2, Glow, true).Tube(new[] { -.10f, .17f, .345f, .012f, -.22f, .13f, .345f, .010f, -.30f, .19f, .340f, .003f }, 5, Glow, Glow, true).Tube(new[] { -.34f, .33f, .315f, .004f, -.38f, .22f, .330f, .007f, -.33f, .10f, .335f, .007f, -.40f, -.02f, .330f, .004f }, 5, "#2b2f52", "#2b2f52").Tube(new[] { -.20f, -.10f, .345f, .004f, -.29f, -.17f, .338f, .007f, -.24f, -.27f, .335f, .004f }, 5, "#2b2f52", "#2b2f52").Stone(-.44f, -.20f, .20f, .20f, .26f, .24f, 14, 6, Lo2, Hi2, null, 0, 20, 6), 0, 0, 0, -.42f, .30f, .06f, 74, 20, 12, .42f);
            Add("back", Chest, new Hewn().Stone(.12f, .25f, -.14f, .80f, .28f, .40f, 17, 11, Lo2, Hi2, Moss, -6, 5, -4), 0, 0, 0, .36f, .15f, -.36f, 10, -32, 172, .46f);
            Add("belly", Chest, new Hewn().Stone(.20f, -.32f, 0, .42f, .18f, .46f, 23, 8, Lo, Hi, null, 0, 8, -5), 0, 0, 0, .50f, .10f, .16f, 4, 70, 8, .38f);
            Add("spine", Chest, new Hewn().Tube(new[] { .06f, -.36f, -.20f, .055f, .05f, -.20f, -.25f, .062f, .05f, -.05f, -.27f, .058f, .05f, .10f, -.25f, .062f, .04f, .24f, -.20f, .055f, .02f, .42f, -.05f, .05f, 0, .50f, .06f, .044f }, 7, Root, Root2), 0, 0, 0, .10f, .07f, -.62f, 82, 64, 0, .40f);
            for (int i = 0; i < 3; i++) { float y = .13f - .15f * i, w = .47f - .05f * i, r = .030f; Add("rib " + i, Chest, new Hewn().Tube(new[] { .08f, y + .05f, -.25f, r, .30f, y + .06f, -.27f, r * 1.05f, w, y + .02f, -.12f, r * 1.05f, w + .02f, y - .03f, .08f, r, w - .10f, y - .06f, .25f, r * .85f, i == 1 ? .27f : .16f, y - .07f, .31f, r * .9f }, 6, Iron, Iron2), 0, 0, 0, .62f - .16f * i, .06f, .42f + .10f * i, 90, 30 + 50 * i, 8, .50f + .03f * i); }
            Add("heart", Heart, new Hewn().Stone(Vector3.zero, E(45, 0, 35), new Vector3(.17f, .17f, .17f), 7, 7, Glow, Glow2, null, true), 0, 0, 0, .06f, .20f, .04f, 0, 0, 0, .02f, .012f);
            // the head: two stones that never belonged together. Its brow hangs down to the sides, so that it always looks a little sorry
            Add("head", Head, new Hewn().Stone(-.070f, .040f, -.02f, .31f, .35f, .36f, 31, 8, Lo, Hi, Moss, 0, 3, 2).Stone(.140f, .055f, -.03f, .19f, .31f, .32f, 34, 9, Pale, Pale2, null, 0, -6, -4).Stone(-.105f, .135f, .165f, .23f, .060f, .10f, 37, 3, Lo2, Hi2, null, 6, 0, 20).Stone(.125f, .125f, .145f, .17f, .050f, .09f, 38, 3, Lo2, Hi2, null, 6, 0, -22).Egg(new Vector3(-.092f, .040f, .152f), new Vector3(.082f, .072f, .026f), "#14101c", "#14101c").Egg(new Vector3(.112f, .040f, .130f), new Vector3(.062f, .062f, .024f), "#14101c", "#14101c").Stone(.015f, -.030f, .175f, .060f, .11f, .06f, 40, 4, Lo2, Hi2).Tube(new[] { -.165f, .19f, .150f, .004f, -.130f, .10f, .176f, .006f, -.175f, -.02f, .160f, .006f, -.150f, -.11f, .150f, .003f }, 5, "#2b2f52", "#2b2f52"), 0, 0, 0, .06f, .20f, .98f, -14, 12, 9, 1);
            Add("eye", Head, new Hewn().Egg(Vector3.zero, new Vector3(.046f, .046f, .016f), Glow, Glow2, true), -.086f, .030f, .172f, .06f, .20f, .98f, -14, 12, 9, 1, 0, 1); Add("small eye", Head, new Hewn().Egg(Vector3.zero, new Vector3(.028f, .029f, .014f), Glow, Glow2, true), .108f, .028f, .149f, .06f, .20f, .98f, -14, 12, 9, 1, 0, .6f);
            Add("jaw", Jaw, new Hewn().Stone(0, -.03f, .02f, .25f, .10f, .22f, 43, 7, Lo2, Hi2, null, 0, 0, -4).Stone(-.06f, .035f, .11f, .035f, .05f, .03f, 44, 2, Pale, Pale2).Stone(.05f, .030f, .11f, .030f, .04f, .03f, 45, 2, Pale, Pale2), 0, 0, 0, .40f, .06f, 1.02f, 0, -50, 176, .92f, .006f);
            // the left arm is all there: a mossy boulder, a block, a slab that was a gravestone once, three fingers
            Add("shoulder", ArmL, new Hewn().Stone(-.03f, .02f, 0, .46f, .44f, .50f, 51, 13, Lo, Hi, Moss, 0, 20, 8), 0, 0, 0, -.78f, .20f, -.10f, 20, 60, 30, .60f);
            Add("arm", ArmL, new Hewn().Stone(0, -.29f, 0, .27f, .27f, .29f, 53, 8, Lo2, Hi2).Stone(0, -.29f, 0, .30f, .07f, .32f, 54, 5, Iron, Iron2), 0, 0, 0, -.70f, .14f, .34f, 0, 25, 90, .64f);
            Add("slab", ForeL, new Hewn().Stone(0, -.21f, 0, .34f, .46f, .25f, 57, 7, Lo, Hi, null, 0, 90, 0).Tube(new[] { -.128f, -.10f, .05f, .010f, -.130f, -.30f, .05f, .010f }, 5, Glow, Glow, true).Tube(new[] { -.130f, -.13f, -.05f, .009f, -.131f, -.19f, .05f, .009f, -.131f, -.25f, -.05f, .009f }, 5, Glow, Glow, true), 0, 0, 0, -.46f, .13f, .60f, 90, 15, 0, .68f);
            Add("fist", HandL, new Hewn().Stone(0, -.07f, 0, .27f, .17f, .25f, 61, 8, Lo2, Hi2).Stone(-.02f, -.20f, .09f, .09f, .17f, .09f, 62, 5, Lo, Hi, null, -12).Stone(-.03f, -.21f, -.01f, .09f, .18f, .09f, 63, 5, Lo, Hi).Stone(-.02f, -.19f, -.11f, .085f, .15f, .08f, 64, 5, Lo, Hi, null, 12).Stone(.11f, -.13f, .07f, .08f, .14f, .08f, 65, 5, Lo, Hi, null, -14, 0, 24), 0, 0, 0, -.34f, .13f, .84f, 74, -30, 12, .72f);
            // the right one was never found whole. A stump, an end of root, and the forearm hangs on by its light
            Add("stump", Chest, new Hewn().Stone(.52f, .27f, -.03f, .28f, .27f, .34f, 71, 9, Lo2, Hi2, null, 0, 0, -14).Tube(new[] { .60f, .24f, -.02f, .050f, .66f, .15f, -.01f, .044f, .69f, .07f, 0, .012f }, 6, Root, Root2), 0, 0, 0, .74f, .14f, -.12f, 30, 15, 60, .55f);
            Add("splinter", ArmR, new Hewn().Tube(new[] { 0, .08f, 0, .010f, .010f, .02f, .006f, .040f, 0, -.07f, 0, .034f, -.012f, -.14f, 0, .006f }, 6, Root2, Root), 0, 0, 0, .86f, .05f, .20f, 88, 30, 0, .76f, .035f);
            Add("forearm", ForeR, new Hewn().Stone(0, -.18f, 0, .30f, .40f, .30f, 77, 10, Lo, Hi, null, 0, 25, 0).Stone(0, -.10f, 0, .325f, .06f, .325f, 78, 5, Iron, Iron2, null, 0, 25, 4).Tube(new[] { .0f, .16f, 0, .030f, .0f, .02f, 0, .046f }, 6, Root2, Root), 0, 0, 0, .80f, .17f, .52f, 80, -30, 14, .80f, .020f);
            Add("great hand", HandR, new Hewn().Stone(0, -.10f, 0, .33f, .22f, .32f, 81, 9, Lo2, Hi2).Stone(.02f, -.27f, .12f, .11f, .20f, .11f, 82, 5, Lo, Hi, null, -14).Stone(.04f, -.28f, 0, .11f, .21f, .11f, 83, 5, Lo, Hi).Stone(.02f, -.26f, -.12f, .10f, .18f, .10f, 84, 5, Pale, Pale2, null, 14).Stone(-.15f, -.17f, .09f, .10f, .17f, .10f, 85, 5, Lo, Hi, null, -14, 0, -26), 0, 0, 0, .58f, .17f, .74f, 84, 20, 0, .84f, .026f);
            // the legs
            Add("thigh", LegL, new Hewn().Stone(0, 0, 0, .27f, .26f, .29f, 91, 9, Lo, Hi), 0, 0, 0, -.52f, .13f, -.46f, 0, 50, 90, .20f); Add("foot", FootL, new Hewn().Stone(0, .13f, 0, .24f, .24f, .26f, 93, 7, Lo2, Hi2).Stone(0, .065f, .06f, .31f, .13f, .42f, 94, 8, Lo, Hi), 0, 0, 0, -.88f, .02f, .02f, 0, -40, 0, .06f);
            Add("shin", LegR, new Hewn().Tube(new[] { 0, .14f, 0, .062f, 0, .08f, 0, .042f, 0, -.06f, 0, .038f, 0, -.13f, 0, .058f }, 7, Root, Root2).Stone(.0f, .11f, 0, .19f, .13f, .20f, 97, 6, Lo2, Hi2), 0, 0, 0, .16f, .08f, -.52f, 90, -60, 0, .24f); Add("other foot", FootR, new Hewn().Stone(0, .12f, -.02f, .22f, .20f, .24f, 98, 7, Lo, Hi).Stone(0, .06f, .05f, .30f, .12f, .40f, 99, 8, Lo2, Hi2), 0, 0, 0, .96f, .02f, -.20f, 0, 60, 0, .10f);
            // crumbs that never quite found their place
            var c = new[] { new Vector3(.64f, .42f, -.16f), new Vector3(.46f, .52f, .04f), new Vector3(.78f, .26f, .10f), new Vector3(.36f, .44f, -.34f), new Vector3(-.46f, .55f, -.24f) }; for (int i = 0; i < c.Length; i++) Add("crumb " + i, Chest, new Hewn().Stone(0, 0, 0, .11f - .012f * i, .09f, .10f, 101 + i, 5, i % 2 == 0 ? Lo : Lo2, i % 2 == 0 ? Hi : Hi2), c[i].x, c[i].y, c[i].z, .95f * Mathf.Cos(i * 1.7f), .04f, .95f * Mathf.Sin(i * 1.7f), 0, i * 60, 0, .86f + .02f * i, .05f);
            // and what has grown on him since: one flower
            Add("flower", ArmL, new Hewn().Tube(new[] { 0, 0, 0, .012f, .02f, .10f, .01f, .009f, .0f, .19f, .03f, .007f }, 5, "#4d7f45", "#7db565").Egg(new Vector3(0, .205f, .035f), new Vector3(.026f, .020f, .026f), "#ffcf6b", "#fff0b8").Egg(new Vector3(.042f, .205f, .035f), new Vector3(.030f, .010f, .022f), "#f4f0ff", "#ffffff", false, 7).Egg(new Vector3(-.042f, .205f, .035f), new Vector3(.030f, .010f, .022f), "#f4f0ff", "#ffffff", false, 7).Egg(new Vector3(0, .205f, .077f), new Vector3(.022f, .010f, .030f), "#f4f0ff", "#ffffff", false, 7).Egg(new Vector3(0, .205f, -.007f), new Vector3(.022f, .010f, .030f), "#f4f0ff", "#ffffff", false, 7).Egg(new Vector3(.035f, .06f, .01f), new Vector3(.040f, .008f, .018f), "#4d7f45", "#8fc46f", false, 7), -.10f, .20f, .04f, -.86f, .40f, -.06f, 12, 0, 16, .62f);
        }

        public GolemBody(bool whole = false)
        {
            if (meshes.Count == 0 || !meshes[0]) Make(); root = new GameObject("Cairn").transform; parts = new Piece[plan.Count]; for (int i = 0; i < parts.Length; i++) { var a = plan[i]; parts[i] = new Piece { joint = a.joint, at = a.at, drift = a.drift, late = a.late, heap = a.heap, lies = a.lies, eye = a.eye, t = Put(meshes[i], Mats.Actor), p = a.heap, q = a.lies, p0 = a.heap, q0 = a.lies }; }
            if (!whole) { lie = 0; apart = 1; mode = 3; t = 0; }
        }

        // ---- what he is doing. mode 0: whole. 1: falling to pieces. 2: lying there. 3: gathering. 4: bursting on purpose. 5: leaving ----
        float roar, guard; int mode; float t, apart, lie, step, amp, wind, held, struck = 9, shake, turnWas, lean, sad; Vector3 lagHand = new Vector3(.74f, .34f, .22f), lagV; bool begun, puffed; public const float Falling = .95f, Gathering = 2.3f, Bursting = 1.45f;
        static readonly MoveOf[] all = { new MoveOf("blow", 1.05f, .42f), new MoveOf("taunt", 1.75f, .62f), new MoveOf("brace", 3f, .25f, true), new MoveOf("stomp", 1.10f, .46f), new MoveOf("call", 1.30f, .55f), new MoveOf("burst", Bursting, .30f), new MoveOf("break", Falling + .35f, .35f), new MoveOf("gather", Gathering, 2f) };
        public override MoveOf[] Moves { get { return all; } } public override Vector3 Muzzle { get { return root ? World(jp[Heart]) : Vector3.zero; } }
        protected override void Began(string n) { if (n == "burst") Burst(); else if (n == "break") Break(); else if (n == "gather") Gather(); }
        public override bool Ready { get { return mode == 0 || mode == 4; } }
        public void Break() { if (mode == 1 || mode == 2) return; mode = 1; t = 0; Keep(); } public void Gather() { if (mode == 3 || mode == 0) return; mode = 3; t = 0; Keep(); } public void Burst() { if (mode != 0) return; mode = 4; t = 0; puffed = false; }
        void Keep() { foreach (var a in parts) { a.p0 = a.p; a.q0 = a.q; } }
        public override void Snap() { struck = 0; held = 0; } public override void Hurt() { hurt = .14f; shake = 1; }
        public override void Leave() { if (!root) return; mode = 5; t = 0; Keep(); var at = root.position; float yaw = turnWas; Last(1.5f, dt => Set(at, yaw, 0, 0, 0, 1, dt)); }

        // an arm to a place: the elbow goes where bow points
        static void Reach(Vector3 s, Vector3 h, float a, float b, Vector3 bow, out Vector3 e, out Quaternion qa, out Quaternion qb) { var v = h - s; float d = Mathf.Clamp(v.magnitude, Mathf.Abs(a - b) + .03f, a + b - .01f); v = v.normalized; bow = (bow - v * Vector3.Dot(bow, v)).normalized; float x = (a * a - b * b + d * d) / (2 * d), y = Mathf.Sqrt(Mathf.Max(0, a * a - x * x)); e = s + v * x + bow * y; var w = s + v * d; qa = Along(e - s, bow); qb = Along(w - e, bow); }
        // a turn that takes down onto this direction, with the back of the arm towards bow
        static Quaternion Along(Vector3 d, Vector3 bow) { return Quaternion.LookRotation((-bow + d.normalized * Vector3.Dot(bow, d.normalized)).normalized, -d.normalized); }
        static Vector3 Lerp3(Vector3 a, Vector3 b, float k) { return a + (b - a) * k; }

        readonly Vector3[] jp = new Vector3[Joints]; readonly Quaternion[] jq = new Quaternion[Joints];
        void On(int j, int up, Vector3 at, Quaternion q) { jp[j] = jp[up] + jq[up] * at; jq[j] = jq[up] * q; }
        // where every joint is while he is whole
        void Stand(float v, float dt)
        {
            bool walks = v > .2f; amp = Mathf.MoveTowards(amp, walks ? 1 : 0, dt * 4); float round = 1.25f + .20f * Mathf.Min(v, 5), was = step; step += dt * v / round; float half = .275f * round * amp; if (walks) for (int k = 0; k < 2; k++) if (Mathf.Floor(was + k * .5f + .45f) != Mathf.Floor(step + k * .5f + .45f)) { var f = World(new Vector3(k == 0 ? -.24f : .24f, 0, half * .8f)); Fx.Dust(f, 3, 1.6f); Sfx.Play("hoofg", .45f, .55f, f); }
            float bob = -Mathf.Abs(Mathf.Sin((step + .10f) * Mathf.PI * 2)) * .055f * amp, sway = Mathf.Sin(step * Mathf.PI * 2) * amp, slow = Mathf.Sin(clock * 1.25f), breath = slow * (1 - amp);
            // the blow: both arms go up, stay there for a moment, and come down where the enemy stands
            float up = S(0, 1, wind), fall = held > 0 ? S(0, .15f, held) : 0; struck += dt; float hit = struck < .9f ? 1 - S(.26f, .85f, struck) : 0; float down = Mathf.Max(hit, fall * up), rise = up * (1 - fall) * (1 - hit);
            // now and then his head slips to one side, and he sets it right with his good hand
            float idle = amp < .1f && wind <= 0 && hit <= 0 && mode == 0 && act == null ? 1 : 0; sad = idle > 0 ? sad + dt : Mathf.Min(sad, 2); if (sad > 11) sad = 0; float slip = S(5.0f, 6.0f, sad) * (1 - S(7.25f, 7.55f, sad)), lift = S(6.1f, 7.0f, sad) * (1 - S(7.9f, 8.9f, sad));
            // the challenge: two blows on his own chest, then he throws himself open and roars. The brace: the gravestone on his arm before him. The stomp. The call: a hand on the light in his chest, and out with it
            float beatIn = Phase("taunt", 0, .16f, .50f, .62f), knock = beatIn * Mathf.Abs(Mathf.Sin(Mathf.Clamp01((actT - .10f) / .40f) * Mathf.PI * 2)), roar = Phase("taunt", .48f, .64f, 1.25f, 1.70f), quake = roar * Mathf.Sin(clock * 47); float guard = act != null && act.name == "brace" ? S(0, .25f, actT) * (1 - S(act.length - .35f, act.length, actT)) : 0; float knee = Phase("stomp", 0, .30f, .38f, .46f), stamp = Phase("stomp", .40f, .47f, .62f, 1.05f), take = Phase("call", 0, .28f, .42f, .56f), give = Phase("call", .44f, .56f, .85f, 1.28f); this.roar = Mathf.Max(roar, Mathf.Max(give, take * .5f)); this.guard = guard;
            jp[Hips] = new Vector3(.02f * sway, .70f + bob - .12f * down + .02f * rise, -.05f * down) + new Vector3(.05f * knee, -.05f * roar - .15f * guard - .10f * stamp + .03f * knee, .08f * roar - .06f * guard); jq[Hips] = E(4 + 10 * down - 6 * rise + 3 * amp + 6 * guard + 8 * stamp, 5 * sway, -4 * sway - 9 * knee);
            On(Chest, Hips, new Vector3(0, .47f + .012f * breath, .02f), E(9 + 26 * down - 20 * rise + 4 * amp + 1.5f * breath + lean - 24 * roar - 8 * beatIn + 12 * guard + 12 * stamp - 6 * knee + 8 * take - 12 * give, -9 * sway + 24 * guard, 2.5f * sway + 2 * slow * (1 - amp))); On(Heart, Chest, new Vector3(.14f, -.03f, .02f), E(0, clock * 50, 0));
            On(Head, Chest, new Vector3(-.01f - .05f * slip, .53f - .035f * slip, .25f), E(2 - 18 * down + 16 * rise - 3 * amp + 5 * Mathf.Sin(clock * .43f) * idle - 10 * roar + 2 * quake - 14 * guard - 10 * stamp + 14 * take, 16 * Mathf.Sin(clock * .31f) * idle * (1 - Mathf.Max(slip, lift)) + 7 * sway, 5 + 25 * slip + 4 * sway)); On(Jaw, Head, new Vector3(.01f, -.165f, .055f), E(4 + 16 * rise + 10 * hit + 2 * slow + 30 * roar + 2 * quake + 12 * give, 0, -5 - 6 * slip));
            // the good arm
            var sL = jp[Chest] + jq[Chest] * new Vector3(-.60f, .29f, 0); jp[ArmL] = sL; var hL = new Vector3(-.80f - .03f * breath, .44f, .20f - .34f * sway); hL = Lerp3(hL, new Vector3(-.42f, 2.05f, -.02f), rise); hL = Lerp3(hL, new Vector3(-.26f, .30f, .92f), down); hL = Lerp3(hL, jp[Head] + jq[Head] * new Vector3(-.26f, .14f, .06f), lift); hL = Lerp3(hL, jp[Chest] + jq[Chest] * new Vector3(-.16f, .06f, .48f + .34f * (1 - knock)), beatIn); hL = Lerp3(hL, new Vector3(-1.12f, 1.42f + .02f * quake, .30f), roar); hL = Lerp3(hL, new Vector3(-.10f, .88f, .74f), guard); hL = Lerp3(hL, new Vector3(-.72f, .92f, .10f), Mathf.Max(knee, stamp)); hL = Lerp3(hL, new Vector3(-.62f, .62f, .10f), Mathf.Max(take, give)); Vector3 e; Quaternion a, b; Reach(sL, hL, .42f, .44f, Lerp3(new Vector3(-.75f, -.1f, -.65f), new Vector3(-.9f, .5f, .1f), guard), out e, out a, out b); jq[ArmL] = a; jp[ForeL] = e; jq[ForeL] = b; jp[HandL] = e + b * new Vector3(0, -.44f, 0); jq[HandL] = b;
            // the other one follows where its shoulder goes, a little late, like something on a string
            var sR = jp[Chest] + jq[Chest] * new Vector3(.66f, .10f, 0); var hR = new Vector3(.78f, .40f + .03f * Mathf.Sin(clock * 1.7f), .22f + .30f * sway); hR = Lerp3(hR, new Vector3(.50f, 2.10f, -.10f), rise); hR = Lerp3(hR, new Vector3(.24f, .32f, 1.00f), down); hR = Lerp3(hR, new Vector3(.86f, .62f, .10f), beatIn); hR = Lerp3(hR, new Vector3(1.22f, 1.52f - .02f * quake, .28f), roar); hR = Lerp3(hR, new Vector3(.42f, .30f, .58f), guard); hR = Lerp3(hR, new Vector3(.88f, 1.02f, .06f), Mathf.Max(knee, stamp)); hR = Lerp3(hR, jp[Heart] + new Vector3(.06f, .02f, .34f), take); hR = Lerp3(hR, new Vector3(.34f, 1.34f, .98f), give); int n = Mathf.Max(1, Mathf.CeilToInt(dt / .012f)); bool quick = down > .1f || act != null; float w = quick ? 900 : 130, z = quick ? 46 : 11; for (int k = 0; k < n; k++) { lagV += ((hR - lagHand) * w - lagV * z) * (dt / n); lagHand += lagV * (dt / n); }
            Reach(sR, lagHand, .46f, .42f, new Vector3(.8f, 0, -.6f), out e, out a, out b); jp[ArmR] = Lerp3(sR, e, .52f); jq[ArmR] = a; jp[ForeR] = e; jq[ForeR] = b; jp[HandR] = e + b * new Vector3(0, -.44f, 0); jq[HandR] = b;
            // the feet stand still on the ground while they carry him; the thighs hang between hip and foot
            for (int k = 0; k < 2; k++) { float g = Mathf.Repeat(step + k * .5f, 1), at, up_ = 0, pitch = 0; if (g < .55f) at = half * (1 - g / .55f * 2); else { float u = (g - .55f) / .45f; at = half * (-1 + 2 * S(0, 1, u)); up_ = Mathf.Sin(u * Mathf.PI) * .17f * amp; pitch = 16 * Mathf.Sin(u * Mathf.PI * 2) * amp; } float x = (k == 0 ? -1 : 1) * (.23f + .05f * down); if (k == 1) { up_ += .34f * knee; pitch -= 12 * knee; at += .10f * knee + .12f * stamp; } x *= 1 + .35f * Mathf.Max(roar, guard); int f = k == 0 ? FootL : FootR, l = k == 0 ? LegL : LegR; jp[f] = new Vector3(x, up_, at + (k == 0 ? .05f : -.04f) * (1 - amp)); jq[f] = E(pitch, k == 0 ? -10 : 12); var h = jp[Hips] + jq[Hips] * new Vector3((k == 0 ? -1 : 1) * .19f, -.10f, 0); var top = jp[f] + jq[f] * new Vector3(0, .22f, 0); jp[l] = Lerp3(h, top, .5f); jq[l] = Along(top - h, new Vector3(0, 0, -1)); }
        }

        public override void Set(Vector3 at, float yaw, float v, float mouth, float tumble, float size, float dt)
        {
            if (!root) return; clock += dt; t += dt; if (!begun) { begun = true; turnWas = yaw; } float bend = Mathf.DeltaAngle(turnWas * Mathf.Rad2Deg, yaw * Mathf.Rad2Deg) / Mathf.Max(dt, .001f); turnWas = yaw; lean = Mathf.Lerp(lean, Mathf.Clamp(Mathf.Abs(bend) * .02f, 0, 4), 1 - Mathf.Exp(-5 * dt)); shake = Mathf.MoveTowards(shake, 0, dt * 4);
            bool now = Acting(dt); if (act != null && act.name == "blow") { mouth = Mathf.Clamp01(actT / .24f); if (actT > act.moment) mouth = 0; } if (now) Moment(act != null ? act.name : "");
            wind = mouth; held = mouth >= 1 ? held + dt : 0; root.position = at; root.rotation = E(0, yaw * Mathf.Rad2Deg); root.localScale = Vector3.one * (Tall * size); Stand(mode == 0 || mode == 4 ? v : 0, dt);
            float gone = 0, burst = 0; if (mode == 4) { burst = S(.14f, .40f, t) * (1 - S(.78f, 1.36f, t)); if (!puffed && t > .14f) puffed = true; if (t >= Bursting) mode = 0; } if (mode == 1 && t >= Falling + .35f) { mode = 2; t = 0; } if (mode == 3 && t >= Gathering) mode = 0; if (mode == 5) gone = S(.7f, 1.5f, t);
            for (int i = 0; i < parts.Length; i++)
            {
                var a = parts[i]; var q = jq[a.joint]; var p = jp[a.joint] + q * a.at; float seed = i * 1.93f; if (a.drift > 0) { p += new Vector3(Mathf.Sin(clock * 1.1f + seed), Mathf.Sin(clock * 1.5f + seed * 2), Mathf.Cos(clock * .9f + seed)) * a.drift; q = q * E(Mathf.Sin(clock * .8f + seed) * a.drift * 200, Mathf.Sin(clock * .6f + seed) * a.drift * 260, 0); }
                if (shake > 0) p += new Vector3(Mathf.Sin(clock * 71 + seed * 3), Mathf.Sin(clock * 83 + seed), Mathf.Cos(clock * 77 + seed * 2)) * (.035f * shake);
                if (burst > 0 || mode == 4) { var o = p - new Vector3(0, .95f, .05f); var d = (o + new Vector3(Mathf.Sin(seed), .15f, Mathf.Cos(seed)) * .25f).normalized; float far = 1.0f + .6f * Mathf.Abs(Mathf.Sin(seed * 2.3f)); if (a.joint == Heart || a.joint == Head || a.eye > 0) far = a.joint == Heart ? .0f : .35f; var side = d; side.y = Mathf.Abs(d.y) * .5f + .12f; p += side * (far * burst); p -= (p - new Vector3(0, .9f, 0)) * (.22f * S(0, .10f, t) * (1 - S(.12f, .2f, t))); q = E(0, 200 * burst * (i % 2 == 0 ? 1 : -1), 90 * burst) * q; }
                if (mode == 1 || mode == 5) { float late = (a.joint == Head || a.joint == Jaw ? .30f : a.joint == Chest || a.joint == Heart ? .13f : a.joint == ArmR || a.joint == ForeR || a.joint == HandR ? 0 : a.joint == LegL || a.joint == LegR ? .06f : .09f) + .03f * Mathf.Repeat(seed, 1), g = Mathf.Max(0, t - late), drop = Mathf.Max(.05f, a.p0.y - a.heap.y), T0 = Mathf.Sqrt(drop / 5.2f), u = Mathf.Clamp01(g / T0); float y = g < T0 ? a.p0.y - 5.2f * g * g : a.heap.y + Mathf.Max(0, .10f * Mathf.Min(1, drop) * Mathf.Sin(Mathf.Clamp01((g - T0) / .22f) * Mathf.PI)); if (a.p0.y <= a.heap.y) y = Mathf.Lerp(a.p0.y, a.heap.y, u); float k = S(0, 1, Mathf.Clamp01(g / (T0 + .18f))); p = new Vector3(a.p0.x + (a.heap.x - a.p0.x) * k, y - .75f * gone, a.p0.z + (a.heap.z - a.p0.z) * k); q = Quaternion.Slerp(a.q0, a.lies, k); }
                else if (mode == 2) { p = a.heap; q = a.lies; if (a.joint == Heart) p.y += .03f * Mathf.Sin(clock * 2); if (a.joint == Head) q = E(0, 9 * Mathf.Sin(clock * .7f), 0) * q; }
                else if (mode == 3) { float from = a.late * (Gathering - .75f), g = Mathf.Clamp01((t - from) / .62f), k = S(0, 1, g); var over = Lerp3(a.p0, p, k); over.y += Mathf.Sin(k * Mathf.PI) * (.18f + .25f * Mathf.Repeat(seed, 1)); if (g <= 0) over += new Vector3(Mathf.Sin(clock * 60 + seed), 0, Mathf.Cos(clock * 55 + seed)) * (.006f * S(from - .5f, from, t)); p = over; q = Quaternion.Slerp(a.q0, q, k); if (g > 0 && g < 1) Thread(jp[Heart], p, .022f, .8f * Mathf.Sin(g * Mathf.PI)); }
                a.p = p; a.q = q; a.t.localPosition = p; a.t.localRotation = q; float z = 1; if (a.eye > 0) { float b = Mathf.Repeat(clock + .1f, 4.3f); z = b < .12f ? .12f : mode == 2 ? .45f + .1f * Mathf.Sin(clock * 3) : mode == 5 ? 1 - gone : 1; if (a.eye < 1 && Mathf.Repeat(clock, 2.9f) < .07f) z = .3f; a.t.localScale = new Vector3(1, z * (1 + .35f * wind), 1); } else if (a.joint == Heart) { float pulse = 1 + .10f * Mathf.Sin(clock * (mode == 0 ? 2.6f : 5)) + .5f * wind + .5f * burst + .7f * roar; a.t.localScale = Vector3.one * (pulse * (1 - gone)); }
            }
            Shine(gone, burst); Blink(dt);
        }
        // what belongs to a moment and hurts nobody: dust and light
        void Moment(string n) { var c = World(new Vector3(0, 0, .7f)); if (n == "blow") { Snap(); Fx.Dust(c, 10, 4); Fx.Shock(c, 1.1f, Fx.Hex, .3f); } else if (n == "taunt") { shake = .5f; Fx.Shock(root.position, 2.4f, Fx.Hex, .5f); Fx.Dust(root.position, 8, 4); } else if (n == "stomp") { shake = .4f; Fx.Dust(World(new Vector3(.3f, 0, .2f)), 14, 5); } else if (n == "call") Fx.Flash(World(new Vector3(.34f, 1.3f, 1.05f)), .8f, Fx.Hex); }
        /// 1: as tall as he was made, 1.95 m
        const float Tall = 1;
        // a thread of light between two places on him, trembling
        void Thread(Vector3 a, Vector3 b, float w, float al) { var d = b - a; var bow = new Vector3(Mathf.Sin(clock * 3 + a.x * 9), Mathf.Cos(clock * 2.3f + b.x * 7), Mathf.Sin(clock * 2.7f)) * (.05f * Mathf.Min(1, d.magnitude * 2)); Vector3 m = (a + b) / 2 + bow, was = World(a); for (int i = 1; i <= 4; i++) { float u = i / 4f; var q = World(Lerp3(Lerp3(a, m, u), Lerp3(m, b, u), u)); Fx.Strip(was, q, w, w, Fx.Hex, al, al); was = q; } }
        void Shine(float gone, float burst)
        {
            float beat = .75f + .25f * Mathf.Sin(clock * 2.6f), on = (mode == 2 ? .35f : 1) * (1 - gone); Vector3 h = parts[0].p; foreach (var a in parts) if (a.joint == Heart) h = a.p; Fx.Dot(World(h), .34f + .14f * wind + .5f * burst + .34f * roar, Fx.Hex, .55f * beat * on); Fx.Dot(World(h), .13f, Fx.White, .5f * beat * on);
            if (mode == 0 || mode == 4)
            {
                Vector3 s = jp[Chest] + jq[Chest] * new Vector3(.66f, .14f, 0), f = Vector3.zero, sp = f, hand = f; Quaternion fq = Quaternion.identity; Vector3 fl = f, ft = f, fr = f, frt = f; foreach (var a in parts) { if (a.joint == ForeR) { f = a.p; fq = a.q; } if (a.joint == ArmR) sp = a.p; if (a.joint == HandR) hand = a.p; if (a.joint == LegL) fl = a.p; if (a.joint == LegR) fr = a.p; if (a.joint == FootL) ft = a.p; if (a.joint == FootR) frt = a.p; }
                for (int i = 0; i < 3; i++) { float g = i * 2.1f + clock * .5f; var o = new Vector3(Mathf.Sin(g), 0, Mathf.Cos(g)) * .055f; Thread(s + o * .6f, sp + o, .011f, .75f * beat); Thread(sp + o, f + fq * (o * 1.4f + new Vector3(0, .14f, 0)), .011f, .75f * beat); Thread(f + fq * (o * 1.6f + new Vector3(0, -.36f, 0)), hand + o * 1.4f, .010f, .6f * beat); }
                if (burst > .05f) for (int i = 0; i < parts.Length; i += 2) if (parts[i].eye <= 0) Thread(h, parts[i].p, .020f, .55f * burst);
            }
            // while he braces, a pane of light stands before the stone
            if (guard > .05f) { Vector3 g = Vector3.zero; foreach (var a in parts) if (a.joint == ForeL) g = a.p; for (int i = 0; i < 5; i++) { float x = (i - 2) * .20f; Fx.Strip(World(g + new Vector3(x, -.62f, .30f - x * x * .5f)), World(g + new Vector3(x, .52f, .30f - x * x * .5f)), .10f, .10f, Fx.Hex, .26f * guard, .10f * guard); } }
            Fx.Ring(World(new Vector3(0, .04f, 0)), 0, mode == 1 || mode == 2 || mode == 3 ? .95f : .62f, new Color(.12f, .06f, .16f), .45f * (1 - gone), 0, false);
        }
    }

    public class PhantomBody : PetBody2
    {
        const int Rows = 12, Cols = 20, Sleeve = 8, Round = 10, Rags = 7, Long = 7, Wisps = 5; static Mesh mask, line, eye, handL, handR, shard; static readonly int Tone = Shader.PropertyToID("_Color");
        // the shroud from the tip of the hood, which hangs over backwards, down to where it ends: height, depth, half its width, half its depth
        static readonly float[] Cut = { 1.60f, -.56f, .004f, .004f, 1.76f, -.49f, .040f, .036f, 1.87f, -.32f, .080f, .070f, 1.90f, -.13f, .130f, .115f, 1.82f, .01f, .175f, .165f, 1.69f, .05f, .190f, .185f, 1.55f, .05f, .175f, .175f, 1.43f, .00f, .125f, .120f, 1.34f, -.02f, .205f, .130f, 1.23f, -.03f, .250f, .150f, 1.08f, -.04f, .215f, .145f, .92f, -.06f, .170f, .130f, .76f, -.10f, .165f, .135f, .61f, -.16f, .190f, .150f, .47f, -.24f, .215f, .160f, .34f, -.34f, .215f, .150f, .23f, -.46f, .190f, .125f, .15f, -.60f, .150f, .090f, .10f, -.74f, .100f, .050f };
        static Material Veil { get { return Mats.Get("SpireGhost"); } } static Material Air { get { return Mats.Get("SpireSpirit"); } } static readonly int Seen = Shader.PropertyToID("_Seen"), Thick = Shader.PropertyToID("_Thick");
        static void Make()
        {
            // the mask: smooth and pale, no mouth. Two shut eyes and a crack
            mask = new Hewn().Egg(Vector3.zero, new Vector3(.122f, .158f, .052f), "#cfc9e6", "#f7f4ff", false, 18).Egg(new Vector3(0, -.012f, .046f), new Vector3(.017f, .042f, .020f), "#ddd8ee", "#f7f4ff", false, 8).Tube(new[] { .030f, .152f, .012f, .003f, .046f, .110f, .036f, .005f, .030f, .078f, .050f, .005f, .056f, .044f, .048f, .003f }, 5, "#3a3357", "#3a3357").Made("hush mask");
            line = new Hewn().Tube(new[] { -.036f, .008f, 0, .003f, -.020f, -.007f, .004f, .0065f, 0, -.012f, .006f, .0075f, .020f, -.007f, .004f, .0065f, .036f, .008f, 0, .003f }, 5, "#3a3357", "#3a3357").Made("hush lid"); eye = new Hewn().Egg(Vector3.zero, new Vector3(.030f, .034f, .012f), "#ff5fc0", "#ffd3f0", true, 10).Made("hush eye"); shard = new Hewn().Stone(Vector3.zero, Quaternion.identity, new Vector3(.050f, .135f, .022f), 5, 5, "#a45cff", "#dcb8ff", null, true).Made("hush halo");
            for (int k = 0; k < 2; k++)
            {
                float s = k == 0 ? -1 : 1; var h = new Hewn().Egg(new Vector3(0, -.035f, 0), new Vector3(.040f, .055f, .020f), "#b49aee", "#e2d2ff", false, 9); for (int i = 0; i < 4; i++) { float x = (i - 1.5f) * .022f, l = i == 0 || i == 3 ? .80f : 1; h.Tube(new[] { x * .8f, -.070f, 0, .013f, x * 1.25f, -.070f - .070f * l, .012f, .011f, x * 1.35f, -.070f - .130f * l, .004f, .009f, x * 1.25f, -.070f - .185f * l, -.022f, .002f }, 6, "#c9b2fa", "#f4ecff"); }
                h.Tube(new[] { -s * .030f, -.020f, .004f, .013f, -s * .066f, -.060f, .014f, .011f, -s * .072f, -.105f, .010f, .002f }, 6, "#c9b2fa", "#f4ecff"); var m = h.Made("hush hand"); if (k == 0) handL = m; else handR = m;
            }
        }
        readonly Mesh cloth, wisps; readonly Transform tMask; readonly Transform[] lids = new Transform[2], eyes = new Transform[2], hands = new Transform[2], halo = new Transform[5]; readonly MaterialPropertyBlock pb = new MaterialPropertyBlock(); int faces;
        readonly List<Vector3> P = new List<Vector3>(), N = new List<Vector3>(), P0 = new List<Vector3>(), N0 = new List<Vector3>(); readonly List<Vector4> T4 = new List<Vector4>(), U = new List<Vector4>(); readonly List<Color32> C = new List<Color32>(); readonly List<int> I = new List<int>(), J = new List<int>(); readonly Vector3[] mid = new Vector3[Rows + Long];

        public PhantomBody(bool whole = false)
        {
            if (!mask) Make(); root = new GameObject("Hush").transform; cloth = new Mesh { name = "hush shroud" }; cloth.MarkDynamic(); wisps = new Mesh { name = "hush wisps" }; wisps.MarkDynamic(); var paint = Air; tMask = Put(mask, paint); for (int k = 0; k < 2; k++) { lids[k] = Put(line, paint); eyes[k] = Put(eye, paint); } faces = own.Count; Put(cloth, paint); for (int k = 0; k < 2; k++) hands[k] = Put(k == 0 ? handL : handR, paint); for (int i = 0; i < 5; i++) halo[i] = Put(shard, paint); Put(wisps, Veil);
            Action<List<int>, int, int, int, bool> net = (L, o, rows, wide, both) => { for (int r = 0; r < rows - 1; r++) for (int c = 0; c < wide - 1; c++) { int a = o + r * wide + c, b = a + wide; if (both) { L.Add(a); L.Add(a + 1); L.Add(b); L.Add(a + 1); L.Add(b + 1); L.Add(b); } else { L.Add(a); L.Add(b); L.Add(a + 1); L.Add(a + 1); L.Add(b); L.Add(b + 1); } } };
            int at = 0; net(I, at, Rows, Cols + 1, false); at += Rows * (Cols + 1); for (int k = 0; k < 2; k++) for (int f = 0; f < 2; f++) { net(I, at, Sleeve, Round + 1, f > 0); at += Sleeve * (Round + 1); } for (int k = 0; k < Rags; k++) for (int f = 0; f < 2; f++) { net(I, at, Long, 3, f > 0); at += Long * 3; } at = 0; for (int k = 0; k < Wisps; k++) for (int f = 0; f < 2; f++) { net(J, at, Long, 3, f > 0); at += Long * 3; }
            if (!whole) { mode = 1; t = 0; }
        }
        static readonly MoveOf[] all = { new MoveOf("shot", 1.00f, .48f), new MoveOf("drift", .80f, .10f), new MoveOf("hush", 1.60f, .45f), new MoveOf("call", 1.40f, .60f), new MoveOf("vanish", .30f, .28f), new MoveOf("appear", .35f, .10f) };
        public override MoveOf[] Moves { get { return all; } }
        /// between her hands, where the light gathers
        public override Vector3 Muzzle { get { return root ? World(Vector3.Lerp(grip[0], grip[1], .5f) + new Vector3(0, .04f, .12f)) : Vector3.zero; } }
        protected override void Began(string n) { if (n == "vanish") Vanish(.28f / actK); else if (n == "appear") Appear(.35f / actK); }
        // mode 0: there. 1: coming, the mask first. 2: going, the mask last
        int mode; float t, seen = 1, wish = 1, rate = 6, struck = 9, open, squeeze, turn, ball; bool begun; Vector3 vel, last; readonly Vector3[] grip = { new Vector3(-.24f, 1.00f, .30f), new Vector3(.24f, 1.00f, .30f) }, gripV = new Vector3[2];
        public const float Coming = 1.25f; public override bool Ready { get { return mode == 0; } }
        /// out of sight within s seconds, or back again
        public void Vanish(float s) { wish = 0; rate = 1 / Mathf.Max(.02f, s); } public void Appear(float s) { wish = 1; rate = 1 / Mathf.Max(.02f, s); squeeze = 1; begun = false; }
        public override void Snap() { struck = 0; } public override void Hurt() { hurt = .14f; squeeze = .5f; }
        public override void Leave() { if (!root) return; mode = 2; t = 0; wish = 1; rate = 9; var at = root.position; float yaw = turn; Last(1.6f, dt => Set(at, yaw, 0, 0, 0, 1, dt)); }
        public override void Destroy() { base.Destroy(); if (cloth) UnityEngine.Object.Destroy(cloth); if (wisps) UnityEngine.Object.Destroy(wisps); }

        static Color32 Of(Color c, float a) { c.a = Mathf.Clamp01(a); return c; } static Vector3 To(Vector3 a, Vector3 b, float k) { return a + (b - a) * k; }
        static readonly Color Top = new Color(.56f, .40f, .86f), Deep_ = new Color(.34f, .17f, .58f), Low = new Color(.74f, .54f, 1f), Hollow = new Color(.09f, .06f, .18f);
        public override void Set(Vector3 at, float yaw, float v, float mouth, float tumble, float size, float dt)
        {
            if (!root) return; clock += dt; t += dt; struck += dt; seen = Mathf.MoveTowards(seen, wish, rate * dt); squeeze = Mathf.MoveTowards(squeeze, 0, dt * 3.5f); if (!begun) { begun = true; last = at; vel = Vector3.zero; } var go = dt > 0 ? (at - last) / dt : Vector3.zero; last = at; if (go.magnitude > 30) go = Vector3.zero; vel = To(vel, go, 1 - Mathf.Exp(-5 * dt)); turn = yaw; if (mode == 1 && t >= Coming) mode = 0;
            if (Acting(dt)) Moment(act != null ? act.name : ""); if (act != null && act.name == "shot") mouth = actT < act.moment ? S(0, .36f, actT) : 0;
            // the shot: the hands draw a light together, hold it, and push it away. The drift: she lets herself fall back behind her hands. Hush: a finger before the mask. The call: the arms go wide and the halo opens
            float up = S(0, 1, mouth), cut = struck < .52f ? 1 - S(.14f, .52f, struck) : 0, sh = Phase("hush", 0, .35f, 1.05f, 1.55f), dr = Phase("drift", 0, .12f, .45f, .80f), ca = Phase("call", 0, .55f, .85f, 1.38f); ball = up; open = Mathf.Lerp(open, Mathf.Max(Mathf.Max(up, cut), Mathf.Max(sh * .55f, ca)), 1 - Mathf.Exp(-16 * dt));
            root.position = at + Vector3.up * (.10f + .055f * Mathf.Sin(clock * 1.35f) + .16f * ca); root.rotation = E(0, yaw * Mathf.Rad2Deg); root.localScale = new Vector3(1 - .30f * squeeze, 1 + .16f * squeeze, 1 - .30f * squeeze) * (.94f * size); var flow = Quaternion.Inverse(root.rotation) * vel * -.085f; flow = flow.normalized * Mathf.Min(.75f, flow.magnitude); flow.y = 0; flow.z += .42f * dr;
            // the mask is the first to come and the last to go: then it lies on the ground
            float fall = mode == 1 ? 1 - S(.25f, .85f, t) : mode == 2 ? S(.15f, .55f, t) : 0, bodyK = mode == 1 ? S(.35f, 1.15f, t) : mode == 2 ? 1 - S(0, .55f, t) : 1, maskK = mode == 1 ? S(0, .25f, t) : mode == 2 ? 1 - S(1.15f, 1.6f, t) : 1; float nod = 7 * Mathf.Sin(clock * .8f), tilt = 9 * Mathf.Sin(clock * .53f) * (1 - Mathf.Max(up, cut));
            float lean = Mathf.Clamp(-flow.z * 26, -10, 16) + 15 * cut - 11 * up - 14 * dr - 7 * ca; var body = E(lean);
            var face = body * new Vector3(0, 1.60f, .222f) + new Vector3(0, .012f * Mathf.Sin(clock * 1.9f), 0); var fq = E(6 + nod * .5f + lean * .3f + 8 * up + 6 * dr, tilt * .8f, tilt + 10 * sh); var low = new Vector3(.05f, -.03f, .30f); var lq = E(-78, 20, 8); face = To(face, low + Vector3.up * (mode == 2 ? .06f * Mathf.Abs(Mathf.Sin(Mathf.Clamp01((t - .55f) / .3f) * Mathf.PI)) : 0), fall); fq = Quaternion.Slerp(fq, lq, fall);
            tMask.localPosition = face; tMask.localRotation = fq; for (int k = 0; k < 2; k++) { var e = face + fq * new Vector3(k == 0 ? -.048f : .048f, .014f, .050f); lids[k].localPosition = e; lids[k].localRotation = fq * E(0, k == 0 ? -14 : 14, k == 0 ? 10 : -10); lids[k].localScale = new Vector3(1, 1 - .8f * open, 1); eyes[k].localPosition = e + fq * new Vector3(0, .004f, .001f); eyes[k].localRotation = fq * E(0, k == 0 ? -14 : 14, k == 0 ? 14 : -14); eyes[k].localScale = new Vector3(1, Mathf.Max(.001f, open), Mathf.Max(.001f, open)); }
            for (int i = 0; i < 5; i++) { float g = clock * .35f + i * (1.15f + .10f * ca) - .4f + 2.4f * ca, R = .37f + .18f * ca + .05f * up; var o = new Vector3(Mathf.Sin(g) * R, 1.66f + Mathf.Cos(g) * R, -.13f + .02f * Mathf.Sin(clock * 2 + i)); halo[i].localPosition = body * o + flow * .08f; halo[i].localRotation = body * E(0, 0, -g * Mathf.Rad2Deg + 8 * Mathf.Sin(clock + i)); halo[i].localScale = Vector3.one * Mathf.Max(.001f, bodyK * (i == 3 ? .7f : 1) * (1 + .5f * ca)); }
            for (int k = 0; k < 2; k++)
            {
                float s = k == 0 ? -1 : 1; var to = new Vector3(s * (.25f + .02f * Mathf.Sin(clock * 1.1f + k)), .98f + .04f * Mathf.Sin(clock * 1.6f + k * 2), .30f) + flow * .5f; to = To(to, new Vector3(s * .16f, 1.24f, .24f), up); if (cut > 0) to = To(to, new Vector3(s * .11f, 1.28f, .74f), cut); if (dr > 0) to = To(to, new Vector3(s * .20f, 1.30f, .34f), dr); if (ca > 0) to = To(to, new Vector3(s * .72f, 1.70f, .10f), ca); if (sh > 0) to = To(to, k == 1 ? new Vector3(.060f, 1.27f, .40f) : new Vector3(-.40f, 1.18f, .22f), sh);
                int n = Mathf.Max(1, Mathf.CeilToInt(dt / .012f)); float w = cut > .2f ? 1500 : 260, z = cut > .2f ? 62 : 24; for (int q = 0; q < n; q++) { gripV[k] += ((to - grip[k]) * w - gripV[k] * z) * (dt / n); grip[k] += gripV[k] * (dt / n); }
                // which way the fingers point: down; round the light; at the enemy with the palms turned to him; up and out
                var down = new Vector3(s * -.06f, -1, .18f); down = To(down, new Vector3(s * -.35f, .55f, .75f), up); down = To(down, new Vector3(s * .25f, .80f, .55f), cut); down = To(down, new Vector3(s * .20f, 1, .25f), dr); down = To(down, new Vector3(s * .55f, .85f, .10f), ca); if (k == 1) down = To(down, new Vector3(-.10f, 1, -.08f), sh); down = down.normalized; var see = Vector3.forward - down * Vector3.Dot(Vector3.forward, down); if (see.sqrMagnitude < .001f) see = Vector3.up; hands[k].localPosition = grip[k]; hands[k].localRotation = Quaternion.LookRotation(see.normalized, -down) * E(0, (k == 0 ? 30 : -30) * (1 - Mathf.Max(cut, dr))); hands[k].localScale = Vector3.one * Mathf.Max(.001f, 1.12f * bodyK);
            }
            Weave(flow, body, bodyK); Show(maskK, bodyK, at); hurt -= dt;
        }
        void Moment(string n) { if (n == "shot") { Snap(); Fx.Flash(Muzzle, .45f, Fx.Hex); } else if (n == "hush") Fx.Shock(root.position, 3, new Color(.66f, .40f, 1), .7f); else if (n == "call") { Fx.Shock(root.position, 2, Fx.Hex, .5f); Fx.Burst(World(new Vector3(0, 1.6f, 0)), 14, new Color(.66f, .40f, 1), 3, -1); } }
        // the shroud, the two sleeves and the rags, drawn anew in every picture. P0 and N0 are where a corner lies when nothing moves: there the paint finds its brush strokes
        void Corner(Vector3 p, Vector3 n, Color c, Vector3 rest) { P.Add(p); N.Add(n); C.Add(Of(c, 0)); P0.Add(rest); N0.Add(n); T4.Add(new Vector4(n.x, n.y, n.z, 1)); U.Add(Vector4.zero); }
        void Fill(Mesh m, List<int> tri) { m.Clear(); m.SetVertices(P); m.SetNormals(N); m.SetTangents(T4); m.SetColors(C); m.SetUVs(0, U); m.SetUVs(1, P0); m.SetUVs(2, N0); m.SetTriangles(tri, 0); m.RecalculateBounds(); P.Clear(); N.Clear(); C.Clear(); P0.Clear(); N0.Clear(); T4.Clear(); U.Clear(); }
        void Weave(Vector3 flow, Quaternion body, float k)
        {
            float grow = mode == 0 ? 1 : k; int all_ = Rows + Long; for (int r = 0; r < all_; r++) { float h = Mathf.Max(0, (r - 7) / 11f), tip = Mathf.Max(0, (3 - r) / 3f), w = h * h; var c = body * new Vector3(0, Cut[r * 4], Cut[r * 4 + 1]); c += flow * (h * .35f + w + tip * .28f); c.x += (.035f * h + .12f * w) * Mathf.Sin(clock * 1.9f - h * 4.2f) + .05f * tip * Mathf.Sin(clock * 1.4f); c.z += .07f * w * Mathf.Sin(clock * 1.5f - h * 3.1f + 1); c.y += .04f * w * Mathf.Sin(clock * 2.3f - h * 5) + .16f * w * Mathf.Min(1, flow.magnitude * 1.6f) + (1 - grow) * .5f * h; mid[r] = c; }
            for (int r = 0; r < Rows; r++)
            {
                var T = (mid[r + 1] - mid[Mathf.Max(0, r - 1)]).normalized; var X = Vector3.right; X = (X - T * Vector3.Dot(X, T)).normalized; var Z = Vector3.Cross(X, T); float row = r / (Rows - 1f), rx = Cut[r * 4 + 2], rz = Cut[r * 4 + 3], slope = r > 0 && r < Rows - 1 ? (Cut[r * 4 + 6] - Cut[r * 4 - 2]) * 1.6f : 0;
                for (int c = 0; c <= Cols; c++) { float g = c * Mathf.PI * 2 / Cols, fold = 1 + .055f * Mathf.Sin(g * 5 + clock * .7f + r * .35f) * Mathf.Clamp01((r - 7) / 3f), x = Mathf.Sin(g), z = Mathf.Cos(g); bool hole = r >= 4 && r <= 6 && z > .52f; var col = hole ? Hollow : row < .5f ? Color.Lerp(Top, Deep_, row * 2) : Color.Lerp(Deep_, Low, (row - .5f) * 1.1f); Corner(mid[r] + (X * (x * rx) + Z * (z * rz)) * fold, (X * (x * rz) + Z * (z * rx) - T * (slope * rx)).normalized, col, new Vector3(x * rx, Cut[r * 4], z * rz)); }
            }
            for (int j = 0; j < 2; j++) for (int f = 0; f < 2; f++)
            {
                float s = j == 0 ? -1 : 1; Vector3 a = body * new Vector3(s * .17f, 1.30f, .00f), e = grip[j] - hands[j].localRotation * new Vector3(0, -.03f, 0), m = (a + e) / 2 + new Vector3(s * .10f, -.10f, -.06f); for (int r = 0; r < Sleeve; r++)
                {
                    float q = r / (Sleeve - 1f); var p0 = To(To(a, m, q), To(m, e, q), q); var T = (To(m, e, q) - To(a, m, q)).normalized; var X = Vector3.Cross(T, new Vector3(0, .1f, 1)).normalized; var Z = Vector3.Cross(X, T); float rad = Mathf.Lerp(.075f, .060f, Mathf.Min(1, q * 2)) + .11f * Mathf.Max(0, q - .45f);
                    for (int c = 0; c <= Round; c++) { float g = c * Mathf.PI * 2 / Round, x = Mathf.Sin(g), z = Mathf.Cos(g); var n = X * x + Z * z; float hang = q > .7f ? (q - .7f) * .55f * Mathf.Max(0, -n.y) + (r == Sleeve - 1 && c % 2 == 0 ? -.045f : 0) : 0; Corner(p0 + n * rad + Vector3.down * hang, f == 0 ? n : -n, f == 1 ? Hollow : Color.Lerp(Deep_, Low, q * .6f), new Vector3(s * .3f + x * rad, 1.3f - q * .5f, z * rad)); }
                }
            }
            // below she is torn: long rags of different length that end in points, and each swings by itself. Behind them a few wisps of nothing but light
            for (int i = 0; i < Rags; i++) Rag(i, (i + .25f) * Mathf.PI * 2 / Rags, i % 3 == 0 ? .98f : i % 3 == 1 ? .66f : .82f, 1.18f * Mathf.PI / Rags, 1, 1.9f, Color.Lerp(Deep_, Low, .30f), Low); Fill(cloth, I);
            for (int i = 0; i < Wisps; i++) Rag(i + 20, (i + .6f) * Mathf.PI * 2 / Wisps, 1.12f - .10f * (i % 3), .60f * Mathf.PI / Wisps, .80f, 1.3f, Low, Low); Fill(wisps, J);
        }
        void Rag(int seed, float g0, float len, float half, float wide, float beat, Color from, Color to)
        {
            for (int f = 0; f < 2; f++) for (int r = 0; r < Long; r++)
            {
                float q = r / (Long - 1f), u = q * len * (Long - 1), h = q * len; int a = Mathf.Min(Long - 2, (int)u); float b = u - a; int i = Rows - 1 + a; var c = To(mid[i], mid[i + 1], b); var T = (mid[i + 1] - mid[i - 1]).normalized; var X = (Vector3.right - T * T.x).normalized; var Z = Vector3.Cross(X, T); float rx = Mathf.Lerp(Cut[i * 4 + 2], Cut[i * 4 + 6], b) * wide, rz = Mathf.Lerp(Cut[i * 4 + 3], Cut[i * 4 + 7], b) * wide; c += new Vector3(Mathf.Sin(clock * beat + seed * 2.4f - h * 3), .4f * Mathf.Sin(clock * beat * .8f + seed), Mathf.Cos(clock * beat * .85f + seed * 1.9f - h * 3)) * (.09f * h * h);
                float w = half * (1 - .25f * q) * (r == Long - 1 ? .02f : 1 - .55f * q * q); for (int k = 0; k < 3; k++) { float g = g0 + (k - 1) * w, x = Mathf.Sin(g), z = Mathf.Cos(g), puff = k == 1 ? 1.06f : 1; var n = (X * (x * rz) + Z * (z * rx)).normalized; Corner(c + (X * (x * rx) + Z * (z * rz)) * puff, f == 0 ? n : -n, f == 0 ? Color.Lerp(from, to, q) : Color.Lerp(from, Hollow, .45f), new Vector3(x * rx, Cut[i * 4], z * rz)); }
            }
        }
        // one sees through her, most of all where she is flat to the eye, and her edges shine (SpireSpirit). Only the mask is nearly solid
        void Show(float maskK, float bodyK, Vector3 at)
        {
            float dim = seen * seen * (3 - 2 * seen), breath = 1 + .16f * Mathf.Sin(clock * 1.7f); var glow = new Color(.66f, .34f, 1);
            for (int i = 0; i < own.Count; i++)
            {
                var r = own[i]; if (!r) continue; float f = dim * (i < faces ? maskK : bodyK); bool wisp = i == own.Count - 1; r.enabled = f > .01f; pb.Clear(); var c = glow; c.a = wisp ? .80f * f : breath; pb.SetColor(Tone, c);
                if (!wisp) { pb.SetFloat(Seen, f); pb.SetFloat(Thick, i < faces ? .80f : i > faces && i <= faces + 2 ? .52f : i > faces + 2 ? .75f : .36f); pb.SetColor(Mats.Flash, hurt > 0 ? new Color(1, 1, 1, .6f) : Color.clear); } r.SetPropertyBlock(pb);
            }
            // the light she stands in: round the hood, in the breast, and down to the rags
            float all = dim * bodyK * breath; Fx.Dot(World(new Vector3(0, 1.62f, -.10f)), .78f, glow, .34f * all); Fx.Dot(World(new Vector3(0, 1.12f, -.02f)), .62f, glow, .30f * all); Fx.Dot(World(new Vector3(0, .62f, -.18f)), .60f, glow, .18f * all); Fx.Ring(new Vector3(at.x, at.y + .05f, at.z), 0, 1.05f, glow, .26f * all, 0);
            Fx.Ring(new Vector3(at.x, at.y + .04f, at.z), 0, .34f, new Color(.10f, .08f, .20f), .22f * dim * bodyK, 0, false); if (open > .05f) foreach (var e in eyes) Fx.Dot(World(e.localPosition), .14f * open, Fx.Hex, .7f * open * dim * maskK);
            // the light between her hands
            if (ball > .03f) { var m = Muzzle; float beat = 1 + .12f * Mathf.Sin(clock * 31); Fx.Dot(m, .34f * ball * beat, Fx.Hex, .75f * dim); Fx.Dot(m, .13f * ball * beat, Fx.White, .9f * dim); for (int i = 0; i < 5; i++) { float g = clock * 5 + i * 1.257f, w = 1 - Mathf.Repeat(clock * 1.9f + i * .2f, 1); var o = m + root.rotation * new Vector3(Mathf.Sin(g), Mathf.Cos(g * 1.3f), Mathf.Cos(g)) * (.55f * w); Fx.Strip(o, Vector3.Lerp(o, m, .35f), .004f, .02f, Fx.Hex, 0, .6f * ball * dim); } }
        }
    }
}
