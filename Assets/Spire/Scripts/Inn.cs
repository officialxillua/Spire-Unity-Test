// The Gilded Lute, the tavern on the square, as in the browser game: one simply walks in. Its walls, tables, stairs and gallery are where they are drawn, two doors swing open for whoever comes, the eaves are closed,
// guests sit, dance, serve and come and go, a band of four plays on the stage, and everybody hears the same bar of the same tune, because the clock of the world says which one it is.
// A place in the house: u along the front, w towards the square (the front wall is at 4.75, the back wall at -4.75), as in the plan of the browser game.
using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

namespace SpireTest
{
    public static class Inn
    {
        const float S8 = .38268343f, C8 = .92387953f, Far = 31.005f, Fy = .045f, H = 3.15f, Dw = 2.3f, Dz = 4.75f, Dh = 3.1f, Stage = .32f, Turn = Mathf.PI / 8;
        // floor and outer walls: from z0 to z1, half as wide at z0, at z1; how high
        static readonly float[] In0 = { -4.75f, 4.75f, 9.4f, 6.65f }, Out0 = { -5.05f, 5.05f, 9.79f, 6.86f }; const float Roof = 5.58f, G0 = -4.75f, G1 = -2.55f, Sx0 = 6.45f, Sx1 = 7.4f, Sz0 = 1.2f, Sz1 = -2.55f;
        static readonly float[] Boxes = { -9.6f, .42f, -4.9f, -2.08f, 1.1f, 2.2f, 6.05f, 2.75f, 5, .4f, -8.7f, -6.8f, -.7f, 1.95f, 5, 6.4f, 9.4f, -2.55f, 1.15f, 2, 1.05f, 3.25f, -4.04f, -3.2f, .8f, 3.85f, 6.05f, -4.04f, -3.2f, .8f }, Rounds = { -4.6f, 3.05f, .55f, -2.35f, 1.15f, .55f, -5, 0, .55f }, Upper = { -5.6f, -4.05f, -2.2f, -4.05f };
        class Chair { public float u, w, a; public int l; public bool taken; } static readonly List<Chair> chairs = new List<Chair>(); static readonly int[] Taken = { 0, 2, 3, 8, 10, 13, 22 };
        static bool built, me_; static int level; static float pu, pw; static Transform up; static readonly Transform[] leaf = new Transform[2]; static float open; static Mesh[] made = new Mesh[0];
        /// the hero stands inside
        public static bool In { get { return built && me_ && Game.Now == Mode.City; } }
        static void Local(Vector3 p, out float u, out float w) { u = p.x * C8 - p.z * S8; w = Far - (p.x * S8 + p.z * C8); }
        static Vector3 World(float u, float w, float y = 0) { float v = Far - w; return new Vector3(u * C8 + v * S8, y, -u * S8 + v * C8); }
        static float Yaw(float a) { return Mathf.PI - a + Turn; }
        static float Half(float[] Z, float w) { return Mathf.Lerp(Z[2], Z[3], Mathf.Clamp01((w - Z[0]) / (Z[1] - Z[0]))); }
        static bool On(float[] Z, float u, float w, float m) { return w > Z[0] - m && w < Z[1] + m && Mathf.Abs(u) < Half(Z, w) + m; }
        static bool Gap(float u, float w) { return Mathf.Abs(u) < Dw / 2 + .1f && w > Dz - .2f && w < Dz + .9f; }

        // ---- where one can stand ----
        static void Floor(ref float u, ref float w, float m)
        {
            for (int n = 0; n < 3; n++)
            {
                float q = Mathf.Clamp(w, In0[0] + m, In0[1] - m), h = Half(In0, q) - m, au = Mathf.Clamp(u, -h, h), aw = q, bu = Mathf.Clamp(u, -Dw / 2 + m, Dw / 2 - m), bw = Mathf.Clamp(w, Dz - .6f, Dz + 1.3f); if ((new Vector2(bu - u, bw - w)).sqrMagnitude < (new Vector2(au - u, aw - w)).sqrMagnitude) { u = bu; w = bw; } else { u = au; w = aw; }
                bool hit = false; for (int i = 0; i < Boxes.Length; i += 5)
                {
                    float a = Boxes[i] - m, c = Boxes[i + 1] + m, d = Boxes[i + 2] - m, e = Boxes[i + 3] + m; if (u <= a || u >= c || w <= d || w >= e) continue; hit = true; float W = Half(In0, w) - m; float q0 = a < -W ? 99 : u - a, q1 = c > W ? 99 : c - u, q2 = d < In0[0] + m ? 99 : w - d, q3 = e > In0[1] - m ? 99 : e - w, k = Mathf.Min(Mathf.Min(q0, q1), Mathf.Min(q2, q3)); if (k == q0) u = a; else if (k == q1) u = c; else if (k == q2) w = d; else w = e;
                }
                for (int i = 0; i < Rounds.Length; i += 3) { float x = u - Rounds[i], z = w - Rounds[i + 1], d = Mathf.Max(.01f, Mathf.Sqrt(x * x + z * z)), r = Rounds[i + 2] + m - .04f; if (d < r) { hit = true; u = Rounds[i] + x / d * r; w = Rounds[i + 1] + z / d * r; } } if (!hit) break;
            }
        }
        /// says true when the house alone decides where somebody stands
        public static bool Keep(ref Vector3 p)
        {
            if (!built) return false; var P = Fight.P; bool me = P != null && p == P.pos; float u, w; Local(p, out u, out w); if (Mathf.Abs(u) > 13 || w < -9 || w > 13) { if (me) { me_ = false; level = 0; pu = 1e6f; } return false; }
            const float m = .33f; bool inside = On(In0, u, w, .15f);
            if (me)
            {
                if (new Vector2(u - pu, w - pw).magnitude < 4) { if (inside != me_) { bool thru = Mathf.Abs(u) < Dw / 2 + .12f && Mathf.Abs(pu) < Dw / 2 + .12f && (Mathf.Abs(w - Dz) < 1.5f || Mathf.Abs(pw - Dz) < 1.5f) && level == 0 && open > .35f; if (!thru) { u = pu; w = pw; inside = me_; } } } else level = 0;
                if (inside && Steed.Riding) { w = Out0[1] + .6f; inside = false; }
                if (level == 0 && inside) { if (u > Sx0 + .12f && u < Sx1 + .3f && w < Sz0 + .4f && w > Sz0 - .7f) level = 1; else Floor(ref u, ref w, m); }
                if (level == 1) { u = Mathf.Clamp(u, Sx0 + .3f, Sx1 - .25f); if (w > Sz0 + .42f) { level = 0; Floor(ref u, ref w, m); } else if (w < Sz1 - .32f) level = 2; }
                if (level == 2)
                {
                    if (u > Sx0 + .1f && w > Sz1 - .24f && u < Sx1 + .1f) level = 1; else { w = Mathf.Clamp(w, G0 + m, u > Sx0 + .25f && u < Sx1 - .2f ? Sz1 + .3f : G1 - .42f); float h = Half(In0, w) - m; u = Mathf.Clamp(u, -h, h); for (int i = 0; i < 4; i += 2) { float X = u - Upper[i], Z = w - Upper[i + 1], a = .45f + m, b = .42f + m; if (Mathf.Abs(X) < a && Mathf.Abs(Z) < b) { if (a - Mathf.Abs(X) < b - Mathf.Abs(Z)) u = Upper[i] + a * (X < 0 ? -1 : 1); else w = Upper[i + 1] + b * (Z < 0 ? -1 : 1); } } }
                }
                if (!inside) level = 0; me_ = inside;
            }
            else if (inside) { p.y = Fy; return true; }
            if (!inside && !Gap(u, w) && On(Out0, u, w, m))
            {
                float h = Half(Out0, w) + m, a = w - (Out0[0] - m), b = Out0[1] + m - w, c = u + h, d = h - u, k = Mathf.Min(Mathf.Min(a, b), Mathf.Min(c, d)); if (k == a) w = Out0[0] - m; else if (k == b) w = Out0[1] + m; else if (k == c) u = -h; else u = h;
            }
            if (me) { pu = u; pw = w; } p = World(u, w, !inside ? 0 : level == 2 ? H : level == 1 ? H * Mathf.Clamp01((Sz0 - w) / (Sz0 - Sz1)) : Fy); return inside || Gap(u, w);
        }
        // the eye comes in before a wall, the ceiling, the gallery
        static bool Stop(Vector3 q)
        {
            float u, w; Local(q, out u, out w); if (open > .5f && Mathf.Abs(u) < Dw / 2 - .12f && w > Dz - .6f && w < Dz + .8f && q.y < Dh - .15f) return false; if (q.y > 9.6f) return false;
            if (On(In0, u, w, -.24f)) { if (q.y > Roof - .2f) return true; if (w < G1 + .12f && w > G0 && q.y > H - .42f && q.y < H + .16f) return true; for (int i = 0; i < Boxes.Length; i += 5) if (Boxes[i + 4] > 2.5f && u > Boxes[i] - .1f && u < Boxes[i + 1] + .1f && w > Boxes[i + 2] - .1f && w < Boxes[i + 3] + .1f) return true; return false; } return On(Out0, u, w, .25f);
        }
        public static float Free(Vector3 at, Vector3 back) { if (!built) return 1; float u, w; Local(at, out u, out w); if (Mathf.Abs(u) > 21 || Mathf.Abs(w) > 21) return 1; for (int i = 1; i <= 24; i++) if (Stop(at + back * (i / 24f))) return Mathf.Max(.1f, (i - 1.2f) / 24); return 1; }

