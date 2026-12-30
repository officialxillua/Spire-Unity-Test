// The recorded attacks. Every blow of every class is a piece of recorded motion, stretched so that the picture that strikes falls on the moment at which the game counts the hit (Resources/SpirePeople/fights).
// On top come the feet that stay where they stand, the push of the hips, both hands on a long weapon, the open book of the Warlock, and a top speed for every joint, so that nothing snaps.
// Ported line by line from the viewer (anim.js). It counts like the viewer does, with the left at +x; only the result is mirrored for Unity (Lay).
using System;
using System.Collections.Generic;
using UnityEngine;

namespace SpireTest
{
    // three rows of three
    public struct M3
    {
        public float a, b, c, d, e, f, g, h, i;
        public M3(float a, float b, float c, float d, float e, float f, float g, float h, float i) { this.a = a; this.b = b; this.c = c; this.d = d; this.e = e; this.f = f; this.g = g; this.h = h; this.i = i; }
        public static readonly M3 One = new M3(1, 0, 0, 0, 1, 0, 0, 0, 1);
        public static M3 operator *(M3 p, M3 q) { return new M3(p.a * q.a + p.b * q.d + p.c * q.g, p.a * q.b + p.b * q.e + p.c * q.h, p.a * q.c + p.b * q.f + p.c * q.i, p.d * q.a + p.e * q.d + p.f * q.g, p.d * q.b + p.e * q.e + p.f * q.h, p.d * q.c + p.e * q.f + p.f * q.i, p.g * q.a + p.h * q.d + p.i * q.g, p.g * q.b + p.h * q.e + p.i * q.h, p.g * q.c + p.h * q.f + p.i * q.i); }
        public static Vector3 operator *(M3 m, Vector3 v) { return new Vector3(m.a * v.x + m.b * v.y + m.c * v.z, m.d * v.x + m.e * v.y + m.f * v.z, m.g * v.x + m.h * v.y + m.i * v.z); }
        public M3 T { get { return new M3(a, d, g, b, e, h, c, f, i); } }
        public static M3 X(float t) { float c = Mathf.Cos(t), s = Mathf.Sin(t); return new M3(1, 0, 0, 0, c, -s, 0, s, c); } public static M3 Y(float t) { float c = Mathf.Cos(t), s = Mathf.Sin(t); return new M3(c, 0, s, 0, 1, 0, -s, 0, c); } public static M3 Z(float t) { float c = Mathf.Cos(t), s = Mathf.Sin(t); return new M3(c, -s, 0, s, c, 0, 0, 0, 1); }
        public static M3 Of(float x, float y, float z, float w) { return new M3(1 - 2 * (y * y + z * z), 2 * (x * y - z * w), 2 * (x * z + y * w), 2 * (x * y + z * w), 1 - 2 * (x * x + z * z), 2 * (y * z - x * w), 2 * (x * z - y * w), 2 * (y * z + x * w), 1 - 2 * (x * x + y * y)); }
        public static M3 Cols(Vector3 x, Vector3 y, Vector3 z) { return new M3(x.x, y.x, z.x, x.y, y.y, z.y, x.z, y.z, z.z); }
        // straight again: every column of length one and at right angles
        public M3 Square() { var x = Fighter.Nrm(new Vector3(a, d, g)); var y = new Vector3(b, e, h); y = Fighter.Nrm(y - x * Vector3.Dot(x, y)); return Cols(x, y, Vector3.Cross(x, y)); }
        public static M3 Mix(M3 p, M3 q, float u) { return new M3(p.a + (q.a - p.a) * u, p.b + (q.b - p.b) * u, p.c + (q.c - p.c) * u, p.d + (q.d - p.d) * u, p.e + (q.e - p.e) * u, p.f + (q.f - p.f) * u, p.g + (q.g - p.g) * u, p.h + (q.h - p.h) * u, p.i + (q.i - p.i) * u).Square(); }
        public float Angle { get { return Mathf.Acos(Mathf.Clamp((a + e + i - 1) / 2, -1, 1)); } }
        public static M3 About(Vector3 k, float t) { float c = Mathf.Cos(t), s = Mathf.Sin(t), u = 1 - c, x = k.x, y = k.y, z = k.z; return new M3(u * x * x + c, u * x * y - s * z, u * x * z + s * y, u * x * y + s * z, u * y * y + c, u * y * z - s * x, u * x * z - s * y, u * y * z + s * x, u * z * z + c); }
        // the least turning that brings one direction onto another
        public static M3 Turn(Vector3 p, Vector3 q) { p = Fighter.Nrm(p); q = Fighter.Nrm(q); var c = Vector3.Cross(p, q); float d = Vector3.Dot(p, q), k = 1 / (1 + Mathf.Max(d, -.999f)); return new M3(c.x * c.x * k + d, c.x * c.y * k - c.z, c.x * c.z * k + c.y, c.y * c.x * k + c.z, c.y * c.y * k + d, c.y * c.z * k - c.x, c.z * c.x * k - c.y, c.z * c.y * k + c.x, c.z * c.z * k + d); }
        public Quaternion Q { get { float t = a + e + i; Quaternion q; if (t > 0) { float s = Mathf.Sqrt(t + 1) * 2; q = new Quaternion((h - f) / s, (c - g) / s, (d - b) / s, s / 4); } else if (a > e && a > i) { float s = Mathf.Sqrt(1 + a - e - i) * 2; q = new Quaternion(s / 4, (b + d) / s, (c + g) / s, (h - f) / s); } else if (e > i) { float s = Mathf.Sqrt(1 + e - a - i) * 2; q = new Quaternion((b + d) / s, s / 4, (f + h) / s, (c - g) / s); } else { float s = Mathf.Sqrt(1 + i - a - e) * 2; q = new Quaternion((c + g) / s, (f + h) / s, s / 4, (d - b) / s); } return q; } }
    }

