// How the Two Hander moves, and, with their own recordings, the Mage, the Drunken Brawler and the Necromancer: recordings of a whole body (Resources/SpirePeople, two files for each: her own and his own, "_m").
// One machine for all of them; what one of them does differently stands in his Spec (TroupeCast.cs). The game says where somebody is and what he does; this file only says how it looks.
// It leads while one walks, runs, jumps, dodges, takes the weapon up, stands ready, attacks or uses a skill. A parry, a blow taken, a ride stay with Fighter and Rig.
// The weapon hangs on the palm of the right hand, and the left hand is led to where it holds the grip, whatever the steering does to the body: so nothing floats.
// The machine is the one of Waltz.cs, Umbra.cs and Grace.cs. Some of the movement was made on motion data from mocap.cs.cmu.edu, created with funding from NSF EIA-0196217.
using System;
using System.Collections.Generic;
using UnityEngine;

namespace SpireTest
{
    public partial class Troupe
    {
        // ---- the recordings ----
        public class Mark { public float t; public string k; public Dictionary<string, float> v; public float V(string n, float o = 0) { float x; return v.TryGetValue(n, out x) ? x : o; } }
        public class Clip
        {
            public string id; public int n; public bool loop; public Vector2 way; public float[] gait; public int[] cut, air; public short[][] q; public float[][] h; public float[][] g; public short[][] sq; public float[][] sp; public byte[] con, on; public float g0, g1;
            public bool still, skill, tr, side; public int free, end; public Mark[] fx; short[][] left_;
            /// how many pictures a foot goes on doing what it does at picture i: standing, or on its way (e: 0 right, 1 left)
            public int Lasts(int e, int i) { if (left_ == null) left_ = new short[2][]; if (left_[e] == null) { var o = new short[n]; int b = 1 - e; for (int k = n - 1; k >= 0; k--) o[k] = (short)(k == n - 1 ? (con[k] >> b & 1) == 1 ? 60 : 1 : (con[k + 1] >> b & 1) == (con[k] >> b & 1) ? o[k + 1] + 1 : 1); left_[e] = o; } return left_[e][Mathf.Clamp(i, 0, n - 1)]; }
            /// the way she has come by picture t: x to her right, y ahead
            public Vector2 Way(float t) { t = Mathf.Clamp(t, 0, n - 1); int i = Mathf.Min(n - 2, (int)t); float u = t - i; return new Vector2(g[0][i] + (g[0][i + 1] - g[0][i]) * u, g[1][i] + (g[1][i + 1] - g[1][i]) * u); }
        }
        const int NB = 52; static string[] names; public readonly Spec S_; /* the same for him: his shoulders are wider, his legs longer, and every hand and foot was worked out anew for that */ Dictionary<string, Clip> Mv { get { return man_ ? S_.MVm : S_.MV; } } Vector3[] Js { get { return man_ ? S_.J0m : S_.J0; } } float Leg_ { get { return man_ ? S_.leg0m : S_.leg0; } } bool man_; Clip Own(Clip c) { Clip o; return c != null && man_ && S_.MVm.TryGetValue(c.id, out o) ? o : c; }
        // now and then in a quick turn a robe flew up over her shoulders and stayed there. A hem has no business above the hips: seen there, the cloth begins anew from where it was cut to hang
        static readonly List<Vector3> robe = new List<Vector3>(); int look_; FigureWear hung; int[] hem;
        public void Robe(float dt)
        {
            if (dt <= 0 || --look_ > 0 || !Fine) return; look_ = mode == Do.Move ? 15 : 3; var W = f.wear; if (W == null || W.d.net == null || W.d.corner == null || !W.hang || !W.hang.enabled || W.Fresh) return; var m = W.Cloth; if (!m || m.vertexCount != W.d.corner.Length) return; int hp = ix[0];
            if (hung != W) { hung = W; var l = new List<int>(); for (int i = 0; i < W.d.corner.Length; i += 5) if (W.d.P[W.d.weld[W.d.corner[i]]].y < f.J[hp].y - .22f) l.Add(i); hem = l.ToArray(); } if (hem.Length < 12) return; m.GetVertices(robe); var u = f.rot[hp] * Vector3.up; float at = Vector3.Dot(f.at[hp], u) + .14f; int n = 0; foreach (int i in hem) if (Vector3.Dot(robe[i], u) > at) n++; if (n * 6 > hem.Length) { W.Still(); Robes++; look_ = 12; }
        }
        /// how often that was needed, for tests
        public static int Robes;
        /// for comparisons in tests
        public static bool Off;
        /// the switch
        public static bool On_ = true;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void Begin() { Off = false; known.Clear(); }
        internal static Dictionary<string, Clip> Load(string file, out Vector3[] J0, out float leg0)
        {
            var u = new Unpack(file); if (u.I() != 1) throw new Exception("another form"); int nb = u.I(); names = new string[nb]; for (int i = 0; i < nb; i++) names[i] = u.S(); J0 = new Vector3[nb]; for (int i = 0; i < nb; i++) J0[i] = u.V(); int N = u.I(); var M = new Dictionary<string, Clip>();
            for (int k = 0; k < N; k++)
            {
                var c = new Clip { id = u.S(), n = u.I(), loop = u.I() == 1 }; c.way = new Vector2(u.F(), u.F()); int ng = u.I(); var gt = new float[ng * 2]; for (int i = 0; i < ng * 2; i++) gt[i] = u.F(); c.gait = gt; c.cut = new[] { u.I(), u.I() }; c.air = new[] { u.I(), u.I(), u.I() }; int n = c.n;
                c.q = new short[nb * 4][]; for (int i = 0; i < nb * 4; i++) c.q[i] = Sh(u, n); c.h = new float[3][]; for (int i = 0; i < 3; i++) c.h[i] = Fl(u, n, 1e-4f); c.g = new float[2][]; for (int i = 0; i < 2; i++) c.g[i] = Fl(u, n, 5e-4f);
                c.sq = new short[8][]; c.sp = new float[6][]; for (int i = 0; i < 4; i++) c.sq[i] = c.sq[4 + i] = Sh(u, n); for (int i = 0; i < 3; i++) c.sp[i] = c.sp[3 + i] = Fl(u, n, 1e-4f); Fl(u, n, 1); Fl(u, n, 1); c.con = u.Bytes(n); c.on = u.Bytes(n);
                if (ng > 1) { float a = 0, b = 0; for (int i = ng - 1; i >= 0; i--) if (gt[i * 2 + 1] < .25f) a = gt[i * 2]; else b = gt[i * 2]; if (b < a) b += n; c.g0 = a; c.g1 = b; }
                string bare = c.id.StartsWith("a_") ? c.id.Substring(2) : c.id; c.still = bare == "idle" || bare == "guard" || bare == "draw" || bare == "sheathe";
                if (u.I() == 1) { c.skill = true; c.free = u.I(); c.end = u.I(); c.tr = u.I() == 1; }
                c.fx = new Mark[u.I()]; for (int i = 0; i < c.fx.Length; i++) { var e = new Mark { t = u.F(), k = u.S(), v = new Dictionary<string, float>() }; int m = u.I(); for (int j = 0; j < m; j++) { string s = u.S(); e.v[s] = u.F(); } c.fx[i] = e; }
                M[c.id] = c;
            }
            int L = Array.IndexOf(names, "LeftUpperLeg"), F = Array.IndexOf(names, "LeftFoot"); leg0 = J0[L].y; foreach (string a in new[] { "", "a_" }) { var j = M[a + "jump"]; Set(j, j.air[2] + 5, j.n - 2); foreach (string b in new[] { "dash", "dashL" }) if (M.TryGetValue(a + b, out j)) { if (M.ContainsKey(a + "dashL")) { j.side = true; Set(j, 36, j.n - 3); } else Set(j, j.cut[1] - 1, j.cut[1] - 1); } j = M[a + "bstep"]; Set(j, j.cut[1] - 14, j.cut[1] + 40); j = M[a + "stop"]; Set(j, 94, 200); } return M;
        }
        static void Set(Clip c, int free, int end) { c.free = free; c.end = Mathf.Min(end, c.n - 2); }
        static short[] Sh(Unpack u, int n) { var d = u.Deltas(n, true); var a = new short[n]; for (int i = 0; i < n; i++) a[i] = (short)d[i]; return a; }
        static float[] Fl(Unpack u, int n, float k) { var d = u.Deltas(n, true); var a = new float[n]; for (int i = 0; i < n; i++) a[i] = d[i] * k; return a; }

