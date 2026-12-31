// Keeps the game quick, above all with many people on the screen (Settings > Performance).
// People: those near the eye are worked out for every picture. The rest less often the further off they are, without swinging cloth and hair, and without a shadow. Whoever is not on the screen costs next to nothing.
// The keeper: watches how long the pictures take. Below the wished rate it takes a little away, first what is noticed least, and gives it back when there is room again.
using System.Collections.Generic;
using UnityEngine;

namespace SpireTest
{
    public static class Lean
    {
        public static bool On = true, Rest = true; public static float Many = 12, See = 120; public static int Rate = 60; // Rate: the wished pictures a second, 0: leave everything alone
        public static void Read(System.Func<string, float, float> F) { On = F("lean", 1) > 0; Rest = F("rest", 1) > 0; Many = F("many", 12); See = F("seefar", 120); Rate = (int)F("rate", 60); }
        public static void Write(System.Action<string, float> K) { K("lean", On ? 1 : 0); K("rest", Rest ? 1 : 0); K("many", Many); K("seefar", See); K("rate", Rate); }
        public static void Back() { On = Rest = true; Many = 12; See = 120; Rate = 60; Level = 0; }

        // for measuring: how long each step of making a person takes
        public static Dictionary<string, double> Laps; static readonly System.Diagnostics.Stopwatch lap = System.Diagnostics.Stopwatch.StartNew(); static double lapAt; public static void Lap(string n) { if (Laps == null) return; double t = lap.Elapsed.TotalMilliseconds; if (n != "") { double v; Laps.TryGetValue(n, out v); Laps[n] = v + t - lapAt; } lapAt = lap.Elapsed.TotalMilliseconds; }

        // ---- people ----
        public static readonly Unity.Profiling.ProfilerMarker Body = new Unity.Profiling.ProfilerMarker("Spire body"), Steps = new Unity.Profiling.ProfilerMarker("Spire steps"), Bones = new Unity.Profiling.ProfilerMarker("Spire bones"), Hair = new Unity.Profiling.ProfilerMarker("Spire hair"), Wear = new Unity.Profiling.ProfilerMarker("Spire cloth"), Drape = new Unity.Profiling.ProfilerMarker("Spire cloth, the job"), Lay = new Unity.Profiling.ProfilerMarker("Spire cloth, handed over"), Pull = new Unity.Profiling.ProfilerMarker("Spire skeleton");
        static int frame = -1; static Vector3 eye; static readonly Plane[] planes = new Plane[6]; static List<float> now = new List<float>(), was = new List<float>(); static float cut = 1e9f; static bool seeing;
        public static int Whole, Part, Skipped; static int w_, p_, s_;
        static void Look()
        {
            if (frame == Time.frameCount) return; frame = Time.frameCount; Whole = w_; Part = p_; Skipped = s_; w_ = p_ = s_ = 0; var c = Cam.C; seeing = c; if (c) { eye = c.transform.position; GeometryUtility.CalculateFrustumPlanes(c, planes); }
            var l = was; was = now; now = l; now.Clear(); int n = Mathf.Max(3, Mathf.RoundToInt(Many * (1 - .14f * Level))); if (was.Count > n) { was.Sort(); cut = was[n]; } else cut = 1e9f;
        }
        // whether this one is worked out in this picture. plain: without swinging cloth and hair. shade: throws a shadow
        public static bool Due(bool always, Vector3 at, float dt, ref float owed, out bool plain, out bool shade)
        {
            plain = false; shade = true; Look(); if (!On || always || !seeing || dt <= 0) { w_++; return true; }
            float q = (at - eye).sqrMagnitude; now.Add(q); bool near = q < cut, seen = GeometryUtility.TestPlanesAABB(planes, new Bounds(at + Vector3.up, new Vector3(4, 4, 4))); float hz;
            if (seen) { hz = near && q < 22 * 22 ? 1000 : q < 30 * 30 ? 30 : q < 55 * 55 ? 20 : 12; plain = q > 16 * 16; /* hair and cloth swing only close by (Owen, 30 December) */ shade = near && q < 45 * 45 || q < 20 * 20; } else { hz = q < 15 * 15 ? 20 : 6; plain = q > 12 * 12; shade = q < 30 * 30; }
            if (owed + dt * .5f < 1 / hz) { s_++; return false; } if (plain) p_++; else w_++; return true;
        }

