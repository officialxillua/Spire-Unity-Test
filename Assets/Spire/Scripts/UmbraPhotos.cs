#if UNITY_EDITOR
// Pictures of how the Warlock moves and casts (Umbra.cs, UmbraInk.cs), for the menu Spire > Pictures of the rooms: "umbramove" (drifting, rising, drawing), "umbrahit" (her row of attacks and its three ends), "umbra:0" to "umbra:2" (the skills of a way), "umbraold" (the same first way without this look).
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace SpireTest
{
    public static partial class WarlockWays { public static void TestLab(bool on) { Lab(on); } /// one of Owen's pets at her side, for a picture
        public static string TestPet(int k) { try { Call(k); return Main != null ? Pets[Main.kind].name : "nobody"; } catch (Exception e) { return e.Message; } } public static string TestState { get { return " lab " + lab + " ties " + ties.Count + " web " + (web != null) + " coins " + coins.Count + " heart " + (heart != null) + " lock " + (Fight.Lock != null && Fight.Lock.Hittable); } } public static string TestPets { get { string s = ""; foreach (var f in fiends) s += (f.uncle ? "Gullet" : Pets[f.kind].name) + " "; return s; } } }
    public static class UmbraPhotos
    {
        const string Dir = "Self-test/rooms/"; static Vector3 eye; static float turn, far, low;
        static void Up_() { for (int i = 0; i < In.RHeld.Length; i++) In.RHeld[i] = In.RDown[i] = false; In.RFire = In.RFireDown = In.RAim = false; }
        static void Hold(Act a) { In.RHeld[(int)a] = true; } static void Tap(Act a) { In.RDown[(int)a] = true; }
        static void Beside() { eye = Fight.P.pos; Cam.Watch = c => { var p = Fight.P.pos + Vector3.up * Fight.P.height; float ey = Mathf.Lerp(eye.y, p.y, .35f); eye = Vector3.Lerp(eye, p, .16f); eye.y = ey; c.fieldOfView = 42; var t = eye + Vector3.up * 1.0f; c.transform.position = t + new Vector3(Mathf.Sin(turn), low, Mathf.Cos(turn)) * far; c.transform.LookAt(t); float g = Wild.Y(c.transform.position.x, c.transform.position.z) + .3f; if (c.transform.position.y < g) c.transform.position += Vector3.up * (g - c.transform.position.y); CrimsonPhotos.Alone_(); }; }
        class Bit { public string n; public int f; public Action<int> a; }
        static List<Bit> Steps(float yaw)
        {
            var L = new List<Bit>(); Action<string, int, Action<int>> add = (n, f, a) => L.Add(new Bit { n = n, f = f, a = a }); var P = Fight.P; Action<float> to = y => Cam.Yaw = yaw + y;
            add("Standing, book at the hip", 90, i => { P.peace = true; }); add("Walking, book at the hip", 90, i => { P.peace = true; Hero.Stroll = true; to(0); Hold(Act.Fwd); }); add("Running, book at the hip", 90, i => { P.peace = true; Hero.Stroll = false; to(i * .012f); Hold(Act.Fwd); }); add("Opening the book", 110, i => { P.peace = false; }); add("Reading", 240, i => { P.peace = false; }); add("Drifting", 100, i => { P.peace = false; to(1 + i * .012f); Hold(Act.Fwd); }); add("Rushing", 80, i => { P.peace = false; to(2.2f + i * .02f); Hold(Act.Fwd); Hold(Act.Sprint); });
            add("Coming to rest", 100, i => { P.peace = false; }); add("Shade rush", 60, i => { P.peace = false; to(4); Hold(Act.Fwd); if (i == 6) Tap(Act.Dodge); }); add("Back step", 75, i => { P.peace = false; if (i == 5) Tap(Act.Dodge); }); add("Rising", 100, i => { P.peace = false; if (i == 8) Tap(Act.Jump); }); add("Rising ahead", 100, i => { P.peace = false; to(5); Hold(Act.Fwd); if (i == 14) Tap(Act.Jump); }); add("Shutting the book", 130, i => { P.peace = true; }); return L;
        }
        static void Learn(Hero P) { P.level = 50; Game.God = true; for (int i = 0; i < P.c.skills.Length && i < P.own.Length; i++) if (P.own[i] < 0) P.own[i] = 0; P.Tint(); }

        public static IEnumerator Run(List<string> words, Action<string> say)
        {
            var G = Game.I; float cap = Time.captureDeltaTime; Time.captureDeltaTime = 1 / 60f; bool was = Lean.Still, wasFem = G.female; Lean.Still = true; Weather.FixKind = 0; Weather.FixHour = 11; int ci = Array.FindIndex(DB.Classes, c => c.id == "warlock"); bool man = words.Remove("umbra:man"); string tail = man ? "_m" : ""; G.female = !man; if (!Umbra.Ready) say("the recordings are missing"); var at = new Vector3(0, 0, 14); float yaw = Mathf.PI; WarlockWays.TestLab(true);
            G.Choose(ci, !man); G.ToCity(true); yield return CrimsonPhotos.Wait(120); var P = G.hero; Learn(P); say("her own recordings: " + (P.rig.umbra != null ? "yes" : "NO") + ", ends of the row known: " + DB.Moves.ContainsKey("xC3"));
            if (words.Remove("umbramove"))
            {
                const int cw = 420, ch = 380, nx = 10; P.pos = at; P.a = yaw; P.peace = true; turn = yaw + .75f; far = 4.0f; low = .16f; Beside(); yield return CrimsonPhotos.Wait(60); var S = Steps(yaw); var sheet = new Texture2D(cw * nx, ch * S.Count, TextureFormat.RGB24, false);
                for (int k = 0; k < S.Count; k++) { int n = 0; for (int i = 0; i < S[k].f; i++) { Up_(); S[k].a(i); if (n < nx && i >= (n + .5f) * S[k].f / nx) { yield return CrimsonPhotos.Shoot(sheet, n * cw, (S.Count - 1 - k) * ch, cw, ch, 1); n++; } else yield return null; if (k == 1 && i % 9 == 0 && P.rig.umbra != null) say("    " + i + " " + P.rig.umbra.Ground_); if (i % 30 == 15) say("  " + S[k].n + " " + i + ": " + (P.rig.umbra != null ? P.rig.umbra.State + " open " + P.rig.umbra.Open.ToString("0.00") : "-") + " speed " + P.speed.ToString("0.0")); } } Up_(); Hero.Stroll = false; sheet.Apply(); File.WriteAllBytes(Dir + "umbramove" + tail + ".jpg", sheet.EncodeToJPG(88)); UnityEngine.Object.Destroy(sheet); Cam.Watch = null;
            }
            if (words.Remove("umbrahit"))
            {
                const int cw = 480, ch = 360, nx = 8; var L = new[] { "x1", "x2", "x1", "x2", "xLA", "xC1", "xC2", "xC3" }; var sheet = new Texture2D(cw * nx, ch * L.Length, TextureFormat.RGB24, false); CrimsonPhotos.Set(at, yaw); CrimsonPhotos.Follow(at, yaw, .85f); yield return CrimsonPhotos.Wait(120);
                for (int k = 0; k < L.Length; k++) { CrimsonPhotos.Set(at, yaw); Fight.Lock = Fight.Foes[0]; float hp = Fight.Foes[0].hp; P.chain = k < 4 ? k + 1 : 0; P.chainT = 1; P.Begin(L[k]); P.chain = k < 4 ? k + 1 : 0; P.chainT = 1; float end = k < 4 ? .75f : 1.5f, t = 0; int n = 0; string st = ""; while (n < nx && t < 4) { if (t >= (n + .5f) * end / nx) { yield return CrimsonPhotos.Shoot(sheet, n * cw, (L.Length - 1 - k) * ch, cw, ch, 1); n++; if (n == 3 && P.rig.umbra != null) st = P.rig.umbra.State; } else yield return null; t += Time.captureDeltaTime; } yield return CrimsonPhotos.Wait(50); say("  " + L[k] + ": " + st + ", foe lost " + (hp - Fight.Foes[0].hp).ToString("0")); }
                sheet.Apply(); File.WriteAllBytes(Dir + "umbrahit" + tail + ".jpg", sheet.EncodeToJPG(88)); UnityEngine.Object.Destroy(sheet); CrimsonPhotos.Tidy();
            }
            bool old = words.Remove("umbraold"); for (int way = 0; way < 3; way++)
            {
                if (!words.Remove("umbra:" + way) && !(old && way != 1)) continue; UmbraInk.Look = !old; const int cw = 480, ch = 340, nx = 8; bool every0 = ClassQuests.EveryPet; if (way == 1) ClassQuests.EveryPet = true; WarlockWays.Wear(P, way); Learn(P); int N = P.c.skills.Length; var sheet = new Texture2D(cw * nx, ch * N, TextureFormat.RGB24, false); CrimsonPhotos.Set(at, yaw); yield return CrimsonPhotos.Wait(30); if (way == 1) say("  a pet comes: " + WarlockWays.TestPet(2)); var sw = new System.Diagnostics.Stopwatch();
                for (int k = 0; k < N; k++)
                {
                    CrimsonPhotos.Set(at, yaw); CrimsonPhotos.Follow(at, yaw, .72f); yield return CrimsonPhotos.Wait(k == 0 ? 150 : 40); CrimsonPhotos.Set(at, yaw); Fight.Lock = Fight.Foes[0]; string m = P.c.skills[k].move; var c = Umbra.Skill(m); if (c == null) { say("no recording for " + m); continue; } float hp = 0; foreach (var f in Fight.Foes) hp += f.hp; float end = Mathf.Min(3.4f, Umbra.Seconds(m, c.end) / .82f + .2f), t = 0; int n = 0; string st = ""; if (way == 2 && k > 0) { P.Begin("wl2_0", P.CastOf(0)); yield return CrimsonPhotos.Wait(50); CrimsonPhotos.Set(at, yaw); Fight.Lock = Fight.Foes[0]; }
                    P.hp = 100; float lowest = hp; P.Begin(m, P.CastOf(k)); { var ev = typeof(Hero).GetField("events", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).GetValue(P) as List<KeyValuePair<float, Action>>; string es = ""; foreach (var q in ev) es += " " + q.Key.ToString("0.00"); say("    events" + es + " t " + P.t + " move " + (P.move != null ? P.move.id + " " + P.move.d : "-") + " hoods " + Umbra.Hoods); } float worst = 0; while (n < nx && t < 9) { if (t >= (n + .55f) * end / nx) { yield return CrimsonPhotos.Shoot(sheet, n * cw, (N - 1 - k) * ch, cw, ch, 1); n++; if (n == 3 && P.rig.umbra != null) st = P.rig.umbra.State + " t " + P.t.ToString("0.00") + (P.move != null ? P.move.id : "-") + WarlockWays.TestState + " target " + (P.target != null); } else { sw.Restart(); yield return null; { float hs = 0; foreach (var f in Fight.Foes) hs += f.hp; if (hs < hp - 1 && lowest > hs) lowest = hs; } worst = Mathf.Max(worst, (float)sw.Elapsed.TotalMilliseconds); } t += Time.captureDeltaTime; }
                    yield return CrimsonPhotos.Wait(50); float hq = 0; foreach (var f in Fight.Foes) hq += f.hp; say("  " + m + " " + c.id + ": " + st + ", foes lost " + (hp - lowest).ToString("0") + " then " + (hp - hq).ToString("0") + ", longest picture " + worst.ToString("0") + " ms" + (way == 1 ? ", with her: " + WarlockWays.TestPets : ""));
                }
                sheet.Apply(); File.WriteAllBytes(Dir + "umbra" + way + (old ? "old" : "") + tail + ".jpg", sheet.EncodeToJPG(88)); UnityEngine.Object.Destroy(sheet); CrimsonPhotos.Tidy(); UmbraInk.Look = true; if (way == 1) ClassQuests.EveryPet = every0; say("  robes laid straight: " + Umbra.Robes);
            }
            WarlockWays.TestLab(false); CrimsonPhotos.Back(); Cam.Watch = null; Game.God = false; Lean.Still = was; Time.captureDeltaTime = cap; Weather.FixKind = -1; Weather.FixHour = -1; G.female = wasFem; Up_(); G.ToCity(true); yield return CrimsonPhotos.Wait(30); if (words.Count == 0) words.Add("99");
        }
    }
}
#endif