    // the clips and the table of moves
    public static class Blows
    {
        public class Clip { public string name; public int n, off, first; public bool loop; public float[] rise; public byte[] left, right; }
        public class Part { public Clip c; public float t0, t1; float[] x, y, m; public float At(float t) { int i = 0, n = x.Length; while (i < n - 2 && t > x[i + 1]) i++; float h = x[i + 1] - x[i], u = Mathf.Clamp01((t - x[i]) / h), a = u * u * (3 - 2 * u), b = u * (1 - u) * (1 - u) * h * m[i], c = -u * u * (1 - u) * h * m[i + 1]; return y[i] * (1 - a) + y[i + 1] * a + b + c; }
            public void Fit(List<Vector2> K) { int n = K.Count; x = new float[n]; y = new float[n]; m = new float[n]; var h = new float[n]; var d = new float[n]; for (int i = 0; i < n; i++) { x[i] = K[i].x; y[i] = K[i].y; } for (int i = 0; i < n - 1; i++) { h[i] = x[i + 1] - x[i]; d[i] = (y[i + 1] - y[i]) / h[i]; } m[0] = d[0]; m[n - 1] = d[n - 2] * .55f; for (int i = 1; i < n - 1; i++) m[i] = d[i - 1] * d[i] <= 0 ? 0 : 3 * (h[i - 1] + h[i]) / ((2 * h[i] + h[i - 1]) / d[i - 1] + (h[i] + 2 * h[i - 1]) / d[i]); } }
        public class Piece { public string clip; public float from, to; public float[] hits; }
        public class Move { public string id, how; public float d, c; public float[] H, mv; public Piece[] s; public Part[] parts; public Manner manner; public bool up, jump, mirror, lean, guard, free, thrown, stands; public int low; }
        public class Class { public string id, ready; public float two, readyAt; public Move stand; public Dictionary<string, Move> moves = new Dictionary<string, Move>(); }
        public class Manner { public float bow, sd, lo, bn, tw, ws, st, aim, pit; } /* pit (Warlock): how far up, + , or down the eyes look while the spell is cast. st: how much wider the feet stand, the left one before, the right one behind. aim (Warlock): the whole recording is turned by this much, + to the left, so that the casting hand points at the target when the spell leaves it */
        static readonly Dictionary<string, Manner> Manners = new Dictionary<string, Manner> { { "a1", new Manner { st = .17f } }, { "a2", new Manner { lo = .05f, sd = .08f, st = .15f } }, { "ak0", new Manner { bn = -.26f, ws = .11f, lo = .05f, st = .10f } }, { "aT5", new Manner { bow = 1.25f, sd = .16f, lo = .05f, st = .15f } }, { "aT7", new Manner { lo = .14f, bn = .06f, st = .20f } }, { "ak1", new Manner { lo = .12f, tw = -.22f, bn = -.06f } }, { "aT9", new Manner { bn = -.24f, lo = .06f } }, { "a3", new Manner { lo = .10f, tw = -.12f } }, { "h3", new Manner { lo = .14f, bn = .24f } }, { "hT4", new Manner { bn = -.10f } }, { "sT6", new Manner { bn = -.12f } }, { "gT8", new Manner { lo = .12f, bn = .14f } }, { "dr0_8", new Manner { lo = .16f, bn = .18f } }, { "dr0_9", new Manner { lo = .14f, bn = .12f } }, { "sT9", new Manner { bn = -.18f } }, { "cl0_8", new Manner { sd = .10f, bn = -.08f } }, { "gk0", new Manner { lo = .08f, bn = -.10f } }, { "iT5", new Manner { lo = .12f } }, { "aT8", new Manner { lo = .16f, bn = .12f } }, { "sk1", new Manner { lo = .10f } }, { "dT5", new Manner { bn = -.16f } }, { "sT8", new Manner { lo = .12f, bn = .10f } }, { "dr0_5", new Manner { ws = .12f, bn = -.08f } }, { "dT9", new Manner { ws = .14f, bn = -.10f } }, { "hT5", new Manner { ws = .10f } }, { "cl0_7", new Manner { ws = .08f } }, { "iT7", new Manner { lo = .10f, ws = .10f } }, { "wT8", new Manner { ws = .10f } }, { "wT3", new Manner { ws = .10f, lo = .05f } }, { "bT7", new Manner { bn = -.14f } },
            // the Warlock: every spell carries itself in its own way
            { "x1", new Manner { aim = -.22f, bn = -.04f, st = -.11f } }, { "x2", new Manner { aim = -.10f, st = .13f, lo = .06f } }, { "xA", new Manner { aim = -.28f, bn = .06f, pit = -.20f } }, { "xLA", new Manner { pit = .42f } }, { "xk0", new Manner { aim = -1.54f, lo = .04f, st = .06f } }, { "xk1", new Manner { bn = .10f, lo = .08f, pit = -.45f } }, { "xk2", new Manner { pit = .30f } }, { "xT3", new Manner { aim = -.30f, lo = .03f } }, { "xT4", new Manner { lo = .08f } }, { "xT5", new Manner { lo = .05f, bn = -.06f } }, { "xT6", new Manner { lo = .04f, bn = -.05f, pit = -.10f } }, { "xT7", new Manner { lo = .07f, st = .08f, pit = .75f } }, { "xT8", new Manner { ws = .06f, bn = -.06f } }, { "xT9", new Manner { aim = -.42f, bn = .04f, lo = .04f, pit = -.25f } } };
        public static int J, W; public static float Hip; public static short[] D; public static string[] names; public static int[] swap; static Dictionary<string, Clip> clips; static Dictionary<string, Class> classes; static bool none;
        public static void Forget() { clips = null; classes = null; D = null; none = false; }
        static void Load()
        {
            if (classes != null || none) return; Unpack u; try { u = new Unpack("fights"); } catch (System.IO.FileNotFoundException) { none = true; return; } J = u.I(); W = u.I(); int rows = u.I(), nc = u.I(); Hip = u.F(); names = new string[J]; for (int i = 0; i < J; i++) names[i] = u.S(); swap = new int[J]; for (int i = 0; i < J; i++) { string s = names[i]; swap[i] = Array.IndexOf(names, s.StartsWith("Left") ? "Right" + s.Substring(4) : s.StartsWith("Right") ? "Left" + s.Substring(5) : s); }
            clips = new Dictionary<string, Clip>(); for (int i = 0; i < nc; i++) { var c = new Clip { name = u.S(), n = u.I(), loop = u.I() != 0, off = u.I(), first = u.I() }; c.rise = new float[c.n]; for (int k = 0; k < c.n; k++) c.rise[k] = u.F(); c.left = u.Bytes(c.n); c.right = u.Bytes(c.n); clips[c.name] = c; }
            D = new short[rows * W]; for (int c = 0; c < W; c++) { var x = u.Shorts(rows); int s = 0; for (int r = 0; r < rows; r++) { s += x[r]; D[r * W + c] = (short)s; } }
            var all = new Dictionary<string, Class>(); for (int n = u.I(); n > 0; n--)
            {
                var k = new Class { id = u.S(), two = u.F(), ready = u.S(), readyAt = u.F() }; all[k.id] = k; for (int q = u.I(); q > 0; q--)
                {
                    var m = new Move { id = u.S(), d = u.F(), c = u.F() }; m.H = Row(u); m.mv = Row(u); m.how = u.S(); m.s = new Piece[u.I()]; for (int i = 0; i < m.s.Length; i++) { m.s[i] = new Piece { clip = u.S(), from = u.F(), to = u.F() }; m.s[i].hits = Row(u); } k.moves[m.id] = m; if (!Manners.TryGetValue(m.id, out m.manner)) m.manner = new Manner();
                    m.up = m.how.Contains("^"); m.jump = m.how.Contains("j"); m.mirror = m.how.Contains("m"); m.lean = m.how.Contains("l"); m.guard = m.how.Contains("g"); m.free = m.how.Contains("f"); m.thrown = m.how.Contains("t"); foreach (char c in m.how) if (c == 'd') m.low++;
                }
            }
            classes = all;
        }
        static float[] Row(Unpack u) { var a = new float[u.I()]; for (int i = 0; i < a.Length; i++) a[i] = u.F(); return a; }
        public static Class Of(string cls) { Load(); Class c; return cls != null && classes != null && classes.TryGetValue(cls, out c) ? c : null; }
        // a few moves of the game have no recording of their own and borrow one
        static readonly Dictionary<string, string> Like = new Dictionary<string, string> { { "bT5b", "bT5" }, { "nC1", "nLA" }, { "nC2", "nLA" }, { "nC3", "nLA" } };
        public static Move Find(string cls, string id) { var c = Of(cls); Move m; string o; if (c == null || id == null) return null; if (!c.moves.TryGetValue(id, out m) && !(Like.TryGetValue(id, out o) && c.moves.TryGetValue(o, out m))) return null; if (m.parts == null) Plan(m); return m; }
        // how a class stands between two blows: one picture of a recording, held and breathing
        public static Move Ready(string cls) { var c = Of(cls); if (c == null) return null; if (c.stand == null) { var p = new Part { c = clips[c.ready], t0 = 0, t1 = 1e6f }; p.Fit(new List<Vector2> { new Vector2(0, c.readyAt), new Vector2(1e6f, c.readyAt) }); c.stand = new Move { id = "ready", how = "", d = 1e6f, c = 1e6f, H = new[] { -9f }, mv = new float[0], parts = new[] { p }, manner = new Manner(), stands = true }; } return c.stand; }
        public static Clip Get(string name) { return clips[name]; }
        // Pieces of recorded motion, stretched so that the frame that strikes falls on the moment the game counts the hit
        static void Plan(Move m)
        {
            int N = 0; foreach (var s in m.s) N += s.hits.Length; var H = m.H; var T = new float[N]; for (int i = 0; i < N; i++) { if (H.Length == N) { T[i] = H[i]; continue; } float x = N > 1 ? (float)i * (H.Length - 1) / (N - 1) : 0; int k = Mathf.Min(H.Length - 1, Mathf.FloorToInt(x)); T[i] = Mathf.Lerp(H[k], H[Mathf.Min(H.Length - 1, k + 1)], x - k); }
            var L = new Part[m.s.Length]; int q = 0; float t0 = 0; for (int i = 0; i < L.Length; i++)
            {
                var s = m.s[i]; var h = s.hits; int nh = h.Length, q0 = q; q += nh; float t1; if (i == L.Length - 1) t1 = m.d; else if (nh > 0) { float z = T[q0 + nh - 1]; t1 = z + (T[q] - z) * .40f; } else t1 = t0 + (T[q] - t0) * .55f; float f0 = s.from, f1 = s.to; var K = new List<Vector2>();
                if (nh > 0)
                {
                    float a = Mathf.Max(T[q0] - t0, .02f), z = Mathf.Max(t1 - T[q0 + nh - 1], .02f); f0 = Mathf.Max(f0, h[0] - a * 30 * 2.6f); f1 = Mathf.Min(f1, h[nh - 1] + z * 30 * 1.9f); K.Add(new Vector2(t0, f0));
                    for (int k = 0; k < nh; k++) { float f = h[k]; var p = K[K.Count - 1]; float t = Mathf.Max(T[q0 + k], p.x + .015f), D = t - p.x, df = f - p.y; if (D > .09f && df > 2) { float e = Mathf.Clamp01((78 - df / D) / 45); K.Add(new Vector2(p.x + D * .58f, p.y + df * (.58f - .20f * e))); } K.Add(new Vector2(t, f)); if (k == nh - 1 && t1 - t > .16f) K.Add(new Vector2(t + .05f, f + Mathf.Min(1.2f, (f1 - f) * .12f))); }
                    K.Add(new Vector2(Mathf.Max(t1, K[K.Count - 1].x + .03f), f1));
                }
                else { K.Add(new Vector2(t0, f0)); K.Add(new Vector2(t1, f1)); }
                L[i] = new Part { c = clips[s.clip], t0 = t0, t1 = t1 }; L[i].Fit(K); t0 = t1;
            }
            m.H = T.Length > 0 ? T : new[] { m.d * .5f }; m.parts = L;
        }
        // the way over the ground at a moment: to the side, forward, and how far turned
        public static Vector3 Way(Clip c, float t, bool mir) { t = Mathf.Clamp(t - c.first, 0, c.n - 1); int a = Mathf.Min(c.n - 2, (int)t), p = (c.off + a) * W + J * 4 + 3, q = p + W; float u = t - a; var r = new Vector3(Mathf.Lerp(D[p], D[q], u) / 3000, Mathf.Lerp(D[p + 1], D[q + 1], u) / 3000, Mathf.Lerp(D[p + 2], D[q + 2], u) / 8000); if (mir) { r.x = -r.x; r.z = -r.z; } return r; }
    }

    // one body that strikes: Begin a move, then Step once a picture. The result lies in at and rot, in the measure of the body, seen from Rig's root
    public class Fighter
    {
        struct G3 { public M3 r; public Vector3 t, q; }
        class Pose { public float[] q = new float[Blows.J * 4]; public Vector3 h; public float g, cl, cr; }
        readonly Figure f; readonly int n; readonly G3[] G; readonly Vector3[] J; readonly int[] up, mi; readonly string[] N; readonly Dictionary<string, int> ix = new Dictionary<string, int>(); Blows.Class cls; Blows.Move m;
        Pose P, tmp, tmp2, guardP; float[] oldQ, dq; Vector3 oldH, dh; bool old, fresh; float du, fade = .26f;
        public bool On; public float T; int i; Blows.Clip clip; float frame, rec, ye, wr, yaw, dir, end, clock, since = 9; bool wrOn, skid, air, slow; Vector3 r; public float Lift; public bool Thrown; public string Doing { get { return On ? m.id : null; } } /* for the open book: whether a blow is struck, when it hits and how long it lasts */ public bool Strikes { get { return On && !m.stands; } } public bool Stands { get { return On && m.stands; } } public float Hit { get { return On ? m.H[0] : 0; } } public float Long { get { return On ? m.d : 0; } }
        float sTw, sBn, sSd, sBow, sLo; Vector4 sHip; static float Glide(ref float x, float to, float most) { return x += Cl(to - x, -most, most); }
        float a1, a2, ah, th, arm, K, z, legs, two, mlo, aloftK, wide, rise, lowS, sink, gd, oS, holdW, h, book, bookV, bookKeep, bw, bfar; float stringG; readonly Vector3?[] kneeW = new Vector3?[2], kneeN = new Vector3?[2]; Vector4 hip; bool oSOn; float[] lq; float lqT; bool lqOn; Vector2 sky, dz, airk, dip, low; readonly float[] fist = { .4f, .4f };
        readonly Vector2?[] held = new Vector2?[2]; readonly Vector2?[] pw = new Vector2?[2], fp = new Vector2?[2]; readonly Vector3[] off = new Vector3[2]; readonly Vector3?[] ft = new Vector3?[2]; readonly float[] stp = new float[2], sd = { .13f, .13f }, lf = new float[2]; readonly Vector2[] s0 = new Vector2[2]; Vector3 pos, gat;
        readonly Dictionary<char, M3> hm = new Dictionary<char, M3>(), gm = new Dictionary<char, M3>(); Vector3 kL, kR; struct Grip { public Vector3 p; public M3 A; } readonly Grip[] gr = new Grip[2], cf = new Grip[2]; Grip tg; Vector3 tf, tq, tu;
        /// where the bones are and how they are turned, and the same for what the hands and the forearms hold: 0 right hand, 1 left hand, 2 right forearm, 3 left forearm
        public readonly Vector3[] at; public readonly Quaternion[] rot; public readonly Vector3[] holdAt = new Vector3[4]; public readonly Quaternion[] hold = new Quaternion[4];

