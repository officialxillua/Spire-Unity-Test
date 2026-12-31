// How the Blade Dancer moves: recordings of a whole body (Resources/SpirePeople/dance.bytes), one flowing into the next, her feet on the ground, both sabres at her left hip or in her hands.
// The game says where she is and what she does; this file only says how it looks. It leads while she walks, runs, jumps, dashes, draws, stands armed or uses a skill. Her plain blows, a parry, a ride stay with Fighter and Rig.
// Some of the movement was made on motion data from mocap.cs.cmu.edu, created with funding from NSF EIA-0196217.
using System;
using System.Collections.Generic;
using UnityEngine;

namespace SpireTest
{
    public class Waltz
    {
        // ---- the recordings ----
        public class Cut { public int t; public bool left, heavy; public Vector3[] a, b; }
        public class Mark { public float t; public string k; public Vector3 at; public Dictionary<string, float> v; public float V(string n, float o = 0) { float x; return v.TryGetValue(n, out x) ? x : o; } }
        public class Clip
        {
            public string id; public int n; public bool loop; public Vector2 way; public float[] gait; public int[] cut, air; public short[][] q; public float[][] h; public float[][] g; public short[][] sq; public float[][] sp; public byte[] con, on; public float g0, g1;
            public bool still, skill, tr; public int free, end, gone0, gone1; public Vector2[] tg; public Cut[] cuts; public Mark[] fx; short[][] left_;
            /// how many pictures a foot goes on doing what it does at picture i: standing, or on its way (e: 0 right, 1 left)
            public int Lasts(int e, int i) { if (left_ == null) left_ = new short[2][]; if (left_[e] == null) { var o = new short[n]; int b = 1 - e; for (int k = n - 1; k >= 0; k--) o[k] = (short)(k == n - 1 ? (con[k] >> b & 1) == 1 ? 60 : 1 : (con[k + 1] >> b & 1) == (con[k] >> b & 1) ? o[k + 1] + 1 : 1); left_[e] = o; } return left_[e][Mathf.Clamp(i, 0, n - 1)]; }
            /// the way she has come by picture t: x to her right, y ahead
            public Vector2 Way(float t) { t = Mathf.Clamp(t, 0, n - 1); int i = Mathf.Min(n - 2, (int)t); float u = t - i; return new Vector2(g[0][i] + (g[0][i + 1] - g[0][i]) * u, g[1][i] + (g[1][i + 1] - g[1][i]) * u); }
        }
        const int NB = 52; static Dictionary<string, Clip> MV; static bool tried; static string[] names; static Vector3[] J0; static float leg0;
        public static bool Ready { get { if (!tried) { tried = true; try { Load(); } catch (Exception e) { MV = null; Debug.LogError("Spire: the movement of the Blade Dancer could not be read. " + e.Message); } } return MV != null && !Off; } }
        /// for comparisons in tests
        public static bool Off;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void Begin() { Off = false; }
        static void Load()
        {
            var u = new Unpack("dance"); if (u.I() != 1) throw new Exception("another form"); int nb = u.I(); names = new string[nb]; for (int i = 0; i < nb; i++) names[i] = u.S(); J0 = new Vector3[nb]; for (int i = 0; i < nb; i++) J0[i] = u.V(); int N = u.I(); var M = new Dictionary<string, Clip>();
            for (int k = 0; k < N; k++)
            {
                var c = new Clip { id = u.S(), n = u.I(), loop = u.I() == 1 }; c.way = new Vector2(u.F(), u.F()); int ng = u.I(); var gt = new float[ng * 2]; for (int i = 0; i < ng * 2; i++) gt[i] = u.F(); c.gait = gt; c.cut = new[] { u.I(), u.I() }; c.air = new[] { u.I(), u.I(), u.I() }; int n = c.n;
                c.q = new short[nb * 4][]; for (int i = 0; i < nb * 4; i++) c.q[i] = Sh(u, n); c.h = new float[4][]; for (int i = 0; i < 4; i++) c.h[i] = Fl(u, n, 1e-4f); c.g = new float[2][]; for (int i = 0; i < 2; i++) c.g[i] = Fl(u, n, 5e-4f);
                c.sq = new short[8][]; c.sp = new float[6][]; for (int s = 0; s < 2; s++) { for (int i = 0; i < 4; i++) c.sq[s * 4 + i] = Sh(u, n); for (int i = 0; i < 3; i++) c.sp[s * 3 + i] = Fl(u, n, 1e-4f); } c.con = u.Bytes(n); c.on = u.Bytes(n);
                if (ng > 1) { float a = 0, b = 0; for (int i = ng - 1; i >= 0; i--) if (gt[i * 2 + 1] < .25f) a = gt[i * 2]; else b = gt[i * 2]; if (b < a) b += n; c.g0 = a; c.g1 = b; }
                string bare = c.id.StartsWith("a_") ? c.id.Substring(2) : c.id; c.still = bare == "idle" || bare == "guard" || bare == "draw" || bare == "sheathe";
                if (u.I() == 1)
                {
                    c.skill = true; c.free = u.I(); c.end = u.I(); c.tr = u.I() == 1; c.gone0 = u.I(); c.gone1 = u.I(); c.tg = new Vector2[u.I()]; for (int i = 0; i < c.tg.Length; i++) c.tg[i] = new Vector2(u.F(), u.F());
                    c.cuts = new Cut[u.I()]; for (int i = 0; i < c.cuts.Length; i++) { var x = new Cut { t = u.I(), left = u.I() == 0, heavy = u.I() == 1 }; int m = u.I(); x.a = new Vector3[m]; x.b = new Vector3[m]; for (int j = 0; j < m; j++) x.a[j] = u.V(); for (int j = 0; j < m; j++) x.b[j] = u.V(); c.cuts[i] = x; }
                    c.fx = new Mark[u.I()]; for (int i = 0; i < c.fx.Length; i++) { var e = new Mark { t = u.F(), k = u.S(), at = u.V(), v = new Dictionary<string, float>() }; int m = u.I(); for (int j = 0; j < m; j++) { string s = u.S(); e.v[s] = u.F(); } c.fx[i] = e; }
                }
                M[c.id] = c;
            }
            int L = Array.IndexOf(names, "LeftUpperLeg"), F = Array.IndexOf(names, "LeftFoot"); leg0 = J0[L].y; Set(M["stop"], 94, 200); Set(M["a_stop"], 94, 200); foreach (string a in new[] { "", "a_" }) { var j = M[a + "jump"]; Set(j, j.air[2] + 5, j.n - 2); j = M[a + "dash"]; Set(j, j.cut[1] - 1, j.cut[1] - 1); j = M[a + "bstep"]; Set(j, 74, 128); } MV = M; if (DB.Moves != null) foreach (var q in Skills_) { MoveD m; if (DB.Moves.TryGetValue(q.Key, out m) && M.ContainsKey(q.Value)) m.d = M[q.Value].end / 60f; /* a skill lasts as long as its recording */ }
        }
        static void Set(Clip c, int free, int end) { c.free = free; c.end = Mathf.Min(end, c.n - 2); }
        static short[] Sh(Unpack u, int n) { var d = u.Deltas(n, true); var a = new short[n]; for (int i = 0; i < n; i++) a[i] = (short)d[i]; return a; }
        static float[] Fl(Unpack u, int n, float k) { var d = u.Deltas(n, true); var a = new float[n]; for (int i = 0; i < n; i++) a[i] = d[i] * k; return a; }

