// Which trees go to the picture, in which grade, with or without their shadow (Juno, 31 December). It is Isle.DrawForest's own choice, tree for tree and in the same order,
// only quicker: a table instead of a dictionary looked up for every tree, and for the trees beside and behind the picture a plain sum instead of a call into Unity for each of them
// (Unity itself is asked only where a shadow lies within a centimetre of the edge of the wider picture, so that the answer is its own). Nothing here draws anything: Isle hands the lists on.
// Only Vector3, Matrix4x4, Plane, Bounds and GeometryUtility of Unity are used, so that this file can be run against the old lines outside Unity (ready/juno/6/tools/try_forest.sh).
using System;
using UnityEngine;

namespace SpireTest
{
    public class ForestPick
    {
        /// one square of the wood, as Isle keeps it (the same arrays, not copies)
        public struct Wood { public Bounds box; public float wide; public Matrix4x4[] m; public Vector3[] at; public int[] kind; public int[] sort; public Matrix4x4[][] all; }
        /// what came of it: for each key (kind * 10 + grade) its trees. used: the keys that got any, in the order in which they first got one
        // (the tables grow: the first version held 20 shapes of tree and threw in the city, where the ten newer shapes of the kit stand. Owen's run 4)
        public Matrix4x4[][] list = new Matrix4x4[1800][]; public int[] n = new int[1800]; public int[] used = new int[1800]; public int usedN;
        void Grow(int key) { int s = n.Length; while (s <= key) s *= 2; Array.Resize(ref list, s); Array.Resize(ref n, s); Array.Resize(ref used, s); } /// how many trees were looked at one by one, and how often Unity was asked about a shadow at the edge
        public int Singly, Asked;
        void Add(int key, ref Matrix4x4 m) { if (key >= n.Length) Grow(key); var l = list[key]; int c = n[key]; if (c == 0) used[usedN++] = key; if (l == null) list[key] = l = new Matrix4x4[64]; else if (c == l.Length) { Array.Resize(ref l, c * 2); list[key] = l; } l[c] = m; n[key] = c + 1; }
        void Add(int key, Matrix4x4[] m) { if (key >= n.Length) Grow(key); var l = list[key]; int c = n[key], k = m.Length; if (c == 0) used[usedN++] = key; if (l == null) list[key] = l = new Matrix4x4[Math.Max(64, k)]; if (c + k > l.Length) { int s = l.Length; while (c + k > s) s *= 2; Array.Resize(ref l, s); list[key] = l; } Array.Copy(m, 0, l, c, k); n[key] = c + k; }

