// How the city meets Floor One: the painted mountains, the little rocks and the disc of ground that stood round the city before go out, the causeway is laid level with the field,
// and the two leaves of the great gate hang on hinges: they swing open when somebody comes near, so that one walks straight out into the open. The files of the city stay as they are.
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace SpireTest
{
    public partial class Isle
    {
        readonly Transform[] leaves = new Transform[2]; float open = 0; Material sky; Transform skyT; readonly List<KeyValuePair<MeshFilter, Mesh>> before = new List<KeyValuePair<MeshFilter, Mesh>>();
        // more than 0 outside the walls
        static float Out(Vector3 p) { return Mathf.Min(Mathf.Sqrt(p.x * p.x + p.z * p.z) - 61, Mathf.Sqrt(p.x * p.x + (p.z - 92) * (p.z - 92)) - 62); }
        void City(Transform city)
        {
            // the small tower that stood far behind the gate, with its lights: the real one stands there now
            foreach (var q in city.GetComponentsInChildren<MeshRenderer>(true)) if (!q.transform.IsChildOf(transform) && q.bounds.center.z < -300) q.enabled = false;
            foreach (var f in city.GetComponentsInChildren<MeshFilter>(true))
            {
                if (f.transform.IsChildOf(transform) || !f.sharedMesh || !f.sharedMesh.isReadable) continue; bool town = f.name == "town", palace = f.name.StartsWith("city_40"), gate = f.name.StartsWith("city_18"); if (!town && !palace && !gate) continue;
                var m = Instantiate(f.sharedMesh); m.name = f.name; made.Add(m); before.Add(new KeyValuePair<MeshFilter, Mesh>(f, f.sharedMesh)); var P = m.vertices; var I = m.triangles; int n = 0; var leaf = new[] { new List<int>(), new List<int>() }; var glow = new List<int>(); var K0 = gate ? m.colors32 : null; /* the seal: GateSeal.cs */
                for (int i = 0; i < I.Length; i += 3)
                {
                    Vector3 a = P[I[i]], b = P[I[i + 1]], c = P[I[i + 2]], mid = (a + b + c) / 3; float hi = Mathf.Max(a.y, Mathf.Max(b.y, c.y)), size = Mathf.Max((a - b).magnitude, Mathf.Max((b - c).magnitude, (c - a).magnitude)); bool gone = false; if (!(size < 1e5f)) gone = true;
                    else if (gate)
                    {
                        // the painted mountains
                        if (Mathf.Abs(mid.x) > 12 && mid.z < -71 || mid.z < -101 || size > 14 && mid.z < -71) gone = true;
                        else if (In_(a) && In_(b) && In_(c) && Sealed(a) && Sealed(b) && Sealed(c)) { glow.AddRange(new[] { I[i], I[i + 1], I[i + 2] }); gone = true; }
                        else if (In_(a) && In_(b) && In_(c) && !Grille(K0[I[i]])) { leaf[mid.x < 0 ? 0 : 1].AddRange(new[] { I[i], I[i + 1], I[i + 2] }); gone = true; }
                    }
                    else gone = mid.y < -2.2f && Out(mid) > -6 || Out(mid) > 0 && hi < .5f && size > 2 || town && Out(mid) > 14 || town && Swords(a) && Swords(b) && Swords(c);
                    if (gone) continue; I[n] = I[i]; I[n + 1] = I[i + 1]; I[n + 2] = I[i + 2]; n += 3;
                }
                Array.Resize(ref I, n); if (gate)
                {
                    var N = m.normals; var C = m.colors32; for (int s = 0; s < 2; s++) leaves[s] = Leaf(s, leaf[s], P, N, C, f.transform, f.GetComponent<MeshRenderer>().sharedMaterial); Seal(glow, P, N, C, f.transform, f.GetComponent<MeshRenderer>().sharedMaterial);
                    // the causeway sank towards the old field; now it runs level
                    for (int i = 0; i < P.Length; i++) if (P[i].z < -70 && Mathf.Abs(P[i].x) < 6 && P[i].y > -30) P[i].y += Sunk(P[i].z); for (int i = 0; i < P.Length; i++) if (!(P[i].sqrMagnitude < 1e12f)) P[i] = new Vector3(0, 0, -64); /* KIT-GATE: 60 corners of this model have no number for a place, and Unity reckoned its outer size only from those behind them. Their triangles are out already (size, above) */ m.vertices = P;
                }
                // the two blue rings round the fountain lay as deep as the slabs beside them, and the higher slabs swallowed them
                if (town) { var K = m.colors32; for (int i = 0; i < P.Length && K.Length == P.Length; i++) { float r = Mathf.Sqrt(P[i].x * P[i].x + P[i].z * P[i].z); if (P[i].y > .008f && P[i].y < .025f && (r > 3.9f && r < 5.4f || r > 10.4f && r < 11.3f) && K[i].b > K[i].r + 50 && K[i].g > K[i].r + 30) P[i].y += .016f; } m.vertices = P; }
                m.triangles = I; m.RecalculateBounds(); f.sharedMesh = m;
            }
        }
        // the two flat swords under the arch of the dueling hall: real ones hang there now (model "swords")
        static bool Swords(Vector3 p) { return p.x > -22.8f && p.x < -21.3f && p.y > 1.28f && p.y < 4.88f && p.z > -10.7f && p.z < -7.1f; }
        static readonly float[] deck = { 0, .1f, .2f, .4f, .6f, .9f, 1.1f, 1.3f, 1.4f, 1.5f };
        static float Sunk(float z) { float t = Mathf.Clamp((-z - 71) / 3.05f, 0, 9); int i = Mathf.Min(8, (int)t); return Mathf.Lerp(deck[i], deck[i + 1], t - i); }
        static bool In_(Vector3 p) { return p.z > -64.2f && p.z < -62.85f && Mathf.Abs(p.x) < 5.78f && p.y < 11.95f && p.y > -.2f; }
        Transform Leaf(int s, List<int> T, Vector3[] P, Vector3[] N, Color32[] C, Transform up, Material mat)
        {
            var hinge = new Vector3(s == 0 ? -5.35f : 5.35f, 0, -64); var id = new Dictionary<int, int>(); var p = new List<Vector3>(); var n = new List<Vector3>(); var c = new List<Color32>(); var t = new List<int>(); foreach (int i in T) { int k; if (!id.TryGetValue(i, out k)) { id[i] = k = p.Count; p.Add(P[i] - hinge); n.Add(N[i]); c.Add(C[i]); } t.Add(k); }
            var m = new Mesh { name = "Gate leaf", indexFormat = IndexFormat.UInt32 }; m.SetVertices(p); m.SetNormals(n); m.SetColors(c); m.SetTriangles(t, 0); m.RecalculateBounds(); made.Add(m); var g = new GameObject("Gate leaf " + s); g.transform.SetParent(up, false); g.transform.localPosition = hinge; g.AddComponent<MeshFilter>().sharedMesh = m; var r = g.AddComponent<MeshRenderer>(); r.sharedMaterial = mat;
            // the outer face, from the gate that the browser game shows to the field
            if (outer[s]) { var h = new GameObject("outside"); h.transform.SetParent(g.transform, false); h.transform.localPosition = outerAt[s]; h.transform.localScale = Vector3.one * outerAt[s].w; h.AddComponent<MeshFilter>().sharedMesh = outer[s]; h.AddComponent<MeshRenderer>().sharedMaterial = props; }
            return g.transform;
        }
        // both leaves swing out along the walls of the passage when the hero comes near
        void Doors()
        {
            var H = Fight.P; if (H == null || !leaves[0]) return; float d = new Vector2(H.pos.x, H.pos.z + 64).magnitude; float want = d < 24 ? 1 : d > 30 ? 0 : open > .5f ? 1 : 0; float was = open; open = Mathf.MoveTowards(open, want, Time.deltaTime / 1.6f); /* Hugo: it made no sound */ if (was <= 0 && open > 0) Sfx.Play("door_o", .8f, .6f, new Vector3(0, 2, -64)); else if (was > .06f && open <= .06f && want < 1) Sfx.Play("door_c", .8f, .6f, new Vector3(0, 2, -64)); SealTick(open > 0 || want > 0, Time.deltaTime); float a = Mathf.SmoothStep(0, 1, open) * (CityWalls.On ? -88 : 88); leaves[0].localRotation = Quaternion.Euler(0, a, 0); leaves[1].localRotation = Quaternion.Euler(0, -a, 0);
        }
        // a sea of clouds far below the island
        void Clouds()
        {
            sky = Mat("SpireClouds"); var P = new List<Vector3>(); var T = new List<int>(); int R = 40, W = 96; for (int j = 0; j <= R; j++) for (int i = 0; i <= W; i++) { float r = 3 * Mathf.Pow(800, j / (float)R) + j * 12 - 3, a = i / (float)W * Mathf.PI * 2; P.Add(new Vector3(Mathf.Sin(a) * r, 0, Mathf.Cos(a) * r)); if (j < R && i < W) { int q = j * (W + 1) + i; T.Add(q); T.Add(q + W + 1); T.Add(q + 1); T.Add(q + 1); T.Add(q + W + 1); T.Add(q + W + 2); } }
            var m = new Mesh { name = "Clouds" }; m.SetVertices(P); m.SetTriangles(T, 0); m.bounds = new Bounds(Vector3.zero, new Vector3(5200, 300, 5200)); made.Add(m); var g = new GameObject("Clouds below"); skyT = g.transform; skyT.SetParent(transform, false); g.AddComponent<MeshFilter>().sharedMesh = m; var rr = g.AddComponent<MeshRenderer>(); rr.sharedMaterial = sky; rr.shadowCastingMode = ShadowCastingMode.Off;
        }
        void Sky(Vector3 eye) { if (skyT) skyT.position = new Vector3(eye.x, -230, eye.z); if (near_) { float d = Mathf.Max(0, new Vector2(eye.x - mid_.x, eye.z - mid_.y).magnitude - mid_.z); bool f = d > 130 || eye.y > 90; near_.enabled = !f; far_.enabled = f; } }
        // for the report: what stands near a place and whether it is drawn
        public string Look(Vector3 at, float r) { string s = ""; foreach (var t in things) if (!t.ground && t.rad > 3 && (t.c - at).magnitude < r + t.rad) s += "\n    " + t.r.transform.parent.name + " grade " + t.now + " of " + t.m.Length + " on " + t.r.enabled + " seen " + t.r.isVisible + " " + t.r.bounds + " " + t.f.sharedMesh.vertexCount; return s; }
        // the island only sleeps while one fights in the Spire: the gate and the city stay as they were laid
    }
}
