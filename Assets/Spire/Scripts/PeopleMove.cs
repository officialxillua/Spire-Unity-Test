// How a person moves. One system for every figure, whatever the sliders say: recorded clips blended by speed and direction, and feet that stand stay where they are in the world;
// everything else follows from that. Two ways to use it, once a frame: Follow, when something else decides where the figure is, or Drive, when the figure walks by itself.
using System;
using System.Collections.Generic;
using UnityEngine;

namespace SpireTest
{
    // recorded motion. Every clip: how each joint is turned against the one above it, where the hips are, the way over the ground, and when a foot stands. 30 pictures a second
    public class Clip { public string name; public bool loop; public int n, off, first; public int[] L, R; public float[] rise; public byte[][] foot; public float[] key; }
    public static class Moves
    {
        public static int J, W; public static float Hip; static short[] D; static int[] swap; static string[] names; static Dictionary<string, Clip> all;
        public static void Forget() { all = null; D = null; }
        public static void Load()
        {
            if (all != null) return; var u = new Unpack("moves"); J = u.I(); W = u.I(); int rows = u.I(), nc = u.I(); Hip = u.F(); names = new string[J]; for (int i = 0; i < J; i++) names[i] = u.S(); swap = new int[J]; for (int i = 0; i < J; i++) { string s = names[i]; swap[i] = Array.IndexOf(names, s.StartsWith("Left") ? "Right" + s.Substring(4) : s.StartsWith("Right") ? "Left" + s.Substring(5) : s); }
            var o = new Dictionary<string, Clip>(); for (int i = 0; i < nc; i++) { var c = new Clip { name = u.S(), n = u.I(), loop = u.I() != 0, off = u.I(), first = u.I() }; c.L = new int[u.I()]; c.R = new int[u.I()]; for (int k = 0; k < c.L.Length; k++) c.L[k] = u.I(); for (int k = 0; k < c.R.Length; k++) c.R[k] = u.I(); c.rise = new float[c.n]; for (int k = 0; k < c.n; k++) c.rise[k] = u.F(); c.foot = new[] { u.Bytes(c.n), u.Bytes(c.n) }; Steps(c); o[c.name] = c; }
            D = new short[rows * W]; for (int c = 0; c < W; c++) { var x = u.Shorts(rows); int s = 0; for (int r = 0; r < rows; r++) { s += x[r]; D[r * W + c] = (short)s; } } all = o;
        }
        // which joint of the clips belongs to a bone; -1: none, a finger
        public static int Joint(string bone) { return Array.IndexOf(names, bone); }
        public static Clip Get(string name) { Load(); Clip c; if (!all.TryGetValue(name, out c)) throw new KeyNotFoundException("SpirePeople/moves has no clip " + name); return c; }
        // where in a loop a round begins and where the other foot comes down: rounds of different clips run in step
        static void Steps(Clip c)
        {
            var L = c.L.Length > 0 ? c.L : new[] { 0 }; c.key = new float[L.Length * 3]; for (int i = 0; i < L.Length; i++) { int s = L[i], e = i + 1 < L.Length ? L[i + 1] : L[0] + c.n - 1; float m = -1; foreach (int r in c.R) if (m < 0 && r > s && r < e) m = r; foreach (int r in c.R) if (m < 0 && r + c.n - 1 > s && r + c.n - 1 < e) m = r + c.n - 1; c.key[i * 3] = s; c.key[i * 3 + 1] = m < 0 ? (s + e) / 2f : m; c.key[i * 3 + 2] = e; }
        }
        public static float FrameOf(Clip c, float ph) { int N = c.key.Length / 3, f = Mathf.FloorToInt(ph), r = (f % N + N) % N; float u = ph - f; return u < .5f ? Mathf.Lerp(c.key[r * 3], c.key[r * 3 + 1], u * 2) : Mathf.Lerp(c.key[r * 3 + 1], c.key[r * 3 + 2], u * 2 - 1); }
        public static float Round(Clip c) { int N = c.key.Length / 3; return (c.key[N * 3 - 1] - c.key[0]) / N / 30; }
        // the way over the ground at a moment: to the side, forward, and how far turned
        public static Vector3 Way(Clip c, float t) { t = Mathf.Clamp(t - c.first, 0, c.n - 1); int a = Mathf.Min(c.n - 2, (int)t), p = (c.off + a) * W + J * 4 + 3, q = p + W; float u = t - a; return new Vector3(Mathf.Lerp(D[p], D[q], u) / 3000, Mathf.Lerp(D[p + 1], D[q + 1], u) / 3000, Mathf.Lerp(D[p + 2], D[q + 2], u) / 8000); }
        // one moment of a clip, t in pictures, mirrored if asked, added to a pose with the weight k
        static float[] one;
        public static void Add(Clip c, float t, bool mir, Moment o, float k)
        {
            int n = c.n; if (one == null || one.Length != J * 4) one = new float[J * 4]; t -= c.first; if (c.loop) { t %= n - 1; if (t < 0) t += n - 1; } else t = Mathf.Clamp(t, 0, n - 1); int a = Mathf.Min(n - 2, (int)t), p = (c.off + a) * W, q = p + W, pp = a > 0 ? p - W : c.loop ? p + (n - 2) * W : p, qq = a + 2 < n ? q + W : c.loop ? q - (n - 2) * W : q; float u = t - a;
            for (int j = 0; j < J; j++)
            {
                int s = (mir ? swap[j] : j) * 4, e = j * 4; float l = 0; for (int i = 0; i < 4; i++) { float A = D[pp + s + i], B = D[p + s + i], C = D[q + s + i], E = D[qq + s + i], v = B + .5f * u * (C - A + u * (2 * A - 5 * B + 4 * C - E + u * (3 * (B - C) + E - A))); one[e + i] = v; l += v * v; }
                l = 1 / Mathf.Sqrt(l); if (mir) { one[e + 1] = -one[e + 1]; one[e + 2] = -one[e + 2]; } float d = 0; for (int i = 0; i < 4; i++) d += o.q[e + i] * one[e + i]; l *= d < 0 ? -k : k; for (int i = 0; i < 4; i++) o.q[e + i] += one[e + i] * l;
            }
            int h = J * 4; var hip = new Vector3(Mathf.Lerp(D[p + h], D[q + h], u), Mathf.Lerp(D[p + h + 1], D[q + h + 1], u), Mathf.Lerp(D[p + h + 2], D[q + h + 2], u)) / 8000; if (mir) hip.x = -hip.x; o.hip += hip * k; o.rise += Mathf.Lerp(c.rise[a], c.rise[a + 1], u) * k; int x = Mathf.Min(n - 1, (int)(t + .5f)); o.left += c.foot[mir ? 1 : 0][x] * k; o.right += c.foot[mir ? 0 : 1][x] * k;
        }
    }
    public class Moment
    {
        public readonly float[] q; public Vector3 hip; public float rise, left, right; public Moment(int J) { q = new float[J * 4]; }
        public Quaternion this[int j] { get { j *= 4; return new Quaternion(q[j], q[j + 1], q[j + 2], q[j + 3]); } set { j *= 4; q[j] = value.x; q[j + 1] = value.y; q[j + 2] = value.z; q[j + 3] = value.w; } }
        public void Clear() { Array.Clear(q, 0, q.Length); hip = Vector3.zero; rise = left = right = 0; }
        public void Unit() { for (int j = 0; j < q.Length; j += 4) { float l = q[j] * q[j] + q[j + 1] * q[j + 1] + q[j + 2] * q[j + 2] + q[j + 3] * q[j + 3]; l = l > 0 ? 1 / Mathf.Sqrt(l) : 0; for (int k = 0; k < 4; k++) q[j + k] *= l; } }
    }

