// What Unity's own picture effects do to it: glow, colour, a soft frame, a blurred background in the creator, and a short jolt when something heavy lands.
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace SpireTest
{
    public static class Post
    {
        static Volume v; static Bloom glow; static ColorAdjustments col; static SplitToning tone; static Vignette frame; static ChromaticAberration split; static LensDistortion lens; static DepthOfField blur; static VolumeComponent shade; static float jolt, dark, power = .5f; public static float Strength = 1; static UniversalAdditionalCameraData eye;
        public static void Init(GameObject host, Camera cam)
        {
            var d = cam.GetUniversalAdditionalCameraData(); eye = d; d.stopNaN = true; /* one broken point must not turn the whole picture black (1 January) */ d.renderPostProcessing = true; d.antialiasing = AntialiasingMode.None; d.renderShadows = true; cam.allowHDR = true; cam.allowMSAA = true;
            var g = new GameObject("Picture"); g.transform.SetParent(host.transform, false); v = g.AddComponent<Volume>(); v.isGlobal = true; v.priority = 50; var p = v.profile = ScriptableObject.CreateInstance<VolumeProfile>();
            glow = p.Add<Bloom>(); glow.threshold.Override(1.0f); glow.intensity.Override(.50f); glow.scatter.Override(.62f); glow.tint.Override(new Color(1, .94f, .90f)); glow.highQualityFiltering.Override(true);
            col = p.Add<ColorAdjustments>(); col.postExposure.Override(.05f); col.contrast.Override(7); col.saturation.Override(12);
            tone = p.Add<SplitToning>(); tone.shadows.Override(new Color(.47f, .44f, .60f)); tone.highlights.Override(new Color(.56f, .52f, .46f)); tone.balance.Override(-8);
            frame = p.Add<Vignette>(); frame.color.Override(new Color(.16f, .10f, .28f)); frame.intensity.Override(.20f); frame.smoothness.Override(.55f);
            split = p.Add<ChromaticAberration>(); split.intensity.Override(0); lens = p.Add<LensDistortion>(); lens.intensity.Override(0);
            blur = p.Add<DepthOfField>(); blur.mode.Override(DepthOfFieldMode.Gaussian); blur.gaussianStart.Override(6.5f); blur.gaussianEnd.Override(24); blur.gaussianMaxRadius.Override(1.1f); blur.active = false; shade = null; jolt = dark = 0;
            var rp = GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset; if (rp) { rp.shadowDistance = 62; rp.supportsHDR = true; if (rp.msaaSampleCount != 4) rp.msaaSampleCount = 4; }
        }
        // the soft shade where things meet: a feature of the renderer, switched as a whole
        public static void Corners(bool on) { var rp = GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset; if (rp == null) return; foreach (var d in rp.rendererDataList) if (d != null) foreach (var f in d.rendererFeatures) if (f != null && f.name.Contains("Occlusion")) f.SetActive(on); }
        // the same shade worked out at half the size, for the middle quality. While it is not active, the settings of the project hold (DefaultVolumeProfile), and those stand here once more: a component counts as a whole
        public static void Half(bool on)
        {
            if (!v) return; if (!shade) { if (!on) return; var a = v.profile.Add<ScreenSpaceAmbientOcclusionVolumeOverride>(true); shade = a; a.mode = ScreenSpaceAmbientOcclusionMode.SSAO; a.quality = ScreenSpaceAmbientOcclusionQuality.Custom; a.intensity = .4f; a.radius = .3f; a.directLightingStrength = .25f; a.falloffDistance = 100; a.sampleCount = ScreenSpaceAmbientOcclusionSampleCount.Medium; a.afterOpaque = false; a.blurQuality = ScreenSpaceAmbientOcclusionBlurQuality.High; a.method = ScreenSpaceAmbientOcclusionNoiseMethod.BlueNoise; a.depthSource = ScreenSpaceAmbientOcclusionDepthSource.DepthNormals; a.normalQuality = ScreenSpaceAmbientOcclusionNormalQuality.Medium; a.downsample = true; }
            shade.active = on;
        }
        public static void Jolt(float s) { jolt = Mathf.Max(jolt, s); }
        public static void Blur(bool on) { if (blur) blur.active = on; }
        public static void Mood(Color rim, float power) { if (glow) { glow.tint.Override(Color.Lerp(Color.white, rim, .25f)); Post.power = power; } }
        public static void Tick(float dt, float hp) { if (!v) return; glow.intensity.Override(power * Strength); jolt = Mathf.Max(0, jolt - dt * 4.2f); split.intensity.Override(jolt * .55f); lens.intensity.Override(-jolt * .16f); dark = Mathf.Lerp(dark, hp < 30 ? (30 - hp) / 30 : 0, 1 - Mathf.Exp(-4 * dt)); frame.color.Override(Color.Lerp(new Color(.16f, .10f, .28f), new Color(.55f, .05f, .12f), dark)); frame.intensity.Override(.20f + .16f * dark); }
    }
}
