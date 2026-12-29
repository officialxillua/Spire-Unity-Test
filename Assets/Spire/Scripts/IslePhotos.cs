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
        IEnumerator Shot(string n) { yield return new WaitForEndOfFrame(); var t = ScreenCapture.CaptureScreenshotAsTexture(n.StartsWith("d_") ? 2 : 1); File.WriteAllBytes(Dir + "/" + n + ".jpg", t.EncodeToJPG(92)); Destroy(t); yield return null; }
        IEnumerator Start()
        {
            Directory.CreateDirectory(Dir); File.WriteAllText(Dir + "/report.txt", ""); errors = 0; seen.Clear(); Application.logMessageReceived += Heard; Application.runInBackground = true; QualitySettings.vSyncCount = 0; In.Robot = true; Up(); var G = Game.I;
            int cls = Array.FindIndex(DB.Classes, c => c.id == "dance"); if (cls >= 0) G.Choose(cls, true); G.ToCity(true); yield return Wait(5); var city = GameObject.Find("City"); if (!city) { Say("No city"); yield break; } var far = city.transform.Find("Great tower"); if (far) far.gameObject.SetActive(false); foreach (Transform c in city.transform) if (c.name == "Great tower") c.gameObject.SetActive(false);
            UnityEditor.ShaderUtil.allowAsyncCompilation = false; if (!Isle.I) try { Isle.Build(city.transform); } catch (Exception e) { Say("ERROR " + e); UnityEditor.EditorApplication.isPlaying = false; yield break; } QualitySettings.shadowDistance = 110; Say(Isle.I.Report + " at " + Screen.width + " x " + Screen.height); yield return Wait(30);
            var f = Dir + "/shots.txt"; var lines = File.Exists(f) ? File.ReadAllLines(f) : new string[0]; var o = System.Globalization.CultureInfo.InvariantCulture; var P = G.hero;
            foreach (var line in lines)
            {
                // name | hero x z yaw | camera x y z (over the ground if y starts with +) | looks at x y z | field of view
                var q = line.Split('|'); if (q.Length < 2) continue; string name = q[0].Trim(); Func<int, string[]> part = i => i < q.Length ? q[i].Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries) : new string[0]; Func<string, float> num = s => float.Parse(s, o); Up();
                if (name.StartsWith("map")) { var m = part(1); P.pos = new Vector3(num(m[0]), 0, num(m[1])); P.a = num(m[2]) * Mathf.Deg2Rad; MapView.Zoom = num(m[3]); MapView.Show(true, P.pos); if (m.Length > 5) MapView.At = MapView.Sheet(num(m[4]), num(m[5])); map = true; Cam.Watch = C => { }; yield return Wait(4); yield return Shot(name); map = MapView.Open = false; Cam.Watch = null; continue; }
                // what the player does himself: M for the map and again to close it, a level of the Spire and back
                if (name.StartsWith("mkey")) { Cam.Watch = null; In.RDown[(int)Act.Map] = true; yield return null; In.RDown[(int)Act.Map] = false; yield return Wait(6); yield return Shot(name); Say(name + ": map open " + MapView.Open); In.RDown[(int)Act.Map] = true; yield return null; In.RDown[(int)Act.Map] = false; yield return Wait(2); Say(name + ": map open " + MapView.Open); continue; }
                // through the gate with the hero's own moves: walking, running, dashing, the fast running and the gliding of dev mode, out and in, in the middle and at both sides
                if (name.StartsWith("gate_moves"))
                {
                    Cam.Watch = null; Time.captureDeltaTime = 1 / 24f; string[] how = { "walk", "run", "dash", "dev run", "dev glide", "jump" }; int good = 0, all = 0; float cam = 99;
                    for (int m = 0; m < how.Length; m++) foreach (float x0 in new[] { -6f, -3f, 0f, 3f, 6f }) for (int d = 0; d < 2; d++)
                    {
                        Up(); Dev.Fly = 0; Dev.Run = 1; P.pos = new Vector3(x0, 0, d == 0 ? -48 : -104); P.a = Cam.Yaw = d == 0 ? Mathf.PI : 0; Cam.Pitch = .16f; yield return null; Dev.Run = m == 3 ? 3 : 1; Dev.Fly = m == 4 ? 1 : 0; int i = 0; bool ok = false; float gone = P.pos.z;
                        for (; i < 24 * 16 && !ok; i++) { Up(); In.RHeld[(int)Act.Fwd] = true; if (m > 0) In.RHeld[(int)Act.Sprint] = true; if (m == 2 && i % 16 == 0) In.RDown[(int)Act.Dodge] = true; if (m == 5 && i % 24 == 0) In.RDown[(int)Act.Jump] = true; yield return null; gone = P.pos.z; ok = d == 0 ? gone < -101 : gone > -50; if (i > 20) cam = Mathf.Min(cam, (Cam.C.transform.position - P.pos).magnitude); }
                        all++; if (ok) good++; else Say("GATE stuck: " + how[m] + (d == 0 ? " out" : " in") + " from x " + x0 + " ended at " + P.pos);
                    }
                    Dev.Fly = 0; Dev.Run = 1; Up(); Time.captureDeltaTime = 0; Say("gate moves: " + good + " of " + all + " got through, the camera never came nearer than " + cam.ToString("0.0") + " m"); continue;
                }
                if (name.StartsWith("fight")) { Cam.Watch = null; long m0 = UnityEngine.Profiling.Profiler.GetTotalAllocatedMemoryLong() >> 20; var from = P.pos; G.Enter(1); yield return Wait(90); yield return Shot(name + "_in"); float b0 = Time.realtimeSinceStartup; G.ToCity(); yield return null; Say(name + ": back in " + ((Time.realtimeSinceStartup - b0) * 1000).ToString("0") + " ms, from " + from + " to " + G.hero.pos + ", memory " + m0 + " then " + (UnityEngine.Profiling.Profiler.GetTotalAllocatedMemoryLong() >> 20) + " MB"); P = G.hero; yield return Wait(60); yield return Shot(name + "_back"); continue; }
                // what costs how much here: one thing after another is left out
                if (name.StartsWith("cost"))
                {
                    var e2 = part(2); var l2 = part(3); Func<string[], Vector3> at2 = q2 => { float x = num(q2[0]), z = num(q2[2]); return new Vector3(x, q2[1].StartsWith("+") ? Isle.I.Floor(x, z) + num(q2[1].Substring(1)) : num(q2[1]), z); }; var E2 = at2(e2); var L2 = at2(l2); P.pos = E2; Cam.Watch = C => { C.fieldOfView = 60; C.transform.position = E2; C.transform.LookAt(L2); }; Isle.I.Jumped = true; yield return Wait(120); var sun = RenderSettings.sun; var sh = sun ? sun.shadows : LightShadows.None; string[] what = { "all", "no shadows", "no trees", "no grass", "no crops", "no models", "no post", "half size" }; var models = Isle.I.transform.Find("Models"); var post = Cam.C.GetComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>(); var rp = (UnityEngine.Rendering.Universal.UniversalRenderPipelineAsset)UnityEngine.Rendering.GraphicsSettings.currentRenderPipeline; float rs = rp.renderScale; bool pp = post && post.renderPostProcessing;
                    for (int m = 0; m < what.Length; m++)
                    {
                        if (sun) sun.shadows = m == 1 ? LightShadows.None : sh; Isle.Off = m == 2 ? 1 : m == 3 ? 2 : m == 4 ? 4 : 0; models.gameObject.SetActive(m != 5); if (post) post.renderPostProcessing = m != 6 && pp; rp.renderScale = m == 7 ? .5f : rs; yield return Wait(40);
                        float t1 = Time.realtimeSinceStartup; int n1 = Time.frameCount; double cpu = 0, gpu = 0, rt = 0; int k = 0; var ft = new FrameTiming[1]; for (int f2 = 0; f2 < 90; f2++) { FrameTimingManager.CaptureFrameTimings(); yield return null; if (FrameTimingManager.GetLatestTimings(1, ft) > 0) { cpu += ft[0].cpuMainThreadFrameTime; rt += ft[0].cpuRenderThreadFrameTime; gpu += ft[0].gpuFrameTime; k++; } }
                        Say(name + " " + what[m] + ": " + ((Time.realtimeSinceStartup - t1) / (Time.frameCount - n1) * 1000).ToString("0.00") + " ms a picture, main " + (cpu / Mathf.Max(1, k)).ToString("0.00") + ", render " + (rt / Mathf.Max(1, k)).ToString("0.00") + ", card " + (gpu / Mathf.Max(1, k)).ToString("0.00") + ", " + UnityEditor.UnityStats.triangles / 1000 + "k triangles, " + UnityEditor.UnityStats.drawCalls + " draws, " + UnityEditor.UnityStats.setPassCalls + " set, " + UnityEditor.UnityStats.shadowCasters + " casters");
                    }
                    { var all = new List<Unity.Profiling.LowLevel.Unsafe.ProfilerRecorderHandle>(); Unity.Profiling.LowLevel.Unsafe.ProfilerRecorderHandle.GetAvailable(all); var R = new List<KeyValuePair<string, Unity.Profiling.ProfilerRecorder>>(); if (sun) sun.shadows = sh; Isle.Off = 0; models.gameObject.SetActive(true); rp.renderScale = rs; if (post) post.renderPostProcessing = pp;
                    foreach (var hd in all) { var ds = Unity.Profiling.LowLevel.Unsafe.ProfilerRecorderHandle.GetDescription(hd); if (ds.UnitType != Unity.Profiling.ProfilerMarkerDataUnit.TimeNanoseconds) continue; R.Add(new KeyValuePair<string, Unity.Profiling.ProfilerRecorder>(ds.Name, Unity.Profiling.ProfilerRecorder.StartNew(ds.Category, ds.Name, 60))); }
                    yield return Wait(70); var T = new List<KeyValuePair<double, string>>(); foreach (var kv in R) { double sum = 0; for (int f3 = 0; f3 < kv.Value.Count; f3++) sum += kv.Value.GetSample(f3).Value; if (kv.Value.Count > 0) T.Add(new KeyValuePair<double, string>(sum / kv.Value.Count / 1e6, kv.Key)); kv.Value.Dispose(); } T.Sort((x1, x2) => x2.Key.CompareTo(x1.Key)); string line2 = ""; for (int f4 = 0; f4 < 60 && f4 < T.Count; f4++) line2 += "\n    " + T[f4].Key.ToString("0.000") + " " + T[f4].Value; Say(name + " markers:" + line2); }
                    if (sun) sun.shadows = sh; Isle.Off = 0; models.gameObject.SetActive(true); if (post) post.renderPostProcessing = pp; rp.renderScale = rs; continue;
                }
                var h = part(1); if (name.StartsWith("walk")) { P.pos = new Vector3(num(h[0]), 0, num(h[1])); Cam.Yaw = P.a = num(h[2]) * Mathf.Deg2Rad; Cam.Pitch = .12f; Cam.Watch = null; float secs = num(h[3]); int shots = (int)num(h[4]); yield return Wait(20); Time.captureDeltaTime = 1 / 30f; int all = (int)(secs * 30); Cam.Watch = C => { }; for (int i = 0; i < all; i++) { Up(); In.RHeld[(int)Act.Fwd] = In.RHeld[(int)Act.Sprint] = true; if (i % (all / shots) == all / shots - 1) yield return Shot(name + "_" + (i * shots / all)); else yield return null; } Time.captureDeltaTime = 0; Up(); Say(name + ": now at " + P.pos); continue; }
                if (h.Length > 2) { P.pos = new Vector3(num(h[0]), 0, num(h[1])); P.a = num(h[2]) * Mathf.Deg2Rad; }
                var c = part(2); var l = part(3); Func<string[], Vector3> at = s => { float x = num(s[0]), z = num(s[2]); return new Vector3(x, s[1].StartsWith("+") ? Isle.I.Floor(x, z) + num(s[1].Substring(1)) : num(s[1]), z); }; var eye = at(c); var to = at(l); float fov = part(4).Length > 0 ? num(part(4)[0]) : 50; Cam.Watch = C => { C.fieldOfView = fov; C.transform.position = eye; C.transform.LookAt(to); }; Isle.I.Jumped = true; yield return Wait(12); Isle.I.Jumped = true; yield return Wait(12); if (name.Contains("gate")) { float w = Time.time + 2; while (Time.time < w) yield return null; } float t0 = Time.realtimeSinceStartup; int n0 = Time.frameCount; yield return Wait(40); Say(name + ": " + ((Time.frameCount - n0) / (Time.realtimeSinceStartup - t0)).ToString("0") + " pictures a second, " + UnityEditor.UnityStats.triangles / 1000 + " thousand triangles, " + Isle.I.LeavesNow + " leaves in the air"); if (name.Contains("tower")) Say(Isle.I.Look(new Vector3(0, 0, -720), 60)); yield return Shot(name);
            }
            Say("Finished. Errors: " + errors); Application.logMessageReceived -= Heard; UnityEditor.EditorApplication.isPlaying = false;
        }
        void OnGUI() { if (map && Game.I && Game.I.hero != null) MapView.Draw(Game.I.hero.pos, Game.I.hero.a); }
        void OnDestroy() { UnityEditor.ShaderUtil.allowAsyncCompilation = true; QualitySettings.shadowDistance = 60; }
    }
}
#endif
