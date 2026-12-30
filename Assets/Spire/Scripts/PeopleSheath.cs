// The two sabres of the Blade Dancer when they are put away: one at each hip, hilt forward, blade down and back, held by a leather loop.
// They never lie in the cloth: in every picture it is measured how far out hip, legs, outfit and swinging cloth reach along the blade, and the sabre stays outside of that.
// Seen are copies of the sabres that lie in the hands (Rig, Arms), so that rank and make are always the right ones. Everything is counted in the space of the figure's root.
using System.Collections.Generic;
using Unity.Burst;
using Unity.Collections;
using Unity.Jobs;
using UnityEngine;

namespace SpireTest
{
    public class Sheath
    {
        static readonly List<Sheath> all = new List<Sheath>();
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void Begin() { Free(); shapes.Clear(); strap = null; Application.quitting -= Free; Application.quitting += Free; }
        /// somebody who has weapons: looked after from now on, until he is gone
        public static void On(Rig r) { if (r != null && r.cls == "dance") all.Add(new Sheath(r)); }
        /// the end of a picture, when the cloth lies where it belongs (LeanLate)
        public static void Late() { if (all.Count == 0) return; float dt = Mathf.Min(Time.deltaTime, .1f); for (int i = all.Count - 1; i >= 0; i--) if (!all[i].r.root) { all[i].Drop(); all.RemoveAt(i); } else all[i].Tick(dt); }

        // ---- the outline of a sabre: for every five centimetres how thick it is and how far it reaches up and down ----
        const int NB = 29; const float Step = .05f, First = -.25f, Hold = .22f, Gap = .014f;
        class Outline { public readonly float[] thick = new float[NB], lo = new float[NB], hi = new float[NB]; public float tip; public Mesh loop; }
        static readonly Dictionary<Mesh, Outline> shapes = new Dictionary<Mesh, Outline>(); static Mesh strap;
        static readonly Color Leather = new Color(.20f, .13f, .11f, 0), Metal = new Color(.80f, .62f, .30f, 0);
        static Outline Of(Mesh m)
        {
            Outline o; if (shapes.TryGetValue(m, out o)) return o; o = new Outline(); for (int i = 0; i < NB; i++) { o.lo[i] = 9; o.hi[i] = -9; } var v = m.vertices; var t = m.triangles;
            // along the edges too: long flat blades have few corners
            for (int i = 0; i < t.Length; i++) { Vector3 a = v[t[i]], b = v[t[i % 3 == 2 ? i - 2 : i + 1]]; int n = 1 + (int)(Mathf.Abs(b.z - a.z) / .02f); for (int q = 0; q < n; q++) { var p = Vector3.Lerp(a, b, q / (float)n); int k = Mathf.Clamp(Mathf.RoundToInt((p.z - First) / Step), 0, NB - 1); o.thick[k] = Mathf.Max(o.thick[k], Mathf.Abs(p.x)); o.lo[k] = Mathf.Min(o.lo[k], p.y); o.hi[k] = Mathf.Max(o.hi[k], p.y); o.tip = Mathf.Max(o.tip, p.z); } }
            o.loop = Loop(o); shapes[m] = o; return o;
        }
        // a leather sleeve around the blade just behind the guard, with a rim of metal at both ends
        const float From = .30f, Till = .43f;
        static Mesh Loop(Outline o)
        {
            float[] z = { From, From + .016f, From + .016f, Till - .016f, Till - .016f, Till }, fat = { .009f, .009f, .006f, .006f, .009f, .009f }; float lo = 9, hi = -9, th = 0; for (int i = 0; i < NB; i++) { float s = First + i * Step; if (s < From - .001f || s > Till + .001f || o.lo[i] > 8) continue; lo = Mathf.Min(lo, o.lo[i]); hi = Mathf.Max(hi, o.hi[i]); th = Mathf.Max(th, o.thick[i]); } if (lo > 8) { lo = -.03f; hi = .06f; th = .012f; }
            var P = new List<Vector3>(); var N = new List<Vector3>(); var C = new List<Color32>(); var I = new List<int>(); float mid = (lo + hi) / 2, half = (hi - lo) / 2; const int G = 16;
            System.Func<int, int, Vector3> at = (r, j) => { float a = j * Mathf.PI * 2 / G, c = Mathf.Cos(a), s = Mathf.Sin(a); return new Vector3((th + fat[r]) * Mathf.Sign(c) * Mathf.Pow(Mathf.Abs(c), .55f), mid + (half + fat[r]) * Mathf.Sign(s) * Mathf.Pow(Mathf.Abs(s), .8f), z[r]); };
            for (int r = 0; r < 5; r++) for (int j = 0; j < G; j++) Quad(P, N, C, I, at(r, j), at(r, j + 1), at(r + 1, j + 1), at(r + 1, j), new Vector3(0, mid, (z[r] + z[r + 1]) / 2), r == 2 ? Leather : Metal);
            // shut at both ends, the blade goes through
            foreach (int r in new[] { 0, 5 }) for (int j = 0; j < G; j++) Quad(P, N, C, I, at(r, j), at(r, j + 1), new Vector3(0, mid, z[r]), new Vector3(0, mid, z[r]), new Vector3(0, mid, .365f), Metal);
            return Made(P, N, C, I, "Sheath loop");
        }
        static void Quad(List<Vector3> P, List<Vector3> N, List<Color32> C, List<int> I, Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 inside, Color k)
        {
            var n = Vector3.Cross(b - a, c - a); if (n.sqrMagnitude < 1e-14f) n = Vector3.Cross(c - a, d - a); n.Normalize(); if (Vector3.Dot(n, a - inside) < 0) { var x = b; b = d; d = x; n = -n; } int s = P.Count; P.Add(a); P.Add(b); P.Add(c); P.Add(d); for (int i = 0; i < 4; i++) { N.Add(n); C.Add(k); } I.Add(s); I.Add(s + 1); I.Add(s + 2); I.Add(s); I.Add(s + 2); I.Add(s + 3);
        }
        static Mesh Made(List<Vector3> P, List<Vector3> N, List<Color32> C, List<int> I, string name) { var m = new Mesh { name = name }; m.SetVertices(P); m.SetNormals(N); m.SetColors(C); m.SetTriangles(I, 0); m.SetUVs(1, P); m.SetUVs(2, N); m.RecalculateBounds(); return m; }
        // the strap up to the belt: one long, along z, and stretched to its length
        static Mesh Strap() { if (strap) return strap; var P = new List<Vector3>(); var N = new List<Vector3>(); var C = new List<Color32>(); var I = new List<int>(); float x = .004f, y = .013f; Vector3[] a = { new Vector3(-x, -y, 0), new Vector3(x, -y, 0), new Vector3(x, y, 0), new Vector3(-x, y, 0) }; var f = Vector3.forward; var o = f * .5f; for (int i = 0; i < 4; i++) Quad(P, N, C, I, a[i], a[(i + 1) % 4], a[(i + 1) % 4] + f, a[i] + f, o, Leather); Quad(P, N, C, I, a[0], a[1], a[2], a[3], o, Leather); Quad(P, N, C, I, a[0] + f, a[1] + f, a[2] + f, a[3] + f, o, Leather); return strap = Made(P, N, C, I, "Sheath strap"); }

