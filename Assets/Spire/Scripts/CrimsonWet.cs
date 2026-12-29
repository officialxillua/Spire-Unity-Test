// The first look of the black and red cuts: broad, wet, like blood (Crimson.Style = 1). Kept whole, so that it can be chosen.
using UnityEngine;

namespace SpireTest
{
    public static class CrimsonWet
    {
        const int Element = 7; static readonly Color Blood = Crimson.Blood, Hot = Crimson.Hot, Dark = Crimson.Dark, Deep = Crimson.Deep; static bool On { get { return Crimson.On; } } static bool Is(string c, int p) { return Crimson.Is(c, p); } static bool Mine(Color c) { return Crimson.Mine(c); }

        public static void None() { } public static void Guard(Hero p) { Fx.Dot(p.Chest, 1.3f, Blood, .3f); }
        static float R(float a, float b) { return Random.Range(a, b); }
        static float Out(float k) { return 1 - Mathf.Pow(1 - k, 3); }
        static Vector3 Dir(float a) { return new Vector3(Mathf.Sin(a), 0, Mathf.Cos(a)); }
        static void Eye(out Vector3 right, out Vector3 up, out Vector3 at) { var c = Cam.C; if (c) { right = c.transform.right; up = c.transform.up; at = c.transform.position; } else { right = Vector3.right; up = Vector3.up; at = Vector3.back * 5; } }
        // a wedge that is not see-through
        static void Wedge(Vector3 a, Vector3 b, float wa, float wb, Color c, float k) { Fx.Strip(a, b, wa, wb, c, k, k, false); }

        /// what falls off a cut: a petal, red or nearly black, or an ember
        public static void Crumb(Vector3 at, Vector3 v)
        {
            float q = Random.value; var o = Random.insideUnitSphere; if (q < .55f) Fx.Petal(at, q < .32f ? Color.Lerp(Blood, Deep, Random.value * .6f) : new Color(.13f, .012f, .035f), v * .8f + o * 1.3f + Vector3.up * .5f, R(.7f, 1.3f)); else Fx.Bits(at, 1, Color.Lerp(Blood, Hot, Random.value * .5f), 1.6f, -1.2f, R(.4f, .8f), R(.022f, .040f));
        }
        static void Petals(Vector3 at, int n, float v) { for (int i = 0; i < n; i++) { var d = Random.onUnitSphere; d.y = Mathf.Abs(d.y) * .8f + .15f; Crumb(at + d * .15f, d * v * R(.4f, 1)); } }

        /// a sweep: a broad black stroke with a burning edge, a thin one that follows it, shadow that is left behind
        public static void Sweep(Vector3 at, float yaw, float r, float arc, float tilt, float l)
        {
            var H = Fight.P; if (H != null && On && H.move != null && H.MoveName == "nT6") Fx.Shade(H.rig, Blood, .46f, new Vector3(at.x, H.pos.y, at.z) - Dir(yaw) * .4f, yaw);
            var c = Blood; float seed = Random.value * 40; Fx.Light(at + Dir(yaw) * r * .6f, r * 1.25f, c, l, .75f); float s = tilt >= 0 ? 5.5f : -5.5f;
            Flow.Arc(Element, at, yaw, r, arc, Mathf.Sin(tilt), 2, s, (int)(r * arc * 34), c); Flow.Murk(at, yaw, r * .92f, arc, Mathf.Sin(tilt), 1.1f, s * .5f, (int)(r * arc * 3.2f), Dark, .34f);
            for (int i = 0; i < 8; i++) { var d = Dir(yaw + (i / 7f - .5f) * arc); Crumb(at + d * r * R(.8f, 1.05f), d * 1.8f); }
            Fx.Add(l * 1.9f, k =>
            {
                float a = k < .28f ? 1 : 1 - (k - .28f) / .72f; Fx.Arc(at, yaw, r * (1 + .06f * k), arc, tilt, c, a, Mathf.Min(1, k * 5 + .25f), seed, .40f);
                float q = Mathf.Clamp01((k - .08f) / .92f); if (q > 0) Fx.Arc(at + Vector3.down * .10f, yaw, r * (.76f + .10f * q), arc * .84f, tilt * 1.25f, c, .92f * (1 - q * q), Mathf.Min(1, q * 4.5f + .15f), seed + 9, .15f);
            });
        }

