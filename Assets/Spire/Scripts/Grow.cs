// Houses of the city that became a little larger, so that one can live in them (Owen, 29 December). The models of the city stay as they are: Resources/SpireRooms/grow.bytes says for each such house which corners move, and how far.
// Windows, doors and stones were moved as a whole, only plain wall and roof was stretched. It also knows the new walls, so that nobody and no camera walks into them.
// A corner is found by its number in the model, so two houses that touch cannot pull at each other. Whether it is still the same model is told by the sum over the old places of the corners.
using System;
using System.Collections.Generic;
using UnityEngine;

namespace SpireTest
{
    public static class Grow
    {
        // the ground of a grown house: middle, the way its front looks, half its width and depth
        struct Lot { public float x, z, s, c, w, d; } static readonly List<Lot> lots = new List<Lot>();
        class Move { public int verts, runs, at, n; public uint sum; public Lot lot; }
        static int Mm(float v) { return (int)Math.Floor((double)v * 1000 + .5); }

        public static void City(Transform city)
        {
            try { Turn.City(city); } catch (Exception e) { Debug.LogException(e); } // walls that looked inwards (Turn.cs)
            lots.Clear(); var t = Resources.Load<TextAsset>("SpireRooms/grow"); if (!t || !city) return; var b = t.bytes; Resources.UnloadAsset(t); if (b.Length < 8 || BitConverter.ToInt32(b, 0) != 0x32575247) { Debug.LogWarning("Spire: grow.bytes is damaged or from another version"); return; } var by = Read(b);
            foreach (var f in city.GetComponentsInChildren<MeshFilter>(true))
            {
                List<Move> L; if (!f.sharedMesh || !by.TryGetValue(f.name, out L)) continue; if (!f.sharedMesh.isReadable) continue; by.Remove(f.name); var P = f.sharedMesh.vertices; int done = 0;
                foreach (var m in L) if (Shift(b, m, P)) { lots.Add(m.lot); done++; } else Debug.LogWarning("Spire: " + f.name + " has changed since a house in it was enlarged. SpireRooms/grow.bytes needs a new count.");
                if (done == 0) continue; var q = UnityEngine.Object.Instantiate(f.sharedMesh); q.name = f.sharedMesh.name; q.vertices = P; q.RecalculateBounds(); f.sharedMesh = q; Lift.Made(f, q);
            }
            if (by.Count > 0) Debug.LogWarning("Spire: a model with enlarged houses is missing in the city");
        }
        static Dictionary<string, List<Move>> Read(byte[] b)
        {
            int at = 4; Func<int> I = () => { int v = BitConverter.ToInt32(b, at); at += 4; return v; }; Func<float> F = () => { float v = BitConverter.ToSingle(b, at); at += 4; return v; }; var by = new Dictionary<string, List<Move>>(); int houses = I();
            for (int h = 0; h < houses; h++)
            {
                I(); int l = I(); string name = System.Text.Encoding.ASCII.GetString(b, at, l); at += l; float x = F(), z = F(), a = F(), w = F(), d = F(); var m = new Move { lot = new Lot { x = x, z = z, s = Mathf.Sin(a), c = Mathf.Cos(a), w = w / 2, d = d / 2 }, verts = I(), sum = (uint)I(), n = I(), runs = I() }; m.at = at; at += m.runs * 8 + m.n * 6;
                List<Move> L; if (!by.TryGetValue(name, out L)) by[name] = L = new List<Move>(); L.Add(m);
            }
            return by;
        }
        // moves the corners of one house; not one of them if the model is another
        static bool Shift(byte[] b, Move m, Vector3[] P)
        {
            if (P.Length != m.verts) return false; uint sum = 0; for (int r = 0; r < m.runs; r++) { int a = BitConverter.ToInt32(b, m.at + r * 8), n = BitConverter.ToInt32(b, m.at + r * 8 + 4); for (int i = a; i < a + n; i++) sum += (uint)(Mm(P[i].x) * 73 + Mm(P[i].y) * 179 + Mm(P[i].z) * 283); }
            if (sum != m.sum) return false; int o = m.at + m.runs * 8; for (int r = 0; r < m.runs; r++) { int a = BitConverter.ToInt32(b, m.at + r * 8), n = BitConverter.ToInt32(b, m.at + r * 8 + 4); for (int i = a; i < a + n; i++, o += 6) P[i] += new Vector3(BitConverter.ToInt16(b, o) * .00025f, BitConverter.ToInt16(b, o + 2) * .00025f, BitConverter.ToInt16(b, o + 4) * .00025f); } return true;
        }
        public static bool Any { get { return lots.Count > 0; } }
        /// does a grown house stand here
        public static bool On(float x, float z, float r) { foreach (var l in lots) { float a = x - l.x, b = z - l.z; if (Mathf.Abs(a * l.c - b * l.s) < l.w + r && Mathf.Abs(a * l.s + b * l.c) < l.d + r) return true; } return false; }
        /// out of the grown houses, as far as somebody is wide: to the front or to the side. Behind the house its side runs on, slanting back, until it lies behind the old edge of the path, so that nobody is thrown aside at the back corner
        public static Vector3 Fit(Vector3 p, float r)
        {
            for (int n = 0; n < 2; n++) foreach (var l in lots)
            {
                float x = p.x - l.x, z = p.z - l.z, u = x * l.c - z * l.s, v = x * l.s + z * l.c, W = l.w + r - Mathf.Max(0, -l.d - v) * .3f, D = l.d + r; if (v < -l.d - 3 || Mathf.Abs(u) >= W || v >= D) continue;
                if (D - v < W - Mathf.Abs(u)) v = D; else u = (u < 0 ? -1 : 1) * W; p.x = l.x + u * l.c + v * l.s; p.z = l.z - u * l.s + v * l.c;
            }
            return p;
        }
    }
}
