using System;
using System.Collections.Generic;
using UnityEngine;

namespace SpireTest
{
    // The soft places of a body: chest, seat, thighs, calves, belly, upper arms. Each hangs on its bone by a spring, stays behind when the body is thrown about, and swings back.
    // Every place has two bones of its own beside the two that carry it (Two): they are turned like those, only shifted by the swing. So skin, outfit and shadow all follow without a word in a shader.
    // Ported from the viewer (anim.js: SOFT, softMap, wobble).
    public class FigureSoft
    {
        public const int Places = 11;
        static readonly string[,] Two = { { "UpperChest", "Chest" }, { "UpperChest", "Chest" }, { "Hips", "LeftUpperLeg" }, { "Hips", "RightUpperLeg" }, { "LeftUpperLeg", "Hips" }, { "RightUpperLeg", "Hips" }, { "LeftLowerLeg", "LeftUpperLeg" }, { "RightLowerLeg", "RightUpperLeg" }, { "Hips", "Spine" }, { "LeftUpperArm", "LeftLowerArm" }, { "RightUpperArm", "RightLowerArm" } };
        // swings a second, how soon they die away, how far it may go (metres)
        static readonly float[] Hz = { 2.55f, 2.55f, 3.3f, 3.3f, 4.2f, 4.2f, 5.4f, 5.4f, 3.9f, 5, 5 }, Damp = { .17f, .17f, .20f, .20f, .24f, .24f, .30f, .30f, .32f, .32f, .32f }, Far = { .022f, .022f, .019f, .019f, .0125f, .0125f, .0070f, .0070f, .009f, .0060f, .0060f };
        readonly Figure f; readonly Transform[] own = new Transform[Places * 2]; readonly int[] on = new int[Places * 2]; readonly Vector3[] mid, X = new Vector3[Places], T = new Vector3[Places], V = new Vector3[Places]; bool fresh = true;

        public FigureSoft(Figure f) { this.f = f; mid = Middles(f.body); for (int i = 0; i < Places * 2; i++) { on[i] = f.body.Bone(Two[i / 2, i % 2]); own[i] = f.Bone("Soft " + i); } }
        public Transform[] With(Transform[] bones) { var a = new Transform[bones.Length + own.Length]; bones.CopyTo(a, 0); own.CopyTo(a, bones.Length); return a; }
        // where all bones rest, these among them
        public Matrix4x4[] Rest() { int n = f.J.Length; var B = new Matrix4x4[n + own.Length]; for (int i = 0; i < B.Length; i++) B[i] = Matrix4x4.Translate(-f.J[i < n ? i : on[i - n]]); return B; }
        public void Still() { fresh = true; }

