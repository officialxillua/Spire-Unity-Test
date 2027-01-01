#if UNITY_EDITOR
// Pictures of how the Troupe moves and strikes (Troupe.cs), for the menu Spire > Pictures of the rooms: "troupe=blade" says who, "troupemove" (running, jumping, the weapon up and down), "troupehit" (the row of attacks and its ends), "troupe:0" to "troupe:2" (the skills of a way), "troupe:man" (he instead of her).
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace SpireTest
{
    public static class TroupePhotos
    {
        const string Dir = "Self-test/rooms/"; static Vector3 eye; static float turn, far, low;
        static void Up_() { for (int i = 0; i < In.RHeld.Length; i++) In.RHeld[i] = In.RDown[i] = false; In.RFire = In.RFireDown = In.RAim = false; }
        static void Hold(Act a) { In.RHeld[(int)a] = true; } static void Tap(Act a) { In.RDown[(int)a] = true; }
        static void Beside() { eye = Fight.P.pos; Cam.Watch = c => { var p = Fight.P.pos + Vector3.up * Fight.P.height; float ey = Mathf.Lerp(eye.y, p.y, .35f); eye = Vector3.Lerp(eye, p, .16f); eye.y = ey; c.fieldOfView = 42; var t = eye + Vector3.up * 1.0f; c.transform.position = t + new Vector3(Mathf.Sin(turn), low, Mathf.Cos(turn)) * far; c.transform.LookAt(t); float g = Wild.Y(c.transform.position.x, c.transform.position.z) + .3f; if (c.transform.position.y < g) c.transform.position += Vector3.up * (g - c.transform.position.y); CrimsonPhotos.Alone_(); }; }
        class Bit { public string n; public int f; public Action<int> a; }
        static List<Bit> Steps(float yaw)
        {
            var L = new List<Bit>(); Action<string, int, Action<int>> add = (n, f, a) => L.Add(new Bit { n = n, f = f, a = a }); var P = Fight.P; Action<float> to = y => Cam.Yaw = yaw + y;
            add("Standing, at ease", 90, i => { P.peace = true; }); add("Walking, at ease", 90, i => { P.peace = true; Hero.Stroll = true; to(0); Hold(Act.Fwd); }); add("Running, at ease", 90, i => { P.peace = true; Hero.Stroll = false; to(i * .012f); Hold(Act.Fwd); }); add("Taking it up", 110, i => { P.peace = false; }); add("Standing ready", 240, i => { P.peace = false; }); add("Running", 100, i => { P.peace = false; to(1 + i * .012f); Hold(Act.Fwd); }); add("Sprinting", 80, i => { P.peace = false; to(2.2f + i * .02f); Hold(Act.Fwd); Hold(Act.Sprint); });
            add("Coming to rest", 100, i => { P.peace = false; }); add("Dodge ahead", 60, i => { P.peace = false; to(4); Hold(Act.Fwd); if (i == 6) Tap(Act.Dodge); }); add("Dodge standing", 75, i => { P.peace = false; if (i == 5) Tap(Act.Dodge); }); add("Jump", 100, i => { P.peace = false; if (i == 8) Tap(Act.Jump); }); add("Jump ahead", 100, i => { P.peace = false; to(5); Hold(Act.Fwd); if (i == 14) Tap(Act.Jump); }); add("Putting it back", 130, i => { P.peace = true; }); return L;
        }
        static void Learn(Hero P) { P.level = 50; Game.God = true; for (int i = 0; i < P.c.skills.Length && i < P.own.Length; i++) if (P.own[i] < 0) P.own[i] = 0; P.Tint(); }

        public static IEnumerator Run(List<string> words, Action<string> say)
        {
            var G = Game.I; float cap = Time.captureDeltaTime; Time.captureDeltaTime = 1 / 60f; bool was = Lean.Still, wasFem = G.female; Lean.Still = true; Weather.FixKind = 0; Weather.FixHour = 11; string who = "blade"; foreach (var w in words.ToArray()) if (w.StartsWith("troupe=")) { who = w.Substring(7); words.Remove(w); } var S_ = Troupe.Of(who); int ci = Array.FindIndex(DB.Classes, c => c.id == who); bool man = words.Remove("troupe:man"); string tail = "_" + who + (man ? "_m" : ""); G.female = !man; if (S_ == null || !S_.Ready) say("the recordings are missing"); var at = new Vector3(0, 0, 14); float yaw = Mathf.PI; 
            G.Choose(ci, !man); G.ToCity(true); yield return CrimsonPhotos.Wait(120); var P = G.hero; Learn(P); say("her own recordings: " + (P.rig.troupe != null ? "yes" : "NO") + ", ends of the row known: " + (Troupe.Ends(who, 3) != null));
            if (words.Remove("troupemove"))
            {
                const int cw = 420, ch = 380, nx = 10; P.pos = at; P.a = yaw; P.peace = true; turn = yaw + .75f; far = 4.0f; low = .16f; Beside(); yield return CrimsonPhotos.Wait(60); var S = Steps(yaw); var sheet = new Texture2D(cw * nx, ch * S.Count, TextureFormat.RGB24, false);
                for (int k = 0; k < S.Count; k++) { int n = 0; for (int i = 0; i < S[k].f; i++) { Up_(); S[k].a(i); if (n < nx && i >= (n + .5f) * S[k].f / nx) { yield return CrimsonPhotos.Shoot(sheet, n * cw, (S.Count - 1 - k) * ch, cw, ch, 1); n++; } else yield return null; if (k == 1 && i % 9 == 0 && P.rig.troupe != null) say("    " + i + " " + P.rig.troupe.Ground_); if (i % 30 == 15) say("  " + S[k].n + " " + i + ": " + (P.rig.troupe != null ? P.rig.troupe.State : "-") + " speed " + P.speed.ToString("0.0")); } } Up_(); Hero.Stroll = false; sheet.Apply(); File.WriteAllBytes(Dir + "troupemove" + tail + ".jpg", sheet.EncodeToJPG(88)); UnityEngine.Object.Destroy(sheet); Cam.Watch = null;
            }
            if (words.Remove("troupehit"))
            {
                const int cw = 480, ch = 360, nx = 8; var L = new List<string>(P.c.chain); int plain = L.Count; L.Add(P.c.launch); for (int i = 1; i < 4; i++) if (Troupe.Ends(who, i) != null) L.Add(Troupe.Ends(who, i)); var sheet = new Texture2D(cw * nx, ch * L.Count, TextureFormat.RGB24, false); CrimsonPhotos.Set(at, yaw); CrimsonPhotos.Follow(at, yaw, .85f); yield return CrimsonPhotos.Wait(120);
                for (int k = 0; k < L.Count; k++) { CrimsonPhotos.Set(at, yaw); Fight.Lock = Fight.Foes[0]; float hp = Fight.Foes[0].hp; P.chain = k < plain ? k + 1 : 0; P.chainT = 1; P.Begin(L[k]); P.chain = k < plain ? k + 1 : 0; P.chainT = 1; float end = k < plain ? .75f : 1.5f, t = 0; int n = 0; string st = ""; while (n < nx && t < 4) { if (t >= (n + .5f) * end / nx) { yield return CrimsonPhotos.Shoot(sheet, n * cw, (L.Count - 1 - k) * ch, cw, ch, 1); n++; if (n == 3 && P.rig.troupe != null) st = P.rig.troupe.State; } else yield return null; t += Time.captureDeltaTime; } yield return CrimsonPhotos.Wait(50); say("  " + L[k] + ": " + st + ", foe lost " + (hp - Fight.Foes[0].hp).ToString("0")); }
                sheet.Apply(); File.WriteAllBytes(Dir + "troupehit" + tail + ".jpg", sheet.EncodeToJPG(88)); UnityEngine.Object.Destroy(sheet); CrimsonPhotos.Tidy();
            }
            bool old = words.Remove("troupeold"); for (int way = 0; way < 3; way++)
            {
                if (!words.Remove("troupe:" + way) && !(old && way != 1)) continue; TroupeInk.Look = !old; const int cw = 480, ch = 340, nx = 8; P.Walk(way); Learn(P); int N = P.c.skills.Length; var sheet = new Texture2D(cw * nx, ch * N, TextureFormat.RGB24, false); CrimsonPhotos.Set(at, yaw); yield return CrimsonPhotos.Wait(30); var sw = new System.Diagnostics.Stopwatch();
                for (int k = 0; k < N; k++)
                {
                    CrimsonPhotos.Set(at, yaw); CrimsonPhotos.Follow(at, yaw, .72f); yield return CrimsonPhotos.Wait(k == 0 ? 150 : 40); CrimsonPhotos.Set(at, yaw); Fight.Lock = Fight.Foes[0]; string m = P.c.skills[k].move; var c = Troupe.Skill(m); if (c == null) { say("no recording for " + m); continue; } float hp = 0; foreach (var f in Fight.Foes) hp += f.hp; float end = Mathf.Min(3.4f, Troupe.Seconds(m, c.end) / Troupe.Pace(m) + .2f), t = 0; int n = 0; string st = ""; 
                    P.hp = 100; float lowest = hp; P.Begin(m, P.CastOf(k)); { var ev = typeof(Hero).GetField("events", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).GetValue(P) as List<KeyValuePair<float, Action>>; string es = ""; foreach (var q in ev) es += " " + q.Key.ToString("0.00"); say("    events" + es + " t " + P.t + " move " + (P.move != null ? P.move.id + " " + P.move.d : "-")); } float worst = 0; while (n < nx && t < 9) { if (t >= (n + .55f) * end / nx) { yield return CrimsonPhotos.Shoot(sheet, n * cw, (N - 1 - k) * ch, cw, ch, 1); n++; if (n == 3 && P.rig.troupe != null) st = P.rig.troupe.State + " hand off " + (P.rig.troupe.Off_ * 100).ToString("0.0") + " corners " + TroupeInk.Corners + " t " + P.t.ToString("0.00") + (P.move != null ? P.move.id : "-") + " target " + (P.target != null); } else { sw.Restart(); yield return null; { float hs = 0; foreach (var f in Fight.Foes) hs += f.hp; if (hs < hp - 1 && lowest > hs) lowest = hs; } worst = Mathf.Max(worst, (float)sw.Elapsed.TotalMilliseconds); } t += Time.captureDeltaTime; }
                    yield return CrimsonPhotos.Wait(50); float hq = 0; foreach (var f in Fight.Foes) hq += f.hp; say("  " + m + " " + c.id + ": " + st + ", foes lost " + (hp - lowest).ToString("0") + " then " + (hp - hq).ToString("0") + ", longest picture " + worst.ToString("0") + " ms");
                }
                sheet.Apply(); File.WriteAllBytes(Dir + "troupe" + way + (old ? "old" : "") + tail + ".jpg", sheet.EncodeToJPG(88)); UnityEngine.Object.Destroy(sheet); CrimsonPhotos.Tidy(); TroupeInk.Look = true; say("  clothes laid straight: " + Troupe.Robes);
            }
             CrimsonPhotos.Back(); Cam.Watch = null; Game.God = false; Lean.Still = was; Time.captureDeltaTime = cap; Weather.FixKind = -1; Weather.FixHour = -1; G.female = wasFem; Up_(); G.ToCity(true); yield return CrimsonPhotos.Wait(30); if (words.Count == 0) words.Add("99");
        }
    }
}
#endif
