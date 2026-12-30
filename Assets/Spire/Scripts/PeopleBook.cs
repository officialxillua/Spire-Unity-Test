// The Warlock reads from the book. As long as it is drawn it lies open on the left hand: the thumb in the fold, the fingers behind the spine and the right cover, before the chest and turned to the face.
// Standing ready, the eyes go down to the page and up again, a finger or the stone follows a line, and now and then the right hand turns a page (PeoplePages.cs). A spell first takes the look from the page to the enemy, and the leaves turn by themselves.
// Running and in the air the book is held closer, in a dodge it is pressed shut to the chest, and against a blow it is held up like a shield.
// This is laid over the finished pose at the end of a picture (Rig.Drive), in the space of the figure as Unity sees it: the left is at -x. It touches nothing but the left arm, the head, and the right arm while a finger reads or turns a page.
using UnityEngine;

namespace SpireTest
{
    public partial class Reading
    {
        /// the switch: open book or, as before, a book that opens only for a spell. On in the editor, off in a build for players until it has been agreed on
        public static bool Open = Dev.Allowed;

        public readonly Figure f; public Belt of; readonly int hips, upper, neck, head, lleg, lshin, rleg, rshin; readonly int[] arm = new int[2], fore = new int[2], hand = new int[2], mid = new int[2]; readonly int[][] tail = new int[2][]; readonly bool[] root, side; readonly int[] digit, part; readonly int[] index = new int[3], thumb = new int[3];
        readonly Vector3[] knuckles = new Vector3[2]; readonly Vector3 along, across, palm, inHand; readonly Quaternion rest; readonly Vector3 ralong, rpalm; readonly Quaternion rrest;
        // how it is held just now: the middle of the spine seen from the chest, the way the pages look, the way their upper edge points, and how far it is open. fold: how much of the pages' look is towards the eyes
        struct Hold { public Vector3 at, look, top; public float open, eye; public Hold(float x, float y, float z, float lx, float ly, float lz, float tx, float ty, float tz, float open, float eye) { at = new Vector3(x, y, z); look = new Vector3(lx, ly, lz); top = new Vector3(tx, ty, tz); this.open = open; this.eye = eye; } }
        static readonly Hold Reads = new Hold(-.065f, -.055f, .38f, 0, .85f, -.55f, .10f, .5f, 1, 1, .62f), Walks = new Hold(-.230f, -.065f, .34f, 0, .85f, -.55f, .12f, .4f, 1, .95f, .6f), Runs = new Hold(-.215f, -.11f, .31f, .05f, .75f, -.60f, .18f, .55f, 1, .86f, .5f), Sprints = new Hold(-.160f, -.17f, .29f, .10f, 1, -.35f, .45f, .40f, .75f, .34f, 0),
            Tucks = new Hold(-.240f, -.24f, .20f, .12f, 1, -.15f, .25f, 0, 1, .04f, 0), Flies = new Hold(-.200f, -.07f, .33f, 0, .80f, -.55f, .10f, .4f, 1, .88f, .5f), Hurts = new Hold(-.130f, -.13f, .28f, .10f, .85f, -.50f, .45f, .3f, .85f, .55f, 0), Guards = new Hold(-.190f, .13f, .33f, 0, .42f, -1, 0, 1, .1f, 1, 0), Casts = new Hold(-.235f, -.065f, .33f, 0, .88f, -.50f, -.02f, .5f, 1, 1, .60f), Wide = new Hold(-.36f, -.035f, .20f, .1f, .85f, -.45f, -.25f, .65f, .8f, 1, .5f);
        Hold now = Reads; float open, openV, w, eyes, trace, still, page, stoneK; string was; float wasT; Vector3 aside, stone = new Vector3(0, .10f, 0); bool begun; float yaw, pace, front = .165f; Quaternion level = Quaternion.identity, held_; bool holds, bent; float side_; Vector3 elbow_;
        /// where the book lies, how far it is open, and the stone over it
        public Vector3 at; public Quaternion rot = Quaternion.identity; public float Opened { get { return open; } } public float Weight { get { return w; } }

