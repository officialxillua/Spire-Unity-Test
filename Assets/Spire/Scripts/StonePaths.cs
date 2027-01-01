// Small paths of flat stones from the doors to the street (Owen, 30 December): over the lawns of the town and over the yards of the villages, like the stones that lay before the tavern already.
//   StonePaths.On        false takes all of it away: the stones, the bald places in the grass and the rock set aside. Set Wanted to false below and start the game
//   StonePaths.Build     lays the stones, one mesh for each part of the land, out of sight beyond Far. Called by Isle.Make when the land is there
//   StonePaths.Hit       does a stone lie here: no grass and no flowers there (Grass.cs, Plants.cs, Isle.GrowPatch, Isle.GrowBed)
//   StonePaths.Aside     the hand-put rock that stood half before a door of the town, moved 1.6 m towards the square. The rock before the arena stays
// Resources/SpirePaths/paths.bytes, made by ready/rowan/3/tools/stones.py: every stone with its corners and its colour, so all players see the same. Nothing here is a wall and nobody walks higher: the stones are 3 cm thick.
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace SpireTest
{
    public class StonePaths : MonoBehaviour
    {
        const bool Wanted = true; const float Far = 90, Thick = .030f, Deep = .04f;
        struct Stone { public Vector2[] p; public float[] tip; public float y; public Color32 c; public Vector2 mid; public float r; }
        class Part { public bool land; public Stone[] all; }
        static List<Part> parts; static bool read; static readonly Dictionary<long, List<Vector3>> net = new Dictionary<long, List<Vector3>>();
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void Again() { read = false; parts = null; net.Clear(); }
        public static bool On { get { if (!read) Read(); return parts != null; } }

        static void Read()
        {
            read = true; parts = null; net.Clear(); if (!Wanted) return; var t = Resources.Load<TextAsset>("SpirePaths/paths"); if (!t) { Debug.LogWarning("Spire: SpirePaths/paths is missing, so there are no stone paths"); return; }
            try { parts = Take(t.bytes); } catch (Exception e) { Debug.LogError("Spire: the stone paths could not be read (" + e.Message + ")"); net.Clear(); } Resources.UnloadAsset(t);
        }
        static List<Part> Take(byte[] d)
        {
            if (d.Length < 8 || d[0] != 'P' || d[1] != 'T' || d[2] != 'H' || d[3] != '1') throw new Exception("another version"); var L = new List<Part>(); int o = 8;
            for (int n = BitConverter.ToInt32(d, 4); n > 0; n--)
            {
                float x = BitConverter.ToSingle(d, o), z = BitConverter.ToSingle(d, o + 4); var q = new Part { land = d[o + 8] == 1, all = new Stone[BitConverter.ToInt32(d, o + 9)] }; o += 13;
                for (int i = 0; i < q.all.Length; i++)
                {
                    int k = d[o]; var s = new Stone { p = new Vector2[k], tip = new float[k], c = new Color32(d[o + 1], d[o + 2], d[o + 3], 0), y = BitConverter.ToInt16(d, o + 4) * .001f }; o += 6;
                    for (int j = 0; j < k; j++, o += 5) { s.p[j] = new Vector2(x + BitConverter.ToInt16(d, o) * .002f, z + BitConverter.ToInt16(d, o + 2) * .002f); s.tip[j] = (sbyte)d[o + 4] * .001f; s.mid += s.p[j]; }
                    s.mid /= k; foreach (var p in s.p) s.r += (p - s.mid).magnitude / k; q.all[i] = s; long c = Cell(Mathf.FloorToInt(s.mid.x), Mathf.FloorToInt(s.mid.y)); List<Vector3> l; if (!net.TryGetValue(c, out l)) net[c] = l = new List<Vector3>(); l.Add(new Vector3(s.mid.x, s.mid.y, s.r));
                }
                L.Add(q);
            }
            return L;
        }
        static long Cell(int x, int z) { return ((long)x << 32) ^ (uint)z; }
        /// does a stone lie within r (up to half a metre) of this place
        public static bool Hit(float x, float z, float r)
        {
            if (!On) return false; int a = Mathf.FloorToInt(x), b = Mathf.FloorToInt(z); List<Vector3> l;
            for (int j = b - 1; j <= b + 1; j++) for (int i = a - 1; i <= a + 1; i++) if (net.TryGetValue(Cell(i, j), out l)) foreach (var s in l) { float dx = s.x - x, dz = s.y - z, w = s.z + r; if (dx * dx + dz * dz < w * w) return true; } return false;
        }
        /// things of the Builder as they were read from its file
        public static void Aside(List<BuiltD> all) { if (On) foreach (var b in all) if (b.k == "crag5" && Mathf.Abs(b.x + 22.898f) < .05f && Mathf.Abs(b.z + 16.320f) < .05f) { b.x = -21.55f; b.z = -15.45f; } }

        // ---- the stones ----
        class Patch { public Renderer r; public Bounds box; } readonly List<Patch> laid = new List<Patch>(); readonly List<UnityEngine.Object> made = new List<UnityEngine.Object>(); int wait;
        static readonly VertexAttributeDescriptor[] Lay = { new VertexAttributeDescriptor(VertexAttribute.Position, VertexAttributeFormat.Float32, 3), new VertexAttributeDescriptor(VertexAttribute.Normal, VertexAttributeFormat.SNorm8, 4), new VertexAttributeDescriptor(VertexAttribute.Color, VertexAttributeFormat.UNorm8, 4) };
        public static void Build(Transform up)
        {
            if (!On) return; var h = Resources.Load<Shader>("SpireShaders/SpireIsle"); if (!h || !h.isSupported) return; var g = new GameObject("Stone paths"); g.transform.SetParent(up, false); var me = g.AddComponent<StonePaths>(); var m = new Material(h) { name = "Stone paths" }; m.SetFloat("_World", 1); m.SetFloat("_Line", 0); me.made.Add(m);
            foreach (var q in parts) { byte[] v; ushort[] t; Shape(q, out v, out t); var mesh = new Mesh { name = "Stone path" }; me.made.Add(mesh); mesh.SetVertexBufferParams(v.Length / 20, Lay); mesh.SetVertexBufferData(v, 0, 0, v.Length); mesh.SetIndexBufferParams(t.Length, IndexFormat.UInt16); mesh.SetIndexBufferData(t, 0, 0, t.Length); mesh.subMeshCount = 1; mesh.SetSubMesh(0, new SubMeshDescriptor(0, t.Length)); mesh.RecalculateBounds(); mesh.UploadMeshData(true);
                var p = new GameObject("Stones"); p.transform.SetParent(g.transform, false); p.AddComponent<MeshFilter>().sharedMesh = mesh; var r = p.AddComponent<MeshRenderer>(); r.sharedMaterial = m; r.shadowCastingMode = ShadowCastingMode.Off; me.laid.Add(new Patch { r = r, box = r.bounds }); }
        }
        // the top of each stone, a little smaller than its foot, and its slanting edge. On the land every corner follows the ground
        static void Shape(Part q, out byte[] v, out ushort[] t)
        {
            int nv = 0, nt = 0; foreach (var s in q.all) { nv += s.p.Length * 3; nt += (s.p.Length - 2) * 3 + s.p.Length * 6; } v = new byte[nv * 20]; t = new ushort[nt]; int a = 0, b = 0; var f = new float[3];
            foreach (var s in q.all)
            {
                int k = s.p.Length, from = a / 20; var top = new Vector3[k]; var low = new Vector3[k]; for (int i = 0; i < k; i++) { var p = s.p[i]; float y = q.land ? Isle.Ground(p.x, p.y) : s.y; var u = s.mid + (p - s.mid) * .93f; top[i] = new Vector3(u.x, y + Thick + s.tip[i], u.y); low[i] = new Vector3(p.x, y - Deep, p.y); }
                for (int i = 0; i < k; i++) Put(v, ref a, f, top[i], Vector3.up, s.c); for (int i = 0; i < k; i++) { var o = s.p[i] - s.mid; var n = new Vector3(o.x, 0, o.y).normalized * .8f + Vector3.up * .6f; Put(v, ref a, f, low[i], n, s.c); Put(v, ref a, f, top[i], n, s.c); }
                for (int i = 1; i + 1 < k; i++) { t[b++] = (ushort)from; t[b++] = (ushort)(from + i); t[b++] = (ushort)(from + i + 1); }
                for (int i = 0; i < k; i++) { int c = from + k + i * 2, d = from + k + (i + 1) % k * 2; t[b++] = (ushort)c; t[b++] = (ushort)d; t[b++] = (ushort)(c + 1); t[b++] = (ushort)(c + 1); t[b++] = (ushort)d; t[b++] = (ushort)(d + 1); }
            }
        }
        // the fourth number of the direction stays 0: the shader tells the stuff by the colour, as it does for the paving of the city
        static void Put(byte[] v, ref int o, float[] f, Vector3 p, Vector3 n, Color32 c) { f[0] = p.x; f[1] = p.y; f[2] = p.z; Buffer.BlockCopy(f, 0, v, o, 12); v[o + 12] = (byte)(sbyte)Mathf.RoundToInt(n.x * 127); v[o + 13] = (byte)(sbyte)Mathf.RoundToInt(n.y * 127); v[o + 14] = (byte)(sbyte)Mathf.RoundToInt(n.z * 127); v[o + 16] = c.r; v[o + 17] = c.g; v[o + 18] = c.b; o += 20; }
        void Update() { if (--wait > 0) return; wait = 12; var c = Camera.main; if (!c) return; var e = c.transform.position; foreach (var p in laid) { bool on = p.box.SqrDistance(e) < Far * Far; if (p.r && p.r.enabled != on) p.r.enabled = on; } }
        void OnDestroy() { foreach (var o in made) if (o) Destroy(o); }
    }
}
