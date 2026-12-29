// The Warlock's book when it is put away: it hangs shut at the left hip, sways with the steps, is pushed aside by the thigh, and who stands idle lets a hand rest on it.
// Everything is counted in the space of the figure (Figure.at, Figure.rot), as Unity sees it: the left is at -x.
using UnityEngine;

namespace SpireTest
{
    public class Belt
    {
        readonly Figure f; readonly int hips, leg, shin, thigh, knee, arm, fore, hand, mid, first, little; readonly int[] tail; Vector3 off, palm; Quaternion rest; float wide = .15f, girth = .06f, cy, cz;
        float on, touch, near, clear, sway, swayV, still, prone, seated; bool was, begun;
        /// where the book lies, and how far it is on the hip (0: in the hand)
        public Vector3 at; public Quaternion rot = Quaternion.identity; public float On { get { return on * on * (3 - 2 * on); } }
        /// half as thick as the shut book, its length behind the spine, and how far it reaches up and down from the middle of the spine
        const float Thick = .034f, Deep = .20f, High = .142f;

        public Belt(Figure f)
        {
            this.f = f; var b = f.body; hips = b.Bone("Hips"); leg = b.Bone("LeftUpperLeg"); shin = b.Bone("LeftLowerLeg"); thigh = b.Bone("RightUpperLeg"); knee = b.Bone("RightLowerLeg"); arm = b.Bone("LeftUpperArm"); fore = b.Bone("LeftLowerArm"); hand = b.Bone("LeftHand"); mid = b.Bone("LeftMiddleProximal"); first = b.Bone("LeftIndexProximal"); little = b.Bone("LeftLittleProximal");
            int n = 0; for (int i = hand + 1; i < f.J.Length; i++) if (Under(i)) n++; tail = new int[n]; n = 0; for (int i = hand + 1; i < f.J.Length; i++) if (Under(i)) tail[n++] = i;
            var J = f.J; cy = J[leg].y - .115f; cz = J[leg].z + .005f; var way = (J[mid] - J[hand]).normalized; var side = J[first] - J[little]; side = (side - way * Vector3.Dot(side, way)).normalized; palm = (J[mid] - J[hand]) * .78f; rest = Inv(Basis(way, side));
        }
        bool Under(int i) { while (i > hand) i = f.body.up[i]; return i == hand; }
        /// every point of the skin and of the clothes, on the resting body: how far out the hip reaches where the book is to hang
        public void Near(Vector3 p, int bone) { if (p.x < 0 && (bone == hips || bone == leg) && p.y > cy - High && p.y < cy + High && Mathf.Abs(p.z - cz) < .10f) wide = Mathf.Clamp(-p.x, wide, .27f); }
        public void Fitted() { girth = Mathf.Max(.05f, wide + f.J[leg].x); off = new Vector3(-(wide + Thick + .012f), cy - f.J[hips].y, cz + .095f - f.J[hips].z); }

        static Quaternion Inv(Quaternion q) { return new Quaternion(-q.x, -q.y, -q.z, q.w); }
        // a turn that brings the z axis onto one direction and the y axis as near as it can to another
        static Quaternion Basis(Vector3 z, Vector3 y) { z = Fighter.Nrm(z); y = Fighter.Nrm(y - z * Vector3.Dot(y, z)); return M3.Cols(Vector3.Cross(y, z), y, z).Q; }
        static Quaternion Unit(Quaternion q) { float m = 1 / Mathf.Sqrt(q.x * q.x + q.y * q.y + q.z * q.z + q.w * q.w); return new Quaternion(q.x * m, q.y * m, q.z * m, q.w * m); }
        static Quaternion Mix(Quaternion a, Quaternion b, float u) { float s = a.x * b.x + a.y * b.y + a.z * b.z + a.w * b.w < 0 ? -u : u, v = 1 - u; return Unit(new Quaternion(a.x * v + b.x * s, a.y * v + b.y * s, a.z * v + b.z * s, a.w * v + b.w * s)); }
        static Quaternion Least(Vector3 a, Vector3 b) { a = Fighter.Nrm(a); b = Fighter.Nrm(b); var c = Vector3.Cross(a, b); return Unit(new Quaternion(c.x, c.y, c.z, Mathf.Max(1 + Vector3.Dot(a, b), .001f))); }
        static float Ease(float x) { x = Mathf.Clamp01(x); return x * x * (3 - 2 * x); }

