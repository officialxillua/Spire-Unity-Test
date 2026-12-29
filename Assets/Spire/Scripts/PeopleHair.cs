// Hair that moves. Every strand is a chain of bones. A bone wants to keep its angle to the bone above it, not a place in the air, so a movement of the head runs down the strand
// and reaches the tip last. It has real weight: upright it hangs as it was shaped, and when the head tips the weight pulls it down. It cannot stretch, and it does not go through the body.
// It is reckoned in the space of the body, in even steps of 1/120 of a second or less that end exactly where the body stands in this picture: with time left over it would shake behind a running head.
using System;
using System.Collections.Generic;
using Unity.Burst;
using Unity.Collections;
using Unity.Jobs;
using UnityEngine;

namespace SpireTest
{
    public class HairData
    {
        public string style; public int n, nb, longest; public int[] par, deep, kids, tris, ties; public float damp; public float[] w, cos, sin; public BoneWeight[] W; public byte[] grow; public Vector3[][] P = new Vector3[2][], N = new Vector3[2][], start = new Vector3[2][], end = new Vector3[2][]; // 0 a woman's, 1 a man's
        public HairData(string style, byte[] packed = null)
        {
            this.style = style; var u = packed != null ? new Unpack(packed) : new Unpack("hair_" + style); n = u.I(); int nt = u.I(); nb = u.I(); int k = u.I(); float f1 = u.F(), f2 = u.F(); damp = u.F(); float bend = u.F(); par = new int[nb]; for (int i = 0; i < nb; i++) par[i] = u.I(); ties = new int[k * 2]; for (int i = 0; i < k * 2; i++) ties[i] = u.I(); tris = u.Tris(nt); W = u.Weights(n); grow = u.Bytes(n);
            for (int g = 0; g < 2; g++) { start[g] = new Vector3[nb]; end[g] = new Vector3[nb]; for (int i = 0; i < nb; i++) start[g][i] = u.V(); for (int i = 0; i < nb; i++) end[g][i] = u.V(); P[g] = u.Places(n, 1 / 16000f); N[g] = u.Ways(n); }
            // stiff at the root, soft at the tip
            deep = new int[nb]; kids = new int[nb]; var last = new int[nb]; for (int i = 0; i < nb; i++) { deep[i] = par[i] < 0 ? 0 : deep[par[i]] + 1; if (par[i] >= 0) kids[par[i]]++; longest = Mathf.Max(longest, deep[i]); } for (int i = nb - 1; i >= 0; i--) { last[i] = Mathf.Max(last[i], deep[i]); if (par[i] >= 0) last[par[i]] = Mathf.Max(last[par[i]], last[i]); }
            w = new float[nb]; cos = new float[nb]; sin = new float[nb]; for (int i = 0; i < nb; i++) { float t = last[i] > 0 ? deep[i] / (float)last[i] : 0, a = Mathf.Min(bend, deep[i] == 0 ? bend * .62f : last[i] > 3 ? 26 : bend) * Mathf.Deg2Rad; w[i] = 2 * Mathf.PI * (f1 + (f2 - f1) * t) * (last[i] < 2 ? 1.25f : 1); cos[i] = Mathf.Cos(a); sin[i] = Mathf.Sin(a); }
        }
    }

    // what of one strand never changes while it swings
    public struct Strand { public Vector3 start, end; public float len, w, cos, sin, t, pull; public int par; }
    public struct Knot { public int a, b; public float l; }
    // a round bar that hair cannot go through, where it was and where it is
    public struct Rod { public Vector3 a0, b0, a1, b1; }

