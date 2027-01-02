// Parts of a boss that break off: what becomes of the body (Abel, 31 December). Without Unity, on plain numbers, so that it can be drawn and looked at outside the game.
// Nothing is modelled anew. Of a body's own mesh the corners that belong to a part are found (PartCut in PartsCore.cs); when it breaks they are drawn together at the cut,
// which closes it, so there is never a hole; a small jagged cap in the colour of a fresh break lies on it. The same corners once more are the piece that falls.
// The cracks are thin lines laid just over the surface where wavy planes go through the part: a few at first, then more and wider.
using System;
using System.Collections.Generic;

namespace SpireTest
{
    /// a little mesh of its own: three numbers for each place and direction, three corners for each triangle; from: the corner of the body it goes with (for its joints), or -1
    public class PartMesh { public readonly List<float> P = new List<float>(), N = new List<float>(); public readonly List<int> I = new List<int>(), from = new List<int>(); public int Count { get { return from.Count; } } public int Add(float x, float y, float z, float a, float b, float c, int f) { P.Add(x); P.Add(y); P.Add(z); N.Add(a); N.Add(b); N.Add(c); from.Add(f); return from.Count - 1; } }

    public class PartShape
    {
        readonly float[] P, N; readonly int[] X; readonly byte[] bone; readonly int nv; public readonly BreakD D; readonly int joints;
        /// which cut each corner belongs to, 0: none. how many corners are in it
        public readonly byte[] In; public readonly int Corners;
        /// bone: the joint that holds each corner most; joints: how many the body has (the right hand's weapon hangs on number joints, the left one's on joints + 1)
        public PartShape(float[] P, float[] N, int[] X, byte[] bone, int joints, BreakD d)
        {
            this.P = P; this.N = N; this.X = X; this.bone = bone; this.joints = joints; D = d; nv = P.Length / 3; In = new byte[nv]; for (int k = 0; k < d.cuts.Length; k++)
            {
                var q = d.cuts[k]; for (int i = 0; i < nv; i++) { float h; if (!Inside(q, i, out h)) continue; if (In[i] == 0) Corners++; In[i] = (byte)(k + 1); }
            }
        }
        bool Inside(PartCut q, int i, out float h)
        {
            h = 0; if (q.bones.Length > 0 && bone != null) { bool any = false; foreach (int b in q.bones) if (bone[i] == (b == 100 ? joints : b == 101 ? joints + 1 : b)) any = true; if (!any) return false; } float x = P[i * 3], y = P[i * 3 + 1], z = P[i * 3 + 2];
            if (q.lo != null && (x < q.lo[0] || y < q.lo[1] || z < q.lo[2])) return false; if (q.hi != null && (x > q.hi[0] || y > q.hi[1] || z > q.hi[2])) return false; x -= q.c[0]; y -= q.c[1]; z -= q.c[2]; float far = (float)Math.Sqrt(x * x + y * y + z * z); if (q.how != PartCut.How.Point) return far > q.r;
            float m = (float)Math.Sqrt(q.n[0] * q.n[0] + q.n[1] * q.n[1] + q.n[2] * q.n[2]); h = (x * q.n[0] + y * q.n[1] + z * q.n[2]) / m; return h > 0;
        }
        // a number between 0 and 1 that is always the same for the same place: two corners in one place must go to one place
        static float Die(float x, float y, float z) { double s = Math.Sin(Math.Round(x * 500) * 12.9898 + Math.Round(y * 500) * 78.233 + Math.Round(z * 500) * 37.719) * 43758.5453; return (float)(s - Math.Floor(s)); }
        static void One(float[] v) { float m = (float)Math.Sqrt(v[0] * v[0] + v[1] * v[1] + v[2] * v[2]); if (m > 1e-9f) { v[0] /= m; v[1] /= m; v[2] /= m; } }
        void Drawn(int i, float[] o)
        {
            var q = D.cuts[In[i] - 1]; float x = P[i * 3], y = P[i * 3 + 1], z = P[i * 3 + 2]; if (q.how == PartCut.How.Round) { float a = x - q.c[0], b = y - q.c[1], c = z - q.c[2], m = (float)Math.Sqrt(a * a + b * b + c * c), to = (q.r + (m - q.r) * .10f * (.4f + Die(x, y, z))) / m; o[0] = q.c[0] + a * to; o[1] = q.c[1] + b * to; o[2] = q.c[2] + c * to; return; } o[0] = q.c[0]; o[1] = q.c[1]; o[2] = q.c[2];
        }
        /// the body without the part: the same corners, those of the part drawn together. p and n hold the body's places and directions and are changed
        public void Stump(float[] p, float[] n)
        {
            var o = new float[3]; for (int i = 0; i < nv; i++) { if (In[i] == 0) continue; Drawn(i, o); p[i * 3] = o[0]; p[i * 3 + 1] = o[1]; p[i * 3 + 2] = o[2]; var q = D.cuts[In[i] - 1]; if (q.how == PartCut.How.Point) { n[i * 3] = q.n[0]; n[i * 3 + 1] = q.n[1]; n[i * 3 + 2] = q.n[2]; } }
        }
        // some corner of the body beside the cut, for the joints the cap hangs on
        int Near(PartCut q) { int b = 0; float bd = 1e9f; for (int i = 0; i < nv; i++) { if (In[i] != 0) continue; float h; var was = q.lo; if (q.bones.Length > 0 && bone != null && !Array.Exists(q.bones, k => k == bone[i])) continue; float x = P[i * 3] - q.c[0], y = P[i * 3 + 1] - q.c[1], z = P[i * 3 + 2] - q.c[2]; h = x * x + y * y + z * z; if (h < bd) { bd = h; b = i; } } return bd < 1e9f ? b : -1; }
        /// the fresh break: a low jagged hill over each cut. down: the other way round, for the end of the piece
        public PartMesh Cap(bool down)
        {
            var m = new PartMesh(); for (int k = 0; k < D.cuts.Length; k++)
            {
                var q = D.cuts[k]; if (q.how != PartCut.How.Point) continue; float R; var n = new[] { q.n[0], q.n[1], q.n[2] }; One(n); if (down) for (int i = 0; i < 3; i++) n[i] = -n[i]; var u = Math.Abs(n[1]) < .9f ? new float[] { n[2], 0, -n[0] } : new float[] { 0, n[2], -n[1] }; One(u); var v = new[] { n[1] * u[2] - n[2] * u[1], n[2] * u[0] - n[0] * u[2], n[0] * u[1] - n[1] * u[0] };
                // how far the edge really is in each direction: along the triangles that are cut. A thing that only leaned on the body leaves no break there
                const int S = 14; var far = new float[S]; bool any = false; for (int t = 0; t + 2 < X.Length; t += 3)
                {
                    int have = 0; for (int j = 0; j < 3; j++) if (In[X[t + j]] == k + 1) have++; if (have == 0 || have == 3) continue; for (int j = 0; j < 3; j++)
                    {
                        int i = X[t + j]; float x = P[i * 3] - q.c[0], y = P[i * 3 + 1] - q.c[1], z = P[i * 3 + 2] - q.c[2]; if (Math.Abs(x * n[0] + y * n[1] + z * n[2]) > .05f) continue; float a = x * u[0] + y * u[1] + z * u[2], b = x * v[0] + y * v[1] + z * v[2]; int s = ((int)Math.Round(Math.Atan2(b, a) / (2 * Math.PI) * S) % S + S) % S; far[s] = Math.Max(far[s], (float)Math.Sqrt(a * a + b * b)); any = true;
                    }
                }
                if (!any) continue; R = 0; for (int s = 0; s < S; s++) { far[s] = Math.Min(far[s], q.cap); R = Math.Max(R, far[s]); }
                for (int s = 0; s < S; s++) if (far[s] <= 0) { float a = 0; for (int j = 1; j < S && a <= 0; j++) a = Math.Max(far[(s + j) % S], far[(s + S - j) % S]); far[s] = -a; } for (int s = 0; s < S; s++) far[s] = Math.Abs(far[s]) * 1.03f;
                int f = Near(q); Func<int, float, float, float[]> at = (s, r, h) => { double g = s * 2 * Math.PI / S; float a = (float)Math.Cos(g) * r * far[(s % S + S) % S], b = (float)Math.Sin(g) * r * far[(s % S + S) % S]; return new[] { q.c[0] + u[0] * a + v[0] * b + n[0] * h * R, q.c[1] + u[1] * a + v[1] * b + n[1] * h * R, q.c[2] + u[2] * a + v[2] * b + n[2] * h * R }; };
                Func<int, int, float> high = (s, ring) => ring == 0 ? -.06f : (ring == 1 ? .10f : .22f) + .30f * Die(((s % S + S) % S) * .37f + ring, q.c[0], k); var top = at(0, 0, .30f);
                for (int s = 0; s < S; s++) for (int ring = 0; ring < 3; ring++)
                {
                    float r0 = 1 - ring * .33f, r1 = 1 - (ring + 1) * .33f; var A = at(s, r0, high(s, ring)); var B = at(s + 1, r0, high(s + 1, ring)); if (ring == 2) { Flat(m, A, B, top, n, f); continue; } var C = at(s, r1, high(s, ring + 1)); var E = at(s + 1, r1, high(s + 1, ring + 1)); Flat(m, A, B, E, n, f); Flat(m, A, E, C, n, f);
                }
            }
            return m;
        }
        // one flat triangle that looks the way up points
        static void Flat(PartMesh m, float[] a, float[] b, float[] c, float[] up, int f)
        {
            float x1 = b[0] - a[0], y1 = b[1] - a[1], z1 = b[2] - a[2], x2 = c[0] - a[0], y2 = c[1] - a[1], z2 = c[2] - a[2]; var n = new[] { y1 * z2 - z1 * y2, z1 * x2 - x1 * z2, x1 * y2 - y1 * x2 }; One(n); bool turn = n[0] * up[0] + n[1] * up[1] + n[2] * up[2] < 0; if (turn) { n[0] = -n[0]; n[1] = -n[1]; n[2] = -n[2]; var t = b; b = c; c = t; }
            int i = m.Add(a[0], a[1], a[2], n[0], n[1], n[2], f); m.Add(b[0], b[1], b[2], n[0], n[1], n[2], f); m.Add(c[0], c[1], c[2], n[0], n[1], n[2], f); m.I.Add(i); m.I.Add(i + 1); m.I.Add(i + 2);
        }
        /// the piece that falls, in the body's own measure. Corners that stay on the body are drawn to the cut, so it is closed below. only: one cut of several (-1: all)
        public PartMesh Piece(int only = -1)
        {
            var m = new PartMesh(); var at = new Dictionary<int, int>(); for (int t = 0; t + 2 < X.Length; t += 3)
            {
                int k = 0; for (int j = 0; j < 3; j++) if (In[X[t + j]] != 0) k = In[X[t + j]]; if (k == 0 || only >= 0 && k != only + 1) continue; var q = D.cuts[k - 1]; if (q.how == PartCut.How.Round && (In[X[t]] == 0 || In[X[t + 1]] == 0 || In[X[t + 2]] == 0)) continue;
                for (int j = 0; j < 3; j++) { int i = X[t + j], o; if (!at.TryGetValue(i, out o)) { at[i] = o = In[i] != 0 ? m.Add(P[i * 3], P[i * 3 + 1], P[i * 3 + 2], N[i * 3], N[i * 3 + 1], N[i * 3 + 2], i) : m.Add(q.c[0], q.c[1], q.c[2], -q.n[0], -q.n[1], -q.n[2], i); } m.I.Add(o); }
            }
            return m;
        }
        /// the cracks of step 1, 2 or 3
        public PartMesh Cracks(int step)
        {
            var m = new PartMesh(); if (step < 1 || Corners == 0) return m; float[] lo = { 9, 9, 9 }, hi = { -9, -9, -9 }; for (int i = 0; i < nv; i++) if (In[i] != 0) for (int k = 0; k < 3; k++) { lo[k] = Math.Min(lo[k], P[i * 3 + k]); hi[k] = Math.Max(hi[k], P[i * 3 + k]); }
            float big = Math.Max(hi[0] - lo[0], Math.Max(hi[1] - lo[1], hi[2] - lo[2])), fine = Math.Min(big, .42f), wide = fine * (.006f + .0035f * step), lift = fine * .006f; int lines = step == 1 ? 3 : step == 2 ? 6 : 10; var R = new Random(7 + (int)(D.at[0] * 100) + D.say.Length); var c = new float[3]; var n = new float[3]; var s = new float[3];
            // every line begins at some corner of the part, and the same ones come first at every step
            for (int l = 0; l < lines; l++)
            {
                int pick = R.Next(Corners), o = -1; for (int i = 0; i < nv; i++) if (In[i] != 0 && pick-- == 0) { o = i; break; } for (int k = 0; k < 3; k++) { c[k] = P[o * 3 + k]; n[k] = (float)R.NextDouble() * 2 - 1; s[k] = (float)R.NextDouble() * 2 - 1; } One(n); float d = n[0] * s[0] + n[1] * s[1] + n[2] * s[2]; for (int k = 0; k < 3; k++) s[k] -= n[k] * d; One(s); float len = Math.Min(big, .9f) * (.13f + .07f * (float)R.NextDouble()) * (1 + .25f * (step - 1)), w1 = 31 / fine, w2 = 73 / fine; float ph = (float)R.NextDouble() * 6;
                Func<int, float> f = i => { float x = P[i * 3] - c[0], y = P[i * 3 + 1] - c[1], z = P[i * 3 + 2] - c[2], g = x * s[0] + y * s[1] + z * s[2]; return x * n[0] + y * n[1] + z * n[2] + fine * (.016f * (float)Math.Sin(g * w1 + ph) + .008f * (float)Math.Sin(g * w2)); };
                for (int t = 0; t + 2 < X.Length; t += 3)
                {
                    int a = X[t], b = X[t + 1], e = X[t + 2]; if (In[a] == 0 || In[b] == 0 || In[e] == 0) continue; if (Far(a, c) > len * 1.6f) continue; float fa = f(a), fb = f(b), fe = f(e); if (fa > 0 == fb > 0 && fb > 0 == fe > 0) continue; int na = 0; var q = new float[12]; if (fa > 0 != fb > 0) Mix(a, b, fa / (fa - fb), q, na++ * 6); if (fb > 0 != fe > 0) Mix(b, e, fb / (fb - fe), q, na++ * 6); if (fe > 0 != fa > 0 && na < 2) Mix(e, a, fe / (fe - fa), q, na++ * 6); if (na < 2) continue;
                    float dx = q[6] - q[0], dy = q[7] - q[1], dz = q[8] - q[2], dl = (float)Math.Sqrt(dx * dx + dy * dy + dz * dz); if (dl < big * .0004f) continue; float mx = (q[0] + q[6]) / 2 - c[0], my = (q[1] + q[7]) / 2 - c[1], mz = (q[2] + q[8]) / 2 - c[2], r = (float)Math.Sqrt(mx * mx + my * my + mz * mz); if (r > len) continue; float w = wide * (1 - .75f * r / len);
                    // beside the line, along the surface
                    float nx = (q[3] + q[9]) / 2, ny = (q[4] + q[10]) / 2, nz = (q[5] + q[11]) / 2, sx = (dy * nz - dz * ny) / dl * w, sy = (dz * nx - dx * nz) / dl * w, sz = (dx * ny - dy * nx) / dl * w; var A = new[] { q[0] + nx * lift - sx, q[1] + ny * lift - sy, q[2] + nz * lift - sz }; var B = new[] { q[0] + nx * lift + sx, q[1] + ny * lift + sy, q[2] + nz * lift + sz }; var C = new[] { q[6] + nx * lift + sx, q[7] + ny * lift + sy, q[8] + nz * lift + sz }; var E = new[] { q[6] + nx * lift - sx, q[7] + ny * lift - sy, q[8] + nz * lift - sz }; var up = new[] { nx, ny, nz }; Flat(m, A, B, C, up, a); Flat(m, A, C, E, up, a);
                }
            }
            return m;
        }
        float Far(int i, float[] c) { float x = P[i * 3] - c[0], y = P[i * 3 + 1] - c[1], z = P[i * 3 + 2] - c[2]; return (float)Math.Sqrt(x * x + y * y + z * z); }
        void Mix(int a, int b, float k, float[] o, int at) { for (int i = 0; i < 3; i++) { o[at + i] = P[a * 3 + i] + (P[b * 3 + i] - P[a * 3 + i]) * k; o[at + 3 + i] = N[a * 3 + i] + (N[b * 3 + i] - N[a * 3 + i]) * k; } }
        /// the middle of a small mesh
        public static float[] Middle(PartMesh m) { var c = new float[3]; for (int i = 0; i < m.P.Count; i++) c[i % 3] += m.P[i]; int n = Math.Max(1, m.Count); for (int k = 0; k < 3; k++) c[k] /= n; return c; }
    }
}
