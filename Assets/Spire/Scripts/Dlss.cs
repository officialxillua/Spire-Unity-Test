// DLSS from NVIDIA: the picture is drawn smaller and worked up to full size by the graphics card. Unity brings it along (package com.unity.modules.nvidia); on other cards the setting is not offered.
// Without DLSS a smaller render scale is worked up by FSR 1, which every card can do.
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.NVIDIA;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace SpireTest
{
    public static class Dlss
    {
        /// 0 off, 1 native (DLAA: full size, only smoother), 2 quality, 3 balanced, 4 performance
        public static int Mode; public static readonly string[] Names = { "Off", "Native", "Quality", "Balanced", "Speed" };
        static readonly DLSSQuality[] Q = { DLSSQuality.MaximumQuality, DLSSQuality.DLAA, DLSSQuality.MaximumQuality, DLSSQuality.Balanced, DLSSQuality.MaximumPerformance };
        static int can = -1; static DLSSOptions set; static RenderPipeline line; static string asked = ""; static bool hooked, warned, dressed; static Material motion; static float look; static readonly List<Material> two = new List<Material>();
        /// has this computer a card that can do it?
        public static bool Can { get { if (can < 0) { can = 0; try { if (SystemInfo.graphicsDeviceVendor.ToLowerInvariant().Contains("nvidia") && NVUnityPlugin.IsLoaded()) { var d = UnityEngine.NVIDIA.GraphicsDevice.device ?? UnityEngine.NVIDIA.GraphicsDevice.CreateGraphicsDevice(); can = d != null && d.IsFeatureAvailable(GraphicsDeviceFeature.DLSS) ? 1 : 0; } } catch (System.Exception e) { Debug.LogWarning("Spire: no DLSS, " + e.Message); } } return can == 1; } }
        public static bool On { get { return Mode > 0 && Can; } }
        /// what is really at work just now
        public static string Says { get { var u = RenderPipelineManager.currentPipeline as UniversalRenderPipeline; return u == null ? "" : u.activeUpscalerName; } }

        // the copy of the settings of the picture gets its own options, before the pipeline is made of it
        public static void Prepare(UniversalRenderPipelineAsset own) { if (!Can) return; set = ScriptableObject.CreateInstance<DLSSOptions>(); set.name = "DLSS"; set.upscalerId = DLSSIUpscaler.registeredId; set.resolutionMode = UpscalerResolutionMode.QualityMode; own.upscalerOptions.RemoveAll(o => o == null || o is DLSSOptions); own.upscalerOptions.Add(set); }

        public static void Tick(UniversalRenderPipelineAsset own)
        {
            if (own == null) return; if (!hooked) { hooked = true; RenderPipelineManager.beginCameraRendering += Begin; } bool on = On; if (set && set.dlssQualityMode != Q[Mode]) set.dlssQualityMode = Q[Mode];
            var u = RenderPipelineManager.currentPipeline as UniversalRenderPipeline; if (u == null) return; string want = on ? DLSSIUpscaler.registeredId : own.renderScale < .99f ? "amd.fsr1" : "unity.auto"; if (u != line || want != asked) { line = u; Debug.Log("Spire: picture by " + want + ", DLSS " + Names[Mode] + ", rays " + Rays.On + ", eye " + (Cam.C ? Cam.C.transform.position.ToString() : "-")); if (u.SetUpscaler(want)) asked = want; else { asked = want; Debug.LogWarning("Spire: upscaler " + want + " is not there"); } }
            // it smooths edges by itself, and cannot work on a picture that was smoothed before
            int edges = on ? 1 : Gfx.Samples; if (own.msaaSampleCount != edges) own.msaaSampleCount = edges;
            if (on && (look -= Time.unscaledDeltaTime) < 0) { look = .25f; Follow(); } else if (!on && dressed) { dressed = false; Undress(); }
        }
        // only the eye of the player: portals, portraits and photos draw as before
        static void Begin(ScriptableRenderContext c, Camera cam) { if (cam.cameraType != CameraType.Game) return; bool aside = On && cam != Cam.C; if (cam.allowDynamicResolution != aside) cam.allowDynamicResolution = aside; }
        // whoever moves tells where every spot of him was in the picture before. Our own shaders have no such pass, so people, beasts and what they hold get a second material that does nothing else
        static void Follow()
        {
            if (!motion) { var s = Resources.Load<Shader>("SpireShaders/SpireMotion"); if (!s || !s.isSupported) { if (!warned) { warned = true; Debug.LogWarning("Spire: the shader for motion does not work here"); } return; } motion = new Material(s) { name = "Motion", hideFlags = HideFlags.HideAndDontSave }; }
            dressed = true;
            foreach (var r in Object.FindObjectsByType<SkinnedMeshRenderer>(FindObjectsInactive.Exclude)) { Add(r); var up = r.transform.parent; if (up != null && r.name == "Body" && up.name == "Person" && up.parent != null) foreach (var m in up.parent.GetComponentsInChildren<MeshRenderer>()) Add(m); }
        }
        /// what everybody wears as a second material just now, if anything (KIT-MOTION, PeopleFar.cs)
        public static Material Motion { get { return dressed ? motion : null; } }
        static void Undress() { foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsInactive.Include)) { r.GetSharedMaterials(two); if (motion && two.Remove(motion)) r.SetSharedMaterials(two); } }
        /// for the test: how many tell their motion, how many do not
        public static string Told() { int a = 0, b = 0; string no = ""; foreach (var r in Object.FindObjectsByType<SkinnedMeshRenderer>(FindObjectsInactive.Exclude)) { r.GetSharedMaterials(two); if (motion && two.Contains(motion)) a++; else { b++; if (b < 6) no += " " + r.name + "(" + two.Count + ")"; } } return a + " tell their motion, " + b + " not" + no; }
        static void Add(Renderer r) { r.GetSharedMaterials(two); if (two.Count != 1 || two[0] == null || two[0].renderQueue > 2500) return; two.Add(motion); r.SetSharedMaterials(two); r.motionVectorGenerationMode = MotionVectorGenerationMode.Object; }
    }
}
