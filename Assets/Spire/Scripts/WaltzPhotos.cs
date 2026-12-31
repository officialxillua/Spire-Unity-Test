#if UNITY_EDITOR
// Pictures and a film of how the Blade Dancer moves (Waltz.cs), for the menu Spire > Pictures of the rooms: "waltzsheet" (all thirty skills, or waltzsheet:1), "waltzmove" (walking, running, jumping, drawing), "waltzfilm" (both as a film; waltzfilm:short only a part), "waltz:man" for a man.
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace SpireTest
{
    public static class WaltzPhotos
    {
        const string Dir = "Self-test/rooms/"; static Texture2D sheet, pic; static UnityEditor.Media.MediaEncoder reel; static int frames, W, H; static readonly List<string> marks = new List<string>(); static Vector3 eye; static float turn, far, low;
        static void Up_() { for (int i = 0; i < In.RHeld.Length; i++) In.RHeld[i] = In.RDown[i] = false; In.RFire = In.RFireDown = In.RAim = false; }
        static void Hold(Act a) { In.RHeld[(int)a] = true; } static void Tap(Act a) { In.RDown[(int)a] = true; }
        static IEnumerator Frame() { if (reel != null) { yield return CrimsonPhotos.Shoot(pic, 0, 0, W, H, 2); pic.Apply(false); reel.AddFrame(pic); frames++; } else yield return null; }
        static void Begin(string file, int w, int h) { W = w; H = h; if (File.Exists(file)) File.Delete(file); pic = new Texture2D(w, h, TextureFormat.RGBA32, false); frames = 0; marks.Clear(); reel = new UnityEditor.Media.MediaEncoder(file, new UnityEditor.Media.VideoTrackEncoderAttributes(new UnityEditor.Media.H264EncoderAttributes { gopSize = 60, numConsecutiveBFrames = 2, profile = UnityEditor.VideoEncodingProfile.H264High }) { frameRate = new UnityEditor.Media.MediaRational(60), width = (uint)w, height = (uint)h, targetBitRate = 24000000 }); }
        static void End(string file, Action<string> say) { reel.Dispose(); reel = null; UnityEngine.Object.Destroy(pic); File.WriteAllLines(Path.ChangeExtension(file, ".txt"), marks.ToArray()); say(file + ": " + frames / 60f + " s, " + (new FileInfo(file).Length >> 20) + " MB"); }
        static void Mark(string s) { marks.Add((frames / 60f).ToString("0.00", System.Globalization.CultureInfo.InvariantCulture) + "\t" + s); }
        // the camera goes along beside her
        static void Beside() { var P = Fight.P; eye = P.pos; Cam.Watch = c => { var p = Fight.P.pos + Vector3.up * Fight.P.height; { float ey = Mathf.Lerp(eye.y, p.y, .35f); eye = Vector3.Lerp(eye, p, .16f); eye.y = ey; } c.fieldOfView = 42; var t = eye + Vector3.up * 1.0f; c.transform.position = t + new Vector3(Mathf.Sin(turn), low, Mathf.Cos(turn)) * far; c.transform.LookAt(t); float g = Wild.Y(c.transform.position.x, c.transform.position.z) + .3f; if (c.transform.position.y < g) c.transform.position += Vector3.up * (g - c.transform.position.y); CrimsonPhotos.Alone_(); }; }

        // what she does in the part without skills: name, pictures, what is held down and pressed in each of them
        class Bit { public string n; public int f; public Action<int> a; } static List<Bit> Steps(float yaw)
        {
            var L = new List<Bit>(); Action<string, int, Action<int>> add = (n, f, a) => L.Add(new Bit { n = n, f = f, a = a }); var P = Fight.P; Action<float> to = y => Cam.Yaw = yaw + y;
            add("Standing, swords at her hip", 110, i => { }); add("Walking", 100, i => { Hero.Stroll = true; to(0); Hold(Act.Fwd); }); add("Running", 100, i => { Hero.Stroll = false; to(i * .012f); Hold(Act.Fwd); }); add("Sprint", 70, i => { to(1.2f + i * .02f); Hold(Act.Fwd); Hold(Act.Sprint); }); add("Coming to a stop", 105, i => { });
            add("Jump", 85, i => { to(2.6f); Hold(Act.Fwd); if (i == 14) Tap(Act.Jump); }); add("Double jump", 125, i => { to(2.6f + i * .012f); if (i < 95) Hold(Act.Fwd); if (i == 8 || i == 32) Tap(Act.Jump); }); add("Double jump on the spot", 135, i => { if (i == 40 || i == 63) Tap(Act.Jump); });
            add("Drawing both swords", 110, i => { P.peace = false; }); add("Running with them", 100, i => { P.peace = false; to(4.1f + i * .015f); Hold(Act.Fwd); }); add("Dash", 60, i => { P.peace = false; to(5.6f); Hold(Act.Fwd); if (i == 6) Tap(Act.Dodge); }); add("Stop", 80, i => { P.peace = false; }); add("Spring back", 75, i => { P.peace = false; if (i == 5) Tap(Act.Dodge); });
            add("Double jump, armed", 120, i => { P.peace = false; to(5.6f + i * .01f); if (i < 95) Hold(Act.Fwd); if (i == 10 || i == 34) Tap(Act.Jump); }); add("Putting them away", 130, i => { P.peace = true; }); return L;
        }
        // open ground that climbs: somewhere about the city where nothing stands in the way for a dozen metres
        static bool Hill(out Vector3 at, out float yaw)
        {
            at = Vector3.zero; yaw = 0; var g = new System.Random(5); float best = -1; for (int n = 0; n < 20000; n++) { float r = 60 + (float)g.NextDouble() * 520, a = (float)g.NextDouble() * 6.283f, y = (float)g.NextDouble() * 6.283f; var p = new Vector3(Mathf.Sin(a) * r, 0, Mathf.Cos(a) * r); var d = new Vector3(Mathf.Sin(y), 0, Mathf.Cos(y)); float h0 = Isle.I.Floor(p.x, p.z), last = h0, rough = 0, climb = 0; bool ok = h0 > -1.5f; for (int k = 1; k <= 14 && ok; k++) { var q = p + d * k; float h = Isle.I.Floor(q.x, q.z), s = h - last; last = h; climb += s; rough += Mathf.Abs(s); if (s > .5f || s < -.4f || h < -1.5f) ok = false; q.y = h; } if (!ok || climb < 1.3f || climb > 5) continue; if (climb + rough > best) { best = climb + rough; at = new Vector3(p.x, h0, p.z); yaw = y; } }
            return best > 0;
        }
        static void Learn(Hero P) { P.level = 50; Game.God = true; for (int i = 0; i < P.c.skills.Length && i < P.own.Length; i++) if (P.own[i] < 0) P.own[i] = 0; P.Tint(); }

        public static IEnumerator Run(List<string> words, Action<string> say)
        {
            var G = Game.I; float cap = Time.captureDeltaTime; Time.captureDeltaTime = 1 / 60f; bool was = Lean.Still, wasFem = G.female; Lean.Still = true; Weather.FixKind = 0; Weather.FixHour = 11; int ci = Array.FindIndex(DB.Classes, c => c.id == "dance"); bool man = words.Remove("waltz:man"); string tail = man ? "_m" : ""; G.female = !man; if (!Waltz.Ready) say("the recordings are missing"); var at = new Vector3(0, 0, 14); float yaw = Mathf.PI;
            G.Choose(ci, !man); G.ToCity(true); yield return CrimsonPhotos.Wait(90); var P = G.hero; Learn(P);
            if (words.Remove("waltzmove"))
            {
                const int cw = 360, ch = 300, nx = 12; P.pos = at; P.a = yaw; P.peace = true; turn = yaw + 1.9f; far = 4.4f; low = .18f; Beside(); yield return CrimsonPhotos.Wait(60); var S = Steps(yaw); sheet = new Texture2D(cw * nx, ch * S.Count, TextureFormat.RGB24, false); for (int k = 0; k < S.Count; k++) { int n = 0; for (int i = 0; i < S[k].f; i++) { Up_(); S[k].a(i); if (n < nx && i >= (n + .5f) * S[k].f / nx) { yield return CrimsonPhotos.Shoot(sheet, n * cw, (S.Count - 1 - k) * ch, cw, ch, 1); n++; } else yield return null; if (i % 20 == 10) say("  " + S[k].n + " " + i + ": " + (P.rig.waltz != null ? P.rig.waltz.State : "-") + " speed " + P.speed.ToString("0.0")); } } Up_(); Hero.Stroll = false; sheet.Apply(); File.WriteAllBytes(Dir + "waltzmove" + tail + ".jpg", sheet.EncodeToJPG(88)); UnityEngine.Object.Destroy(sheet); Cam.Watch = null;
            }
            if (words.Remove("waltzhill"))
            {
                Vector3 h; float hy; if (Hill(out h, out hy))
                {
                    const int cw = 480, ch = 480, nx = 8; Wild.Quiet = true; P.pos = h; P.a = hy; P.peace = true; P.velocity = Vector3.zero; Cam.Yaw = hy; turn = hy + 1.65f; far = 3.4f; low = .06f; Beside(); yield return CrimsonPhotos.Wait(240); say("hill at " + h + " slope " + (Wild.Y(h.x + Mathf.Sin(hy) * 6, h.z + Mathf.Cos(hy) * 6) - h.y) / 6); sheet = new Texture2D(cw * nx, ch * 3, TextureFormat.RGB24, false); int n = 0;
                    for (int i = 0; i < 330 && n < 24; i++) { Up_(); Hero.Stroll = i < 120; P.peace = i < 200; Cam.Yaw = i > 230 ? hy + Mathf.PI : hy; if (i > 26 && i < 280 && (i < 140 || i > 180)) Hold(Act.Fwd); if (i % 13 == 6) { yield return CrimsonPhotos.Shoot(sheet, n % nx * cw, (2 - n / nx) * ch, cw, ch, 1); n++; } else yield return null; } Up_(); Hero.Stroll = false; sheet.Apply(); File.WriteAllBytes(Dir + "waltzhill" + tail + ".jpg", sheet.EncodeToJPG(90)); UnityEngine.Object.Destroy(sheet); Cam.Watch = null;
                }
                else say("no hill found");
                {
                    const int cw = 480, ch = 480, nx = 8; P.pos = new Vector3(3, 0, -684); P.a = Mathf.PI; G.Keep(ref P.pos); P.peace = true; Cam.Yaw = Mathf.PI; turn = Mathf.PI + 1.6f; far = 3.6f; low = .08f; Beside(); yield return CrimsonPhotos.Wait(240); sheet = new Texture2D(cw * nx, ch * 3, TextureFormat.RGB24, false); int n = 0; for (int i = 0; i < 330 && n < 24; i++) { Up_(); Hero.Stroll = i > 160; if (i < 100 || i > 130 && i < 250) Hold(Act.Fwd); if (i % 13 == 6) { yield return CrimsonPhotos.Shoot(sheet, n % nx * cw, (2 - n / nx) * ch, cw, ch, 1); n++; } else yield return null; } Up_(); Hero.Stroll = false; say("steps: ended at " + P.pos); sheet.Apply(); File.WriteAllBytes(Dir + "waltzsteps" + tail + ".jpg", sheet.EncodeToJPG(90)); UnityEngine.Object.Destroy(sheet); Cam.Watch = null; P.pos = at; G.Keep(ref P.pos); yield return CrimsonPhotos.Wait(60);
                }
                // what it costs: her body worked out many times over, with and without the recordings
                foreach (bool off in new[] { true, false }) { Waltz.Off = off; P.pos = at; P.peace = false; Up_(); Hold(Act.Fwd); yield return CrimsonPhotos.Wait(20); var sw = new System.Diagnostics.Stopwatch(); for (int i = 0; i < 400; i++) { P.rig.Steps = true; P.rig.Side = false; P.rig.Set(at + new Vector3(0, 0, i * .09f), 0, P.way.ready, 14, 1 / 60f); if (i == 100) sw.Start(); P.rig.After(1 / 60f); } sw.Stop(); say((off ? "before" : "now") + ": her body takes " + (sw.Elapsed.TotalMilliseconds / 300).ToString("0.000") + " ms a picture"); Up_(); yield return CrimsonPhotos.Wait(5); } Waltz.Off = false;
            }
            for (int way = 0; way < 3; way++)
            {
                if (!words.Remove("waltzsheet:" + way) && !words.Contains("waltzsheet")) continue; const int cw = 480, ch = 330, nx = 8; if (P.path != way) P.Walk(way); Learn(P); sheet = new Texture2D(cw * nx, ch * 10, TextureFormat.RGB24, false);
                for (int k = 0; k < 10; k++)
                {
                    CrimsonPhotos.Set(at, yaw); CrimsonPhotos.Follow(at, yaw, .80f); yield return CrimsonPhotos.Wait(k == 0 ? 150 : 50); CrimsonPhotos.Set(at, yaw); var f1 = Fight.Foes[0]; Fight.Lock = f1; string m = P.c.skills[k].move; var c = Waltz.Skill(m); if (c == null) { say("no recording for " + m); continue; } float end = Mathf.Min(c.end / 60f, m == "dn2_8" ? 4 : m == "dn2_9" ? 4.6f : c.free / 60f + .25f), t = 0; int n = 0; P.Begin(m, P.CastOf(k)); float low_ = 1e9f, near = 1e9f, nearT = 0; while (n < nx && t < 9) { { low_ = Mathf.Min(low_, f1.hp); float d1 = (new Vector3(f1.pos.x, 0, f1.pos.z) - new Vector3(P.pos.x, 0, P.pos.z)).magnitude - f1.r; if (d1 < near) { near = d1; nearT = t; } } if (t >= (n + .6f) * end / nx) { yield return CrimsonPhotos.Shoot(sheet, n * cw, (9 - k) * ch, cw, ch, 1); n++; } else yield return null; t += Time.captureDeltaTime; }
                    yield return CrimsonPhotos.Wait(60); say("  " + m + " " + c.id + ": went " + (P.pos - at).magnitude.ToString("0.0") + " m, foe one lost " + (99999 - low_).ToString("0") + ", nearest " + near.ToString("0.0") + " m at " + nearT.ToString("0.00") + " s, now " + f1.hp.ToString("0") + (Fight.Foes.IndexOf(f1) != 0 ? " (moved in the list)" : "") + ", " + (P.rig.waltz != null ? P.rig.waltz.State : "-"));
                }
                sheet.Apply(); File.WriteAllBytes(Dir + "waltz" + way + tail + ".jpg", sheet.EncodeToJPG(88)); UnityEngine.Object.Destroy(sheet); CrimsonPhotos.Tidy();
            }
            // the ends of a chain out of three blows, then skills with the keys held and the camera turning; how far she went and whether a standing foot slid
            if (words.Remove("waltzsteer"))
            {
                const int cw = 480, ch = 360, nx = 8; var L = new[] { "nC1", "nC2", "nC3", "0:nk1", "0:nT5", "1:dn1_0", "1:dn1_4", "1:dn1_8", "2:dn2_0", "2:dn2_2", "2:dn2_4", "2:dn2_9" }; sheet = new Texture2D(cw * nx, ch * L.Length, TextureFormat.RGB24, false);
                for (int k = 0; k < L.Length; k++)
                {
                    bool chain = L[k][0] == 'n'; int way = chain ? 0 : L[k][0] - '0'; string m = chain ? L[k] : L[k].Substring(2); if (P.path != way) P.Walk(way); Learn(P); CrimsonPhotos.Set(at, yaw); CrimsonPhotos.Follow(at, yaw, .72f); yield return CrimsonPhotos.Wait(k == 0 || way > 0 ? 120 : 50); CrimsonPhotos.Set(at, yaw); Cam.Yaw = yaw; Fight.Lock = chain ? Fight.Foes[0] : null; float hp = 0; foreach (var f in Fight.Foes) hp += f.hp; var c = Waltz.Skill(m); float t = 0, end = Mathf.Min(c.end, 300) / 60f; int n = 0; P.velocity = Vector3.zero;
                    if (chain) { for (int j = 0; j < m[2] - '0'; j++) { P.Begin(P.c.chain[j]); float w = P.move.c; for (float q = 0; q < w; q += Time.captureDeltaTime) yield return null; } }
                    var p0 = P.pos; Vector3 last = P.pos; float way_ = 0; P.Begin(m, chain ? null : P.CastOf(Array.FindIndex(P.c.skills, s => s.move == m))); float still = 0, tEnd = 0; while (n < nx && t < 9) { Up_(); if (!chain) { Cam.Yaw = yaw + t * 1.1f; Hold(t % 1.2f < .6f ? Act.Right : Act.Fwd); } way_ += (P.pos - last).magnitude; if (P.move != null) { tEnd = t; } last = P.pos; if (t >= (n + .6f) * end / nx) { yield return CrimsonPhotos.Shoot(sheet, n * cw, (L.Length - 1 - k) * ch, cw, ch, 1); n++; } else yield return null; t += Time.captureDeltaTime; if (P.move == null && t < c.free / 60f) still += Time.captureDeltaTime; }
                    Up_(); float hq = 0; foreach (var f in Fight.Foes) hq += f.hp; say("  " + m + " " + c.id + ": lasted " + tEnd.ToString("0.00") + " s of " + (c.end / 60f).ToString("0.00") + ", way " + way_.ToString("0.0") + " m, foes lost " + (hp - hq).ToString("0") + ", " + (P.rig.waltz != null ? P.rig.waltz.State : "-")); yield return CrimsonPhotos.Wait(40);
                }
                sheet.Apply(); File.WriteAllBytes(Dir + "waltzsteer" + tail + ".jpg", sheet.EncodeToJPG(88)); UnityEngine.Object.Destroy(sheet); Fight.Lock = null; CrimsonPhotos.Tidy();
            }
            // the second leap: not learned, learned in the tree with one point, and a third press that must do nothing
            if (words.Remove("waltzjump"))
            {
                var press = typeof(Hero).GetMethod("Do", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance); var own = (int[])P.own.Clone(); bool on = OneTree.On; var mine = OneTree.Mine; P.Walk(0); Learn(P); SkillD dj = Array.Find(P.c.skills, s => s.move == DoubleJump.Move); say("  in the list of skills: " + (dj != null ? dj.name : "NO"));
                for (int k = 0; k < 2; k++)
                {
                    var b = new OneTree.Build("dance", m => Array.Find(P.c.skills, s => s.move == m)) { level = 2 }; if (k == 1) say("  why not: " + (b.Why(DoubleJump.Move) ?? "it can be had") + ", taken " + b.Add(DoubleJump.Move) + ", points left " + b.Left); P.move = null; P.pos = at; P.height = P.vy = 0; P.peace = true; yield return CrimsonPhotos.Wait(60);
                    OneTree.On = true; OneTree.Mine = b; press.Invoke(P, new object[] { "jump", 0 }); OneTree.On = on; OneTree.Mine = mine; float top = 0; string s_ = ""; for (int i = 0; i < 150; i++) { yield return null; top = Mathf.Max(top, P.height); if (i == 14 || i == 34) { OneTree.On = true; OneTree.Mine = b; press.Invoke(P, new object[] { "jump", 0 }); OneTree.On = on; OneTree.Mine = mine; s_ += " press at " + P.height.ToString("0.0") + " m gives " + P.vy.ToString("0.0"); } }
                    say("  " + (k == 0 ? "not learned" : "learned") + ": highest " + top.ToString("0.00") + " m," + s_);
                }
                Array.Copy(own, P.own, own.Length);
            }
            words.Remove("waltzsheet"); bool part = words.Remove("waltzfilm:short"); if (words.Remove("waltzfilm") || part)
            {
                string file = Dir + "waltzfilm" + tail + ".mp4"; if (P.path != 0) P.Walk(0); Learn(P); P.pos = at; P.a = yaw; P.peace = true; P.move = null; turn = yaw + 2.0f; far = 4.6f; low = .16f; Beside(); yield return CrimsonPhotos.Wait(120); UnityEngine.Random.InitState(7); Begin(file, 1920, 1080);
                foreach (var s in Steps(yaw)) { Mark(s.n); for (int i = 0; i < s.f; i++) { Up_(); s.a(i); turn += .0035f; yield return Frame(); } } Up_(); Hero.Stroll = false;
                { Wild.Quiet = true; P.pos = new Vector3(3, 0, -685); P.a = Mathf.PI; G.Keep(ref P.pos); P.peace = true; P.velocity = Vector3.zero; Cam.Yaw = Mathf.PI; turn = Mathf.PI + 1.45f; far = 3.9f; low = .10f; Beside(); yield return CrimsonPhotos.Wait(240); Mark("Up the tower steps, feet on the ground"); for (int i = 0; i < 230; i++) { Up_(); Cam.Yaw = Mathf.PI; if (i > 6 && i < 70 || i > 125 && i < 185) Hold(Act.Fwd); Hero.Stroll = i > 100; turn += .0015f; yield return Frame(); } Up_(); Hero.Stroll = false; Wild.Quiet = false; P.pos = at; G.Keep(ref P.pos); Cam.Watch = null; yield return CrimsonPhotos.Wait(60); }
                for (int way = 0; way < 3; way++)
                {
                    if (P.path != way) P.Walk(way); Learn(P); for (int k = 0; k < 10; k += part ? 4 : 1)
                    {
                        WaySkills.Clear(); P.buffs.Clear(); P.ward = P.evadeT = 0; CrimsonPhotos.Set(at, yaw); CrimsonPhotos.Follow(at, yaw, .66f); yield return CrimsonPhotos.Wait(k == 0 ? 150 : 45); CrimsonPhotos.Set(at, yaw); Fight.Lock = Fight.Foes[0]; string m = P.c.skills[k].move; var c = Waltz.Skill(m); int n = 24 + Mathf.RoundToInt((m == "dn2_8" ? 238 : m == "dn2_9" ? 300 : Mathf.Min(c.end, c.free + 26)) * 1f) + 6; Mark(P.c.skills[k].name); for (int i = 0; i < n; i++) { if (i == 12) P.Begin(m, P.CastOf(k)); yield return Frame(); }
                    }
                }
                End(file, say); CrimsonPhotos.Tidy();
            }
            Wild.Quiet = false; CrimsonPhotos.Back(); Cam.Watch = null; Game.God = false; Lean.Still = was; Time.captureDeltaTime = cap; Weather.FixKind = -1; Weather.FixHour = -1; G.female = wasFem; Up_(); G.ToCity(true); yield return CrimsonPhotos.Wait(30); if (words.Count == 0) words.Add("99");
        }
    }
}
#endif
