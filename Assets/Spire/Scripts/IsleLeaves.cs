// Leaves that let go of the trees of Floor One, ride the wind (Breeze) and lie a while on the ground.
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace SpireTest
{
    public partial class Isle
    {
        const int LeafMax = 260; struct Fallen { public Vector3 p, v; public float age, life, size, spin, ph; public Color32 c; public bool down; } readonly Fallen[] fall = new Fallen[LeafMax]; Mesh fallMesh; readonly Vector3[] fp = new Vector3[LeafMax * 8], fn = new Vector3[LeafMax * 8]; readonly Color32[] fc = new Color32[LeafMax * 8]; readonly List<int> close = new List<int>(); int fallTurn; readonly System.Random dice = new System.Random(5);
        public int LeavesNow { get { int n = 0; foreach (var f in fall) if (f.life > 0) n++; return n; } }
        float Dice(float a, float b) { return a + (b - a) * (float)dice.NextDouble(); }
        void Leaves(Vector3 eye)
        {
            if (!fallMesh)
            {
                fallMesh = new Mesh { name = "Falling leaves" }; fallMesh.MarkDynamic(); made.Add(fallMesh); var I = new int[LeafMax * 12]; for (int i = 0; i < LeafMax; i++) for (int s = 0; s < 2; s++) { int k = i * 12 + s * 6, q = i * 8 + s * 4; I[k] = q; I[k + 1] = q + (s == 0 ? 1 : 2); I[k + 2] = q + (s == 0 ? 2 : 1); I[k + 3] = q; I[k + 4] = q + (s == 0 ? 2 : 3); I[k + 5] = q + (s == 0 ? 3 : 2); }
                fallMesh.vertices = fp; fallMesh.normals = fn; fallMesh.colors32 = fc; fallMesh.triangles = I;
            }
            float dt = Mathf.Min(Time.deltaTime, .05f), T = Time.time; var way = Breeze.Way; float force = Breeze.Force;
            // the trees round about: looked up now and then
            if (fallTurn++ % 45 == 0) { close.Clear(); for (int c = 0; c < cells.Count; c++) if (cells[c].box.SqrDistance(eye) < 45 * 45) for (int i = 0; i < cells[c].at.Length; i++) if ((cells[c].at[i] - eye).sqrMagnitude < 50 * 50) { close.Add(c); close.Add(i); } }
            float want = close.Count / 2 * .22f * (.35f + 1.2f * Breeze.At(eye) * force) * dt; int born = (int)want + (dice.NextDouble() < want - (int)want ? 1 : 0);
            for (int i = 0; i < LeafMax; i++)
            {
                var L = fall[i]; int q = i * 8;
                if (L.life <= 0)
                {
                    if (born <= 0) continue; born--; int k = dice.Next(close.Count / 2) * 2; var ce = cells[close[k]]; int t = close[k + 1]; var m = ce.m[t]; float tall = ((Vector3)m.GetColumn(1)).magnitude, wide = ((Vector3)m.GetColumn(0)).magnitude, a = Dice(0, 6.283f), r = wide * Dice(.15f, .42f); var mat = tint[ce.kind[t] % 9]; var c = (Color)Vector4.Lerp(mat.GetVector("_C1"), mat.GetVector("_C2"), Dice(0, 1)); c.a = 0;
                    L = new Fallen { p = ce.at[t] + new Vector3(Mathf.Sin(a) * r, tall * Dice(.38f, .8f), Mathf.Cos(a) * r), life = Dice(14, 24), size = Dice(.05f, .095f), spin = Dice(-4, 4), ph = Dice(0, 6.283f), c = c };
                }
                L.age += dt; if (L.age > L.life) { L.life = 0; fall[i] = L; for (int j = 0; j < 8; j++) fp[q + j] = Vector3.zero; continue; }
                if (!L.down)
                {
                    float g = Breeze.At(L.p) * force; var to = way * (g * 3.4f) + new Vector3(Mathf.Sin(T * 1.9f + L.ph) * .7f, -.95f - .45f * Mathf.Sin(T * 2.6f + L.ph * 2) + g * .25f, Mathf.Cos(T * 1.6f + L.ph) * .7f); L.v = Vector3.Lerp(L.v, to, 1 - Mathf.Exp(-2.4f * dt)); L.p += L.v * dt; float y = Floor(L.p.x, L.p.z) + .03f; if (L.p.y < y) { if (Coast(L.p.x, L.p.z) < 1) L.life = Mathf.Min(L.life, L.age + 3); else { L.p.y = y; L.down = true; L.life = Mathf.Min(L.life, L.age + 5); } }
                }
                fall[i] = L; float s = L.size * Mathf.Clamp01(L.age * 3) * Mathf.Clamp01((L.life - L.age) * 1.2f); float yaw = L.ph + (L.down ? 0 : T * L.spin * .5f), roll = L.down ? .12f : Mathf.Sin(T * 3.1f + L.ph) * 1.1f, pitch = L.down ? .08f : Mathf.Cos(T * 2.3f + L.ph * 3) * .9f; var R = Quaternion.Euler(pitch * 57.3f, yaw * 57.3f, roll * 57.3f); Vector3 u = R * new Vector3(0, 0, s * 1.5f), v = R * new Vector3(s * .8f, 0, 0), n = R * Vector3.up, mid = n * (s * .25f);
                for (int f = 0; f < 2; f++) { int o = q + f * 4; fp[o] = L.p - u; fp[o + 1] = L.p - v + mid; fp[o + 2] = L.p + u; fp[o + 3] = L.p + v + mid; for (int j = 0; j < 4; j++) { fn[o + j] = f == 0 ? n : -n; fc[o + j] = L.c; } }
            }
            fallMesh.vertices = fp; fallMesh.normals = fn; fallMesh.colors32 = fc; fallMesh.bounds = new Bounds(eye, Vector3.one * 200); Graphics.RenderMesh(new RenderParams(props) { worldBounds = fallMesh.bounds, shadowCastingMode = ShadowCastingMode.Off, receiveShadows = true }, fallMesh, 0, Matrix4x4.identity);
        }
    }
}