        // ---- which recording belongs to which move of the game (TroupeCast.cs) ----
        /// the recording of a move, or nothing if it has none. row: the how manieth attack in a row
        public static Clip Skill(string move, int row = 0) { Row r = Rows_(move); Clip c; if (r == null || !r.s.Ready) return null; var F = r.s.four; if (F != null && row > 1 && Array.IndexOf(r.s.swap, move) >= 0 && r.s.MV.TryGetValue(F[row % F.Length], out c)) return c; return r.s.MV.TryGetValue(r.clip, out c) ? c : null; }
        /// from the seconds of the move to the pictures of its recording, and back
        public static float Picture(string move, float t) { var r = Rows_(move); if (r == null) return t * 60; var T = r.t; int n = T.Length; if (t >= T[n - 1]) return r.f[n - 1] + (t - T[n - 1]) * r.After; int i = 1; while (t > T[i]) i++; return r.f[i - 1] + (r.f[i] - r.f[i - 1]) * (t - T[i - 1]) / Mathf.Max(1e-4f, T[i] - T[i - 1]); }
        public static float Seconds(string move, float f) { var r = Rows_(move); if (r == null) return f / 60; var F = r.f; int n = F.Length; if (f >= F[n - 1]) return r.t[n - 1] + (f - F[n - 1]) / r.After; int i = 1; while (f > F[i]) i++; return r.t[i - 1] + (r.t[i] - r.t[i - 1]) * (f - F[i - 1]) / Mathf.Max(1e-4f, F[i] - F[i - 1]); }

        // ---- one body ----
        class Pose
        {
            public readonly Quaternion[] q = new Quaternion[NB]; public Vector3 h; public readonly Quaternion[] sq = new Quaternion[2]; public readonly Vector3[] sp = new Vector3[2]; /* the staff, seen from the right hand; 1 is the same once more */ public readonly bool[] hand = new bool[2]; public int con; public bool still; /* where the left palm lies on the weapon, how that hand is turned there, and whether it holds it at all */ public Vector3 l; public Quaternion lq = Quaternion.identity; public float lw;
            public void From(Pose o) { Array.Copy(o.q, q, NB); h = o.h; for (int i = 0; i < 2; i++) { sq[i] = o.sq[i]; sp[i] = o.sp[i]; hand[i] = o.hand[i]; } con = o.con; still = o.still; l = o.l; lq = o.lq; lw = o.lw; }
        }
        public readonly Figure f; BodyData had; int[] ix = new int[NB], up = new int[NB]; Vector3[] J = new Vector3[NB]; float K = 1; static readonly int[] HN = new int[2], TOE = new int[2]; static readonly int[][] LG = { new int[3], new int[3] }; static bool[] small, upperB; static int iUpper, iChest, iNeck, iHead;
        readonly Pose P = new Pose(), tmp = new Pose(), prev = new Pose(), prv2 = new Pose(), over = new Pose(); int seen; /* how many pictures lie in prev and prv2 */ float lastDt = 1 / 60f;
        readonly Quaternion[] R = new Quaternion[NB]; readonly Vector3[] A = new Vector3[NB]; readonly Quaternion[] SQ = new Quaternion[2]; readonly Vector3[] SP = new Vector3[2];
        // the difference between the old and the new movement: it is carried along and dies out, speed included
        readonly Vector3[] oq = new Vector3[NB], ov = new Vector3[NB]; Vector3 oh, ohv; readonly Vector3[] osq = new Vector3[2], osp = new Vector3[2]; float ot = 9, fade = .18f; bool jump;
        enum Do { Move, Act, Air } Do mode; Clip clip; float t, ph, idle, st, held, dashT = -1, dashFrom, dashLen, rate = 1; Vector3 vs, last; Vector2 lean, lv, sway, sv; float dip, dv, yr, twist, step, lastYaw, lastUpV, since, lastY; bool placed, onAir, was; enum Sw { Away, Draw, Guard, Put } Sw sw; bool swKnown; float calm = 9;
        readonly Dictionary<string, float> w = new Dictionary<string, float>(); static readonly string[] Tree = { "idle", "walk", "run", "sprint", "runL", "runR", "back", "backL", "backR" };
        readonly Vector2?[] locks = new Vector2?[2]; readonly Vector3[] lo = new Vector3[2]; readonly float[] stp = new float[2], st0 = { 1, 1 }, offT = new float[2], dy = new float[2], gh = { float.NaN, float.NaN }, edge = new float[2], bl = new float[2]; readonly Vector2[] tilt = new Vector2[2]; readonly Quaternion[] tl = { Quaternion.identity, Quaternion.identity }; Vector3 ex; /* so much faster over the ground than the recording of a skill goes, metres a second: steered, stretched or held up */ Clip wayOf; float wayT; float pel; readonly Vector3[] TT = new Vector3[2]; readonly float[] ow = new float[9];
        /// what is told before every picture
        public bool Free, Steps, Side, Stand, Busy, Armed; public float Up, UpV; public string Blow; public float BlowT; public float? Asked; public bool Fine = true; /// the how manieth attack in a row, if the hero knows it
        public int? RowIs;
        int row; string blowWas; float blowTWas, sinceBlow = 9;
        /// does this file lead the body just now, and how much of it is left when it stops leading
        public bool On { get; private set; } public float Weight { get; private set; }

        public Troupe(Figure f, Spec c) { S_ = c; this.f = f; Measure(); foreach (var k in Tree) w[k] = 0; w["idle"] = 1; }
        void Measure()
        {
            man_ = !f.body.female; for (int i = 0; i < NB; i++) ix[i] = f.body.Bone(names[i]); for (int i = 0; i < NB; i++) { int u = f.body.up[ix[i]]; up[i] = u < 0 ? -1 : Array.IndexOf(ix, u); }
            if (small == null || had == null) { small = new bool[NB]; upperB = new bool[NB]; for (int i = 0; i < NB; i++) { string n = names[i]; small[i] = n.Contains("Proximal") || n.Contains("Intermediate") || n.Contains("Distal") || n.Contains("Hand"); upperB[i] = i > 0 && !n.Contains("Leg") && !n.Contains("Foot") && !n.Contains("Toes"); } for (int s = 0; s < 2; s++) { string S = s == 0 ? "Right" : "Left"; HN[s] = Array.IndexOf(names, S + "Hand"); TOE[s] = Array.IndexOf(names, S + "Toes"); LG[s][0] = Array.IndexOf(names, S + "UpperLeg"); LG[s][1] = Array.IndexOf(names, S + "LowerLeg"); LG[s][2] = Array.IndexOf(names, S + "Foot"); } iUpper = Array.IndexOf(names, "UpperChest"); iChest = Array.IndexOf(names, "Chest"); iNeck = Array.IndexOf(names, "Neck"); iHead = Array.IndexOf(names, "Head"); }
            had = f.body;
        }

