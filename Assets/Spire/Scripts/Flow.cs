// The particle simulation: tells the graphics card where something bursts, pushes or swirls; the rest is worked out there (SpireShaders/SpireFlow).
using System.Collections.Generic;
using System.Runtime.InteropServices;
using UnityEngine;
using UnityEngine.Rendering;

namespace SpireTest
{
    public static class Flow
    {
        [StructLayout(LayoutKind.Sequential)] struct Spout { public Vector3 p; public float spread; public Vector3 v; public float radius; public Vector4 c; public Vector3 q; public float life, size; public int kind, shape, first; }
        [StructLayout(LayoutKind.Sequential)] struct Push { public Vector3 p; public float r; public Vector3 dir; public float power, swirl; public Vector3 pad; }
        class Force { public Push u; public float t, l; }
        const int Max = 1 << 17, SpoutMax = 256, PushMax = 16; static ComputeShader cs; static Material mat; static GraphicsBuffer bits, spouts, pushes; static readonly List<Spout> S = new List<Spout>(); static readonly List<Force> F = new List<Force>(); static readonly Push[] P = new Push[PushMax];
        static int head, want, kEmit, kMove, kClean; static bool on; public static float Amount = 1; public static bool On { get { return on; } }

        public static void Init()
        {
            Drop(); S.Clear(); F.Clear(); want = head = 0; if (!SystemInfo.supportsComputeShaders) return; cs = Resources.Load<ComputeShader>("SpireShaders/SpireFlow"); var sh = Resources.Load<Shader>("SpireShaders/SpireFlow"); if (!cs || !sh || !sh.isSupported) return;
            kEmit = cs.FindKernel("Emit"); kMove = cs.FindKernel("Move"); kClean = cs.FindKernel("Clean"); if (!cs.IsSupported(kMove)) return; bits = new GraphicsBuffer(GraphicsBuffer.Target.Structured, Max, 64); spouts = new GraphicsBuffer(GraphicsBuffer.Target.Structured, SpoutMax, Marshal.SizeOf<Spout>()); pushes = new GraphicsBuffer(GraphicsBuffer.Target.Structured, PushMax, Marshal.SizeOf<Push>());
            mat = new Material(sh); mat.SetBuffer("_Bits", bits); foreach (int k in new[] { kEmit, kMove, kClean }) cs.SetBuffer(k, "_Bits", bits); cs.SetBuffer(kEmit, "_Spouts", spouts); cs.SetBuffer(kMove, "_Pushes", pushes); cs.SetInt("_Max", Max); cs.Dispatch(kClean, Max / 64, 1, 1); on = true;
        }
        public static void Drop() { on = false; bits?.Dispose(); spouts?.Dispose(); pushes?.Dispose(); bits = spouts = pushes = null; if (mat) Object.Destroy(mat); mat = null; }
        public static void Clear() { S.Clear(); F.Clear(); want = 0; if (on) cs.Dispatch(kClean, Max / 64, 1, 1); }
        static void Put(int kind, int shape, Vector3 p, Vector3 v, Vector3 q, float radius, float spread, int n, Color c, float size, float life, float a = 1)
        {
            if (!on || n < 1 || TroupeInk.Mute) return; n = Mathf.Max(1, (int)(n * Amount * Hue.Now.S)); size *= Hue.Now.Z; /* MASTERY */ if (S.Count >= SpoutMax || want + n > 32000) return; S.Add(new Spout { p = p, v = v, q = q, radius = radius, spread = spread, c = new Vector4(c.r, c.g, c.b, a), life = life, size = size, kind = kind, shape = shape, first = want }); want += n;
        }
        static float Size(int e) { return e == 0 ? .034f : e == 1 ? .062f : e == 2 ? .020f : e == 3 ? .020f : e == 4 ? .055f : e >= 6 ? .056f : .022f; }
        static float Life(int e) { return e == 0 ? .75f : e == 1 ? .70f : e == 2 ? .95f : e == 3 ? .34f : e == 4 ? .95f : e == 8 ? .52f : e >= 6 ? .85f : .9f; }
        // a cloud of an element at one place
        public static void Puff(int e, Vector3 at, Vector3 v, float radius, float spread, int n, Color c, float size = 1, float life = 1, float a = 1) { Put(e, 0, at, v, Vector3.zero, radius, spread, n, c, Size(e) * size, Life(e) * life, a); }
        // along a line, such as a blade's edge
        public static void Line(int e, Vector3 a, Vector3 b, Vector3 v, float radius, float spread, int n, Color c, float size = 1, float life = 1) { Put(e, 3, a, v, b, radius, spread, n, c, Size(e) * size, Life(e) * life); }
        // along a sweep round the body: out away from it, along with it
        public static void Arc(int e, Vector3 at, float yaw, float r, float arc, float tilt, float out_, float along, int n, Color c, float size = 1, float life = 1) { Put(e, 1, at, new Vector3(tilt, out_, along), new Vector3(yaw, arc, r), .10f, .8f, n, c, Size(e) * size, Life(e) * life); }
        // a ring that runs over the ground
        public static void Ring(int e, Vector3 at, float r, float out_, float up, int n, Color c, float size = 1, float life = 1) { Put(e, 2, at, Vector3.zero, new Vector3(r, out_, up), .12f, .7f, n, c, Size(e) * size, Life(e) * life); }
        public static void Smoke(Vector3 at, float r, float out_, int n, Color c, float a = .28f) { Put(5, 2, at, Vector3.zero, new Vector3(r, out_, 1.1f), .2f, .5f, n, c, .30f, 1.15f, a); }
        /// shadow that hangs where a blade went by
        public static void Murk(Vector3 at, float yaw, float r, float arc, float tilt, float out_, float along, int n, Color c, float a) { Put(5, 1, at, new Vector3(tilt, out_, along), new Vector3(yaw, arc, r), .14f, .4f, n, c, .20f, .75f, a); }
        public static void Stones(Vector3 at, float r, float out_, int n, Color c) { Put(5, 2, at, Vector3.zero, new Vector3(r, out_, 7), .1f, 1.2f, n, c, .040f, .95f); }
        // air that is thrown aside, or turned round, for a moment
        public static void Blast(Vector3 at, float r, float power, float swirl = 0, float l = .18f, Vector3 dir = default) { if (F.Count >= PushMax) F.RemoveAt(0); F.Add(new Force { u = new Push { p = at, r = r, power = power, swirl = swirl, dir = dir }, l = l }); }