        public Reading(Figure f)
        {
            this.f = f; var b = f.body; var J = f.J; hips = b.Bone("Hips"); upper = b.Bone("UpperChest"); neck = b.Bone("Neck"); head = b.Bone("Head"); lleg = b.Bone("LeftUpperLeg"); lshin = b.Bone("LeftLowerLeg"); rleg = b.Bone("RightUpperLeg"); rshin = b.Bone("RightLowerLeg");
            for (int s = 0; s < 2; s++) { string S = s == 0 ? "Right" : "Left"; arm[s] = b.Bone(S + "UpperArm"); fore[s] = b.Bone(S + "LowerArm"); hand[s] = b.Bone(S + "Hand"); mid[s] = b.Bone(S + "MiddleProximal"); knuckles[s] = (J[b.Bone(S + "IndexProximal")] - J[b.Bone(S + "LittleProximal")]).normalized; int n = 0; for (int i = hand[s] + 1; i < J.Length; i++) if (Under(i, hand[s])) n++; tail[s] = new int[n]; n = 0; for (int i = hand[s] + 1; i < J.Length; i++) if (Under(i, hand[s])) tail[s][n++] = i; }
            root = new bool[J.Length]; side = new bool[J.Length]; digit = new int[J.Length]; part = new int[J.Length]; for (int i = 0; i < J.Length; i++) { root[i] = b.names[i].EndsWith("Proximal"); side[i] = b.names[i].Contains("Thumb"); var n = b.names[i]; digit[i] = side[i] ? 4 : n.Contains("Index") ? 0 : n.Contains("Middle") ? 1 : n.Contains("Ring") ? 2 : 3; part[i] = root[i] ? 0 : n.EndsWith("Intermediate") ? 1 : 2; }
            string[] D = { "Proximal", "Intermediate", "Distal" }; for (int i = 0; i < 3; i++) { index[i] = b.Bone("RightIndex" + D[i]); thumb[i] = b.Bone("LeftThumb" + D[i]); }
            Axes(1, out along, out across, out palm); { var g = Hand_[b.female ? 0 : 1]; var up_ = along * Mathf.Cos(g[0]) + across * Mathf.Sin(g[0]); var out_ = Nrm(palm * Mathf.Cos(g[1]) + up_ * Mathf.Sin(g[1])); up_ = Nrm(up_ - out_ * Vector3.Dot(up_, out_)); rest = Quaternion.Inverse(Quaternion.LookRotation(up_, out_)); inHand = Quaternion.Inverse(rest) * -new Vector3(g[2], g[3], g[4]); } Vector3 beside; Axes(0, out ralong, out beside, out rpalm); rrest = Quaternion.Inverse(Quaternion.LookRotation(ralong, rpalm));
        }
        // the way of the fingers, the way to the thumb's side, and the way out of the palm, on the resting body
        void Axes(int s, out Vector3 a, out Vector3 u, out Vector3 q) { var J = f.J; a = (J[mid[s]] - J[hand[s]]).normalized; u = knuckles[s]; u = (u - a * Vector3.Dot(u, a)).normalized; q = Vector3.Cross(u, a); if (q.y > 0) q = -q; }
        /// every point of the skin and of the clothes on the resting body: how far the chest stands out in this outfit, there where the book is held
        public void Near(Vector3 p, BoneWeight w) { int b = w.boneIndex0; if (b < 1 || b > upper && b != neck) return; var q = p - f.J[upper]; if (q.x < -.30f || q.x > .12f || q.y < -.36f || q.y > .12f) return; float d = q.z + .012f; if (d > front) front = Mathf.Min(d, .27f); }
        bool Under(int i, int h) { while (i > h) i = f.body.up[i]; return i == h; }
        static float Sm(float a, float b, float x) { x = Mathf.Clamp01((x - a) / (b - a)); return x * x * (3 - 2 * x); }
        static float Near(float x, float to, float rate, float dt) { return x + (to - x) * (1 - Mathf.Exp(-rate * dt)); }
        static Vector3 Nrm(Vector3 v) { return Fighter.Nrm(v); }
        static Quaternion About(Vector3 a, float t) { float s = Mathf.Sin(t / 2); return new Quaternion(a.x * s, a.y * s, a.z * s, Mathf.Cos(t / 2)); }
        static Quaternion Least(Vector3 a, Vector3 b) { a = Nrm(a); b = Nrm(b); var c = Vector3.Cross(a, b); float e = Mathf.Max(1 + Vector3.Dot(a, b), .001f), m = 1 / Mathf.Sqrt(c.x * c.x + c.y * c.y + c.z * c.z + e * e); return new Quaternion(c.x * m, c.y * m, c.z * m, e * m); }

