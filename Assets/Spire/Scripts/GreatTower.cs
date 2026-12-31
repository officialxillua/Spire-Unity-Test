// The new great tower (30 December): about 3000 metres high, in the colours of the old one, with side towers, balconies, waterfalls, three split rings that turn round it, and crystals that float beside it.
//   GreatTower.On     false brings the old tower back exactly as it was: its files are all still there, nothing of them was changed. Set Wanted to false below and start the game
//   GreatTower.Build  hides the old tower, the ruined court before its door and the gate at its back, sets the new ones. Called by Isle.Make after the models stand
//   GreatTower.Floor  the paving of the court; Solids: what one cannot walk through; Gone: where trees made room
// Resources/SpireGreat: a, b (the pieces, in one to three grades: near, middle, far. The lower floors are cut into eight slices, "_all" is such a floor whole, from far off), water (falls and basins), float (where crystals float).
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace SpireTest
{
    public class GreatTower : MonoBehaviour
    {
        const bool Wanted = true; const string Dir = "SpireGreat/"; const float Z = -864, Far = 4200;
        static bool read, on;
        public static bool On { get { if (!read) Read(); return on; } }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void Again() { read = on = false; }
        static byte[] File(string n) { var t = Resources.Load<TextAsset>(Dir + n); if (!t) throw new Exception("Spire: " + Dir + n + " is missing"); var d = t.bytes; Resources.UnloadAsset(t); return d; }
        static void Read()
        {
            read = true; on = false; if (!Wanted) return; try { foreach (var n in new[] { "SpireIsle", "SpireMotes" }) { var s = Resources.Load<Shader>("SpireShaders/" + n); if (!s || !s.isSupported) throw new Exception("the shader " + n + " does not run here"); } foreach (var n in new[] { "a", "b", "water", "float" }) if (!Resources.Load<TextAsset>(Dir + n)) throw new Exception(Dir + n + " is missing"); on = true; }
            catch (Exception e) { Debug.LogError("Spire: the old tower stays. " + e.Message); }
        }

        // ---- the ground ----
        // the court before the steps, and the short way out of it through the arch. x and z as in the world
        public static bool Court(float x, float z) { z -= Z; x = Mathf.Abs(x); return z > 171.2f && (z < 204.8f && x < 20.2f || z < 217.2f && x < 6.4f) && On; }
        public static float Floor(float x, float z) { return Court(x, z) ? .11f : -1000; }
        public static bool Gone(float x, float z) { z -= Z; x = Mathf.Abs(x); return On && (z > 165 && z < 211 && x < 29 || z > 200 && z < 238 && x < 11 || x * x + z * z < 155 * 155); }
        // no grass under stone
        public static void Level(byte[] bare, int w, int h, float X0, float Z0, float S)
        {
            if (!On) return; for (int j = Mathf.Max(0, (int)((Z - 156 - Z0) / S)); j < h && Z0 + j * S < Z + 220; j++) for (int i = Mathf.Max(0, (int)((-156 - X0) / S)); i < w && X0 + i * S < 156; i++) { float x = X0 + i * S, z = Z0 + j * S; if (Gone(x, z)) bare[j * w + i] |= 1; float q = z - Z; if (x * x + q * q < 141 * 141 || q > 100 && q < 173 && Mathf.Abs(x) < 63 || Court(x, z) || Court(x * .96f, z - 1)) bare[j * w + i] |= 2; }
        }
        // side towers and basins, by their way round from the door (degrees)
        static readonly float[] Side = { 47, -47, 91, -91, 135, -135 }, Pools = { 69, -69, 113, -113, 158, -158 };
        public static void Solids(ref float[] solid)
        {
            if (!On) return; var S = new List<float>(); for (int i = 0; i + 3 < solid.Length; i += 4)
            {
                float x = solid[i], z = solid[i + 1] - Z; if (Gone(x, z + Z) && !(Mathf.Abs(x) > 21 && z < 173)) { if (!(Mathf.Abs(x) < 12 && z > 150 && z < 160)) continue; } if (z < -140 && z > -200 && Mathf.Abs(x) < 8) continue; for (int k = 0; k < 4; k++) S.Add(solid[i + k]);
            }
            Action<float, float, float, float> put = (x, z, r, h) => { S.Add(x); S.Add(z + Z); S.Add(r); S.Add(h); }; put(0, 0, 139.6f, 40); foreach (var q in Side) { float t = q * Mathf.Deg2Rad; put(Mathf.Sin(t) * 131.5f, Mathf.Cos(t) * 131.5f, 16.8f, 60); } foreach (var q in Pools) { float t = q * Mathf.Deg2Rad; put(Mathf.Sin(t) * 138.6f, Mathf.Cos(t) * 138.6f, 9.6f, 2); }
            for (int s = -1; s < 2; s += 2) { put(s * 51.5f, 155.5f, 9.6f, 60); put(s * 36.5f, 154, 8.6f, 60); put(s * 31.6f, 157.2f, 4.4f, 60); put(s * 20, 152, 5.4f, 60); put(s * 13.5f, 191.4f, 4.35f, 14); put(s * 6.3f, 207, 1.7f, 10); put(s * 5.9f, 194, .8f, 3); put(s * 5.9f, 200.5f, .8f, 3); }
            solid = S.ToArray();
        }
        // how broad the tower is every 100 metres of its height, with its rings: the clouds keep that far off
        public static readonly float[] Breadth = { 150, 150, 135, 130, 180, 178, 100, 94, 88, 82, 78, 118, 90, 72, 68, 64, 62, 60, 58, 60, 84, 60, 54, 52, 54, 58, 58 };

        // ---- the water ----
        public static void Falls(List<Vector3> P, List<Vector3> U, List<int> T, bool pools)
        {
            var water = File("water"); int nv = BitConverter.ToInt32(water, 0), ni = BitConverter.ToInt32(water, 4), nj = BitConverter.ToInt32(water, 8), o = 12; for (int i = 0; i < nv; i++, o += 24) { P.Add(new Vector3(BitConverter.ToSingle(water, o), BitConverter.ToSingle(water, o + 4), BitConverter.ToSingle(water, o + 8) + Z)); U.Add(new Vector3(BitConverter.ToSingle(water, o + 12), BitConverter.ToSingle(water, o + 16), BitConverter.ToSingle(water, o + 20))); }
            if (pools) o += ni * 4; for (int i = 0; i < (pools ? nj : ni); i++, o += 4) T.Add(BitConverter.ToInt32(water, o));
        }

        // ---- building ----
        class Part { public MeshFilter f; public MeshRenderer r; public Mesh[] m; public Bounds box; public int now = -1; public float[] to; public Part all; public bool whole; public float way, half = -1, inner, outer; } const float Slices = 650; class Crystal { public Transform t; public MeshFilter f; public bool far; public float y, way, off, size, band; }
        readonly List<UnityEngine.Object> made = new List<UnityEngine.Object>(); readonly List<Part> parts = new List<Part>(); readonly List<Crystal> crystals = new List<Crystal>(); readonly Transform[] rings = new Transform[3]; Material motes, glow; Mesh[] crystal; Vector3 last; bool looked;
        static readonly float[] RingY = { 436, 1140, 2064 }, RingS = { 1, .66f, .46f }, RingV = { .075f, -.094f, .112f };
        static readonly VertexAttributeDescriptor[] Lay = { new VertexAttributeDescriptor(VertexAttribute.Position, VertexAttributeFormat.Float32, 3), new VertexAttributeDescriptor(VertexAttribute.Normal, VertexAttributeFormat.SNorm8, 4), new VertexAttributeDescriptor(VertexAttribute.Color, VertexAttributeFormat.UNorm8, 4) };
        public static void Build(Transform up)
        {
            if (!On) return; var w = System.Diagnostics.Stopwatch.StartNew(); var g = new GameObject("Great tower, new"); g.transform.SetParent(up, false); g.transform.localPosition = new Vector3(0, 0, Z); var me = g.AddComponent<GreatTower>();
            // first all that can fail, then the old one goes
            try { me.Raise(); } catch (Exception e) { Debug.LogException(e); on = false; Destroy(g); return; }
            int n = 0; var old = up.Find("Models"); if (old) foreach (Transform t in old) { var p = t.localPosition; string s = t.name; if (s == "tower0" || s == "tower3" || s == "tower4" || s == "part140" || s == "bridges10" || s.StartsWith("c:") && Mathf.Abs(p.x) < 20 && p.z > Z + 175 && p.z < Z + 205) { t.gameObject.SetActive(false); n++; } }
            Debug.Log("Spire: the great tower stands, " + w.ElapsedMilliseconds + " ms, " + n + " old pieces put away");
        }
        void Read(byte[] d, Dictionary<string, Mesh[]> to)
        {
            int c = BitConverter.ToInt32(d, 0), o = 4; for (int i = 0; i < c; i++)
            {
                int l = d[o]; string n = System.Text.Encoding.ASCII.GetString(d, o + 1, l); o += 1 + l; var M = new Mesh[BitConverter.ToInt32(d, o)]; o += 4; for (int k = 0; k < M.Length; k++)
                {
                    int nv = BitConverter.ToInt32(d, o), ni = BitConverter.ToInt32(d, o + 4); o += 8; var m = new Mesh { name = "Great tower " + n + " " + k, indexFormat = nv > 65535 ? IndexFormat.UInt32 : IndexFormat.UInt16 }; made.Add(m); m.SetVertexBufferParams(nv, Lay); m.SetVertexBufferData(d, o, 0, nv * 20, 0, MeshUpdateFlags.DontRecalculateBounds); o += nv * 20;
                    var I = new int[ni]; Buffer.BlockCopy(d, o, I, 0, ni * 4); o += ni * 4; m.SetTriangles(I, 0, false); m.RecalculateBounds(); m.UploadMeshData(true); M[k] = m;
                }
                to[n] = M;
            }
        }
        Material Mat(string s, string n) { var m = new Material(Resources.Load<Shader>("SpireShaders/" + s)) { name = n }; made.Add(m); return m; }
        // to: up to what distance each grade is shown, the last one from there on
        Part Put(string n, Mesh[] m, Material a, bool shade, params float[] to)
        {
            var g = new GameObject(n); g.transform.SetParent(transform, false); var p = new Part { f = g.AddComponent<MeshFilter>(), m = m, to = to }; p.f.sharedMesh = m[p.now = m.Length - 1]; var r = p.r = g.AddComponent<MeshRenderer>(); r.sharedMaterial = a; r.shadowCastingMode = shade ? ShadowCastingMode.On : ShadowCastingMode.Off; p.box = m[0].bounds; p.box.center += transform.position; parts.Add(p); return p;
        }
        // a floor in eight slices. inner: how thick the tower is behind it, outer: how far it stands out
        void Floor(string n, Dictionary<string, Mesh[]> M, Material a, float near, float inner, float outer) { var all = Put(n, M[n + "_all"], a, false); all.whole = true; for (int i = 0; i < 8; i++) { var p = Put(n + " " + i, M[n + "_" + i], a, false, near); p.all = all; Turned(p, i * 45, 22.5f, inner, outer); } }
        static void Turned(Part p, float way, float half, float inner, float outer) { p.way = way; p.half = half; p.inner = inner; p.outer = outer; }
        // can the eye see this side of the tower, or does the tower itself stand before it (from high up one looks over it, so then all is shown)
        static bool Faces(Part p, Vector3 e) { if (p.half < 0 || e.y > 150) return true; float x = e.x, z = e.z - Z, d = Mathf.Sqrt(x * x + z * z); return d <= p.outer + 1 || Mathf.Abs(Mathf.DeltaAngle(Mathf.Atan2(x, z) * Mathf.Rad2Deg, p.way)) < (Mathf.Acos(p.inner / d) + Mathf.Acos(p.inner / p.outer)) * Mathf.Rad2Deg + p.half + 3; }
        void Raise()
        {
            var M = new Dictionary<string, Mesh[]>(); Read(File("a"), M); Read(File("b"), M); var floats = File("float"); var stone = Mat("SpireIsle", "Great tower"); stone.SetFloat("_World", 1); stone.SetFloat("_Line", 0); motes = Mat("SpireMotes", "Motes of the tower"); motes.SetFloat("_Power", .9f); glow = Mat("SpireMotes", "Glow of the crystals"); glow.SetFloat("_Power", .34f);
            Floor("tier0", M, stone, 300, 97, 137); Floor("tier1", M, stone, 300, 82, 118); for (int i = 2; i < 9; i++) Put("tier" + i, M["tier" + i], stone, false, 650); Put("crown", M["crown"], stone, false, 900); Floor("foot", M, stone, 90, 117, 152);
            for (int i = 0; i < 6; i++) Turned(Put("side " + i, M["side" + i], stone, false, 150, 450), Side[i], 10, 82, 153); Turned(Put("gate", M["gate"], stone, false, 200, 700), 0, 27, 97, 180); Put("court", M["court"], stone, true, 70, 400);
            for (int i = 0; i < 3; i++) { float s = RingS[i]; var p = Put("ring " + i, M["ring"], stone, false, 260 * s, 750 * s); var t = rings[i] = p.f.transform; t.localPosition = new Vector3(0, RingY[i], 0); t.localScale = Vector3.one * s; p.box = new Bounds(transform.position + new Vector3(0, RingY[i] + 10 * s, 0), new Vector3(360, 120, 360) * s); }
            // the crystals, each with a soft light
            var quad = new Mesh { name = "Glow" }; made.Add(quad); quad.vertices = new Vector3[4]; quad.SetUVs(0, new List<Vector4> { new Vector4(-1, -1, 0, .78f), new Vector4(1, -1, 0, .78f), new Vector4(1, 1, 0, .78f), new Vector4(-1, 1, 0, .78f) }); quad.triangles = new[] { 0, 2, 1, 0, 3, 2 }; quad.bounds = new Bounds(new Vector3(0, .1f, 0), Vector3.one * 1.8f);
            for (int o = 0; o + 24 <= floats.Length; o += 24)
            {
                Func<int, float> f = k => BitConverter.ToSingle(floats, o + k * 4); var g = new GameObject("crystal"); g.transform.SetParent(transform, false); g.transform.localScale = Vector3.one * f(3); var cf = g.AddComponent<MeshFilter>(); cf.sharedMesh = (crystal = M["crystal"])[0]; var r = g.AddComponent<MeshRenderer>(); r.sharedMaterial = stone; r.shadowCastingMode = ShadowCastingMode.Off;
                var h = new GameObject("glow"); h.transform.SetParent(g.transform, false); h.transform.localPosition = new Vector3(0, .1f, 0); h.AddComponent<MeshFilter>().sharedMesh = quad; r = h.AddComponent<MeshRenderer>(); r.sharedMaterial = glow; r.shadowCastingMode = ShadowCastingMode.Off; crystals.Add(new Crystal { t = g.transform, f = cf, y = f(0), way = f(1), off = f(2), size = f(3), band = f(5) });
            }
            // the motes: all in one mesh, the shader leads them up
            const int N = 700; var P = new Vector3[N * 4]; var K = new List<Vector4>(N * 4); var I = new int[N * 6]; var dice = new System.Random(4); for (int i = 0; i < N; i++) { var p = new Vector3((float)dice.NextDouble(), (float)dice.NextDouble(), (float)dice.NextDouble()); for (int k = 0; k < 4; k++) { P[i * 4 + k] = p; K.Add(new Vector4(k == 1 || k == 2 ? 1 : -1, k > 1 ? 1 : -1, 1, .30f + .45f * p.z)); } int q = i * 6, v = i * 4; I[q] = v; I[q + 1] = v + 2; I[q + 2] = v + 1; I[q + 3] = v; I[q + 4] = v + 3; I[q + 5] = v + 2; }
            var air = new Mesh { name = "Motes" }; made.Add(air); air.vertices = P; air.SetUVs(0, K); air.triangles = I; air.bounds = new Bounds(new Vector3(0, 1350, 0), new Vector3(480, 2720, 480)); air.UploadMeshData(true); var e = new GameObject("motes"); e.transform.SetParent(transform, false); e.AddComponent<MeshFilter>().sharedMesh = air; var er = e.AddComponent<MeshRenderer>(); er.sharedMaterial = motes; er.shadowCastingMode = ShadowCastingMode.Off;
            Move();
        }
        void Move()
        {
            // everybody sees the same: it follows from the time of the day of the world alone
            float t = Time.time; for (int i = 0; i < 3; i++) if (rings[i]) rings[i].localRotation = Quaternion.Euler(0, (float)((i * 63.0 + t * RingV[i] * Mathf.Rad2Deg) % 360), 0);
            foreach (var c in crystals) { float d = (int)c.band % 2 == 0 ? 1 : -1, w = c.way + d * t * (.030f + .006f * c.band); c.t.localPosition = new Vector3(Mathf.Sin(w) * c.off, c.y + Mathf.Sin(t * .55f + c.way * 5) * c.size * .13f, Mathf.Cos(w) * c.off); c.t.localRotation = Quaternion.Euler(0, (t * .22f * d + c.way * 3) * Mathf.Rad2Deg % 360, 0); } motes.SetFloat("_Clock", t);
        }
        void LateUpdate()
        {
            Move(); var c = Camera.main; if (!c) return; if (c.farClipPlane < Far) c.farClipPlane = Far; /* the top lies farther off than the eye of the game used to see */ var eye = c.transform.position;
            if (looked && (eye - last).sqrMagnitude < .25f) return; looked = true; last = eye;
            foreach (var p in parts)
            {
                bool show = p.whole ? p.box.SqrDistance(eye) >= Slices * Slices : (p.all == null || p.all.box.SqrDistance(eye) < Slices * Slices) && Faces(p, eye); if (p.r.enabled != show) p.r.enabled = show; if (!show || p.m.Length < 2) continue;
                float d = Mathf.Sqrt(p.box.SqrDistance(eye)); int l = 0; while (l < p.to.Length && l < p.m.Length - 1 && d > p.to[l] * (p.now <= l ? 1.06f : 1)) l++; if (l != p.now) p.f.sharedMesh = p.m[p.now = l];
            }
            foreach (var k in crystals) { bool far = (k.t.position - eye).magnitude > k.size * 13; if (far != k.far) { k.far = far; k.f.sharedMesh = crystal[far ? 1 : 0]; } }
        }
        void OnDestroy() { foreach (var m in made) if (m) Destroy(m); }
    }
}
