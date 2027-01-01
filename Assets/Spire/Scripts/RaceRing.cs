// The start of a race (Owen, 1 January): a ring of yellow light that turns on the ground, and over it a chequered flag of yellow light that floats and turns like a hologram. Only for who sits on a horse (RaceSeen.cs says where). Nobody bumps into it.
// The meshes are made once; what moves is only turned and lifted, and only while a start is near.
using System.Collections.Generic;
using UnityEngine;

namespace SpireTest
{
    public static class RaceRing
    {
        const float R = 3.4f; class One { public GameObject g; public Transform turn, back, rise, flag; public Vector3 at; public Quaternion lie; public float seed; } static readonly List<One> all = new List<One>(); static int used; static Mesh band, dashes, curtain, cloth, beam;
        public static void Reset() { all.Clear(); used = 0; band = dashes = curtain = cloth = beam = null; }
        public static void Begin() { used = 0; } public static void End() { for (int i = used; i < all.Count; i++) if (all[i].g && all[i].g.activeSelf) all[i].g.SetActive(false); }

        // rings about the middle: for each, how far out, how high, and how much light
        static Mesh Loop(string name, int pieces, float share, params float[] rya)
        {
            var p = new List<Vector3>(); var c = new List<Color>(); var u = new List<Vector4>(); var t = new List<int>(); int n = rya.Length / 3, seg = 72 / pieces; var gold = new Color(1, .80f, .16f);
            for (int k = 0; k < pieces; k++) for (int i = 0; i <= seg; i++)
                {
                    float f = i / (float)seg, a = (k + f * share) * Mathf.PI * 2 / pieces, tip = pieces == 1 ? 1 : Mathf.Clamp01(f * 3); int o = p.Count; for (int j = 0; j < n; j++) { float r = rya[j * 3]; p.Add(new Vector3(Mathf.Sin(a) * r, rya[j * 3 + 1], Mathf.Cos(a) * r)); gold.a = rya[j * 3 + 2] * tip; c.Add(gold); u.Add(new Vector4(.5f, .5f, 1, 0)); if (i > 0 && j > 0) { int q = o + j; t.AddRange(new[] { q - n - 1, q - 1, q - n, q - n, q - 1, q }); } }
                }
            var m = new Mesh { name = name }; m.SetVertices(p); m.SetColors(c); m.SetUVs(0, u); m.SetTriangles(t, 0); m.RecalculateBounds(); return m;
        }
        // the flag: chequered, all of light. Every square is cut into strips, so that fine lines can run up through it and the cloth can wave. One mesh for all starts, moved once a picture while one is near
        const int X = 8, Y = 5, Sx = 2, Sy = 4; const float Wide = 3.1f, High = 1.95f, Low = 3.35f; static Vector3[] p_; static Color[] c_; static float[] u_, v_, a_;
        static Mesh Cloth()
        {
            int n = X * Y * Sx * Sy * 4; p_ = new Vector3[n]; c_ = new Color[n]; u_ = new float[n]; v_ = new float[n]; a_ = new float[n]; var uv = new Vector4[n]; var t = new int[n / 4 * 6]; int o = 0, k = 0;
            for (int y = 0; y < Y * Sy; y++) for (int x = 0; x < X * Sx; x++)
                {
                    bool full = (x / Sx + y / Sy) % 2 == 0, rim = y == 0 || y == Y * Sy - 1; for (int q = 0; q < 4; q++) { int dx = q == 1 || q == 2 ? 1 : 0, dy = q > 1 ? 1 : 0; u_[o + q] = (x + dx) / (float)(X * Sx); v_[o + q] = (y + dy) / (float)(Y * Sy); a_[o + q] = rim ? .95f : full ? .78f : .13f; uv[o + q] = new Vector4(.5f, .5f, 1, 0); }
                    t[k++] = o; t[k++] = o + 1; t[k++] = o + 2; t[k++] = o; t[k++] = o + 2; t[k++] = o + 3; o += 4;
                }
            var m = new Mesh { name = "Race flag of light" }; m.MarkDynamic(); m.vertices = p_; m.SetUVs(0, uv); m.triangles = t; m.bounds = new Bounds(new Vector3(0, Low + High / 2, 0), new Vector3(Wide + 1, High + 1, Wide + 1)); return m;
        }
        static void Wave(float t)
        {
            if (!cloth) return; for (int i = 0; i < p_.Length; i++)
            {
                float u = u_[i], v = v_[i], w = u * 5.2f - t * 2.4f + v * .8f; p_[i] = new Vector3((u - .5f) * Wide, Low + v * High + .07f * Mathf.Sin(w * .8f) * u, .16f * Mathf.Sin(w) * (.25f + u)); float line = .78f + .22f * Mathf.Sin(v * 62 - t * 5), bright = Mathf.Clamp01(1 - Mathf.Abs(v - Mathf.Repeat(t * .22f, 1.3f) + .15f) * 7); // thin lines, and a brighter one that wanders up slowly
                c_[i] = new Color(1, .80f + .14f * bright, .18f + .40f * bright, Mathf.Min(1, a_[i] * line + .22f * bright));
            }
            cloth.vertices = p_; cloth.colors = c_;
        }
        static Transform Part(Transform up, string name, Mesh m, Material k) { var g = new GameObject(name); g.transform.SetParent(up, false); g.AddComponent<MeshFilter>().sharedMesh = m; var r = g.AddComponent<MeshRenderer>(); r.sharedMaterial = k; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.receiveShadows = false; return g.transform; }
        static float Height(float x, float z) { var p = new Vector3(x, 0, z); Game.I.Keep(ref p); return p.y; }