        public Fighter(Figure f)
        {
            this.f = f; Blows.Of("blade"); N = f.body.names; n = N.Length; up = f.body.up; G = new G3[n]; J = new Vector3[n]; at = new Vector3[n]; rot = new Quaternion[n]; mi = new int[n]; for (int k = 0; k < n; k++) { mi[k] = Array.IndexOf(Blows.names, N[k]); ix[N[k]] = k; } P = new Pose(); tmp = new Pose(); tmp2 = new Pose(); guardP = new Pose(); oldQ = new float[P.q.Length]; dq = new float[P.q.Length];
        }
        // the measures of this body: after the sliders have changed it
        public void Measure()
        {
            for (int k = 0; k < n; k++) { var p = f.J[k]; J[k] = new Vector3(-p.x, p.y, p.z); } Vector3 H = J[ix["LeftUpperLeg"]], A = J[ix["LeftLowerLeg"]], F = J[ix["LeftFoot"]]; a1 = (A - H).magnitude; a2 = (F - A).magnitude; ah = F.y; th = Mathf.Min(J[ix["LeftToes"]].y, .035f); arm = f.armX; K = J[0].y / Blows.Hip; z = f.size;
            for (int s = 0; s < 2; s++)
            {
                string S = s == 0 ? "Right" : "Left"; Vector3 Hd = J[ix[S + "Hand"]], M = J[ix[S + "MiddleProximal"]], fw = Nrm(M - Hd), k0 = Nrm(J[ix[S + "IndexProximal"]] - J[ix[S + "LittleProximal"]]), Z = Nrm(k0 + fw * .22f), pn = Nrm(Vector3.Cross(Z, fw)), dn = pn.y > 0 ? -pn : pn, Y = Nrm(-(fw - Z * Vector3.Dot(fw, Z))), X = Vector3.Cross(Y, Z); gr[s] = new Grip { p = Hd + (M - Hd) * .86f + dn * .030f, A = M3.Cols(X, Y, Z) }; if (s == 0) kR = k0; else kL = k0;
                Vector3 E = J[ix[S + "LowerArm"]], d = Nrm(Hd - E), y = -d, o = new Vector3(0, s == 1 ? 1 : -1, 0); if (cls != null && cls.id == "shield") o = new Vector3(0, .3f, -.95f); var x = Nrm(o - d * Vector3.Dot(o, d)); cf[s] = new Grip { p = E, A = M3.Cols(x, y, Vector3.Cross(x, y)) };
            }
            { Vector3 H2 = J[ix["LeftHand"]], M = J[ix["LeftMiddleProximal"]]; tf = Nrm(M - H2); tu = Nrm(kL - tf * Vector3.Dot(kL, tf)); tq = Vector3.Cross(tu, tf); if (tq.y > 0) tq = -tq; tg = new Grip { p = H2 + (M - H2) * .80f + tq * .043f + tu * .02f, A = M3.Cols(-tf, tq, tu) }; }
        }
        public static Vector3 Nrm(Vector3 v) { float l = Mathf.Sqrt(v.x * v.x + v.y * v.y + v.z * v.z); return l > 0 ? v / l : v; }
        static float Cl(float x, float a = 0, float b = 1) { return x < a ? a : x > b ? b : x; } static float Sm(float a, float b, float x) { float t = Cl((x - a) / (b - a)); return t * t * (3 - 2 * t); } static float Wrap(float a) { while (a > Mathf.PI) a -= Mathf.PI * 2; while (a < -Mathf.PI) a += Mathf.PI * 2; return a; } static float Ex(float x) { return Mathf.Exp(x); }
        static float Spring(ref Vector2 s, float to, float w, float ze, float dt) { int c = Mathf.CeilToInt(dt * 120); for (int k = 0; k < c; k++) { float e = dt / c; s.y += ((to - s.x) * w * w - 2 * ze * w * s.y) * e; s.x += s.y * e; } return s.x; }

        /// a move begins. yawNow: where the figure looks (Unity). Out of nothing it goes on from the pose in which the figure stands
        public void Begin(string id, Blows.Move move, float yawNow, bool whole = true)
        {
            cls = Blows.Of(id); bool chained = (On || since < .25f) && whole; m = move; Measure(); if (!chained) { yaw = -yawNow; Take(); sTw = sBn = sSd = sBow = sLo = 0; gaze = gazeUp = bout = bendX = bendY = freeW = leftW = 0; boutHex = 0; boutS = Vector2.zero; aside = Vector3.zero; sHip = Vector4.zero; aloftK = wide = rise = legs = mlo = lowS = sink = gd = holdW = 0; hip = Vector4.zero; sky = dz = airk = dip = low = Vector2.zero; lq = null; lqOn = false; two = 0; stringG = 0; kneeW[0] = kneeW[1] = null; oSOn = false; hm.Clear(); gm.Clear(); gat = Vector3.zero; for (int k = 0; k < 2; k++) { held[k] = null; pw[k] = fp[k] = null; ft[k] = null; off[k] = Vector3.zero; stp[k] = lf[k] = 0; } bookKeep = 0; }
            if (!chained) calm = stood = 0; calmWas = calm; freeId = null; Blend(); fade = chained ? .12f : Mathf.Min(.16f, Mathf.Max(.07f, m.H[0] * .7f)); slow = id == "warlock" && m.H[0] > .5f; if (slow) fade = .30f; else if (chained && id == "warlock") fade = Cl(m.H[0] * .85f, .12f, .20f); /* one spell flows into the next, and a long one is gathered without haste */ dir = -yawNow; T = 0; i = 0; var s = m.parts[0]; clip = s.c; frame = s.At(0); r = Blows.Way(clip, frame, m.mirror); ye = Wrap(yaw - dir - r.z - m.manner.aim); rec = 0; wrOn = false; On = true; end = m.d;
        }
        // the pose in which the figure was last seen, joint by joint
        Quaternion[] shown; Vector3 shownHip; public void Seen() { if (shown == null) shown = new Quaternion[n]; Array.Copy(f.rot, shown, n); shownHip = f.at[0]; }
        void Take()
        {
            var fr = shown ?? f.rot; var q = P.q; for (int k = 0; k < n; k++) { int j = mi[k]; if (j < 0) continue; var l = k == 0 ? fr[0] : Q3.Back(fr[up[k]]) * fr[k]; q[j * 4] = l.x; q[j * 4 + 1] = -l.y; q[j * 4 + 2] = -l.z; q[j * 4 + 3] = l.w; } var p = shown != null ? shownHip : f.at[0]; P.h = new Vector3(-(p.x - f.J[0].x), p.y - f.J[0].y, p.z) / K; P.g = 0;
        }
        void Blend() { fade = .26f; Array.Copy(P.q, oldQ, oldQ.Length); oldH = P.h; old = fresh = true; }
        void Sample(Blows.Clip c, float t, Pose o, bool mir)
        {
            int w = Blows.W, cn = c.n, JN = Blows.J; var D = Blows.D; t -= c.first; if (c.loop) { t %= cn - 1; if (t < 0) t += cn - 1; } else t = Cl(t, 0, cn - 1); int a = Mathf.Min(cn - 2, (int)t), p = (c.off + a) * w, q = p + w, pp = a > 0 ? p - w : c.loop ? p + (cn - 2) * w : p, qq = a + 2 < cn ? q + w : c.loop ? q - (cn - 2) * w : q; float u = t - a; var O = o.q;
            for (int j = 0; j < JN; j++) { int s = (mir ? Blows.swap[j] : j) * 4, e = j * 4; float l = 0; for (int k = 0; k < 4; k++) { float A = D[pp + s + k], B = D[p + s + k], C = D[q + s + k], E = D[qq + s + k], v = B + .5f * u * (C - A + u * (2 * A - 5 * B + 4 * C - E + u * (3 * (B - C) + E - A))); O[e + k] = v; l += v * v; } l = 1 / Mathf.Sqrt(l); for (int k = 0; k < 4; k++) O[e + k] *= l; if (mir) { O[e + 1] = -O[e + 1]; O[e + 2] = -O[e + 2]; } }
            int h = JN * 4; o.h = new Vector3(D[p + h] + (D[q + h] - D[p + h]) * u, D[p + h + 1] + (D[q + h + 1] - D[p + h + 1]) * u, D[p + h + 2] + (D[q + h + 2] - D[p + h + 2]) * u) / 8000; if (mir) o.h.x = -o.h.x; o.g = Mathf.Lerp(c.rise[a], c.rise[a + 1], u); int x = Mathf.Min(cn - 1, (int)(t + .5f)); o.cl = mir ? c.right[x] : c.left[x]; o.cr = mir ? c.left[x] : c.right[x];
        }
        static void Add(Pose o, Pose p, float w) { for (int j = 0; j < o.q.Length; j += 4) { float s = o.q[j] * p.q[j] + o.q[j + 1] * p.q[j + 1] + o.q[j + 2] * p.q[j + 2] + o.q[j + 3] * p.q[j + 3] < 0 ? -w : w; for (int k = 0; k < 4; k++) o.q[j + k] += p.q[j + k] * s; } o.h += p.h * w; o.g += p.g * w; o.cl += p.cl * w; o.cr += p.cr * w; }
        static void Mul(float x, float y, float z, float w, float X, float Y, float Z, float W, float[] o, int i) { o[i] = w * X + x * W + y * Z - z * Y; o[i + 1] = w * Y - x * Z + y * W + z * X; o[i + 2] = w * Z + x * Y - y * X + z * W; o[i + 3] = w * W - x * X - y * Y - z * Z; }

        /// one picture. where: the feet in the world. face: where the hero looks. t: how far the move is, by the clock of the game. height: over the ground
        public void Step(Vector3 where, float face, float t, float height, float dt)
        {
            float real = dt; dt = Mathf.Max(dt, 1e-4f); pos = new Vector3(-where.x, 0, where.z); dir += Wrap(-face - dir); h = height; since = 0; float tw = t - T; T = t;
            // which piece, and which picture of it
            while (i < m.parts.Length - 1 && T >= m.parts[i].t1) { float t1 = m.parts[i].t1; i++; Blend(); float nh = -1; foreach (float x in m.H) if (x > t1) { nh = x; break; } fade = Mathf.Min(.14f, Mathf.Max(.05f, nh > 0 ? (nh - t1) * .8f : .1f)); clip = m.parts[i].c; r = Blows.Way(clip, m.parts[i].At(Mathf.Max(T - tw, 0)), m.mirror); ye = Wrap(yaw - dir - r.z - m.manner.aim); }
            var s = m.parts[i]; frame = s.At(Mathf.Min(T, s.t1)); var r1 = Blows.Way(clip, frame, m.mirror); float ahead = (r1.y - r.y) * z * K; r = r1; ye *= Ex((cls.id != "warlock" ? -14 : (slow ? -8 : -18) * Cl(T / .09f)) * dt);
            // after the last blow the body turns back to where it looked
            var RC = Blows.Get(cls.ready); float lastH = m.H[m.H.Length - 1], c0 = Mathf.Max(m.c * .92f, lastH + .12f); rec = .92f * Sm(c0, Mathf.Max(c0 + .16f, m.d), T); float ty = dir + r.z + ye + m.manner.aim; if (rec > 0) { float q = Blows.Way(RC, cls.readyAt, false).z, e = Wrap(dir + q - ty), w = wrOn ? wr + Wrap(e - wr) : e; wr = w; wrOn = true; ty += w * rec; } yaw = ty; skid = m.mv.Length > 2 && T >= m.mv[0] && T - tw < m.mv[1] && Mathf.Abs(m.mv[2] * (m.mv[1] - m.mv[0])) > 1.7f; Lift = 0; if (m.jump && height <= .02f) { float u = Cl(T / (m.d * .62f)); Lift = u < 1 ? .62f * 4 * u * (1 - u) : 0; h = Lift; }
            Ahead = m.mv.Length > 2 ? 0 : ahead; Thrown = m.thrown && T > m.H[0] + .02f && T < m.H[0] + .40f;
            Compose(dt); Calm(dt); Body(dt); Lay(face); }
        /// how far the recording itself carries the body forward in this picture (metres), where the game has no step of its own for the move
        public float Ahead;
        /// the move is over: the figure goes back to its own ways
        public void End() { On = false; since = 0; Thrown = false; } /// somebody else has led the body since: the next blow begins from there
        public void Forget() { On = false; since = 9; } public void Rest(float dt) { since += dt; if (book > 0) Tome(dt); }

