// Cloth and hair. Every hanging piece is a net of points with weight. The net runs at its own steady beat of 120 steps a second, whatever the picture does,
// and is kept in the space of the joint it hangs from, so that it never trembles and never comes loose. The painted mesh lies on a smooth surface through the net.
using System.Collections.Generic;
using Unity.Burst;
using Unity.Collections;
using Unity.Collections.LowLevel.Unsafe;
using Unity.Jobs;
using UnityEngine;

namespace SpireTest
{
    // what cloth cannot go through: a round bar, thicker at one end
    public struct Bar { public Vector3 a0, b0, a1, b1; public float ra, rb; }
    public struct Tie { public int a, b; public float l, k; public byte slack; }

    // turning, written out so that Burst can take it
    static class Q3
    {
        public static Quaternion Back(Quaternion q) { return new Quaternion(-q.x, -q.y, -q.z, q.w); }
        public static Quaternion Mix(Quaternion a, Quaternion b, float t) { float s = a.x * b.x + a.y * b.y + a.z * b.z + a.w * b.w < 0 ? -t : t, u = 1 - t; var q = new Quaternion(a.x * u + b.x * s, a.y * u + b.y * s, a.z * u + b.z * s, a.w * u + b.w * s); float m = 1 / (float)System.Math.Sqrt(q.x * q.x + q.y * q.y + q.z * q.z + q.w * q.w); return new Quaternion(q.x * m, q.y * m, q.z * m, q.w * m); }
        public static float Degrees(Quaternion q) { float s = (float)System.Math.Sqrt(q.x * q.x + q.y * q.y + q.z * q.z); return s < 1e-5f ? 0 : 2 * (float)System.Math.Atan2(s, System.Math.Abs(q.w)) * 57.29578f; }
    }

