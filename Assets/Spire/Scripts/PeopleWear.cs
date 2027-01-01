// The outfits of the people. An outfit is a skin of its own over the bones of a Figure: it takes every slider, the skin under it is left out, and what hangs free (cape, coat, skirt)
// is cloth that lives in the world: it has weight, the wind gets into it, legs and body push it away. The files lie in Resources/SpireWear and come from the web viewer.
using System;
using System.Collections.Generic;
using Unity.Burst;
using Unity.Collections;
using Unity.Jobs;
using UnityEngine;
using UnityEngine.Rendering;

namespace SpireTest
{
    // one outfit for one of the two bodies, as it lies in its file
    public class WearData
    {
        public class Part { public string name; public int from, n; } public class Morph { public string id; public float s; public int[] at; public Vector3[] v; }
        public string id, paint; public int n, nw; public float arm; public Part[] parts; public Morph[] morphs; public int[] weld, tri, rep; public Vector3[] P, N, low; public Vector4[] uv; public BoneWeight[] W; public bool[] hid; public int[] skin;
        // the cloth: a coarse net of points, what holds it, and which corners follow it
        public class Net { public int n; public int[] nv, vi, la, lb; public byte[] nw, pin, kind, lt, vw; public ushort[] vn; } public Net net; public int[] still, free, corner, own, group; public int groups;   // free: triangles that hang, over the corners listed in corner
        static readonly Dictionary<string, WearData> all = new Dictionary<string, WearData>(); static readonly Dictionary<string, Texture2D> paints = new Dictionary<string, Texture2D>(); static readonly List<string> order = new List<string>();
        public static void Forget() { early.Clear(); all.Clear(); paints.Clear(); order.Clear(); groups_ = null; Mix.Forget(); }
        public static bool Has(string id) { if (string.IsNullOrEmpty(id)) return false; List(); return groups_.ContainsKey(id); } // told from the list alone: nothing is unpacked for it
        public static WearData Get(string id, bool fem)
        {
            string k = id + (fem ? "_f" : "_m"); WearData d; if (all.TryGetValue(k, out d)) return d; int cut = id.IndexOf('^'); if (cut >= 0) return Parts.Get(id, cut, fem); /* without some of its parts: Costume.cs */ if (Mix.Is(id)) return Mix.Get(id, fem); Early e; if (early.TryGetValue(k, out e)) { early.Remove(k); if (e.work != null) { try { d = e.work.Result; } catch (Exception x) { Debug.LogException(x); d = null; } return Keep(k, d); } } var b = Lie(id, fem); if (b == null) { all[k] = null; return null; }
            return Keep(k, Dyes.Seat(new WearData(id, b, People.Body(fem)), People.Body(fem)));
        }
        /// pieces of several sets (Mix.cs): the sets, which place of the dyes each has, and of which of them every corner is. null: one set
        public WearData[] from; public int[] slot; public byte[] src; public Mix.Share share; public WearData(string id) { this.id = id; }
        /// the triangles of one of these sets. T: triangles over corners, or over what corner_ lists
        public int[] Only(int[] T, int s, int[] corner_ = null) { var o = new List<int>(T.Length); for (int i = 0; i < T.Length; i += 3) { int v = corner_ == null ? T[i] : corner_[T[i]]; if (src[v] == s) { o.Add(T[i]); o.Add(T[i + 1]); o.Add(T[i + 2]); } } return o.ToArray(); }
        public WearData Copy() { return (WearData)MemberwiseClone(); }
        static WearData Keep(string k, WearData d) { all[k] = d; if (d == null) return null; order.Add(k); if (order.Count > 24) { all.Remove(order[0]); order.RemoveAt(0); } return d; }
        // ahead of time: the file is fetched, unpacked on another core, and its picture brought in, while the game goes on. True: ready to be worn (or there is no such thing). Ask again in the next picture
        class Early { public ResourceRequest file, pic; public System.Threading.Tasks.Task<WearData> work; public bool again; /* Juno: asked for its file a second time */ } static readonly Dictionary<string, Early> early = new Dictionary<string, Early>();
        public static bool Warm(string id, bool fem)
        {
            if (string.IsNullOrEmpty(id)) return true; int cut = id.IndexOf('^'); if (cut >= 0) id = id.Substring(0, cut); if (Mix.Is(id)) return Mix.Warm(id, fem); string k = id + (fem ? "_f" : "_m"); Early e; early.TryGetValue(k, out e); WearData d; if (e == null) { if (all.TryGetValue(k, out d)) return true; List(); string g; if (!groups_.TryGetValue(id, out g)) return true; early[k] = new Early { file = Resources.LoadAsync<TextAsset>("SpireWear/pack_" + g + (fem ? "_f" : "_m")) }; return false; }
            if (e.work == null) { if (!e.file.isDone) return false; var a = e.file.asset as TextAsset; if (!a && !e.again) { e.again = true; e.file = Resources.LoadAsync<TextAsset>("SpireWear/pack_" + groups_[id] + (fem ? "_f" : "_m")); return false; } /* Juno, run 8: another outfit out of the same file has just put the file away. It was then read again AT ONCE, 8 MB on the main thread in the middle of a picture; now it is asked for beside the game once more, and only if that fails too is it read at once as before */ if (!a) a = Resources.Load<TextAsset>("SpireWear/pack_" + groups_[id] + (fem ? "_f" : "_m")); /* another one out of the same file has just put it away */ if (!a) { early.Remove(k); return true; } var b = Cut(a, id); if (b == null) { early.Remove(k); return true; } var body = People.Body(fem); e.work = System.Threading.Tasks.Task.Run(() => { var q = Dyes.Seat(new WearData(id, b, body), body); q.Soft(body); return q; }); return false; }
            if (!e.work.IsCompleted) return false; if (e.work.IsFaulted) { early.Remove(k); return true; } d = e.work.Result; if (e.pic == null && !string.IsNullOrEmpty(d.paint)) { Texture2D t; if (!paints.TryGetValue(d.paint, out t) || !t) { e.pic = Resources.LoadAsync<Texture2D>("SpireWear/" + d.paint); return false; } } if (e.pic != null) { if (!e.pic.isDone) return false; paints[d.paint] = e.pic.asset as Texture2D; }
            early.Remove(k); Keep(k, d); return true;
        }
        // the outfits of one group and one body lie together in one file; list.txt says in which group an outfit is
        static Dictionary<string, string> groups_;
        static byte[] Lie(string id, bool fem)
        {
            List(); string g; if (!groups_.TryGetValue(id, out g)) return null; var a = Resources.Load<TextAsset>("SpireWear/pack_" + g + (fem ? "_f" : "_m")); return a ? Cut(a, id) : null;
        }
        static void List() { if (groups_ == null) { groups_ = new Dictionary<string, string>(); var t = Resources.Load<TextAsset>("SpireWear/list"); if (t) foreach (var l in t.text.Split('\n')) { var q = l.Trim().Split(' '); if (q.Length == 2) groups_[q[0]] = q[1]; } } }
        // one outfit out of the file of its group, without copying the whole file
        static byte[] Cut(TextAsset a, string id)
        {
            var d = a.GetData<byte>(); byte[] got = null; Func<int, int> num = p => d[p] | d[p + 1] << 8 | d[p + 2] << 16 | d[p + 3] << 24; int o = 4; for (int n = num(0); n > 0 && got == null; n--) { int l = d[o++]; bool same = l == id.Length; for (int i = 0; i < l; i++) if (same && d[o + i] != (byte)id[i]) same = false; o += l; int at = num(o), len = num(o + 4); o += 8; if (!same) continue; got = new byte[len]; NativeArray<byte>.Copy(d, at, got, 0, len); } Resources.UnloadAsset(a); return got;
        }
        public Texture2D Paint { get { Texture2D t; if (string.IsNullOrEmpty(paint)) return null; if (!paints.TryGetValue(paint, out t) || !t) { t = Resources.Load<Texture2D>("SpireWear/" + paint); paints[paint] = t; } return t; } }