        // ---- one figure ----
        class Side { public int s; public Renderer arm; public Mesh mesh; public Outline o; public Transform g, loop; public readonly Transform[] tie = new Transform[2]; public Renderer[] seen; public float x, k, room = .15f; public NativeArray<Spot> pts; public float belt; }
        readonly Rig r; readonly Side[] two = { new Side { s = 1 }, new Side { s = -1 } }; float made; Figure of; bool fresh = true, shown; float swing, swingV, riseV, rise; int hips, leg; int[] keep; static readonly List<int> keep_ = new List<int>(4000);
        Sheath(Rig r) { this.r = r; }

        static Renderer Arm(Transform hand) { for (int i = 0; i < hand.childCount; i++) { var c = hand.GetChild(i); if (!c.name.StartsWith("dance")) continue; var q = c.GetComponent<MeshRenderer>(); if (q) return q; } return null; }
        void Show(bool on) { if (shown == on) return; shown = on; foreach (var d in two) if (d.seen != null) foreach (var q in d.seen) if (q) q.enabled = on; if (!on) fresh = true; }
        void Tick(float dt)
        {
            var f = r.man; if (f == null || f.at == null || !r.root.gameObject.activeInHierarchy) { Show(false); fresh = true; return; } bool away = f.Skin && f.Skin.enabled && !r.Striking && Folk.Sitting == null | r.root.name != "hero"; foreach (var d in two) { if (!d.arm) d.arm = Arm(r.b[d.s > 0 ? 11 : 15]); if (!d.arm || d.arm.enabled) away = false; } if (!away) { Show(false); return; }
            foreach (var d in two) Dress(d); Fit(f); Show(true); Sway(f, dt); if (!f.plain || fresh) Gather(f, keep); foreach (var d in two) Lay(f, d, dt); fresh = false;
        }
        // the sabre that the hand would hold, once more
        void Dress(Side d)
        {
            var m = d.arm.GetComponent<MeshFilter>().sharedMesh; if (d.g && m == d.mesh) { if (d.seen[0].sharedMaterial != d.arm.sharedMaterial) d.seen[0].sharedMaterial = d.arm.sharedMaterial; return; } d.mesh = m; d.o = Of(m); if (d.g) { Object.Destroy(d.g.gameObject); foreach (var t in d.tie) if (t) Object.Destroy(t.gameObject); }
            d.g = Geo.Put(m, r.root, Vector3.zero).transform; d.g.name = "Sheathed " + m.name; d.loop = Geo.Put(d.o.loop, d.g, Vector3.zero).transform; for (int i = 0; i < 2; i++) d.tie[i] = Geo.Put(Strap(), r.root, Vector3.zero).transform; d.seen = new[] { d.g.GetComponent<Renderer>(), d.loop.GetComponent<Renderer>(), d.tie[0].GetComponent<Renderer>(), d.tie[1].GetComponent<Renderer>() }; d.seen[0].sharedMaterial = d.arm.sharedMaterial; foreach (var q in d.seen) q.enabled = shown; fresh = true;
        }
        // which spots of body and outfit reach furthest out, on the resting body: only those are asked in every picture
        static readonly Dictionary<int, int> best = new Dictionary<int, int>(512); static readonly List<Vector3> cp = new List<Vector3>(8000); static readonly List<BoneWeight> cw = new List<BoneWeight>(8000); static readonly List<float> cr = new List<float>(8000);
        void Fit(Figure f)
        {
            var w = f.wear; var v = f.Places; float sum = f.J[hips].y * 3 + f.J[leg].x * 7 + f.size * 11 + v[v.Length / 3].x * 5 + v[v.Length / 2].z * 13 + (w != null ? w.at[w.d.nw / 2].x * 17 + w.at[w.d.nw / 3].z * 19 + w.d.nw : 0); if (of == f && sum == made) return; of = f; hips = f.body.Bone("Hips"); leg = f.body.Bone("LeftUpperLeg"); made = f.J[hips].y * 3 + f.J[leg].x * 7 + f.size * 11 + v[v.Length / 3].x * 5 + v[v.Length / 2].z * 13 + (w != null ? w.at[w.d.nw / 2].x * 17 + w.at[w.d.nw / 3].z * 19 + w.d.nw : 0); fresh = true;
            bool[] cloth = null; if (w != null && w.hang) { cloth = new bool[w.d.nw]; foreach (int c in w.d.corner) cloth[w.d.weld[c]] = true; }
            int nb = f.J.Length; var kind = new int[nb]; for (int i = 0; i < nb; i++) { string n = f.body.names[i]; kind[i] = n == "Hips" || n == "Spine" || n == "Chest" ? 1 : n.EndsWith("UpperLeg") ? 2 : n.EndsWith("LowerLeg") ? 3 : n.EndsWith("Foot") || n.EndsWith("Toes") ? 4 : 0; }
            // of the cloth only what hangs from the belt counts: wide sleeves, scarves and capes swing beside the sabres and must not push them off the hip
            keep = null; if (w != null && w.hang) { keep_.Clear(); for (int i = 0; i < w.d.corner.Length; i++) { int c = w.d.corner[i]; if (kind[w.d.W[c].boneIndex0] != 0 && w.at[w.d.weld[c]].y < f.J[hips].y + .12f) keep_.Add(i); } keep = keep_.ToArray(); }
            foreach (var d in two)
            {
                best.Clear(); cp.Clear(); cw.Clear(); cr.Clear(); d.belt = .10f; for (int i = 0; i < v.Length; i++) if (w == null || !w.d.hid[i]) Take(f, d, v[i], f.body.W[i], kind); if (w != null) for (int i = 0; i < w.d.nw; i++) { if (cloth == null || !cloth[i]) Take(f, d, w.at[i], w.d.W[w.d.rep[i]], kind); else Belt(f, d, w.at[i]); }
                if (d.pts.IsCreated) d.pts.Dispose(); d.pts = new NativeArray<Spot>(cp.Count, Allocator.Persistent); for (int i = 0; i < cp.Count; i++) { var p = cp[i]; var g = cw[i]; d.pts[i] = new Spot { a = p - f.J[g.boneIndex0], b = p - f.J[g.boneIndex1], i = g.boneIndex0, j = g.boneIndex1, w = g.weight0 }; }
            }
        }
        void Belt(Figure f, Side d, Vector3 p) { if (p.x * d.s > 0 && Mathf.Abs(p.y - f.J[hips].y - .055f) < .03f && Mathf.Abs(p.z - f.J[leg].z - .02f) < .07f) d.belt = Mathf.Clamp(p.x * d.s, d.belt, .30f); }
        void Take(Figure f, Side d, Vector3 p, BoneWeight w, int[] kind)
        {
            int b = w.boneIndex0, k = kind[b]; if (k == 0 || p.x * d.s < .005f || p.y > f.J[hips].y + .36f) return; Belt(f, d, p); var c = f.J[b]; if (k == 1) { c.x = 0; c.y = 0; } float a = Mathf.Atan2(p.z - c.z, (p.x - c.x) * d.s), q = (p.x - c.x) * (p.x - c.x) + (p.z - c.z) * (p.z - c.z); if (Mathf.Abs(a) > 2.1f) return;
            int key = b * 100000 + Mathf.RoundToInt(p.y / .035f) * 100 + Mathf.RoundToInt(a / .30f) + 10, i; if (best.TryGetValue(key, out i)) { if (q <= cr[i]) return; cp[i] = p; cw[i] = Two(w); cr[i] = q; } else { best[key] = cp.Count; cp.Add(p); cw.Add(Two(w)); cr.Add(q); }
        }
        // two bones are enough
        static BoneWeight Two(BoneWeight w) { float s = w.weight0 + w.weight1; if (s < 1e-4f) { w.weight0 = 1; s = 1; } w.weight0 /= s; w.weight1 /= s; w.weight2 = w.weight3 = 0; return w; }

