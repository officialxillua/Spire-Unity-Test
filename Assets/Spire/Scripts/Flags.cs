// The flags of the towns, strings of little pennants over their squares and over the streets of the city, and washing that hangs out to dry. All of it moves with the wind (SpireFlag.shader).
// Where they stand is worked out beforehand (SpireData/flags.json): nothing in the way, off the roads.
using System;
using System.Collections.Generic;
using UnityEngine;

namespace SpireTest
{
    public static class Flags
    {
        [Serializable] class One { public int t, c; public float x, z, h, x2, z2, h2; } [Serializable] class File { public One[] all; }
        static readonly string[,] Town = { { "#2f7fb8", "#f3efe2" }, { "#e2b13c", "#b8452f" }, { "#5aa06a", "#f3efe2" }, { "#2f6b4a", "#e2b13c" }, { "#d9682f", "#f6e2b0" }, { "#5d6f96", "#e8c46a" }, { "#8a5fb0", "#f3efe2" }, { "#c23f5a", "#f0c85a" } }; static readonly string[] Gay = { "#d9485a", "#f0b93e", "#3fa7a0", "#5a7fd0", "#e98a3c", "#8d62b8" }, Linen = { "#f4f0e6", "#dfe9ee", "#e8c7b8", "#a9c4d8", "#c9d8b0", "#e9d79a", "#c98f8a" };
        class Cloth_
        {
            readonly List<Vector3> p = new List<Vector3>(), n = new List<Vector3>(); readonly List<Vector2> u = new List<Vector2>(); readonly List<Color> c = new List<Color>(); readonly List<int> f = new List<int>(); public int Count { get { return p.Count; } }
            int V(Vector3 a, Vector3 m, float d, float ph, Color k, float kind) { p.Add(a); n.Add(m); u.Add(new Vector2(d, ph)); k.a = kind; c.Add(k); return p.Count - 1; }
            public void Rod(Vector3 a, Vector3 b, float r, float r2, Color k, int N = 7) { var d = (b - a).normalized; var x = Vector3.Cross(d, Mathf.Abs(d.y) > .9f ? Vector3.right : Vector3.up).normalized; var y = Vector3.Cross(d, x); int o = p.Count; for (int i = 0; i <= N; i++) { float g = i * 6.2832f / N; var m = x * Mathf.Cos(g) + y * Mathf.Sin(g); V(a + m * r, m, 0, 0, k, 0); V(b + m * r2, m, 0, 0, k, 0); if (i > 0) { int q = o + i * 2; f.AddRange(new[] { q - 2, q - 1, q, q, q - 1, q + 1 }); } } }
            public void Ball(Vector3 a, float r, Color k) { int o = p.Count; for (int j = 0; j <= 6; j++) for (int i = 0; i <= 8; i++) { float g = i * 6.2832f / 8, h = (j / 6f - .5f) * 3.1416f; var m = new Vector3(Mathf.Cos(g) * Mathf.Cos(h), Mathf.Sin(h), Mathf.Sin(g) * Mathf.Cos(h)); V(a + m * r, m, 0, 0, k, 0); if (i > 0 && j > 0) { int q = o + j * 9 + i; f.AddRange(new[] { q - 10, q - 1, q - 9, q - 9, q - 1, q }); } } }
            // a flag of two colours with a swallow's tail. at: the top of it on the pole
            public void Flag(Vector3 at, float w, float h, Color a, Color b, float ph) { const int X = 18, Y = 8; int o = p.Count; for (int j = 0; j <= Y; j++) for (int i = 0; i <= X; i++) { float s = i / (float)X, t = j / (float)Y, tail = 1 - .26f * (1 - Mathf.Abs(t * 2 - 1)); var k = Mathf.Abs(t - .5f) < .19f || s < .07f ? b : a; V(at + Vector3.down * h * t, Vector3.forward, w * s * tail + .04f, ph, k, .5f); if (i > 0 && j > 0) { int q = o + j * (X + 1) + i; f.AddRange(new[] { q - X - 2, q - 1, q - X - 1, q - X - 1, q - 1, q }); } } }
            // something that hangs from a to b. shape: how far down at each part of its width, 0 to 1
            public void Hang(Vector3 a, Vector3 b, Func<float, float> shape, Color k, Color hem, float ph, int X, int Y) { var m = Vector3.Cross(b - a, Vector3.up).normalized; int o = p.Count; for (int j = 0; j <= Y; j++) for (int i = 0; i <= X; i++) { float s = i / (float)X, t = j / (float)Y; V(Vector3.Lerp(a, b, s), m, shape(s) * t, ph, t > .86f ? hem : k, 1); if (i > 0 && j > 0) { int q = o + j * (X + 1) + i; f.AddRange(new[] { q - X - 2, q - 1, q - X - 1, q - X - 1, q - 1, q }); } } }
            public void Done(string name, Transform up) { if (p.Count == 0) return; var m = new Mesh { name = name, indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 }; m.SetVertices(p); m.SetNormals(n); m.SetUVs(0, u); m.SetColors(c); m.SetTriangles(f, 0); m.RecalculateBounds(); var b = m.bounds; b.Expand(4); m.bounds = b; var g = new GameObject(name); g.transform.SetParent(up, false); g.AddComponent<MeshFilter>().sharedMesh = m; g.AddComponent<MeshRenderer>().sharedMaterial = Mats.Get("SpireFlag"); p.Clear(); n.Clear(); u.Clear(); c.Clear(); f.Clear(); }
        }
        static File data; static File Data { get { if (data == null) { var t = Resources.Load<TextAsset>("SpireData/flags"); data = t ? JsonUtility.FromJson<File>(t.text) : new File { all = new One[0] }; } return data; } }
        // nobody walks through a pole
        public static void Solid(ref float[] s) { var l = new List<float>(s); foreach (var o in Data.all) { if (o.t == 0) l.AddRange(new[] { o.x, o.z, .16f, 7 }); if (o.t == 1 || o.t == 2) l.AddRange(new[] { o.x2, o.z2, .10f, 3 }); if (o.t == 2) l.AddRange(new[] { o.x, o.z, .10f, 3 }); } s = l.ToArray(); }
        static Color K(string s) { return Looks.Hex(s); }
        static Vector3 Sag(Vector3 a, Vector3 b, float t, float s) { return Vector3.Lerp(a, b, t) + Vector3.down * Mathf.Sin(t * Mathf.PI) * s; }
        static void Line(Cloth_ c, Vector3 a, Vector3 b, float s, Color k) { var o = a; for (int i = 1; i <= 10; i++) { var q = Sag(a, b, i / 10f, s); c.Rod(o, q, .012f, .012f, k, 4); o = q; } }
        public static void Raise(Transform land, Transform city)
        {
            var F = Data; var R = new System.Random(4); Color wood = K("#7a5138"), dark = K("#4d3529"), gold = K("#e8bd58"), rope = K("#cdb88e"); Func<float, float, float> r = (a, b) => a + (b - a) * (float)R.NextDouble();
            var c = new Cloth_(); int last = -9, n = 0; Func<One, int> set = o => o.t == 3 ? -2 : o.t == 4 ? -3 : Mathf.FloorToInt((o.x + 1000) / 130) * 100 + Mathf.FloorToInt((o.z + 2000) / 130);
            foreach (var o in F.all)
            {
                if (set(o) != last && c.Count > 0) c.Done("Flags " + n++, last == -3 ? city : land); last = set(o); bool town = o.t == 4; float g = town ? 0 : Isle.Ground(o.x, o.z), g2 = town ? 0 : Isle.Ground(o.x2, o.z2); var a = new Vector3(o.x, g + o.h, o.z); var b = new Vector3(o.x2, g2 + o.h2, o.z2); int k = Mathf.Min(o.c, 7);
                if (o.t == 0) { c.Rod(new Vector3(o.x, g - .4f, o.z), a, .10f, .06f, wood, 9); c.Rod(new Vector3(o.x, g - .2f, o.z), new Vector3(o.x, g + .5f, o.z), .19f, .16f, dark, 9); c.Ball(a + Vector3.up * .08f, .13f, gold); c.Flag(a + Vector3.down * .12f, 2.1f, 1.25f, K(Town[k, 0]), K(Town[k, 1]), r(0, 6)); }
                else if (o.t == 1 || o.t == 4)
                {
                    c.Rod(new Vector3(o.x2, g2 - .4f, o.z2), b + Vector3.up * .12f, .075f, .055f, wood, 8); c.Ball(b + Vector3.up * .16f, .085f, gold); if (o.t == 4) { c.Rod(new Vector3(o.x, g - .4f, o.z), a + Vector3.up * .12f, .075f, .055f, wood, 8); c.Ball(a + Vector3.up * .16f, .085f, gold); }
                    float L = (b - a).magnitude, s = .07f * L; Line(c, a, b, s, rope); int N = Mathf.FloorToInt(L / .46f); for (int i = 0; i < N; i++) { float m = (i + .5f) / N, e = .15f / L; c.Hang(Sag(a, b, m - e, s), Sag(a, b, m + e, s), q => .40f * (1 - Mathf.Abs(q * 2 - 1)) + .01f, K(Gay[(i + o.c) % 6]), K(Gay[(i + o.c) % 6]), r(0, 6), 4, 4); }
                }
                else if (o.t == 2)
                {
                    foreach (var q in new[] { new Vector3(o.x, g, o.z), new Vector3(o.x2, g2, o.z2) }) { var side = Vector3.Cross(b - a, Vector3.up).normalized * .30f; c.Rod(q + Vector3.down * .3f, q + Vector3.up * (o.h + .06f), .06f, .045f, wood, 7); c.Rod(q + Vector3.up * o.h - side, q + Vector3.up * o.h + side, .03f, .03f, dark, 6); }
                    for (int w = -1; w < 2; w += 2)
                    {
                        var side = Vector3.Cross(b - a, Vector3.up).normalized * .24f * w; Vector3 A = a + side, B = b + side; Line(c, A, B, .10f, rope); float L = (B - A).magnitude, x = r(.25f, .5f); while (x < L - .6f)
                        {
                            float ww = r(.45f, 1.25f), h = r(.55f, 1.25f); int kind = R.Next(4); if (kind == 0) { ww = .8f; h = .82f; } else if (kind == 1) { ww = .46f; h = .92f; } if (x + ww > L - .2f) break; var col = K(Linen[R.Next(kind == 2 ? 2 : 7)]); var hem = Color.Lerp(col, K("#8fa3b8"), kind > 1 ? .28f : .06f); float H0 = h;
                            // a shirt with short sleeves, a pair of trousers, sheets and towels
                            Func<float, float> f = q => H0; if (kind == 0) f = q => q < .2f || q > .8f ? .34f : H0; else if (kind == 1) f = q => q > .44f && q < .56f ? .34f : H0; c.Hang(Sag(A, B, x / L, .10f), Sag(A, B, (x + ww) / L, .10f), f, col, hem, r(0, 6), kind < 2 ? 25 : 10, 8); for (int i = 0; i < 2; i++) { var e = Sag(A, B, (x + ww * (i == 0 ? .08f : .92f)) / L, .10f); c.Rod(e + Vector3.down * .05f, e + Vector3.up * .035f, .012f, .012f, dark, 4); } x += ww + r(.06f, .3f);
                        }
                    }
                }
                else { c.Rod(a + Vector3.down * 1.5f, a + Vector3.up * 2.2f, .07f, .045f, dark, 8); c.Ball(a + Vector3.up * 2.26f, .14f, gold); c.Flag(a + Vector3.up * 2.1f, 3.6f, 1.9f, K(Town[7, 0]), K(Town[7, 1]), r(0, 6)); }
            }
            c.Done("Flags " + n, last == -3 ? city : land);
        }
    }
}