        /// a blow on the ground: no red disc, that is the mark of the enemies. The ground goes dark, a torn black ring with a red edge runs over it
        public static void Shock(Vector3 at, float r, float l)
        {
            var c = Blood; at.y = Mathf.Max(at.y, .08f); float seed = Random.value * 50; Fx.Light(at + Vector3.up * .8f, r * 1.4f, c, l, 1.2f);
            Fx.Add(l * 1.25f, k =>
            {
                float e = Out(k), W = r * e; Fx.Ring(at, W * .10f, W * .92f, Dark, .10f * (1 - k), .46f * (1 - k * k), false); Fx.Torn(at, W * .45f, W, c, 1 - k * k, seed, .24f * r * .3f * (1 - k));
                float q = Mathf.Clamp01((k - .14f) / .86f); if (q > 0 && q < 1) Fx.Torn(at + Vector3.up * .03f, W * .30f, r * .62f * Out(q), c, .8f * (1 - q), seed + 7, .10f * (1 - q));
            });
            Flow.Ring(Element, at, r * .30f, r * 2.6f, r * 1.0f, (int)(r * r * 24 + 70), c, 1.1f); Flow.Ring(Element, at, r * .12f, r * .9f, r * 2.2f, (int)(r * 34), c, 1.2f, 1.2f); Flow.Blast(at, r * 1.6f, 34 * Mathf.Sqrt(r), r > 3 ? 10 : 0); Flow.Smoke(at, r * .35f, r * 1.0f, (int)(r * 9), Dark, .30f);
            int n = Mathf.Clamp((int)(r * 6), 6, 34); for (int i = 0; i < n; i++) { var d = Dir(Random.value * 6.28f); Crumb(at + d * r * .3f + Vector3.up * .2f, d * r * R(.8f, 1.9f) + Vector3.up * R(1, 3.4f)); }
            if (r > 2.4f) { Flow.Stones(at, r * .3f, r * 1.7f, (int)(r * 10), new Color(.16f, .12f, .15f)); Fx.Dust(at, 4, r); }
        }

        /// the mark of a hit: one black slash right through (two for a heavy blow), red at its heart, ink that spatters
        public static void Hit(Vector3 at, float yaw, bool big)
        {
            var c = Blood; float an = R(-.75f, .75f) + (Random.value < .5f ? 0 : Mathf.PI / 2), S = big ? 1.55f : .98f, seed = Random.value * 40; Fx.Light(at, big ? 5.5f : 3.2f, c, big ? .28f : .16f, big ? 1.7f : 1.05f); var f = Dir(yaw);
            Flow.Puff(Element, at, f * (big ? 6.5f : 4.2f) + Vector3.up * (big ? 1.5f : .8f), .12f, big ? 6 : 3.2f, big ? 230 : 75, c, big ? 1.2f : 1); Flow.Puff(5, at, f * 1.6f, .10f, .8f, big ? 7 : 3, Dark, big ? 7.5f : 5.5f, .55f, .30f); if (big) Flow.Blast(at, 2.4f, 40, 0, .12f, f * 30);
            for (int i = 0; i < (big ? 11 : 5); i++) Crumb(at, (f + Random.insideUnitSphere * .9f + Vector3.up * .4f) * R(2.4f, big ? 7 : 4.5f)); Fx.Toward(at, yaw, big ? 9 : 4, c, big ? 15 : 10, .30f);
            Fx.Add(big ? .42f : .28f, k => { Vector3 right, up, eye; Eye(out right, out up, out eye); var E = eye - at; Fx.Splash(at + E.normalized * Mathf.Min(.5f, E.magnitude * .3f), S * .88f, c, Element, 1 - k, seed); });
            Fx.Add(big ? .30f : .20f, k =>
            {
                Vector3 right, up, eye; Eye(out right, out up, out eye); var E = eye - at; var p = at + E.normalized * Mathf.Min(.55f, E.magnitude * .32f); float th = Mathf.Pow(1 - k, .9f), z = S * (k < .14f ? .6f + k * 4 : 1.16f + k * .12f); var near = E.normalized * .02f;
                for (int j = 0; j < (big ? 2 : 1); j++) for (int s = -1; s <= 1; s += 2) { float g = an + j * 1.35f; var d = (right * Mathf.Cos(g) + up * Mathf.Sin(g)) * s; float w = (j == 0 ? .150f : .095f) * S * th; Wedge(p, p + d * z, w * 1.35f, .003f, c, .95f * th); Wedge(p + near, p + d * z * .93f + near, w * .92f, .002f, Dark, 1); Wedge(p + near * 2, p + d * z * .55f + near * 2, w * .24f, .002f, Hot, th); }
                Fx.Dot(p, z * .55f, c, .34f * th);
            });
        }

