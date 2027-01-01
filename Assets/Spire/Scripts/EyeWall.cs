// The camera stays out of things (Owen, 1 January: it slid under the basin of the great fountain). Until now it only knew where one can walk; here it gets the real stone of the city to bump into.
// The models of the city near the hero are made solid for the camera alone: on a layer of its own that no other question of the game sees (Ignore Raycast). That is worked out beside the game, once for each model.
// On the island outside the city the models lie only on the graphics card, so there the boxes of IsleWalk.cs hold as before.
using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;

namespace SpireTest
{
    public static class EyeWall
    {
        const int Layer = 2; const float Thick = .25f /* wider than the corner of the nearest plane on a very wide screen */, Near = 18, Least = .55f;
        class One { public MeshFilter f; public Bounds box; public MeshCollider c; public Task bake; public Mesh m; }
        static readonly List<One> all = new List<One>(); static Transform city; static GameObject home; static int turn; static float held = 1; static readonly RaycastHit[] hits = new RaycastHit[24];
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void Begin() { all.Clear(); city = null; home = null; turn = 0; held = 1; }

        // what is stone, wood or a wall: no leaves, no water, no cloth in the wind, nobody who walks
        static bool Hard(MeshFilter f)
        {
            var m = f.sharedMesh; if (!m || !m.isReadable || m.subMeshCount < 1 || m.GetTopology(0) != MeshTopology.Triangles || m.GetIndexCount(0) < 3) return false; var r = f.GetComponent<MeshRenderer>(); if (!r || !r.enabled || !f.gameObject.activeInHierarchy) return false; var q = r.sharedMaterial; if (!q || !q.shader) return false;
            switch (q.shader.name) { case "Spire/Paint": return q.GetFloat("_World") > .5f; case "Spire/Wall": case "Spire/Camp": case "Spire/Palace": case "Spire/Isle": return true; } return false;
        }
        static void List(Transform up)
        {
            city = up; all.Clear(); if (home) Object.Destroy(home); home = new GameObject("Holds the camera"); home.transform.SetParent(up, false); home.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            foreach (var f in up.GetComponentsInChildren<MeshFilter>(true)) { if (Isle.I && f.transform.IsChildOf(Isle.I.transform) || !Hard(f)) continue; all.Add(new One { f = f, m = f.sharedMesh, box = f.GetComponent<MeshRenderer>().bounds }); }
        }
        // a few of them for every picture: whoever comes near is baked in a thread of its own and stands when that is done
        static void Gather(Vector3 at)
        {
            for (int n = Mathf.Min(all.Count, 40); n > 0; n--)
            {
                if (turn >= all.Count) turn = 0; var o = all[turn++]; if (o.c || !o.m || !o.f || o.box.SqrDistance(at) > Near * Near) continue;
                if (o.bake == null) { var id = o.m.GetEntityId(); o.bake = Task.Run(() => Physics.BakeMesh(id, false)); continue; } if (!o.bake.IsCompleted) continue; if (o.bake.IsFaulted) { Debug.LogWarning("Spire: " + o.m.name + " cannot hold the camera"); o.m = null; continue; }
                var t = o.f.transform; var g = new GameObject(o.f.name) { layer = Layer }; g.transform.SetParent(home.transform, false); g.transform.SetPositionAndRotation(t.position, t.rotation); g.transform.localScale = t.lossyScale; o.c = g.AddComponent<MeshCollider>(); o.c.sharedMesh = o.m; return;
            }
        }
        // how far it is free from a to a + d * len. The floor does not count: the eye slides along it
        static float Free(Vector3 a, Vector3 d, float len, float floor)
        {
            int n = Physics.SphereCastNonAlloc(a, Thick, d, hits, len, 1 << Layer, QueryTriggerInteraction.Ignore); float best = len; for (int i = 0; i < n; i++) { var h = hits[i]; if (h.distance <= 0 && h.point == Vector3.zero) continue; /* it began inside */ if (h.normal.y > .7f && h.point.y < floor + .45f) continue; if (h.distance < best) best = h.distance; } return best;
        }
        /// the eye wants to stand at e, behind the shoulder of him who is looked at. Comes back: where it can stand
        public static Vector3 Clear(Transform up, Vector3 at, Vector3 shoulder, Vector3 e, float floor, float dt)
        {
            if (!up || Inn.In) { held = 1; return e; } if (city != up) List(up); Gather(at);
            // first out to the shoulder, then back from there
            var s = shoulder - at; float l = s.magnitude; if (l > .01f) { float q = Free(at, s / l, l, floor); if (q < l) { shoulder = at + s / l * q; } }
            var d = e - shoulder; float len = d.magnitude; if (len < .05f) return e; d /= len; float free = Free(shoulder, d, len, floor);
            if (free < len - .05f)
            {
                // a lamp post or a pole between him and the eye is no reason to jump: when it is free on both sides of it and where the eye stands, it may pass
                var across = Vector3.Cross(Vector3.up, d); if (across.sqrMagnitude > 1e-4f) { across = across.normalized * .6f; if (!Physics.CheckSphere(e, Thick, 1 << Layer, QueryTriggerInteraction.Ignore) && Free(shoulder + across, d, len, floor) >= len && Free(shoulder - across, d, len, floor) >= len) free = len; }
            }
            // at once out of the way, and slowly back
            float k = Mathf.Clamp01(Mathf.Max(free, Mathf.Min(Least, len)) / len); held = k < held ? k : Mathf.Lerp(held, k, 1 - Mathf.Exp(-4 * dt)); return shoulder + d * (len * held);
        }
    }
}
