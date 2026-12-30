// The Sabre waltz, the first way of the Blade Dancer, cuts in black and red: ink that is torn into hairs, an edge that glows crimson, shadow, embers and dark petals.
// It has an element of its own, 6 (SpireSolid, SpireFlow). Fx hands over to this file wherever the colour is Blood. Nobody else and none of her other ways is touched.
using UnityEngine;

namespace SpireTest
{
    public static class Crimson
    {
        public const int Default = 2; public static int Style = Default; /* -1 off (the old pink look), 0 ink, 1 the first look, like blood (CrimsonWet.cs), 2 between the two */ static bool Mid { get { return Style == 2; } } static float M(float ink, float mid) { return Mid ? mid : ink; } static bool Wet { get { return Style == 1; } } public static int Element { get { return Wet ? 7 : Mid ? 8 : 6; } } public static readonly Color Blood = new Color(.90f, .045f, .12f), Hot = new Color(1, .40f, .34f), Dark = new Color(.050f, .010f, .022f), Deep = new Color(.42f, .015f, .05f), Red = new Color(1, .02f, .05f);
#if UNITY_EDITOR
        // for tests: a number in Self-test/style.txt sets the look for a run in the editor. The game itself never looks there
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void Begin() { int n; Style = System.IO.File.Exists("Self-test/style.txt") && int.TryParse(System.IO.File.ReadAllText("Self-test/style.txt").Trim(), out n) ? n : Default; if (Style != Default) Debug.Log("Spire: look of the Sabre waltz " + Style); }
#endif
        /// only for pictures of before and after
        public static bool Never;
        public static bool Is(string cls, int path) { return !Never && Style >= 0 && cls == "dance"; } /* all three of her ways */
        /// does the own hero cut in black and red just now?
        public static bool On { get { var P = Fight.P; return P != null && Is(P.c.id, P.path); } }
        public static Color Of(string cls, int path) { return Is(cls, path) ? Blood : Fx.Of(cls); }
        public static int ElementOf(string cls, int path) { return Is(cls, path) ? Element : Fx.ElementOf(cls); }
        public static bool Mine(Color c) { return c == Blood; }

        static float R(float a, float b) { return Random.Range(a, b); }
        static float Out(float k) { return 1 - Mathf.Pow(1 - k, 3); }
        static Vector3 Dir(float a) { return new Vector3(Mathf.Sin(a), 0, Mathf.Cos(a)); }
        static void Eye(out Vector3 right, out Vector3 up, out Vector3 at) { var c = Cam.C; if (c) { right = c.transform.right; up = c.transform.up; at = c.transform.position; } else { right = Vector3.right; up = Vector3.up; at = Vector3.back * 5; } }
        // a wedge that is not see-through
        static void Wedge(Vector3 a, Vector3 b, float wa, float wb, Color c, float k) { Fx.Strip(a, b, wa, wb, c, k, k, false); }

        /// what falls off a cut: a hair of ink or two, now and then a burning one
        public static void Crumb(Vector3 at, Vector3 v)
        { if (Wet) { CrimsonWet.Crumb(at, v); return; }
            Flow.Puff(6, at, v * .9f + Vector3.up * .3f, .04f, .7f, Random.value < .5f ? 2 : 1, Blood, 1.25f, 1.1f);
        }
        static void Petals(Vector3 at, int n, float v) { for (int i = 0; i < n; i++) { var d = Random.onUnitSphere; d.y = Mathf.Abs(d.y) * .8f + .15f; Crumb(at + d * .15f, d * v * R(.4f, 1)); } }

        /// her whole picture somewhere else: body, clothes, head and hair in one
        static void Image(Hero p, Vector3 to, float yaw, float l)
        {
            var root = p.rig.root; if (!root) return; var L = new System.Collections.Generic.List<CombineInstance>(); var back = root.worldToLocalMatrix; foreach (var q in root.GetComponentsInChildren<SkinnedMeshRenderer>()) { if (!q.enabled || !q.sharedMesh) continue; var m = new Mesh(); q.BakeMesh(m, true); for (int i = 0; i < m.subMeshCount; i++) L.Add(new CombineInstance { mesh = m, subMeshIndex = i, transform = back * q.transform.localToWorldMatrix }); }
            if (L.Count == 0) return; var all = new Mesh { name = "Image", indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 }; all.CombineMeshes(L.ToArray(), true, true, false); foreach (var c in L) Object.Destroy(c.mesh); Fx.Leave(all, Matrix4x4.TRS(to, Quaternion.Euler(0, yaw * Mathf.Rad2Deg, 0), root.lossyScale), Blood, l);
        }