        // ---- the keeper ----
        public static int Level; public const int Most = 5; public static bool Still; // Still: for tests, nothing changes by itself
        static float mean = 1 / 60f, low, high, hold = 4, gpu, cpu; static readonly FrameTiming[] ft = new FrameTiming[1]; static bool away; static int raised, wish; static LeanLate late;
        public static void Tick()
        {
            Gfx.Tick();
            if (!late) { late = new GameObject("Lean").AddComponent<LeanLate>(); Object.DontDestroyOnLoad(late.gameObject); }
            // in the background a few pictures are enough
            bool off = Rest && !Application.isFocused && !Application.isEditor; if (off != away) { away = off; if (off) { QualitySettings.vSyncCount = 0; Application.targetFrameRate = 20; } else { Application.targetFrameRate = Set.Limit == 0 ? -1 : Set.Limit; QualitySettings.vSyncCount = Gfx.Sync; } mean = 1f / Mathf.Max(30, Rate); hold = 4; }
            if (Still || Loading.On /* Juno: a loading is no measure of how quick the game is */ || Rate <= 0 || away || Time.captureDeltaTime > 0) { if (Level != 0 && Rate <= 0) To(0); return; }
            float dt = Time.unscaledDeltaTime; if (dt > .25f) { hold = Mathf.Max(hold, 2); return; } // a door, a loading: no measure of anything
            FrameTimingManager.CaptureFrameTimings(); if (FrameTimingManager.GetLatestTimings(1, ft) > 0 && ft[0].gpuFrameTime > 0) { gpu = Mathf.Lerp(gpu, (float)ft[0].gpuFrameTime, .05f); cpu = Mathf.Lerp(cpu, (float)ft[0].cpuMainThreadFrameTime, .05f); }
            if (wish != Rate) { wish = Rate; raised = 0; high = low = 0; } mean = Mathf.Lerp(mean, dt, .04f); hold -= dt; if (hold > 0) return; int cap = Application.targetFrameRate; float want = 1f / (QualitySettings.vSyncCount == 0 && cap > 0 ? Mathf.Min(cap, Rate) : Rate);
            low = mean > want * 1.09f ? low + dt : 0; float busy = Mathf.Max(gpu, cpu) * .001f; high = Level > 0 && (busy > 0 ? busy < want * .72f : mean < want * .8f) ? high + dt : 0;
            if (low > 1.2f && Level < Most) { To(Level + 1); hold = 2.5f; low = high = 0; raised++; }
            // what was taken away for a reason comes back slowly, so that nothing flickers to and fro
            else if (high > 4 + Mathf.Min(16, raised * 2)) { To(Level - 1); hold = 3; low = high = 0; }
        }
        static void To(int l) { Level = l; Gfx.Trim(); }
        // the graphics card is the slower one: only then does a smaller picture help
        static bool Card { get { return gpu > cpu * .9f; } }
        public static float Sharp { get { return Level < 2 || !Card ? 1 : 1 - (Level - 1) * .07f; } }
        public static float Shades { get { return 1 - .12f * Level; } }
        public static float Leaves { get { return Level < 2 ? 1 : 1 - (Level - 1) * .13f; } }
        public static string Says { get { return Rate <= 0 ? "Nothing is changed by itself" : Level == 0 ? "All is as you have set it" : "Eased by " + Level + " of " + Most + " steps just now"; } }
    }
    // marks for the profiler: what each part of the game takes. They cost nothing while nobody measures
    public static class Mark_
    {
        static Unity.Profiling.ProfilerMarker M(string s) { return new Unity.Profiling.ProfilerMarker("Spire " + s); }
        public static readonly Unity.Profiling.ProfilerMarker Wild = M("wild"), Fight = M("fight"), Towns = M("towns"), Rest = M("other ticks"), Fx = M("effects"), Hud = M("screen texts"), Isle = M("island"), Forest = M("forest"), Meadow = M("meadow"), Crops = M("crops"), Air = M("weather"), Grade = M("grades"), Heaps = M("clouds");
    }
    // the end of a picture: what the other cores have worked out is handed over
    [DefaultExecutionOrder(32000)] public class LeanLate : MonoBehaviour
    {
        void OnEnable() { UnityEngine.Rendering.RenderPipelineManager.beginContextRendering += Last; } void OnDisable() { UnityEngine.Rendering.RenderPipelineManager.beginContextRendering -= Last; } static void Last(UnityEngine.Rendering.ScriptableRenderContext c, List<Camera> l) { FigureWear.FinishAll(); }
        void LateUpdate() { FigureWear.FinishAll(); Sheath.Late(); }
    }
}