        // the skills of her three ways, by the names of their moves in the game
        static readonly Dictionary<string, string> Skills_ = Table(); static Dictionary<string, string> Table() { var d = new Dictionary<string, string>(); var a = new[] { "nk0 waltz nk1 silk nk2 crescents nT3 ribbon nT4 petals nT5 moon nT6 mirage nT7 tempo nT8 butterfly nT9 finale nC1 c1 nC2 c2 nC3 c3", "dn1_0 slip dn1_1 ribs dn1_2 leave dn1_3 swap dn1_4 pins dn1_5 veil dn1_6 everywhere dn1_7 quiet dn1_8 threads dn1_9 unseen", "dn2_0 soft dn2_1 head dn2_2 refrain dn2_3 slow dn2_4 lively dn2_5 tied dn2_6 lullaby dn2_7 encore dn2_8 round dn2_9 chorus" }; foreach (var l in a) { var w = l.Split(' '); for (int i = 0; i < w.Length; i += 2) d[w[i]] = "s_" + w[i + 1]; } return d; }
        /// the recording of a skill, or nothing if the move has none
        public static Clip Skill(string move) { string s; Clip c; return move != null && Skills_.TryGetValue(move, out s) && Ready && MV.TryGetValue(s, out c) ? c : null; }
        public static IEnumerable<string> SkillMoves { get { return Skills_.Keys; } }
        public static Clip Find(string id) { Clip c; return Ready && MV.TryGetValue(id, out c) ? c : null; }

        // ---- one body ----
        class Pose
        {
            public readonly Quaternion[] q = new Quaternion[NB]; public Vector3 h; public readonly Quaternion[] sq = new Quaternion[2]; public readonly Vector3[] sp = new Vector3[2]; /* the sabres, seen from the hand or from the hips: 0 right, 1 left */ public readonly bool[] hand = new bool[2]; public int con; public bool still;
            public void From(Pose o) { Array.Copy(o.q, q, NB); h = o.h; for (int i = 0; i < 2; i++) { sq[i] = o.sq[i]; sp[i] = o.sp[i]; hand[i] = o.hand[i]; } con = o.con; still = o.still; }
        }
        public readonly Figure f; BodyData had; int[] ix = new int[NB], up = new int[NB]; Vector3[] J = new Vector3[NB]; float K = 1; static readonly int[] HN = new int[2], TOE = new int[2]; static readonly int[][] LG = { new int[3], new int[3] }; static bool[] small, upperB; static int iUpper, iChest, iNeck, iHead;
        readonly Pose P = new Pose(), tmp = new Pose(), prev = new Pose(), prv2 = new Pose(), over = new Pose(); int seen; /* how many pictures lie in prev and prv2 */ float lastDt = 1 / 60f;
        readonly Quaternion[] R = new Quaternion[NB]; readonly Vector3[] A = new Vector3[NB]; readonly Quaternion[] SQ = new Quaternion[2]; readonly Vector3[] SP = new Vector3[2];
        // the difference between the old and the new movement: it is carried along and dies out, speed included
        readonly Vector3[] oq = new Vector3[NB], ov = new Vector3[NB]; Vector3 oh, ohv; readonly Vector3[] osq = new Vector3[2], osp = new Vector3[2]; float ot = 9, fade = .18f; bool jump;
        enum Do { Move, Act, Air } Do mode; Clip clip; float t, ph, idle, st, held, dashT = -1, dashFrom, dashLen, rate = 1; Vector3 vs, last; Vector2 lean, lv, sway, sv; float dip, dv, yr, twist, step, lastYaw, lastUpV, since, lastY; bool placed, onAir, was; enum Sw { Away, Draw, Guard, Put } Sw sw; bool swKnown;
        readonly Dictionary<string, float> w = new Dictionary<string, float>(); static readonly string[] Tree = { "idle", "walk", "run", "sprint", "runL", "runR", "back", "backL", "backR" };
        readonly Vector2?[] locks = new Vector2?[2]; readonly Vector3[] lo = new Vector3[2]; readonly float[] stp = new float[2], st0 = { 1, 1 }, offT = new float[2], dy = new float[2], gh = { float.NaN, float.NaN }, edge = new float[2], bl = new float[2]; readonly Vector2[] tilt = new Vector2[2]; readonly Quaternion[] tl = { Quaternion.identity, Quaternion.identity }; Vector3 ex; /* so much faster over the ground than the recording of a skill goes, metres a second: steered, stretched or held up */ Clip wayOf; float wayT; float pel; readonly Vector3[] TT = new Vector3[2]; readonly float[] ow = new float[9];
        /// what is told before every picture
        public bool Free, Steps, Side, Stand, Busy, Armed; public float Up, UpV; public string Blow; public float BlowT; public float? Asked; public bool Fine = true;
        /// she has just kicked off in the air once more
        public bool Twice;
        /// does this file lead the body just now, and how much of it is left when it stops leading
        public bool On { get; private set; } public float Weight { get; private set; }

