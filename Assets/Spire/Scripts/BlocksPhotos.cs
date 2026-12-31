#if UNITY_EDITOR
// What the city costs: whole, in blocks (Blocks.cs), and not drawn at all, from the same places. For the menu Spire > Pictures of the rooms, word "waltztown". Pictures of both while the time stands still, and how far they differ.
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace SpireTest
{
    public static class BlocksPhotos
    {
        // what else there is to save: each part of the outside switched off by itself, from places in the city and one in the meadow. Word "waltzwhere"
        internal static IEnumerator Where(Action<string> say)
        {
            var G = Game.I; float cap = Time.captureDeltaTime; int sync = QualitySettings.vSyncCount, limit = Application.targetFrameRate; Time.captureDeltaTime = 0; QualitySettings.vSyncCount = 0; Application.targetFrameRate = -1; G.hero.pos = new Vector3(0, 0, 14); yield return CrimsonPhotos.Wait(60);
            var tris = Unity.Profiling.ProfilerRecorder.StartNew(Unity.Profiling.ProfilerCategory.Render, "Triangles Count"); var draws = Unity.Profiling.ProfilerRecorder.StartNew(Unity.Profiling.ProfilerCategory.Render, "Draw Calls Count"); var ft = new FrameTiming[1]; var names = new[] { "all", "no trees", "no meadow", "no crops", "no leaves", "none of the four", "no screen texts", "no sun shadow", "all again" }; var spots = new[] { "fountain_north 0 2.4 14 0 2 -40", "fountain_south 0 2.4 -14 0 2 40", "gate_in 0 2.4 -58 0 2 0", "back_street -37 2.4 -20 -20 2 -30", "meadow 0 3 -150 0 3 -260" }; var sum = new double[names.Length, 5]; var sun = Gfx.Sun; var kind = sun ? sun.shadows : LightShadows.None;
            for (int round = 0; round < 2; round++) foreach (var spot in spots)
            {
                var w = spot.Split(' '); Func<int, float> f = k => float.Parse(w[k], System.Globalization.CultureInfo.InvariantCulture); Vector3 a = new Vector3(f(1), f(2), f(3)), b = new Vector3(f(4), f(5), f(6)); G.hero.pos = new Vector3(a.x + 2, 0, a.z); G.Keep(ref G.hero.pos); Cam.Watch = c => { c.transform.position = a; c.transform.LookAt(b); c.fieldOfView = 60; }; yield return CrimsonPhotos.Wait(60); if (round == 0) continue; say(w[0]);
                for (int o = 0; o < names.Length; o++)
                {
                    Isle.Off = o == 1 ? 1 : o == 2 ? 2 : o == 3 ? 4 : o == 4 ? 8 : o == 5 ? 15 : 0; Game.NoHud = o == 6; if (sun) sun.shadows = o == 7 ? LightShadows.None : kind; yield return CrimsonPhotos.Wait(30); long tr = 0, dr = 0; double gpu = 0, cpu = 0; int got = 0; float t0 = Time.realtimeSinceStartup; for (int i = 0; i < 150; i++) { FrameTimingManager.CaptureFrameTimings(); yield return null; tr += tris.LastValue; dr += draws.LastValue; if (FrameTimingManager.GetLatestTimings(1, ft) > 0 && ft[0].gpuFrameTime > 0) { gpu += ft[0].gpuFrameTime; cpu += ft[0].cpuMainThreadFrameTime; got++; } } float ms = (Time.realtimeSinceStartup - t0) / 150 * 1000; got = Mathf.Max(1, got);
                    say("    " + names[o].PadRight(18) + ms.ToString("0.00") + " ms (card " + (gpu / got).ToString("0.00") + ", main " + (cpu / got).ToString("0.00") + "), " + tr / 150000 + "k tris, " + dr / 150 + " draws"); if (w[0] != "meadow") { sum[o, 0] += ms / 4; sum[o, 1] += gpu / got / 4; sum[o, 2] += cpu / got / 4; sum[o, 3] += tr / 600000.0; sum[o, 4] += dr / 600.0; }
                }
                Isle.Off = 0; Game.NoHud = false; if (sun) sun.shadows = kind;
                if (w[0] == "fountain_north" || w[0] == "meadow")
                {
                    var hs = new List<Unity.Profiling.LowLevel.Unsafe.ProfilerRecorderHandle>(); Unity.Profiling.LowLevel.Unsafe.ProfilerRecorderHandle.GetAvailable(hs); var rs = new List<Unity.Profiling.ProfilerRecorder>(); var ns = new List<string>(); foreach (var h in hs) { var ds = Unity.Profiling.LowLevel.Unsafe.ProfilerRecorderHandle.GetDescription(h); if (ds.UnitType != Unity.Profiling.ProfilerMarkerDataUnit.TimeNanoseconds || ds.Name.EndsWith("Job") || ds.Name.EndsWith("Jobs")) continue; var rr = new Unity.Profiling.ProfilerRecorder(h, 60, Unity.Profiling.ProfilerRecorderOptions.Default | Unity.Profiling.ProfilerRecorderOptions.CollectOnlyOnCurrentThread | Unity.Profiling.ProfilerRecorderOptions.SumAllSamplesInFrame); rr.Start(); rs.Add(rr); ns.Add(ds.Name); }
                    yield return CrimsonPhotos.Wait(60); var top = new List<KeyValuePair<double, string>>(); for (int i = 0; i < rs.Count; i++) { double t = 0; int c = rs[i].Count; for (int k = 0; k < c; k++) t += rs[i].GetSample(k).Value; if (c > 0) top.Add(new KeyValuePair<double, string>(t / c / 1e6, ns[i])); rs[i].Dispose(); } top.Sort((x, y) => y.Key.CompareTo(x.Key)); for (int i = 0; i < Mathf.Min(45, top.Count); i++) say("        " + top[i].Key.ToString("0.00") + "  " + top[i].Value);
                }
            }
            for (int o = 0; o < names.Length; o++) say("CITY MEAN " + names[o].PadRight(18) + sum[o, 0].ToString("0.00") + " ms, card " + sum[o, 1].ToString("0.00") + ", main " + sum[o, 2].ToString("0.00") + ", " + sum[o, 3].ToString("0") + "k tris, " + sum[o, 4].ToString("0") + " draws");
            tris.Dispose(); draws.Dispose(); Cam.Watch = null; Time.captureDeltaTime = cap; QualitySettings.vSyncCount = sync; Application.targetFrameRate = limit; CrimsonPhotos.Tidy();
        }
        internal static IEnumerator Run(Action<string> say)
        {
            var G = Game.I; float cap = Time.captureDeltaTime; int sync = QualitySettings.vSyncCount, limit = Application.targetFrameRate; Time.captureDeltaTime = 0; QualitySettings.vSyncCount = 0; Application.targetFrameRate = -1; string dir = "Self-test/rooms/"; G.hero.pos = new Vector3(0, 0, 14); yield return CrimsonPhotos.Wait(60);
            Transform city = null; foreach (var t in UnityEngine.Object.FindObjectsByType<Transform>(FindObjectsSortMode.None)) if (t.name == "City" && t.childCount > 5) { city = t; break; } if (!city) { say("no city"); yield break; } Blocks.City(city, Isle.I ? Isle.I.transform : null); say("blocks: " + Blocks.Said);
            { var L = new List<KeyValuePair<int, string>>(); int sum = 0; foreach (var f in city.GetComponentsInChildren<MeshFilter>()) { if (!f.sharedMesh || Isle.I && f.transform.IsChildOf(Isle.I.transform)) continue; int n = 0; for (int s = 0; s < f.sharedMesh.subMeshCount; s++) n += (int)f.sharedMesh.GetIndexCount(s) / 3; sum += n; L.Add(new KeyValuePair<int, string>(n, f.name + " " + f.sharedMesh.bounds.size.x.ToString("0") + "x" + f.sharedMesh.bounds.size.z.ToString("0") + (f.sharedMesh.isReadable ? "" : " closed"))); } L.Sort((a, b) => b.Key.CompareTo(a.Key)); string line = "city models " + L.Count + ", " + sum / 1000 + " thousand triangles, the largest:"; for (int i = 0; i < Mathf.Min(24, L.Count); i++) line += " " + L[i].Value + " " + L[i].Key / 1000 + "k,"; say(line); }
            var own = new List<Renderer>(); foreach (var r in city.GetComponentsInChildren<Renderer>(true)) if (!Isle.I || !r.transform.IsChildOf(Isle.I.transform)) own.Add(r);
            var tris = Unity.Profiling.ProfilerRecorder.StartNew(Unity.Profiling.ProfilerCategory.Render, "Triangles Count"); var draws = Unity.Profiling.ProfilerRecorder.StartNew(Unity.Profiling.ProfilerCategory.Render, "Draw Calls Count"); var casts = Unity.Profiling.ProfilerRecorder.StartNew(Unity.Profiling.ProfilerCategory.Render, "Shadow Casters Count"); var ft = new FrameTiming[1]; var total = new double[4, 3];
            var spots = new[] { "fountain_north 0 2.4 14 0 2 -40", "fountain_south 0 2.4 -14 0 2 40", "fountain_east -8 2.4 0 40 2 0", "fountain_west 8 2.4 0 -40 2 0", "at_a_wall 36 2.4 20 46 2 26", "gate_in 0 2.4 -58 0 2 0", "gate_out 0 2.4 -40 0 2 -90", "palace_road 0 2.4 50 0 6 120", "back_street -37 2.4 -20 -20 2 -30", "from_above 0 34 40 0 0 0" }; int views = spots.Length;
            for (int round = 0; round < 2; round++) foreach (var spot in spots)
            {
                var w = spot.Split(' '); Func<int, float> f = k => float.Parse(w[k], System.Globalization.CultureInfo.InvariantCulture); Vector3 a = new Vector3(f(1), f(2), f(3)), b = new Vector3(f(4), f(5), f(6)); Cam.Watch = c => { c.transform.position = a; c.transform.LookAt(b); c.fieldOfView = 60; }; yield return CrimsonPhotos.Wait(30); if (round == 0) continue; string line = w[0].PadRight(16);
                // whole, in blocks, gone, and whole once more: how much the measure itself wavers
                for (int o = 0; o < 4; o++)
                {
                    Blocks.Whole(o == 0 || o == 3); foreach (var r in own) if (r) r.forceRenderingOff = o == 2; yield return CrimsonPhotos.Wait(25); long tr = 0, dr = 0, ca = 0; double gpu = 0, cpu = 0; int got = 0; float t0 = Time.realtimeSinceStartup; for (int i = 0; i < 150; i++) { FrameTimingManager.CaptureFrameTimings(); yield return null; tr += tris.LastValue; dr += draws.LastValue; ca += casts.LastValue; if (FrameTimingManager.GetLatestTimings(1, ft) > 0 && ft[0].gpuFrameTime > 0) { gpu += ft[0].gpuFrameTime; cpu += ft[0].cpuMainThreadFrameTime; got++; } } float ms = (Time.realtimeSinceStartup - t0) / 150 * 1000; got = Mathf.Max(1, got); total[o, 0] += ms / views; total[o, 1] += gpu / got / views; total[o, 2] += cpu / got / views;
                    line += (o == 0 ? "whole " : o == 1 ? " | blocks " : o == 2 ? " | gone " : " | whole again ") + ms.ToString("0.00") + " ms (card " + (gpu / got).ToString("0.00") + ", main " + (cpu / got).ToString("0.00") + "), " + tr / 150000 + "k tris, " + dr / 150 + " draws, " + ca / 150 + " casters";
                }
                foreach (var r in own) if (r) r.forceRenderingOff = false; say(line);
                float was = Time.timeScale; Time.timeScale = 0; Color32[] A = null; for (int o = 0; o < 3; o++) { Blocks.Whole(o != 1); yield return CrimsonPhotos.Wait(12); yield return new WaitForEndOfFrame(); var t = ScreenCapture.CaptureScreenshotAsTexture(1); var C = t.GetPixels32(); if (o < 2) File.WriteAllBytes(dir + "town_" + w[0] + (o == 0 ? "_whole" : "_blocks") + ".jpg", t.EncodeToJPG(92)); if (o == 0) A = C; else { int far = 0, most = 0; for (int i = 0; i < C.Length && i < A.Length; i++) { int d = Mathf.Max(Mathf.Abs(C[i].r - A[i].r), Mathf.Max(Mathf.Abs(C[i].g - A[i].g), Mathf.Abs(C[i].b - A[i].b))); if (d > 12) far++; most = Mathf.Max(most, d); } say("      " + (o == 1 ? "blocks" : "whole again") + " against whole: " + (100f * far / C.Length).ToString("0.000") + " % of the picture differs"); } UnityEngine.Object.Destroy(t); } Time.timeScale = was; Blocks.Whole(false);
            }
            for (int o = 0; o < 4; o++) say((o == 0 ? "MEAN whole " : o == 1 ? "MEAN blocks " : o == 2 ? "MEAN gone " : "MEAN whole again ") + total[o, 0].ToString("0.00") + " ms, card " + total[o, 1].ToString("0.00") + ", main " + total[o, 2].ToString("0.00"));
            tris.Dispose(); draws.Dispose(); casts.Dispose(); Cam.Watch = null; Blocks.Whole(false); Time.captureDeltaTime = cap; QualitySettings.vSyncCount = sync; Application.targetFrameRate = limit; CrimsonPhotos.Tidy();
        }
    }
}
#endif
