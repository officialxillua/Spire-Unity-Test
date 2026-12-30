#if UNITY_EDITOR
// Pictures and a film of the black and red cuts (Crimson.cs), for the menu Spire > Pictures of the rooms: "dancered" (all, or dancered:city, dancered:night, dancered:tower), "dancered:before" for the old look, "dancefilm" for the film.
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace SpireTest
{
    public static class CrimsonPhotos
    {
        const int CW = 640, CH = 400; static Texture2D sheet, pic; static bool fresh;
        internal static IEnumerator Shoot(Texture2D to, int x, int y, int w, int h, int big)
        {
            yield return new WaitForEndOfFrame(); var t = ScreenCapture.CaptureScreenshotAsTexture(big); var rt = RenderTexture.GetTemporary(w, h, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.Linear); float wide = t.height * (w / (float)h) / t.width; t.filterMode = FilterMode.Bilinear; Graphics.Blit(t, rt, new Vector2(Mathf.Min(1, wide), 1), new Vector2(Mathf.Max(0, (1 - wide) / 2), 0)); var o = RenderTexture.active; RenderTexture.active = rt; to.ReadPixels(new Rect(0, 0, w, h), x, y, false); RenderTexture.active = o; RenderTexture.ReleaseTemporary(rt); UnityEngine.Object.Destroy(t);
        }
        internal static IEnumerator Wait(int n) { for (int i = 0; i < n; i++) yield return null; }
        // the hero at a place with three patient enemies before her
        internal static void Set(Vector3 at, float yaw)
        {
            var P = Fight.P; Fight.Shots.Clear(); Fx.Clear(); var q = Quaternion.Euler(0, yaw * Mathf.Rad2Deg, 0); var spots = new[] { new Vector3(0, 0, 3.5f), new Vector3(1.9f, 0, 4.9f), new Vector3(-1.7f, 0, 5.4f) }; if (Fight.Foes.Count != 3) { foreach (var f in Fight.Foes) f.Remove(); Fight.Foes.Clear(); foreach (var v in spots) Fight.Foes.Add(new Foe("grunt", at + q * v, 1) { passive = true, hp = 99999, max = 99999 }); fresh = true; } for (int i = 0; i < 3; i++) { Fight.Foes[i].pos = at + q * spots[i]; Fight.Foes[i].hp = 99999; } Fight.Active = true; Fight.Lock = null; P.pos = at; P.a = Cam.Yaw = yaw; Cam.Pitch = .12f; P.height = P.vy = 0; P.push = Vector3.zero; P.hp = 100; P.energy = 100; P.stamina = 100; P.peace = false; P.move = null;
        }
        static void Look(Vector3 at, float yaw, float far = 1) { var q = Quaternion.Euler(0, yaw * Mathf.Rad2Deg, 0); Cam.Watch = c => { c.transform.position = at + q * (new Vector3(5.2f, 2.5f, -2.6f) * far); c.transform.LookAt(at + q * new Vector3(0, 1.05f, 1.7f)); c.fieldOfView = 44; }; }
        // the camera goes along with her, and those who stroll by are left out
        static readonly HashSet<Renderer> away = new HashSet<Renderer>(); static int since;
        internal static void Follow(Vector3 at, float yaw, float far) { var q = Quaternion.Euler(0, yaw * Mathf.Rad2Deg, 0); var g = Vector3.zero; Cam.Watch = c => { var P = Fight.P; var mid = P.pos - at; mid.y = 0; mid = Vector3.ClampMagnitude(mid * .85f, 7); g = Vector3.Lerp(g, mid, .09f); c.transform.position = at + g * .22f + q * (new Vector3(5.7f, 2.7f, -3.2f) * far); c.transform.LookAt(at + g + q * new Vector3(0, 1.1f, 1.5f * Mathf.Clamp01(1 - g.magnitude / 5))); c.fieldOfView = 46; if (since++ % 8 == 0) Alone(); }; }
        internal static void Alone_() { if (since++ % 8 == 0) Alone(); }
        static void Alone()
        {
            foreach (var s in UnityEngine.Object.FindObjectsByType<SkinnedMeshRenderer>(FindObjectsInactive.Exclude))
            {
                if (s.forceRenderingOff) continue; var t = s.transform.root; if (t == Fight.P.rig.root || t.name == "Image" || Fight.Foes.Exists(f => (f.pos - t.position).magnitude < .6f && t.name != "somebody")) continue;
                // one person: the whole tree if it holds only him, or the branch he sits on
                var one = t; if (t.GetComponentsInChildren<SkinnedMeshRenderer>(true).Length > 12) { one = s.transform; while (one.parent != null && one.parent != t && one.parent.GetComponentsInChildren<SkinnedMeshRenderer>(true).Length <= 12) one = one.parent; }
                foreach (var m in one.GetComponentsInChildren<Renderer>(true)) { m.forceRenderingOff = true; away.Add(m); }
            }
        }
        internal static void Back() { foreach (var r in away) if (r) r.forceRenderingOff = false; away.Clear(); }
        static float Last(string m) { MoveD d; var b = Blows.Find("dance", m); return b != null ? b.H[b.H.Length - 1] : DB.Moves.TryGetValue(m, out d) && d.hits.Length > 0 ? d.hits[d.hits.Length - 1].t : .4f; }

        public static IEnumerator Run(List<string> words, Action<string> say)
        {
            // the three looks one after another, the same skills in the same places: dancered_city_ink, dancered_city, dancered_city_wet, and by night
            if (words.Remove("dancered:compare")) foreach (var w in new[] { "dancered:ink", "dancered:mid", "dancered:wet" }) { UnityEngine.Random.InitState(7); var it = Run(new List<string> { w }, say); while (it.MoveNext()) yield return it.Current; }
            var G = Game.I; bool before = words.Remove("dancered:before"), wet = words.Remove("dancered:wet"), ink = words.Remove("dancered:ink"), mid = words.Remove("dancered:mid"), off = words.Remove("dancered:off"), all = words.Remove("dancered"); Crimson.Style = wet ? 1 : ink ? 0 : off ? -1 : 2; string tail = before ? "_before" : wet ? "_wet" : ink ? "_ink" : off ? "_off" : ""; int ci = Array.FindIndex(DB.Classes, c => c.id == "dance"); float cap = Time.captureDeltaTime; Time.captureDeltaTime = 1 / 60f; bool was = Lean.Still; Lean.Still = true;
            foreach (var place in new[] { "city", "night", "tower" })
            {
                if (!words.Remove("dancered:" + place) && !all && !((before || wet || ink || mid || off) && place != "tower")) continue; Weather.FixKind = 0; Weather.FixHour = place == "night" ? 23.5f : 11; G.Choose(ci, true); Vector3 at; float yaw = Mathf.PI; Crimson.Never = before;
                if (place == "tower") { G.ToCity(true); yield return Wait(30); G.hero.pos = new Vector3(0, 0, -688); G.Keep(ref G.hero.pos); yield return Wait(120); G.hero.pos = new Vector3(0, 0, -696.5f); G.Keep(ref G.hero.pos); yield return Wait(10); Cave.Enter(100); for (int f = 0; f < 900 && (!Cave.On || Cave.Going); f++) yield return null; yield return Wait(40); Wild.Quiet = true; var vs = new List<Vector4>(); foreach (var w in Cave.Views()) { vs.Add(new Vector4(w.At.x, w.At.y, w.At.z, w.yaw)); say("  view " + vs.Count + " " + w.what + " " + w.At + " " + w.yaw); } var v = new { At = (Vector3)vs[Mathf.Min(1, vs.Count - 1)], yaw = vs[Mathf.Min(1, vs.Count - 1)].w }; at = v.At; yaw = v.yaw; } else { G.ToCity(true); at = new Vector3(0, 0, 14); yield return Wait(60); }
                var P = G.hero; P.Tint(); P.level = 50; Game.God = true; var S = P.c.skills; int rows = S.Length + 1; sheet = new Texture2D((CW + 2) * 5, (CH + 2) * rows, TextureFormat.RGB24, false);
                for (int k = 0; k < rows; k++)
                {
                    bool chain = k == S.Length; Set(at, yaw); Look(at, yaw); yield return Wait(fresh ? 150 : 40); fresh = false; Set(at, yaw); Fight.Lock = Fight.Foes[0]; string m = chain ? "chain" : S[k].move; float end = chain ? 1.7f : Last(m), t = 0; var when = chain ? new[] { .25f, .6f, 1f, 1.35f, 1.7f } : new[] { Mathf.Max(.08f, end * .28f), end * .62f, end + .05f, end + .16f, end + .38f }; int n = 0, step = 0; if (!chain) { P.own[k] = 0; P.Begin(m, P.CastOf(k)); } 
                    while (n < 5 && t < 8) { if (chain && t >= step * .40f && step < P.c.chain.Length) P.Begin(P.c.chain[step++], null); if (t >= when[n]) { yield return Shoot(sheet, n * (CW + 2), (rows - 1 - k) * (CH + 2), CW, CH, 1); n++; } else yield return null; t += Time.captureDeltaTime; } yield return Wait(30);
                }
                sheet.Apply(); File.WriteAllBytes("Self-test/rooms/dancered_" + place + tail + ".jpg", sheet.EncodeToJPG(90)); UnityEngine.Object.Destroy(sheet); if (place == "tower") { Cave.Out_(); yield return Wait(30); } say("dancered " + place + tail + ": hero " + P.pos + ", element " + P.element); Tidy(); Wild.Quiet = false;
            }
            if (words.Remove("dancered:duel"))
            {
                G.Choose(ci, true); Duel.Spar("dance", 1.2f, 0); sheet = new Texture2D((CW + 2) * 4, (CH + 2) * 3, TextureFormat.RGB24, false); int n = 0, fr = 0, gap = 0; Cam.Watch = c => { var m = (G.hero.pos + Duel.Other.pos) * .5f; var v = Duel.Other.pos - G.hero.pos; v.y = 0; var x = v.sqrMagnitude > .01f ? Vector3.Cross(v.normalized, Vector3.up) : Vector3.right; c.transform.position = m + x * 5.6f + Vector3.up * 2.4f; c.transform.LookAt(m + Vector3.up); c.fieldOfView = 46; };
                while (n < 12 && fr++ < 4000) { var P = G.hero; P.hp = 100; var o = Duel.Other; o.hp = 100; var v = o.pos - P.pos; Cam.Yaw = Mathf.Atan2(v.x, v.z); bool on = Duel.Phase == "fight"; if (on && fr % 230 < 60) { In.RHeld[(int)Act.Fwd] = v.magnitude > 1.9f; In.RFireDown = fr % 24 == 0 && v.magnitude < 3.4f; } else { In.RHeld[(int)Act.Fwd] = false; In.RFireDown = false; } if (on && ++gap > 23 && v.magnitude < 4) { gap = 0; yield return Shoot(sheet, n % 4 * (CW + 2), (2 - n / 4) * (CH + 2), CW, CH, 1); n++; } else yield return null; }
                In.RHeld[(int)Act.Fwd] = false; In.RFireDown = false; sheet.Apply(); File.WriteAllBytes("Self-test/rooms/dancered_duel.jpg", sheet.EncodeToJPG(90)); UnityEngine.Object.Destroy(sheet); say("duel: " + n + " pictures, " + Duel.Phase); Cam.Watch = null; G.ToCity(true); yield return Wait(30);
            }
            if (words.Remove("dancered:dlss"))
            {
                // with DLSS on, nothing is kept: the cuts, and the sabres at the hips while she runs
                int dl = Dlss.Mode; Dlss.Mode = 2; Gfx.Apply(); Weather.FixKind = 0; Weather.FixHour = 11; G.Choose(ci, true); G.ToCity(true); yield return Wait(60); var P = G.hero; P.level = 50; Game.God = true; var at = new Vector3(0, 0, 14); sheet = new Texture2D((CW + 2) * 4, (CH + 2) * 2, TextureFormat.RGB24, false); int n = 0;
                foreach (int k in new[] { 1, 5, 7 }) { Set(at, Mathf.PI); Look(at, Mathf.PI); yield return Wait(fresh ? 150 : 40); fresh = false; Set(at, Mathf.PI); Fight.Lock = Fight.Foes[0]; P.own[k] = 0; string m = P.c.skills[k].move; P.Begin(m, P.CastOf(k)); yield return Wait((int)((Last(m) * .8f + .05f) * 60)); yield return Shoot(sheet, n % 4 * (CW + 2), (1 - n / 4) * (CH + 2), CW, CH, 1); n++; }
                Tidy(); P.peace = true; P.move = null; P.pos = at; yield return Wait(60); for (; n < 8; n++) { In.RHeld[(int)Act.Fwd] = In.RHeld[(int)Act.Sprint] = n > 4; Cam.Yaw = Mathf.PI; Cam.Watch = c => { float g = n * 1.3f; c.transform.position = P.pos + new Vector3(Mathf.Sin(g) * 2.8f, 1.3f, Mathf.Cos(g) * 2.8f); c.transform.LookAt(P.pos + Vector3.up * .95f); c.fieldOfView = 42; }; yield return Wait(25); yield return Shoot(sheet, n % 4 * (CW + 2), (1 - n / 4) * (CH + 2), CW, CH, 1); }
                In.RHeld[(int)Act.Fwd] = In.RHeld[(int)Act.Sprint] = false; say("dlss: " + Dlss.Says); sheet.Apply(); File.WriteAllBytes("Self-test/rooms/dancered_dlss.jpg", sheet.EncodeToJPG(90)); UnityEngine.Object.Destroy(sheet); Dlss.Mode = dl; Gfx.Apply(); Tidy();
            }
            bool f2 = words.Remove("dancefilm"), f1 = words.Remove("dancefilm:wet"), f0 = words.Remove("dancefilm:ink"); for (int style = 0; style < 3; style++) if (style == 0 ? f0 : style == 1 ? f1 : f2)
            {
                Crimson.Style = style; UnityEngine.Random.InitState(7);
                const int W = 1920, H = 1080; string file = "Self-test/rooms/dancefilm" + (style == 1 ? "_wet" : style == 0 ? "_ink" : "") + ".mp4"; if (File.Exists(file)) File.Delete(file); Weather.FixKind = 0; Weather.FixHour = 11; G.Choose(ci, true); G.ToCity(true); yield return Wait(60); var at = new Vector3(0, 0, 14); float yaw = Mathf.PI; var P = G.hero; P.level = 50; Game.God = true; var S = P.c.skills; pic = new Texture2D(W, H, TextureFormat.RGBA32, false); int e = 0;
                var how = new UnityEditor.Media.VideoTrackEncoderAttributes(new UnityEditor.Media.H264EncoderAttributes { gopSize = 60, numConsecutiveBFrames = 2, profile = UnityEditor.VideoEncodingProfile.H264High }) { frameRate = new UnityEditor.Media.MediaRational(60), width = W, height = H, targetBitRate = 24000000 };
                using (var reel = new UnityEditor.Media.MediaEncoder(file, how)) for (int k = 0; k < S.Length; k++)
                {
                    if (k == 5) { Weather.FixHour = 23.5f; yield return Wait(200); } Set(at, yaw); Follow(at, yaw, .92f); yield return Wait(fresh ? 150 : 40); fresh = false; Set(at, yaw); Fight.Lock = Fight.Foes[0]; int n = Mathf.RoundToInt((Mathf.Clamp(Last(S[k].move) + 1.15f, 1.9f, 3.3f)) * 60);
                    for (int i = 0; i < n; i++) { if (i == 8) { P.own[k] = 0; P.Begin(S[k].move, P.CastOf(k)); } yield return Shoot(pic, 0, 0, W, H, 2); pic.Apply(false); reel.AddFrame(pic); e++; }
                }
                UnityEngine.Object.Destroy(pic); say("dancefilm: " + e / 60f + " s, " + (new FileInfo(file).Length >> 20) + " MB"); Tidy();
            }
            Back(); Crimson.Style = Crimson.Default; Crimson.Never = false; Game.God = false; Lean.Still = was; Time.captureDeltaTime = cap; Weather.FixKind = -1; Weather.FixHour = -1; G.ToCity(true); yield return Wait(30); if (words.Count == 0) words.Add("99");
        }
        internal static void Tidy() { Cam.Watch = null; Crimson.Never = false; foreach (var f in Fight.Foes) f.Remove(); Fight.Foes.Clear(); Fight.Active = false; Fight.Lock = null; }
    }
}
#endif