        // a hood that was made in one with the robe counts as its helmet: then the hair goes beneath it, and it comes off like every other
        void Hood(BodyData body)
        {
            float y = body.J[body.Bone("Head")].y; var up = new int[nw]; for (int i = 0; i < nw; i++) up[i] = i; Func<int, int> of = v => { while (up[v] != v) v = up[v] = up[up[v]]; return v; }; foreach (var p in parts) if (p.name == "base") for (int i = p.from; i < p.from + p.n; i += 3) { int a = of(weld[tri[i]]); up[of(weld[tri[i + 1]])] = a; up[of(weld[tri[i + 2]])] = a; }
            var lo = new float[nw]; var hi = new float[nw]; var count = new int[nw]; for (int i = 0; i < nw; i++) { lo[i] = 9; hi[i] = -9; } for (int i = 0; i < nw; i++) { int a = of(i); lo[a] = Mathf.Min(lo[a], P[i].y - y); hi[a] = Mathf.Max(hi[a], P[i].y - y); } foreach (var p in parts) if (p.name == "base") for (int i = p.from; i < p.from + p.n; i += 3) count[of(weld[tri[i]])]++;
            var body_ = new List<int>(tri.Length); var hood = new List<int>(); var L = new List<Part>(); foreach (var p in parts) { if (p.name == "helmet") continue; int from = body_.Count; for (int i = p.from; i < p.from + p.n; i += 3) { int a = of(weld[tri[i]]); var to = p.name == "base" && count[a] > 1500 && lo[a] > -.13f && hi[a] > .20f ? hood : body_; to.Add(tri[i]); to.Add(tri[i + 1]); to.Add(tri[i + 2]); } L.Add(new Part { name = p.name, from = from, n = body_.Count - from }); }
            if (hood.Count == 0) return; Hooded = true; foreach (var p in parts) if (p.name == "helmet") for (int i = p.from; i < p.from + p.n; i++) hood.Add(tri[i]); L.Add(new Part { name = "helmet", from = body_.Count, n = hood.Count }); body_.AddRange(hood); tri = body_.ToArray(); parts = L.ToArray();
        }
        // fine clothes: every corner learns how far it lies from the nearest open border of its cloth, and the shader draws hem and seam there (IsFine in SpireWear.shader). 2 + ten times the way in metres, up to 8 cm; clothes without it keep 0
        static bool Fine(string id) { return id == "swarlock" || id.StartsWith("warlock", StringComparison.Ordinal); }
        // the undershirt of this outfit is one piece with its sleeve and ends on the chest, under the shirt. What shows of that end is no hem
        void Covered(float[] way)
        {
            var up = new int[nw]; var wide = new float[nw]; for (int i = 0; i < nw; i++) up[i] = i; Func<int, int> top = i => { while (up[i] != i) i = up[i] = up[up[i]]; return i; }; for (int i = 0; i < tri.Length; i += 3) for (int k = 1; k < 3; k++) up[top(weld[tri[i]])] = top(weld[tri[i + k]]);
            for (int i = 0; i < nw; i++) { int t = top(i); wide[t] = Mathf.Max(wide[t], Mathf.Abs(P[i].x)); } for (int i = 0; i < nw; i++) if (way[i] == 0 && wide[top(i)] > .5f && Mathf.Abs(P[i].x) < .18f && P[i].z > 0 && P[i].y > 1.35f && P[i].y < 1.57f) way[i] = .08f;
        }
        void Hem()
        {
            int m = 0; var first = new int[nw]; var next = new int[tri.Length + 1]; var far = new int[tri.Length + 1]; var times = new int[tri.Length + 1]; for (int i = 0; i < tri.Length; i += 3) for (int k = 0; k < 3; k++) { int a = weld[tri[i + k]], b = weld[tri[i + (k + 1) % 3]]; if (a > b) { int q = a; a = b; b = q; } int e = first[a]; while (e != 0 && far[e] != b) e = next[e]; if (e == 0) { e = ++m; far[e] = b; next[e] = first[a]; first[a] = e; } times[e]++; }
            var way = new float[nw]; for (int i = 0; i < nw; i++) way[i] = .08f; for (int a = 0; a < nw; a++) for (int e = first[a]; e != 0; e = next[e]) if (times[e] == 1) way[a] = way[far[e]] = 0; if (id == "warlock5") Covered(way);
            for (int r = 0; r < 8; r++)
            {
                bool more = false; for (int i = 0; i < tri.Length; i += 3) for (int k = 0; k < 3; k++) { int a = weld[tri[i + k]], b = weld[tri[i + (k + 1) % 3]], c = weld[tri[i + (k + 2) % 3]]; if (way[c] <= 0 || way[a] >= .08f && way[b] >= .08f) continue; Vector3 D = P[b] - P[a], d = P[c] - P[a]; float t = Mathf.Clamp01(Vector3.Dot(d, D) / Mathf.Max(1e-12f, D.sqrMagnitude)), w = (d - D * t).magnitude + way[a] * (1 - t) + way[b] * t; if (w < way[c]) { way[c] = w; more = true; } }
                if (!more) break;
            }
            for (int i = 0; i < n; i++) uv[i].w = 2 + way[weld[i]] * 10;
        }
        public bool Hooded;
        WearData(string id, byte[] file, BodyData body)
        {
            this.id = id; var u = new Unpack(file); n = u.I(); nw = u.I(); int nt = u.I(), np = u.I(), nm = u.I(); bool cloth = u.I() != 0; int nb = u.I(); arm = u.F(); paint = u.S(); parts = new Part[np]; for (int i = 0; i < np; i++) parts[i] = new Part { name = u.S(), from = u.I(), n = u.I() };
            weld = u.Deltas(n, false); int[] x = u.Deltas(nw, true), y = u.Deltas(nw, true), z = u.Deltas(nw, true); P = new Vector3[nw]; for (int i = 0; i < nw; i++) P[i] = new Vector3(x[i], y[i], z[i]) / 4000f;
            x = u.Deltas(n, true); y = u.Deltas(n, true); z = u.Deltas(n, true); N = new Vector3[n]; for (int i = 0; i < n; i++) N[i] = Facing.Unit(new Vector3(x[i], y[i], z[i])); x = u.Deltas(n, false); y = u.Deltas(n, false); var mat = u.Bytes(n); uv = new Vector4[n]; for (int i = 0; i < n; i++) uv[i] = new Vector4(x[i] / 65535f, 1 - y[i] / 65535f, mat[i], 0);
            tri = new int[nt]; for (int c = 0; c < 3; c++) { var s = u.Deltas(nt / 3, false); for (int i = 0; i < s.Length; i++) tri[i * 3 + c] = s[i]; } W = u.Weights(n);
            var bits = u.Bytes((nb + 7) / 8); hid = new bool[nb]; for (int i = 0; i < nb; i++) hid[i] = (bits[i >> 3] >> (i & 7) & 1) != 0; morphs = new Morph[nm]; for (int m = 0; m < nm; m++) { var q = morphs[m] = new Morph { id = u.S(), s = u.F() }; int c = u.I(); q.at = u.Deltas(c, false); x = u.Deltas(c, true); y = u.Deltas(c, true); z = u.Deltas(c, true); q.v = new Vector3[c]; for (int i = 0; i < c; i++) q.v[i] = new Vector3(x[i], y[i], z[i]) * q.s; }
            if (body.female) morphs = PeopleChest.With(morphs, P);
            low = new Vector3[nw]; Normals(P, low); rep = new int[nw]; for (int i = n - 1; i >= 0; i--) rep[weld[i]] = i;
            var on = new List<int>(body.tris.Length); for (int i = 0; i < body.tris.Length; i += 3) { int a = body.tris[i], b = body.tris[i + 1], c = body.tris[i + 2]; if (hid[a] && hid[b] && hid[c]) continue; on.Add(a); on.Add(b); on.Add(c); } skin = on.ToArray();
            Hood(body); if (Fine(id)) Hem();
            // which parts are worn: helmets stay off, so that the hair can be seen
            var worn = new List<int>(tri.Length); foreach (var p in parts) if (p.name != "helmet") for (int i = p.from; i < p.from + p.n; i++) worn.Add(tri[i]); if (!cloth) { still = worn.ToArray(); return; }
            var c0 = net = new Net { n = u.I() }; int nl = u.I(), nf = u.I(); c0.nv = u.Deltas(c0.n * 4, false); c0.nw = u.Bytes(c0.n * 4); c0.pin = u.Bytes(c0.n); c0.kind = u.Bytes(c0.n); var lk = u.Bytes(nl * 3); c0.la = new int[nl]; c0.lb = new int[nl]; c0.lt = new byte[nl]; for (int i = 0; i < nl; i++) { c0.la[i] = lk[i * 3]; c0.lb[i] = lk[i * 3 + 1]; c0.lt[i] = lk[i * 3 + 2]; } c0.vi = u.Deltas(nf, false); c0.vn = Array.ConvertAll(u.Bytes(nf * 4), v => (ushort)v); c0.vw = u.Bytes(nf * 4);
            var f = new int[n]; for (int i = 0; i < n; i++) f[i] = -1; for (int i = 0; i < nf; i++) { f[c0.vi[i]] = i; if (c0.vw[i * 4] + c0.vw[i * 4 + 1] + c0.vw[i * 4 + 2] + c0.vw[i * 4 + 3] > 70) uv[c0.vi[i]].z += c0.kind[c0.vn[i * 4]] != 0 ? 24 : 8; }
            var A = new List<int>(); var B = new List<int>(); var C = new List<int>(); var at = new Dictionary<int, int>(); for (int i = 0; i < worn.Count; i += 3) { if (f[worn[i]] < 0 && f[worn[i + 1]] < 0 && f[worn[i + 2]] < 0) { A.Add(worn[i]); A.Add(worn[i + 1]); A.Add(worn[i + 2]); continue; } for (int k = 0; k < 3; k++) { int v = worn[i + k], w; if (!at.TryGetValue(v, out w)) { at[v] = w = C.Count; C.Add(v); } B.Add(w); } }
            still = A.ToArray(); free = B.ToArray(); corner = C.ToArray(); own = new int[corner.Length]; group = new int[corner.Length]; var g = new Dictionary<int, int>(); for (int i = 0; i < corner.Length; i++) { own[i] = f[corner[i]]; int w = weld[corner[i]], q; if (!g.TryGetValue(w, out q)) g[w] = q = g.Count; group[i] = q; } groups = g.Count; if (free.Length == 0) net = null;
        }
        // cloth gives way with the body, leather a little less, metal not at all
        BoneWeight[] softW; public BoneWeight[] Soft(BodyData b)
        {
            if (softW != null) return softW; var g = new float[nw]; for (int i = 0; i < nw; i++) g[i] = 1; for (int i = 0; i < n; i++) { int m = (int)uv[i].z & 7; g[weld[i]] = Mathf.Min(g[weld[i]], m == 0 ? 1 : m == 1 ? .8f : 0); } var a = new float[n]; for (int i = 0; i < n; i++) a[i] = g[weld[i]]; return softW = FigureSoft.Weights(b, n, i => P[weld[i]], W, a);
        }
        // where every point lies on a body with these sliders
        public void Place(PersonLook l, Vector3[] at) { Array.Copy(P, at, nw); foreach (var q in morphs) { float k = People.Morph(l, q.id); if (k == 0) continue; var v = q.v; var a = q.at; for (int i = 0; i < a.Length; i++) { int j = a[i]; at[j].x += v[i].x * k; at[j].y += v[i].y * k; at[j].z += v[i].z * k; } } }
        // which way the cloth faces at every place
        public void Normals(Vector3[] p, Vector3[] o)
        {
            Array.Clear(o, 0, nw); for (int i = 0; i < tri.Length; i += 3) { int a = weld[tri[i]], b = weld[tri[i + 1]], c = weld[tri[i + 2]]; Vector3 A = p[a], B = p[b], C = p[c]; float ux = B.x - A.x, uy = B.y - A.y, uz = B.z - A.z, vx = C.x - A.x, vy = C.y - A.y, vz = C.z - A.z, x = uy * vz - uz * vy, y = uz * vx - ux * vz, z = ux * vy - uy * vx; o[a].x += x; o[a].y += y; o[a].z += z; o[b].x += x; o[b].y += y; o[b].z += z; o[c].x += x; o[c].y += y; o[c].z += z; } for (int i = 0; i < nw; i++) o[i] = Facing.Unit(o[i]); /* KIT-POOL: nw, o may be longer */
        }
    }

