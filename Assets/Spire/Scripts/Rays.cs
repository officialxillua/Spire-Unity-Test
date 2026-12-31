// Ray tracing, as a setting (Settings > Effects): sharp true shadows of the sun, soft shade where things meet, and real mirrors in metal, wet ground and water.
// Off, none of it exists: no work, no memory, and the shaders run without it. On, it asks for a graphics card that can do it (Can).
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.RenderGraphModule;
using UnityEngine.Rendering.Universal;

namespace SpireTest
{
    public static class Rays
    {
        public static bool Can { get { return SystemInfo.supportsRayTracing && SystemInfo.supportsInlineRayTracing; } } public static bool On { get; private set; } public static string Said = "", Who = ""; public static bool Flip = true; /* whether the first row of the picture is its lowest */ static int look; public static RenderTexture See; // for checking: what the rays see
        static RayTracingAccelerationStructure world; static ComputeShader cs; static Pass pass; static KeepPass keep; static RTHandle last; static Matrix4x4 lastVP; static bool have;
        static readonly int RaysId = Shader.PropertyToID("_SpireRays"), MirId = Shader.PropertyToID("_SpireMirror");
        public static void Turn(bool on)
        {
            on &= Can; if (on && rests) return; /* it comes back by itself */ if (on == On) return; On = on; if (on)
            {
                if (!cs) cs = Resources.Load<ComputeShader>("SpireShaders/SpireRays"); if (!cs || !cs.IsSupported(cs.FindKernel("Trace"))) { On = false; Said = "the rays could not be built"; return; }
                world = new RayTracingAccelerationStructure(new RayTracingAccelerationStructure.Settings(RayTracingAccelerationStructure.ManagementMode.Manual, RayTracingAccelerationStructure.RayTracingModeMask.Everything, ~0)); pass = new Pass(); keep = new KeepPass(); have = false; look = 0; RenderPipelineManager.beginCameraRendering += Begin; Application.quitting += Off;
            }
            else { RenderPipelineManager.beginCameraRendering -= Begin; Application.quitting -= Off; Shader.DisableKeyword("_SPIRE_RT"); Drop(world, last); world = null; last = null; have = false; }
        }
        static void Off() { leaving = true; Turn(false); }
        // the graphics card is a few pictures behind the game: what it may still be reading is only thrown away when it is through with it. Thrown away at once it stopped the card for good (30 December, a chest that was hidden)
        const int Behind = 6; static bool leaving; static void Drop(RayTracingAccelerationStructure w, RTHandle l) { System.Action go = () => { if (w != null) w.Dispose(); if (l != null) l.Release(); }; if (leaving || !Application.isPlaying) go(); else Later.Do(Behind, go); }
        // Whoever changes a mesh somebody can see (other triangles, another outfit, helmet or hair) says so here first: the graphics card stops for good when the rays look at a body that is being exchanged.
        // So they are taken down for a few pictures and built anew. Several calls at once are one rest
        static bool rests; static int until; /// on, or only resting: they come back by themselves
        public static bool Busy { get { return On || rests; } }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void Begin0() { rests = false; until = 0; leaving = false; }
        public static void Rest(int pictures = Behind + 3) /* the old world is gone before the new one is built */ { if (!Application.isPlaying) return; until = Mathf.Max(until, Time.frameCount + pictures); if (rests || !On) return; rests = true; Turn(false); Later.Do(pictures, Wake); }
        static void Wake() { int left = until - Time.frameCount; if (left > 0) { Later.Do(left, Wake); return; } rests = false; if (Gfx.Ray) Turn(true); }
        public static int Count { get { return world == null ? 0 : (int)world.GetInstanceCount(); } } public static ulong Size { get { return world == null ? 0 : world.GetSize(); } }

