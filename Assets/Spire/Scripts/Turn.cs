// Round towers, domes and columns of the city whose faces looked inwards (Owen, 30 December: "The whole towers walls are not there"). Such a wall is only drawn from inside, so from the street one looked through it at the house behind.
// The models of the city stay as they are: Resources/SpireRooms/turn.bytes says for each model which corners belong to such a wall; its triangles are turned round and so is the way they face. No corner is added.
// The round walls have eight sides, and their edges lay just behind the windows and would show through the panes: such a wall is also turned about its own axis and made a little wider (up to 7 %), so that the windows lie flat on its sides.
// Since the second version it also moves a few things that stood in the wall of a house (banner poles, flower boxes) and gives a face its neighbour's paint.
// Made by ready/ines/2/make.py. Whether it is still the same model is told by its number of corners and the sum over the places and directions of the corners it touches: a model that was mended or changed is left alone.
using System;
using System.Collections.Generic;
using UnityEngine;

namespace SpireTest
{
    public static class Turn
    {
        static int Mm(float v) { return (int)Math.Floor((double)v * 1000 + .5); }
        static int Way(float v) { return v > .2917f ? 1 : v < -.2917f ? -1 : 0; }

        /// before Grow, Bare, Lift and the plants: they all find their corners by number, and the numbers stay
        public static void City(Transform city)
        {
            var t = Resources.Load<TextAsset>("SpireRooms/turn"); if (!t || !city) return; var b = t.bytes; Resources.UnloadAsset(t); if (b.Length < 8 || BitConverter.ToInt32(b, 0) != 0x32525554) { Debug.LogWarning("Spire: turn.bytes is damaged or from another version"); return; }
            var by = new Dictionary<string, MeshFilter>(); foreach (var f in city.GetComponentsInChildren<MeshFilter>(true)) if (f.sharedMesh && !by.ContainsKey(f.name)) by[f.name] = f;
            int at = 8, done = 0; for (int n = BitConverter.ToInt32(b, 4); n > 0; n--)
            {
                int l = BitConverter.ToInt32(b, at); at += 4; string name = System.Text.Encoding.ASCII.GetString(b, at, l); at += l; MeshFilter f; by.TryGetValue(name, out f); var old = f && f.sharedMesh.isReadable ? f.sharedMesh : null;
                var P = old ? old.vertices : null; var N = old ? old.normals : null; var C = old ? old.colors32 : null; var I = old ? old.triangles : null; int k = Model(b, ref at, P, N, C, I); if (k < 0) { Debug.LogWarning("Spire: " + name + " has changed since its towers were turned round, so it is left as it is. SpireRooms/turn.bytes needs a new count."); continue; }
                var m = UnityEngine.Object.Instantiate(old); m.name = old.name; m.vertices = P; m.normals = N; m.colors32 = C; m.triangles = I; var box = old.bounds; box.Expand(2); m.bounds = box; f.sharedMesh = m; Lift.Made(f, m); done += k;
            }
            Debug.Log("Spire: " + done + " faces of towers and columns turned to the street"); Add(city);
        }
        /// a face for a wall that was bare: the house on the left of the king's arch looks to the street like the violet one on the right (Owen, 30 December: "Make sure both sides of that path way are the same"). Laid 3 cm before the wall that is there. Made by ready/ines/2/f2.py
        static void Add(Transform city)
        {
            var t = Resources.Load<TextAsset>("SpireRooms/added"); if (!t) return; var b = t.bytes; Resources.UnloadAsset(t); int nv, ni; if (b.Length < 12 || BitConverter.ToInt32(b, 0) != 0x31444441 || (nv = BitConverter.ToInt32(b, 4)) < 3 || (ni = BitConverter.ToInt32(b, 8)) < 3 || b.Length != 12 + nv * 28 + ni * 4) { Debug.LogWarning("Spire: added.bytes is damaged or from another version"); return; }
            var P = new Vector3[nv]; var N = new Vector3[nv]; var C = new Color32[nv]; var I = new int[ni]; int n = 12 + nv * 12, c = n + nv * 12; Func<int, Vector3> V = o => new Vector3(BitConverter.ToSingle(b, o), BitConverter.ToSingle(b, o + 4), BitConverter.ToSingle(b, o + 8));
            for (int i = 0; i < nv; i++) { P[i] = V(12 + i * 12); N[i] = V(n + i * 12); C[i] = new Color32(b[c + i * 4], b[c + i * 4 + 1], b[c + i * 4 + 2], b[c + i * 4 + 3]); } Buffer.BlockCopy(b, c + nv * 4, I, 0, ni * 4);
            var g = new GameObject("Face of the house at the arch"); g.transform.SetParent(city, false); var m = new Mesh { name = "Face of the house at the arch", vertices = P, normals = N, colors32 = C, triangles = I }; m.RecalculateBounds(); g.AddComponent<MeshFilter>().sharedMesh = m; g.AddComponent<MeshRenderer>().sharedMaterial = Mats.World;
        }
        /// one model: at moves on to the next one in any case. How many triangles were turned; -1, and nothing changed, if the model is another
        public static int Model(byte[] b, ref int at, Vector3[] P, Vector3[] N, Color32[] C, int[] I)
        {
            int all = BitConverter.ToInt32(b, at); uint want = BitConverter.ToUInt32(b, at + 4), sum = 0; int runs = BitConverter.ToInt32(b, at + 8), s = at + 12, mv = s + runs * 8, moves = BitConverter.ToInt32(b, mv); mv += 4; at = mv + moves * 28; int sh = at + 4, shifts = BitConverter.ToInt32(b, at); at = sh + shifts * 20; int pt = at + 4, paints = BitConverter.ToInt32(b, at); at = pt + paints * 12; if (P == null || P.Length != all || N.Length != all || C.Length != all) return -1;
            var mark = new bool[all]; for (int r = 0, o = s; r < runs; r++, o += 8) for (int i = BitConverter.ToInt32(b, o), e = i + BitConverter.ToInt32(b, o + 4); i < e; i++) { mark[i] = true; unchecked { sum += (uint)(Mm(P[i].x) * 73 + Mm(P[i].y) * 179 + Mm(P[i].z) * 283 + Way(N[i].x) * 7 + Way(N[i].y) * 19 + Way(N[i].z) * 31 + Way(N[i].x) * Mm(P[i].x) + Way(N[i].z) * Mm(P[i].z)); } }
            if (sum != want) return -1; int n = 0; for (int i = 0; i < I.Length; i += 3) if (mark[I[i]]) { int q = I[i + 1]; I[i + 1] = I[i + 2]; I[i + 2] = q; n++; }
            for (int i = 0; i < all; i++) if (mark[i]) N[i] = -N[i];
            // first corner, how many, the axis (x, z), how far round, how much wider, and the greatest distance from the axis (it has to stay under the eaves)
            for (; moves > 0; moves--, mv += 28)
            {
                int i = BitConverter.ToInt32(b, mv), e = i + BitConverter.ToInt32(b, mv + 4); float x = BitConverter.ToSingle(b, mv + 8), z = BitConverter.ToSingle(b, mv + 12), a = BitConverter.ToSingle(b, mv + 16), wide = BitConverter.ToSingle(b, mv + 20), most = BitConverter.ToSingle(b, mv + 24), c = Mathf.Cos(a), q = Mathf.Sin(a);
                for (; i < e; i++) { float u = P[i].x - x, v = P[i].z - z, k = Mathf.Min(wide, most / Mathf.Max(1e-6f, Mathf.Sqrt(u * u + v * v))); P[i].x = x + (u * c + v * q) * k; P[i].z = z + (v * c - u * q) * k; u = N[i].x; v = N[i].z; N[i].x = u * c + v * q; N[i].z = v * c - u * q; }
            }
            for (; shifts > 0; shifts--, sh += 20) { var d = new Vector3(BitConverter.ToSingle(b, sh + 8), BitConverter.ToSingle(b, sh + 12), BitConverter.ToSingle(b, sh + 16)); for (int i = BitConverter.ToInt32(b, sh), e = i + BitConverter.ToInt32(b, sh + 4); i < e; i++) P[i] += d; }
            for (; paints > 0; paints--, pt += 12) for (int i = BitConverter.ToInt32(b, pt), e = i + BitConverter.ToInt32(b, pt + 4); i < e; i++) C[i] = new Color32(b[pt + 8], b[pt + 9], b[pt + 10], b[pt + 11]);
            return n;
        }
    }
}