    public class Walk
    {
        // how the two walk, run and sprint: which clip, and the speed it was recorded at. New clips are named here
        class Gait { public string clip; public float speed, side; public Gait(string c, float v = 0, float s = 0) { clip = c; speed = v; side = s; } }
        static readonly Gait Idle = new Gait("Idle_02"), Sprint = new Gait("Lean_Forward_Sprint", 6.29f), Back = new Gait("Walk_Backward", 1.71f), FL = new Gait("ForwardLeft_Run_Fight", 6.9f, -.785f), FR = new Gait("ForwardRight_Run_Fight", 7, .785f), BL = new Gait("BackLeft_run", 3.3f, -2.37f), BR = new Gait("BackRight_Run", 3.55f, 2.37f);
        static readonly Gait[] Woman = { Idle, new Gait("walking_2", 1.53f), new Gait("run_fast_9", 5.72f), Sprint, Back, FL, FR, BL, BR }, Man = { Idle, new Gait("Casual_Walk", .97f), new Gait("Run_02", 5.3f), Sprint, Back, FL, FR, BL, BR };
        const float Tau = Mathf.PI * 2;

        public Vector3 p; public float yaw, h, vy; public Vector2 v; public float ph, t; public bool facing; public float? aim; public float clock;
        readonly Figure f; readonly Gait[] G; readonly Clip[] C; readonly float[] w = new float[9], to = new float[9]; readonly Moment P; readonly int root, head, neck, spine, chest, upper, armL, armR; readonly int[] thigh = new int[2], shin = new int[2], foot = new int[2], toes = new int[2];
        float a1, a2, ankle, sole, K = 1, tw, reach = 1, go, dirV, dip, dipV, lat, latV, look, lookV, sink; float? want; bool air, posed, moved, wasGo; readonly Vector2?[] held = new Vector2?[2]; readonly Vector2[] off = new Vector2[2]; Vector2 input; Vector3 was; float wasYaw;
        // one motion fading into another
        readonly Quaternion[] old, gap; readonly int[] map; readonly Finger[] fingers; Vector3 oldHip, gapHip; float fade = 1; bool fresh;
        // a single recorded act: a sharp turn, a stop, a leap, a roll. It carries the body itself
        class Deed { public Clip c; public float t, end, rate = 1, go = 1, from, half = -1, dir, turn, air0, air1; public bool mir, turns, air, soft, led; public float clock, len; public Vector2 tilt; public Vector3 r; } Deed act; public string Doing { get { return act != null ? act.c.name : null; } }

