// The Warlock's book when it is put away: it hangs shut at the left hip, sways with the steps, is pushed aside by the thigh, and who stands or walks at ease presses it to the side: the palm flat on its cover, the fingers straight and together, the pages forward.
// Everything is counted in the space of the figure (Figure.at, Figure.rot), as Unity sees it: the left is at -x.
using UnityEngine;

namespace SpireTest
{
    public class Belt
    {
        readonly Figure f; readonly int hips, leg, shin, thigh, knee, arm, fore, hand, mid, first, little; readonly int[] tail; Vector3 off, reach; Quaternion rest, hold; Quaternion[] curl; float girth = .06f, cy, cz, easy;
        float on, touch, near, clear, sway, swayV, still, prone, seated, raised; bool was, begun;
        /// where the book lies, and how far it is on the hip (0: in the hand)
        public Vector3 at; public Quaternion rot = Quaternion.identity; public float On { get { return on * on * (3 - 2 * on); } }
        /// the place at the hip alone, for the open book (PeopleBook.cs)
        public Vector3 Hip; public Quaternion HipTurn = Quaternion.identity;
        /// half as thick as the shut book, its length behind the spine, and how far it reaches up and down from the middle of the spine
        const float Thick = .034f, Deep = .20f, High = .142f;

        public Belt(Figure f)
        {
            this.f = f; var b = f.body; hips = b.Bone("Hips"); leg = b.Bone("LeftUpperLeg"); shin = b.Bone("LeftLowerLeg"); thigh = b.Bone("RightUpperLeg"); knee = b.Bone("RightLowerLeg"); arm = b.Bone("LeftUpperArm"); fore = b.Bone("LeftLowerArm"); hand = b.Bone("LeftHand"); mid = b.Bone("LeftMiddleProximal"); first = b.Bone("LeftIndexProximal"); little = b.Bone("LeftLittleProximal");
            int n = 0; for (int i = hand + 1; i < f.J.Length; i++) if (Under(i)) n++; tail = new int[n]; n = 0; for (int i = hand + 1; i < f.J.Length; i++) if (Under(i)) tail[n++] = i;
            var J = f.J; cy = J[leg].y - .115f; cz = J[leg].z + .005f; var way = (J[mid] - J[hand]).normalized; var side = J[first] - J[little]; side = (side - way * Vector3.Dot(side, way)).normalized; reach = J[mid] - J[hand]; rest = Inv(Basis(way, side)); Grasp(way, side);
        }
        bool Under(int i) { while (i > hand) i = f.body.up[i]; return i == hand; }
        /// every point of the skin and of the clothes, on the resting body. It is moved to where it is when the figure stands at ease, with the left foot turned out; of those that lie side by side only the outermost counts
        const int Ny = 38, Nz = 32; readonly Vector3[] outer = new Vector3[Ny * Nz]; Vector3[] few; Quaternion lean = Quaternion.identity; static readonly Vector3 Heart = new Vector3(0, Page / 2, 0);
        static readonly Quaternion Ease_ = Unit(new Quaternion(-.028f, -.178f, .005f, .9835f));
        public void Near(Vector3 p, BoneWeight w) { if (p.x > -.02f || p.x < -.42f || p.y > cy + .4f || p.y < cy - .4f) return; float k0 = (Of(w.boneIndex0) ? w.weight0 : 0) + (Of(w.boneIndex1) ? w.weight1 : 0) + (Of(w.boneIndex2) ? w.weight2 : 0) + (Of(w.boneIndex3) ? w.weight3 : 0); if (k0 > 0) { var A = f.J[leg]; p += (A + Ease_ * (p - A) - p) * k0; } int i = Mathf.FloorToInt((p.y - cy + .24f) / .56f * Ny), k = Mathf.FloorToInt((p.z - cz + .22f) / .44f * Nz); if (i < 0 || k < 0 || i >= Ny || k >= Nz) return; k += i * Nz; if (p.x < outer[k].x) outer[k] = p; }
        bool Of(int bone) { return bone == leg || bone == shin; }
        // how the book lies closest to this body in these clothes: turned, leaned and moved a little, until as much of its inner cover as can be has something behind it
        readonly float[] cell = new float[30]; float Try(float turn, float tilt, float up, float ahead, out Vector3 at, out Quaternion q)
        {
            q = About(Vector3.forward, turn) * About(Vector3.up, tilt); var R = Basis(Vector3.up, Vector3.forward) * q; var c = new Vector3(0, cy + up, cz + ahead); Vector3 X = R * new Vector3(1, 0, 0), Y = R * Vector3.up, Z = R * Vector3.forward; for (int i = 0; i < 30; i++) cell[i] = -9; float most = -9;
            for (int i = 0; i < few.Length; i++) { var p = few[i]; if (p.x == 0) continue; float dx = p.x, dy = p.y - c.y, dz = p.z - c.z; Vector3 l; l.z = dx * Z.x + dy * Z.y + dz * Z.z; if (l.z > High + .008f || l.z < -High - .008f) continue; l.y = dx * Y.x + dy * Y.y + dz * Y.z; if (l.y > Page / 2 + .008f || l.y < -Page / 2 - .008f) continue; l.x = dx * X.x + dy * X.y + dz * X.z; if (l.x < 0) continue; int a = Mathf.Clamp((int)((l.y / Page + .5f) * 5), 0, 4), b = Mathf.Clamp((int)((l.z / High + 1) * 3), 0, 5); if (l.x > cell[a * 6 + b]) cell[a * 6 + b] = l.x; if (l.x > most) most = l.x; }
            float gap = 0; for (int i = 0; i < 30; i++) gap += Mathf.Min(.14f, most - cell[i]); at = c + R * new Vector3(most + Face + .004f, 0, 0); return gap / 30 + .02f * (Mathf.Abs(turn) + Mathf.Abs(tilt)) + .30f * Mathf.Abs(up - easy) + .12f * Mathf.Abs(ahead);
        }
        public void Fitted()
        {
            // looked for among a few points, and laid on at last with all of them
            few = new Vector3[(Ny / 2) * (Nz / 2)]; for (int i = 0; i < Ny; i++) for (int k = 0; k < Nz; k++) { int o = i / 2 * (Nz / 2) + k / 2; var p = outer[i * Nz + k]; if (p.x < few[o].x) few[o] = p; }
            // as high as the hand hangs when the arm is at ease
            easy = Mathf.Clamp(f.J[arm].y - .02f - .93f * ((f.J[fore] - f.J[arm]).magnitude + (f.J[hand] - f.J[fore]).magnitude) - reach.magnitude * .9f - cy, -.08f, .02f); Vector3 at, best = new Vector3(-.25f, cy, cz); Quaternion q; float low = 99, t0 = 0, l0 = 0, t1 = 0, l1 = 0, u0 = 0, a0 = 0; for (float t = -.45f; t < .5f; t += .15f) for (float l = -.20f; l < .41f; l += .10f) for (int u = 0; u < 3; u++) for (int a = -1; a < 2; a++) { float c = Try(t, l, easy + (u - 1) * .03f, a * .03f, out at, out q); if (c < low) { low = c; t0 = t1 = t; l0 = l1 = l; u0 = easy + (u - 1) * .03f; a0 = a * .03f; } }
            for (int t = -2; t < 3; t++) for (int l = -2; l < 3; l++) { float c = Try(t0 + t * .04f, l0 + l * .03f, u0, a0, out at, out q); if (c < low) { low = c; t1 = t0 + t * .04f; l1 = l0 + l * .03f; } }
            few = outer; Try(t1, l1, u0, a0, out best, out lean); few = null;
            off = best - f.J[hips];
            // so thick is the thigh at most that the book need not give way to it at rest
            var Q = Basis(Vector3.up, Vector3.forward) * lean; Vector3 A = f.J[leg], T = Ease_ * (f.J[shin] - A); float L = T.magnitude; T = T / L; girth = .16f; for (int i = 0; i < 6; i++) { var d = best + Q * (new Vector3(-Thick, (i & 1) * Page, (i / 2 - 1) * High) - Heart) - A; float x = Mathf.Clamp(Vector3.Dot(d, T), 0, L); girth = Mathf.Min(girth, ((d - T * x).magnitude - .008f) / (1 - .30f * x / L)); } girth = Mathf.Max(.05f, girth);
        }