        // ---- for the choice beside the game (Isle.Fast 3): nothing of Unity may be called from another thread, so the two questions Unity answered are summed up here
        // (the distance to a box and the box against the planes, in Unity's own way), and the trees are laid ready as they are handed on: trunks of one shape and grade
        // together, and the leaves of one shape and grade together with the number of each tree's colour ----
        bool own; Plane[] planes_;
        static float SqrFar(Bounds b, Vector3 p) { Vector3 c = b.center, e = b.extents; float s = 0, d = p.x - c.x; if (d < -e.x) { d += e.x; s += d * d; } else if (d > e.x) { d -= e.x; s += d * d; } d = p.y - c.y; if (d < -e.y) { d += e.y; s += d * d; } else if (d > e.y) { d -= e.y; s += d * d; } d = p.z - c.z; if (d < -e.z) { d += e.z; s += d * d; } else if (d > e.z) { d -= e.z; s += d * d; } return s; }
        static bool Within(Plane[] P, Bounds b) { Vector3 c = b.center, e = b.extents; for (int i = 0; i < P.Length; i++) { var n = P[i].normal; if (n.x * c.x + n.y * c.y + n.z * c.z + P[i].distance + Mathf.Abs(n.x) * e.x + Mathf.Abs(n.y) * e.y + Mathf.Abs(n.z) * e.z < 0) return false; } return true; }
        public class Sheaf { public Matrix4x4[] list = new Matrix4x4[64]; public float[] tint = new float[64]; public int n, shape, grade, set; public bool leaves; public object block; }
        public readonly System.Collections.Generic.List<Sheaf> sheaves = new System.Collections.Generic.List<Sheaf>(); readonly System.Collections.Generic.Dictionary<int, Sheaf> sheafOf = new System.Collections.Generic.Dictionary<int, Sheaf>();
        Sheaf Of(bool leaves, int set, int shape, int grade) { int k = ((leaves ? 1 + set : 0) * 100000 + shape) * 10 + grade; Sheaf s; if (!sheafOf.TryGetValue(k, out s)) { sheafOf[k] = s = new Sheaf { leaves = leaves, set = set, shape = shape, grade = grade }; sheaves.Add(s); } return s; }
        static void Put(Sheaf s, Matrix4x4[] m, int c, float t) { if (s.n + c > s.list.Length) { int z = s.list.Length; while (s.n + c > z) z *= 2; Array.Resize(ref s.list, z); Array.Resize(ref s.tint, z); } Array.Copy(m, 0, s.list, s.n, c); for (int i = 0; i < c; i++) s.tint[s.n + i] = t; s.n += c; }
        /// after Run: the lists by kind laid together as they are handed on. setOf: which of the nine colours may share a material (IsleFast.Many)
        public void Join(int[] setOf) { for (int i = 0; i < sheaves.Count; i++) sheaves[i].n = 0; for (int i = 0; i < usedN; i++) { int key = used[i], grade = key % 10, kind = key / 10, colour = kind % 9, shape = kind / 9, c = n[key]; Put(Of(false, 0, shape, grade), list[key], c, colour); Put(Of(true, setOf[colour], shape, grade), list[key], c, colour); } }
        Plane[] broad; Vector3 ray, eye; float lean, far; readonly float[] bx = new float[6], by = new float[6], bz = new float[6], bd = new float[6], ax = new float[6], ay = new float[6], az = new float[6];
        const float Drop = 15, Edge = .01f;
        /// the same answer as GeometryUtility.TestPlanesAABB(broad, box): summed up here; Unity is asked where it is closer than a centimetre
        bool Inside(Vector3 c, Vector3 size)
        {
            float ex = size.x * .5f, ey = size.y * .5f, ez = size.z * .5f; bool near = false;
            for (int i = 0; i < 6; i++) { float s = bx[i] * c.x + by[i] * c.y + bz[i] * c.z + bd[i] + ax[i] * ex + ay[i] * ey + az[i] * ez; if (s < -Edge) return false; if (s < Edge) near = true; }
            if (!near) return true; Asked++; return own ? Within(broad, new Bounds(c, size)) : GeometryUtility.TestPlanesAABB(broad, new Bounds(c, size));
        }
        // Isle.Casts, word for word but for the last line
        bool Casts(ref Matrix4x4 m, Vector3 at, bool seen)
        {
            float h = m.m11 * 1.4f, r = Mathf.Sqrt(m.m00 * m.m00 + m.m20 * m.m20) * .9f + h * .5f + 1, len = (h + Drop) * lean; at.y += h * .5f; float t = Mathf.Clamp(Vector3.Dot(eye - at, ray), 0, len); if ((at + ray * t - eye).sqrMagnitude > (far + r) * (far + r)) return false; if (seen) return true;
            return Inside(at + ray * (len * .5f), new Vector3(Mathf.Abs(ray.x) * len + r * 2, Mathf.Abs(ray.y) * len + r * 2, Mathf.Abs(ray.z) * len + r * 2));
        }
        /// planes: the picture; broad: the same 12 m wider. a1, a2: where the grades change. far: how far shadows show. rough: the coarser tree throws the shadow of the fine one
        public void Run(Wood[] cells, int count, Vector3 eye, Plane[] planes, Plane[] broad, Vector3 ray, float lean, float a1, float a2, float far, bool rough, bool own = false)
        {
            this.own = own; planes_ = planes;
            for (int i = 0; i < usedN; i++) n[used[i]] = 0; usedN = 0; Singly = Asked = 0; this.broad = broad; this.ray = ray; this.eye = eye; this.lean = lean; this.far = far;
            for (int i = 0; i < 6; i++) { var p = broad[i].normal; bx[i] = p.x; by[i] = p.y; bz[i] = p.z; bd[i] = broad[i].distance; ax[i] = Mathf.Abs(p.x); ay[i] = Mathf.Abs(p.y); az[i] = Mathf.Abs(p.z); }
            for (int ci = 0; ci < count; ci++)
            {
                var c = cells[ci];
                float cd = Mathf.Sqrt(own ? SqrFar(c.box, eye) : c.box.SqrDistance(eye)); bool seen = cd < 1 || (own ? Within(cd > 90 ? planes : broad, c.box) : GeometryUtility.TestPlanesAABB(cd > 90 ? planes : broad, c.box)); if (cd > 90 && !seen) continue;
                float end = cd + c.wide; int whole = cd > a2 * 1.12f ? 2 : cd > a1 * 1.12f && end < a2 && (cd > 135 || cd > far + (c.box.size.y * 1.4f + Drop) * lean + 25) ? 4 : -1;
                if (whole >= 0) { if (seen) for (int g = 0; g < c.sort.Length; g++) Add(c.sort[g] * 10 + whole, c.all[g]); continue; }
                var M = c.m; var A = c.at; var K = c.kind; Singly += M.Length;
                for (int i = 0; i < M.Length; i++)
                {
                    float D = Vector3.Distance(eye, A[i]); int l = D < a1 ? 0 : D < a2 ? 1 : 2, k = K[i] * 10; bool casts = l < 2 && D <= 135 && Casts(ref M[i], A[i], seen); if (!seen && !casts) continue;
                    if (casts && l == 0 && rough) { Add(k + 9, ref M[i]); if (seen) Add(k + 3, ref M[i]); continue; }
                    int how = casts ? seen ? 0 : 6 : l == 2 ? 0 : 3; Add(k + l + how, ref M[i]);
                    if (l > 0 && D < (l == 1 ? a1 : a2) * 1.12f) Add(k + (l == 2 ? 4 : how), ref M[i]);
                }
            }
        }
    }
}