        public Walk(Figure f)
        {
            this.f = f; Moves.Load(); var b = f.body; P = new Moment(Moves.J); old = new Quaternion[Moves.J]; gap = new Quaternion[Moves.J]; G = b.female ? Woman : Man; C = new Clip[9]; for (int i = 0; i < 9; i++) C[i] = Moves.Get(G[i].clip); root = b.Bone("Hips"); head = b.Bone("Head"); neck = b.Bone("Neck"); spine = b.Bone("Spine"); chest = b.Bone("Chest"); upper = b.Bone("UpperChest"); armL = b.Bone("LeftUpperArm"); armR = b.Bone("RightUpperArm");
            for (int i = 0; i < 2; i++) { string s = i == 0 ? "Left" : "Right"; thigh[i] = b.Bone(s + "UpperLeg"); shin[i] = b.Bone(s + "LowerLeg"); foot[i] = b.Bone(s + "Foot"); toes[i] = b.Bone(s + "Toes"); }
            map = new int[b.names.Length]; fingers = new Finger[map.Length]; for (int i = 0; i < map.Length; i++) { map[i] = Moves.Joint(b.names[i]); if (map[i] < 0) fingers[i] = new Finger(b.names[i]); }
            if (!b.female) t = 20;
        }
        public void Legs() { var J = f.J; a1 = (J[shin[0]] - J[thigh[0]]).magnitude; a2 = (J[foot[0]] - J[shin[0]]).magnitude; ankle = J[foot[0]].y; sole = Mathf.Min(J[toes[0]].y, .035f); K = J[root].y / Moves.Hip; for (int i = 0; i < 2; i++) { string s = i == 0 ? "Left" : "Right"; var k = J[f.body.Bone(s + "IndexProximal")] - J[f.body.Bone(s + "LittleProximal")]; knuckles[i] = k / Mathf.Max(1e-6f, k.magnitude); } }
        // ---- hands: the clips have no fingers. A fist closes finger by finger about the line of the knuckles; how far (0 open, 1 closed) is up to what the hand does ----
        public float[] Grip; readonly float[] fist = { .4f, .4f }; readonly Vector3[] knuckles = new Vector3[2];   // Grip: set it to hold something, left and right; null: loose hands
        class Finger
        {
            readonly bool thumb; readonly int hand; readonly float spread, bend;
            public Finger(string n) { hand = n.StartsWith("Left") ? 0 : 1; thumb = n.Contains("Thumb"); bool near = n.EndsWith("Proximal"), mid = n.EndsWith("Intermediate"); spread = n.Contains("Index") ? -.10f : n.Contains("Little") ? .10f : n.Contains("Ring") ? .05f : 0; bend = thumb ? near ? .35f : .55f : near ? 1.18f : mid ? 1.62f : .95f; }
            public Quaternion Turn(Walk w) { float c = w.fist[hand], g = hand == 0 ? 1 : -1, a = (thumb ? c : c + spread * (1 - c)) * bend; return thumb ? About(w.knuckles[hand], g * a * .55f) * RY(-g * a) : About(w.knuckles[hand], g * a); }
        }
        public Quaternion Bend(int bone) { return fingers[bone].Turn(this); } public bool IsFinger(int bone) { return map[bone] < 0; } public float Fist(int side) { return fist[side]; } public void Hold(int side, float to, float dt) { fist[side] += (to - fist[side]) * (1 - Mathf.Exp(-13 * dt)); }
        static Quaternion About(Vector3 k, float a) { float s = Mathf.Sin(a / 2); return new Quaternion(k.x * s, k.y * s, k.z * s, Mathf.Cos(a / 2)); }
        // set down somewhere, standing
        public void Put(Vector3 at, float yaw) { p = at; this.yaw = yaw; v = Vector2.zero; h = vy = 0; act = null; Still(); }
        // forgets where it was: after a jump from one place to another
        public void Still() { moved = false; held[0] = held[1] = null; off[0] = off[1] = Vector2.zero; if (f.hair != null) f.hair.fresh = true; if (f.wear != null) f.wear.Still(); }