        /// what the figure is doing, as Rig knows it
        public struct Doing { public bool armed, tuck, hurt, guard, air, ready, casts; public string spell; public float t, hit, length, speed; }

        /// one picture. on: how far the book is at the hip (0: in the hand)
        public void Step(Doing d, Vector3 hip, Quaternion hipTurn, float on, Arms.Tome tome, float dt)
        {
            if (!begun) { begun = true; w = Open && d.armed ? 1 : 0; open = w; } float to = Open ? 1 - on : 0; w = Open || dt <= 0 ? to : Mathf.MoveTowards(w, 0, dt / .3f); if (w <= 0) { open = 0; openV = 0; trace = eyes = still = 0; was = null; aside = Vector3.zero; holds = bent = false; side_ = 0; if (kind >= 0) { tome.Free(false); Done(); } return; }
            // ---- which hold
            float raw = d.speed; pace = d.casts || dt <= 0 ? 0 : Near(pace, d.speed, 16, dt); d.speed = pace;
            var U = f.rot[upper]; var spine = U * Vector3.up; bool lies = spine.y < .45f, sprint = d.speed > 6.2f, run = d.speed > 2.9f, walk = d.speed > .3f; bool wide = d.casts && (d.spell == "xT7" && d.t > .10f && d.t < .70f || d.spell == "xT6" && d.t < .55f || d.spell == "xk1" && d.t > .60f && d.t < 1.20f || d.spell == "xT9" && d.t > .34f && d.t < .92f);
            var h = !d.armed ? Tucks : d.casts ? wide ? Wide : Casts : d.tuck || lies ? Tucks : d.hurt ? Hurts : d.guard ? Guards : d.air ? Flies : sprint ? Sprints : run ? Runs : walk ? Walks : Reads; float r = d.tuck ? 24 : d.casts ? 15 : d.guard || d.hurt ? 20 : 8.5f; { float k = dt > 0 ? 1 - Mathf.Exp(-r * dt) : 1; now.at += (h.at - now.at) * k; now.look += (h.look - now.look) * k; now.top += (h.top - now.top) * k; now.eye += (h.eye - now.eye) * k; now.open += (h.open - now.open) * k; }
            // it swings open once it has come to the hand, with a little life in it
            { float want = d.armed && on < .55f ? now.open : 0; wish = want; if (outK < .7f && open > .7f && w > .99f) want = Mathf.Max(want, .76f); /* first the thumb slips out, then it shuts */ float q = want > open ? 17 : 24; int c = Mathf.Max(1, Mathf.CeilToInt(dt / .008f)); for (int i = 0; i < c; i++) { float e = dt / c; openV += ((want - open) * q * q - 2 * (want > open ? .74f : .95f) * q * openV) * e; open += openV * e; } if (open < 0) { open = 0; openV = 0; } if (open > 1.08f) open = 1.08f; }
            // ---- reading: the page, then a look ahead, and again. A spell calls the look to the enemy, a long one lets it touch the page once more
            bool fresh = d.casts && (d.spell != was || d.t < wasT - .02f); if (fresh) { /* not at every spell, only now and then (Owen, 29 December) */ if (--spells < 0) { spells = (int)Dice(4, 8); tome.Turn(d.hit > .35f ? 3 : 1, d.hit > .35f ? .30f : .26f); } still = 0; } was = d.casts ? d.spell : null; wasT = d.t; still = d.ready || walk && !run ? still + dt : 0; Pages(d, fresh, on, raw, walk, run, tome, dt);
            float see = 0, finger = 0; const float Round = 8.4f; float u = Mathf.Repeat(still - .30f, Round); int round = Mathf.FloorToInt((still - .30f) / Round); if (d.ready && still > .30f) { see = Sm(0, .45f, u) * (1 - Sm(5.6f, 6.0f, u)); if (round % 2 == 0) finger = Sm(.9f, 1.5f, u) * (1 - Sm(4.4f, 5.0f, u)); }
            else if (walk && !run && still > .4f && !d.casts) see = .8f * Sm(.6f, 1.0f, u) * (1 - Sm(2.6f, 3.1f, u)) + .8f * Sm(4.8f, 5.2f, u) * (1 - Sm(6.4f, 6.9f, u));
            else if (d.casts && d.spell != "x3" && d.hit > .24f) see = .85f * (1 - Sm(.30f * d.hit, .62f * d.hit, d.t));
            if (d.casts && d.spell == "x3") see = 0; if (kind >= 0) finger = 0; see = Mathf.Max(see, Watching) * w; eyes = d.casts ? Mathf.MoveTowards(eyes, see, dt * 9) : Near(eyes, see, 9, dt); trace = d.casts || !d.ready ? Mathf.MoveTowards(trace, 0, dt / .10f) : Near(trace, finger * w, 9, dt);
            // where on the page: seven lines on the right one, one after the other
            if (d.ready || walk && !run) page = Mathf.Repeat(page + dt / 1.05f, 7); int line = (int)page; float inLine = page - line, x = Mathf.Lerp(.022f, .112f, Sm(0, .80f, inLine)); if (inLine > .80f) x = Mathf.Lerp(.112f, .022f, Sm(.80f, 1, inLine)); float z = .088f - .030f * (line + Sm(.80f, 1, inLine)); var spot = OnPage(x, .004f, z);

            // ---- the place: before the chest, level as long as the figure is upright
            var fw = U * Vector3.forward; float tip = Sm(.80f, .45f, spine.y); yaw = Mathf.Atan2(fw.x, fw.z) * .85f; var flat = About(Vector3.up, yaw); level = Quaternion.Slerp(flat, U, Mathf.Max(tip, .15f)); var C = f.at[upper]; float bob = Mathf.Sin(still * 1.7f) * .004f; offK = Near(offK, Leafs ? 1 : 0, 9, dt); var c0 = C + level * (now.at + new Vector3(0, bob, 0) + Off * offK);
            // Blood mirror: the book lies under the hand that is held over it
            float mirror = d.casts && d.spell == "xT8" ? Sm(.04f, .17f, d.t) * (1 - Sm(.46f, .68f, d.t)) : 0; if (mirror > 0) { var p = f.at[hand[0]] + f.rot[hand[0]] * ((f.J[mid[0]] - f.J[hand[0]]) * .85f); c0 = Vector3.Lerp(c0, p + f.rot[hand[0]] * rpalm * .178f + level * new Vector3(0, 0, .02f), mirror); }
            var eye = f.at[head] + f.rot[head] * new Vector3(0, .085f, .09f); var L = Nrm(level * Nrm(now.look)); L = Nrm(L * (1 - now.eye * (1 - tip)) + Nrm(eye - c0) * (now.eye * (1 - tip))); if (mirror > 0) L = Nrm(Vector3.Lerp(L, f.rot[hand[0]] * rpalm * -1, mirror * .5f)); var T = level * Nrm(now.top); T = Nrm(T - L * Vector3.Dot(T, L)); var Q = Quaternion.LookRotation(T, L);
            // it never whirls about in the hand
            { var q = Quaternion.Inverse(level) * Q; if (holds && dt > 0) { float an = Quaternion.Angle(held_, q), most = (d.tuck || lies ? 1600 : 780) * dt; if (an > most) q = Quaternion.Slerp(held_, q, most / an); } held_ = q; holds = true; Q = level * q; }
            c0 += Clear(c0, Q, d.casts || d.guard ? .9f : 1 - Mathf.Max(trace, pageK), dt); if (c0.y < .22f) c0.y = .22f;

            // ---- the left arm
            var R = Q * rest; var wrist = c0 - R * inHand; Limb(1, wrist, R, w, level * new Vector3(-.55f, -.85f, -.30f), .55f); var hq = f.rot[hand[1]]; elbow_ = Quaternion.Inverse(U) * (f.at[fore[1]] - f.at[arm[1]]); bent = true; // where the elbow is now, for the next picture
            Fingers(hq, tome.Turns || Coming, Coming || tome.ByHand ? .11f : tome.Each * .24f, dt); var held = f.at[hand[1]] + hq * inHand; var turned = hq * Quaternion.Inverse(rest); at = Vector3.Lerp(held, hip, on);
rot = Way(turned, hipTurn, on);

            // ---- the head
            if (eyes > .002f) { gazeK = Near(gazeK, Watching > .01f ? 1 : 0, 8, dt); if (kind >= 0) gaze = new Vector3(touch.x * .7f, .03f + touch.y * .2f, .03f); var to_ = held + turned * Vector3.Lerp(new Vector3(Mathf.Lerp(0, spot.x, .5f), .03f, .02f + spot.z * .3f), gaze, gazeK); var H = f.rot[head]; var e0 = f.at[head] + H * new Vector3(0, .085f, .09f); var g = Quaternion.Inverse(U) * Nrm(to_ - e0); var g0 = Quaternion.Inverse(U) * (H * Vector3.forward); float p1 = Mathf.Clamp(Mathf.Asin(Mathf.Clamp(-g.y, -1, 1)) * .80f, -.4f, .80f), y1 = Mathf.Clamp(Mathf.Atan2(g.x, g.z) * .75f, -.75f, .75f); var want = U * (About(Vector3.up, y1) * About(Vector3.right, p1)); f.rot[neck] = Quaternion.Slerp(f.rot[neck], Quaternion.Slerp(U, want, .45f), eyes); f.Chain(head); f.rot[head] = Quaternion.Slerp(H, want, eyes); }

            // ---- the stone and the leaves, then the finger that reads or turns the page
            { float busy = d.casts ? 1 : 0, low = (1 - busy) * (1 - trace) * eyes; var goal = Vector3.Lerp(new Vector3(0, .085f, .115f), OnPage(x, .030f, z), low); if (Paging && !d.casts) goal = new Vector3(0, .10f, .185f); /* out of the way of the leaf */ if (d.casts) goal = new Vector3(0, .17f + .02f * Mathf.Sin(d.t * 9), .02f); stone += (goal - stone) * (1 - Mathf.Exp(-(d.casts ? 12 : 14) * dt)); stoneK = Near(stoneK, open < .45f ? 0 : d.casts ? 1 : .55f, 10, dt); }
            tome.Read(open, stone, stoneK, dt);
            if (trace > .002f)
            {
                var P = held + turned * OnPage(x, .031f + .07f * (1 - trace), z); Vector3 pn = turned * Vector3.up, up = turned * Vector3.forward, right = turned * Vector3.right; var tipWay = Nrm(up * .55f - right * .45f - pn * 1.15f); var pal = Nrm(-pn * .55f - right * .75f); pal = Nrm(pal - tipWay * Vector3.Dot(pal, tipWay)); var RR = Quaternion.LookRotation(tipWay, pal) * rrest;
                var J = f.J; var end = J[index[2]] + Nrm(J[index[2]] - J[index[1]]) * .026f - J[hand[0]]; Limb(0, P - RR * end, RR, trace, level * new Vector3(.75f, -.75f, -.25f), .35f); foreach (int i in tail[0]) { bool on_ = i == index[0] || i == index[1] || i == index[2]; bool th = side[i]; float a = on_ ? .06f : th ? -.15f : root[i] ? .75f : 1.05f; var g = f.rot[f.body.up[i]] * (th ? About(knuckles[0], -a * .6f) : About(knuckles[0], -a)); f.rot[i] = Quaternion.Slerp(f.rot[i], g, trace); f.Chain(i); }
            }
            PageArm(tome, held, turned, C, U);
        }
        // between the hand and the hip it turns the same way round from the first picture to the last
        Quaternion Way(Quaternion a, Quaternion b, float u) { if (u <= 0) { side_ = 0; return a; } if (u >= 1) { side_ = 0; return b; } float e = a.x * b.x + a.y * b.y + a.z * b.z + a.w * b.w; if (side_ == 0) side_ = e < 0 ? -1 : 1; e *= side_; float A = 1 - u, B = u; if (e < .9995f) { float an = Mathf.Acos(Mathf.Clamp(e, -.999f, 1)), n = Mathf.Sin(an); A = Mathf.Sin(A * an) / n; B = Mathf.Sin(B * an) / n; } B *= side_; float x = a.x * A + b.x * B, y = a.y * A + b.y * B, z = a.z * A + b.z * B, v = a.w * A + b.w * B, m = 1 / Mathf.Max(1e-5f, Mathf.Sqrt(x * x + y * y + z * z + v * v)); return new Quaternion(x * m, y * m, z * m, v * m); }
        // a place over the right page: x from the fold outwards, h above the paper, z up the page
        Vector3 OnPage(float x, float h, float z) { float e = Mathf.PI / 2 - Arms.Tome.Spread(open), c = Mathf.Cos(e), s = Mathf.Sin(e); return new Vector3(.028f + x * c - (.036f + h) * s, x * s + (.036f + h) * c, z); }

