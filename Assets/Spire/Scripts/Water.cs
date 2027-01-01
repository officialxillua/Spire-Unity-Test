// All water of the game. One look for all of it, chosen by Dalton in the viewer: clarity 100, foam 80, wave size 27. Waves may never be larger than 49.
//   Water.City       the pools, cascades and garden fountains of the town and the palace (the great fountain has its own file, Fountain.cs)
//   Water.Drown      the sea round level 4, with a bed of sand under it so that the corals can be seen
//   Water.Sea        open water with real waves anywhere else: an ocean, a lake, a beach
// Use Water.Pools, Water.Sea or the shaders Spire/Water and Spire/Sea for any new water, so that it follows the same numbers.
using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.Rendering;

namespace SpireTest
{
    public static class Water
    {
        public const float LargestWaves = 49;
        static float waves = 27, clarity = 100, foam = 80;
        public static float Waves { get { return waves; } set { waves = Mathf.Clamp(value, 0, LargestWaves); Apply(); } }
        public static float Clarity { get { return clarity; } set { clarity = Mathf.Clamp(value, 0, 100); Apply(); } }
        public static float Foam { get { return foam; } set { foam = Mathf.Clamp(value, 0, 100); Apply(); } }
        // how high the waves of open water stand (metres, root mean square)
        public static float Height { get { return .06f + .66f * Mathf.Pow(Mathf.Min(waves, LargestWaves) / 100, 1.25f); } }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        public static void Apply() { Shader.SetGlobalVector("_SpireWaterSet", new Vector4(.45f + Mathf.Min(waves, LargestWaves) / 100 * 1.1f, Mathf.Pow(2.4f, (62 - clarity) / 38), foam / 50, 1)); }

        static readonly Texture2D[] pics = new Texture2D[3]; static readonly string[] file = { "normal", "pattern", "net" }, slot = { "_Nor", "_Pat", "_Net" };
        // the three pictures that all water shares
        public static bool Dress(Material m)
        {
            for (int i = 0; i < 3; i++)
            {
                if (!pics[i]) { var p = Resources.Load<TextAsset>("SpireWater/" + file[i]); if (!p) { Debug.LogWarning("Spire: SpireWater/" + file[i] + " is missing"); return false; } pics[i] = new Texture2D(2, 2, TextureFormat.RGBA32, true, true) { name = "Water " + file[i], wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Trilinear, anisoLevel = 4 }; pics[i].LoadImage(p.bytes, true); }
                m.SetTexture(slot[i], pics[i]);
            }
            return true;
        }
        static readonly Material[] kinds = new Material[4];
        // 0 pools, 1 sheets, 2 jets, 3 drops and lights
        static Material[] Kinds()
        {
            var s = Resources.Load<Shader>("SpireShaders/SpireWater"); if (!s || !s.isSupported) return null; for (int k = 0; k < 4; k++)
            {
                if (kinds[k]) continue; var m = new Material(s) { name = "Water " + k, renderQueue = k == 0 ? 2990 : 3000 + k }; if (!Dress(m)) return null; m.SetFloat("_Kind", k); m.SetFloat("_Zw", k == 0 ? 1 : 0);
                m.SetFloat("_Src", (float)(k == 0 || k == 3 ? BlendMode.One : BlendMode.SrcAlpha)); m.SetFloat("_Dst", (float)(k == 0 ? BlendMode.Zero : k == 3 ? BlendMode.One : BlendMode.OneMinusSrcAlpha)); kinds[k] = m;
            }
            return kinds;
        }
        // a file of pools, sheets, jets and drops out of Resources/SpireWater
        public static GameObject Pools(string name, Transform up, string call)
        {
            var t = Resources.Load<TextAsset>("SpireWater/" + name); var mats = Kinds(); if (!t || mats == null) { Debug.LogWarning("Spire: old water stays, " + (!t ? "SpireWater/" + name + " is missing" : "this graphics card cannot draw the new one")); return null; }
            var d = t.bytes; if (d.Length < 24 || BitConverter.ToInt32(d, 0) != 0x544e4f46) { Debug.LogError("Spire: SpireWater/" + name + " is damaged"); return null; } int n = BitConverter.ToInt32(d, 4), o = 24;
            var P = new Vector3[n]; var N = new Vector3[n]; var U = new Vector4[n]; var E = new Vector4[n]; var r = new float[n * 14]; Buffer.BlockCopy(d, o, r, 0, n * 56); o += n * 56;
            for (int i = 0, k = 0; i < n; i++, k += 14) { P[i] = new Vector3(r[k], r[k + 1], r[k + 2]); N[i] = new Vector3(r[k + 3], r[k + 4], r[k + 5]); U[i] = new Vector4(r[k + 6], r[k + 7], r[k + 8], r[k + 9]); E[i] = new Vector4(r[k + 10], r[k + 11], r[k + 12], r[k + 13]); }
            var mesh = new Mesh { name = call }; mesh.vertices = P; mesh.normals = N; mesh.SetUVs(0, U); mesh.SetUVs(1, E); mesh.subMeshCount = 4;
            for (int k = 0; k < 4; k++) { var I = new int[BitConverter.ToInt32(d, 8 + k * 4)]; Buffer.BlockCopy(d, o, I, 0, I.Length * 4); o += I.Length * 4; mesh.SetTriangles(I, k); }
            mesh.RecalculateBounds(); var b = mesh.bounds; b.Expand(3); mesh.bounds = b; var g = new GameObject(call); g.transform.SetParent(up, false); g.AddComponent<MeshFilter>().sharedMesh = mesh; g.AddComponent<Gone>().mesh = mesh;
            var q = g.AddComponent<MeshRenderer>(); q.sharedMaterials = mats; q.shadowCastingMode = ShadowCastingMode.Off; q.receiveShadows = true; return g;
        }
        public static Mesh Without(Mesh old, int[] cuts)
        {
            var gone = new bool[old.vertexCount]; for (int i = 0; i + 1 < cuts.Length; i += 2) for (int v = cuts[i]; v < Mathf.Min(gone.Length, cuts[i] + cuts[i + 1]); v++) gone[v] = true;
            var m = UnityEngine.Object.Instantiate(old); m.name = old.name; var box = m.bounds; var I = m.triangles; int n = 0; for (int i = 0; i < I.Length; i += 3) if (!gone[I[i]]) { I[n] = I[i]; I[n + 1] = I[i + 1]; I[n + 2] = I[i + 2]; n += 3; }
            Array.Resize(ref I, n); m.triangles = I; m.bounds = box; return m;
        }