        /// a start stands here
        public static void Put(Transform root, RaceGate g)
        {
            if (!band) { band = Loop("Race ring", 1, 1, R - .55f, 0, 0, R - .12f, 0, .55f, R, 0, 1, R + .12f, 0, .55f, R + .75f, 0, 0); dashes = Loop("Race ring, arrows", 6, .62f, R + .35f, 0, 0, R + .48f, 0, .85f, R + .66f, 0, .85f, R + .79f, 0, 0); curtain = Loop("Race ring, light", 1, 1, R, -.35f, .45f, R, 0, .42f, R, .5f, .16f, R, 1.3f, 0); beam = Loop("Race ring, beam", 1, 1, .25f, .1f, .30f, .7f, 1.7f, .12f, 1.25f, Low, 0); cloth = Cloth(); Wave(0); }
            if (used == all.Count) { var o = new GameObject("Race start"); o.transform.SetParent(root, false); var light = Mats.Add; var q = new One { g = o, seed = all.Count * 1.7f }; Part(o.transform, "Ring", band, light); Part(o.transform, "Light", curtain, light); q.turn = Part(o.transform, "Arrows", dashes, light); q.back = Part(o.transform, "Arrows back", dashes, light); q.rise = Part(o.transform, "Ring that rises", band, light); Part(o.transform, "Beam", beam, light); q.flag = Part(o.transform, "Flag", cloth, Mats.Over); all.Add(q); }
            var s = all[used++]; float x = g.X, z = g.Z; float y = Height(x, z), e = Height(x + 2.5f, z), w = Height(x - 2.5f, z), n = Height(x, z + 2.5f), d = Height(x, z - 2.5f); s.at = new Vector3(x, Mathf.Max(y, (e + w + n + d) / 4), z); var up = new Vector3(w - e, 5, d - n).normalized; s.lie = Quaternion.FromToRotation(Vector3.up, up);
            s.g.transform.SetPositionAndRotation(s.at + up * .07f, s.lie); s.flag.rotation = Quaternion.identity; s.g.SetActive(true);
        }
        public static void Move()
        {
            if (used == 0) return; float t = Time.time; Wave(t); for (int i = 0; i < used; i++) { var s = all[i]; if (!s.g) continue; s.turn.localRotation = Quaternion.Euler(0, t * 42, 0); s.back.localRotation = Quaternion.Euler(0, -t * 30, 0); s.back.localScale = new Vector3(.74f, 1, .74f); float k = .5f + .5f * Mathf.Sin(t * 1.9f + s.seed); s.rise.localPosition = new Vector3(0, .15f + .75f * k, 0); float w = .97f - .10f * k; s.rise.localScale = new Vector3(w, 1, w); s.flag.SetPositionAndRotation(s.at + Vector3.up * (.15f * Mathf.Sin(t * 1.5f + s.seed)), Quaternion.Euler(0, t * 24 + s.seed * 60, 0)); }
        }
    }
}