    [BurstCompile(FloatMode = FloatMode.Fast, DisableSafetyChecks = true)]
    public struct Swinging : IJob
    {
        public int steps; public float H, clock, wind, damp; public Quaternion r0, r1, was; public Vector3 t0, t1, wasT;
        [ReadOnly] public NativeArray<Strand> L; [ReadOnly] public NativeArray<Knot> K; [ReadOnly] public NativeArray<Rod> C; [ReadOnly] public NativeArray<float> clear; public NativeArray<Vector3> X, V, T; public NativeArray<Quaternion> R;
        static float Sq(float x) { return (float)Math.Sqrt(x); } static float Dot(Vector3 a, Vector3 b) { return a.x * b.x + a.y * b.y + a.z * b.z; } static float Len(Vector3 v) { float m = Sq(Dot(v, v)); return m > 1e-6f ? m : 1e-6f; }
        static Quaternion Unit(Quaternion q) { float m = 1 / Sq(q.x * q.x + q.y * q.y + q.z * q.z + q.w * q.w); return new Quaternion(q.x * m, q.y * m, q.z * m, q.w * m); }
        public void Execute() { for (int s = 1; s <= steps; s++) { float u = s / (float)steps; Step(Q3.Mix(r0, r1, u), t0 + (t1 - t0) * u, u, clock + s * H); } }
        void Step(Quaternion a, Vector3 at, float u, float clock)
        {
            int nb = L.Length, nc = C.Length; for (int i = 0; i < nb; i++) T[i] = new Vector3(0, 0, 0);
            for (int i = 0; i < K.Length; i++) { var k = K[i]; var d = X[k.b] - X[k.a]; float m = Len(d), f = (m - k.l) * 170 * H; f = (f < -.5f ? -.5f : f > .5f ? .5f : f) / m; V[k.a] = V[k.a] + d * f; V[k.b] = V[k.b] - d * f; }
            float gust = .55f + .45f * (float)Math.Sin(clock * 1.3f) + .3f * (float)Math.Sin(clock * 2.9f + 1); const float g = 9.8f; float ai = 1.1f * H; var back = Q3.Back(was);
            for (int i = 0; i < nb; i++)
            {
                var q = L[i]; int p = q.par; var r = p < 0 ? a : R[p]; var o = p < 0 ? a * q.start + at : X[p]; var D = r * ((q.end - q.start) / q.len); var x0 = X[i]; float wH = q.w * q.w * H * H, c = 2 * damp * q.w;
                // damping: near the root mostly against the way the head carries this place along, at the tip against still air. Neither floats nor drags like glue
                var cr = (a * (back * (x0 - wasT)) + at - x0) * ((.62f - .44f * q.t) / H); float ph = clock * 2.1f - q.end.x * 9 + q.end.y * 5, wx = -.35f * (float)Math.Sin(ph) * gust, wz = wind * gust * (.75f + .25f * (float)Math.Sin(ph * 1.7f)); var v = cr + (V[i] - cr) * (float)Math.Exp(-c * H); var y = r * new Vector3(0, 1, 0);
                v.x += (wx - v.x) * ai + H * g * y.x; v.y += -v.y * ai * .6f + H * g * (y.y - 1); v.z += (wz - v.z) * ai + H * g * y.z;
                // bent back towards the lie it has on the bone above, softly; and never further than hair of this kind bends
                var P = x0 + v * H; var x = P - o; x /= Len(x); x += (D - x) * (wH / (1 + wH)); x /= Len(x); float k = Dot(x, D); if (k < q.cos) { var e = x - D * k; x = D * q.cos + e * (q.sin / Len(e)); }
                var X1 = o + x * q.len; var F = X1 - P; bool hit = false;
                for (int it = 0; it < 2; it++)
                {
                    bool now = false; for (int j = 0; j < nc; j++) { float rad = clear[i * nc + j]; if (rad <= 0) continue; var b = C[j]; var A = b.a0 + (b.a1 - b.a0) * u; var e = b.b0 + (b.b1 - b.b0) * u - A; float t = Dot(X1 - A, e) / (Dot(e, e) + 1e-9f); t = t < 0 ? 0 : t > 1 ? 1 : t; var n = X1 - A - e * t; float s = Sq(Dot(n, n)); if (s < rad && s > 1e-6f) { X1 += n * ((rad - s) / s); now = hit = true; } }
                    if (!now) break; x = X1 - o; x /= Len(x); X1 = o + x * q.len;
                }
                V[i] = (X1 - x0) * ((hit ? .90f : 1) / H); X[i] = X1;
                // what this bone had to be pulled by, the one above feels: without that a strand cracks like a whip
                if (p >= 0) T[p] = T[p] - F * (q.pull / H);
                float cs = 1 + Dot(D, x); R[i] = Unit(new Quaternion(D.y * x.z - D.z * x.y, D.z * x.x - D.x * x.z, D.x * x.y - D.y * x.x, cs > .02f ? cs : .02f) * r);
            }
            var hv = (at - wasT) / H; if (Len(hv) > 16) hv = new Vector3(0, 0, 0); for (int i = 0; i < nb; i++) { var v = V[i] + T[i]; var d = v - hv; float s = Len(d); V[i] = s > 6 ? hv + d * (6 / s) : v; } was = a; wasT = at;
        }
    }