        [Serializable] class Old { public string mesh; public int verts; public int[] cuts; }
        [Serializable] class Olds { public Old[] meshes; }
        public static void City(Transform city)
        {
            if (!city || city.Find("City water")) return; var t = Resources.Load<TextAsset>("SpireWater/pools_cut"); if (!t) { Debug.LogWarning("Spire: SpireWater/pools_cut is missing"); return; }
            var all = JsonUtility.FromJson<Olds>(t.text).meshes; var at = new Dictionary<string, MeshFilter>(); foreach (var f in city.GetComponentsInChildren<MeshFilter>(true)) if (f.sharedMesh && !at.ContainsKey(f.name)) at[f.name] = f;
            foreach (var o in all) { MeshFilter f; if (!at.TryGetValue(o.mesh, out f) || f.sharedMesh.vertexCount != o.verts || !f.sharedMesh.isReadable) { Debug.LogWarning("Spire: " + o.mesh + " has changed since its water was counted, so the old water of the city stays. SpireWater/pools_cut.json needs a new count."); return; } }
            if (!Pools("pools", city, "City water")) return; foreach (var o in all) { var f = at[o.mesh]; f.sharedMesh = Without(f.sharedMesh, o.cuts); }
        }

        // level 4, the drowned hall
        public static void Drown(Transform level)
        {
            Transform old = level.Find("Water"), coral = level.Find("Coral"); if (!old || level.Find("Sea")) return; if (!Sea(level, new Vector3(0, -3.15f, 0))) return;
            var r = old.GetComponent<MeshRenderer>(); if (r) r.enabled = false; if (coral) coral.localPosition += new Vector3(0, -.75f, 0);
            Color near = new Color(.93f, .87f, .72f), far = new Color(.45f, .66f, .70f); var bed = new GameObject("Sea bed"); bed.transform.SetParent(level, false);
            Geo.Put(Geo.Lathe(new[] { new Vector2(120, -13), new Vector2(60, -11), new Vector2(38, -8.2f), new Vector2(29, -5.6f) }, 64, far), bed.transform, Vector3.zero, false); Geo.Put(Geo.Lathe(new[] { new Vector2(29, -5.6f), new Vector2(24, -4.55f), new Vector2(18, -4.25f), new Vector2(12, -4.2f) }, 64, near), bed.transform, Vector3.zero, false);
            foreach (var q in bed.GetComponentsInChildren<MeshRenderer>()) q.shadowCastingMode = ShadowCastingMode.Off;
        }
        // open water at the height of "at". With a beach: a place on the shore line (x, z) and the way to land (x, z)
        public static GameObject Sea(Transform up, Vector3 at, Vector4 beach = default(Vector4))
        {
            var s = Resources.Load<Shader>("SpireShaders/SpireSea"); if (!s || !s.isSupported) { Debug.LogWarning("Spire: no sea here, " + (!s ? "SpireSea is missing" : "this graphics card cannot draw it")); return null; }
            var m = new Material(s) { name = "Sea" }; if (!Dress(m)) return null; m.SetVector("_Beach", beach); var g = new GameObject("Sea"); g.transform.SetParent(up, false); g.transform.localPosition = at; g.AddComponent<SeaWaves>().Fill(m); return g;
        }
        class Gone : MonoBehaviour { public Mesh mesh; void OnDestroy() { if (mesh) Destroy(mesh); } }
    }