        // everything near the eye, new for every picture: what stands still costs nothing to keep
        static RayTracingInstanceCullingConfig near;
        static void Gather(Vector3 eye)
        {
            // what changes its shape while it moves (people, cloth) has to be built anew for every picture
            if (look-- <= 0) { look = 30; int n = 0; foreach (var s in Object.FindObjectsByType<SkinnedMeshRenderer>(FindObjectsSortMode.None)) { n++; if (s.rayTracingMode != UnityEngine.Experimental.Rendering.RayTracingMode.DynamicGeometry) s.rayTracingMode = UnityEngine.Experimental.Rendering.RayTracingMode.DynamicGeometry; } foreach (var m in Object.FindObjectsByType<MeshFilter>(FindObjectsSortMode.None)) if (m.sharedMesh && m.sharedMesh.name.StartsWith("Cloth ")) { var r = m.GetComponent<MeshRenderer>(); if (r) r.rayTracingMode = UnityEngine.Experimental.Rendering.RayTracingMode.DynamicGeometry; } Who = n + " bodies"; }
            world.ClearInstances(); near.flags = RayTracingInstanceCullingFlags.EnableSphereCulling; near.sphereCenter = eye; near.sphereRadius = 190;
            near.subMeshFlagsConfig.opaqueMaterials = RayTracingSubMeshFlags.Enabled | RayTracingSubMeshFlags.ClosestHitOnly; near.subMeshFlagsConfig.alphaTestedMaterials = RayTracingSubMeshFlags.Enabled | RayTracingSubMeshFlags.UniqueAnyHitCalls; /* leaves: cards with holes, as in Isle.Woods */ near.subMeshFlagsConfig.transparentMaterials = RayTracingSubMeshFlags.Disabled;
            near.alphaTestedMaterialConfig.renderQueueLowerBound = 2450; near.alphaTestedMaterialConfig.renderQueueUpperBound = 2500; near.transparentMaterialConfig.renderQueueLowerBound = 2501; near.transparentMaterialConfig.renderQueueUpperBound = 5000;
            // 1 throws a shadow, 4 does not and is only seen in mirrors and in corners
            if (near.instanceTests == null) near.instanceTests = new[] { Test(1 << (int)ShadowCastingMode.On | 1 << (int)ShadowCastingMode.TwoSided, 1 | 4), Test(1 << (int)ShadowCastingMode.Off, 4) };
            world.CullInstances(ref near); if (Isle.I && !Cave.On && !Inside.On) Isle.I.Woods(world, eye);
        }
        static RayTracingInstanceCullingTest Test(int shade, uint mask) { return new RayTracingInstanceCullingTest { allowOpaqueMaterials = true, allowAlphaTestedMaterials = true, allowTransparentMaterials = false, layerMask = -1, shadowCastingModeMask = shade, instanceMask = mask }; }

        static void Begin(ScriptableRenderContext c, Camera cam)
        {
            if (cam.cameraType != CameraType.Game || cam != Cam.C || world == null) { Shader.DisableKeyword("_SPIRE_RT"); return; } Gather(cam.transform.position); Shader.EnableKeyword("_SPIRE_RT");
            var r = cam.GetUniversalAdditionalCameraData().scriptableRenderer; if (r != null) { r.EnqueuePass(pass); r.EnqueuePass(keep); }
        }

