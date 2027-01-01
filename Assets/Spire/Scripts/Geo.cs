// Turns the painted models of the game (Resources/SpireGeo) and the improved ones (Resources/Models) into Unity meshes.
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace SpireTest
{
    public static class Mats
    {
        static readonly Dictionary<string, Material> cache = new Dictionary<string, Material>();
        public static readonly int Tint = Shader.PropertyToID("_Tint"), Flash = Shader.PropertyToID("_Flash");
        public static Material Get(string name, float a = 0)
        {
            Material m; string key = name + a;
            if (cache.TryGetValue(key, out m) && m != null) return m;
            m = Resources.Load<Material>("SpireMats/" + key); if (m != null) { if (Application.isPlaying) m = new Material(m) { name = key }; cache[key] = m; return m; }
            var s = Resources.Load<Shader>("SpireShaders/" + name);
            if (s == null || !s.isSupported) { Debug.LogError("Spire: the shader " + name + " does not run here. Please send the red text from the Console."); s = Shader.Find("Sprites/Default"); }
            m = new Material(s); m.name = key; cache[key] = m; return m;
        }
        public static Material World { get { var m = Get("SpirePaint", 1); m.SetFloat("_Line", 0); m.SetFloat("_World", 1); return m; } }
        public static Material Actor { get { var m = Get("SpirePaint", 2); m.SetFloat("_Line", .0034f); m.SetFloat("_World", 0); if (Looks.FaceA) { m.SetTexture("_FaceA", Looks.FaceA); m.SetTexture("_FaceB", Looks.FaceB); } return m; } }
        public static Material Add { get { var m = Get("SpireLight", 1); m.SetFloat("_Dst", (float)BlendMode.One); m.SetFloat("_Power", 1.35f); return m; } }
        public static Material Over { get { var m = Get("SpireLight", 0); m.SetFloat("_Dst", (float)BlendMode.OneMinusSrcAlpha); return m; } }
    }

    public class Part { public int bone; public Mesh mesh; public Vector3 at, size = Vector3.one; public Quaternion turn = Quaternion.identity; }

    public static class Geo
    {
        static readonly Dictionary<string, List<Part>> bodies = new Dictionary<string, List<Part>>();
        static readonly Dictionary<string, Skin> raws = new Dictionary<string, Skin>();

        // the models lie together in a few packs: how many, then name, place and length of each, then the models themselves
        class Pack { public string asset; public byte[] d; }
        class Entry { public Pack pack; public int at, len; }
        static Dictionary<string, Entry> index;
        // Unity can keep these between one Play and the next, while the meshes themselves are gone
        public static void Reset() { bodies.Clear(); raws.Clear(); index = null; Looks.Reset(); }
        static void Index()
        {
            index = new Dictionary<string, Entry>();
            foreach (var t in Resources.LoadAll<TextAsset>("SpireGeo"))
            {
                if (!t.name.StartsWith("pack_")) continue; var p = new Pack { asset = "SpireGeo/" + t.name, d = t.bytes }; int o = 4, n = BitConverter.ToInt32(p.d, 0);
                for (int i = 0; i < n; i++) { int l = p.d[o++]; string k = System.Text.Encoding.ASCII.GetString(p.d, o, l); o += l; index[k] = new Entry { pack = p, at = BitConverter.ToInt32(p.d, o), len = BitConverter.ToInt32(p.d, o + 4) }; o += 8; }
            }
        }
        public static List<string> Names(string start) { if (index == null) Index(); var L = new List<string>(); foreach (var k in index.Keys) if (k.StartsWith(start)) L.Add(k); return L; }
        // the city is built once: its pack is let go of afterwards, and read again if it is ever needed
        public static void Forget(string start) { foreach (var k in Names(start)) index[k].pack.d = null; }
        public static byte[] Bytes(string name)
        {
            // a file of the same name in Resources/Models goes before the packs, so any single model can be replaced
            var t = Resources.Load<TextAsset>("Models/" + name); if (t != null) return t.bytes; if (index == null) Index();
            Entry e; if (!index.TryGetValue(name, out e)) return null; if (e.pack.d == null) e.pack.d = Resources.Load<TextAsset>(e.pack.asset).bytes; var b = new byte[e.len]; Buffer.BlockCopy(e.pack.d, e.at, b, 0, e.len); return b;
        }

        // 20 bytes a corner: place, direction, colour with glow. o moves on to what follows
        public static Mesh Read(byte[] d, ref int o, string name, bool actor = false)
        {
            int nv = BitConverter.ToInt32(d, o), ni = BitConverter.ToInt32(d, o + 4); o += 8;
            var P = new Vector3[nv]; var N = new Vector3[nv]; var C = new Color32[nv]; var I = new int[ni]; var U = actor ? new Vector4[nv] : null;
            for (int i = 0; i < nv; i++, o += 20)
            {
                P[i] = new Vector3(BitConverter.ToSingle(d, o), BitConverter.ToSingle(d, o + 4), BitConverter.ToSingle(d, o + 8));
                N[i] = new Vector3((sbyte)d[o + 12], (sbyte)d[o + 13], (sbyte)d[o + 14]).normalized;
                C[i] = new Color32(d[o + 16], d[o + 17], d[o + 18], d[o + 19]); if (actor) U[i] = new Vector4(d[o + 15], 0, 0, 0);
            }
            Buffer.BlockCopy(d, o, I, 0, ni * 4); o += ni * 4;
            var m = new Mesh { name = name, indexFormat = nv > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16 };
            m.vertices = P; m.normals = N; m.colors32 = C; m.triangles = I; if (actor) { m.SetUVs(0, U); m.SetUVs(1, P); m.SetUVs(2, N); m.tangents = Round(P, N); } m.RecalculateBounds(); return m;
        }
        // for the ink line: one direction for every place, however many corners meet there, so that the line has no gaps
        public static Vector4[] Round(Vector3[] P, Vector3[] N)
        {
            var at = new Dictionary<Vector3Int, Vector3>(P.Length); var key = new Vector3Int[P.Length]; for (int i = 0; i < P.Length; i++) { var k = key[i] = new Vector3Int(Mathf.RoundToInt(P[i].x * 4000), Mathf.RoundToInt(P[i].y * 4000), Mathf.RoundToInt(P[i].z * 4000)); Vector3 s; at.TryGetValue(k, out s); at[k] = s + N[i]; }
            var T = new Vector4[P.Length]; for (int i = 0; i < P.Length; i++) { var n = at[key[i]]; n = n.sqrMagnitude > .01f ? n.normalized : N[i]; T[i] = new Vector4(n.x, n.y, n.z, 1); } return T;
        }

        // the maps of cloth, skin, hair, metal, leather, stone, wood, engraving, grass, roof tiles, plaster and paving, as one stack
        static Texture2DArray maps;
        // One picture into its place in a stack, by the processor, and the whole stack goes to the graphics card in one piece at the end (Apply).
        // Before, every picture went up by itself, was copied there from texture to texture and thrown away in the same picture: under Direct3D 12 the copy could come before all of it had arrived,
        // and then a few rows of the paving stayed scrambled until the game was started again (seen by Owen on 31 December, in the arena).
        static void Lay(Texture2D t, Texture2DArray stack, int i) { for (int k = 0; k < t.mipmapCount; k++) stack.SetPixelData(t.GetPixelData<byte>(k), k, i); }
        public static void Maps() { foreach (var f in MapParts()) { } }
        /// Juno: the same, one picture at a time, for the start behind the loading screen. Says how far it is, 0 to 1
        // Juno: all 28 kept pictures are asked for at once, beside the game, before the first is needed
        static void Ahead_() { for (int i = 0; i < 12; i++) { var d = Resources.Load<TextAsset>("SpireMaps/map" + i); if (d) Kept.Ahead("map" + i, d.bytes); } for (int i = 0; i < 16; i++) { var d = Resources.Load<TextAsset>("SpireMaps/hue" + i); if (d) Kept.Ahead("hue" + i, d.bytes); } }
        public static IEnumerable<float> MapParts()
        {
            if (!maps) { Ahead_(); yield return 0; }
            if (maps) { Shader.SetGlobalTexture("_SpireMap", maps); Shader.SetGlobalFloat("_SpireMapOn", 1); foreach (var f in HueParts()) yield return f; yield break; } for (int i = 0; i < 12; i++)
            {
                var d = Resources.Load<TextAsset>("SpireMaps/map" + i); if (!d) { Shader.SetGlobalFloat("_SpireMapOn", 0); yield break; } var t = Kept.Pic("map" + i, d.bytes, true);
                if (!maps) maps = new Texture2DArray(t.width, t.height, 12, t.format, true, true) { name = "Spire maps", wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Trilinear, anisoLevel = 6 }; Lay(t, maps, i); if (Application.isPlaying) UnityEngine.Object.Destroy(t); else UnityEngine.Object.DestroyImmediate(t); Resources.UnloadAsset(d); yield return (i + 1) / 29f;
            }
            maps.Apply(false, true); Shader.SetGlobalTexture("_SpireMap", maps); Shader.SetGlobalFloat("_SpireMapOn", 1); foreach (var f in HueParts()) yield return f;
        }

        // the painted colours that lie over the maps (SpireHue.hlsl says which is which); without them the world wears its plain colours as before
        static Texture2DArray hues;
        static IEnumerable<float> HueParts() // Juno: was Hues()
        {
            if (!hues) for (int i = 0; i < 16; i++)
            {
                var d = Resources.Load<TextAsset>("SpireMaps/hue" + i); if (!d) { Shader.SetGlobalFloat("_SpireHueOn", 0); hues = null; yield break; } var t = Kept.Pic("hue" + i, d.bytes, true);
                if (!hues) hues = new Texture2DArray(t.width, t.height, 16, t.format, true, true) { name = "Spire colours", wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Trilinear, anisoLevel = 6 }; Lay(t, hues, i); if (Application.isPlaying) UnityEngine.Object.Destroy(t); else UnityEngine.Object.DestroyImmediate(t); Resources.UnloadAsset(d); yield return (13 + i) / 29f;
            }
            if (hues.isReadable) hues.Apply(false, true); /* only the first time */
            Shader.SetGlobalTexture("_SpireHue", hues); Shader.SetGlobalFloat("_SpireHueOn", 1);
        }

        // the great tower has a stack of its own: hewn walls, floor slabs, carved stone, iron
        static Texture2DArray hall;
        public static void Hall()
        {
            if (!hall) for (int i = 0; i < 4; i++)
            {
                var d = Resources.Load<TextAsset>("SpireMaps/hall" + i); if (!d) { Shader.SetGlobalFloat("_SpireHallOn", 0); return; } var t = Kept.Pic("hall" + i, d.bytes, true);
                if (!hall) hall = new Texture2DArray(t.width, t.height, 4, t.format, true, true) { name = "Tower maps", wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Trilinear, anisoLevel = 8 }; Lay(t, hall, i); if (Application.isPlaying) UnityEngine.Object.Destroy(t); else UnityEngine.Object.DestroyImmediate(t); Resources.UnloadAsset(d);
            }
            if (hall.isReadable) hall.Apply(false, true);
            Shader.SetGlobalTexture("_SpireHall", hall); Shader.SetGlobalFloat("_SpireHallOn", 1);
        }

        public static Mesh From(byte[] d, string name) { int o = 0; return Read(d, ref o, name); }
        public static GameObject World(string name, Transform parent)
        {
            var d = Bytes(name); if (d == null) return null; int o = 0;
            var g = new GameObject(name); g.transform.SetParent(parent, false);
            g.AddComponent<MeshFilter>().sharedMesh = Read(d, ref o, name);
            var r = g.AddComponent<MeshRenderer>(); r.sharedMaterial = Mats.World; return g;
        }

        public static List<Part> Body(string name)
        {
            List<Part> L; if (bodies.TryGetValue(name, out L)) return L;
            // a prefab of this name: its children are called after the joint they belong to, "11 blade" for the right hand
            var pf = Resources.Load<GameObject>("SpirePrefabs/" + name); if (pf) { L = new List<Part>(); foreach (var f in pf.GetComponentsInChildren<MeshFilter>(true)) { int j; if (int.TryParse(f.name.Split(' ')[0], out j)) L.Add(new Part { bone = j, mesh = f.sharedMesh, at = f.transform.localPosition, turn = f.transform.localRotation, size = f.transform.localScale }); } bodies[name] = L; return L; }
            var d = Bytes(name); L = new List<Part>();
            if (d != null) { int o = 4, n = BitConverter.ToInt32(d, 0); for (int i = 0; i < n; i++) { int b = BitConverter.ToInt32(d, o); o += 4; L.Add(new Part { bone = b, mesh = Read(d, ref o, name + b, true) }); } }
            bodies[name] = L; return L;
        }

        // a skin over joints: 28 bytes a corner. The joints say what they hang from and what they are: 0 body, 1 cloth, 2 hair, 3 sash, +10 the end of a chain
        public class Skin { public Vector3[] P, N, J; public Vector4[] T, U; public Color32[] C; public BoneWeight[] W; public int[] I, up, kind; public Drape.Raw cloth; }
        public static Skin Raw(string name)
        {
            Skin s; if (raws.TryGetValue(name, out s)) return s; var d = Bytes(name); if (d == null || BitConverter.ToInt32(d, 0) != 0x3348) { raws[name] = null; return null; }
            int nv = BitConverter.ToInt32(d, 4), ni = BitConverter.ToInt32(d, 8), nb = BitConverter.ToInt32(d, 12), o = 16; s = new Skin { J = new Vector3[nb], up = new int[nb], kind = new int[nb], P = new Vector3[nv], N = new Vector3[nv], U = new Vector4[nv], C = new Color32[nv], W = new BoneWeight[nv], I = new int[ni] };
            for (int i = 0; i < nb; i++, o += 20) { s.up[i] = BitConverter.ToInt32(d, o); s.kind[i] = BitConverter.ToInt32(d, o + 4); s.J[i] = new Vector3(BitConverter.ToSingle(d, o + 8), BitConverter.ToSingle(d, o + 12), BitConverter.ToSingle(d, o + 16)); }
            for (int i = 0; i < nv; i++, o += 28)
            {
                s.P[i] = new Vector3(BitConverter.ToSingle(d, o), BitConverter.ToSingle(d, o + 4), BitConverter.ToSingle(d, o + 8)); s.N[i] = new Vector3((sbyte)d[o + 12], (sbyte)d[o + 13], (sbyte)d[o + 14]).normalized; int m = d[o + 15];
                s.C[i] = new Color32(d[o + 16], d[o + 17], d[o + 18], d[o + 19]); s.U[i] = m > 4 ? new Vector4(m, d[o + 16] / 255f, d[o + 17] / 255f, d[o + 18] / 255f) : new Vector4(m, 0, 0, 0);
                s.W[i] = new BoneWeight { boneIndex0 = d[o + 20], boneIndex1 = d[o + 21], boneIndex2 = d[o + 22], boneIndex3 = d[o + 23], weight0 = d[o + 24] / 255f, weight1 = d[o + 25] / 255f, weight2 = d[o + 26] / 255f, weight3 = d[o + 27] / 255f };
            }
            Buffer.BlockCopy(d, o, s.I, 0, ni * 4); o += ni * 4; s.T = Round(s.P, s.N); if (o + 8 < d.Length && BitConverter.ToInt32(d, o) == 0x434c) s.cloth = Cloth(d, o + 4); raws[name] = s; return s;
        }

        static Drape.Raw Cloth(byte[] d, int o)
        {
            Func<Vector3> V = () => { var v = new Vector3(BitConverter.ToSingle(d, o), BitConverter.ToSingle(d, o + 4), BitConverter.ToSingle(d, o + 8)); o += 12; return v; }; Func<int> I = () => { o += 4; return BitConverter.ToInt32(d, o - 4); };
            var r = new Drape.Raw { cuts = new Drape.Cut[I()] }; for (int i = 0; i < r.cuts.Length; i++) { var c = new Drape.Cut { bone = I(), kind = I(), C = I(), R = I() }; c.home = new Vector3[c.C * c.R]; for (int k = 0; k < c.home.Length; k++) c.home[k] = V(); r.cuts[i] = c; }
            int nv = I(), ni = I(); r.grid = new byte[nv]; r.mat = new byte[nv]; r.uv = new Vector2[nv]; r.off = new Vector3[nv]; r.nrm = new Vector3[nv]; r.tan = new Vector3[nv]; r.C = new Color32[nv]; r.I = new int[ni]; var flat = new Vector3[nv];
            for (int i = 0; i < nv; i++) { r.grid[i] = d[o]; r.mat[i] = d[o + 1]; o += 4; r.uv[i] = new Vector2(BitConverter.ToSingle(d, o), BitConverter.ToSingle(d, o + 4)); o += 8; r.off[i] = V(); r.nrm[i] = new Vector3((sbyte)d[o], (sbyte)d[o + 1], (sbyte)d[o + 2]).normalized; o += 4; r.C[i] = new Color32(d[o], d[o + 1], d[o + 2], d[o + 3]); o += 4; flat[i] = new Vector3(r.uv[i].x * .07f + r.off[i].x + r.grid[i] * 9, -r.uv[i].y * .07f + r.off[i].y, r.off[i].z); }
            Buffer.BlockCopy(d, o, r.I, 0, ni * 4); var T = Round(flat, r.nrm); for (int i = 0; i < nv; i++) r.tan[i] = T[i]; return r;
        }

        // a turned shape: rows of (radius, height), painted in one colour
        public static Mesh Lathe(Vector2[] row, int seg, Color c, float glow = 0)
        {
            var P = new List<Vector3>(); var N = new List<Vector3>(); var C = new List<Color32>(); var I = new List<int>(); Color32 k = new Color(c.r, c.g, c.b, glow);
            for (int i = 0; i + 1 < row.Length; i++)
            {
                Vector2 a = row[i], b = row[i + 1], e = (b - a).normalized;
                for (int j = 0; j < seg; j++)
                {
                    int s = P.Count;
                    for (int q = 0; q < 4; q++)
                    {
                        float g = (j + (q == 1 || q == 2 ? 1 : 0)) / (float)seg * Mathf.PI * 2; var r = q < 2 ? a : b;
                        P.Add(new Vector3(Mathf.Sin(g) * r.x, r.y, Mathf.Cos(g) * r.x)); N.Add(new Vector3(Mathf.Sin(g) * e.y, -e.x, Mathf.Cos(g) * e.y)); C.Add(k);
                    }
                    I.Add(s); I.Add(s + 1); I.Add(s + 2); I.Add(s); I.Add(s + 2); I.Add(s + 3);
                }
            }
            var m = new Mesh { indexFormat = IndexFormat.UInt32 }; m.vertices = P.ToArray(); m.normals = N.ToArray(); m.colors32 = C.ToArray(); m.triangles = I.ToArray(); m.SetUVs(1, P); m.SetUVs(2, N); m.RecalculateBounds(); return m;
        }
        public static Mesh Ball(float r, Color c, float glow = 0, float squash = 1)
        {
            var row = new Vector2[9]; for (int i = 0; i < 9; i++) { float a = i / 8f * Mathf.PI; row[i] = new Vector2(Mathf.Sin(a) * r, -Mathf.Cos(a) * r * squash); }
            return Lathe(row, 14, c, glow);
        }
        public static GameObject Put(Mesh m, Transform parent, Vector3 at, bool actor = true)
        {
            var g = new GameObject(m.name); g.transform.SetParent(parent, false); g.transform.localPosition = at;
            g.AddComponent<MeshFilter>().sharedMesh = m; g.AddComponent<MeshRenderer>().sharedMaterial = actor ? Mats.Actor : Mats.World; return g;
        }
    }
}