        // the way the book has to give so that it lies in no thigh, not in the chest, the face or the other arm
        Vector3 Clear(Vector3 c, Quaternion Q, float other, float dt)
        {
            float ph = Arms.Tome.Spread(open), s0 = Mathf.Sin(ph), c0 = Mathf.Cos(ph); var way = Vector3.zero; var ahead = level * Vector3.forward; Vector3 hd = f.at[head] + f.rot[head] * new Vector3(0, .09f, .01f);
            for (int round = 0; round < 6; round++)
            {
                float worst = .001f; var push = Vector3.zero; for (int i = 0; i < 18; i++)
                {
                    float q = i % 3 * .105f, e = i / 3 % 3 - 1, g = i < 9 ? -1 : 1; var p = c + way + Q * new Vector3(g * (.028f + s0 * q), c0 * q, e * .142f); 
                    Bone(p, f.at[lleg], f.at[lshin], .118f, .085f, ahead * .5f + Vector3.up, 1, ref worst, ref push); Bone(p, f.at[rleg], f.at[rshin], .118f, .085f, ahead * .5f + Vector3.up, 1, ref worst, ref push); Bone(p, f.at[hips], f.at[upper] + f.rot[upper] * new Vector3(0, .06f, 0), front, front, ahead, 1, ref worst, ref push); Bone(p, hd, hd + Vector3.up * .02f, .150f, .150f, ahead - Vector3.up * .6f, 1, ref worst, ref push);
                    if (bent) Bone(p, f.at[arm[1]], f.at[arm[1]] + f.rot[upper] * elbow_, .090f, .062f, ahead, 1, ref worst, ref push);
                    if (other > .05f) { Bone(p, f.at[fore[0]], f.at[hand[0]], .055f * other, .050f * other, level * new Vector3(-1, -.3f, 0), other, ref worst, ref push); Bone(p, f.at[hand[0]], f.at[mid[0]] + f.rot[hand[0]] * ralong * .09f, .045f * other, .035f * other, level * new Vector3(-1, -.3f, 0), other, ref worst, ref push); }
                }
                if (worst <= .0011f) break; way += push * 1.15f;
            }
            float m = way.magnitude; if (m > .30f) way *= .30f / m; aside += (way - aside) * (dt > 0 ? 1 - Mathf.Exp(-(m > aside.magnitude ? 30 : 8) * dt) : 1); return aside;
        }
        static void Bone(Vector3 p, Vector3 a, Vector3 b, float r0, float r1, Vector3 to, float k, ref float worst, ref Vector3 push) { var d = b - a; float t = Mathf.Clamp01(Vector3.Dot(p - a, d) / Mathf.Max(1e-6f, d.sqrMagnitude)); var x = p - a - d * t; float l = x.magnitude, need = (r0 + (r1 - r0) * t - l) * k; if (need <= worst) return; worst = need; push = Nrm((l > 1e-4f ? x / l : Vector3.zero) * .6f + Nrm(to) * .7f) * need; }

