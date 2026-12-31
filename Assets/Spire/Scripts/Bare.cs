// Nothing is displayed in the shop windows (Owen, 30 December). The models of the city stay as they are: Resources/SpireRooms/bare.bytes says for each model which pieces go out (goods, shelves, rails),
// which back walls get the plain glow of every other window, and the glass and bars that close the smithy of shop 27; those use corners of the goods that went out, so that the model keeps its number of corners and all other lists still fit.
// Made by ready/rowan/2/tools/bare.py. Whether it is still the same model is told by its number of corners and the sum over the places of the corners it touches.
using System;
using System.Collections.Generic;
using UnityEngine;

namespace SpireTest
{
    public static class Bare
    {
        static readonly List<Vector3> shut = new List<Vector3>();
        /// did a plant of the city stand in such a window? Then it goes out too (Plants.cs)
        public static bool Shut(float x, float y, float z) { foreach (var p in shut) if (Mathf.Abs(p.x - x) + Mathf.Abs(p.y - y) + Mathf.Abs(p.z - z) < .01f) return true; return false; }
        static int Mm(float v) { return (int)Math.Floor((double)v * 1000 + .5); }

        public static void City(Transform city)
        {
            shut.Clear(); var t = Resources.Load<TextAsset>("SpireRooms/bare"); if (!t || !city) return; var b = t.bytes; Resources.UnloadAsset(t); if (b.Length < 8 || BitConverter.ToInt32(b, 0) != 0x31524142) { Debug.LogWarning("Spire: bare.bytes is damaged or from another version"); return; }
            var by = new Dictionary<string, MeshFilter>(); foreach (var f in city.GetComponentsInChildren<MeshFilter>(true)) if (f.sharedMesh && !by.ContainsKey(f.name)) by[f.name] = f;
            int at = 8; for (int n = BitConverter.ToInt32(b, 4); n > 0; n--)
            {
                int l = BitConverter.ToInt32(b, at); at += 4; string name = System.Text.Encoding.ASCII.GetString(b, at, l); at += l; MeshFilter f; by.TryGetValue(name, out f); var old = f && f.sharedMesh.isReadable ? f.sharedMesh : null; Mesh m = null;
                if (old) { m = UnityEngine.Object.Instantiate(old); m.name = old.name; }
                Vector3[] P = m ? m.vertices : null, N = m ? m.normals : null; var C = m ? m.colors32 : null; var I = m ? m.triangles : null; bool fits = Model(b, ref at, P, N, C, ref I); for (int k = BitConverter.ToInt32(b, at), o = at += 4; k > 0; k--, o = at += 12) if (fits) shut.Add(new Vector3(BitConverter.ToSingle(b, o), BitConverter.ToSingle(b, o + 4), BitConverter.ToSingle(b, o + 8)));
                if (fits) { m.vertices = P; m.normals = N; m.colors32 = C; m.triangles = I; m.bounds = old.bounds; f.sharedMesh = m; Lift.Made(f, m); continue; }
                if (m) UnityEngine.Object.Destroy(m); Debug.LogWarning("Spire: " + name + " has changed since its shop windows were emptied, so the goods stay in it. SpireRooms/bare.bytes needs a new count.");
            }
        }
        /// one model: at moves on to the next one in any case. False, and nothing changed, if the model is another
        public static bool Model(byte[] b, ref int at, Vector3[] P, Vector3[] N, Color32[] C, ref int[] I)
        {
            int all = BitConverter.ToInt32(b, at); uint want = BitConverter.ToUInt32(b, at + 4), sum = 0; at += 8; int gone = at, ng = BitConverter.ToInt32(b, at); at += 4 + ng * 8; int glow = at, nc = BitConverter.ToInt32(b, at); at += 4 + nc * 8; var y = new Color32(b[at], b[at + 1], b[at + 2], b[at + 3]); at += 4; int faces = BitConverter.ToInt32(b, at), q = at + 4; at = q + faces * 80;
            if (P == null || P.Length != all || N.Length != all || C.Length != all) return false;
            var mark = new byte[all]; foreach (int s in new[] { gone, glow }) for (int r = BitConverter.ToInt32(b, s), o = s + 4; r > 0; r--, o += 8) for (int i = BitConverter.ToInt32(b, o), e = i + BitConverter.ToInt32(b, o + 4); i < e; i++) mark[i] |= (byte)(s == gone ? 1 : 2);
            for (int i = 0; i < all; i++) if (mark[i] > 0) unchecked { sum += (uint)(Mm(P[i].x) * 73 + Mm(P[i].y) * 179 + Mm(P[i].z) * 283); }
            if (sum != want) return false; int n = 0; var T = new int[I.Length + faces * 6]; for (int i = 0; i < I.Length; i += 3) if ((mark[I[i]] & 1) == 0) { T[n++] = I[i]; T[n++] = I[i + 1]; T[n++] = I[i + 2]; }
            for (int i = 0; i < all; i++) if ((mark[i] & 2) > 0) C[i] = y; Func<int, float> F = o => BitConverter.ToSingle(b, o);
            for (; faces > 0; faces--, q += 80)
            {
                var c = new int[4]; var d = new Vector3(F(q + 64), F(q + 68), F(q + 72)); for (int k = 0; k < 4; k++) { int i = c[k] = BitConverter.ToInt32(b, q + k * 4), o = q + 16 + k * 12; P[i] = new Vector3(F(o), F(o + 4), F(o + 8)); N[i] = d; C[i] = new Color32(b[q + 76], b[q + 77], b[q + 78], b[q + 79]); }
                T[n++] = c[0]; T[n++] = c[1]; T[n++] = c[2]; T[n++] = c[0]; T[n++] = c[2]; T[n++] = c[3];
            }
            Array.Resize(ref T, n); I = T; return true;
        }
    }
}
