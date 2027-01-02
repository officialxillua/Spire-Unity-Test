// The pictures of the evolved abilities of the Warlock. By Abel. Nothing in here hurts, heals, waits or aims (that is EvolveWarlock.cs).
// Each is there twice: in the ink of her own recordings (EvolveInk.cs), and with the plain lights of Fx for when that ink is off. What shows a reach on the ground is as large as the reach.
// Dark violet and magenta only. Everything fades in and out, nothing flickers, and nothing stands higher than she does. Mastery's looks (Hue) come in through Fx, as with every ability.
using System;
using UnityEngine;
using V3 = UnityEngine.Vector3;

namespace SpireTest
{
    public static class EvolvePic
    {
        static readonly Color C = Fx.Hex, V = EvolveWarlock.Violet, Dark = new Color(.16f, .03f, .22f); static bool Ink { get { return UmbraInk.On; } }
        static V3 Up(float y) { return new V3(0, y, 0); } static V3 Dir(float a, float r) { return new V3(Mathf.Sin(a) * r, 0, Mathf.Cos(a) * r); } static float Es(float x) { x = Mathf.Clamp01(x); return x * x * (3 - 2 * x); } static float S(float x) { return Mathf.Sin(x); }
        static V3 Lay(V3 p, float h = .05f) { p.y = Wild.Y(p.x, p.z) + h; return p; }
        /// something that is drawn for a while: t its age in seconds, A how much of it is there. When over says so it fades within a quarter of a second
        public static void For(float l, Func<bool> over, Action<float, float> draw) { float gone = -1, soft = Mathf.Min(.25f, l * .3f); Fx.Add(l + .02f, k => { float t = k * (l + .02f); if (gone < 0 && over != null && over()) gone = t; float A = Mathf.Min(1, t / soft) * Mathf.Clamp01((l - t) / soft); if (gone >= 0) A *= Mathf.Clamp01(1 - (t - gone) * 4); if (A > .01f) draw(t, A); }); }
        static void Edge(V3 g, float r, float A) { Fx.Ring(g, r - .08f, r, C, .7f * A, .9f * A); Fx.Ring(g, 0, r, C, .03f * A, .2f * A); }
        static void Turning(V3 g, float r, float A, float t) { for (int i = 0; i < 3; i++) Fx.Ring(g, r * .72f, r * .77f, V, .45f * A, .45f * A, true, t * .6f + i * 2.0944f, 1.1f); }