        public Waltz(Figure f) { this.f = f; Measure(); foreach (var k in Tree) w[k] = 0; w["idle"] = 1; }
        void Measure()
        {
            for (int i = 0; i < NB; i++) ix[i] = f.body.Bone(names[i]); for (int i = 0; i < NB; i++) { int u = f.body.up[ix[i]]; up[i] = u < 0 ? -1 : Array.IndexOf(ix, u); }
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
            int n = m.n; t = m.loop ? Mathf.Repeat(t, n) : Mathf.Clamp(t, 0, n - 1); int a = Mathf.Min(n - 1, (int)t), b = m.loop ? (a + 1) % n : Mathf.Min(n - 1, a + 1), c; float u = t - a; c = u < .5f ? a : b; for (int i = 0; i < NB; i++) o.q[i] = Read(m.q, i * 4, a, b, u); float lift = m.h[3][a] * (1 - u) + m.h[3][b] * u; o.h = new Vector3(m.h[0][a] * (1 - u) + m.h[0][b] * u, m.h[1][a] * (1 - u) + m.h[1][b] * u - lift, m.h[2][a] * (1 - u) + m.h[2][b] * u); o.con = m.con[c]; o.still = m.still;
            for (int s = 0; s < 2; s++)
            {
                int k = 1 - s; var qw = Read(m.sq, k * 4, a, b, u); var p = new Vector3(m.sp[k * 3][a] * (1 - u) + m.sp[k * 3][b] * u, m.sp[k * 3 + 1][a] * (1 - u) + m.sp[k * 3 + 1][b] * u - lift, m.sp[k * 3 + 2][a] * (1 - u) + m.sp[k * 3 + 2][b] * u); bool hip = (m.on[c] >> k & 1) == 1; var r = o.q[0]; var at = o.h;
                if (!hip) { Chainq(o, HN[s], out r, out at); } var iq = Inv(r); o.sq[s] = iq * qw; o.sp[s] = iq * (p - at); o.hand[s] = !hip;
            }
        }
        // where a joint of a pose lies in the body the recording was made with
        readonly int[] line = new int[24]; void Chainq(Pose o, int j, out Quaternion r, out Vector3 at) { int n = 0; for (int i = j; i > 0; i = up[i]) line[n++] = i; r = o.q[0]; at = o.h; while (n-- > 0) { int i = line[n]; at += r * (J0[i] - J0[up[i]]); r = r * o.q[i]; } }
        void Blend(Pose o, Pose b, float u, float wb, ref float most) { for (int i = 0; i < NB; i++) o.q[i] = Mix(o.q[i], b.q[i], u); o.h = Vector3.Lerp(o.h, b.h, u); for (int s = 0; s < 2; s++) if (o.hand[s] == b.hand[s]) { o.sq[s] = Mix(o.sq[s], b.sq[s], u); o.sp[s] = Vector3.Lerp(o.sp[s], b.sp[s], u); } if (o.still || wb > most) { o.con = b.con; most = wb; o.still = false; } }

        Clip Get(string id) { Clip c; if (sw == Sw.Guard && MV.TryGetValue("a_" + id, out c)) return c; return MV[id]; }
        Clip Now(Clip c) { Clip d; return c.skill || sw != Sw.Guard || c.id.StartsWith("a_") || !MV.TryGetValue("a_" + c.id, out d) ? c : d; }
        static float At(Clip m, float ph) { ph = Mathf.Repeat(ph, 1); return ph < .5f ? m.g0 + (m.g1 - m.g0) * ph * 2 : m.g1 + (m.g0 + m.n - m.g1) * (ph - .5f) * 2; }
        float Phase(Pose o) { var m = Get("run"); float best = 1e9f, f = 0; for (int k = 0; k < 24; k++) { int a = (int)Mathf.Repeat(At(m, k / 24f), m.n); float d = 0; for (int s = 0; s < 2; s++) foreach (int j in LG[s]) d += 1 - Mathf.Abs(Quaternion.Dot(o.q[j], Read(m.q, j * 4, a, a, 0))); if (d < best) { best = d; f = k / 24f; } } return f; }
        float Fit(Pose o, Clip m, int a, int b) { float best = 1e9f; int f = a; for (int t = a; t <= b; t++) { float d = 0; for (int s = 0; s < 2; s++) foreach (int j in LG[s]) d += 1 - Mathf.Abs(Quaternion.Dot(o.q[j], Read(m.q, j * 4, t, t, 0))); if (d < best) { best = d; f = t; } } return f; }

        void Turnover(float k) { fade = k; jump = true; }
        void Go(Do m, Clip c, float at, float k) { mode = m; clip = c; t = at; Turnover(k); }
        void Settle(float p = -1, float k = .2f) { mode = Do.Move; clip = null; dashT = -1; if (p >= 0) ph = p; Turnover(k); }
        /// how far a recording has turned her by its end: the hero looks there from then on
        public static float Turned(string move, float at) { var c = Skill(move); if (c == null) return 0; int a = Mathf.Clamp((int)(at * 60), 0, c.n - 1); var q = Read(c.q, 0, a, a, 0) * Vector3.forward; float g = Mathf.Atan2(q.x, q.z); return Mathf.Abs(g) < .2f ? 0 : g; }