    // a limb that cloth cannot go through: where its upper end was and is, which way it runs now
    public struct Limb { public Vector3 a0, a1, d; public float l2, r0, r1; public int leg; }
    public struct WearTie { public int a, b, type; public float l; }

    // one picture of cloth: the net moves in small steps, then the fine cloth is laid over it
    [BurstCompile(FloatMode = FloatMode.Fast, DisableSafetyChecks = true)]
    public struct Draping : IJob
    {
        public int n, steps; public float h, was, clock, wind, z, calm, speed, top, floor; public bool back; public Vector3 bo, bu, bn, bs; public Matrix4x4 world, home;
        [ReadOnly] public NativeArray<Vector3> T, rest; public NativeArray<Vector3> X, P, T0; [ReadOnly] public NativeArray<byte> pin, kind, vw; [ReadOnly] public NativeArray<ushort> vn; [ReadOnly] public NativeArray<WearTie> L; [ReadOnly] public NativeArray<Limb> C; [ReadOnly] public NativeArray<float> lim, lim2, behind;
        // the fine cloth
        [ReadOnly] public NativeArray<Vector3> cp, cn, bx, by, bz, bt; [ReadOnly] public NativeArray<int> own, tri, group, ji; [ReadOnly] public NativeArray<float> jw; public NativeArray<Vector3> A, N0, N1, op, on;
        static float Sq(float x) { return (float)Math.Sqrt(x); } static float Sin(float x) { return (float)Math.Sin(x); } static float Dot(Vector3 a, Vector3 b) { return a.x * b.x + a.y * b.y + a.z * b.z; } static float Cl(float x) { return x < 0 ? 0 : x > 1 ? 1 : x; } static float Abs(float x) { return x < 0 ? -x : x; }
        static Vector3 V(float x, float y, float z) { return new Vector3(x, y, z); } static Vector3 Unit(Vector3 v) { float m = Sq(Dot(v, v)); return m > 1e-12f ? V(v.x / m, v.y / m, v.z / m) : v; }
        static Vector3 On(Matrix4x4 m, Vector3 p) { return V(m.m00 * p.x + m.m01 * p.y + m.m02 * p.z + m.m03, m.m10 * p.x + m.m11 * p.y + m.m12 * p.z + m.m13, m.m20 * p.x + m.m21 * p.y + m.m22 * p.z + m.m23); }
        public void Execute() { for (int s = 1; s <= steps; s++) Step(s / (float)steps); if (steps > 0) for (int i = 0; i < n; i++) T0[i] = T[i]; Lay(); }
        void Step(float u)
        {
            float t = clock += h, gu = .55f + (.45f * Sin(t * .83f) + .35f * Sin(t * 1.9f + 1.3f) + .25f * Sin(t * 3.7f + .4f)) * calm, wx = wind * 7.5f * (gu > .12f ? gu : .12f), wa = .6f + .3f * Sin(t * .27f); var wd = V((float)Math.Cos(wa), .06f, Sin(wa)); int nc = C.Length;
            for (int i = 0; i < n; i++)
            {
                float pi = pin[i] / 255f; bool cape = kind[i] != 0; var t3 = T0[i] + (T[i] - T0[i]) * u; if (pi > .995f) { P[i] = X[i]; X[i] = t3; continue; } Vector3 x = X[i], p = P[i]; var R = rest[i];
                float fr = 1 - pi / .8f, ph = x.x * 2.3f + x.y * 1.7f + x.z * 2.9f, dn = top - x.y, fold = cape ? Sin(t * 3.4f - dn * 5.2f / z + R.x * 5.5f) * (.35f + dn / z) * .9f + .45f * Sin(t * 1.7f + R.x * 11 - dn * 3 / z) : 0, rip = .5f * Sin(t * 6.1f + ph * 2) + .32f * Sin(t * 10.3f - ph * 3.1f) + fold, dr = (cape ? 1.55f : .85f) * (.35f + .65f * fr), hold = 1 - fr; hold = hold > 0 ? (float)Math.Pow(hold, 1.6f) : 0; float k = (cape ? 16 : 70) * hold + (cape ? .9f : 11);
                for (int q = 0; q < 3; q++)
                {
                    float xx = q == 0 ? x.x : q == 1 ? x.y : x.z, pp = q == 0 ? p.x : q == 1 ? p.y : p.z, tt = q == 0 ? t3.x : q == 1 ? t3.y : t3.z, w = q == 0 ? wd.x : q == 1 ? wd.y : wd.z, v = (xx - pp) / was, va = w * wx * (1 + .55f * rip) - v, a = q == 1 ? -9.8f * (cape ? 1 : 1.05f) : 0; a += dr * va / (1 + Abs(va) / (cape ? 3.2f : 6.5f)) * (q == 1 ? .7f : 1);
                    if (cape && q == 1) { float o = xx - (top - .12f * z); a -= v * (2.2f + speed * .45f) + (o > 0 ? o : 0) * 95 * fr; } a += k * (tt - xx) - (cape ? .25f : 1.3f) * v; if (q == 1) a += cape ? 9.8f * .16f : 9.8f * .82f; v += a * h; if (q == 1 && v > 2.5f) v = 2.5f + (v - 2.5f) * .4f;
                    pp = xx; xx += v * h; if (q == 0) { p.x = pp; x.x = xx; } else if (q == 1) { p.y = pp; x.y = xx; } else { p.z = pp; x.z = xx; }
                }
                X[i] = x; P[i] = p;
            }
            was = h; for (int it = 0; it < 5; it++)
            {
                for (int l = 0; l < L.Length; l++) { var e = L[l]; Vector3 a = X[e.a], b = X[e.b], d = b - a; float m = Sq(Dot(d, d)), f = 0; if (m < 1e-6f) m = 1e-6f; if (e.type == 2) { if (m < e.l * .84f) f = (m - e.l * .84f) / m * .5f; } else f = (m - e.l) / m * (m > e.l ? e.type != 0 ? .5f : 1 : e.type != 0 ? .22f : .45f); if (f == 0) continue; int pa = pin[e.a] > 253 ? 0 : 1, pb = pin[e.b] > 253 ? 0 : 1, sm = pa + pb; if (sm == 0) continue; X[e.a] = a + d * (f * pa / sm); X[e.b] = b - d * (f * pb / sm); }
                for (int c = 0; c < nc; c++)
                {
                    var q = C[c]; var a = q.a0 + (q.a1 - q.a0) * u; for (int i = 0; i < n; i++) { float li = lim[c * n + i]; if (pin[i] > 253 || li <= 0) continue; var x = X[i]; var y = x - a; float t2 = Cl(Dot(y, q.d) / q.l2); var nn = y - q.d * t2; float l = Sq(Dot(nn, nn)), r = (q.r0 + (q.r1 - q.r0) * t2 + .012f) * li * z; if (l < 1e-6f) l = 1e-6f; if (l >= r) continue; nn = nn * ((r - l) / l); x = x + nn; X[i] = x; var p = P[i]; p = p + nn * .6f; p.x += (x.x - p.x) * .12f; p.z += (x.z - p.z) * .12f; P[i] = p; }
                }
                // behind the back is where a cape belongs, however suddenly one stops
                if (back) for (int i = 0; i < n; i++) { if (kind[i] == 0 || pin[i] > 253) continue; var x = X[i] - bo; float up = Dot(x, bu), d = Dot(x, bn), s2 = Abs(Dot(x, bs)), need = up > .30f ? .165f : up > 0 ? .205f - .13f * up : .205f + up * .38f; need = (need < behind[i] ? need : behind[i]) * z * Cl((.34f * z - s2) / (.10f * z)); if (d < need) { var m = bn * (need - d); X[i] = X[i] + m; P[i] = P[i] + m * .9f; } }
                for (int i = 0; i < n; i++) if (X[i].y < floor) { var x = X[i]; x.y = floor; X[i] = x; }
            }
        }
        void Lay()
        {
            int m = cp.Length, nc = C.Length; for (int i = 0; i < groups_; i++) { N0[i] = V(0, 0, 0); N1[i] = V(0, 0, 0); }
            for (int i = 0; i < m; i++)
            {
                Vector3 p = cp[i], q = cn[i], o = V(0, 0, 0), k = V(0, 0, 0); for (int c = 0; c < 4; c++) { float w = jw[i * 4 + c]; if (w <= 0) continue; int b = ji[i * 4 + c]; Vector3 X_ = bx[b], Y = by[b], Z = bz[b]; o += (X_ * p.x + Y * p.y + Z * p.z + bt[b]) * w; k += (X_ * q.x + Y * q.y + Z * q.z) * w; } A[i] = o; on[i] = k; int f = own[i]; if (f < 0) { op[i] = o; continue; }
                var d = V(0, 0, 0); for (int c = 0; c < 4; c++) { float w = vw[f * 4 + c] / 255f; if (w <= 0) continue; int j = vn[f * 4 + c]; d += (X[j] - T[j]) * w; } var g = On(world, o) + d;
                for (int c = 0; c < nc; c++) { var e = C[c]; if (e.leg == 0) continue; var y = g - e.a1; float t2 = Cl(Dot(y, e.d) / e.l2); var nn = y - e.d * t2; float l = Sq(Dot(nn, nn)), r = (e.r0 + (e.r1 - e.r0) * t2 + .010f) * lim2[c * m + i] * z; if (l < 1e-6f) l = 1e-6f; if (l < r) g = g + nn * ((r - l) / l); } op[i] = On(home, g);
            }
            for (int i = 0; i < tri.Length; i += 3) { int a = tri[i], b = tri[i + 1], c = tri[i + 2]; Add(N0, A[a], A[b], A[c], group[a], group[b], group[c]); Add(N1, op[a], op[b], op[c], group[a], group[b], group[c]); }
            for (int i = 0; i < groups_; i++) { N0[i] = Unit(N0[i]); N1[i] = Unit(N1[i]); } for (int i = 0; i < m; i++) { int g = group[i]; on[i] = Unit(on[i] + N1[g] - N0[g]); }
        }
        public int groups_;
        static void Add(NativeArray<Vector3> o, Vector3 A, Vector3 B, Vector3 C, int a, int b, int c) { Vector3 u = B - A, v = C - A, q = V(u.y * v.z - u.z * v.y, u.z * v.x - u.x * v.z, u.x * v.y - u.y * v.x); o[a] = o[a] + q; o[b] = o[b] + q; o[c] = o[c] + q; }
    }

