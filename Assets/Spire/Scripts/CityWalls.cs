// The new walls of the city (31 December): 188 bays of carved stone, brick and gold, 22 towers and the great front gate, in place of the old ring, the old gate house and the wall round the palace.
//   Set Wanted to false below and the old walls are back: no file of the city was changed (the palace reads its own old "made" again).
//   Called by Camps.cs: Solids, Level, Woods while the island is laid out, Build when city and palace stand. Palace.cs asks On, to leave its own wall out.
// Resources/SpireWalls: walls (pieces, where they stand, what one bumps into, which corners of the old models go out), run, tower, gate 0 to 2 (_c colours, _g gold, light and open air, _n directions), palace_made (what was built by hand at the palace, without its wall).
using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace SpireTest
{
    public class CityWalls : MonoBehaviour
    {
        const bool Wanted = true; const string Dir = "SpireWalls/"; const float Foot = -.13f; /* the land lies a little lower along the palace */ static bool read, on; static byte[] data; static int solidAt; static float[] round;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void Again() { read = on = false; data = null; round = null; }
        public static byte[] File(string n) { var t = Resources.Load<TextAsset>(Dir + n); if (!t) throw new Exception("Spire: " + Dir + n + " is missing"); var b = t.bytes; Resources.UnloadAsset(t); return b; }
        public static bool On { get { if (!read) Read(); return on; } }
        static void Read()
        {
            read = true; on = false; if (!Wanted) return; try
            {
                var h = Resources.Load<Shader>("SpireShaders/SpireWall"); if (!h || !h.isSupported) throw new Exception("the shader SpireWall does not run here"); foreach (var n in new[] { "run", "tower", "gate" }) for (int g = 0; g < 3; g++) foreach (var k in new[] { "_c", "_g", "_n" }) if (!Resources.Load<TextAsset>(Dir + n + g + k)) throw new Exception(n + g + k + " is missing"); if (!Resources.Load<TextAsset>(Dir + "palace_made")) throw new Exception("palace_made is missing");
                data = File("walls"); int o = 0; int kinds = I(ref o); for (int k = 0; k < kinds; k++) { Word(ref o); int c = I(ref o); for (int g = 0; g < c; g++) Skip(ref o, 24); } int put = I(ref o); o += put * 20; int segs = I(ref o); for (int i = 0; i < segs; i++) { o += 8; Skip(ref o, 24); } Skip(ref o, 20); int s = I(ref o); round = new float[s * 3]; Buffer.BlockCopy(data, o, round, 0, s * 12); solidAt = o + s * 12; on = true;
            }
            catch (Exception e) { Debug.LogError("Spire: the old walls stay. " + e.Message); }
        }
        static int I(ref int o) { o += 4; return BitConverter.ToInt32(data, o - 4); }
        static float F(ref int o) { o += 4; return BitConverter.ToSingle(data, o - 4); }
        static string Word(ref int o) { int l = data[o]; var s = System.Text.Encoding.ASCII.GetString(data, o + 1, l); o += 1 + l; return s; }
        static void Skip(ref int o, int st) { int nv = I(ref o), ni = I(ref o); o += nv * st + ni * 4; }
        // metres to the nearest wall or tower, less than 0 inside it
        static float Near(float x, float z) { float b = 1e9f; if (Mathf.Abs(x) > 100 || z < -100 || z > 300) return b; for (int i = 0; i < round.Length; i += 3) { float a = x - round[i], c = z - round[i + 1]; b = Mathf.Min(b, Mathf.Sqrt(a * a + c * c) - round[i + 2]); } return b; }

        // ---- the land round them ----
        public static void Solids(ref float[] solid)
        {
            if (!On) return; var L = new List<float>(solid.Length + round.Length * 2); for (int i = 0; i + 3 < solid.Length; i += 4) if (solid[i + 2] > 3 || Near(solid[i], solid[i + 1]) > 1.2f) for (int k = 0; k < 4; k++) L.Add(solid[i + k]);
            for (int i = 0; i < round.Length; i += 3) { L.Add(round[i]); L.Add(round[i + 1]); L.Add(round[i + 2]); L.Add(20); } solid = L.ToArray();
        }
        public static void Level(byte[] bare, int w, int h, float X0, float Z0, float S)
        {
            if (!On) return; for (int j = Mathf.Max(0, (int)((-90 - Z0) / S)); j < h && Z0 + j * S < 285; j++) for (int i = Mathf.Max(0, (int)((-95 - X0) / S)); i < w && X0 + i * S < 95; i++) { float d = Near(X0 + i * S, Z0 + j * S); if (d < 3.5f) bare[j * w + i] |= 1; if (d < .4f) bare[j * w + i] |= 2; }
        }
        public static byte[] Woods(byte[] d)
        {
            if (!On) return d; int n = BitConverter.ToInt32(d, 0), k = 4, c = 0; var r = new byte[d.Length]; for (int i = 0, o = 4; i < n; i++, o += 32) { if (Near(BitConverter.ToSingle(d, o), BitConverter.ToSingle(d, o + 8)) < 3) continue; Buffer.BlockCopy(d, o, r, k, 32); k += 32; c++; } Array.Resize(ref r, k); Buffer.BlockCopy(BitConverter.GetBytes(c), 0, r, 0, 4); return r;
        }

        // ---- building ----
        class Part { public MeshFilter f, shade; public MeshRenderer r, shader; public Mesh[] m; public Material[] a; public Bounds box; public int now = -9; public int stretch = -1; public float one, two; }
        class Stretch { public MeshRenderer r, shader; public Bounds box; public bool far; }
        readonly List<UnityEngine.Object> made = new List<UnityEngine.Object>(); readonly List<Part> parts = new List<Part>(); readonly List<Stretch> lines = new List<Stretch>(); readonly Dictionary<string, Material[]> paint = new Dictionary<string, Material[]>(); bool fine, rays, looked; Vector3 last;
        static readonly VertexAttributeDescriptor At = new VertexAttributeDescriptor(VertexAttribute.Position, VertexAttributeFormat.Float32, 3), Way = new VertexAttributeDescriptor(VertexAttribute.Normal, VertexAttributeFormat.SNorm8, 4);
        static readonly VertexAttributeDescriptor[] Lay = { At, Way, new VertexAttributeDescriptor(VertexAttribute.Tangent, VertexAttributeFormat.SNorm8, 4), new VertexAttributeDescriptor(VertexAttribute.TexCoord0, VertexAttributeFormat.UNorm16, 2) }, LayCol = { At, Way, new VertexAttributeDescriptor(VertexAttribute.Color, VertexAttributeFormat.UNorm8, 4) };
        public static void Build(Transform up, Transform city)
        {
            if (!On) return; var w = System.Diagnostics.Stopwatch.StartNew(); var g = new GameObject("City walls"); g.transform.SetParent(up, false); var me = g.AddComponent<CityWalls>();
            // first all that can fail, then the old ones go
            try { me.Raise(); } catch (Exception e) { Debug.LogError("Spire: the new walls could not be built, the old ones stay"); Debug.LogException(e); Destroy(g); return; }
            int n = me.Clear(up, city); Debug.Log("Spire: the new walls stand, " + w.ElapsedMilliseconds + " ms, " + me.parts.Count + " pieces, " + n + " triangles of the old ones put away"); data = null;
        }
        Mesh Shape(string name, ref int o, VertexAttributeDescriptor[] lay, int st)
        {
            int nv = I(ref o), ni = I(ref o); var m = new Mesh { name = name, indexFormat = nv > 65535 ? IndexFormat.UInt32 : IndexFormat.UInt16 }; made.Add(m); m.SetVertexBufferParams(nv, lay); m.SetVertexBufferData(data, o, 0, nv * st, 0, MeshUpdateFlags.DontRecalculateBounds); o += nv * st; var J = new int[ni]; Buffer.BlockCopy(data, o, J, 0, ni * 4); o += ni * 4; m.SetTriangles(J, 0, false); m.RecalculateBounds(); m.UploadMeshData(true); return m;
        }
        Texture2D Pic(string n) { var t = Kept.Pic("wall_" + n, File(n)); t.name = "Wall " + n; t.wrapMode = TextureWrapMode.Clamp; t.filterMode = FilterMode.Trilinear; t.anisoLevel = 8; made.Add(t); return t; }
        Material Paint(string n, int g, bool pics) { var a = new Material(Resources.Load<Shader>("SpireShaders/SpireWall")) { name = "Wall " + n + g }; made.Add(a); a.SetFloat("_World", 1); a.SetFloat("_Line", 0); a.SetFloat("_Cut", 0); a.SetFloat("_Hand", 0); if (pics) { a.SetTexture("_Pic", Pic(n + g + "_c")); a.SetTexture("_Gold", Pic(n + g + "_g")); a.SetTexture("_Nrm", Pic(n + g + "_n")); } return a; }
        MeshRenderer Show(string n, Transform up, Mesh m, Material a, ShadowCastingMode s, out MeshFilter f) { var g = new GameObject(n); g.transform.SetParent(up, false); f = g.AddComponent<MeshFilter>(); f.sharedMesh = m; var r = g.AddComponent<MeshRenderer>(); r.sharedMaterial = a; r.shadowCastingMode = s; return r; }
        void Raise()
        {
            int o = 0, kinds = I(ref o); var shapes = new Mesh[kinds][]; var name = new string[kinds]; foreach (var n in new[] { "run", "tower", "gate" }) paint[n] = new[] { Paint(n, 0, false), Paint(n, 1, true), Paint(n, 2, true) };
            for (int k = 0; k < kinds; k++) { name[k] = Word(ref o); shapes[k] = new Mesh[I(ref o)]; for (int g = 0; g < shapes[k].Length; g++) shapes[k][g] = Shape("Wall " + name[k] + k + " " + g, ref o, Lay, 24); }
            int put = I(ref o); for (int i = 0; i < put; i++)
            {
                int k = I(ref o); float x = F(ref o), z = F(ref o), yaw = F(ref o), wide = F(ref o); MeshFilter f; var r = Show(name[k], transform, shapes[k][1], paint[name[k]][1], ShadowCastingMode.Off, out f); r.transform.localPosition = new Vector3(x, name[k] == "gate" ? 0 : Foot, z); r.transform.localRotation = Quaternion.Euler(0, yaw, 0); r.transform.localScale = new Vector3(wide, 1, 1);
                var p = new Part { f = f, r = r, m = shapes[k], a = paint[name[k]], box = r.bounds, one = name[k] == "run" ? 11 : name[k] == "tower" ? 15 : 24, two = name[k] == "run" ? 62 : name[k] == "tower" ? 80 : 130 }; if (name[k] != "run") { p.shader = Show("shadow", r.transform, shapes[k][1], paint[name[k]][1], ShadowCastingMode.ShadowsOnly, out p.shade); } parts.Add(p);
            }
            int segs = I(ref o); for (int s = 0; s < segs; s++) { int from = I(ref o), n = I(ref o); var m = Shape("Wall stretch " + s, ref o, Lay, 24); MeshFilter f; var l = new Stretch { r = Show("stretch", transform, m, paint["run"][2], ShadowCastingMode.Off, out f), shader = Show("stretch shadow", transform, m, paint["run"][2], ShadowCastingMode.ShadowsOnly, out f) }; l.r.transform.localPosition = l.shader.transform.localPosition = new Vector3(0, Foot, 0); l.box = l.r.bounds; for (int i = from; i < from + n; i++) parts[i].stretch = s; lines.Add(l); }
            { var a = new Material(Resources.Load<Shader>("SpireShaders/SpireIsle")) { name = "Walls, by hand" }; made.Add(a); a.SetFloat("_World", 1); a.SetFloat("_Line", 0); MeshFilter f; Show("by hand", transform, Shape("Walls by hand", ref o, LayCol, 20), a, ShadowCastingMode.On, out f); }
            StartCoroutine(Finest()); LateUpdate();
        }
        // the largest pictures come a little later, one after the other; until then the middle ones do
        IEnumerator Finest() { yield return null; foreach (var n in new[] { "run", "gate", "tower" }) { var a = paint[n][0]; foreach (var k in new[] { "_c", "_g", "_n" }) { var q = Resources.LoadAsync<TextAsset>(Dir + n + "0" + k); while (!q.isDone) yield return null; var t = Pic(n + "0" + k); a.SetTexture(k == "_c" ? "_Pic" : k == "_g" ? "_Gold" : "_Nrm", t); yield return null; } } fine = true; looked = false; }
        void OnEnable() { if (parts.Count > 0 && !fine) StartCoroutine(Finest()); }
        void LateUpdate()
        {
            bool ray = Rays.Busy; if (ray != rays) { rays = ray; looked = false; foreach (var l in lines) l.shader.enabled = !ray; foreach (var p in parts) { p.r.shadowCastingMode = ray ? ShadowCastingMode.On : ShadowCastingMode.Off; if (p.shader) p.shader.enabled = !ray; } foreach (var l in lines) l.r.shadowCastingMode = ray ? ShadowCastingMode.On : ShadowCastingMode.Off; }
            var c = Camera.main; if (!c) return; var eye = c.transform.position; if (looked && (eye - last).sqrMagnitude < .04f) return; looked = true; last = eye;
            foreach (var l in lines) { float d = Mathf.Sqrt(l.box.SqrDistance(eye)); l.far = d > (l.far ? 62 : 68); l.r.enabled = l.far; }
            foreach (var p in parts)
            {
                float d = Mathf.Sqrt(p.box.SqrDistance(eye)); int g = p.stretch >= 0 && lines[p.stretch].far ? -1 : d < p.one * (p.now == 0 ? 1.12f : 1) && fine ? 0 : p.stretch >= 0 || d < p.two * (p.now == 1 ? 1.08f : 1) ? 1 : 2; if (g == p.now) continue; p.now = g; p.r.enabled = g >= 0; if (g < 0) continue; p.f.sharedMesh = p.m[g]; p.r.sharedMaterial = p.a[g]; if (p.shade) p.shade.sharedMesh = p.m[Mathf.Min(2, Mathf.Max(1, g))];
            }
        }

        // ---- the old ones go ----
        int Clear(Transform up, Transform city)
        {
            int all = 0, o = solidAt, n = I(ref o); var by = new Dictionary<string, KeyValuePair<int, int[]>>(); for (int i = 0; i < n; i++) { string k = Word(ref o); int verts = I(ref o), c = I(ref o); var q = new int[c]; Buffer.BlockCopy(data, o, q, 0, c * 4); o += c * 4; by[k] = new KeyValuePair<int, int[]>(verts, q); }
            foreach (var f in city.GetComponentsInChildren<MeshFilter>(true))
            {
                KeyValuePair<int, int[]> q; if (f.transform.IsChildOf(up) || !f.sharedMesh || !by.TryGetValue(f.name, out q)) continue; if (f.sharedMesh.vertexCount != q.Key || !f.sharedMesh.isReadable) { Debug.LogWarning("Spire: " + f.name + " has changed since the old walls were counted in it, so they stay there. SpireWalls/walls.bytes needs a new count."); continue; }
                var gone = new bool[q.Key]; for (int i = 0; i + 1 < q.Value.Length; i += 2) for (int v = q.Value[i]; v < q.Value[i] + q.Value[i + 1]; v++) gone[v] = true; var m = Instantiate(f.sharedMesh); m.name = f.sharedMesh.name; made.Add(m); var J = m.triangles; int k = 0, was = J.Length; for (int i = 0; i < J.Length; i += 3) if (!gone[J[i]] && !gone[J[i + 1]] && !gone[J[i + 2]]) { J[k] = J[i]; J[k + 1] = J[i + 1]; J[k + 2] = J[i + 2]; k += 3; } all += (was - k) / 3; if (k == 0) { f.gameObject.SetActive(false); continue; } Array.Resize(ref J, k); m.triangles = J; m.RecalculateBounds(); f.sharedMesh = m;
            }
            foreach (var f in city.GetComponentsInChildren<MeshFilter>(true)) if (!f.transform.IsChildOf(up) && f.sharedMesh && f.sharedMesh.isReadable && f.gameObject.activeSelf)
                {
                    // the bars of the old portcullis hung free in the open gate, some of them on the leaves
                    if (f.name.StartsWith("city_18")) Drop(f, p => p.z > -63.65f && p.z < -63.2f && p.y > 8.2f && Mathf.Abs(p.x) < 4.8f); else if (f.name.StartsWith("Gate leaf")) Drop(f, p => p.z > .35f && p.z < .8f && p.y > 8.2f);
                    else if (f.name.StartsWith("city_")) Backs(f);
                }
            // the backs of the old wall and the old front of the gate were set there by the island, and whatever stands where a wall runs now
            var models = up.Find("Models"); if (models) foreach (Transform t in models) { var p = t.localPosition; string k = t.name; bool old = k.StartsWith("part209") || k.StartsWith("part21") && k.Length > 6 && k[6] >= '0' && k[6] <= '4' && (k.Length == 7 || k[7] < '0' || k[7] > '9') || k.StartsWith("greatgate"); if (!old && Near(p.x, p.z) < .3f) { Debug.Log("Spire: the walls put away " + k + " at " + p); old = true; } if (old) t.gameObject.SetActive(false); }
            return all;
        }
        void Drop(MeshFilter f, Func<Vector3, bool> gone) { var P = f.sharedMesh.vertices; var J = f.sharedMesh.triangles; int k = 0; for (int i = 0; i < J.Length; i += 3) if (!(gone(P[J[i]]) && gone(P[J[i + 1]]) && gone(P[J[i + 2]]))) { J[k] = J[i]; J[k + 1] = J[i + 1]; J[k + 2] = J[i + 2]; k += 3; } if (k == J.Length) return; Array.Resize(ref J, k); Own(f).triangles = J; }
        Mesh Own(MeshFilter f) { if (made.Contains(f.sharedMesh)) return f.sharedMesh; var m = Instantiate(f.sharedMesh); m.name = f.sharedMesh.name; made.Add(m); return f.sharedMesh = m; }
        // the tall houses of the royal ring are open at the back, which shows above the wall from outside, as if their tops hung in the air: up there their fronts are drawn from behind too
        void Backs(MeshFilter f)
        {
            var b = f.sharedMesh.bounds; if (b.max.y < 13) return; var P = f.sharedMesh.vertices; var J = f.sharedMesh.triangles; var more = new List<int>(); for (int i = 0; i < J.Length; i += 3) { Vector3 p = P[J[i]], q = P[J[i + 1]], r = P[J[i + 2]]; if (Ring(p) && Ring(q) && Ring(r) && Mathf.Max(p.y, Mathf.Max(q.y, r.y)) > 13 && Vector3.Cross(q - p, r - p).sqrMagnitude > .02f) { more.Add(J[i]); more.Add(J[i + 2]); more.Add(J[i + 1]); } }
            if (more.Count == 0) return; int n = J.Length; Array.Resize(ref J, n + more.Count); more.CopyTo(J, n); Own(f).triangles = J;
        }
        static bool Ring(Vector3 p) { float d = p.x * p.x + (p.z - 92) * (p.z - 92); return p.z > 40 && p.z < 143 && d > 34 * 34 && d < 66 * 66; }
        void OnDestroy() { foreach (var m in made) if (m) Destroy(m); }
    }
}