        static float Ease(float a, float b, float x) { x = Mathf.Clamp01((x - a) / (b - a)); return x * x * (3 - 2 * x); }
        static float Wrap(float a) { while (a > Mathf.PI) a -= Tau; while (a < -Mathf.PI) a += Tau; return a; } static float Dir(Vector2 d) { return Mathf.Atan2(d.x, d.y); }
        static Quaternion RY(float a) { return new Quaternion(0, Mathf.Sin(a / 2), 0, Mathf.Cos(a / 2)); } static Quaternion RZ(float a) { return new Quaternion(0, 0, Mathf.Sin(a / 2), Mathf.Cos(a / 2)); }
        static Quaternion Unit(Quaternion q) { float m = 1 / Mathf.Sqrt(q.x * q.x + q.y * q.y + q.z * q.z + q.w * q.w); return new Quaternion(q.x * m, q.y * m, q.z * m, q.w * m); }
        // the least turning that brings one direction onto another
        static Quaternion Least(Vector3 a, Vector3 b) { a /= Mathf.Max(1e-9f, a.magnitude); b /= Mathf.Max(1e-9f, b.magnitude); var c = Vector3.Cross(a, b); return Unit(new Quaternion(c.x, c.y, c.z, Mathf.Max(1 + Vector3.Dot(a, b), .001f))); }
        // a spring with a little life in it: what the body does after a change of pace
        static float Spring(ref float x, ref float v, float to, float w, float z, float dt) { int n = Mathf.CeilToInt(dt * 120 - 1e-3f); for (int i = 0; i < n; i++) { float s = dt / n; v += ((to - x) * w * w - 2 * z * w * v) * s; x += v * s; } return x; }

        // ---- something else moves the figure (the hero of the player): where it is, how it looks round, how high it jumps ----
        public void Follow(Vector3 at, float yaw, float height, float vy, bool strafe, float dt)
        {
            if (dt <= 0) { if (!posed) Work(0); return; } var d = at - p; if (d.sqrMagnitude > 1.7f) { Put(at, yaw); d = Vector3.zero; } var g = new Vector2(d.x, d.z) / dt; v += (g - v) * (1 - Mathf.Exp(-22 * dt)); tw += (Mathf.Clamp(Wrap(yaw - this.yaw) / dt, -7, 7) - tw) * (1 - Mathf.Exp(-16 * dt)); p = at; this.yaw = yaw; facing = strafe; want = null; input = v.magnitude > .6f ? v : Vector2.zero;
            if (height > .02f) { if (!air && (act == null || !act.air && !act.led)) Rise(); h = height; this.vy = vy; } else h = 0; if (act != null) { if (act.led) Carry(dt); else if (act.air) Fly(dt); else act = null; } Work(dt);
        }

