// The hour of the day and the weather over Floor One. Both follow the clock of the world, so everybody who plays sees the same sky: a day lasts ninety minutes, as in the browser game, and the weather turns every eighteen.
// Light, sky, wind, clouds, waves, rain, snow, puddles, lamps and thunder all ask here. The shaders get two things: _SpireDay (rgb how the light differs from noon, w night) and _SpireWet (x wet, y snow, z gloom).
using System;
using System.Collections.Generic;
using UnityEngine;

namespace SpireTest
{
    public static class Weather
    {
        public const double Day = 5400; public const float Turn = 1080; public static readonly string[] Kinds = { "Clear", "Cloudy", "Rain", "Storm", "Fog", "Snow" };
        // the dev menu: an hour (0 to 24) or a kind of weather that stays; -1 the clock of the world
        public static float FixHour = -1; public static int FixKind = -1; public static float FixStrong = 1;
        public static float Hour { get; private set; } = 12; public static float Night { get; private set; } public static float Wind { get; private set; } = 1; public static int Kind { get; private set; } public static float Rain, Snow, Gloom, Wet, White, Fog; public static bool On { get; private set; }
        static float storm, flash, boltT, nextBolt = 6, waves = 27, sunAt = -9, lampK; static Vector3 off; static Vector3 vel; static readonly List<Vector3> lamps = new List<Vector3>(); static Mesh drops; static Material mat; static AudioSource patter, blow; static readonly List<KeyValuePair<Vector3, float>> rings = new List<KeyValuePair<Vector3, float>>(); static float ringT; static Vector3[] bolt; static bool set;
        public static void Reset() { FixHour = -1; FixKind = -1; Rain = Snow = Gloom = Wet = White = Fog = storm = flash = 0; Wind = 1; Night = 0; sunAt = -9; rings.Clear(); bolt = null; set = false; Off(); }

        static double Now { get { return (DateTime.UtcNow - new DateTime(1970, 1, 1)).TotalSeconds; } }
        static float Hash(long n) { ulong x = (ulong)n * 0x9E3779B97F4A7C15UL; x ^= x >> 31; x *= 0xBF58476D1CE4E5B9UL; x ^= x >> 29; return (x >> 40) / 16777216f; }
        /// what the weather is in a stretch of the world's clock
        public static int At(long slot) { float r = Hash(slot); return r < .46f ? 0 : r < .67f ? 1 : r < .80f ? 2 : r < .87f ? 3 : r < .94f ? 4 : 5; }
        static float S(float a, float b, float x) { x = Mathf.Clamp01((x - a) / (b - a)); return x * x * (3 - 2 * x); }
        // the colours of the hour: horizon, middle, height, air, light (against noon), rim, shade
        struct Look_ { public Color low, mid, high, air, tint, rim, shade; }
        static Look_ L(Color a, Color b, Color c, Color d, Color e, Color f, Color g) { return new Look_ { low = a, mid = b, high = c, air = d, tint = e, rim = f, shade = g }; }
        static readonly Look_ noon = L(new Color(1, .90f, .82f), new Color(.60f, .80f, .97f), new Color(.24f, .46f, .90f), new Color(.80f, .84f, .97f), new Color(1, 1, 1), new Color(1, .84f, .62f), new Color(.60f, .61f, .88f)),
            gold = L(new Color(1, .74f, .46f), new Color(.92f, .70f, .68f), new Color(.34f, .43f, .82f), new Color(.98f, .78f, .64f), new Color(1.05f, .90f, .78f), new Color(1, .66f, .36f), new Color(.60f, .53f, .82f)),
            dusk = L(new Color(.92f, .48f, .48f), new Color(.46f, .36f, .66f), new Color(.15f, .18f, .47f), new Color(.52f, .40f, .60f), new Color(.66f, .55f, .74f), new Color(1, .52f, .50f), new Color(.56f, .54f, .90f)),
            dark = L(new Color(.24f, .31f, .58f), new Color(.11f, .17f, .40f), new Color(.035f, .06f, .20f), new Color(.15f, .21f, .43f), new Color(.38f, .46f, .78f), new Color(.52f, .68f, 1), new Color(.56f, .62f, .95f));
        static Look_ Mix(Look_ a, Look_ b, float t) { return L(Color.Lerp(a.low, b.low, t), Color.Lerp(a.mid, b.mid, t), Color.Lerp(a.high, b.high, t), Color.Lerp(a.air, b.air, t), Color.Lerp(a.tint, b.tint, t), Color.Lerp(a.rim, b.rim, t), Color.Lerp(a.shade, b.shade, t)); }
        static Color Grey(Color c, Color to, float t) { float l = c.r * .3f + c.g * .59f + c.b * .11f; return Color.Lerp(c, new Color(l * to.r, l * to.g, l * to.b), t); }

