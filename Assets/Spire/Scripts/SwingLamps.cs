// The lanterns of Lantern Square, hung so that they move (Owen, 1 January: "make sure you have physics for the lanterns during the rumble").
// The eight lamp posts round the fountain are taken out of the model "town" and set again as things of their own: each is a stiff spring that stands on its foot. Between them, on the strings of pennants, hang sixteen small lanterns: each is a real pendulum.
// What moves them: the wind a little, always; the trembling of the ground (GateNight.Rumble) hard, for it pulls at the point they hang from; and a swing dies away by itself, as slowly as it does on a chain.
using System;
using System.Collections.Generic;
using UnityEngine;

namespace SpireTest
{
    public class SwingLamps : MonoBehaviour
    {
        class Bob { public Transform t; public Vector2 th, om; public float w2, damp, most, pull, seed; public bool up; } // th: how far it leans along x and z. w2: how fast it swings, squared. up: it stands instead of hanging
        static readonly List<Bob> all = new List<Bob>(); static Transform city; static bool done, broken; static SwingLamps I; static float owed;
        /// how far the lanterns lean on average, in degrees (for the test)
        public static float Lean_ { get { float s = 0; int n = 0; foreach (var b in all) if (!b.up) { s += b.th.magnitude; n++; } return n > 0 ? s / n * Mathf.Rad2Deg : 0; } } public static int Count { get { return all.Count; } }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void Zero() { all.Clear(); city = null; done = broken = false; owed = 0; }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)] static void Begin() { if (I || Application.isBatchMode || !Game.I) return; var g = new GameObject("Lanterns"); DontDestroyOnLoad(g); I = g.AddComponent<SwingLamps>(); }
        const float R = 12.6f; static Vector3 Post(int i) { float a = (22.5f + 45 * i) * Mathf.Deg2Rad; return new Vector3(Mathf.Sin(a) * R, 0, Mathf.Cos(a) * R); }

        static void Build()
        {
            done = true; var c = GameObject.Find("City"); if (!c) return; MeshFilter town = null; foreach (var f in c.GetComponentsInChildren<MeshFilter>(true)) if (f.name == "town") { town = f; break; } city = c.transform;
            if (town && town.sharedMesh && town.sharedMesh.isReadable) Posts(town); var glass = new Color32(255, 196, 104, 235); for (int i = 0; i < 8; i++) { Vector3 a = Post(i), b = Post(i + 1); for (int k = 1; k < 3; k++) Hang(Vector3.Lerp(a, b, k / 3f) + Vector3.up * 2.80f, k == 1 ? glass : new Color32(255, 150, 92, 235), i * 2 + k); }
        }
        // a post with its lamp: every corner within a span of its middle that is not a pennant or a rope
        static void Posts(MeshFilter town)
        {
            var m = town.sharedMesh; var P = m.vertices; var N = m.normals; var C = m.colors32; if (C.Length != P.Length) return; var of = new int[P.Length]; for (int i = 0; i < P.Length; i++)
            {
                var p = P[i]; float r = Mathf.Sqrt(p.x * p.x + p.z * p.z); if (r < R - .5f || r > R + .5f || p.y > 4.1f) continue; for (int k = 0; k < 8; k++) { var q = Post(k); float d = new Vector2(p.x - q.x, p.z - q.z).magnitude; if (d > .30f) continue; var h = C[i]; bool iron = h.r == 51 && h.g == 69 && h.b == 77, light = h.a > 100; if (iron || light) of[i] = k + 1; break; }
            }
            var T = m.triangles; var keep = new List<int>(T.Length); var mine = new List<int>[8]; for (int k = 0; k < 8; k++) mine[k] = new List<int>(); for (int i = 0; i < T.Length; i += 3) { int k = of[T[i]]; if (k > 0 && of[T[i + 1]] == k && of[T[i + 2]] == k) { mine[k - 1].Add(T[i]); mine[k - 1].Add(T[i + 1]); mine[k - 1].Add(T[i + 2]); } else { keep.Add(T[i]); keep.Add(T[i + 1]); keep.Add(T[i + 2]); } }
            foreach (var l in mine) if (l.Count < 60) { Debug.LogWarning("Spire: the lamp posts of the square were not found in the town model, so they stand still"); return; }
            var box = m.bounds; var less = Instantiate(m); less.name = m.name; less.triangles = keep.ToArray(); less.bounds = box; town.sharedMesh = less; var look = town.GetComponent<MeshRenderer>();
            for (int k = 0; k < 8; k++)
            {
                var at = Post(k); var map = new Dictionary<int, int>(); var v = new List<Vector3>(); var n = new List<Vector3>(); var c = new List<Color32>(); var t = new List<int>(); foreach (int i in mine[k]) { int j; if (!map.TryGetValue(i, out j)) { map[i] = j = v.Count; v.Add(P[i] - at); n.Add(N[i]); c.Add(C[i]); } t.Add(j); }
                var q = new Mesh { name = "Lamp post" }; q.SetVertices(v); q.SetNormals(n); q.SetColors(c); q.SetTriangles(t, 0); q.RecalculateBounds(); var g = new GameObject("Lamp post"); g.transform.SetParent(town.transform, false); g.transform.localPosition = at; g.AddComponent<MeshFilter>().sharedMesh = q; var r = g.AddComponent<MeshRenderer>(); r.sharedMaterials = look.sharedMaterials; r.shadowCastingMode = look.shadowCastingMode; r.receiveShadows = look.receiveShadows; g.layer = town.gameObject.layer;
                all.Add(new Bob { t = g.transform, up = true, w2 = 190, damp = 2.1f, most = .075f, pull = 1.9f, seed = 40 + k * 7.3f });
            }
        }
        static Mesh[] shape = new Mesh[2];
        static void Hang(Vector3 at, Color32 glass, int n)
        {
            var k = new Wild.Clay(); k.Turn(new[] { .006f, 0, .006f, -.16f }, 5, Matrix4x4.identity, "#4a3a30"); k.Turn(new[] { .001f, -.15f, .05f, -.17f, .115f, -.205f, .115f, -.225f, .02f, -.226f }, 9, Matrix4x4.identity, "#33454d"); k.Turn(new[] { .02f, -.52f, .088f, -.518f, .088f, -.50f, .02f, -.497f }, 9, Matrix4x4.identity, "#33454d"); int from = k.P.Count; k.Turn(new[] { .06f, -.505f, .125f, -.455f, .148f, -.36f, .125f, -.265f, .07f, -.222f }, 10, Matrix4x4.identity, "#ffcf7a");
            var m = k.Made("Lantern"); var c = m.colors32; for (int i = from; i < c.Length; i++) c[i] = glass; m.colors32 = c; var g = Geo.Put(m, city, at, false); g.name = "Hanging lantern"; all.Add(new Bob { t = g.transform, w2 = 9.81f / .42f, damp = .42f, most = 1.25f, pull = 1 / .42f, seed = n * 3.7f });
        }

        void Update()
        {
            if (broken || Game.I == null || Game.Building) return; try { if (!done) { if (Isle.I) Build(); return; } Step(Mathf.Min(Time.deltaTime, .05f)); } catch (Exception e) { broken = true; Debug.LogException(e); }
        }
        static void Step(float dt)
        {
            if (Game.Now != Mode.City || !Cam.C || all.Count == 0) return; var eye = Cam.C.transform.position; if (eye.x * eye.x + eye.z * eye.z > 130 * 130) return; owed = Mathf.Min(owed + dt, .05f); const float h = 1 / 120f; float T = Time.time, rum = GateNight.Rumble, wind = .32f * Mathf.Clamp(Weather.Wind, .2f, 4);
            while (owed >= h)
            {
                owed -= h; T += h; foreach (var b in all)
                {
                    // the point it hangs from is pulled to and fro by the ground: two beats that do not fit each other, each lantern a little later than its neighbour
                    float s = b.seed; var a = new Vector2(Mathf.Sin(T * 13.1f + s) + .8f * Mathf.Sin(T * 21.7f + s * 1.9f) + 1.1f * Mathf.Sin(T * 4.6f + s * .2f), Mathf.Sin(T * 11.3f + s * 1.3f) + .8f * Mathf.Sin(T * 19.1f + s * .7f) + 1.1f * Mathf.Sin(T * 5.1f + s * .3f)) * (rum * 4.6f);
                    a += new Vector2(Mathf.PerlinNoise(T * .6f, s) - .42f, Mathf.PerlinNoise(s, T * .5f) - .5f) * wind; var F = b.up ? new Vector2(b.th.x, b.th.y) * b.w2 : new Vector2(Mathf.Sin(b.th.x), Mathf.Sin(b.th.y)) * b.w2;
                    b.om += (-F - b.om * b.damp + a * b.pull) * h; b.th += b.om * h; float m = b.th.magnitude; if (m > b.most) { b.th *= b.most / m; var d = b.th / b.most; float o = Vector2.Dot(b.om, d); if (o > 0) b.om -= d * (o * 1.35f); } // as far as the chain lets it, and back with a jerk
                }
            }
            foreach (var b in all) if (b.t) b.t.localRotation = Quaternion.Euler((b.up ? 1 : -1) * b.th.y * Mathf.Rad2Deg, 0, (b.up ? -1 : 1) * b.th.x * Mathf.Rad2Deg);
        }
    }
}