        void Compose(float dt)
        {
            clock += dt * 30; Array.Clear(P.q, 0, P.q.Length); P.h = Vector3.zero; P.g = P.cl = P.cr = 0; Sample(clip, frame, tmp, m.mirror); Add(P, tmp, 1); air = false;
            if (rec > .001f) { Sample(Blows.Get(cls.ready), cls.readyAt, tmp2, false); float u = rec; for (int j = 0; j < P.q.Length; j++) P.q[j] *= 1 - u; P.h *= 1 - u; P.cl *= 1 - u; P.cr *= 1 - u; Add(P, tmp2, u); }
            for (int j = 0; j < P.q.Length; j += 4) { float l = Mathf.Sqrt(P.q[j] * P.q[j] + P.q[j + 1] * P.q[j + 1] + P.q[j + 2] * P.q[j + 2] + P.q[j + 3] * P.q[j + 3]); l = 1 / (l > 0 ? l : 1); for (int k = 0; k < 4; k++) P.q[j + k] *= l; }
            legs += ((h > .12f ? 1 : 0) - legs) * (1 - Ex(-16 * dt)); if (legs > .01f) { Sample(Blows.Get("run_fast_9"), T < m.H[0] ? 5 : 7, tmp, false); float u = legs * .9f; for (int q = 0; q < Blows.J; q++) { string nm = Blows.names[q]; if (!nm.Contains("Leg") && !nm.Contains("Foot") && !nm.Contains("Toes")) continue; int j = q * 4; float d = 0, l = 0; for (int k = 0; k < 4; k++) d += P.q[j + k] * tmp.q[j + k]; for (int k = 0; k < 4; k++) { P.q[j + k] = P.q[j + k] * (1 - u) + tmp.q[j + k] * (d < 0 ? -u : u); l += P.q[j + k] * P.q[j + k]; } l = 1 / Mathf.Sqrt(l); for (int k = 0; k < 4; k++) P.q[j + k] *= l; } P.cl = P.cr = 0; }
            if (old)
            {
                // the difference at the moment of change fades away
                if (fresh) { fresh = false; dh = oldH - P.h; for (int j = 0; j < P.q.Length; j += 4) { Mul(-P.q[j], -P.q[j + 1], -P.q[j + 2], P.q[j + 3], oldQ[j], oldQ[j + 1], oldQ[j + 2], oldQ[j + 3], dq, j); if (dq[j + 3] < 0) for (int k = 0; k < 4; k++) dq[j + k] *= -1; } du = 0; }
                du += dt / fade; if (du >= 1) old = false; else { float u = du, e = 1 - u * u * u * (10 - 15 * u + 6 * u * u); for (int j = 0; j < P.q.Length; j += 4) { float x = dq[j] * e, y = dq[j + 1] * e, zz = dq[j + 2] * e, w = 1 - e + dq[j + 3] * e, l = 1 / Mathf.Sqrt(x * x + y * y + zz * zz + w * w); Mul(P.q[j], P.q[j + 1], P.q[j + 2], P.q[j + 3], x * l, y * l, zz * l, w * l, P.q, j); } P.h += dh * e; }
            }
            // hands: closed round a weapon, open for a spell
            string id = cls.id; bool hasR = id != "archer" && id != "brawl" && id != "ironfist" && id != "warlock", hasL = id == "archer" || id == "dance" || id == "cleric" || id == "warlock", spell = clip.name.Contains("Spell") || clip.name.Contains("mage") || clip.name.Contains("soell"); float wR, wL; if (id == "brawl" || id == "ironfist") wR = wL = spell ? .12f : .95f; else { wR = hasR ? .98f : id == "archer" ? .62f : id == "warlock" && m.id == "xT5" && T > .15f && T < .62f ? .92f : .14f; wL = hasL ? .96f : .14f; if (two > .5f) wL = .95f; } fist[0] += (wL - fist[0]) * (1 - Ex(-13 * dt)); fist[1] += (wR - fist[1]) * (1 - Ex(-13 * dt)); two += ((cls.two != 0 && !m.free ? 1 : 0) - two) * (1 - Ex(-15 * dt));
        }
        // a joint has a top speed: what is left over is caught up in the next pictures, so nothing ever snaps
        void Calm(float dt)
        {
            var q = P.q; if (lq == null || dt > .05f) { if (lq == null) lq = new float[q.Length]; Array.Copy(q, lq, q.Length); return; } float mx = Mathf.Sin(Mathf.Min(1.4f, 30 * dt) / 2);
            for (int j = 0; j < q.Length; j += 4) { float d = q[j] * lq[j] + q[j + 1] * lq[j + 1] + q[j + 2] * lq[j + 2] + q[j + 3] * lq[j + 3], s = d < 0 ? -1 : 1; d = Mathf.Min(1, Mathf.Abs(d)); float sn = Mathf.Sqrt(1 - d * d); if (sn > mx) { float u = Mathf.Asin(mx) / Mathf.Asin(sn), l = 0; for (int k = 0; k < 4; k++) { q[j + k] = lq[j + k] * (1 - u) + q[j + k] * s * u; l += q[j + k] * q[j + k]; } l = 1 / Mathf.Sqrt(l); for (int k = 0; k < 4; k++) q[j + k] *= l; } for (int k = 0; k < 4; k++) lq[j + k] = q[j + k]; }
        }

        // ---- the chain of joints. r: how a bone is turned against its resting place, t: so that a point p of the resting body lies at r * p + t, q: where the joint is
        M3[] X; bool[] xOn; void Put(string b, M3 v) { X[ix[b]] = v; xOn[ix[b]] = true; } M3 Got(string b) { int k = ix[b]; return xOn[k] ? X[k] : M3.One; }
        M3 Loc(int k) { if (mi[k] < 0) return Finger(k); int j = mi[k] * 4; var M = M3.Of(P.q[j], P.q[j + 1], P.q[j + 2], P.q[j + 3]); return xOn[k] ? X[k] * M : M; }
        void Fk(int k) { Fk(k, G[up[k]].r * Loc(k)); } void Fk(int k, M3 r) { var g = G[up[k]]; var q = g.r * J[k] + g.t; G[k] = new G3 { r = r, t = q - r * J[k], q = q }; }
        void Fingers(int hand, string side) { for (int k = hand + 1; k < n && N[k].StartsWith(side) && mi[k] < 0; k++) Fk(k); }
        M3 Finger(int k)
        {
            string s = N[k]; bool L = s[0] == 'L', near = s.EndsWith("Proximal"), mid = s.EndsWith("Intermediate"), thumb = s.Contains("Thumb"); float c = fist[L ? 0 : 1], g = L ? -1 : 1; var K0 = L ? kL : kR;
            if (L && bw > .01f && cls.id == "warlock") { float o = book, q = thumb ? near ? .10f : .25f : near ? .62f - .30f * o : mid ? .78f - .42f * o : .40f - .2f * o; return thumb ? M3.About(K0, g * q * .55f) * M3.Y(g * -q) : M3.About(K0, g * q); }
            float e = s.Contains("Index") ? -.10f : s.Contains("Little") ? .10f : s.Contains("Ring") ? .05f : 0, b = thumb ? near ? .35f : .55f : near ? 1.18f : mid ? 1.62f : .95f, an = thumb ? c * b : (c + e * (1 - c)) * b; return thumb ? M3.About(K0, g * an * .55f) * M3.Y(g * -an) : M3.About(K0, g * an);
        }