        /// one picture. armed: the book is wanted in the hand. idle: the figure stands and does nothing else. inHand, handTurn: where the book would lie in the hand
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
            float pitch = Mathf.Atan2(Vector3.Dot(T, fw), Mathf.Max(.05f, -Vector3.Dot(T, Up))); int c = Mathf.Max(1, Mathf.CeilToInt(dt / .008f)); for (int k = 0; k < c; k++) { float e = dt / c; swayV += ((-.22f * pitch * (1 - lie) * (1 - seated) - sway) * 130 - 9 * swayV) * e; sway += swayV * e; }
            float s = Mathf.Clamp(sway, -.35f, .35f); var up = Up * Mathf.Cos(s) + fw * Mathf.Sin(s) - out_ * .05f; var Q = Mix(Basis(up, fw * -1), H * Basis(Vector3.up, Vector3.forward * -1), .35f); var p = f.at[hips] + H * off + Up * (.115f * seated); float L = T.magnitude, push = 0; var t = T / Mathf.Max(L, 1e-4f);
            for (int i = 0; i < 6; i++) { var q = p + Q * new Vector3(Thick, (i & 1) * Deep, (i / 2 - 1) * High) - A; float x = Mathf.Clamp(Vector3.Dot(q, t), 0, L), r = girth * (1 - .30f * x / L) + .008f + .022f * lie; var d = q - t * x; float o = Vector3.Dot(d, out_), m = Mathf.Max(0, d.sqrMagnitude - o * o); if (m < r * r) push = Mathf.Max(push, Mathf.Sqrt(r * r - m) - o); } p += out_ * Mathf.Min(push, .16f + .12f * lie);
            float w = On; at = Vector3.Lerp(inHand, p, w); rot = Mix(handTurn, Q, w);
            // the hand: resting on it while the figure stands, and there for a moment when it is put away
            still = Mathf.Clamp01(still + (idle ? dt / .35f : -dt / .16f)); float to = armed ? 0 : Mathf.Max(Ease(still), near > 0 ? Ease(near / .20f) : 0); touch += Mathf.Clamp(to - touch, -dt / .20f, dt / .22f); float g = Ease(touch);
            Vector3 S = f.at[arm], E = f.at[fore], W = f.at[hand]; float b1 = (E - S).magnitude, b2 = (W - E).magnitude;
            // an arm that swings goes round the book, and not through it
            if (!armed || clear > .001f)
            {
                float deep = 0; if (!armed) for (int i = 0; i < 4; i++) { var h = i == 0 ? E + (W - E) * .55f : i == 1 ? W : W + f.rot[hand] * ((f.J[mid] - f.J[hand]) * (i == 2 ? .8f : 1.7f)); var q = Inv(Q) * (h - p); if (q.y > -.08f && q.y < Deep + .07f && q.z < High + .05f && q.z > -High - .05f) deep = Mathf.Max(deep, (q.x + Thick + .047f) / Mathf.Max(.2f, (h - S).magnitude)); }
                clear += (Mathf.Min(deep, .5f) - clear) * (1 - Mathf.Exp(-(deep > clear ? 22 + 40 * lie : armed ? 9 : 1.6f) * dt)); float a = clear * (1 - g); if (a > .001f) { var ax = fw * Mathf.Sin(a / 2) * -1; var q = new Quaternion(ax.x, ax.y, ax.z, Mathf.Cos(a / 2)); Turn(arm, q); Turn(fore, q); Turn(hand, q); }
            }
            if (g < .001f) return; E = f.at[fore]; W = f.at[hand];
            // palm down on the upper edge, the fingers forward and over the outer cover
            var top = p + Q * new Vector3(0, .100f, High); var R = Basis(fw * .86f + out_ * .20f - Vector3.up * .34f, (fw * .30f - out_ * .80f + Vector3.up * -.06f)) * rest; var goal = top + Vector3.up * .030f - R * palm; var v = W + (goal - W) * g - S; float D = v.magnitude, full = (b1 + b2) * .985f; if (D > full) { v *= full / D; D = full; }
            var n = v / Mathf.Max(D, 1e-4f); float y = Mathf.Clamp((b1 * b1 - b2 * b2 + D * D) / (2 * D), -b1, b1), z = Mathf.Sqrt(Mathf.Max(0, b1 * b1 - y * y)); Vector3 k0 = E - S, bend = out_ * .55f - fw * .85f - Vector3.up * .1f; k0 = Fighter.Nrm(k0 - n * Vector3.Dot(k0, n)) * (1 - g) + Fighter.Nrm(bend - n * Vector3.Dot(bend, n)) * g; k0 = Fighter.Nrm(k0 - n * Vector3.Dot(k0, n)); var E1 = S + n * y + k0 * z; var q1 = Least(E - S, E1 - S); f.rot[arm] = Unit(q1 * f.rot[arm]); var q2 = Least(q1 * (W - E), S + v - E1); f.rot[fore] = Unit(q2 * q1 * f.rot[fore]); f.Chain(fore); f.Chain(hand); Turn(hand, Mix(f.rot[hand], R, g) * Inv(f.rot[hand]));
        }
        // turns a bone, and with the hand its fingers
        void Turn(int i, Quaternion q) { f.rot[i] = Unit(q * f.rot[i]); if (i != arm) f.Chain(i); if (i == hand) foreach (int k in tail) { f.rot[k] = Unit(q * f.rot[k]); f.Chain(k); } }
    }
}
