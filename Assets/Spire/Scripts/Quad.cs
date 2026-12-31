// Everything on four legs: horses, pets, the animals of the wood. Their bodies and their gaits were recorded from the browser game (Resources/SpireBeasts) and are mixed here by speed:
// walk, trot, canter and gallop keep step with one another, so a foot that stands stays where it is.
using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Text;
using UnityEngine;
using UnityEngine.Rendering;

namespace SpireTest
{
    public class Quad
    {
        [Serializable] public class ClipD { public string n; public int loop, f, at; public float sp, len, td; } [Serializable] public class HeadD { public string n; public float s; public float[] back, root, tt, j, sole; public int nv, ni, tl; public ClipD[] clips; }
        class Body { public Material mat; public HeadD d; public Mesh mesh; public float[] F; public byte[] part; } static readonly Dictionary<string, Body> all = new Dictionary<string, Body>(); const int B = 27, J = 7;
        public readonly Transform root; readonly Transform[] b; readonly Body me, moves; readonly SkinnedMeshRenderer skin; readonly float[] cur = new float[B * J], old = new float[B * J], a = new float[B * J]; float ph, t, mixT = 9, bend, lastYaw, swish; string mood = "", clip = ""; public float size, pitch, nod; bool first = true; static readonly MaterialPropertyBlock mb = new MaterialPropertyBlock(); bool lit; Mesh dyed; readonly Vector3[] lag = new Vector3[3], lagV = new Vector3[3], was = new Vector3[3], tail = new Vector3[4], tailV = new Vector3[4]; bool loose;

