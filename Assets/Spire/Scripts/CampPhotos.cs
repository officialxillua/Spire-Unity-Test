// Pictures of the camps and of the wizard tower: menu Spire > Pictures of the camps. The views stand in "Self-test/camps/list.txt" (name, from x y z, to x y z), the pictures and a report beside it. It never touches saved progress.
#if UNITY_EDITOR
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace SpireTest
{
    public class CampPhotos : MonoBehaviour
    {
        public const string Flag = "Temp/spire-camps"; const string Dir = "Self-test/camps"; static int errors; static readonly HashSet<string> seen = new HashSet<string>();
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Begin() { if (!File.Exists(Flag) || Game.I == null) return; File.Delete(Flag); new GameObject("Camp photos").AddComponent<CampPhotos>(); }
        [UnityEditor.MenuItem("Spire/Pictures of the camps", priority = 30)] static void Run() { if (Application.isPlaying) return; File.WriteAllText(Flag, ""); UnityEditor.EditorApplication.ExecuteMenuItem("Spire/Open the test"); UnityEditor.EditorApplication.isPlaying = true; }
        static void Say(string s) { File.AppendAllText(Dir + "/report.txt", s + "\n"); }
        static void Heard(string s, string stack, LogType t) { if ((t == LogType.Log || t == LogType.Warning) && !s.StartsWith("Spire")) return; if (t != LogType.Log && t != LogType.Warning) errors++; if (seen.Count < 40 && seen.Add(s)) Say(t + " " + s + "\n" + (t == LogType.Log ? "" : stack)); }
        static IEnumerator Snap(string n) { yield return new WaitForEndOfFrame(); var t = ScreenCapture.CaptureScreenshotAsTexture(1); File.WriteAllBytes(Dir + "/" + n + ".jpg", t.EncodeToJPG(90)); Destroy(t); yield return null; }
        static IEnumerator Wait(int n) { for (int i = 0; i < n; i++) yield return null; }
        // from one place straight to another, as a hero walks: how near does he come, and where is he held up
        static string Walk(Vector3 a, Vector3 b) { var p = a; Game.I.Keep(ref p); float best = 1e9f; for (int i = 0; i < 4000; i++) { var d = new Vector3(b.x - p.x, 0, b.z - p.z); float m = d.magnitude; best = Mathf.Min(best, m); if (m < .5f) return "arrives after " + (i * .1f).ToString("0") + " m, height " + p.y.ToString("0.00"); var q = p + d / m * .1f; Game.I.Keep(ref q); if ((q - p).sqrMagnitude < 1e-6f) break; p = q; } return "is held up at " + p.x.ToString("0.0") + " " + p.y.ToString("0.0") + " " + p.z.ToString("0.0") + ", " + best.ToString("0.0") + " m short"; }
        IEnumerator Start()
        {
            Directory.CreateDirectory(Dir); File.WriteAllText(Dir + "/report.txt", ""); Application.logMessageReceived += Heard; Application.runInBackground = true; In.Robot = true; var G = Game.I; G.Choose(System.Array.FindIndex(DB.Classes, c => c.id == "dance"), true); G.ToCity(true); yield return Wait(90); Menus.Force = true; Weather.FixKind = 0; Weather.FixHour = 11;
            Say("camps " + Camps.On + ", " + Isle.I.Report); foreach (var l in File.ReadAllLines(Dir + "/list.txt"))
            {
                var w = l.Trim().Split(' '); if (w.Length < 7 || w[0].StartsWith("#")) continue; System.Func<int, float> f = k => float.Parse(w[k], System.Globalization.CultureInfo.InvariantCulture); Vector3 a = new Vector3(f(1), f(2), f(3)), b = new Vector3(f(4), f(5), f(6));
                if (w[0] == "walk") { Say("from " + a + " to " + b + ": " + Walk(a, b)); continue; } if (w[0] == "hour") { Weather.FixHour = a.x; yield return Wait(20); continue; }
                G.hero.pos = new Vector3(a.x, 0, a.z); G.Keep(ref G.hero.pos); if (w.Length > 7) G.hero.pos = new Vector3(f(7), 0, f(8)); Cam.Watch = c => { c.transform.position = a; c.transform.LookAt(b); c.fieldOfView = 60; }; yield return Wait(30);
                for (int i = 0; i < 1500; i++) { bool busy = false; if (Camps.On) foreach (var s in Camps.All) { float d = new Vector2(s.x - a.x, s.z - a.z).magnitude; if (d < 160 && s.state < 4 || d < 800 && s.state < 2) busy = true; } if (!busy) break; yield return null; } yield return Wait(50); yield return Snap(w[0]);
            }
            Say("Errors " + errors + "\nfinished"); Cam.Watch = null; Weather.FixKind = -1; Weather.FixHour = -1; Menus.Force = false; In.Robot = false; UnityEditor.EditorApplication.isPlaying = false;
        }
    }
}
#endif