    public class FigureHair
    {
        public readonly HairData d; readonly Material mat; public bool fresh = true; public float Wind; public SkinnedMeshRenderer Skin { get { return skin; } }
        class Col { public int bone; public Vector3 a, b; public float r; public bool arm, trunk; }
        readonly Figure f; readonly Mesh mesh; readonly GameObject g; readonly SkinnedMeshRenderer skin; readonly Transform[] bones; Col[] col = new Col[0]; NativeArray<Strand> L; NativeArray<Knot> K; NativeArray<Rod> C; NativeArray<float> clear; NativeArray<Vector3> X, V, T; NativeArray<Quaternion> R; Quaternion r0; Vector3 t0;

        public FigureHair(Figure f, HairData d)
        {
            this.f = f; this.d = d; int k = f.look.female ? 0 : 1; const Allocator A = Allocator.Persistent; L = new NativeArray<Strand>(d.nb, A); K = new NativeArray<Knot>(d.ties.Length / 2, A); X = new NativeArray<Vector3>(d.nb, A); V = new NativeArray<Vector3>(d.nb, A); T = new NativeArray<Vector3>(d.nb, A); R = new NativeArray<Quaternion>(d.nb, A);
            bones = new Transform[d.nb + 1]; for (int i = 0; i <= d.nb; i++) bones[i] = f.Bone(i == 0 ? "Hair" : "Strand " + i); var uv = new Vector4[d.n]; for (int i = 0; i < d.n; i++) uv[i] = new Vector4(-d.P[k][i].x, d.P[k][i].y, d.P[k][i].z, d.grow[i] / 255f);
            mesh = new Mesh { name = "Hair " + d.style }; mesh.SetVertices(d.P[k]); mesh.SetNormals(d.N[k]); mesh.SetUVs(0, uv); mesh.boneWeights = d.W; mesh.triangles = d.tris; g = new GameObject("Hair " + d.style); g.transform.SetParent(f.root, false); mat = new Material(Mats.Get("SpirePersonHair")) { name = "Hair" }; skin = g.AddComponent<SkinnedMeshRenderer>(); skin.sharedMaterial = mat;
        }
        public void Paint(Vector4 hair, Vector4 tip) { mat.SetVector("_HairC", hair); mat.SetVector("_TipC", tip); }
        // beneath a helmet (PeopleHelm.cs), or free again
        HelmData.Pressed under; public void Under(HelmData h) { int k = f.look.female ? 0 : 1; under = h != null ? h.Press(d, f.body) : null; mesh.SetVertices(under != null ? under.P : d.P[k]); mesh.boneWeights = under != null ? under.W : d.W; if (h != null && f.helm != null) f.helm.Over(d); }
        // sits the hair on this head, and notes what is in its way
        public void Fit()
        {
            int k = f.look.female ? 0 : 1; bool m = k == 1; float hs = 1 + .07f * People.Curve(!m, "head", f.look["head"] / 100f); Vector3 J0 = f.body.J[f.Head], c = J0 + new Vector3(0, .02f, -.018f), move = f.J[f.Head] - J0; Func<Vector3, Vector3> on = p => (p - c) * hs + c + move; var B = new Matrix4x4[d.nb + 1]; var fit = Matrix4x4.TRS(c * (1 - hs) + move, Quaternion.identity, Vector3.one * hs); B[0] = Matrix4x4.Translate(-f.J[f.Head]) * fit;
            // it may come as near to the body as it lies at rest, but no nearer
            Func<string, Vector3> P = n => f.J[f.body.Bone(n)]; Vector3 H = P("Head"); Func<string, Vector3, Vector3, float, Col> bar = (n, a, b, r) => new Col { bone = f.body.Bone(n), a = a, b = b, r = r, arm = n.EndsWith("Arm"), trunk = n.EndsWith("Chest") };
            var o = new List<Col> { bar("Head", H + new Vector3(0, .115f, .012f), H + new Vector3(0, .150f, -.030f), m ? .086f : .094f), bar("Neck", P("Neck"), H + new Vector3(0, 0, -.012f), m ? .062f : .050f), bar("UpperChest", P("LeftUpperArm"), P("RightUpperArm"), m ? .070f : .056f), bar("Chest", P("Spine"), P("UpperChest") + new Vector3(0, .03f, 0), m ? .128f : .104f), bar("LeftUpperArm", P("LeftUpperArm"), P("LeftLowerArm"), m ? .058f : .044f), bar("RightUpperArm", P("RightUpperArm"), P("RightLowerArm"), m ? .058f : .044f) };
            if (!m) { float w = 1 + .30f * People.Curve(true, "chest", f.look["chest"] / 100f), lift = P("UpperChest").y - f.body.J[f.body.Bone("UpperChest")].y; foreach (int x in new[] { -1, 1 }) o.Add(bar("UpperChest", new Vector3(x * .076f, 1.375f + lift, .052f), new Vector3(x * .070f, 1.40f + lift, .030f), .080f * w)); }
            // a lock that would hang down inside the chest or the shoulders is laid before them (or behind them), with room for the clothes
            var lie = new Vector3[d.nb]; float mid = P("UpperChest").z; for (int i = 0; i < d.nb; i++) { var e = on(d.end[k][i]); int par = d.par[i]; if (under == null || !under.stiff[i]) { float way = e.z > mid - .02f ? .004f : -.004f; for (int n = 0; n < 60; n++) { bool free = true; foreach (var q in o) if (Trunk(q) && Off(q, e) < q.r + Room) { free = false; break; } if (free) break; e.z += way; } } lie[i] = e; }
            for (int i = 0; i < d.nb; i++) { Vector3 e = on(d.end[k][i]), le = lie[i], ls = d.par[i] < 0 ? on(d.start[k][i]) : lie[d.par[i]]; L[i] = new Strand { start = ls, end = le, len = Mathf.Max(.004f, (le - ls).magnitude), w = d.w[i], cos = under != null && under.stiff[i] ? 1 : d.cos[i], sin = under != null && under.stiff[i] ? 0 : d.sin[i], t = d.deep[i] / (float)Mathf.Max(1, d.longest), par = d.par[i], pull = d.par[i] >= 0 ? .88f / d.kids[d.par[i]] : 0 }; B[i + 1] = Matrix4x4.Translate(-e) * fit; }
            for (int i = 0; i < K.Length; i++) { int a = d.ties[i * 2], b = d.ties[i * 2 + 1]; K[i] = new Knot { a = a, b = b, l = (L[a].end - L[b].end).magnitude }; }
            mesh.bindposes = B; mesh.RecalculateBounds(); skin.bones = bones; skin.sharedMesh = mesh; f.Soft(skin);
            col = o.ToArray(); if (!C.IsCreated) { C = new NativeArray<Rod>(col.Length, Allocator.Persistent); clear = new NativeArray<float>(col.Length * d.nb, Allocator.Persistent); }
            for (int i = 0; i < d.nb; i++) for (int j = 0; j < col.Length; j++) { var q = col[j]; clear[i * col.Length + j] = q.arm ? q.r + .008f : Mathf.Min(q.r + (Trunk(q) ? Room : .012f), Mathf.Max(0, Off(q, L[i].end) - .001f)); }
            int nc = col.Length; whole = clear.ToArray(); astray = new bool[d.nb]; side = new int[d.nb]; for (int i = 0; i < d.nb; i++) side[i] = L[i].end.y > P("UpperChest").y + .12f ? 0 : L[i].end.z < mid - .06f ? -1 : L[i].end.z > mid + .06f ? 1 : 0;
        }
        float[] whole; bool[] astray; int[] side;
        // a lock of the back that got before the chest (or the other way round) may pass through the body until it is home again
        void Home()
        {
            int ch = f.body.Bone("UpperChest"), nc = col.Length; var back = Quaternion.Inverse(f.rot[ch]); for (int i = 0; i < d.nb; i++) { if (side[i] == 0) continue; float z = (back * (X[i] - f.at[ch])).z * side[i]; bool now = z < (astray[i] ? .06f : -.03f); if (now == astray[i]) continue; astray[i] = now; for (int j = 0; j < nc; j++) if (col[j].trunk || col[j].arm) clear[i * nc + j] = now ? 0 : whole[i * nc + j]; }
        }
        const float Room = .030f; static bool Trunk(Col q) { return q.trunk; } static float Off(Col q, Vector3 p) { Vector3 e = q.b - q.a, v = p - q.a; return (v - e * Mathf.Clamp01(Vector3.Dot(v, e) / (e.sqrMagnitude + 1e-9f))).magnitude; }
        Vector3 On(int bone, Vector3 p) { return f.at[bone] + f.rot[bone] * (p - f.J[bone]); }
        public void Swing(float dt, float clock)
        {
            var r = f.rot[f.Head]; var t = f.at[f.Head] - r * f.J[f.Head]; bool begin = fresh || dt > .25f; for (int i = 0; i < col.Length; i++) { var q = C[i]; q.a1 = On(col[i].bone, col[i].a); q.b1 = On(col[i].bone, col[i].b); if (begin) { q.a0 = q.a1; q.b0 = q.b1; } C[i] = q; }
            if (begin) { for (int i = 0; i < d.nb; i++) { X[i] = r * L[i].end + t; R[i] = r; V[i] = Vector3.zero; } fresh = false; r0 = r; t0 = t; }
            Home(); dt = Mathf.Min(dt, .10f); int n = dt > 0 ? Mathf.Max(1, Mathf.CeilToInt(dt * 120 - .01f)) : 0; if (n > 0) { new Swinging { steps = n, H = dt / n, clock = clock, wind = Wind, damp = d.damp, r0 = r0, t0 = t0, r1 = r, t1 = t, was = r0, wasT = t0, L = L, K = K, C = C, clear = clear, X = X, V = V, T = T, R = R }.Run(); r0 = r; t0 = t; for (int i = 0; i < col.Length; i++) { var q = C[i]; q.a0 = q.a1; q.b0 = q.b1; C[i] = q; } }
            bones[0].SetLocalPositionAndRotation(f.at[f.Head], r); for (int i = 0; i < d.nb; i++) bones[i + 1].SetLocalPositionAndRotation(X[i], R[i]);
        }
        // the hair keeps its own place in the world while the body moves on. q and o: how the old space of the body lies in the new one
        public void Carry(Quaternion q, Vector3 o)
        {
            if (fresh) return;
            // whoever turns round in a moment takes the hair along: left behind in the world it would lie before the chest afterwards
            float yaw = 2 * Mathf.Atan2(q.y, q.w) * Mathf.Rad2Deg; if (yaw > 180) yaw -= 360; else if (yaw < -180) yaw += 360; if (Mathf.Abs(yaw) > 10) { Vector3 h = r0 * f.J[f.Head] + t0, to = q * h + o; q = Quaternion.Euler(0, Mathf.Clamp(yaw, -10, 10) - yaw, 0) * q; o = to - q * h; }
            for (int i = 0; i < d.nb; i++) { X[i] = q * X[i] + o; V[i] = q * V[i]; R[i] = q * R[i]; } t0 = q * t0 + o; r0 = q * r0; for (int i = 0; i < col.Length; i++) { var c = C[i]; c.a0 = q * c.a0 + o; c.b0 = q * c.b0 + o; C[i] = c; }
        }
        public Vector3 End(int i) { return X[i]; }
        public void Destroy() { foreach (var b in bones) f.Unbone(b); UnityEngine.Object.Destroy(g); UnityEngine.Object.Destroy(mesh); UnityEngine.Object.Destroy(mat); Free(); }
        public void Free() { if (L.IsCreated) { L.Dispose(); K.Dispose(); X.Dispose(); V.Dispose(); T.Dispose(); R.Dispose(); } if (C.IsCreated) { C.Dispose(); clear.Dispose(); } }
    }
}