        /// a wide pull with the open hand
        public static void Reap(V3 at, float yaw, float r, float tilt) { Fx.Sweep(at, yaw, Mathf.Min(r, 3.4f), 1.9f, tilt, C, .34f); var g = Lay(at); For(.5f, null, (t, A) => { float k = Es(t / .4f); Fx.Ring(g, r * (1 - .7f * k) - .25f, r * (1 - .7f * k), V, 0, .6f * A, true, yaw - .96f, 1.92f); }); }
        /// a piece of soul on its way to her
        public static void Wisp(V3 from, Func<V3> to, float l) { float sd = UnityEngine.Random.value * 6; For(l, null, (t, A) => { var b = to(); for (int i = 0; i < 4; i++) { float k = Es(t / l - i * .07f); var q = V3.Lerp(from, b, k) + Up(.7f * S(k * Mathf.PI)) + Dir(sd + k * 5, .25f * S(k * Mathf.PI)); Fx.Dot(q, .17f - .03f * i, i == 0 ? V : C, A * (.9f - .2f * i)); } }); }
        /// what gathers from all sides towards one place
        public static void Breath(Func<V3> at, float r, float l)
        {
            if (Ink) { UmbraInk.Inhale(at, r, l); return; } float sd = UnityEngine.Random.value * 6; For(l, null, (t, A) => { var p = at(); for (int i = 0; i < 10; i++) { float k = Mathf.Repeat(t / l * 1.6f + i * .37f, 1), q = r * (1 - Es(k)); var d = Dir(sd + i * 2.4f + k * .8f, 1); Fx.Strip(p + d * (q + .25f * r * (1 - k)) + Up(.3f * S(i)), p + d * q + Up(.3f * S(i)), .01f, .04f, C, 0, .7f * A * S(k * Mathf.PI)); } });
        }
        public static void Burst(V3 at, float r) { Fx.Shock(at, r, C, .55f); Fx.Burst(at + Up(.5f), 26, C, 7); if (Ink) UmbraInk.Break(at, r); else { var g = Lay(at); For(.8f, null, (t, A) => { for (int i = 0; i < 9; i++) { float a = i * .698f; Fx.Flat(g, g + Dir(a, r * .8f * Es(t * 6)), .05f, C, .8f * A, 0); } }); } }
        /// the circle that waits (quiet, only its edge and a few signs), or that walks with her (full)
        public static void Seal(Func<V3> at, float r, float l, Func<bool> over, bool full)
        {
            if (Ink) { UmbraInk.Seal(at, r, l, over, full); return; } For(l, over, (t, A) => { var g = Lay(at(), .06f); float a = full ? A : A * (t < 1 ? 1 : Mathf.Max(.45f, 1 - (t - 1))); Edge(g, r, a); Turning(g, r, a * (full ? 1 : .7f), t * (full ? 1.5f : .35f)); if (!full) Fx.Ring(g, r * .55f - .05f, r * .55f, V, .3f * a, .5f * a); });
        }
        public static void Ill(Hero p, Foe f) { if (!WarlockLook.Draws("xT3", p, f)) Fx.Burst(f.Chest, 5, C, 2, -2); }
        /// the plague goes over to the next
        public static void Jump(V3 from, Foe to) { Wisp(from, () => to.Chest, .1f + .3f); Fx.Burst(from, 8, C, 3); }
        /// something grows on the back of this one, and beats
        public static void Boil(Foe f, float l) { For(l, () => !f.Hittable, (t, A) => { float k = t / l, b = 1 + .12f * S(t * (5 + 5 * k)); var c = f.Chest + Up(f.height + .25f) - Dir(f.a, f.r * .7f); float s = (.10f + .26f * k) * b; Fx.Dot(c, s * 1.5f, Dark, .8f * A, false); Fx.Dot(c, s, C, .75f * A); Fx.Dot(c + Up(s * .3f), s * .35f, V, .8f * A); var g = Lay(f.pos); Fx.Ring(g, .5f + .1f * k, .56f + .1f * k, C, .2f * A, .5f * A * k); }); }
        /// a pool of shadow on the ground
        public static void Pool(V3 at, float l) { var g = Lay(at, .04f); if (Ink) { UmbraInk.Pool(g, l); return; } For(l, null, (t, A) => { float r = .75f * Es(t * 5); Fx.Ring(g, 0, r, Dark, .85f * A, .5f * A, false); Fx.Ring(g + Up(.01f), r - .05f, r, C, .4f * A, .8f * A); }); }
        public static void Cord(Func<V3> a, Func<V3> b, float l, Func<bool> over) { if (Ink) { UmbraInk.Cord(a, b, l, over); return; } For(l, over, (t, A) => { V3 p = a(), q = b(), was = p; for (int i = 1; i <= 8; i++) { float u = i / 8f; var n = V3.Lerp(p, q, u) + Up(.10f * S(u * 9 - t * 6) * S(u * Mathf.PI)); Fx.Strip(was, n, .05f, .05f, Dark, .8f * A, .8f * A, false); Fx.Strip(was, n, .022f, .022f, C, .95f * A, .95f * A); was = n; } }); }
        /// the ground stirs where jaws or claws are about to come
        public static void Under(Func<V3> at, float r, float l) { if (l < .03f) return; For(l, null, (t, A) => { var g = Lay(at()); Fx.Ring(g, r - .07f, r, C, .8f * A, .9f * A); Fx.Ring(g, 0, r * Es(t / l), C, .05f * A, .3f * A); }); }
        public static void Bite(V3 at, float r, float yaw, float shut, Func<V3> home)
        {
            at = Lay(at, 0); if (Ink) { UmbraInk.Bite(at, r * .82f, yaw, shut, home); return; } Fx.Burst(at + Up(.5f), 12, C, 4);
            For(.55f, null, (t, A) => { float g = Es(t * 9), down = Es((t - .32f) * 5); for (int q = -1; q < 2; q += 2) for (int i = -3; i < 4; i++) { var side = Dir(yaw, 1); var along = new V3(side.z, 0, -side.x); float w = Mathf.Sqrt(Mathf.Max(0, 1 - i * i / 12.25f)) * r; var root = at + along * (i * r / 3.5f) + side * (q * w * (1 - .75f * g)) + Up(-.9f * down); var tip = root + Up(.35f + .55f * g) - side * (q * .45f * g); Fx.Strip(root, tip, .12f, .01f, Dark, A, A, false); Fx.Strip(root, tip, .05f, .01f, C, .9f * A, A); } });
        }
        /// a wave that throws somebody back
        public static void Push(V3 at, float yaw) { For(.3f, null, (t, A) => { for (int i = 0; i < 2; i++) Fx.Arc(at, yaw, .9f + 2.6f * t / .3f - .35f * i, 1.1f, .05f, i == 0 ? C : V, .8f * A, 1, 3 + i, .08f); }); }
        public static void Scream(Func<V3> at, float r, float l, Func<bool> over)
        {
            if (Ink) { UmbraInk.Scream(at, r, l, over); return; } For(l, over, (t, A) => { var c = at(); Edge(Lay(c, .06f), r, .7f * A); for (int i = 0; i < 2; i++) { float k = Mathf.Repeat(t * .7f + i / 2f, 1); Fx.Arc(c + Up(.5f + .35f * i), i * 2.1f + t, r * (.3f + .68f * k), 3.6f, (i % 2 > 0 ? 1 : -1) * .06f, i == 1 ? V : C, .55f * A * S(k * Mathf.PI), 1, 5 + i * 3, .06f); } });
        }
        // plates of dark glass that turn slowly round her; the less it still holds, the more of them have gone dark
        public static void Shell(Func<V3> at, Func<float> left, float l, Func<bool> over)
        {
            if (Ink) { UmbraInk.Shell(at, left, l, over); return; } For(l, over, (t, A) => { var c = at(); float whole = left(); for (int i = 0; i < 8; i++) { float a = i * .7854f + t * .5f, y = .35f + .45f * (i % 3), q = i < whole * 8 - .01f ? 1 : .25f; var o = Dir(a, .85f); var s = new V3(o.z, 0, -o.x) * .30f; Fx.Strip(c + o - s + Up(y), c + o + s + Up(y + .16f), .24f, .18f, V, .30f * A * q, .22f * A * q); Fx.Strip(c + o - s + Up(y + .24f), c + o + s + Up(y + .34f), .018f, .018f, C, .9f * A * q, .5f * A * q); } });
        }
        public static void Shards(V3 at, float r) { Fx.Shock(at - Up(.95f), r, V, .45f); if (Ink) { UmbraInk.Shards(at, r); return; } float sd = UnityEngine.Random.value * 6; For(.45f, null, (t, A) => { float k = 1 - (1 - t / .45f) * (1 - t / .45f); for (int i = 0; i < 16; i++) { var d = Dir(sd + i * .3927f, 1); var q = at + d * (r * k * .95f) + Up(.35f * S(i * 2.3f) - .5f * k * k); Fx.Strip(q - d * .28f, q + d * .2f, .09f, .01f, i % 2 > 0 ? V : C, .25f * A, A); } }); }
        /// signs that are written round her, one after another, and burn away as the debt is paid
        public static void Debt(Func<V3> at, Func<float> full, float l, Func<bool> over)
        {
            if (Ink) { UmbraInk.Debt(at, full, l, over); return; } For(l, over, (t, A) => { var c = at(); Fx.Ring(Lay(c, .06f), .84f, .88f, C, .5f * A, .5f * A); int n = Mathf.CeilToInt(full() * 12); for (int i = 0; i < 12; i++) { float a = i * .5236f + t * .4f; var q = c + Dir(a, .95f) + Up(1.15f); float b = i < n ? 1 : .18f; Fx.Strip(q - Up(.09f), q + Up(.09f), .022f, .022f, i < n ? C : V, A * b, A * b); } });
        }
        public static void Moat(V3 c, float r0, float r1, float l, Func<bool> over)
        {
            if (Ink) { UmbraInk.Moat(c, r0, r1, l, over); return; } var g = Lay(c, .06f); float mid = (r0 + r1) / 2; For(l, over, (t, A) => { float o = Es(t * 5); Fx.Ring(g, mid - .32f * o, mid + .32f * o, Dark, .9f * A, .9f * A, false); Fx.Ring(g + Up(.01f), mid + .30f * o, mid + .36f * o, C, .9f * A, .7f * A); Fx.Ring(g + Up(.01f), mid - .36f * o, mid - .30f * o, C, .7f * A, .9f * A); Fx.Ring(g, r0, r0 + .04f, V, .35f * A, .35f * A); Fx.Ring(g, r1 - .04f, r1, V, .35f * A, .35f * A); for (int i = 0; i < 14; i++) { float a = i * .4488f, h = (.5f + .25f * S(i * 3)) * (.7f + .3f * S(t * 3 + i)); var b = c + Dir(a, mid); b = Lay(b, 0); Fx.Strip(b, b + Up(h) + Dir(a + S(t * 2 + i), .2f), .09f, .01f, C, .8f * A, .5f * A); } });
        }
        public static void Tear(Func<V3> at, float r, float l, Func<bool> over)
        {
            if (Ink) { UmbraInk.Tear(at, r, l, over); return; } For(l, over, (t, A) => { var g = Lay(at(), .06f); Edge(g, r, .8f * A); Fx.Ring(g, 0, r * (.5f + .04f * S(t * 5)), Dark, .9f * A, .7f * A, false); for (int i = 0; i < 7; i++) { float a = i * .8976f + t * .9f, h = .55f + .2f * S(t * 4 + i * 2); Fx.Strip(g + Dir(a, r * .55f), g + Dir(a + .3f, r * .35f) + Up(h), .10f, .01f, C, .85f * A, .5f * A); } });
        }
        // claws in a row: c the middle, s along it
        public static void Fence(V3 c, V3 s, float half, float l, Func<bool> over)
        {
            Fx.Burst(c + Up(.2f), 20, C, 5); int n = Mathf.Clamp(Mathf.RoundToInt(half * 2 / .55f), 5, 14); if (Ink) { UmbraInk.Fence(c, s, half, n, l, over); return; } var f = new V3(-s.z, 0, s.x);
            For(l, over, (t, A) => { for (int i = 0; i < n; i++) { float u = (i + .5f) / n * 2 - 1, up = Es(t * 6 - i % 3 * .25f) * A, h = (1.35f + .3f * S(i * 2.7f)) * up; var b = Lay(c + s * (u * half), 0); var m = b + Up(h * .6f) + s * (.06f * S(i)); Fx.Strip(b, m, .15f, .10f, Dark, A, A, false); Fx.Strip(m, m + Up(h * .45f) - f * (.3f * up), .10f, .01f, Dark, A, A, false); Fx.Strip(b, m, .05f, .04f, C, .9f * A, .9f * A); Fx.Strip(m, m + Up(h * .45f) - f * (.3f * up), .04f, .01f, C, .9f * A, A); } Fx.Flat(Lay(c - s * half), Lay(c + s * half), .5f, C, .18f * A, .18f * A); });
        }
        /// claws that come up round a place and close
        public static void Claws(V3 at, float r, int n, float yaw)
        {
            at = Lay(at, 0); if (Ink) { UmbraInk.Rise(at, r * 1.25f, 1.7f, n, yaw, false); return; } Fx.Dust(at, 6, 4); For(.7f, null, (t, A) => { float g = Es(t * 8) * (1 - Es((t - .45f) * 4)); for (int i = 0; i < n; i++) { float a = yaw + i * 6.2832f / n; var b = at + Dir(a, r); var tip = b + Up(1.3f * g) - Dir(a, r * .7f * g); Fx.Strip(b, tip, .17f, .01f, Dark, A, A, false); Fx.Strip(b, tip, .06f, .01f, C, .9f * A, A); } });
        }
    }
}