        // the hand on the book, found once: the palm lies flat on the outer cover, and so does every finger, joint by joint
        // Face: half as thick as the covers with what is set on them, Page: how far the edge of the pages is from the spine
        const float Face = .0405f, Page = .187f; static readonly string[] Digits = { "Index", "Middle", "Ring", "Little", "Thumb" };
        static bool In(Vector3 q, float r) { return Mathf.Abs(q.x) < Face + r && q.y > -r && q.y < Page + r && Mathf.Abs(q.z) < High + r; }
        void Grasp(Vector3 way, Vector3 side)
        {
            var J = f.J; var b = f.body; hold = Basis(Fighter.Nrm(new Vector3(-.06f, .42f, -.90f)), new Vector3(0, .90f, .42f)) * rest; var pn = Vector3.Cross(side, way); if (pn.y > 0) pn = pn * -1; pn = Fighter.Nrm(pn - way * Vector3.Dot(pn, way)); var beside = Fighter.Nrm(side - way * Vector3.Dot(side, way)); curl = new Quaternion[J.Length]; for (int i = 0; i < curl.Length; i++) curl[i] = hold; var W = Wrist;
            foreach (var n in Digits)
            {
                bool thumb = n == "Thumb"; int a = b.Bone("Left" + n + "Proximal"), m = b.Bone("Left" + n + "Intermediate"), z = b.Bone("Left" + n + "Distal"); int[] c = { a, m, z }; var at = W + hold * (J[a] - J[hand]);
                for (int k = 0; k < 3; k++)
                {
                    // straight along the hand, the thumb beside it; then down until it lies on the cover
                    var bone = k < 2 ? J[c[k + 1]] - J[c[k]] : Fighter.Nrm(J[z] - J[m]) * (thumb ? .030f : .024f); var to = Fighter.Nrm(thumb ? way * (k == 0 ? .80f : .95f) + beside * (k == 0 ? .60f : .30f) : way); var ax = Fighter.Nrm(Vector3.Cross(to, pn)); var flat = Least(bone, to); float x = thumb ? -.9f : -.35f, most = thumb ? .25f : k == 0 ? .30f : .22f; var best = About(ax, x) * flat;
                    for (; x <= most; x += .02f) { var q = About(ax, x) * flat; bool hit = false; for (int e = 1; e <= 4 && !hit; e++) hit = In(at + hold * (q * (bone * (e * .25f))), thumb ? .019f : .0135f); if (hit) break; best = q; }
                    curl[c[k]] = hold * best; at += hold * (best * bone);
                }
            }
        }
        // the wrist, seen from the book: the knuckles come to lie on the middle of the cover
        Vector3 Wrist { get { return new Vector3(Face + .0235f, Page * .5f + .028f, -.004f) - hold * reach; } }
        static Quaternion About(Vector3 a, float t) { float s = Mathf.Sin(t / 2); return new Quaternion(a.x * s, a.y * s, a.z * s, Mathf.Cos(t / 2)); }
        static Quaternion Inv(Quaternion q) { return new Quaternion(-q.x, -q.y, -q.z, q.w); }
        // a turn that brings the z axis onto one direction and the y axis as near as it can to another
        static Quaternion Basis(Vector3 z, Vector3 y) { z = Fighter.Nrm(z); y = Fighter.Nrm(y - z * Vector3.Dot(y, z)); return M3.Cols(Vector3.Cross(y, z), y, z).Q; }
        static Quaternion Unit(Quaternion q) { float m = 1 / Mathf.Sqrt(q.x * q.x + q.y * q.y + q.z * q.z + q.w * q.w); return new Quaternion(q.x * m, q.y * m, q.z * m, q.w * m); }
        static Quaternion Mix(Quaternion a, Quaternion b, float u) { float s = a.x * b.x + a.y * b.y + a.z * b.z + a.w * b.w < 0 ? -u : u, v = 1 - u; return Unit(new Quaternion(a.x * v + b.x * s, a.y * v + b.y * s, a.z * v + b.z * s, a.w * v + b.w * s)); }
        static Quaternion Least(Vector3 a, Vector3 b) { a = Fighter.Nrm(a); b = Fighter.Nrm(b); var c = Vector3.Cross(a, b); return Unit(new Quaternion(c.x, c.y, c.z, Mathf.Max(1 + Vector3.Dot(a, b), .001f))); }
        static float Ease(float x) { x = Mathf.Clamp01(x); return x * x * (3 - 2 * x); }

