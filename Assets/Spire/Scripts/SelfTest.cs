// A robot that plays the test by itself in the editor: menu Spire > Run the self-test. It writes a report and pictures to the folder "Self-test" beside Assets. It never touches saved progress.
#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;

namespace SpireTest
{
    public class SelfTest : MonoBehaviour
    {
        public const string Flag = "Temp/spire-selftest"; const string Dir = "Self-test"; static int errors; static readonly List<string> seen = new List<string>(); int frame;
        static bool film, moves, lords;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Begin() { if (!File.Exists(Flag) || Game.I == null) return; var how = File.ReadAllText(Flag); moves = how == "moves"; lords = how.StartsWith("lords"); film = how == "film" || moves; File.Delete(Flag); new GameObject("Self-test").AddComponent<SelfTest>(); }

        static void Say(string s) { File.AppendAllText(Dir + "/report.txt", s + "\n"); }
        static void Heard(string s, string stack, LogType t) { if (t == LogType.Log || t == LogType.Warning) return; errors++; if (seen.Count < 40 && !seen.Contains(s)) { seen.Add(s); Say("ERROR " + s + "\n" + stack); } }
        static string want;
        static void Shot(string n) { if (film) { want = n; return; } ScreenCapture.CaptureScreenshot(Dir + "/" + n + ".png"); }
        static void Up() { for (int i = 0; i < 26; i++) In.RHeld[i] = In.RDown[i] = false; In.RFire = In.RFireDown = In.RAim = false; In.RLook = Vector2.zero; }