        // ---- the doors and the edge of the roof ----
        class Shape { public readonly List<Vector3> P = new List<Vector3>(), N = new List<Vector3>(); public readonly List<Color32> C = new List<Color32>(); public readonly List<int> T = new List<int>(); public void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Color32 k, bool both = false) { var n = Vector3.Cross(b - a, c - a).normalized; int i = P.Count; P.Add(a); P.Add(b); P.Add(c); P.Add(d); for (int j = 0; j < 4; j++) { N.Add(n); C.Add(k); } T.AddRange(new[] { i, i + 1, i + 2, i, i + 2, i + 3 }); if (both) Quad(d, c, b, a, k); } public Mesh Made(string s) { var m = new Mesh { name = s }; m.SetVertices(P); m.SetNormals(N); m.SetColors(C); m.SetTriangles(T, 0); m.RecalculateBounds(); return m; } }
        static readonly Color32 Frame = new Color32(35, 88, 106, 0), Panel = new Color32(47, 127, 136, 0), Glass = new Color32(255, 210, 138, 102), Gold = new Color32(226, 189, 114, 0), Wood = new Color32(122, 90, 64, 0), Beam = new Color32(47, 95, 116, 0);
        static bool Leafy(Color32 c) { return Same(c, Frame) || Same(c, Panel) || Same(c, Glass) || Same(c, Gold); } static bool Same(Color32 a, Color32 b) { return a.r == b.r && a.g == b.g && a.b == b.b; }
        // one leaf from its hinge to the middle, round at the top like the doorway. s 1: it reaches to the left
        static Mesh Door(int s)
        {
            var q = new Shape(); const float L = 1.13f, R = 1.13f, t = .045f; const int n = 10; Func<float, float> top = x => 1.95f + Mathf.Sqrt(Mathf.Max(0, R * R - (R - x) * (R - x))) - .02f; Func<float, float, float, Vector3> V = (x, y, z) => new Vector3(-s * x, y, z);
            Action<Vector3, Vector3, Vector3, Vector3, Color32> F = (a, b, c, d, k) => { if (s > 0) q.Quad(d, c, b, a, k); else q.Quad(a, b, c, d, k); };
            Action<float, float, Func<float, float>, Func<float, float>, float, Color32> Slab = (x0, x1, y0, y1, th, k) => { for (int i = 0; i < n; i++) { float a = Mathf.Lerp(x0, x1, i / (float)n), b = Mathf.Lerp(x0, x1, (i + 1) / (float)n); F(V(a, y0(a), -th), V(a, y1(a), -th), V(b, y1(b), -th), V(b, y0(b), -th), k); F(V(b, y0(b), th), V(b, y1(b), th), V(a, y1(a), th), V(a, y0(a), th), k); F(V(a, y1(a), -th), V(a, y1(a), th), V(b, y1(b), th), V(b, y1(b), -th), k); } F(V(x0, y0(x0), th), V(x0, y1(x0), th), V(x0, y1(x0), -th), V(x0, y0(x0), -th), k); F(V(x1, y0(x1), -th), V(x1, y1(x1), -th), V(x1, y1(x1), th), V(x1, y0(x1), th), k); };
            Slab(0, L, x => .06f, top, t, Frame); Slab(.15f, L - .15f, x => .25f, x => 1.05f, t + .015f, Panel); Slab(.15f, L - .15f, x => 1.2f, x => Mathf.Min(2.72f, top(x) - .14f), t + .012f, Glass); Slab(L / 2 - .025f, L / 2 + .025f, x => 1.2f, x => Mathf.Min(2.72f, top(x) - .14f), t + .022f, Frame); Slab(.15f, L - .15f, x => 1.86f, x => 1.91f, t + .022f, Frame); Slab(L - .11f, L - .04f, x => 1.05f, x => 1.17f, t + .06f, Gold); return q.Made("Door of the Gilded Lute");
        }
        static Mesh Eaves()
        {
            var q = new Shape(); float[] E = { -7.35f, 5.55f, 7.35f, 5.55f, 10.25f, -5.4f, -10.25f, -5.4f }; Func<int, float, float, Vector3> V = (i, y, k) => { i &= 3; float u = E[i * 2], w = E[i * 2 + 1]; return new Vector3(u - Mathf.Sign(u) * k, y, Far - (w - Mathf.Sign(w) * k)); };
            for (int i = 0; i < 4; i++) { q.Quad(V(i, 6.02f, .03f), V(i, 6.33f, .03f), V(i + 1, 6.33f, .03f), V(i + 1, 6.02f, .03f), Beam, true); q.Quad(V(i, 6.03f, .03f), V(i + 1, 6.03f, .03f), V(i + 1, 6.03f, .75f), V(i, 6.03f, .75f), Wood, true); q.Quad(V(i, 6.0f, .62f), V(i, 6.62f, .62f), V(i + 1, 6.62f, .62f), V(i + 1, 6.0f, .62f), Beam, true); } return q.Made("Eaves of the Gilded Lute");
        }
        static GameObject Put(string n, Mesh m, Transform to, Material mat) { var g = new GameObject(n); g.transform.SetParent(to, false); g.AddComponent<MeshFilter>().sharedMesh = m; g.AddComponent<MeshRenderer>().sharedMaterial = mat; return g; }
        public static void Build(Transform city)
        {
            Reset(); built = false; me_ = false; level = 0; pu = 1e6f; open = 0; foreach (var m in made) if (m) UnityEngine.Object.Destroy(m); var keep = new List<Mesh>(); MeshFilter shell = null; foreach (var f in city.GetComponentsInChildren<MeshFilter>(true)) if (f.name.StartsWith("city_41") && f.sharedMesh) shell = f; if (!shell) return;
            var mat = shell.GetComponent<MeshRenderer>().sharedMaterial; bool free = false;
            if (shell.sharedMesh.isReadable)
            {
                // the two leaves that lay against the wall for ever are taken out; ours hang on hinges
                var m = UnityEngine.Object.Instantiate(shell.sharedMesh); m.name = shell.sharedMesh.name; var P = m.vertices; var C = m.colors32; var hit = new bool[P.Length]; for (int i = 0; i < P.Length; i++) { float u, w; Local(P[i], out u, out w); float v = Far - w; hit[i] = P[i].y < 2.5f && P[i].y > -.05f && Mathf.Abs(u) > 1.05f && Mathf.Abs(u) < 2.45f && v > 25.6f && v < 26.35f && C.Length == P.Length && Leafy(C[i]); }
                for (int s = 0; s < m.subMeshCount; s++) { var I = m.GetTriangles(s); int n = 0; for (int i = 0; i < I.Length; i += 3) { if (hit[I[i]] && hit[I[i + 1]] && hit[I[i + 2]]) { free = true; continue; } I[n] = I[i]; I[n + 1] = I[i + 1]; I[n + 2] = I[i + 2]; n += 3; } Array.Resize(ref I, n); m.SetTriangles(I, s); } shell.sharedMesh = m; keep.Add(m);
            }
            var home = city; for (var t = shell.transform; t && t != city; t = t.parent) if (t.name == "City") home = t; up = new GameObject("The Gilded Lute").transform; up.SetParent(home, false); up.SetPositionAndRotation(Vector3.zero, Quaternion.Euler(0, 22.5f, 0)); { var e = Eaves(); keep.Add(e); Put("Eaves", e, up, mat); }
            for (int s = 0; s < 2; s++) { leaf[s] = null; if (!free) continue; var d = Door(s == 0 ? -1 : 1); keep.Add(d); var g = Put("Door", d, up, mat); g.transform.localPosition = new Vector3(s == 0 ? -1.135f : 1.135f, Fy, 26.04f); leaf[s] = g.transform; } if (!free) open = 1; made = keep.ToArray();
            chairs.Clear(); float[] turn = { .4f, .9f, .2f }; for (int i = 0; i < 3; i++) for (int j = 0; j < 4; j++) { float a = turn[i] + j * Mathf.PI / 2; chairs.Add(new Chair { u = Rounds[i * 3] + Mathf.Sin(a) * 1.02f, w = Rounds[i * 3 + 1] + Mathf.Cos(a) * 1.02f, a = a + Mathf.PI }); } foreach (float x in new[] { 2.15f, 4.95f }) foreach (int s in new[] { -1, 1 }) foreach (float o in new[] { -.5f, .5f }) chairs.Add(new Chair { u = x + o, w = -3.62f + s * .82f, a = s > 0 ? Mathf.PI : 0 }); for (int i = 0; i < 4; i += 2) foreach (int s in new[] { -1, 1 }) chairs.Add(new Chair { u = Upper[i] + s * .88f, w = Upper[i + 1], a = -s * Mathf.PI / 2, l = 1 }); foreach (int i in Taken) chairs[i].taken = true; built = true;
        }