        // ---- small sums ----
        static float Ease(float x) { x = Mathf.Clamp01(x); return x * x * (3 - 2 * x); }
        static float Wrap(float a) { return a - Mathf.PI * 2 * Mathf.Round(a / (Mathf.PI * 2)); }
        static float Per(float k, float dt) { return 1 - Mathf.Pow(1 - k, dt * 60); } // so much of the way in a sixtieth of a second
        static Quaternion Yaw(float a) { return Quaternion.Euler(0, a * Mathf.Rad2Deg, 0); }
        static Quaternion Ex(Vector3 v) { float a = v.magnitude; if (a < 1e-7f) return Quaternion.identity; float s = Mathf.Sin(a / 2) / a; return new Quaternion(v.x * s, v.y * s, v.z * s, Mathf.Cos(a / 2)); }
        static Vector3 Log(Quaternion q) { if (q.w < 0) q = new Quaternion(-q.x, -q.y, -q.z, -q.w); var v = new Vector3(q.x, q.y, q.z); float s = v.magnitude; return s < 1e-7f ? v * 2 : v * (2 * Mathf.Atan2(s, q.w) / s); }
        static Quaternion Mix(Quaternion a, Quaternion b, float u) { float s = Quaternion.Dot(a, b) < 0 ? -u : u, k = 1 - u; var q = new Quaternion(a.x * k + b.x * s, a.y * k + b.y * s, a.z * k + b.z * s, a.w * k + b.w * s); return Norm(q); }
        static Quaternion Norm(Quaternion q) { float l = 1 / Mathf.Sqrt(q.x * q.x + q.y * q.y + q.z * q.z + q.w * q.w); return new Quaternion(q.x * l, q.y * l, q.z * l, q.w * l); }
        static Quaternion Inv(Quaternion q) { return new Quaternion(-q.x, -q.y, -q.z, q.w); }
        static Quaternion Read(short[][] q, int i, int a, int b, float u) { return Mix(new Quaternion(q[i][a], q[i + 1][a], q[i + 2][a], q[i + 3][a]), new Quaternion(q[i][b], q[i + 1][b], q[i + 2][b], q[i + 3][b]), u); }
        static Vector3 Clamp(Vector3 v, float m) { return new Vector3(Mathf.Clamp(v.x, -m, m), Mathf.Clamp(v.y, -m, m), Mathf.Clamp(v.z, -m, m)); }

        // a pose out of a recording
        void Sample(Clip m, float t, Pose o)
        {
            int n = m.n; t = m.loop ? Mathf.Repeat(t, n) : Mathf.Clamp(t, 0, n - 1); int a = Mathf.Min(n - 1, (int)t), b = m.loop ? (a + 1) % n : Mathf.Min(n - 1, a + 1), c; float u = t - a; c = u < .5f ? a : b; for (int i = 0; i < NB; i++) o.q[i] = Read(m.q, i * 4, a, b, u); o.h = new Vector3(m.h[0][a] * (1 - u) + m.h[0][b] * u, m.h[1][a] * (1 - u) + m.h[1][b] * u, m.h[2][a] * (1 - u) + m.h[2][b] * u); o.con = m.con[c]; o.still = m.still;
            for (int s = 0; s < 2; s++)
            {
                int k = 1 - s; var qw = Read(m.sq, k * 4, a, b, u); var p = new Vector3(m.sp[k * 3][a] * (1 - u) + m.sp[k * 3][b] * u, m.sp[k * 3 + 1][a] * (1 - u) + m.sp[k * 3 + 1][b] * u, m.sp[k * 3 + 2][a] * (1 - u) + m.sp[k * 3 + 2][b] * u); Quaternion r; Vector3 at;
                if (s > 0) { o.sq[1] = o.sq[0]; o.sp[1] = o.sp[0]; o.hand[1] = true; continue; } Chainq(o, HN[0], out r, out at); var iw = Inv(qw); o.sq[0] = Inv(r) * qw; o.sp[0] = iw * (at + r * PalmR - p); o.hand[0] = true; o.lw = 0; if (!S_.two) continue;
                Chainq(o, HN[1], out r, out at); o.l = iw * (at + r * PalmL - p); o.lq = iw * r; o.lw = S_.Holds(ref o.l) * ((m.on[c] & 1) == 0 || !S_.lets ? 1 : 0);
            }
        }
        static readonly Vector3 PalmR = new Vector3(.0815f, -.0337f, .011f), PalmL = new Vector3(-.0815f, -.0337f, .011f);
        // where a joint of a pose lies in the body the recording was made with
        readonly int[] line = new int[24]; void Chainq(Pose o, int j, out Quaternion r, out Vector3 at) { int n = 0; for (int i = j; i > 0; i = up[i]) line[n++] = i; r = o.q[0]; at = o.h; while (n-- > 0) { int i = line[n]; at += r * (Js[i] - Js[up[i]]); r = r * o.q[i]; } }
        void Blend(Pose o, Pose b, float u, float wb, ref float most) { for (int i = 0; i < NB; i++) o.q[i] = Mix(o.q[i], b.q[i], u); o.h = Vector3.Lerp(o.h, b.h, u); for (int s = 0; s < 2; s++) if (o.hand[s] == b.hand[s]) { o.sq[s] = Mix(o.sq[s], b.sq[s], u); o.sp[s] = Vector3.Lerp(o.sp[s], b.sp[s], u); } { float x = o.lw * (1 - u), y = b.lw * u, k = x + y > 1e-4f ? y / (x + y) : u; o.l = Vector3.Lerp(o.l, b.l, k); o.lq = Mix(o.lq, b.lq, k); o.lw = x + y; } if (o.still || wb > most) { o.con = b.con; most = wb; o.still = false; } }

        Clip Get(string id) { Clip c; if (sw == Sw.Guard && Mv.TryGetValue("a_" + id, out c)) return c; return Mv[id]; }
        Clip Now(Clip c) { Clip d; return c.skill || sw != Sw.Guard || c.id.StartsWith("a_") || !Mv.TryGetValue("a_" + c.id, out d) ? c : d; }
        static float At(Clip m, float ph) { ph = Mathf.Repeat(ph, 1); return ph < .5f ? m.g0 + (m.g1 - m.g0) * ph * 2 : m.g1 + (m.g0 + m.n - m.g1) * (ph - .5f) * 2; }
        float Phase(Pose o) { var m = Get("run"); float best = 1e9f, f = 0; for (int k = 0; k < 24; k++) { int a = (int)Mathf.Repeat(At(m, k / 24f), m.n); float d = 0; for (int s = 0; s < 2; s++) foreach (int j in LG[s]) d += 1 - Mathf.Abs(Quaternion.Dot(o.q[j], Read(m.q, j * 4, a, a, 0))); if (d < best) { best = d; f = k / 24f; } } return f; }
        float Fit(Pose o, Clip m, int a, int b) { float best = 1e9f; int f = a; for (int t = a; t <= b; t++) { float d = 0; for (int s = 0; s < 2; s++) foreach (int j in LG[s]) d += 1 - Mathf.Abs(Quaternion.Dot(o.q[j], Read(m.q, j * 4, t, t, 0))); if (d < best) { best = d; f = t; } } return f; }

        void Turnover(float k) { fade = k; jump = true; }
        void Go(Do m, Clip c, float at, float k) { mode = m; clip = c; t = at; Turnover(k); }
        void Settle(float p = -1, float k = .2f) { mode = Do.Move; clip = null; dashT = -1; if (p >= 0) ph = p; Turnover(k); }
        // ---- she comes to a stop out of a run: the recording says how far she still slides ----
        /// wants: somebody steers. The way in metres a second, or false when the game's own way of stopping holds
        public bool Coast(bool wants, bool aside, float yaw, float speed, out Vector3 v)
        {
            v = Vector3.zero; bool on = mode == Do.Act && clip != null && clip.id.EndsWith("stop"); if (!On || !S_.Ready) return false;
            if (!on) { if (wants || aside || mode != Do.Move || held < .35f || speed < 4.3f || Up > .02f || Mathf.Abs(Wrap(Mathf.Atan2(vs.x, vs.z) - yaw)) > .5f) return false; var m = Mv["stop"]; float a = Fit(prev, m, 54, 66); Go(Do.Act, m, a, .17f); rate = 1.15f; held = 0; }
            if (wants) { Settle(Phase(prev)); return false; } if (t >= clip.free) return false;
            var d = (clip.Way(t + 1) - clip.Way(t)) * 60 * rate * K * f.size; if (speed > 0) { float s = d.magnitude, m = speed * 1.02f; if (s > m) d *= m / s; } v = Yaw(yaw) * new Vector3(d.x, 0, d.y); return true;
        }