        // ---- the figure walks by itself: d the direction in the world (x, z), up to length 1; speed in metres a second; face: where to look while going another way ----
        public void Drive(Vector2 d, float speed, float dt, float? face = null)
        {
            if (dt <= 0) { if (!posed) Work(0); return; } int n = Mathf.Max(1, Mathf.CeilToInt(dt * 60 - .01f)); for (int i = 0; i < n; i++) { Go(d, speed, dt / n, face); if (h > 0) { vy -= 20 * dt / n; h += vy * dt / n; if (h <= 0) h = vy = 0; } Work(dt / n); }
        }
        void Go(Vector2 d, float speed, float dt, float? face)
        {
            input = d; float V0 = v.magnitude; bool on = d.magnitude > .1f;
            if (act == null && face == null && h <= 0)
            {
                // turning back at a run, and stopping from one, are moves of their own
                if (on && V0 > 3.4f) { float a = Wrap(Dir(d) - Dir(v)); if (Mathf.Abs(a) > 1.9f) { Do("Run_Sharp_Turn_Right", 9, 30, 1.55f, a < 0, .72f); act.turns = true; act.turn = Mathf.Abs(a) / 1.33f; } }
                if (!on && V0 > 3.4f && wasGo) { Do("Sprint_and_Sudden_Stop", 20, 50, 1.35f, f.body.female, .85f); act.soft = true; }
            }
            wasGo = on && speed > 3; if (act != null && act.soft && on) { Blend(); act = null; } if (act != null) { if (act.air) { p += new Vector3(v.x, 0, v.y) * dt; Fly(dt); if (act != null && act.half < 0 && h <= 0) v *= Mathf.Exp(-(on ? 0 : 7) * dt); } else Act(dt); return; }
            facing = face != null; float V = v.magnitude;
            if (on && !facing && V > .5f) { float a = Dir(v), q = Wrap(Dir(d) - a); tw += (Mathf.Clamp(q * 8.5f, -7, 7) - tw) * (1 - Mathf.Exp(-16 * dt)); a += tw * dt; V += (speed * Mathf.Min(1, d.magnitude) * (1 - .22f * Ease(.5f, 1.7f, Mathf.Abs(q))) - V) * (1 - Mathf.Exp(-7 * dt)); v = new Vector2(Mathf.Sin(a), Mathf.Cos(a)) * V; }
            else { tw *= Mathf.Exp(-10 * dt); v += (d * speed - v) * (1 - Mathf.Exp(-(on ? 10 : 9) * dt)); V = v.magnitude; }
            want = on ? Dir(d) : (float?)null; float w = face ?? (V > .4f ? Dir(v) : yaw); yaw += Wrap(w - yaw) * (1 - Mathf.Exp(-(facing ? 12 : V < 1.5f ? 8 : 15) * dt)); p += new Vector3(v.x, 0, v.y) * dt;
        }
        void Do(string clip, float from, float end, float rate, bool mir, float go) { Blend(); act = new Deed { c = Moves.Get(clip), t = from, from = from, end = end, rate = rate, mir = mir, go = go, dir = yaw }; act.r = Moves.Way(act.c, from); }
        // from one motion into another: what lies between them is kept and fades away
        void Blend() { if (!posed) return; for (int i = 0; i < old.Length; i++) old[i] = P[i]; oldHip = P.hip; fresh = true; }
        public void Leap() { if (h > 0 || act != null && !act.soft) return; vy = 7.2f; h = .021f; Rise(); }
        void Rise() { if (v.magnitude > 2.4f) { float s = Mathf.Repeat(ph, 1) < .5f ? 0 : .5f; Do(G[2].clip, 0, 999, 1, false, 1); act.air = true; act.half = s; act.t = 0; } else { Do("Regular_Jump", 15, 50, 1, false, 1); act.air = true; act.air0 = 16; act.air1 = 33; } }
        public void Dodge(Vector2 d) { if (act != null && !act.soft || h > 0) return; if (d.magnitude > .2f) { yaw = Dir(d); Do("Roll_Dodge", 15, 50, 1.75f, false, .95f); } else Do("Stand_Dodge", 8, 34, 1.5f, false, 1); }
        // ---- a dodge of the game: the game carries the body over the ground, in the time that it always took, and this is what the body does meanwhile ----
        /// rel: which way it goes, seen from where it looks (0 forward). Forward it rolls over the shoulder, any other way it springs with both feet, leaning against its flight
        public void Tumble(float rel) { bool roll = Mathf.Cos(rel) > .5f; act = new Deed { c = Moves.Get(roll ? "Roll_Dodge" : "Regular_Jump"), led = true, len = roll ? .47f : .45f, t = roll ? 13 : 11, tilt = roll ? Vector2.zero : new Vector2(Mathf.Sin(rel), Mathf.Cos(rel)) }; fade = 1; fresh = false; air = false; }
        public bool Rolling { get { return act != null && act.led; } } public void Halt() { if (!Rolling) return; Blend(); act = null; air = false; Array.Clear(w, 0, w.Length); if (v.magnitude > 2.4f) ph = .5f; }
        void Carry(float dt) { var A = act; A.clock += dt; float s = A.clock; if (s >= A.len) { Halt(); return; } if (A.tilt.magnitude < .5f) A.t = s < .30f ? Mathf.Lerp(13, 38, s / .30f) : Mathf.Lerp(38, 50, (s - .30f) / .17f); else { A.t = s < .05f ? Mathf.Lerp(11, 16, s / .05f) : s < .29f ? Mathf.Lerp(16, 33, (s - .05f) / .24f) : Mathf.Lerp(33, 45, (s - .29f) / .16f); A.air = s > .05f && s < .29f; float u = Mathf.Clamp01((s - .05f) / .24f); h = Mathf.Max(h, .17f * 4 * u * (1 - u)); } }
        // the flight takes as long as the game's own flight does
        void Fly(float dt)
        {
            var A = act; float u = Mathf.Clamp01(.5f - vy / 14.4f); if (A.half >= 0) { A.t = u; if (h <= 0) { Blend(); ph = A.half + .5f; act = null; air = false; dipV -= 1.5f; } return; }
            if (h > 0) A.t = Mathf.Max(A.t, Mathf.Lerp(A.air0, A.air1, u)); else A.t += dt * 30 * 1.35f; if (h <= 0 && input.magnitude > .1f && A.t > A.air1 + 3 || A.t >= A.end) { Blend(); act = null; air = false; }
        }
        // what an act does over the ground
        void Act(float dt)
        {
            var A = act; A.t += dt * 30 * A.rate; var r = Moves.Way(A.c, A.t); float z = f.size * K * A.go, m = A.mir ? -1 : 1, dx = (r.x - A.r.x) * m * z, dz = (r.y - A.r.y) * z, s = Mathf.Sin(A.dir), c = Mathf.Cos(A.dir), dy = (r.z - A.r.z) * m; var go = new Vector2(dx * c + dz * s, -dx * s + dz * c); p += new Vector3(go.x, 0, go.y); v = go / dt;
            if (A.turns) { yaw += dy * A.turn; A.dir += dy * (A.turn - 1); } else yaw += dy; A.r = r; if (A.t < A.end) return; float V = v.magnitude; Blend(); act = null; float least = A.c.name == "Roll_Dodge" ? 2.6f : A.turns ? 3.6f : 0; if (least > 0) v = new Vector2(Mathf.Sin(yaw), Mathf.Cos(yaw)) * Mathf.Max(V, least);
        }