        // ---- the people ----
        class Guest { public string n, k; public bool fem; public int j; public float u, w, y, a, ph, sp, was; public float[] W; public Person who; public Transform thing, second; public string plays; }
        static readonly List<Guest> all = new List<Guest>(); static float wait; static readonly Dictionary<string, Mesh> things = new Dictionary<string, Mesh>();
        static void Folks()
        {
            Action<Guest> add = g => { g.ph = g.n.Length * 1.7f + all.Count * 5.31f; all.Add(g); };
            add(new Guest { n = "Fiddler of the Lute", k = "band", fem = true, u = 3.9f, w = 3.3f, y = Stage, a = Mathf.PI + .12f, plays = "fid" }); add(new Guest { n = "Flute player of the Lute", k = "band", u = 2.78f, w = 3.62f, y = Stage, a = Mathf.PI - .25f, plays = "flt" }); add(new Guest { n = "Lute player of the Lute", k = "band", u = 5.2f, w = 3.55f, y = Stage, a = Mathf.PI + .35f, plays = "lut" }); add(new Guest { n = "Drummer of the Lute", k = "band", fem = true, u = 4.5f, w = 4.32f, y = Stage, a = Mathf.PI + .1f, plays = "drm" }); add(new Guest { n = "Singer of the Lute", k = "band", fem = true, u = 3.36f, w = 2.72f, y = Stage, a = Mathf.PI - .05f, plays = "voc" });
            for (int i = 0; i < Taken.Length; i++) { var c = chairs[Taken[i]]; add(new Guest { n = "Guest " + i, k = "sit", fem = i % 2 == 1, u = c.u, w = c.w, a = c.a, y = c.l > 0 ? H : Fy, j = i }); } for (int i = 0; i < 4; i++) add(new Guest { n = "Dancer " + i, k = "dance", fem = i % 2 == 1, y = Fy, j = i });
            add(new Guest { n = "Barkeeper of the Lute", k = "keep", u = -3.1f, w = -3.35f, y = Fy, a = 0 }); add(new Guest { n = "At the bar 1", k = "bar", u = -4.2f, w = -1.64f, y = Fy, a = Mathf.PI + .35f }); add(new Guest { n = "At the bar 2", k = "bar", fem = true, u = -1.1f, w = -1.64f, y = Fy, a = Mathf.PI - .35f });
            add(new Guest { n = "Who serves at the Lute", k = "walk", fem = true, W = Way(1.05f, .1f, -1.4f, 5, -.9f, -.6f, 0, -1, 1.9f, 3, -1.2f, 3.1f, 0, -3, 2.6f, 3.5f, -3.65f, 1.75f, 0, -3.6f, -.3f, 3, -3.4f, -.95f, 0, -1.7f, -.95f, 0) });
            for (int i = 0; i < 2; i++) add(new Guest { n = "Passer-by " + i, k = "walk", fem = i == 1, W = Way(1.2f, .5f, 7.2f, 0, 2.7f, 10.2f, 7, -1.6f, 10.6f, 3, -.45f, 7.2f, 0, -.45f, 3.9f, 0, .3f, 1.2f, 0, .95f, -1.5f, 13, .45f, 1.2f, 0, .5f, 3.9f, 0) }); var p = all[all.Count - 1]; var o = all[all.Count - 2]; p.ph = o.ph + o.W[o.W.Length - 3] / 2;
        }
        // corners with how long one stays there, walked at a pace: time, u, w
        static float[] Way(float v, params float[] Q) { var L = new List<float>(); float t = 0; int n = Q.Length / 3; for (int i = 0; i <= n; i++) { int k = i % n * 3; if (i > 0) t += new Vector2(Q[k] - L[L.Count - 2], Q[k + 1] - L[L.Count - 1]).magnitude / v; L.Add(t); L.Add(Q[k]); L.Add(Q[k + 1]); if (Q[k + 2] > 0 && i < n) { t += Q[k + 2]; L.Add(t); L.Add(Q[k]); L.Add(Q[k + 1]); } } return L.ToArray(); }
        // the reel of the four: round in a ring, in and out, each pair about each other
        static void Reel(float b, int j, out float x, out float z, out float a, out float near)
        {
            const float R0 = 1.06f; float th = j * Mathf.PI / 2; b = Mathf.Repeat(b, 48); near = 0; if (b < 16) { float t = th + b / 16 * Mathf.PI * 2; x = Mathf.Sin(t) * R0; z = Mathf.Cos(t) * R0; a = t + Mathf.PI / 2 + .5f; return; } if (b < 24 || b >= 40) { float u = b < 24 ? b - 16 : b - 40; near = .5f - .5f * Mathf.Cos(Mathf.PI * u / 2); float r = R0 - .46f * near; x = Mathf.Sin(th) * r; z = Mathf.Cos(th) * r; a = th + Mathf.PI; return; }
            { float q = b - 24, e = Mathf.SmoothStep(0, 1, q / 1.6f) * Mathf.SmoothStep(0, 1, (16 - q) / 1.6f), cx = Mathf.PI / 4 + (j >> 1) * Mathf.PI, rc = Mathf.Lerp(R0 * .7071f, 1.02f, e), rs = Mathf.Lerp(R0 * .7071f, .36f, e), f = cx + ((j & 1) == 1 ? 1 : -1) * Mathf.PI / 2 + q / 16 * Mathf.PI * 4; x = Mathf.Sin(cx) * rc + Mathf.Sin(f) * rs; z = Mathf.Cos(cx) * rc + Mathf.Cos(f) * rs; a = f + Mathf.PI / 2; near = e; }
        }
        static float Hash(float a, float b) { float v = Mathf.Sin(a * 127.1f + b * 311.7f + 3.7f) * 43758.547f; return v - Mathf.Floor(v); } static float Bell(float a, float b, float c, float d, float t) { return Mathf.SmoothStep(0, 1, (t - a) / (b - a)) * Mathf.SmoothStep(0, 1, (d - t) / (d - c)); }
        static float[] Clap(float[] p, float beat, float k) { float o = .5f + .5f * Mathf.Cos(beat * Mathf.PI * 2); p[10] = Mathf.Lerp(p[10], -.95f, k); p[14] = Mathf.Lerp(p[14], -.95f, k); p[13] = Mathf.Lerp(p[13], -1.15f, k); p[17] = Mathf.Lerp(p[17], -1.15f, k); p[11] = Mathf.Lerp(p[11], .62f - .34f * o, k); p[15] = Mathf.Lerp(p[15], -.62f + .34f * o, k); return p; }
        static float[] Easy(float T, float ph) { var p = (float[])Person.Rest.Clone(); float s = Mathf.Sin(T * 1.6f + ph), l = Mathf.Sin(T * .37f + ph); p[0] = -.006f * (1 + s); p[3] = .03f * l; p[4] = .02f + .02f * s; p[6] = -.03f * l; p[8] = .25f * l; return p; }
        static void Pose(Guest g, float T, bool near, out float drink, out float[] p)
        {
            drink = 0; bool on = Beat >= 0, quick = on && tune.quick; float bo = on ? Mathf.Cos(Beat * Mathf.PI * 2) : 0, sw = on ? Mathf.Sin(Beat * Mathf.PI * .5f) : 0; if (g.k == "sit")
            {
                p = Folk.Sit(g.y > 1 ? .47f : g.j >= 5 ? .54f : .50f, T, g.ph); float t = T + g.ph, u = Mathf.Repeat(t, 7.3f); int n = Mathf.FloorToInt(t / 7.3f); float k = Hash(g.j * 7 + 1, n % 997); if (quick && k < .34f) { Clap(p, Beat, Bell(.2f, .8f, 6, 7, u)); p[4] += .05f; } else if (k < .52f) { float w = Bell(.3f, .8f, 3.4f, 4.2f, u), h = Mathf.Sin(t * 27) * w; p[4] += -.10f * w + .025f * h; p[7] += -.18f * w - .03f * h; p[9] += .06f * Mathf.Sin(t * 3) * w; }
                else if (k < .82f) { drink = Bell(.6f, 1.4f, 3.0f, 3.9f, u); p[10] = Mathf.Lerp(p[10], -1.15f, drink); p[13] = Mathf.Lerp(p[13], -1.95f, drink); p[11] = Mathf.Lerp(p[11], .30f, drink); p[7] -= .16f * drink; } return;
            }
            p = Easy(T, g.ph); if (g.k == "keep") { p[4] = .10f; p[7] = .12f; p[10] = -.72f + .10f * Mathf.Sin(T * 5); p[13] = -1.2f; p[11] = .30f + .12f * Mathf.Cos(T * 5); p[14] = -.60f; p[17] = -1.3f; p[15] = -.35f; if (near) { p[7] = 0; p[10] = p[14] = -.35f; p[13] = p[17] = -.6f; } return; }
            if (g.k == "bar") { float w = Bell(.5f, 1.3f, 2.8f, 3.6f, Mathf.Repeat(T + g.ph, 9)); drink = w; p[4] = .12f; p[14] = -.75f; p[17] = -1.0f; p[15] = -.2f; p[10] = Mathf.Lerp(-.75f, -1.15f, w); p[13] = Mathf.Lerp(-1.0f, -1.95f, w); p[11] = .25f; p[7] = -.12f * w; p[8] = .25f * Mathf.Sin(T * .4f + g.ph); return; }
            if (g.k == "dance") { if (on) { float h = Mathf.Abs(Mathf.Sin(Beat * Mathf.PI)); p[0] = .035f * h - .03f; p[4] = -.04f; p[6] = .06f * sw; p[9] = -.05f * sw; p[18] = -.42f * Mathf.Max(0, sw); p[21] = .75f * Mathf.Max(0, sw); p[22] = -.42f * Mathf.Max(0, -sw); p[25] = .75f * Mathf.Max(0, -sw); p[10] = Mathf.Lerp(-.55f, -1.25f, g.was); p[14] = Mathf.Lerp(-.55f, -1.25f, g.was); p[13] = p[17] = -.7f; p[12] = Mathf.Lerp(-.55f, -.15f, g.was); p[16] = -p[12]; } else Clap(p, T, near ? 0 : .5f + .5f * Mathf.Sin(T * .6f + g.ph)); return; }
            // the band: nods with the beat, and the hands follow the notes that are written
            p[0] -= .010f * (1 + bo); p[3] += .03f * sw; p[4] += .025f * bo; p[6] -= .035f * sw; p[7] += .05f * bo; if (g.plays == "voc") { Clap(p, Beat / 2, quick ? .9f : 0); if (on && !quick) { p[10] = p[14] = -.3f; p[13] = p[17] = -.6f; } p[8] = .25f * Mathf.Sin(T * .37f + 1); return; }
            float s, d, key; int i = Note(g.plays == "fid" ? 0 : g.plays == "flt" ? 1 : g.plays == "lut" ? 2 : 3, out s, out d, out key); bool play = on && i >= 0; if (g.plays == "fid") { float e = Mathf.Clamp01(s / Mathf.Max(.1f, d)), dir = (i & 1) == 1 ? 1 : -1, am = Mathf.Clamp(.12f + d * .5f, .14f, .4f); g.was = Mathf.Lerp(g.was, play ? dir * am * (e - .5f) * 2 : 0, .35f); p[7] += .10f; p[8] = -.30f; p[9] = -.12f; p[14] = -1.28f; p[15] = -.05f; p[16] = .42f; p[17] = -.95f - .1f * Mathf.Clamp01((key - 62) / 24); p[10] = -1.02f; p[11] = .30f; p[12] = -.62f; p[13] = -1.25f + g.was; }
            else if (g.plays == "flt") { p[7] += .04f; p[8] = .22f; float f = play ? .04f * Mathf.Sin(i * 2.4f) : 0; p[10] = -1.12f; p[11] = -.05f; p[12] = -.62f; p[13] = -1.72f + f; p[14] = -1.20f; p[15] = -.42f; p[16] = .1f; p[17] = -1.55f - f; }
            else if (g.plays == "lut") { float st = play ? Mathf.Exp(-s * 11) : 0; p[7] += .12f; p[8] = -.16f; p[10] = -.50f + .05f * st; p[11] = .42f; p[12] = -.35f; p[13] = -1.35f + .28f * st * ((i & 1) == 0 ? 1 : -1); p[14] = -.78f; p[15] = -.08f; p[16] = .38f; p[17] = -1.45f; }
            else { float st = play ? Mathf.Exp(-s * 9) : 0; p[7] += .08f; p[10] = -.72f; p[11] = .45f; p[12] = -.25f; p[13] = -1.55f + .42f * st; p[14] = -.70f; p[15] = -.22f; p[16] = .12f; p[17] = -1.25f; }
        }
        // ---- what they hold: placed from the hands every step, so that it stays in them ----
        static Mesh Thing(string n)
        {
            Mesh m; if (things.TryGetValue(n, out m) && m) return m; var brown = new Color(.65f, .38f, .18f); var dark = new Color(.42f, .24f, .15f); var parts = new List<CombineInstance>(); Action<Mesh, Vector3, Vector3> A = (q, at, size) => parts.Add(new CombineInstance { mesh = q, transform = Matrix4x4.TRS(at, Quaternion.identity, size) });
            Func<float, float, float, float, Color, Mesh> rod = (r0, r1, y0, y1, c) => Geo.Lathe(new[] { new Vector2(0, y0), new Vector2(r0, y0), new Vector2(r1, y1), new Vector2(0, y1) }, 10, c); switch (n)
            {
                case "fid": A(Geo.Ball(1, brown), new Vector3(0, .10f, 0), new Vector3(.105f, .115f, .035f)); A(Geo.Ball(1, brown), new Vector3(0, .265f, 0), new Vector3(.082f, .09f, .033f)); A(Geo.Ball(1, dark), new Vector3(0, .185f, 0), new Vector3(.062f, .08f, .034f)); A(rod(.013f, .011f, .30f, .60f, dark), Vector3.zero, Vector3.one); break;
                case "bow": A(rod(.006f, .005f, 0, .64f, dark), Vector3.zero, Vector3.one); A(rod(.003f, .003f, 0, .62f, new Color(.95f, .92f, .82f)), new Vector3(0, 0, -.018f), Vector3.one); break;
                case "flt": A(rod(.013f, .013f, -.10f, .52f, new Color(.78f, .82f, .85f)), Vector3.zero, Vector3.one); break;
                case "lut": A(Geo.Ball(1, new Color(.79f, .56f, .29f)), new Vector3(0, .02f, -.04f), new Vector3(.155f, .205f, .10f)); A(Geo.Ball(1, new Color(.90f, .77f, .55f)), new Vector3(0, .02f, .004f), new Vector3(.150f, .198f, .06f)); A(Geo.Ball(1, new Color(.2f, .13f, .12f)), new Vector3(0, .07f, .058f), new Vector3(.04f, .04f, .012f)); A(rod(.024f, .019f, .19f, .56f, dark), Vector3.zero, Vector3.one); break;
                case "drm": A(Geo.Lathe(new[] { new Vector2(0, -.035f), new Vector2(.20f, -.035f), new Vector2(.215f, -.03f), new Vector2(.215f, .03f), new Vector2(.20f, .036f), new Vector2(0, .036f) }, 22, new Color(.90f, .82f, .66f)), Vector3.zero, Vector3.one); A(Geo.Lathe(new[] { new Vector2(.216f, -.04f), new Vector2(.224f, -.04f), new Vector2(.224f, .04f), new Vector2(.216f, .04f) }, 22, brown), Vector3.zero, Vector3.one); break;
                case "bea": A(rod(.007f, .007f, -.03f, .15f, dark), Vector3.zero, Vector3.one); A(Geo.Ball(.018f, new Color(.95f, .89f, .75f)), new Vector3(0, .155f, 0), Vector3.one); break;
                default: A(rod(.046f, .05f, 0, .11f, brown), Vector3.zero, Vector3.one); A(Geo.Ball(1, new Color(1, .97f, .90f)), new Vector3(0, .108f, 0), new Vector3(.045f, .018f, .045f)); break;
            }
            m = new Mesh { name = n }; m.CombineMeshes(parts.ToArray(), true, true); m.RecalculateBounds(); things[n] = m; return m;
        }
        static Transform Give(Guest g, string n) { var o = Geo.Put(Thing(n), g.who.rig.root.parent, Vector3.zero).transform; o.name = "In the hands of " + g.n; return o; }
        static void Hold(Transform o, Vector3 at, Vector3 along, Vector3 face) { if (along.sqrMagnitude < 1e-6f) return; along.Normalize(); var f = Vector3.ProjectOnPlane(face, along); if (f.sqrMagnitude < 1e-5f) f = Vector3.ProjectOnPlane(Vector3.up, along); o.SetPositionAndRotation(at, Quaternion.LookRotation(f, along)); }
        static void Hands(Guest g, float drink)
        {
            var r = g.who.rig; bool seen = r.root.gameObject.activeSelf; string n = g.k == "band" ? g.plays : g.k == "sit" || g.k == "bar" ? "mug" : null; if (n == null || n == "voc") return; if (!g.thing) { g.thing = Give(g, n); if (n == "fid") g.second = Give(g, "bow"); if (n == "drm") g.second = Give(g, "bea"); }
            g.thing.gameObject.SetActive(seen && (n != "mug" || drink > .12f)); if (g.second) g.second.gameObject.SetActive(seen); if (!seen) return; Vector3 R = r.b[4].TransformPoint(new Vector3(0, -.29f, .02f)), L = r.b[6].TransformPoint(new Vector3(0, -.29f, .02f)), fw = r.b[1].forward, side = r.b[1].right, chest = r.b[1].TransformPoint(new Vector3(-.11f, .47f, .10f)), mouth = r.b[2].TransformPoint(new Vector3(0, .06f, .12f));
            switch (n) { case "mug": g.thing.SetPositionAndRotation(R + fw * .03f, r.root.rotation * Quaternion.Euler(-55 * drink, 0, 0)); break; case "fid": Hold(g.thing, chest, L - chest, Vector3.up + fw * .3f); { var bridge = chest + (L - chest).normalized * .18f + Vector3.up * .05f; Hold(g.second, R, bridge - R, Vector3.up); } break; case "flt": Hold(g.thing, mouth + side * .02f, (R + L) / 2 - mouth, Vector3.up); break; case "lut": { var belly = r.b[1].TransformPoint(new Vector3(.07f, .10f, .20f)); Hold(g.thing, belly, L - belly, fw); } break; case "drm": { var way = (R - L).normalized; Hold(g.thing, L + way * .05f + Vector3.up * .12f, way, Vector3.up); Hold(g.second, R, L + Vector3.up * .12f - R, Vector3.up); } break; }
        }
        static void Send(Guest g) { if (g.who != null) g.who.Destroy(); g.who = null; if (g.thing) UnityEngine.Object.Destroy(g.thing.gameObject); if (g.second) UnityEngine.Object.Destroy(g.second.gameObject); g.thing = g.second = null; }
        public static void Reset() { foreach (var g in all) Send(g); all.Clear(); wait = .5f; if (box) UnityEngine.Object.Destroy(box.gameObject); box = null; mine = -1; me_ = false; level = 0; }