        // ---- she comes to a stop out of a run: the recording says how far she still slides ----
        /// wants: somebody steers. The way in metres a second, or false when the game's own way of stopping holds
        public bool Coast(bool wants, bool aside, float yaw, float speed, out Vector3 v)
        {
            v = Vector3.zero; bool on = mode == Do.Act && clip != null && clip.id.EndsWith("stop"); if (!On || !Ready) return false;
            if (!on) { if (wants || aside || mode != Do.Move || held < .35f || speed < 4.3f || Up > .02f || Mathf.Abs(Wrap(Mathf.Atan2(vs.x, vs.z) - yaw)) > .5f) return false; var m = MV["stop"]; float a = Fit(prev, m, 54, 66); Go(Do.Act, m, a, .17f); rate = 1.15f; held = 0; }
            if (wants) { Settle(Phase(prev)); return false; } if (t >= clip.free) return false;
            var d = (clip.Way(t + 1) - clip.Way(t)) * 60 * rate * K * f.size; if (speed > 0) { float s = d.magnitude, m = speed * 1.02f; if (s > m) d *= m / s; } v = Yaw(yaw) * new Vector3(d.x, 0, d.y); return true;
        }

        static float Ground(float x, float z, float y) { float g = Wild.Y(x, z); return Mathf.Abs(g - y) > .55f ? y : g; }
        void Slope(float x, float z, float y, out float g, out float a, out float b) { g = Ground(x, z, y); a = b = 0; if (!Wild.On && !Cave.On || !Fine) return; const float e = .07f; a = (Ground(x, z + e, y) - Ground(x, z - e, y)) / (2 * e); b = (Ground(x + e, z, y) - Ground(x - e, z, y)) / (2 * e); if (Mathf.Abs(a) > .9f || Mathf.Abs(b) > .9f) a = b = 0; }