    // an outfit on one person
    public class FigureWear
    {
        public readonly WearData d; readonly Figure f; readonly GameObject g, gc; readonly Mesh mesh, cloth; public readonly SkinnedMeshRenderer skin; public readonly MeshRenderer hang; readonly Material mat; /// of several sets: one for each. null: only the one
        public readonly Material[] mats; public Vector3[] at; FigureCloth folds; /* PeopleCloth.cs */ Vector3[] now, P, N; Vector4[] T; /* KIT-POOL: these five may be longer than the outfit (Hand.cs): go by d.n and d.nw */ public Mesh Cloth { get { Finish(); return cloth; } }
        static readonly string[,] Limbs = { { "LeftUpperLeg", "RightUpperLeg" }, { "Hips", "UpperChest" }, { "UpperChest", "Neck" }, { "LeftUpperLeg", "LeftLowerLeg" }, { "RightUpperLeg", "RightLowerLeg" }, { "LeftLowerLeg", "LeftFoot" }, { "RightLowerLeg", "RightFoot" }, { "LeftUpperArm", "LeftLowerArm" }, { "RightUpperArm", "RightLowerArm" } };
        static readonly float[,] Thick = { { .145f, .145f }, { .150f, .150f }, { .115f, .10f }, { .116f, .084f }, { .116f, .084f }, { .072f, .05f }, { .072f, .05f }, { .050f, .045f }, { .050f, .045f } }; const int NL = 9;
        // the cloth of this one: everything that changes
        NativeArray<Vector3> X, Q, T0, Tn, R, cp, cn, A, N0, N1, op, on, bx, by, bz, bt; NativeArray<byte> pin, kind, vw; NativeArray<ushort> vn; NativeArray<WearTie> L; NativeArray<Limb> C; NativeArray<float> lim, lim2, behind, jw; NativeArray<int> own, tri, group, ji; bool fresh = true, limbs; float was = 1 / 120f, clock, speed; readonly int[] ba = new int[NL], be = new int[NL]; int hips, upper;
        const Allocator Al = Allocator.Persistent;