        static float Cl(float x, float a = 0, float b = 1) { return x < a ? a : x > b ? b : x; } static float Ez(float k) { return k <= 0 ? 0 : k * k * (3 - 2 * k); }
        static float Egg(Vector3 p, Vector3 c, float x, float y, float z) { float a = (p.x - c.x) / x, b = (p.y - c.y) / y, d = (p.z - c.z) / z; return Ez(1 - Mathf.Sqrt(a * a + b * b + d * d)); }
        // the whole of a woman's chest, from the fold beneath it to where it runs out below the collarbone, moves as one
        static float Bust(float x, float y, float z) { float d = y - 1.428f, a = (x - .08f) / (x < .08f ? .088f : .092f), b = d / (d > 0 ? .120f : .086f), c = Mathf.Max(z - .10f, 0) / .12f; return Ez(Cl((1 - Mathf.Sqrt(a * a + b * b + c * c)) * 1.6f)) * Ez(Cl((z - .012f) / .062f)); }
        static Vector3[] Middles(BodyData b)
        {
            Func<string, Vector3> J = q => b.J[b.Bone(q)]; var o = new Vector3[Places]; float hy = J("Hips").y, cy = b.female ? 1.428f : J("UpperChest").y + .02f; o[8] = new Vector3(0, hy + .10f, .10f);
            for (int s = 0; s < 2; s++) { string n = s == 0 ? "Left" : "Right"; Vector3 u = J(n + "UpperLeg"), l = J(n + "LowerLeg"), t = J(n + "Foot"); float g = Mathf.Sign(u.x); o[s] = new Vector3(g * .078f, cy, .09f); o[2 + s] = new Vector3(g * .085f, hy - .03f, -.10f); o[4 + s] = (u + l) * .5f; o[6 + s] = l * .7f + t * .3f; o[9 + s] = (J(n + "UpperArm") + J(n + "LowerArm")) * .5f; }
            return o;
        }
        /// the weights of a skin with its soft places. rest: where its corners lie on the resting body. give: how much each gives way (null: all of it)
        public static BoneWeight[] Weights(BodyData b, int n, Func<int, Vector3> rest, BoneWeight[] W, float[] give)
        {
            Func<string, Vector3> J = q => b.J[b.Bone(q)]; var c = Middles(b); int nb = b.J.Length; var two = new int[Places * 2]; for (int i = 0; i < two.Length; i++) two[i] = b.Bone(Two[i / 2, i % 2]); float left = Mathf.Sign(J("LeftUpperLeg").x); var L = new Vector3[2, 5]; for (int s = 0; s < 2; s++) { string q = s == 0 ? "Left" : "Right"; L[s, 0] = J(q + "UpperLeg"); L[s, 1] = J(q + "LowerLeg"); L[s, 2] = J(q + "Foot"); L[s, 3] = J(q + "UpperArm"); L[s, 4] = J(q + "LowerArm"); }
            var o = new BoneWeight[n]; var id = new int[4]; var w = new float[4]; var part = new float[Places];
            for (int i = 0; i < n; i++)
            {
                var a = o[i] = W[i]; float g = give == null ? 1 : give[i]; if (g <= 0) continue; var p = rest(i); int s = p.x * left >= 0 ? 0 : 1; Array.Clear(part, 0, Places); float x = Mathf.Abs(p.x);
                if (p.y < 1.55f)
                {
                    part[s] = b.female ? Bust(x, p.y, p.z) : Egg(p, c[s], .10f, .09f, .09f) * .55f * Cl((p.z - .02f) / .05f);
                    part[2 + s] = Mathf.Min(1, Egg(p, c[2 + s], .125f, .135f, .13f) * 1.35f) * Cl((-p.z + .01f) / .05f); part[8] = Mathf.Min(1, Egg(p, c[8], .13f, .13f, .09f) * 1.1f);
                }
                if (p.y < L[s, 0].y && x < .4f) { float t = (L[s, 0].y - p.y) / (L[s, 0].y - L[s, 1].y); if (t < 1) part[4 + s] = Ez(1 - Mathf.Abs(t - .42f) / .46f) * Cl(.65f - p.z * 4, .35f, 1); else { t = (L[s, 1].y - p.y) / (L[s, 1].y - L[s, 2].y); if (t < 1) part[6 + s] = Ez(1 - Mathf.Abs(t - .30f) / .30f) * Cl(.3f - p.z * 9); } }
                float ax = Mathf.Abs(L[s, 3].x); if (x > ax && p.y > 1.3f) { float t = (x - ax) / (Mathf.Abs(L[s, 4].x) - ax); if (t < 1) part[9 + s] = Ez(1 - Mathf.Abs(t - .5f) / .48f) * Cl(.6f - (p.y - L[s, 3].y) * 12, .15f, 1); }
                // the two strongest
                int e0 = -1, e1 = -1; for (int k = 0; k < Places; k++) if (part[k] > .004f) { if (e0 < 0 || part[k] > part[e0]) { e1 = e0; e0 = k; } else if (e1 < 0 || part[k] > part[e1]) e1 = k; } if (e0 < 0) continue; float s0 = part[e0] * g, s1 = e1 < 0 ? 0 : part[e1] * g, sum = s0 + s1; if (sum > 1) { s0 /= sum; s1 /= sum; sum = 1; }
// the swinging part is taken from the bones that carry the place, and given to their twins: without a swing the skin lies exactly where it would lie without them, however the legs are bent.
                // A corner hangs on four bones at most. So where all four are taken no share is split: whole bones change over to their twins, those that come nearest to the share that is asked for
                id[0] = a.boneIndex0; id[1] = a.boneIndex1; id[2] = a.boneIndex2; id[3] = a.boneIndex3; w[0] = a.weight0; w[1] = a.weight1; w[2] = a.weight2; w[3] = a.weight3; for (int q = 0; q < 4; q++) if (w[q] < .012f) w[q] = 0;
                for (int e = 0; e < 2; e++)
                {
                    int k = e == 0 ? e0 : e1; float u = e == 0 ? s0 : s1; if (k < 0) continue; int A = -1, B = -1, free = -1; for (int q = 0; q < 4; q++) { if (w[q] <= 0) free = q; else if (id[q] == two[k * 2]) A = q; else if (id[q] == two[k * 2 + 1]) B = q; } float wa = A < 0 ? 0 : w[A], wb = B < 0 ? 0 : w[B], ask = u * (wa + wb); if (ask < .004f) continue;
                    int big = wa >= wb ? A : B, low = big == A ? B : A; float wg = Mathf.Max(wa, wb), wl = Mathf.Min(wa, wb); int ig = nb + k * 2 + (big == A ? 0 : 1), il = nb + k * 2 + (big == A ? 1 : 0);
                    if (free >= 0) { if (ask <= wg) { id[free] = ig; w[free] = ask; w[big] = wg - ask; } else { id[big] = ig; float more = Mathf.Min(ask - wg, wl); if (more > .004f) { id[free] = il; w[free] = more; w[low] = wl - more; } } continue; }
                    // or the weakest of the other bones lets go, where hardly anything hangs on it. What is lost of the place of the skin counts sixteen times what is lost of the swing
                    int weak = -1; for (int q = 0; q < 4; q++) if (q != A && q != B && id[q] < nb && (weak < 0 || w[q] < w[weak])) weak = q; float lose = weak < 0 ? 9 : w[weak] * 16 + Mathf.Max(0, ask - wg) * .5f;
                    float n0 = ask, n1 = Mathf.Abs(ask - wl), n2 = Mathf.Abs(ask - wg), n3 = Mathf.Abs(ask - wl - wg); if (low < 0) n1 = n3 = 9; if (lose < n0 && lose < n1 && lose < n2 && lose < n3) { float to = Mathf.Min(ask, wg); id[weak] = ig; w[weak] = to; w[big] = wg - to; if (w[big] < .004f) w[big] = 0; continue; } if (n0 <= n1 && n0 <= n2 && n0 <= n3) continue; if (n1 <= n2 && n1 <= n3) id[low] = il; else if (n2 <= n3) id[big] = ig; else { id[big] = ig; id[low] = il; }
                }
                // the strongest first
                for (int q = 0; q < 4; q++) { int top = q; for (int z = q + 1; z < 4; z++) if (w[z] > w[top]) top = z; int ti = id[q]; id[q] = id[top]; id[top] = ti; float tw = w[q]; w[q] = w[top]; w[top] = tw; } float all = 1 / Mathf.Max(1e-6f, w[0] + w[1] + w[2] + w[3]);
                o[i] = new BoneWeight { boneIndex0 = id[0], boneIndex1 = id[1], boneIndex2 = id[2], boneIndex3 = id[3], weight0 = w[0] * all, weight1 = w[1] * all, weight2 = w[2] * all, weight3 = w[3] * all };
            }
            return o;
        }