    // all the beats of one net within one picture
    [BurstCompile(FloatMode = FloatMode.Fast, DisableSafetyChecks = true)]
    public struct Beats : IJob
    {
        public int C, R, N, steps, bars, front; public bool strand; public float S, floor, begin, dt, clock, carry, fall, damp, air, pad; public Vector3 seat, f1, f2, wind; public Quaternion r1, r2;
        [ReadOnly] public NativeArray<Vector3> home, outward; [ReadOnly] public NativeArray<float> bias, slack; [ReadOnly] public NativeArray<Tie> ties; [ReadOnly] public NativeArray<Bar> bar;
        public NativeArray<Vector3> p, q, v, la, lb, nrm, wall; public NativeArray<byte> hit; public NativeArray<Vector3> at; public NativeArray<Quaternion> rot;
        public void Execute() { for (int s = 1; s <= steps; s++) { float u = steps > 0 && dt > 0 ? (begin + s * Sheet.Beat) / dt : 1; u = u < 0 ? 0 : u > 1 ? 1 : u; Step(f1 + (f2 - f1) * u, Q3.Mix(r1, r2, u), u, clock + s * Sheet.Beat); } }
        static float Gust(float x) { return .6f * (float)System.Math.Sin(x * 1.7f) + .4f * (float)System.Math.Sin(x * 3.9f + 1.3f); }
        void Step(Vector3 f, Quaternion r, float u, float clock)
        {
            const float h = Sheet.Beat; var f0 = at[0]; var r0 = rot[0]; var turn = r * Q3.Back(r0); if (turn.w < 0) turn = new Quaternion(-turn.x, -turn.y, -turn.z, -turn.w); var went = f - f0; float speed = went.magnitude / h, swing = Q3.Degrees(turn) / h, with = carry; if (speed > 4.5f) with = Mathf.Max(with, 1 - (1 - carry) * 4.5f / speed); float round = Mathf.Max(carry, swing > 320 ? 1 - (1 - carry) * 320 / swing : 0); var part = Q3.Mix(new Quaternion(0, 0, 0, 1), turn, round); var fv = went / h * with;
            // the lie of the cloth, for the air that pushes on it
            if (!strand) for (int c = 0; c < C; c++) for (int k = 0; k < R; k++) { int i = c * R + k; var a = p[(c + 1 < C ? c + 1 : c) * R + k] - p[(c > 0 ? c - 1 : c) * R + k]; var b = p[c * R + (k + 1 < R ? k + 1 : k)] - p[c * R + (k > 0 ? k - 1 : k)]; var n = Vector3.Cross(a, b); float m = n.magnitude; nrm[i] = m > 1e-7f ? n / m : new Vector3(0, 0, 0); }
            float dk = (float)System.Math.Exp(-damp * h);
            for (int i = 0; i < N; i++)
            {
                var goal = f + r * ((home[i] - seat) * S); hit[i] = 0; if (i % R == 0) { p[i] = q[i] = goal; v[i] = new Vector3(0, 0, 0); continue; }
                var x = f0 + part * (p[i] - f0) + went * with; q[i] = x; var w = wind * (1 + .55f * Gust(clock * .55f + home[i].x * 1.3f + home[i].y * .8f)); var rel = w - v[i] - fv; float push = Vector3.Dot(rel, nrm[i]); push = push < -5 ? -5 : push > 5 ? 5 : push;
                var a = new Vector3(0, -fall * S, 0) + (strand ? rel * air : nrm[i] * (push * air) + rel * (air * .16f)); var e = (v[i] + a * h) * dk; float s2 = e.sqrMagnitude; if (s2 > 42) e *= (float)System.Math.Sqrt(42 / s2); v[i] = e; x += e * h; p[i] = x + (goal - x) * bias[i];
            }
            int rounds = strand ? 3 : 5;
            for (int it = 0; it < rounds; it++)
            {
                for (int k = 0; k < ties.Length; k++)
                {
                    var t = ties[k]; var d = p[t.b] - p[t.a]; float m = d.magnitude, l = t.l * S; if (m < 1e-6f || t.slack != 0 && m > l) continue; bool A = t.a % R == 0, B = t.b % R == 0; if (A && B) continue; d *= (m - l) / m * t.k; if (A) p[t.b] -= d; else if (B) p[t.a] += d; else { p[t.a] += d * .5f; p[t.b] -= d * .5f; }
                }
                if (it >= rounds - 2) Keep(u, r0);
            }
            // cloth does not stretch, however hard it is pulled
            for (int c = 0; c < C; c++) { int o = c * R; for (int k = 1; k < R; k++) { var d = p[o + k] - p[o]; float m = d.magnitude, l = slack[o + k] * S * 1.015f; if (m > l) p[o + k] = p[o] + d * (l / m); } }
            for (int i = 0; i < N; i++) if (i % R != 0) { var e = (p[i] - q[i]) / h; if (hit[i] != 0) { float vn = Vector3.Dot(e, wall[i]); e = (e - wall[i] * vn) * .86f + wall[i] * (vn < 0 ? vn * .2f : 0); } v[i] = e; }
            // neighbours take each other along: this is what makes it look heavy instead of nervous
            for (int c = 0; c < C; c++) for (int k = 1; k < R; k++) { int i = c * R + k; var s = new Vector3(0, 0, 0); int m = 0; if (c > 0) { s += v[i - R]; m++; } if (c + 1 < C) { s += v[i + R]; m++; } if (k > 1) { s += v[i - 1]; m++; } if (k + 1 < R) { s += v[i + 1]; m++; } q[i] = m > 0 ? v[i] + (s / m - v[i]) * .14f : v[i]; }
            for (int i = 0; i < N; i++) if (i % R != 0) v[i] = q[i];
            at[0] = f; rot[0] = r; var inv = Q3.Back(r); for (int i = 0; i < N; i++) { la[i] = lb[i]; lb[i] = inv * (p[i] - f); }
        }
        void Keep(float u, Quaternion r0)
        {
            for (int i = 0; i < N; i++)
            {
                if (i % R == 0) continue; var x = p[i]; float thick = pad * S * ((i % R) * .6f < 1 ? (i % R) * .6f : 1);
                for (int k = 0; k < bars; k++)
                {
                    var b = bar[k]; var a = b.a0 + (b.a1 - b.a0) * u; var d = b.b0 + (b.b1 - b.b0) * u - a; float dd = d.sqrMagnitude, t = Vector3.Dot(x - a, d) / (dd > 1e-6f ? dd : 1e-6f); t = t < 0 ? 0 : t > 1 ? 1 : t; float rad = b.ra + (b.rb - b.ra) * t + thick; var e = x - a - d * t; float m2 = e.sqrMagnitude; if (m2 >= rad * rad) continue;
                    // out of the body, and rather outwards than through it
                    float m = (float)System.Math.Sqrt(m2); var n = (m > 1e-5f ? e / m : new Vector3(0, 0, 0)) + (r0 * outward[i]) * (strand ? .25f : .55f); float nm = n.magnitude; if (nm < 1e-5f) continue; n /= nm; float need = rad - m, most = (front != 0 ? .05f : .028f) * S; x += n * (need < most ? need : most); hit[i] = 1; wall[i] = n;
                }
                if (x.y < floor + .012f) { x.y = floor + .012f; hit[i] = 1; wall[i] = new Vector3(0, 1, 0); } p[i] = x;
            }
        }
    }