        // ---- which pose, from the clips ----
        void Mix(float dt)
        {
            t += dt * 30; P.Clear(); float V = v.magnitude, s = V / (f.size * K);
            if (act != null) { Moves.Add(act.c, act.half < 0 ? act.t : Moves.FrameOf(act.c, act.half + Mathf.Lerp(.17f, .47f, act.t)), act.mir, P, 1); air = act.air; }
            else
            {
                float dir = V > .3f && facing ? Wrap(Dir(v) - yaw) : 0, ad = Mathf.Abs(dir), mov = Ease(.12f, 1, s), fwd = 1 - Ease(.35f, .80f, ad), back = Ease(2.3f, 2.9f, ad) * (1 - Ease(2, 3.2f, s)), runs = mov * (1 - back), r1 = G[1].speed, r = Ease(Mathf.Min(r1, 1.6f) * 1.15f, G[2].speed * .72f, s), s3 = Ease(6.3f, 7.8f, s);
                to[0] = 1 - mov; to[1] = runs * fwd * (1 - r); to[2] = runs * fwd * r * (1 - s3); to[3] = runs * fwd * r * s3; to[4] = mov * back; float ss = 0; for (int i = 5; i < 9; i++) ss += to[i] = Mathf.Max(0, 1 - Mathf.Abs(Wrap(dir - G[i].side)) / 1.25f); for (int i = 5; i < 9; i++) to[i] *= runs * (1 - fwd) / (ss > 0 ? ss : 1);
                float sum = 0, len = 0, spd = 0, cyc = 0, k = dt > 0 ? 1 - Mathf.Exp(-11 * dt) : 1; for (int i = 0; i < 9; i++) { w[i] += (to[i] - w[i]) * k; if (w[i] < .004f) w[i] = 0; sum += w[i]; } for (int i = 1; i < 9; i++) if (w[i] > 0) { float x = w[i] / sum; len += x * Moves.Round(C[i]); spd += x * G[i].speed; cyc += x; }
                if (cyc > 0) { len /= cyc; spd /= cyc; float rate = Mathf.Clamp(Mathf.Pow(Mathf.Max(.05f, s / spd), .62f), .55f, 1.55f) * (1 + .16f * tall * w[2]); ph += dt * rate / len; reach = Mathf.Clamp(s / (spd * rate), .4f, 1.6f); } go = cyc / sum; for (int i = 0; i < 9; i++) if (w[i] > 0) Moves.Add(C[i], i == 0 ? t * .8f : Moves.FrameOf(C[i], ph), false, P, w[i] / sum); air = false; if (V > .3f) dirV = dir;
            }
            P.Unit(); if (fresh) { fresh = false; fade = 0; gapHip = oldHip - P.hip; for (int j = 0; j < gap.Length; j++) { var q = Q3.Back(P[j]) * old[j]; gap[j] = q.w < 0 ? new Quaternion(-q.x, -q.y, -q.z, -q.w) : q; } }
            if (fade < 1) { fade += dt / .26f; if (fade < 1) { float u = fade, k = 1 - u * u * u * (10 - 15 * u + 6 * u * u); for (int j = 0; j < gap.Length; j++) { var g = gap[j]; P[j] = P[j] * Unit(new Quaternion(g.x * k, g.y * k, g.z * k, 1 - k + g.w * k)); } P.hip += gapHip * k; } } posed = true;
        }