        public FigureWear(Figure f, WearData d)
        {
            this.f = f; this.d = d; int n = d.n; P = Hand.Take<Vector3>(n); N = Hand.Take<Vector3>(n); T = Hand.Take<Vector4>(n); at = Hand.Take<Vector3>(d.nw); now = Hand.Take<Vector3>(d.nw); /* KIT-POOL */ for (int i = 0; i < n; i++) P[i] = d.P[d.weld[i]]; mat = new Material(Mats.Get("SpireWear")) { name = d.id }; var t = d.Paint; mat.SetFloat("_Pic", t ? 1 : 0); if (t) mat.SetTexture("_MainTex", t);
            if (d.from != null) { mats = new Material[d.from.Length]; for (int i = 0; i < mats.Length; i++) { var q = mats[i] = i == 0 ? mat : new Material(Mats.Get("SpireWear")) { name = d.from[i].id }; if (i == 0) continue; var p = d.from[i].Paint; q.SetFloat("_Pic", p ? 1 : 0); if (p) q.SetTexture("_MainTex", p); } }
            mesh = new Mesh { name = "Outfit " + d.id }; mesh.MarkDynamic(); mesh.SetVertices(P, 0, n); mesh.SetNormals(d.N); mesh.SetUVs(0, d.uv); mesh.boneWeights = d.Soft(f.body); Draw(mesh, d, d.still); g = new GameObject("Outfit " + d.id); g.transform.SetParent(f.root, false); skin = g.AddComponent<SkinnedMeshRenderer>(); if (mats != null) skin.sharedMaterials = mats; else skin.sharedMaterial = mat; if (d.net == null) return;
            int m = d.corner.Length; cloth = new Mesh { name = "Cloth " + d.id }; cloth.MarkDynamic(); var cv = Hand.Take<Vector3>(m); var cu = Hand.Take<Vector4>(m); /* KIT-POOL */ for (int i = 0; i < m; i++) { cv[i] = P[d.corner[i]]; cu[i] = d.uv[d.corner[i]]; } cloth.SetVertices(cv, 0, m); cloth.SetNormals(cv, 0, m); cloth.SetUVs(0, cu, 0, m); Hand.Back(ref cv); Hand.Back(ref cu); /* KIT-POOL */ Draw(cloth, d, d.free, d.corner); cloth.bounds = new Bounds(new Vector3(0, 1, 0), new Vector3(4, 4, 4)); gc = new GameObject("Cloth " + d.id); gc.transform.SetParent(f.root, false); gc.AddComponent<MeshFilter>().sharedMesh = cloth; hang = gc.AddComponent<MeshRenderer>(); if (mats != null) hang.sharedMaterials = mats; else hang.sharedMaterial = mat;
            var c = d.net; X = new NativeArray<Vector3>(c.n, Al); Q = new NativeArray<Vector3>(c.n, Al); T0 = new NativeArray<Vector3>(c.n, Al); Tn = new NativeArray<Vector3>(c.n, Al); R = new NativeArray<Vector3>(c.n, Al); pin = new NativeArray<byte>(c.pin, Al); kind = new NativeArray<byte>(c.kind, Al); vn = new NativeArray<ushort>(c.vn, Al); vw = new NativeArray<byte>(c.vw, Al); L = new NativeArray<WearTie>(c.la.Length, Al); C = new NativeArray<Limb>(NL, Al); lim = new NativeArray<float>(NL * c.n, Al); lim2 = new NativeArray<float>(NL * m, Al); behind = new NativeArray<float>(c.n, Al);
            cp = new NativeArray<Vector3>(m, Al); cn = new NativeArray<Vector3>(m, Al); A = new NativeArray<Vector3>(m, Al); op = new NativeArray<Vector3>(m, Al); on = new NativeArray<Vector3>(m, Al); N0 = new NativeArray<Vector3>(d.groups, Al); N1 = new NativeArray<Vector3>(d.groups, Al); own = new NativeArray<int>(d.own, Al); tri = new NativeArray<int>(d.free, Al); group = new NativeArray<int>(d.group, Al); int nb = f.J.Length; bx = new NativeArray<Vector3>(nb, Al); by = new NativeArray<Vector3>(nb, Al); bz = new NativeArray<Vector3>(nb, Al); bt = new NativeArray<Vector3>(nb, Al);
            jw = new NativeArray<float>(m * 4, Al); ji = new NativeArray<int>(m * 4, Al); for (int i = 0; i < m; i++) { var w = d.W[d.corner[i]]; ji[i * 4] = w.boneIndex0; ji[i * 4 + 1] = w.boneIndex1; ji[i * 4 + 2] = w.boneIndex2; ji[i * 4 + 3] = w.boneIndex3; jw[i * 4] = w.weight0; jw[i * 4 + 1] = w.weight1; jw[i * 4 + 2] = w.weight2; jw[i * 4 + 3] = w.weight3; }
            for (int i = 0; i < NL; i++) { ba[i] = f.body.Bone(Limbs[i, 0]); be[i] = f.body.Bone(Limbs[i, 1]); } hips = f.body.Bone("Hips"); upper = f.body.Bone("UpperChest");
        }
        /// the triangles of an outfit into its mesh: of several sets each its own part, in the order of its materials
        public static void Draw(Mesh m, WearData d, int[] T, int[] corner = null) { if (d.from == null) { m.triangles = T; return; } m.subMeshCount = d.from.Length; for (int s = 0; s < d.from.Length; s++) m.SetTriangles(d.Only(T, s, corner), s); }
        public void Tint(Color c) { mat.SetVector("_Tint", new Vector4(c.r, c.g, c.b, c.a)); if (mats != null) foreach (var m in mats) m.SetVector("_Tint", new Vector4(c.r, c.g, c.b, c.a)); }