        // The Warlock is no fighter: between two spells the body stands nearly upright, the feet closer together, the knees only a little bent (Owen). The recording itself is a deep crouch.
        // A spell begins in that stance and ends in it; at its hit it has a third of it, and the three that live from going low (Rising claws, Hex circle, Dread howl) have none
        const float Pelvis_ = .10f, Back_ = .20f, Narrow_ = .58f; float calm, calmWas, stood;
        void Upright(float dt)
        {
            if (cls.id != "warlock" || Old) { calm = 0; return; } float to = 1; if (!m.stands) { float low = m.id == "x3" || m.id == "xk1" || m.id == "xT7" ? 0 : .35f; to = Mathf.Max(low, Mathf.Max(calmWas * (1 - Sm(0, m.H[0] * .8f, T)), rec / .92f)); } calm += Cl(to - calm, -9 * dt, 7 * dt);
        }
        public static bool Old; // true: the old crouch, to compare
        void Body(float dt)
        {
            Upright(dt); if (X == null) { X = new M3[n]; xOn = new bool[n]; } Array.Clear(xOn, 0, n); var H = m.H; float h0 = H[0], hN = H[H.Length - 1]; bool aloft = h > .12f && !m.jump, brawl = cls.id == "brawl", fw = T < h0 + .30f; float C = Mathf.Cos(yaw), S = Mathf.Sin(yaw);
            float sk = Spring(ref sky, m.up && fw ? -1.02f : m.lean && i == 0 ? .42f : aloft ? T < h0 - .02f ? -.30f : .34f : 0, 15, 1, dt), dk = brawl ? Spring(ref dz, 1, 4, 1, dt) : 0;
            float br = m.stands ? Mathf.Sin(clock * .075f) * .022f : 0; Put("Spine", M3.X(sk * .3f + br * .5f + dk * .05f * Mathf.Sin(clock * .061f))); Put("Neck", M3.One); Put("Head", M3.X(sk < 0 ? sk * .22f : -sk * .7f) * M3.Z(dk * .10f * Mathf.Sin(clock * .09f + 1))); Put("UpperChest", M3.X(sk * .35f - br)); Put("Chest", M3.X(sk * .35f)); float ex = Mathf.Min(.45f, arm); if (ex > .005f) { Put("LeftUpperArm", M3.Z(ex)); Put("RightUpperArm", M3.Z(-ex)); }
            // the body gives the blow its push: a turn away before it, a turn into it, a bend over it; and moves that share a recording each carry themselves differently
            {
                var M = m.manner; string nm = clip.name; bool cast = nm.Contains("pell") || nm.Contains("soell") || nm.Contains("Cast") || nm.Contains("Prayer") || nm.Contains("Archery") || nm.Contains("mage"); float tw = 0, bn = 0, dn = 0, hp = 0, hz = 0;
                foreach (float q in H) { float p = T - q; Func<float, float, float> g = (c, w) => Ex(-((p - c) / w) * ((p - c) / w)); hp += -.26f * g(-.17f, .075f) + .30f * g(-.015f, .075f); hz += -.055f * g(-.16f, .075f) + .085f * g(.03f, .10f); tw += (cast ? .85f : 1.1f) * (-.20f * g(-.15f, .07f) + .24f * g(.03f, .08f)); bn += (cast ? .9f : 1.1f) * (-.07f * g(-.15f, .07f) + .13f * g(.03f, .09f)); dn += (cast ? .045f : .02f) * g(-.13f, .08f); }
                float e = Sm(0, .12f, T) * (1 - Sm(hN + .20f, hN + .48f, T)), k = H.Length > 4 ? .45f : 1; hip = new Vector4(Cl(hp, -.3f, .32f) * (cast ? .8f : 1) * k, Cl(hz, -.06f, .09f) * (cast ? 1 : .8f) * k, 0, 0); if (M.ws != 0) { float L = h0 + .5f, u = Cl(T / L), w = Mathf.Sin(u * Mathf.PI * 2 - .5f * Mathf.PI) * .5f + .5f; hip.y += M.ws * .7f * (w - .35f) * e; hip.z = M.ws * Mathf.Sin(u * Mathf.PI * 2) * e; hip.w = -.02f * Mathf.Sin(u * Mathf.PI); }
                tw = Glide(ref sTw, Cl(tw, -.34f, .34f) + M.tw * e, 7 * dt); bn = Glide(ref sBn, Cl(bn, -.1f, .2f) + M.bn * e, 4 * dt); { /* the push of one blow glides over into that of the next */ hip.x = Glide(ref sHip.x, hip.x, 7 * dt); hip.y = Glide(ref sHip.y, hip.y, 1.6f * dt); hip.z = Glide(ref sHip.z, hip.z, 1.6f * dt); hip.w = Glide(ref sHip.w, hip.w, .8f * dt); } float side = Glide(ref sSd, M.sd * e, 3 * dt), bow = Glide(ref sBow, M.bow * e, 12 * dt); M3 a = M3.Y(tw * .45f), b = M3.X(bn * .5f) * M3.Y(tw * .55f), sdw = M3.Z(side * .5f); Put("Chest", Got("Chest") * (a * sdw)); Put("UpperChest", Got("UpperChest") * (b * sdw)); Put("Spine", Got("Spine") * M3.X(bn * .5f)); Put("Neck", Got("Neck") * M3.Y(-tw * .5f)); Put("Head", Got("Head") * (M3.X(-bn * .6f) * M3.Y(-tw * .4f))); mlo = Glide(ref sLo, dn + M.lo * e, 1.2f * dt); if (Mathf.Abs(bow) > .001f) Put("LeftHand", M3.X(bow));
            }
            { float k = Spring(ref airk, aloft ? T < h0 - .03f ? 1 : -.30f : h > .1f ? .5f : 0, 16, .85f, dt); if (Mathf.Abs(k) > .01f) { Func<float, float> u = v => k > 0 ? v * k : v * k * .8f; Put("LeftUpperLeg", M3.X(-u(1))); Put("LeftLowerLeg", M3.X(u(1.25f))); Put("RightUpperLeg", M3.X(-u(.45f))); Put("RightLowerLeg", M3.X(u(1.05f))); } }
            // the string hand runs back after the arrow has gone
            if (cls.id == "archer" && (clip.name.Contains("Archery") || clip.name.Contains("Draw_and"))) { float g = 0; foreach (float q in H) { float p = T - q; if (p > -.01f) g = Mathf.Max(g, Sm(-.01f, .04f, p) * (1 - Sm(.16f, .42f, p))); } g = stringG = Mathf.Max(g, stringG - 7 * dt); if (g > .01f) { Put("RightUpperArm", M3.Y(-.55f * g)); Put("RightLowerArm", M3.Y(-.9f * g)); Put("LeftHand", Got("LeftHand") * M3.X(.55f * g)); Put("UpperChest", Got("UpperChest") * (M3.X(-.12f * g) * M3.Y(-.16f * g))); } }
            // Soul siphon: as long as the beam lasts the hand stays on the target. Each of its nine pulls (Skills, xk0) runs up the arm, and slowly the arm draws in what it takes
            if (cls.id == "warlock" && m.id == "xk0" && T > .22f) { float g = 0, on = Sm(.22f, .34f, T) * (1 - Sm(1.24f, 1.40f, T)); for (int k = 0; k < 9; k++) { float p = T - (.22f + k * .12f); if (p > 0) g += Sm(0, .035f, p) * (1 - Sm(.035f, .115f, p)); } g = (.10f * g + .42f * Sm(.25f, 1.2f, T)) * on; float back = .40f * Sm(.3f, 1.15f, T) * on; Put("RightUpperArm", M3.Y(back - .55f * g) * Got("RightUpperArm")); Put("RightLowerArm", M3.Y(-1.2f * g)); Put("RightHand", M3.Y(.65f * g)); Put("UpperChest", Got("UpperChest") * M3.X(.022f * Mathf.Sin(T * 5.2f) * on)); }
            float back_ = Cl((calm - .35f) / .65f); if (back_ > .001f) { Put("Spine", Got("Spine") * M3.X(-Back_ * .40f * back_)); Put("Chest", Got("Chest") * M3.X(-Back_ * .35f * back_)); Put("UpperChest", Got("UpperChest") * M3.X(-Back_ * .25f * back_)); }
            // the back that goes with a spell. Hex circle: it goes down with the hand that strikes the floor. Dread howl: out of a crouch the chest is thrown up and back, and the voice shakes it. If the next spell cuts in, it straightens again in its own time
            if (cls.id == "warlock") { bool hex = m.id == "xk1", howl = m.id == "xT7"; float x = 0, y = 0; if (hex) y = x = .30f * Sm(.70f, .89f, T) * (1 - Sm(1.04f, 1.36f, T)); if (howl) { float g = Sm(.20f, .36f, T) * (1 - Sm(.60f, .84f, T)), c = Sm(.03f, .16f, T) * (1 - Sm(.18f, .32f, T)); x = .28f * c - .24f * g + .012f * g * Mathf.Sin(T * 46); } Glide(ref bendX, x, ((hex || howl) && T > .17f ? 9 : 2.2f) * dt); Glide(ref bendY, y, (hex && T > .17f ? 9 : 2.2f) * dt); if (Mathf.Abs(bendX) + Mathf.Abs(bendY) > 1e-4f) { var bx = M3.X(bendX); Put("Spine", Got("Spine") * bx); Put("Chest", Got("Chest") * (bx * M3.Y(bendY * 1.2f))); Put("UpperChest", Got("UpperChest") * (bx * M3.Y(bendY * 1.5f))); } }
            Put("Spine", Got("Spine") * M3.Y(-hip.x * .55f)); Put("Chest", Got("Chest") * M3.Y(-hip.x * .45f));
            /* where the game lifts the hero itself, the leap in the recording is not added to it */ aloftK += ((h > .02f && !m.jump ? 1 : 0) - aloftK) * (1 - Ex(-16 * dt)); float hop = Mathf.Max(0, P.g) * aloftK; var hx = new Vector3(P.h.x * K + hip.z, (P.h.y - hop) * K + Cl(Spring(ref dip, 0, 13, .6f, dt), -.16f, .04f) + hip.w, P.h.z * K + hip.y); var lean = M3.X(-Pelvis_ * back_) * M3.Y(hip.x) * M3.Z(dk * .07f * Mathf.Sin(clock * .073f)); lowS = Mathf.Max(Spring(ref low, m.low > 0 && T < hN + .22f ? .085f * m.low : 0, 13, 1, dt), 0); float lw = lowS + mlo; hx.y -= lw;
            { var o = J[0]; var q = lean * new Vector3(hx.x, o.y + hx.y, hx.z); q.x += o.x; var rr = (lean * Loc(0)).Square(); G[0] = new G3 { r = rr, t = q - rr * o, q = q }; } for (int k = 1; k < n; k++) Fk(k);
            // the feet: a foot that stands stays where it is
            wide += (m.manner.st - wide) * (1 - Ex(-9 * dt)); var lowP = new Vector3[2]; for (int s = 0; s < 2; s++)
            {
                string sd_ = s == 1 ? "Right" : "Left"; int fi = ix[sd_ + "Foot"], ti = ix[sd_ + "Toes"]; Vector3 F = G[fi].q, A = F, Q0 = G[ti].q; if (calm > .001f) { var o = G[ix[(s == 1 ? "Left" : "Right") + "Foot"]].q; float k = .5f * Narrow_ * calm; A.x += (o.x - A.x) * k; A.z += (o.z - A.z) * k; } if (lw > .002f && A.y < .35f) { float k = 1 + lw * 1.6f; A.x *= k; A.z *= k; } if (Mathf.Abs(wide) > .001f) { float e = (s == 0 ? wide : -wide), y = dir - yaw; A.x += Mathf.Sin(y) * e; A.z += Mathf.Cos(y) * e; }
                Func<Vector3, Vector3> toW = p => new Vector3(pos.x + (p.x * C + p.z * S) * z, p.y * z, pos.z + (-p.x * S + p.z * C) * z); Vector3 w = toW(A), tw = toW(new Vector3(Q0.x + A.x - F.x, Q0.y, Q0.z + A.z - F.z)); float cw = s == 0 ? P.cl : P.cr; bool st = !air && !skid && h <= 0 && cw > .5f; var O = off[s]; stp[s] = Mathf.Max(0, stp[s] - dt); float vs = pw[s].HasValue ? new Vector2(tw.x - pw[s].Value.x, tw.z - pw[s].Value.y).magnitude / dt : 0; pw[s] = new Vector2(tw.x, tw.z);
                Action step = () => { var e = fp[s].HasValue ? new Vector2(fp[s].Value.x - tw.x, fp[s].Value.y - tw.z) : new Vector2(O.x, O.z); float mg = e.magnitude, k = mg > .9f * z ? .9f * z / mg : 1; s0[s] = e * k; sd[s] = Mathf.Min(.22f, .11f + mg * .12f); if (cls.id == "warlock") sd[s] = Mathf.Min(.24f, sd[s] * 1.45f); stp[s] = sd[s]; held[s] = null; }; if (stp[s] <= 0 && !air && h <= 0 && !held[s].HasValue && vs > 15 && tw.y < .14f * z) step();
                if (st && stp[s] <= 0) { if (!held[s].HasValue) held[s] = new Vector2(tw.x + O.x, tw.z + O.z); var l = held[s].Value; var e = new Vector2(l.x - tw.x, l.y - tw.z); if (e.magnitude > .34f * z) step(); else { float q = 1 - Ex(-80 * dt); O = new Vector3(O.x + (e.x - O.x) * q, 0, O.z + (e.y - O.z) * q); } } else held[s] = null;
                if (stp[s] > 0) { float t = 1 - stp[s] / sd[s], e = 1 - t * t * (3 - 2 * t); O = new Vector3(s0[s].x * e, 0, s0[s].y * e); } else if (!st || !held[s].HasValue) { float e = Ex(-13 * dt); O = new Vector3(O.x * e, 0, O.z * e); } off[s] = O; fp[s] = new Vector2(tw.x + O.x, tw.z + O.z);
                { float wl = air || h > 0 ? 0 : skid && vs > .5f && !st ? Mathf.Min(.06f, (vs - .5f) * .05f) : skid ? 0 : stp[s] > 0 ? .075f * Mathf.Sin(Mathf.PI * stp[s] / sd[s]) : !held[s].HasValue && vs > .5f ? Mathf.Min(.05f, (vs - .5f) * .045f) : 0; lf[s] += (wl - lf[s]) * (1 - Ex(-(wl > lf[s] ? 38 : 24) * dt)); }
                float mx_ = (w.x + O.x - pos.x) / z, mz_ = (w.z + O.z - pos.z) / z; var Tp = new Vector3(mx_ * C - mz_ * S, w.y / z, mx_ * S + mz_ * C); float tq_ = Q0.y - F.y, mn = Mathf.Max(th - Mathf.Min(tq_, 0) - .004f, .045f); if (!air) Tp.y = Mathf.Max(Tp.y, Mathf.Min(mn, ah + .12f) + lf[s]);
                if (ft[s].HasValue) { var o = ft[s].Value; var e = Tp - o; float l = e.magnitude, mx = (cls.id == "warlock" ? 6.2f : 17) * Mathf.Min(dt, .034f); if (l > mx && !(st && held[s].HasValue)) Tp = o + e * (mx / l); } ft[s] = Tp; lowP[s] = Tp;
            }
            // the calm stance: the body stands up over its feet, as far as the straighter leg allows
            if (calm > .001f && !air && h <= 0) { float lim = (a1 + a2) * .982f, up_ = .4f; for (int s = 0; s < 2; s++) { var B = G[ix[(s == 1 ? "Right" : "Left") + "UpperLeg"]].q; var e = lowP[s] - B; up_ = Mathf.Min(up_, e.y + Mathf.Sqrt(Mathf.Max(.04f, lim * lim - e.x * e.x - e.z * e.z))); } stood += (Mathf.Max(0, up_) * calm - stood) * (1 - Ex(-20 * dt)); } else stood *= Ex(-14 * dt); if (stood > 1e-4f) Heave(stood);
            // hips give way before a leg would have to stretch
            float full = (a1 + a2) * .998f, need = 0; for (int s = 0; s < 2; s++) { var B = G[ix[(s == 1 ? "Right" : "Left") + "UpperLeg"]].q; var Tp = lowP[s]; float x = Tp.x - B.x, y = Tp.z - B.z; if ((s == 0 ? P.cl : P.cr) > .5f && !air) need = Mathf.Max(need, B.y - Tp.y - Mathf.Sqrt(Mathf.Max(.04f, full * full - x * x - y * y))); } need = Mathf.Min(need, .12f); sink += (need - sink) * (1 - Ex(-(need > sink ? 22 : 9) * dt)); if (sink > 1e-4f) for (int k = 0; k < n; k++) { G[k].t.y -= sink; G[k].q.y -= sink; }
            // nor do knees, hands and head go into the ground: then the whole body kneels higher
            rise *= Ex(-9 * dt); if (h > 0) rise = 0; if (rise > 1e-4f) Heave(rise); for (int round = 0; round < 3; round++) {
            for (int s = 0; s < 2; s++)
            {
                string sn = s == 1 ? "Right" : "Left"; int u = ix[sn + "UpperLeg"], l = ix[sn + "LowerLeg"], fo = ix[sn + "Foot"], to = ix[sn + "Toes"]; Vector3 B = G[u].q, K0 = G[l].q, A0 = G[fo].q, v = lowP[s] - B; float D = v.magnitude; if (D > full) { v *= full / D; D = full; } var nn = Nrm(v); float x = Cl((a1 * a1 - a2 * a2 + D * D) / (2 * D), -a1, a1), hh = Mathf.Sqrt(Mathf.Max(0, a1 * a1 - x * x)); Vector3 k0 = K0 - B, fz = G[u].r * new Vector3(0, 0, 1), w = Nrm(k0 - nn * Vector3.Dot(k0, nn) + (fz - nn * Vector3.Dot(fz, nn)) * .05f); { /* a knee swings round, it does not jump over */ var kt = G[0].r.T; if (kneeW[s].HasValue) { var was = G[0].r * kneeW[s].Value; was = Nrm(was - nn * Vector3.Dot(was, nn)); float an = Mathf.Acos(Cl(Vector3.Dot(was, w), -1, 1)), mx = 18 * Mathf.Min(dt, .034f); if (an > mx) { var pe = w - was * Vector3.Dot(w, was); pe = pe.magnitude < .02f ? Nrm(fz - was * Vector3.Dot(fz, was)) : Nrm(pe); w = was * Mathf.Cos(mx) + pe * Mathf.Sin(mx); w = Nrm(w - nn * Vector3.Dot(w, nn)); } } kneeN[s] = kt * w; } Vector3 K1 = B + nn * x + w * hh, A1 = B + v; var q1 = M3.Turn(K0 - B, K1 - B); var q2 = M3.Turn(q1 * (A0 - K0), A1 - K1); M3 r1 = q1 * G[u].r, r2 = q2 * q1 * G[l].r, rf = G[fo].r, rt = G[to].r; Fk(u, r1); Fk(l, r2); Fk(fo, rf); Fk(to, rt);
            }
            if (h > 0) break; float deep = 0; foreach (var q in Ground) deep = Mathf.Max(deep, q.Value - G[ix[q.Key]].q.y); var hd = G[ix["Head"]]; deep = Mathf.Max(deep, .02f - (hd.q + hd.r * new Vector3(0, .20f, 0)).y); if (deep < .002f) break; deep = Mathf.Min(deep, .30f - rise); if (deep <= 0) break; rise += deep; Heave(deep); } kneeW[0] = kneeN[0]; kneeW[1] = kneeN[1];
            if (m.guard && i == 0 || gd > .01f) { gd += ((m.guard && i == 0 ? 1 : 0) - gd) * (1 - Ex(-16 * dt)); Sample(Blows.Get("Shield_Push_Left"), 25, guardP, false); var u2 = G[ix["UpperChest"]].r; foreach (var nm in new[] { "LeftShoulder", "LeftUpperArm", "LeftLowerArm", "LeftHand" }) { int k = ix[nm], j = mi[k] * 4; u2 = u2 * M3.Of(guardP.q[j], guardP.q[j + 1], guardP.q[j + 2], guardP.q[j + 3]); Fk(k, M3.Mix(G[k].r, u2, gd)); } Fingers(ix["LeftHand"], "Left"); }
            if (cls.id == "warlock") { Gaze(dt); BookHold(dt); Free(dt); } string id = cls.id; if (id != "archer" && id != "brawl" && id != "ironfist" && id != "warlock") Gather(dt); if (two > .01f) HoldBoth(dt);
        }