        // a little life: they swing with the steps
        void Sway(Figure f, float dt)
        {
            if (dt <= 0) return; float y = r.root.position.y + f.at[hips].y * f.size, v = fresh ? 0 : Mathf.Clamp((y - rise) / dt, -6, 6), a = fresh ? 0 : Mathf.Clamp((v - riseV) / dt, -40, 40); rise = y; riseV = v; if (fresh) { swing = swingV = 0; }
            int n = Mathf.Max(1, Mathf.CeilToInt(dt * 90)); float h = dt / n; for (int i = 0; i < n; i++) { swingV += (-swing * 120 - swingV * 6.5f - a * .055f * 6) * h; swing += swingV * h; } swing = Mathf.Clamp(swing, -.13f, .13f);
        }
        static readonly float[] need = new float[NB], firm = new float[NB];
        const float Slant = .72f, Soft = .07f; /* so far at most cloth pushes them off the body: the rest of it lies over them */
        void Lay(Figure f, Side d, float dt)
        {
            float S = f.size; Quaternion R = Calm(f.rot[hips]); Vector3 e = R * new Vector3(d.s, 0, 0), fw = R * Vector3.forward, up = R * Vector3.up; float a = Slant + swing, ca = Mathf.Cos(a), sa = Mathf.Sin(a); Vector3 w = -(fw * ca + up * sa), u = up * ca - fw * sa;
            var O = (f.at[hips] + R * new Vector3(0, -.015f, f.J[leg].z + .06f - f.J[hips].z)) * S; float floor = -f.over + .035f, tip = d.o.tip - Hold, hilt = Hold - First;
            // never into the ground: it is lifted at the end that would touch
            O.y = Mathf.Max(O.y, floor + .03f); float lo = (floor - O.y) / tip, hi = (O.y - floor) / hilt, y = Mathf.Clamp(w.y, Mathf.Max(lo, -1), Mathf.Min(hi, 1)); if (y != w.y) { var g = new Vector3(w.x, 0, w.z); if (g.sqrMagnitude < 1e-6f) g = new Vector3(-fw.x, 0, -fw.z); w = g.normalized * Mathf.Sqrt(1 - y * y) + new Vector3(0, y, 0); e = (e - w * Vector3.Dot(e, w)).normalized; u = Vector3.Cross(w, e) * d.s; }
            if (!f.plain || fresh)
            {
                var o = d.o; for (int i = 0; i < NB; i++) { form[i] = o.lo[i]; form[NB + i] = o.hi[i]; form[NB * 2 + i] = o.thick[i]; }
                new Press { at = at_, rot = rot_, pts = d.pts, net = net, form = form, got = got, cloth = cloth, S = S, O = O, w = w, u = u, e = e }.Run(); for (int i = 0; i < NB; i++) { need[i] = got[i]; firm[i] = got[NB + i]; }
                // on a horse: beside its back
                if (r.root.name == "hero" && Steed.Riding) for (int i = 0; i < NB; i++) if (First + i * Step > .15f) { need[i] = Mathf.Max(need[i], .34f); firm[i] = Mathf.Max(firm[i], .34f); }
                // how far it has to stand off at its end, so that the hip end stays close
                // The hip end leaves the hip as far as cloth that is always wide asks for, but no further when a scarf or a cape is only thrown about in a quick turn: the far end swings out instead
                for (int i = 0; i < NB; i++) need[i] = Mathf.Min(need[i], firm[i] > -8 ? firm[i] + Soft : Soft + .16f); float bk = 0, bc = 1e9f; for (int j = -2; j <= 7; j++) { float k = j * .05f, all_ = Out(need, k), x = Mathf.Min(all_, Out(firm, k) + d.room), c = x + .25f * Mathf.Abs(k - .06f) + 5 * (all_ - x); if (c < bc) { bc = c; bk = k; } } d.k = fresh ? bk : Mathf.Lerp(d.k, bk, 1 - Mathf.Exp(-20 * dt)); float hard = Out(firm, d.k), over = Mathf.Max(.15f, Out(need, d.k) - hard + .02f); d.room = fresh ? over : Mathf.Lerp(d.room, over, 1 - Mathf.Exp(-(over > d.room ? 4 : 2) * dt)); float to = Mathf.Min(Out(need, d.k), hard + d.room); d.x = fresh ? to : Mathf.Max(hard, Mathf.Lerp(d.x, to, 1 - Mathf.Exp(-(to > d.x ? 60 : 7) * dt)));
            }
            var way = (w + e * d.k).normalized; var at = O + e * d.x - way * Hold; d.g.localPosition = at; var turn = Quaternion.LookRotation(way, u); d.g.localRotation = turn;
            // two straps from the belt
            for (int i = 0; i < 2; i++) { var to = at + turn * new Vector3(0, .035f, i == 0 ? From + .012f : Till - .012f); var b0 = (f.at[hips] + R * new Vector3(d.s * (d.belt + .004f), .055f, f.J[leg].z + (i == 0 ? .045f : -.035f) - f.J[hips].z)) * S; var l = to - b0; float m = l.magnitude; d.tie[i].localPosition = b0; if (m > 1e-4f) d.tie[i].localRotation = Quaternion.LookRotation(l, Vector3.Cross(l, e)); d.tie[i].localScale = new Vector3(1, 1, m); }
        }
        // whoever runs leans forward; the sabres hang more upright than that
        static Quaternion Calm(Quaternion q) { var f = q * Vector3.forward; if (f.y > -.05f || f.y < -.75f) return q; var g = new Vector3(f.x, 0, f.z).normalized; float a = Mathf.Asin(-f.y); return Quaternion.AngleAxis(-a * .65f * Mathf.Rad2Deg, Vector3.Cross(Vector3.up, g)) * q; }
        static float Out(float[] far, float k) { float x = .12f; for (int i = 0; i < NB; i++) if (far[i] > -8) { float t = far[i] + Gap - k * (First + i * Step - Hold); if (t > x) x = t; } return x; }
        // one spot of a body, told from the two bones that carry it
        public struct Spot { public Vector3 a, b; public int i, j; public float w; }
        // all spots of body and cloth against one sabre: how far out they reach along it (got)
        [BurstCompile(FloatMode = FloatMode.Fast, DisableSafetyChecks = true)]
        struct Press : IJob
        {
            [ReadOnly] public NativeArray<Vector3> at, net; [ReadOnly] public NativeArray<Quaternion> rot; [ReadOnly] public NativeArray<Spot> pts; [ReadOnly] public NativeArray<float> form; public NativeArray<float> got; public int cloth; public float S; public Vector3 O, w, u, e;
            static Vector3 Turn(Quaternion q, Vector3 v) { float tx = 2 * (q.y * v.z - q.z * v.y), ty = 2 * (q.z * v.x - q.x * v.z), tz = 2 * (q.x * v.y - q.y * v.x); return new Vector3(v.x + q.w * tx + q.y * tz - q.z * ty, v.y + q.w * ty + q.z * tx - q.x * tz, v.z + q.w * tz + q.x * ty - q.y * tx); }
            public void Execute()
            {
                for (int i = 0; i < NB; i++) got[i] = -9;
                for (int i = 0; i < pts.Length; i++) { var p = pts[i]; var x = (at[p.i] + Turn(rot[p.i], p.a)) * p.w; if (p.w < .999f) x += (at[p.j] + Turn(rot[p.j], p.b)) * (1 - p.w); x = x * S - O; Ask(x, .032f); } for (int i = 0; i < NB; i++) got[NB + i] = got[i];
                for (int i = 0; i < cloth; i++) Ask(net[i] * S - O, .034f);
            }
            void Ask(Vector3 p, float wide)
            {
                float t = (p.x * w.x + p.y * w.y + p.z * w.z + Hold - First) / Step; if (!(t > -.6f && t < NB - .5f)) return; float h = p.x * u.x + p.y * u.y + p.z * u.z, x = p.x * e.x + p.y * e.y + p.z * e.z; int c = (int)(t + .5f); if (c < 0) c = 0; else if (c >= NB) c = NB - 1; int to = c + 1 < NB ? c + 1 : c;
                for (int i = c > 0 ? c - 1 : 0; i <= to; i++) if (h > form[i] - wide && h < form[NB + i] + wide && x + form[NB * 2 + i] > got[i]) got[i] = x + form[NB * 2 + i];
            }
        }
        static NativeArray<Vector3> at_, net, raw; static NativeArray<Quaternion> rot_; static NativeArray<float> form, got; static int cloth;
        static void Room(ref NativeArray<Vector3> a, int n) { if (a.IsCreated && a.Length >= n) return; if (a.IsCreated) a.Dispose(); a = new NativeArray<Vector3>(n + n / 4, Allocator.Persistent); }
        // bones and cloth of this figure, for both sabres
        static void Gather(Figure f, int[] keep)
        {
            int n = f.at.Length; Room(ref at_, n); if (!rot_.IsCreated || rot_.Length < n) { if (rot_.IsCreated) rot_.Dispose(); rot_ = new NativeArray<Quaternion>(at_.Length, Allocator.Persistent); } if (!form.IsCreated) { form = new NativeArray<float>(NB * 3, Allocator.Persistent); got = new NativeArray<float>(NB * 2, Allocator.Persistent); }
            NativeArray<Vector3>.Copy(f.at, at_, n); NativeArray<Quaternion>.Copy(f.rot, rot_, n); cloth = 0; Room(ref net, 1024); if (f.plain || f.wear == null || !f.wear.hang || !f.wear.hang.enabled || keep == null || keep.Length == 0) return; using (var a = Mesh.AcquireReadOnlyMeshData(f.wear.Cloth)) { var m = a[0]; Room(ref raw, m.vertexCount); Room(ref net, keep.Length); m.GetVertices(raw.GetSubArray(0, m.vertexCount)); foreach (int i in keep) if (i < m.vertexCount) net[cloth++] = raw[i]; }
        }
        void Drop() { foreach (var d in two) if (d.pts.IsCreated) d.pts.Dispose(); }
        /// the game ends
        public static void Free() { foreach (var s in all) s.Drop(); all.Clear(); if (at_.IsCreated) at_.Dispose(); if (net.IsCreated) net.Dispose(); if (raw.IsCreated) raw.Dispose(); if (rot_.IsCreated) rot_.Dispose(); if (form.IsCreated) { form.Dispose(); got.Dispose(); } at_ = net = raw = default(NativeArray<Vector3>); rot_ = default(NativeArray<Quaternion>); form = got = default(NativeArray<float>); }

#if UNITY_EDITOR
        // ---- the test: does anything of body, outfit or cloth lie outside of a sabre? Rays go outwards from many spots of it ----
        static readonly Mesh shot = new Mesh(); public static string Worst = "";
        /// spots of the sabres that are covered by cloth or body, spots inside an arm, and of how many
        public static void Count(Rig r, out int hid, out int arm, out int of, out float far)
        {
            hid = arm = of = 0; far = 0; Sheath q = null; foreach (var x in all) if (x.r == r) q = x; if (q == null || !q.shown) { hid = -1; return; } var f = r.man; var I = r.root.worldToLocalMatrix;
            foreach (var d in q.two)
            {
                var M = Matrix4x4.TRS(d.g.localPosition, d.g.localRotation, Vector3.one); var e = d.g.localRotation * new Vector3(d.s, 0, 0); if (Vector3.Dot(e, f.rot[q.hips] * new Vector3(d.s, 0, 0)) < 0) e = -e; var P = new List<Vector3>(); for (int i = 0; i < NB; i++) if (d.o.lo[i] < 8) for (int j = 0; j < 4; j++) P.Add(M.MultiplyPoint3x4(new Vector3(0, Mathf.Lerp(d.o.lo[i], d.o.hi[i], (j + .5f) / 4), Mathf.Min(d.o.tip, First + i * Step)))); of += P.Count; far = Mathf.Max(far, d.k);
                var hits = new int[P.Count]; var inArm = new int[P.Count]; var a = Vector3.Cross(e, Vector3.up).normalized; var b = Vector3.Cross(e, a); var A = new Vector2[P.Count]; var D = new float[P.Count]; for (int i = 0; i < P.Count; i++) { A[i] = new Vector2(Vector3.Dot(P[i], a), Vector3.Dot(P[i], b)); D[i] = Vector3.Dot(P[i], e); }
                System.Action<Mesh, Matrix4x4, System.Func<int, bool>> go = (m, T, isArm) =>
                {
                    var v = m.vertices; var t = m.triangles; var U = new Vector2[v.Length]; var Z = new float[v.Length]; for (int i = 0; i < v.Length; i++) { var p = T.MultiplyPoint3x4(v[i]); U[i] = new Vector2(Vector3.Dot(p, a), Vector3.Dot(p, b)); Z[i] = Vector3.Dot(p, e); }
                    for (int i = 0; i < t.Length; i += 3) { int x = t[i], y = t[i + 1], z = t[i + 2]; Vector2 p0 = U[x], p1 = U[y], p2 = U[z]; float x0 = Mathf.Min(p0.x, Mathf.Min(p1.x, p2.x)), x1 = Mathf.Max(p0.x, Mathf.Max(p1.x, p2.x)), y0 = Mathf.Min(p0.y, Mathf.Min(p1.y, p2.y)), y1 = Mathf.Max(p0.y, Mathf.Max(p1.y, p2.y)), det = (p1.x - p0.x) * (p2.y - p0.y) - (p2.x - p0.x) * (p1.y - p0.y); if (Mathf.Abs(det) < 1e-12f) continue; for (int j = 0; j < P.Count; j++) { var c = A[j]; if (c.x < x0 || c.x > x1 || c.y < y0 || c.y > y1) continue; float u = ((c.x - p0.x) * (p2.y - p0.y) - (p2.x - p0.x) * (c.y - p0.y)) / det, w = ((p1.x - p0.x) * (c.y - p0.y) - (c.x - p0.x) * (p1.y - p0.y)) / det; if (u < 0 || w < 0 || u + w > 1) continue; if (Z[x] * (1 - u - w) + Z[y] * u + Z[z] * w <= D[j]) continue; if (isArm(x)) inArm[j]++; else hits[j]++; } }
                };
                var name = f.body.names; System.Func<int, bool> hand = b0 => { var n = b0 < name.Length ? name[b0] : ""; return b0 >= name.Length + 18 || n.Contains("Arm") || n.Contains("Hand") || n.Contains("Shoulder") || n.Contains("Thumb") || n.Contains("Index") || n.Contains("Middle") || n.Contains("Ring") || n.Contains("Little"); };
                if (f.wear != null) { f.wear.skin.BakeMesh(shot, true); var W = f.wear.d.W; go(shot, I * f.wear.skin.transform.localToWorldMatrix, i => hand(W[i].boneIndex0)); if (f.wear.hang && f.wear.hang.enabled) { var cor = f.wear.d.corner; go(f.wear.Cloth, I * f.wear.hang.transform.localToWorldMatrix, i => false); } } f.Skin.BakeMesh(shot, true); { var W = f.body.W; go(shot, I * f.Skin.transform.localToWorldMatrix, i => hand(W[i].boneIndex0)); }
                for (int i = 0; i < P.Count; i++) { if (hits[i] > 0) hid++; if (inArm[i] % 2 == 1) arm++; }
            }
        }
#endif
    }
}
