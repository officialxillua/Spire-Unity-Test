// People who stand further off get a simpler body (Owen, 30 December: the people of the city cost too many pictures a second). A person near the eye has more than a hundred thousand triangles, and each is drawn several times over: for the picture, the outline and the shadows.
// From some metres on nobody can see them. So points that lie closer together than about one and a half dots of the screen are drawn as one. Nothing has to be made beforehand: the simpler body is worked out beside the game from the finer one,
// once for each kind of body, outfit, helmet and hair, and holds the same bones, so that everybody goes on moving as before. The hero always keeps the fine one.
using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;

namespace SpireTest
{
    /// the simpler bodies of one person. Rig looks after it: Tend every picture, Free at the end
    public class PeopleFar
    {
        public static bool On = true; const int Steps = 2; static readonly float[] From = { 10, 24 }, Cell = { .014f, .036f }; // metres from the eye, and how coarse (metres on a body of the usual size)
        class Kind { public Task work; public bool bad; public int[] take, tri; public Vector4[] uv; public BoneWeight[] w; } // which points stay, and what is the same for everybody of this kind
        static readonly Dictionary<string, Kind> kinds = new Dictionary<string, Kind>(); static int turn, builtAt = -9, readAt = -9; static readonly List<Vector3> A = new List<Vector3>(), B = new List<Vector3>(); static readonly List<Vector4> C = new List<Vector4>();
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void Begin() { kinds.Clear(); turn = 0; builtAt = readAt = -9; On = true; }
        class Part { public SkinnedMeshRenderer r; public Mesh full; public uint count; public string sign; public readonly Mesh[] thin = new Mesh[Steps]; public bool gone, shown; /* shown: a simpler one was put on the last time */ public void Drop() { for (int i = 0; i < Steps; i++) { if (thin[i]) UnityEngine.Object.Destroy(thin[i]); thin[i] = null; } } }
        readonly List<Part> parts = new List<Part>(); readonly int mine = turn++; int level;