        // the end of a picture, when all other bones are where they belong
        public void Swing(float dt)
        {
            float power = Rig.Soft; if (power <= .01f) { fresh = true; for (int i = 0; i < own.Length; i++) own[i].SetLocalPositionAndRotation(f.at[on[i]], f.rot[on[i]]); return; }
            var M = f.root.localToWorldMatrix; var I = M.inverse; var l = f.look; float gain = Cl(1 + l["soft"] / 100f, 0, 2) * power, mus = Cl(l["muscle"] / 100f), wt = 1 + .5f * l["weight"] / 100f; if (dt > .25f) fresh = true;
            for (int i = 0; i < Places; i++)
            {
                int b = on[i * 2]; var t = M.MultiplyPoint3x4(f.at[b] + f.rot[b] * (mid[i] - f.body.J[b])); if (fresh || (t - T[i]).sqrMagnitude > .49f) { T[i] = X[i] = t; V[i] = Vector3.zero; }
                if (dt > 0)
                {
                    int n = Mathf.Max(1, Mathf.CeilToInt(dt * 120)); float h = dt / n, w = 2 * Mathf.PI * Hz[i] * (1 + .7f * mus), z = Damp[i], k = 1 / (1 + 2 * z * w * h); Vector3 from = T[i], go = (t - from) / dt, x = X[i], v = V[i];
                    for (int q = 1; q <= n; q++) { var a = from + (t - from) * ((float)q / n); v = (v + ((a - x) * (w * w) + go * (2 * z * w)) * h) * k; x += v * h; } X[i] = x; V[i] = v; T[i] = t;
                }
                float big = i < 2 ? 1 + .6f * l["chest"] / 100f : i < 4 ? 1 + .5f * l["butt"] / 100f : i == 8 ? 1 + .8f * Mathf.Max(0, l["belly"]) / 100f : 1, lim = Far[i] * (i > 3 ? 1.7f : 1.25f) * big * gain * (1 - .5f * mus) * (!f.body.female && i < 2 ? .35f : 1) + 1e-6f;
                var d = (X[i] - T[i]) * (.27f * gain * (1 - .6f * mus) * wt); float m = d.magnitude; if (m > 1e-7f) d *= (float)Math.Tanh(m / lim) * lim / m; d = I.MultiplyVector(d); own[i * 2].SetLocalPositionAndRotation(f.at[b] + d, f.rot[b]); int c = on[i * 2 + 1]; own[i * 2 + 1].SetLocalPositionAndRotation(f.at[c] + d, f.rot[c]);
            }
            fresh = false;
        }
    }
}
