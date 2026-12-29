// Where the helpers of the team stand, sit and walk in the city (CrewFolk), and how they hold themselves. All places lie on the square round the fountain and were measured on the city's own model.
// They walk on a ring between the lamps and the path of the strollers (14 metres from the fountain) and go straight from there to where they want to be.
using System;
using System.Collections.Generic;
using UnityEngine;

namespace SpireTest
{
    public enum CrewAct { Look, List, Moves, Stance, Cloth, Hammer, Wall, Inspect, Notes, Board, Read, Listen, Spark, Juggle, Sweep, Haul }
    public class CrewSpot { public Vector2 p, to; public CrewAct act; public float wait; public int haul = -1; /* 0 and up: boxes of CrewPlaces.Hauls */ public CrewSpot(float x, float z, float tx, float tz, CrewAct a, float w) { p = new Vector2(x, z); to = new Vector2(tx, tz); act = a; wait = w; } }
    // boxes that go from one place to another and back: always the same four, so they never grow more. On the second place may stand a cart
    public class CrewHaul { public int kind; public bool cart; public readonly Vector2[] pile = new Vector2[2]; public readonly float[] yaw = new float[2]; public readonly CrewSpot[] stand = new CrewSpot[2]; }
    public class CrewSeat { public Vector2 p, front; public float yaw; }