        static readonly KeyValuePair<string, float>[] Ground = { new KeyValuePair<string, float>("LeftLowerLeg", .058f), new KeyValuePair<string, float>("RightLowerLeg", .058f), new KeyValuePair<string, float>("LeftHand", .035f), new KeyValuePair<string, float>("RightHand", .035f) }; void Heave(float s) { for (int k = 0; k < n; k++) { G[k].t.y += s; G[k].q.y += s; } }
        // ---- the arms and what they hold ----
        // how long each class's weapon reaches behind and before the right hand
        void Reach(out float lo, out float hi) { switch (cls.id) { case "blade": lo = -.23f; hi = 1.64f; break; case "cleric": lo = -.17f; hi = .73f; break; case "dance": case "shield": lo = -.23f; hi = 1.14f; break; case "druid": lo = -.65f; hi = 1.11f; break; case "healer": lo = -.97f; hi = .90f; break; case "necro": lo = -.89f; hi = 1.48f; break; case "wizard": lo = -.99f; hi = .91f; break; default: lo = hi = 0; break; } }
        // an arm that was led by a weapon finds its way back to its own movement, no faster than an arm can
        void Home(Dictionary<char, M3> g, float dt, string s, float sp)
        {
            if (g.Count == 0) return; var C = G[ix["UpperChest"]].r; var ct = C.T; float mx = sp * Mathf.Min(dt, .03f); bool left = false; for (int k = 0; k < 3; k++) { char key = "ulh"[k]; int j = ix[s + (k == 0 ? "UpperArm" : k == 1 ? "LowerArm" : "Hand")]; var now = ct * G[j].r; M3 was; if (!g.TryGetValue(key, out was)) continue; float an = (now * was.T).Angle; var o = now; if (an > mx) { o = M3.Mix(was, now, mx / an); left = true; } g[key] = o; Fk(j, C * o); } if (!left) g.Clear(); Fingers(ix[s + "Hand"], s);
        }
        M3 Cap(Dictionary<char, M3> g, char key, int bone, M3 v, float sp, float dt) { var C = G[ix["UpperChest"]].r; var ct = C.T; var now = ct * v; M3 was; if (!g.TryGetValue(key, out was)) was = ct * G[bone].r; float an = (now * was.T).Angle, mx = sp * Mathf.Min(dt, .03f); if (an > mx) now = M3.Mix(was, now, mx / an); g[key] = now; return C * now; }
        // both hands on it, and not through the body: when the left arm cannot reach the handle, the right hand brings the weapon to where both can hold it, in front of the chest
        void Gather(float dt)
        {
            float tw = cls.two != 0 ? two : 0; var q = gr[0]; int hi_ = ix["RightHand"]; var R = G[hi_]; Vector3 S = G[ix["LeftUpperArm"]].q, E = G[ix["LeftLowerArm"]].q, H = G[ix["LeftHand"]].q; float Lm = ((E - S).magnitude + (H - E).magnitude) * .90f; Vector3 wz = R.r * new Vector3(q.A.c, q.A.f, q.A.i), gp = R.r * q.p + R.t; float o = Mathf.Sign(cls.two != 0 ? cls.two : 1) * Mathf.Min(Mathf.Abs(cls.two), .13f); var C = G[ix["UpperChest"]]; var ct = C.r.T; var p = gp; float lo, hi; Reach(out lo, out hi);
            Func<string, Vector3> Q = b => G[ix[b]].q; var hq = Q("Head"); var hr_ = G[ix["Head"]].r; Vector3[] ca = { Q("Hips"), hq, Q("LeftUpperLeg"), Q("RightUpperLeg"), Q("LeftLowerLeg"), Q("RightLowerLeg") }, cb = { Q("UpperChest"), hq + new Vector3(hr_.b, hr_.e, hr_.h) * .12f, Q("LeftLowerLeg"), Q("RightLowerLeg"), Q("LeftFoot"), Q("RightFoot") }; float[] cr = { cls.two != 0 ? .175f : .145f, .10f, .085f, .085f, .06f, .06f }; var fz = C.r * new Vector3(0, 0, 1);
            for (int it = 0; it < 10; it++)
            {
                if (tw > .01f && it < 7) { var l = ct * (p - C.q); float h2 = Sm(.16f, .34f, l.y), near = 1 - Sm(.20f, .36f, Mathf.Abs(l.x)), zz = .21f * (1 - h2) * near - .3f * (1 - near) - .6f * h2; if (l.z < zz) l.z = Mathf.Lerp(l.z, zz, tw); p = C.r * l + C.q; }
                if (hi - lo > .5f) { float best = 0; var bv = Vector3.zero; for (float zz = lo; zz <= Mathf.Min(hi, 1.5f); zz += .06f) { if (Mathf.Abs(zz) < .12f) continue; var w = p + wz * zz; for (int c = 0; c < 6; c++) { var d = cb[c] - ca[c]; float t = Cl(Vector3.Dot(w - ca[c], d) / Mathf.Max(1e-6f, Vector3.Dot(d, d))); var nn = w - (ca[c] + d * t); float l = nn.magnitude; if (cr[c] - l > best) { best = cr[c] - l; var u = l > .01f ? nn / l : fz; u = Nrm(u + fz * .6f); bv = Nrm(u - wz * Vector3.Dot(u, wz)); } } } if (best > 0) p += bv * (it < 7 ? Mathf.Min(best, .20f) * .8f : Mathf.Min(best + .015f, .20f)); }
                if (tw > .01f && it < 7) { var v = S - (p + wz * o); float D = v.magnitude; p += v * (Mathf.Max(0, D - Lm) / D * tw); }
            }
            var dd = ct * (p - gp); { var w = dd - gat; float l = w.magnitude, mx = (m.stands ? 3.5f : 14) * Mathf.Min(dt, .05f); gat += w * (l > mx ? mx / l : 1); dd = gat; } if (dd.magnitude < .003f) { Home(gm, dt, "Right", m.stands ? 15 : 44); return; } dd = C.r * dd;
            int ui = ix["RightUpperArm"], li = ix["RightLowerArm"]; Vector3 S2 = G[ui].q, E2 = G[li].q, H2 = G[hi_].q; float b1 = (E2 - S2).magnitude, b2 = (H2 - E2).magnitude, full = (b1 + b2) * .985f; var W = H2 + dd - S2; float L = W.magnitude, mn = .42f * (b1 + b2); if (L > full) { W *= full / L; L = full; } if (L < mn) { W *= mn / L; L = mn; } var nv = Nrm(W); float x = Cl((b1 * b1 - b2 * b2 + L * L) / (2 * L), -b1, b1), hh = Mathf.Sqrt(Mathf.Max(0, b1 * b1 - x * x)); Vector3 k0 = E2 - S2, dn = C.r * new Vector3(-.55f, -.8f, -.25f), mm = Nrm(k0 - nv * Vector3.Dot(k0, nv) + (dn - nv * Vector3.Dot(dn, nv)) * .22f), E1 = S2 + nv * x + mm * hh, H1 = S2 + W; var q1 = M3.Turn(E2 - S2, E1 - S2); var q2 = M3.Turn(q1 * (H2 - E2), H1 - E1); M3 r1 = q1 * G[ui].r, r2 = q2 * q1 * G[li].r, rh = G[hi_].r;
            // the wrist gives way before it breaks: the weapon leans a little instead
            Vector3 fa = Nrm(H1 - E1), hd = Nrm(rh * Nrm(J[ix["RightMiddleProximal"]] - J[hi_])); float ang = Mathf.Acos(Cl(Vector3.Dot(fa, hd), -1, 1)), lim = 1.05f, wk = Cl(dd.magnitude / .08f); var r3 = rh; if (ang > lim) r3 = M3.Mix(M3.One, M3.Turn(hd, fa), (ang - lim) / ang * wk) * rh; M3 c1 = Cap(gm, 'u', ui, r1, m.stands ? 15 : 44, dt); Fk(ui, c1); Fk(li, Cap(gm, 'l', li, r2, m.stands ? 15 : 44, dt)); Fk(hi_, Cap(gm, 'h', hi_, r3, m.stands ? 15 : 44, dt)); Fingers(hi_, "Right");
        }
        // the left hand on the shaft
        void HoldBoth(float dt)
        {
            int ui = ix["LeftUpperArm"], li = ix["LeftLowerArm"], hi = ix["LeftHand"]; var R = G[ix["RightHand"]]; var q = gr[0]; Vector3 S = G[ui].q, wz = R.r * new Vector3(q.A.c, q.A.f, q.A.i), gp = R.r * q.p + R.t; float o = cls.two, L = .52f * .98f, far = (gp + wz * o - S).magnitude, want = far > L ? Mathf.Lerp(o, Mathf.Sign(o) * .11f, Cl((far - L) / .12f)) : o; if (!oSOn) { oS = o; oSOn = true; } oS += (want - oS) * (1 - Ex(-12 * dt)); o = oS;
            var Tp = gp + wz * o; var ql = gr[1]; var kz = new Vector3(ql.A.c, ql.A.f, ql.A.i); var hr = M3.Turn(G[hi].r * kz, wz) * G[hi].r; Vector3 W = hr * (J[hi] - ql.p) + Tp, E = G[li].q, H = G[hi].q; float b1 = (E - S).magnitude, b2 = (H - E).magnitude, full = (b1 + b2) * .995f; var v = W - S; float D = v.magnitude, miss = D - full, w = two * (miss > .16f ? 0 : 1); holdW = Cl(holdW + Cl(w - holdW, -dt / .08f, dt / .12f)); float e = holdW; if (e < .01f) { Home(hm, dt, "Left", m.stands ? 15 : 42); return; }
            if (D > full) { v *= full / D; D = full; } { float mn = .30f * (b1 + b2); if (D < mn) { v *= mn / Mathf.Max(D, 1e-4f); D = mn; } } var nv = Nrm(v); float x = Cl((b1 * b1 - b2 * b2 + D * D) / (2 * D), -b1, b1), hh = Mathf.Sqrt(Mathf.Max(0, b1 * b1 - x * x)); Vector3 k0 = E - S, dn = new Vector3(.55f, -.75f, -.35f), p = Nrm(k0 - nv * Vector3.Dot(k0, nv) + (dn - nv * Vector3.Dot(dn, nv)) * .10f), E1 = S + nv * x + p * hh, H1 = S + v; var q1 = M3.Turn(E - S, E1 - S); var q2 = M3.Turn(q1 * (H - E), H1 - E1); M3 r1 = q1 * G[ui].r, r2 = q2 * q1 * G[li].r; if (e <= .995f) { r1 = M3.Mix(G[ui].r, r1, e); r2 = M3.Mix(G[li].r, r2, e); } var rh = M3.Mix(G[hi].r, hr, e);
            r1 = Cap(hm, 'u', ui, r1, m.stands ? 15 : 42, dt); r2 = Cap(hm, 'l', li, r2, m.stands ? 15 : 42, dt); rh = Cap(hm, 'h', hi, rh, m.stands ? 15 : 42, dt); Fk(ui, r1); Fk(li, r2); Fk(hi, rh); Fingers(hi, "Left");
        }
        // how far the book is open: up with the first move of an attack, shut a moment after the last
        void Tome(float dt) { bool casts = On && !m.stands; bookKeep = casts ? .42f : Mathf.Max(0, bookKeep - dt); float to = casts || bookKeep > 0 ? 1 : 0, w = to > 0 ? 17 : 15; int c = Mathf.Max(1, Mathf.CeilToInt(dt / .008f)); for (int k = 0; k < c; k++) { float e = dt / c; bookV += ((to - book) * w * w - 2 * (to > 0 ? .72f : .95f) * w * bookV) * e; book += bookV * e; if (book < 0) { book = 0; bookV *= -.18f; } } }
        public float Book { get { return Cl(book, 0, 1.12f); } }
        // the spellbook lies open on the left palm, at the height of the lower ribs and out to the side, whatever the other hand casts
        void BookHold(float dt)
        {
            Tome(dt); bw += (.96f - bw) * (1 - Ex(-9 * dt)); float e = bw; if (e < .01f) return; float o = Cl(book, 0, 1.1f); Func<Vector3, Vector3, Vector3> mix = (from, to) => from + (to - from) * o; int u = ix["LeftUpperArm"], l = ix["LeftLowerArm"], hd = ix["LeftHand"]; var C = G[ix["UpperChest"]]; Vector3 S = G[u].q, E = G[l].q, H = G[hd].q; float b1 = (E - S).magnitude, b2 = (H - E).magnitude, full = (b1 + b2) * .98f, sway = Mathf.Sin(clock * .05f) * .010f; bfar += ((m.id == "xT8" && T < m.H[0] + .45f ? 1 : 0) - bfar) * (1 - Ex(-14 * dt)); bout = Spring(ref boutS, m.id == "xT7" && T > .16f && T < .66f || m.id == "xT6" && T < .50f || m.id == "xk1" && T > .64f && T < 1.16f ? 1 : 0, 17, 1, dt); boutHex += ((m.id == "xk1" ? 1 : 0) - boutHex) * (1 - Ex(-9 * dt)); var F = Level(C.r); var tgt = F * mix(new Vector3(.235f, -.33f + sway, .17f), new Vector3(.225f - .10f * bfar, -.13f + sway + .16f * bfar, .33f + .14f * bfar) + new Vector3(.20f + .10f * boutHex, .10f, -.10f - .10f * boutHex) * bout) + C.q;
            // the hand as the book wants it: spine in the palm, its top leaning away from the reader
            Vector3 pal = Nrm(mix(new Vector3(-.98f, .02f, -.14f), new Vector3(-.62f, .26f, -.76f))), up0 = mix(new Vector3(.02f, .97f, .22f), new Vector3(.10f, .95f, .28f)), upv = Nrm(up0 - pal * Vector3.Dot(up0, pal)), fi = Vector3.Cross(upv, pal); var M = M3.Cols(fi, pal, upv) * M3.Cols(tf, tq, tu).T; var turned = F * M; tgt += Aside(tgt, turned, o, dt); if (tgt.y < .16f) tgt.y = .16f;
            var v = H + (tgt - H) * e - S; float D = v.magnitude; if (D > full) { v *= full / D; D = full; } var nv = Nrm(v); float x = Cl((b1 * b1 - b2 * b2 + D * D) / (2 * D), -b1, b1), hh = Mathf.Sqrt(Mathf.Max(0, b1 * b1 - x * x)); Vector3 k0 = E - S, dn = C.r * new Vector3(.45f, -.9f, -.35f), p = Nrm((k0 - nv * Vector3.Dot(k0, nv)) * (1 - e) + (dn - nv * Vector3.Dot(dn, nv)) * (e * .4f)), E1 = S + nv * x + p * hh, H1 = S + v; var q1 = M3.Turn(E - S, E1 - S); var q2 = M3.Turn(q1 * (H - E), H1 - E1); M3 r1 = q1 * G[u].r, r2 = q2 * q1 * G[l].r;
            var rh = M3.Mix(G[hd].r, turned, e); Fk(u, r1); Fk(l, r2); Fk(hd, rh); Fingers(hd, "Left");
        }