        // an arm that brings the hand to a place and a turn. The forearm rolls with the hand, as arms do
        void Limb(int s, Vector3 goal, Quaternion R, float k, Vector3 elbow, float roll, float fold = .36f)
        {
            int a = arm[s], b = fore[s], h = hand[s]; Vector3 S = f.at[a], E = f.at[b], W = f.at[h]; float b1 = (E - S).magnitude, b2 = (W - E).magnitude, full = (b1 + b2) * .985f, least = fold * (b1 + b2); var v = W + (goal - W) * k - S; float D = v.magnitude; if (D > full) { v *= full / D; D = full; } if (D < least) { v *= least / Mathf.Max(D, 1e-4f); D = least; }
            var n = v / D; float x = Mathf.Clamp((b1 * b1 - b2 * b2 + D * D) / (2 * D), -b1, b1), y = Mathf.Sqrt(Mathf.Max(0, b1 * b1 - x * x)); Vector3 k0 = E - S, bend = Nrm(k0 - n * Vector3.Dot(k0, n)) * (1 - k) + Nrm(elbow - n * Vector3.Dot(elbow, n)) * k; bend = Nrm(bend - n * Vector3.Dot(bend, n)); var E1 = S + n * x + bend * y; var W1 = S + v; var q1 = Least(E - S, E1 - S); f.rot[a] = q1 * f.rot[a]; var q2 = Least(q1 * (W - E), W1 - E1); var rb = q2 * q1 * f.rot[b]; var rh = Quaternion.Slerp(f.rot[h], R, k);
            var ax = Nrm(W1 - E1); var pl = s == 1 ? palm : rpalm; Vector3 p0 = rb * pl, p1 = rh * pl; p0 = Nrm(p0 - ax * Vector3.Dot(p0, ax)); p1 = Nrm(p1 - ax * Vector3.Dot(p1, ax)); float t = Mathf.Atan2(Vector3.Dot(Vector3.Cross(p0, p1), ax), Vector3.Dot(p0, p1)); f.rot[b] = About(ax, t * roll * k) * rb; f.Chain(b); f.Chain(h); f.rot[h] = rh; f.Chain(h); foreach (int i in tail[s]) { f.Chain(i); }
        }
// How it is held (Owen showed it with a folded piece of cardboard): the hand comes from below to the middle of the lower edge. The thumb lies on the paper in the fold and points up along it,
        // the fingers are behind: the first one up the spine, the others spread like a fan over the back of the right cover. So the spine is clamped between the thumb and the fingers.
        // All of this is reckoned in the space of the book: x to the reader's right, y out of the pages, z up the page.
        // of the body, woman and man: how far the fingers lean to the right, how far the hand leans back, and where the wrist is
        static readonly float[][] Hand_ = { new[] { .30f, 0, -.002f, -.045f, -.182f }, new[] { .30f, 0, -.002f, -.046f, -.205f } };
        // the way of each finger over the cover (0 straight up), the half of its thickness; then for the thumb: how far beside the fold, how high over the leather, how it turns about itself, and how far beside the fold the thicker thumb of the man lies
        static readonly float[] Fan = { .06f, .34f, .62f, .88f }, Thick = { .0125f, .0140f }, Thumb_ = { -.021f, .021f, 0, -.030f, .029f };
        float outK, sideK, wish, clearK; // the thumb: lifted from the paper, laid round the left cover of a shut book, and drawn off below the lower edge, where no leaf comes
        // the back of the book under a place, how far the covers are open
        static float Back(float x, float e) { return x < .031f ? -.0195f : Mathf.Max(-.0195f, -.0145f + (x - .028f) * Mathf.Tan(Mathf.Min(e, 1.35f))); }
        void Fingers(Quaternion H, bool busy, float quick, float dt)
        {
            var J = f.J; bool woman = f.body.female; float e = Mathf.PI / 2 - Arms.Tome.Spread(open), r = Thick[woman ? 0 : 1]; var B = Quaternion.Inverse(rest); int hd = hand[1];
            { float o = busy || wish < .74f ? 1 : 0, s = wish < .74f && open < .62f ? 1 : 0; outK = dt > 0 ? Mathf.MoveTowards(outK, o, dt / (o > outK ? busy ? quick : .07f : .16f)) : o; if (busy || wish < .74f) { float c = busy ? 1 : 0; clearK = dt > 0 && outK > .3f ? Mathf.MoveTowards(clearK, c, dt / .08f) : c; } sideK = dt > 0 ? Mathf.MoveTowards(sideK, s, dt / .12f) : s; if (outK < .5f) sideK = Mathf.Min(sideK, outK * 2); }
            Vector3 q = Vector3.zero, dir = Vector3.zero; foreach (int i in tail[1])
            {
                int d = digit[i], u = part[i]; if (d == 4) continue; if (u == 0) q = rest * (J[i] - J[hd] - inHand);
                if (u < 2)
                {
                    float len = (J[i + 1] - J[i]).magnitude, a = Fan[d]; var over = new Vector3(Mathf.Sin(a), 0, Mathf.Cos(a)); var x = q + over * len; float y = Mathf.Clamp((Back(x.x, e) - r - q.y) / len, u == 0 ? -.55f : dir.y - .5f, u == 0 ? .70f : .93f); dir = over * Mathf.Sqrt(1 - y * y) + Vector3.up * y; q += dir * len;
                }
                // the last joint of a finger goes on as the one before it does
                int k = u < 2 ? i : i - 1; f.rot[i] = Quaternion.Slerp(f.rot[i], H * Least(J[k + 1] - J[k], B * dir), w); f.Chain(i);
            }
            // the thumb: up in front of the lower edge, over it, and flat along the fold
            {
                int a = thumb[0], b = thumb[1], c = thumb[2]; Vector3 p0 = rest * (J[a] - J[hd] - inHand); float l0 = (J[b] - J[a]).magnitude, l1 = (J[c] - J[b]).magnitude; float k = Sm(0, 1, outK), s = Sm(0, 1, sideK), clear = Sm(0, 1, clearK);
                Vector3 lay = new Vector3(Thumb_[woman ? 0 : 3], Thumb_[woman ? 1 : 4] + r * .65f, 0); { float x = lay.x - p0.x, y = lay.y - p0.y, l = .965f * (l0 + l1); lay.z = p0.z + Mathf.Sqrt(Mathf.Max(.0004f, l * l - x * x - y * y)); }
                var off = new Vector3(p0.x - .020f, p0.y + .80f * (l0 + l1), p0.z + Mathf.Lerp(.18f, -.30f, clear) * (l0 + l1)); var beside = new Vector3(-.056f, p0.y + .66f * (l0 + l1), p0.z + .40f * (l0 + l1)); var go = Vector3.Lerp(Vector3.Lerp(lay, off, k) + new Vector3(0, .012f * Mathf.Sin(Mathf.PI * k), 0), beside, s);
                var v = go - p0; float D = Mathf.Clamp(v.magnitude, .3f * (l0 + l1), .985f * (l0 + l1)); var n = Nrm(v); float m = Mathf.Clamp((l0 * l0 - l1 * l1 + D * D) / (2 * D), -l0, l0), h = Mathf.Sqrt(Mathf.Max(0, l0 * l0 - m * m)); var pole = new Vector3(-.15f, .75f, -.65f); pole = Nrm(pole - n * Vector3.Dot(pole, n)); var knee = p0 + n * m + pole * h; var end = p0 + n * D;
                var tip = Nrm(Vector3.Lerp(Vector3.Lerp(new Vector3(.04f, -.04f, 1), Vector3.Lerp(new Vector3(-.25f, .75f, .6f), new Vector3(-.15f, .95f, -.15f), clear), k), new Vector3(.05f, .85f, .5f), s)); float tw = Thumb_[2];
                Thumb(a, H, B * (knee - p0), J[b] - J[a], tw); Thumb(b, H, B * (end - knee), J[c] - J[b], tw); Thumb(c, H, B * tip, J[c] - J[b], tw);
            }
        }
        void Thumb(int i, Quaternion H, Vector3 to, Vector3 bone, float turn) { f.rot[i] = Quaternion.Slerp(f.rot[i], H * (About(Nrm(to), turn) * Least(bone, to)), w); f.Chain(i); }
    }
}