        // the skills that throw drops: Blade waltz, Whirling silk, Butterfly leap, Grand finale
        static readonly System.Collections.Generic.HashSet<string> Rich = new System.Collections.Generic.HashSet<string> { "nk0", "nk1", "nT8", "nT9" };
        /// drops of ink with a red rim that fly off a cut, along with it: a few large ones, many small
        static void Drops(Vector3 at, float yaw, float r, float arc, float tilt, float along, float k) { Flow.Arc(8, at, yaw, r, arc, Mathf.Sin(tilt), 2.6f, along * 1.3f, (int)(r * arc * 5.5f * k), Blood, 1, 1); Flow.Arc(8, at, yaw, r * 1.02f, arc, Mathf.Sin(tilt), 1.6f, along, (int)(r * arc * 1.6f * k), Blood, 2.3f, 1.15f); }
        static void Spatter(Vector3 at, Vector3 f, bool big) { Flow.Puff(8, at, f * (big ? 7.5f : 4.6f) + Vector3.up * (big ? 2.4f : 1.4f), .10f, big ? 5 : 2.8f, big ? 85 : 24, Blood, .85f); Flow.Puff(8, at, f * (big ? 5 : 3) + Vector3.up * (big ? 2.2f : 1.2f), .08f, big ? 3.6f : 2, big ? 20 : 5, Blood, 2.3f, 1.2f); }

        /// a sweep: a broad black stroke with a burning edge, a thin one that follows it, shadow that is left behind
        public static void Sweep(Vector3 at, float yaw, float r, float arc, float tilt, float l)
        { if (Wet) { CrimsonWet.Sweep(at, yaw, r, arc, tilt, l); return; } 
            var H = Fight.P; if (H != null && On && H.move != null && H.MoveName == "nT6") Image(H, new Vector3(at.x, H.pos.y, at.z) - Dir(yaw) * .5f, yaw, .55f);
            var c = Blood; float seed = Random.value * 40; Fx.Light(at + Dir(yaw) * r * .6f, r * 1.1f, Red, l, M(.20f, .27f)); float s = tilt >= 0 ? 5.5f : -5.5f;
            Flow.Arc(6, at, yaw, r, arc, Mathf.Sin(tilt), 2, s, (int)(r * arc * 20), c); Flow.Murk(at, yaw, r * .92f, arc, Mathf.Sin(tilt), 1.1f, s * .5f, (int)(r * arc * 3.2f), Dark, .34f);
            if (Mid) { bool heavy = H != null && H.move != null && Rich.Contains(H.MoveName); Drops(at, yaw, r, arc, tilt, s, heavy ? 1 : .35f); }
            for (int i = 0; i < 8; i++) { var d = Dir(yaw + (i / 7f - .5f) * arc); Crumb(at + d * r * R(.8f, 1.05f), d * 1.8f); }
            Fx.Add(l * M(1.55f, 1.65f), k =>
            {
                float a = k < .28f ? 1 : 1 - (k - .28f) / .72f; Fx.Arc(at, yaw, r * (1 + .06f * k), arc, tilt, c, a, Mathf.Min(1, k * 5 + .25f), seed, Mid ? Mathf.Min(.26f, .58f / r) : Mathf.Min(.20f, .38f / r));
                float q = Mathf.Clamp01((k - .08f) / .92f); if (q > 0) Fx.Arc(at + Vector3.down * .10f, yaw, r * (.76f + .10f * q), arc * .84f, tilt * 1.25f, c, .92f * (1 - q * q), Mathf.Min(1, q * 4.5f + .15f), seed + 9, M(1, 1.4f) * Mathf.Min(.075f, .15f / r));
            });
        }

