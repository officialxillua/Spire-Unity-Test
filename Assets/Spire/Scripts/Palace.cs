// The new palace (30 December): bigger than the old one, on a terrace of its own at the north end of the royal quarter, with a court that one can walk into, and the wall of the city led round it.
//   Palace.On        false brings the old palace back exactly as it was: its files are all still there, nothing of them was changed. Set Wanted to false below and start the game
//   Palace.Build     hides the old palace and its part of the wall, sets the new one. Called by Isle.Make after the city is ready
//   Palace.Keep      where one can walk on the stairs and in the court; Palace.Floor says how high that lies
// Resources/SpirePalace: keep, wing, tower (three grades each) and their pictures, made (terrace, stairs, city wall), plants, grass, walk (a net of 25 cm), plan (what stands where, what of the old city goes out).
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace SpireTest
{
    public class Palace : MonoBehaviour
    {
        const bool Wanted = true; const string Dir = "SpirePalace/";
        [Serializable] class Cut { public string mesh; public int verts; public int[] cuts; }
        [Serializable] class Plan { public string[] parts; public float[] put, way, walls, solid; public Cut[] cuts; public float ground; }
        static Plan plan; static short[] far; static byte[] top; static int nx, nz; static float x0, z0, side; static bool read;

        public static bool On { get { if (!read) Read(); return plan != null; } }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void Again() { read = false; plan = null; }
        static byte[] File(string n) { var t = Resources.Load<TextAsset>(Dir + n); if (!t) throw new Exception("Spire: " + Dir + n + " is missing"); var b = t.bytes; Resources.UnloadAsset(t); return b; }
        static void Read()
        {
            read = true; plan = null; if (!Wanted) return; try
            {
                foreach (var n in new[] { "SpirePalace", "SpireIsle" }) { var s = Resources.Load<Shader>("SpireShaders/" + n); if (!s || !s.isSupported) throw new Exception("Spire: the shader " + n + " does not run here"); }
                var t = Resources.Load<TextAsset>(Dir + "plan"); if (!t) throw new Exception("Spire: " + Dir + "plan is missing"); var p = JsonUtility.FromJson<Plan>(t.text);
                var d = File("walk"); nx = BitConverter.ToInt32(d, 0); nz = BitConverter.ToInt32(d, 4); x0 = BitConverter.ToSingle(d, 8); z0 = BitConverter.ToSingle(d, 12); side = BitConverter.ToSingle(d, 16); far = new short[nx * nz]; Buffer.BlockCopy(d, 20, far, 0, nx * nz * 2); top = new byte[nx * nz]; Buffer.BlockCopy(d, 20 + nx * nz * 2, top, 0, nx * nz); plan = p;
            }
            catch (Exception e) { Debug.LogError("Spire: the old palace stays. " + e.Message); }
        }

        // ---- the ground ----
        public const float Height = 4.5f; const float StairZ = 153.25f, CourtZ = 166, Step = .85f;
        // inside the new part of the wall, from the foot of the stairs on
        public static bool In(float x, float z) { return z > 149 && z < 251 && x > -61 && x < 61 && On; }
        public static float Floor(float x, float z) { return z >= CourtZ && z < 249.3f && Mathf.Abs(x) < 58.3f ? Height : z > StairZ && z < CourtZ && Mathf.Abs(x) < 17.5f ? Mathf.Min(Height, (Mathf.Floor((z - StairZ) / Step) + 1) * .3f) : 0; }
        // metres to the next thing in the way, less than 0 inside it
        static float Free(float x, float z)
        {
            float a = (x - x0) / side - .5f, b = (z - z0) / side - .5f; int i = Mathf.Clamp(Mathf.FloorToInt(a), 0, nx - 2), j = Mathf.Clamp(Mathf.FloorToInt(b), 0, nz - 2); float u = Mathf.Clamp01(a - i), v = Mathf.Clamp01(b - j); int k = j * nx + i;
            return ((far[k] * (1 - u) + far[k + 1] * u) * (1 - v) + (far[k + nx] * (1 - u) + far[k + nx + 1] * u) * v) * .01f;
        }
        // false: not here, the rules of the city or of the island hold
        public static bool Keep(ref Vector3 p)
        {
            if (!In(p.x, p.z)) return false; float d = 0;
            for (int n = 0; n < 8; n++) { d = Free(p.x, p.z); if (d >= 0) break; float gx = Free(p.x + .3f, p.z) - Free(p.x - .3f, p.z), gz = Free(p.x, p.z + .3f) - Free(p.x, p.z - .3f), m = Mathf.Sqrt(gx * gx + gz * gz); if (m < .02f) { gx = -p.x; gz = 157 - p.z; m = Mathf.Max(.01f, Mathf.Sqrt(gx * gx + gz * gz)); } float s = Mathf.Min(4, .01f - d) / m; p.x += gx * s; p.z += gz * s; }
            if (d < -.5f && Free(p.x, p.z) < -.5f) { p.x = 0; p.z = 157; }
            p.y = In(p.x, p.z) ? Smooth(p.x, p.z) : 0; return true;
        }
        // on the stairs one goes up evenly, not in jerks
        static float Smooth(float x, float z) { return z > StairZ - .3f && z < CourtZ ? Mathf.Clamp((z - StairZ + .3f) / (CourtZ - StairZ) * Height, 0, Height) : Floor(x, z); }
        // how far the camera can go back before it meets a wall of the palace
        public static float Look(Vector3 at, Vector3 back)
        {
            for (int i = 1; i <= 16; i++) { var q = at + back * (i / 16f); if (q.z < 149) { if (q.y < .2f) return (i - 1) / 16f; continue; } if (!In(q.x, q.z)) return (i - 1) / 16f; if (q.y < Floor(q.x, q.z) + .2f) return (i - 1) / 16f; int a = Mathf.Clamp((int)((q.x - x0) / side), 0, nx - 1), b = Mathf.Clamp((int)((q.z - z0) / side), 0, nz - 1); if (q.y < top[b * nx + a] * .5f) return (i - 1) / 16f; }
            return 1;
        }

        // ---- what makes room ----
        // where trees, plants, pools and lamps of the old palace stood
        public static bool Gone(float x, float z) { x = Mathf.Abs(x); return On && (z > 156 || z > 148.5f && x < 28.5f || z > 141.2f && x > 14.1f && x < 27.2f && z < 160); }
        // of the two lawns before the palace: where the cascades, their basins and the stairs stand now
        public static bool Bald(float x, float z) { x = Mathf.Abs(x); return On && (x > 17.2f && x < 27.2f && z > 144 || z > 152.4f && x < 18.2f); }
        static Vector2 W(int i) { return new Vector2(plan.way[i * 2], plan.way[i * 2 + 1]); }
        static float Line(float x, float z) { var p = new Vector2(x, z); float b = 1e9f; int n = plan.way.Length / 2; for (int i = 0; i + 1 < n; i++) { Vector2 a = W(i), d = W(i + 1) - a; b = Mathf.Min(b, (p - a - d * Mathf.Clamp01(Vector2.Dot(p - a, d) / d.sqrMagnitude)).magnitude); } return b; }
        // metres outside the new wall, 0 inside it
        public static float Out(float x, float z)
        {
            if (!On || z < 115 || z > 300 || x < -110 || x > 110) return 1e9f; bool inside = false; int n = plan.way.Length / 2; for (int i = 0, j = n - 1; i < n; j = i++) { Vector2 a = W(i), b = W(j); if (a.y > z != b.y > z && x < (b.x - a.x) * (z - a.y) / (b.y - a.y) + a.x) inside = !inside; } return inside ? 0 : Line(x, z);
        }
        // the land under the palace and its wall is laid level and runs out softly into the hills behind it. No grass under stone
        public static void Level(short[] H, byte[] bare, int w, int h, float X0, float Z0, float S)
        {
            if (!On) return; for (int j = Mathf.Max(0, (int)((115 - Z0) / S)); j < h && Z0 + j * S < 300; j++) for (int i = Mathf.Max(0, (int)((-110 - X0) / S)); i < w && X0 + i * S < 110; i++)
                {
                    float x = X0 + i * S, z = Z0 + j * S; if (x * x + (z - 92) * (z - 92) < 68 * 68) { if (Bald(x, z)) bare[j * w + i] |= 3; continue; } float o = Out(x, z); if (o > 22) continue; int k = j * w + i; float t = Mathf.SmoothStep(0, 1, (o - 6) / 16);
                    H[k] = (short)Mathf.RoundToInt(Mathf.Lerp(plan.ground * 400, H[k], t)); if (o < 9) bare[k] |= 1; if (Mathf.Abs(x) < 59.5f && z > 164.5f && z < 250.5f || Mathf.Abs(x) < 28 && z < 168 && z > 143 || Line(x, z) < 2.8f) bare[k] |= 2;
                }
        }
        // who walks outside meets the new wall and not the old palace
        public static void Walls(ref float[] solid, ref float[] walls)
        {
            if (!On) return; var S = new List<float>(); var L = new List<float>(); for (int i = 0; i + 3 < solid.Length; i += 4) if (Out(solid[i], solid[i + 1]) > 9) for (int k = 0; k < 4; k++) S.Add(solid[i + k]); for (int i = 0; i + 5 < walls.Length; i += 6) if (Out(walls[i], walls[i + 1]) > 9) for (int k = 0; k < 6; k++) L.Add(walls[i + k]);
            S.AddRange(plan.solid); L.AddRange(plan.walls); solid = S.ToArray(); walls = L.ToArray();
        }

        // ---- building ----
        readonly List<UnityEngine.Object> made = new List<UnityEngine.Object>(); class Part { public MeshFilter f; public Mesh[] m; public Bounds box; public int now = -1; } readonly List<Part> parts = new List<Part>();
        public static void Build(Transform up, Transform city) { foreach (var f in Parts(up, city)) { } }
        /// Juno: the same in slices, for the start behind the loading screen (it took 7 s in one go). Says how far it is, 0 to 1; the clock stands while a picture is drawn in between
        public static IEnumerable<float> Parts(Transform up, Transform city)
        {
            if (!On) yield break; string laps = ""; double pics0 = Kept.Ms; int made0 = Kept.Made, kept0 = Kept.Taken; var w = System.Diagnostics.Stopwatch.StartNew(); var g = new GameObject("Palace"); g.transform.SetParent(up, false); var me = g.AddComponent<Palace>();
            // first all that can fail, then the old one goes
            var up_ = me.Raise().GetEnumerator(); while (true) { bool more; try { more = up_.MoveNext(); } catch (Exception e) { Debug.LogException(e); plan = null; Destroy(g); yield break; } if (!more) break; float c_ = up_.Current; if (c_ == .88f) laps += "shapes and pictures " + w.ElapsedMilliseconds + " [pictures alone " + (Kept.Ms - pics0).ToString("0") + ": " + (Kept.Taken - kept0) + " taken from this computer, " + (Kept.Made - made0) + " pressed anew]"; else if (c_ == .9f) laps += ", plants " + w.ElapsedMilliseconds; else if (c_ == .95f) laps += ", water " + w.ElapsedMilliseconds; w.Stop(); yield return .8f * c_; w.Start(); }
            laps += ", grass " + w.ElapsedMilliseconds; foreach (var f in me.Clear(city)) { w.Stop(); yield return .8f + .2f * f; w.Start(); } laps += ", old city " + w.ElapsedMilliseconds; var back = up.Find("Models/hubback"); if (back) back.gameObject.SetActive(false); Debug.Log("Spire: the palace stands, " + w.ElapsedMilliseconds + " ms (" + laps + ")");
        }
        static readonly VertexAttributeDescriptor At = new VertexAttributeDescriptor(VertexAttribute.Position, VertexAttributeFormat.Float32, 3), Way = new VertexAttributeDescriptor(VertexAttribute.Normal, VertexAttributeFormat.SNorm8, 4);
        static readonly VertexAttributeDescriptor[] LayPic = { At, Way, new VertexAttributeDescriptor(VertexAttribute.TexCoord0, VertexAttributeFormat.UNorm16, 2) }, LayCol = { At, Way, new VertexAttributeDescriptor(VertexAttribute.Color, VertexAttributeFormat.UNorm8, 4) };
        Mesh Shape(string name, byte[] d, ref int o, int nv, int ni, VertexAttributeDescriptor[] lay)
        {
            var m = new Mesh { name = name }; made.Add(m); m.SetVertexBufferParams(nv, lay); m.SetVertexBufferData(d, o, 0, nv * 20, 0, MeshUpdateFlags.DontRecalculateBounds); o += nv * 20; bool wide = nv > 65535; var I = new int[ni]; Buffer.BlockCopy(d, o, I, 0, ni * 4); o += ni * 4;
            m.indexFormat = wide ? IndexFormat.UInt32 : IndexFormat.UInt16; m.SetTriangles(I, 0, false); m.RecalculateBounds(); m.UploadMeshData(true); return m;
        }
        readonly Dictionary<string, byte[]> jpgs = new Dictionary<string, byte[]>(); /* Juno: the six pictures are asked for ahead (Kept.Ahead), so that their kept forms are read beside the game while the shapes are made */
        Texture2D Pic(string n) { byte[] j; if (!jpgs.TryGetValue(n, out j)) j = File(n); jpgs.Remove(n); var t = Kept.Pic("palace_" + n, j); t.name = "Palace " + n; t.wrapMode = TextureWrapMode.Clamp; t.filterMode = FilterMode.Trilinear; t.anisoLevel = 8; made.Add(t); return t; }
        IEnumerable<float> Raise() // Juno: in slices
        {
            float far_ = 0; foreach (var n in new[] { "keep", "wing", "tower" }) foreach (var s in new[] { "_c", "_g" }) { var j = File(n + s); jpgs[n + s] = j; Kept.Ahead("palace_" + n + s, j); } yield return 0; /* Juno */ var shader = Resources.Load<Shader>("SpireShaders/SpirePalace"); var shapes = new Dictionary<string, Mesh[]>(); var mats = new Dictionary<string, Material>();
            foreach (var n in new[] { "keep", "wing", "tower" })
            {
                var d = File(n); int c = BitConverter.ToInt32(d, 0), o = 4; var m = new Mesh[c]; for (int l = 0; l < c; l++) { int nv = BitConverter.ToInt32(d, o), ni = BitConverter.ToInt32(d, o + 4); o += 16; m[l] = Shape("Palace " + n + " " + l, d, ref o, nv, ni, LayPic); } shapes[n] = m; yield return far_ += .06f;
                var a = new Material(shader) { name = "Palace " + n }; made.Add(a); a.SetTexture("_Pic", Pic(n + "_c")); yield return far_ += .08f; a.SetTexture("_Gold", Pic(n + "_g")); yield return far_ += .08f; a.SetFloat("_World", 1); a.SetFloat("_Line", 0); mats[n] = a;
            }
            for (int i = 0; i < plan.parts.Length; i++)
            {
                Func<int, float> f = k => plan.put[i * 5 + k]; string n = plan.parts[i]; var g = new GameObject(n); g.transform.SetParent(transform, false); g.transform.localPosition = new Vector3(f(0), f(1), f(2)); g.transform.localRotation = Quaternion.Euler(0, f(4), 0); g.transform.localScale = Vector3.one * f(3);
                var p = new Part { f = g.AddComponent<MeshFilter>(), m = shapes[n] }; p.f.sharedMesh = p.m[p.now = p.m.Length - 1]; var r = g.AddComponent<MeshRenderer>(); r.sharedMaterial = mats[n]; r.shadowCastingMode = ShadowCastingMode.On; p.box = r.bounds; parts.Add(p);
            }
            yield return far_ += .04f;
            { var stone = new Material(Resources.Load<Shader>("SpireShaders/SpireIsle")) { name = "Palace, built" }; made.Add(stone); stone.SetFloat("_World", 1); stone.SetFloat("_Line", 0); var d = File("made"); int c = BitConverter.ToInt32(d, 0), o = 4; for (int i = 0; i < c; i++) { int nv = BitConverter.ToInt32(d, o), ni = BitConverter.ToInt32(d, o + 4); o += 8; var g = new GameObject("Built " + i); g.transform.SetParent(transform, false); g.AddComponent<MeshFilter>().sharedMesh = Shape("Palace built " + i, d, ref o, nv, ni, LayCol); var r = g.AddComponent<MeshRenderer>(); r.sharedMaterial = stone; r.shadowCastingMode = ShadowCastingMode.On; yield return far_ = Mathf.Min(.86f, far_ + .02f); } }
            yield return .88f;
            { var d = File("plants"); int nt = BitConverter.ToInt32(d, 0), np = BitConverter.ToInt32(d, 4), o = 8; for (int i = 0; i < nt; i++, o += 32) { Func<int, float> f = k => BitConverter.ToSingle(d, o + k * 4); Trees.Grow(transform, new Vector3(f(0), f(1), f(2)), f(3), (int)f(5), (int)f(6), f(4), f(7), f(7)); } Plants.Lay(transform, d, o, np); } yield return .9f;
            if (!Water.Pools("palace", transform, "Palace water")) throw new Exception("Spire: the water of the palace is missing"); yield return .95f; Grass.Lawn(gameObject, Dir + "grass");
        }
        // the old palace, its gardens and the piece of the wall that ran into it. The files of the city stay as they are
        IEnumerable<float> Clear(Transform city) // Juno: in slices, one changed model of the city at a time
        {
            var by = new Dictionary<string, Cut>(); foreach (var c in plan.cuts) by[c.mesh] = c;
            foreach (var f in city.GetComponentsInChildren<MeshFilter>(true))
            {
                if (f.transform.IsChildOf(transform) || !f.sharedMesh) continue;
                if (f.name == "City water" && f.sharedMesh.isReadable) { var q = Instantiate(f.sharedMesh); q.name = f.sharedMesh.name; made.Add(q); var P = q.vertices; var box = q.bounds; for (int s = 0; s < q.subMeshCount; s++) { var J = q.GetTriangles(s); int k = 0; for (int i = 0; i < J.Length; i += 3) if (!Gone(P[J[i]].x, P[J[i]].z)) { J[k++] = J[i]; J[k++] = J[i + 1]; J[k++] = J[i + 2]; } Array.Resize(ref J, k); q.SetTriangles(J, s, false); } q.bounds = box; f.sharedMesh = q; continue; }
                Cut c; if (!by.TryGetValue(f.name, out c)) continue; if (f.sharedMesh.vertexCount != c.verts || !f.sharedMesh.isReadable) { Debug.LogWarning("Spire: " + f.name + " has changed since the old palace was counted in it, so it stays. SpirePalace/plan.json needs a new count."); continue; }
                var gone = new bool[c.verts]; int left = c.verts; for (int i = 0; i + 1 < c.cuts.Length; i += 2) for (int v = c.cuts[i]; v < c.cuts[i] + c.cuts[i + 1]; v++) { gone[v] = true; left--; } if (left == 0) { f.gameObject.SetActive(false); continue; }
                var m = Instantiate(f.sharedMesh); m.name = f.sharedMesh.name; made.Add(m); var I = m.triangles; int n = 0; for (int i = 0; i < I.Length; i += 3) if (!gone[I[i]] && !gone[I[i + 1]] && !gone[I[i + 2]]) { I[n] = I[i]; I[n + 1] = I[i + 1]; I[n + 2] = I[i + 2]; n += 3; } Array.Resize(ref I, n); m.triangles = I; m.RecalculateBounds(); f.sharedMesh = m; yield return .5f;
            }
            yield break;
        }
        // near by in full, farther off in fewer corners
        void LateUpdate()
        {
            var c = Camera.main; if (!c) return; var eye = c.transform.position; foreach (var p in parts) { float d = Mathf.Sqrt(p.box.SqrDistance(eye)); int l = d < (p.now == 0 ? 26 : 22) ? 0 : d < (p.now == 2 ? 84 : 92) ? 1 : 2; l = Mathf.Min(l, p.m.Length - 1); if (l != p.now) { p.now = l; p.f.sharedMesh = p.m[l]; } }
        }
        void OnDestroy() { foreach (var m in made) if (m) Destroy(m); }
    }
}