    public class Sheet
    {
        public const float Beat = 1 / 120f;
        public int C, R, N, kind; public bool strand; public Transform joint; public Vector3 seat; public bool fresh = true;
        public NativeArray<Vector3> la, lb; NativeArray<Vector3> home, p, q, v, outward, nrm, wall, at; NativeArray<Quaternion> rot; NativeArray<float> bias, slack; NativeArray<byte> hit; NativeArray<Tie> ties; float carry, fall, damp, air, pad;

        // kinds: 1 the back of a coat, 2 hair, 3 a sash, 4 5 its sides, 6 the front
        public Sheet(int C, int R, Vector3[] home, int kind, Vector3 middle)
        {
            this.C = C; this.R = R; this.kind = kind; N = C * R; strand = kind == 2; const Allocator A = Allocator.Persistent; this.home = new NativeArray<Vector3>(home, A); p = new NativeArray<Vector3>(N, A); q = new NativeArray<Vector3>(N, A); v = new NativeArray<Vector3>(N, A); la = new NativeArray<Vector3>(N, A); lb = new NativeArray<Vector3>(N, A); nrm = new NativeArray<Vector3>(N, A); outward = new NativeArray<Vector3>(N, A); wall = new NativeArray<Vector3>(N, A); at = new NativeArray<Vector3>(1, A); rot = new NativeArray<Quaternion>(1, A); bias = new NativeArray<float>(N, A); slack = new NativeArray<float>(N, A); hit = new NativeArray<byte>(N, A);
            carry = kind == 2 ? .62f : kind == 3 ? .30f : .42f; fall = kind == 2 ? 3.2f : kind == 3 ? 6.5f : 9.8f; damp = kind == 2 ? 5.5f : kind == 3 ? 1.5f : 1.7f; air = kind == 2 ? .8f : kind == 3 ? 3.4f : 2.6f; pad = kind == 3 ? .045f : kind == 1 ? .016f : kind == 6 ? .040f : .026f;
            var T = new List<Tie>(); System.Action<int, int, float, bool> tie = (a, b, k, s) => T.Add(new Tie { a = a, b = b, l = (home[a] - home[b]).magnitude, k = k, slack = (byte)(s ? 1 : 0) });
            for (int c = 0; c < C; c++) for (int r = 0; r < R; r++)
            {
                int i = c * R + r; var o = home[i] - middle; o.y = 0; outward[i] = o.sqrMagnitude > 1e-6f ? o.normalized : Vector3.back; slack[i] = r == 0 ? 0 : slack[i - 1] + (home[i] - home[i - 1]).magnitude; float t = r / (float)(R - 1);
                // the seam holds, and the way a garment is cut fades out towards its hem
                bias[i] = r == 0 ? 1 : strand ? Mathf.Lerp(.085f, .012f, Mathf.Pow(t, .7f)) : kind == 3 ? Mathf.Lerp(.05f, .0006f, Mathf.Sqrt(t)) : Mathf.Lerp(.10f, .0016f, Mathf.Sqrt(t));
                if (r + 1 < R) tie(i, i + 1, 1, false); if (r + 2 < R) tie(i, i + 2, strand ? .5f : .16f, true); if (c + 1 < C) { tie(i, i + R, .92f, false); if (r + 1 < R) { tie(i, i + R + 1, .42f, false); tie(i + 1, i + R, .42f, false); } } if (c + 2 < C) tie(i, i + 2 * R, .14f, true);
            }
            ties = new NativeArray<Tie>(T.ToArray(), A);
        }
        public void Drop() { if (!home.IsCreated) return; home.Dispose(); p.Dispose(); q.Dispose(); v.Dispose(); la.Dispose(); lb.Dispose(); nrm.Dispose(); outward.Dispose(); wall.Dispose(); at.Dispose(); rot.Dispose(); bias.Dispose(); slack.Dispose(); hit.Dispose(); ties.Dispose(); }
        public void Kick(Vector3 k) { for (int i = 0; i < N; i++) v[i] += k * (.25f + .75f * (i % R) / (R - 1f)); }
        public void Start(float S) { var f = joint.position; var r = joint.rotation; for (int i = 0; i < N; i++) { var o = (home[i] - seat) * S; p[i] = q[i] = f + r * o; v[i] = Vector3.zero; la[i] = lb[i] = o; } at[0] = f; rot[0] = r; fresh = false; }
        public JobHandle Run(Vector3 f1, Quaternion r1, int steps, float begin, float dt, float S, NativeArray<Bar> bar, int nb, Vector3 wind, float clock, float floor)
        {
            return new Beats { C = C, R = R, N = N, steps = steps, bars = nb, front = kind == 6 ? 1 : 0, strand = strand, S = S, floor = floor, begin = begin, dt = dt, clock = clock, carry = carry, fall = fall, damp = damp, air = air, pad = pad, seat = seat, f1 = f1, f2 = joint.position, r1 = r1, r2 = joint.rotation, wind = wind, home = home, outward = outward, bias = bias, slack = slack, ties = ties, bar = bar, p = p, q = q, v = v, la = la, lb = lb, nrm = nrm, wall = wall, hit = hit, at = at, rot = rot }.Schedule();
        }
        // the net as it is to be seen now, in the space of its joint
        public Vector3 At(int i, float t) { return la[i] + (lb[i] - la[i]) * t; }
    }