        /// one picture. p: her place on the ground, yaw: where she looks. was: the body as the others have laid it, for the moment in which this file takes over
        public void Step(Vector3 p, float yaw, float dt)
        {
            if (f.body != had) Measure(); for (int i = 0; i < NB; i++) J[i] = f.J[ix[i]]; float S = f.size; K = J[LG[1][0]].y / leg0; if (dt <= 0) { On = was; return; } dt = Mathf.Min(dt, .1f);
            // ---- how she really moves
            var d = p - last; d.y = 0; bool far = !placed || d.magnitude > 1.4f; var v = far ? vs : d / dt; float dyaw = placed ? Wrap(lastYaw - yaw) : 0; if (far) { Loose(); if (!placed) vs = Vector3.zero; } var v0 = vs; vs = Vector3.Lerp(vs, v, 1 - Mathf.Exp(-24 * dt)); last = p; lastYaw = yaw; float moved = far ? 0 : d.magnitude, sp = vs.magnitude, raw = moved / dt; since += dt; placed = true;
            // ---- who leads
            Clip sk = Skill(Blow); if (Asked.HasValue && Blow == null) { dashT = 0; dashFrom = Asked.Value; } Asked = null; bool other = Blow != null && sk == null; bool lead = sk != null || !other && (Free || Steps || Stand || dashT >= 0 && Busy); if (sk == null && dashT < 0 && Busy && !Steps) lead = false; if (other) dashT = -1;
            // ---- sabres: out of the loops and back
            if (!swKnown) { swKnown = true; sw = Armed ? Sw.Guard : Sw.Away; } if (Armed && (sw == Sw.Away || sw == Sw.Put)) { sw = Sw.Draw; st = 0; Turnover(.16f); } else if (!Armed && (sw == Sw.Guard || sw == Sw.Draw)) { sw = Sw.Put; st = 0; Turnover(.45f); }
            if (Blow != null && sw != Sw.Guard) { sw = Sw.Guard; Turnover(.12f); } if (sw == Sw.Draw) { st += 60 * dt * 2; if (st >= MV["draw"].n - 34) { sw = Sw.Guard; st = 0; idle = 0; Turnover(.5f); } } else if (sw == Sw.Put) { st += 60 * dt * 1.25f; if (st >= MV["sheathe"].n - 24) { sw = Sw.Away; Turnover(.3f); } }
            if (!lead) { Weight = other ? 0 : Mathf.Max(0, Weight - dt / .16f); On = false; was = false; if (mode != Do.Move) { mode = Do.Move; clip = null; dashT = -1; } if (Weight <= 0) { locks[0] = locks[1] = null; return; } }
            else { if (!On && Weight <= 0) { mode = Do.Move; clip = null; if (dashT < 0 && sk == null && Up <= .02f) { ph = Phase(prev); foreach (var k in Tree) w[k] = 0; } onAir = false; Turnover(.2f); } On = was = true; Weight = 1; }
            if (Mathf.Abs(dyaw) > Mathf.Max(.30f, 13 * dt)) { var y = Yaw(dyaw); foreach (var o in new[] { prev, prv2 }) { o.q[0] = y * o.q[0]; o.h = y * o.h; } if (!jump) Turnover(.13f); } else yr += (-dyaw / dt - yr) * Per(.18f, dt); 
            // ---- what she does
            bool act = false, root = false; if (sk != null) { if (clip != sk || BlowT * 60 < t - 3) Go(Do.Act, sk, BlowT * 60, .13f); t = BlowT * 60; act = root = true; onAir = false; dashT = -1; }
            else if (mode == Do.Act && clip != null && clip.skill) Settle(sp > .8f || Steps ? Phase(prev) : 0);
            if (sk == null && lead)
            {
                if (dashT == 0) { bool ahead = Mathf.Cos(dashFrom) > .5f; var m = MV[ahead ? "dash" : "bstep"]; Go(Do.Act, m, ahead ? m.cut[0] - 6 : 25, .09f); dashLen = 0; held = 0; onAir = false; }
                if (dashT >= 0) { dashT += dt; dashLen += moved; if (clip.id == "dash") t = Mathf.Max(t, Mathf.Min(clip.cut[1] + 2, clip.cut[0] - 6 + dashLen / (.112f * K * S))); else t = Mathf.Min(62, 25 + 37 * Mathf.Clamp01(dashT / .3f)); root = true; act = true; if (dashT > .34f && !Busy || dashT > .5f) { dashT = -1; if (clip.id == "dash") { if (raw > 2) { Settle(Phase(prev), .16f); held = .4f; } else { Go(Do.Act, MV["stop"], 88, .16f); rate = 1.2f; vs *= .3f; } } } }
                else if (Up > .02f)
                {
                    if (!onAir) { onAir = true; bool run = sp > 2.6f; since = 0; var m = MV[run ? "leap" : "jump"]; Go(Do.Air, m, UpV > 3 ? m.air[0] : m.air[1], UpV > 3 ? .10f : .2f); dv += UpV > 3 ? .5f : 0; }
                    else if (UpV > lastUpV + 2.5f && since > .05f) { var m = MV["djump"]; since = 0; Twice = true; Go(Do.Air, m, m.air[1] - 3, .10f); }
                    else if (mode != Do.Air) { var m = MV[sp > 2.6f ? "leap" : "jump"]; Go(Do.Air, m, m.air[1], .16f); }
                    var c = clip; int a = c.air[0], b = c.air[1], e = c.air[2]; if (c.id == "djump") { float h = Mathf.Max(.02f, Up), left = (UpV + Mathf.Sqrt(Mathf.Max(0, UpV * UpV + 40 * h))) / 20 + .05f; t = Mathf.Min(e - 1, t + 60 * dt * Mathf.Clamp((e - t) / 60 / Mathf.Max(.03f, left), .55f, 1.5f)); } else if (UpV > 0) t = Mathf.Max(t, Mathf.Lerp(b, a, Mathf.Pow(Mathf.Clamp01(UpV / 7.2f), .8f))); else { float vl = Mathf.Sqrt(UpV * UpV + 40 * Mathf.Max(0, Up)); t = Mathf.Max(t, Mathf.Lerp(b, e - 1, Mathf.Pow(Mathf.Clamp01(-UpV / Mathf.Max(3, vl)), 1.5f))); }
                }
                else if (mode == Do.Air) { onAir = false; dv -= Mathf.Min(2.6f, Mathf.Max(3, -lastUpV) * .21f); if (sp > 2.2f) Settle(Phase(prev), .16f); else { var m = MV["jump"]; Go(Do.Act, m, m.air[2], .12f); rate = 1; } }
                else if (mode == Do.Act && clip != null) { act = true; t += 60 * dt * rate; bool stop = clip.id == "stop"; root = stop && t < clip.free; if (t >= clip.end || (stop ? t > clip.free : t > clip.free || sp > 2.5f) && sp > .6f) { Settle(sp > 2 ? Phase(prev) : 0); rate = 1; } }
            }
            lastUpV = UpV; bool air = lead && Up > .02f && sk == null;
            // ---- what the body feels: the push of the ground tilts it, bends lean it in, landings press it down
            var iy = Quaternion.Inverse(Yaw(yaw)); var acc = iy * ((vs - v0) / dt); float fw = Mathf.Clamp(acc.z, -30, 30), side = Mathf.Clamp(acc.x, -30, 30); if (far || root) fw = side = 0; float tf = air || root ? 0 : Mathf.Clamp(Mathf.Atan(fw / 9.81f) * .36f, -.20f, .24f), ts = air || root ? 0 : Mathf.Clamp(Mathf.Atan(side / 9.81f) * .42f, -.33f, .33f); if (sk != null) { var l_ = iy * ex * .036f; tf = Mathf.Clamp(l_.z, -.16f, .18f); ts = Mathf.Clamp(l_.x, -.16f, .16f); }
            for (float left = dt; left > 1e-5f;) { float e = Mathf.Min(left, 1 / 90f); left -= e; lv.x += ((tf - lean.x) * 120 - lv.x * 19) * e; lean.x += lv.x * e; lv.y += ((ts - lean.y) * 120 - lv.y * 19) * e; lean.y += lv.y * e; dv += (-dip * 230 - dv * 21) * e; dip = Mathf.Clamp(dip + dv * e, -.24f, .06f); float f0 = Mathf.Clamp(-side * .011f - yr * .05f, -.32f, .32f), f1 = Mathf.Clamp(fw * .010f, -.32f, .32f); sv.x += ((f0 - sway.x) * 70 - sv.x * 7.5f) * e; sway.x += sv.x * e; sv.y += ((f1 - sway.y) * 70 - sv.y * 7.5f) * e; sway.y += sv.y * e; } twist += (Mathf.Clamp(yr * .055f, -.30f, .30f) - twist) * Per(.16f, dt); if (root) twist *= 1 - Per(.1f, dt);
            { var e_ = Vector3.zero; if (sk != null && clip == sk && !far) { if (wayOf == sk && t >= wayT) { var g_ = (sk.Way(t) - sk.Way(wayT)) / dt * K * S; e_ = d / dt - Yaw(yaw) * new Vector3(g_.x, 0, g_.y); } wayOf = sk; wayT = t; ex = Vector3.Lerp(ex, Vector3.ClampMagnitude(e_, 9), 1 - Mathf.Exp(-22 * dt)); } else { wayOf = null; ex = Vector3.zero; } }
            // ---- choose and mix the recordings
            if (mode == Do.Move)
            {
                var loc = iy * vs / (K * S); Weights(loc, dt); float tot = 0; foreach (var k in Tree) { if (w[k] < .015f) w[k] = 0; tot += w[k]; } if (tot <= 0) { w["idle"] = tot = 1; } float fr = 0, mw = 0; var vv = Vector2.zero; foreach (var k in Tree) { float x = w[k] / tot; if (x <= 0 || k == "idle") continue; var m = MV[k]; mw += x; fr += x * 60 / m.n; vv += m.way * x; } if (mw > .01f) { float r = Mathf.Clamp(new Vector2(loc.x, loc.z).magnitude / Mathf.Max(.3f, vv.magnitude), .62f, 1.7f); ph = Mathf.Repeat(ph + fr / mw * r * dt, 1); } if (Steps && sp < .5f && w["idle"] > .9f) ph = .06f; idle += 60 * dt; held = sp > 4 ? held + dt : held * (1 - Per(.06f, dt));
                float most = 0, sum = 0; bool begun = false; foreach (var k in Tree) { float x = w[k] / tot; if (x < .002f) continue; Clip m; float at; if (k == "idle") { m = sw == Sw.Draw ? MV["draw"] : sw == Sw.Put ? MV["sheathe"] : Get("idle"); at = sw == Sw.Draw || sw == Sw.Put ? st : idle; } else { m = Get(k); at = At(m, ph); } sum += x; if (!begun) { begun = true; Sample(m, at, P); most = x; P.still = P.still && sp > .35f; } else { Sample(m, at, tmp); Blend(P, tmp, x / sum, x, ref most); } }
            }
            else Sample(Now(clip), t, P);
            if (sw == Sw.Draw || sw == Sw.Put) { Sample(MV[sw == Sw.Draw ? "draw" : "sheathe"], st, over); for (int i = 0; i < NB; i++) if (upperB[i]) P.q[i] = over.q[i]; for (int s = 0; s < 2; s++) { P.sq[s] = over.sq[s]; P.sp[s] = over.sp[s]; P.hand[s] = over.hand[s]; } }
            else if (sw == Sw.Away && P.hand[0]) { Sample(MV["idle"], 0, over); for (int s = 0; s < 2; s++) { P.sq[s] = over.sq[s]; P.sp[s] = over.sp[s]; P.hand[s] = false; } }
            Carry(dt); Body(p, yaw, dt, sp, act, air, S); lastDt = dt;
        }
        void Weights(Vector3 v, float dt)
        {
            float S = 0; var o = ow; for (int i = 0; i < Tree.Length; i++) { var pi = i == 0 ? Vector2.zero : MV[Tree[i]].way; float x = 1; for (int j = 0; j < Tree.Length; j++) if (j != i) { var d = (j == 0 ? Vector2.zero : MV[Tree[j]].way) - pi; x = Mathf.Min(x, 1 - ((v.x - pi.x) * d.x + (v.z - pi.y) * d.y) / d.sqrMagnitude); } o[i] = x > .02f ? x : 0; S += o[i]; }
            if (S <= 0) { o[v.z > 6 ? 3 : 2] = S = 1; } float k = Per(.2f, dt); for (int i = 0; i < Tree.Length; i++) w[Tree[i]] += (o[i] / S - w[Tree[i]]) * k;
        }
        // the pose goes on from where the body is, with the speed it has
        void Carry(float dt)
        {
            if (jump && seen > 0)
            {
                bool two = seen > 1; for (int i = 0; i < NB; i++) { var c = prev.q[i]; oq[i] = Log(Inv(P.q[i]) * c); ov[i] = two && !small[i] ? Clamp(Log(Inv(prv2.q[i]) * c) / lastDt, 14) : Vector3.zero; } oh = prev.h - P.h; ohv = two ? Clamp((prev.h - prv2.h) / lastDt, 3) : Vector3.zero;
                for (int s = 0; s < 2; s++) { if (P.hand[s] == prev.hand[s]) { osq[s] = Log(Inv(P.sq[s]) * prev.sq[s]); osp[s] = prev.sp[s] - P.sp[s]; } else { Quaternion ra, rb; Vector3 a, b; ra = R[prev.hand[s] ? HN[s] : 0]; a = A[prev.hand[s] ? HN[s] : 0]; rb = R[P.hand[s] ? HN[s] : 0]; b = A[P.hand[s] ? HN[s] : 0]; var qw = ra * prev.sq[s]; var pw = a + ra * prev.sp[s]; osq[s] = Log(Inv(P.sq[s]) * (Inv(rb) * qw)); osp[s] = Inv(rb) * (pw - b) - P.sp[s]; } } ot = 0;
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
            if (f.body != had) return; prv2.From(prev); for (int i = 0; i < NB; i++) { var r = rot[ix[i]]; prev.q[i] = up[i] < 0 ? fix * r : Inv(rot[ix[up[i]]]) * r; } prev.h = fix * at[ix[0]] / K; for (int s = 0; s < 2; s++) { int h = ix[Armed ? HN[s] : 0]; var iq = Inv(rot[h]); prev.hand[s] = Armed; prev.sq[s] = iq * (s == 0 ? qr : ql); prev.sp[s] = iq * ((s == 0 ? pr : pl) - at[h]); if (!Armed) { prev.sq[s] = hipQ[s]; prev.sp[s] = hipP[s]; } } seen = Mathf.Min(2, seen + 1); pel *= .8f; step = 0;
            for (int i = 0; i < NB; i++) { R[i] = fix * rot[ix[i]]; A[i] = fix * at[ix[i]]; }
        }
        readonly Quaternion[] hipQ = { Quaternion.identity, Quaternion.identity }; readonly Vector3[] hipP = new Vector3[2]; bool hipOk;
        /// where a sabre hangs, seen from the hips
        public void Hip(int s, out Vector3 p, out Quaternion q) { if (!hipOk) { hipOk = true; Sample(MV["idle"], 0, over); for (int i = 0; i < 2; i++) { hipQ[i] = over.sq[i]; hipP[i] = over.sp[i]; } } p = hipP[s]; q = hipQ[s]; }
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
            float low = 0; var T = TT; bool calm = mode == Do.Move && sp < .15f; float exl = act && clip != null && clip.skill ? ex.magnitude : 0; bool SX = exl > .35f; int now_ = SX ? Mathf.RoundToInt(t) : 0;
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
            // ---- the sabres
            bool bent = false; for (int s = 0; s < 2; s++)
            {
                int o = P.hand[s] ? HN[s] : 0; var qw = R[o] * P.sq[s]; var at = A[o] + R[o] * P.sp[s]; if (!P.hand[s]) { var piv = A[0] + R[0] * new Vector3(-.25f, .04f, 0); var sq = Ex(new Vector3(-sway.y * .55f, 0, 0)) * Ex(new Vector3(0, 0, sway.x * .45f)); at = piv + sq * (at - piv); qw = sq * qw; }
                else if (!air)
                {
                    // the edge stays off the ground, also on a slope
                    float un = 0; for (int c = 0; c < 3; c++) { float b = c == 0 ? 1.06f : c == 1 ? .75f : .4f; var tip = at + qw * new Vector3(0, c == 0 ? .13f : c == 1 ? .02f : -.03f, b); var wd = Y * tip * S; float g = (Wild.On || Cave.On) && Fine ? Ground(wd.x + p.x, wd.z + p.z, p.y) : p.y; un = Mathf.Max(un, ((g + .025f - p.y) / S - tip.y) / b); }
                    bl[s] = un > bl[s] ? un : bl[s] * (1 - Per(.1f, dt)); for (int k = 0; k < 5; k++) { float eb = bl[s]; if (k > 0) { eb = 0; for (int c = 0; c < 3; c++) { float b = c == 0 ? 1.06f : c == 1 ? .75f : .4f; var tip = at + qw * new Vector3(0, c == 0 ? .13f : c == 1 ? .02f : -.03f, b); var wd = Y * tip * S; float g = (Wild.On || Cave.On) && Fine ? Ground(wd.x + p.x, wd.z + p.z, p.y) : p.y; eb = Mathf.Max(eb, ((g + .02f - p.y) / S - tip.y) / b); } } if (eb <= .002f) break; var way = qw * new Vector3(0, .1f, 1); var x = Vector3.Cross(way, Vector3.up).normalized; var Q = Ex(x * Mathf.Min(.8f, eb * 1.12f)); var hd = A[HN[s]]; at = hd + Q * (at - hd); qw = Q * qw; R[HN[s]] = Q * R[HN[s]]; bent = true; }
                }
                SQ[s] = qw; SP[s] = at;
            }
            if (bent) for (int i = 0; i < NB; i++) { int hnd = -1; for (int j = up[i]; j >= 0; j = up[j]) if (j == HN[0] || j == HN[1]) { hnd = j; break; } if (hnd >= 0) { R[i] = R[up[i]] * q[i]; A[i] = A[up[i]] + R[up[i]] * (J[i] - J[up[i]]); } }
        }
        /// hands over what was worked out. fix: from her yaw to the space of the figure
        public void Give(Quaternion fix, Vector3[] at, Quaternion[] rot) { float k = Weight; /* the figure itself is already as high as she jumps */ if (k >= 1) for (int i = 0; i < NB; i++) { rot[ix[i]] = fix * R[i]; at[ix[i]] = fix * A[i]; } else { k = Ease(k); at[ix[0]] = Vector3.Lerp(at[ix[0]], fix * A[0], k); for (int i = 0; i < NB; i++) rot[ix[i]] = Quaternion.Slerp(rot[ix[i]], fix * R[i], k); for (int i = 1; i < rot.Length; i++) f.Chain(i); } }
        public void Sabre(int s, Quaternion fix, out Vector3 p, out Quaternion q) { p = fix * SP[s]; q = fix * SQ[s]; }
        /// is she nothing but a shadow in this moment of a skill (0 to 1)
        public float Gone { get { if (!On || clip == null || !clip.skill || clip.gone0 < 0 || t < clip.gone0 || t > clip.gone1) return 0; return Mathf.Min(1, Mathf.Min((t - clip.gone0 + 1) / 4, (clip.gone1 - t + 1) / 5)); } }
        /// which way her hips look, seen from where she faces
        public float Facing { get { var v = R[0] * Vector3.forward; return Mathf.Atan2(v.x, v.z); } }
        /// the recording she is in, and how far
        public Clip Doing { get { return On && mode == Do.Act ? clip : null; } } public float Frame { get { return t; } }
        /// her bones are lent to another pose for a picture; what comes back lays them down again. hipsBy: how the hips moved, in the space of the figure
        public Action Lend(string id, int frame, out Matrix4x4 hipsBy)
        {
            hipsBy = Matrix4x4.identity; Clip c = Find(id); if (c == null || f.bones == null) return null; Sample(c, frame, over); int n = f.bones.Length; var ap = new Vector3[n]; var ar = new Quaternion[n]; for (int i = 0; i < n; i++) f.bones[i].GetLocalPositionAndRotation(out ap[i], out ar[i]); var np = (Vector3[])ap.Clone(); var nq = (Quaternion[])ar.Clone();
            for (int i = 0; i < NB; i++) { int o = up[i]; if (o < 0) { nq[ix[i]] = over.q[i]; np[ix[i]] = over.h * K; } else { nq[ix[i]] = nq[ix[o]] * over.q[i]; np[ix[i]] = np[ix[o]] + nq[ix[o]] * (J[i] - J[o]); } }
            var by = new Matrix4x4[2]; for (int e = 0; e < 2; e++) { int i = ix[e == 0 ? 0 : iHead]; by[e] = Matrix4x4.TRS(np[i], nq[i], Vector3.one) * Matrix4x4.TRS(ap[i], ar[i], Vector3.one).inverse; } hipsBy = by[0];
            // hair goes along with the head, everything else that hangs on her with the hips
            var hair = new HashSet<Transform>(); if (f.hair != null) foreach (var t_ in f.hair.Skin.bones) if (t_) hair.Add(t_); if (f.helm != null) foreach (var t_ in f.helm.skin.bones) if (t_) hair.Add(t_); foreach (var t_ in f.bones) hair.Remove(t_); var rest = new List<Transform>(); var pp = new List<Vector3>(); var qq = new List<Quaternion>();
            foreach (Transform t_ in f.root) { if (Array.IndexOf(f.bones, t_) >= 0 || t_.GetComponent<Renderer>()) continue; Vector3 lp; Quaternion lq_; t_.GetLocalPositionAndRotation(out lp, out lq_); rest.Add(t_); pp.Add(lp); qq.Add(lq_); int near = 0; float bd = 1e9f; if (hair.Contains(t_)) near = ix[iHead]; else for (int i = 0; i < NB; i++) { float d = (ap[ix[i]] - lp).sqrMagnitude; if (d < bd) { bd = d; near = ix[i]; } } var turn = nq[near] * Quaternion.Inverse(ar[near]); t_.SetLocalPositionAndRotation(np[near] + turn * (lp - ap[near]), turn * lq_); }
            for (int i = 0; i < n; i++) f.bones[i].SetLocalPositionAndRotation(np[i], nq[i]); return () => { for (int i = 0; i < n; i++) f.bones[i].SetLocalPositionAndRotation(ap[i], ar[i]); for (int i = 0; i < rest.Count; i++) if (rest[i]) rest[i].SetLocalPositionAndRotation(pp[i], qq[i]); };
        }
        public string State { get { return mode + " " + (clip != null ? clip.id + " " + t.ToString("0") : w["idle"].ToString("0.0")) + " " + sw + " " + Weight.ToString("0.0"); } }
    }

