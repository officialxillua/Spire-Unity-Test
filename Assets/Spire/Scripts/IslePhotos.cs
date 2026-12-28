// Photos of Floor One before it is part of the game: menu Spire > Photos of Floor One (preview). Builds the island round the city for this one run, takes pictures into "Self-test/isle" and stops.
#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace SpireTest
{
    public class IslePhotos : MonoBehaviour
    {
        public const string Flag = "Temp/spire-isle"; const string Dir = "Self-test/isle"; static string only; bool map; static int errors; static readonly HashSet<string> seen = new HashSet<string>();
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Begin() { if (!File.Exists(Flag) || Game.I == null) return; File.Delete(Flag); new GameObject("Isle photos").AddComponent<IslePhotos>(); }
        static void Say(string s) { File.AppendAllText(Dir + "/report.txt", s + "\n"); }
        static void Heard(string s, string stack, LogType t) { if (t == LogType.Log || t == LogType.Warning && !s.StartsWith("Spire")) return; errors++; if (seen.Count < 30 && seen.Add(s)) Say("ERROR " + s + "\n" + stack); }
        static void Up() { for (int i = 0; i < 26; i++) In.RHeld[i] = In.RDown[i] = false; In.RFire = In.RFireDown = In.RAim = false; In.RLook = Vector2.zero; }
        static IEnumerator Wait(int n) { for (int i = 0; i < n; i++) yield return null; }
        IEnumerator Shot(string n) { yield return new WaitForEndOfFrame(); var t = ScreenCapture.CaptureScreenshotAsTexture(); File.WriteAllBytes(Dir + "/" + n + ".jpg", t.EncodeToJPG(92)); Destroy(t); yield return null; }
        IEnumerator Start()
        {
            Directory.CreateDirectory(Dir); File.WriteAllText(Dir + "/report.txt", ""); errors = 0; seen.Clear(); Application.logMessageReceived += Heard; Application.runInBackground = true; QualitySettings.vSyncCount = 0; In.Robot = true; Up(); var G = Game.I;
            int cls = Array.FindIndex(DB.Classes, c => c.id == "dance"); if (cls >= 0) G.Choose(cls, true); G.ToCity(true); yield return Wait(5); var city = GameObject.Find("City"); if (!city) { Say("No city"); yield break; } var far = city.transform.Find("Great tower"); if (far) far.gameObject.SetActive(false); foreach (Transform c in city.transform) if (c.name == "Great tower") c.gameObject.SetActive(false);
            UnityEditor.ShaderUtil.allowAsyncCompilation = false; Isle.Build(city.transform); QualitySettings.shadowDistance = 110; Say(Isle.I.Report + " at " + Screen.width + " x " + Screen.height); yield return Wait(30);
            var f = Dir + "/shots.txt"; var lines = File.Exists(f) ? File.ReadAllLines(f) : new string[0]; var o = System.Globalization.CultureInfo.InvariantCulture; var P = G.hero;
            foreach (var line in lines)
            {
                // name | hero x z yaw | camera x y z (over the ground if y starts with +) | looks at x y z | field of view
                var q = line.Split('|'); if (q.Length < 2) continue; string name = q[0].Trim(); Func<int, string[]> part = i => i < q.Length ? q[i].Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries) : new string[0]; Func<string, float> num = s => float.Parse(s, o); Up();
                if (name.StartsWith("map")) { var m = part(1); P.pos = new Vector3(num(m[0]), 0, num(m[1])); P.a = num(m[2]) * Mathf.Deg2Rad; MapView.Zoom = num(m[3]); MapView.Show(true, P.pos); if (m.Length > 5) MapView.At = MapView.Sheet(num(m[4]), num(m[5])); map = true; Cam.Watch = C => { }; yield return Wait(4); yield return Shot(name); map = MapView.Open = false; Cam.Watch = null; continue; }
                var h = part(1); if (name.StartsWith("walk")) { P.pos = new Vector3(num(h[0]), 0, num(h[1])); Cam.Yaw = P.a = num(h[2]) * Mathf.Deg2Rad; Cam.Pitch = .12f; Cam.Watch = null; float secs = num(h[3]); int shots = (int)num(h[4]); yield return Wait(20); Time.captureDeltaTime = 1 / 30f; int all = (int)(secs * 30); Cam.Watch = C => { }; for (int i = 0; i < all; i++) { Up(); In.RHeld[(int)Act.Fwd] = In.RHeld[(int)Act.Sprint] = true; if (i % (all / shots) == all / shots - 1) yield return Shot(name + "_" + (i * shots / all)); else yield return null; } Time.captureDeltaTime = 0; Up(); Say(name + ": now at " + P.pos); continue; }
                if (h.Length > 2) { P.pos = new Vector3(num(h[0]), 0, num(h[1])); P.a = num(h[2]) * Mathf.Deg2Rad; }
                var c = part(2); var l = part(3); Func<string[], Vector3> at = s => { float x = num(s[0]), z = num(s[2]); return new Vector3(x, s[1].StartsWith("+") ? Isle.I.Floor(x, z) + num(s[1].Substring(1)) : num(s[1]), z); }; var eye = at(c); var to = at(l); float fov = part(4).Length > 0 ? num(part(4)[0]) : 50; Cam.Watch = C => { C.fieldOfView = fov; C.transform.position = eye; C.transform.LookAt(to); }; Isle.I.Jumped = true; yield return Wait(12); Isle.I.Jumped = true; yield return Wait(12); if (name.Contains("gate")) { float w = Time.time + 2; while (Time.time < w) yield return null; } float t0 = Time.realtimeSinceStartup; int n0 = Time.frameCount; yield return Wait(40); Say(name + ": " + ((Time.frameCount - n0) / (Time.realtimeSinceStartup - t0)).ToString("0") + " pictures a second, " + UnityEditor.UnityStats.triangles / 1000 + " thousand triangles"); if (name.Contains("tower")) Say(Isle.I.Look(new Vector3(0, 0, -720), 60)); yield return Shot(name);
            }
            Say("Finished. Errors: " + errors); Application.logMessageReceived -= Heard; UnityEditor.EditorApplication.isPlaying = false;
        }
        void OnGUI() { if (map && Game.I && Game.I.hero != null) MapView.Draw(Game.I.hero.pos, Game.I.hero.a); }
        void OnDestroy() { UnityEditor.ShaderUtil.allowAsyncCompilation = true; QualitySettings.shadowDistance = 60; }
    }
}
#endif