        // ---- what only the Warlock does while a spell is cast ----
        float gaze, gazeUp, bout, boutHex, bendX, bendY, freeW, leftW; string freeId; Vector2 boutS; readonly Vector3[] freeAt = new Vector3[3], leftAt = new Vector3[3]; Vector3 aside; Vector3 rf, ru, rq;
        bool Casts { get { return On && !m.stands; } }
        // where the game looks, seen from the body: the enemy stands there
        Vector3 There(float x, float y, float z) { return M3.Y(dir - yaw) * new Vector3(x, y, z); }
        // the face is turned to the enemy, whatever the recorded back does
        void Gaze(float dt)
        {
            float to = Casts && m.id != "x3" /* Rising claws is the original recording, head and all */ ? Sm(0, .10f, T) * (1 - rec / .92f) : 0, up = Casts ? m.manner.pit : 0; if (m.id == "xT7") up *= Sm(.18f, .34f, T) * 1.5f - .5f * Sm(0, .1f, T); if (m.id == "xk1") up *= Sm(.70f, .88f, T) * 1.6f - .6f; Glide(ref gaze, to, 7 * dt); Glide(ref gazeUp, up, 9 * dt); if (gaze < .002f) return;
            int n0 = ix["Neck"], h0 = ix["Head"]; var U = G[ix["UpperChest"]].r; var want = M3.Y(dir - yaw) * M3.X(-gazeUp); var q = U.T * want; float an = q.Angle; if (an > 1.30f) want = U * M3.Mix(M3.One, q, 1.30f / an); Fk(n0, M3.Mix(G[n0].r, M3.Mix(U, want, .5f), gaze * .8f)); Fk(h0, M3.Mix(G[h0].r, want, gaze * .94f));
        }
        // the chest without its bend: a book that hangs on a bent back would dip into the legs
        M3 Level(M3 c) { float a = Mathf.Atan2(-c.g, c.a); return M3.Mix(c, M3.Y(a), .85f * Cl(book)); }
        // the way that the open book has to go so that no corner of it lies in a thigh or a knee
        Vector3 Aside(Vector3 wrist, M3 r, float o, float dt)
        {
            float ph = .035f + o * 1.02f; Vector3 fw = There(0, 0, 1), way = Vector3.zero; var pal = tg.p - J[ix["LeftHand"]] + tq * .043f; var side = Vector3.Cross(tu, tq); if (o > .02f) for (int round = 0; round < 5; round++)
            {
                float worst = 0; var push = Vector3.zero; for (int s = 0; s < 2; s++) { string n = s == 0 ? "Left" : "Right"; Vector3 a = G[ix[n + "UpperLeg"]].q, k = G[ix[n + "LowerLeg"]].q, d = k - a; float L = Vector3.Dot(d, d); for (int i = 0; i < 18; i++) { float q = (i % 3) * .10f, e = i / 3 % 3 - 1, w = i < 9 ? -1 : 1; var p = wrist + way + r * (pal + side * (w * Mathf.Sin(ph) * q) + tq * (Mathf.Cos(ph) * q) + tu * (e * .14f)); float t = Cl(Vector3.Dot(p - a, d) / L); var x = p - a - d * t; float l = x.magnitude, need = .128f - .030f * t - l; if (need > worst) { worst = need; push = Nrm(Nrm(x) * .4f + new Vector3(0, .9f, 0) + fw * .35f) * need; } } }
                if (worst <= 0) break; way += push * 1.25f;
            }
            float m0 = way.magnitude; if (m0 > .34f) way *= .34f / m0; aside += (way - aside) * (1 - Ex(-(m0 > aside.magnitude ? 34 : 9) * dt)); return aside;
        }
        // the hand that casts, where the recording leaves it in the wrong place: on the floor, at the book, up from the ground
        void Free(float dt)
        {
            float w = 0; Vector3 goal = Vector3.zero, palm = Vector3.zero, tip = Vector3.zero; var B = G[ix["LeftHand"]];
            if (Casts) switch (m.id)
            {
                case "xk1": w = Sm(.70f, .88f, T) * (1 - Sm(1.04f, 1.34f, T)); goal = There(-.17f, .035f, .50f); palm = new Vector3(0, -1, 0); tip = There(.1f, 0, 1); break;
                case "xT9": w = Sm(.45f, .58f, T) * (1 - Sm(.74f, .96f, T)); goal = There(-.14f, .95f, .60f); palm = There(.2f, -1, .1f); tip = There(.1f, -.2f, 1); break;
                case "xk2": { float u = Sm(.15f, .41f, T); w = Sm(.02f, .17f, T) * (1 - Sm(.60f, .88f, T)); goal = There(-.17f - .05f * u, .30f + 1.48f * u, .46f + .12f * Mathf.Sin(u * Mathf.PI)); palm = There(0, .25f + u, .6f - 1.2f * u); tip = There(.05f, -.9f + 1.5f * u, .7f); break; }
                // Launcher: the open palm is pushed straight up. Life tether: the hand goes out, closes on the thread and hauls it in to the chest
                case "xLA": w = Sm(.16f, .28f, T) * (1 - Sm(.44f, .66f, T)); goal = G[ix["RightUpperArm"]].q + There(.03f, .10f + .52f * Sm(.14f, .29f, T), .22f - .16f * Sm(.18f, .30f, T)); palm = There(0, 1, .15f); tip = There(-.5f, .1f, -1); break;
                case "xT5": { float u = Sm(.17f, .40f, T); w = Sm(.03f, .14f, T) * (1 - Sm(.58f, .80f, T)); goal = There(-.12f - .06f * u - .34f * (1 - Sm(.07f, .18f, T)), 1.34f + .04f * (1 - u) - .10f * u, .66f - .46f * u - .16f * (1 - Sm(.05f, .15f, T))); palm = There(.9f, .35f, -.2f); tip = There(.1f, .15f + .35f * u, 1); break; }
                case "xT8": w = Sm(.05f, .19f, T) * (1 - Sm(.46f, .66f, T)); goal = B.r * (tg.p + tq * .135f + Vector3.Cross(tu, tq) * -.02f) + B.t; palm = B.r * tq * -1; tip = B.r * (tu * .8f + Vector3.Cross(tu, tq) * -.6f); break;
                case "xT7": w = .9f * Sm(.18f, .36f, T) * (1 - Sm(.60f, .86f, T)); goal = There(-.70f, 1.50f + .02f * Mathf.Sin(T * 46), -.10f); palm = There(-.2f, .3f, 1); tip = There(-1, .5f, .1f); break;
            }
            // a spell that is cut short lets go of the hand little by little: the place is remembered, as the game sees it
            if (freeId != m.id) { if (freeW > .001f) { leftW = freeW; for (int k = 0; k < 3; k++) leftAt[k] = freeAt[k]; } freeId = m.id; } leftW = Mathf.Max(0, leftW - dt / .20f); if (leftW > .001f) Take(Sm(0, 1, leftW), There(leftAt[0].x, leftAt[0].y, leftAt[0].z), There(leftAt[1].x, leftAt[1].y, leftAt[1].z), There(leftAt[2].x, leftAt[2].y, leftAt[2].z));
            freeW = w; if (w > .001f) { var back = M3.Y(yaw - dir); freeAt[0] = back * goal; freeAt[1] = back * palm; freeAt[2] = back * tip; Take(w, goal, palm, tip); }
        }
        void Take(float w, Vector3 goal, Vector3 palm, Vector3 tip)
        {
            int u = ix["RightUpperArm"], l = ix["RightLowerArm"], hd = ix["RightHand"]; Vector3 H0 = J[hd], M0 = J[ix["RightMiddleProximal"]]; rf = Nrm(M0 - H0); ru = Nrm(kR - rf * Vector3.Dot(kR, rf)); rq = Vector3.Cross(ru, rf); if (rq.y > 0) rq = rq * -1; palm = Nrm(palm); tip = Nrm(tip - palm * Vector3.Dot(tip, palm)); var side = Vector3.Cross(tip, palm); if (Vector3.Dot(Vector3.Cross(rf, rq), ru) < 0) side = side * -1; var R = M3.Cols(tip, palm, side) * M3.Cols(rf, rq, ru).T; var rh = M3.Mix(G[hd].r, R, w);
            Vector3 S = G[u].q, E = G[l].q, H = G[hd].q, to = goal - rh * ((M0 - H0) * .80f), v = H + (to - H) * w - S; float b1 = (E - S).magnitude, b2 = (H - E).magnitude, full = (b1 + b2) * .985f, D = v.magnitude; if (D > full) { v *= full / D; D = full; } float mn = .35f * (b1 + b2); if (D < mn) { v *= mn / Mathf.Max(D, 1e-4f); D = mn; }
            var nv = Nrm(v); float x = Cl((b1 * b1 - b2 * b2 + D * D) / (2 * D), -b1, b1), hh = Mathf.Sqrt(Mathf.Max(0, b1 * b1 - x * x)); Vector3 k0 = E - S, dn = There(-.75f, -.55f, -.35f), p = Nrm(Nrm(k0 - nv * Vector3.Dot(k0, nv)) * (1 - w * .6f) + Nrm(dn - nv * Vector3.Dot(dn, nv)) * (w * .6f)), E1 = S + nv * x + p * hh, H1 = S + v; var q1 = M3.Turn(E - S, E1 - S); var q2 = M3.Turn(q1 * (H - E), H1 - E1); Fk(u, q1 * G[u].r); Fk(l, q2 * q1 * G[l].r); Fk(hd, rh); Fingers(hd, "Right");
        }

