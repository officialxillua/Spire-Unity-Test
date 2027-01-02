// Looking at a creature (Owen, 1 January: "inspect the enemies and have it highlight them in a blue outline"). Later the people and the players too (InspectPeople.cs). With the mouse free (Ctrl) the one under the pointer gets a blue line round it; a click opens its card (MenusInspect.cs).
// The line is drawn by a small pass of its own at the end of the picture, and only while there is somebody to draw it round. By Jerry Jr.
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.RenderGraphModule;
using UnityEngine.Rendering.Universal;

namespace SpireTest
{
    [DefaultExecutionOrder(240)]
    public class Inspect : MonoBehaviour
    {
        /// under the pointer, and the one whose card is open
        public static Seen Over { get; private set; } public static Seen Open { get; private set; } const float Far = 70, Close = 45;
        static Inspect I; static Line line; static Seen of; static readonly List<Renderer> body = new List<Renderer>(), found = new List<Renderer>(); static float again;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void Anew() { I = null; line = null; Over = Open = of = null; body.Clear(); found.Clear(); again = 0; }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)] static void Boot() { if (I || Application.isBatchMode) return; var g = new GameObject("Inspect"); DontDestroyOnLoad(g); I = g.AddComponent<Inspect>(); }
        void OnEnable() { RenderPipelineManager.beginCameraRendering += Begin; } void OnDisable() { RenderPipelineManager.beginCameraRendering -= Begin; }

        static bool Free { get { return In.Loose && !In.Robot && Cam.C != null && Fight.P != null && Menus.win == Win.None && !MapView.Open && !Loading.On; } }
        static bool Fits(Foe f) { return f != null && f.Hittable && !(f is Duelist) && !(f is PvpFoe) && (f.pos - Fight.P.pos).sqrMagnitude < Far * Far && !(f is Animal a && a.Buried); }
        public static float High(Foe f) { var a = f as Animal; if (a != null) return a.K.h; var c = f as CampFoe; if (c != null) return c.K.k.h; return 1.9f * f.d.s * Mathf.Max(1, f.reach); }
        static bool Still(Seen s) { return s.f != null ? Fits(s.f) : s.t && s.t.gameObject.activeInHierarchy && (s.t.position - Fight.P.pos).sqrMagnitude < Close * Close; }
        public static void Shut() { Open = null; }
        void Update()
        {
            if (!Free) { Over = Open = null; InspectPeople.Rest(); return; } if (Open != null && !Still(Open)) Open = null; Over = Under(In.Pointer); if (Down && Menus.OnCross(In.Pointer)) Shut(); else if (Down && !Menus.OnCard(In.Pointer)) { var was = Open; Open = Over; if (Open != null && !Open.Is(was)) Sfx.Play("tick", .5f); }
        }
        static bool Down
        {
#if ENABLE_INPUT_SYSTEM
            get { var m = UnityEngine.InputSystem.Mouse.current; return !In.Chat && m != null && m.leftButton.wasPressedThisFrame; }
#else
            get { return !In.Chat && Input.GetMouseButtonDown(0); }
#endif
        }
        // the nearest one whose body, taken as a thick upright line, lies under the pointer
        static Seen Under(Vector2 m)
        {
            Foe best = null; Seen who = null; float near = 1e9f; foreach (var f in Fight.Foes) if (Fits(f) && On(m, f.pos + Vector3.up * f.height, High(f), f.r, ref near)) best = f;
            foreach (var s in InspectPeople.Near(Fight.P.pos, Close)) if (s.t && s.t.gameObject.activeInHierarchy && On(m, s.t.position, 1.75f, .3f, ref near)) who = s;
            if (who != null) return who; if (best == null) return null; if (Over != null && Over.f == best) return Over; if (Open != null && Open.f == best) return Open; return new Seen { f = best };
        }
        static bool On(Vector2 m, Vector3 at, float h, float wide, ref float near)
        {
            var c = Cam.C; float r = Mathf.Max(wide, h * .28f); Vector3 a = c.WorldToScreenPoint(at + Vector3.up * h * .15f), b = c.WorldToScreenPoint(at + Vector3.up * h * .9f); if (a.z < .5f || b.z < .5f || a.z > near) return false;
            float px = Mathf.Max(16, ((Vector2)(c.WorldToScreenPoint(at + c.transform.right * r + Vector3.up * h * .15f) - a)).magnitude); Vector2 p = a, d = (Vector2)b - p; float t = Mathf.Clamp01(Vector2.Dot(m - p, d) / Mathf.Max(1, d.sqrMagnitude)); if ((m - p - d * t).sqrMagnitude > px * px) return false; near = a.z; return true;
        }

        // ---- the blue line ----
        static Transform Root(Seen s) { if (s.f == null) return s.t; var f = s.f; var a = f as Animal; if (a != null) return a.Root; var c = f as CampFoe; if (c != null) return c.body != null ? c.body.root : null; return f.rig != null ? f.rig.root : null; }
        static void Gather(Seen f)
        {
            if (f.Is(of) && Time.unscaledTime < again) return; of = f; again = Time.unscaledTime + .5f; body.Clear(); var t = Root(f); if (!t) return; t.GetComponentsInChildren(false, found);
            foreach (var r in found) if ((r is SkinnedMeshRenderer || r is MeshRenderer) && r.enabled && r.shadowCastingMode != ShadowCastingMode.ShadowsOnly && r.sharedMaterial != null && r.sharedMaterial.renderQueue < 3000 && body.Count < 60) body.Add(r); found.Clear();
        }
        static void Begin(ScriptableRenderContext x, Camera cam)
        {
            var f = Over ?? Open; if (f == null || cam != Cam.C || !(f.f != null ? f.f.Alive : f.t && f.t.gameObject.activeInHierarchy)) return; Gather(f); if (body.Count == 0) return; if (line == null) { var s = Resources.Load<Shader>("SpireShaders/SpireInspect"); if (!s || !s.isSupported) return; line = new Line(s); } var q = cam.GetUniversalAdditionalCameraData().scriptableRenderer; if (q != null) q.EnqueuePass(line);
        }
        class Line : ScriptableRenderPass
        {
            class Data { public int n; } const int Ways = 12; readonly Material[] m = new Material[Ways]; static readonly int Off = Shader.PropertyToID("_Off");
            public Line(Shader s) { renderPassEvent = RenderPassEvent.BeforeRenderingPostProcessing; for (int i = 0; i < Ways; i++) m[i] = new Material(s) { hideFlags = HideFlags.HideAndDontSave }; }
            static int Parts(Renderer r) { var k = r as SkinnedMeshRenderer; if (k != null) return k.sharedMesh ? k.sharedMesh.subMeshCount : 0; var f = r.GetComponent<MeshFilter>(); return f && f.sharedMesh ? f.sharedMesh.subMeshCount : 0; }
            public override void RecordRenderGraph(RenderGraph g, ContextContainer c)
            {
                var res = c.Get<UniversalResourceData>(); var cam = c.Get<UniversalCameraData>(); if (!res.activeColorTexture.IsValid() || !res.activeDepthTexture.IsValid()) return; float w = Mathf.Max(1.5f, cam.cameraTargetDescriptor.height / 1080f * 2.4f);
                for (int i = 0; i < Ways; i++) { float a = i * Mathf.PI * 2 / Ways; m[i].SetVector(Off, new Vector4(Mathf.Cos(a) * w, Mathf.Sin(a) * w, 0, 0)); }
                using (var b = g.AddRasterRenderPass<Data>("Spire: the line round a creature", out var q))
                {
                    q.n = body.Count; b.SetRenderAttachment(res.activeColorTexture, 0, AccessFlags.ReadWrite); b.SetRenderAttachmentDepth(res.activeDepthTexture, AccessFlags.ReadWrite); b.AllowPassCulling(false);
                    b.SetRenderFunc((Data k, RasterGraphContext x) =>
                    {
                        foreach (var r in body) if (r) for (int s = Parts(r) - 1; s >= 0; s--) x.cmd.DrawRenderer(r, shape, s, 0);
                        foreach (var r in body) if (r) for (int s = Parts(r) - 1; s >= 0; s--) for (int i = 0; i < Ways; i++) x.cmd.DrawRenderer(r, m[i], s, 1);
                    });
                }
            }
            Material plain; Material shape { get { if (!plain) plain = new Material(m[0].shader) { hideFlags = HideFlags.HideAndDontSave }; return plain; } }
        }
    }
}
