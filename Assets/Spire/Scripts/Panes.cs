// The windows of the city that let one look in (Owen, 30 December: as if one saw into the shop, but not the real shop, so that it costs next to nothing).
// SpirePanes/s<number>.bytes holds the glass of one building and small pictures of its rooms (panes/bake.py, made anew whenever a room changes). A building is read beside the game when somebody comes near, and is let go when he is gone.
using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.Rendering;

namespace SpireTest
{
    public class Panes : MonoBehaviour
    {
        const float Near = 46, Gone = 70, Seen = 40;
        class Set { public int n, w; public float[] v; public byte[] col; }
        class House { public int i; public Vector3 at; public ResourceRequest ask; public Task<Set[]> read; public GameObject g; public readonly List<UnityEngine.Object> made = new List<UnityEngine.Object>(); public bool none; }
        readonly List<House> all = new List<House>(); Shader shader; int turn; Transform eye;

        public static void Build(Transform parent, IEnumerable<KeyValuePair<int, Vector3>> doors)
        {
            var s = Resources.Load<Shader>("SpireShaders/SpireWindow"); var l = Resources.Load<TextAsset>("SpirePanes/list"); if (!s || !s.isSupported || !l || !SystemInfo.supports2DArrayTextures || !SystemInfo.SupportsTextureFormat(TextureFormat.DXT1)) return; // then the windows stay as they were
            var have = new HashSet<int>(); foreach (var q in l.text.Split(',')) { int k; if (int.TryParse(q.Trim(), out k)) have.Add(k); } var g = new GameObject("Windows one looks into"); g.transform.SetParent(parent, false); var p = g.AddComponent<Panes>(); p.shader = s; foreach (var d in doors) if (have.Contains(d.Key)) p.all.Add(new House { i = d.Key, at = d.Value });
        }
        void Update()
        {
            if (all.Count == 0) return; if (!eye) { var c = Camera.main; if (!c) return; eye = c.transform; } var h = all[turn = (turn + 1) % all.Count]; var v = eye.position - h.at; float d = Mathf.Sqrt(v.x * v.x + v.z * v.z);
            if (h.g) { bool on = d < Seen; if (h.g.activeSelf != on) h.g.SetActive(on); if (d > Gone) Drop(h); return; }
            if (h.none) return; if (h.read != null) { if (!h.read.IsCompleted) return; var t = h.read; h.read = null; if (t.IsFaulted || t.Result == null) { h.none = true; Debug.LogWarning("Spire: the windows of building " + h.i + " could not be read. " + t.Exception); return; } if (d < Gone) Make(h, t.Result); return; }
            if (h.ask != null) { if (!h.ask.isDone) return; var a = h.ask.asset as TextAsset; h.ask = null; if (!a) { h.none = true; return; } var b = a.bytes; Resources.UnloadAsset(a); h.read = Task.Run(() => Read(b)); return; }
            if (d < Near) h.ask = Resources.LoadAsync<TextAsset>("SpirePanes/s" + h.i);
        }
        static Set[] Read(byte[] z)
        {
            byte[] b; using (var o = new MemoryStream(z.Length * 2)) { using (var g = new GZipStream(new MemoryStream(z), CompressionMode.Decompress)) g.CopyTo(o); b = o.ToArray(); }
            int at = 0; Func<int> N = () => { int v = BitConverter.ToInt32(b, at); at += 4; return v; }; if (N() != 4) return null; var r = new Set[N()];
            for (int k = 0; k < r.Length; k++) { var s = r[k] = new Set { n = N(), w = N() }; s.v = new float[N() * 15]; s.col = new byte[N()]; Buffer.BlockCopy(b, at, s.v, 0, s.v.Length * 4); at += s.v.Length * 4; Buffer.BlockCopy(b, at, s.col, 0, s.col.Length); at += s.col.Length; } return r;
        }
        // every picture with all its smaller ones (down to 4 points), one after the other
        static Texture2DArray Pictures(byte[] b, int w, int n, TextureFormat f, string name)
        {
            int levels = 0; for (int s = w; s >= 4; s /= 2) levels++; var t = new Texture2DArray(w, w, n, f, levels, true) { name = name, wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Trilinear }; int at = 0; for (int i = 0; i < n; i++) for (int l = 0, s = w; l < levels; l++, s /= 2) { t.SetPixelData(b, l, i, at); at += s / 4 * (s / 4) * 8; } t.Apply(false, true); return t;
        }
        static readonly VertexAttributeDescriptor[] Row = { new VertexAttributeDescriptor(VertexAttribute.Position, VertexAttributeFormat.Float32, 3), new VertexAttributeDescriptor(VertexAttribute.TexCoord0, VertexAttributeFormat.Float32, 3), new VertexAttributeDescriptor(VertexAttribute.TexCoord1, VertexAttributeFormat.Float32, 3), new VertexAttributeDescriptor(VertexAttribute.TexCoord2, VertexAttributeFormat.Float32, 3), new VertexAttributeDescriptor(VertexAttribute.TexCoord3, VertexAttributeFormat.Float32, 3) };
        void Make(House h, Set[] S)
        {
            h.g = new GameObject("Windows " + h.i); h.g.transform.SetParent(transform, false); foreach (var s in S)
            {
                int n = s.v.Length / 15; var m = new Mesh { name = "Glass " + h.i, indexFormat = n > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16 }; m.SetVertexBufferParams(n, Row); m.SetVertexBufferData(s.v, 0, 0, s.v.Length, 0, MeshUpdateFlags.DontRecalculateBounds | MeshUpdateFlags.DontValidateIndices); var I = new int[n]; for (int i = 0; i < n; i++) I[i] = i; m.SetIndices(I, MeshTopology.Triangles, 0, false); /* how far it reaches is said here: otherwise Unity takes it for a point in the middle of the city and leaves it out whenever that is not on the screen (Owen, 30 December: plain windows from close by) */ var B = new Bounds(new Vector3(s.v[0], s.v[1], s.v[2]), Vector3.zero); for (int i = 1; i < n; i++) B.Encapsulate(new Vector3(s.v[i * 15], s.v[i * 15 + 1], s.v[i * 15 + 2])); B.Expand(.2f); m.bounds = B; m.UploadMeshData(true);
                var c = Pictures(s.col, s.w, s.n, TextureFormat.DXT1, "Rooms " + h.i); var mat = new Material(shader) { name = "Window " + h.i }; mat.SetTexture("_Col", c); mat.SetFloat("_Size", s.w);
                var g = new GameObject("Glass"); g.transform.SetParent(h.g.transform, false); g.AddComponent<MeshFilter>().sharedMesh = m; var r = g.AddComponent<MeshRenderer>(); r.sharedMaterial = mat; r.localBounds = B; r.shadowCastingMode = ShadowCastingMode.Off; r.receiveShadows = false; r.lightProbeUsage = LightProbeUsage.Off; r.reflectionProbeUsage = ReflectionProbeUsage.Off; h.made.Add(m); h.made.Add(c); h.made.Add(mat);
            }
        }
        void Drop(House h) { if (h.g) Destroy(h.g); h.g = null; foreach (var o in h.made) if (o) Destroy(o); h.made.Clear(); }
        void OnDestroy() { foreach (var h in all) Drop(h); }
    }
}
