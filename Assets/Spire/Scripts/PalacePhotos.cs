// Pictures of the palace and its wall in the running game: menu Spire > Pictures of the palace. Into "Self-test/palace", with a report. It never touches saved progress.
#if UNITY_EDITOR
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace SpireTest
{
    public class PalacePhotos : MonoBehaviour
    {
        public const string Flag = "Temp/spire-palace"; const string Dir = "Self-test/palace"; static int errors; static readonly HashSet<string> seen = new HashSet<string>();
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Begin() { if (!File.Exists(Flag) || Game.I == null) return; File.Delete(Flag); new GameObject("Palace photos").AddComponent<PalacePhotos>(); }
        [UnityEditor.MenuItem("Spire/Pictures of the palace", priority = 27)] static void Run() { if (Application.isPlaying) return; File.WriteAllText(Flag, ""); UnityEditor.EditorApplication.ExecuteMenuItem("Spire/Open the test"); UnityEditor.EditorApplication.isPlaying = true; }
        static void Say(string s) { File.AppendAllText(Dir + "/report.txt", s + "\n"); }
        static void Heard(string s, string stack, LogType t) { if (t == LogType.Log && !s.StartsWith("Spire: the palace") || t == LogType.Warning && !s.StartsWith("Spire")) return; if (t != LogType.Log && t != LogType.Warning) errors++; if (seen.Count < 30 && seen.Add(s)) Say(t + " " + s + "\n" + (t == LogType.Log ? "" : stack)); }
        static IEnumerator Snap(string n) { yield return new WaitForEndOfFrame(); var t = ScreenCapture.CaptureScreenshotAsTexture(1); File.WriteAllBytes(Dir + "/" + n + ".jpg", t.EncodeToJPG(88)); Destroy(t); yield return null; }
        static IEnumerator Wait(int n) { for (int i = 0; i < n; i++) yield return null; }
        IEnumerator Start()
        {
            Directory.CreateDirectory(Dir); File.WriteAllText(Dir + "/report.txt", ""); Application.logMessageReceived += Heard; Application.runInBackground = true; In.Robot = true; var G = Game.I; G.Choose(System.Array.FindIndex(DB.Classes, c => c.id == "dance"), true); G.ToCity(true); yield return Wait(90); Menus.Force = true; Weather.FixKind = 0; Weather.FixHour = 11;
            var up = Isle.I ? Isle.I.transform.Find("Palace") : null; Say("palace on " + Palace.On + ", built " + (up ? up.childCount + " things" : "NO") + "\n" + (Isle.I ? Isle.I.Report : "no island"));
            // from the eye of a bird, along the wall, from the street
            var spots = new[] { "0 14 96 0 32 200", "0 2.2 128 0 24 195", "-105 62 118 0 18 208", "105 70 300 0 18 205", "0 78 345 0 22 215", "-92 7 262 -58 10 232", "-88 9 128 -56 14 150", "40 24 120 62 12 165", "0 6.4 170 0 22 200", "-28 7 172 -40 11 200", "13 2 147 24 3.4 160", "5.5 25 184 8 23 202", "46 6.3 190 30 9 205", "0 6.5 246 30 10 225", "-66 20 160 -40 6 170" };
            for (int s = 0; s < spots.Length; s++) { var f = System.Array.ConvertAll(spots[s].Split(' '), t => float.Parse(t, System.Globalization.CultureInfo.InvariantCulture)); Vector3 a = new Vector3(f[0], f[1], f[2]), b = new Vector3(f[3], f[4], f[5]); G.hero.pos = new Vector3(0, 0, 120); Cam.Watch = c => { c.transform.position = a; c.transform.LookAt(b); c.fieldOfView = 60; }; yield return Wait(50); yield return Snap("a" + s.ToString("00")); }
            Weather.FixHour = 23; yield return Wait(200); foreach (int s in new[] { 1, 8 }) { var f = System.Array.ConvertAll(spots[s].Split(' '), t => float.Parse(t, System.Globalization.CultureInfo.InvariantCulture)); Vector3 a = new Vector3(f[0], f[1], f[2]), b = new Vector3(f[3], f[4], f[5]); G.hero.pos = new Vector3(0, 0, s == 8 ? 172 : 128); Cam.Watch = c => { c.transform.position = a; c.transform.LookAt(b); c.fieldOfView = 60; }; yield return Wait(60); yield return Snap("n" + s); } Weather.FixHour = 11; yield return Wait(100);
            // on foot, through the eye of the game: up the stairs, to the door, round the court. Each step is put right by the rules of the place, as if one walked
            Cam.Watch = null; string way = ""; var p = new Vector3(1, 0, 138); int k = 0; foreach (var to in new[] { new Vector3(1, 0, 158), new Vector3(1, 0, 194), new Vector3(4.5f, 0, 199.6f), new Vector3(24, 0, 197.8f), new Vector3(42.5f, 0, 197), new Vector3(43.5f, 0, 180), new Vector3(41, 0, 168), new Vector3(56, 0, 168), new Vector3(55.8f, 0, 225), new Vector3(40, 0, 225), new Vector3(0, 0, 246), new Vector3(-40, 0, 225) })
            {
                float stuck = 0; for (int i = 0; i < 900 && (new Vector2(to.x - p.x, to.z - p.z)).magnitude > 1; i++) { var d = to - p; d.y = 0; d.Normalize(); var was = p; p += d * .12f; G.Keep(ref p); G.hero.pos = p; G.hero.a = Mathf.Atan2(d.x, d.z); Cam.Yaw = G.hero.a; Cam.Pitch = .16f; if ((p - was).magnitude < .02f) stuck++; if (i % 2 == 0) yield return null; } way += " (" + p.x.ToString("0.0") + " " + p.y.ToString("0.0") + " " + p.z.ToString("0.0") + " outside " + Isle.Outside(p) + " stuck " + stuck + ")"; yield return Wait(20); yield return Snap("w" + k++);
            }
            Say("on foot:" + way); p = new Vector3(-80, 0, 200); G.Keep(ref p); Say("outside the wall one stands at " + p); for (int i = 0; i < 60; i++) { p.x += .3f; G.Keep(ref p); } Say("walking at the wall one comes to " + p);
            // how fast: the same eye with the palace and without it
            Time.captureDeltaTime = 0; QualitySettings.vSyncCount = 0; Application.targetFrameRate = -1; foreach (var s in new[] { 1, 8 }) { var f = System.Array.ConvertAll(spots[s].Split(' '), t => float.Parse(t, System.Globalization.CultureInfo.InvariantCulture)); Vector3 a = new Vector3(f[0], f[1], f[2]), b = new Vector3(f[3], f[4], f[5]); Cam.Watch = c => { c.transform.position = a; c.transform.LookAt(b); c.fieldOfView = 60; }; for (int o = 0; o < 2; o++) { if (up) up.gameObject.SetActive(o == 0); yield return Wait(60); float t0 = Time.realtimeSinceStartup; yield return Wait(150); Say("spot " + s + (o == 0 ? " with" : " without") + " the palace: " + ((Time.realtimeSinceStartup - t0) / 150 * 1000).ToString("0.0") + " ms a picture"); } if (up) up.gameObject.SetActive(true); }
            Say("Errors " + errors + "\nfinished"); Cam.Watch = null; Weather.FixKind = -1; Weather.FixHour = -1; Menus.Force = false; In.Robot = false; UnityEditor.EditorApplication.isPlaying = false;
        }
    }
}
#endif
