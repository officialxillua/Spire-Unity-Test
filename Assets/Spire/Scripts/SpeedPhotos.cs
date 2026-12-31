// What the palace and the great tower cost: menu Spire > Speed of palace and tower. The same views every time, how many triangles and how long a picture takes, with and without the two. Into "Self-test/speed". It never touches saved progress.
#if UNITY_EDITOR
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace SpireTest
{
    public class SpeedPhotos : MonoBehaviour
    {
        public const string Flag = "Temp/spire-speed"; const string Dir = "Self-test/speed"; static int errors; static readonly HashSet<string> seen = new HashSet<string>();
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Begin() { if (!File.Exists(Flag) || Game.I == null) return; File.Delete(Flag); new GameObject("Speed photos").AddComponent<SpeedPhotos>(); }
        [UnityEditor.MenuItem("Spire/Speed of palace and tower", priority = 29)] static void Run() { if (Application.isPlaying) return; File.WriteAllText(Flag, ""); UnityEditor.EditorApplication.ExecuteMenuItem("Spire/Open the test"); UnityEditor.EditorApplication.isPlaying = true; }
        static void Say(string s) { File.AppendAllText(Dir + "/report.txt", s + "\n"); }
        static void Heard(string s, string stack, LogType t) { if (t == LogType.Log && !s.StartsWith("Spire: the great") && !s.StartsWith("Spire: the palace") || t == LogType.Warning && !s.StartsWith("Spire")) return; if (t != LogType.Log && t != LogType.Warning) errors++; if (seen.Count < 30 && seen.Add(s)) Say(t + " " + s + "\n" + (t == LogType.Log ? "" : stack)); }
        static IEnumerator Snap(string n) { yield return new WaitForEndOfFrame(); var t = ScreenCapture.CaptureScreenshotAsTexture(1); File.WriteAllBytes(Dir + "/" + n + ".jpg", t.EncodeToJPG(94)); Destroy(t); yield return null; }
        static IEnumerator Wait(int n) { for (int i = 0; i < n; i++) yield return null; }
        IEnumerator Start()
        {
            Directory.CreateDirectory(Dir); File.WriteAllText(Dir + "/report.txt", ""); Application.logMessageReceived += Heard; Application.runInBackground = true; In.Robot = true; var G = Game.I; G.Choose(System.Array.FindIndex(DB.Classes, c => c.id == "dance"), true); G.ToCity(true); yield return Wait(90); Menus.Force = true; Weather.FixKind = 0; Weather.FixHour = 11; QualitySettings.vSyncCount = 0; Application.targetFrameRate = -1;
            var both = new[] { Isle.I.transform.Find("Palace"), Isle.I.transform.Find("Great tower, new") }; Say("palace " + (both[0] ? "yes" : "NO") + ", tower " + (both[1] ? "yes" : "NO"));
            var spots = new[] { "street 0 2.2 128 0 24 195", "court 0 6.4 170 0 22 200", "wing 46 6.3 190 30 9 205", "basin 13 2 147 24 3.4 160", "square 0 6 40 0 32 200", "meadow 0 20 -150 0 40 200", "behind 0 78 345 0 22 215", "tower_far 0 60 -150 0 900 -864", "tower_road -40 14 -330 0 420 -864", "tower_arch 4 2.2 -628 0 34 -700", "tower_gate 0 14 -600 0 150 -864", "tower_foot -190 6 -770 -128 14 -815", "tower_ring 0 330 -480 0 430 -864", "tower_city 0 3 -100 0 400 -864", "tower_high 0 1180 -500 0 1140 -864", "gate_top 0 60 -640 0 98 -716", "gate_side -30 8 -676 14 84 -716", "court_near 9 3 -650 -14 12 -690", "foot_back 60 4 -1040 20 60 -960", "side_near 120 5 -740 96 90 -778", "ring_under 60 380 -650 -40 440 -760", "walk_in 46 6.3 196 38 10 230", "walk_out 52 6.3 200 20 9 190", "gallery 0 42 172 14 50 214", "roofs 60 40 170 40 34 215", "back 30 8 262 0 40 224" };
            var tris = Unity.Profiling.ProfilerRecorder.StartNew(Unity.Profiling.ProfilerCategory.Render, "Triangles Count"); var draws = Unity.Profiling.ProfilerRecorder.StartNew(Unity.Profiling.ProfilerCategory.Render, "Draw Calls Count");
            // round 0: the editor first makes the shaders ready
            for (int round = 0; round < 2; round++) foreach (var spot in spots)
            {
                var w = spot.Split(' '); System.Func<int, float> f = k => float.Parse(w[k], System.Globalization.CultureInfo.InvariantCulture); Vector3 a = new Vector3(f(1), f(2), f(3)), b = new Vector3(f(4), f(5), f(6)); G.hero.pos = new Vector3(3, 0, a.z < -400 ? -640 : 100); Cam.Watch = c => { c.transform.position = a; c.transform.LookAt(b); c.fieldOfView = 60; }; yield return Wait(round == 0 ? 40 : 60); if (round == 0) continue; yield return Snap(w[0]);
                string line = w[0].PadRight(12); for (int o = 0; o < 2; o++)
                {
                    foreach (var t in both) if (t) t.gameObject.SetActive(o == 0); yield return Wait(30); float t0 = Time.realtimeSinceStartup; long tri = 0, bat = 0; for (int i = 0; i < 120; i++) { yield return null; tri += tris.LastValue; bat += draws.LastValue; } line += (o == 0 ? " with " : " | without ") + (tri / 120000) + " thousand triangles, " + bat / 120 + " draws, " + ((Time.realtimeSinceStartup - t0) / 120 * 1000).ToString("0.00") + " ms";
                }
                foreach (var t in both) if (t) t.gameObject.SetActive(true); Say(line);
            }
            tris.Dispose(); draws.Dispose(); Say("Errors " + errors + "\nfinished"); Cam.Watch = null; Weather.FixKind = -1; Weather.FixHour = -1; Menus.Force = false; In.Robot = false; UnityEditor.EditorApplication.isPlaying = false;
        }
    }
}
#endif
