// What was made by hand in Blender for building the map with: ten pieces of houses that fit together, ten things to build outdoors with, ten trees, ten bushes, ten flowers (Resources/SpireKit).
// Here they join the kit of the island, so that what is built with them stands in the game too. The tool that puts them down is Builder.cs, in the Unity editor alone.
// Names: "h:Timber wall" a piece, "t:20" to "t:29" the trees, "p:48" to "p:57" the bushes, "p:58" to "p:67" the flowers.
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace SpireTest
{
    public partial class Isle
    {
        [Serializable] public class KitWords { public string[] assets = new string[0], trees = new string[0], bushes = new string[0], flowers = new string[0], pieces = new string[0]; public int[] petals = new int[0]; }
        public const int OldTrees = 20, OldPlants = 48, Bushes = 10; public static KitWords Words = new KitWords(); public static readonly HashSet<string> House = new HashSet<string>();
        static byte[] KitFile(string n) { var t = Resources.Load<TextAsset>("SpireKit/" + n); if (!t) return null; var b = t.bytes; Resources.UnloadAsset(t); return b; }
        void HandMade()
        {
            try { var w = Resources.Load<TextAsset>("SpireKit/names"); if (w) Words = JsonUtility.FromJson<KitWords>(w.text); House.Clear(); Pieces("handkit", true); Pieces("handkit2", false); NewTrees(); NewPlants(); }
            catch (Exception e) { Debug.LogError("Spire: the hand made kit could not be read (" + e.Message + ")"); }
        }
        void Pieces(string file, bool house)
        {
            var d = KitFile(file); if (d == null) return; var hands = new Material(Mats.Get("SpireHand")) { name = "Hand kit" }; made.Add(hands); hands.SetTexture("_MainTex", KitPic(file + "_c", true)); hands.SetTexture("_Surf", KitPic(file + "_m", false)); int n = BitConverter.ToInt32(d, 0), o = 4;
            for (int i = 0; i < n; i++)
            {
                int l = d[o]; string name = "h:" + System.Text.Encoding.ASCII.GetString(d, o + 1, l); o += 1 + l; int g = BitConverter.ToInt32(d, o); o += 4; var M = new Mesh[g]; for (int j = 0; j < g; j++)
                {
                    int nv = BitConverter.ToInt32(d, o), ni = BitConverter.ToInt32(d, o + 4); o += 8; var P = new Vector3[nv]; var N = new Vector3[nv]; var U = new Vector2[nv]; for (int k = 0; k < nv; k++, o += 24) { P[k] = new Vector3(BitConverter.ToSingle(d, o), BitConverter.ToSingle(d, o + 4), BitConverter.ToSingle(d, o + 8)); N[k] = new Vector3((sbyte)d[o + 12], (sbyte)d[o + 13], (sbyte)d[o + 14]).normalized; U[k] = new Vector2(BitConverter.ToSingle(d, o + 16), BitConverter.ToSingle(d, o + 20)); }
                    var I = new int[ni]; Buffer.BlockCopy(d, o, I, 0, ni * 4); o += ni * 4; var m = M[j] = new Mesh { name = name }; m.vertices = P; m.normals = N; m.uv = U; m.triangles = I; m.RecalculateBounds(); made.Add(m);
                }
                if (house) House.Add(name); kit[name] = new Kit { n = name, m = M, foot = new Vector4[g], mat = hands }; for (int j = 0; j < g; j++) kit[name].foot[j] = new Vector4(0, 0, 0, 1);
            }
        }
        Texture2D KitPic(string n, bool colour)
        {
            var a = KitFile(n); if (a == null) return Texture2D.whiteTexture; if (colour) { var t = Kept.Pic("kit_" + n, a); t.name = n; t.wrapMode = TextureWrapMode.Clamp; t.anisoLevel = 8; return t; }
            var p = new Texture2D(2, 2, TextureFormat.RGBA32, false, true); p.LoadImage(a); var c = p.GetPixels32(); var d = new byte[c.Length]; for (int i = 0; i < d.Length; i++) d[i] = c[i].r; var q = new Texture2D(p.width, p.height, TextureFormat.R8, false, true) { name = n, filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp }; q.LoadRawTextureData(d); q.Apply(false, true); Destroy(p); made.Add(q); return q;
        }
        // the full grade as Trees.cs reads it (with two numbers more), the other two like those of the old trees
        void NewTrees()
        {
            var a = KitFile("trees2"); var b = KitFile("treelods2"); if (a == null || b == null || !bark) return; int n = BitConverter.ToInt32(a, 4), o = 8, q = 8; Array.Resize(ref shape, OldTrees + n);
            for (int i = 0; i < n; i++) { var m = shape[OldTrees + i] = new Mesh[3]; m[0] = FullTree(a, ref o); m[0].name = "Tree " + (OldTrees + i + 1); for (int l = 1; l < 3; l++) m[l] = TreeMesh(b, ref q); foreach (var x in m) { var w = x.bounds; w.Expand(.12f); x.bounds = w; } }
        }
        Mesh FullTree(byte[] d, ref int o) { int s = o; var c = new byte[12]; Buffer.BlockCopy(d, s, c, 0, 12); int nv = BitConverter.ToInt32(d, s), nb = BitConverter.ToInt32(d, s + 4), nl = BitConverter.ToInt32(d, s + 8), size = nv * 28 + (nb + nl) * 4; var e = new byte[12 + size]; Buffer.BlockCopy(c, 0, e, 0, 12); Buffer.BlockCopy(d, s + 20, e, 12, size); o = s + 20 + size; int z = 0; return TreeMesh(e, ref z); }
        void NewPlants()
        {
            var d = KitFile("plants2"); if (d == null || herbs == null) return; Herb like = null; foreach (var h in herbs) if (h != null && h.k.a && h.k.b) { like = h; break; } if (like == null) return; int n = BitConverter.ToInt32(d, 4), o = 8, first = herbs.Length; Array.Resize(ref herbs, OldPlants + n); for (int i = first; i < OldPlants; i++) herbs[i] = null;
            for (int i = 0; i < n; i++)
            {
                int l = d[o]; string name = System.Text.Encoding.ASCII.GetString(d, o + 1, l); o += 1 + l; int nv = BitConverter.ToInt32(d, o), ni = BitConverter.ToInt32(d, o + 4), nl = BitConverter.ToInt32(d, o + 8); o += 12; var P = new Vector3[nv]; var N = new Vector3[nv]; var U = new Vector2[nv]; var C = new Color32[nv];
                for (int k = 0; k < nv; k++, o += 28) { P[k] = new Vector3(BitConverter.ToSingle(d, o), BitConverter.ToSingle(d, o + 4), BitConverter.ToSingle(d, o + 8)); N[k] = new Vector3((sbyte)d[o + 12], (sbyte)d[o + 13], (sbyte)d[o + 14]).normalized; U[k] = new Vector2(BitConverter.ToSingle(d, o + 16), BitConverter.ToSingle(d, o + 20)); C[k] = new Color32(d[o + 24], d[o + 25], d[o + 26], d[o + 27]); }
                int[] I = new int[ni], Lf = new int[nl]; Buffer.BlockCopy(d, o, I, 0, ni * 4); o += ni * 4; Buffer.BlockCopy(d, o, Lf, 0, nl * 4); o += nl * 4;
                // the petals take their colours here, as Plants.cs does it for the others
                var leafy = new bool[nv]; foreach (int k in Lf) leafy[k] = true; var hex = Plants.Petals[Mathf.Clamp(i < Words.petals.Length ? Words.petals[i] : i % 7, 0, Plants.Petals.Length - 1)]; var pc = new Color[3]; for (int k = 0; k < 3; k++) ColorUtility.TryParseHtmlString(hex[k], out pc[k]); for (int k = 0; k < nv; k++) { int f = leafy[k] ? 0 : (int)(U[k].y + .5f); if (f > 0 && f < 4) { var w = pc[f - 1]; C[k] = new Color32((byte)(C[k].r * w.r), (byte)(C[k].g * w.g), (byte)(C[k].b * w.b), C[k].a); } }
                var m = new Mesh { name = name }; m.vertices = P; m.normals = N; m.uv = U; m.colors32 = C; m.subMeshCount = 2; m.SetTriangles(I, 0); m.SetTriangles(Lf, 1); m.RecalculateBounds(); var b = m.bounds; b.Expand(.2f); m.bounds = b; made.Add(m);
                herbs[OldPlants + i] = new Herb { k = new Kind { mesh = m, a = like.k.a, b = like.k.b, shade = i < Bushes ? ShadowCastingMode.On : ShadowCastingMode.Off }, size = 1 };
            }
        }
        public static bool IsHand(string k) { return k.StartsWith("h:"); }
    }
}