        // after the sliders have changed the body
        public void Shape()
        {
            Finish(false);
            d.Place(f.look, at); d.Normals(at, now); for (int i = 0; i < d.n; i++) { int w = d.weld[i]; P[i] = at[w]; N[i] = Facing.Unit(d.N[i] + now[w] - d.low[w]); var t = now[w]; T[i] = new Vector4(t.x, t.y, t.z, 1); }
            mesh.SetVertices(P, 0, d.n); mesh.SetNormals(N, 0, d.n); mesh.SetTangents(T, 0, d.n); /* KIT-POOL */ mesh.bindposes = f.soft.Rest(); mesh.RecalculateBounds(); skin.bones = f.skins; skin.sharedMesh = mesh; if (hang) hang.forceRenderingOff = false; /* PeopleFar.cs hides it far off, where a simpler outfit has the cloth in it */ f.Soft(skin); if (d.net == null) return; if (folds == null) folds = FigureCloth.For(f, d); if (folds != null) { folds.Shape(at, P, N); return; }
            var c = d.net; int m = d.corner.Length; for (int i = 0; i < m; i++) { cp[i] = P[d.corner[i]]; cn[i] = N[d.corner[i]]; } for (int i = 0; i < c.n; i++) { var r = Vector3.zero; for (int k = 0; k < 4; k++) r += P[c.nv[i * 4 + k]] * (c.nw[i * 4 + k] / 255f); R[i] = r; } float z = f.size; for (int l = 0; l < L.Length; l++) L[l] = new WearTie { a = c.la[l], b = c.lb[l], type = c.lt[l], l = (R[c.la[l]] - R[c.lb[l]]).magnitude * z };
            // how near each point may come to a limb: never nearer asked than it hangs at rest
            for (int q = 0; q < NL; q++)
            {
                Vector3 a = f.J[ba[q]], D = f.J[be[q]] - a; float l2 = D.sqrMagnitude, r0 = Thick[q, 0], r1 = Thick[q, 1]; for (int i = 0; i < c.n; i++) { var x = R[i] - a; float t = Mathf.Clamp01(Vector3.Dot(x, D) / l2), e = (x - D * t).magnitude; lim[q * c.n + i] = Mathf.Min(1.05f, (e + .008f) / Mathf.Max(.02f, r0 + (r1 - r0) * t + .012f)); }
                for (int i = 0; i < m; i++) { var x = cp[i] - a; float t = Mathf.Clamp01(Vector3.Dot(x, D) / l2), e = (x - D * t).magnitude; lim2[q * m + i] = Mathf.Min(1.02f, (e + .002f) / Mathf.Max(.02f, r0 + (r1 - r0) * t + .010f)); }
            }
            float hz = f.J[hips].z; for (int i = 0; i < c.n; i++) behind[i] = Mathf.Max(.02f, -(R[i].z - hz) - .01f);
        }
        public void Still() { fresh = true; } public bool Fresh { get { return fresh; } } // Fresh: the cloth has not swung yet since then (PeopleFar.cs)
        Vector3 On(int b, Vector3 p) { return f.at[b] + f.rot[b] * (p - f.J[b]); }
        // the end of a picture, when all bones are where they belong
        // the cloth is worked out on the other cores while the rest of the picture goes on, and handed over at its end (Lean)
        JobHandle run; bool running; static readonly List<FigureWear> open = new List<FigureWear>();
        // Juno (Calm.cs): the first laying of a cloth (70 settling steps in one job) is not waited for. It runs beside the game; until it is through this cloth stays as it was, and no new step is begun.
        // Only when the cloth is taken away or thrown out (show false) is it waited for, since its numbers go with it
        bool laying; static readonly List<FigureWear> late = new List<FigureWear>();
        void Finish(bool show = true) { if (!running) return; if (laying) { if (show && !run.IsCompleted) return; laying = false; late.Remove(this); if (fresh) show = false; /* it was told to begin anew meanwhile: this laying is of an older stance and is not shown */ } running = false; Lean.Drape.Begin(); run.Complete(); Lean.Drape.End(); if (!show || !cloth) return; Lean.Lay.Begin(); if (folds != null) folds.Into(cloth); else { cloth.SetVertices(op); cloth.SetNormals(on); } Lean.Lay.End(); }
        /// KIT-CORES: the work is done, but not yet handed over
        public void Wait() { if (running) run.Complete(); } public static void WaitAll() { foreach (var w in open) w.Wait(); foreach (var w in late) w.Wait(); /* Juno: the ones that are being laid beside the game */ }
        public static void FinishAll() { Lean.SendRest(); /* KIT-SEND */ FigureHair.FetchAll(); if (open.Count == 0) return; foreach (var w in open) w.Finish(); open.Clear(); }
        public void Swing(float dt)
        {
            Finish();
            if (d.net == null || !hang.enabled) return; if (folds != null) { if (running) return; /* Juno: the first laying is still at work */ bool first = fresh; if (fresh) folds.Still(); fresh = false; run = folds.Swing(dt); running = true; if (first && Calm.Beside(f.root.position)) { laying = true; late.Add(this); Calm.Laid++; } /* Juno */ open.Add(this); if (!f.later || Lean.Batch <= 1) Lean.Send(); /* KIT-SEND: else Figure.Pose does it, for hair and cloth together */ return; } var c = d.net; var M = f.root.localToWorldMatrix; float z = f.root.lossyScale.y; for (int i = 0; i < bx.Length; i++) { var r = f.rot[i]; bx[i] = r * new Vector3(1, 0, 0); by[i] = r * new Vector3(0, 1, 0); bz[i] = r * new Vector3(0, 0, 1); bt[i] = f.at[i] - r * f.J[i]; }
            for (int i = 0; i < c.n; i++)
            {
                var o = Vector3.zero; for (int k = 0; k < 4; k++) { float w = c.nw[i * 4 + k] / 255f; if (w <= 0) continue; int v = c.nv[i * 4 + k]; var W = d.W[v]; var p = P[v]; var s = Skin(W.boneIndex0, p) * W.weight0; if (W.weight1 > 0) s += Skin(W.boneIndex1, p) * W.weight1; if (W.weight2 > 0) s += Skin(W.boneIndex2, p) * W.weight2; if (W.weight3 > 0) s += Skin(W.boneIndex3, p) * W.weight3; o += s * w; } Tn[i] = M.MultiplyPoint3x4(o);
            }
            float far = 0; if (!fresh) for (int i = 0; i < c.n; i++) far = Mathf.Max(far, (X[i] - Tn[i]).magnitude); if (fresh || far > 1.6f || dt > .25f) { for (int i = 0; i < c.n; i++) X[i] = Q[i] = T0[i] = Tn[i]; fresh = false; limbs = false; }
            for (int q = 0; q < NL; q++) { var a = M.MultiplyPoint3x4(On(ba[q], f.J[ba[q]])); var e = M.MultiplyPoint3x4(On(be[q], f.J[be[q]])); var l = C[q]; l.a0 = limbs ? l.a1 : a; l.a1 = a; l.d = e - a; l.l2 = Mathf.Max(1e-6f, l.d.sqrMagnitude); l.r0 = Thick[q, 0]; l.r1 = Thick[q, 1]; l.leg = q == 5 || q == 6 || q == 3 || q == 4 ? 1 : 0; C[q] = l; } limbs = true;
            var j = new Draping { n = c.n, z = z, was = was, clock = clock, wind = .35f * Mathf.Max(.2f, Dev.Wind), world = M, home = M.inverse, T = Tn, rest = R, X = X, P = Q, T0 = T0, pin = pin, kind = kind, vn = vn, vw = vw, L = L, C = C, lim = lim, lim2 = lim2, behind = behind, cp = cp, cn = cn, bx = bx, by = by, bz = bz, bt = bt, own = own, tri = tri, group = group, ji = ji, jw = jw, A = A, N0 = N0, N1 = N1, op = op, on = on, groups_ = d.groups };
            if (dt > 0)
            {
                var sum = Vector3.zero; int m = 0, m2 = 0; float top = 0; for (int i = 0; i < c.n; i++) if (c.pin[i] > 253) { sum += Tn[i] - T0[i]; m++; if (c.kind[i] != 0) { top += Tn[i].y; m2++; } } sum.y = 0; speed += (Mathf.Min(12, sum.magnitude / Mathf.Max(1, m) / dt) - speed) * (1 - Mathf.Exp(-6 * dt)); j.top = top / Mathf.Max(1, m2); j.speed = speed; j.calm = 1 - .6f * Mathf.Clamp01(speed / 8); j.steps = Mathf.Clamp(Mathf.CeilToInt(dt * 110), 1, 4); j.h = dt / j.steps; clock += dt;
                Vector3 o = M.MultiplyPoint3x4(f.at[hips]), e = M.MultiplyPoint3x4(f.at[upper]), n = -(M.MultiplyVector(bz[hips] + bz[upper])); n.Normalize(); n.y = Mathf.Clamp(n.y, -.1f, .1f); n.Normalize(); var u0 = (e - o).normalized; j.back = true; j.floor = M.m13 - f.over + .025f; j.bo = o; j.bu = u0; j.bn = n; j.bs = Vector3.Cross(u0, n);
            }
            if (dt > 0) was = j.h; run = j.Schedule(); running = true; open.Add(this); JobHandle.ScheduleBatchedJobs();
        }
        Vector3 Skin(int b, Vector3 p) { return bx[b] * p.x + by[b] * p.y + bz[b] * p.z + bt[b]; }
        public void Destroy() { Finish(false); UnityEngine.Object.Destroy(g); UnityEngine.Object.Destroy(mesh); if (gc) UnityEngine.Object.Destroy(gc); if (cloth) UnityEngine.Object.Destroy(cloth); UnityEngine.Object.Destroy(mat); if (mats != null) foreach (var m in mats) if (m != mat) UnityEngine.Object.Destroy(m); Free(); /* KIT-POOL: last of all, when the other cores are through with this one */ Hand.Back(ref P); Hand.Back(ref N); Hand.Back(ref T); Hand.Back(ref at); Hand.Back(ref now); }
        public void Free()
        {
            Finish(false); if (folds != null) { folds.Free(); folds = null; }
            if (!X.IsCreated) return; foreach (var a in new[] { X, Q, T0, Tn, R, cp, cn, A, N0, N1, op, on, bx, by, bz, bt }) a.Dispose(); foreach (var a in new[] { pin, kind, vw }) a.Dispose(); vn.Dispose(); foreach (var a in new[] { lim, lim2, behind, jw }) a.Dispose(); foreach (var a in new[] { own, tri, group, ji }) a.Dispose(); L.Dispose(); C.Dispose(); X = default(NativeArray<Vector3>);
        }
    }