    // One size of waves: N by N of them on a square of L metres that repeats. Each has its own speed; a Fourier transform adds them up (Tessendorf's method).
    // Foam is born where a crest folds over, stays on the water and thins out. Runs on another thread and touches nothing of Unity there.
    public class WaveField
    {
        readonly int n, size; readonly float len; readonly float[] a0, b0, w, kx, kz, cs, sn, tr, ti, hr, hi, dr, di, foam, next; readonly int[] rev; public readonly float[] move; public readonly byte[] lean; public readonly float power;
        public WaveField(int n, float len, float lo, float hi_, int seed)
        {
            this.n = n; this.len = len; size = n * n; a0 = new float[size]; b0 = new float[size]; w = new float[size]; kx = new float[size]; kz = new float[size]; hr = new float[size]; hi = new float[size]; dr = new float[size]; di = new float[size]; foam = new float[size]; next = new float[size]; move = new float[size * 4]; lean = new byte[size * 4]; cs = new float[n / 2]; sn = new float[n / 2]; tr = new float[n]; ti = new float[n]; rev = new int[n];
            var r = new System.Random(seed); Func<double> bell = () => Math.Sqrt(-2 * Math.Log(1 - r.NextDouble())) * Math.Cos(2 * Math.PI * r.NextDouble()); double dk = 2 * Math.PI / len, v = 0;
            for (int j = 0; j < n; j++) for (int i = 0; i < n; i++)
            {
                double x = (i < n / 2 ? i : i - n) * dk, z = (j < n / 2 ? j : j - n) * dk, k = Math.Sqrt(x * x + z * z); if (k < 1e-6 || k < lo || k >= hi_) continue; int q = j * n + i; kx[q] = (float)(x / k); kz[q] = (float)(z / k); w[q] = (float)Math.Sqrt(9.81 * k);
                double c = (x * .38 + z * .925) / k, way = c > 0 ? Math.Pow(c, k < 1 ? 3 : 1.6) : .03 * c * c, a = Math.Sqrt(Math.Exp(-1.25 * (.4 / k) * (.4 / k)) / Math.Pow(k, 3.7) * way) * dk; a0[q] = (float)(bell() * a); b0[q] = (float)(bell() * a); v += a * a * 2;
            }
            power = (float)v; int bits = 0; while (1 << bits < n) bits++; for (int i = 0; i < n; i++) { int a = 0; for (int b = 0; b < bits; b++) if ((i >> b & 1) != 0) a |= 1 << (bits - 1 - b); rev[i] = a; } for (int i = 0; i < n / 2; i++) { cs[i] = (float)Math.Cos(2 * Math.PI * i / n); sn[i] = (float)Math.Sin(2 * Math.PI * i / n); }
        }
        void Line(float[] R, float[] I, int o, int st)
        {
            for (int i = 0; i < n; i++) { int q = o + rev[i] * st; tr[i] = R[q]; ti[i] = I[q]; }
            for (int s = 2; s <= n; s *= 2) { int h = s / 2, m = n / s; for (int i = 0; i < n; i += s) for (int j = 0, k = 0; j < h; j++, k += m) { int a = i + j, b = a + h; float x = tr[b] * cs[k] - ti[b] * sn[k], y = tr[b] * sn[k] + ti[b] * cs[k]; tr[b] = tr[a] - x; ti[b] = ti[a] - y; tr[a] += x; ti[a] += y; } }
            for (int i = 0; i < n; i++) { int q = o + i * st; R[q] = tr[i]; I[q] = ti[i]; }
        }
        void Add(float[] R, float[] I) { for (int j = 0; j < n; j++) Line(R, I, j * n, 1); for (int i = 0; i < n; i++) Line(R, I, i, n); }
        public void Run(double t, float dt, float g, float chop, float fold)
        {
            for (int j = 0; j < n; j++) for (int i = 0; i < n; i++)
            {
                int q = j * n + i; float f0 = w[q]; if (f0 == 0) { hr[q] = hi[q] = dr[q] = di[q] = 0; continue; } int m = (n - j) % n * n + (n - i) % n; double an = f0 * t % (2 * Math.PI); float c = (float)Math.Cos(an), s = -(float)Math.Sin(an), a = a0[q], b = b0[q], e = a0[m], f = -b0[m], x = (a * c - b * s + e * c + f * s) * g, y = (a * s + b * c - e * s + f * c) * g, X = kx[q] * chop, Z = kz[q] * chop;
                hr[q] = x; hi[q] = y; dr[q] = y * X + x * Z; di[q] = -x * X + y * Z;
            }
            Add(hr, hi); Add(dr, di); int n1 = n - 1; float u = n / len / 2, keep = (float)Math.Exp(-dt / 3.1), soft = Math.Min(.35f, dt * 2.2f);
            for (int j = 0; j < n; j++)
            {
                int jm = ((j - 1) & n1) * n, jp = ((j + 1) & n1) * n, jj = j * n; for (int i = 0; i < n; i++)
                {
                    int q = jj + i, l = jj + ((i - 1) & n1), r = jj + ((i + 1) & n1), d = jm + i, p = jp + i, Q = q * 4; float xx = (dr[r] - dr[l]) * u, zz = (di[p] - di[d]) * u, xz = (dr[p] - dr[d]) * u, J = (1 + xx) * (1 + zz) - xz * xz, sx = (hr[r] - hr[l]) * u / Math.Max(.35f, 1 + xx), sz = (hr[p] - hr[d]) * u / Math.Max(.35f, 1 + zz);
                    float b = Math.Min(1, Math.Max(0, (fold - J) * 3.2f)), o = foam[q], av = (foam[l] + foam[r] + foam[d] + foam[p]) * .25f, f = Math.Max(b, (o + (av - o) * soft) * keep); next[q] = f; move[Q] = dr[q]; move[Q + 1] = hr[q]; move[Q + 2] = di[q]; move[Q + 3] = f; lean[Q] = Byte(128 + sx * 85); lean[Q + 1] = Byte(128 + sz * 85); lean[Q + 2] = Byte(f * 255); lean[Q + 3] = Byte(b * 255);
                }
            }
            Array.Copy(next, foam, size);
        }
        static byte Byte(float v) { return (byte)(v < 0 ? 0 : v > 255 ? 255 : v); }
        // how high the water stands at a place, and how far it is pushed aside there
        public Vector3 At(float x, float z)
        {
            int n1 = n - 1; float a = (float)(x / len - Math.Floor(x / len)) * n - .5f, b = (float)(z / len - Math.Floor(z / len)) * n - .5f; int i = (int)Math.Floor(a), j = (int)Math.Floor(b); float s = a - i, t = b - j; var o = Vector3.zero;
            for (int k = 0; k < 4; k++) { int q = (((j + (k >> 1)) & n1) * n + ((i + (k & 1)) & n1)) * 4; float f = ((k & 1) == 1 ? s : 1 - s) * ((k >> 1) == 1 ? t : 1 - t); o += new Vector3(move[q], move[q + 1], move[q + 2]) * f; } return o;
        }
    }