        public static void Tick(float dt)
        {
            if (!on) return; var H = Fight.P; cs.SetFloat("_T", Fight.T % 600); cs.SetFloat("_Dt", Mathf.Min(dt, .05f)); cs.SetVector("_Hero", H != null ? new Vector4(H.pos.x, H.pos.y + H.height, H.pos.z, .26f) : new Vector4(0, -99, 0, .1f));
            if (want > 0) { spouts.SetData(S); cs.SetInt("_New", want); cs.SetInt("_SpoutN", S.Count); cs.SetInt("_Head", head); cs.Dispatch(kEmit, (want + 63) / 64, 1, 1); head = (head + want) % Max; S.Clear(); want = 0; }
            int n = 0; for (int i = F.Count - 1; i >= 0; i--) { var f = F[i]; f.t += dt; if (f.t > f.l) { F.RemoveAt(i); continue; } var u = f.u; float k = 1 - f.t / f.l; u.power *= k; u.swirl *= k; u.dir *= k; P[n++] = u; } pushes.SetData(P); cs.SetInt("_PushN", n); if (dt > 0) cs.Dispatch(kMove, Max / 64, 1, 1);
        }
        public static void Draw() { if (!on) return; var rp = new RenderParams(mat) { worldBounds = new Bounds(Vector3.zero, Vector3.one * 4000), shadowCastingMode = ShadowCastingMode.Off, receiveShadows = false }; Graphics.RenderPrimitives(rp, MeshTopology.Triangles, Max * 6, 1); }
    }
}