        // ---- the body in that pose, with its feet on the ground ----
        void Set(int i) { int u = f.body.up[i]; f.at[i] = f.at[u] + f.rot[u] * (f.J[i] - f.J[u]); }
        /// 1: runs with the body a little higher and with shorter steps (the Warlock with the book in the hand)
        public float Tall; float tall;
        void Work(float dt)
        {
            for (int i = 0; i < 2; i++) fist[i] += ((Grip != null ? Grip[i] : v.magnitude > 3 ? .72f : .36f) - fist[i]) * (1 - Mathf.Exp(-13 * dt)); Mix(dt); var J = f.J; var at = f.at; var rot = f.rot; int n = J.Length; float z = f.size, S = Mathf.Sin(yaw), Co = Mathf.Cos(yaw), V = v.magnitude, sd = dt > 0 ? dt : 1e-4f; clock += dt;
            // on top of what was recorded: the lean into a curve, and the head that looks where one wants to go
            float on = act != null || h > 0 ? 0 : 1, turn = aim ?? (want.HasValue && V > .4f ? Wrap(want.Value - yaw) : 0); Spring(ref lat, ref latV, on * Mathf.Clamp(tw * V / 9.8f * .10f, -.06f, .06f), 5, 1, sd); Spring(ref look, ref lookV, on * Mathf.Clamp(turn * 1.15f + tw * .07f, -.85f, .85f), 10, 1, sd); Spring(ref dip, ref dipV, 0, 13, .6f, sd);
            var lean = RZ(-lat); if (Rolling && act.tilt.magnitude > .5f) { float s = Mathf.Sin(Mathf.PI * Mathf.Clamp01(act.clock / .36f)) * .34f; lean = Least(new Vector3(0, 1, 0), new Vector3(-act.tilt.x * s, 1, -act.tilt.y * s)); } float ex = Mathf.Min(.45f, f.armX), hop = air ? Mathf.Max(0, P.rise) : 0; tall += (Tall - tall) * (1 - Mathf.Exp(-8 * dt)); var H = new Vector3(P.hip.x * K, (P.hip.y - hop) * K + (act != null || h > 0 ? 0 : .045f * tall * (w[2] + w[3])) + Mathf.Clamp(dip, -.16f, .04f), P.hip.z * K);
            rot[root] = Unit(lean * P[map[root]]); at[root] = lean * new Vector3(H.x, J[root].y + H.y, H.z); at[root].x += J[root].x;
            for (int i = 1; i < n; i++)
            {
                Set(i); if (map[i] < 0) { rot[i] = Unit(rot[f.body.up[i]] * fingers[i].Turn(this)); continue; } var q = P[map[i]]; if (i == spine) q = RY(look * .06f) * RZ(lat * .5f) * q; else if (i == neck) q = RY(look * .24f) * q; else if (i == head) q = RY(look * .34f) * RZ(lat * .5f) * q; else if (i == upper) q = RY(look * .20f) * q; else if (i == chest) q = RY(look * .12f) * q; else if (ex > .005f && i == armL) q = RZ(-ex) * q; else if (ex > .005f && i == armR) q = RZ(ex) * q; rot[i] = Unit(rot[f.body.up[i]] * q);
            }
            // the feet: a step is as long as the way demands, and a foot that stands stays where it is
            float ds = Mathf.Sin(dirV), dc = Mathf.Cos(dirV), stretch = act != null ? 0 : (reach - 1) * go, full = (a1 + a2) * .998f, need = 0; Vector3 T0 = Vector3.zero, T1 = Vector3.zero;
            for (int i = 0; i < 2; i++)
            {
                var F = at[foot[i]]; float l = (F.x * ds + F.z * dc) * stretch; var A = F + new Vector3(ds * l, 0, dc * l); var Q = at[toes[i]]; float tx = Q.x + A.x - F.x, tz = Q.z + A.z - F.z; var toe = new Vector2(p.x + (tx * Co + tz * S) * z, p.z + (-tx * S + tz * Co) * z); bool st = !air && h <= 0 && !Rolling && (i == 0 ? P.left : P.right) > .5f; var O = off[i];
                if (st) { if (!held[i].HasValue) held[i] = toe + O; var e = held[i].Value - toe; if (e.magnitude > .26f * z) held[i] = null; else O += (e - O) * (1 - Mathf.Exp(-80 * dt)); } else held[i] = null; if (!st || !held[i].HasValue) O *= Mathf.Exp(-13 * dt); off[i] = O;
                A += new Vector3(O.x * Co - O.y * S, 0, O.x * S + O.y * Co) / z; if (!air) A.y = Mathf.Max(A.y, Mathf.Min(Mathf.Max(sole - Mathf.Min(Q.y - F.y, 0) - .004f, .045f), ankle + .12f)); if (i == 0) T0 = A; else T1 = A;
                // hips give way before a leg would have to stretch
                if (!air && (i == 0 ? P.left : P.right) > .5f) { var B = at[thigh[i]]; float dx = A.x - B.x, dz = A.z - B.z; need = Mathf.Max(need, B.y - A.y - Mathf.Sqrt(Mathf.Max(.04f, full * full - dx * dx - dz * dz))); }
            }
            need = Mathf.Min(need, .12f); sink += (need - sink) * (1 - Mathf.Exp(-(need > sink ? 22 : 9) * (dt > 0 ? dt : 1))); if (sink > 1e-4f) for (int i = 0; i < n; i++) at[i].y -= sink;
            for (int i = 0; i < 2; i++)
            {
                int u = thigh[i], l = shin[i], t = foot[i]; Vector3 B = at[u], K0 = at[l], A0 = at[t], d = (i == 0 ? T0 : T1) - B; float D = d.magnitude; if (D > full) { d *= full / D; D = full; } var N = d / D; float x = Mathf.Clamp((a1 * a1 - a2 * a2 + D * D) / (2 * D), -a1, a1), hh = Mathf.Sqrt(Mathf.Max(0, a1 * a1 - x * x)); Vector3 k0 = K0 - B, fz = rot[u] * new Vector3(0, 0, 1), W = k0 - N * Vector3.Dot(k0, N) + (fz - N * Vector3.Dot(fz, N)) * .05f; W /= Mathf.Max(1e-9f, W.magnitude);
                Vector3 K1 = B + N * x + W * hh, A1 = B + d; var q1 = Least(k0, K1 - B); var q2 = Least(q1 * (A0 - K0), A1 - K1); rot[u] = Unit(q1 * rot[u]); rot[l] = Unit(q2 * q1 * rot[l]); Set(l); Set(t); Set(toes[i]);
            }
            if (h > 0) for (int i = 0; i < n; i++) at[i].y += h / z;
            if (f.held) { moved = false; was = p; wasYaw = yaw; return; }
            // the hair keeps its own place in the world while the body moves on
            if (moved && dt > 0 && f.hair != null) { var d = was - p; if (d.magnitude > 1.2f) f.hair.fresh = true; else { var back = RY(-yaw); f.hair.Carry(RY(wasYaw - yaw), back * d / z); } } moved = true; was = p; wasYaw = yaw;
            f.root.localPosition = p; f.root.localRotation = RY(yaw); f.Pose(dt, clock);
        }
    }
}
