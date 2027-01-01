// The wizard tower in the royal quarter (31 December), about half as high as the plain tower that stood there: cream stone, violet hats, a gold ring that turns round it and crystals that float.
//   WizardTower.Build   takes the plain tower out of the mesh of the city and sets the new one. Called by Isle.Make after the palace. Set Wanted to false below and the plain one is back: no file of the city was changed
// Resources/SpireCamps: wiz, wiz_near (the pieces, read by Camps.cs), wiz_made (what is made by hand, the ring, the crystals).
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace SpireTest
{
    public class WizardTower : MonoBehaviour
    {
        const bool Wanted = true; const float Z = 92; readonly Transform[] turns = new Transform[2]; readonly List<UnityEngine.Object> made = new List<UnityEngine.Object>();
        public static void Build(Transform up, Transform city)
        {
            if (!Wanted) return; var w = System.Diagnostics.Stopwatch.StartNew(); var g = new GameObject("Wizard tower"); g.transform.SetParent(up, false); g.transform.localPosition = new Vector3(0, 0, Z); var me = g.AddComponent<WizardTower>();
            // first all that can fail, then the plain one goes
            try { me.Raise(up); } catch (Exception e) { Debug.LogError("Spire: the plain tower stays. " + e.Message); Debug.LogException(e); Destroy(g); return; }
            int n = me.Clear(up, city); Debug.Log("Spire: the wizard tower stands, " + w.ElapsedMilliseconds + " ms, " + n + " triangles of the plain one put away");
        }
        void Raise(Transform up)
        {
            var d = Camps.File("wiz_made"); var c = Camps.Make(up); var s = new Camps.Site { id = "wiz", name = "The wizard tower", x = 0, y = 0, z = Z }; c.Whole(s); s.root.SetParent(transform, true);
            var a = new Material(Resources.Load<Shader>("SpireShaders/SpireIsle")) { name = "Wizard tower, made" }; c.Keep(a); a.SetFloat("_World", 1); a.SetFloat("_Line", 0); int o = 0;
            for (int i = 0; i < 3; i++) { var m = c.Coloured("Wizard tower made " + i, d, ref o); var g = new GameObject(i == 0 ? "made" : i == 1 ? "ring" : "crystals"); g.transform.SetParent(transform, false); g.AddComponent<MeshFilter>().sharedMesh = m; var r = g.AddComponent<MeshRenderer>(); r.sharedMaterial = a; r.shadowCastingMode = i == 2 ? ShadowCastingMode.Off : ShadowCastingMode.On; if (i > 0) turns[i - 1] = g.transform; }
            c.More.Add(s); LateUpdate();
        }
        // everybody sees the same: it follows from the time alone
        void LateUpdate()
        {
            float q = Time.time; if (turns[0]) { turns[0].localRotation = Quaternion.Euler(.10f * Mathf.Sin(q * .23f) * Mathf.Rad2Deg, q * .16f * Mathf.Rad2Deg % 360, .10f * Mathf.Cos(q * .23f) * Mathf.Rad2Deg); turns[0].localPosition = new Vector3(0, 31.4f + .35f * Mathf.Sin(q * .6f), 0); }
            if (turns[1]) { turns[1].localRotation = Quaternion.Euler(0, -q * .09f * Mathf.Rad2Deg % 360, 0); turns[1].localPosition = new Vector3(0, 43 + .7f * Mathf.Sin(q * .5f), 0); }
        }
        // whatever hangs together, stands wholly within 17 metres of the middle and is higher than a kerb: that is the plain tower
        int Clear(Transform up, Transform city)
        {
            int all = 0; foreach (var f in city.GetComponentsInChildren<MeshFilter>(true))
            {
                var m = f.sharedMesh; if (!m || f.transform.IsChildOf(up) || !m.isReadable || f.name.StartsWith("City water")) continue; var b = m.bounds; if (b.max.z < Z - 16 || b.min.z > Z + 16 || b.max.x < -16 || b.min.x > 16 || b.max.y < 1.2f || (f.transform.position - Vector3.zero).sqrMagnitude > .01f) continue;
                var P = m.vertices; var id = new Dictionary<Vector3Int, int>(); var to = new List<int>(); var wide = new List<float>(); var high = new List<float>(); var key = new int[P.Length]; for (int i = 0; i < key.Length; i++) key[i] = -1;
                Func<float, float, float> R = (x, z) => Mathf.Sqrt(x * x + (z - Z) * (z - Z)); Func<int, int> root = i => { while (to[i] != i) i = to[i] = to[to[i]]; return i; };
                Func<int, int> at = v => { if (key[v] >= 0) return key[v]; var p = P[v]; var k = new Vector3Int(Mathf.RoundToInt(p.x * 100), Mathf.RoundToInt(p.y * 100), Mathf.RoundToInt(p.z * 100)); int n; if (!id.TryGetValue(k, out n)) { id[k] = n = to.Count; to.Add(n); wide.Add(R(p.x, p.z)); high.Add(p.y); } return key[v] = n; };
                Action<int, int> tie = (x, y) => { x = root(x); y = root(y); if (x == y) return; to[y] = x; wide[x] = Mathf.Max(wide[x], wide[y]); high[x] = Mathf.Max(high[x], high[y]); };
                int subs = m.subMeshCount; var T = new int[subs][]; for (int s = 0; s < subs; s++) { var J = T[s] = m.GetTriangles(s); for (int i = 0; i < J.Length; i += 3) { if (R(P[J[i]].x, P[J[i]].z) > 22 && R(P[J[i + 1]].x, P[J[i + 1]].z) > 22 && R(P[J[i + 2]].x, P[J[i + 2]].z) > 22) continue; int x = at(J[i]); tie(x, at(J[i + 1])); tie(x, at(J[i + 2])); } }
                int cut = 0; for (int s = 0; s < subs; s++) { var J = T[s]; int n = 0; for (int i = 0; i < J.Length; i += 3) { if (key[J[i]] >= 0 && key[J[i + 1]] >= 0 && key[J[i + 2]] >= 0) { int r = root(key[J[i]]); if (wide[r] < 17 && high[r] > 1.2f) { cut++; continue; } } J[n] = J[i]; J[n + 1] = J[i + 1]; J[n + 2] = J[i + 2]; n += 3; } Array.Resize(ref T[s], n); }
                if (cut == 0) continue; all += cut; var q = Instantiate(m); q.name = m.name; made.Add(q); for (int s = 0; s < subs; s++) q.SetTriangles(T[s], s, false); q.RecalculateBounds(); f.sharedMesh = q; Debug.Log("Spire: " + cut + " triangles out of " + f.name);
            }
            return all;
        }
        void OnDestroy() { foreach (var m in made) if (m) Destroy(m); }
    }
}
