// Global illumination, as a setting (Settings > Effects): light goes on from one thing to the next. A sunlit floor lights the wall beside it, a red carpet tints the stone round it, and what a spell lights up lights its neighbours.
// It is worked out anew for every picture from the picture itself, half as large, and needs no preparation: day and night, doors, the world builder and spells are all in it. It works on any graphics card that can do DirectX 11, with ray tracing or without.
// Off, none of it exists. When the game has to get quicker (Lean), it fades out near the end of the list.
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.RenderGraphModule;
using UnityEngine.Rendering.Universal;

namespace SpireTest
{
    public static class Bounce
    {
        public static bool On { get; private set; } public static string Said = ""; public static float Strength = 1; static float fade = 1; static ComputeShader cs; static Pass pass;
        public static bool Can { get { return SystemInfo.supportsComputeShaders && SystemInfo.graphicsShaderLevel >= 45; } }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void Fresh() { if (On) RenderPipelineManager.beginCameraRendering -= Begin; On = false; Strength = fade = 1; pass = null; }
        public static void Turn(bool on)
        {
            on &= Can; if (on == On) return; if (on)
            {
                if (!cs) cs = Resources.Load<ComputeShader>("SpireShaders/SpireBounce"); if (!cs || !cs.IsSupported(cs.FindKernel("Gather"))) { Said = "the bounced light could not be built"; return; }
                var s = Resources.Load<Shader>("SpireShaders/SpireBounce"); if (!s || !s.isSupported) { Said = "the shader of the bounced light is missing"; return; } if (pass == null) pass = new Pass(new Material(s) { hideFlags = HideFlags.HideAndDontSave }); On = true; RenderPipelineManager.beginCameraRendering += Begin; Application.quitting += Off;
            }
            else { On = false; RenderPipelineManager.beginCameraRendering -= Begin; Application.quitting -= Off; }
        }
        static void Off() { Turn(false); }
        static void Begin(ScriptableRenderContext c, Camera cam)
        {
            if (cam.cameraType != CameraType.Game || cam != Cam.C) return; fade = Mathf.MoveTowards(fade, Lean.Level >= 4 ? 0 : 1, Time.unscaledDeltaTime * .7f); if (fade * Strength <= .01f) return; var r = cam.GetUniversalAdditionalCameraData().scriptableRenderer; if (r != null) r.EnqueuePass(pass);
        }