    // the surface of a sea: a net of corners that is fine near the camera and coarse far away, and goes with it
    public class SeaWaves : MonoBehaviour
    {
        static WaveField far, near; static Task work; static double clock; static float gap; static int users, drawn = -1; static bool ready; static Texture2D moveA, moveB, leanA, leanB; static Mesh net; Material mat; Transform eye; float level;

        /// every sheet of water with waves there is, lake or sea (Otto, step 09: Unseen asks whether any of them can be drawn, because their shaders read the copy of the picture)
        public static readonly List<SeaWaves> All = new List<SeaWaves>();
        public void Fill(Material m)
        {
            mat = m; if (!All.Contains(this)) All.Add(this); if (far == null) { far = new WaveField(128, 71, .05f, 1.95f, 4711); near = new WaveField(64, 19, 1.95f, 99, 977); }
            if (!moveA) { moveA = Pic(128, false); moveB = Pic(64, false); leanA = Pic(128, true); leanB = Pic(64, true); } if (!net) net = Net(240, 190); if (!ready) { for (int i = 0; i < 24; i++) Step(.12f); ready = true; Show(); }
            m.SetTexture("_MoveA", moveA); m.SetTexture("_MoveB", moveB); m.SetTexture("_LeanA", leanA); m.SetTexture("_LeanB", leanB); gameObject.AddComponent<MeshFilter>().sharedMesh = net; var r = gameObject.AddComponent<MeshRenderer>(); r.sharedMaterial = m; r.shadowCastingMode = ShadowCastingMode.Off; r.receiveShadows = true;
        }
        static Texture2D Pic(int n, bool lean) { return new Texture2D(n, n, lean ? TextureFormat.RGBA32 : TextureFormat.RGBAFloat, lean, true) { name = lean ? "Sea lean" : "Sea move", wrapMode = TextureWrapMode.Repeat, filterMode = lean ? FilterMode.Trilinear : FilterMode.Bilinear, anisoLevel = lean ? 4 : 0 }; }
        static Mesh Net(int round, int rows)
        {
            var P = new Vector3[1 + round * rows]; var I = new List<int>(); for (int j = 0; j < rows; j++) { float r = .35f * Mathf.Pow(1100, j / (rows - 1f)) + j * .055f; for (int i = 0; i < round; i++) { float a = (i + j % 2 * .5f) / round * Mathf.PI * 2; P[1 + j * round + i] = new Vector3(Mathf.Cos(a) * r, 0, Mathf.Sin(a) * r); } }
            for (int i = 0; i < round; i++) { I.Add(0); I.Add(1 + (i + 1) % round); I.Add(1 + i); } for (int j = 0; j < rows - 1; j++) for (int i = 0; i < round; i++) { int a = 1 + j * round + i, b = 1 + j * round + (i + 1) % round; I.Add(a); I.Add(b); I.Add(a + round); I.Add(b); I.Add(b + round); I.Add(a + round); }
            var m = new Mesh { name = "Sea", indexFormat = IndexFormat.UInt32 }; m.vertices = P; m.SetTriangles(I.ToArray(), 0); m.bounds = new Bounds(Vector3.zero, new Vector3(900, 12, 900)); return m;
        }
        static void Step(float dt) { clock += dt; float g = Water.Height / Mathf.Sqrt(far.power * 2), f = Water.Foam / 50; Run(clock, dt, g, f); }
        static void Run(double t, float dt, float g, float f) { far.Run(t, dt, g, 1.2f, .50f + .17f * Math.Min(f, 1.6f)); near.Run(t, dt, g * .8f, 1, .30f + .16f * f); }
        static void Show() { moveA.SetPixelData(far.move, 0); moveA.Apply(false); moveB.SetPixelData(near.move, 0); moveB.Apply(false); leanA.SetPixelData(far.lean, 0); leanA.Apply(true); leanB.SetPixelData(near.lean, 0); leanB.Apply(true); Shader.SetGlobalVector("_SpireSeaSet", new Vector4(Water.Height, Water.Clarity / 100, Water.Foam / 50, (float)(clock % 3600))); }
        void LateUpdate()
        {
            using var mark_ = Mark_.Sea.Auto(); /* Otto 5/03: a mark for the profiler, nothing else */
            if (!mat) return; if (!eye) { var c = Camera.main; if (c) eye = c.transform; else return; } var p = transform.position; transform.position = new Vector3(eye.position.x, p.y, eye.position.z); transform.rotation = Quaternion.identity; if (drawn == Time.frameCount) return; drawn = Time.frameCount;
            // one step of the waves at a time on another thread; the picture takes the newest finished one
            gap += Mathf.Min(Time.deltaTime, .1f); if (work != null && !work.IsCompleted) return; if (work != null) { if (work.IsFaulted) { Debug.LogException(work.Exception); work = null; enabled = false; return; } Show(); }
            if (gap < .001f) return; float dt = gap; gap = 0; clock += dt; double t = clock; float g = Water.Height / Mathf.Sqrt(far.power * 2), f = Water.Foam / 50; work = Task.Run(() => Run(t, dt, g, f));
        }
        // how high the sea stands at a place of the world, for things that float
        public float HeightAt(float x, float z) { if (far == null) return transform.position.y; var a = far.At(x, z); a = far.At(x - a.x, z - a.z); return transform.position.y + a.y + near.At(x, z).y * .5f; }
        void OnDestroy() { All.Remove(this); if (mat) Destroy(mat); }
    }
}
