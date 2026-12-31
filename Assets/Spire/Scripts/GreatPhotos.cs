// Pictures of the great tower in the running game: menu Spire > Pictures of the great tower. Into "Self-test/greattower", with a report. It never touches saved progress.
#if UNITY_EDITOR
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace SpireTest
{
    public class GreatPhotos : MonoBehaviour
    {
        public const string Flag = "Temp/spire-great"; const string Dir = "Self-test/greattower"; static int errors; static readonly HashSet<string> seen = new HashSet<string>();
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Begin() { if (!File.Exists(Flag) || Game.I == null) return; File.Delete(Flag); new GameObject("Tower photos").AddComponent<GreatPhotos>(); }
        [UnityEditor.MenuItem("Spire/Pictures of the great tower", priority = 28)] static void Run() { if (Application.isPlaying) return; File.WriteAllText(Flag, ""); UnityEditor.EditorApplication.ExecuteMenuItem("Spire/Open the test"); UnityEditor.EditorApplication.isPlaying = true; }
        static void Say(string s) { File.AppendAllText(Dir + "/report.txt", s + "\n"); }
        static void Heard(string s, string stack, LogType t) { if (t == LogType.Log && !s.StartsWith("Spire: the great") || t == LogType.Warning && !s.StartsWith("Spire")) return; if (t != LogType.Log && t != LogType.Warning) errors++; if (seen.Count < 30 && seen.Add(s)) Say(t + " " + s + "\n" + (t == LogType.Log ? "" : stack)); }
        static IEnumerator Snap(string n) { yield return new WaitForEndOfFrame(); var t = ScreenCapture.CaptureScreenshotAsTexture(1); File.WriteAllBytes(Dir + "/" + n + ".jpg", t.EncodeToJPG(88)); Destroy(t); yield return null; }
        static IEnumerator Wait(int n) { for (int i = 0; i < n; i++) yield return null; }
        static void Look(string s) { var f = System.Array.ConvertAll(s.Split(' '), t => float.Parse(t, System.Globalization.CultureInfo.InvariantCulture)); Vector3 a = new Vector3(f[0], f[1], f[2]), b = new Vector3(f[3], f[4], f[5]); Cam.Watch = c => { c.transform.position = a; c.transform.LookAt(b); c.fieldOfView = 60; }; }
        IEnumerator Start()
        {
            Directory.CreateDirectory(Dir); File.WriteAllText(Dir + "/report.txt", ""); Application.logMessageReceived += Heard; Application.runInBackground = true; In.Robot = true; var G = Game.I; G.Choose(System.Array.FindIndex(DB.Classes, c => c.id == "dance"), true); G.ToCity(true); yield return Wait(90); Menus.Force = true; Weather.FixKind = 0; Weather.FixHour = 11;
            var up = Isle.I ? Isle.I.transform.Find("Great tower, new") : null; Say("tower on " + GreatTower.On + ", built " + (up ? up.childCount + " things" : "NO") + "\n" + (Isle.I ? Isle.I.Report : "no island")); G.hero.pos = new Vector3(2, 0, -630);
            // far off, from the way to it, before the door, its back, the rings, the balconies, the crown
            var spots = new[] { "0 60 -150 0 900 -864", "-40 14 -330 0 420 -864", "4 2.2 -628 0 34 -700", "0 14 -600 0 150 -864", "0 4 -643 0 9 -704", "20 22 -634 0 3 -682", "-250 60 -700 0 160 -864", "60 30 -1160 0 150 -864", "0 330 -480 0 430 -864", "120 215 -690 20 205 -752", "-190 6 -770 -128 14 -815", "0 1180 -500 0 1140 -864", "0 2700 -300 0 2690 -864", "900 700 1500 0 1100 -864", "0 3 -100 0 400 -864" };
            foreach (int s in new[] { 3, 5, 8, 9 }) { Look(spots[s]); yield return Wait(200); } /* the editor first makes the shaders ready */ for (int s = 0; s < spots.Length; s++) { Look(spots[s]); yield return Wait(70); yield return Snap("a" + s.ToString("00")); }
            Look(spots[8]); yield return Wait(240); yield return Snap("spin"); Weather.FixHour = 23; yield return Wait(200); foreach (int s in new[] { 0, 3, 5, 8 }) { Look(spots[s]); yield return Wait(60); yield return Snap("n" + s); } Weather.FixHour = 11; yield return Wait(100);
            // on foot: under the arch, over the star, up the steps to the door, then round the foot
            Cam.Watch = null; string way = ""; var p = new Vector3(0, 0, -640); int k = 0; foreach (var to in new[] { new Vector3(0, 0, -680), new Vector3(0, 0, -704), new Vector3(10, 0, -689), new Vector3(17, 0, -668), new Vector3(40, 0, -665), new Vector3(110, 0, -705), new Vector3(165, 0, -780), new Vector3(160, 0, -900), new Vector3(0, 0, -1016) })
            {
                float stuck = 0; for (int i = 0; i < 1500 && new Vector2(to.x - p.x, to.z - p.z).magnitude > 1; i++) { var d = to - p; d.y = 0; d.Normalize(); var was = p; p += d * .14f; G.Keep(ref p); G.hero.pos = p; G.hero.a = Mathf.Atan2(d.x, d.z); Cam.Yaw = G.hero.a; Cam.Pitch = .10f; if ((p - was).magnitude < .02f) stuck++; if (i % 3 == 0) yield return null; } way += " (" + p.x.ToString("0.0") + " " + p.y.ToString("0.00") + " " + p.z.ToString("0.0") + " stuck " + stuck + ")"; yield return Wait(20); yield return Snap("w" + k++);
            }
            Say("on foot:" + way); float least = 1e9f; for (int q = 0; q < 72; q++) { float w = q * 5 * Mathf.Deg2Rad; p = new Vector3(Mathf.Sin(w) * 175, 0, -864 + Mathf.Cos(w) * 175); for (int i = 0; i < 700; i++) { var d = new Vector3(0, 0, -864) - p; d.y = 0; p += d.normalized * .14f; G.Keep(ref p); } least = Mathf.Min(least, new Vector2(p.x, p.z + 864).magnitude); } Say("walking straight at the tower from 72 sides one comes no nearer than " + least.ToString("0.0") + " m to its middle");
            // how fast: the same eye with the tower and without it
            QualitySettings.vSyncCount = 0; Application.targetFrameRate = -1; foreach (var s in new[] { 0, 3, 5 }) { Look(spots[s]); for (int o = 0; o < 2; o++) { if (up) up.gameObject.SetActive(o == 0); yield return Wait(60); float t0 = Time.realtimeSinceStartup; yield return Wait(150); Say("spot " + s + (o == 0 ? " with" : " without") + " the tower: " + ((Time.realtimeSinceStartup - t0) / 150 * 1000).ToString("0.0") + " ms a picture"); } if (up) up.gameObject.SetActive(true); }
            Say("Errors " + errors + "\nfinished"); Cam.Watch = null; Weather.FixKind = -1; Weather.FixHour = -1; Menus.Force = false; In.Robot = false; UnityEditor.EditorApplication.isPlaying = false;
        }
    }
}
#endif