        // reading a creature has two halves: the numbers, on any core, and what only Unity's own thread may do
        class Half { public HeadD d; public Vector3[] P, N; public Vector4[] T, U; public Color32[] C; public BoneWeight[] W; public int[] I; public Matrix4x4[] bind; public float[] F; public byte[] part, jpg; }
        static readonly Dictionary<string, System.Threading.Tasks.Task<Half>> coming = new Dictionary<string, System.Threading.Tasks.Task<Half>>();
        /// while the game starts: every animal is read on the other cores
        public static void Early() { coming.Clear(); System.Threading.Tasks.Task last = null; foreach (var n in new[] { "q0", "q1", "q3", "q4", "q5", "q6", "q8", "q9", "q10", "q11", "q12", "q13", "h0" }) { if (all.ContainsKey(n)) continue; var a = Resources.Load<TextAsset>("SpireBeasts/" + n); if (!a) continue; var b = a.bytes; Resources.UnloadAsset(a); Func<Half> go = () => Numbers(b); var t = last == null ? System.Threading.Tasks.Task.Run(go) : last.ContinueWith(q => go()); coming[n] = t; last = t; } }
        static Half Numbers(byte[] packed)
        {
            byte[] r; using (var m = new MemoryStream()) { using (var g = new GZipStream(new MemoryStream(packed), CompressionMode.Decompress)) g.CopyTo(m); r = m.ToArray(); }
            int hl = BitConverter.ToInt32(r, 0); var d = JsonUtility.FromJson<HeadD>(Encoding.UTF8.GetString(r, 4, hl)); int nv = d.nv, at = 4 + hl; var P = new Vector3[nv]; var N = new Vector3[nv]; var T = new Vector4[nv]; var C = new Color32[nv]; var U = new Vector4[nv]; var W = new BoneWeight[nv]; int No = at + nv * 12, Co = No + nv * 4, Bo = Co + nv * 4, Wo = Bo + nv * 2, Mo = Wo + nv, Go = Mo + nv, Io = (Go + nv + 3) / 4 * 4; var o = new Half { d = d, part = new byte[nv], P = P, N = N, T = T, C = C, U = U, W = W };
            for (int i = 0; i < nv; i++) { P[i] = new Vector3(BitConverter.ToSingle(r, at + i * 12), BitConverter.ToSingle(r, at + i * 12 + 4), BitConverter.ToSingle(r, at + i * 12 + 8)); N[i] = new Vector3((sbyte)r[No + i * 4], (sbyte)r[No + i * 4 + 1], (sbyte)r[No + i * 4 + 2]).normalized; T[i] = new Vector4(N[i].x, N[i].y, N[i].z, 1); C[i] = new Color32(r[Co + i * 4], r[Co + i * 4 + 1], r[Co + i * 4 + 2], 0); float w = r[Wo + i] / 255f; W[i] = new BoneWeight { boneIndex0 = r[Bo + i * 2], weight0 = 1 - w, boneIndex1 = r[Bo + i * 2 + 1], weight1 = w }; U[i] = new Vector4(r[Mo + i], 0, 0, 0); o.part[i] = r[Go + i]; }
            var I = new int[d.ni]; Buffer.BlockCopy(r, Io, I, 0, d.ni * 4); var bind = new Matrix4x4[34]; for (int i = 0; i < 34; i++) bind[i] = Matrix4x4.identity; if (d.root != null && d.root.Length > 2) for (int i = 0; i < 4; i++) bind[30 + i] = Matrix4x4.Translate(-new Vector3(-d.root[0], d.root[1] - d.tt[i], d.root[2]));
            o.I = I; o.bind = bind; int fl = 0; if (d.clips != null) foreach (var c in d.clips) fl += c.f; if (fl > 0) { o.F = new float[fl * B * J]; Buffer.BlockCopy(r, Io + d.ni * 4, o.F, 0, fl * B * J * 4); if (d.j != null && d.j.Length == B * 3) ByJoints(d.j, o.F, fl); } int end = Io + d.ni * 4 + fl * B * J * 4; if (d.tl > 0)
            {
                // a sculpted one with a painted skin
                for (int i = 0; i < nv; i++) { U[i] = new Vector4(0, BitConverter.ToSingle(r, end + i * 8), BitConverter.ToSingle(r, end + i * 8 + 4), 0); int q = end + nv * 8 + i * 4; var s = new Vector3((sbyte)r[q], (sbyte)r[q + 1], (sbyte)r[q + 2]).normalized; T[i] = new Vector4(s.x, s.y, s.z, 1); } o.jpg = new byte[d.tl]; Buffer.BlockCopy(r, end + nv * 12, o.jpg, 0, d.tl);
            }
            return o;
        }
        // ---- the horses of the stable know their joints (j in the file, clips with td: where in the stride the first forehoof comes down). Their moves are kept as turns and small shifts at the joints, so that a leg stays whole
        // while two gaits are mixed; and from one kind of move to another the difference is let go smoothly, at the speed it has just now. All others are mixed as ever
        static readonly int[] Up = { 0, 0, 1, 2, 3, 4, 4, 4, 0, 8, 9, 1, 11, 12, 13, 1, 15, 16, 17, 0, 19, 20, 21, 0, 23, 24, 25 }; const float Leap = 1.02f, Down = .849f, Off = .05f, Reach = .60f; // Steed.cs: a jump takes 1.02 s and is down again after .866
        static void ByJoints(float[] j, float[] F, int n)
        {
            var at = new Vector3[B]; var rot = new Quaternion[B]; for (int f = 0; f < n; f++) for (int i = 0; i < B; i++)
            {
                int k = (f * B + i) * J, u = Up[i]; var o = new Vector3(j[i * 3], j[i * 3 + 1], j[i * 3 + 2]); rot[i] = new Quaternion(F[k + 3], F[k + 4], F[k + 5], F[k + 6]); at[i] = rot[i] * o + new Vector3(F[k], F[k + 1], F[k + 2]);
                var l = i == 0 ? at[0] - o : Quaternion.Inverse(rot[u]) * (at[i] - at[u]) - (o - new Vector3(j[u * 3], j[u * 3 + 1], j[u * 3 + 2])); F[k] = l.x; F[k + 1] = l.y; F[k + 2] = l.z;
            }
        }
        Vector3[] joint; readonly float[] a1 = new float[B * J], a2 = new float[B * J]; readonly Vector3[] feet = new Vector3[4]; readonly Vector3[] ease = new Vector3[B * 4], spin = new Vector3[B * 2]; bool swap; float tFore, tHind, tBody; readonly Vector3[] jp = new Vector3[B]; readonly Quaternion[] jq = new Quaternion[B];
        static Vector3 Vec(Quaternion q) { if (q.w < 0) q = new Quaternion(-q.x, -q.y, -q.z, -q.w); var v = new Vector3(q.x, q.y, q.z); float s = v.magnitude; return s < 1e-6f ? v * 2 : v * (2 * Mathf.Atan2(s, q.w) / s); }
        static Quaternion Rot(Vector3 v) { float t = v.magnitude; if (t < 1e-6f) return new Quaternion(v.x / 2, v.y / 2, v.z / 2, 1); float s = Mathf.Sin(t / 2) / t; return new Quaternion(v.x * s, v.y * s, v.z * s, Mathf.Cos(t / 2)); }
        static Quaternion Qat(float[] o, int k) { return new Quaternion(o[k + 3], o[k + 4], o[k + 5], o[k + 6]).normalized; } static Vector3 Pat(float[] o, int k) { return new Vector3(o[k], o[k + 1], o[k + 2]); }
        // from x at speed v to nothing in T, without a jerk
        static Vector3 Fade(Vector3 x, Vector3 v, float T, float t) { if (t >= T) return Vector3.zero; float t3 = t * t * t, T3 = T * T * T; return x + v * t - (v * (6 * T) + x * 10) * (t3 / T3) + (v * (8 * T) + x * 15) * (t3 * t / (T3 * T)) - (v * (3 * T) + x * 6) * (t3 * t * t / (T3 * T * T)); }
        void Pace(float v, out ClipD lo, out ClipD hi, out float u, out float rate) { lo = hi = null; foreach (var n in Gaits) { var c = Of(n); if (c == null) continue; if (c.sp <= v || lo == null) { if (lo == null || c.sp > lo.sp) lo = c; } if (c.sp > v && hi == null) hi = c; } if (hi == null) hi = lo; if (lo.sp > v) hi = lo; u = hi == lo ? 0 : Mathf.Clamp01((v - lo.sp) / (hi.sp - lo.sp)); u = u * u * (3 - 2 * u); rate = 1 / Mathf.Lerp(lo.len, hi.len, u) * (v < lo.sp ? Mathf.Lerp(.25f, 1, v / lo.sp) : v > hi.sp ? Mathf.Min(1.25f, v / hi.sp) : 1); }
        // the pose of the move it is in, so many seconds from now
        void Goal(float v, float jump, float ahead, float[] o)
        {
            Array.Clear(o, 0, o.Length); if (mood == "go") { ClipD lo, hi; float u, rate; Pace(v, out lo, out hi, out u, out rate); float p = Mathf.Repeat(ph + rate * ahead, 1); Read(lo, p * lo.f, 1 - u, o); if (u > 0)
                {
                    // two gaits mixed: every hoof goes the way between its two ways, so it neither drags nor sinks
                    Array.Clear(a2, 0, a2.Length); Read(lo, p * lo.f, 1, a2); Whole(a2); for (int i = 0; i < 4; i++) feet[i] = jp[14 + i * 4]; Array.Clear(a2, 0, a2.Length); Read(hi, p * hi.f, 1, a2); Whole(a2); for (int i = 0; i < 4; i++) feet[i] = Vector3.Lerp(feet[i], jp[14 + i * 4], u);
                    Read(hi, p * hi.f, u, o); Whole(o); for (int i = 0; i < 4; i++) { int h = 14 + i * 4; Bend(h, feet[i]); for (int m = h - 2; m < h; m++) { int k = m * J; o[k + 3] = jq[m].x; o[k + 4] = jq[m].y; o[k + 5] = jq[m].z; o[k + 6] = jq[m].w; } }
                }
                if (v < lo.sp * .6f) { float k = 1 - v / (lo.sp * .6f); for (int i = 0; i < o.Length; i++) o[i] *= 1 - k; Read(Of("idle"), 0, k, o); } }
            else { var c = Of(mood) ?? Of("idle"); Read(c, mood == "jump" ? Mathf.Clamp01(jump + ahead / Leap) * (c.f - 1) : (t + ahead) * c.f / c.len, 1, o); }
        }
        // a hoof that would go into the ground bends its leg a little more at the knee or hock instead. i: the hoof; its sole reaches from heel to toe
        void Stand(int i)
        {
            var s = me.d.sole; if (s == null || s.Length < 4) return; int o = i < 19 ? 0 : 2; var low = Mathf.Min((jp[i] + jq[i] * new Vector3(0, -joint[i].y, s[o] - joint[i].z)).y, (jp[i] + jq[i] * new Vector3(0, -joint[i].y, s[o + 1] - joint[i].z)).y); if (low >= -.0005f) return;
            Bend(i, jp[i] + Vector3.up * -low);
        }
        // the fetlock goes to G: knee or hock give way, always to their own side
        void Bend(int i, Vector3 G)
        {
            Vector3 K = jp[i - 2], M = jp[i - 1], F = jp[i], e1 = M - K, e2 = F - M, way = G - K; float l1 = e1.magnitude, l2 = e2.magnitude, D = Mathf.Clamp(way.magnitude, Mathf.Abs(l1 - l2) + .005f, (l1 + l2) * .9995f); way = way.normalized; var side = Vector3.Cross(Vector3.right, way).normalized * (i < 19 ? -1 : 1);
            float x = (l1 * l1 - l2 * l2 + D * D) / (2 * D); var N = K + way * x + side * Mathf.Sqrt(Mathf.Max(0, l1 * l1 - x * x)); G = K + way * D; jq[i - 2] = Swing(e1, N - K) * jq[i - 2]; jq[i - 1] = Swing(e2, G - N) * jq[i - 1]; jp[i - 1] = N; jp[i] = G;
        }
        // from turns at the joints to places
        void Whole(float[] o) { for (int i = 0; i < B; i++) { int k = i * J, u = Up[i]; jq[i] = Qat(o, k); if (i > 10 && (i - 11) % 4 == 2) Knee(i); jp[i] = i == 0 ? joint[0] + Pat(o, k) : jp[u] + jq[u] * (joint[i] - joint[u] + Pat(o, k)); } }
        // a knee does not bend forwards, a hock not backwards
        void Knee(int i) { var q = Quaternion.Inverse(jq[i - 1]) * jq[i]; float x = 2 * Mathf.Atan2(q.w < 0 ? -q.x : q.x, Mathf.Abs(q.w)), to = i < 19 ? Mathf.Max(x, -.03f) : Mathf.Min(x, .10f); if (x != to) jq[i] = jq[i - 1] * Rot(Vector3.right * to); }
        static Quaternion Swing(Vector3 a, Vector3 b) { a = a.normalized; b = b.normalized; var c = Vector3.Cross(a, b); return new Quaternion(c.x, c.y, c.z, 1 + Vector3.Dot(a, b)).normalized; }
        void Limbs(float speed, float jump, float dt)
        {
            // off after a last piece of the stride; before it is down the legs reach for the ground in step with the gait that goes on
            bool go = mood != "die" && (speed > .15f || Mathf.Abs(bend) > .5f); float v = Mathf.Max(speed, Mathf.Abs(bend) * .35f); if (mood != "die") { if (jump >= 0 && !(speed > .15f && (jump >= Reach || jump < Off && mood == "go"))) { if (mood != "jump") { Set("jump"); tFore = .27f; tHind = .30f; tBody = .32f; } }
                else if (go) { if (mood != "go") { bool land = mood == "jump" && jump >= Reach; Set("go"); tFore = tHind = .30f; tBody = .36f; if (land) { ClipD lo, hi; float u, rate; Pace(v, out lo, out hi, out u, out rate); float left = Mathf.Max(.12f, (Down - jump) * Leap); ph = Mathf.Repeat(Mathf.Lerp(lo.td, hi.td, u) - left * rate, 1); tFore = left; tHind = left + .06f; tBody = left + .10f; } else ph = Mathf.Repeat(ph, 1); } }
                else if (mood == "go" || mood == "jump") Set("idle"); }
            if (mood == "go") { ClipD lo, hi; float u, rate; Pace(v, out lo, out hi, out u, out rate); if (!swap || first) ph = Mathf.Repeat(ph + rate * dt, 1); }
            Goal(v, jump, 0, a); if (first) { swap = false; mixT = 9; Array.Clear(spin, 0, spin.Length); }
            if (swap)
            {
                swap = false; mixT = 0; float h = Mathf.Max(dt, .004f); Goal(v, jump, -h, a1); for (int i = 0; i < B; i++) { int k = i * J; Quaternion g = Qat(a1, k), g1 = Qat(a, k); ease[i * 4] = Vec(Qat(cur, k) * Quaternion.Inverse(g)); ease[i * 4 + 1] = Vector3.ClampMagnitude(spin[i * 2] - Vec(g1 * Quaternion.Inverse(g)) / h, 9); ease[i * 4 + 2] = Pat(cur, k) - Pat(a1, k); ease[i * 4 + 3] = Vector3.ClampMagnitude(spin[i * 2 + 1] - (Pat(a, k) - Pat(a1, k)) / h, 2); }
            }
            mixT += dt; for (int i = 0; i < B; i++)
            {
                int k = i * J; float T = i < 11 ? tBody : i < 19 ? tFore : tHind; if (mixT < T) { var q = Rot(Fade(ease[i * 4], ease[i * 4 + 1], T, mixT)) * Qat(a, k); var p = Pat(a, k) + Fade(ease[i * 4 + 2], ease[i * 4 + 3], T, mixT); a[k] = p.x; a[k + 1] = p.y; a[k + 2] = p.z; a[k + 3] = q.x; a[k + 4] = q.y; a[k + 5] = q.z; a[k + 6] = q.w; }
                if (dt > 1e-4f) { spin[i * 2] = first ? Vector3.zero : Vec(Qat(a, k) * Quaternion.Inverse(Qat(cur, k))) / dt; spin[i * 2 + 1] = first ? Vector3.zero : (Pat(a, k) - Pat(cur, k)) / dt; }
            }
        }
        static Body Load(string n)
        {
            Body o; if (all.TryGetValue(n, out o) && (o == null || o.mesh)) return o; Half h = null; System.Threading.Tasks.Task<Half> t; if (coming.TryGetValue(n, out t)) { coming.Remove(n); try { h = t.Result; } catch (Exception) { h = null; } }
            if (h == null) { var res = Resources.Load<TextAsset>("SpireBeasts/" + n); if (!res) { all[n] = null; return null; } var b = res.bytes; Resources.UnloadAsset(res); h = Numbers(b); }
            o = new Body { d = h.d, part = h.part, F = h.F }; o.mesh = new Mesh { name = h.d.n, indexFormat = IndexFormat.UInt32 }; o.mesh.vertices = h.P; o.mesh.normals = h.N; o.mesh.tangents = h.T; o.mesh.colors32 = h.C; o.mesh.SetUVs(0, h.U); o.mesh.SetUVs(1, h.P); o.mesh.SetUVs(2, h.N); o.mesh.boneWeights = h.W; o.mesh.bindposes = h.bind; o.mesh.triangles = h.I; o.mesh.RecalculateBounds();
            if (h.jpg != null) { var tx = Kept.Pic("beast_" + n, h.jpg); tx.name = h.d.n; tx.anisoLevel = 4; o.mat = new Material(Mats.Get("SpireBeast", 0)) { name = h.d.n }; o.mat.SetTexture("_Body", tx); o.mat.SetFloat("_Line", .0034f); o.mat.SetFloat("_World", 0); o.mat.SetVector("_Hot", Vector4.zero); }
            all[n] = o; return o;
        }
        public static float SizeOf(string n) { var o = Load(n); return o == null ? 1 : o.d.s; }
        public static bool There(string n) { return Load(n) != null; }
        public Quad(string n, Transform up = null, string gaits = null)
        {
            me = Load(n); moves = gaits != null ? Load(gaits) : me; if (moves == null || moves.F == null) moves = me; size = me.d.s; root = new GameObject(me.d.n).transform; if (up) root.SetParent(up, false); b = new Transform[34]; for (int i = 0; i < 34; i++) { b[i] = new GameObject("bone" + i).transform; b[i].SetParent(root, false); } loose = me.d.root != null && me.d.root.Length > 2;
            var g = new GameObject("skin"); g.transform.SetParent(root, false); skin = g.AddComponent<SkinnedMeshRenderer>(); skin.sharedMaterial = me.mat ? me.mat : Mats.Actor; skin.bones = b; skin.rootBone = b[0]; skin.sharedMesh = me.mesh; skin.localBounds = new Bounds(new Vector3(0, .8f, 0), Vector3.one * 3); t = UnityEngine.Random.value * 9; if (me.d.j != null && me.d.j.Length == B * 3 && moves == me && me.F != null) { joint = new Vector3[B]; for (int i = 0; i < B; i++) joint[i] = new Vector3(me.d.j[i * 3], me.d.j[i * 3 + 1], me.d.j[i * 3 + 2]); } Set("idle");
        }
        /// saddle on or off, and the colours of its cloth. 0: bare
        public void Tack(bool saddle, Color cloth, Color edge) { if (dyed) UnityEngine.Object.Destroy(dyed); dyed = UnityEngine.Object.Instantiate(me.mesh); var C = dyed.colors32; for (int i = 0; i < C.Length; i++) { int p = me.part[i]; if (p == 3 || p == 4) { Color q = (p == 3 ? cloth : edge) * (C[i].r / 255f); q.a = 0; C[i] = q; } } dyed.colors32 = C; if (!saddle) { var I = me.mesh.triangles; var o = new List<int>(I.Length); for (int i = 0; i < I.Length; i += 3) if (me.part[I[i]] < 2) { o.Add(I[i]); o.Add(I[i + 1]); o.Add(I[i + 2]); } dyed.SetTriangles(o, 0, false); } skin.sharedMesh = dyed; }
        /// another coat: every hair goes this far towards one colour, light stays light. A badger has its stripes besides
        public void Dye(Color to, float k, bool badger = false) { if (!me.mat) return; if (coat) UnityEngine.Object.Destroy(coat); coat = new Material(me.mat); coat.SetVector("_Coat", new Vector4(to.r, to.g, to.b, k)); coat.SetFloat("_Stripe", badger ? 1 : 0); skin.sharedMaterial = coat; } Material coat;
        public void Flash(float k, Color c) { if (k <= 0 && !lit) return; lit = k > 0; if (!lit) { skin.SetPropertyBlock(null); return; } /* Otto 4/05: the block comes off when the flash is over, as in Rig.Flash */ mb.SetColor(Mats.Flash, new Color(c.r, c.g, c.b, k)); skin.SetPropertyBlock(mb); }
        ClipD Of(string n) { return Array.Find(moves.d.clips, c => c.n == n); }
        /// idle, graze, or a jump that is run through from 0 to 1
        public void Set(string m) { if (mood == m) return; mood = m; swap = true; tFore = tHind = .30f; tBody = .36f; Array.Copy(cur, old, cur.Length); mixT = 0; if (m != "go") { clip = m; t = m == "idle" || m == "graze" ? UnityEngine.Random.value * 8 : 0; } }
        void Read(ClipD c, float f, float w, float[] o) { int n = c.f, i = Mathf.FloorToInt(f), j; float u = f - i; if (c.loop > 0) { i = (i % n + n) % n; j = (i + 1) % n; } else { i = Mathf.Clamp(i, 0, n - 1); j = Mathf.Min(n - 1, i + 1); } int A = (c.at / 4) + i * B * J, D = (c.at / 4) + j * B * J; var F = moves.F; for (int k = 0; k < B * J; k += J) { float s = F[A + k + 3] * F[D + k + 3] + F[A + k + 4] * F[D + k + 4] + F[A + k + 5] * F[D + k + 5] + F[A + k + 6] * F[D + k + 6] < 0 ? -1 : 1, z = F[A + k + 3] * o[k + 3] + F[A + k + 4] * o[k + 4] + F[A + k + 5] * o[k + 5] + F[A + k + 6] * o[k + 6] < 0 ? -1 : 1; for (int q = 0; q < 3; q++) o[k + q] += (F[A + k + q] * (1 - u) + F[D + k + q] * u) * w; for (int q = 3; q < 7; q++) o[k + q] += (F[A + k + q] * (1 - u) + F[D + k + q] * u * s) * w * z; } }
        static readonly string[] Gaits = { "walk", "trot", "canter", "gallop" };
        /// one frame: where it stands, which way it looks, how fast it goes, and how far a jump is (below 0: none)
        public void Tick(Vector3 at, float yaw, float speed, float dt, float jump = -1)
        {
            t += dt; float turn = dt > 0 ? Mathf.Clamp(Mathf.DeltaAngle(lastYaw * Mathf.Rad2Deg, yaw * Mathf.Rad2Deg) * Mathf.Deg2Rad / dt, -4, 4) : 0; lastYaw = yaw; if (first) turn = 0; bend = Mathf.Lerp(bend, turn, 1 - Mathf.Exp(-7 * dt)); if (joint != null) { if (mood == "die") bend = 0; Limbs(speed, jump, dt); goto shown; } bool go = mood != "die" && (speed > .15f || Mathf.Abs(bend) > .5f); if (mood == "die") { bend = 0; } else if (jump >= 0) Set("jump"); else if (go) { if (mood != "go") Set("go"); } else if (mood == "go" || mood == "jump") Set("idle"); Array.Clear(a, 0, a.Length);
            if (mood == "go")
            {
                // the two gaits on both sides of this speed, at the same point of the stride
                float v = Mathf.Max(speed, Mathf.Abs(bend) * .35f); ClipD lo = null, hi = null; foreach (var n in Gaits) { var c = Of(n); if (c == null) continue; if (c.sp <= v || lo == null) { if (lo == null || c.sp > lo.sp) lo = c; } if (c.sp > v && hi == null) hi = c; } if (hi == null) hi = lo; if (lo.sp > v) hi = lo; float u = hi == lo ? 0 : Mathf.Clamp01((v - lo.sp) / (hi.sp - lo.sp)); u = u * u * (3 - 2 * u); float len = Mathf.Lerp(lo.len, hi.len, u), sp = Mathf.Lerp(lo.sp, hi.sp, u), rate = 1 / len * (v < lo.sp ? Mathf.Lerp(.25f, 1, v / lo.sp) : v > hi.sp ? Mathf.Min(1.25f, v / hi.sp) : 1); ph = Mathf.Repeat(ph + rate * dt, 1); Read(lo, ph * lo.f, 1 - u, a); if (u > 0) Read(hi, ph * hi.f, u, a);
                if (v < lo.sp * .6f) { var id = Of("idle"); float k = 1 - v / (lo.sp * .6f); for (int i = 0; i < a.Length; i++) a[i] *= 1 - k; Read(id, 0, k, a); }
            }
            else { var c = Of(mood) ?? Of("idle"); Read(c, mood == "jump" ? Mathf.Clamp01(jump) * (c.f - 1) : t * c.f / c.len, 1, a); }
            mixT += dt; float m = mood == "jump" ? Mathf.Clamp01(mixT / .12f) : Mathf.Clamp01(mixT / .28f); if (first) { mixT = 9; m = 1; } else m = m * m * (3 - 2 * m); if (m < 1) for (int k = 0; k < a.Length; k += J) { float s = a[k + 3] * old[k + 3] + a[k + 4] * old[k + 4] + a[k + 5] * old[k + 5] + a[k + 6] * old[k + 6] < 0 ? -1 : 1; for (int q = 0; q < 7; q++) a[k + q] = a[k + q] * m + old[k + q] * (1 - m) * (q > 2 ? s : 1); }
            shown: Array.Copy(a, cur, a.Length); root.position = at; root.rotation = Quaternion.Euler(0, yaw * Mathf.Rad2Deg, 0) * Quaternion.Euler(pitch, 0, 0); root.localScale = Vector3.one * size; if (joint != null) { Whole(a); for (int i = 14; i < B; i += 4) Stand(i); }
            if (joint != null) for (int i = 0; i < B; i++) { b[i].localPosition = jp[i] - jq[i] * joint[i]; b[i].localRotation = jq[i]; }
            else for (int i = 0; i < B; i++) { int k = i * J; b[i].localPosition = new Vector3(a[k], a[k + 1], a[k + 2]); b[i].localRotation = new Quaternion(a[k + 3], a[k + 4], a[k + 5], a[k + 6]).normalized; }
            // the neck looks into a turn
            if (Mathf.Abs(bend) > .02f && me.d.clips.Length == 0 || Mathf.Abs(bend) > .02f) { var q = Quaternion.Euler(0, Mathf.Clamp(bend * 5, -16, 16), 0); for (int i = 2; i < 8; i++) { var p = new Vector3(0, .9f, .4f); b[i].localPosition = p + q * (b[i].localPosition - p); b[i].localRotation = q * b[i].localRotation; } } if (Mathf.Abs(nod) > .01f) { var q = Quaternion.Euler(nod * 57, 0, 0); int hi = me.d.n.EndsWith("oar") || me.d.n.EndsWith("piglet") ? 7 : 8; for (int i = 2; i < hi; i++) { var p = new Vector3(0, .9f, .4f); b[i].localPosition = p + q * (b[i].localPosition - p); b[i].localRotation = q * b[i].localRotation; } } if (loose) Hair(yaw, speed, dt); first = false;
        }
        // mane and tail lag behind: a weight at the tip of each piece of the mane, four in a row for the tail
        static readonly int[] Neck = { 2, 3, 4 }; static readonly Vector3[] Mid = { new Vector3(0, .95f, .42f), new Vector3(0, 1.18f, .56f), new Vector3(0, 1.34f, .66f) };
        void Hair(float yaw, float speed, float dt)
        {
            float h = Mathf.Min(dt, .034f); for (int i = 0; i < 3; i++) { var n = b[Neck[i]]; var c = n.TransformPoint(Mid[i]); if (first || (c - was[i]).magnitude > 2) { was[i] = c; lag[i] = lagV[i] = Vector3.zero; } if (dt > 0) { var v = Vector3.ClampMagnitude((c - was[i]) / dt, 16); was[i] = c; var to = -v * (i == 2 ? .0045f : .0095f) + Vector3.down * .01f; lagV[i] += ((to - lag[i]) * 160 - lagV[i] * 13) * h; lag[i] = Vector3.ClampMagnitude(lag[i] + lagV[i] * h, (i == 2 ? .07f : .17f) * size); } b[27 + i].localPosition = n.localPosition; b[27 + i].localRotation = n.localRotation; b[27 + i].position += lag[i]; }
            var d = me.d; var dock = b[9].TransformPoint(new Vector3(-d.root[0], d.root[1], d.root[2])); if (first || (dock - tail[0]).magnitude > 2) { tail[0] = dock; for (int i = 1; i < 4; i++) { tail[i] = tail[i - 1] + Vector3.down * (d.tt[i] - d.tt[i - 1]) * size; tailV[i] = Vector3.zero; } } var f = new Vector3(Mathf.Sin(yaw), 0, Mathf.Cos(yaw)); var move = dt > 0 ? (dock - tail[0]) / dt : Vector3.zero; tail[0] = dock; swish = Mathf.Sin(Time.time * 2.4f + ph) * Mathf.Clamp01(Mathf.Sin(Time.time * .45f) + .4f); var side = new Vector3(f.z, 0, -f.x);
            if (h > 0) for (int i = 1; i < 4; i++) { var o = tail[i]; tailV[i] = move + (tailV[i] - move) * Mathf.Exp(-3.0f * h); tailV[i].y = move.y + (tailV[i].y - move.y) * Mathf.Exp(-9f * h); tailV[i] += Vector3.down * (9.8f - Mathf.Min(6.4f, speed * .52f)) * h + side * swish * 7 * h * (i - .4f); var p = o + tailV[i] * h; var q = (p - tail[i - 1]).normalized; if (i == 1) { var want = (-f * .55f + Vector3.down).normalized; q = Vector3.Slerp(q, want, .25f).normalized; } { float top = i == 1 ? -.25f : i == 2 ? -.05f : .10f; if (q.y > top) { var flat = new Vector3(q.x, 0, q.z); if (flat.sqrMagnitude < 1e-4f) flat = -f; q = flat.normalized * Mathf.Sqrt(1 - top * top) + Vector3.up * top; } } p = tail[i - 1] + q * (d.tt[i] - d.tt[i - 1]) * size; float into = Vector3.Dot(p - dock, f); if (into > -.05f * size) p -= f * (into + .05f * size); tailV[i] = Vector3.ClampMagnitude((p - o) / h, 20); tail[i] = p; }
            for (int i = 0; i < 4; i++) { var dir = i == 0 ? tail[1] - tail[0] : i == 3 ? tail[3] - tail[2] : tail[i + 1] - tail[i - 1]; b[30 + i].position = tail[i]; b[30 + i].rotation = Quaternion.LookRotation(Vector3.Cross(side, -dir.normalized).sqrMagnitude > .01f ? Vector3.Cross(side, -dir.normalized) : f, -dir.normalized); }
        }
        // TWO: where a second one sits, behind the saddle. How high the back is there and how wide is read off the body once
        class Croup_ { public float y, half; } static readonly Dictionary<Body, Croup_> croups = new Dictionary<Body, Croup_>(); Croup_ croup;
        Croup_ Back { get { if (croup != null) return croup; if (croups.TryGetValue(me, out croup)) return croup; croup = new Croup_(); const float z = -TwoRules.Behind; if (me.d.back != null && me.d.back.Length > 2) { var P = me.mesh.vertices; for (int i = 0; i < P.Length; i++) if (me.part[i] < 2 && Mathf.Abs(P[i].z - z) < .04f && Mathf.Abs(P[i].x) < .06f) croup.y = Mathf.Max(croup.y, P[i].y); for (int i = 0; i < P.Length; i++) if (me.part[i] < 2 && Mathf.Abs(P[i].z - z) < .04f && Mathf.Abs(P[i].y - croup.y + .2f) < .08f) croup.half = Mathf.Max(croup.half, Mathf.Abs(P[i].x)); } croups[me] = croup; return croup; } }
        /// room for two? (TwoRules.Room)
        public bool Two { get { var c = Back; return c.y > 0 && TwoRules.Room(TwoRules.Behind * size, c.half * size); } }
        /// the place of the one behind, on the moving horse
        public Vector3 Croup { get { return b[0].TransformPoint(new Vector3(0, Back.y, -TwoRules.Behind)); } }
        public Vector3 Saddle { get { var p = me.d.back; var q = new Vector3(0, p[1] + .028f, -.005f); return Vector3.Lerp(b[0].TransformPoint(q), b[1].TransformPoint(q), .56f); } } public float Tilt { get { var f = b[1].forward; return Mathf.Asin(Mathf.Clamp(-f.y, -1, 1)); } }
        public void Show(bool on) { if (root.gameObject.activeSelf != on) { root.gameObject.SetActive(on); first = true; } } public void Destroy() { if (coat) UnityEngine.Object.Destroy(coat); if (dyed) UnityEngine.Object.Destroy(dyed); if (root) UnityEngine.Object.Destroy(root.gameObject); }
    }
}
