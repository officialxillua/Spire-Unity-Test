// Lull, the Enchantress's own horse: white, with plaits, beads and a chain of pearls (Resources/SpireBeasts/hl0.bytes, body, tack and gaits in one). By Terry.
// Here is who may ride it, and the light about it: a soft blurred ring over the head, mist round the hooves, a few small lights. All of it is the game's own Fx, about 195 small pieces a frame, made anew each time; no lamp, no particle system, nothing that is left lying about.
// Saved horses are not touched: Lull is never written into the bag. In the editor: the menu Spire > Horse > Enchantress: her own horse. Players: off (Players), later ClassQuests.MountEarned.
using UnityEngine;

namespace SpireTest
{
    public static class SteedSpirit
    {
        const string Who_ = "healer", File = "hl0";
        // players: false until the class mounts are opened. Then put ClassQuests.MountEarned(Who_) in the place of Players below
        const bool Players = false;
        /// how she stands in for a bought horse. Only this one object is Lull
        public static readonly HorseS Lull = new HorseS { coat = 0, cloth = 0, n = "Lull" };
#if UNITY_EDITOR
        static int now = -1; static bool On { get { if (now < 0) now = PlayerPrefs.GetInt("spire.dev.lull", 1); return now == 1; } }
        const string M = "Spire/Horse/Enchantress: her own horse";
        [UnityEditor.MenuItem(M, priority = 170)] static void Turn() { now = On ? 0 : 1; PlayerPrefs.SetInt("spire.dev.lull", now); PlayerPrefs.Save(); if (Application.isPlaying) { Steed.Drop(); Debug.Log("Lull, the Enchantress's horse: " + (On ? "on. Play the Enchantress and call it with the horse key" : "off, she calls a bought horse")); } }
        [UnityEditor.MenuItem(M, true)] static bool Tick_() { UnityEditor.Menu.SetChecked(M, On); return true; }
#else
        static bool On { get { return Players; } }
#endif
        /// the horse of this hero's class, or null: then it is a bought one, as always
        public static HorseS Mine { get { var h = Game.I ? Game.I.hero : null; return On && h != null && h.c.id == Who_ && Quad.There(File) ? Lull : null; } }
        /// her body, if it is she who is called; null for every other horse
        public static Quad Make(HorseS s) { return ReferenceEquals(s, Lull) ? new Quad(File, null, File) : null; }

