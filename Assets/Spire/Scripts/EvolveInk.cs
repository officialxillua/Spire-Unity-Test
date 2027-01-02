// The pictures of the evolved abilities in the ink of her recordings: dark violet with a burning magenta edge, out of the same strokes as everything in UmbraInk.cs. By Abel. Called by EvolvePic.cs while that ink is on.
// And which marks of a recording an evolved ability does not want: the recording is the one of the ability it came from, so what its marks would draw at the target belongs to that one.
using System;
using UnityEngine;
using V3 = UnityEngine.Vector3;

namespace SpireTest
{
    public partial class UmbraInk
    {
        /// asked for every mark of a recording. What her hands and her body leave stays; what would show the other ability where it struck does not
        static bool Evolved_(Hero p, Umbra.Mark e, string clip)
        {
            var x = p != null ? p.Using : null; if (x == null || x.form == 0) return false; switch (e.k) { case "hex": case "maw": case "rift": return true; case "sigil": return e.V("z") > 0; case "crackle": return e.V("self") <= 0; case "rise": return e.V("at_") <= 0; case "bloom": return clip != "s_xT4" && clip != "s_xk0"; case "howl": case "howlring": return x.s.move == "xT7" && x.form == 1; } return false;
        }
        static void Ob_(float l, Func<bool> over, Action<float, float, float> draw) { float sd = Seed; EvolvePic.For(l, over, (t, A) => { DT = Time.deltaTime; draw(t, A, sd); }); }
        static void Shining(V3 p, float r, float t, float every) { if (Mathf.Repeat(t, every) < DT) Fx.Light(p + Up(.6f), r, Glow, every, .35f); }