        static float Ground(float x, float z, float y) { float g = Wild.Y(x, z); return Mathf.Abs(g - y) > .55f ? y : g; }
        void Slope(float x, float z, float y, out float g, out float a, out float b) { g = Ground(x, z, y); a = b = 0; if (!Wild.On && !Cave.On || !Fine) return; const float e = .07f; a = (Ground(x, z + e, y) - Ground(x, z - e, y)) / (2 * e); b = (Ground(x + e, z, y) - Ground(x - e, z, y)) / (2 * e); if (Mathf.Abs(a) > .9f || Mathf.Abs(b) > .9f) a = b = 0; }

        /// one picture. p: her place on the ground, yaw: where she looks. was: the body as the others have laid it, for the moment in which this file takes over
        public void Step(Vector3 p, float yaw, float dt)
        {
            if (f.body != had) Measure(); for (int i = 0; i < NB; i++) J[i] = f.J[ix[i]]; float S = f.size; K = J[LG[1][0]].y / Leg_; if (dt <= 0) { On = was; return; } dt = Mathf.Min(dt, .1f);
            // ---- how she really moves
            var d = p - last; d.y = 0; bool far = !placed || d.magnitude > 1.4f; var v = far ? vs : d / dt; float dyaw = placed ? Wrap(lastYaw - yaw) : 0; if (far) { Loose(); if (!placed) vs = Vector3.zero; } var v0 = vs; vs = Vector3.Lerp(vs, v, 1 - Mathf.Exp(-24 * dt)); last = p; lastYaw = yaw; float moved = far ? 0 : d.magnitude, sp = vs.magnitude, raw = moved / dt; since += dt; placed = true;
            // ---- who leads
            sinceBlow += dt; bool fresh = Blow != null && (Blow != blowWas || BlowT < blowTWas - .03f); if (Blow != null && (Blow == "h1" || Blow == "h2")) { if (fresh) row = RowIs ?? (sinceBlow > .75f ? 0 : row + 1); sinceBlow = 0; } else if (fresh) row = 0; blowWas = Blow; blowTWas = BlowT;
            Clip sk = Own(Skill(Blow, row)); float BT = sk != null ? Mathf.Min(sk.n - 1, Picture(Blow, BlowT)) : 0; if (Asked.HasValue && Blow == null) { dashT = 0; dashFrom = Asked.Value; } Asked = null; bool other = Blow != null && sk == null; bool lead = sk != null || !other && (Free || Steps || Stand || dashT >= 0 && Busy); if (sk == null && dashT < 0 && Busy && !Steps) lead = false; if (other) dashT = -1;
            // ---- the staff wakes and goes to sleep
            if (Blow != null || Side || Busy || !lead) calm = 0; else calm += dt; bool Armed = this.Armed && (!S_.rest || calm < 4); if (!swKnown) { swKnown = true; sw = Armed ? Sw.Guard : Sw.Away; } if (Armed && (sw == Sw.Away || sw == Sw.Put)) { sw = Sw.Draw; st = 0; Turnover(.16f); } else if (!Armed && (sw == Sw.Guard || sw == Sw.Draw)) { sw = Sw.Put; st = 0; Turnover(.45f); }
            if (Blow != null && sw != Sw.Guard) { sw = Sw.Guard; Turnover(.12f); } if (sw == Sw.Draw) { st += 60 * dt * S_.wake; if (st >= Mv["draw"].n - 34) { sw = Sw.Guard; st = 0; idle = 0; Turnover(.5f); } } else if (sw == Sw.Put) { st += 60 * dt * 1.25f; if (st >= Mv["sheathe"].n - 24) { sw = Sw.Away; Turnover(.3f); } }
            if (!lead) { Weight = other ? 0 : Mathf.Max(0, Weight - dt / .16f); On = false; was = false; if (mode != Do.Move) { mode = Do.Move; clip = null; dashT = -1; } if (Weight <= 0) { locks[0] = locks[1] = null; return; } }
            else { if (!On && Weight <= 0) { mode = Do.Move; clip = null; if (dashT < 0 && sk == null && Up <= .02f) { ph = Phase(prev); foreach (var k in Tree) w[k] = 0; } onAir = false; Turnover(.2f); } On = was = true; Weight = 1; }
            if (Mathf.Abs(dyaw) > Mathf.Max(.30f, 13 * dt)) { var y = Yaw(dyaw); foreach (var o in new[] { prev, prv2 }) { o.q[0] = y * o.q[0]; o.h = y * o.h; } if (!jump) Turnover(.13f); } else yr += (-dyaw / dt - yr) * Per(.18f, dt); 
            // ---- what she does
            bool act = false, root = false; if (sk != null) { if (clip != sk || fresh) Go(Do.Act, sk, BT, .13f); t = BT; act = root = true; onAir = false; dashT = -1; }
            else if (mode == Do.Act && clip != null && clip.skill) Settle(sp > .8f || Steps ? Phase(prev) : 0);
            if (sk == null && lead)
            {
                if (dashT == 0 && S_.side) { Go(Do.Act, Mv[Mathf.Sin(dashFrom) > 0 ? "dash" : "dashL"], 3, .09f); held = 0; onAir = false; }
                else if (dashT == 0) { bool ahead = Mathf.Cos(dashFrom) > .5f; var m = Mv[ahead ? "dash" : "bstep"]; Go(Do.Act, m, ahead ? m.cut[0] - 6 : 25, .09f); dashLen = 0; held = 0; onAir = false; }
                if (dashT >= 0 && clip != null && clip.side) { dashT += dt; t += 60 * dt * SideRate; root = act = true; if (dashT > .1f && !Busy || dashT > .8f) { dashT = -1; rate = 1.1f; } }
                else if (dashT >= 0) { dashT += dt; dashLen += moved; if (clip.id == "dash") t = Mathf.Max(t, Mathf.Min(clip.cut[1] + 2, clip.cut[0] - 6 + dashLen / (.112f * K * S))); else t = Mathf.Min(62, 25 + 37 * Mathf.Clamp01(dashT / .3f)); root = true; act = true; if (dashT > .34f && !Busy || dashT > .5f) { dashT = -1; if (clip.id == "dash") { if (raw > 2) { Settle(Phase(prev), .16f); held = .4f; } else { Go(Do.Act, Mv["stop"], 88, .16f); rate = 1.2f; vs *= .3f; } } } }
                else if (Up > .02f)
                {
                    if (!onAir) { onAir = true; bool run = sp > 2.6f; since = 0; var m = Mv[run ? "leap" : "jump"]; Go(Do.Air, m, UpV > 3 ? m.air[0] : m.air[1], UpV > 3 ? .10f : .2f); dv += UpV > 3 ? .5f : 0; }
                    else if (mode != Do.Air) { var m = Mv[sp > 2.6f ? "leap" : "jump"]; Go(Do.Air, m, m.air[1], .16f); }
                    var c = clip; int a = c.air[0], b = c.air[1], e = c.air[2]; if (UpV > 0) t = Mathf.Max(t, Mathf.Lerp(b, a, Mathf.Pow(Mathf.Clamp01(UpV / 7.2f), .8f))); else { float vl = Mathf.Sqrt(UpV * UpV + 40 * Mathf.Max(0, Up)); t = Mathf.Max(t, Mathf.Lerp(b, e - 1, Mathf.Pow(Mathf.Clamp01(-UpV / Mathf.Max(3, vl)), 1.5f))); }
                }
                else if (mode == Do.Air) { onAir = false; dv -= Mathf.Min(2.4f, Mathf.Max(3, -lastUpV) * .19f); if (sp > 2.2f) Settle(Phase(prev), .16f); else { var m = Mv["jump"]; Go(Do.Act, m, m.air[2], .12f); rate = 1; } }
                else if (mode == Do.Act && clip != null) { act = true; t += 60 * dt * rate; bool stop = clip.id == "stop"; root = stop && t < clip.free; if (t >= clip.end || (stop ? t > clip.free : t > clip.free || sp > 2.5f) && sp > .6f) { Settle(sp > 2 ? Phase(prev) : 0); rate = 1; } }
            }
            lastUpV = UpV; bool air = lead && Up > .02f && sk == null;
            // ---- what the body feels: the push of the ground tilts it, bends lean it in, landings press it down
            var iy = Quaternion.Inverse(Yaw(yaw)); var acc = iy * ((vs - v0) / dt); float fw = Mathf.Clamp(acc.z, -30, 30), side = Mathf.Clamp(acc.x, -30, 30); if (far || root) fw = side = 0; float tf = air || root ? 0 : Mathf.Clamp(Mathf.Atan(fw / 9.81f) * .36f, -.20f, .24f), ts = air || root ? 0 : Mathf.Clamp(Mathf.Atan(side / 9.81f) * .42f, -.33f, .33f); if (sk != null) { var l_ = iy * ex * .036f; tf = Mathf.Clamp(l_.z, -.16f, .18f); ts = Mathf.Clamp(l_.x, -.16f, .16f); }
            for (float left = dt; left > 1e-5f;) { float e = Mathf.Min(left, 1 / 90f); left -= e; lv.x += ((tf - lean.x) * 120 - lv.x * 19) * e; lean.x += lv.x * e; lv.y += ((ts - lean.y) * 120 - lv.y * 19) * e; lean.y += lv.y * e; dv += (-dip * 230 - dv * 21) * e; dip = Mathf.Clamp(dip + dv * e, -.24f, .06f); float f0 = Mathf.Clamp(-side * .011f - yr * .05f, -.32f, .32f), f1 = Mathf.Clamp(fw * .010f, -.32f, .32f); sv.x += ((f0 - sway.x) * 70 - sv.x * 7.5f) * e; sway.x += sv.x * e; sv.y += ((f1 - sway.y) * 70 - sv.y * 7.5f) * e; sway.y += sv.y * e; } twist += (Mathf.Clamp(yr * .055f, -.30f, .30f) - twist) * Per(.16f, dt); if (root) twist *= 1 - Per(.1f, dt);
            { var e_ = Vector3.zero; var ws = sk != null && clip == sk ? sk : mode == Do.Act && clip != null && clip.side ? clip : null; if (ws != null && !far) { if (wayOf == ws && t >= wayT) { var g_ = (ws.Way(t) - ws.Way(wayT)) / dt * K * S; e_ = d / dt - Yaw(yaw) * new Vector3(g_.x, 0, g_.y); } wayOf = ws; wayT = t; ex = Vector3.Lerp(ex, Vector3.ClampMagnitude(e_, 9), 1 - Mathf.Exp(-22 * dt)); } else { wayOf = null; ex = Vector3.zero; } }
            // ---- choose and mix the recordings
            if (mode == Do.Move)
            {
                var loc = iy * vs / (K * S); Weights(loc, dt); float tot = 0; foreach (var k in Tree) { if (w[k] < .015f) w[k] = 0; tot += w[k]; } if (tot <= 0) { w["idle"] = tot = 1; } float fr = 0, mw = 0; var vv = Vector2.zero; foreach (var k in Tree) { float x = w[k] / tot; if (x <= 0 || k == "idle") continue; var m = Mv[k]; mw += x; fr += x * 60 / m.n; vv += m.way * x; } if (mw > .01f) { float r = Mathf.Clamp(new Vector2(loc.x, loc.z).magnitude / Mathf.Max(.3f, vv.magnitude), .62f, 1.7f); if (S_.legs < 1) r = Mathf.Lerp(r, Mathf.Min(.97f, r * S_.legs), Mathf.InverseLerp(2.4f, 4.4f, sp)); /* LEGS: longer, slower strides at a run */ ph = Mathf.Repeat(ph + fr / mw * r * dt, 1); } if (Steps && sp < .5f && w["idle"] > .9f) ph = .06f; idle += 60 * dt; held = sp > 4 ? held + dt : held * (1 - Per(.06f, dt));
                float most = 0, sum = 0; bool begun = false; foreach (var k in Tree) { float x = w[k] / tot; if (x < .002f) continue; Clip m; float at; if (k == "idle") { m = sw == Sw.Draw ? Mv["draw"] : sw == Sw.Put ? Mv["sheathe"] : Get("idle"); at = sw == Sw.Draw || sw == Sw.Put ? st : idle; } else { m = Get(k); at = At(m, ph); } sum += x; if (!begun) { begun = true; Sample(m, at, P); most = x; P.still = P.still && sp > .35f; } else { Sample(m, at, tmp); Blend(P, tmp, x / sum, x, ref most); } }
            }
            else Sample(Now(clip), t, P);
            if (sw == Sw.Draw || sw == Sw.Put) { Sample(Mv[sw == Sw.Draw ? "draw" : "sheathe"], st, over); for (int i = 0; i < NB; i++) if (upperB[i]) P.q[i] = over.q[i]; for (int s = 0; s < 2; s++) { P.sq[s] = over.sq[s]; P.sp[s] = over.sp[s]; P.hand[s] = over.hand[s]; } P.l = over.l; P.lq = over.lq; P.lw = over.lw; }
            Carry(dt); Body(p, yaw, dt, sp, act, air, S); lastDt = dt;
        }
        void Weights(Vector3 v, float dt)
        {
            float S = 0; var o = ow; for (int i = 0; i < Tree.Length; i++) { var pi = i == 0 ? Vector2.zero : Mv[Tree[i]].way; float x = 1; for (int j = 0; j < Tree.Length; j++) if (j != i) { var d = (j == 0 ? Vector2.zero : Mv[Tree[j]].way) - pi; x = Mathf.Min(x, 1 - ((v.x - pi.x) * d.x + (v.z - pi.y) * d.y) / d.sqrMagnitude); } o[i] = x > .02f ? x : 0; S += o[i]; }
            if (S <= 0) { o[v.z > 6 ? 3 : 2] = S = 1; } float k = Per(.2f, dt); for (int i = 0; i < Tree.Length; i++) w[Tree[i]] += (o[i] / S - w[Tree[i]]) * k;
        }
        // the pose goes on from where the body is, with the speed it has
        void Carry(float dt)
        {
            if (jump && seen > 0)
            {
                bool two = seen > 1; for (int i = 0; i < NB; i++) { var c = prev.q[i]; oq[i] = Log(Inv(P.q[i]) * c); ov[i] = two && !small[i] ? Clamp(Log(Inv(prv2.q[i]) * c) / lastDt, 14) : Vector3.zero; } oh = prev.h - P.h; ohv = two ? Clamp((prev.h - prv2.h) / lastDt, 3) : Vector3.zero;
                for (int s = 0; s < 2; s++) { { osq[s] = Log(Inv(P.sq[s]) * prev.sq[s]); osp[s] = prev.sp[s] - P.sp[s]; } } ot = 0;
            }
            jump = false; if (ot < 1)
            {
                float y = 3.6f / fade, e = Mathf.Exp(-y * dt), fs = Mathf.Exp(-9 * dt); for (int i = 0; i < NB; i++) { if (small[i]) oq[i] *= fs; else { var j = ov[i] + oq[i] * y; oq[i] = (oq[i] + j * dt) * e; ov[i] = (ov[i] - j * (y * dt)) * e; } P.q[i] = Norm(P.q[i] * Ex(oq[i])); }
                { var j = ohv + oh * y; oh = (oh + j * dt) * e; ohv = (ohv - j * (y * dt)) * e; P.h += oh; } for (int s = 0; s < 2; s++) { osq[s] *= e; osp[s] *= e; P.sq[s] = P.sq[s] * Ex(osq[s]); P.sp[s] += osp[s]; } ot += dt;
            }
            prv2.From(prev); prev.From(P); seen = Mathf.Min(2, seen + 1);
        }
        /// the body is led by somebody else: what it looks like is remembered, so that this file can go on from there. back: from the world to the figure, without her yaw
        public void Watch(Quaternion fix, Vector3[] at, Quaternion[] rot, Vector3 pr, Quaternion qr, Vector3 pl, Quaternion ql)
        {
            if (f.body != had) return; prv2.From(prev); for (int i = 0; i < NB; i++) { var r = rot[ix[i]]; prev.q[i] = up[i] < 0 ? fix * r : Inv(rot[ix[up[i]]]) * r; } prev.h = fix * at[ix[0]] / K; for (int s = 0; s < 2; s++) { int h = ix[HN[0]]; var iq = Inv(rot[h]); prev.hand[s] = true; prev.sq[s] = iq * (s == 0 ? qr : ql); prev.sp[s] = Inv(s == 0 ? qr : ql) * (at[h] + rot[h] * PalmR - (s == 0 ? pr : pl)); prev.lw = 0;  } seen = Mathf.Min(2, seen + 1); pel *= .8f; step = 0;
            for (int i = 0; i < NB; i++) { R[i] = fix * rot[ix[i]]; A[i] = fix * at[ix[i]]; }
        }
        /// how far a side step has come after so many seconds, 0 to 1
        public const float SideRate = 1.35f; public float SideWay(float s) { var c = Mv["dash"]; float e = c.Way(c.n - 1).x; return Mathf.Abs(e) < .1f ? Mathf.Clamp01(s / .5f) : Mathf.Clamp01((c.Way(3 + s * 60 * SideRate).x - c.Way(3).x) / e); }
        public void Loose() { locks[0] = locks[1] = null; lo[0] = lo[1] = Vector3.zero; gh[0] = gh[1] = float.NaN; dy[0] = dy[1] = 0; stp[0] = stp[1] = 0; step = 0; pel = 0; lastY = float.NaN; }

