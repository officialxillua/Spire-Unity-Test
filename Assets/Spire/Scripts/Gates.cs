// The two portals beside the great gate and the mirror where one changes looks. Sculpted models in the game's own paint, with the same strokes as the city (Resources/SpireGates, made by gates/ex.py and style.py),
// in each arch a whirl that is deep, and in the golden frame a mirror that really shows what stands before it. The older pieces of the town model that stood there are taken out.
using System;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace SpireTest
{
    public static class Gates
    {
        const int Corners = 175858;
        // first corner and number of corners of what stood there before, in the model "town"
        static readonly int[] Old = { 13436, 270, 14642, 144, 14930, 144, 16820, 126, 17234, 144, 17522, 144, 19070, 144, 19880, 126, 21122, 270, 21950, 126, 165562, 1216, 168606, 1972, 170650, 614 };
        static readonly Vector3[] At = { new Vector3(10.64f, 0, -24.16f), new Vector3(-10.64f, 0, -24.16f), new Vector3(21.98f, 0, -7.6f) }, Front = { new Vector3(-.403f, 0, .915f), new Vector3(.403f, 0, .915f), new Vector3(-.935f, 0, .354f) };
        static readonly string[] Names = { "tower", "arena", "mirror" }; static readonly float[] mid = new float[3], wide = new float[3]; static readonly Vector3[] X = new Vector3[3]; public static bool Ready;

        public static void City(Transform city)
        {
            Ready = false; if (!city || city.Find("Gate tower")) { Ready = city; return; } if (!Resources.Load<TextAsset>("SpireGates/tower")) { Debug.LogWarning("Spire: the new portals are missing (Resources/SpireGates)"); return; }
            MeshFilter town = null; foreach (var f in city.GetComponentsInChildren<MeshFilter>(true)) if (f.name == "town") { town = f; break; }
            if (!town || !town.sharedMesh || !town.sharedMesh.isReadable || town.sharedMesh.vertexCount != Corners) { Debug.LogWarning("Spire: the town model has changed since the portals were measured, so the old ones stay. Scripts/Gates.cs needs a new count."); return; }
            town.sharedMesh = Water.Without(town.sharedMesh, Old);
            for (int i = 0; i < 3; i++)
            {
                X[i] = Vector3.Cross(Vector3.up, -Front[i]).normalized; var g = new GameObject("Gate " + Names[i]); g.transform.SetParent(city, false); g.transform.localPosition = At[i]; g.transform.localRotation = Quaternion.LookRotation(-Front[i], Vector3.up); Model(g.transform, i);
                if (i < 2) { var w = new GameObject("Whirl"); w.transform.SetParent(g.transform, false); w.transform.localPosition = new Vector3(0, mid[i], .02f); w.AddComponent<MeshFilter>().sharedMesh = Disc(wide[i], wide[i], 48); var r = w.AddComponent<MeshRenderer>(); var m = new Material(Mats.Get("SpirePortal", i)) { name = "Whirl " + Names[i] }; m.SetFloat("_Kind", i); m.SetFloat("_R", wide[i]); r.sharedMaterial = m; r.shadowCastingMode = ShadowCastingMode.Off; r.receiveShadows = false; w.AddComponent<GateGone>().mesh = w.GetComponent<MeshFilter>().sharedMesh; }
                else { var w = new GameObject("Glass"); w.transform.SetParent(g.transform, false); w.transform.localPosition = new Vector3(0, 2.52f, .03f); w.AddComponent<MeshFilter>().sharedMesh = Disc(.74f, 1.53f, 48); var r = w.AddComponent<MeshRenderer>(); r.shadowCastingMode = ShadowCastingMode.Off; r.sharedMaterial = new Material(Mats.Get("SpireGlass", 0)) { name = "Glass" }; w.AddComponent<GateGone>().mesh = w.GetComponent<MeshFilter>().sharedMesh; w.AddComponent<Glass>(); }
            }
            Ready = true;
        }
        static void Model(Transform up, int k)
        {
            string n = Names[k]; var t = Resources.Load<TextAsset>("SpireGates/" + n); var d = t.bytes; Resources.UnloadAsset(t); int o = 4; mid[k] = BitConverter.ToSingle(d, o); wide[k] = BitConverter.ToSingle(d, o + 4); int c = BitConverter.ToInt32(d, o + 8); o += 12;
            var m = new Material(Mats.Get("SpireGate", k)) { name = "Gate " + n }; m.SetTexture("_MainTex", Pic(n, "_c")); m.SetTexture("_Surf", Surf(n)); m.SetFloat("_Kind", k); var L = new LOD[c]; for (int j = 0; j < c; j++)
            {
                int nv = BitConverter.ToInt32(d, o), ni = BitConverter.ToInt32(d, o + 4); o += 8; var P = new Vector3[nv]; var N = new Vector3[nv]; var U = new Vector2[nv]; for (int i = 0; i < nv; i++, o += 24) { P[i] = new Vector3(BitConverter.ToSingle(d, o), BitConverter.ToSingle(d, o + 4), BitConverter.ToSingle(d, o + 8)); N[i] = new Vector3((sbyte)d[o + 12], (sbyte)d[o + 13], (sbyte)d[o + 14]).normalized; U[i] = new Vector2(BitConverter.ToSingle(d, o + 16), BitConverter.ToSingle(d, o + 20)); }
                var I = new int[ni]; Buffer.BlockCopy(d, o, I, 0, ni * 4); o += ni * 4; var q = new Mesh { name = n + j }; q.vertices = P; q.normals = N; q.uv = U; q.triangles = I; q.RecalculateBounds(); var g = new GameObject(n + j); g.transform.SetParent(up, false); g.AddComponent<MeshFilter>().sharedMesh = q; g.AddComponent<GateGone>().mesh = q; var r = g.AddComponent<MeshRenderer>(); r.sharedMaterial = m; L[j] = new LOD(j == 0 ? .16f : .012f, new Renderer[] { r });
            }
            var l = up.gameObject.AddComponent<LODGroup>(); l.SetLODs(L); l.RecalculateBounds();
        }
        static Texture2D Pic(string n, string s) { var a = Resources.Load<TextAsset>("SpireGates/" + n + s); var t = Kept.Pic("gate_" + n + s, a.bytes); t.name = n + s; t.wrapMode = TextureWrapMode.Clamp; t.anisoLevel = 6; Resources.UnloadAsset(a); return t; }
        // which of the game's surfaces every spot is made of: a small picture of whole numbers, never blended
        static Texture2D Surf(string n) { var a = Resources.Load<TextAsset>("SpireGates/" + n + "_m"); var p = new Texture2D(2, 2, TextureFormat.RGBA32, false, true); p.LoadImage(a.bytes); var c = p.GetPixels32(); var d = new byte[c.Length]; for (int i = 0; i < d.Length; i++) d[i] = c[i].r; var t = new Texture2D(p.width, p.height, TextureFormat.R8, false, true) { name = n + " surfaces", filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp }; t.LoadRawTextureData(d); t.Apply(false, true); UnityEngine.Object.Destroy(p); Resources.UnloadAsset(a); return t; }
        // rings of corners, seen from both sides by the shader
        static Mesh Disc(float a, float b, int n)
        {
            int k = 5; var P = new Vector3[1 + n * k]; var U = new Vector2[P.Length]; var I = new int[n * 3 + n * (k - 1) * 6]; int o = 0; for (int j = 0; j < k; j++) for (int i = 0; i < n; i++) { float t = i * Mathf.PI * 2 / n, r = (j + 1f) / k; var u = new Vector2(Mathf.Cos(t) * r, Mathf.Sin(t) * r); P[1 + j * n + i] = new Vector3(u.x * a, u.y * b, 0); U[1 + j * n + i] = u; }
            for (int i = 0; i < n; i++) { int e = (i + 1) % n; I[o++] = 0; I[o++] = 1 + e; I[o++] = 1 + i; for (int j = 1; j < k; j++) { int p = 1 + (j - 1) * n; I[o++] = p + i; I[o++] = p + e; I[o++] = p + n + e; I[o++] = p + i; I[o++] = p + n + e; I[o++] = p + n + i; } }
            var N = new Vector3[P.Length]; for (int i = 0; i < N.Length; i++) N[i] = Vector3.back; var m = new Mesh { name = "disc" }; m.vertices = P; m.normals = N; m.uv = U; m.triangles = I; m.RecalculateBounds(); return m;
        }
        public static Vector3 Heart(int i) { return At[i] + Vector3.up * mid[i]; }
        static float R(float n) { return Mathf.Repeat(Mathf.Sin(n * 91.17f) * 4375.85f, 1); }
        // what drifts round them: motes that are drawn into the arch, sparks and fire at the arena
        public static void Draw(float T, Vector3 eye)
        {
            for (int i = 0; i < 2; i++)
            {
                var c = Heart(i); if ((c - eye).sqrMagnitude > 70 * 70) continue; var col = i == 0 ? new Color(.45f, .92f, .84f) : new Color(1, .52f, .24f); var f = Front[i]; float w = wide[i];
                for (int j = 0; j < 26; j++) { float n = j * 3.7f + i * 50, k = Mathf.Repeat(T * (.10f + .10f * R(n)) + R(n + 1), 1), a = R(n + 2) * 6.283f + k * (i == 0 ? 5 : -5), r = w * Mathf.Lerp(1.35f, .15f, k), z = Mathf.Lerp(1.6f, .05f, k); var p = c + (X[i] * Mathf.Cos(a) + Vector3.up * Mathf.Sin(a)) * r + f * z; Fx.Dot(p, .035f + .03f * R(n + 3), Color.Lerp(col, Color.white, R(n + 4) * .6f), Mathf.Sin(k * Mathf.PI) * .9f); }
                // brushed ribbons of light that the arch draws in from the air before it
                Color rim = i == 0 ? new Color(.56f, .92f, .83f) : new Color(1, .70f, .34f), pale = i == 0 ? new Color(.93f, 1, .95f) : new Color(1, .95f, .76f); for (int j = 0; j < 9; j++)
                {
                    float sd = Mathf.Repeat(j * .618f, 1), z0 = Mathf.Repeat(j * .377f, 1), g = Mathf.Repeat(T * (.11f + .05f * z0) + sd, 1), wa = 0, ka = 0; Vector3 pa = c; const int M = 16; for (int q = 0; q <= M; q++)
                    {
                        float u = q / (float)M, K = g * 1.32f - .30f + u * .30f, k = Mathf.Clamp01(K), a = (sd * 7.31f + k * 4.4f) * (i == 0 ? 1 : -1), r = w * Mathf.Lerp(1.42f, .30f, k * k * (3 - 2 * k) * .5f + k * .5f), e = K > 0 && K < 1 ? Mathf.Clamp01(k / .18f) * Mathf.Clamp01((1 - k) / .18f) : 0, wb = (.035f + .075f * z0) * Mathf.Sin(Mathf.PI * u) * (1 - .55f * k);
                        var pb = c + (X[i] * Mathf.Cos(a) + Vector3.up * Mathf.Sin(a)) * r + f * (Mathf.Lerp(1.9f, .10f, k) + .12f * Mathf.Sin(k * 9 + sd * 20)); if (q > 0 && (ka > 0 || e > 0)) { Fx.Strip(pa, pb, wa, wb, rim, ka * .85f, e * .85f, false); Fx.Strip(pa, pb, wa * .45f, wb * .45f, pale, ka, e, false); } pa = pb; wa = wb; ka = e;
                    }
                }
                Fx.Dot(c + f * .3f, w * 1.7f, col, .10f + .02f * Mathf.Sin(T * 1.7f));
                if (i == 0) { var top = At[0] + Vector3.up * 7.7f; Fx.Dot(top + f * .1f, 1.1f, col, .30f + .06f * Mathf.Sin(T * 1.3f)); continue; }
                // the two bowls of fire
                for (int s = -1; s < 2; s += 2) { var b = At[1] + X[1] * (3.12f * s) + f * 1.86f + Vector3.up * 1.75f; Fx.Dot(b + Vector3.up * .3f, .95f + .08f * Mathf.Sin(T * 11 + s), Fx.Fire, .22f); for (int j = 0; j < 9; j++) { float n = j * 5.3f + s * 9, k = Mathf.Repeat(T * (.7f + .5f * R(n)) + R(n + 1), 1); var p = b + new Vector3((R(n + 2) - .5f) * .5f + .1f * Mathf.Sin(T * 5 + n), k * (1 + .5f * R(n + 4)), (R(n + 3) - .5f) * .5f) * (1 - k * .35f); Fx.Dot(p, .17f * (1 - k) + .025f, Color.Lerp(new Color(1, .75f, .3f), new Color(1, .30f, .1f), k), (1 - k) * .55f); } }
            }
        }
    }
    public class GateGone : MonoBehaviour { public Mesh mesh; void OnDestroy() { if (mesh) Destroy(mesh); } }
    // The mirror. What it shows is seen from the eye's own reflection, through the frame as through a window: an eye behind the glass whose view begins at the glass, so nothing behind it is in the way and nothing is turned
    // inside out. It only works while somebody is near and the glass can be seen, and rests every second picture further off or when the computer is busy.
    public class Glass : MonoBehaviour
    {
        const float A = .74f, B = 1.53f, Far = 17; Camera eye; RenderTexture pic; Material mat; Renderer r; readonly Plane[] planes = new Plane[6]; float show; bool drawn; int turn; public static bool Off;
        static readonly int Way = Shader.PropertyToID("_Way"), Show = Shader.PropertyToID("_Show");
        void Start()
        {
            r = GetComponent<Renderer>(); mat = r.sharedMaterial; pic = new RenderTexture(640, 1312, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { name = "Mirror", antiAliasing = 2, useMipMap = false, filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp }; mat.SetTexture("_Pic", pic); mat.SetFloat(Show, 0);
            eye = new GameObject("Eye behind the glass").AddComponent<Camera>(); eye.transform.SetParent(transform, false); eye.enabled = false; eye.targetTexture = pic; eye.clearFlags = CameraClearFlags.Skybox; eye.allowHDR = false; eye.allowMSAA = true; eye.depth = -20; eye.useOcclusionCulling = false; eye.cullingMask = ~(1 << 31);
            var d = eye.GetUniversalAdditionalCameraData(); d.renderPostProcessing = false; d.renderShadows = false; d.requiresColorOption = CameraOverrideOption.Off; d.requiresDepthOption = CameraOverrideOption.Off; d.antialiasing = AntialiasingMode.None;
        }
        void LateUpdate()
        {
            var C = Cam.C; if (!C || !eye) return; Vector3 n = -transform.forward, m = transform.position, e = C.transform.position; float d = Vector3.Dot(e - m, n), q = (e - m).magnitude; bool on = !Off && d > .05f && q < Far && !Inside.On && !Cave.On; if (on) { GeometryUtility.CalculateFrustumPlanes(C, planes); on = GeometryUtility.TestPlanesAABB(planes, r.bounds); }
            float want = on && (drawn || show > 0) ? Mathf.Clamp01((Far - q) / 3) : 0; show = on ? Mathf.MoveTowards(show, want, Time.unscaledDeltaTime * 4) : 0; mat.SetFloat(Show, show);
            turn++; int rest = Lean.Level > 2 ? 3 : q > 9 || Lean.Level > 0 ? 2 : 1; bool go = on && (turn % rest == 0 || !drawn); eye.enabled = go; if (!on) drawn = false; if (!go) return; drawn = true;
            var p = e - n * (2 * d); eye.transform.SetPositionAndRotation(p, Quaternion.LookRotation(n, Vector3.up)); var c = eye.transform.InverseTransformPoint(m); float near = Mathf.Max(d, .02f), far = near + 90; eye.nearClipPlane = near; eye.farClipPlane = far;
            var P = Matrix4x4.Frustum(c.x - A, c.x + A, c.y - B, c.y + B, near, far); eye.projectionMatrix = P; mat.SetMatrix(Way, P * eye.worldToCameraMatrix);
        }
        void OnDisable() { if (eye) eye.enabled = false; drawn = false; show = 0; }
        void OnDestroy() { if (pic) { pic.Release(); Destroy(pic); } }
    }
}