        public static void Inhale(Func<V3> at, float r, float l) { Ob_(l, null, (t, A, sd) => { var p = at(); Wisps(p - Up(.3f), r, .12f, r > 3 ? 30 : 16, t, l, sd, .8f); for (int i = 0; i < 4; i++) { float k = Mathf.Repeat(t / l * 1.5f + i * .25f, 1), q = r * (1 - Es(k)) + .1f; Fx.Arc(p - Up(.2f - .12f * i), sd + i * 1.7f + k * 1.5f, q, 2.2f, (i % 2 > 0 ? 1 : -1) * .05f, VI, A * Sin(k * 3.1f), 1, sd + i * 3, Mathf.Min(.12f, .3f / Mathf.Max(.5f, q))); } }); }
        public static void Break(V3 at, float r) { float sd = Seed; Run(1.15f, new Ob(), (o, t) => { Crackle(at, r * .8f, sd, t); Bloom(at + Up(.8f), true, sd + 2, t); }); }
        public static void Seal(Func<V3> at, float r, float l, Func<bool> over, bool full)
        {
            if (full) { Ob_(l, over, (t, A, sd) => { var p = Lay(at()); Disc(p, r * .45f, A * .35f); Glyphs(p + Up(.3f + .05f * Sin(t * 3)), r * .96f, 16, A * .9f, -t * .7f, .12f); Ring(p + Up(.05f), r, .032f, A, sd, t * .6f, .01f, 30); Ring(p + Up(.06f), r * .7f, .018f, A * .7f, sd + 3, -t, .01f, 24); for (int i = 0; i < 7; i++) { float q = sd + i * .8976f + t * .9f; Band(u => { float R = r * (.95f - .25f * u), x = q + u * .9f; return p + V(Sin(x) * R, .55f * Sin(u * 2.1f), Cos(x) * R); }, u => .045f * (1 - u) + .003f, A * .8f, sd + i * 3, 9); } Shining(p, r * 1.3f, t, .5f); }); return; }
            // waiting: it is scratched in, then hardly more than its edge and a slow breath
            var g = Lay(at()); float s0 = Seed; Run(1, new Ob(), (o, t) => Sigil(g, r * .9f, 1, s0, t)); Ob_(l, over, (t, A, sd) => { float a = A * (.55f + .15f * Sin(t * 1.3f)); Ring(g + Up(.03f), r, .024f, a, sd, t * .15f, .01f, 30); Ring(g + Up(.03f), r * .55f, .016f, a * .8f, sd + 2, -t * .2f, .01f, 18); Glyphs(g + Up(.02f), r * .78f, 9, a * .7f, t * .1f, .13f, false); });
        }
        public static void Pool(V3 g, float l) { Ob_(l, null, (t, A, sd) => { float r = .8f * Eo(t * 4); Disc(g, r, .85f * A); Ring(g + Up(.03f), r, .024f, A, sd, t, .01f, 18); for (int i = 0; i < 4; i++) { float q = sd + i * 1.571f + t * .8f; Band(u => { float R = r * (.9f - .5f * u), x = q + u; return g + V(Sin(x) * R, .5f * u, Cos(x) * R); }, u => .035f * (1 - u) + .002f, A * .8f, sd + i, 8); } }); }
        public static void Cord(Func<V3> a, Func<V3> b, float l, Func<bool> over) { Ob_(l, over, (t, A, sd) => { V3 p = a(), q = b(); Link(p, q, .040f, A, sd, .11f + .03f * Sin(t * 5), 2); Ring(q - Up(.15f), .42f, .026f, A, sd, t * 3, .2f, 16); Ring(q + Up(.15f), .38f, .022f, A, sd + 3, -t * 3, .2f, 16); Ring(p, .14f, .020f, A, sd, t * 6, .3f, 12); }); }
        public static void Bite(V3 at, float r, float yaw, float shut, Func<V3> home) { Run(shut + .97f, new Ob { live = () => home() - Up(1.15f) }, (o, t) => Maw(at, r, yaw - 1.2f, shut, o, t)); }
        public static void Scream(Func<V3> at, float r, float l, Func<bool> over)
        {
            Ob_(l, over, (t, A, sd) => { var c = at(); Ring(Lay(c, .05f), r, .030f, A * .9f, sd, t * .5f, .01f, 30); for (int i = 0; i < 4; i++) { float k = Mathf.Repeat(t * .7f + i * .25f, 1), q = .35f + (r - .35f) * k; Fx.Arc(c + Up(.45f + .28f * i), sd + i * 2.1f + t * .8f, q, 4.4f, (i % 2 > 0 ? 1 : -1) * .06f, VI, A * .8f * Sin(k * 3.14f), 1, sd + i * 3, Mathf.Min(.11f, .3f / Mathf.Max(.5f, q))); } Loop(c + Up(.4f), .4f, r, 14, t, sd, A * .8f); Shining(c, r * 1.4f, t, .6f); });
        }
        static readonly Color Pane = new Color(.16f, .05f, .24f);
        public static void Shell(Func<V3> at, Func<float> left, float l, Func<bool> over)
        {
            Ob_(l, over, (t, A, sd) =>
            {
                var c = at(); float whole = left(); for (int i = 0; i < 12; i++) { int row = i % 3; float a = i * .5236f + t * (row == 1 ? -.4f : .4f), y = .35f + .55f * row, R_ = row == 1 ? .88f : .76f; bool on = i < whole * 12 - .01f; var o = Dir(a, R_); var s = Dir(a + 1.5708f, .20f); var p = c + o + Up(y); V3 p0 = p - s - Up(.20f), p1 = p + s - Up(.26f), p2 = p + s * .8f + Up(.22f), p3 = p - s * .9f + Up(.27f); float k = A * (on ? .55f : .16f); Face(p0, p1, p2, Pane, VI, Pane, k); Face(p0, p2, p3, Pane, Pane, VI, k); float e = A * (on ? 1 : .35f); Wedge(p0, p1, .012f, .012f, VI, e); Wedge(p1, p2, .012f, .008f, LT, e); Wedge(p2, p3, .010f, .012f, VI, e); if (!on) Wedge(p0, p2, .010f, .002f, LT, e); }
            });
        }
        public static void Shards(V3 at, float r) { float sd = Seed; Run(.55f, new Ob(), (o, t) => { float k = Eo(t / .5f), A = C((.55f - t) * 5); for (int i = 0; i < 22; i++) { var d = Dir(i * .2856f + .2f * H(sd, i), 1); var q = at + d * (r * k * (.7f + .28f * H(sd, i + .3f))) + Up((H(sd, i + .6f) - .4f) * 1.1f * k - .6f * k * k); var tip = Nz(d + Up(.3f * H(sd, i + .8f))); Wedge(q - tip * .24f, q + tip * .22f, .075f, .003f, VI, A); Wedge(q - tip * .18f, q + tip * .18f, .045f, .002f, i % 3 > 0 ? DK : LT, A); } Bloom(at, true, sd, t); Puff(6, at, Up(1), .4f, 6, 30, t, .055f, .5f); }); }
        public static void Debt(Func<V3> at, Func<float> full, float l, Func<bool> over) { Ob_(l, over, (t, A, sd) => { var c = at(); float k = C(full()); int n = Mathf.CeilToInt(k * 14); Ring(Lay(c, .05f), .9f, .022f, A * .8f, sd, t * .5f, .01f, 20); Glyphs(c + Up(1.15f), .92f, 14, A * .22f, t * .4f, .11f); if (n > 0) for (int i = 0; i < n; i++) { float a = t * .4f + i * Pi2 / 14; var q = c + Up(1.15f) + Dir(a, .92f); var s = V(Cos(a), 0, -Sin(a)); var R_ = Runes[i % 6]; for (int j = 0; j < R_.Length; j += 4) Wedge(q + s * (R_[j] * .12f) + Up(R_[j + 1] * .12f), q + s * (R_[j + 2] * .12f) + Up(R_[j + 3] * .12f), .024f, .010f, i % 3 > 0 ? VI : LT, A); } if (k > .05f) Loop(c + Up(.5f), .5f, .9f, Mathf.RoundToInt(4 + 8 * k), t, sd, A); }); }
        static void Arms(V3 b, V3 to, float h, float sd, int i, float t, float A) { Band(v => b + Up(h * Sin(v * 2)) + to * (.4f * v * v + .06f * Sin(v * 7 + t * 5 + i)) + V(.08f * Sin(v * 5 + t * 3 + i), 0, .08f * Cos(v * 4 + t * 3 + i)), v => .058f * Mathf.Pow(1 - v, .7f) + .004f, A, sd + i * 3, 9); }
        public static void Moat(V3 c, float r0, float r1, float l, Func<bool> over)
        {
            float mid = (r0 + r1) / 2; Ob_(l, over, (t, A, sd) => { float go = Eo(t / .3f); const int n = 40; Func<int, int, V3> X = (i, q) => { float g = i * Pi2 / n; int j = i % n; float w = (.20f + .18f * H(sd, j)) * go; return Lay(c + Dir(g, mid + (H(sd, j + .5f) - .5f) * .3f + q * w), .05f); }; for (int i = 0; i < n; i++) { V3 a0 = X(i, -1), a1 = X(i, 1), b0 = X(i + 1, -1), b1 = X(i + 1, 1); Fx.Flat((a0 + a1) / 2, (b0 + b1) / 2, (a1 - a0).magnitude / 2, new Color(.03f, .004f, .045f), A * .95f, A * .95f, false); Fx.Flat(a0 + Up(.01f), b0 + Up(.01f), .026f, VI, A, A, false); Fx.Flat(a1 + Up(.01f), b1 + Up(.01f), .026f, VI, A, A, false); } Fx.Ring(Lay(c, .04f), r0, r0 + .03f, VI, .35f * A, .35f * A); Fx.Ring(Lay(c, .04f), r1 - .03f, r1, VI, .35f * A, .35f * A); for (int i = 0; i < 18; i++) { float g = i * Pi2 / 18 + sd; Arms(Lay(c + Dir(g, mid)), Dir(g, i % 2 > 0 ? 1 : -1), (.5f + .5f * H(sd, i)) * (.7f + .3f * Sin(t * 3 + i)) * go, sd, i, t, A); } });
        }
        public static void Tear(Func<V3> at, float r, float l, Func<bool> over) { Ob_(l, over, (t, A, sd) => { var p = Lay(at()); Disc(p, r * .62f, .9f * A); Ring(p + Up(.02f), r, .026f, A * .8f, sd, t * .8f, .01f, 26); for (int i = 0; i < 5; i++) { float g = sd + i * Pi2 / 5; var e = Dir(g + .3f * Sin(t * 2 + i), r * (.8f + .1f * Sin(t * 3 + i * 2))); Fx.Flat(p + Up(.02f), p + e + Up(.02f), .05f, DK, A, A * .6f, false); Fx.Flat(p + Up(.03f), p + e + Up(.03f), .016f, VI, A, A * .5f, false); } for (int i = 0; i < 9; i++) { float g = i * .698f + t * .7f; Arms(p + Dir(g, r * .55f), Dir(g, -1), (.5f + .4f * H(sd, i)) * (.75f + .25f * Sin(t * 4 + i)), sd, i, t, A); } Loop(p + Up(.1f), r * 1.1f, .2f, 14, t, sd, A); Shining(p, r * 1.6f, t, .5f); }); }
        public static void Fence(V3 c, V3 s, float half, int n, float l, Func<bool> over)
        {
            var f = V(-s.z, 0, s.x); Flow.Puff(8, c + Up(.1f), Up(2.6f), half * .5f, 2, 24, VI, .9f, .7f); Ob_(l, over, (t, A, sd) => { for (int i = 0; i < n; i++) { float u = (i + .5f) / n * 2 - 1, up = Eo(t * 5 - i % 3 * .3f) * A, h = (1.5f + .45f * (H(sd, i) - .5f)) * up, lean = .55f * (i % 2 > 0 ? 1 : -.35f); if (h < .04f) continue; var b = Lay(c + s * (u * half)); int j = i; Band(v => b + Up(h * Sin(v * 1.45f)) - f * (lean * v * v * up) + s * (.10f * Sin(v * 3 + j)), v => .100f * Mathf.Pow(1 - v, .75f) + .004f, 1, sd + i * 3, 10); } Fx.Flat(Lay(c - s * half, .03f), Lay(c + s * half, .03f), .16f, DK, A * .9f, A * .9f, false); Fx.Flat(Lay(c - s * half, .04f), Lay(c + s * half, .04f), .025f, VI, A, A, false); Shining(c, half * 1.4f, t, .6f); });
        }
    }
}