        IEnumerator Start()
        {
            Directory.CreateDirectory(Dir); File.WriteAllText(Dir + "/report.txt", ""); errors = 0; seen.Clear(); Application.logMessageReceived += Heard; Application.runInBackground = true; QualitySettings.vSyncCount = 0; In.Robot = true; Up(); var G = Game.I;
            Say("Unity " + Application.unityVersion + ", " + SystemInfo.graphicsDeviceName + ", " + Screen.width + " x " + Screen.height);
            if (lords) { yield return LordPictures(); Say("Finished. Errors: " + errors); Application.logMessageReceived -= Heard; UnityEditor.EditorApplication.isPlaying = false; yield break; }
            if (film) { if (moves) yield return Moves(); else yield return Film(); Say("Finished. Errors: " + errors); Application.logMessageReceived -= Heard; UnityEditor.EditorApplication.isPlaying = false; yield break; }
            for (int c = 0; c < DB.Classes.Length; c++) for (int s = 0; s < 2; s++) { G.Choose(c, s == 1); yield return Wait(12); Shot("class_" + (c + 1).ToString("00") + "_" + DB.Classes[c].id + (s == 1 ? "_f" : "_m")); yield return Wait(3); }
            G.Choose(0, false); G.ToCity(true); yield return Wait(60); Shot("city_1"); yield return Speed("city, turning round", 6, () => { Cam.Yaw += Time.deltaTime; });
            yield return Speed("city, running", 8, () => { Up(); if (frame++ % 200 == 0) Cam.Yaw = UnityEngine.Random.value * 6.28f; In.RHeld[(int)Act.Fwd] = In.RHeld[(int)Act.Sprint] = true; }); Up();
            G.hero.pos = new Vector3(8.6f, 0, -17f); Cam.Yaw = 2.88f; yield return Wait(60); Shot("city_2_gate"); Hud.Show(Panel.Levels); yield return Wait(5); Shot("panel_levels"); yield return Wait(3); Hud.Show(Panel.Talents); yield return Wait(5); Shot("panel_talents"); yield return Wait(3); foreach (var pg in new[] { "Hero", "Move", "World", "Test" }) { Hud.Show(Panel.Test); Dev.Page = pg; yield return Wait(5); Shot("dev_" + pg); yield return Wait(3); }
            foreach (int run in Again())
            {
                int c = run % 12, fl = run % 10 + 1; G.Choose(c, run % 2 == 1); Game.God = true; G.Enter(fl); var P = G.hero; P.level = 30; for (int i = 0; i < P.c.skills.Length; i++) { P.own[i] = 7; int s = Array.IndexOf(P.slots, -1); if (Array.IndexOf(P.slots, i) < 0 && s >= 0) P.slots[s] = i; }
                string who = P.c.id + ", level " + fl; float t0 = Fight.T, r0 = Time.realtimeSinceStartup; int n = 0, before = errors; bool wave = false, boss = false; int bossN = 0;
                if (run == 3) yield return Speed("fight, " + who, 8, Think);
                Time.captureDeltaTime = 1 / 30f;
                while (!Fight.Won && n < 30 * 400) { Think(); if (run < 10 && !wave && n > 150) { wave = true; Shot("fight_" + fl.ToString("00")); } if (run < 10 && !boss && Fight.Boss != null && ++bossN > 130) { boss = true; Shot("boss_" + fl.ToString("00")); } n++; yield return null; }
                Time.captureDeltaTime = 0; Up(); Say((Fight.Won ? "ok      " : "STUCK   ") + who + ", " + (Fight.T - t0).ToString("0") + " s of play, " + (n / Mathf.Max(.01f, Time.realtimeSinceStartup - r0)).ToString("0") + " pictures a second" + (errors > before ? ", errors " + (errors - before) : "") + (Fight.Won ? "" : ", left: " + string.Join(", ", Fight.Foes.Where(e => e.Alive).Select(e => e.type + (e.clone ? " copy" : "") + " " + e.hp.ToString("0") + " of " + e.max.ToString("0") + " at " + e.pos.x.ToString("0.0") + " " + e.pos.y.ToString("0.0") + " " + e.pos.z.ToString("0.0") + " " + e.st)) + "; hero " + P.pos.x.ToString("0.0") + " " + P.height.ToString("0.0") + " " + P.pos.z.ToString("0.0") + " energy " + P.energy.ToString("0"))); yield return Wait(2);
            }
            Say("Finished. Errors: " + errors); Application.logMessageReceived -= Heard; UnityEditor.EditorApplication.isPlaying = false;
        }
        // every lord in his own hall: coming down, standing, striking, stunned, falling
        IEnumerator LordPictures()
        {
            var G = Game.I; G.Choose(0, true); Game.God = true; Time.captureDeltaTime = 1 / 30f; Game.NoHud = true;
            // first the three common ones of every floor, side by side
            for (int fl = 1; fl <= 10; fl++)
            {
                G.Enter(fl); yield return Wait(20); var P = G.hero; var F = new List<Foe>(); Fight.StartWave(1); yield return Wait(3); foreach (var f in Fight.Foes) f.rig.Destroy(); Fight.Foes.Clear(); foreach (var q in new[] { "grunt", "skirm", "caster" }) { var f = new Foe(q, new Vector3((F.Count - 1) * 1.7f, 0, 0), fl) { passive = true }; F.Add(f); Fight.Foes.Add(f); }
                Action hold = () => { P.pos = new Vector3(0, 0, -4.2f); P.rig.Show(false); Cam.Yaw = 0; for (int i = 0; i < 3; i++) if (F[i].passive) { F[i].pos = new Vector3((i - 1) * 1.7f, 0, 0); F[i].trickIn = 99; } };
                for (int i = 0; i < 110; i++) { hold(); if (i == 95) Shot("foes_" + fl.ToString("00") + "_a"); yield return null; } foreach (var f in F) f.passive = false; for (int i = 0; i < 130; i++) { P.pos = new Vector3(0, 0, -4.2f); P.rig.Show(false); if (i % 26 == 25) Shot("foes_" + fl.ToString("00") + "_f" + i / 26); yield return null; }
                Say("level " + fl + " foes " + string.Join(" ", F.Select(f => f.rig.beast != null ? "new" : "OLD"))); P.rig.Show(true);
            }
            for (int fl = 1; fl <= 10; fl++)
            {
                G.Enter(fl); yield return Wait(20); Fight.StartWave(4); for (int i = 0; i < 200 && Fight.Boss == null; i++) yield return null; var B = Fight.Boss; if (B == null) { Say("no lord on level " + fl); continue; }
                string n = "lord_" + fl.ToString("00") + "_"; var P = G.hero; int k = 0;
                Action hold = () => { P.pos = new Vector3(0, 0, -7.5f); P.rig.Show(false); B.trickIn = 99; Cam.Yaw = Mathf.Atan2(B.pos.x - P.pos.x, B.pos.z - P.pos.z) + .12f; };
                B.passive = true; for (int i = 0; i < 130; i++) { hold(); if (i == 40) Shot(n + k++); yield return null; } for (int i = 0; i < 60; i++) { hold(); B.pos = new Vector3(0, 0, -1.5f); if (i == 20 || i == 50) Shot(n + k++); yield return null; }
                B.passive = false; for (int i = 0; i < 200 && B.Alive; i++) { hold(); if (i % 22 == 21) Shot(n + k++); yield return null; }
                if (B.Alive) { B.Break(); for (int i = 0; i < 50; i++) { hold(); if (i == 40) Shot(n + "stun"); yield return null; } }
                P.rig.Show(true); Say("level " + fl + " " + (B.rig.beast != null ? "sculpted" : "OLD BODY"));
            }
            Time.captureDeltaTime = 0; Game.NoHud = false;
        }
        // ---- the film: pictures one after the other in a single file, 30 a second, for a video ----
        FileStream reel; Texture2D small; RenderTexture mid;
        IEnumerator Roll(int n, Action<int> each) { for (int i = 0; i < n; i++) { each(i); yield return new WaitForEndOfFrame(); var t = ScreenCapture.CaptureScreenshotAsTexture(); if (mid == null) { mid = new RenderTexture(1440, 720, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.Linear); small = new Texture2D(1440, 720, TextureFormat.RGB24, false); } float asp = t.width / (float)t.height, w = Mathf.Min(1, 2f / asp), h = Mathf.Min(1, asp / (2f)); t.filterMode = FilterMode.Bilinear; Graphics.Blit(t, mid, new Vector2(w, h), new Vector2((1 - w) / 2, (1 - h) / 2)); var old = RenderTexture.active; RenderTexture.active = mid; small.ReadPixels(new Rect(0, 0, 1440, 720), 0, 0); RenderTexture.active = old; var b = small.EncodeToJPG(92); reel.Write(b, 0, b.Length); if (want != null) { File.WriteAllBytes(Dir + "/" + want + ".jpg", t.EncodeToJPG(93)); want = null; } Destroy(t); yield return null; } }
        IEnumerator Film()
        {
            var G = Game.I; reel = File.Create(Dir + "/film.mjpeg"); Time.captureDeltaTime = 1 / 30f;
            // the creator: every tab, with a body, a face and hair that change
            int cb = Array.FindIndex(DB.Classes, c => c.id == "blade"), cw = Array.FindIndex(DB.Classes, c => c.id == "wizard"); for (int k = 0; k < 24; k++) { G.Choose(k / 2, k % 2 == 0); Hud.Tab = 0; Hud.Turn = -.9f; yield return Wait(3); int kk = k; yield return Roll(26, i => { Hud.Turn = -.9f + i * .07f; if (i == 13) Shot("hero_" + (kk + 1).ToString("00")); }); } G.Choose(cb, true); var id = DB.Classes[cb].id; Hud.Tab = 0; yield return Roll(70, i => Hud.Turn = Mathf.Sin(i * .05f) * .7f); Shot("creator_1_class"); yield return Wait(3);
            Hud.Tab = 1; var look = Looks.Of(id, true); yield return Roll(120, i => { Hud.Turn = i * .05f; float a = i / 120f * Mathf.PI * 2; look.muscle = Mathf.Max(0, Mathf.Sin(a)); look.fat = -Mathf.Sin(a) * .8f; look.height = Mathf.Sin(a * .5f) * .8f; if (i % 5 == 0) G.Redress(); if (i == 30) Shot("creator_2_strong"); if (i == 90) Shot("creator_2_soft"); }); look.muscle = look.fat = look.height = 0; Hud.Turn = 0; G.Redress();
            Hud.Tab = 2; yield return Roll(80, i => { Hud.Turn = Mathf.Sin(i * .06f) * .5f; if (i % 20 == 0) { look.eyes = i / 20 % 4; look.brows = (i / 20 + 1) % 4; G.Redress(); } if (i % 20 == 12) Shot("creator_3_face" + i / 20); });
            Hud.Tab = 3; yield return Roll(180, i => { Hud.Turn = -.5f + i % 20 * .05f; if (i % 20 == 0) { look.style = i / 20 % 9; G.Redress(); } if (i % 20 == 12) Shot("creator_4_hair" + i / 20); });
            Hud.Tab = 4; yield return Roll(60, i => { Hud.Turn = Mathf.Sin(i * .06f) * .5f; if (i % 20 == 0) { look.hair = Looks.Hex(Looks.Hairs[(i / 20 * 3 + 1) % Looks.Hairs.Length]); look.tip = Looks.Hex(Looks.Hairs[(i / 20 * 2 + 4) % Looks.Hairs.Length]); look.fade = true; G.Redress(); } if (i == 50) Shot("creator_5_colour"); }); Hud.Tab = 0; Hud.Turn = 0;
            G.ToCity(true); yield return Wait(30); int f0 = 0; yield return Roll(150, i => { Up(); Cam.Yaw = Mathf.Sin(i * .02f) * .35f; In.RHeld[(int)Act.Fwd] = In.RHeld[(int)Act.Sprint] = true; if (i == 60 || i == 110) In.RDown[(int)Act.Jump] = true; if (i == 90) Shot("city_run"); }); Up(); G.hero.pos = new Vector3(0, 0, 16); Cam.Yaw = 0; yield return Wait(20); yield return Roll(75, i => { Up(); Cam.Yaw = 0; Cam.Pitch = .02f; In.RHeld[(int)Act.Back] = true; if (i > 20) In.RHeld[(int)Act.Sprint] = true; if (i == 45) In.RDown[(int)Act.Jump] = true; if (i == 40) Shot("run_front"); }); Up();
            int[] cls = { cb, cw, 0, 9, 2, 6, 3, 4, 5, 8 };
            for (int fl = 1; fl <= 10; fl++)
            {
                G.Choose(cls[fl - 1], fl % 2 == 1); Game.God = true; G.Enter(fl); var P = G.hero; P.level = 30; for (int i = 0; i < P.c.skills.Length; i++) { P.own[i] = 7; int s = Array.IndexOf(P.slots, -1); if (Array.IndexOf(P.slots, i) < 0 && s >= 0) P.slots[s] = i; }
                for (int i = 0; i < 100; i++) { Think(); yield return null; } int k = fl; yield return Roll(75, i => { Think(); if (i % 25 == 10) Shot("spire_" + k.ToString("00") + "_" + (i / 25)); });
                if (fl == 1 || fl == 6) { for (int i = 0; i < 9000 && Fight.Boss == null && !Fight.Won; i++) { Think(); yield return null; } for (int i = 0; i < 60; i++) { Think(); yield return null; } yield return Roll(75, i => { Think(); if (i == 30) Shot("spire_" + k.ToString("00") + "_boss"); }); }
            }
            Up(); f0 = (int)reel.Length; reel.Close(); reel = null; Time.captureDeltaTime = 0; Say("Film: " + f0 / 1000000 + " MB");
        }
        // one class from the side through everything it can do, and how its feet stand on the floor
        IEnumerator Moves()
        {
            var G = Game.I; reel = File.Create(Dir + "/moves.mjpeg"); Time.captureDeltaTime = 1 / 30f; int c = Array.FindIndex(DB.Classes, q => q.id == "dance");
            for (int s = 0; s < 3; s++)
            {
                bool fem = s != 1; G.classI = c; G.female = fem; var look = Looks.Of("dance", fem); var was = look.Copy(); if (s == 2) { look.fat = .8f; look.hips = .6f; look.thighs = .6f; Looks.Put("dance", fem, look, false); }
                G.Enter(0); Game.God = true; var P = G.hero; P.level = 30; for (int i = 0; i < P.c.skills.Length; i++) { P.own[i] = 7; int z = Array.IndexOf(P.slots, -1); if (Array.IndexOf(P.slots, i) < 0 && z >= 0) P.slots[z] = i; } string who = s == 0 ? "woman" : s == 1 ? "man" : "wide woman"; float turn = 1.35f; Vector3 eye = P.pos;
                Cam.Watch = C => { eye = Vector3.Lerp(eye, P.pos, .35f); var t = eye + new Vector3(0, 1.0f, 0); C.fieldOfView = 36; C.transform.position = t + new Vector3(Mathf.Sin(turn), .16f, Mathf.Cos(turn)) * 4.6f; C.transform.LookAt(t); };
                float lo = 9, hi = -9; int slips = 0, seen = 0; Action feet = () => { if (P.height > 0 || P.Striking || P.Dashing) return; Matrix4x4 m; var q = P.rig.Shot(out m); if (q == null) return; float y = 9; foreach (var v in q.vertices) y = Mathf.Min(y, m.MultiplyPoint3x4(v).y); Destroy(q); seen++; if (P.speed < .3f) { lo = Mathf.Min(lo, y); hi = Mathf.Max(hi, y); } if (y < -.03f) slips++; };
                Up(); yield return Wait(30); yield return Roll(40, i => { feet(); if (i == 20) Shot("m" + s + "_stand"); });
                yield return Roll(70, i => { Up(); Cam.Yaw = 0; turn = 1.35f + i * .012f; In.RHeld[(int)Act.Fwd] = true; if (i > 35) In.RHeld[(int)Act.Sprint] = true; if (i == 25) Shot("m" + s + "_run"); if (i == 60) Shot("m" + s + "_sprint"); feet(); });
                yield return Roll(55, i => { Up(); Cam.Yaw = Mathf.PI; turn = 1.9f; In.RHeld[(int)Act.Fwd] = i < 40; if (i == 10) In.RDown[(int)Act.Jump] = true; if (i == 18) Shot("m" + s + "_jump"); feet(); });
                P.pos = new Vector3(0, 0, -9); P.a = 0; Cam.Yaw = 0; turn = .7f; Up(); yield return Wait(20);
                if (s < 2) { yield return Roll(20, i => { Up(); if (i == 4) { In.RDown[(int)Act.Dodge] = true; } }); P.pos = new Vector3(0, 0, -9); }
                yield return Roll(75, i => { Up(); In.RFire = true; In.RFireDown = i % 9 == 0; if (i % 18 == 8) Shot("m" + s + "_cut" + i / 18); });
                if (s == 0) for (int k = 0; k < 10; k++) { int kk = k; Up(); P.pos = new Vector3(0, 0, -9); P.a = 0; P.energy = 100; for (int i = 0; i < 11; i++) P.ready[i] = 0; yield return Wait(14); yield return Roll(32, i => { Up(); if (i == 1) In.RDown[(int)Act.S1 + kk] = true; if (i == 12) Shot("m0_skill" + kk); }); }
                Say(who + ": standing, the lowest point of the feet lies between " + (lo * 1000).ToString("0") + " and " + (hi * 1000).ToString("0") + " mm; more than 3 cm into the floor in " + slips + " of " + seen + " pictures"); Cam.Watch = null; if (s == 2) Looks.Put("dance", fem, was, false); Up();
            }
            int size = (int)(reel.Length / 1000000); reel.Close(); reel = null; Time.captureDeltaTime = 0; Say("Film: " + size + " MB");
        }
        static IEnumerator Wait(int n) { for (int i = 0; i < n; i++) yield return null; }
        // real time, no limit on the frame rate
        static IEnumerator Speed(string what, float secs, Action each)
        {
            yield return Wait(20); var l = new List<float>(); float end = Time.realtimeSinceStartup + secs; while (Time.realtimeSinceStartup < end) { each(); yield return null; l.Add(Time.unscaledDeltaTime); }
            l.Sort(); Say("SPEED " + what + ": average " + (l.Count / l.Sum()).ToString("0") + " fps, slowest 1 in 100 " + (1 / l[(int)(l.Count * .99f)]).ToString("0") + " fps, worst picture " + (l[l.Count - 1] * 1000).ToString("0") + " ms");
        }
        // Self-test/again.txt may name single fights to play again, such as "8 8 8"
        static int[] Again() { string f = Dir + "/again.txt"; var o = File.Exists(f) ? File.ReadAllText(f).Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries).Select(int.Parse).ToArray() : new int[0]; return o.Length > 0 ? o : Enumerable.Range(0, 24).ToArray(); }
        void Think()
        {
            Up(); frame++; var P = Game.I.hero; Foe f = null; foreach (var e in Fight.Foes) if (e.Hittable && (f == null || (e.pos - P.pos).sqrMagnitude < (f.pos - P.pos).sqrMagnitude)) f = e; if (f == null || P.down) return;
            var d = f.pos - P.pos; float D = d.magnitude; Cam.Yaw = Mathf.Atan2(d.x, d.z); Cam.Pitch = .18f; bool far = P.c.far > 0; float want = far ? 7 : f.r + 1.6f;
            if (D > want) In.RHeld[(int)Act.Fwd] = true; else if (far && D < 4) In.RHeld[(int)Act.Back] = true; else if (frame % 200 < 100) In.RHeld[(int)Act.Right] = true;
            if (frame % 7 == 0) { int k = UnityEngine.Random.Range(0, 15); if (k < 10 && D < (far ? 14 : 5)) In.RDown[(int)Act.S1 + k] = true; else if (k == 10) In.RDown[(int)Act.ClassMove] = true; else if (k == 11 && D < 3) In.RDown[(int)Act.Launch] = true; else if (k == 12) In.RDown[(int)Act.Jump] = true; else if (k == 13) In.RDown[(int)Act.Dodge] = true; else if (k == 14) In.RDown[(int)Act.Parry] = true; }
            if (P.c.res == "drunk" && P.energy < 55 && frame % 100 < 60) { if (frame % 10 == 0) In.RDown[(int)Act.ClassMove] = true; return; } // as a player would: keep drinking
            if (D < want + 1.2f || far) { In.RFireDown = frame % 9 == 0; In.RFire = true; }
        }
    }
}
#endif