        // ---- the body on the ground ---- lengths in the measure of the figure, places on the ground in metres
        void Body(Vector3 p, float yaw, float dt, float sp, bool act, bool air, float S)
        {
            var q = P.q; if (sw != Sw.Draw && sw != Sw.Put) { q[iUpper] = q[iUpper] * Ex(new Vector3(0, twist * .45f, 0)); q[iChest] = q[iChest] * Ex(new Vector3(0, twist * .25f, 0)); } q[iNeck] = q[iNeck] * Ex(new Vector3(-lean.x * .35f, twist * .35f, lean.y * .35f)); q[iHead] = q[iHead] * Ex(new Vector3(-lean.x * .35f, twist * .45f, lean.y * .4f));
            // everything is laid out as she looks, the ground is asked in the world
            var Y = Yaw(yaw); var iY = Quaternion.Inverse(Y); var root = Ex(new Vector3(lean.x, 0, 0)) * Ex(new Vector3(0, 0, -lean.y)); var h = P.h * K; h.y += dip * K; float base_ = p.y;
            // a step of the ground under her is taken softly
            if (!air) { if (!float.IsNaN(lastY)) { float e = lastY - p.y; if (Mathf.Abs(e) > .012f && Mathf.Abs(e) < .5f && Mathf.Abs(e) > sp * dt * .75f + .004f) step += e; } lastY = p.y; } else lastY = float.NaN; step *= Mathf.Exp(-dt * 13); step = Mathf.Clamp(step, -.4f, .4f);
            for (int i = 0; i < NB; i++) { int o = up[i]; if (o < 0) { R[i] = root * q[i]; A[i] = root * h; A[i].y += step / S; } else { R[i] = R[o] * q[i]; A[i] = A[o] + R[o] * (J[i] - J[o]); } }
            // ---- feet: a standing foot stays where it stands, and every foot finds its own height
            float low = 0; var T = TT; bool calm = mode == Do.Move && sp < .15f; float exl = act && clip != null && (clip.skill || clip.side) ? ex.magnitude : 0; bool SX = exl > .35f; int now_ = SX ? Mathf.RoundToInt(t) : 0;
            for (int e = 0; e < 2; e++)
            {
                int an = LG[e][2], to = TOE[e]; var ah = Vector3.zero; float till = 1;
                // she goes another way than the recording: the foot is set down ahead of that way, so that she steps and does not slide
                if (SX) { bool st_ = (clip.con[Mathf.Clamp(now_, 0, clip.n - 1)] >> (1 - e) & 1) == 1; int n_ = clip.Lasts(e, now_); if (!st_) till = n_ / 60f; float T_ = Mathf.Min(.20f, (st_ ? n_ : clip.Lasts(e, now_ + n_)) / 60f); ah = ex * Mathf.Min(T_ / 2, .25f / exl); ah.y = 0; }
                bool on = !air && (P.con >> (1 - e) & 1) == 1 && !(stp[e] > 0); var o = Y * A[to] * S; float wx = o.x + p.x, wz = o.z + p.z;
                if (on)
                {
                    if (locks[e] == null) locks[e] = new Vector2(wx + lo[e].x, wz + lo[e].z); var L = locks[e].Value; float dx = L.x - wx, dz = L.y - wz, l = Mathf.Sqrt(dx * dx + dz * dz); offT[e] = calm && l > .09f ? offT[e] + dt : 0;
                    // too far from where the leg wants it: she picks the foot up and sets it down again, one at a time
                    float hz_ = 0; if (SX) { var hp_ = Y * A[LG[e][0]] * S; hz_ = new Vector2(L.x - hp_.x - p.x, L.y - hp_.z - p.z).magnitude; } bool other_ = stp[1 - e] > 0;
                    if (l > (SX ? other_ ? .52f : .36f : .30f) || SX && hz_ > (other_ ? .72f : .60f) * S || offT[e] > .25f && !other_) { locks[e] = null; stp[e] = st0[e] = calm ? .26f : SX ? .12f : .15f; offT[e] = 0; float k = Mathf.Min(1, (SX ? .7f : .34f) / l); lo[e] = l > .9f ? Vector3.zero : new Vector3(dx * k, 0, dz * k); } else lo[e] = new Vector3(dx, 0, dz);
                }
                else locks[e] = null;
                float lift = 0; if (stp[e] > 0) { float N = st0[e], a = Ease(1 - stp[e] / N); stp[e] -= dt; float b = Ease(1 - Mathf.Max(0, stp[e]) / N); lo[e] = ah + (lo[e] - ah) * (a < 1 ? (1 - b) / (1 - a) : 0); lift = (SX ? .055f + .015f * Mathf.Min(4, exl) : .055f) * Mathf.Sin(Mathf.PI * b); if (stp[e] < 0) stp[e] = 0; } else if (locks[e] == null) lo[e] = ah + (lo[e] - ah) * Mathf.Exp(-dt * (SX ? Mathf.Max(15, 2.6f / Mathf.Max(.02f, till)) : 15));
                float x = wx + lo[e].x, z = wz + lo[e].z, bas = p.y + step, g, ga, gb; Slope(x, z, p.y, out g, out ga, out gb);
                if (air) { dy[e] *= 1 - Per(.25f, dt); gh[e] = float.NaN; ga = gb = 0; } else { if (float.IsNaN(gh[e])) gh[e] = bas + dy[e]; float j = g - gh[e]; gh[e] += j * Per(on ? .75f : Mathf.Abs(j) < .05f ? .6f : .35f, dt); dy[e] = Mathf.Clamp(gh[e] - bas, -.40f, .40f); } low = Mathf.Min(low, dy[e]);
                // the sole lies along the ground, turned about the ball of the foot
                float sk = on ? 1 : .55f, kt = Per(on ? .4f : .25f, dt); tilt[e] += (new Vector2(ga, gb) * sk - tilt[e]) * kt; var slope = iY * Quaternion.FromToRotation(Vector3.up, new Vector3(-tilt[e].y, 1, -tilt[e].x)) * Y; tl[e] = slope; var D = iY * new Vector3(lo[e].x, dy[e], lo[e].z) / S; var arm = A[an] - A[to]; var tt = A[to] + D + slope * arm;
                if (!air && Fine)
                {
                    // nothing of the shoe goes into the ground
                    float upn = 0; for (int c = 0; c < 4; c++) { int bn = c < 2 ? an : to; var ofs = c == 0 ? new Vector3(0, -J[an].y, -.045f) : c == 1 ? new Vector3(0, -J[an].y, .05f) : c == 2 ? new Vector3(0, -J[to].y, .085f) : new Vector3(0, -J[to].y, 0); var vv = slope * (R[bn] * ofs); var at = (bn == an ? tt : A[to] + D) + vv; var wd = Y * at * S; float gg = Wild.On || Cave.On ? Ground(wd.x + p.x, wd.z + p.z, gh[e]) : p.y; upn = Mathf.Max(upn, gg - (at.y * S + p.y) + .001f); } edge[e] = Mathf.Max(upn < .42f ? upn : 0, edge[e] * (1 - Per(.2f, dt))); tt.y += edge[e] / S;
                }
                tt.y += lift / S; T[e] = tt;
            }
            if (!air) for (int e = 0; e < 2; e++) { int hp = LG[e][0], kn = LG[e][1], an = LG[e][2]; float M = ((J[kn] - J[hp]).magnitude + (J[an] - J[kn]).magnitude) * .985f; var a = A[hp]; float hz = new Vector2(T[e].x - a.x, T[e].z - a.z).magnitude; if ((P.con >> (1 - e) & 1) == 1 && T[e].y < .3f) low = Mathf.Min(low, Mathf.Max(-.36f, T[e].y + Mathf.Sqrt(Mathf.Max(0, M * M - hz * hz)) - a.y) * S); }
            { float to = air ? 0 : low / S; pel += (to - pel) * Per(to < pel && !air ? .42f : .2f, dt); for (int i = 0; i < NB; i++) A[i].y += pel; }
            for (int e = 0; e < 2; e++)
            {
                // an ankle folds no further than it can: then she comes up on the ball of the foot
                int hp = LG[e][0], kn = LG[e][1], an = LG[e][2], to = TOE[e]; var K0 = A[kn]; Quaternion RH = R[hp], RK = R[kn], RA = R[an], tq = R[to]; float heel = 0; for (int it = 0; it < 5; it++)
                {
                A[kn] = K0; R[hp] = RH; R[kn] = RK; R[an] = RA; var a = A[hp]; float l1 = (J[kn] - J[hp]).magnitude, l2 = (J[an] - J[kn]).magnitude; var d = T[e] - a; float l = d.magnitude, M = l1 + l2; var u = d / Mathf.Max(1e-5f, l); float S0 = .965f * M, E0 = .996f * M; if (l > S0) l = S0 + (E0 - S0) * (1 - Mathf.Exp(-(l - S0) / (E0 - S0))); l = Mathf.Max(l, Mathf.Abs(l1 - l2) + .02f);
                var k = A[kn] - a; k -= u * Vector3.Dot(k, u); if (k.magnitude < .02f) k += R[hp] * new Vector3(0, 0, .05f); k.Normalize(); { var ff = R[hp] * Vector3.forward; ff -= u * Vector3.Dot(ff, u); if (ff.magnitude > .2f) { ff.Normalize(); float c = Vector3.Dot(k, ff); if (c < .6f) k = (k + ff * ((.6f - c) * 1.1f)).normalized; } }
                float ca = Mathf.Clamp((l1 * l1 + l * l - l2 * l2) / (2 * l1 * l), -1, 1), sa = Mathf.Sqrt(1 - ca * ca); var KN = a + (u * ca + k * sa) * l1; var N = a + u * l; var fq = R[an]; R[hp] = Quaternion.FromToRotation(A[kn] - a, KN - a) * R[hp]; var v = R[kn] * (J[an] - J[kn]); R[kn] = Quaternion.FromToRotation(v, N - KN) * R[kn]; A[kn] = KN; A[an] = N; var nq = tl[e] * fq; if (heel > 0) nq = Ex(nq * new Vector3(heel, 0, 0)) * nq; var sh = (N - KN).normalized; float fold = Mathf.Atan2(-Vector3.Dot(sh, nq * Vector3.forward), -Vector3.Dot(sh, nq * Vector3.up)) * Mathf.Rad2Deg;
                if (fold > 37 && it < 4 && heel < 1) { float more = Mathf.Min(.5f, (fold - 35) / 57.3f * .8f); var b_ = nq * (J[to] - J[an]); T[e] += b_ - Ex(nq * new Vector3(more, 0, 0)) * b_; heel += more; continue; }
                R[an] = nq; var tn = heel > 0 ? Ex(nq * new Vector3(-heel * .8f, 0, 0)) * nq : nq; A[to] = N + nq * (J[to] - J[an]); R[to] = tn * Inv(fq) * tq; break;
                }
            }
            // ---- the weapon hangs on the right palm. Where the ground rises, neither end goes into it: hand and weapon turn a little. What a recording drives into level ground goes in
            {
                int o = HN[0]; var qw = R[o] * P.sq[0]; var at = A[o] + R[o] * PalmR - qw * P.sp[0]; if (!air && S_.long_)
                {
                    Func<Quaternion, Vector3, int, float> deep = (qq, aa, e_) => { var tip = aa + qq * (e_ == 0 ? S_.butt : S_.tip); var wd = Y * tip * S; float gg = (Wild.On || Cave.On) && Fine ? Ground(wd.x + p.x, wd.z + p.z, p.y) : p.y; return (gg - p.y) / S - Mathf.Max(0, tip.y); };
                    float f0 = deep(qw, at, 0), f1 = deep(qw, at, 1); int end = f0 > f1 ? 0 : 1; float un = Mathf.Max(0, Mathf.Max(f0, f1)); bl[end] = un > bl[end] ? un : bl[end] * (1 - Per(.1f, dt)); bl[1 - end] *= 1 - Per(.1f, dt);
                    for (int e = 0; e < 2; e++) { if (bl[e] <= .002f) continue; var hd = A[o] + R[o] * PalmR; var way = at + qw * (e == 0 ? S_.butt : S_.tip) - hd; if (way.y > -.05f && bl[e] > .3f) continue; var x = Vector3.Cross(way, Vector3.up); if (x.sqrMagnitude < .01f) continue; var Q = Ex(x.normalized * Mathf.Min(.7f, bl[e] / Mathf.Max(.25f, new Vector2(way.x, way.z).magnitude))); at = hd + Q * (at - hd); qw = Q * qw; }
                    if (bl[0] > .002f || bl[1] > .002f) { var pl = A[o] + R[o] * PalmR; var hq = qw * Inv(P.sq[0]); R[o] = hq; at = A[o] + hq * PalmR - qw * P.sp[0]; Hand_(o, q); }
                }
                // the left hand: it goes where the grip is, and the elbow keeps its side
                if (S_.two)
                {
                    if (hw < .03f) { hl = P.l; hq_ = P.lq; } hw += Mathf.Clamp((P.lw > .5f ? 1 : 0) - hw, -9.6f * dt, 7.2f * dt); if (P.lw > .5f) { float k = Per(.45f, dt); hl = Vector3.Lerp(hl, P.l, k); hq_ = Mix(hq_, P.lq, k); }
                    if (hw > .001f)
                    {
                        float e = Ease(hw); int hn = HN[1], fo = up[hn], u = up[fo]; var RT = Mix(R[hn], qw * hq_, e); var T_ = Vector3.Lerp(A[hn], at + qw * hl - RT * PalmL, e); var a = A[u]; float l1 = (J[fo] - J[u]).magnitude, l2 = (J[hn] - J[fo]).magnitude; var d = T_ - a; float l = Mathf.Min(d.magnitude, (l1 + l2) * .998f); var U = d.normalized; var k = A[fo] - a; k -= U * Vector3.Dot(k, U); if (k.magnitude < .015f) k += R[u] * new Vector3(0, -.05f, -.03f); k -= U * Vector3.Dot(k, U); k.Normalize(); float ca = Mathf.Clamp((l1 * l1 + l * l - l2 * l2) / (2 * l1 * l), -1, 1), sa = Mathf.Sqrt(1 - ca * ca);
                        var K_ = a + (U * ca + k * sa) * l1; var N = a + U * l; R[u] = Quaternion.FromToRotation(A[fo] - a, K_ - a) * R[u]; R[fo] = Quaternion.FromToRotation(A[hn] - A[fo], N - K_) * R[fo]; A[fo] = K_; A[hn] = N; R[hn] = RT; Hand_(hn, q); Off_ = (N + RT * PalmL - at - qw * hl).magnitude;
                    }
                }
                /* thrown: it flies by itself until it is back in the hand (GraveInk.cs) */ if (S_.lets && Fight.T - looseT < .06f && Fight.T >= looseT) { qw = Quaternion.Inverse(Y) * Quaternion.Euler(0, looseA * Mathf.Rad2Deg, 90); at = Quaternion.Inverse(Y) * (loose - p) / S - qw * new Vector3(0, 0, .5f); }
                SQ[0] = SQ[1] = qw; SP[0] = SP[1] = at;
            }
        }
        public Vector3 loose; public float looseT = -9, looseA; float hw; Vector3 hl; Quaternion hq_ = Quaternion.identity; /// how far the left palm is from the grip it holds, for tests
        public float Off_;
        // the fingers go with their hand
        void Hand_(int o, Quaternion[] q) { for (int i = 0; i < NB; i++) { int j = up[i]; while (j >= 0 && j != o) j = up[j]; if (j == o) { R[i] = R[up[i]] * q[i]; A[i] = A[up[i]] + R[up[i]] * (J[i] - J[up[i]]); } } }
        /// hands over what was worked out. fix: from her yaw to the space of the figure
        public void Give(Quaternion fix, Vector3[] at, Quaternion[] rot) { float k = Weight; /* the figure itself is already as high as she jumps */ if (k >= 1) for (int i = 0; i < NB; i++) { rot[ix[i]] = fix * R[i]; at[ix[i]] = fix * A[i]; } else { k = Ease(k); at[ix[0]] = Vector3.Lerp(at[ix[0]], fix * A[0], k); for (int i = 0; i < NB; i++) rot[ix[i]] = Quaternion.Slerp(rot[ix[i]], fix * R[i], k); for (int i = 1; i < rot.Length; i++) f.Chain(i); } }
        public void Weapon(Quaternion fix, out Vector3 p, out Quaternion q) { p = fix * SP[0]; q = fix * SQ[0]; }
        /// a place on the weapon, in the space of the figure without the yaw
        public Vector3 On_Weapon(Vector3 v) { return SP[0] + SQ[0] * v; } public Vector3 Mouth { get { return A[iHead] + R[iHead] * new Vector3(0, -.010f, .106f); } } public Vector3 Head { get { return A[iHead] + R[iHead] * new Vector3(0, .05f, .09f); } }
        /// the middle of a palm (0 right, 1 left), in the space of the figure without her yaw
        public Vector3 Palm(int s) { return A[HN[s]] + R[HN[s]] * (s == 0 ? PalmR : PalmL); }
        /// which way her hips look, seen from where she faces
        public float Facing { get { var v = R[0] * Vector3.forward; return Mathf.Atan2(v.x, v.z); } }
        /// the recording she is in, and how far
        public Clip Doing { get { return On && mode != Do.Move ? clip : null; } } public bool Awake { get { return On && sw == Sw.Guard; } } public float Going { get { return vs.magnitude; } } public float Frame { get { return t; } }
        public string Ground_ { get { return "pelvis " + (pel * 100).ToString("0") + " step " + (step * 100).ToString("0") + " dip " + (dip * 100).ToString("0") + " h " + (P.h.y * 100).ToString("0") + " con " + P.con + " dy " + (dy[0] * 100).ToString("0") + "/" + (dy[1] * 100).ToString("0") + " off " + (lo[0].magnitude * 100).ToString("0") + "/" + (lo[1].magnitude * 100).ToString("0") + " walk " + w["walk"].ToString("0.0"); } } public string State { get { return mode + " " + (clip != null ? clip.id + " " + t.ToString("0") : w["idle"].ToString("0.0")) + " " + sw + " " + Weight.ToString("0.0"); } }
    }