        // ---- the light ----
        const int N = 9, Round = 40, Motes = 7; const float Near = 20, Far = 34;
        static readonly Color Pale = new Color(.80f, .92f, 1), Blue = new Color(.52f, .76f, 1);
        // where they sit on the horse at rest, in its own measure; the bones that carry them
        static readonly Vector3 Crown = new Vector3(0, 1.70f, .70f); static readonly int[] Foot = { 14, 18, 22, 26 }; static readonly Vector3[] Hoof = { new Vector3(-.105f, .075f, .275f), new Vector3(.105f, .075f, .275f), new Vector3(-.113f, .075f, -.475f), new Vector3(.113f, .075f, -.475f) };
        static readonly Vector3[] way = new Vector3[4 * N]; static readonly float[] wait = new float[4]; static readonly Transform[] bone = new Transform[5]; static Quad of; static Vector3 ring, mid; static float T, come, go;
        /// once in every picture, after the horse has moved. y: how high it is in the air
        public static void Draw(Quad q, HorseS s, float speed, float y, float dt)
        {
            if (!ReferenceEquals(s, Lull) || q == null || !q.root || !q.root.gameObject.activeInHierarchy) return; var cam = Cam.C; if (!cam) return; var at = q.root.position; float d = (cam.transform.position - at).magnitude; if (d > Far) { of = null; return; }
            float size = q.size; if (of != q || !bone[4]) { bone[4] = q.root.Find("bone4"); for (int i = 0; i < 4; i++) bone[i] = q.root.Find("bone" + Foot[i]); if (!bone[4] || !bone[0]) return; of = q; come = 0; ring = Vector3.zero; }
            T += dt; come = Mathf.Min(1, come + dt * .8f); go = Mathf.Lerp(go, Mathf.InverseLerp(.6f, 6, speed), 1 - Mathf.Exp(-3 * dt)); float f = come * (1 - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(Near, Far, d)));
            // the ring: it floats after the head, breathes and turns
            var c = bone[4].TransformPoint(Crown); if (ring == Vector3.zero || (c - ring).magnitude > 2) { ring = c; mid = at + Vector3.up * (1.1f * size); for (int i = 0; i < way.Length; i++) way[i] = bone[i / N].TransformPoint(Hoof[i / N]); }
            ring = c + Vector3.ClampMagnitude((ring - c) * Mathf.Exp(-16 * dt), .06f); var up = (Vector3.up * .45f + bone[4].up * .55f + q.root.right * .20f - q.root.forward * .07f).normalized; /* it sits a little crooked */ var x = Vector3.Cross(up, q.root.forward).normalized; var z = Vector3.Cross(x, up); float breath = Mathf.Sin(T * 1.25f), r = .172f * size * (1 + .035f * breath), al = f * (.80f + .14f * breath);
            // a soft blur, no line (Owen, 29 December): only round glows that run into one another, a wide faint one and a smaller one in it, here a little thicker, there almost gone
            for (int i = 0; i < Round; i++)
            {
                float g = i * Mathf.PI * 2 / Round, h = g + T * .45f, thick = .62f + .38f * Mathf.Sin(h * 2 + Mathf.Sin(h * 3) * .6f); var o = x * Mathf.Sin(g) + z * Mathf.Cos(g); var a = ring + o * r * (1.02f + .035f * Mathf.Sin(h * 3)) + up * (.014f * Mathf.Sin(h * 2 + 1));
                Fx.Dot(a, (.066f + .022f * thick) * size, Blue, al * (.050f + .055f * thick)); Fx.Dot(a, (.044f + .014f * thick) * size, Pale, al * (.034f + .056f * thick));
            }
            Fx.Dot(ring, r * 1.9f, Blue, .09f * al);
            // the mist: every hoof draws a thread after it. Standing, the thread lies round the hoof and turns slowly
            for (int i = 0; i < 4; i++)
            {
                var p = bone[i].TransformPoint(Hoof[i]); int o = i * N; wait[i] += dt; float gone = (p - way[o + 1]).magnitude; if (gone > .15f || wait[i] > .11f) { wait[i] = 0; for (int j = N - 1; j > 0; j--) way[o + j] = way[o + j - 1]; } way[o] = p; Vector3 was = p; float wa = 0, aa = 0;
                for (int j = 0; j < N; j++)
                {
                    float u = j / (N - 1f), e = T * .55f + i * 1.7f + u * 4.4f, still = 1 - go; var m = way[o + j]; m += new Vector3(Mathf.Sin(e), 0, Mathf.Cos(e)) * ((.10f + .07f * u) * size * still); m.x += Mathf.Sin(T * 1.7f + j * .8f + i * 1.9f) * (.015f + .085f * u); m.z += Mathf.Cos(T * 1.3f + j * .7f + i * 2.3f) * (.010f + .035f * u); m.y += (.02f + .13f * u * (.4f + .6f * go) + .025f * Mathf.Sin(T * 2.1f + j * .9f + i)) * size; if (y <= 0) m.y = Mathf.Max(m.y, at.y + .05f);
                    float wide = .004f + .012f * u, a = f * (.34f + .42f * go) * Mathf.Sin(Mathf.PI * Mathf.Min(1, .10f + u * .90f)); Fx.Dot(m, (.045f + .085f * u) * size, Pale, a * .60f, false); if (j > 0) { Fx.Dot((was + m) * .5f, (.040f + .075f * u) * size, Pale, a * .50f, false); Fx.Strip(was, m, wa * 1.6f, wide * 1.6f, Blue, aa * .07f, a * .07f); } was = m; wa = wide; aa = a;
                }
            }
            // small lights that drift about it and are a little late
            var want = at + Vector3.up * (1.05f * size); mid = want + Vector3.ClampMagnitude((mid - want) * Mathf.Exp(-2.4f * dt), 1.1f);
            for (int i = 0; i < Motes; i++) { float e = i * 2.399f + T * (.16f + .035f * (i % 3)), h = Mathf.Sin(T * .5f + i * 1.9f), tw = .55f + .45f * Mathf.Sin(T * (1.1f + .23f * i) + i * 2.6f); var p = mid + new Vector3(Mathf.Sin(e) * (1.05f + .30f * h), -.95f + 1.95f * ((i * .381f) % 1) + .16f * h, Mathf.Cos(e) * (1.45f + .25f * h)); Fx.Dot(p, .115f, Blue, .34f * tw * f); Fx.Dot(p, .034f, Color.white, tw * f); }
        }
    }
}