        /// who: the person. at: where. hero: the one who is played, who is never simplified
        public void Tend(Figure who, Vector3 at, bool hero)
        {
            if ((Time.frameCount + mine) % 6 != 0) return; int want = 0;
            // the rays must not look at a body that changes (People.cs, Clothe), so with them on nothing is touched
            if (On && Lean.On && !hero && !Rays.On && Cam.C && Time.captureDeltaTime <= 0) { float zoom = Mathf.Tan(Cam.C.fieldOfView * .5f * Mathf.Deg2Rad) / .577f, d = (at - Cam.C.transform.position).magnitude * Mathf.Max(.2f, zoom); for (int i = 0; i < Steps; i++) if (d > From[i] - (level > i ? 1.5f : 0)) want = i + 1; }
            if (want == 0 && level == 0) return; level = want; foreach (var p in parts) p.gone = true;
            foreach (var q in who.Renderers) { var r = q as SkinnedMeshRenderer; if (!r) continue; Part p = null; foreach (var o in parts) if (o.r == r) p = o; if (p == null) parts.Add(p = new Part { r = r }); p.gone = false; Look(p); }
            for (int i = parts.Count - 1; i >= 0; i--) if (parts[i].gone) { parts[i].Drop(); parts.RemoveAt(i); }
        }
        void Look(Part p)
        {
            var now = p.r.sharedMesh; if (!now) return; int which = now == p.thin[0] ? 1 : now == p.thin[1] ? 2 : 0;
            // another body, or the same one worked out anew: the simpler ones no longer fit
            if (which == 0 && (now != p.full || now.GetIndexCount(0) != p.count || p.shown)) { p.Drop(); p.full = now; p.count = now.GetIndexCount(0); p.sign = null; } p.shown = false;
            if (!p.full) { p.Drop(); return; } if (which > 0 && p.full.GetIndexCount(0) != p.count) { Put(p, p.full); p.Drop(); p.count = p.full.GetIndexCount(0); p.sign = null; which = 0; }
            if (level == 0) { if (which > 0) Put(p, p.full); return; }
            if (!p.thin[level - 1]) { Make(p, level - 1); if (!p.thin[level - 1]) { if (which > 0) p.shown = true; return; } } if (which != level) Put(p, p.thin[level - 1]); p.shown = true;
        }
        static void Put(Part p, Mesh m) { var b = p.r.localBounds; p.r.sharedMesh = m; p.r.localBounds = b; }
        // the same cut of hair hangs from other bones beneath a hood, though it has as many points
        static int Sign(Mesh m) { if (!m.name.StartsWith("Hair")) return 0; int h = 17; var w = m.boneWeights; for (int i = 0; i < w.Length; i += 23) h = h * 31 + w[i].boneIndex0 * 7 + w[i].boneIndex1; return h; }
        // at most one step in a picture for everybody together
        static void Make(Part p, int l)
        {
            var m = p.full; if (!m.isReadable || m.subMeshCount != 1 || m.vertexCount < 400) { p.thin[l] = null; return; } if (p.sign == null) p.sign = m.name + "|" + m.vertexCount + "|" + p.count + "|" + Sign(m); string key = p.sign + "|" + l; Kind k;
            if (!kinds.TryGetValue(key, out k))
            {
                if (Time.frameCount - readAt < 3) return; readAt = Time.frameCount; kinds[key] = k = new Kind(); var P = m.vertices; var N = m.normals; var T = m.triangles; var W = m.boneWeights; m.GetUVs(0, C); var U = C.ToArray(); float cell = Cell[l]; if (N.Length != P.Length || W.Length != P.Length) { k.bad = true; return; }
                k.work = Task.Run(() => { int[] take, tri; Thin(P, N, T, cell, out take, out tri); var w = new BoneWeight[take.Length]; var u = U.Length == P.Length ? new Vector4[take.Length] : null; for (int i = 0; i < take.Length; i++) { w[i] = W[take[i]]; if (u != null) u[i] = U[take[i]]; } k.w = w; k.uv = u; k.tri = tri; k.take = take; }); return;
            }
            if (k.bad) return; if (k.work != null) { if (!k.work.IsCompleted) return; if (k.work.IsFaulted) { k.bad = true; Debug.LogWarning("Spire: no simpler body for " + key + ". " + k.work.Exception); k.work = null; return; } k.work = null; }
            if (Time.frameCount - builtAt < 2) return; builtAt = Time.frameCount; int n = k.take.Length; var v = new Vector3[n]; var o = new Vector3[n]; m.GetVertices(A); m.GetNormals(B); m.GetTangents(C); if (A.Count == 0 || B.Count != A.Count) return; for (int i = 0; i < n; i++) { v[i] = A[k.take[i]]; o[i] = B[k.take[i]]; }
            var t = new Mesh { name = m.name + ", far" }; if (n > 65000) t.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32; t.vertices = v; t.normals = o; if (C.Count == A.Count) { var g = new Vector4[n]; for (int i = 0; i < n; i++) g[i] = C[k.take[i]]; t.tangents = g; } if (k.uv != null) t.SetUVs(0, k.uv); t.boneWeights = k.w; t.bindposes = m.bindposes; t.triangles = k.tri; t.bounds = m.bounds; t.UploadMeshData(true); p.thin[l] = t;
        }
        /// all points in one small cube that face the same way become the one that lies nearest to their middle. take: the points that stay, tri: the triangles between them
        public static void Thin(Vector3[] P, Vector3[] N, int[] T, float cell, out int[] take, out int[] tri)
        {
            int n = P.Length; var of = new int[n]; var cubes = new Dictionary<long, int>(n / 4); var sum = new List<Vector4>(); float c = 1 / cell;
            for (int i = 0; i < n; i++)
            {
                var p = P[i]; var q = N[i]; float x = Math.Abs(q.x), y = Math.Abs(q.y), z = Math.Abs(q.z); int side = x >= y && x >= z ? q.x > 0 ? 1 : 0 : y >= z ? q.y > 0 ? 3 : 2 : q.z > 0 ? 5 : 4; long key = ((((long)Math.Floor(p.x * c) + 1024) * 4096 + (long)Math.Floor(p.y * c) + 1024) * 4096 + (long)Math.Floor(p.z * c) + 1024) * 8 + side;
                int k; if (!cubes.TryGetValue(key, out k)) { cubes[key] = k = sum.Count; sum.Add(Vector4.zero); } of[i] = k; var s = sum[k]; s.x += p.x; s.y += p.y; s.z += p.z; s.w += 1; sum[k] = s;
            }
            int m = sum.Count; var best = new int[m]; var how = new float[m]; for (int k = 0; k < m; k++) how[k] = float.MaxValue; for (int i = 0; i < n; i++) { int k = of[i]; var s = sum[k]; float x = P[i].x - s.x / s.w, y = P[i].y - s.y / s.w, z = P[i].z - s.z / s.w, d = x * x + y * y + z * z; if (d < how[k]) { how[k] = d; best[k] = i; } }
            var place = new int[m]; for (int k = 0; k < m; k++) place[k] = -1; var had = new HashSet<long>(); var I = new List<int>(T.Length / 4); var K = new List<int>(m);
            for (int i = 0; i + 2 < T.Length; i += 3)
            {
                int a = of[T[i]], b = of[T[i + 1]], d = of[T[i + 2]]; if (a == b || b == d || a == d) continue; int lo = Math.Min(a, Math.Min(b, d)), hi = Math.Max(a, Math.Max(b, d)), mid = a + b + d - lo - hi; if (!had.Add(((long)lo << 42) | ((long)mid << 21) | (long)hi)) continue;
                for (int j = 0; j < 3; j++) { int k = j == 0 ? a : j == 1 ? b : d; if (place[k] < 0) { place[k] = K.Count; K.Add(best[k]); } I.Add(place[k]); }
            }
            take = K.ToArray(); tri = I.ToArray();
        }
        public void Free() { foreach (var p in parts) { if (p.r && p.full && p.r.sharedMesh != p.full) p.r.sharedMesh = p.full; p.Drop(); } parts.Clear(); level = 0; }
    }
}