        /// Moonlit guard: two thin blades that circle her as long as no blow can touch her
        public static void Guard(Hero p) { if (Wet) { CrimsonWet.Guard(p); return; }  float T = Fight.T, k = Mathf.Clamp01((p.evadeT - T) * 5); Haze(p); for (int i = 0; i < 2; i++) Fx.Arc(p.pos + Vector3.up * (p.height + (i == 0 ? 1.30f : .70f)), T * 6.5f + i * Mathf.PI, .90f, 2.1f, i == 0 ? .30f : -.30f, Blood, k, 1, 3 + i * 7, .11f); }

        static float haze;
        /// Tempo: shadow runs off her heels, a spark now and then
        public static void Haze(Hero p) { if (Wet) { CrimsonWet.None(); return; }  haze += Time.deltaTime; if (haze < .05f) return; haze = 0; var at = p.pos + Vector3.up * (p.height + .25f); Flow.Puff(5, at - p.velocity * .03f, Vector3.up * .8f - p.velocity * .15f, .22f, .5f, 3, Dark, 6, .8f, .40f); Flow.Puff(6, at, Vector3.up * 1.2f, .30f, .8f, 3, Blood, .8f); if (Random.value < .25f) Crumb(at + Vector3.up * .5f, Vector3.up); }

        /// a blow on the ground: no red disc, that is the mark of the enemies. The ground goes dark, a torn black ring with a red edge runs over it
        public static void Shock(Vector3 at, float r, float l)
        { if (Wet) { CrimsonWet.Shock(at, r, l); return; } 
            var c = Blood; at.y = Mathf.Max(at.y, .08f); float seed = Random.value * 50; Fx.Light(at + Vector3.up * .8f, r * 1.2f, Red, l, M(.26f, .33f));
            Fx.Add(l * 1.25f, k =>
            {
                float e = Out(k), W = r * e; Fx.Ring(at, W * .10f, W * .92f, Dark, .0f, .30f * (1 - k * k), false); int n_ = r > 3 ? 5 : 3; for (int i = 0; i < n_; i++) { float g = seed + i * 6.283f / n_ + .35f * Mathf.Sin(seed * 3 + i * 5), z = .80f + .20f * Mathf.Sin(seed + i * 2.6f); Fx.Arc(at + Vector3.up * .05f, g + k * .5f, W * z, 6.283f / n_ * (.52f + .18f * Mathf.Sin(seed * 2 + i)), (i % 2 == 0 ? .05f : -.05f), c, 1 - k * k, Mathf.Min(1, k * 5 + .3f), seed + i * 3, M(.16f, .20f)); }
                float q = Mathf.Clamp01((k - .14f) / .86f); if (q > 0 && q < 1) for (int i = 0; i < 2; i++) Fx.Arc(at + Vector3.up * .08f, seed * 2 + i * 3 - q * .7f, r * .58f * Out(q), 1.25f, 0, c, .9f * (1 - q), 1, seed + 20 + i, .13f);
            });
            Flow.Ring(6, at, r * .30f, r * 2.6f, r * 1.0f, (int)(r * r * 14 + 50), c, 1.1f); Flow.Ring(6, at, r * .12f, r * .9f, r * 2.2f, (int)(r * 20), c, 1.2f, 1.2f); Flow.Blast(at, r * 1.6f, 34 * Mathf.Sqrt(r), r > 3 ? 10 : 0); Flow.Smoke(at, r * .35f, r * 1.0f, (int)(r * 9), Dark, .30f);
            if (Mid && r > 2.2f) { Flow.Ring(8, at + Vector3.up * .2f, r * .35f, r * 2.1f, r * 1.7f, (int)(r * 22), Blood, .9f); Flow.Ring(8, at + Vector3.up * .2f, r * .35f, r * 1.7f, r * 1.9f, (int)(r * 6), Blood, 2.3f, 1.15f); }
            int n = Mathf.Clamp((int)(r * 5), 6, 26); for (int i = 0; i < n; i++) { var d = Dir(Random.value * 6.28f); Crumb(at + d * r * .3f + Vector3.up * .2f, d * r * R(.8f, 1.9f) + Vector3.up * R(1, 3.4f)); }
            if (r > 2.4f) { Flow.Stones(at, r * .3f, r * 1.7f, (int)(r * 10), new Color(.16f, .12f, .15f)); }
        }

