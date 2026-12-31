// One large house behind each portal beside the great gate, in place of three small ones, so that no portal stands before a door (Owen, 30 December: "b for both").
// Arena: the half-timbered house with the brown door, grown over the row, with one broad gable and a round tower at the corner. Tower portal: the house with the teal door, with one long roof, small windows in it and a bell tower.
// The house with the main door is the one of the city and stays as it is. The two others go out of the model "town" by the numbers of their corners, the new body is a mesh of its own in two grades, in the city's own paint. Dalton's files are not touched.
// Resources/SpireRooms/bighouses.bytes, made by ready/rowan/4/tools/pack4.py. If the model has changed, everything stays as it was, with a warning.
//   On       false brings the six old houses back (Wanted below); then doors.txt, Home.Lots and menus.json need their old lines too
//   Shut     flowers and pots of the city that stood on the old houses (Plants.cs)
//   Tree     the tree beside the teal door steps .8 m aside, the one in the garden of glass goes out (Trees.cs); Tuft: the grass under its ring changes places with it (Grass.cs); Blocks: where one cannot walk (Game.cs)
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace SpireTest
{
    public static class BigHouses
    {
        const bool Wanted = true; const float RingX = 17.587f, RingZ = -21.4f, StepX = .763f, StepZ = -.220f, Small = .8f; /* the ring of stone a little smaller, so that it stays on the lawn */
        class Body { public Vector3 at; public float r; public int[] grade = new int[2]; public int flowers, count; }
        static byte[] d; static bool read; static int corners, gone, ring; static readonly List<Body> bodies = new List<Body>(); static readonly List<Vector3> shut = new List<Vector3>(); static Vector3 round;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void Again() { read = false; d = null; }
        public static bool On { get { if (!read) Read(); return d != null; } }
        static float F(int o) { return BitConverter.ToSingle(d, o); } static int N(int o) { return BitConverter.ToInt32(d, o); }

        static void Read()
        {
            read = true; d = null; bodies.Clear(); shut.Clear(); if (!Wanted) return; var t = Resources.Load<TextAsset>("SpireRooms/bighouses"); if (!t) { Debug.LogWarning("Spire: SpireRooms/bighouses is missing, so the old houses stay behind the portals"); return; }
            try { Take(t.bytes); } catch (Exception e) { d = null; Debug.LogError("Spire: the large houses could not be read (" + e.Message + ")"); } Resources.UnloadAsset(t);
        }
        static void Take(byte[] b)
        {
            if (b.Length < 8 || b[0] != 'B' || b[1] != 'I' || b[2] != 'G' || b[3] != '1') throw new Exception("another version"); d = b; corners = N(4); int o = gone = 8; o += 4 + N(o) * 8; ring = o; o += 4 + N(o) * 8;
            for (int i = 0; i < 2; i++) { var q = new Body { at = new Vector3(F(o), 0, F(o + 4)), r = F(o + 8) }; o += 20; for (int k = 0; k < 2; k++) { q.grade[k] = o; o += 8 + N(o) * 20 + N(o + 4) * 4; } q.count = N(o); q.flowers = o + 4; o += 4 + q.count * 36; bodies.Add(q); }
            for (int n = N(o), k = 0; k < n; k++) shut.Add(new Vector3(F(o + 4 + k * 12), F(o + 8 + k * 12), F(o + 12 + k * 12))); o += 4 + N(o) * 12; round = new Vector3(F(o), F(o + 4), F(o + 8)); if (o + 12 != b.Length) throw new Exception("its length is wrong");
        }

        // ---- the city ----
        /// after the portals: they count the corners of the town first
        public static void City(Transform city)
        {
            if (!On || !city || city.Find("Large houses")) return; MeshFilter town = null; foreach (var f in city.GetComponentsInChildren<MeshFilter>(true)) if (f.name == "town") { town = f; break; }
            var old = town ? town.sharedMesh : null; if (!old || !old.isReadable || old.vertexCount != corners) { Debug.LogWarning("Spire: the town model has changed since the large houses were made, so the old ones stay. SpireRooms/bighouses.bytes needs a new count."); return; }
            var P = old.vertices; if (!Fits(P)) { Debug.LogWarning("Spire: the houses behind the portals have changed, so they stay. SpireRooms/bighouses.bytes needs a new count."); return; }
            var m = UnityEngine.Object.Instantiate(old); m.name = old.name; m.triangles = Rest(old.triangles); for (int n = N(ring), k = 0; k < n; k++) for (int a = N(ring + 4 + k * 8), e = a + N(ring + 8 + k * 8); a < e; a++) P[a] = new Vector3(RingX + StepX + (P[a].x - RingX) * Small, P[a].y, RingZ + StepZ + (P[a].z - RingZ) * Small); m.vertices = P; m.bounds = old.bounds; town.sharedMesh = m; if (Gates.Ready) UnityEngine.Object.Destroy(old); /* then it is the copy that Gates made, never the file itself */
            var g = new GameObject("Large houses"); g.transform.SetParent(city, false); g.AddComponent<BigHousesGone>().made.Add(m); var paint = town.GetComponent<MeshRenderer>();
            foreach (var q in bodies)
            {
                var h = new GameObject("Large house"); h.transform.SetParent(g.transform, false); var L = new LOD[2]; for (int k = 0; k < 2; k++)
                {
                    var s = Shape(q.grade[k]); g.GetComponent<BigHousesGone>().made.Add(s); var p = new GameObject(k == 0 ? "near" : "far"); p.transform.SetParent(h.transform, false); p.AddComponent<MeshFilter>().sharedMesh = s; var r = p.AddComponent<MeshRenderer>(); r.sharedMaterials = paint.sharedMaterials; r.shadowCastingMode = paint.shadowCastingMode; r.receiveShadows = paint.receiveShadows; p.layer = town.gameObject.layer; L[k] = new LOD(k == 0 ? .22f : .008f, new Renderer[] { r });
                }
                var l = h.AddComponent<LODGroup>(); l.SetLODs(L); l.RecalculateBounds(); Plants.Lay(h.transform, d, q.flowers, q.count);
            }
        }
        // every corner that goes out must lie where the old houses stood
        static bool Fits(Vector3[] P)
        {
            for (int n = N(gone), k = 0; k < n; k++) for (int a = N(gone + 4 + k * 8), e = a + N(gone + 8 + k * 8); a < e; a++) { bool ok = false; foreach (var q in bodies) { float x = P[a].x - q.at.x, z = P[a].z - q.at.z; if (x * x + z * z < q.r * q.r) ok = true; } if (!ok) return false; }
            for (int n = N(ring), k = 0; k < n; k++) for (int a = N(ring + 4 + k * 8), e = a + N(ring + 8 + k * 8); a < e; a++) if (Mathf.Abs(P[a].x - RingX) > 2 || Mathf.Abs(P[a].z - RingZ) > 2) return false; return true;
        }
        static int[] Rest(int[] I)
        {
            var out_ = new bool[corners]; for (int n = N(gone), k = 0; k < n; k++) for (int a = N(gone + 4 + k * 8), e = a + N(gone + 8 + k * 8); a < e; a++) out_[a] = true; int c = 0; for (int i = 0; i < I.Length; i += 3) if (!out_[I[i]]) { I[c] = I[i]; I[c + 1] = I[i + 1]; I[c + 2] = I[i + 2]; c += 3; } Array.Resize(ref I, c); return I;
        }
        static Mesh Shape(int o)
        {
            int nv = N(o), ni = N(o + 4); o += 8; var P = new Vector3[nv]; var N_ = new Vector3[nv]; var C = new Color32[nv]; var I = new int[ni]; for (int i = 0; i < nv; i++, o += 20) { P[i] = new Vector3(F(o), F(o + 4), F(o + 8)); N_[i] = new Vector3((sbyte)d[o + 12], (sbyte)d[o + 13], (sbyte)d[o + 14]).normalized; C[i] = new Color32(d[o + 16], d[o + 17], d[o + 18], d[o + 19]); } Buffer.BlockCopy(d, o, I, 0, ni * 4);
            var m = new Mesh { name = "Large house", indexFormat = IndexFormat.UInt32 }; m.SetVertices(P); m.SetNormals(N_); m.SetColors(C); m.SetTriangles(I, 0); m.RecalculateBounds(); m.UploadMeshData(true); return m;
        }

        // ---- what stood there ----
        public static bool Shut(float x, float y, float z) { if (On) foreach (var p in shut) if (Mathf.Abs(p.x - x) + Mathf.Abs(p.y - y) + Mathf.Abs(p.z - z) < .01f) return true; return false; }
        /// a tree of the city: false if it goes out. The one beside the main door steps aside
        public static bool Tree(float[] p) { if (!On) return true; if (Mathf.Abs(p[0] - 11.1f) < .05f && Mathf.Abs(p[2] + 31.344f) < .05f) return false; if (Mathf.Abs(p[0] - RingX) < .02f && Mathf.Abs(p[2] - RingZ) < .02f) { p[0] += StepX; p[2] += StepZ; } return true; }
        /// a tuft of grass that would stand in the stone ring now goes where the ring was
        public static bool Tuft(ref float x, ref float z) { if (!On) return false; float a = x - RingX - StepX, b = z - RingZ - StepZ; if (a * a + b * b > .95f * .95f) return false; x = RingX - a; z = RingZ - b; return true; }
        /// under the round tower no grass
        public static bool Foot(float x, float z) { float a = x - round.x, b = z - round.y; return On && a * a + b * b < (round.z + .15f) * (round.z + .15f); }
        /// the rounds where one cannot walk: the tree, and the foot of the round tower
        public static Ob[] Blocks(Ob[] all) { if (!On) return all; foreach (var o in all) if (Mathf.Abs(o.x - 17.6f) < .05f && Mathf.Abs(o.z + 21.4f) < .05f) { o.x += StepX; o.z += StepZ; } var l = new List<Ob>(all) { new Ob { x = round.x, z = round.y, r = round.z } }; return l.ToArray(); }
    }
    public class BigHousesGone : MonoBehaviour { public readonly List<UnityEngine.Object> made = new List<UnityEngine.Object>(); void OnDestroy() { foreach (var o in made) if (o) Destroy(o); } }
}