    public static class CrewPlaces
    {
        // the notice board stands where the old one of the browser game stood; nobody could ever walk there
        public static readonly Vector2 Board = new Vector2(-14.3f, 20.5f); public const float BoardYaw = 2.532f;
        public static readonly CrewSpot[] Jerry = { new CrewSpot(11, -2.7f, 12.6f, -2.6f, CrewAct.List, 6), new CrewSpot(17, 9.4f, 17.3f, 7.0f, CrewAct.List, 6), new CrewSpot(-11.7f, 19.9f, -13.2f, 18.9f, CrewAct.List, 6), new CrewSpot(-10.9f, 17.6f, -9.1f, 18, CrewAct.List, 6), new CrewSpot(-11, -2.7f, -12.6f, -2.6f, CrewAct.List, 6) };
        public static readonly CrewSpot[] Jimmy = { new CrewSpot(12.6f, -2.6f, 14.6f, -4.8f, CrewAct.Moves, 26), H(1), new CrewSpot(12.4f, 2.7f, 14.8f, 3.6f, CrewAct.Stance, 14) };
        public static readonly CrewSpot[] Terry = { new CrewSpot(-9.1f, 18, -8.2f, 20.4f, CrewAct.Cloth, 15), H(0), new CrewSpot(-5, 20.4f, -6.2f, 20.6f, CrewAct.Hammer, 17), new CrewSpot(-2.8f, 27.4f, -5, 31.2f, CrewAct.Wall, 11) };
        public static readonly CrewSpot[] Bebo = { new CrewSpot(17.3f, 7.0f, 19.8f, 8.2f, CrewAct.Inspect, 8), new CrewSpot(18.2f, 11.4f, 19.6f, 8.6f, CrewAct.Notes, 9), new CrewSpot(20.9f, 4.8f, 19.8f, 8.2f, CrewAct.Inspect, 8), new CrewSpot(10.7f, 3.9f, 11.64f, 4.82f, CrewAct.Notes, 9) };
        public static readonly CrewSpot[] Billy = { new CrewSpot(-13.2f, 18.9f, -14.3f, 20.5f, CrewAct.Board, 15), new CrewSpot(-9.9f, 7.4f, -12.5f, 9.6f, CrewAct.Sweep, 18), new CrewSpot(-5.9f, 10.8f, -5, 13.8f, CrewAct.Read, 20), new CrewSpot(-7.2f, -10.2f, -4.4f, -9.4f, CrewAct.Listen, 14) };
        public static readonly CrewSpot[] Abel = { new CrewSpot(-12.6f, -2.6f, -15, -4.2f, CrewAct.Spark, 18), H(2), new CrewSpot(-12.4f, 2.8f, -15, 3.8f, CrewAct.Juggle, 14) };
        // he listens to the water, to the street and to the stalls, and writes down what he hears
        public static readonly CrewSpot[] Gordo = { G(56.5f, CrewAct.Listen), G(303.5f, CrewAct.Notes), G(236.5f, CrewAct.Listen), G(146.5f, CrewAct.Notes) };
        // for helpers nobody has made a look for yet
        public static readonly CrewSpot[] Any = { G(11.5f, CrewAct.Notes), G(168.5f, CrewAct.Sweep), G(56.5f, CrewAct.Notes), G(303.5f, CrewAct.Sweep), G(348.5f, CrewAct.Notes), G(191.5f, CrewAct.Sweep), G(146.5f, CrewAct.Notes), G(236.5f, CrewAct.Look) };
        static CrewSpot G(float deg, CrewAct a) { float g = deg * Mathf.Deg2Rad, s = Mathf.Sin(g), c = Mathf.Cos(g); return new CrewSpot(s * 12.4f, c * 12.4f, s * 4, c * 4, a, 12); }
        static CrewSpot H(int i) { return new CrewSpot(0, 0, 0, 0, CrewAct.Haul, 1e9f) { haul = i }; }
        /// how far a pile keeps others off, and how far away one stands to take a box
        public const float PileWide = .66f, PileReach = .76f, BoxSize = .42f, CartHigh = .52f;
        static CrewHaul[] hauls; public static CrewHaul[] Hauls { get { return hauls ?? (hauls = new[] { Haul_(0, true, -4.6f, 22.4f, -3, 18.5f, 4.7f, 20, 3, 17), Haul_(1, false, 17.2f, -9.6f, 13, -7, 18.6f, 4.5f, 14, 4), Haul_(2, false, -18.7f, 4.6f, -14, 4, -18.4f, -4.3f, -14, -4) }); } }
        // two piles, and for each the side from which one comes
        static CrewHaul Haul_(int kind, bool cart, float ax, float az, float afx, float afz, float bx, float bz, float bfx, float bfz) { var h = new CrewHaul { kind = kind, cart = cart }; for (int i = 0; i < 2; i++) { var p = i == 0 ? new Vector2(ax, az) : new Vector2(bx, bz); var d = (i == 0 ? new Vector2(afx, afz) : new Vector2(bfx, bfz)) - p; d /= d.magnitude; h.pile[i] = p; h.yaw[i] = Mathf.Atan2(d.x, d.y); var s = p + d * PileReach; h.stand[i] = new CrewSpot(s.x, s.y, p.x, p.y, CrewAct.Haul, 1e9f) { haul = kind }; } return h; }
        /// where the box with this number stands in a pile: two below, two on top
        public static Vector3 Slot(CrewHaul h, int i, int n) { float s = Mathf.Sin(h.yaw[i]), c = Mathf.Cos(h.yaw[i]), x = (n & 1) == 0 ? -.225f : .225f; return new Vector3(h.pile[i].x + c * x, (h.cart && i == 1 ? CartHigh : 0) + (n > 1 ? BoxSize : 0), h.pile[i].y - s * x); }
        /// a free place round somebody, r away, as near as may be to who comes. False: there is none
        public static bool Beside(Vector2 by, Vector2 from, float r, Func<Vector2, bool> taken, out Vector2 at)
        {
            at = by; float best = 1e9f; for (int i = 0; i < 16; i++) { float g = i * Mathf.PI / 8; var p = by + new Vector2(Mathf.Sin(g), Mathf.Cos(g)) * r; float d = (p - from).sqrMagnitude; if (d >= best || !Clear(by + (p - by) * (.35f / r), p) || taken != null && taken(p) || Near(p, 0) < 0) continue; best = d; at = p; } return best < 1e9f;
        }
        /// by the water, looking out over the square
        public static readonly CrewSpot Water = new CrewSpot(1.1f, -5.85f, 1.6f, -12, CrewAct.Look, 9);
        // the six benches round the fountain, two seats each: 0 and 1 share a bench, 2 and 3, and so on
        static CrewSeat[] seats; public static CrewSeat[] Seats
        {
            get
            {
                if (seats != null) return seats; var deg = new[] { 210f, 150, 90, 270, 330, 30 }; seats = new CrewSeat[12];
                for (int i = 0; i < 6; i++) { float g = deg[i] * Mathf.Deg2Rad; var n = new Vector2(Mathf.Sin(g), Mathf.Cos(g)); var t = new Vector2(n.y, -n.x); for (int k = 0; k < 2; k++) { var p = n * 7.7f + t * (k == 0 ? -.47f : .47f); seats[i * 2 + k] = new CrewSeat { p = p, front = p + n * .87f, yaw = Mathf.Atan2(n.x, n.y) }; } } return seats;
            }
        }
        public const float SeatHigh = .55f;