    // which outfit belongs to what somebody carries in the bag (the codes of Gear)
    public static class Gowns
    {
        static readonly string[] Common = { "tunic", "robe", "wool", "leather", "quilted", "boarhide", "ringmail", "scale", "steel", "spire", "storm", "ascend", "briar", "tide", "ember", "night", "wyrm", "frost", "star", "phoenix", "gate" }, Cave = { "briar", "tide", "storm" };
        // three classes have no outfits of their own yet and borrow from the class that is nearest to them
        static string Kin(string cls) { return cls == "ironfist" ? "brawl" : cls == "cleric" ? "shield" : cls == "druid" ? "archer" : cls; }
        public static string Start(string cls) { return "s" + Kin(cls); }
        /// while hair or face are being shaped nothing covers them
        public static bool Bareheaded;
        /// is everything of it at hand? Asked before somebody is made, so that nothing has to wait for it
        public static bool Ready(string cls, int[] worn, bool fem) { string id = Body(cls, worn); bool ok = WearData.Warm(id, fem); if (worn != null) { ok &= WearData.Warm(Mix.First(id), true); if (worn.Length > 0 && !Parts.Headless(worn[0])) { string h = Named(cls, worn[0]); ok &= WearData.Warm(h, true); ok &= WearData.Warm(h, fem); } } return ok; }
        /// outfit and helmet of what is worn: "steel|wool" is the steel armour with the woollen cap. The helmet may come from another set
        public static string Of(string cls, int[] worn) { string id = Body(cls, worn); if (Bareheaded) return id; if (worn == null || worn.Length < 1 || Parts.Headless(worn[0])) return worn == null || Loose(cls, worn, Mix.First(id)) ? id : id + "|" + Mix.First(id); string h = Named(cls, worn[0]); return HelmData.Get(h, true) != null ? id + "|" + h : id; }
        /// the set that one piece is of
        public static string One(string cls, int code) { return Named(cls, code); }
        static string Named(string cls, int code) { Wield.Open(ref cls, ref code); int k = Gear.Kind(code); if (k > 63) k = (k - 64) / 5; string id = k == 0 ? Start(cls) : k < 20 ? Kin(cls) + k : k - 20 < Common.Length ? Common[k - 20] : k > 44 && k < 48 ? Cave[k - 45] : Start(cls); if (id == "blade7") id = "heron"; return WearData.Has(id) ? id : Start(cls); } // WEAPON
        // is there no hood on it, or does the hood come and go with the headgear of its set?
        static bool Loose(string cls, int[] worn, string id) { if (id == "") return true; var d = WearData.Get(id, true); if (d == null || !d.Hooded || worn[1] == 0) return true; int lead_ = worn[1]; Wield.Open(ref cls, ref lead_); int k = Gear.Kind(lead_); return k > 19 || Gear.Has(cls, k, 0); } // WEAPON
        static string Body(string cls, int[] worn)
        {
            // every piece is seen for itself (Mix.cs). Nothing on chest or legs: there the underwear shows
            if (worn == null) return Start(cls); bool any = false; for (int s = 1; s < 6 && s < worn.Length; s++) any |= worn[s] != 0; if (!any) return ""; Func<int, string> q = s => s < worn.Length && worn[s] != 0 ? Named(cls, worn[s]) : ""; string chest = q(1), legs = q(3); return Mix.Name(chest == "" ? "under" : chest, legs == "" ? "under" : legs, q(2), q(4), q(5));
        }
        // the clothes of townspeople, by their trade
        static readonly string[] Town = { "tunic", "robe", "wool", "leather", "quilted", "archer1", "wizard2", "shield2", "blade1", "healer1" };
        public static string Folk(System.Random r) { string id = Town[r.Next(Town.Length)]; return WearData.Has(id) ? id : "tunic"; }
    }
}