    // a finer, smooth surface through a net, and which way it lies
    [BurstCompile(FloatMode = FloatMode.Fast, DisableSafetyChecks = true)]
    struct Surface : IJob
    {
        const int Fine = Drape.Fine; public int C, R, from; public float t; public Vector3 f; public Quaternion r; [ReadOnly] public NativeArray<Vector3> la, lb; public NativeArray<Vector3> W; [NativeDisableContainerSafetyRestriction] public NativeArray<Vector3> S, A, B, Q;
        static Vector3 Curve(Vector3 a, Vector3 b, Vector3 c, Vector3 d, float u) { return .5f * (2 * b + (c - a) * u + (2 * a - 5 * b + 4 * c - d) * (u * u) + (3 * b - a - 3 * c + d) * (u * u * u)); }
        Vector3 At(int i) { return la[i] + (lb[i] - la[i]) * t; }
        public void Execute()
        {
            int fc = (C - 1) * Fine + 1, fr = (R - 1) * Fine + 1;
            for (int k = 0; k < R; k++) for (int c = 0; c < C; c++)
            {
                var b = At(c * R + k); if (c + 1 == C) { W[(fc - 1) * R + k] = b; break; } var e = At((c + 1) * R + k); var a = c > 0 ? At((c - 1) * R + k) : 2 * b - e; var d = c + 2 < C ? At((c + 2) * R + k) : 2 * e - b; W[c * Fine * R + k] = b; W[(c * Fine + 1) * R + k] = Curve(a, b, e, d, 1 / 3f); W[(c * Fine + 2) * R + k] = Curve(a, b, e, d, 2 / 3f);
            }
            for (int c = 0; c < fc; c++) for (int k = 0; k < R; k++)
            {
                int o = c * R; var b = W[o + k]; if (k + 1 == R) { S[from + c * fr + fr - 1] = b; break; } var e = W[o + k + 1]; var a = k > 0 ? W[o + k - 1] : 2 * b - e; var d = k + 2 < R ? W[o + k + 2] : 2 * e - b; int z = from + c * fr + k * Fine; S[z] = b; S[z + 1] = Curve(a, b, e, d, 1 / 3f); S[z + 2] = Curve(a, b, e, d, 2 / 3f);
            }
            for (int c = 0; c < fc; c++) for (int k = 0; k < fr; k++) { int i = from + c * fr + k; var a = (S[from + (c + 1 < fc ? c + 1 : c) * fr + k] - S[from + (c > 0 ? c - 1 : c) * fr + k]).normalized; var b = S[from + c * fr + (k + 1 < fr ? k + 1 : k)] - S[from + c * fr + (k > 0 ? k - 1 : k)]; var n = Vector3.Cross(a, b).normalized; A[i] = r * a; Q[i] = r * n; B[i] = r * Vector3.Cross(n, a); }
            for (int i = from; i < from + fc * fr; i++) S[i] = f + r * S[i];
        }
    }
    [BurstCompile(FloatMode = FloatMode.Fast, DisableSafetyChecks = true)]
    struct Corners : IJobParallelFor
    {
        public float scale; [ReadOnly] public NativeArray<int> first, wide; [ReadOnly] public NativeArray<Vector2> uv; [ReadOnly] public NativeArray<Vector3> off, nrm, tan, S, A, B, Q; [WriteOnly] public NativeArray<Vector3> P, N; [WriteOnly] public NativeArray<Vector4> T;
        // first: the net's upper left point for this corner; wide: how far it is to the next column
        public void Execute(int i)
        {
            int z = first[i], w = wide[i]; float u = uv[i].x, v = uv[i].y, a = (1 - u) * (1 - v), b = u * (1 - v), d = (1 - u) * v, e = u * v; var x = A[z] * a + A[z + w] * b + A[z + 1] * d + A[z + w + 1] * e; var y = B[z] * a + B[z + w] * b + B[z + 1] * d + B[z + w + 1] * e; var n = Q[z] * a + Q[z + w] * b + Q[z + 1] * d + Q[z + w + 1] * e; var o = S[z] * a + S[z + w] * b + S[z + 1] * d + S[z + w + 1] * e;
            var q = off[i] * scale; P[i] = o + x * q.x + y * q.y + n * q.z; q = nrm[i]; N[i] = x * q.x + y * q.y + n * q.z; q = tan[i]; q = x * q.x + y * q.y + n * q.z; T[i] = new Vector4(q.x, q.y, q.z, 1);
        }
    }

