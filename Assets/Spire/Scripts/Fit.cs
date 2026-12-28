// The poses were drawn for another body. This fits them to the body that is worn, whatever the sliders say: the feet stand on the ground with bent knees and a heel that lifts,
// and arms at rest stay outside the hips and the coat. It works on the finished pose, in the space of the figure, and never changes the pose itself.
using System.Collections.Generic;
using UnityEngine;

namespace SpireTest
{
    public class Fit
    {
        const int Rows = 26; const float Low = -.22f, Step = .03f, Raise = .40f;
        readonly Vector3[] sole = new Vector3[3]; readonly Vector3[] girth = new Vector3[Rows]; readonly bool[] has = new bool[Rows]; readonly float hips, chest; public readonly bool ok;
        readonly Quaternion[] held = { Quaternion.identity, Quaternion.identity }; float calm = 1, high;

        /// how thick the body is at every height, and where the soles are, from the mesh as it is worn
        public Fit(Vector3[] P, BoneWeight[] W, int[] up, Vector3[] J, List<Vector3[]> cloth)
        {
            hips = 0; chest = J[1].y - J[0].y; if (J.Length < 13) return; var part = new int[J.Length]; for (int i = 0; i < J.Length; i++) { int k = i; while (k > 12) k = up[k]; part[i] = k <= 1 ? 0 : k == 2 ? 1 : k <= 6 ? 2 : 3; }
            var xs = new List<float>[Rows]; var zs = new List<float>[Rows]; for (int i = 0; i < Rows; i++) { xs[i] = new List<float>(); zs[i] = new List<float>(); }
            float z0 = 9, z1 = -9; var feet = new List<Vector3>();
            for (int i = 0; i < P.Length; i++)
            {
                int b = W[i].boneIndex0; var p = P[i]; if (b == 11 || b == 12) { if (p.y < J[11].y * .40f) { feet.Add(p); z0 = Mathf.Min(z0, p.z); z1 = Mathf.Max(z1, p.z); } continue; }
                if (part[b] == 1 || part[b] == 2) continue; float h = p.y - J[0].y; int r = Mathf.RoundToInt((h - Low) / Step); if (r < 0 || r >= Rows || Mathf.Abs(h - Low - r * Step) > .02f) continue; xs[r].Add(Mathf.Abs(p.x)); zs[r].Add(p.z);
            }
            for (int r = 0; r < Rows; r++) { if (xs[r].Count < 20) continue; has[r] = true; xs[r].Sort(); zs[r].Sort(); int n = xs[r].Count; girth[r] = new Vector3(xs[r][(int)(n * .985f)], zs[r][(int)(n * .985f)], -zs[r][(int)(n * .015f)]); }
            // what hangs at the sides counts too
            foreach (var c in cloth) foreach (var p in c) { int r = Mathf.RoundToInt((p.y - J[0].y - Low) / Step); if (r >= 0 && r < Rows && has[r] && r < 11) girth[r].x = Mathf.Min(girth[r].x + .05f, Mathf.Max(girth[r].x, Mathf.Abs(p.x))); }
            if (feet.Count < 20 || z1 - z0 < .05f) return; float len = z1 - z0; System.Func<float, float, float> low = (a, b) => { float m = 9; foreach (var p in feet) if (p.z >= a && p.z <= b) m = Mathf.Min(m, p.y); return m > 8 ? 0 : m; }; var k0 = J[11];
            sole[0] = new Vector3(0, low(z0, z0 + .05f) - k0.y, z0 + .012f - k0.z); sole[1] = new Vector3(0, low(z0 + len * .55f, z0 + len * .8f) - k0.y, z0 + len * .7f - k0.z); sole[2] = new Vector3(0, low(z1 - .03f, z1) - k0.y, z1 - .012f - k0.z); ok = true;
        }
        bool Thick(float h, out Vector3 g) { g = Vector3.zero; float t = (h - Low) / Step; if (t < 0 || t >= Rows - 1 || h > .44f) return false; int i = (int)t; if (!has[i] || !has[i + 1]) return false; g = Vector3.Lerp(girth[i], girth[i + 1], t - i); return true; }
        float Stand(Quaternion r) { return -Mathf.Min((r * sole[0]).y, Mathf.Min((r * sole[1]).y, (r * sole[2]).y)); }   // how high the ankle stands when the foot just touches
        static float Pitch(Vector3 f) { return Mathf.Asin(Mathf.Clamp(-f.y, -1, 1)); }