        /// the mark of a hit: one black slash right through (two for a heavy blow), red at its heart, ink that spatters
        public static void Hit(Vector3 at, float yaw, bool big)
        { if (Wet) { CrimsonWet.Hit(at, yaw, big); return; } 
            var c = Blood; float an = R(-.75f, .75f) + (Random.value < .5f ? 0 : Mathf.PI / 2), S = big ? 1.55f : .98f, seed = Random.value * 40; Fx.Light(at, big ? 5.5f : 3.2f, Red, big ? .28f : .16f, (big ? .30f : .20f) * M(1, 1.25f)); var f = Dir(yaw); if (Mid) Spatter(at, f, big);
            Flow.Puff(6, at, f * (big ? 6.5f : 4.2f) + Vector3.up * (big ? 1.5f : .8f), .12f, big ? 6 : 3.2f, big ? 90 : 34, c, big ? 1.2f : 1); Flow.Puff(5, at, f * 1.6f, .10f, .8f, big ? 7 : 3, Dark, big ? 7.5f : 5.5f, .55f, .30f); if (big) Flow.Blast(at, 2.4f, 40, 0, .12f, f * 30);
            for (int i = 0; i < (big ? 11 : 5); i++) Crumb(at, (f + Random.insideUnitSphere * .9f + Vector3.up * .4f) * R(2.4f, big ? 7 : 4.5f)); Flow.Puff(6, at, f * (big ? 13 : 9), .05f, 2.4f, big ? 26 : 10, c, 1.1f, .5f);
            Fx.Add(big ? .42f : .28f, k => { Vector3 right, up, eye; Eye(out right, out up, out eye); var E = eye - at; Fx.Splash(at + E.normalized * Mathf.Min(.5f, E.magnitude * .3f), S * M(.50f, .80f), c, Element, 1 - k, seed); });
            Fx.Add(big ? .30f : .20f, k =>
            {
                Vector3 right, up, eye; Eye(out right, out up, out eye); var E = eye - at; var p = at + E.normalized * Mathf.Min(.55f, E.magnitude * .32f); float th = Mathf.Pow(1 - k, .9f), z = S * (k < .14f ? .6f + k * 4 : 1.16f + k * .12f); var near = E.normalized * .02f;
                for (int j = 0; j < (big ? 2 : 1); j++) for (int s = -1; s <= 1; s += 2) { float g = an + j * 1.35f; var d = (right * Mathf.Cos(g) + up * Mathf.Sin(g)) * s; float w = (j == 0 ? .120f : .060f) * S * th * M(1, 1.12f); Wedge(p, p + d * z, w * M(1.22f, 1.42f), .003f, c, .95f * th); Wedge(p + near, p + d * z * .96f + near, w * .98f, .002f, Dark, 1); if (j == 0) Wedge(p + near * 2, p + d * z * M(.40f, .55f) + near * 2, w * M(.12f, .20f), .002f, Hot, th); }
                Fx.Dot(p, z * .5f, c, M(.12f, .20f) * th);
            });
        }

        public static void Burst(Vector3 at, int n, float v, float l)
        { if (Wet) { CrimsonWet.Burst(at, n, v, l); return; } 
            if (n > 7) Fx.Light(at, 2.6f, Red, .3f, .35f); Flow.Puff(6, at, Vector3.up * v * .25f, .15f, v * .75f, n * 6, Blood, 1, Mathf.Clamp(l * 1.5f, .5f, 2)); if (n > 3) Flow.Puff(5, at, Vector3.up * .4f, .2f, .7f, Mathf.Min(8, n / 3), Dark, 6, .6f, .28f); Petals(at, Mathf.Max(1, n / 2), v); if (Mid && n > 7) Flow.Puff(8, at, Vector3.up * v * .3f, .12f, v * .6f, n * 2, Blood);
        }