        // ---- finding the way ----
        /// can one stand here? Set by CrewFolk (the city's own rules) and by the test
        public static Func<float, float, bool> Open; public static readonly List<Vector3> Stands = new List<Vector3>(); /* people who stand there for good: x, z, how much room they want */ const int Ring = 32;
        // barrels, crates and flowers by the two stalls that the city's own rules let one walk through
        static readonly float[] Small = { -6.1f, 20.7f, .9f, -10.2f, 19.4f, .7f, -7.9f, 22, .5f, -6.55f, 22.8f, .5f, -7.9f, 23.3f, .5f, -12.9f, 23.95f, .5f, -4.05f, 24.3f, .55f, 20, 6.1f, .95f, 18.7f, 10.1f, .75f, -10.6f, 23, 1.75f };
        static bool Free(float x, float z) { var L = Hauls; for (int k = 0; k < L.Length; k++) for (int i = 0; i < 2; i++) { float dx = x - L[k].pile[i].x, dz = z - L[k].pile[i].y; if (dx * dx + dz * dz < PileWide * PileWide) return false; } for (int i = 0; i < Small.Length; i += 3) { float dx = x - Small[i], dz = z - Small[i + 1], r = Small[i + 2]; if (dx * dx + dz * dz < r * r) return false; } for (int i = 0; i < Stands.Count; i++) { float dx = x - Stands[i].x, dz = z - Stands[i].y, r = Stands[i].z; if (dx * dx + dz * dz < r * r) return false; } return Open == null || Open(x, z); }
        public static bool Clear(Vector2 a, Vector2 b) { int n = Mathf.Max(1, Mathf.CeilToInt((b - a).magnitude / .2f)); for (int i = 0; i <= n; i++) { var p = Vector2.Lerp(a, b, i / (float)n); if (!Free(p.x, p.y)) return false; } return true; }
        // the ring dips inwards where two people always stand and talk
        public static Vector2 Node(int i, int lane) { i = (i % Ring + Ring) % Ring; float g = i * Mathf.PI * 2 / Ring, r = i == 11 ? 12.1f : i == 10 || i == 12 ? 13.45f : 13.65f + .13f * (lane % 6); return new Vector2(Mathf.Sin(g) * r, Mathf.Cos(g) * r); }
        static int Near(Vector2 p, int lane) { int at = Mathf.RoundToInt(Mathf.Atan2(p.x, p.y) / (Mathf.PI * 2) * Ring); for (int k = 0; k < 9; k++) { int i = at + (k % 2 == 0 ? k / 2 : -(k + 1) / 2); if (Clear(p, Node(i, lane))) return (i % Ring + Ring) % Ring; } return -1; }
        /// fills o with the corners of the way, the last one is b. False: there is none, o stays empty
        public static bool Way(Vector2 a, Vector2 b, int lane, List<Vector2> o)
        {
            o.Clear(); if ((b - a).magnitude < 11 && Clear(a, b)) { o.Add(b); return true; } int s = Near(a, lane), e = Near(b, lane); if (s < 0 || e < 0) return false; int d = ((e - s) % Ring + Ring) % Ring, step = d <= Ring / 2 ? 1 : -1; if (d > Ring / 2) d = Ring - d;
            for (int k = 0; k <= d; k++) o.Add(Node(s + k * step, lane)); o.Add(b); return true;
        }