        class Pass : ScriptableRenderPass
        {
            class Data { public TextureHandle depth, a, b, m; public Matrix4x4 inv, vp; public Vector4 water, shade; public Texture last; public Vector4 size, sun, eye, set; }
            public Pass() { renderPassEvent = RenderPassEvent.BeforeRenderingOpaques - 1; ConfigureInput(ScriptableRenderPassInput.Depth | ScriptableRenderPassInput.Normal); }
            public override void RecordRenderGraph(RenderGraph g, ContextContainer f)
            {
                var res = f.Get<UniversalResourceData>(); var cam = f.Get<UniversalCameraData>(); if (!res.cameraDepthTexture.IsValid()) return; var t = cam.cameraTargetDescriptor; var d = new TextureDesc(t.width, t.height) { colorFormat = UnityEngine.Experimental.Rendering.GraphicsFormat.R8G8_UNorm, enableRandomWrite = true, name = "Spire rays" };
                using (var b = g.AddUnsafePass<Data>("Spire: rays", out var q))
                {
                    q.depth = res.cameraDepthTexture; q.a = g.CreateTexture(d); d.name = "Spire rays, smooth"; q.b = g.CreateTexture(d); var e = new TextureDesc((t.width + 1) / 2, (t.height + 1) / 2) { colorFormat = UnityEngine.Experimental.Rendering.GraphicsFormat.R16G16B16A16_SFloat, enableRandomWrite = true, useMipMap = true, autoGenerateMips = false, filterMode = FilterMode.Trilinear, wrapMode = TextureWrapMode.Clamp, name = "Spire mirror" }; q.m = g.CreateTexture(e); q.vp = lastVP; q.last = last != null && have ? last.rt : (Texture)Texture2D.blackTexture; var wa = Isle.I && !Cave.On && !Inside.On ? Isle.I.Mirror_ : new Vector4(-1e6f, 0, 0, 0); q.water = wa; q.shade = Cave.On || Inside.On ? new Vector4(.10f, .09f, .12f, 1) : Shader.GetGlobalVector("_SpireShade") * .6f; var P = GL.GetGPUProjectionMatrix(cam.GetProjectionMatrix(), true); q.inv = (P * cam.GetViewMatrix()).inverse; q.size = new Vector4(t.width, t.height, 1f / t.width, 1f / t.height); q.eye = cam.worldSpaceCameraPos;
                    var s = Gfx.Sun; Vector3 L = s ? -s.transform.forward : Vector3.up; q.sun = new Vector4(L.x, L.y, L.z, s && Set.Shadow > 0 ? 1 : 0); q.set = new Vector4(Flip ? 1 : 0, 160, Cave.On || Inside.On ? .9f : 1.5f, 1);
                    b.UseTexture(q.depth, AccessFlags.Read); b.UseTexture(q.a, AccessFlags.ReadWrite); b.UseTexture(q.b, AccessFlags.ReadWrite); b.UseTexture(q.m, AccessFlags.ReadWrite); b.AllowPassCulling(false); b.AllowGlobalStateModification(true); b.SetGlobalTextureAfterPass(q.a, RaysId); b.SetGlobalTextureAfterPass(q.m, MirId);
                    b.SetRenderFunc((Data k, UnsafeGraphContext x) =>
                    {
                        var c = CommandBufferHelpers.GetNativeCommandBuffer(x.cmd); c.BuildRayTracingAccelerationStructure(world, Vector3.zero); int t0 = cs.FindKernel("Trace"), t1 = cs.FindKernel("Smooth"), X = ((int)k.size.x + 7) / 8, Y = ((int)k.size.y + 7) / 8;
                        c.SetComputeMatrixParam(cs, "_InvVP", k.inv); c.SetComputeVectorParam(cs, "_Size", k.size); c.SetComputeVectorParam(cs, "_Sun", k.sun); c.SetComputeVectorParam(cs, "_Eye", k.eye); c.SetComputeVectorParam(cs, "_Set", k.set); c.SetRayTracingAccelerationStructure(cs, t0, "_SpireWorld", world); c.SetComputeTextureParam(cs, t0, "_Depth", k.depth); c.SetComputeTextureParam(cs, t0, "_Out", k.a); c.DispatchCompute(cs, t0, X, Y, 1);
                        for (int i = 0; i < 2; i++) { c.SetComputeVectorParam(cs, "_Set", new Vector4(k.set.x, k.set.y, k.set.z, i == 0 ? 1 : 2)); c.SetComputeTextureParam(cs, t1, "_Depth", k.depth); c.SetComputeTextureParam(cs, t1, "_In", i == 0 ? k.a : k.b); c.SetComputeTextureParam(cs, t1, "_Out", i == 0 ? k.b : k.a); c.DispatchCompute(cs, t1, X, Y, 1); }
                        int t2 = cs.FindKernel("Mirror"); c.SetComputeMatrixParam(cs, "_LastVP", k.vp); c.SetComputeVectorParam(cs, "_Water", k.water); c.SetComputeVectorParam(cs, "_Shade", k.shade); c.SetRayTracingAccelerationStructure(cs, t2, "_SpireWorld", world); c.SetComputeTextureParam(cs, t2, "_Depth", k.depth); c.SetComputeTextureParam(cs, t2, "_Last", k.last); c.SetComputeTextureParam(cs, t2, "_Mir", k.m); c.DispatchCompute(cs, t2, (((int)k.size.x + 1) / 2 + 7) / 8, (((int)k.size.y + 1) / 2 + 7) / 8, 1); c.GenerateMips(((RTHandle)k.m).rt);
                        if (See) { int t3 = cs.FindKernel("Look"); c.SetRayTracingAccelerationStructure(cs, t3, "_SpireWorld", world); c.SetComputeTextureParam(cs, t3, "_Depth", k.depth); c.SetComputeTextureParam(cs, t3, "_See", See); c.DispatchCompute(cs, t3, (See.width + 7) / 8, (See.height + 7) / 8, 1); }
                    });
                }
            }
        }
        // the picture of the solid things is kept for the mirrors of the next one, with how far off each point was
        class KeepPass : ScriptableRenderPass
        {
            class Data { public TextureHandle c, d, o; public Material m; } Material mat;
            public KeepPass() { renderPassEvent = RenderPassEvent.AfterRenderingSkybox; ConfigureInput(ScriptableRenderPassInput.Depth); }
            public override void RecordRenderGraph(RenderGraph g, ContextContainer f)
            {
                var res = f.Get<UniversalResourceData>(); var cam = f.Get<UniversalCameraData>(); if (!mat) mat = new Material(Resources.Load<Shader>("SpireShaders/SpireKeep")); int w = Mathf.Max(8, cam.cameraTargetDescriptor.width / 2), h = Mathf.Max(8, cam.cameraTargetDescriptor.height / 2);
                if (last == null || last.rt.width != w || last.rt.height != h) { if (last != null) last.Release(); last = RTHandles.Alloc(w, h, colorFormat: UnityEngine.Experimental.Rendering.GraphicsFormat.R16G16B16A16_SFloat, useMipMap: true, autoGenerateMips: false, filterMode: FilterMode.Trilinear, wrapMode: TextureWrapMode.Clamp, name: "Spire last picture"); have = false; return; }
                using (var b = g.AddUnsafePass<Data>("Spire: keep the picture", out var q))
                {
                    q.c = res.activeColorTexture; q.d = res.cameraDepthTexture; q.o = g.ImportTexture(last); q.m = mat; b.UseTexture(q.c, AccessFlags.Read); if (q.d.IsValid()) b.UseTexture(q.d, AccessFlags.Read); b.UseTexture(q.o, AccessFlags.Write); b.AllowPassCulling(false); b.AllowGlobalStateModification(true);
                    b.SetRenderFunc((Data k, UnsafeGraphContext x) => { var c = CommandBufferHelpers.GetNativeCommandBuffer(x.cmd); Blitter.BlitCameraTexture(c, k.c, k.o, k.m, 0); c.GenerateMips(((RTHandle)k.o).rt); });
                }
                lastVP = GL.GetGPUProjectionMatrix(cam.GetProjectionMatrix(), true) * cam.GetViewMatrix(); have = true;
            }
        }
    }
}