        // from the viewer's way of counting into Unity's, as Rig sees it: the body may be turned against the root
        static Vector3 Flip(Vector3 v) { return new Vector3(-v.x, v.y, v.z); } static Quaternion Flip(M3 r) { var q = r.Q; return new Quaternion(q.x, -q.y, -q.z, q.w); }
        void Lay(float face)
        {
            float y = Wrap(-yaw - face); var Y = new Quaternion(0, Mathf.Sin(y / 2), 0, Mathf.Cos(y / 2)); var lift = new Vector3(0, Lift / z, 0); for (int k = 0; k < n; k++) { at[k] = Y * Flip(G[k].q) + lift; rot[k] = Y * Flip(G[k].r); }
            for (int s = 0; s < 4; s++) { var g = s < 2 ? gr[s] : cf[s - 2]; if (s == 1 && cls.id == "warlock") { g.p = tg.p + tq * (.06f + .04f * Book); g.A = M3.Cols(Vector3.Cross(-tu, tq), -tu, tq); } var B = G[ix[(s % 2 == 0 ? "Right" : "Left") + (s < 2 ? "Hand" : "LowerArm")]]; holdAt[s] = Y * Flip(B.r * g.p + B.t) + lift; hold[s] = Y * Flip(B.r * g.A); }
        }
    }
}