        /// air: feet that are off the ground; busy: in the middle of a blow, where the arms do as they please
        public void Work(Transform root, Transform[] hb, bool air, bool busy, float dt)
        {
            if (!ok) return; if (dt > 0) { high = Mathf.MoveTowards(high, air ? 1 : 0, dt * 9); calm = Mathf.MoveTowards(calm, busy ? 0 : 1, dt * (busy ? 14 : 5)); }
            Legs(root, hb); Arms(root, hb, dt);
        }
        void Legs(Transform root, Transform[] hb)
        {
            var back = Quaternion.Inverse(root.rotation); System.Func<int, Vector3> at = i => root.InverseTransformPoint(hb[i].position); System.Func<int, Quaternion> turn = i => back * hb[i].rotation;
            var R0 = turn(0); float on = (1 - Rig.Smooth(.7f, 1.2f, Mathf.Acos(Mathf.Clamp((R0 * Vector3.up).y, -1, 1)))) * (1 - high); if (on <= 0) return;
            float l0 = at(11).y - Stand(turn(11)), l1 = at(12).y - Stand(turn(12)), up = Raise * Mathf.Max(0, -Mathf.Min(l0, l1)) * on; hb[0].localPosition += new Vector3(0, up, 0); var mid = at(0); var ahead = R0 * Vector3.forward; ahead.y = 0; ahead = ahead.sqrMagnitude > 1e-4f ? ahead.normalized : Vector3.forward;
            for (int i = 0; i < 2; i++)
            {
                int h = 7 + 2 * i, k = 8 + 2 * i, f = 11 + i; float w = (1 - Rig.Smooth(.015f, .10f, (i == 0 ? l0 : l1) + up)) * on; if (w <= 0) continue;
                Vector3 H = at(h), K = at(k), A = at(f); Quaternion Rh = turn(h), Rk = turn(k), Rf = turn(f); var fw = Rf * Vector3.forward; var flat = new Vector3(fw.x, 0, fw.z); if (flat.magnitude < .25f) flat = ahead; flat.Normalize();
                // a foot in front lies flat, one behind stands on its ball
                float p0 = Pitch(fw), behind = Rig.Smooth(-.02f, .22f, -Vector3.Dot(A - mid, ahead)), p = p0 > 0 ? Mathf.Min(.85f, p0 * behind) : Mathf.Max(-.30f, p0 * .6f); var look = Quaternion.LookRotation(flat); float a1 = (K - H).magnitude, a2 = (A - K).magnitude, full = (a1 + a2) * .997f;
                Quaternion R; Vector3 T; Foot(Rf, look, p, w, on, A, out R, out T);
                if ((T - H).magnitude > full && w > .3f) { float lo = p, hi = 1.05f; for (int n = 0; n < 8; n++) { float c = (lo + hi) / 2; Foot(Rf, look, c, w, on, A, out R, out T); if ((T - H).magnitude > full) lo = c; else hi = c; } Foot(Rf, look, hi, w, on, A, out R, out T); }
                var d = T - H; float D = d.magnitude; if (D > full) { T = H + d * (full / D); d = T - H; D = full; } if (D < 1e-3f) continue; var u = d / D; var q = K - H; q -= u * Vector3.Dot(q, u); var g = Rh * Vector3.forward; g -= u * Vector3.Dot(g, u); q += g.normalized * Mathf.Max(0, .04f - q.magnitude); if (q.sqrMagnitude < 1e-8f) continue; q.Normalize();
                float x = (a1 * a1 - a2 * a2 + D * D) / (2 * D); var K2 = H + u * x + q * Mathf.Sqrt(Mathf.Max(0, a1 * a1 - x * x)); var Q = Quaternion.FromToRotation(K - H, K2 - H); var Z = Quaternion.FromToRotation(Q * (A - K), T - K2) * Q;
                hb[h].rotation = root.rotation * (Q * Rh); hb[k].rotation = root.rotation * (Z * Rk); hb[f].rotation = root.rotation * R;
            }
        }
        void Foot(Quaternion Rf, Quaternion look, float p, float w, float on, Vector3 A, out Quaternion R, out Vector3 T) { R = Quaternion.Slerp(Rf, look * Quaternion.Euler(p * Mathf.Rad2Deg, 0, 0), w); float y = Stand(R); T = A; T.y = Mathf.Max(Mathf.Lerp(A.y, y, on), Mathf.Lerp(A.y, y, w)); }