        public static void Tick(float dt)
        {
            var P = Fight.P; if (!built || P == null) return; bool street = Game.Now == Mode.City && !Inside.On && !Cave.On && !Duel.On; float u, w; Local(P.pos, out u, out w); float D = new Vector2(u, w).magnitude; if (Game.Now != Mode.City) { me_ = false; level = 0; } Clock(street && D < 62, u, w); if (!street || D > 46) { foreach (var g in all) if (g.who != null) Send(g); Swing(P, false, dt); return; } if (all.Count == 0) Folks();
            float T = Time.time; double now = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() / 1000.0; bool door = Mathf.Abs(u) < 2.4f && Mathf.Abs(w - Dz) < 3.4f; wait -= dt; foreach (var g in all)
            {
                float a = g.a, sp = 0; bool go = false; if (g.k == "walk") { float L = g.W[g.W.Length - 3], t = (float)((now + g.ph) % L); int i = 0; while (i < g.W.Length - 6 && g.W[i + 3] <= t) i += 3; float k = Mathf.Clamp01((t - g.W[i]) / Mathf.Max(.01f, g.W[i + 3] - g.W[i])); float x0 = g.W[i + 1], z0 = g.W[i + 2], x1 = g.W[i + 4], z1 = g.W[i + 5]; g.u = Mathf.Lerp(x0, x1, k); g.w = Mathf.Lerp(z0, z1, k); go = Mathf.Abs(x1 - x0) + Mathf.Abs(z1 - z0) > .02f; if (go) g.a = a = Mathf.Atan2(x1 - x0, z1 - z0); g.y = On(In0, g.u, g.w, .1f) ? Fy : 0; if (Mathf.Abs(g.u) < 1.4f && Mathf.Abs(g.w - Dz) < 1.7f) door = true; sp = go ? 1.1f : 0; }
                else if (g.k == "dance") { float x, z, f, near_; bool on = Beat >= 0; Reel(on ? Beat * (tune.quick ? 1 : .5f) : 0, g.j, out x, out z, out f, out near_); g.u = 2.5f + x; g.w = .35f + z; g.was = Mathf.Lerp(g.was, near_, .1f); a = g.a = f; }
                var at = World(g.u, g.w, g.y); if (g.who == null) { if (wait > 0 || !Person.Ready(g.n, g.fem, g.k == "keep" ? "tavern" : null)) continue; wait = .22f; g.who = new Person(g.n, g.fem, g.k == "keep" ? "tavern" : null, at, Yaw(a)); }
                var q = g.who; q.p = at; float d = (P.pos - at).magnitude; bool close = d < 2.4f; float want = close && (g.k == "keep" || g.k == "bar") || close && g.k == "walk" && !go ? Mathf.Atan2(P.pos.x - at.x, P.pos.z - at.z) : Yaw(a); q.a += Mathf.DeltaAngle(q.a * Mathf.Rad2Deg, want * Mathf.Rad2Deg) * Mathf.Deg2Rad * (1 - Mathf.Exp(-(g.k == "dance" ? 14 : 6) * dt));
                float drink = 0; if (g.k == "walk") { q.sp = Mathf.Lerp(q.sp, sp, 1 - Mathf.Exp(-6 * dt)); q.Tick(dt, close && !go); } else { float[] p; Pose(g, T, close, out drink, out p); q.Pose(p, dt); } Hands(g, drink);
                // nobody is walked through
                if (Folk.Sitting == null && !Steed.Riding && P.height < 1 && Mathf.Abs(P.pos.y - at.y) < 1) { var v = P.pos - at; v.y = 0; float m = v.magnitude; if (m < .5f && m > .01f) P.pos += v / m * (.5f - m) * .6f; }
            }
            Swing(P, door, dt); if (Folk.Sitting != null || !In || Steed.Riding || level == 1 || P.height > 0) return; Chair best = null; float bd = 1.15f; foreach (var c in chairs) { if (c.taken || c.l != (level == 2 ? 1 : 0)) continue; float m = new Vector2(c.u - pu, c.w - pw).magnitude; if (m < bd) { bd = m; best = c; } } if (best != null) { var c = best; Wild.Here = new Spot { p = P.pos, r = 2, quiet = true, say = "Sit down", go = () => { P.drawn = false; Folk.Sitting = new Folk.Seat { p = World(c.u, c.w, c.l > 0 ? H : Fy), a = Yaw(c.a), h = c.l > 0 ? .47f : c.w < -2.5f ? .54f : .50f }; } }; }
        }
        static void Swing(Hero P, bool want, float dt) { if (!leaf[0]) return; open = Mathf.MoveTowards(open, want ? 1 : 0, dt / .55f); float a = Mathf.SmoothStep(0, 1, open) * 102; leaf[0].localRotation = Quaternion.Euler(0, a, 0); leaf[1].localRotation = Quaternion.Euler(0, -a, 0); }