    public partial class Rig
    {
        /// for the classes of TroupeCast.cs what waltz is for the Blade Dancer. Only for who carries the weapon of his class: many of the townsfolk are laid out as somebody too
        public Troupe troupe; Quaternion fixT = Quaternion.identity; readonly TroupeInk tink = new TroupeInk(); float floorT, airT, airVT; bool shownT;
        void TroupeIn(float dt)
        {
            var sp = Troupe.Of(cls); if (sp == null || man == null || arms.Count == 0 || !sp.Ready || !man.body.female && !sp.Men) { if (troupe != null) { troupe = null; tink.Stop(); ShowTool(false); } return; } if (troupe == null || troupe.f != man || troupe.S_ != sp) troupe = new Troupe(man, sp);
            var w = troupe; w.Free = Free; w.Steps = Steps; w.Side = Side; w.Stand = Ready; w.Busy = Busy; w.Up = Mathf.Max(0, Up); w.UpV = UpV;
            if (Air && Up <= 0 && !Mine) { float h = Mathf.Max(0, root.position.y - floorT); if (dt > 0) airVT = Mathf.Lerp(airVT, (h - airT) / dt, 1 - Mathf.Exp(-30 * dt)); airT = h; w.Up = h; w.UpV = airVT; w.Steps |= Blow == null; } else { floorT = root.position.y - w.Up; airT = 0; airVT = 7; }
            w.Blow = Blow; w.BlowT = BlowT; w.Armed = armed; var P = Fight.P; w.RowIs = P != null && P.rig == this ? P.Row : (int?)null; if (asked.HasValue) w.Asked = asked; w.Fine = Mine || !man.plain; if (Troupe.Skill(Blow) != null || Blow == null && (Free || Steps || Ready || w.Asked.HasValue)) { Free = Steps = Ready = false; } asked = null;
        }
        void ShowTool(bool on) { if (shownT == on) return; shownT = on; foreach (var r in arms) if (r) r.enabled = Seen(r); }
        void TroupeOut(float dt)
        {
            var w = troupe; if (w == null) return; var f = man; float S = f.size; var fwd = root.rotation * Vector3.forward; float yaw = Mathf.Atan2(fwd.x, fwd.z); fixT = Quaternion.Inverse(root.rotation) * Quaternion.Euler(0, yaw * Deg, 0); var g = root.position - new Vector3(0, w.Up, 0); w.Step(g, yaw, dt); float k = w.Weight; var b_ = b[11];
            if (k > 0) { w.Give(fixT, f.at, f.rot); Vector3 p; Quaternion q; w.Weapon(fixT, out p, out q); p = root.TransformPoint(p * S); q = root.rotation * q; if (k < 1) { p = Vector3.Lerp(b_.position, p, k); q = Quaternion.Slerp(b_.rotation, q, k); } b_.SetPositionAndRotation(p, q); }
            // walking about, the weapon stays in the hand or on the shoulder; on a chair, a horse or in the water it is not there
            ShowTool(k >= 1 && !(Folk.Sitting != null && root.name == "hero")); w.Robe(dt); tink.Tick(this, w, g, yaw, dt);
            if (k >= 1) { if (fighter != null && mine == f.rot) { fighter.Seen(); fighter.Forget(); } Laid(false); }
            else if (k <= 0) { var ir = Quaternion.Inverse(root.rotation); var sp = root.InverseTransformPoint(b_.position) / S; var sq = ir * b_.rotation; w.Watch(Quaternion.Inverse(fixT), f.at, f.rot, sp, sq, sp, sq); }
        }
    }
}
