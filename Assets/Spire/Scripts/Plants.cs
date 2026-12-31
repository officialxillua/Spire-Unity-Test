// The small plants of the game: window boxes, pots, bushes, ivy, grass, wild flowers, palms, lily pads and mushrooms, in the style of the trees.
// The city's old ones go out and a mix comes in: which plant, how big, which way round and in what colours differs from its neighbours (SpirePlants/places.json).
// A new plant anywhere: Plants.Grow(parent, place, "bush B"). Names: row A..F, mound A..F, bush A..C, grass A..C, flower A..C, balls A, ivy A, palm, orange, lily A, shroom A..D.
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace SpireTest
{
    public static class Plants
    {
        [Serializable] class Old { public string mesh; public int verts; public int[] cuts; }
        [Serializable] class Spot { public int m, s, c; public float[] p, k; public float t; }
        [Serializable] class Places { public Old[] meshes; public Spot[] spots; }
        class Piece { public string name; public Vector3[] P, N; public Vector2[] U; public Color32[] C; public int[] I, L; }

        // three colours that flower together
        public static readonly string[][] Petals =
        {
            new[] { "#f78fb3", "#ffd45a", "#a98aea" }, // 0 mixed
            new[] { "#f27fa8", "#fbc3d2", "#fff0f2" }, // 1 pink
            new[] { "#e8483f", "#f98a5b", "#ffd9c2" }, // 2 red
            new[] { "#ffc93c", "#ffe79a", "#f79a3b" }, // 3 golden
            new[] { "#8e6bdb", "#bfa6f5", "#e9deff" }, // 4 violet
            new[] { "#4f9be0", "#ffffff", "#a9dcf7" }, // 5 blue and white
            new[] { "#ffffff", "#fbc3d2", "#ffd45a" }, // 6 white
        };
        static Piece[] pieces; static Color[][] petals; static Material solid, leaf; static System.Random rnd = new System.Random(9);

        static bool Load()
        {
            if (pieces != null && solid && leaf) return true;
            var t = Resources.Load<TextAsset>("SpirePlants/plants"); var a = Resources.Load<TextAsset>("SpireTrees/leaf"); var s = Resources.Load<Shader>("SpireShaders/SpirePlant");
            if (!t || !a || !s || !s.isSupported) { Debug.LogError("Spire: the plants cannot be made, " + (!t || !a ? "a file in Resources/SpirePlants or SpireTrees is missing" : "the shader SpirePlant does not run here")); return false; }
            var d = t.bytes; if (BitConverter.ToInt32(d, 0) != 0x4e414c50) { Debug.LogError("Spire: plants.bytes is damaged"); return false; }
            int n = BitConverter.ToInt32(d, 4), o = 8; var all = new Piece[n]; for (int i = 0; i < n; i++) all[i] = Read(d, ref o);
            petals = new Color[Petals.Length][]; for (int i = 0; i < petals.Length; i++) { petals[i] = new Color[3]; for (int k = 0; k < 3; k++) ColorUtility.TryParseHtmlString(Petals[i][k], out petals[i][k]); }
            var pic = new Texture2D(2, 2, TextureFormat.RGBA32, true, true); pic.LoadImage(a.bytes); pic.name = "Plant leaves"; pic.wrapMode = TextureWrapMode.Clamp; pic.filterMode = FilterMode.Trilinear; pic.anisoLevel = 4;
            solid = new Material(s) { name = "Plants", renderQueue = (int)RenderQueue.AlphaTest - 1 /* solid for the rays too, see Trees */ }; solid.SetTexture("_MainTex", pic); solid.SetFloat("_Leaf", 0); solid.SetFloat("_Cull", (float)CullMode.Off);
            leaf = new Material(s) { name = "Plant leaves", renderQueue = (int)RenderQueue.AlphaTest }; leaf.SetTexture("_MainTex", pic); leaf.SetFloat("_Leaf", 1); leaf.SetFloat("_Cull", (float)CullMode.Off);
            pieces = all; return true;
        }
        // 28 bytes a corner. Solid parts: uv says glow and which petal colour, alpha how much it sways. Leaves: uv on the picture, then how open to the sky, sway, which green
        static Piece Read(byte[] d, ref int o)
        {
            int l = d[o]; var q = new Piece { name = System.Text.Encoding.ASCII.GetString(d, o + 1, l) }; o += 1 + l; int nv = BitConverter.ToInt32(d, o), ni = BitConverter.ToInt32(d, o + 4), nl = BitConverter.ToInt32(d, o + 8); o += 12;
            q.P = new Vector3[nv]; q.N = new Vector3[nv]; q.U = new Vector2[nv]; q.C = new Color32[nv]; q.I = new int[ni]; q.L = new int[nl];
            for (int i = 0; i < nv; i++, o += 28) { q.P[i] = new Vector3(BitConverter.ToSingle(d, o), BitConverter.ToSingle(d, o + 4), BitConverter.ToSingle(d, o + 8)); q.N[i] = new Vector3((sbyte)d[o + 12], (sbyte)d[o + 13], (sbyte)d[o + 14]).normalized; q.U[i] = new Vector2(BitConverter.ToSingle(d, o + 16), BitConverter.ToSingle(d, o + 20)); q.C[i] = new Color32(d[o + 24], d[o + 25], d[o + 26], d[o + 27]); }
            Buffer.BlockCopy(d, o, q.I, 0, ni * 4); o += ni * 4; Buffer.BlockCopy(d, o, q.L, 0, nl * 4); o += nl * 4; return q;
        }

        // many plants, one mesh
        class Bed
        {
            readonly List<Vector3> P = new List<Vector3>(), N = new List<Vector3>(); readonly List<Vector2> U = new List<Vector2>(); readonly List<Color32> C = new List<Color32>(); readonly List<int> I = new List<int>(), L = new List<int>();
            public void Add(Piece q, Vector3 at, float turn, Vector3 size, int colours)
            {
                var r = Quaternion.Euler(0, turn, 0); int n = P.Count; var pc = petals[Mathf.Clamp(colours, 0, petals.Length - 1)]; var inL = new bool[q.P.Length]; foreach (int i in q.L) inL[i] = true;
                for (int i = 0; i < q.P.Length; i++)
                {
                    P.Add(at + r * Vector3.Scale(q.P[i], size)); N.Add((r * new Vector3(q.N[i].x / size.x, q.N[i].y / size.y, q.N[i].z / size.z)).normalized); U.Add(q.U[i]); var c = q.C[i]; int f = inL[i] ? 0 : (int)(q.U[i].y + .5f);
                    if (f > 0 && f < 4) { var w = pc[f - 1]; c = new Color32((byte)(c.r * w.r), (byte)(c.g * w.g), (byte)(c.b * w.b), c.a); } C.Add(c);
                }
                foreach (int i in q.I) I.Add(i + n); foreach (int i in q.L) L.Add(i + n);
            }
            public GameObject Done(string name, Transform up, bool shadow)
            {
                if (P.Count == 0) return null; var m = new Mesh { name = name, indexFormat = P.Count > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16 }; m.SetVertices(P); m.SetNormals(N); m.SetUVs(0, U); m.SetColors(C); m.subMeshCount = 2; m.SetTriangles(I, 0); m.SetTriangles(L, 1); m.RecalculateBounds(); var b = m.bounds; b.Expand(.2f); m.bounds = b; m.UploadMeshData(true);
                var g = new GameObject(name); g.transform.SetParent(up, false); g.AddComponent<MeshFilter>().sharedMesh = m; var r = g.AddComponent<MeshRenderer>(); r.sharedMaterials = new[] { solid, leaf }; r.shadowCastingMode = shadow ? ShadowCastingMode.On : ShadowCastingMode.Off; return g;
            }
        }
        static int Find(string name) { for (int i = 0; i < pieces.Length; i++) if (pieces[i].name == name) return i; return -1; }

        // one plant. size 1 is life size; colours 0 to 6 or -1 to have them picked
        public static GameObject Grow(Transform up, Vector3 at, string name, float size = 1, float turn = -1, int colours = -1)
        {
            if (!Load()) return null; int k = Find(name); if (k < 0) { Debug.LogWarning("Spire: there is no plant called " + name); return null; }
            var b = new Bed(); b.Add(pieces[k], Vector3.zero, turn < 0 ? (float)rnd.NextDouble() * 360 : turn, new Vector3(size, size * (.92f + (float)rnd.NextDouble() * .2f), size), colours < 0 ? rnd.Next(petals.Length) : colours); var g = b.Done("Plant " + name, up, true); if (g) g.transform.localPosition = at; return g;
        }

        // takes the old plants out of the models of the city and sets the new ones in their places. The files of the city stay as they are
        public static void City(Transform city)
        {
            if (!Load()) return; var t = Resources.Load<TextAsset>("SpirePlants/places"); if (!t) { Debug.LogError("Spire: SpirePlants/places is missing"); return; }
            var all = JsonUtility.FromJson<Places>(t.text); var at = new Dictionary<string, int>(); for (int i = 0; i < all.meshes.Length; i++) at[all.meshes[i].mesh] = i;
            var by = new List<Spot>[all.meshes.Length]; for (int i = 0; i < by.Length; i++) by[i] = new List<Spot>(); foreach (var s in all.spots) if (s.m >= 0 && s.m < by.Length && s.s >= 0 && s.s < pieces.Length) by[s.m].Add(s);
            foreach (var f in city.GetComponentsInChildren<MeshFilter>(true))
            {
                int k; if (!f.sharedMesh || !at.TryGetValue(f.name, out k)) continue; var old = all.meshes[k];
                if (f.sharedMesh.vertexCount != old.verts || !f.sharedMesh.isReadable) { Debug.LogWarning("Spire: " + f.name + " has changed since its plants were counted, so its old plants stay. SpirePlants/places.json needs a new count."); continue; }
                var gone = new bool[old.verts]; for (int i = 0; i + 1 < old.cuts.Length; i += 2) for (int v = old.cuts[i], e = Mathf.Min(gone.Length, v + old.cuts[i + 1]); v < e; v++) gone[v] = true;
                f.sharedMesh = Without(f.sharedMesh, gone); Bed low = new Bed(), tall = new Bed();
                foreach (var s in by[k]) { if (Palace.Gone(s.p[0], s.p[2]) || Bare.Shut(s.p[0], s.p[1], s.p[2]) || BigHouses.Shut(s.p[0], s.p[1], s.p[2]) || s.p[1] < .15f && StonePaths.Hit(s.p[0], s.p[2], .2f)) continue; var q = pieces[s.s]; char c = q.name[0]; bool big = c == 'b' || c == 'p' || c == 'o' || c == 'i' && s.k[1] > .8f; (big ? tall : low).Add(q, new Vector3(s.p[0], s.p[1], s.p[2]), s.t, new Vector3(s.k[0], s.k[1], s.k[2]), s.c); }
                low.Done("Flowers", f.transform, false); tall.Done("Bushes", f.transform, true);
            }
        }
        // many plants out of a file: nine numbers each, which one, its colours, x y z, turn, size. In squares, so that what is out of sight is left out
        public static void Lay(Transform up, byte[] d, int o, int n)
        {
            if (!Load()) return; var low = new Dictionary<int, Bed>(); var tall = new Dictionary<int, Bed>();
            for (int i = 0; i < n; i++, o += 36) { Func<int, float> f = k => BitConverter.ToSingle(d, o + k * 4); int p = (int)f(0); if (p < 0 || p >= pieces.Length) continue; char c = pieces[p].name[0]; var all = c == 'b' || c == 'p' || c == 'o' || c == 'i' ? tall : low; int q = Mathf.FloorToInt(f(2) / 28) * 1000 + Mathf.FloorToInt(f(4) / 28); Bed b; if (!all.TryGetValue(q, out b)) all[q] = b = new Bed(); b.Add(pieces[p], new Vector3(f(2), f(3), f(4)), f(5), new Vector3(f(6), f(7), f(8)), (int)f(1)); }
            foreach (var b in low.Values) b.Done("Flowers", up, false); foreach (var b in tall.Values) b.Done("Bushes", up, true);
        }
        // level 3: the 22 mushrooms round the edge
        public static void Wood(Transform level)
        {
            if (!Load()) return; foreach (var f in level.GetComponentsInChildren<MeshFilter>(true))
            {
                if (f.name != "Mushrooms" || !f.sharedMesh || !f.sharedMesh.isReadable) continue; var P = f.sharedMesh.vertices; var C = f.sharedMesh.colors32; int n = P.Length / 22; if (n * 22 != P.Length || C.Length != P.Length) { Debug.LogWarning("Spire: the mushrooms of level 3 have changed, so the old ones stay"); continue; }
                var b = new Bed(); string[] kind = { "shroom A", "shroom C", "shroom B", "shroom D", "shroom A", "shroom B", "shroom C" }; bool good = true; var ran = new System.Random(3);
                for (int i = 0; i < 22 && good; i++)
                {
                    float lo = 1e9f, hi = -1e9f; for (int v = i * n; v < i * n + n; v++) if (Stem(C[v])) { lo = Mathf.Min(lo, P[v].y); hi = Mathf.Max(hi, P[v].y); } float s = (hi - lo) / 1.2f; if (hi < lo || s < .1f || s > 4) { good = false; break; }
                    var at = Vector3.zero; int k = 0; for (int v = i * n; v < i * n + n; v++) if (Stem(C[v]) && P[v].y < lo + s * .25f) { at += P[v]; k++; } at /= Mathf.Max(1, k); at.y = lo - .03f; s *= .85f + (float)ran.NextDouble() * .4f; float w = s * (.9f + (float)ran.NextDouble() * .25f);
                    b.Add(pieces[Mathf.Max(0, Find(kind[(i * 3 + i / 5) % kind.Length]))], at, (float)ran.NextDouble() * 360, new Vector3(w, s, w), 0);
                }
                if (!good) { Debug.LogWarning("Spire: the mushrooms of level 3 could not be read, so the old ones stay"); continue; }
                if (b.Done("New mushrooms", f.transform, true)) { var r = f.GetComponent<MeshRenderer>(); if (r) r.enabled = false; }
            }
        }
        static bool Stem(Color32 c) { return Mathf.Abs(c.r - 240) < 3 && Mathf.Abs(c.g - 230) < 3 && Mathf.Abs(c.b - 207) < 3; }
        static Mesh Without(Mesh old, bool[] gone)
        {
            var m = UnityEngine.Object.Instantiate(old); m.name = old.name; var I = old.triangles; int n = 0; for (int i = 0; i < I.Length; i += 3) if (!gone[I[i]]) { I[n] = I[i]; I[n + 1] = I[i + 1]; I[n + 2] = I[i + 2]; n += 3; }
            Array.Resize(ref I, n); m.triangles = I; m.bounds = old.bounds; return m;
        }
    }
}