        class Pass : ScriptableRenderPass
        {
            class Data { public TextureHandle c, d, pic, nor, a, b; public Material keep; public Vector4 size, tan, set; }
            class Lay { public TextureHandle pic, light; public Material m; public Vector4 size; public float strong; }
            readonly Material mat; Material keep; readonly MaterialPropertyBlock q_ = new MaterialPropertyBlock(); static readonly int Pic = Shader.PropertyToID("_Pic"), Nor = Shader.PropertyToID("_Nor"), In_ = Shader.PropertyToID("_In"), Out = Shader.PropertyToID("_Out"), Size = Shader.PropertyToID("_Size"), Tan = Shader.PropertyToID("_Tan"), Set_ = Shader.PropertyToID("_Set"), Light = Shader.PropertyToID("_Light"), Strong = Shader.PropertyToID("_Strong");
            public Pass(Material m) { mat = m; renderPassEvent = RenderPassEvent.AfterRenderingSkybox; ConfigureInput(ScriptableRenderPassInput.Depth); }
            public override void RecordRenderGraph(RenderGraph g, ContextContainer f)
            {
                var res = f.Get<UniversalResourceData>(); var cam = f.Get<UniversalCameraData>(); if (!res.cameraDepthTexture.IsValid() || !res.activeColorTexture.IsValid()) return; if (!keep) keep = new Material(Resources.Load<Shader>("SpireShaders/SpireKeep")) { hideFlags = HideFlags.HideAndDontSave };
                int w = Mathf.Max(8, cam.cameraTargetDescriptor.width / 2), h = Mathf.Max(8, cam.cameraTargetDescriptor.height / 2); var size = new Vector4(w, h, 1f / w, 1f / h); TextureHandle pic, light; var P = cam.GetProjectionMatrix(); bool room = Cave.On || Inside.On;
                using (var b = g.AddUnsafePass<Data>("Spire: bounced light", out var q))
                {
                    var t = new TextureDesc(w, h) { colorFormat = UnityEngine.Experimental.Rendering.GraphicsFormat.R16G16B16A16_SFloat, enableRandomWrite = true, filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp, name = "Spire light 1" }; q.a = g.CreateTexture(t); t.name = "Spire light 2"; q.b = g.CreateTexture(t); t.colorFormat = UnityEngine.Experimental.Rendering.GraphicsFormat.R8G8B8A8_SNorm; t.name = "Spire faces"; q.nor = g.CreateTexture(t);
                    t.colorFormat = UnityEngine.Experimental.Rendering.GraphicsFormat.R16G16B16A16_SFloat; t.useMipMap = true; t.autoGenerateMips = false; t.enableRandomWrite = false; t.filterMode = FilterMode.Trilinear; t.name = "Spire small picture"; q.pic = pic = g.CreateTexture(t); q.c = res.activeColorTexture; q.d = res.cameraDepthTexture; q.keep = keep; q.size = size; q.tan = new Vector4(1 / P.m00, 1 / P.m11, 0, 0); q.set = new Vector4(room ? 2.6f : 2.2f, room ? 11f : 11f, room ? 60 : 75, 0); light = q.a;
                    b.UseTexture(q.c, AccessFlags.Read); b.UseTexture(q.d, AccessFlags.Read); b.UseTexture(q.pic, AccessFlags.ReadWrite); b.UseTexture(q.nor, AccessFlags.ReadWrite); b.UseTexture(q.a, AccessFlags.ReadWrite); b.UseTexture(q.b, AccessFlags.ReadWrite); b.AllowPassCulling(false); b.AllowGlobalStateModification(true);
                    b.SetRenderFunc((Data k, UnsafeGraphContext x) =>
                    {
                        var c = CommandBufferHelpers.GetNativeCommandBuffer(x.cmd); Blitter.BlitCameraTexture(c, k.c, k.pic, k.keep, 0); c.GenerateMips(((RTHandle)k.pic).rt); int X = ((int)k.size.x + 7) / 8, Y = ((int)k.size.y + 7) / 8, f0 = cs.FindKernel("Face"), f1 = cs.FindKernel("Gather"), f2 = cs.FindKernel("Smooth");
                        c.SetComputeVectorParam(cs, Size, k.size); c.SetComputeVectorParam(cs, Tan, k.tan); c.SetComputeVectorParam(cs, Set_, k.set); c.SetComputeTextureParam(cs, f0, Pic, k.pic); c.SetComputeTextureParam(cs, f0, Out, k.nor); c.DispatchCompute(cs, f0, X, Y, 1);
                        c.SetComputeTextureParam(cs, f1, Pic, k.pic); c.SetComputeTextureParam(cs, f1, Nor, k.nor); c.SetComputeTextureParam(cs, f1, Out, k.a); c.DispatchCompute(cs, f1, X, Y, 1);
                        for (int i = 0; i < 2; i++) { c.SetComputeVectorParam(cs, Set_, new Vector4(k.set.x, k.set.y, k.set.z, i == 0 ? 1 : 3)); c.SetComputeTextureParam(cs, f2, Nor, k.nor); c.SetComputeTextureParam(cs, f2, In_, i == 0 ? k.a : k.b); c.SetComputeTextureParam(cs, f2, Out, i == 0 ? k.b : k.a); c.DispatchCompute(cs, f2, X, Y, 1); }
                    });
                }
                using (var b = g.AddRasterRenderPass<Lay>("Spire: bounced light, laid over", out var q))
                {
                    q.pic = pic; q.light = light; q.m = mat; q.size = size; q.strong = Strength * fade; b.UseTexture(q.pic, AccessFlags.Read); b.UseTexture(q.light, AccessFlags.Read); b.UseTexture(res.cameraDepthTexture, AccessFlags.Read); b.SetRenderAttachment(res.activeColorTexture, 0, AccessFlags.ReadWrite); b.AllowPassCulling(false); var pb = q_;
                    b.SetRenderFunc((Lay k, RasterGraphContext x) => { pb.SetTexture(Pic, k.pic); pb.SetTexture(Light, k.light); pb.SetVector(Size, k.size); pb.SetFloat(Strong, k.strong); x.cmd.DrawProcedural(Matrix4x4.identity, k.m, 0, MeshTopology.Triangles, 3, 1, pb); });
                }
            }
        }
    }
}