        /// the ribbon: a black band, red along one side, that turns about itself
        public static void Ribbon(System.Func<Vector3> a, System.Func<Vector3> b, float l)
        { if (Wet) { CrimsonWet.Ribbon(a, b, l); return; } 
            float seed = Random.value * 20; Fx.Light(b(), 3, Red, l, .5f); Flow.Line(6, a(), b(), Vector3.up * .6f, .08f, .8f, 60, Blood);
            Fx.Add(l, k =>
            {
                Vector3 p = a(), q = b(), way = q - p; float len = way.magnitude; if (len < .1f) return; way /= len; var s = Vector3.Cross(way, Vector3.up).normalized; var u = Vector3.Cross(s, way); float a1 = 1 - k * k, near = Mathf.Min(1, k * 7); const int N = 22; Vector3 pa = p, pb = p; float py = 0;
                for (int i = 0; i <= N; i++) { float t = i / (float)N * near, g = t * len * 1.15f + seed - k * 5, sway = Mathf.Sin(t * Mathf.PI) * (1 - k * .6f); var m = p + way * (t * len) + (u * Mathf.Sin(g * .8f) + s * Mathf.Cos(g * .55f)) * (.20f * sway); var w = (u * Mathf.Cos(g) + s * Mathf.Sin(g)) * (.11f + .05f * sway); Vector3 x = m - w, z = m + w; float y = t * len; if (i > 0) Fx.Paint(Element, pa, pb, x, z, py, y, Blood, a1, a1, seed); pa = x; pb = z; py = y; }
            });
        }

        /// what she throws: large ones are crescents, small ones the blades of petals. Their way, their reach and their harm stay as they are
        public static void Dress(Hero p, Shot s)
        { if (Wet) { CrimsonWet.Dress(p, s); return; } 
            if (!Is(p.c.id, p.path) || !Mine(s.c) || s.look != null || s.onHit != null || s.bare) return; s.bare = true; float seed = Random.value * 30, lean = Random.value < .5f ? -1 : 1, shed = 0;
            if (s.s > 1.5f)
            {
                float r = .30f + .27f * s.s, tilt = lean * (s.big ? .95f : .34f); s.look = q => { var f = Dir(q.a); float k = Mathf.Clamp01((q.life - q.t) / .12f) * Mathf.Clamp01(q.t * 14 + .3f); Fx.Arc(q.p - f * r * .72f, q.a, r, 2.7f, tilt, Blood, k, 1, seed, .44f); Fx.Strip(q.p, q.p - f * r * 1.5f, M(r * .30f, r * .22f), .02f, Mid ? Deep : Blood, M(.20f, .16f) * k, 0); var x = new Vector3(f.z, 0, -f.x) * r * .8f; Flow.Line(6, q.p - x - f * r * .4f, q.p + x - f * r * .4f, -f * 2, .06f, .5f, 9, Blood); shed += q.sp * Time.deltaTime; if (shed > 1.1f) { shed = 0; Crumb(q.p, -f * 1.5f); } };
            }
            else
            {
                float z = .34f * s.s; s.look = q => { var f = Dir(q.a); var x = new Vector3(f.z, 0, -f.x); float k = Mathf.Clamp01((q.life - q.t) / .08f), g = q.t * 16 + seed; var h = (x * Mathf.Cos(g) + Vector3.up * Mathf.Sin(g)); Vector3 a = q.p - f * z, b = q.p + f * z * .8f; Fx.Paint(Element, a - h * .02f, a + h * .03f, q.p - h * z * .34f, q.p + h * z * .40f, 0, z, Blood, k, k, seed); Fx.Paint(Element, q.p - h * z * .34f, q.p + h * z * .40f, b - h * .01f, b + h * .01f, z, z * 1.8f, Blood, k, k, seed); Fx.Strip(q.p, q.p - f * 1.05f, .055f, .008f, Blood, .75f * k, 0); };
            }
            var end = s.gone; s.gone = q => { if (end != null) end(q); if (q.t <= q.life) Burst(q.p, 5, 3, .6f); else Petals(q.p, q.s > 1.5f ? 5 : 1, 1.5f); };
        }
    }
}