    // the painted mesh of all the cloth of one figure
    public class Drape
    {
        public class Cut { public int bone, kind, C, R; public Vector3[] home; }
        public class Raw { public Cut[] cuts; public byte[] grid, mat; public Vector2[] uv; public Vector3[] off, nrm, tan; public Color32[] C; public int[] I; }
        public const int Fine = 3; readonly Sheet[] nets; readonly int[] from; public readonly Mesh mesh = new Mesh(); int n; NativeArray<Vector3> P, N, S, A, B, Q, off, nrm, tan; NativeArray<Vector4> T; NativeArray<Vector2> uv; NativeArray<int> first, wide; readonly NativeArray<Vector3>[] work; JobHandle job;
        public Drape(Raw raw, Sheet[] nets, Color32[] C)
        {
            this.nets = nets; n = raw.uv.Length; const Allocator L = Allocator.Persistent; from = new int[nets.Length]; work = new NativeArray<Vector3>[nets.Length]; int all = 0; for (int i = 0; i < nets.Length; i++) { from[i] = all; all += ((nets[i].C - 1) * Fine + 1) * ((nets[i].R - 1) * Fine + 1); work[i] = new NativeArray<Vector3>(((nets[i].C - 1) * Fine + 1) * nets[i].R, L); }
            P = new NativeArray<Vector3>(n, L); N = new NativeArray<Vector3>(n, L); T = new NativeArray<Vector4>(n, L); S = new NativeArray<Vector3>(all, L); A = new NativeArray<Vector3>(all, L); B = new NativeArray<Vector3>(all, L); Q = new NativeArray<Vector3>(all, L); off = new NativeArray<Vector3>(raw.off, L); nrm = new NativeArray<Vector3>(raw.nrm, L); tan = new NativeArray<Vector3>(raw.tan, L); uv = new NativeArray<Vector2>(n, L); first = new NativeArray<int>(n, L); wide = new NativeArray<int>(n, L);
            for (int i = 0; i < n; i++) { int g = raw.grid[i], fc = (nets[g].C - 1) * Fine, fr = (nets[g].R - 1) * Fine; float u = raw.uv[i].x * Fine, v = raw.uv[i].y * Fine; int c = (int)u, k = (int)v; if (c >= fc) c = fc - 1; if (k >= fr) k = fr - 1; first[i] = from[g] + c * (fr + 1) + k; wide[i] = fr + 1; uv[i] = new Vector2(u - c, v - k); }
            mesh.name = "cloth"; mesh.MarkDynamic(); mesh.vertices = new Vector3[n]; mesh.normals = new Vector3[n]; mesh.tangents = new Vector4[n]; mesh.colors32 = C; var U = new Vector4[n]; for (int i = 0; i < n; i++) U[i] = new Vector4(raw.mat[i], 0, 0, 0); mesh.SetUVs(0, U); { var R0 = new Vector3[n]; for (int i = 0; i < n; i++) R0[i] = new Vector3(raw.uv[i].x * .072f, -raw.uv[i].y * .072f, raw.off[i].z + raw.grid[i] * 3); mesh.SetUVs(1, R0); mesh.SetUVs(2, raw.nrm); } mesh.triangles = raw.I; mesh.bounds = new Bounds(Vector3.zero, Vector3.one * 5);
        }
        public void Drop() { if (!P.IsCreated) return; job.Complete(); P.Dispose(); N.Dispose(); T.Dispose(); S.Dispose(); A.Dispose(); B.Dispose(); Q.Dispose(); off.Dispose(); nrm.Dispose(); tan.Dispose(); uv.Dispose(); first.Dispose(); wide.Dispose(); foreach (var w in work) w.Dispose(); Object.Destroy(mesh); }
        // t: how far between the last two beats. The mesh stands in the space of "origin"
        public void Lay(float t, Vector3 origin)
        {
            JobHandle h = default(JobHandle); for (int g = 0; g < nets.Length; g++) { var s = nets[g]; var q = new Surface { C = s.C, R = s.R, from = from[g], t = t, f = s.joint.position - origin, r = s.joint.rotation, la = s.la, lb = s.lb, W = work[g], S = S, A = A, B = B, Q = Q }.Schedule(); h = JobHandle.CombineDependencies(h, q); }
            job = new Corners { scale = nets.Length > 0 ? nets[0].joint.lossyScale.y : 1, first = first, wide = wide, uv = uv, off = off, nrm = nrm, tan = tan, S = S, A = A, B = B, Q = Q, P = P, N = N, T = T }.Schedule(n, 1024, h); JobHandle.ScheduleBatchedJobs();
        }
        public void Show() { job.Complete(); mesh.SetVertices(P); mesh.SetNormals(N); mesh.SetTangents(T); }
    }