        // ---- how they hold themselves: the 29 numbers of Rig, written into q ----
        static void Rest(float[] q) { Array.Copy(Person.Rest, q, 29); }
        static float Wave(float T, float w, float a = 0) { return Mathf.Sin(T * w + a); } static float Gate(float T, float w, float a, float cut = .35f) { return Mathf.SmoothStep(0, 1, Mathf.Clamp01((Mathf.Sin(T * w + a) - cut) * 4)); }
        /// true: the legs belong to the pose as well; else the recorded ease moves them
        public static bool Pose(CrewAct act, float T, float seed, float[] q)
        {
            Rest(q); float br = Wave(T, 1.6f, seed); q[4] = .02f + .015f * br; q[0] = -.005f * (1 + br); q[8] = .18f * Wave(T, .37f, seed);
            switch (act)
            {
                // something to write on in the left hand, the right one writes; now and then a look up
                case CrewAct.List: case CrewAct.Notes: { float up = Gate(T, .55f, seed), w = 1 - up; q[14] = -.62f; q[15] = -.42f; q[17] = -1.42f; q[10] = -.62f + .12f * up; q[11] = .52f; q[13] = -1.50f + w * .05f * Wave(T, 11); q[12] = -.05f + w * .04f * Wave(T, 3.1f); q[7] = .40f * w - .04f * up; q[8] = up * .35f * Wave(T, .9f, seed) - .10f * w; q[4] += .05f; break; }
                case CrewAct.Read: { float turn = Gate(T, .43f, seed, .9f); q[14] = -.66f; q[15] = -.30f; q[17] = -1.32f; q[10] = -.66f - .10f * turn; q[11] = .30f + .30f * turn; q[13] = -1.32f - .12f * turn; q[7] = .38f + .02f * br; q[8] = .08f * Wave(T, .8f); q[4] += .03f; break; }
                // low, weight between both legs; one hand shows the line, then the feet are looked at
                case CrewAct.Stance: { float look = Gate(T, .6f, seed, 0), k = Mathf.SmoothStep(0, 1, Mathf.Clamp01(Wave(T, .45f, seed) * 2 + .6f)); q[18] = -.75f * k; q[21] = .80f * k; q[20] = -.20f * k - .05f; q[22] = .25f * k; q[25] = .35f * k; q[24] = .22f * k + .05f; q[23] = .22f * k; q[1] = .05f * k; q[2] = -.22f * k; q[5] = .12f * k; q[4] = .10f * k; q[10] = -1.05f * k; q[11] = .12f; q[13] = -.70f * k - .2f; q[14] = -.60f * k; q[15] = -.30f * k; q[17] = -1.35f * k - .2f; q[7] = .45f * look; q[8] = .25f * look; return true; }
                // a length of cloth pulled straight between both hands, held up against the light
                case CrewAct.Cloth: { float s = .5f + .5f * Wave(T, .9f, seed), up = Gate(T, .31f, seed); q[10] = q[14] = Mathf.Lerp(-.72f, -1.25f, up); q[13] = q[17] = Mathf.Lerp(-1.15f, -.75f, up); q[11] = Mathf.Lerp(.42f, -.22f, s); q[15] = -q[11]; q[7] = Mathf.Lerp(.30f, -.10f, up); q[8] = .22f * Wave(T, .9f, seed); q[4] += .04f; break; }
                case CrewAct.Hammer: { float u = Beat(T, seed), hit = u < 0 ? 0 : u < .62f ? Mathf.SmoothStep(0, 1, u / .62f) : 1 - Mathf.SmoothStep(0, 1, (u - .62f) / .16f); q[10] = Mathf.Lerp(-.85f, -1.75f, hit); q[13] = Mathf.Lerp(-.80f, -1.55f, hit); q[11] = .10f; q[14] = -.90f; q[15] = -.12f; q[17] = -.75f; q[4] = .20f - .10f * hit; q[7] = .20f; q[8] = -.05f; q[5] = .10f * hit; q[26] = 1.45f; break; }
                // hand at the chin, eyes going up and along
                case CrewAct.Wall: q[10] = -.78f; q[11] = .42f; q[13] = -2.02f; q[14] = -.42f; q[15] = -.55f; q[17] = -1.45f; q[7] = -.14f + .12f * Wave(T, .5f, seed); q[8] = .42f * Wave(T, .33f, seed); break;
                // bent forward, one hand at the goggles, close to the thing
                case CrewAct.Inspect: { float k = .55f + .45f * Wave(T, .5f, seed); q[1] = .16f * k; q[4] = .10f + .30f * k; q[7] = -.10f * k + .08f; q[8] = .30f * Wave(T, .8f, seed); q[10] = -.95f; q[11] = .34f; q[13] = -2.05f; q[14] = .22f; q[16] = .30f; q[17] = -.85f; q[5] = .12f * Wave(T, .8f, seed); break; }
                // one finger goes along the lines
                case CrewAct.Board: { float k = Gate(T, .4f, seed, -.1f); q[10] = Mathf.Lerp(-.30f, -1.45f + .12f * Wave(T, .7f), k); q[11] = .16f * Wave(T, 1.4f) * k; q[13] = Mathf.Lerp(-.5f, -.42f, k); q[14] = -.35f; q[15] = -.50f; q[17] = -1.50f; q[7] = -.06f + .07f * Wave(T, .7f); q[8] = -.12f + .16f * Wave(T, 1.4f); break; }
                // hands folded, the head a little to one side, nodding
                case CrewAct.Listen: { float nod = Gate(T, .7f, seed); q[10] = q[14] = -.42f; q[11] = .52f; q[15] = -.52f; q[13] = q[17] = -1.12f; q[9] = .10f; q[7] = .06f + nod * .12f * Mathf.Max(0, Wave(T, 5)); q[8] = .05f * Wave(T, .4f, seed); q[4] += .03f; break; }
                // the open hand before the chest, the other one ready beside it
                case CrewAct.Spark: { float k = Flare(T, seed); q[10] = -.95f - .35f * k; q[11] = .06f; q[13] = -.95f + .55f * k; q[14] = -.50f - .30f * k; q[15] = -.25f; q[17] = -1.30f + .2f * k; q[7] = .10f - .10f * k; q[8] = 0; q[4] += -.03f * k; q[5] = -.10f * k; break; }
                case CrewAct.Sweep: { float s = Wave(T, 2.1f), e = Wave(T, 2.1f, -.6f); q[2] = .10f * s; q[4] = .20f; q[5] = .20f * s; q[7] = .24f; q[8] = -.12f * s; q[10] = -.62f + .05f * e; q[11] = .34f + .26f * e; q[13] = -1.10f; q[14] = -.42f; q[15] = -.20f + .26f * e; q[17] = -.45f; break; }
                default: q[8] = .35f * Wave(T, .37f, seed); break;
            }
            return false;
        }
        /// where the hammer is: three blows and a rest. Below 0 it rests, at .78 it hits
        public static float Beat(float T, float seed) { float u = Mathf.Repeat(T * 1.25f + seed, 5); return u < 3 ? u % 1 : -1; }
        /// how much a spark has grown, 0 to 1
        public static float Flare(float T, float seed) { float u = Mathf.Repeat(T * .30f + seed, 1); return u < .7f ? Mathf.SmoothStep(0, 1, u / .7f) : 1 - Mathf.SmoothStep(0, 1, (u - .7f) / .3f); }
        /// the broom of who sweeps: its upper end and the way it points, down to the ground before the feet. Both hands are then led to it
        public static void Broom(float T, Vector3 at, float yaw, out Vector3 top, out Vector3 way) { float s = Wave(T, 2.1f, -.4f), S = Mathf.Sin(yaw), C = Mathf.Cos(yaw), gx = -.05f + .34f * s, gz = .66f, hx = .02f + .07f * s, hz = .30f; var g = at + new Vector3(C * gx + S * gz, .02f, -S * gx + C * gz); var h = at + new Vector3(C * hx + S * hz, 1.22f, -S * hx + C * hz); way = g - h; way /= way.magnitude; top = g - way * 1.38f; }
        /// both arms round a box, leaning back against its weight
        public static void Load(float T, float sp, float[] q) { Rest(q); float k = Mathf.Clamp01(sp), s = Wave(T, 5.2f); q[10] = -.26f; q[14] = -.26f; q[11] = .02f; q[15] = -.02f; q[12] = -.03f; q[16] = .03f; q[13] = q[17] = -1.02f; q[4] = -.08f; q[6] = .05f * s * k; q[5] = .05f * s * k; q[7] = .10f; q[8] = 0; }
        /// down to a box and up again. k: how far down, 0 to 1. low: 1 on the ground, 0 at the height of the hands
        public static void Lift(float k, float low, float[] q) { Load(0, 0, q); float d = k * (.30f + .70f * low); q[1] = .30f * d; q[4] = Mathf.Lerp(-.08f, .72f, d); q[18] = -1.36f * d; q[22] = -1.16f * d; q[21] = 1.35f * d; q[25] = 1.30f * d; q[20] = -.05f - .12f * d; q[24] = .05f + .12f * d; q[10] = q[14] = -.26f - .62f * k; q[13] = q[17] = Mathf.Lerp(-1.02f, -.38f, k); q[7] = .10f + .10f * d; }
        /// a list carried along at a run
        public static void Carry(float T, float[] q) { Rest(q); q[14] = -.55f; q[15] = -.38f; q[17] = -1.40f; q[10] = -.15f + .22f * Wave(T, 8.4f); q[13] = -1.15f; q[11] = .14f; q[4] = .10f; q[7] = .10f; }
        /// answering somebody: the hands go along with the words
        public static void Talk(float T, float seed, float[] q) { Rest(q); float g = .5f + .5f * Wave(T, 1.3f, seed); q[4] = .02f + .02f * Wave(T, 1.6f, seed); q[8] = .08f * Wave(T, .37f, seed); q[7] = .03f * Wave(T, 2.6f, seed); q[10] = Mathf.Lerp(.05f, -.70f, g); q[13] = Mathf.Lerp(-.2f, -1.3f - .3f * Wave(T, 3.1f), g); q[11] = .25f * g; }
        /// on a bench. kind 0 looks about, 1 dozes, 2 reads, 3 talks. side: where the neighbour sits, -1 or 1 (the head turns that way)
        public static void Sit(float T, float seed, int kind, float side, bool speaks, float[] q)
        {
            Array.Clear(q, 0, 29); float br = Wave(T, kind == 1 ? .9f : 1.5f, seed); const float th = -1.36f, sh = 1.30f; q[18] = th; q[22] = th + .05f; q[21] = sh; q[25] = sh - .08f; q[20] = -.13f; q[24] = .13f; q[4] = .06f + .015f * br; q[26] = 1.45f; float leg = (.45f * Mathf.Cos(th) + .45f * Mathf.Cos(th + sh)) * Mathf.Cos(.13f); q[0] = SeatHigh + .10f - (leg + .05f);
            // hands on the thighs
            q[10] = -.34f; q[11] = .10f; q[13] = -.78f; q[14] = -.32f; q[15] = -.10f; q[17] = -.82f;
            if (kind == 1) { float nod = Mathf.SmoothStep(0, 1, Mathf.Repeat(T * .09f + seed, 1) * 1.15f); q[4] = .10f + .03f * br; q[7] = .34f + .20f * nod; q[9] = .16f; q[8] = .10f; q[11] = .34f; q[15] = -.34f; q[13] = q[17] = -1.0f; }
            else if (kind == 2) { q[10] = q[14] = -.70f; q[13] = q[17] = -1.18f; q[11] = .30f; q[15] = -.30f; q[7] = .40f; q[8] = .08f * Wave(T, .8f); }
            else if (kind == 3) { q[8] = side * (.62f + .06f * Wave(T, .7f, seed)); q[5] = side * .16f; if (speaks) { float g = .5f + .5f * Wave(T, 1.7f, seed); q[10] = -.62f - .35f * g; q[13] = -1.05f - .30f * Wave(T, 2.9f); q[11] = .18f; q[7] = .04f * Wave(T, 3.3f); } else q[7] = .05f * Mathf.Max(0, Wave(T, 4.2f)) * Gate(T, .8f, seed); }
            else { q[8] = .50f * Wave(T, .29f, seed); q[7] = -.05f + .05f * Wave(T, .41f, seed); }
        }
    }
}