        // ---- the band's tunes: recorded beforehand (SpireSound/lute0 to lute3), their notes in SpireData/band. Every hundred seconds the next one begins ----
        class Tune { public string n; public float L, B; public bool quick; public float[][] N; } static Tune[] tunes; static Tune tune; static float Beat = -1, at_; static int mine = -1; static AudioSource box; static AudioLowPassFilter wall; static ResourceRequest asked;
        static readonly int[] Day = { 0, 1, 3, 2, 1, 0, 3, 1 }, Night = { 2, 0, 2, 3, 2, 1, 2, 0 };
        static void Read()
        {
            var t = Resources.Load<TextAsset>("SpireData/band"); if (!t) { tunes = new Tune[0]; return; } var l = t.text.Split('\n'); tunes = new Tune[l.Length / 5]; for (int i = 0; i < tunes.Length; i++) { var h = l[i * 5].Split('|'); var q = tunes[i] = new Tune { n = h[0], L = F(h[1]), B = F(h[2]), quick = h[3].Trim() == "1", N = new float[4][] }; for (int k = 0; k < 4; k++) { var w = l[i * 5 + 1 + k].Trim().Split(' ', ','); q.N[k] = Array.ConvertAll(w, F); } }
        }
        static float F(string s) { return float.Parse(s, CultureInfo.InvariantCulture); }
        // the note of a part that has begun: how long ago, how long it is, its key
        static int Note(int part, out float s, out float d, out float key) { s = 9; d = 1; key = 60; if (tune == null || Beat < 0) return -1; var N = tune.N[part]; int a = 0, b = N.Length / 3 - 1; if (b < 0 || at_ < N[0]) return -1; while (a < b) { int m = (a + b + 1) / 2; if (N[m * 3] <= at_) a = m; else b = m - 1; } s = at_ - N[a * 3]; d = N[a * 3 + 1]; key = N[a * 3 + 2]; return a; }
        static void Clock(bool near, float u, float w)
        {
            if (tunes == null) Read(); if (tunes.Length == 0) { Beat = -1; return; } double now = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() / 1000.0; long n = (long)Math.Floor(now / 100); int h = DateTime.Now.Hour; var O = h >= 7 && h < 20 ? Day : Night; int k = O[(int)(n % O.Length)] % tunes.Length; tune = tunes[k]; at_ = (float)(now - n * 100.0); Beat = at_ < tune.L ? at_ / tune.B : -1; if (SpireTest.In.Robot || !Application.isPlaying) return;
            if (!near) { if (box) box.volume = Mathf.MoveTowards(box.volume, 0, Time.unscaledDeltaTime); if (box && box.volume <= 0 && box.isPlaying) box.Stop(); return; }
            if (!box) { box = new GameObject("The band").AddComponent<AudioSource>(); box.playOnAwake = false; box.loop = false; box.spatialBlend = 0; box.volume = 0; wall = box.gameObject.AddComponent<AudioLowPassFilter>(); wall.cutoffFrequency = 900; mine = -1; }
            if (mine != k) { mine = k; box.Stop(); box.clip = null; asked = Resources.LoadAsync<AudioClip>("SpireSound/lute" + k); } if (asked != null && asked.isDone) { box.clip = asked.asset as AudioClip; asked = null; if (!box.clip) Debug.LogWarning("Spire: the tune of the tavern is missing (Resources/SpireSound/lute" + k + ")"); }
            if (box.clip && box.clip.loadState == AudioDataLoadState.Loaded) { if (Beat < 0 || at_ > box.clip.length - .1f) { if (box.isPlaying && at_ > box.clip.length) box.Stop(); } else if (!box.isPlaying) { box.time = at_; box.Play(); } else if (Mathf.Abs(box.time - at_) > .25f) box.time = at_; }
            // inside it is clear; outside it comes through the door, and through the wall when that is shut
            float d = me_ ? 0 : new Vector2(u, Mathf.Max(0, w - Dz)).magnitude; if (!me_ && w < Dz) d = Mathf.Max(0, new Vector2(u, w).magnitude - 6); float far = Mathf.Clamp01(1 - d / 30), clear = me_ ? 1 : (.12f + .5f * open) * far, v = (me_ ? .62f * Mathf.Lerp(1, .72f, Mathf.Clamp01(new Vector2(u - 4.1f, w - 3.4f).magnitude / 14)) : (.22f + .16f * open) * far * far) * Sfx.Volume; box.volume = Mathf.MoveTowards(box.volume, v, Time.unscaledDeltaTime * .8f); wall.cutoffFrequency = Mathf.Lerp(wall.cutoffFrequency, Mathf.Lerp(650, 21000, clear * clear), 1 - Mathf.Exp(-6 * Time.unscaledDeltaTime));
            float u4 = me_ ? 4.1f : 0, w4 = me_ ? 3.4f : Dz; var to = World(u4, w4) - (Fight.P != null ? Fight.P.pos : Vector3.zero); to.y = 0; float D = to.magnitude; box.panStereo = Mathf.Clamp(Mathf.Sin(Mathf.Atan2(to.x, to.z) - Cam.Yaw) * Mathf.Min(1, D / 6), -.7f, .7f) * .7f;
        }
    }

    // ---- who strolls in the city: the square, the ring street, the king's court and the ways between them. Handed to Towns, which walks them by the clock like everybody else ----
    public static class Strollers
    {
        class Q { public readonly List<float> W = new List<float>(); public float t, v = 1.2f; public void To(float x, float z) { int n = W.Count; if (n > 0) t += new Vector2(x - W[n - 2], z - W[n - 1]).magnitude / v; W.Add(t); W.Add(x); W.Add(z); } public void Wait(float s) { int n = W.Count; t += s; W.Add(t); W.Add(W[n - 2]); W.Add(W[n - 1]); } public void Arc(float cz, float r, float a, float b, bool rest) { int n = Mathf.Max(1, Mathf.CeilToInt(Mathf.Abs(b - a) * r / 2.2f)); for (int i = 0; i <= n; i++) { float g = Mathf.Lerp(a, b, i / (float)n); To(Mathf.Sin(g) * r, cz + Mathf.Cos(g) * r); if (rest && i > 0 && i < n && i % Mathf.Max(3, n / 4) == 0) Wait(4 + i * 5 % 9); } } }
        static readonly float[] Off = { -.5f, 1, -.5f, -.5f, 0, -.5f, .5f, -1 }, Pairs = { 20.3f, -15.4f, -20.2f, 2.5f, -8.6f, -18.1f, 11.3f, -8, -16.1f, 22.2f, 24.8f, -2.3f };
        static void Spoke(Q q, int k, float l) { float a = k * Mathf.PI / 4; q.To(Mathf.Sin(a) * l + Mathf.Cos(a) * Off[k], Mathf.Cos(a) * l - Mathf.Sin(a) * Off[k]); }
        /// (time, x, z) for each of them, or a place where two stand and talk: x, z, the way they look
        public static void Each(Action<int, bool, float[], float, float, float, float> put)
        {
            int n = 0; float P2 = Mathf.PI * 2; Action<Q, float> add = (q, off) => { put(n, n % 2 == 1, q.W.ToArray(), q.t, off, 0, 0); n++; };
            float[] sq = { 10.4f, 15.2f, 16.4f, 17.2f, 15.2f, 10.4f }, st = { 46.2f, 47.4f, 48.8f, 46.2f, 47.4f, 48.8f, 47.4f }, ct = { 17.6f, 20.2f, 17.6f };
            for (int i = 0; i < sq.Length; i++) { var q = new Q { v = 1.0f + .07f * i }; float a = i * 1.1f; q.Arc(0, sq[i], a, a + (sq[i] == 16.4f || i == 5 ? -P2 : P2), i % 2 == 0); add(q, i * 23); }
            for (int i = 0; i < st.Length; i++) { var q = new Q { v = 1.05f + .05f * i }; float a = i * .9f; q.Arc(0, st[i], a, a + (st[i] == 47.4f ? -P2 : P2), i % 3 == 1); add(q, i * 41); }
            for (int i = 0; i < ct.Length; i++) { var q = new Q { v = 1.05f }; float a = i * 2; q.Arc(92, ct[i], a, a + (i == 1 ? -P2 : P2), i == 2); add(q, i * 31); }
            // out by one way, along the street, back by the next
            for (int i = 0; i < 5; i++) { int k = i, e = i + 1; var q = new Q { v = 1.15f + .06f * i }; float a = k * Mathf.PI / 4, b = e * Mathf.PI / 4; Spoke(q, k, 17.8f); Spoke(q, k, 30); Spoke(q, k, 45); q.Arc(0, 47, a + .05f, b - .05f, true); Spoke(q, e, 45); Spoke(q, e, 30); Spoke(q, e, 17.8f); q.Arc(0, 16.8f, b, a, false); Spoke(q, k, 17.8f); add(q, i * 57); }
            for (int i = 0; i < Pairs.Length; i += 2) { float g = i * 1.3f; var d = new Vector2(Mathf.Sin(g), Mathf.Cos(g)) * .52f; put(n, n % 2 == 1, null, -1, g + Mathf.PI, Pairs[i] + d.x, Pairs[i + 1] + d.y); n++; put(n, n % 2 == 1, null, -1, g, Pairs[i] - d.x, Pairs[i + 1] - d.y); n++; }
        }
    }
}
