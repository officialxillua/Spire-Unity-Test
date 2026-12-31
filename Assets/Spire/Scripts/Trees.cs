// The trees of the game: ten anime trees in twenty shapes, each with its own height, width, turn and colours. Every tree of the city and of the wood (level 3) comes from here.
// A new tree anywhere: Trees.Grow(parent, place, height). Shape and colours are picked so that neighbours differ, or can be given.
// Made from "Desktop Trees Pack 60" by Tree Master, CC BY 4.0 (see Resources/SpireTrees/CREDIT.txt): the name has to stand in the credits of the game.
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace SpireTest
{
    public static class Trees
    {
        [Serializable] class Place { public string mesh; public int verts, first, count, shape, color; public float[] p; public float height, wide, deep, turn; }
        [Serializable] class Places { public Place[] trees; }
        class Shape { public Mesh mesh; public float r, low; }

        // shade, middle, light, brightest
        public static readonly string[][] Colours =
        {
            new[] { "#1f6b57", "#3f9a4e", "#86c74d", "#d6ea7a" }, // 0 green
            new[] { "#3c7f4a", "#6db554", "#aedb6a", "#e8f5a0" }, // 1 fresh green
            new[] { "#1c5560", "#2f8062", "#5fae5e", "#b4d97c" }, // 2 deep green
            new[] { "#a8558f", "#e07fa8", "#f7adc2", "#ffe0e6" }, // 3 blossom
            new[] { "#b277a8", "#eda5bd", "#fbcdd6", "#fff2f0" }, // 4 pale blossom
            new[] { "#a3324a", "#de5a35", "#f79a3b", "#ffd36b" }, // 5 autumn
            new[] { "#a8621f", "#dd9a24", "#f9cc3f", "#fff0a0" }, // 6 golden
            new[] { "#453a8c", "#7656c2", "#a98aea", "#ddcbff" }, // 7 violet
            new[] { "#2b5c9e", "#4c97d2", "#8fd0ef", "#e2f8ff" }, // 8 ice blue
        };

        static Shape[] shapes; static Material[] leaf; static Material bark; static Texture2D leafT, barkT; static readonly List<Vector4> near = new List<Vector4>(); static System.Random rnd = new System.Random(5);

        static bool Load()
        {
            if (shapes != null && shapes.Length > 0 && shapes[0].mesh && bark) return true;
            var t = Resources.Load<TextAsset>("SpireTrees/trees"); var a = Resources.Load<TextAsset>("SpireTrees/leaf"); var b = Resources.Load<TextAsset>("SpireTrees/bark"); var s = Resources.Load<Shader>("SpireShaders/SpireTree");
            if (!t || !a || !b || !s || !s.isSupported) { Debug.LogError("Spire: the trees cannot be made, " + (!t || !a || !b ? "a file in Resources/SpireTrees is missing" : "the shader SpireTree does not run here")); return false; }
            var d = t.bytes; if (BitConverter.ToInt32(d, 0) != 0x45455254) { Debug.LogError("Spire: trees.bytes is damaged"); return false; }
            int n = BitConverter.ToInt32(d, 4), o = 8; shapes = new Shape[n]; for (int i = 0; i < n; i++) shapes[i] = Read(d, ref o, i);
            leafT = Picture(a.bytes, "Leaves", TextureWrapMode.Clamp); barkT = Picture(b.bytes, "Bark", TextureWrapMode.Repeat);
            bark = new Material(s) { name = "Tree bark", enableInstancing = true, renderQueue = (int)RenderQueue.AlphaTest - 1 /* solid: the rays (Rays.cs) let light through what stands from AlphaTest on */ }; bark.SetTexture("_MainTex", barkT); bark.SetFloat("_Leaf", 0); bark.SetFloat("_Cull", (float)CullMode.Back);
            leaf = new Material[Colours.Length]; string[] slot = { "_C0", "_C1", "_C2", "_C3" };
            for (int i = 0; i < leaf.Length; i++) { var m = leaf[i] = new Material(s) { name = "Tree leaves " + i, enableInstancing = true, renderQueue = (int)RenderQueue.AlphaTest }; m.SetTexture("_MainTex", leafT); m.SetFloat("_Leaf", 1); m.SetFloat("_Cull", (float)CullMode.Off); for (int k = 0; k < 4; k++) { Color c; ColorUtility.TryParseHtmlString(Colours[i][k], out c); m.SetVector(slot[k], new Vector4(c.r, c.g, c.b, 1)); } }
            return true;
        }
        static Texture2D Picture(byte[] d, string name, TextureWrapMode wrap) { var t = new Texture2D(2, 2, TextureFormat.RGBA32, true, true); t.LoadImage(d); t.name = name; t.wrapMode = wrap; t.filterMode = FilterMode.Trilinear; t.anisoLevel = 4; return t; }
        // 28 bytes a corner: place, direction, where on the picture, then how open to the sky, how much it sways, chance
        static Shape Read(byte[] d, ref int o, int k)
        {
            int nv = BitConverter.ToInt32(d, o), nb = BitConverter.ToInt32(d, o + 4), nl = BitConverter.ToInt32(d, o + 8); var s = new Shape { r = BitConverter.ToSingle(d, o + 12), low = BitConverter.ToSingle(d, o + 16) }; o += 20;
            var P = new Vector3[nv]; var N = new Vector3[nv]; var U = new Vector2[nv]; var C = new Color32[nv]; int[] B = new int[nb], L = new int[nl];
            for (int i = 0; i < nv; i++, o += 28) { P[i] = new Vector3(BitConverter.ToSingle(d, o), BitConverter.ToSingle(d, o + 4), BitConverter.ToSingle(d, o + 8)); N[i] = new Vector3((sbyte)d[o + 12], (sbyte)d[o + 13], (sbyte)d[o + 14]).normalized; U[i] = new Vector2(BitConverter.ToSingle(d, o + 16), BitConverter.ToSingle(d, o + 20)); C[i] = new Color32(d[o + 24], d[o + 25], d[o + 26], d[o + 27]); }
            Buffer.BlockCopy(d, o, B, 0, nb * 4); o += nb * 4; Buffer.BlockCopy(d, o, L, 0, nl * 4); o += nl * 4;
            var m = s.mesh = new Mesh { name = "Tree " + (k + 1) }; m.vertices = P; m.normals = N; m.uv = U; m.colors32 = C; m.subMeshCount = 2; m.SetTriangles(B, 0); m.SetTriangles(L, 1); m.RecalculateBounds(); var q = m.bounds; q.Expand(.12f); m.bounds = q; return s;
        }

        // one tree. height in metres; wide and deep stretch the crown; shape 0 to 19 and colour 0 to 8, or -1 to have them picked
        public static GameObject Grow(Transform up, Vector3 at, float height, int shape = -1, int color = -1, float turn = -1, float wide = 0, float deep = 0)
        {
            if (!Load()) return null; var w = up ? up.TransformPoint(at) : at; float best = 1e9f;
            if (shape < 0) for (int i = 0; i < shapes.Length; i++) { float c = (float)rnd.NextDouble(); foreach (var q in near) { float m = new Vector2(q.x - w.x, q.y - w.z).magnitude; if (m < 40) c += (int)q.z == i ? 4 : (int)q.z / 2 == i / 2 ? 2 : 0; } if (c < best) { best = c; shape = i; } }
            if (color < 0) { best = 1e9f; foreach (int i in new[] { 0, 1, 2, 3, 6 }) { float c = (float)rnd.NextDouble(); foreach (var q in near) if ((int)q.w == i && new Vector2(q.x - w.x, q.y - w.z).magnitude < 25) c += 2; if (c < best) { best = c; color = i; } } }
            if (turn < 0) turn = (float)rnd.NextDouble() * 360; if (wide <= 0) wide = .86f + (float)rnd.NextDouble() * .34f; if (deep <= 0) deep = wide * (.92f + (float)rnd.NextDouble() * .16f);
            shape = Mathf.Clamp(shape, 0, shapes.Length - 1); color = Mathf.Clamp(color, 0, leaf.Length - 1); near.Add(new Vector4(w.x, w.z, shape, color));
            var g = new GameObject("Tree"); g.transform.SetParent(up, false); g.transform.localPosition = at; g.transform.localRotation = Quaternion.Euler(0, turn, 0); g.transform.localScale = new Vector3(height * wide, height, height * deep);
            g.AddComponent<MeshFilter>().sharedMesh = shapes[shape].mesh; var r = g.AddComponent<MeshRenderer>(); r.sharedMaterials = new[] { bark, leaf[color] }; r.shadowCastingMode = ShadowCastingMode.On; return g;
        }

        // takes the old trees out of the models of the city and lets the new ones grow in their places. The files of the city stay as they are
        public static void City(Transform city)
        {
            near.Clear(); rnd = new System.Random(5); if (!Load()) return; var t = Resources.Load<TextAsset>("SpireTrees/places"); if (!t) { Debug.LogError("Spire: SpireTrees/places is missing"); return; }
            var by = new Dictionary<string, List<Place>>(); foreach (var p in JsonUtility.FromJson<Places>(t.text).trees) { List<Place> l; if (!by.TryGetValue(p.mesh, out l)) by[p.mesh] = l = new List<Place>(); l.Add(p); }
            foreach (var f in city.GetComponentsInChildren<MeshFilter>(true))
            {
                List<Place> l; if (!f.sharedMesh || !by.TryGetValue(f.name, out l)) continue;
                if (f.sharedMesh.vertexCount != l[0].verts || !f.sharedMesh.isReadable) { Debug.LogWarning("Spire: " + f.name + " has changed since its trees were counted, so its old trees stay. SpireTrees/places.json needs a new count."); continue; }
                f.sharedMesh = Without(f.sharedMesh, v => { foreach (var p in l) if (v >= p.first && v < p.first + p.count) return true; return false; });
                foreach (var p in l) if (!Palace.Gone(p.p[0], p.p[2]) && BigHouses.Tree(p.p)) Grow(f.transform, new Vector3(p.p[0], p.p[1], p.p[2]), p.height, p.shape, p.color, p.turn, p.wide, p.deep);
            }
        }
        // level 3: the round trees on the islands. Everything painted after the first corner in the colour of their trunk belongs to the tree
        public static void Wood(Transform level)
        {
            near.Clear(); rnd = new System.Random(33); if (!Load()) return; int k = 0; int[] cs = { 0, 6, 1, 2, 5, 0, 3, 1, 2, 6, 1 };
            foreach (var f in level.GetComponentsInChildren<MeshFilter>(true))
            {
                if (!f.name.StartsWith("Isle") || !f.sharedMesh || !f.sharedMesh.isReadable) continue; var C = f.sharedMesh.colors32; var P = f.sharedMesh.vertices; int first = -1; float lo = 1e9f, hi = -1e9f;
                for (int i = 0; i < C.Length; i++) if (Trunk(C[i])) { if (first < 0) first = i; lo = Mathf.Min(lo, P[i].y); hi = Mathf.Max(hi, P[i].y); } if (first < 0 || hi - lo < .05f) continue;
                var at = Vector3.zero; int n = 0; for (int i = first; i < C.Length; i++) if (Trunk(C[i]) && P[i].y < lo + (hi - lo) * .3f) { at += P[i]; n++; } at /= n; at.y = lo - .02f; float s = (hi - lo) / .8f; int from = first;
                f.sharedMesh = Without(f.sharedMesh, v => v >= from); Grow(f.transform, at, s * (1.75f + (float)rnd.NextDouble() * .95f), -1, cs[k++ % cs.Length]);
            }
        }
        static bool Trunk(Color32 c) { return Mathf.Abs(c.r - 107) < 3 && Mathf.Abs(c.g - 74) < 3 && Mathf.Abs(c.b - 76) < 3; }
        static Mesh Without(Mesh old, Func<int, bool> gone)
        {
            var m = UnityEngine.Object.Instantiate(old); m.name = old.name; var I = old.triangles; int n = 0; for (int i = 0; i < I.Length; i += 3) if (!gone(I[i])) { I[n] = I[i]; I[n + 1] = I[i + 1]; I[n + 2] = I[i + 2]; n += 3; }
            Array.Resize(ref I, n); m.triangles = I; m.bounds = old.bounds; return m;
        }
    }
}