    public partial class Rig
    {
        public Waltz waltz; Quaternion fixW = Quaternion.identity; readonly WaltzInk ink = new WaltzInk(); bool shownW = true, darkW; float floorW, airW, airV;
        // before the others lay the body: what is asked of her in this picture
        void WaltzIn(float dt)
        {
            if (cls != "dance" || man == null || !Waltz.Ready) { if (waltz != null) { waltz = null; shownW = true; foreach (var r in arms) if (r) r.enabled = Seen(r); } return; }
            if (waltz == null || waltz.f != man) { waltz = new Waltz(man); shownW = true; foreach (var r in arms) if (r) r.enabled = Seen(r); }
            var w = waltz; w.Free = Free; w.Steps = Steps; w.Side = Side; w.Stand = Ready; w.Busy = Busy; w.Up = Mathf.Max(0, Up); w.UpV = UpV;
            // other players' figures only say that they are in the air: how high and how fast is read off their way
            if (Air && Up <= 0 && !Mine) { float h = Mathf.Max(0, root.position.y - floorW); if (dt > 0) airV = Mathf.Lerp(airV, (h - airW) / dt, 1 - Mathf.Exp(-30 * dt)); airW = h; w.Up = h; w.UpV = airV; w.Steps |= Blow == null; } else { floorW = root.position.y - w.Up; airW = 0; airV = 7; } w.Blow = Blow; w.BlowT = BlowT; w.Armed = armed; if (asked.HasValue) w.Asked = asked; w.Fine = Mine || !man.plain; if (Waltz.Skill(Blow) != null || Blow == null && (Free || Steps || Ready || w.Asked.HasValue)) { Free = Steps = Ready = false; } asked = null;
        }
        void WaltzOut(float dt)
        {
            var w = waltz; if (w == null) return; var f = man; float S = f.size, yaw = root.eulerAngles.y * Mathf.Deg2Rad; var fwd = root.rotation * Vector3.forward; yaw = Mathf.Atan2(fwd.x, fwd.z); fixW = Quaternion.Inverse(root.rotation) * Quaternion.Euler(0, yaw * Deg, 0); w.Step(root.position - new Vector3(0, w.Up, 0), yaw, dt); float k = w.Weight;
            if (k > 0) w.Give(fixW, f.at, f.rot);
            for (int s = 0; s < 2; s++)
            {
                var b_ = b[s == 0 ? 11 : 15]; Vector3 p; Quaternion q; if (k > 0) { w.Sabre(s, fixW, out p, out q); p = root.TransformPoint(p * S); q = root.rotation * q; if (k < 1 && armed) { p = Vector3.Lerp(b_.position, p, k); q = Quaternion.Slerp(b_.rotation, q, k); } } else if (!armed) { w.Hip(s, out p, out q); p = root.TransformPoint((f.at[hips] + f.rot[hips] * p) * S); q = root.rotation * f.rot[hips] * q; } else continue;
                b_.SetPositionAndRotation(p, q);
            }
            bool sits = !armed && Folk.Sitting != null && root.name == "hero"; if (shownW == sits) { shownW = !sits; foreach (var r in arms) if (r) r.enabled = Seen(r); }
            { var c = w.Doing; ink.Tick(this, c != null && c.skill ? c : null, w.Frame, root.position - new Vector3(0, w.Up, 0), yaw, Mine); float g = w.Gone; if (g > 0 || darkW) { darkW = g > 0; Flash(Crimson.Dark, .92f * g); } if (w.Twice) { w.Twice = false; if (!Mine) DoubleJump.Ring(root.position); } }
            if (k >= 1) { if (fighter != null && mine == f.rot) { fighter.Seen(); fighter.Forget(); } Laid(false); }
            else if (k <= 0) { var ir = Quaternion.Inverse(root.rotation); w.Watch(Quaternion.Inverse(fixW), f.at, f.rot, root.InverseTransformPoint(b[11].position) / S, ir * b[11].rotation, root.InverseTransformPoint(b[15].position) / S, ir * b[15].rotation); }
        }
    }
}
