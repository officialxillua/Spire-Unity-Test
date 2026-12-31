// The picture of the Unity version: what the player can set, four grades of it ready made, and how each is told to Unity.
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace SpireTest
{
    public static class Gfx
    {
        // Grade: 0 light, 1 middle, 2 high, 3 highest, 4 set by hand
        public static int Grade = 2, Edges = 2, Window, Sync = 1; public static float Sharp = 100, Far = 60, Trees = 100, Grass = 60, Glow = 100; public static bool Corners = true, Pbr = true, Ray, Glob = true; /* Glob: light goes on from thing to thing (Bounce.cs) */
        static readonly int[] Msaa = { 1, 2, 4 };
        public static void Read(System.Func<string, float, float> F) { Grade = (int)F("grade", 2); Edges = (int)F("edges", 2); Window = (int)F("window", Screen.fullScreen ? 0 : 1); Sync = (int)F("sync", 1); Sharp = F("sharp", 100); Far = F("far", 60); Trees = F("trees", 100); Grass = F("grass", 60); Glow = F("glow", 100); Corners = F("corners", 1) > 0; Pbr = F("pbr", Strong ? 1 : 0) > 0; Ray = F("ray", 0) > 0; Glob = F("glob", Strong && Grade > 1 ? 1 : 0) > 0; Dlss.Mode = Mathf.Clamp((int)F("dlss", 0), 0, 4); Lean.Read(F); if (F("grade", -1) < 0) Take(FirstLook.Grade); /* nothing was ever saved: what suits this computer */ }
        public static void Write(System.Action<string, float> K) { K("grade", Grade); K("edges", Edges); K("window", Window); K("sync", Sync); K("sharp", Sharp); K("far", Far); K("trees", Trees); K("grass", Grass); K("glow", Glow); K("corners", Corners ? 1 : 0); K("pbr", Pbr ? 1 : 0); K("ray", Ray ? 1 : 0); K("glob", Glob ? 1 : 0); K("dlss", Dlss.Mode); Lean.Write(K); }
        // the first time the game looks for itself whether the graphics card is up to it
        static bool Strong { get { return SystemInfo.graphicsMemorySize >= 3500 && SystemInfo.graphicsShaderLevel >= 45; } }
        public static void Take(int g)
        {
            Grade = g; if (g > 3) return; Sharp = new[] { 65f, 80, 100, 100 }[g]; Far = new[] { 35f, 50, 60, 90 }[g]; Trees = new[] { 50f, 75, 100, 150 }[g]; Grass = new[] { 30f, 45, 60, 74 }[g]; Edges = new[] { 1, 1, 2, 2 }[g]; Corners = g > 0; Pbr = Glob = g > 1; Set.Shadow = g == 0 ? 1 : 2;
        }
        public static Light Sun; static UniversalRenderPipelineAsset asset, own;
        // the settings of the project stay as they are: the game works on a copy
        static UniversalRenderPipelineAsset Own() { if (own) return own; asset = GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset; if (!asset) return null; own = Object.Instantiate(asset); own.name = asset.name + " (settings)"; Dlss.Prepare(own); QualitySettings.renderPipeline = own; Application.quitting += () => { QualitySettings.renderPipeline = null; }; return own; }
        // what the keeper of the frame rate takes away and gives back (Lean), on top of what the player has set
        static float drawn = -1; public static float Shades = 60; // how far from the eye anything shows a shadow just now
        /// in how many slices the shadows are drawn, near ones finer. Every slice draws all that throws a shadow once more, so the light and the middle quality have fewer. It follows from the settings themselves: whoever sets more by hand gets all four
        public static int Slices { get { return Set.Shadow == 1 && Far <= 40 ? 1 : Far <= 50 && Trees <= 75 ? 2 : 4; } }
        public static void Trim()
        {
            var p = Own(); if (p) { float s = Dlss.On ? 1 : Mathf.Clamp(Sharp / 100 * Lean.Sharp, .5f, 1); if (Mathf.Abs(s - drawn) > .001f) { drawn = s; p.renderScale = s; } p.shadowDistance = Shades = Set.Shadow == 0 ? 0 : Far * Lean.Shades; }
            Isle.GrassFar = Mathf.Min(74, Grass) * Lean.Leaves; Isle.CropMid = 26 * Mathf.Sqrt(Trees / 100) * Lean.Leaves;
        }
        /// how many samples the setting for edges stands for
        public static int Samples { get { return Msaa[Mathf.Clamp(Edges, 0, 2)]; } } public static void Tick() { if (own) Dlss.Tick(own); }
        public static void Apply()
        {
            var p = Own(); if (p)
            {
                p.msaaSampleCount = Dlss.On ? 1 : Samples; drawn = -1; int n = Mathf.Min(Slices, asset ? asset.shadowCascadeCount : 4); if (p.shadowCascadeCount != n) { p.shadowCascadeCount = n; if (n == 2) p.cascade2Split = .28f; }
            }
            if (Pbr) Shader.EnableKeyword("_SPIRE_PBR"); else Shader.DisableKeyword("_SPIRE_PBR");
            Rays.Turn(Ray); Bounce.Turn(Glob);
            if (Sun) Sun.shadows = Set.Shadow == 0 ? LightShadows.None : Set.Shadow == 1 ? LightShadows.Hard : LightShadows.Soft;
            Isle.Trees_ = Trees / 100; Isle.GrassFar = Mathf.Min(74, Grass); Isle.CropMid = 26 * Mathf.Sqrt(Trees / 100); Isle.CropFar = 620 * Mathf.Min(1.2f, Trees / 100); if (Isle.I) Isle.I.Jumped = true; Post.Strength = Glow / 100; Post.Corners(Corners); Post.Half(Slices < 4); if (!Application.isEditor) { var m = Window == 0 ? FullScreenMode.FullScreenWindow : Window == 1 ? FullScreenMode.Windowed : FullScreenMode.ExclusiveFullScreen; if (Screen.fullScreenMode != m) { if (Window == 1) Screen.SetResolution(Display.main.systemWidth * 3 / 4, Display.main.systemHeight * 3 / 4, m); else Screen.SetResolution(Display.main.systemWidth, Display.main.systemHeight, m); } }
            QualitySettings.vSyncCount = Sync; Trim();
        }
    }
}
