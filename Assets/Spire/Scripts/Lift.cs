// Surfaces of the city that lay at exactly the same depth (a door on a wall, a sign on a board) fought over which one shows and flickered.
// Resources/SpireGeo/lift.bytes lifts the one that belongs on top by 6 millimetres. It lists, for each city model, which corners move and by how much. The files of the city stay as they are.
using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;

namespace SpireTest
{
    public static class Lift
    {
        static readonly List<KeyValuePair<MeshFilter, Mesh>> made = new List<KeyValuePair<MeshFilter, Mesh>>();
        /// a copy that somebody made before this one (Grow.cs): thrown away with the others as soon as nobody uses it
        public static void Made(MeshFilter f, Mesh m) { made.Add(new KeyValuePair<MeshFilter, Mesh>(f, m)); }
        // before the trees, plants and water of the city take their own copies
        public static void City(Transform city)
        {
            var t = Resources.Load<TextAsset>("SpireGeo/lift"); if (!t || !city) { if (!t) Debug.LogWarning("Spire: SpireGeo/lift is missing, so some surfaces of the city flicker"); return; } var d = t.bytes; if (d.Length < 8 || BitConverter.ToInt32(d, 0) != 0x5946494c) { Debug.LogError("Spire: lift.bytes is damaged"); return; }
            var at = new Dictionary<string, MeshFilter>(); foreach (var f in city.GetComponentsInChildren<MeshFilter>(true)) if (f.sharedMesh && !at.ContainsKey(f.name)) at[f.name] = f; int o = 8;
            for (int k = BitConverter.ToInt32(d, 4); k > 0; k--)
            {
                int l = BitConverter.ToInt32(d, o); string name = Encoding.UTF8.GetString(d, o + 4, l); o += 4 + l; int all = BitConverter.ToInt32(d, o), n = BitConverter.ToInt32(d, o + 4); o += 8; int I = o, V = o + n * 4; o = V + n * 12;
                MeshFilter f; if (!at.TryGetValue(name, out f) || f.sharedMesh.vertexCount != all || !f.sharedMesh.isReadable) { Debug.LogWarning("Spire: " + name + " has changed since its overlaps were measured, so it is left as it is. SpireGeo/lift.bytes needs a new count."); continue; }
                var m = UnityEngine.Object.Instantiate(f.sharedMesh); m.name = f.sharedMesh.name; var P = m.vertices; for (int i = 0; i < n; i++) P[BitConverter.ToInt32(d, I + i * 4)] += new Vector3(BitConverter.ToSingle(d, V + i * 12), BitConverter.ToSingle(d, V + i * 12 + 4), BitConverter.ToSingle(d, V + i * 12 + 8));
                var box = m.bounds; m.vertices = P; box.Expand(.1f); m.bounds = box; f.sharedMesh = m; made.Add(new KeyValuePair<MeshFilter, Mesh>(f, m));
            }
        }
        // after them: throw away the copies that nobody uses any more
        public static void Tidy() { foreach (var q in made) if (q.Value && q.Key && q.Key.sharedMesh != q.Value) UnityEngine.Object.Destroy(q.Value); made.Clear(); }
    }
}
