// Floor One: the whole floating island round the city, rebuilt from the browser game at its true size (1840 by 2040 metres) with the new trees, plants, grass, water, castle and dungeon pieces.
// One world with the city: nothing is loaded at the gate. Isle.Build(up) makes it; Isle.Ground(x, z) says how high the land lies. All files lie in Resources/SpireIsle.
// The land comes in squares of 64 m, models in three grades, trees in three grades; what stands far away is drawn in fewer corners, grass and flowers only grow near the camera.
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace SpireTest
{
    public partial class Isle : MonoBehaviour
    {
        public static Isle I; public static float GrassFar = 62, Trees_ = 1;
        const string Dir = "SpireIsle/"; int nx, nz; float X0, Z0, S; short[] H; Color32[] col, aux, reg; Material land, props, stream, lake; readonly List<UnityEngine.Object> made = new List<UnityEngine.Object>();
        class Thing { public Renderer r; public MeshFilter f; public Mesh[] m; public Vector3 c; public float rad; public int now = -9; public bool ground; public Vector4[] foot; }
        readonly List<Thing> things = new List<Thing>(); int turn; public string Report = "";

        [Serializable] public class Place { public float x, z; public string name, text, kind; public int big; }
        [Serializable] public class Plan { public Place[] places; public float[] lake, bridges, solid, walls, castle; }
        public Plan plan;

        MeshRenderer near_, far_; Vector4 mid_;
        readonly Mesh[] outer = new Mesh[2]; readonly Vector4[] outerAt = new Vector4[2];
        public static Isle Build(Transform up) { var g = new GameObject("Floor One"); g.transform.SetParent(up, false); I = g.AddComponent<Isle>(); I.Make(); return I; }
        static byte[] File(string n) { var t = Resources.Load<TextAsset>(Dir + n); if (!t) throw new Exception("Spire: " + Dir + n + " is missing"); var b = t.bytes; Resources.UnloadAsset(t); return b; }
        Material Mat(string s) { var h = Resources.Load<Shader>("SpireShaders/" + s); if (!h || !h.isSupported) throw new Exception("Spire: the shader " + s + " does not run here"); var m = new Material(h) { name = s }; made.Add(m); return m; }

        void Make()
        {
            var w = System.Diagnostics.Stopwatch.StartNew(); plan = JsonUtility.FromJson<Plan>(Resources.Load<TextAsset>(Dir + "plan").text); Land(); Report += "land " + w.ElapsedMilliseconds; Models(); Report += " ms, models " + w.ElapsedMilliseconds; Streams(); Forest(); Report += " ms, trees " + w.ElapsedMilliseconds; Crops(); Meadow(); Walls(); City(transform.parent); Clouds(); IsleHeaps.Build(transform); Report += " ms, all " + w.ElapsedMilliseconds + " ms; " + things.Count + " models and squares, " + trees + " trees";
        }

        // ---- the land ----
        void Land()
        {
            var d = File("land"); nx = BitConverter.ToInt32(d, 8); nz = BitConverter.ToInt32(d, 12); X0 = BitConverter.ToSingle(d, 16); Z0 = BitConverter.ToSingle(d, 20); S = BitConverter.ToSingle(d, 24); int n = nx * nz, o = 28; H = new short[n]; Buffer.BlockCopy(d, o, H, 0, n * 2); o += n * 2;
            Func<string, Color32[]> read = name => { var c = new Color32[n]; for (int i = 0; i < n; i++, o += 4) c[i] = new Color32(d[o], d[o + 1], d[o + 2], d[o + 3]); return c; }; col = read("c"); aux = read("a"); reg = read("b");
            land = Mat("SpireLand"); land.SetTexture("_LandC", Pic(col, true)); land.SetTexture("_LandA", Pic(aux, false)); land.SetTexture("_LandB", Pic(reg, true)); land.SetVector("_Land", new Vector4(X0 - S / 2, Z0 - S / 2, 1 / (nx * S), 1 / (nz * S)));
            var up = new GameObject("Land").transform; up.SetParent(transform, false);
            for (int cz = 0; cz + 32 < nz + 31; cz += 32) for (int cx = 0; cx + 32 < nx + 31; cx += 32)
            {
                bool any = false; for (int j = cz; j <= cz + 32 && !any; j++) for (int i = cx; i <= cx + 32; i++) if (aux[At(i, j)].g > 126) { any = true; break; } if (!any) continue;
                var t = new Thing { m = new Mesh[4], ground = true }; for (int l = 0; l < 4; l++) t.m[l] = Square(cx, cz, 1 << l); Put(t, "Square", up, Vector3.zero, land); t.r.shadowCastingMode = ShadowCastingMode.On;
            }
        }
        int At(int i, int j) { return Mathf.Clamp(j, 0, nz - 1) * nx + Mathf.Clamp(i, 0, nx - 1); }
        Texture2D Pic(Color32[] c, bool mips) { var t = new Texture2D(nx, nz, TextureFormat.RGBA32, mips, true) { wrapMode = TextureWrapMode.Clamp, filterMode = mips ? FilterMode.Trilinear : FilterMode.Bilinear, anisoLevel = mips ? 4 : 1 }; t.SetPixels32(c); t.Apply(mips, true); made.Add(t); return t; }
        Vector3 Normal(int i, int j) { return new Vector3((H[At(i - 1, j)] - H[At(i + 1, j)]) / 400f, 2 * S, (H[At(i, j - 1)] - H[At(i, j + 1)]) / 400f).normalized; }
        Mesh Square(int cx, int cz, int st)
        {
            int n = 32 / st, w = n + 1; var P = new Vector3[w * w + 4 * w]; var N = new Vector3[P.Length]; var T = new int[n * n * 6 + 4 * n * 6]; int k = 0;
            for (int j = 0; j < w; j++) for (int i = 0; i < w; i++) { int a = cx + i * st, b = cz + j * st; P[j * w + i] = new Vector3(X0 + a * S, H[At(a, b)] / 400f, Z0 + b * S); N[j * w + i] = Normal(a, b); }
            for (int j = 0; j < n; j++) for (int i = 0; i < n; i++) { int a = j * w + i; T[k++] = a; T[k++] = a + w; T[k++] = a + 1; T[k++] = a + 1; T[k++] = a + w; T[k++] = a + w + 1; }
            // an apron round it hides the gap to a coarser neighbour
            for (int s = 0; s < 4; s++) for (int i = 0; i < w; i++) { int a = s == 0 ? i : s == 1 ? n * w + n - i : s == 2 ? (n - i) * w : i * w + n, q = w * w + s * w + i; P[q] = P[a] - new Vector3(0, .5f + st * .7f, 0); N[q] = N[a]; if (i == n) continue; int a2 = s == 0 ? i + 1 : s == 1 ? n * w + n - i - 1 : s == 2 ? (n - i - 1) * w : (i + 1) * w + n; T[k++] = a; T[k++] = a2; T[k++] = q; T[k++] = a2; T[k++] = q + 1; T[k++] = q; }
            var m = new Mesh { name = "Square " + st }; m.vertices = P; m.normals = N; m.triangles = T; m.RecalculateBounds(); m.UploadMeshData(true); made.Add(m); return m;
        }
        public static float Ground(float x, float z)
        {
            if (!I || I.H == null) return 0; float a = (x - I.X0) / I.S, b = (z - I.Z0) / I.S; int i = Mathf.FloorToInt(a), j = Mathf.FloorToInt(b); float u = a - i, v = b - j; Func<int, int, float> h = (p, q) => I.H[I.At(p, q)];
            // the two triangles of a square, as they are drawn
            return (u + v < 1 ? h(i, j) + (h(i + 1, j) - h(i, j)) * u + (h(i, j + 1) - h(i, j)) * v : h(i + 1, j + 1) + (h(i, j + 1) - h(i + 1, j + 1)) * (1 - u) + (h(i + 1, j) - h(i + 1, j + 1)) * (1 - v)) / 400f;
        }

        // ---- houses, bridges, rocks, castle, tower ----
        static readonly VertexAttributeDescriptor[] Lay = { new VertexAttributeDescriptor(VertexAttribute.Position, VertexAttributeFormat.UNorm16, 4), new VertexAttributeDescriptor(VertexAttribute.Normal, VertexAttributeFormat.SNorm8, 4), new VertexAttributeDescriptor(VertexAttribute.Color, VertexAttributeFormat.UNorm8, 4) };
        void Models()
        {
            props = Mat("SpireIsle"); props.SetFloat("_World", 1); props.SetFloat("_Line", 0); var d = File("scene"); int packs = BitConverter.ToInt32(d, 0), nm = BitConverter.ToInt32(d, 4), ni = BitConverter.ToInt32(d, 8), o = 12; var up = new GameObject("Models").transform; up.SetParent(transform, false);
            var meshes = new Mesh[nm][]; var foot = new Vector4[nm][]; var names = new string[nm]; int open = -1; byte[] p = null;
            for (int i = 0; i < nm; i++)
            {
                int l = d[o]; names[i] = System.Text.Encoding.UTF8.GetString(d, o + 1, l); o += 1 + l; int pk = BitConverter.ToInt32(d, o), at = BitConverter.ToInt32(d, o + 4), n = BitConverter.ToInt32(d, o + 8); o += 12; if (pk != open) { p = File("mesh" + pk); open = pk; } meshes[i] = new Mesh[n]; foot[i] = new Vector4[n];
                for (int k = 0; k < n; k++)
                {
                    int nv = BitConverter.ToInt32(p, at), nt = BitConverter.ToInt32(p, at + 4); foot[i][k] = new Vector4(BitConverter.ToSingle(p, at + 8), BitConverter.ToSingle(p, at + 12), BitConverter.ToSingle(p, at + 16), BitConverter.ToSingle(p, at + 20)); at += 24; bool wide = nv > 65535; var m = new Mesh { name = names[i] };
                    int at0 = at; m.SetVertexBufferParams(nv, Lay); m.SetVertexBufferData(p, at, 0, nv * 16, 0, MeshUpdateFlags.DontValidateIndices | MeshUpdateFlags.DontRecalculateBounds); at += nv * 16; int nb = nt * (wide ? 4 : 2); m.SetIndexBufferParams(nt, wide ? IndexFormat.UInt32 : IndexFormat.UInt16);
                    if (wide) { var I4 = new uint[nt]; Buffer.BlockCopy(p, at, I4, 0, nb); m.SetIndexBufferData(I4, 0, 0, nt, MeshUpdateFlags.DontValidateIndices); } else { var I2 = new ushort[nt]; Buffer.BlockCopy(p, at, I2, 0, nb); m.SetIndexBufferData(I2, 0, 0, nt, MeshUpdateFlags.DontValidateIndices); } at += (nb + 3) & ~3;
                    m.subMeshCount = 1; m.SetSubMesh(0, new SubMeshDescriptor(0, nt), MeshUpdateFlags.DontValidateIndices); int bx = 0, by = 0, bz = 0; for (int v = 0, e = at0; v < nv; v++, e += 16) { int a = p[e] | p[e + 1] << 8, b = p[e + 2] | p[e + 3] << 8, h = p[e + 4] | p[e + 5] << 8; if (a > bx) bx = a; if (b > by) by = b; if (h > bz) bz = h; } var top = new Vector3(bx, by, bz) / 65535f; m.bounds = new Bounds(top / 2, top); made.Add(m); meshes[i][k] = m;
                }
                if (names[i] == "leaf0" || names[i] == "leaf1") { int s = names[i][4] - '0'; outer[s] = meshes[i][0]; outerAt[s] = foot[i][0]; }
            }
            for (int i = 0; i < ni; i++, o += 24)
            {
                Func<int, float> f = k => BitConverter.ToSingle(d, o + k * 4); int q = (int)f(0); var piv = new GameObject(names[q]).transform; piv.SetParent(up, false); piv.localPosition = new Vector3(f(1), f(2), f(3)); piv.localRotation = Quaternion.Euler(0, f(4), 0); piv.localScale = Vector3.one * f(5);
                // each grade was packed in its own box, so each has its own place under the model
                var t = new Thing { m = meshes[q] }; Put(t, "model", piv, foot[q][0], props); t.foot = foot[q]; if (names[q].StartsWith("tower")) t.r.shadowCastingMode = ShadowCastingMode.Off;
            }
        }
        void Put(Thing t, string name, Transform up, Vector4 foot, Material m)
        {
            var g = new GameObject(name); g.transform.SetParent(up, false); if (foot.w > 0) { g.transform.localPosition = foot; g.transform.localScale = Vector3.one * foot.w; } t.f = g.AddComponent<MeshFilter>(); t.f.sharedMesh = t.m[0]; t.r = g.AddComponent<MeshRenderer>(); t.r.sharedMaterial = m; var b = t.r.bounds; t.c = b.center; t.rad = b.extents.magnitude; things.Add(t);
        }
        void Grade(Thing t, Vector3 eye)
        {
            float d = Mathf.Max(0, Vector3.Distance(eye, t.c) - t.rad); int l = t.ground ? (d < 60 ? 0 : d < 190 ? 1 : d < 480 ? 2 : 3) : d > 60 + t.rad * 170 ? -1 : d < 34 + t.rad * 3.2f ? 0 : d < 110 + t.rad * 12 ? 1 : 2; if (l >= t.m.Length) l = t.m.Length - 1; if (l == t.now) return; t.now = l; t.r.enabled = l >= 0; if (l < 0) return; t.f.sharedMesh = t.m[l];
            if (t.foot != null) { var q = t.foot[l]; t.f.transform.localPosition = q; t.f.transform.localScale = Vector3.one * q.w; }
        }

        // ---- water ----
        void Streams()
        {
            stream = Mat("SpireStream"); Water.Dress(stream); var d = File("water"); int nv = BitConverter.ToInt32(d, 0), ni = BitConverter.ToInt32(d, 4), nf = BitConverter.ToInt32(d, 8), o = 12; var P = new List<Vector3>(); var U = new List<Vector3>(); var T = new List<int>();
            for (int i = 0; i < nv; i++, o += 12) P.Add(new Vector3(BitConverter.ToSingle(d, o), BitConverter.ToSingle(d, o + 4), BitConverter.ToSingle(d, o + 8))); for (int i = 0; i < nv; i++, o += 12) U.Add(new Vector3(BitConverter.ToSingle(d, o), BitConverter.ToSingle(d, o + 4), BitConverter.ToSingle(d, o + 8))); for (int i = 0; i < ni; i++, o += 4) T.Add(BitConverter.ToInt32(d, o)); Sheet("Rivers", P, U, T, stream);
            P.Clear(); U.Clear(); T.Clear();
            for (int k = 0; k < nf; k++, o += 24)
            {
                Func<int, float> f = i => BitConverter.ToSingle(d, o + i * 4); var at = new Vector3(f(0), f(1), f(2)); var way = new Vector3(f(3), 0, f(4)); var side = new Vector3(way.z, 0, -way.x); float w = f(5) * .5f;
                for (int layer = 0; layer < 2; layer++) { int s = P.Count; for (int j = 0; j <= 40; j++) { float y = j * j * .125f, x = Mathf.Sqrt(y) * (1.15f + layer * .35f) - 1.2f; for (int i = 0; i <= 6; i++) { float a = i / 3f - 1; P.Add(at + way * (x + layer * .3f - a * a * .5f) + side * a * w * (1 + y * .004f) - Vector3.up * (y - .02f)); U.Add(new Vector3(y + layer * 31, a, 1)); if (j < 40 && i < 6) { int q = s + j * 7 + i; T.Add(q); T.Add(q + 7); T.Add(q + 1); T.Add(q + 1); T.Add(q + 7); T.Add(q + 8); } } } }
            }
            var fall = Mat("SpireStream"); Water.Dress(fall); fall.SetFloat("_Zw", 0); fall.renderQueue = 3002; Sheet("Falls", P, U, T, fall); P.Clear(); U.Clear(); T.Clear();
            d = File("towerfalls"); for (int i = 0; i + 36 <= d.Length; i += 36) { var v = new Vector3(BitConverter.ToSingle(d, i), BitConverter.ToSingle(d, i + 4), BitConverter.ToSingle(d, i + 8)); var q = v - new Vector3(0, 0, -864); T.Add(P.Count); P.Add(v); U.Add(new Vector3(400 - v.y, Mathf.Atan2(q.x, q.z) * 28, 3)); } Sheet("Falls of the tower", P, U, T, fall);
            // the lake, with the waves of every open water
            float cx = 0, cz = 0, r = 0; int n = plan.lake.Length / 2; for (int i = 0; i < n; i++) { cx += plan.lake[i * 2] / n; cz += plan.lake[i * 2 + 1] / n; } for (int i = 0; i < n; i++) r = Mathf.Max(r, new Vector2(plan.lake[i * 2] - cx, plan.lake[i * 2 + 1] - cz).magnitude);
            lake = Mat("SpireLake"); Water.Dress(lake); lake.SetVector("_Lake", new Vector4(cx, cz, r + 5, 0)); var g = new GameObject("Lake"); g.transform.SetParent(transform, false); g.transform.localPosition = new Vector3(cx, -1.6f, cz); g.AddComponent<SeaWaves>().Fill(lake); near_ = g.GetComponent<MeshRenderer>(); mid_ = new Vector4(cx, cz, r, 0);
            // from far away the same lake as one still sheet
            P.Clear(); U.Clear(); T.Clear(); P.Add(new Vector3(cx, -1.6f, cz)); U.Add(new Vector3(0, 0, 2)); for (int i = 0; i < n; i++) { P.Add(new Vector3(plan.lake[i * 2], -1.6f, plan.lake[i * 2 + 1])); U.Add(new Vector3(i, 1, 2)); T.Add(0); T.Add(1 + i); T.Add(1 + (i + 1) % n); } Sheet("Lake, far", P, U, T, stream); far_ = transform.Find("Lake, far").GetComponent<MeshRenderer>();
        }
        void Sheet(string name, List<Vector3> P, List<Vector3> U, List<int> T, Material m) { var q = new Mesh { name = name, indexFormat = IndexFormat.UInt32 }; q.SetVertices(P); q.SetUVs(0, U); q.SetTriangles(T, 0); q.RecalculateBounds(); made.Add(q); var g = new GameObject(name); g.transform.SetParent(transform, false); g.AddComponent<MeshFilter>().sharedMesh = q; var r = g.AddComponent<MeshRenderer>(); r.sharedMaterial = m; r.shadowCastingMode = ShadowCastingMode.Off; }

        // ---- the woods ----
        class Kind { public Mesh mesh; public Material a, b; public Matrix4x4[] list = new Matrix4x4[64]; public int n; public ShadowCastingMode shade; public void Add(ref Matrix4x4 m) { if (n == list.Length) Array.Resize(ref list, n * 2); list[n++] = m; } }
        class Cell { public Bounds box; public Matrix4x4[] m; public Vector3[] at; public int[] kind; }
        readonly List<Cell> cells = new List<Cell>(); readonly Dictionary<int, Kind> kinds = new Dictionary<int, Kind>(); Mesh[][] shape = new Mesh[20][]; Material[] tint = new Material[9]; Material bark; int trees; readonly Plane[] planes = new Plane[6];
        void Forest()
        {
            var tmp = new GameObject("tmp").transform; for (int i = 0; i < 20; i++) { var g = Trees.Grow(tmp, new Vector3(0, -900, 0), 1, i, i % 9, 0, 1, 1); if (!g) { Destroy(tmp.gameObject); return; } shape[i] = new Mesh[3]; shape[i][0] = g.GetComponent<MeshFilter>().sharedMesh; var m = g.GetComponent<MeshRenderer>().sharedMaterials; bark = m[0]; if (!tint[i % 9]) { var q = tint[i % 9] = new Material(m[1]) { enableInstancing = true }; var wood = Resources.Load<Shader>("SpireShaders/SpireWood"); if (wood && wood.isSupported) { int rq = q.renderQueue; q.shader = wood; q.renderQueue = rq; } made.Add(q); Vector4 a = q.GetVector("_C0"), b = q.GetVector("_C1"); q.SetVector("_C0", Vector4.Lerp(a, b, .45f)); q.SetVector("_C1", Vector4.Lerp(b, q.GetVector("_C2"), .10f)); } } tmp.gameObject.SetActive(false); Destroy(tmp.gameObject);
            var d = File("treelods"); int o = 8; for (int i = 0; i < 20; i++) for (int l = 1; l < 3; l++) shape[i][l] = TreeMesh(d, ref o);
            d = File("trees"); int n = trees = BitConverter.ToInt32(d, 0); var by = new Dictionary<int, List<int>>(); for (int i = 0; i < n; i++) { int k = Mathf.FloorToInt((BitConverter.ToSingle(d, 4 + i * 32) - X0) / 64) + 100 * Mathf.FloorToInt((BitConverter.ToSingle(d, 12 + i * 32) - Z0) / 64); List<int> l; if (!by.TryGetValue(k, out l)) by[k] = l = new List<int>(); l.Add(i); }
            foreach (var l in by.Values)
            {
                var c = new Cell { m = new Matrix4x4[l.Count], at = new Vector3[l.Count], kind = new int[l.Count] }; for (int i = 0; i < l.Count; i++) { Func<int, float> f = k => BitConverter.ToSingle(d, 4 + l[i] * 32 + k * 4); var p = new Vector3(f(0), f(1), f(2)); float h = f(3), w = f(4) * h; c.m[i] = Matrix4x4.TRS(p, Quaternion.Euler(0, f(5) * Mathf.Rad2Deg, 0), new Vector3(w, h, w * .97f)); c.at[i] = p; c.kind[i] = (int)f(6) * 9 + (int)f(7); var b = new Bounds(p + Vector3.up * h * .5f, new Vector3(w, h, w) * 1.1f); if (i == 0) c.box = b; else c.box.Encapsulate(b); } cells.Add(c);
            }
        }
        Mesh TreeMesh(byte[] d, ref int o)
        {
            int nv = BitConverter.ToInt32(d, o), nb = BitConverter.ToInt32(d, o + 4), nl = BitConverter.ToInt32(d, o + 8); o += 12; var P = new Vector3[nv]; var N = new Vector3[nv]; var U = new Vector2[nv]; var C = new Color32[nv]; int[] B = new int[nb], L = new int[nl];
            for (int i = 0; i < nv; i++, o += 28) { P[i] = new Vector3(BitConverter.ToSingle(d, o), BitConverter.ToSingle(d, o + 4), BitConverter.ToSingle(d, o + 8)); N[i] = new Vector3((sbyte)d[o + 12], (sbyte)d[o + 13], (sbyte)d[o + 14]).normalized; U[i] = new Vector2(BitConverter.ToSingle(d, o + 16), BitConverter.ToSingle(d, o + 20)); C[i] = new Color32(d[o + 24], d[o + 25], d[o + 26], d[o + 27]); }
            Buffer.BlockCopy(d, o, B, 0, nb * 4); o += nb * 4; Buffer.BlockCopy(d, o, L, 0, nl * 4); o += nl * 4; var m = new Mesh { name = "Tree, far" }; m.vertices = P; m.normals = N; m.uv = U; m.colors32 = C; m.subMeshCount = 2; m.SetTriangles(B, 0); m.SetTriangles(L, 1); m.RecalculateBounds(); made.Add(m); return m;
        }
        void DrawForest(Camera cam)
        {
            var eye = cam.transform.position; GeometryUtility.CalculateFrustumPlanes(cam, planes); foreach (var c in cells)
            {
                float cd = Mathf.Sqrt(c.box.SqrDistance(eye)); if (cd > 90 && !GeometryUtility.TestPlanesAABB(planes, c.box)) continue;
                for (int i = 0; i < c.m.Length; i++)
                {
                    float D = cd > 330 ? 999 : Vector3.Distance(eye, c.at[i]); int l = D < 58 * Trees_ ? 0 : D < 250 * Trees_ ? 1 : 2, k = c.kind[i] * 4 + (l == 1 && D > 135 ? 3 : l); Kind q; if (!kinds.TryGetValue(k, out q)) kinds[k] = q = new Kind { mesh = shape[c.kind[i] / 9][l], a = bark, b = tint[c.kind[i] % 9], shade = k % 4 < 2 ? ShadowCastingMode.On : ShadowCastingMode.Off }; q.Add(ref c.m[i]);
                }
            }
            Draw(kinds.Values, eye);
        }
        void Draw(IEnumerable<Kind> all, Vector3 eye)
        {
            foreach (var q in all) { for (int s = 0; s < q.n; s += 500) for (int k = 0; k < 2; k++) { var m = k == 0 ? q.a : q.b; if (!m || k >= q.mesh.subMeshCount) continue; Graphics.RenderMeshInstanced(new RenderParams(m) { worldBounds = new Bounds(eye, Vector3.one * 5000), shadowCastingMode = q.shade, receiveShadows = true }, q.mesh, k, q.list, Mathf.Min(500, q.n - s), s); } q.n = 0; }
        }

        // ---- grass and flowers near the camera: squares that grow as one walks and are given back behind ----
        const int Tufts = 420; const float Side = 8; Material blades; GraphicsBuffer buf; Mesh gNear, gMid, gFar; class Patch { public int x, z, slot, n; public Bounds box; public MaterialPropertyBlock block; } readonly Dictionary<long, Patch> lawn = new Dictionary<long, Patch>(); readonly Stack<int> slots = new Stack<int>(); readonly uint[] raw = new uint[Tufts * 4]; struct Blade { public uint x, y, z, c; } readonly Blade[] blade = new Blade[Tufts]; readonly List<long> old = new List<long>();
        class Herb { public Kind k; public float size; } Herb[] herbs; class Bed { public int x, z; public Bounds box; public Matrix4x4[] m; public int[] k; } readonly Dictionary<long, Bed> beds = new Dictionary<long, Bed>(); const float BedSide = 32, BedFar = 120;
        void Meadow()
        {
            var s = Resources.Load<Shader>("SpireShaders/SpireGrass"); if (s && s.isSupported && SystemInfo.supportsComputeShaders) { blades = new Material(s) { name = "Meadow" }; made.Add(blades); buf = new GraphicsBuffer(GraphicsBuffer.Target.Structured, Tufts * 340, 16); for (int i = 339; i >= 0; i--) slots.Push(i); gNear = Tuft(11, 2, 3); gMid = Tuft(7, 1, 5); gFar = Tuft(4, 1, 8); }
            string[] names = { "flower A", "flower B", "flower C", "grass A", "grass B", "grass C", "bush A", "bush B", "bush C", "shroom A", "shroom B", "shroom C" }; var L = new List<Herb>(); var tmp = new GameObject("tmp").transform; var mats = new Dictionary<Material, Material>(); Func<Material, Material> own = q => { Material k; if (!mats.TryGetValue(q, out k)) { mats[q] = k = new Material(q) { enableInstancing = true }; made.Add(k); } return k; }; for (int c = 0; c < 4; c++) foreach (var nm in names) { var g = Plants.Grow(tmp, new Vector3(0, -900, 0), nm, 1, 0, new[] { 5, 1, 3, 6 }[c]); if (!g) { L.Add(null); continue; } var f = g.GetComponentInChildren<MeshFilter>(); var r = g.GetComponentInChildren<MeshRenderer>(); var M = r.sharedMaterials; Material a = own(M[0]), b = M.Length > 1 ? own(M[1]) : null; var mesh = Instantiate(f.sharedMesh); made.Add(mesh); L.Add(new Herb { k = new Kind { mesh = mesh, a = a, b = b, shade = ShadowCastingMode.Off }, size = 1 }); }
            herbs = L.ToArray(); Destroy(tmp.gameObject);
        }
        static float Fr(float v) { return v - Mathf.Floor(v); }
        static float Hash(float x, float y, float z) { x = Fr(x * .3183099f + .1f) * 17; y = Fr(y * .3183099f + .1f) * 17; z = Fr(z * .3183099f + .1f) * 17; return Fr(x * y * z * (x + y + z)); }
        static float Noise(float x, float y, float z) { float i = Mathf.Floor(x), j = Mathf.Floor(y), k = Mathf.Floor(z), u = x - i, v = y - j; u = u * u * (3 - 2 * u); v = v * v * (3 - 2 * v); return Mathf.Lerp(Mathf.Lerp(Hash(i, j, k), Hash(i + 1, j, k), u), Mathf.Lerp(Hash(i, j + 1, k), Hash(i + 1, j + 1, k), u), v); }
        static Color Mix(Color32[] c, float a, float b, Isle q) { int i = Mathf.FloorToInt(a), j = Mathf.FloorToInt(b); float u = a - i, v = b - j; return Color.Lerp(Color.Lerp(c[q.At(i, j)], c[q.At(i + 1, j)], u), Color.Lerp(c[q.At(i, j + 1)], c[q.At(i + 1, j + 1)], u), v); }
        // how well grass grows at a place, 0 to 1, and in what colour
        float Lush(float x, float z, out Color c, out Color a)
        {
            float u = (x - X0) / S, v = (z - Z0) / S; c = Mix(col, u, v, this); a = Mix(aux, u, v, this); if (a.a > .1f || (a.g * 255 - 128) / 4 < 1.2f) return 0; float road = a.r * 15.94f + (Noise(x * .35f, z * .35f, 1) - .5f) * 1.1f; float slope = 1 - Normal(Mathf.RoundToInt(u), Mathf.RoundToInt(v)).y; float g = Mathf.Clamp01((c.g - Mathf.Max(c.r, c.b)) * 12);
            float p = Noise(x * .021f, z * .021f, 5) * .6f + Noise(x * .063f, z * .063f, 9) * .4f, s = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.3f, .7f, p)); c = Color.Lerp(c, new Color(c.r * Mathf.Lerp(.80f, 1.12f, s), c.g * Mathf.Lerp(.93f, 1.05f, s), c.b * Mathf.Lerp(.86f, .82f, s)), .85f); return Mathf.Clamp01(c.a * 1.9f) * Mathf.Clamp01((road - 2.9f) / 1.6f) * Mathf.Clamp01((.22f - slope) / .06f) * g;
        }
        static long Key(int x, int z) { return ((long)x << 32) ^ (uint)z; }
        void GrowPatch(int cx, int cz)
        {
            var q = new Patch { x = cx, z = cz, slot = slots.Pop() }; var r = new System.Random(cx * 7919 ^ cz * 104729); float lo = 1e9f, hi = -1e9f; int w = 21; var order = new int[w * w]; for (int i = 0; i < order.Length; i++) { int j = r.Next(i + 1); order[i] = order[j]; order[j] = i; }
            foreach (int e in order)
            {
                if (q.n == Tufts) break; float x = (cx + (e % w + (float)r.NextDouble()) / w) * Side, z = (cz + (e / w + (float)r.NextDouble()) / w) * Side; Color c, a; float k = Lush(x, z, out c, out a); if (k < .05f || r.NextDouble() > k * 1.15f) continue; float y = Ground(x, z), tall = Mathf.Lerp(.38f, 1, k) * (.7f + .6f * Noise(x * .11f, z * .11f, 3)) * (.8f + .35f * (float)r.NextDouble()); lo = Mathf.Min(lo, y); hi = Mathf.Max(hi, y); int o = q.n++ * 4;
                raw[o] = Bits(x); raw[o + 1] = Bits(y); raw[o + 2] = Bits(z); raw[o + 3] = (uint)(byte)(Mathf.Clamp01(c.r) * 255) | (uint)(byte)(Mathf.Clamp01(c.g) * 255) << 8 | (uint)(byte)(Mathf.Clamp01(c.b) * 255) << 16 | (uint)(byte)(Mathf.Clamp01(tall / 1.6f) * 255) << 24;
            }
            if (q.n > 0) { for (int i = 0; i < q.n; i++) blade[i] = new Blade { x = raw[i * 4], y = raw[i * 4 + 1], z = raw[i * 4 + 2], c = raw[i * 4 + 3] }; buf.SetData(blade, 0, q.slot * Tufts, q.n); q.block = new MaterialPropertyBlock(); q.block.SetBuffer("_Tufts", buf); q.block.SetInt("_First", q.slot * Tufts); q.block.SetInt("_Count", q.n); q.box.SetMinMax(new Vector3(cx * Side - .4f, lo - .1f, cz * Side - .4f), new Vector3(cx * Side + Side + .4f, hi + 1.1f, cz * Side + Side + .4f)); } else { slots.Push(q.slot); q.slot = -1; } lawn[Key(cx, cz)] = q;
        }
        static uint Bits(float f) { return (uint)BitConverter.ToInt32(BitConverter.GetBytes(f), 0); }
        void GrowBed(int cx, int cz)
        {
            var r = new System.Random(cx * 5113 ^ cz * 86243); var M = new List<Matrix4x4>(); var K = new List<int>(); var b = new Bed { x = cx, z = cz };
            for (int i = 0; i < 90; i++)
            {
                float x = (cx + (float)r.NextDouble()) * BedSide, z = (cz + (float)r.NextDouble()) * BedSide; Color c, a; float k = Lush(x, z, out c, out a); var g = Mix(reg, (x - X0) / S, (z - Z0) / S, this); bool deep = (g.a > .35f || Mathf.Abs(x) < 235 && z < -285 && z > -640 && (float)r.NextDouble() < .8f) && a.a < .1f && a.r * 15.94f > 3.6f && (a.g * 255 - 128) / 4 > 3; if (k < .35f && !deep) continue; float f = Noise(x * .045f, z * .045f, 11), e = (float)r.NextDouble(), road = a.r * 15.94f; int what = -1; float size = 1;
                // the floor of a wood: ferns and tall grass, a bush, a few mushrooms
                if (deep && k < .35f) { if (e < .42f) { what = 3 + r.Next(3); size = 1.7f + (float)r.NextDouble() * 1.1f; } else if (e < .47f) { what = 9 + r.Next(3); size = .35f + (float)r.NextDouble() * .4f; } else if (e < .58f) { what = 6 + r.Next(3); size = .9f + (float)r.NextDouble(); } } else
                if (g.r > .45f && e < .07f) { what = 9 + r.Next(3); size = .55f + (float)r.NextDouble() * .75f; } else if (f > .60f && e < .75f || road < 6 && e < .28f) { what = r.Next(3); size = 1.0f + (float)r.NextDouble() * .7f; } else if (e < .20f) { what = 3 + r.Next(3); size = 1.3f + (float)r.NextDouble() * .8f; } else if (e > (g.a > .4f ? .86f : .965f)) { what = 6 + r.Next(3); size = 1.1f + (float)r.NextDouble() * .9f; } if (what < 0) continue;
                // the flowers of one place are of one kind of colour
                what += 12 * (int)(Noise(x * .013f, z * .013f, 17) * 3.99f); if (herbs[what] == null) continue; var m = Matrix4x4.TRS(new Vector3(x, Ground(x, z) - .03f, z), Quaternion.Euler(0, (float)r.NextDouble() * 360, 0), Vector3.one * size); if (M.Count == 0) b.box = new Bounds(m.GetColumn(3), Vector3.one * 3); else b.box.Encapsulate(new Bounds(m.GetColumn(3), Vector3.one * 3)); M.Add(m); K.Add(what);
            }
            b.m = M.ToArray(); b.k = K.ToArray(); beds[Key(cx, cz)] = b;
        }
        void DrawMeadow(Camera cam, bool all)
        {
            var eye = cam.transform.position; float high = eye.y - Ground(eye.x, eye.z);
            if (blades && high < GrassFar)
            {
                int R = Mathf.CeilToInt(GrassFar / Side) + 1, ex = Mathf.FloorToInt(eye.x / Side), ez = Mathf.FloorToInt(eye.z / Side), left = all ? 999 : 5; old.Clear(); foreach (var q in lawn) if (Mathf.Abs(q.Value.x - ex) > R + 1 || Mathf.Abs(q.Value.z - ez) > R + 1) old.Add(q.Key); foreach (var k in old) { if (lawn[k].slot >= 0) slots.Push(lawn[k].slot); lawn.Remove(k); }
                for (int ring = 0; ring <= R && left > 0; ring++) for (int j = -ring; j <= ring && left > 0; j++) for (int i = -ring; i <= ring && left > 0; i += Mathf.Abs(j) == ring ? 1 : Mathf.Max(1, ring * 2)) { if ((i * i + j * j) * Side * Side > (GrassFar + 9) * (GrassFar + 9) || lawn.ContainsKey(Key(ex + i, ez + j)) || slots.Count == 0) continue; GrowPatch(ex + i, ez + j); left--; }
                var H = Fight.P; blades.SetVector("_GrassHero", H != null && H.rig != null && H.rig.root ? (Vector4)H.rig.root.position + new Vector4(0, 0, 0, .85f) : new Vector4(0, -99, 0, .1f));
                foreach (var q in lawn.Values)
                {
                    if (q.slot < 0) continue; float d = Mathf.Sqrt(q.box.SqrDistance(eye)); if (d > GrassFar) continue; int l = d < 11 ? 0 : d < 27 ? 1 : 2; float keep = Mathf.Lerp(1, .55f, Mathf.InverseLerp(18, GrassFar, d)); q.block.SetVector("_Grass", new Vector4(keep >= .999f ? 2 : keep, l == 0 ? .016f : l == 1 ? .028f : .052f, GrassFar, .62f));
                    Graphics.RenderMeshPrimitives(new RenderParams(blades) { worldBounds = q.box, matProps = q.block, shadowCastingMode = ShadowCastingMode.Off, receiveShadows = true }, l == 0 ? gNear : l == 1 ? gMid : gFar, 0, Mathf.Clamp(Mathf.CeilToInt(q.n * keep), 1, q.n));
                }
            }
            if (herbs == null || high > BedFar) return; { int R = Mathf.CeilToInt(BedFar / BedSide), ex = Mathf.FloorToInt(eye.x / BedSide), ez = Mathf.FloorToInt(eye.z / BedSide), left = all ? 999 : 1; old.Clear(); foreach (var q in beds) if (Mathf.Abs(q.Value.x - ex) > R + 1 || Mathf.Abs(q.Value.z - ez) > R + 1) old.Add(q.Key); foreach (var k in old) beds.Remove(k); for (int j = -R; j <= R; j++) for (int i = -R; i <= R; i++) if (left > 0 && !beds.ContainsKey(Key(ex + i, ez + j))) { GrowBed(ex + i, ez + j); left--; } }
            foreach (var b in beds.Values) { if (b.m.Length == 0 || Mathf.Sqrt(b.box.SqrDistance(eye)) > BedFar || !GeometryUtility.TestPlanesAABB(planes, b.box)) continue; for (int i = 0; i < b.m.Length; i++) { float d = Vector3.Distance(eye, b.m[i].GetColumn(3)); if (d < BedFar * (b.k[i] % 12 < 3 ? 1 : .8f)) herbs[b.k[i]].k.Add(ref b.m[i]); } } foreach (var h in herbs) if (h != null) one.Add(h.k); Draw(one, eye); one.Clear();
        }
        readonly List<Kind> one = new List<Kind>();
        // a handful of blades, as in Grass.cs
        Mesh Tuft(int n, int parts, int seed)
        {
            var r = new System.Random(seed); int v = parts * 2 + 1, k = 0; var P = new Vector3[n * v]; var U = new Vector4[n * v]; var I = new int[n * (parts * 2 - 1) * 3];
            for (int b = 0; b < n; b++) { float a = b * 2.4f, q = .20f * Mathf.Sqrt((b + .5f) / n), c = (float)r.NextDouble(), lean = (float)r.NextDouble(); var root = new Vector3(Mathf.Sin(a) * q, Mathf.Cos(a) * q, a + (float)(r.NextDouble() - .5) * 1.6f); int f = b * v; for (int i = 0; i < v; i++) { P[f + i] = root; U[f + i] = new Vector4(i == v - 1 ? 1 : (i / 2) / (float)parts, i == v - 1 ? 0 : i % 2 == 0 ? -1 : 1, c, lean); } for (int i = 0; i < parts; i++) { int e = f + i * 2; I[k++] = e; I[k++] = e + 1; I[k++] = e + 2; if (i < parts - 1) { I[k++] = e + 1; I[k++] = e + 3; I[k++] = e + 2; } } }
            var m = new Mesh { name = "Meadow " + n }; m.vertices = P; m.SetUVs(0, U); m.triangles = I; m.bounds = new Bounds(Vector3.zero, Vector3.one); m.UploadMeshData(true); made.Add(m); return m;
        }

        // the air: clear over the wide land, a little thicker inside the walls
        void Air(Vector3 eye) { var a = Shader.GetGlobalVector("_SpireAir"); a.w = Mathf.Lerp(.0045f, Mathf.Lerp(.00120f, .00050f, Mathf.InverseLerp(60, 500, eye.y)), Mathf.InverseLerp(-55, -125, eye.z - Mathf.Max(0, Mathf.Abs(eye.x) - 40) - Mathf.Max(0, eye.y - 12))); Shader.SetGlobalVector("_SpireAir", a); if (Game.Now == Mode.City) Shader.SetGlobalVector("_SpireSky", new Vector4(0, 0, 0, 0)); if (Game.Now == Mode.City) Shader.SetGlobalColor("_SpireLow", Color.Lerp(new Color(1, .90f, .82f), new Color(.80f, .89f, 1), Mathf.InverseLerp(40, 260, eye.y) + Mathf.InverseLerp(-6, -20, eye.y))); }
        // after a jump of the camera: everything at once instead of bit by bit
        public bool Jumped = true; Vector3 last;
        void LateUpdate()
        {
            var cam = Camera.main; if (!cam || H == null) return; var eye = cam.transform.position; bool all = Jumped || (eye - last).sqrMagnitude > 900; Jumped = false; last = eye; int n = things.Count, k = all ? n : Mathf.Max(1, n / 12); for (int i = 0; i < k; i++) { turn = (turn + 1) % n; Grade(things[turn], eye); } Air(eye); DrawForest(cam); DrawCrops(cam); DrawMeadow(cam, all); Doors(); Sky(eye);
        }
        void OnDestroy() { buf?.Dispose(); buf = null; foreach (var m in made) if (m) Destroy(m); if (I == this) I = null; }
    }
}
