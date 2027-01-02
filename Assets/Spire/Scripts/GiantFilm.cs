// The moment a giant fish is pulled out of the water (Owen, 1 January: "have the cinematic when you pull it from fishing and make sure it doesnt jump through the bridge"): the angler leans into the rod, then the giant leaps out, with its name.
// Called by Giants when it is landed and when it comes up to fight. The leap is laid where there is open water all along it: no jetty, no bridge, no bank (Clear). Holding Space skips it, as in every scene. By Jerry Jr
using System;
using UnityEngine;

namespace SpireTest
{
    public class GiantFilm : MonoBehaviour
    {
        public const float First = 2.1f, Second = 3.9f; /// so long it takes
        public const float Long = First + Second + .3f;
        // ---- for Dalton and his Claude: the hero still stands there as if nothing had happened. Owen (1 January): "your character needs to react more about it" ----
        // What is missing: a pose for the pull (weight back, heels in, the rod bent, arms shaking), a jerk when the fish lets go of the water, and a reaction after it (a step back, arms up, a cheer, or shock at a very big one).
        // What can be read for it, from anywhere: Now says which moment it is and Since how long it has lasted, in seconds; Fish is where the giant is, for the head and the eyes to follow. Cm is how long it is, for a bigger reaction to a bigger fish.
        // The hero's pose while fishing comes from Angler.Body (Acts.cs), which still runs during the scene after a landing; when the giant comes up to fight the rod is already put away.
        public enum Moment { None, Pull, Leap, After } /* Pull: the first shot, he is seen from the front. Leap: the giant is in the air. After: it is back in the water, until the scene ends */
        public static Moment Now { get { if (!on || !Cine.Is("giant")) return Moment.None; if (Cine.ShotNo == 0) return Moment.Pull; return Cine.Into < From ? Moment.Pull : Cine.Into < From + For ? Moment.Leap : Moment.After; } }
        public static float Since { get { switch (Now) { case Moment.Pull: return Cine.ShotNo == 0 ? Cine.Into : First + Cine.Into; case Moment.Leap: return Cine.Into - From; case Moment.After: return Cine.Into - From - For; } return 0; } }
        public static Vector3 Fish { get { return fish != null ? fish.Pos : spot; } } public static int Cm { get; private set; }
        const float From = .55f, For = 1.75f;
        static GiantFilm I; static GiantBody fish; static Vector3 spot, side, leap; static int kind, splash; static bool on;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void Zero() { I = null; fish = null; on = false; }
        /// true: the scene runs
        public static bool Show(int kind_, int cm, string name, string under, Vector3 at)
        {
            var P = Fight.P; if (P == null || Cine.On || In.Robot && !GateNight.Test || Application.isBatchMode) return false; if (!I) { var g = new GameObject("Giant film"); DontDestroyOnLoad(g); I = g.AddComponent<GiantFilm>(); }
            try
            {
                kind = kind_; Cm = cm; if (fish != null) fish.Destroy(); fish = new GiantBody(kind, Mathf.RoundToInt(cm * (kind == 1 ? 1.8f : 1.25f))); /* a little larger than it is, so that one sees it out there; the eel is thin */ Vector3 along; at = Clear(at, P.pos, fish.Long, out along); spot = at; var to = at - P.pos; to.y = 0; float D = Mathf.Max(1, to.magnitude); to /= D; side = new Vector3(to.z, 0, -to.x); leap = along; splash = 0; fish.Place(at + Vector3.down * (fish.High * 2 + 1), 0, 0, 0); float big = Mathf.Clamp(fish.Long, 2, 7);
                var p = P.pos; Vector3 a = p + to * 1.9f + side * 1.5f + Vector3.up * 1.15f, b = p + to * 2.5f + side * 1.1f + Vector3.up * 1.0f, c = p - to * 1.6f - side * 1.7f + Vector3.up * 1.9f, d = p - to * .6f - side * 1.9f + Vector3.up * 1.7f; a.y = Mathf.Max(a.y, at.y + .5f); b.y = Mathf.Max(b.y, at.y + .5f);
                Cine.Film("giant", "lord", name, under, First, a, b, p + Vector3.up * 1.15f, p + Vector3.up * 1.2f, "", Second, c, d, at + Vector3.up * (.5f + big * .12f), at + Vector3.up * (.9f + big * .16f), "", true); on = Cine.Is("giant"); if (!on) End(); return on;
            }
            catch (Exception e) { Debug.LogException(e); End(); return false; }
        }
        // where it can leap: a strip of open water as long as the leap and as wide as the fish, as near as possible to where the line goes in
        static float Flat_(Vector3 v) { v.y = 0; return v.magnitude; }
        static bool Open(float x, float z, float y) { return Isle.I.Floor(x, z) < y - .12f; }
        static Vector3 Clear(Vector3 at, Vector3 me, float L, out Vector3 along)
        {
            var to = at - me; to.y = 0; float D = Mathf.Max(2, to.magnitude), a0 = Mathf.Atan2(to.x, to.z), best = 1e9f; along = new Vector3(Mathf.Cos(a0), 0, -Mathf.Sin(a0)); var o = at; if (!Isle.I) return at; float half = L * .62f + 4, wide = L * .22f + 4; /* four metres of water round it: "Dont have it be so close to the doc" (Owen) */ var right = along; D = Mathf.Max(D, 11 + L * .5f);
            for (int r = 0; r < 10; r++) for (int s = -6; s <= 6; s++)
                {
                    float d = D + r * 1.5f, a = a0 + s * .17f; if (d < 4.5f) continue; var c = me + new Vector3(Mathf.Sin(a), 0, Mathf.Cos(a)) * d; c.y = at.y; int hid = 0; { var f_ = new Vector3(Mathf.Sin(a), 0, Mathf.Cos(a)); var s_ = new Vector3(f_.z, 0, -f_.x); var eye = me - f_ * 1.6f - s_ * 1.7f; foreach (float e in new[] { -L * .45f, 0, L * .45f }) { var go = c + s_ * e - eye; float far = Flat_(go); go /= far; for (float u = 2.6f; u < far; u += .9f) { var p = eye + go * u; p.y = Isle.I.Floor(p.x, p.z); var q = p; Game.I.Keep(ref q); if (Flat_(q - p) > .25f) { hid += 2; break; } } } } /* a lighthouse or a house between the eye and the fish */
                    for (int k = 0; k < 8; k++)
                    {
                        float w = a + Mathf.PI / 2 + k * Mathf.PI / 8; var v = new Vector3(Mathf.Sin(w), 0, Mathf.Cos(w)); var q = new Vector3(v.z, 0, -v.x); int bad = 0; for (float i = -half; i <= half + .01f; i += half / 6) for (int j = -1; j < 2; j++) { var p = c + v * i + q * (j * wide); if (!Open(p.x, p.z, at.y)) bad++; } /* nor anything between it and him that hides it */
                        float cost = (bad + hid) * 40 + Mathf.Abs(d - D) + Mathf.Abs(s) * .8f + (1 - Mathf.Abs(Vector3.Dot(v, new Vector3(Mathf.Cos(a), 0, -Mathf.Sin(a))))) * 26; /* seen from the side, not from the front */ if (cost < best) { best = cost; o = c; along = v; }
                    }
                }
            if (Vector3.Dot(along, right) < 0) along = -along; Found = best; return o;
        }
        /// for the test: under 40, the whole strip is open water
        public static float Found;
        static void End() { on = false; if (fish != null) fish.Destroy(); fish = null; }
        void Update()
        {
            if (!on) return; if (!Cine.Is("giant")) { End(); return; } float dt = Time.deltaTime, t = Cine.Into; if (Cine.ShotNo == 0) { if (UnityEngine.Random.value < dt * 9) Fx.Bits(spot, 5, new Color(.8f, .95f, 1), 2.4f, 7, .6f, .04f); return; }
            // the leap: out of the water, over, and back in
            float u = (t - From) / For; if (u < 0) return; if (splash == 0) { splash = 1; Splash(1.2f); Sfx.Play("splash", .9f, .6f, spot); } if (u > 1) { if (splash == 1) { splash = 2; Splash(1.7f); Sfx.Play("splash", 1, .5f, spot); Sfx.Play("boom", .35f, .6f); if (fish != null) fish.Place(spot + Vector3.down * 9, 0, 0, 0); } return; }
            if (fish == null || fish.Gone) return; float h = Mathf.Sin(u * Mathf.PI), L = fish.Long; var mid = spot + leap * (u - .5f) * (L * 1.1f + 1) + Vector3.up * (h * (L * .42f + .9f) - fish.High * .7f * (1 - h)); fish.Place(mid, Mathf.Atan2(leap.x, leap.z), Mathf.Lerp(-58, 62, u), 16 * Mathf.Sin(u * 5)); Fx.Light(mid + Vector3.up * 1.5f - side * .5f, 9 + L, new Color(.80f, .92f, 1), .12f, 1.2f); for (int i = 0; i < 2; i++) if (UnityEngine.Random.value < dt * 50) Fx.Bits(mid + UnityEngine.Random.insideUnitSphere * L * .35f, 2, new Color(.85f, .97f, 1), 1.2f, 8, .7f, .04f);
        }
        static void Splash(float k) { Fx.Bits(spot + Vector3.up * .1f, 70, new Color(.86f, .97f, 1), 6.5f * k, 9, 1, .06f); Fx.Burst(spot, 24, new Color(.7f, .92f, 1), 5 * k, 7, .8f, .08f); for (int i = 0; i < 3; i++) { int j = i; Fx.Add(1.1f + .3f * i, v => Fx.Ring(spot + Vector3.up * .05f, (1.2f + j + 5 * v) * k, (1.2f + j + 5 * v) * k + .12f, new Color(.8f, .97f, 1), .06f * (1 - v), .6f * (1 - v))); } Fight.Shake(.4f * k); }

#if UNITY_EDITOR
        // ---- pictures of it at two waters: menu Spire > Try a big fish ----
        const string Flag = "Temp/spire-fish", Dir = "Self-test/fish";
        [UnityEditor.MenuItem("Spire/Try a big fish", priority = 37)] static void Run_() { if (Application.isPlaying) return; System.IO.File.WriteAllText(Flag, ""); UnityEditor.EditorApplication.ExecuteMenuItem("Spire/Open the test"); UnityEditor.EditorApplication.isPlaying = true; }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)] static void Boot() { if (!System.IO.File.Exists(Flag) || !Game.I) return; var g = new GameObject("Giant film"); DontDestroyOnLoad(g); I = g.AddComponent<GiantFilm>(); I.StartCoroutine(I.Try()); }
        static float Flat(Vector3 v) { v.y = 0; return v.magnitude; }
        System.Collections.IEnumerator Try()
        {
            System.IO.File.Delete(Flag); System.IO.Directory.CreateDirectory(Dir); System.IO.File.WriteAllText(Dir + "/report.txt", ""); Action<string> log = s => System.IO.File.AppendAllText(Dir + "/report.txt", s + "\n"); int errors = 0; Application.LogCallback hear = (s, k, t) => { if (t == LogType.Exception || t == LogType.Error) { errors++; if (errors < 9) log("ERROR " + s + "\n" + k); } }; Application.logMessageReceived += hear; Application.runInBackground = true; In.Robot = true; var G = Game.I; while (Game.Building) yield return null; G.Choose(0, true); G.ToCity(true); for (int i = 0; i < 60; i++) yield return null; Menus.Force = true; GateNight.Test = true;
            // the leap beside the jetty, twice, then a whole catch there: hooked, pulled in time, landed. And the small waters hold none
            foreach (var s_ in new[] { "Clover pond", "Heron pond", "Fern brook", "The Broadmere" }) log(s_ + ": giant " + GiantRules.Pick(s_, .5)); G.hero.pos = new Vector3(251, 0, -1274); G.Keep(ref G.hero.pos); for (int k = 0; k < 120; k++) yield return null;
            for (int i = 0; i < 3; i++)
            {
                string water = ""; Vector3 w = Vector3.zero; float near = 1e9f; foreach (var l in Angler.Waters()) { if (!l.StartsWith("The Broadmere")) continue; var v = l.Split(' '); var p = new Vector3(float.Parse(v[v.Length - 2], System.Globalization.CultureInfo.InvariantCulture), -1.57f, float.Parse(v[v.Length - 1], System.Globalization.CultureInfo.InvariantCulture)); float d = Flat(p - new Vector3(251, 0, -1274)); if (d < near) { near = d; w = p; water = "The Broadmere"; } }
                { Vector3 stand = G.hero.pos; float bd = 1e9f; for (float r = 3; r < 9; r += .5f) for (int k = 0; k < 40; k++) { var q = w + Quaternion.Euler(0, k * 9, 0) * Vector3.forward * r; G.Keep(ref q); if (Isle.I.Floor(q.x, q.z) < -.9f) continue; float d = Mathf.Abs(Flat(q - w) - 6.5f); if (Flat(q - w) < 8.8f && d < bd) { bd = d; stand = q; } } G.hero.pos = stand; G.hero.a = Mathf.Atan2(w.x - stand.x, w.z - stand.z); Cam.Yaw = G.hero.a; } for (int k = 0; k < 60; k++) yield return null; log("water " + w + ", he stands at " + G.hero.pos);
                float t0 = Time.unscaledTime; if (i < 2) { bool ok = Show(i == 0 ? 2 : 0, 470, i == 0 ? "The Mere-Bell" : "Dame Sallow", "You pulled it out. 470 cm", w); log(water + ": scene " + ok + ", at " + w + ", leaps at " + spot + " along " + leap + ", in the way " + (int)(Found / 40)); }
                else
                {
                    Bag.Put("worm", 20, true); for (int k = 0; k < 300 && (Wild.Here == null || Wild.Here.say != "Fish here"); k++) yield return null; log("wild " + Wild.On + ", here: " + (Wild.Here != null ? Wild.Here.say : "nothing") + ", " + water); if (Wild.Here != null) Wild.Here.go(); for (int k = 0; k < 80; k++) yield return null; Giants.NextStep = 0; Giants.NextBoss = 0; Giants.Stand = true; Giants.Bot = true; Angler.Force("reedcarp"); yield return null; In.RDown[(int)Act.Use] = true; yield return null; In.RDown[(int)Act.Use] = false; yield return null; log("on the line: " + Giants.Mine + ", fishing " + Angler.On); while (Giants.Mine && Time.unscaledTime - t0 < 70) yield return null; yield return null; log("over after " + (Time.unscaledTime - t0).ToString("0") + " s, scene " + Cine.Is("giant") + ", in the way " + (int)(Found / 40));
                }
                int sh = -1, n = 0; while (Cine.On) { if (Cine.ShotNo != sh) { sh = Cine.ShotNo; n = 0; } float[] when = { 1, 1.45f, 2.9f }; if (n < 3 && Cine.Into > when[n]) { n++; yield return new WaitForEndOfFrame(); var s = ScreenCapture.CaptureScreenshotAsTexture(1); System.IO.File.WriteAllBytes(Dir + "/f" + i + "-" + sh + "-" + n + ".jpg", s.EncodeToJPG(86)); Destroy(s); } yield return null; } for (int k = 0; k < 100; k++) yield return null; yield return new WaitForEndOfFrame(); { var s = ScreenCapture.CaptureScreenshotAsTexture(1); System.IO.File.WriteAllBytes(Dir + "/f" + i + "-after.jpg", s.EncodeToJPG(86)); Destroy(s); } yield return null;
            }
            Giants.Bot = Giants.Stand = false;
            log("errors " + errors + "\nfinished"); Application.logMessageReceived -= hear; GateNight.Test = false; Menus.Force = false; In.Robot = false; UnityEditor.EditorApplication.isPlaying = false;
        }
#endif
    }
}