        static readonly Vector2[] Beads = { new Vector2(0, .040f), new Vector2(-.12f, .045f), new Vector2(-.23f, .040f), new Vector2(-.31f, .052f) };
        void Arms(Transform root, Transform[] hb, float dt)
        {
            var back = Quaternion.Inverse(root.rotation); var P0 = root.InverseTransformPoint(hb[0].position); var P1 = root.InverseTransformPoint(hb[1].position); Quaternion R0 = back * hb[0].rotation, R1 = back * hb[1].rotation;
            for (int a = 0; a < 2; a++)
            {
                int s = 3 + 2 * a, e = s + 1; var S = root.InverseTransformPoint(hb[s].position); var E0 = root.InverseTransformPoint(hb[e].position) - S; var Re = back * hb[e].rotation; var tot = Quaternion.identity; float side = Vector3.Dot(S - P1, R1 * Vector3.right) > 0 ? 1 : -1;
                if (calm > 0) for (int it = 0; it < 4; it++)
                {
                    var E = S + tot * E0; float most = .002f; Vector3 P = Vector3.zero, O = Vector3.zero;
                    foreach (var c in Beads) for (int b = 0; b < 2; b++)
                    {
                        var p = E + tot * (Re * new Vector3(0, c.x, 0)); var r = b == 0 ? R0 : R1; var q = Quaternion.Inverse(r) * (p - (b == 0 ? P0 : P1)); float h = q.y + (b == 0 ? hips : chest); if (b == 0 != h < .12f) continue; Vector3 g; if (!Thick(h, out g)) continue;
                        float X = g.x + c.y, Z = (q.z > 0 ? g.y : g.z) + c.y, o = new Vector2(q.x / X, q.z / Z).magnitude; if (o >= 1) continue; var t = new Vector3(q.x, 0, q.z); if (o < .35f) { t.x += side * X * (.35f - o); o = Mathf.Max(.05f, new Vector2(t.x / X, t.z / Z).magnitude); }
                        var way = r * (t / o - new Vector3(q.x, 0, q.z)); float m = way.magnitude; if (m > most) { most = m; P = p; O = way; }
                    }
                    if (O == Vector3.zero) break; tot = Quaternion.FromToRotation(P - S, P + O - S) * tot;
                }
                // an arm that is deep in the body is only on its way through: leave it
                float an = Quaternion.Angle(Quaternion.identity, tot) * Mathf.Deg2Rad; tot = Quaternion.Slerp(Quaternion.identity, tot, (1 - Rig.Smooth(.6f, 1.0f, an)) * calm); held[a] = dt > 0 ? Quaternion.Slerp(held[a], tot, 1 - Mathf.Exp(-13 * dt)) : tot;
                if (Quaternion.Angle(Quaternion.identity, held[a]) > .05f) hb[s].rotation = root.rotation * (held[a] * (back * hb[s].rotation));
            }
        }
    }
}