        /// called once a picture while one is in the city or out on the island. thin: how thick the air is on a clear day
        public static void Tick(Vector3 eye, float thin, float dt)
        {
            bool still = In.Robot && FixHour < 0 && FixKind < 0; double now = Now; float day = (float)(now % Day / Day); Hour = still ? 12 : FixHour >= 0 ? FixHour % 24 : (6 + day * 24) % 24; float th = (Hour - 6) / 24 * Mathf.PI * 2, e = Mathf.Sin(th) * .86f + .24f; Night = 1 - S(-.20f, .06f, e); On = true;
            // the weather, and the one before it as long as it has not gone
            long slot = (long)Math.Floor(now / Turn); float into = (float)(now - slot * (double)Turn); Kind = still ? 0 : FixKind >= 0 ? FixKind : At(slot); float strong = FixKind >= 0 ? FixStrong : .7f + .3f * Hash(slot + 7777); float k = set ? 1 - Mathf.Exp(-dt * (FixKind >= 0 ? 1.2f : .035f)) : 1; set = true;
            float[] W = { 0, 0, 0, .95f, 1, 1.25f, 1, 1.75f, 1, 3.6f, .85f, .35f, .55f, .95f }; Func<int, float> f = i => Kind == i ? strong : 0;
            Rain = Mathf.Lerp(Rain, Mathf.Max(f(2) * .62f, f(3)), k); Snow = Mathf.Lerp(Snow, f(5), k); storm = Mathf.Lerp(storm, f(3), k); Fog = Mathf.Lerp(Fog, f(4), k); Gloom = Mathf.Lerp(Gloom, Kind == 1 ? .42f * strong : Kind == 2 ? .82f * strong : Kind == 3 ? 1 : Kind == 4 ? .55f * strong : Kind == 5 ? .72f * strong : 0, k);
            Wet = Mathf.MoveTowards(Wet, Rain > .1f ? 1 : 0, dt * (Rain > .1f ? .05f * Rain + (FixKind >= 0 ? .4f : 0) : FixKind >= 0 ? .3f : .012f)); White = Mathf.MoveTowards(White, Snow > .2f ? Mathf.Min(1, Snow * 1.1f) : 0, dt * (Snow > .2f ? .012f + (FixKind >= 0 ? .4f : 0) : FixKind >= 0 ? .3f : .008f));
            float want = Kind == 0 ? .95f : Kind == 1 ? 1.3f : Kind == 2 ? 1.8f : Kind == 3 ? 3.7f : Kind == 4 ? .35f : 1.0f; if (!still) want *= .85f + .3f * Mathf.PerlinNoise((float)(now % 9000) * .02f, 3.3f); else want = 1; Wind = Mathf.Lerp(Wind, want, k);
            // the colours
            var c = e > .42f ? noon : e > .16f ? Mix(gold, noon, S(.16f, .42f, e)) : e > .0f ? Mix(dusk, gold, S(.0f, .16f, e)) : Mix(dark, dusk, S(-.22f, .0f, e)); float g = Gloom, light = Mathf.Lerp(1, .30f, Night);
            var ash = new Color(.93f, .98f, 1.08f); c.low = Grey(c.low, ash, g * .85f); c.mid = Grey(c.mid, ash, g * .85f); c.high = Color.Lerp(Grey(c.high, ash, g * .8f), c.mid * .86f, g * .8f); c.air = Grey(c.air, ash, g * .85f); c.rim = Color.Lerp(c.rim, c.mid, g * .7f); float dim = 1 - (.13f * g + .11f * storm); c.tint = Grey(c.tint, new Color(.94f, .98f, 1.05f), g * .5f) * dim; c.air *= 1 - .22f * storm; c.low *= 1 - .20f * storm; c.mid *= 1 - .22f * storm; c.high *= 1 - .22f * storm;
            // lightning
            flash = Mathf.Max(0, flash - dt * 3.2f); if (storm > .45f && !still) { nextBolt -= dt; if (nextBolt < 0) { nextBolt = UnityEngine.Random.Range(5f, 15f); Strike(eye); } } boltT -= dt; float fl = flash * flash * (.7f + .3f * Mathf.Sin(flash * 40)); if (fl > .01f) { c.tint += new Color(.55f, .60f, .75f) * fl; c.mid += new Color(.35f, .38f, .5f) * fl; c.low += new Color(.35f, .38f, .5f) * fl; c.air += new Color(.2f, .22f, .3f) * fl; }
            float up = Mathf.InverseLerp(40, 260, eye.y) + Mathf.InverseLerp(-6, -20, eye.y); var low = Color.Lerp(c.low, Color.Lerp(c.low, c.mid, .62f), up); float thick = thin * (1 + 2.2f * Rain + 1.5f * Snow + .8f * storm) + Fog * .030f + Rain * .0016f + Snow * .0030f;
            Shader.SetGlobalColor("_SpireLow", low); Shader.SetGlobalColor("_SpireMid", c.mid); Shader.SetGlobalColor("_SpireHigh", c.high); Shader.SetGlobalVector("_SpireShade", new Vector4(c.shade.r, c.shade.g, c.shade.b, 1)); var air = Fog > .01f ? Color.Lerp(c.air, c.low, Fog * .4f) : c.air; Shader.SetGlobalVector("_SpireAir", new Vector4(air.r, air.g, air.b, thick)); var rim = c.rim; rim.a = Mathf.Lerp(1, .55f, Mathf.Max(g, Night * .4f)); Shader.SetGlobalColor("_SpireRim", rim);
            Shader.SetGlobalVector("_SpireDay", new Vector4(c.tint.r - 1, c.tint.g - 1, c.tint.b - 1, Night)); Shader.SetGlobalVector("_SpireWet", new Vector4(Wet, White, g, 0)); Shader.SetGlobalVector("_SpireSky", new Vector4(0, Night * 1.1f, 0, 0)); Shader.SetGlobalVector("_SpireCloud", new Vector4(0, 0, 0, .8f * (1 - Mathf.Max(g, Night * .7f))));
            // sun by day, moon by night; the light never comes from too low, or the shadows would lie across the whole city
            bool sun = e > -.03f; var to = still ? new Vector3(.55f, .70f, -.46f).normalized : (sun ? new Vector3(-Mathf.Cos(th) * .72f, Mathf.Max(.44f, e * .95f), -.42f) : new Vector3(Mathf.Cos(th) * .62f, Mathf.Max(.62f, -e * .95f), -.42f)).normalized; float part = still ? 0 : th; if (Mathf.Abs(part - sunAt) > .0045f || sunAt < -8) { sunAt = part; Game.I.Sun(to, Color.Lerp(Color.white, rim, .3f)); }
            var disc = still ? to : (sun ? new Vector3(-Mathf.Cos(th) * .95f, e * .95f, -.40f) : to).normalized; Shader.SetGlobalVector("_SpireSun", new Vector4(disc.x, disc.y, disc.z, sun ? S(-.03f, .04f, e) : -S(-.03f, -.16f, e)));
            // wind goes into the clouds and the waves
            IsleHeaps.Speed = Mathf.Lerp(IsleHeaps.Speed, Mathf.Clamp(.5f + .5f * Wind, .5f, 2.4f), k); float wv = still ? 27 : Mathf.Clamp(27 * (.55f + .45f * Wind), 14, 47); if (Mathf.Abs(wv - waves) > .4f) { waves = Mathf.MoveTowards(waves, wv, Mathf.Max(.05f, dt * 4)); Water.Waves = waves; } else if (still && Water.Waves != 27) Water.Waves = waves = 27;
            Fall(eye, dt, c); Rings(dt); Bolt(eye); Sounds(dt);
        }
        /// somewhere else than on the island: nothing of all this is left on the light
        public static void Off()
        {
            if (!On && !set) { Shader.SetGlobalVector("_SpireDay", Vector4.zero); Shader.SetGlobalVector("_SpireWet", Vector4.zero); } if (!On) return; On = false; Wind = 1; sunAt = -9; Shader.SetGlobalVector("_SpireDay", Vector4.zero); Shader.SetGlobalVector("_SpireWet", Vector4.zero); if (patter) patter.volume = 0; if (blow) blow.volume = 0; if (waves != 27) Water.Waves = waves = 27;
        }