    // all that swings on one figure
    public class Swing
    {
        class Lock { public Sheet s; public Transform[] t; public Vector3[] dir; }   // a lock of hair and its joints
        readonly List<Sheet> nets = new List<Sheet>(); readonly List<Lock> locks = new List<Lock>(); readonly Rig rig; readonly List<Transform> joints = new List<Transform>(); readonly List<Vector3> at0 = new List<Vector3>(); readonly List<Quaternion> rot0 = new List<Quaternion>();
        NativeArray<Bar> bars = new NativeArray<Bar>(10, Allocator.Persistent); readonly List<JobHandle> jobs = new List<JobHandle>(); bool still = true; float rest, clock, wide = 1; public Drape drape; public static float Blow = 1, From = 1.0f;
        public Swing(Rig r, float wide) { rig = r; this.wide = wide; clock = Random.value * 50; }
        int Joint(Transform t) { int i = joints.IndexOf(t); if (i < 0) { i = joints.Count; joints.Add(t); at0.Add(t.position); rot0.Add(t.rotation); } return i; }
        public void Take(Sheet s) { nets.Add(s); Joint(s.joint); }
        // hair: every chain of joints is a lock
        public void Take(Transform[] T, int[] up, int[] kind, Vector3[] J)
        {
            for (int i = 0; i < T.Length; i++)
            {
                if (kind[i] % 10 != 2 || kind[up[i]] % 10 == 2) continue; var c = new List<int> { i }; for (bool more = true; more;) { more = false; for (int j = 1; j < T.Length; j++) if (up[j] == c[c.Count - 1] && kind[j] % 10 == 2) { c.Add(j); more = true; break; } } if (c.Count < 2) continue;
                var home = new Vector3[c.Count]; for (int k = 0; k < c.Count; k++) home[k] = J[c[k]]; var s = new Sheet(1, c.Count, home, 2, Vector3.zero) { joint = T[0], seat = Vector3.zero }; var L = new Lock { s = s, t = new Transform[c.Count], dir = new Vector3[c.Count] }; for (int k = 0; k < c.Count; k++) { L.t[k] = T[c[k]]; if (k + 1 < c.Count) L.dir[k] = home[k + 1] - home[k]; } locks.Add(L); nets.Add(s); Joint(T[0]);
            }
            still = true;
        }
        Vector3 kick; public void Kick(Vector3 v) { kick += v * .55f; }
        public void Still() { still = true; }
        void SetBars(bool first)
        {
            var B = rig.b; float S = rig.root.lossyScale.y, w = wide; int n = 0; System.Action<Vector3, Vector3, float, float> bar = (a, b, ra, rb) => { var o = bars[n]; bars[n] = new Bar { a0 = first ? a : o.a1, b0 = first ? b : o.b1, a1 = a, b1 = b, ra = ra * S, rb = rb * S }; n++; };
            bar(B[7].TransformPoint(0, .02f, 0), B[8].position, .100f * w * rig.thighK, .062f * w); bar(B[9].TransformPoint(0, .02f, 0), B[10].position, .100f * w * rig.thighK, .062f * w); bar(B[8].TransformPoint(0, -.04f, -.012f), B[8].TransformPoint(0, -.46f, 0), .068f * w, .044f); bar(B[10].TransformPoint(0, -.04f, -.012f), B[10].TransformPoint(0, -.46f, 0), .068f * w, .044f);
            bar(B[0].TransformPoint(-.055f, .0f, -.005f), B[0].TransformPoint(.055f, .0f, -.005f), .118f * w * rig.hipK, .118f * w * rig.hipK); bar(B[1].TransformPoint(0, .05f, 0), B[1].TransformPoint(0, .36f, -.01f), .115f * w, .150f * w); bar(B[3].position, B[5].position, .072f * w, .072f * w); bar(B[2].TransformPoint(0, .125f, .008f), B[2].TransformPoint(0, .115f, .01f), .098f * B[2].localScale.x, .098f * B[2].localScale.x); count = n;
        }
        int count;
        public void Tick(float dt)
        {
            if (nets.Count == 0 || dt <= 0) return; float S = rig.root.lossyScale.y, floor = rig.root.position.y - .01f; clock += dt;
            if (still || dt > .25f) { SetBars(true); for (int i = 0; i < joints.Count; i++) { at0[i] = joints[i].position; rot0[i] = joints[i].rotation; } foreach (var n in nets) n.Start(S); still = false; rest = 0; Go(60, 0, 0, S, Vector3.zero, floor); }   // a new figure hangs as if it had always stood there
            else SetBars(false);
            rest += dt; int steps = Mathf.Min((int)(rest / Sheet.Beat), 8); float left = rest - steps * Sheet.Beat; if (left > Sheet.Beat) left = 0; float begin = dt - rest;   // when the first beat of this picture began
            if (steps > 0 && kick.sqrMagnitude > 1e-6f) { foreach (var n in nets) n.Kick(kick * (n.strand ? .5f : 1)); kick = Vector3.zero; }
            if (steps > 0) Go(steps, begin, dt, S, new Vector3(Mathf.Sin(From), 0, Mathf.Cos(From)) * (.65f * Blow) * (1 + .7f * (Mathf.PerlinNoise(clock * .23f, 8) * 2 - .6f)), floor);
            for (int i = 0; i < joints.Count; i++) { at0[i] = joints[i].position; rot0[i] = joints[i].rotation; } rest = left; Show(left / Sheet.Beat);
        }
        // every net on its own, side by side
        void Go(int steps, float begin, float dt, float S, Vector3 W, float floor) { jobs.Clear(); foreach (var n in nets) { int j = joints.IndexOf(n.joint); jobs.Add(n.Run(at0[j], rot0[j], steps, begin, dt, S, bars, count, W, clock, floor)); } JobHandle.ScheduleBatchedJobs(); foreach (var h in jobs) h.Complete(); }
        public void Drop() { foreach (var n in nets) n.Drop(); nets.Clear(); if (bars.IsCreated) bars.Dispose(); if (drape != null) { drape.Drop(); drape = null; } }
        void Show(float t)
        {
            if (drape != null) drape.Lay(t, rig.root.position); foreach (var l in locks) { var r = l.s.joint.rotation; for (int k = 0; k + 1 < l.t.Length; k++) { var d = l.s.At(k + 1, t) - l.s.At(k, t); if (d.sqrMagnitude > 1e-10f) l.t[k].rotation = r * Quaternion.FromToRotation(l.dir[k], d); } }
            if (drape != null) drape.Show();
        }
    }
}