        /// one picture. armed: the book is wanted in the hand. idle: the figure stands or strolls and does nothing else. inHand, handTurn: where the book would lie in the hand
        public void Step(bool armed, bool idle, Vector3 inHand, Quaternion handTurn, float dt)
        {
            if (!begun) { begun = true; was = armed; on = armed ? 0 : 1; touch = !armed && idle ? 1 : 0; still = idle ? 1 : 0; }
            if (was != armed) { was = armed; if (!armed) near = .55f; } near = Mathf.Max(0, near - dt); on = Mathf.Clamp01(on + (armed ? -dt / .28f : dt / .42f));
            // the hip carries it; the thigh swings it and pushes it out
            var H = f.rot[hips]; var A = f.at[leg]; var T = f.at[shin] - A; var fw = H * Vector3.forward; var spine = H * Vector3.up;
            // who swims lies stretched out: then the hip alone says where the book is, as if it were strapped on. A dodge is over before that begins
            prone = Mathf.Clamp(prone + (spine.y < .5f && spine.y > -.5f ? dt : -2 * dt), 0, .8f); float lie = Ease((prone - .30f) / .5f); var flat = Fighter.Nrm(new Vector3(fw.x, 0, fw.z)); var Up = Fighter.Nrm(Vector3.up * (1 - lie) + spine * lie); fw = flat * (1 - lie) + fw * lie; fw = Fighter.Nrm(fw - Up * Vector3.Dot(fw, Up)); var out_ = Vector3.Cross(fw, Up);
            // who sits has the book standing on the seat beside him, and not in the wood
            var T2 = f.at[knee] - f.at[thigh]; float sits = Mathf.Min(Vector3.Dot(T, fw) / Mathf.Max(T.magnitude, 1e-4f), Vector3.Dot(T2, fw) / Mathf.Max(T2.magnitude, 1e-4f)); seated += (Ease((sits - .90f) / .07f) * Ease((spine.y - .5f) / .3f) - seated) * (1 - Mathf.Exp(-7 * dt));
            raised += (Ease((sits - .52f) / .16f) * (1 - lie) - raised) * (1 - Mathf.Exp(-7 * dt)); /* on a horse it hangs as high as the hip, clear of the saddle */ float pitch = Mathf.Atan2(Vector3.Dot(T, fw), Mathf.Max(.05f, -Vector3.Dot(T, Up))); int c = Mathf.Max(1, Mathf.CeilToInt(dt / .008f)); for (int k = 0; k < c; k++) { float e = dt / c; swayV += ((-.22f * pitch * (1 - lie) * (1 - seated) - sway) * 130 - 9 * swayV) * e; sway += swayV * e; }
            float s = Mathf.Clamp(sway, -.35f, .35f); var up = Up * Mathf.Cos(s) + fw * Mathf.Sin(s) - out_ * .05f; var Q = Mix(Basis(up, fw), H * Basis(Vector3.up, Vector3.forward), .35f) * lean; var p = f.at[hips] + H * off - Q * Heart + Up * (.115f * seated + Mathf.Max(0, .035f - easy) * raised); float L = T.magnitude, push = 0; var t = T / Mathf.Max(L, 1e-4f);
            for (int i = 0; i < 6; i++) { var q = p + Q * new Vector3(-Thick, (i & 1) * Deep, (i / 2 - 1) * High) - A; float x = Mathf.Clamp(Vector3.Dot(q, t), 0, L), r = girth * (1 - .30f * x / L) + .008f + .022f * lie; var d = q - t * x; float o = Vector3.Dot(d, out_), m = Mathf.Max(0, d.sqrMagnitude - o * o); if (m < r * r) push = Mathf.Max(push, Mathf.Sqrt(r * r - m) - o); } /* loose in a run it keeps off the coat that swings */ p += out_ * (Mathf.Min(push, .16f + .12f * lie) + (.022f * (1 - Ease(touch)) * (1 - seated) + Mathf.Min(.016f, Mathf.Abs(pitch) * .03f)) * (1 - lie));
            float w = On; Hip = p; HipTurn = Q; at = Vector3.Lerp(inHand, p, w); rot = Mix(handTurn, Q, w);
            // the hand: resting on it while the figure stands, and there for a moment when it is put away
            still = Mathf.Clamp01(still + (idle ? dt / .35f : -dt / .16f)); float to = armed ? 0 : Mathf.Max(Ease(still), near > 0 ? Ease(near / .20f) : 0); touch += Mathf.Clamp(to - touch, -dt / .20f, dt / .22f); float g = Ease(touch);
            Vector3 S = f.at[arm], E = f.at[fore], W = f.at[hand]; float b1 = (E - S).magnitude, b2 = (W - E).magnitude;
            // an arm that swings goes round the book, and not through it
            if (!armed || clear > .001f)
            {
                float deep = 0; if (!armed) for (int i = 0; i < 4; i++) { var h = i == 0 ? E + (W - E) * .55f : i == 1 ? W : W + f.rot[hand] * ((f.J[mid] - f.J[hand]) * (i == 2 ? .8f : 1.7f)); var q = Inv(Q) * (h - p); if (q.y > -.08f && q.y < Deep + .07f && q.z < High + .05f && q.z > -High - .05f) deep = Mathf.Max(deep, (Thick + .047f - q.x) / Mathf.Max(.2f, (h - S).magnitude)); }
                clear += (Mathf.Min(deep, .5f) - clear) * (1 - Mathf.Exp(-(deep > clear ? 22 + 40 * lie : armed ? 9 : 1.6f) * dt)); float a = clear * (1 - g); if (a > .001f) { var ax = fw * Mathf.Sin(a / 2) * -1; var q = new Quaternion(ax.x, ax.y, ax.z, Mathf.Cos(a / 2)); Turn(arm, q); Turn(fore, q); Turn(hand, q); }
            }
            if (g < .001f) return; E = f.at[fore]; W = f.at[hand];
            // the palm on the outer cover
            var R = Q * hold; var goal = p + Q * Wrist; { var u = Q * Vector3.forward; float far = (b1 + b2) * .965f, a = 0; for (int i = 0; i < 6; i++) { var e = goal + u * a - S; float o = e.magnitude - far; if (o <= 0) break; a += o / Mathf.Max(.3f, -Vector3.Dot(e, u) / e.magnitude); } goal += u * Mathf.Min(a, .085f); } /* a shorter arm holds it a little higher */ var v = W + (goal - W) * g - S; float D = v.magnitude, full = (b1 + b2) * .985f; if (D > full) { v *= full / D; D = full; }
            var n = v / Mathf.Max(D, 1e-4f); float y = Mathf.Clamp((b1 * b1 - b2 * b2 + D * D) / (2 * D), -b1, b1), z = Mathf.Sqrt(Mathf.Max(0, b1 * b1 - y * y)); Vector3 k0 = E - S, bend = out_ * .40f - fw - Vector3.up * .1f; k0 = Fighter.Nrm(k0 - n * Vector3.Dot(k0, n)) * (1 - g) + Fighter.Nrm(bend - n * Vector3.Dot(bend, n)) * g; k0 = Fighter.Nrm(k0 - n * Vector3.Dot(k0, n)); var E1 = S + n * y + k0 * z; var q1 = Least(E - S, E1 - S); f.rot[arm] = Unit(q1 * f.rot[arm]); var q2 = Least(q1 * (W - E), S + v - E1); f.rot[fore] = Unit(q2 * q1 * f.rot[fore]); f.Chain(fore); f.Chain(hand); Turn(hand, Mix(f.rot[hand], R, g) * Inv(f.rot[hand])); foreach (int k in tail) { f.rot[k] = Mix(f.rot[k], Q * curl[k], g); f.Chain(k); }
        }
        // turns a bone, and with the hand its fingers
        void Turn(int i, Quaternion q) { f.rot[i] = Unit(q * f.rot[i]); if (i != arm) f.Chain(i); if (i == hand) foreach (int k in tail) { f.rot[k] = Unit(q * f.rot[k]); f.Chain(k); } }
    }
}