        // ---- what falls ----
        static bool Roof { get { return Inside.On || Cave.On; } }
        static void Fall(Vector3 eye, float dt, Look_ c)
        {
            float amount = Mathf.Max(Rain, Snow); if (amount < .02f || Roof || eye.y > 400) return; if (!drops) Net(); if (!mat) { var s = Resources.Load<Shader>("SpireShaders/SpireRain"); if (!s) return; mat = new Material(s) { name = "Rain" }; } bool sn = Snow > Rain; var w = Breeze.Way * (Breeze.Force * (.35f + .65f * Breeze.At(eye)));
            var v = sn ? new Vector3(w.x * 1.7f, -1.35f, w.z * 1.7f) : new Vector3(w.x * 4.6f, -19 - 4 * storm, w.z * 4.6f); vel = Vector3.Lerp(vel, v, 1 - Mathf.Exp(-3 * dt)); off += vel * dt; off = new Vector3(Mathf.Repeat(off.x, 7800), Mathf.Repeat(off.y, 7200), Mathf.Repeat(off.z, 7800)); var t = sn ? new Color(1, 1, 1) * Mathf.Lerp(1.02f, .62f, Night) : Color.Lerp(c.low, Color.white, .45f) * Mathf.Lerp(1, .75f, Night); t.a = sn ? .92f : .42f; mat.SetVector("_Off", off); mat.SetVector("_Vel", vel); mat.SetVector("_Tone", t); mat.SetFloat("_Amount", amount); mat.SetFloat("_Snow", sn ? 1 : 0);
            Graphics.RenderMesh(new RenderParams(mat) { worldBounds = new Bounds(eye, Vector3.one * 60), shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off, receiveShadows = false }, drops, 0, Matrix4x4.identity);
        }
        static void Net()
        {
            const int N = 9000; var P = new Vector3[N * 4]; var U = new Vector4[N * 4]; var I = new int[N * 6]; var r = new System.Random(5); for (int i = 0; i < N; i++) { var s = new Vector4((float)r.NextDouble(), (float)r.NextDouble(), (float)r.NextDouble(), (i + .5f) / N); for (int k = 0; k < 4; k++) { P[i * 4 + k] = new Vector3(k == 0 || k == 3 ? -1 : 1, k < 2 ? -1 : 1, 0); U[i * 4 + k] = s; } I[i * 6] = i * 4; I[i * 6 + 1] = i * 4 + 1; I[i * 6 + 2] = i * 4 + 2; I[i * 6 + 3] = i * 4; I[i * 6 + 4] = i * 4 + 2; I[i * 6 + 5] = i * 4 + 3; }
            drops = new Mesh { name = "Drops" }; drops.vertices = P; drops.SetUVs(0, U); drops.triangles = I; drops.bounds = new Bounds(Vector3.zero, Vector3.one * 1e5f); drops.UploadMeshData(true);
        }
        // drops that meet the ground round the hero
        static void Rings(float dt)
        {
            var H = Fight.P; if (H == null) return; if (Rain > .1f && Snow < Rain && !Roof) { ringT += dt * 70 * Rain; while (ringT > 1) { ringT--; float a = UnityEngine.Random.value * 6.283f, d = Mathf.Sqrt(UnityEngine.Random.value) * 11; float x = H.pos.x + Mathf.Sin(a) * d + Mathf.Sin(Cam.Yaw) * 4, z = H.pos.z + Mathf.Cos(a) * d + Mathf.Cos(Cam.Yaw) * 4; float y = Isle.I && Isle.Outside(new Vector3(x, 0, z)) ? Isle.I.Floor(x, z) : H.pos.y; if (rings.Count < 60) rings.Add(new KeyValuePair<Vector3, float>(new Vector3(x, y + .03f, z), Time.time)); } }
            var col = Color.Lerp(new Color(.80f, .90f, 1), new Color(.45f, .56f, .80f), Night); for (int i = rings.Count - 1; i >= 0; i--) { float t = (Time.time - rings[i].Value) / .38f; if (t > 1 || t < 0) { rings.RemoveAt(i); continue; } float r = .03f + .13f * t; Fx.Ring(rings[i].Key, r, r + .016f, col, .55f * (1 - t), .55f * (1 - t), false); }
        }
        // ---- thunder ----
        static void Strike(Vector3 eye)
        {
            float a = Cam.Yaw + UnityEngine.Random.Range(-1.5f, 1.5f), d = UnityEngine.Random.Range(130f, 420f); var at = new Vector3(eye.x + Mathf.Sin(a) * d, 0, eye.z + Mathf.Cos(a) * d); at.y = Isle.I ? Mathf.Max(-5, Isle.Ground(at.x, at.z)) : 0; if (float.IsNaN(at.y)) at.y = 0; bolt = new Vector3[17]; float h = 190; for (int i = 0; i < 17; i++) { float t = i / 16f, w = h * .11f * Mathf.Sin(t * Mathf.PI) + 3 * t; bolt[i] = at + new Vector3(UnityEngine.Random.Range(-w, w), h * t, UnityEngine.Random.Range(-w, w)); } flash = 1; boltT = .34f; if (Set.Weather > 0) Sfx.Play("thunder", Mathf.Lerp(1, .55f, d / 420) * Set.Weather / 100 * .7f, 1, null); if (d < 200) Post.Jolt(.12f);
        }
        static void Bolt(Vector3 eye) { if (bolt == null || boltT <= 0) return; float k = Mathf.Clamp01(boltT / .20f) * (boltT % .09f > .02f ? 1 : .35f), w = Vector3.Distance(eye, bolt[0]) * .0065f; for (int i = 0; i < 16; i++) { Fx.Strip(bolt[i], bolt[i + 1], w * 2.6f, w * 2.6f, new Color(.55f, .62f, 1), .5f * k, .5f * k); Fx.Strip(bolt[i], bolt[i + 1], w * .8f, w * .8f, Color.white, k, k); if (i == 6 || i == 11) { var e = bolt[i] + new Vector3((bolt[i].x - bolt[0].x) * 1.6f + 14, -34, 9); Fx.Strip(bolt[i], e, w * .6f, w * .1f, new Color(.85f, .9f, 1), k, 0); } } }
        // ---- lamps ----
        /// the lamps that burn near the hero at night, for the shaders. n lights are taken already
        public static int Lamps(Vector4[] P, Vector4[] C, int n)
        {
            var H = Fight.P; if (!On || H == null || Night < .03f || Inside.On || Cave.On) return n; if (lamps.Count == 0) { var t = Resources.Load<TextAsset>("SpireData/lamps"); if (t) foreach (var l in t.text.Split('\n')) { var q = l.Trim().Split(' '); if (q.Length == 3) lamps.Add(new Vector3(F(q[0]), F(q[1]), F(q[2]))); } if (lamps.Count == 0) lamps.Add(Vector3.up * -999); }
            // the lantern one carries
            int lamp = Menus.On ? Bag.Me.w[6] : 0; if (lamp != 0 && Bag.Me.lamp > 0 && n < 8) { int kind = Mathf.Clamp(Gear.Kind(lamp), 1, 5); P[n] = new Vector4(H.pos.x + Mathf.Sin(H.a) * .5f, H.pos.y + 1.2f, H.pos.z + Mathf.Cos(H.a) * .5f, 5.5f + kind * 1.6f); C[n++] = Glows[kind] * (Night * .95f); }
            near.Clear(); foreach (var q in lamps) { float d = (q - H.pos).sqrMagnitude; if (d < 60 * 60) near.Add(new KeyValuePair<float, Vector3>(d, q)); } near.Sort((a, b) => a.Key.CompareTo(b.Key)); int room = 8 - n; float edge = near.Count > room ? Mathf.Sqrt(near[room].Key) : 60; for (int i = 0; i < near.Count && n < 8; i++) { float k = 1 - S(.80f, 1, Mathf.Sqrt(near[i].Key) / edge); var q = near[i].Value; P[n] = new Vector4(q.x, q.y, q.z, 9.5f); C[n++] = new Color(1.15f, .74f, .36f) * (Night * k); } return n;
        }
        static readonly List<KeyValuePair<float, Vector3>> near = new List<KeyValuePair<float, Vector3>>(); static readonly Color[] Glows = { Color.black, new Color(1, .70f, .36f), new Color(1.1f, .80f, .42f), new Color(1, .56f, .66f), new Color(.46f, .74f, 1.1f), new Color(1.05f, 1, .82f) };
        static float F(string s) { return float.Parse(s, System.Globalization.CultureInfo.InvariantCulture); }
        // ---- sounds that go on ----
        static AudioSource Loop(string n)
        {
            var g = new GameObject(n); g.transform.SetParent(Game.I.transform, false); var s = g.AddComponent<AudioSource>(); const int R = 32000, N = R * 5; var d = new float[N + R]; var r = new System.Random(n.Length); float a = 0, b = 0, c = 0; bool rain = n == "Rain";
            for (int i = 0; i < d.Length; i++) { float x = (float)r.NextDouble() * 2 - 1; if (rain) { a += (x - a) * .42f; b += (x - b) * .05f; c = c * .985f + (r.NextDouble() < .0035 ? ((float)r.NextDouble() - .5f) * 1.6f : 0); d[i] = (a - b) * .34f + c * (float)(r.NextDouble() - .3) * .5f; } else { float t = i / (float)R, f = .010f + .008f * Mathf.Sin(t * 1.2566f) + .005f * Mathf.Sin(t * 3.77f); a += (x - a) * f; b += (a - b) * f; d[i] = b * 9 * (.75f + .25f * Mathf.Sin(t * 2.513f)); } }
            var o = new float[N]; for (int i = 0; i < N; i++) o[i] = i < R ? Mathf.Lerp(d[N + i], d[i], i / (float)R) : d[i]; var k = AudioClip.Create(n, N, 1, R, false); k.SetData(o, 0); s.clip = k; s.loop = true; s.volume = 0; s.Play(); return s;
        }
        /// rain, wind and thunder have a slider of their own in the settings
        static float Loud { get { return Sfx.Volume * Set.Weather / 100 * .7f; } }
        static void Sounds(float dt) { if (In.Robot || !Application.isPlaying) return; if (Rain > .02f && !patter) patter = Loop("Rain"); if (Wind > 1.2f && !blow) blow = Loop("Wind"); float room = Roof ? .35f : 1; if (patter) patter.volume = Mathf.MoveTowards(patter.volume, Mathf.Clamp01(Rain * .11f) * room * Loud, dt); if (blow) blow.volume = Mathf.MoveTowards(blow.volume, Mathf.Clamp01((Wind - 1) * .30f) * (.5f + .7f * Breeze.At(Vector3.zero)) * room * Loud, dt); }
        public static string Say { get { int h = (int)Hour, m = (int)(Hour % 1 * 60) / 5 * 5; return h.ToString("00") + ":" + m.ToString("00"); } }
    }
}
