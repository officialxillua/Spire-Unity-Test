// The big models of the city in pieces: one great model is drawn whole as soon as any corner of it is in the picture. Cut into squares of the ground, only those are drawn that the eye (or a shadow) can reach.
// NOT IN USE: measured on 31 December, it won nothing (10.8 ms whole, 11.0 ms in blocks), and with the city not drawn at all only .3 ms are saved. Only the test (BlocksPhotos.cs, word "waltztown") cuts it.
// Nothing looks different: every triangle stays where it is, with the same corners, colours and material. Done last, when everybody else who changes the city has finished. The files stay as they are.
using System.Collections.Generic;
using Unity.Collections;
using UnityEngine;

namespace SpireTest
{
    public static class Blocks
    {
        public const float Side = 24; const int Many = 6000; /* fewer triangles than this are not worth a cut */ const float Wide = 40;
        class Cut { public MeshFilter f; public Mesh whole, first; public readonly List<GameObject> rest = new List<GameObject>(); }
        static readonly List<Cut> cuts = new List<Cut>(); static readonly List<Mesh> made = new List<Mesh>(); public static string Said = "";
        /// but: what belongs to somebody who looks after his own pieces
        public static void City(Transform city, Transform but)
        {
            foreach (var m in made) if (m) Object.Destroy(m); made.Clear(); cuts.Clear(); Said = ""; if (!city) return; var w = System.Diagnostics.Stopwatch.StartNew();
            foreach (var f in city.GetComponentsInChildren<MeshFilter>())
            {
                if (but && f.transform.IsChildOf(but)) continue; var m = f.sharedMesh; var r = f.GetComponent<MeshRenderer>(); if (!m || !r || !m.isReadable || m.subMeshCount != 1 || m.GetTopology(0) != MeshTopology.Triangles || m.GetIndexCount(0) / 3 < Many || Mathf.Max(m.bounds.size.x, m.bounds.size.z) < Wide) continue;
                try { One(f, r, m); } catch (System.Exception e) { Debug.LogException(e); }
            }
            Said += " in " + w.ElapsedMilliseconds + " ms";
        }
        static void One(MeshFilter f, MeshRenderer r, Mesh m)
        {
            var I = m.triangles; var P = m.vertices; var by = new Dictionary<Vector2Int, List<int>>();
            for (int i = 0; i < I.Length; i += 3) { var c = (P[I[i]] + P[I[i + 1]] + P[I[i + 2]]) / 3; var k = new Vector2Int(Mathf.FloorToInt(c.x / Side), Mathf.FloorToInt(c.z / Side)); List<int> l; if (!by.TryGetValue(k, out l)) by[k] = l = new List<int>(); l.Add(I[i]); l.Add(I[i + 1]); l.Add(I[i + 2]); }
            if (by.Count < 2) return; var q = new Cut { f = f, whole = m }; var at = m.GetVertexAttributes(); int n = m.vertexBufferCount; var to = new int[P.Length]; for (int i = 0; i < to.Length; i++) to[i] = -1;
            using (var all = Mesh.AcquireReadOnlyMeshData(m))
            {
                foreach (var e in by)
                {
                    var used = new List<int>(); var T = e.Value.ToArray(); for (int i = 0; i < T.Length; i++) { int v = T[i]; if (to[v] < 0) { to[v] = used.Count; used.Add(v); } T[i] = to[v]; } foreach (int v in used) to[v] = -1;
                    var p = new Mesh { name = m.name + " " + e.Key.x + " " + e.Key.y }; made.Add(p); p.SetVertexBufferParams(used.Count, at);
                    // corner by corner as they lie in the memory, whatever they hold
                    for (int s = 0; s < n; s++) { int b = m.GetVertexBufferStride(s); var from = all[0].GetVertexData<byte>(s); using (var d = new NativeArray<byte>(used.Count * b, Allocator.Temp, NativeArrayOptions.UninitializedMemory)) { for (int i = 0; i < used.Count; i++) NativeArray<byte>.Copy(from, used[i] * b, d, i * b, b); p.SetVertexBufferData(d, 0, 0, d.Length, s); } }
                    p.indexFormat = used.Count > 65000 ? UnityEngine.Rendering.IndexFormat.UInt32 : UnityEngine.Rendering.IndexFormat.UInt16; p.SetTriangles(T, 0); p.RecalculateBounds(); p.UploadMeshData(false);
                    if (!q.first) { q.first = p; continue; }
                    var g = new GameObject(f.name + ", block"); g.layer = f.gameObject.layer; g.transform.SetParent(f.transform, false); g.AddComponent<MeshFilter>().sharedMesh = p; var h = g.AddComponent<MeshRenderer>(); h.sharedMaterials = r.sharedMaterials; h.shadowCastingMode = r.shadowCastingMode; h.receiveShadows = r.receiveShadows; h.lightProbeUsage = r.lightProbeUsage; h.reflectionProbeUsage = r.reflectionProbeUsage; h.renderingLayerMask = r.renderingLayerMask; h.motionVectorGenerationMode = r.motionVectorGenerationMode; h.rayTracingMode = r.rayTracingMode; h.enabled = r.enabled; q.rest.Add(g);
                }
            }
            f.sharedMesh = q.first; cuts.Add(q); Said += f.name + " " + I.Length / 3 + " triangles in " + by.Count + " blocks, ";
        }
        /// for measuring: whole again, or in pieces
        public static void Whole(bool on) { foreach (var q in cuts) { if (!q.f) continue; q.f.sharedMesh = on ? q.whole : q.first; foreach (var g in q.rest) if (g) g.SetActive(!on); } }
    }
}
