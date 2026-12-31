// The sculpted lords: one skin over the joints of the old figures, so every move they had stays what it was. What hangs from them (capes, gowns,
// hair) are rows of small weights; wings, wheels and spider legs move by themselves. Files: Resources/SpireLords, made by export.py
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace SpireTest
{
    public class Beast
    {
        class Raw { /* Juno: how heavy its file is, and the skins that wear it */ public long size; public readonly List<SkinnedMeshRenderer> worn = new List<SkinnedMeshRenderer>(); public Mesh mesh; public Texture2D tex; public Material mat; public int[] up; public Vector3[] J; public Quaternion[] B; public float H, sole, low, ra, rb, gown, arm, twist, hand; public Vector4 hot; public List<int[]> chains = new List<int[]>(); public List<float[]> live = new List<float[]>(); }
        static readonly Dictionary<string, Raw> known = new Dictionary<string, Raw>();
        class Row { public int kind, parent; public int[] id; public float[] len; public Vector3[] x, v, home, old; public bool on; }
        class Live { public int kind; public float v; public int[] id; public float n; }
        readonly Raw R; readonly Rig rig; readonly Transform[] t; readonly List<Row> rows = new List<Row>(); readonly List<Live> live = new List<Live>(); readonly float th, sh; float clock, step; Vector3 last; public readonly float legK; public readonly SkinnedMeshRenderer skin; readonly float[] c = new float[29];

        // Juno: every lord and every one of his folk ever met stayed until the game was closed (40 files, 128 MB). Now those met last stay, up to 48 MB of files (about three levels);
        // the oldest goes when another is read. Never one that somebody still wears, nor one that was worn within the last 600 pictures (a level begun anew must not read them again).
        public static readonly Hold Bodies = new Hold("lord bodies", 48L << 20, 600, k => { Raw r; return known.TryGetValue(k, out r) && r != null && Worn(r); }); static int born;
        static bool Worn(Raw r) { for (int i = r.worn.Count - 1; i >= 0; i--) if (!r.worn[i]) r.worn.RemoveAt(i); return r.worn.Count > 0; }
        static readonly List<string> names_ = new List<string>();
        static void Trim()
        {
            int now = Time.frameCount; names_.Clear(); foreach (var q in known) if (q.Value != null && q.Value.mesh && Worn(q.Value)) names_.Add(q.Key); foreach (var k in names_) Bodies.Use(k, known[k].size, now); // whoever is worn now is as new as can be
            foreach (var k in Bodies.Over(now)) { Raw r; if (known.TryGetValue(k, out r) && r != null) { if (r.mesh) UnityEngine.Object.Destroy(r.mesh); if (r.tex) UnityEngine.Object.Destroy(r.tex); if (r.mat) UnityEngine.Object.Destroy(r.mat); } known.Remove(k); Bodies.Gone(k); }
        }
        static Raw Load(string name)
        {
            Raw r; if (known.TryGetValue(name, out r) && (r == null || r.mesh)) return r; var ta = Resources.Load<TextAsset>("SpireLords/" + name); if (!ta) { known[name] = null; return null; }
            var d = ta.bytes; Resources.UnloadAsset(ta); int o = 0; Func<int> I = () => { o += 4; return BitConverter.ToInt32(d, o - 4); }; Func<float> F = () => { o += 4; return BitConverter.ToSingle(d, o - 4); }; Func<Vector3> V = () => new Vector3(F(), F(), F());
            if (I() != 0x4c4f5244) { known[name] = null; return null; } int nv = I(), ni = I(), nb = I(); r = new Raw { H = F(), sole = F(), low = F(), ra = F(), rb = F(), gown = F(), arm = F(), twist = F(), hand = F(), hot = new Vector4(F(), F(), F(), F()), up = new int[nb], J = new Vector3[nb], B = new Quaternion[nb] };
            for (int i = 0; i < nb; i++) { r.up[i] = I(); r.J[i] = V(); r.B[i] = Quaternion.FromToRotation(Vector3.down, V()); if (i > 12) r.B[i] = Quaternion.identity; }
            for (int n = I(); n > 0; n--) { int k = I(), p = I(), q = I(); var a = new int[q + 2]; a[0] = k; a[1] = p; for (int i = 0; i < q; i++) a[i + 2] = I(); r.chains.Add(a); }
            for (int n = I(); n > 0; n--) { int k = I(); float v = F(); int q = I(); var a = new float[q + 2]; a[0] = k; a[1] = v; for (int i = 0; i < q; i++) a[i + 2] = I(); r.live.Add(a); }
            var P = new Vector3[nv]; var N = new Vector3[nv]; var T = new Vector4[nv]; var U = new Vector4[nv]; var C = new Color32[nv]; var W = new BoneWeight[nv];
            for (int i = 0; i < nv; i++)
            {
                P[i] = V(); N[i] = new Vector3((sbyte)d[o], (sbyte)d[o + 1], (sbyte)d[o + 2]).normalized; var s = new Vector3((sbyte)d[o + 4], (sbyte)d[o + 5], (sbyte)d[o + 6]).normalized; T[i] = new Vector4(s.x, s.y, s.z, 1); o += 8; float u = F(), v = F(); U[i] = new Vector4(0, u, v, 0); C[i] = new Color32(d[o], d[o + 1], d[o + 2], d[o + 3]); o += 4;
                W[i] = new BoneWeight { boneIndex0 = d[o], boneIndex1 = d[o + 1], boneIndex2 = d[o + 2], boneIndex3 = d[o + 3], weight0 = d[o + 4] / 255f, weight1 = d[o + 5] / 255f, weight2 = d[o + 6] / 255f, weight3 = d[o + 7] / 255f }; o += 8;
            }
            var X = new int[ni]; Buffer.BlockCopy(d, o, X, 0, ni * 4); o += ni * 4; var m = new Mesh { name = "lord " + name, indexFormat = IndexFormat.UInt32 }; m.vertices = P; m.normals = N; m.tangents = T; m.SetUVs(0, U); m.colors32 = C; m.boneWeights = W; m.triangles = X;
            var bp = new Matrix4x4[nb + 2]; bp[nb] = bp[nb + 1] = Matrix4x4.identity; for (int i = 0; i < nb; i++) bp[i] = Matrix4x4.TRS(r.J[i], r.B[i], Vector3.one).inverse; m.bindposes = bp; m.RecalculateBounds(); r.mesh = m;
            int len = I(); var jpg = new byte[len]; Buffer.BlockCopy(d, o, jpg, 0, len); r.tex = Kept.Pic("lord_" + name, jpg); r.tex.name = "lord " + name; r.tex.anisoLevel = 4;
            r.mat = new Material(Mats.Get("SpireBeast", 0)) { name = "lord " + name + (born++ == 0 ? "" : " " + born) /* Juno: Rig.Coat keeps its coloured copies by this name; a body read again must not find the copy of the one that went */ }; r.mat.SetTexture("_Body", r.tex); r.mat.SetFloat("_Line", .0034f); r.mat.SetFloat("_World", 0); r.mat.SetVector("_Hot", r.hot); known[name] = r; r.size = d.Length; Bodies.Use(name, r.size, Time.frameCount); Trim(); /* Juno */ return r;
        }

        public static Beast Make(string theme, Rig rig) { var r = Load(theme); return r == null ? null : new Beast(r, rig); }
        Beast(Raw r, Rig rig)
        {
            R = r; this.rig = rig; int n = r.J.Length; t = new Transform[n]; th = (r.J[7] - r.J[8]).magnitude; sh = (r.J[8] - r.J[11]).magnitude; legK = (th + sh) / .89f;
            for (int i = 0; i < n; i++)
            {
                t[i] = i < 11 ? rig.b[i] : new GameObject("joint" + i).transform;
                if (i > 12) t[i].SetParent(rig.root, false); else { if (i > 10) t[i].SetParent(t[r.up[i]], false); t[i].localPosition = i == 0 ? r.J[0] : Quaternion.Inverse(r.B[r.up[i]]) * (r.J[i] - r.J[r.up[i]]); }
            }
            rig.b[11].localPosition = rig.b[15].localPosition = new Vector3(0, -r.hand, 0);
            foreach (var a in r.chains) { int q = a.Length - 2; var w = new Row { kind = a[0], parent = a[1], id = new int[q], len = new float[q], x = new Vector3[q], v = new Vector3[q], home = new Vector3[q], old = new Vector3[q] }; for (int i = 0; i < q; i++) { w.id[i] = a[i + 2]; if (i > 0) w.len[i] = (r.J[w.id[i]] - r.J[w.id[i - 1]]).magnitude; } rows.Add(w); }
            int legs = 0; foreach (var a in r.live) { var l = new Live { kind = (int)a[0], v = a[1], id = new int[a.Length - 2] }; for (int i = 0; i < l.id.Length; i++) l.id[i] = (int)a[i + 2]; if (l.kind == 3) l.n = legs++; live.Add(l); }
            var g = new GameObject("skin"); g.transform.SetParent(rig.root, false); skin = g.AddComponent<SkinnedMeshRenderer>(); skin.sharedMaterial = r.mat; r.worn.Add(skin); /* Juno */ var bones = new Transform[n + 2]; Array.Copy(t, bones, n); bones[n] = rig.b[11]; bones[n + 1] = rig.b[15]; skin.bones = bones; skin.rootBone = t[0]; skin.sharedMesh = r.mesh; skin.localBounds = new Bounds(Vector3.zero, Vector3.one * 5); skin.updateWhenOffscreen = false; clock = UnityEngine.Random.value * 9;
        }
        float Leg(int i) { return (th * Mathf.Cos(c[i]) + sh * Mathf.Cos(c[i] + c[i + 3])) * Mathf.Cos(c[i + 2]); }
        static Quaternion Turn(float x, float y, float z) { return Quaternion.Euler(x * Mathf.Rad2Deg, -y * Mathf.Rad2Deg, -z * Mathf.Rad2Deg); }
        // how a joint of the figure as sculpted is turned now
        Quaternion Now(int i) { return t[i].rotation * Quaternion.Inverse(R.B[i]); }

        public void Set(float[] cur, float[] sp, float dt)
        {
            Array.Copy(cur, c, 29); if (R.gown > 0) { float k = R.gown; for (int i = 18; i < 26; i += 4) { c[i] *= k; c[i + 1] *= k; c[i + 2] *= k + .1f; c[i + 3] *= k; } c[0] *= .75f; } c[2] *= R.twist; c[12] -= R.arm; c[16] += R.arm;
            float y = Mathf.Max(R.low, Mathf.Max(Leg(18), Leg(22)) + R.sole + c[0] * legK); t[0].localPosition = new Vector3(0, y, 0);
            t[0].localRotation = Turn(c[1], c[2], c[3]); t[1].localRotation = Turn(c[4] + Mathf.Clamp(sp[3] * .55f, -.5f, .5f), c[5] + Mathf.Clamp(sp[5] * .1f, -.4f, .4f), c[6] - Mathf.Clamp(sp[4] * .55f, -.4f, .4f)); t[2].localRotation = Turn(c[7] + Mathf.Clamp(sp[6] * .5f, -.4f, .4f), c[8], c[9] - Mathf.Clamp(sp[7] * .5f, -.35f, .35f));
            t[3].localRotation = Turn(c[10], c[11], c[12]); t[4].localRotation = Turn(c[13], 0, 0); t[5].localRotation = Turn(c[14], c[15], c[16]); t[6].localRotation = Turn(c[17], 0, 0); t[7].localRotation = Turn(c[18], c[19], c[20]); t[8].localRotation = Turn(c[21], 0, 0); t[9].localRotation = Turn(c[22], c[23], c[24]); t[10].localRotation = Turn(c[25], 0, 0);
            for (int i = 0; i < 2; i++) { int k = 18 + 4 * i; float pitch = c[k] + c[k + 3], air = Mathf.Clamp01((c[k + 3] - .7f) * 1.4f); t[11 + i].localRotation = Turn(0, 0, -c[k + 2]) * Turn(Mathf.Clamp(Mathf.Lerp(-pitch * .85f, .35f, air), -.75f, .85f), 0, 0); }
            rig.b[11].localRotation = Turn(c[26], c[27], c[28]); rig.b[15].localRotation = Turn(c[26], -c[27], -c[28]);
            clock += dt; float S = rig.root.lossyScale.y, floor = rig.root.position.y; if ((rig.root.position - last).sqrMagnitude > 4) foreach (var w in rows) w.on = false;
            float pace = dt > 0 ? Mathf.Clamp01((rig.root.position - last).magnitude / dt / (S * 1.6f)) : 0; last = rig.root.position; step += Mathf.Min(dt, .1f) * (1.2f + pace * 4);
            foreach (var l in live) Alive(l, S, floor, pace); foreach (var w in rows) Hang(w, S, floor, dt);
        }

        void Alive(Live l, float S, float floor, float pace)
        {
            int a = l.id[0], u = R.up[a]; var q = Now(u); var p = t[u].position; Vector3 at = p + q * (R.J[a] - R.J[u]) * S;
            if (l.kind == 0)
            {
                float f = .10f * Mathf.Sin(clock * 1.7f), sg = l.v; for (int j = 0; j < l.id.Length; j++) { int i = l.id[j]; if (j > 0) at = at + q * (R.J[i] - R.J[l.id[j - 1]]) * S; q = q * Quaternion.Euler(0, -sg * f * (.6f + .5f * j) * Mathf.Rad2Deg, 0) * Quaternion.Euler(0, 0, sg * f * .5f * Mathf.Rad2Deg); t[i].SetPositionAndRotation(at, q); }
            }
            else if (l.kind == 1) t[a].SetPositionAndRotation(at, q * Quaternion.Euler(0, 0, clock * l.v * Mathf.Rad2Deg));
            else if (l.kind == 2) t[a].SetPositionAndRotation(at + Vector3.up * (.02f * S * Mathf.Sin(clock * 1.4f)), q * Quaternion.Euler(0, 0, .10f * Mathf.Sin(clock * .9f) * Mathf.Rad2Deg));
            else
            {
                float ph = step + l.n * 2.4f, A = .05f + .20f * pace, sw = A * Mathf.Sin(ph), up = Mathf.Max(0, Mathf.Cos(ph)) * A * 1.1f, sg = l.v; var fw = q * Vector3.forward; fw.y = 0; var flat = fw.sqrMagnitude > .01f ? Quaternion.LookRotation(fw) : q; var r = Quaternion.Slerp(q, flat, .5f) * Quaternion.Euler(0, sw * Mathf.Rad2Deg, 0) * Quaternion.Euler(0, 0, sg * up * Mathf.Rad2Deg);
                int k = l.id[1], e = l.id[2]; var kn = at + r * (R.J[k] - R.J[a]) * S; var r2 = r * Quaternion.Euler(0, 0, -sg * up * .6f * Mathf.Rad2Deg); var d = (R.J[e] - R.J[k]) * S; var tip = kn + r2 * d;
                for (int i = 0; i < 3 && tip.y < floor + .01f; i++) { var g = tip; g.y = floor + .01f; r2 = Quaternion.FromToRotation(tip - kn, g - kn) * r2; tip = kn + r2 * d; }
                t[a].SetPositionAndRotation(at, r); t[k].SetPositionAndRotation(kn, r2); t[e].SetPositionAndRotation(tip, r2);
            }
        }

        static readonly float[] Pull = { 26, 60, 50, 30, 140, 14 }, Weight = { 1, .8f, 1, 1, .35f, 1.9f };
        // cape, gown, hair: every joint a little weight on a spring, kept out of the legs and off the floor
        void Hang(Row w, float S, float floor, float dt)
        {
            int n = w.id.Length; var q = Now(w.parent); var p = t[w.parent].position; for (int i = 0; i < n; i++) w.home[i] = p + q * (R.J[w.id[i]] - R.J[w.parent]) * S;
            bool fresh = !w.on; if (fresh) { w.on = true; for (int i = 0; i < n; i++) { w.x[i] = w.old[i] = w.home[i]; w.v[i] = Vector3.zero; } } if (dt <= 0 && !fresh) goto lay;
            int sub = fresh ? 40 : Mathf.Clamp(Mathf.CeilToInt(dt * 120), 1, 8); float h = fresh ? 1 / 60f : Mathf.Min(dt, .1f) / sub, drag = Mathf.Exp(-3.6f * h), lim = w.kind == 5 ? -.6f : .35f, side = Mathf.Sqrt(1 - lim * lim); float blow = .5f * Swing.Blow * (w.kind == 4 ? .3f : 1); var wind = Breeze.Way * (blow * (.25f + 1.4f * Breeze.At(p)));
            for (int s = 0; s < sub; s++)
            {
                float a = (s + 1f) / sub; w.x[0] = Vector3.Lerp(w.old[0], w.home[0], a); var was = w.x[0];
                for (int i = 1; i < n; i++)
                {
                    var hm = Vector3.Lerp(w.old[i], w.home[i], a); float k = Pull[w.kind] * (1 - .35f * (i - 1) / Mathf.Max(1, n - 1)); var f = (hm - w.x[i]) * k + Vector3.down * (3.43f * Weight[w.kind] * S) + wind * (S * (.6f + .5f * Mathf.Sin(clock * 1.9f + w.id[0] * .7f + i)) * i); w.v[i] = (w.v[i] + f * h) * drag; var P = w.x[i] + w.v[i] * h;
                    P = Out(P, 7, 8, R.ra, R.rb, S); P = Out(P, 8, 11, R.rb, R.rb, S); P = Out(P, 9, 10, R.ra, R.rb, S); P = Out(P, 10, 12, R.rb, R.rb, S); P.y = Mathf.Max(P.y, floor + .014f * R.H * S);
                    var e = (P - w.x[i - 1]).normalized; var to = (hm - was).normalized; float c0 = Vector3.Dot(e, to); if (c0 < lim) e = to * lim + (e - to * c0 + Vector3.one * 1e-6f).normalized * side; P = w.x[i - 1] + e * (w.len[i] * S); w.v[i] = (P - w.x[i]) / h * .98f; w.x[i] = P; was = hm;
                }
            }
            if (fresh) for (int i = 0; i < n; i++) w.v[i] = Vector3.zero;
            lay: for (int i = 0; i < n; i++) w.old[i] = w.home[i];
            var r = q; for (int i = 0; i < n; i++) { if (i < n - 1) r = Quaternion.FromToRotation(q * (R.J[w.id[i + 1]] - R.J[w.id[i]]), w.x[i + 1] - w.x[i]) * q; t[w.id[i]].SetPositionAndRotation(w.x[i], r); }
        }
        Vector3 Out(Vector3 p, int a, int b, float ra, float rb, float S)
        {
            Vector3 A = t[a].position, d = t[b].position - A; float u = Mathf.Clamp01(Vector3.Dot(p - A, d) / Mathf.Max(1e-9f, d.sqrMagnitude)), r = Mathf.Lerp(ra, rb, u) * S; var g = p - (A + d * u); float m = g.magnitude; return m < r ? p + g / Mathf.Max(m, 1e-6f) * (r - m) : p;
        }
    }
}