        public static void Burst(Vector3 at, int n, float v, float l)
        {
            if (n > 7) Fx.Light(at, 3, Blood, .3f, .75f); Flow.Puff(Element, at, Vector3.up * v * .25f, .15f, v * .75f, n * 6, Blood, 1, Mathf.Clamp(l * 1.5f, .5f, 2)); if (n > 3) Flow.Puff(5, at, Vector3.up * .4f, .2f, .7f, Mathf.Min(8, n / 3), Dark, 6, .6f, .28f); Petals(at, Mathf.Max(1, n / 2), v); Fx.Bits(at, n / 3, Blood, v * .8f, 3, l, .04f);
        }

        /// the ribbon: a black band, red along one side, that turns about itself
        public static void Ribbon(System.Func<Vector3> a, System.Func<Vector3> b, float l)
        {
            float seed = Random.value * 20; Fx.Light(b(), 3.5f, Blood, l); Flow.Line(Element, a(), b(), Vector3.up * .6f, .08f, .8f, 60, Blood);
            Fx.Add(l, k =>
            {
                Vector3 p = a(), q = b(), way = q - p; float len = way.magnitude; if (len < .1f) return; way /= len; var s = Vector3.Cross(way, Vector3.up).normalized; var u = Vector3.Cross(s, way); float a1 = 1 - k * k, near = Mathf.Min(1, k * 7); const int N = 22; Vector3 pa = p, pb = p; float py = 0;
                for (int i = 0; i <= N; i++) { float t = i / (float)N * near, g = t * len * 1.15f + seed - k * 5, sway = Mathf.Sin(t * Mathf.PI) * (1 - k * .6f); var m = p + way * (t * len) + (u * Mathf.Sin(g * .8f) + s * Mathf.Cos(g * .55f)) * (.20f * sway); var w = (u * Mathf.Cos(g) + s * Mathf.Sin(g)) * (.11f + .05f * sway); Vector3 x = m - w, z = m + w; float y = t * len; if (i > 0) Fx.Paint(Element, pa, pb, x, z, py, y, Blood, a1, a1, seed); pa = x; pb = z; py = y; }
            });
        }

        /// what she throws: large ones are crescents, small ones the blades of petals. Their way, their reach and their harm stay as they are
        public static void Dress(Hero p, Shot s)
        {
            if (!Is(p.c.id, p.path) || !Mine(s.c) || s.look != null || s.onHit != null || s.bare) return; s.bare = true; float seed = Random.value * 30, lean = Random.value < .5f ? -1 : 1, shed = 0;
            if (s.s > 1.5f)
            {
                float r = .30f + .27f * s.s, tilt = lean * (s.big ? .95f : .34f); s.look = q => { var f = Dir(q.a); float k = Mathf.Clamp01((q.life - q.t) / .12f) * Mathf.Clamp01(q.t * 14 + .3f); Fx.Arc(q.p - f * r * .72f, q.a, r, 2.7f, tilt, Blood, k, 1, seed, .44f); Fx.Strip(q.p, q.p - f * r * 1.5f, r * .30f, .02f, Blood, .20f * k, 0); var x = new Vector3(f.z, 0, -f.x) * r * .8f; Flow.Line(Element, q.p - x - f * r * .4f, q.p + x - f * r * .4f, -f * 2, .06f, .5f, 9, Blood); shed += q.sp * Time.deltaTime; if (shed > 1.1f) { shed = 0; Crumb(q.p, -f * 1.5f); } };
            }
            else
            {
                float z = .34f * s.s; s.look = q => { var f = Dir(q.a); var x = new Vector3(f.z, 0, -f.x); float k = Mathf.Clamp01((q.life - q.t) / .08f), g = q.t * 16 + seed; var h = (x * Mathf.Cos(g) + Vector3.up * Mathf.Sin(g)); Vector3 a = q.p - f * z, b = q.p + f * z * .8f; Fx.Paint(Element, a - h * .02f, a + h * .03f, q.p - h * z * .34f, q.p + h * z * .40f, 0, z, Blood, k, k, seed); Fx.Paint(Element, q.p - h * z * .34f, q.p + h * z * .40f, b - h * .01f, b + h * .01f, z, z * 1.8f, Blood, k, k, seed); Fx.Strip(q.p, q.p - f * 1.05f, .055f, .008f, Blood, .75f * k, 0); };
            }
            var end = s.gone; s.gone = q => { if (end != null) end(q); if (q.t <= q.life) Burst(q.p, 5, 3, .6f); else Petals(q.p, q.s > 1.5f ? 5 : 1, 1.5f); };
        }
    }
}
