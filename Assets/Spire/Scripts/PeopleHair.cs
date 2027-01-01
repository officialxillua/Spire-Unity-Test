// Hair that moves. Every strand is a chain of bones. A bone wants to keep its angle to the bone above it, not a place in the air, so a movement of the head runs down the strand
// and reaches the tip last. It has real weight: upright it hangs as it was shaped, and when the head tips the weight pulls it down. It cannot stretch, and it keeps out of the body and of what is worn.
// Head, chest and hips are walls (Shell): how far they reach in every direction is measured from the shaped skin and the shaped outfit, once, when either changes. Neck, arms and hands are bars that taper (Rod).
// It is reckoned in the space of the body, in even steps of 1/120 of a second or less (far from the eye 1/60) that end exactly where the body stands in this picture: with time left over it would shake behind a running head.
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
        public string style; public int n, nb, longest; public int[] par, deep, kids, tris, ties; public float damp; public float[] w, cos, sin, thick, cosHood, sinHood; /* the lock out of a hood bends as freely in every style */ public bool[] top; public readonly int[] falls = new int[2]; public bool layered; public bool[] loose; /* many thin locks one over the other (it is told by many long strands that each grow from the head by themselves) */ public BoneWeight[] W; public byte[] grow; public Vector3[][] P = new Vector3[2][], N = new Vector3[2][], start = new Vector3[2][], end = new Vector3[2][]; // 0 a woman's, 1 a man's
        public HairData(string style, byte[] packed = null)
        {
            this.style = style; var u = packed != null ? new Unpack(packed) : new Unpack("hair_" + style); n = u.I(); int nt = u.I(); nb = u.I(); int k = u.I(); float f1 = u.F(), f2 = u.F(); damp = u.F(); float bend = u.F(); par = new int[nb]; for (int i = 0; i < nb; i++) par[i] = u.I(); ties = new int[k * 2]; for (int i = 0; i < k * 2; i++) ties[i] = u.I(); tris = u.Tris(nt); W = u.Weights(n); grow = u.Bytes(n);
            for (int g = 0; g < 2; g++) { start[g] = new Vector3[nb]; end[g] = new Vector3[nb]; for (int i = 0; i < nb; i++) start[g][i] = u.V(); for (int i = 0; i < nb; i++) end[g][i] = u.V(); P[g] = u.Places(n, 1 / 16000f); N[g] = u.Ways(n); }
            // stiff at the root, soft at the tip. A long first piece that others hang from (top) is no strand: it carries the outer hair of the head from its widest part down, and gives way only a little
            deep = new int[nb]; kids = new int[nb]; top = new bool[nb]; var last = new int[nb]; for (int i = 0; i < nb; i++) if (par[i] >= 0) kids[par[i]]++; for (int i = 0; i < nb; i++) { top[i] = par[i] < 0 && kids[i] > 0 && (end[0][i] - start[0][i]).magnitude > .075f; deep[i] = par[i] < 0 || top[par[i]] ? 0 : deep[par[i]] + 1; longest = Mathf.Max(longest, deep[i]); } for (int i = nb - 1; i >= 0; i--) { last[i] = Mathf.Max(last[i], deep[i]); if (par[i] >= 0 && !top[par[i]]) last[par[i]] = Mathf.Max(last[par[i]], last[i]); }
            // a long strand made of short pieces bends as round as one made of long ones: each joint gives way by so much less
            w = new float[nb]; cos = new float[nb]; sin = new float[nb]; cosHood = new float[nb]; sinHood = new float[nb]; for (int i = 0; i < nb; i++) { float t = last[i] > 0 ? deep[i] / (float)last[i] : 0, l = Mathf.Clamp((end[0][i] - start[0][i]).magnitude / (last[i] > 3 ? .054f : .036f), .4f, 1), a = Mathf.Min(bend, last[i] > 3 ? Mathf.Min(26, 11 + deep[i] * 5) : deep[i] == 0 ? bend * .62f : 30) * l * Mathf.Deg2Rad; w[i] = 2 * Mathf.PI * (f1 + (f2 - f1) * t) * (last[i] < 2 ? 1.25f : 1) / Mathf.Sqrt(l); { float b_ = Mathf.Min(26, 11 + deep[i] * 5) * l * Mathf.Deg2Rad; cosHood[i] = Mathf.Cos(Mathf.Max(a, b_)); sinHood[i] = Mathf.Sin(Mathf.Max(a, b_)); } if (top[i]) { a = 2.6f * Mathf.Deg2Rad; w[i] = 2 * Mathf.PI * 5; } cos[i] = Mathf.Cos(a); sin[i] = Mathf.Sin(a); }
            { int own = 0; for (int i = 0; i < nb; i++) if (par[i] < 0 && last[i] > 4) own++; layered = own >= 12; loose = new bool[nb]; if (layered) for (int i = 0; i < nb; i++) loose[i] = last[i] > 3 && last[i] < longest; }
            // then every group of locks keeps its own time and gives way in its own measure, so that they come apart as they swing: firm at the nape, soft at the ends, and the ends come after
            if (layered) { var pace = new float[nb]; for (int i = 0; i < nb; i++) { pace[i] = par[i] >= 0 ? pace[par[i]] : Mathf.Repeat(start[0][i].x * 37.7f + start[0][i].z * 91.3f + i * .618f, 1) * 2 - 1; if (last[i] < 4) continue; float t = deep[i] / (float)last[i], a = Mathf.Lerp(9, 17, t) * (1 + .20f * pace[i]) * Mathf.Deg2Rad; w[i] *= Mathf.Lerp(1, .85f, t) * (1 + .16f * pace[i]); cos[i] = Mathf.Cos(a); sin[i] = Mathf.Sin(a); } } Thick();
        }
        // how thick the lock round every bone is, across its thin side: so far its middle has to stay away from the skin
        void Thick()
        {
            thick = new float[nb]; var M = new float[nb * 7]; var ax = new Vector3[nb]; for (int i = 0; i < nb; i++) { var v = end[0][i] - start[0][i]; ax[i] = v / Mathf.Max(1e-5f, v.magnitude); }
            for (int i = 0; i < n; i++) { var b = W[i]; int j = b.boneIndex0 - 1; if (j < 0 || b.weight0 < .35f) continue; var v = P[0][i] - end[0][j]; v -= ax[j] * Vector3.Dot(v, ax[j]); int o = j * 7; M[o]++; M[o + 1] += v.x * v.x; M[o + 2] += v.y * v.y; M[o + 3] += v.z * v.z; M[o + 4] += v.x * v.y; M[o + 5] += v.x * v.z; M[o + 6] += v.y * v.z; }
            for (int j = 0; j < nb; j++)
            {
                int o = j * 7; float c = Mathf.Max(1, M[o]); var x = Vector3.Cross(ax[j], Mathf.Abs(ax[j].y) < .8f ? new Vector3(0, 1, 0) : new Vector3(1, 0, 0)); x /= Mathf.Max(1e-5f, x.magnitude); var y = Vector3.Cross(ax[j], x); Func<Vector3, Vector3, float> Q = (p, q) => (M[o + 1] * p.x * q.x + M[o + 2] * p.y * q.y + M[o + 3] * p.z * q.z + M[o + 4] * (p.x * q.y + p.y * q.x) + M[o + 5] * (p.x * q.z + p.z * q.x) + M[o + 6] * (p.y * q.z + p.z * q.y)) / c;
                float e = Q(x, x), f = Q(y, y), g = Q(x, y), half = Mathf.Sqrt((e - f) * (e - f) / 4 + g * g), low = (e + f) / 2 - half, high = low + 2 * half; /* a broad flat lock does not wrap itself round a shoulder: its edges would dip in */ thick[j] = M[o] < 3 ? .006f : Mathf.Clamp(1.5f * Mathf.Sqrt(Mathf.Max(0, low)) + Mathf.Min(.009f, high * 13), .004f, .024f);
            }
        }
    }

    // what of one strand never changes while it swings. lie: the way it wants to go, seen from the one above; that is how it was shaped, or how it lies over the clothes. rest, turn: where its end is then, and how it is turned. off: where it begins, seen from the end of the one it hangs from. rigid: held by a helmet
    public struct Strand { public Vector3 start, end, off, lie, rest; public Quaternion turn; public float len, w, cos, sin, t, pull, thick, half; /* half: how wide a lock of the front is, from its middle */ public int par; public bool own, rigid, front; /* front: comes out of a hood, and lies before collar and chest */ }
    public struct Knot { public int a, b; public float l; }
    // a round bar that hair cannot go through, where it was and where it is, and how thick it is at both ends
    public struct Rod { public Vector3 a0, b0, a1, b1; public float ra, rb; public float go; public bool on; }
    // a wall seen from its middle: in every direction (Shells.Cell) a small flat piece, given by the way it faces and how far out it lies. Where its middle is and how it is turned, before and now
    public struct Shell { public Vector3 c0, c1, c, cw; public Quaternion q0, q1; public Vector3 x, y, z, xw, yw, zw; }

    [BurstCompile(FloatMode = FloatMode.Fast, DisableSafetyChecks = true)]
    public struct Swinging : IJob
    {
            public float arm, room; /* how firmly an arm pushes, m a step; and thin locks: an elbow that swings back takes them along before it comes through, so far away from it while it moves */
        public int steps; public float H, clock, wind, damp, reach, wild, brim, brimR; /* the brim of a hat, 0: none */ public Quaternion r0, r1, was; public Vector3 t0, t1, wasT, mid;
        [ReadOnly] public NativeArray<Strand> L; [ReadOnly] public NativeArray<Knot> K; public NativeArray<Rod> C; public NativeArray<Shell> S; [ReadOnly] public NativeArray<Vector4> wall; [ReadOnly] public NativeArray<float> clear; public NativeArray<Vector3> X, V, T; public NativeArray<Quaternion> R;
        static float Sq(float x) { return (float)Math.Sqrt(x); } static float Dot(Vector3 a, Vector3 b) { return a.x * b.x + a.y * b.y + a.z * b.z; } static float Len(Vector3 v) { float m = Sq(Dot(v, v)); return m > 1e-6f ? m : 1e-6f; } static float Cl(float x) { return x < 0 ? 0 : x > 1 ? 1 : x; }
        static Quaternion Unit(Quaternion q) { float m = 1 / Sq(q.x * q.x + q.y * q.y + q.z * q.z + q.w * q.w); return new Quaternion(q.x * m, q.y * m, q.z * m, q.w * m); }
        public void Execute()
        {
            for (int s = 1; s <= steps; s++)
            {
                float u = s / (float)steps; for (int j = 0; j < S.Length; j++) { var k = S[j]; if (s == 1) { k.cw = k.c0; k.xw = k.q0 * new Vector3(1, 0, 0); k.yw = k.q0 * new Vector3(0, 1, 0); k.zw = k.q0 * new Vector3(0, 0, 1); } else { k.cw = k.c; k.xw = k.x; k.yw = k.y; k.zw = k.z; } var q = Q3.Mix(k.q0, k.q1, u); k.c = k.c0 + (k.c1 - k.c0) * u; k.x = q * new Vector3(1, 0, 0); k.y = q * new Vector3(0, 1, 0); k.z = q * new Vector3(0, 0, 1); S[j] = k; }
                Step(Q3.Mix(r0, r1, u), t0 + (t1 - t0) * u, u, clock + s * H);
            }
        }
        // the piece of a wall in the direction of p, run smoothly from one to the next
        Vector4 At(int shell, Vector3 p)
        {
            float m = (p.x < 0 ? -p.x : p.x) + (p.y < 0 ? -p.y : p.y) + (p.z < 0 ? -p.z : p.z) + 1e-9f, a = p.x / m, b = p.z / m; if (p.y < 0) { float c = (1 - (b < 0 ? -b : b)) * (a < 0 ? -1 : 1); b = (1 - (a < 0 ? -a : a)) * (b < 0 ? -1 : 1); a = c; }
            const int N = Shells.N, M = N + 2; a = (a + 1) * .5f * N + .5f; b = (b + 1) * .5f * N + .5f; int i = (int)a, j = (int)b; i = i > N ? N : i; j = j > N ? N : j; a -= i; b -= j; int o = shell * M * M + j * M + i; Vector4 p0 = wall[o], p1 = wall[o + 1], p2 = wall[o + M], p3 = wall[o + M + 1]; float w0 = (1 - a) * (1 - b), w1 = a * (1 - b), w2 = (1 - a) * b, w3 = a * b;
            return new Vector4(p0.x * w0 + p1.x * w1 + p2.x * w2 + p3.x * w3, p0.y * w0 + p1.y * w1 + p2.y * w2 + p3.y * w3, p0.z * w0 + p1.z * w1 + p2.z * w2 + p3.z * w3, p0.w * w0 + p1.w * w1 + p2.w * w2 + p3.w * w3);
        }
        void Step(Quaternion a, Vector3 at, float u, float clock)
        {
            int nb = L.Length, nc = C.Length, ns = S.Length, na = nc + ns * 2; for (int i = 0; i < nb; i++) T[i] = new Vector3(0, 0, 0);
            for (int i = 0; i < K.Length; i++) { var k = K[i]; var d = X[k.b] - X[k.a]; float m = Len(d), f = (m - k.l) * 1200 * H; f = (f < -2f ? -2f : f > 2f ? 2f : f) / m; var dv = (V[k.b] - V[k.a]) * (.04f + .10f * wild) + d * f; V[k.a] = V[k.a] + dv; V[k.b] = V[k.b] - dv; }
            // a bar that no strand can reach just now costs nothing more
            var hm = a * mid + at; for (int j = 0; j < nc; j++) { var b = C[j]; var A = b.a0 + (b.a1 - b.a0) * u; var e = b.b0 + (b.b1 - b.b0) * u - A; var n = hm - A - e * Cl(Dot(hm - A, e) / (Dot(e, e) + 1e-9f)); float far = reach + (b.ra > b.rb ? b.ra : b.rb) + .02f; b.on = Dot(n, n) < far * far; { var go_ = b.b1 - b.b0; b.go = Cl((Sq(Dot(go_, go_)) / (steps * H) - .35f) * 1.6f); } C[j] = b; }
            float gust = .55f + .45f * (float)Math.Sin(clock * 1.3f) + .3f * (float)Math.Sin(clock * 2.9f + 1); const float g = 9.8f; float ai = 1.1f * H; var back = Q3.Back(was);
            for (int i = 0; i < nb; i++)
            {
                var q = L[i]; int p = q.par; var r = p < 0 ? a : R[p]; var o = p < 0 ? a * q.start + at : X[p] + r * q.off; var D = r * q.lie; var x0 = X[i]; float wH = q.w * q.w * H * H, c = 2 * damp * q.w * (1 + 1.5f * wild);
                // damping: near the root mostly against the way the head carries this place along, at the tip against still air. Neither floats nor drags like glue
                var cr = (a * (back * (x0 - wasT)) + at - x0) * ((.62f - .44f * q.t) / H); float ph = clock * 2.1f - q.end.x * 9 + q.end.y * 5, wx = -.35f * (float)Math.Sin(ph) * gust, wz = wind * gust * (.75f + .25f * (float)Math.Sin(ph * 1.7f)); var v = cr + (V[i] - cr) * (float)Math.Exp(-c * H); var y = r * new Vector3(0, 1, 0);
                v.x += (wx - v.x) * ai + H * g * y.x; v.y += -v.y * ai * .6f + H * g * (y.y - 1); v.z += (wz - v.z) * ai + H * g * y.z;
                // a lock before the chest keeps to its own side: it neither slides together with the other one nor off over the shoulder
                if ((q.front && ns > 3 || q.own) && !q.rigid) { var b = S[1]; float to = q.rest.x - Dot(x0 - b.c, b.x), most_ = to > .10f ? .10f : to < -.10f ? -.10f : to; var go_ = b.c - b.cw; v += b.x * (most_ * (60 + 70 * Cl(Sq(Dot(go_, go_)) / H * 1.2f - .08f)) * H * Cl(Dot(x0 - b.c, b.z) * 12)); }
                // bent back towards the lie it has on the bone above, softly; and never further than hair of this kind bends
                var P = x0 + v * H; var x = P - o; x /= Len(x); x += (D - x) * (wH / (1 + wH)); x /= Len(x); float k = Dot(x, D), most = q.cos + (1 - q.cos) * .72f * wild; if (k < most) { var e = x - D * k; x = D * most + e * ((wild > 0 ? Sq(1 - most * most) : q.sin) / Len(e)); }
                var X1 = o + x * q.len; var F = X1 - P; var V1 = (X1 - x0) / H;
                if (!q.rigid)
                {
                    // it may lie as near as it was shaped, or nearer than its own thickness allows; the further it has moved from there, the less that counts
                    var lie = X1 - (a * q.rest + at); float moved = Cl(Dot(lie, lie) * 100); bool hit = false; var nn = new Vector3(0, 0, 0); var vs = nn;
                    for (int it = 0; it < 2; it++)
                    {
                        bool now = false;
                        for (int j = 0; j < ns; j++)
                        {
                            float al = clear[i * na + j]; if (al < -90) continue; if (j < 3 && !q.front) al += (q.thick * .65f - al) * moved; var b = S[j]; float deep = 0; var way = nn; var d = X1 - b.c; var l = new Vector3(Dot(d, b.x), Dot(d, b.y), Dot(d, b.z)); if (Dot(l, l) > .36f) continue; var w = At(j, l); float s = w.w + al - (w.x * l.x + w.y * l.y + w.z * l.z); if (s > 0) deep = s;
                            // the middle of a piece, where it lies across an edge
                            if (q.len > .03f) { var d2 = (X1 + o) * .5f - b.c; var l2 = new Vector3(Dot(d2, b.x), Dot(d2, b.y), Dot(d2, b.z)); var w2 = At(j, l2); float am = clear[i * na + ns + nc + j]; if (j < 3 && !q.front) am += (q.thick - am) * moved; float s2 = (w2.w + am - (w2.x * l2.x + w2.y * l2.y + w2.z * l2.z)) * 1.5f; if (s2 > deep) { deep = s2; w = w2; l = l2; } } if (q.front && j != 1 && deep > 0) deep *= .5f; /* two walls close together would throw it to and fro */
                            if (deep <= 0) continue; way = b.x * w.x + b.y * w.y + b.z * w.z; float nl = Len(way); way /= nl; X1 += way * (deep * .2f / nl); nn = way; vs = (b.c + b.x * l.x + b.y * l.y + b.z * l.z - (b.cw + b.xw * l.x + b.yw * l.y + b.zw * l.z)) / H; now = hit = true;
                        }
                        for (int j = 0; j < nc; j++)
                        {
                            var b = C[j]; float al = clear[i * na + ns + j]; if (!b.on || al < -90) continue; if (j == 0 && !q.front) al += (q.thick - al) * moved; if (j > 0 && room > 0) al += room * b.go;
                            // the places where the whole piece and the bar come nearest to each other
                            var A = b.a0 + (b.a1 - b.a0) * u; var e = b.b0 + (b.b1 - b.b0) * u - A; var f = X1 - o; var w = o - A; float ee = Dot(e, e) + 1e-9f, ff = Dot(f, f) + 1e-9f, ef = Dot(e, f), we = Dot(w, e), wf = Dot(w, f), z = ff * ee - ef * ef, s = z > 1e-9f ? Cl((ef * we - wf * ee) / z) : 1, t = Cl((we + s * ef) / ee); s = Cl((t * ef - wf) / ff);
                            var n = w + f * s - e * t; float m = Sq(Dot(n, n)), rad = b.ra + (b.rb - b.ra) * t + al; if (m >= rad || m < 1e-6f || s < .2f) continue; n /= m; float push = (rad - m) / (s < .4f ? .4f : s); if (j > 0 && push > arm) push = arm; X1 += n * (push * .2f); V1 += n * (push * .1f / H); nn = n; vs = ((b.a1 - b.a0) * (1 - t) + (b.b1 - b.b0) * t) / (steps * H); now = hit = true;
                        }
                        if (!now) break; x = X1 - o; x /= Len(x); X1 = o + x * q.len;
                    }
                    // between the two lower tips of the hood, not through them; what has gone round them on the outside is let be
                    if (q.front && ns > 3)
                    {
                        var b = S[1]; for (int part_ = 0; part_ < 2; part_++) { var d = (part_ == 0 ? X1 : (X1 + o) * .5f) - b.c; float lx = Dot(d, b.x), ly = Dot(d, b.y), lz = Dot(d, b.z); int o4 = wall.Length - 32, row = (int)((wall[wall.Length - 64].z - ly) / .02f); if (row < 0 || row > 31) continue; var g_ = wall[o4 + row]; float ax = lx < 0 ? -lx : lx, gt = lx < 0 ? g_.x : g_.y, lp = lx < 0 ? g_.z : g_.w; if (gt > 1 || lz > lp + .012f) continue; /* it takes hold softly: what lies just before the tip is not snatched back and let go again */ float hold = Cl((lp + .012f - lz) * 45); float over_ = ax - (gt - q.half * .8f - .005f); if (over_ <= 0 || over_ > .045f) continue; hold *= Cl((.045f - over_) * 90); if (over_ > .012f) over_ = .012f; over_ *= hold * .5f; X1 += b.x * (lx < 0 ? over_ : -over_); x = X1 - o; x /= Len(x); X1 = o + x * q.len; }
                        // thrown about hard it is braked by the air and its own weight; a swing as in walking or sprinting is not touched
                        var ve = (b.c - b.cw) / H; var rel = V1 - ve; float sp = Sq(Dot(rel, rel)); float run = Cl((Sq(Dot(ve, ve)) - 2.2f) * .4f), from = 1.0f + 2.5f * run; if (sp > from) { float br = (sp - from) * 8 * H; V1 -= rel * (br > .5f ? .5f : br); }
                    }
                    // before collar and chest, not in them: the end of the piece, and its middle
                    if (q.front && ns > 3) { var go = S[1].c - S[1].cw; float act = Cl(Sq(Dot(go, go)) / H * 1.2f - .08f); /* firm while the body moves, gentle when it stands: nothing trembles then */ int o5 = wall.Length - 64; bool over = wall[o5].w > 0; /* on a shoulder cape: twice, and further, for the lock wants back in to where it grows */ for (int turn = 0; turn < (over ? 4 : 2); turn++)
                    {
                        int half = turn & 1; var b = S[1]; var d = (half == 0 ? X1 : (X1 + o) * .5f) - b.c; float lx = Dot(d, b.x), ly = Dot(d, b.y), lz = Dot(d, b.z); int o4 = wall.Length - 64; float ax = lx < 0 ? -lx : lx, row = (wall[o4].z - ly) / .02f - .5f; if (row <= 0 || ax > .15f || lz < -.06f) continue; float up = 0, side = 0;
                        { int n0 = row > 30 ? 30 : (int)row; float fr = Cl(row - n0), z = lx < 0 ? wall[o4 + n0].x * (1 - fr) + wall[o4 + n0 + 1].x * fr : wall[o4 + n0].y * (1 - fr) + wall[o4 + n0 + 1].y * fr; up = z + q.thick * .8f + (over ? .016f : .009f) - (ax > .09f ? (ax - .09f) * 1.6f : 0) - lz; if (up < 0) up = 0; }
                        side = q.rest.x < 0 ? lx + .030f : .030f - lx; /* never past the middle */ if (side < 0 || half > 0 || ly > wall[o4].z - .13f) side = 0; { /* it ends softly towards the shoulders and behind */ float soft = Cl((.15f - ax) * 20) * Cl((lz + .06f) * 14) * Cl(row * .5f); up *= soft; side *= soft; float far = .010f + (over ? .040f : .020f) * act; if (up > far) up = far; { float most_ = .004f + .010f * act; if (side > most_) side = most_; } } if (up <= 0 && side <= 0) continue;
                        X1 += b.z * (up * (.6f + (half == 0 ? .4f : .6f) * act)) + b.x * ((q.rest.x < 0 ? -side : side) * .7f); x = X1 - o; x /= Len(x); X1 = o + x * q.len; hit = true; nn = b.z; vs = (b.c + b.x * lx + b.y * ly + b.z * lz - (b.cw + b.xw * lx + b.yw * ly + b.zw * lz)) / H;
                    } }
                    // what hangs below the brim of a hat is not thrown up through it
                    if (brimR > 0 && q.rest.y < brim) { var l = Q3.Back(a) * (X1 - at); float up = l.y - brim + q.thick, fx = l.x - mid.x, fz = l.z - mid.z; if (up > 0 && fx * fx + fz * fz < brimR * brimR) { l.y -= up; x = a * l + at - o; x /= Len(x); X1 = o + x * q.len; hit = true; nn = a * new Vector3(0, -1, 0); vs = (a * (back * (x0 - wasT)) + at - x0) / H; } }
                    // being pushed out is no swing: it only takes away what went inwards, and rubs a little
                    if (hit) { var m = V1 - vs; float sp = Len(vs); if (sp > 3) { vs *= 3 / sp; m = V1 - vs; } float inw = Dot(m, nn); if (inw < 0) m -= nn * inw; V1 = vs + m * .92f; if (q.front && ns > 3) { /* it lies on the chest: at rest the last small movement is rubbed away */ var go = S[1].c - S[1].cw; float idle = 1 - Cl(Sq(Dot(go, go)) / H * 1.2f - .08f), sm = Cl(1 - Dot(V1, V1) * 6); V1 *= 1 - .30f * idle * sm; } }
                }
                if (q.front && ns > 3) { /* who lies still has still hair */ var go = S[1].c - S[1].cw; float idle = 1 - Cl(Sq(Dot(go, go)) / H * 1.2f - .08f), lies = Cl(1.4f - 2 * S[1].y.y); if (lies > 0) { V1 *= 1 - .22f * idle * lies; X1 = x0 + (X1 - x0) * (1 - .9f * idle * lies); } /* and does not leap: it begins to slide slowly */ if (idle > .5f && !q.rigid) { var go0 = X1 - x0; float far = Sq(Dot(go0, go0)), may = Sq(Dot(V[i], V[i])) * H * 1.12f + .0004f; if (far > may) { float k_ = may / far; X1 = x0 + go0 * k_; V1 *= k_; } } }
                if (room > 0 && ns > 1) { /* the last small trembling of thin locks is rubbed away while the body stands; a swing is let run out */ var go = S[1].c - S[1].cw; float idle = 1 - Cl(Sq(Dot(go, go)) / H * 1.2f - .08f), sm = Cl(1 - Dot(V1, V1) * 900); V1 *= 1 - .14f * idle * sm; }
                V[i] = V1; X[i] = X1;
                // what this bone had to be pulled by, the one above feels: without that a strand cracks like a whip
                if (p >= 0) T[p] = T[p] - F * (q.pull / H);
                D = r * ((q.end - q.start) / q.len); float cs = 1 + Dot(D, x); R[i] = Unit(new Quaternion(D.y * x.z - D.z * x.y, D.z * x.x - D.x * x.z, D.x * x.y - D.y * x.x, cs > .02f ? cs : .02f) * r);
            }
            var hv = (at - wasT) / H; if (Len(hv) > 40) hv = new Vector3(0, 0, 0); for (int i = 0; i < nb; i++) { var v = V[i] + T[i]; var d = v - hv; float s = Len(d); V[i] = s > 6 ? hv + d * (6 / s) : v; } was = a; wasT = at;
        }
    }

    // KIT-CORES: all that is worked out for the hair of one person in one picture, on another core. First what the head did since the last time: carried along, or put there anew; then the swinging as ever
    [BurstCompile(FloatMode = FloatMode.Fast, DisableSafetyChecks = true)]
    public struct HairWork : IJob
    {
        public Swinging w; public bool begin, carries, swings; public Quaternion q, r; public Vector3 o, t;
        public void Execute()
        {
            int nb = w.L.Length; if (carries) for (int i = 0; i < nb; i++) { w.X[i] = q * w.X[i] + o; w.V[i] = q * w.V[i]; w.R[i] = q * w.R[i]; }
            if (begin) for (int i = 0; i < nb; i++) { w.X[i] = r * w.L[i].rest + t; w.R[i] = r * w.L[i].turn; w.V[i] = new Vector3(0, 0, 0); }
            if (swings) w.Execute();
        }
    }

    // measures the walls: from the middle of a part of the body, how far skin and clothes reach in every direction
    public static class Shells
    {
        public const int N = 20, Size = (N + 2) * (N + 2);
        // the direction that belongs to a cell; beyond the edge it goes on on the other side
        static Vector3 Way(int i, int j)
        {
            float a = (i - .5f) / N * 2 - 1, b = (j - .5f) / N * 2 - 1; if (a < -1) { a = -2 - a; b = -b; } else if (a > 1) { a = 2 - a; b = -b; } if (b < -1) { b = -2 - b; a = -a; } else if (b > 1) { b = 2 - b; a = -a; }
            float y = 1 - Mathf.Abs(a) - Mathf.Abs(b); if (y < 0) { float c = (1 - Mathf.Abs(b)) * (a < 0 ? -1 : 1); b = (1 - Mathf.Abs(a)) * (b < 0 ? -1 : 1); a = c; } var v = new Vector3(a, y, b); return v / v.magnitude;
        }
        static readonly Vector3[] ways = Ways(); static Vector3[] Ways() { var o = new Vector3[Size]; for (int j = 0; j < N + 2; j++) for (int i = 0; i < N + 2; i++) o[j * (N + 2) + i] = Way(i, j); return o; }
        static int Cell(Vector3 p) { float m = Mathf.Abs(p.x) + Mathf.Abs(p.y) + Mathf.Abs(p.z) + 1e-9f, a = p.x / m, b = p.z / m; if (p.y < 0) { float c = (1 - Mathf.Abs(b)) * (a < 0 ? -1 : 1); b = (1 - Mathf.Abs(a)) * (b < 0 ? -1 : 1); a = c; } int i = Mathf.Clamp((int)((a + 1) * .5f * N) + 1, 1, N), j = Mathf.Clamp((int)((b + 1) * .5f * N) + 1, 1, N); return j * (N + 2) + i; }
        /// r: how far it reaches, by cell (see Add). Writes the small flat pieces to o, from the place at on
        // clothes: how far they reach beyond the skin. What is broad counts, plates, collars, capes, packs; a thin spike does not, or the hair would ride on it
        public static void Lay(float[] r, float[] clothes, NativeArray<Vector4> o, int at)
        {
            Fill(r); if (clothes != null)
            {
                const int M = N + 2; { /* what hangs on one side of the back only, a quiver, a sheath: the hair falls past it and does not ride on it */ var w = (float[])clothes.Clone(); for (int j = 1; j <= N; j++) for (int i = 1; i <= N; i++) { int c = j * M + i; if (ways[c].z < -.35f && w[c] > 0) clothes[c] = Mathf.Min(w[c], Mathf.Max(w[j * M + N + 1 - i], r[c]) + .035f); } } Edge(clothes); var near = new float[9]; var broad = new float[Size]; for (int j = 1; j <= N; j++) for (int i = 1; i <= N; i++) { int c = j * M + i, k = 0; for (int y = -1; y <= 1; y++) for (int x = -1; x <= 1; x++) near[k++] = clothes[c + y * M + x]; Array.Sort(near); broad[c] = clothes[c] > 0 ? Mathf.Min(clothes[c], near[4] + .012f) : near[4] > 0 ? near[4] : 0; }
                for (int i = 0; i < Size; i++) if (broad[i] > r[i]) r[i] = Mathf.Min(broad[i], r[i] + .105f);
            }
            Lay(r, o, at);
        }
        static void Fill(float[] r) { const int M = N + 2; for (int n = 0; n < N; n++) { Edge(r); bool all = true; var w = (float[])r.Clone(); for (int j = 1; j <= N; j++) for (int i = 1; i <= N; i++) { int c = j * M + i; if (w[c] > 0) continue; float s = 0; int k = 0; for (int y = -1; y <= 1; y++) for (int x = -1; x <= 1; x++) { float v = w[c + y * M + x]; if (v > 0) { s += v; k++; } } if (k > 0) r[c] = s / k; else all = false; } if (all) break; } }
        static void Lay(float[] r, NativeArray<Vector4> o, int at)
        {
            const int M = N + 2; Edge(r); { var w = (float[])r.Clone(); for (int j = 1; j <= N; j++) for (int i = 1; i <= N; i++) { int c = j * M + i; float s = (w[c] * 4 + w[c - 1] + w[c + 1] + w[c - M] + w[c + M]) / 8; r[c] = Mathf.Max(w[c] * .985f, s); } } Edge(r);
            var F = new Vector4[Size]; for (int j = 1; j <= N; j++) for (int i = 1; i <= N; i++)
            {
                int c = j * M + i; var d = ways[c]; Vector3 u = ways[c + 1] * r[c + 1] - ways[c - 1] * r[c - 1], v = ways[c + M] * r[c + M] - ways[c - M] * r[c - M], n = Vector3.Cross(v, u); float m = n.magnitude; n = m > 1e-9f ? n / m : d; if (Vector3.Dot(n, d) < 0) n = -n; float k = Vector3.Dot(n, d); if (k < .55f) { n += d * (.55f - k) * 1.6f; n /= n.magnitude; } F[c] = new Vector4(n.x, n.y, n.z, Vector3.Dot(n, d) * r[c]);
            }
            for (int j = 0; j < M; j++) for (int i = 0; i < M; i++) { int c = j * M + i; bool rim = i == 0 || j == 0 || i > N || j > N; o[at + c] = F[rim ? Cell(ways[c]) : c]; }
        }
        static void Edge(float[] r) { const int M = N + 2; for (int k = 0; k < M; k++) { int a = k, b = (N + 1) * M + k, c = k * M, d = k * M + N + 1; r[a] = r[Cell(ways[a])]; r[b] = r[Cell(ways[b])]; r[c] = r[Cell(ways[c])]; r[d] = r[Cell(ways[d])]; } }
        public static void Add(float[] r, Vector3 p, float most) { float m = Mathf.Min(most, p.magnitude); int c = Cell(p); if (m > r[c]) r[c] = m; }
        /// the same, run smoothly from cell to cell, and which way is out
        public static float Out(NativeArray<Vector4> wall, int at, Vector3 p, out Vector3 way) { float m = Mathf.Abs(p.x) + Mathf.Abs(p.y) + Mathf.Abs(p.z) + 1e-9f, a = p.x / m, b = p.z / m; if (p.y < 0) { float c = (1 - Mathf.Abs(b)) * (a < 0 ? -1 : 1); b = (1 - Mathf.Abs(a)) * (b < 0 ? -1 : 1); a = c; } const int M = N + 2; a = (a + 1) * .5f * N + .5f; b = (b + 1) * .5f * N + .5f; int i = Mathf.Min(N, (int)a), j = Mathf.Min(N, (int)b); a -= i; b -= j; int o = at + j * M + i; var q = Vector4.Lerp(Vector4.Lerp(wall[o], wall[o + 1], a), Vector4.Lerp(wall[o + M], wall[o + M + 1], a), b); way = new Vector3(q.x, q.y, q.z); float l = Mathf.Max(1e-4f, way.magnitude); way /= l; return (q.x * p.x + q.y * p.y + q.z * p.z - q.w) / l; }
        /// how far a place lies outside the wall (less than nothing: inside)
        public static float Out(NativeArray<Vector4> w, int at, Vector3 p) { Vector3 v; return Out(w, at, p, out v); }
    }

    public class FigureHair
    {
        public readonly HairData d; readonly Material mat; public bool fresh = true; public float Wind; public SkinnedMeshRenderer Skin { get { return skin; } }
        class Col { public int bone; public Vector3 a, b; public float ra, rb; }
        readonly Figure f; Mesh mesh; readonly GameObject g; readonly SkinnedMeshRenderer skin; readonly Transform[] bones; Col[] col = new Col[0]; readonly int[] part = new int[4]; readonly Vector3[] core = new Vector3[4]; FigureWear worn; float reach; Vector3 mid; NativeArray<Strand> L; NativeArray<Knot> K; NativeArray<Rod> C; NativeArray<Shell> S; NativeArray<Vector4> wall; NativeArray<float> clear; NativeArray<Vector3> X, V, T, Y; NativeArray<Quaternion> R, Q; /* Y and Q: the same as it is shown, see Rounding */ bool round; float[] inner; Quaternion r0; Vector3 t0; float wild;

        public FigureHair(Figure f, HairData d)
        {
            this.f = f; this.d = d; int k = f.look.female ? 0 : 1; const Allocator A = Allocator.Persistent; L = new NativeArray<Strand>(d.nb, A); K = new NativeArray<Knot>(d.ties.Length / 2, A); X = new NativeArray<Vector3>(d.nb, A); V = new NativeArray<Vector3>(d.nb, A); T = new NativeArray<Vector3>(d.nb, A); R = new NativeArray<Quaternion>(d.nb, A); if (d.layered) { Y = new NativeArray<Vector3>(d.nb, A); Q = new NativeArray<Quaternion>(d.nb, A); }
            bones = new Transform[d.nb + 1]; for (int i = 0; i <= d.nb; i++) bones[i] = f.Bone(i == 0 ? "Hair" : "Strand " + i); var uv = paint = Hand.Take<Vector4>(d.n); /* KIT-POOL: may be longer than the hair */ for (int i = 0; i < d.n; i++) uv[i] = new Vector4(-d.P[k][i].x, d.P[k][i].y, d.P[k][i].z, d.grow[i] / 255f);
            mesh = new Mesh { name = "Hair " + d.style }; mesh.SetVertices(d.P[k]); mesh.SetNormals(d.N[k]); mesh.SetUVs(0, painted = uv, 0, d.n); mesh.boneWeights = d.W; mesh.triangles = shown = d.tris; g = new GameObject("Hair " + d.style); g.transform.SetParent(f.root, false); mat = new Material(Mats.Get("SpirePersonHair")) { name = "Hair" }; skin = g.AddComponent<SkinnedMeshRenderer>(); skin.sharedMaterial = mat;
        }
        public void Paint(Vector4 hair, Vector4 tip) { mat.SetVector("_HairC", hair); mat.SetVector("_TipC", tip); }
        // beneath a helmet (PeopleHelm.cs), or free again
        int[] shown; Vector4[] paint; Vector4[] painted; float brim, brimR; HelmData.Pressed under; public void Under(HelmData h) { brim = h != null ? h.brimY : 0; brimR = h != null ? h.brimR : 0; int k = f.look.female ? 0 : 1; under = h != null ? h.Press(d, f.body) : null; mesh.SetVertices(under != null ? under.P : d.P[k]); mesh.SetNormals(under != null && under.N != null ? under.N : d.N[k]); mesh.boneWeights = under != null ? under.W : d.W; { var t = under != null && under.tris != null ? under.tris : d.tris; if (t != shown) { if (Rays.Busy && skin && skin.sharedMesh == mesh) { var old = mesh; mesh = UnityEngine.Object.Instantiate(old); mesh.name = old.name; skin.sharedMesh = mesh; Later.Do(6, () => { if (old) UnityEngine.Object.Destroy(old); }); } /* not under the hands of the graphics card: Figure.Cover */ mesh.triangles = shown = t; } var u = under != null && under.U != null ? under.U : paint; if (u != painted) mesh.SetUVs(0, painted = u, 0, d.n); } if (h != null && f.helm != null) f.helm.Over(d); }
        // sits the hair on this head, and notes what is in its way
        public void Fit()
        {
            Fetch(false); /* KIT-CORES */
            int k = f.look.female ? 0 : 1; bool m = k == 1; float hs = 1 + .07f * People.Curve(!m, "head", f.look["head"] / 100f); Vector3 J0 = f.body.J[f.Head], c = J0 + new Vector3(0, .02f, -.018f), move = f.J[f.Head] - J0; Func<Vector3, Vector3> on = p => (p - c) * hs + c + move; var B = new Matrix4x4[d.nb + 1]; var fit = Matrix4x4.TRS(c * (1 - hs) + move, Quaternion.identity, Vector3.one * hs); B[0] = Matrix4x4.Translate(-f.J[f.Head]) * fit;
            var S_ = under != null && under.S != null ? under.S : d.start[k]; var E_ = under != null && under.E != null ? under.E : d.end[k]; for (int i = 0; i < d.nb; i++) { Vector3 s = on(S_[i]), e = on(E_[i]); L[i] = new Strand { start = s, end = e, off = d.par[i] < 0 ? Vector3.zero : s - L[d.par[i]].end, len = Mathf.Max(.004f, (e - s).magnitude), lie = (e - s) / Mathf.Max(.004f, (e - s).magnitude), rest = e, turn = Quaternion.identity, w = d.w[i], cos = under != null && under.stiff[i] ? 1 : under != null && under.front != null && under.front[i] ? d.cosHood[i] : d.cos[i], sin = under != null && under.stiff[i] ? 0 : under != null && under.front != null && under.front[i] ? d.sinHood[i] : d.sin[i], own = d.layered && !(under != null && under.front != null) && d.deep[i] > 1 && s.z > f.J[f.Head].z + .05f, /* the loose hair before the chest */ t = d.top[i] ? -.72f : d.deep[i] / (float)Mathf.Max(1, d.longest), par = d.par[i], pull = d.par[i] >= 0 && !(under != null && under.stiff[i]) ? (d.top[d.par[i]] ? .10f : .88f) / d.kids[d.par[i]] : 0, thick = d.thick[i] * hs, rigid = under != null && under.stiff[i], front = under != null && under.front != null && under.front[i] }; B[i + 1] = Matrix4x4.Translate(-e) * fit; }
            for (int i = 0; i < K.Length; i++) { int a = d.ties[i * 2], b = d.ties[i * 2 + 1]; K[i] = new Knot { a = a, b = b, l = (L[a].end - L[b].end).magnitude }; /* what comes out of a hood is not tied to what stays inside */ if (under != null && under.front != null && (under.front[a] || under.front[b])) K[i] = new Knot { a = a, b = a }; }
            whose = null; outer = null; Unveil(); mesh.bindposes = B; mesh.RecalculateBounds(); skin.bones = bones; skin.sharedMesh = mesh; f.Soft(skin);
            if (under != null && under.front != null)
            {
                var X_ = under.P; var deep = new List<float>[d.nb]; var side_ = new List<float>[d.nb]; bool lent = under.E != null; for (int v = 0; v < d.n; v++) { int i = under.W[v].boneIndex0 - 1; if (i < 0 || !under.front[i]) continue; if (deep[i] == null) { deep[i] = new List<float>(); side_[i] = new List<float>(); } Vector3 a = S_[i], b = E_[i] - a, q = X_[v] - a; q -= b * Mathf.Clamp(Vector3.Dot(q, b) / Mathf.Max(1e-8f, b.sqrMagnitude), -.4f, 1.4f); deep[i].Add(-q.z); side_[i].Add(Mathf.Abs(q.x)); }
                for (int i = 0; i < d.nb; i++) { if (deep[i] == null) continue; deep[i].Sort(); side_[i].Sort(); var q = L[i]; q.half = Mathf.Min(.030f, side_[i][side_[i].Count * 9 / 10]); if (lent) q.thick = Mathf.Clamp(Mathf.Max(q.thick * .6f, deep[i][deep[i].Count * 9 / 10]), .004f, .030f); L[i] = q; }
            }
            home = under != null && under.front != null ? Array.ConvertAll(under.home, p => on(p)) : null; Walls();
        }
        // how far collar, clothes and chest stand out in front, left and right of the middle, every 2 cm from the chin down; for the locks that come out of a hood
        const int Rows = 32; float topY; readonly float[,] fore = new float[2, Rows], gate = new float[2, Rows], lip = new float[2, Rows]; /* gate: how far from the middle the two lower tips of the hood hang, lip: how far forward they reach */
        void Fore(Vector3 p, float up) { float x = p.x < 0 ? -p.x : p.x; if (x < .022f || x > .095f || p.z < 0) return; int n = (int)((up - p.y) / .02f), q = p.x < 0 ? 0 : 1; if (n < 0 || n >= Rows) return; if (p.z > fore[q, n]) fore[q, n] = p.z; }
        float Before(Vector3 p) { float u = (topY - p.y) / .02f - .5f; if (u < 0) return 0; int n = Mathf.Min(Rows - 2, (int)u), q = p.x < 0 ? 0 : 1; u = Mathf.Min(1, u - n); return fore[q, n] * (1 - u) + fore[q, n + 1] * u; }
        Vector3[] home; // where the pieces of the locks hang that come out of a full hood
        // what is in its way: measured from the skin and the outfit as they are shaped now. Head, chest, hips; then neck, arms and hands
        void Walls()
        {
            right = false; /* KIT-HAIR */
            var B = f.body; Func<string, int> N = B.Bone; Func<string, Vector3> P = n => f.J[N(n)]; const int M = Shells.Size; const Allocator Al = Allocator.Persistent; worn = f.wear; bool on = worn != null && worn.skin.sharedMesh; int nb = d.nb;
            if (!C.IsCreated) { C = new NativeArray<Rod>(7, Al); S = new NativeArray<Shell>(4, Al); wall = new NativeArray<Vector4>(4 * M + Rows * 2, Al); clear = new NativeArray<float>(15 * nb, Al); }
            part[0] = N("Head"); part[1] = N("UpperChest"); part[2] = N("Hips"); core[0] = P("Head") + new Vector3(0, .115f, -.005f); core[1] = new Vector3(0, P("LeftUpperArm").y - .06f, P("UpperChest").z); core[2] = new Vector3(0, P("Hips").y + .04f, P("Hips").z);
            // which part a bone belongs to: 1 head, 2 chest, 4 hips; the waist to both. Its bar, for neck and arms
            int bones_ = f.J.Length; var to = new int[bones_]; var bar = new int[bones_]; for (int i = 0; i < bones_; i++) { string n = B.names[i]; bar[i] = n == "Neck" ? 0 : n == "LeftUpperArm" ? 1 : n == "RightUpperArm" ? 2 : n == "LeftLowerArm" ? 3 : n == "RightLowerArm" ? 4 : -1; to[i] = n == "Head" ? 1 : n == "UpperChest" || n.EndsWith("Shoulder") ? 2 : n == "Chest" || n == "Spine" ? 6 : n == "Hips" || n.EndsWith("UpperLeg") ? 4 : 0; }
            string[] from = { "Neck", "LeftUpperArm", "RightUpperArm", "LeftLowerArm", "RightLowerArm", "LeftHand", "RightHand" }, till = { "Head", "LeftLowerArm", "RightLowerArm", "LeftHand", "RightHand", "LeftMiddleIntermediate", "RightMiddleIntermediate" }; col = new Col[7]; for (int j = 0; j < 7; j++) { int e = N(till[j]); col[j] = new Col { bone = N(from[j]), a = P(from[j]), b = e >= 0 ? f.J[e] : P(from[j]) }; if (j == 0) { col[j].a -= new Vector3(0, .02f, 0); col[j].b += new Vector3(0, .02f, -.012f); } }
            var r = new[] { new float[M], new float[M], new float[M] }; var skin_ = r; var dress = on ? new[] { null, new float[M], new float[M] } : null; var thick = new float[10]; var many = new float[10];
            var look_ = Vector3.zero; bool plate = false; // plate: this point is of the clothes, and look_ says which way it faces. Only what faces outwards can be lain on: the sides of a spike, a horn or a wing do not count
            Func<Vector3, bool> flat = e => !plate || Vector3.Dot(e, look_) > .5f * e.magnitude || Mathf.Abs(e.x) < .15f && e.y > .07f && e.x * look_.x + e.z * look_.z > .7f * Mathf.Sqrt(e.x * e.x + e.z * e.z); /* the last: a collar that stands up */
            Action<Vector3, int> add = (p, b) =>
            {
                int t = to[b]; if ((t & 1) != 0 && r == skin_) Shells.Add(r[0], p - core[0], .17f); if ((t & 2) != 0 && flat(p - core[1])) Shells.Add(r[1], p - core[1], .34f); if ((t & 4) != 0 && p.y > core[2].y - .32f && flat(p - core[2])) Shells.Add(r[2], p - core[2], .34f);
                int k = bar[b]; if (k < 0) return; var c = col[k]; var e = c.b - c.a; float u = Vector3.Dot(p - c.a, e) / e.sqrMagnitude; if (u < 0 || u > 1) return; int q = k * 2 + (u < .5f ? 0 : 1); float m = (p - c.a - e * u).magnitude; thick[q] += m * m; many[q]++;
            };
            // the resting body holds its arms out, but whoever stands or walks lets them hang: the shoulders are measured as they lie then
            int la = N("LeftUpperArm"), ra = N("RightUpperArm"); Vector3 lj = f.J[la], rj = f.J[ra]; float cs = Mathf.Cos(1.13f), sn = Mathf.Sin(1.13f); Func<Vector3, Vector3, float, Vector3> turn = (p, j, w) => { float x = p.x - j.x, y = p.y - j.y, si = j.x > 0 ? -sn : sn; return new Vector3((cs * x - si * y - x) * w, (si * x + cs * y - y) * w, 0); };
            Func<Vector3, BoneWeight, Vector3> hang = (p, w) => { float l = (w.boneIndex0 == la ? w.weight0 : 0) + (w.boneIndex1 == la ? w.weight1 : 0) + (w.boneIndex2 == la ? w.weight2 : 0) + (w.boneIndex3 == la ? w.weight3 : 0), k = (w.boneIndex0 == ra ? w.weight0 : 0) + (w.boneIndex1 == ra ? w.weight1 : 0) + (w.boneIndex2 == ra ? w.weight2 : 0) + (w.boneIndex3 == ra ? w.weight3 : 0); if (l > 0) p += turn(p, lj, l); else if (k > 0) p += turn(p, rj, k); return p; };
            var v = f.Places; for (int i = 0; i < v.Length; i += 3) { var w = B.W[i]; add(bar[w.boneIndex0] < 0 ? hang(v[i], w) : v[i], w.boneIndex0); } if (on) { r = dress; plate = true; var w = worn.d; var cape_ = FigureCloth.Collars(w, B); var used = new bool[w.nw]; /* not what is in the file but not worn: helmets and hoods */ foreach (int i in w.still) used[w.weld[i]] = true; if (w.corner != null) foreach (int i in w.corner) used[w.weld[i]] = true; for (int i = 0; i < w.nw; i++) { if (!used[i]) continue; look_ = w.N[w.rep[i]]; var q = w.W[w.rep[i]]; var at_ = worn.at[i]; if (cape_ != null && cape_[i]) { var o_ = at_ - core[1]; at_ += o_ * (.032f / Mathf.Max(.05f, o_.magnitude)); /* as high as the cape really lies on moving shoulders */ } add(bar[q.boneIndex0] < 0 ? hang(at_, q) : at_, q.boneIndex0); } }
            Plates(hang, to, bar); for (int j = 0; j < 3; j++) Shells.Lay(skin_[j], on ? dress[j] : null, wall, j * M); for (int j = 0; j < 5; j++) { float a = many[j * 2] > 0 ? Mathf.Sqrt(thick[j * 2] / many[j * 2]) : .045f, b = many[j * 2 + 1] > 0 ? Mathf.Sqrt(thick[j * 2 + 1] / many[j * 2 + 1]) : a; col[j].ra = Mathf.Clamp(a * 1.12f, .02f, .12f); col[j].rb = Mathf.Clamp(b * 1.12f, .02f, .11f); } for (int j = 5; j < 7; j++) { col[j].ra = Mathf.Clamp(col[j - 2].rb, .03f, .045f); col[j].rb = .03f; }
            // the outside of a full hood is a wall too, for the locks that hang out of it. What of it lies on the shoulders belongs to the chest
            if (home != null)
            {
                Array.Clear(fore, 0, fore.Length); topY = P("Head").y + .015f; for (int i = 0; i < v.Length; i += 3) if (to[B.W[i].boneIndex0] == 2 || to[B.W[i].boneIndex0] == 6) Fore(v[i], topY); if (on) { var w = worn.d; Action<int> see = i => { if (w.W[i].boneIndex0 != f.Head) Fore(worn.at[w.weld[i]], topY); }; /* not a mask: it goes with the head */ foreach (int i in w.still) see(i); var cape_ = FigureCloth.Collars(w, B); if (w.corner != null) foreach (int i in w.corner) if (cape_ == null || !cape_[w.weld[i]]) see(i); /* a shoulder cape: see Capes */ }
                for (int q = 0; q < 2; q++) { for (int n = 1; n < Rows; n++) if (fore[q, n] <= 0) fore[q, n] = fore[q, n - 1]; for (int n = 1; n < Rows; n++) { fore[q, n] = Mathf.Max(fore[q, n], fore[q, n - 1] - .010f); } } /* it falls back beneath the bust only slowly: hair hangs straight there */
                for (int n = 0; n < Rows; n++) { gate[0, n] = gate[1, n] = 9; lip[0, n] = lip[1, n] = -9; } if (f.helm != null) { var p = f.helm.Places; foreach (int i in f.helm.h.Put) { var x = p[i]; int n = (int)((topY - x.y) / .02f), q = x.x < 0 ? 0 : 1; if (x.y > topY || n >= Rows || x.z < core[1].z + .02f) continue; float a = Mathf.Abs(x.x); if (a < gate[q, n]) gate[q, n] = a; if (x.z > lip[q, n]) lip[q, n] = x.z; } }
                for (int n = 0; n < Rows; n++) { wall[4 * M + n] = new Vector4(fore[0, n] - core[1].z, fore[1, n] - core[1].z, topY - core[1].y, 0); wall[4 * M + Rows + n] = new Vector4(gate[0, n], gate[1, n], lip[0, n] - core[1].z, lip[1, n] - core[1].z); }
            }
            part[3] = part[0]; core[3] = core[0]; if (home != null && f.helm != null) { var o = new float[M]; var hd = f.helm.h; var p = f.helm.Places; foreach (int i in hd.Put) { var q = p[i] - core[3]; Shells.Add(o, q, .26f); } Shells.Lay(o, null, wall, 3 * M); }
            // it may come as near to the body as it lies at rest, but no nearer. A wall that a strand cannot reach is left out for it
            mid = core[0]; reach = 0; var way = new float[nb]; var root = new Vector3[nb]; for (int i = 0; i < nb; i++) { var q = L[i]; way[i] = q.len + (q.par >= 0 ? way[q.par] : 0); root[i] = q.par >= 0 ? root[q.par] : q.start; reach = Mathf.Max(reach, (root[i] - mid).magnitude + way[i]); }
            // who stands holds the chest a little further forward under the head than the resting body does
            var was = (Vector3[])core.Clone(); if (on || home != null) { core[1].z += B.female ? .021f : .029f; core[2].z += .045f; }
            Drape(on);
            for (int i = 0; i < nb; i++) for (int j = 0; j < 10; j++)
            {
                var e = L[i].rest; float o; if (j == 0) { bool out_ = home != null && under.front[i] && !L[i].rigid; clear[i * 15 + 3] = out_ ? Mathf.Min(L[i].thick * .65f, Shells.Out(wall, 3 * M, e - core[3]) - .001f) : -99; clear[i * 15 + 14] = out_ ? Mathf.Min(L[i].thick, Shells.Out(wall, 3 * M, (L[L[i].par < 0 ? i : L[i].par].rest + e) / 2 - core[3]) - .001f) : -99; } if (j < 3) { var p = root[i] - core[j]; o = j > 0 && Shells.Out(wall, j * M, p) * .8f - .10f > way[i] ? -99 : (Mathf.Min(on && j > 0 ? inner[i * 3 + j] + (lifted != null && j == 1 ? lifted[i] : 0) : L[i].thick * .65f, Give(Shells.Out(wall, j * M, e - core[j]), on && j > 0) - .001f)); }
                else { var c = col[j - 3]; Vector3 z = c.b - c.a, w = e - c.a; float u = Mathf.Clamp01(Vector3.Dot(w, z) / (z.sqrMagnitude + 1e-9f)), gap = (w - z * u).magnitude - Mathf.Lerp(c.ra, c.rb, u); o = j == 3 ? Mathf.Min(L[i].thick, gap - .001f) : L[i].thick; }
                clear[i * 15 + (j < 3 ? j : j + 1)] = d.top[i] ? -99 : o; if (j < 3) clear[i * 15 + 11 + j] = (Mathf.Min(L[i].thick, Shells.Out(wall, j * M, ((L[i].par < 0 ? L[i].start : L[L[i].par].rest) + L[i].rest) / 2 - core[j]) - .001f));
            }
            // for these the measured line of collar and chest leads; the round wall only keeps them from sinking in at the side and behind
            if (home != null) for (int i = 0; i < nb; i++) if (L[i].front) for (int j = 1; j < 3; j++) { clear[i * 15 + j] = Mathf.Min(clear[i * 15 + j], -.012f); clear[i * 15 + 11 + j] = Mathf.Min(clear[i * 15 + 11 + j], -.012f); }
            for (int j = 0; j < 3; j++) core[j] = was[j];
        }
        // a little that still lies inside the clothes is pushed out all the same, more than that is let be
        static float Give(float gap, bool on) { return on && gap < 0 ? Mathf.Min(0, gap + .015f) : gap; }
        // the shape was made for a bare body. Over clothes it gives way: what would lie inside them is lifted onto them, and the hair above and below follows little by little. That is the shape it is drawn back to from then on
        void Drape(bool on)
        {
            int nb = d.nb; const int M = Shells.Size; for (int i = 0; i < nb; i++) { var q = L[i]; q.rest = q.end; q.turn = Quaternion.identity; q.lie = (q.end - q.start) / q.len; L[i] = q; } if (!on && home == null) return;
            // how far the lock round every piece reaches inwards from its middle: so far that middle stays away from the clothes
            float hs = 1 + .07f * People.Curve(f.look.female, "head", f.look["head"] / 100f); var reach_ = new float[nb * 3]; { int k = f.look.female ? 0 : 1; var P = d.P[k]; Vector3 c = f.body.J[f.Head] + new Vector3(0, .02f, -.018f), move = f.J[f.Head] - f.body.J[f.Head]; var mid_ = new float[nb * 3]; for (int i = 0; i < nb; i++) for (int j = 1; j < 3; j++) { mid_[i * 3 + j] = Shells.Out(wall, j * M, L[i].end - core[j]); reach_[i * 3 + j] = .004f; } for (int v = 0; v < d.n; v++) { var w = d.W[v]; int i = w.boneIndex0 - 1; if (i < 0 || w.weight0 < .5f) continue; var p = (P[v] - c) * hs + c + move; for (int j = 1; j < 3; j++) { float q = mid_[i * 3 + j] - Shells.Out(wall, j * M, p - core[j]); if (q > reach_[i * 3 + j]) reach_[i * 3 + j] = Mathf.Min(q, .07f); } } } inner = reach_;
            var at = new Vector3[nb]; var by = new Vector3[nb]; var way = new Vector3[nb]; var kid = new Vector3[nb]; var many = new int[nb]; bool any = false; for (int i = 0; i < nb; i++) at[i] = L[i].end; var set = (Vector3[])at.Clone(); /* where each piece wants to be */
            if (home != null) { any = true; for (int i = 0; i < nb; i++) if (under.front[i]) { int p = L[i].par; var o = p < 0 ? L[i].start : at[p] + L[i].off; var u_ = home[i] - o; for (int n = 0; n < 4; n++) { at[i] = o + u_ * (L[i].len / Mathf.Max(1e-5f, u_.magnitude)); float z = Before(at[i]) + .010f + L[i].thick; if (at[i].z < z) at[i].z = z; u_ = at[i] - o; } at[i] = set[i] = o + u_ * (L[i].len / Mathf.Max(1e-5f, u_.magnitude)); for (int j = 1; j < 3; j++) reach_[i * 3 + j] = L[i].thick * 1.2f; } }
            for (int n = 0; n < 20; n++)
            {
                // out of the clothes
                for (int i = 0; i < nb; i++) { if (d.top[i] || L[i].rigid || L[i].front) continue; for (int j = 1; j < 3; j++) { var p = at[i] - core[j]; if (p.sqrMagnitude > .36f) continue; Vector3 dir; float gap = Shells.Out(wall, j * M, p, out dir), need = reach_[i * 3 + j] + .002f - gap; if (need > 0) { at[i] += dir * Mathf.Min(need, .06f); any = true; } /* and what hangs a little behind the back sinks onto it */ else if (n > 1 && dir.z < -.3f && need < -.004f && gap < .20f) { var q = at[i] - dir * Mathf.Min(-need - .004f, .010f); if (Vector3.Dot(q - set[i], dir) > -.09f) at[i] = q; } } }
                if (!any) { if (on && home == null) break; return; } // and the pieces before and after go along
                Array.Clear(kid, 0, nb); Array.Clear(many, 0, nb); for (int i = 0; i < nb; i++) by[i] = at[i] - set[i]; for (int i = 0; i < nb; i++) { int p = L[i].par; if (p >= 0) { kid[p] += by[i]; many[p]++; } }
                for (int i = 0; i < nb; i++) { if (d.top[i] || L[i].rigid || L[i].front) continue; int p = L[i].par; var up = p >= 0 ? by[p] : Vector3.zero; var mean = many[i] > 0 ? (up + kid[i] / many[i]) * .5f : up; at[i] = set[i] + Vector3.Lerp(by[i], mean, .5f) * .9f; var h = at[i] - set[i]; /* never up into the air, nor far out to the side */ float side = set[i].x < 0 ? -1 : 1; if (h.y > .02f) at[i].y = set[i].y + .02f; if (h.x * side > .025f) at[i].x = set[i].x + .025f * side; }
                // no piece grows longer
                for (int i = 0; i < nb; i++) { if (d.top[i]) continue; int p = L[i].par; var o = p < 0 ? L[i].start : at[p] + L[i].off; var v = at[i] - o; float m = v.magnitude; if (m > 1e-5f) at[i] = o + v * (L[i].len / m); }
            }
            if (d.layered && on && home == null) OverCollar(at); if (on && home == null) OverPlates(at);
            for (int i = 0; i < nb; i++)
            {
                var q = L[i]; int p = q.par; var r = p < 0 ? Quaternion.identity : L[p].turn; var o = p < 0 ? q.start : L[p].rest + r * q.off; var x = at[i] - o; x /= Mathf.Max(1e-5f, x.magnitude); q.lie = Q3.Back(r) * x; q.rest = o + x * q.len; Vector3 D = r * ((q.end - q.start) / q.len), c = Vector3.Cross(D, x); var t = new Quaternion(c.x, c.y, c.z, Mathf.Max(.02f, 1 + Vector3.Dot(D, x))); float l = 1 / Mathf.Sqrt(t.x * t.x + t.y * t.y + t.z * t.z + t.w * t.w); q.turn = new Quaternion(t.x * l, t.y * l, t.z * l, t.w * l) * r; L[i] = q;
            }
        }
        // a collar that stands up behind the neck is too thin an edge for the walls. Long loose hair flows over it in one curve: every strand is lifted where a collar reaches further out than the hair, and its pieces above and below, and the strands beside it, go along
        void OverCollar(Vector3[] at)
        {
            int nb = d.nb; var w = worn.d; Vector3 h = f.J[f.Head]; var cape_ = FigureCloth.Collars(w, f.body); var used = new bool[w.nw]; foreach (int i in w.still) used[w.weld[i]] = true; if (w.corner != null) foreach (int i in w.corner) used[w.weld[i]] = true;
            var rim = new List<Vector3>(); /* how far round, how high, how far out */ for (int i = 0; i < w.nw; i++) { if (!used[i] || cape_ != null && cape_[i]) continue; var p = worn.at[i] - h; if (p.y > .10f || p.y < -.13f || p.z > .02f) continue; float o = Mathf.Sqrt(p.x * p.x + p.z * p.z); if (o < .07f || o > .22f || Mathf.Abs(p.x) > .13f) continue; rim.Add(new Vector3(Mathf.Atan2(p.x, -p.z), p.y, o)); } if (rim.Count == 0) return;
            var up = new float[nb]; for (int i = 0; i < nb; i++) { var p = at[i] - h; if (d.deep[i] > 3 || p.z > .01f || L[i].rigid) continue; float a = Mathf.Atan2(p.x, -p.z), o = Mathf.Sqrt(p.x * p.x + p.z * p.z), most = 0; foreach (var c in rim) { float da = Mathf.Abs(c.x - a), dy = Mathf.Abs(c.y - p.y); if (da > .45f || dy > .055f) continue; float over = Mathf.SmoothStep(0, 1, (-.010f - c.y) / .075f) * .024f, need = c.z + .019f - over - o - dy * .25f - Mathf.Max(0, da - .2f) * .06f; if (need > most) most = need; } up[i] = Mathf.Min(most, .05f); }
            for (int n = 0; n < 3; n++) { var was = (float[])up.Clone(); for (int i = 0; i < nb; i++) { int p = L[i].par; if (p >= 0) { up[p] = Mathf.Max(up[p], was[i] * .62f); up[i] = Mathf.Max(up[i], was[p] * .75f); } } for (int j = 0; j < K.Length; j++) { var k = K[j]; up[k.a] = Mathf.Max(up[k.a], was[k.b] * .8f); up[k.b] = Mathf.Max(up[k.b], was[k.a] * .8f); } }
            for (int i = 0; i < nb; i++) { if (up[i] <= 0 || at[i].z > h.z + .01f || L[i].rigid) continue; var o = new Vector3((at[i].x - h.x) * .15f, 0, at[i].z - h.z); /* straight back, or it would part in the middle */ at[i] += o * (up[i] / Mathf.Max(.02f, o.magnitude)); }
        }
        // The walls are round and coarse: a plate, a mantle or the knot of a scarf that lies on the shoulder blades reaches a finger's breadth through them, and through the hair. So the clothes are looked at once more, as they are, from behind: a picture of how far out they lie, in small squares. Where the hair would lie beneath that, its locks are lifted onto it, and the pieces above and below and the locks beside go along
        const int Px = 44, Py = 44; const float Ps = .015f, Ptop = .16f; float[] plates; float[] lifted;
        void Plates(Func<Vector3, BoneWeight, Vector3> hang, int[] to, int[] bar)
        {
            plates = null; lifted = null; if (worn == null || home != null) return; var w = worn.d; var o = new float[Px * Py]; for (int i = 0; i < o.Length; i++) o[i] = -9; bool any = false; var at = new Vector3[w.nw]; var ok = new sbyte[w.nw]; var T = w.still; Vector3 c = core[1];
            for (int cloth = 0; cloth < (w.free != null && w.corner != null ? 2 : 1); cloth++, T = w.free) for (int t = 0; t < T.Length; t += 3)
            {
                bool good = true; int v0 = 0, v1 = 0, v2 = 0; for (int k = 0; k < 3 && good; k++) { int v = w.weld[cloth == 0 ? T[t + k] : w.corner[T[t + k]]]; if (k == 0) v0 = v; else if (k == 1) v1 = v; else v2 = v; if (ok[v] == 0) { var q = w.W[w.rep[v]]; int b = q.boneIndex0; at[v] = hang(worn.at[v], q) - c; ok[v] = (sbyte)((to[b] & 2) != 0 || bar[b] == 0 || bar[b] == 1 || bar[b] == 2 ? 1 : -1); } good = ok[v] > 0; } if (!good) continue;
                Vector3 A = at[v0], B = at[v1], C = at[v2]; if (A.z > .03f && B.z > .03f && C.z > .03f) continue; var n = Vector3.Cross(B - A, C - A); float nl = n.magnitude; if (nl < 1e-9f || Mathf.Abs(n.z) < .30f * nl) continue; /* only what is broad seen from behind */
                float ax = A.x / Ps + Px * .5f - .5f, bx = B.x / Ps + Px * .5f - .5f, cx = C.x / Ps + Px * .5f - .5f, ay = (Ptop - A.y) / Ps - .5f, by = (Ptop - B.y) / Ps - .5f, cy = (Ptop - C.y) / Ps - .5f; int x0 = Mathf.Max(0, Mathf.CeilToInt(Mathf.Min(ax, Mathf.Min(bx, cx)))), x1 = Mathf.Min(Px - 1, Mathf.FloorToInt(Mathf.Max(ax, Mathf.Max(bx, cx)))), y0 = Mathf.Max(0, Mathf.CeilToInt(Mathf.Min(ay, Mathf.Min(by, cy)))), y1 = Mathf.Min(Py - 1, Mathf.FloorToInt(Mathf.Max(ay, Mathf.Max(by, cy)))); float D = (bx - ax) * (cy - ay) - (cx - ax) * (by - ay); if (Mathf.Abs(D) < 1e-6f) continue;
                for (int y = y0; y <= y1; y++) for (int x = x0; x <= x1; x++) { float u = ((x - ax) * (cy - ay) - (cx - ax) * (y - ay)) / D, v = ((bx - ax) * (y - ay) - (x - ax) * (by - ay)) / D; if (u < -.01f || v < -.01f || u + v > 1.01f) continue; float z = -(A.z + (B.z - A.z) * u + (C.z - A.z) * v) + cloth * .008f; /* a cape never lies quite as close as it was cut */ int k = y * Px + x; if (z > o[k]) { o[k] = z; any = true; } }
            }
            if (!any) return; { /* what hangs on one side only, a quiver, a sheath: the hair falls past it. And a thin spike lifts nobody's hair */ var q = (float[])o.Clone(); var nine = new float[9]; for (int y = 0; y < Py; y++) for (int x = 0; x < Px; x++) { int k = y * Px + x; if (q[k] < -5) continue; float m = q[y * Px + Px - 1 - x]; if (m > -5) o[k] = Mathf.Min(o[k], m + .035f); else o[k] = -9; int c_ = 0; for (int a = -1; a <= 1; a++) for (int b = -1; b <= 1; b++) { int y_ = y + a, x_ = x + b; nine[c_++] = y_ < 0 || x_ < 0 || y_ >= Py || x_ >= Px ? -9 : q[y_ * Px + x_]; } Array.Sort(nine); if (o[k] > -5) o[k] = nine[4] < -5 ? -9 : Mathf.Min(o[k], nine[4] + .010f); } } plates = o;
        }
        void OverPlates(Vector3[] at)
        {
            if (plates == null) return; int nb = d.nb, k_ = f.look.female ? 0 : 1; float hs = 1 + .07f * People.Curve(f.look.female, "head", f.look["head"] / 100f); var P = under != null ? under.P : d.P[k_]; var W = under != null ? under.W : d.W; Vector3 J0 = f.body.J[f.Head], c = J0 + new Vector3(0, .02f, -.018f), move = f.J[f.Head] - J0, mid_ = core[1];
            var up = new float[nb]; var by = new Vector3[nb]; var best = new int[Px * Py]; var far = new float[Px * Py]; for (int turn = 0; turn < 4; turn++)
            {
                for (int i = 0; i < best.Length; i++) { best[i] = -1; far[i] = -9; } for (int i = 0; i < nb; i++) by[i] = at[i] - L[i].end;
                for (int v = 0; v < d.n; v++) { var w = W[v]; var p = (P[v] - c) * hs + c + move - mid_; if (p.y > Ptop + .03f || p.z > .06f) continue; if (w.boneIndex0 > 0) p += by[w.boneIndex0 - 1] * w.weight0; if (w.weight1 > 0 && w.boneIndex1 > 0) p += by[w.boneIndex1 - 1] * w.weight1; if (w.weight2 > 0 && w.boneIndex2 > 0) p += by[w.boneIndex2 - 1] * w.weight2; int x = Mathf.RoundToInt(p.x / Ps + Px * .5f - .5f), y = Mathf.RoundToInt((Ptop - p.y) / Ps - .5f); if (x < 0 || y < 0 || x >= Px || y >= Py) continue; int k = y * Px + x; if (-p.z > far[k]) { far[k] = -p.z; best[k] = v; } }
                var need = new float[nb]; bool any = false; for (int k = 0; k < best.Length; k++) { if (best[k] < 0) continue; int y = k / Px, x = k % Px; float o = -9; for (int a = -1; a <= 1; a++) for (int b = -1; b <= 1; b++) { int y_ = y + a, x_ = x + b; if (y_ >= 0 && x_ >= 0 && y_ < Py && x_ < Px) o = Mathf.Max(o, plates[y_ * Px + x_]); } float n = o + .008f - far[k]; if (o < -5 || n <= .001f || n > .075f) continue; /* hair that lies far beneath belongs there */ var w = W[best[k]]; any = true; for (int q = 0; q < 2; q++) { int b = (q == 0 ? w.boneIndex0 : w.boneIndex1) - 1; float m = q == 0 ? w.weight0 : w.weight1; if (b < 0 || m < .2f) continue; need[b] = Mathf.Max(need[b], n * Mathf.Min(1, m * 1.5f)); } }
                if (!any) break; for (int i = 0; i < nb; i++) if (d.top[i] || L[i].rigid) need[i] = 0; for (int n = 0; n < 2; n++) { var was = (float[])need.Clone(); for (int i = 0; i < nb; i++) { int p = L[i].par; if (p >= 0) { need[p] = Mathf.Max(need[p], was[i] * .55f); need[i] = Mathf.Max(need[i], was[p] * .70f); } } for (int j = 0; j < K.Length; j++) { var k = K[j]; need[k.a] = Mathf.Max(need[k.a], was[k.b] * .5f); need[k.b] = Mathf.Max(need[k.b], was[k.a] * .5f); } }
                for (int i = 0; i < nb; i++) { if (d.top[i] || L[i].rigid || need[i] <= 0 || at[i].z > mid_.z + .03f) continue; float n = Mathf.Min(need[i], .06f - up[i]); if (n <= 0) continue; at[i].z -= n; up[i] += n; }
            }
            lifted = up; 
        }
        Vector3 On(int bone, Vector3 p) { return f.at[bone] + f.rot[bone] * (p - f.J[bone]); }
        // further from the eye than this (metres) hair is reckoned in half as many steps: nobody sees the difference, and a crowd costs half. Whoever stands far outside the world, for a picture, is spared this
        public static float Near = 9; bool Off() { if (!Lean.On || !Cam.C) return false; float q = (f.root.position - Cam.C.transform.position).sqrMagnitude; return q > Near * Near && q < 200 * 200; }
        // a shoulder cape moves: where it is just now, that is what the locks out of a hood lie on
        float[,] cape, capeWas; bool caped; void Capes()
        {
            if (cape == null) { cape = new float[2, Rows]; capeWas = new float[2, Rows]; } const int M = Shells.Size; float top = topY - core[1].y; if (!FigureCloth.Front(f, top, cape, Rows)) { if (caped) { caped = false; for (int n = 0; n < Rows; n++) wall[4 * M + n] = new Vector4(fore[0, n] - core[1].z, fore[1, n] - core[1].z, top, 0); } return; }
            for (int q = 0; q < 2; q++) { for (int n = 1, k = -1; n < Rows; n++) { if (cape[q, n - 1] > 0) k = n - 1; if (k < 0 || cape[q, n] > 0) continue; int m = n; while (m < Rows && cape[q, m] <= 0) m++; for (int i = n; i < m; i++) cape[q, i] = m < Rows ? Mathf.Lerp(cape[q, k], cape[q, m], (i - k) / (float)(m - k)) : cape[q, i - 1] - .010f; n = m - 1; } /* rows without a corner of the cape lie between their neighbours */ for (int n = 0; n < Rows; n++) { float a = cape[q, n] > 0 ? cape[q, n] + .005f : 0; capeWas[q, n] = caped ? Mathf.Max(a, Mathf.Lerp(capeWas[q, n], a, .3f)) : a; } } caped = true;
            for (int n = 0; n < Rows; n++) wall[4 * M + n] = new Vector4(Mathf.Max(fore[0, n] - core[1].z, capeWas[0, n]), Mathf.Max(fore[1, n] - core[1].z, capeWas[1, n]), top, 1);
        }
        // KIT-HAIR: far off the hair does not swing: every lock lies as it rests, seen from the head. So there the locks hang on the head itself, and only the head is moved, not a hundred locks one by one. They stand in the same places
        bool laid, right; bool Lies()
        {
            if (!PeopleFar.One || !f.plain || f.wear != worn && (f.wear == null || f.wear.skin.sharedMesh)) { if (laid) { laid = false; for (int i = 0; i < d.nb; i++) bones[i + 1].SetParent(f.root, false); } return false; }
            if (!laid || !right) { for (int i = 0; i < d.nb; i++) { if (!laid) bones[i + 1].SetParent(bones[0], false); bones[i + 1].SetLocalPositionAndRotation(L[i].rest - f.J[f.Head], L[i].turn); } laid = right = true; } bones[0].SetLocalPositionAndRotation(f.at[f.Head], f.rot[f.Head]); fresh = true; return true;
        }
        public void Swing(float dt, float clock)
        {
            Fetch(); if (dt <= 0 && Lies()) return; if (laid) Lies(); /* the head carries them no longer */
            if (home != null && worn != null) Capes();
            var r = f.rot[f.Head]; var t = f.at[f.Head] - r * f.J[f.Head]; if (!(r.x * r.x + r.y * r.y + r.z * r.z + r.w * r.w > .5f) || !(t.sqrMagnitude < 1e4f)) { fresh = true; return; } /* nobody has set the bones yet */ bool begin = fresh || dt > .25f || !((t - t0).sqrMagnitude < 4); /* nobody's head moves two metres in one picture: it was set down somewhere else, or something before it went wrong */ if (f.wear != worn && (f.wear == null || f.wear.skin.sharedMesh)) Walls(); for (int i = 0; i < col.Length; i++) { var q = C[i]; q.a1 = On(col[i].bone, col[i].a); q.b1 = On(col[i].bone, col[i].b); q.ra = col[i].ra; q.rb = col[i].rb; if (begin) { q.a0 = q.a1; q.b0 = q.b1; } C[i] = q; } for (int i = 0; i < 4; i++) { var q = S[i]; q.c1 = On(part[i], core[i]); q.q1 = f.rot[part[i]]; if (begin) { q.c0 = q.c1; q.q0 = q.q1; } S[i] = q; }
            bool later = f.later; if (!later) { Quiet(); Carried(); } if (begin) { if (!later) for (int i = 0; i < d.nb; i++) { X[i] = r * L[i].rest + t; R[i] = r * L[i].turn; V[i] = Vector3.zero; } fresh = false; r0 = r; t0 = t; }
            dt = Mathf.Min(dt, .10f); int n = dt > 0 ? Mathf.Max(1, Mathf.CeilToInt(dt * (Off() ? 60 : 120) - .01f)) : 0; if (n > 0) { /* a leap in an attack throws the head about far faster than any run: then the hair keeps together and does not roll itself up */ wild = begin ? 0 : Mathf.Max(wild - dt * 2.5f, Mathf.Clamp01(((r * mid + t - r0 * mid - t0).magnitude / dt - 8.5f) / 5)); } var work = new Swinging { arm = d.layered && home == null ? .02f : .010f, room = d.layered && home == null ? .010f : 0, wild = wild, steps = n, H = n > 0 ? dt / n : 0, clock = clock, wind = Wind, damp = d.damp, r0 = r0, t0 = t0, r1 = r, t1 = t, was = r0, wasT = t0, reach = reach, mid = mid, brim = brim, brimR = brimR, L = L, K = K, C = C, S = S, wall = wall, clear = clear, X = X, V = V, T = T, R = R };
            // KIT-CORES: the hero is worked out here and now, everybody else on another core; the end of the picture fetches it (FetchAll, with the cloth)
            if (later) { bones[0].SetLocalPositionAndRotation(f.at[f.Head], r); Lean.GiveH.Begin(); run = new HairWork { w = work, begin = begin, carries = carries, swings = n > 0, q = cq, o = co, r = r, t = t }.Schedule(Reads); Reads = default(JobHandle); round = d.layered && home == null; if (round) run = Round(r, t).Schedule(run); /* long layered hair is shown rounded, for the others too */ Lean.GiveH.End(); running = true; swung = n > 0; carries = false; if (n > 0) { r0 = r; t0 = t; } open.Add(this); return; }
            if (n > 0) { work.Run(); r0 = r; t0 = t; Turned(); }
            round = d.layered && home == null; if (round) Round(r, t).Run(); var x_ = Shown; var r_ = Faced; bones[0].SetLocalPositionAndRotation(f.at[f.Head], r); for (int i = 0; i < d.nb; i++) bones[i + 1].SetLocalPositionAndRotation(x_[i], r_[i]);
        }
        // ---- KIT-CORES: the work on another core ----
        /// who still notes where the locks are (PeopleCloth.cs, LocksWork)
        public JobHandle Reads;
        JobHandle run; bool running, swung, carries; Quaternion cq; Vector3 co; static readonly List<FigureHair> open = new List<FigureHair>();
        /// what has to be done before anybody reads where the locks are: the cloth that lies under them
        public JobHandle Run { get { return running ? run : default(JobHandle); } } public NativeArray<Vector3> Places { get { return Shown; } } public NativeArray<Quaternion> Turns { get { return Faced; } } public int[] Whose { get { return whose; } } public Vector3[] Where { get { return spot; } }
        // the walls and bars are where they are now: that is where they were, the next time
        void Turned() { for (int i = 0; i < col.Length; i++) { var q = C[i]; q.a0 = q.a1; q.b0 = q.b1; C[i] = q; } for (int i = 0; i < 4; i++) { var q = S[i]; q.c0 = q.c1; q.q0 = q.q1; S[i] = q; } }
        void Fetch(bool show = true) { if (!running) return; running = false; Lean.WaitH.Begin(); run.Complete(); Lean.WaitH.End(); if (swung) Turned(); if (!show) return; Lean.Hang.Begin(); int nb = d.nb; if (px.Length < nb) { px = new Vector3[nb + 40]; pr = new Quaternion[nb + 40]; } NativeArray<Vector3>.Copy(Shown, 0, px, 0, nb); NativeArray<Quaternion>.Copy(Faced, 0, pr, 0, nb); /* KIT-CORES: read in one go, not one by one */ for (int i = 0; i < nb; i++) bones[i + 1].SetLocalPositionAndRotation(px[i], pr[i]); Lean.Hang.End(); }
        static Vector3[] px = new Vector3[0]; static Quaternion[] pr = new Quaternion[0];
        /// the end of a picture (FigureWear.FinishAll)
        public static void FetchAll() { if (open.Count == 0) return; Lean.Hair.Begin(); foreach (var h in open) h.Fetch(); open.Clear(); Lean.Hair.End(); }
        // nobody else may be reading the places while they are written here
        void Quiet() { Reads.Complete(); if (f.wear != null) f.wear.Wait(); }
        void Carried() { if (!carries) return; carries = false; for (int i = 0; i < d.nb; i++) { X[i] = cq * X[i] + co; V[i] = cq * V[i]; R[i] = cq * R[i]; } }
        // the hair keeps its own place in the world while the body moves on. q and o: how the old space of the body lies in the new one
        public void Carry(Quaternion q, Vector3 o)
        {
            if (fresh) { carries = false; return; } Fetch();
            // whoever turns round in a moment takes the hair along: left behind in the world it would lie before the chest afterwards
            float yaw = 2 * Mathf.Atan2(q.y, q.w) * Mathf.Rad2Deg; if (yaw > 180) yaw -= 360; else if (yaw < -180) yaw += 360; if (Mathf.Abs(yaw) > 10) { Vector3 h = r0 * f.J[f.Head] + t0, to = q * h + o; q = Quaternion.Euler(0, Mathf.Clamp(yaw, -10, 10) - yaw, 0) * q; o = to - q * h; }
            if (carries) { co = q * co + o; cq = q * cq; } else { cq = q; co = o; carries = true; } if (!f.later) { Quiet(); Carried(); if (round) for (int i = 0; i < d.nb; i++) { Y[i] = q * Y[i] + o; Q[i] = q * Q[i]; } } t0 = q * t0 + o; r0 = q * r0; for (int i = 0; i < col.Length; i++) { var c = C[i]; c.a0 = q * c.a0 + o; c.b0 = q * c.b0 + o; C[i] = c; } for (int i = 0; i < 4; i++) { var c = S[i]; c.c0 = q * c.c0 + o; c.q0 = q * c.q0; S[i] = c; }
        }
        NativeArray<Vector3> Shown { get { return round ? Y : X; } } NativeArray<Quaternion> Faced { get { return round ? Q : R; } }
        // long loose hair that is lifted off a shoulder would break there as over the edge of a table: what every piece has moved from where it rests is shared out along the strand, and the bend runs round. It is only shown so, nothing is reckoned with it, and at rest it changes nothing
        Rounding Round(Quaternion r, Vector3 t) { return new Rounding { L = L, X = X, R = R, Y = Y, Q = Q, a = r, at = t, back = f.J[f.Head].z + .02f }; }
        [BurstCompile(FloatMode = FloatMode.Fast, DisableSafetyChecks = true)]
        struct Rounding : IJob
        {
            [ReadOnly] public NativeArray<Strand> L; [ReadOnly] public NativeArray<Vector3> X; [ReadOnly] public NativeArray<Quaternion> R; public NativeArray<Vector3> Y; public NativeArray<Quaternion> Q; public Quaternion a; public Vector3 at; public float back;
            public void Execute()
            {
                int nb = X.Length; for (int i = 0; i < nb; i++) Y[i] = X[i] - (a * L[i].rest + at);
                for (int turn = 0; turn < 8; turn++) { var was = new Vector3(0, 0, 0); for (int i = 0; i < nb; i++) { var q = L[i]; if (q.par < 0) was = new Vector3(0, 0, 0); var y = Y[i]; if (i + 1 < nb && L[i + 1].par == i && q.rest.z < back) Y[i] = (was + Y[i + 1]) * .25f + y * .5f; was = y; } }
                for (int i = 0; i < nb; i++)
                {
                    var q = L[i]; int p = q.par; Y[i] += a * q.rest + at; var o = p < 0 ? a * q.start + at : X[p] + R[p] * q.off; Vector3 v = X[i] - o, u = Y[i] - (p < 0 ? o : o + Y[p] - X[p]); float m = v.magnitude * u.magnitude; if (!(m > 1e-10f)) { Q[i] = R[i]; continue; }
                    var c = Vector3.Cross(v, u) / m; float w = 1 + Vector3.Dot(v, u) / m; if (w < .02f) { Q[i] = R[i]; continue; } float l = 1 / Mathf.Sqrt(c.x * c.x + c.y * c.y + c.z * c.z + w * w); Q[i] = new Quaternion(c.x * l, c.y * l, c.z * l, w * l) * R[i];
                }
            }
        }
        public Vector3 End(int i) { return Shown[i]; }
        /// whether it falls down behind over what is worn on the shoulders
        public bool Long { get { int k = f.look.female ? 0 : 1; if (d.falls[k] == 0) { int n = 0; float y = f.body.J[f.body.Bone("LeftUpperArm")].y - .01f; foreach (var p in d.P[k]) if (p.z < -.02f && p.y < y) n++; d.falls[k] = n > 60 ? 1 : -1; } return d.falls[k] > 0; } }
        // for what lies on it behind the head (PeopleHelm.cs): the outermost corners of the hair there, one for every 1.6 cm, where they are now. Says how many
        int[] outer; Vector3[] outP; BoneWeight[] outW; public int Surface(ref Vector3[] o)
        {
            if (running) run.Complete();
            if (outer == null) { var P = under != null ? under.P : d.P[f.look.female ? 0 : 1]; var W = under != null ? under.W : d.W; var fit = mesh.bindposes[0]; var best = new Dictionary<int, int>(); var q = new Vector3[d.n]; for (int i = 0; i < d.n; i++) { q[i] = fit.MultiplyPoint3x4(P[i]); if (q[i].z > -.05f || Mathf.Abs(q[i].x) > .13f || q[i].y > .20f || q[i].y < -.20f) continue; int c = Mathf.FloorToInt(q[i].x / .016f) * 100 + Mathf.FloorToInt(q[i].y / .016f), b; if (!best.TryGetValue(c, out b) || q[i].z < q[b].z) best[c] = i; } outer = new List<int>(best.Values).ToArray(); outP = Array.ConvertAll(outer, i => P[i]); outW = Array.ConvertAll(outer, i => W[i]); bind = mesh.bindposes; }
            if (o.Length < outer.Length) o = new Vector3[outer.Length]; var r = f.rot[f.Head]; var t = f.at[f.Head]; for (int i = 0; i < outer.Length; i++) { var w = outW[i]; o[i] = Go(w.boneIndex0, outP[i], r, t) * w.weight0 + (w.weight1 > 0 ? Go(w.boneIndex1, outP[i], r, t) * w.weight1 : Vector3.zero) + (w.weight2 > 0 ? Go(w.boneIndex2, outP[i], r, t) * w.weight2 : Vector3.zero) + (w.weight3 > 0 ? Go(w.boneIndex3, outP[i], r, t) * w.weight3 : Vector3.zero); } return outer.Length;
        }
        // for shoulder capes and cloaks (PeopleCloth.cs): how far out behind the chest the outer side of the hair lies, in cells of 2 cm seen from behind. -9: no hair there. c and q: where the chest is. Says no when none hangs so low
        public const int Vx = 30, Vy = 32; public const float Vs = .02f, Vtop = .16f; NativeArray<Vector4> veilP; NativeArray<int> veilB; bool noVeil;
        bool Layered { get { return under == null && d.layered; } }
        public bool Veil(NativeArray<float> o, Vector3 c, Quaternion q, ref JobHandle work) /* work: when it is done. The hair itself may still be under way on another core, so this waits for it there */
        {
            if (noVeil) return false; if (!veilP.IsCreated)
            {
                // hair of many locks: its outer face, without the loose strands that fly about before it. A cape goes in beneath that, not only beneath a single strand
                bool layers = Layered; var N_ = under != null ? null : d.N[f.look.female ? 0 : 1];
                // else the outer side of the resting hair, one corner for every 1.8 cm, each with its two strongest bones and where it sits seen from those: that never changes
                var P = under != null ? under.P : d.P[f.look.female ? 0 : 1]; var W = under != null ? under.W : d.W; var B = mesh.bindposes; var best = new Dictionary<int, int>(); var u = new Vector3[d.n]; for (int i = 0; i < d.n; i++) { u[i] = B[0].MultiplyPoint3x4(P[i]); if (u[i].z > .02f || u[i].y > .02f || W[i].weight0 < .2f || under != null && W[i].boneIndex0 == 0 && u[i].y < -.12f) continue; int k = (Mathf.FloorToInt(u[i].x / .016f) + 200) * 1000 + Mathf.FloorToInt(u[i].y / .018f), b; if (layers && (B[0].MultiplyVector(N_[i]).z > -.35f || W[i].boneIndex0 > 0 && d.loose[W[i].boneIndex0 - 1])) continue; if (!best.TryGetValue(k, out b) || u[i].z < u[b].z) best[k] = i; } if (layers) { /* where locks lie one over the other: the lower one, if it is no more than a finger's breadth further in */ var low = new Dictionary<int, int>(best); for (int i = 0; i < d.n; i++) { if (u[i].z > .02f || u[i].y > .02f || W[i].weight0 < .2f || B[0].MultiplyVector(N_[i]).z > -.35f || W[i].boneIndex0 > 0 && d.loose[W[i].boneIndex0 - 1]) continue; int k = (Mathf.FloorToInt(u[i].x / .016f) + 200) * 1000 + Mathf.FloorToInt(u[i].y / .018f); if (u[i].z > u[low[k]].z && u[i].z < u[best[k]].z + .020f) low[k] = i; } best = low; }
                if (best.Count < 60) { noVeil = true; return false; } veilP = new NativeArray<Vector4>(best.Count * 2, Allocator.Persistent); veilB = new NativeArray<int>(best.Count * 2, Allocator.Persistent); int n = 0; foreach (int i in best.Values) { var w = W[i]; float all = w.weight0 + w.weight1; Vector3 a = B[w.boneIndex0].MultiplyPoint3x4(P[i]), b = B[w.boneIndex1].MultiplyPoint3x4(P[i]); veilP[n] = new Vector4(a.x, a.y, a.z, w.weight0 / all); veilB[n++] = w.boneIndex0 - 1; veilP[n] = new Vector4(b.x, b.y, b.z, w.weight1 / all); veilB[n++] = w.boneIndex1 - 1; }
            }
            work = new Veiling { P = veilP, B = veilB, X = Shown, R = Faced, at = f.at[f.Head], turn = f.rot[f.Head], c = c, back = Quaternion.Inverse(q), o = o }.Schedule(JobHandle.CombineDependencies(Run, Reads)); Reads = work; return true;
        }
        [BurstCompile(FloatMode = FloatMode.Fast, DisableSafetyChecks = true)]
        struct Veiling : IJob
        {
            [ReadOnly] public NativeArray<Vector4> P; [ReadOnly] public NativeArray<int> B; [ReadOnly] public NativeArray<Vector3> X; [ReadOnly] public NativeArray<Quaternion> R; public Vector3 at, c; public Quaternion turn, back; public NativeArray<float> o;
            public void Execute()
            {
                for (int i = 0; i < o.Length; i++) o[i] = -9; for (int i = 0; i < P.Length; i += 2)
                {
                    var p = new Vector3(0, 0, 0); for (int k = i; k < i + 2; k++) { var v = P[k]; if (v.w <= 0) continue; int b = B[k]; var l = new Vector3(v.x, v.y, v.z); p += (b < 0 ? turn * l + at : R[b] * l + X[b]) * v.w; } p = back * (p - c); if (p.z > .02f || p.y > Vtop) continue; int x = (int)(p.x / Vs + Vx * .5f), y = (int)((Vtop - p.y) / Vs); if (x < 0 || y < 0 || x >= Vx || y >= Vy) continue; int at_ = y * Vx + x; if (-p.z > o[at_]) o[at_] = -p.z;
                }
                // small gaps between the corners of one lock are hair too. What is filled in is marked by 20 more until the end
                for (int y = 1; y < Vy - 1; y++) for (int x = 1; x < Vx - 1; x++) { int k = y * Vx + x; if (o[k] > -5) continue; float s = 0; int n = 0; for (int a = -Vx; a <= Vx; a += Vx) for (int b = -1; b < 2; b++) { float v = o[k + a + b]; if (v > -5 && v < 5) { s += v; n++; } } if (n >= 3) o[k] = s / n + 20; } for (int i = 0; i < o.Length; i++) if (o[i] > 5) o[i] -= 20;
            }
        }
        void Unveil() { noVeil = false; if (veilP.IsCreated) { run.Complete(); Reads.Complete(); veilP.Dispose(); veilB.Dispose(); } }
        Matrix4x4[] bind; Vector3 Go(int b, Vector3 p, Quaternion r, Vector3 t) { p = bind[b].MultiplyPoint3x4(p); return b == 0 ? r * p + t : Faced[b - 1] * p + Shown[b - 1]; }
        // for what hangs beneath it from the back of the neck (PeopleCloth.cs): of every piece behind the head its end, its middle and its two edges. A lock can be a hand wide with its bone in the middle
        int[] whose; Vector3[] spot; float[] deep_; public float[] Spots { get { if (whose == null) Spread(); return deep_; } } public Vector3 Spot(int i) { return Shown[whose[i]] + Faced[whose[i]] * spot[i]; }
        void Spread()
        {
            var P = under != null && under.P != null ? under.P : d.P[f.look.female ? 0 : 1]; var W = under != null && under.W != null ? under.W : d.W; var fit = mesh.bindposes; var far = new Vector3[d.nb]; var other = new Vector3[d.nb]; var seen = new bool[d.nb];
            for (int turn = 0; turn < 2; turn++) for (int v = 0; v < d.n; v++) { int i = W[v].boneIndex0 - 1; if (i < 0 || W[v].weight0 < .45f) continue; seen[i] = true; var o = fit[i + 1].MultiplyPoint3x4(P[v]); if (turn == 0) { var w = o - L[i].lie * Vector3.Dot(o, L[i].lie); if (w.sqrMagnitude > (far[i] - L[i].lie * Vector3.Dot(far[i], L[i].lie)).sqrMagnitude) far[i] = o; } else if (Vector3.Dot(o, far[i]) < Vector3.Dot(other[i], far[i])) other[i] = o; }
            var a = new List<int>(); var b = new List<Vector3>(); for (int i = 0; i < d.nb; i++) { if (L[i].end.z > f.J[f.Head].z + .02f || L[i].rigid) continue; a.Add(i); b.Add(Vector3.zero); if (!d.top[i]) { a.Add(i); b.Add(L[i].lie * (-.5f * L[i].len)); } if (!seen[i]) continue; if (far[i].sqrMagnitude > .0004f) { a.Add(i); b.Add(far[i] * .85f); } if (other[i].sqrMagnitude > .0004f) { a.Add(i); b.Add(other[i] * .85f); } }
            spot = b.ToArray(); deep_ = new float[a.Count]; for (int i = 0; i < a.Count; i++) deep_[i] = L[a[i]].thick; whose = a.ToArray();
        }
        public void Destroy() { foreach (var b in bones) f.Unbone(b); UnityEngine.Object.Destroy(g); UnityEngine.Object.Destroy(mesh); UnityEngine.Object.Destroy(mat); Free(); painted = null; Hand.Back(ref paint); /* KIT-POOL */ }
        public void Free() { Fetch(false); Reads.Complete(); FigureWear.WaitAll(); /* KIT-CORES: nobody reads or writes it any more */ Unveil(); if (L.IsCreated) { L.Dispose(); K.Dispose(); X.Dispose(); V.Dispose(); T.Dispose(); R.Dispose(); if (Y.IsCreated) { Y.Dispose(); Q.Dispose(); } } if (C.IsCreated) { C.Dispose(); S.Dispose(); wall.Dispose(); clear.Dispose(); } }
    }
}
