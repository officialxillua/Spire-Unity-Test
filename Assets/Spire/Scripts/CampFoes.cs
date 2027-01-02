// Those who live in the seven camps: five kinds in each (bandits, kobolds, poachers, gnolls, lizardfolk, the cult of the spider, ogres). Level, health, xp, damage and loot are read from Resources/SpireCamps/zones.txt (CampZones.cs): scale them there, not here. Bodies with films of their own (Resources/SpireCamps/foes), a mind of their own, pay like every enemy of the wild (Wild.Pay).
//   CampFoes.Wanted  false leaves the camps empty
//   foes.txt         who stands where: camp, kind, x, z, way he looks (degrees)
// Over the Spire server they are the same for everybody (NetFoes.cs, as the animals of the wild): one game runs the mind, the others show it. The lines for that are marked NET-FOES.
using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace SpireTest
{
    // ---- a body with its films ----
    public class FoeBody
    {
        public class Film { public int n; public float dur, rel, hold0, hold1, arrow0, arrow1; public Vector2[] root; public int[] qb, pb, qf, pf; public Quaternion[][] q; public Vector3[][] p; public Quaternion[] q1; public Vector3[] p1; }
        public class Raw { public string id; public float H; public int nb, launch, hide, h0, h1; public int[] up; public Vector3[] T, S; public Quaternion[] R; public Mesh[] m; public Mesh shot; public Material a; public Film[] f = new Film[7]; }
        public const int Idle = 0, Walk = 1, Run = 2, A1 = 3, A2 = 4, Hit = 5, Die = 6;
        static readonly Dictionary<string, Raw> known = new Dictionary<string, Raw>(); static readonly HashSet<string> asked = new HashSet<string>(); static readonly List<UnityEngine.Object> made = new List<UnityEngine.Object>();
        public static void Forget() { foreach (var o in made) if (o) UnityEngine.Object.Destroy(o); made.Clear(); known.Clear(); asked.Clear(); }
        public static Raw Get(string id) { Raw r; return known.TryGetValue(id, out r) ? r : null; }
        public static bool Asked(string id) { return asked.Contains(id); }
        public static IEnumerator Fetch(string id)
        {
            asked.Add(id); var ask = Resources.LoadAsync<TextAsset>("SpireCamps/foes/foe_" + id); while (!ask.isDone) yield return null; var ta = ask.asset as TextAsset; if (!ta) { Debug.LogWarning("Spire: SpireCamps/foes/foe_" + id + " is missing, so he stays away"); yield break; }
            var d = ta.bytes; Resources.UnloadAsset(ta); yield return null; int o = 4; Func<int> I = () => { o += 4; return BitConverter.ToInt32(d, o - 4); }; Func<float> F = () => { o += 4; return BitConverter.ToSingle(d, o - 4); }; Func<Vector3> V = () => new Vector3(F(), F(), F());
            var r = new Raw { id = id, H = F() }; int nb = r.nb = I(); r.up = new int[nb]; r.T = new Vector3[nb]; r.S = new Vector3[nb]; r.R = new Quaternion[nb]; var bind = new Matrix4x4[nb];
            for (int i = 0; i < nb; i++) { r.up[i] = I(); r.T[i] = V(); r.R[i] = new Quaternion(F(), F(), F(), F()); r.S[i] = V(); var m = Matrix4x4.identity; for (int a = 0; a < 3; a++) for (int b = 0; b < 4; b++) m[a, b] = F(); bind[i] = m; }
            r.launch = I(); r.hide = I(); r.h0 = I(); r.h1 = I();
            int nv = I(); var P = new Vector3[nv]; var N = new Vector3[nv]; var T = new Vector4[nv]; var U = new Vector4[nv]; var C = new Color32[nv]; var W = new BoneWeight[nv];
            for (int i = 0; i < nv; i++)
            {
                P[i] = V(); N[i] = new Vector3((sbyte)d[o] / 127f, (sbyte)d[o + 1] / 127f, (sbyte)d[o + 2] / 127f); int mat = (sbyte)d[o + 3]; T[i] = new Vector4((sbyte)d[o + 4] / 127f, (sbyte)d[o + 5] / 127f, (sbyte)d[o + 6] / 127f, 1); o += 8; float u = F(), v = F(); U[i] = new Vector4(mat, u, v, 0); C[i] = new Color32(d[o], d[o + 1], d[o + 2], d[o + 3]); o += 4;
                W[i] = new BoneWeight { boneIndex0 = d[o], boneIndex1 = d[o + 1], boneIndex2 = d[o + 2], boneIndex3 = d[o + 3], weight0 = d[o + 4] / 255f, weight1 = d[o + 5] / 255f, weight2 = d[o + 6] / 255f, weight3 = d[o + 7] / 255f }; o += 8; if (i % 9000 == 8999) yield return null;
            }
            int grades = I(); r.m = new Mesh[grades]; for (int l = 0; l < grades; l++)
            {
                var X = new int[I()]; Buffer.BlockCopy(d, o, X, 0, X.Length * 4); o += X.Length * 4; var m = new Mesh { name = "camp foe " + id + " " + l, indexFormat = IndexFormat.UInt16 }; made.Add(m);
                if (l == 0) { m.vertices = P; m.normals = N; m.tangents = T; m.SetUVs(0, new List<Vector4>(U)); m.colors32 = C; m.boneWeights = W; m.triangles = X; }
                else
                {
                    var at = new int[nv]; int k = 0; var back = new List<int>(); for (int i = 0; i < X.Length; i++) { int v = X[i]; if (at[v] == 0) { at[v] = ++k; back.Add(v); } X[i] = at[v] - 1; } var p = new Vector3[k]; var n = new Vector3[k]; var t = new Vector4[k]; var u = new List<Vector4>(k); var c = new Color32[k]; var w = new BoneWeight[k]; for (int i = 0; i < k; i++) { int v = back[i]; p[i] = P[v]; n[i] = N[v]; t[i] = T[v]; u.Add(U[v]); c[i] = C[v]; w[i] = W[v]; }
                    m.vertices = p; m.normals = n; m.tangents = t; m.SetUVs(0, u); m.colors32 = c; m.boneWeights = w; m.triangles = X;
                }
                m.bindposes = bind; m.RecalculateBounds(); m.UploadMeshData(true); r.m[l] = m; yield return null;
            }
            if (I() > 0)
            {
                int n = I(), ni = I(); var p = new Vector3[n]; var q = new Vector3[n]; var t = new Vector4[n]; var u = new List<Vector4>(n); var c = new Color32[n]; for (int i = 0; i < n; i++) { p[i] = V(); q[i] = new Vector3((sbyte)d[o] / 127f, (sbyte)d[o + 1] / 127f, (sbyte)d[o + 2] / 127f); t[i] = new Vector4(q[i].x, q[i].y, q[i].z, 1); u.Add(new Vector4(0, 0, -1, 0)); u[i] = new Vector4(0, -1, 0, 0); c[i] = new Color32(d[o + 4], d[o + 5], d[o + 6], 0); o += 8; }
                var X = new int[ni]; Buffer.BlockCopy(d, o, X, 0, ni * 4); o += ni * 4; var m = new Mesh { name = "camp shot " + id }; made.Add(m); m.vertices = p; m.normals = q; m.tangents = t; m.SetUVs(0, u); m.colors32 = c; m.triangles = X; m.RecalculateBounds(); r.shot = m;
            }
            for (int k = 0; k < 7; k++)
            {
                var f = r.f[k] = new Film { n = I(), dur = F(), rel = F(), hold0 = F(), hold1 = F(), arrow0 = F(), arrow1 = F() }; f.root = new Vector2[f.n]; for (int i = 0; i < f.n; i++) f.root[i] = new Vector2(F(), F());
                var qb = new List<int>(); var pb = new List<int>(); var qf = new List<int>(); var pf = new List<int>(); var q = new List<Quaternion[]>(); var p = new List<Vector3[]>(); var q1 = new List<Quaternion>(); var p1 = new List<Vector3>();
                for (int c = I(); c > 0; c--)
                {
                    int b = I(), kind = I(); if (kind == 0) { var a = new Quaternion[f.n]; for (int i = 0; i < f.n; i++, o += 8) a[i] = new Quaternion(BitConverter.ToInt16(d, o) / 32767f, BitConverter.ToInt16(d, o + 2) / 32767f, BitConverter.ToInt16(d, o + 4) / 32767f, BitConverter.ToInt16(d, o + 6) / 32767f); qb.Add(b); q.Add(a); }
                    else if (kind == 1) { var a = new Vector3[f.n]; for (int i = 0; i < f.n; i++) a[i] = V(); pb.Add(b); p.Add(a); } else if (kind == 2) { qf.Add(b); q1.Add(new Quaternion(F(), F(), F(), F())); } else { pf.Add(b); p1.Add(V()); }
                }
                f.qb = qb.ToArray(); f.pb = pb.ToArray(); f.qf = qf.ToArray(); f.pf = pf.ToArray(); f.q = q.ToArray(); f.p = p.ToArray(); f.q1 = q1.ToArray(); f.p1 = p1.ToArray(); if (k % 2 == 1) yield return null;
            }
            var jpg = new byte[I()]; Buffer.BlockCopy(d, o, jpg, 0, jpg.Length); yield return null; var tex = Kept.Pic("campfoe_" + id, jpg); tex.name = "camp foe " + id; tex.anisoLevel = 4; made.Add(tex);
            var sh = Resources.Load<Shader>("SpireShaders/SpireFoe"); if (!sh || !sh.isSupported) sh = Resources.Load<Shader>("SpireShaders/SpireBeast"); r.a = new Material(sh) { name = "Camp foe " + id }; made.Add(r.a); r.a.SetTexture("_Body", tex); r.a.SetFloat("_Line", .003f); r.a.SetFloat("_World", 0); r.a.SetFloat("_Glow", 0); known[id] = r;
        }

        public readonly Raw R; public readonly Transform root; readonly Transform[] t; readonly SkinnedMeshRenderer skin; readonly Quaternion[] q, q0; readonly Vector3[] p, p0; readonly MaterialPropertyBlock mpb = new MaterialPropertyBlock();
        public int now = -1; public float at; float blend, blendL = .16f; int grade = -1; bool lit; Vector2 rootWas; readonly bool[] moved; Transform held; public bool Seen { get { return skin.isVisible; } }
        public FoeBody(Raw r, Transform up)
        {
            R = r; root = new GameObject("camp foe " + r.id).transform; root.SetParent(up, false); int n = r.nb; t = new Transform[n]; q = new Quaternion[n]; q0 = new Quaternion[n]; p = new Vector3[n]; p0 = new Vector3[n]; moved = new bool[n]; for (int i = 0; i < n; i++) { t[i] = new GameObject("b" + i).transform; t[i].SetParent(r.up[i] < 0 ? root : t[r.up[i]], false); t[i].localPosition = r.T[i]; t[i].localRotation = r.R[i]; t[i].localScale = r.S[i]; }
            foreach (var f in r.f) { foreach (int b in f.qb) moved[b] = true; foreach (int b in f.pb) moved[b] = true; foreach (int b in f.qf) moved[b] = true; foreach (int b in f.pf) moved[b] = true; }
            var g = new GameObject("skin"); g.transform.SetParent(root, false); skin = g.AddComponent<SkinnedMeshRenderer>(); skin.sharedMaterial = r.a; skin.bones = t; skin.rootBone = root; skin.updateWhenOffscreen = false; Grade(2); if (r.id == "archer" && r.shot) { held = Loose(r, root).transform; held.gameObject.SetActive(false); } Play(0, 0);
        }
        public static GameObject Loose(Raw r, Transform up) { var g = new GameObject("shot"); g.transform.SetParent(up, false); g.AddComponent<MeshFilter>().sharedMesh = r.shot; g.AddComponent<MeshRenderer>().sharedMaterial = r.a; return g; }
        void Grade(int g) { g = Mathf.Min(g, R.m.Length - 1); if (g == grade) return; grade = g; skin.sharedMesh = R.m[g]; skin.localBounds = new Bounds(new Vector3(0, R.H * .55f, 0), Vector3.one * R.H * 2.4f); }
        public void Play(int k, float fade = .16f, float from = 0) { if (now == k && fade > 0 && k < 3) return; Array.Copy(q, q0, q.Length); Array.Copy(p, p0, p.Length); blend = now < 0 || fade <= 0 ? 1 : 0; blendL = Mathf.Max(.01f, fade); now = k; at = from; rootWas = Root(from); }
        Vector2 Root(float s) { var f = R.f[now]; float x = Mathf.Clamp01(s / f.dur) * (f.n - 1); int i = Mathf.Min((int)x, f.n - 2); return Vector2.Lerp(f.root[i], f.root[i + 1], x - i); }
        public bool Over { get { return at >= R.f[now].dur; } }
        /// goes on by dt; how far the film itself steps, in the body's own directions
        public Vector2 Tick(float dt)
        {
            var f = R.f[now]; at += dt; Vector2 step = Vector2.zero; if (now < 3) at = Mathf.Repeat(at, f.dur); else { at = Mathf.Min(at, f.dur); var r = Root(at); step = r - rootWas; rootWas = r; } blend = Mathf.Min(1, blend + Mathf.Abs(dt) / blendL); return step;
        }
        public void Pose(Vector3 pos, float yaw, float eye, bool cheap)
        {
            root.SetPositionAndRotation(pos, Quaternion.Euler(0, yaw * Mathf.Rad2Deg, 0)); Grade(eye < 13 ? 0 : eye < 34 ? 1 : 2); if (cheap) return;
            var f = R.f[now]; float x = Mathf.Clamp01(at / f.dur) * (f.n - 1); int i = Mathf.Min((int)x, f.n - 2); float u = x - i; Array.Copy(R.R, q, q.Length); Array.Copy(R.T, p, p.Length);
            for (int k = 0; k < f.qb.Length; k++) q[f.qb[k]] = Quaternion.LerpUnclamped(f.q[k][i], f.q[k][i + 1], u); for (int k = 0; k < f.pb.Length; k++) p[f.pb[k]] = Vector3.LerpUnclamped(f.p[k][i], f.p[k][i + 1], u); for (int k = 0; k < f.qf.Length; k++) q[f.qf[k]] = f.q1[k]; for (int k = 0; k < f.pf.Length; k++) p[f.pf[k]] = f.p1[k];
            float w = blend * blend * (3 - 2 * blend); for (int k = 0; k < t.Length; k++) if (moved[k]) { if (blend < 1) { q[k] = Quaternion.Slerp(q0[k], q[k], w); p[k] = Vector3.Lerp(p0[k], p[k], w); } t[k].localRotation = q[k]; t[k].localPosition = p[k]; }
            if (R.hide >= 0) { bool gone = f.rel > 0 && at > f.rel && now > 2; t[R.hide].localScale = gone ? Vector3.one * .001f : R.S[R.hide]; } if (R.id == "archer") Bow(f, eye);
        }
        // the string of the bow and the arrow on it
        void Bow(Film f, float eye)
        {
            bool near = eye < 40; if (!near) { if (held.gameObject.activeSelf) held.gameObject.SetActive(false); return; } var b = t[R.launch]; Vector3 hand = (t[R.h0].position + t[R.h1].position) * .5f, a = b.TransformPoint(new Vector3(.15f, .64f, 0)), c = b.TransformPoint(new Vector3(.15f, -.64f, 0)), mid = (a + c) * .5f, grip = b.TransformPoint(new Vector3(0, .03f, 0)), pull = mid;
            if (f.hold1 > 0 && at >= f.hold0 && at <= f.hold1) pull = Vector3.Lerp(mid, hand, now == 0 ? blend : Mathf.Min(1, (at - f.hold0) / .08f)); var s = new Color(.93f, .88f, .76f); Fx.Strip(a, pull, .007f, .007f, s, 1, 1, false); Fx.Strip(pull, c, .007f, .007f, s, 1, 1, false);
            bool on = f.arrow1 > 0 && at >= f.arrow0 && at <= f.arrow1 && now != Die; if (held.gameObject.activeSelf != on) held.gameObject.SetActive(on); if (on) held.SetPositionAndRotation(hand, Quaternion.FromToRotation(Vector3.left, (grip - hand).normalized));
        }
        /// where a shot leaves him
        public Vector3 Muzzle { get { return R.launch >= 0 ? t[R.launch].position : root.position + Vector3.up * R.H * .7f; } }
        public void Flash(Color c, float a) { if (a <= 0) { if (lit) { lit = false; skin.SetPropertyBlock(null); } return; } lit = true; c.a = a; mpb.SetColor("_Flash", c); skin.SetPropertyBlock(mpb); }
        public void Destroy() { if (root) UnityEngine.Object.Destroy(root.gameObject); }
    }

    // ---- what they are and what they can ----
    public class CampBlow { public CampBlow Pace(float s) { rate = s; return this; } public int film; public float[] at; public float R, arc, dmg, w = 1, run, rate = 1, far; public bool big, un; }
    public class CampKind { public string id; public WildK k; public CampBlow[] blows; public float walk, runs, pref = 1.9f, stride = 1; /* stride: his own running pace against that of the film */ public string bolt; /* who strikes, but can throw as well */ public bool heavy, chief; public string shoots; }

    // ---- one of them ----
    public class CampFoe : Foe
    {
        public readonly CampKind K; readonly WildK k; readonly Den den; public readonly FoeBody body; public override int Lv { get { return k.lv; } } public Vector3 K_Post { get { return den.c; } } string mode = "home"; Vector3 goal; float wait, speed, leash, poise, dead, home, detour, side = 1, stuck, roam; CampBlow now; int hitN; bool warned, shot; Vector3 was; int beat; float look; bool clear; public bool Calm { get { return mode == "home"; } }
        public override bool Hunting { get { return mode == "hunt" && Alive; } }
        public CampFoe(CampKind K, Den den, FoeBody.Raw r, Transform up, float yaw)
        {
            this.K = K; k = den.k; this.den = den; type = "beast"; name = k.n; boss = K.chief; d = new KindD { s = (k.h + .35f) / 2.2f, r = k.r }; this.r = k.r; hp = max = k.hp * Life; poise = k.po; po = Guard; pos = den.c; home = a = yaw; st = "move"; wait = UnityEngine.Random.Range(2f, 9f); goal = pos; body = new FoeBody(r, up); body.at = UnityEngine.Random.value * 1.5f; beat = UnityEngine.Random.Range(0, 4); clock = UnityEngine.Random.value * 9; Game.I.Keep(ref pos); was = pos; body.Pose(pos, a, 99, false);
        }
        public override void Remove() { gone = true; body.Destroy(); }
        static float Yaw(Vector3 v) { return Mathf.Atan2(v.x, v.z); }
        public void Anger() { if (mode == "hunt" || !Alive) return; mode = "hunt"; leash = 0; cool = UnityEngine.Random.Range(.2f, 1f); Sfx.Play("roar", K.chief ? .8f : .4f, k.h > 1.95f ? .9f : k.h < 1.7f ? 1.6f : 1.25f, pos); Pops.Say(pos + Vector3.up * (k.h + .4f), "!", Pops.Bad); if (K.chief) Hud.Note(k.n, 2.4f); }
        void Call() { Anger(); foreach (var f in Fight.Foes) { var o = f as CampFoe; if (o != null && o != this && (o.pos - pos).magnitude < 12 && Sees(o.pos, pos)) o.Anger(); } }
        static bool Sees(Vector3 a, Vector3 b) { var v = b - a; float m = v.magnitude; int n = Mathf.CeilToInt(m / .5f); for (int i = 1; i < n; i++) if (Camps.Hides(a + v * (i / (float)n) + Vector3.up * 1.25f)) return false; return true; }
        void Stagger(float s) { st = "stun"; t = 0; dur = s; now = null; body.Play(FoeBody.Hit, .1f); }
        public override void Stun(float s) { if (!Alive || K.chief && Fight.Served) return; NetFoes.Did(this, 1, s, 0); /* NET-FOES */ if (k.po > 0) { if (K.chief) { po -= 9; if (po <= 0) Break(); return; } poise -= 60 * s; if (poise > 0) return; poise = k.po; } Stagger(s); }
        public override void Break() { po = Guard; poise = k.po; Stagger(4); Pops.Say(pos + Vector3.up * (k.h + .6f), "Guard broken", Pops.Good); Sfx.Play("metal"); Sfx.Play("boom", 1, .85f, pos); Fight.Shake(.7f); Fx.Shock(pos, 5, Fx.Gold); }
        public override void Parried(bool near) { if (!Alive) return; NetFoes.Did(this, 3, near ? 1 : 0, 0); /* NET-FOES */ openUntil = Fight.T + 1.9f; if (K.chief) { po -= near ? 44 : 34; if (po <= 0) { Break(); return; } } Stagger(near ? 1.8f : 1.1f); }
        public override void NetDie() { if (Alive) Die(); }
        // ---- NET-FOES: what the others need to know of him, and how he does what another game says ----
        public float NetFar; /* how far the one he aims at stands */ public string NetMode { get { return mode; } set { if (mode == value) return; if (value == "hunt") Anger(); else if (Alive) { mode = value; roam = 0; goal = den.c; } } } public int NetBlow { get { return now == null ? -1 : Array.IndexOf(K.blows, now); } } public CampBlow NetNow { get { return now; } } public float NetAt { get { return body.at; } }
        public void NetGo(int i, float at, bool early)
        {
            if (!Alive || i < 0 || i >= K.blows.Length) return; now = K.blows[i]; var f = body.R.f[now.film]; float first = now.at.Length > 0 ? now.at[0] : f.rel; at = Mathf.Clamp(at, 0, f.dur); if (early) at = Mathf.Min(at, first - .03f); st = "wind"; t = 0; speed = 0; hitN = 0; while (hitN < now.at.Length && now.at[hitN] < at - .25f) hitN++; warned = at > first; shot = now.at.Length == 0 && at > first + .25f; body.Play(now.film, .14f, at);
        }
        /// struck or stunned over there: the same here, until the other game says otherwise
        public void NetHurt(string s) { st = s; t = 0; dur = 99; now = null; body.Play(FoeBody.Hit, .1f); }
        void NetWalk(Hero P, float D, bool blind, ref float rate)
        {
            bool sees = mode != "hunt" && !blind && D < k.ag * (P.speed < 2.6f ? .7f : 1) && Mathf.Abs(P.pos.y - pos.y) < 4 && Sees(pos, P.pos); float v = NetFoes.March(this, sees); if (v > (K.walk + K.runs) * .5f) { body.Play(FoeBody.Run); rate *= K.stride * Mathf.Clamp(v / K.runs, .6f, 1.1f); } else if (v > .25f) { body.Play(FoeBody.Walk, .25f); rate *= Mathf.Clamp(v / K.walk, .6f, 1.5f); } else body.Play(FoeBody.Idle, .25f);
        }
        public override bool Hurt(float dmg, float yaw, float kb, float lift, bool big)
        {
            if (!Alive) return false; if (st == "stun") dmg *= 1.4f; if (openUntil > Fight.T) dmg *= 1.3f; if (markUntil > Fight.T) dmg *= markD; dmg = NetFoes.Hit(this, Mathf.Max(1, Mathf.Round(dmg * UnityEngine.Random.Range(.94f, 1.06f))), yaw, kb, lift, big); /* NET-FOES */ hp -= dmg; flash = .13f; if (onHurt != null && !NetFoes.Remote) onHurt(dmg); Wild.Stir();
            Pops.Say(pos + Vector3.up * (k.h + .35f + height), ((int)dmg).ToString(), big ? Pops.Big : Pops.Plain); var at = pos + Vector3.up * (k.h * .6f + height) - new Vector3(Mathf.Sin(yaw), 0, Mathf.Cos(yaw)) * r * .7f; if (NetFoes.Remote) NetFoes.Soft(at); else /* NET-FOES */ { Fx.Hit(at, yaw, big, Fight.P != null ? Fight.P.col : Fx.White); Sfx.Hit(big, at, K.heavy ? "grunt" : "skirm", hp <= 0); }
            vel += new Vector3(Mathf.Sin(yaw), 0, Mathf.Cos(yaw)) * kb * (K.chief ? .12f : K.heavy ? .3f : .8f); if (hp <= 0 && !NetFoes.Holds(this) /* NET-FOES */) { Die(); return true; } Call();
            if (K.chief) { if (st != "stun" && !Fight.Served) { po -= dmg * .33f / Mathf.Max(1, max / (2375f * Life)); if (po <= 0) Break(); } }
            else if (k.po > 0) { if (!Fight.Served) poise -= dmg * (big ? 1.4f : 1); if (poise <= 0) { poise = k.po; Stagger(1.1f); } }
            else { if (lift >= 2 && big && height <= .1f) vel.y = Mathf.Min(6, lift); if (st != "stun" && (big || st != "swing" && st != "wind" || UnityEngine.Random.value < .3f)) { st = "hurt"; t = 0; dur = big ? .62f : .36f; now = null; body.Play(FoeBody.Hit, .07f, big ? 0 : .06f); } }
            return true;
        }
        void Die() { st = "die"; t = 0; hp = 0; now = null; mode = "dead"; body.Play(FoeBody.Die, .12f); if (Fight.Lock == this) Fight.Lock = null; Fight.Stop(.05f); if (K.chief) { Fight.Shake(.8f); Sfx.Play("boom", .9f, .85f, pos); Fx.Burst(Chest, 40, Fx.Gold, 5, -4, 1); } else Fx.Burst(Chest, 12, Fx.White, 3, -2, .7f); Wild.Pay(den, this); }
        void Turn(float A, float s, float dt) { a += Mathf.Clamp(Mathf.DeltaAngle(a * Mathf.Rad2Deg, A * Mathf.Rad2Deg) * Mathf.Deg2Rad * (1 - Mathf.Exp(-s * dt)), -7 * dt, 7 * dt); }

        public override void Tick(float dt)
        {
            var P = Fight.P; clock += dt; t += dt; flash -= dt; float slow = slowUntil > Fight.T ? 1 - slowBy : 1; if (burnT > 0 && Alive) { burnT -= dt; burnN -= dt; if (burnN <= 0) { burnN = .5f; WarlockWays.Ember(this); Fight.Soft(() => Hurt(burnD * .5f * Hero.Hard, a + Mathf.PI, 0, 0, false)); } }
            var to = P.pos - pos; Jerry.Lure(this, ref to); /* JERRY */ to.y = 0; float D = Mathf.Max(.01f, to.magnitude), A = Yaw(to), v = 0, rate = slow; if (st != "stun") { if (k.po > 0) poise = Mathf.Min(k.po, poise + k.po * .04f * dt); if (K.chief) po = Mathf.Min(Guard, po + 2.5f * dt); } bool blind = P.down || Steed.Riding && D > 9; Vector3 before = pos; bool led = NetFoes.Led(this); /* NET-FOES: another game runs his mind */
            if (st == "die") { dead += dt; if (dead > body.R.f[FoeBody.Die].dur + 3.4f) { Remove(); return; } }
            else if (st == "stun" || st == "hurt")
            {
                if (st == "stun") { if (dur > 1.3f && body.at > .75f && t < dur - .4f) rate = 0; if (UnityEngine.Random.value < dt * 10) Fx.Burst(pos + Vector3.up * (k.h + .1f), 1, Fx.Gold, 1.5f, 1); } if (t > dur && height <= 0) { st = "move"; t = 0; if (mode == "home") mode = "hunt"; cool = Mathf.Max(cool, .3f); }
            }
            else if (now != null) { rate = now.rate * slow; Strike(P, D, A, dt); }
            else if (led) NetWalk(P, D, blind, ref rate); else if (passive) body.Play(FoeBody.Idle, .3f); else Think(P, to, D, A, blind, dt, ref v, ref rate);
            if (gone) return; speed = Mathf.Lerp(speed, v * slow, 1 - Mathf.Exp(-8 * dt)); if (st == "move" && Mathf.Abs(speed) > .05f) { float g = a + (detour > 0 ? side * 1.15f : 0); pos += new Vector3(Mathf.Sin(g), 0, Mathf.Cos(g)) * speed * dt; }
            var step = body.Tick(dt * rate); if (step.sqrMagnitude > 0) { float s = Mathf.Sin(a), c = Mathf.Cos(a), f = step.y; if (now != null && f > 0 && D < r + .55f) f = 0; pos += new Vector3(c * step.x + s * f, 0, -s * step.x + c * f); }
            pos += new Vector3(vel.x, 0, vel.z) * dt; float fr = Mathf.Exp(-6 * dt); vel.x *= fr; vel.z *= fr; if (height > 0 || vel.y > 0) { vel.y -= 20 * dt; height += vel.y * dt; if (height <= 0) { height = 0; vel.y = 0; Fx.Dust(pos, 4, 2, .5f); } }
            if (Alive && !led) foreach (var o in Fight.Foes) if (o != this && o.Alive) { var g = pos - o.pos; g.y = 0; float m = g.magnitude, w = r + o.r + .25f; if (m < w && m > .01f) pos += g / m * (w - m) * .3f; }
            if (Alive && !P.down && !led) { var g = pos - P.pos; g.y = 0; float m = g.magnitude, w = r + .32f; if (m < w && m > .01f && P.height < k.h) pos += g / m * (w - m) * .5f; }
            var keep = pos; Game.I.Keep(ref keep); pos = new Vector3(keep.x, Mathf.Abs(pos.y - keep.y) > 3 ? keep.y : Mathf.Lerp(pos.y, keep.y, 1 - Mathf.Exp(-14 * dt)), keep.z);
            // against a tent or a wall: a few steps round it
            if (st == "move" && v > .5f) { var g = pos - before; g.y = 0; stuck = g.magnitude < v * dt * .35f ? stuck + dt : Mathf.Max(0, stuck - dt); if (stuck > .3f) { stuck = 0; side = detour > -1 ? -side : side; detour = .8f; } } detour -= dt;
            float eye = Cam.C ? (Cam.C.transform.position - pos).magnitude : 20; beat++; bool cheap = !body.Seen && eye > 12 ? beat % 6 != 0 : eye > 45 && beat % 2 != 0; float sink_ = Mathf.Max(0, dead - body.R.f[FoeBody.Die].dur - 2.4f) * k.h * .4f; sunk = Mathf.MoveTowards(sunk, sink, dt * 1.5f); sink = 0;
            body.Pose(pos + Vector3.up * (height - sink_ - sunk) + (flash > 0 ? UnityEngine.Random.insideUnitSphere * .025f : Vector3.zero), a, eye, cheap); float fl = Mathf.Clamp01(flash / .13f); if (fl > 0) body.Flash(Color.white, fl * .6f); else if (openUntil > Fight.T && Alive) body.Flash(Fx.Teal, .25f); else if (slow < 1 && Alive) body.Flash(Fx.Ice, .22f); else body.Flash(Color.white, 0);
        }

        void Think(Hero P, Vector3 to, float D, float A, bool blind, float dt, ref float v, ref float rate)
        {
            if (mode == "home" || mode == "back")
            {
                if (mode == "home" && !blind && D < k.ag * (P.speed < 2.6f ? .7f : 1) && Mathf.Abs(P.pos.y - pos.y) < 4 && Sees(pos, P.pos)) { Call(); return; }
                hp = Mathf.Min(max, hp + max * (mode == "back" ? .25f : .08f) * dt); var g = goal - pos; g.y = 0; float m = g.magnitude;
                if (mode == "back") { goal = den.c; if (m < 1.2f || (roam += dt) > 20) { mode = "home"; roam = 0; wait = 2; } else { Turn(Yaw(g), 6, dt); v = K.runs; body.Play(FoeBody.Run); rate = K.stride; } return; }
                if (wait > 0) { wait -= dt; body.Play(FoeBody.Idle, .3f); if ((goal - den.c).sqrMagnitude < .1f) Turn(home, 2, dt); if (wait <= 0) { goal = UnityEngine.Random.value < .35f ? den.c : den.c + Quaternion.Euler(0, UnityEngine.Random.value * 360, 0) * Vector3.forward * k.rm * Mathf.Sqrt(UnityEngine.Random.value); roam = 0; } }
                else if (m < .4f || (roam += dt) > 9) wait = UnityEngine.Random.Range(4f, 12f); else { Turn(Yaw(g), 4, dt); v = K.walk; body.Play(FoeBody.Walk, .25f); } return;
            }
            Wild.Fought = Mathf.Max(Wild.Fought, Fight.T - 8); leash = D > 32 || (pos - den.c).magnitude > 55 ? leash + dt : 0; if (P.down || leash > 3 || Steed.Riding && D > 22) { mode = "back"; roam = 0; return; }
            cool -= dt; int busy = 0; foreach (var f in Fight.Foes) { var o = f as CampFoe; if (f != this && (f.atk != null || o != null && o.now != null)) busy++; } if (K.shoots != null && (look -= dt) <= 0) { look = .25f; var l = new Vector3(to.z, 0, -to.x) / D * .3f; clear = Sees(pos + l, P.pos + l) && Sees(pos - l, P.pos - l); } bool see = K.shoots == null || clear || D < 3.2f; /* right before him he needs no clear line */ float near = cool < -1.2f && K.shoots != null ? 99 : 0; /* whom one does not let step back throws where he stands */
            if (cool <= 0 && see && (busy < 2 || K.chief))
            {
                float sum = 0; foreach (var b in K.blows) if (D - .35f < b.far && D + near > b.run) sum += b.w; if (sum > 0) { float x = UnityEngine.Random.value * sum; foreach (var b in K.blows) if (D - .35f < b.far && D + near > b.run && (x -= b.w) <= 0) { now = b; break; } if (now != null) { st = "wind"; t = 0; hitN = 0; warned = shot = false; body.Play(now.film, .14f); speed = 0; return; } }
            }
            float pref = K.shoots != null ? 10 : busy >= 2 && !K.chief ? 3.6f : K.pref; Turn(A, detour > 0 ? 3 : 8, dt); if (K.shoots != null && D < 5 && (cool > .3f || Array.TrueForAll(K.blows, b => D <= b.run))) { v = -K.walk; body.Play(FoeBody.Walk); rate = -1; }
            else if (D > pref + .3f || !see) { bool run = D > pref + 1.4f || !see; v = run ? K.runs : K.walk; body.Play(run ? FoeBody.Run : FoeBody.Walk); if (run) rate *= K.stride * Mathf.Clamp(Mathf.Abs(speed) / K.runs, .6f, 1.1f); } else body.Play(FoeBody.Idle, .22f);
        }

        // the film strikes: one warning before the first blow, each blow at its own moment
        void Strike(Hero P, float D, float A, float dt)
        {
            bool led = NetFoes.Led(this); if (!led) NetFar = D; /* NET-FOES */ float x = body.at, first = now.at.Length > 0 ? now.at[0] : body.R.f[now.film].rel, last = now.at.Length > 0 ? now.at[now.at.Length - 1] : first; if (hitN < now.at.Length || !shot && now.at.Length == 0) { float next = now.at.Length > 0 ? now.at[hitN] : first; if (x < next - .14f && !led) Turn(A, hitN > 0 ? 4 : 7, dt); }
            if (!warned && x > first - .34f * now.rate) { warned = true; Fx.Flash(pos + Vector3.up * (k.h + .15f), .7f + k.h * .2f, now.un ? Fx.Gold : new Color(1, .35f, .3f)); Sfx.Play(now.un ? "warnun" : "warn", .8f, 1, pos); }
            if (now.at.Length == 0) { if (!shot && x >= first) { shot = true; st = "swing"; CampFoes.Shoot(this, body, P, now); } }
            else while (now != null && hitN < now.at.Length && x >= now.at[hitN])
            {
                hitN++; st = "swing"; Sfx.Play("whoosh", .8f, K.heavy ? .85f : 1.1f, pos); if (K.heavy && now.big) { var q = pos + new Vector3(Mathf.Sin(a), 0, Mathf.Cos(a)) * now.R * .75f; Fx.Dust(q, 12, 4.5f); Fight.Shake(.25f); Sfx.Play("big", .6f, 1, q); }
                if (D - .35f < now.R && P.height < k.h * .8f && Mathf.Abs(Mathf.DeltaAngle(a * Mathf.Rad2Deg, A * Mathf.Rad2Deg)) * Mathf.Deg2Rad < now.arc / 2 + .15f) { P.TakeHit(now.dmg * Wild.Gap(k.lv), pos, now.un, this, now.big); Wild.Stir(); }
            }
            if (now == null) return; if (x > last + .15f) st = "rec"; if (body.Over) { now = null; st = "move"; t = 0; cool = UnityEngine.Random.Range(.7f, 1.7f) * (K.chief ? .6f : 1); body.Play(FoeBody.Idle, .22f); }
        }
    }

    // ---- who wakes where, and what flies ----
    public class CampFoes : MonoBehaviour
    {
        public static bool Wanted = true; class Post { public Den den; public CampKind K; public float yaw; public bool once; } class Fly { public Transform g; public Vector3 p, v, at; public float t, life, grav, dmg; public string kind; public CampFoe by; }
        static CampFoes I; readonly List<Post> posts = new List<Post>(); readonly List<Fly> air = new List<Fly>(); bool read, busy; float look; public static int Awake_ { get { int n = 0; if (I) foreach (var p in I.posts) if (p.den.f != null) n++; return n; } } public static int All { get { return I ? I.posts.Count : 0; } }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void Anew() { I = null; FoeBody.Forget(); }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)] static void Begin() { if (I || Application.isBatchMode) return; var g = new GameObject("Camp foes"); DontDestroyOnLoad(g); I = g.AddComponent<CampFoes>(); }

        static WildK W(string n, int lv, int hp, int xp, float h, float r, int po, int m0, int m1, float ag, int res, string ld) { return new WildK { n = n, m = "camp", lv = lv, hp = hp, xp = xp, h = h, s = h * .75f, r = r, po = po, m0 = m0, m1 = m1, ag = ag, res = res, ld = ld.Split(','), rm = 3.6f, at = new WildAt[0], v = 5 }; }
        static CampBlow B(int film, float dmg, float R, float arc, float far, float run, bool big, params float[] at) { return new CampBlow { film = film, dmg = dmg, R = R, arc = arc, far = far, run = run, big = big, at = at }; }
        public static readonly Dictionary<string, CampKind> Kinds = Make();
        static Dictionary<string, CampKind> Make()
        {
            var L = new List<CampKind>
            {
                new CampKind { id = "sword", walk = 1.49f, runs = 5.2f, k = W("Bandit swordsman", 6, 680, 86, 1.80f, .40f, 0, 3, 8, 13, 150, "bread 0.4 2,leather 0.35 1,iron 0.3 1"), blows = new[] { B(3, 13, 1.9f, 2.2f, 1.9f, 0, false, .72f), B(4, 19, 1.8f, 1.5f, 1.8f, 0, true, 1.2f) } },
                new CampKind { id = "archer", walk = 1.61f, runs = 5.2f, shoots = "arrow", k = W("Bandit archer", 6, 520, 84, 1.74f, .38f, 0, 3, 8, 19, 150, "feather 0.7 3,wood 0.5 2,leather 0.25 1"), blows = new[] { B(3, 12, 0, 0, 24, 0, false), B(4, 18, 0, 0, 24, 0, true) } },
                new CampKind { id = "brute", walk = 1.79f, runs = 4.9f, heavy = true, pref = 2.2f, k = W("Bandit brute", 7, 1900, 205, 2.10f, .62f, 270, 9, 18, 12, 300, "roast 0.6 2,bar 0.5 2,leather 0.8 2"), blows = new[] { B(3, 21, 2.2f, 1.7f, 2.2f, 0, true, 1.2f), B(4, 25, 2.5f, 2.6f, 2.4f, 0, true, 1.0f) } },
                new CampKind { id = "thief", walk = 1.54f, runs = 5.6f, k = W("Bandit cutthroat", 6, 540, 88, 1.78f, .36f, 0, 5, 11, 13, 150, "tonic 0.2 1,pelt 0.4 1,leather 0.3 1"), blows = new[] { B(3, 7, 1.8f, 1.9f, 1.8f, 0, false, .67f, 1.1f, 1.53f, 2.0f), B(4, 12, 1.9f, 2.0f, 3.6f, 1.2f, false, 1.24f, 1.5f) } },
                new CampKind { id = "leader", walk = 1.66f, runs = 5.4f, heavy = true, chief = true, pref = 2.1f, k = W("Bandit leader", 8, 4200, 480, 1.98f, .50f, 380, 28, 45, 13, 900, "bar 1 3,leather 1 3,tonic 1 2,elixir 0.4 1"), blows = new[] { B(3, 16, 2.1f, 2.2f, 3.4f, 0, false, .77f, 1.53f, 2.23f), B(4, 24, 2.1f, 2.6f, 2.6f, 0, true, .9f, 2.17f) } },
                new CampKind { id = "miner", walk = .92f, runs = 3.9f, pref = 1.7f, k = W("Kobold miner", 4, 400, 44, 1.40f, .36f, 0, 2, 5, 11, 150, "iron 0.8 2,claw 0.3 1"), blows = new[] { B(3, 11, 1.8f, 1.6f, 1.7f, 0, false, 1.55f), B(4, 15, 1.6f, 1.5f, 1.5f, 0, true, 1.2f) } },
                new CampKind { id = "guard", walk = 1.19f, runs = 4.3f, heavy = true, pref = 1.9f, k = W("Tunnel guard", 5, 980, 96, 1.65f, .48f, 170, 5, 10, 13, 180, "iron 0.8 3,bar 0.3 1,claw 0.4 1"), blows = new[] { B(3, 14, 1.95f, 2.3f, 1.9f, 0, true, .64f), B(4, 12, 1.7f, 1.8f, 1.7f, 0, true, 1.0f) } },
                new CampKind { id = "slinger", walk = 1.12f, runs = 4.2f, shoots = "stone", k = W("Kobold slinger", 4, 320, 44, 1.50f, .36f, 0, 2, 5, 18, 150, "iron 0.4 1,claw 0.4 1,hide 0.3 1"), blows = new[] { B(3, 11, 0, 0, 20, 0, false), B(4, 9, 0, 0, 20, 0, false) } },
                new CampKind { id = "bomber", walk = .82f, runs = 3.7f, shoots = "bomb", k = W("Kobold bomb thrower", 5, 380, 58, 1.45f, .38f, 0, 3, 7, 16, 150, "iron 0.6 2,ember 0.12 1,claw 0.3 1"), blows = new[] { B(3, 17, 0, 0, 13, 2.5f, true), B(4, 17, 0, 0, 13, 2.5f, true) } },
                new CampKind { id = "boss", walk = 1.47f, runs = 4.9f, heavy = true, chief = true, pref = 2.5f, k = W("Kobold mine boss", 6, 2900, 310, 2.20f, .62f, 300, 20, 34, 13, 900, "bar 1 3,iron 1 5,claw 1 3"), blows = new[] { B(3, 23, 2.8f, 1.6f, 2.7f, 0, true, 1.56f), B(4, 26, 2.5f, 2.6f, 2.4f, 0, true, 1.43f) } },
                // ---- the five camps of 1 January ----
                new CampKind { id = "po_skin", walk = 1.55f, runs = 5.56f, stride = 1f, k = W("Poacher skinner", 8, 900, 112, 1.88f, 0.38f, 0, 4, 10, 13, 150, "hide 0.5 2,leather 0.4 1,meat 0.4 1"), blows = new[] { B(3, 7, 1.8f, 1.9f, 1.8f, 0f, false, 0.67f, 1.1f, 1.53f, 2f).Pace(1.2f), B(4, 12, 1.9f, 2f, 3.6f, 1.2f, false, 1.24f, 1.52f) } },
                new CampKind { id = "po_axe", walk = 1.69f, runs = 5.6f, stride = 0.93f, shoots = "hatchet", k = W("Poacher huntress", 8, 720, 112, 1.85f, 0.38f, 0, 4, 10, 18, 150, "pelt 0.5 2,deerskin 0.4 1,wood 0.3 1"), blows = new[] { B(3, 12, 0f, 0f, 18f, 2.2f, false).Pace(1.15f), B(4, 12, 1.8f, 2f, 1.8f, 0f, false, 0.62f) } },
                new CampKind { id = "po_net", walk = 1.48f, runs = 4.93f, stride = 1f, shoots = "bola", k = W("Poacher trapper", 8, 720, 112, 1.75f, 0.38f, 0, 4, 10, 17, 150, "leather 0.5 1,claw 0.4 2,tonic 0.15 1"), blows = new[] { B(3, 10, 0f, 0f, 16f, 0f, false), B(4, 12, 0f, 0f, 16f, 0f, false) } },
                new CampKind { id = "po_brute", walk = 1.72f, runs = 5.6f, stride = 0.933f, heavy = true, pref = 2.2f, k = W("Bear wrestler", 9, 1800, 216, 2.1f, 0.62f, 220, 9, 18, 13, 240, "bearhide 0.6 1,claw 0.8 3,bar 0.4 2"), blows = new[] { B(3, 21, 2.3f, 1.7f, 2.3f, 0f, true, 1.2f).Pace(1.15f), B(4, 24, 2.6f, 1.6f, 2.6f, 0f, true, 1.55f).Pace(1.2f) } },
                new CampKind { id = "po_boss", walk = 1.81f, runs = 5.8f, stride = 0.967f, heavy = true, chief = true, pref = 2.3f, k = W("Hunt master", 10, 4300, 500, 2.3f, 0.55f, 380, 30, 50, 13, 900, "bearhide 1 2,greatantler 0.5 1,tonic 1 2,elixir 0.4 1"), blows = new[] { B(3, 20, 2.7f, 1f, 2.7f, 0f, true, 0.83f, 1.77f).Pace(1.05f), B(4, 20, 2.3f, 2.6f, 3.4f, 0f, true, 1f, 2.06f) } },
                new CampKind { id = "gn_axe", walk = 1.6f, runs = 5.6f, stride = 0.921f, pref = 2f, k = W("Gnoll raider", 10, 1120, 140, 2.05f, 0.44f, 0, 5, 12, 13, 150, "claw 0.5 2,leather 0.4 1,iron 0.3 1"), blows = new[] { B(3, 17, 2.4f, 1.5f, 2.4f, 0f, true, 1.55f).Pace(1.2f), B(4, 12, 2.2f, 3.2f, 2.2f, 0f, false, 0.62f, 1.12f) } },
                new CampKind { id = "gn_bone", walk = 1.71f, runs = 5.6f, stride = 0.952f, shoots = "bone", k = W("Gnoll bone thrower", 10, 900, 140, 1.9f, 0.42f, 0, 5, 12, 18, 150, "claw 0.4 2,hide 0.4 1,meat 0.4 2"), blows = new[] { B(3, 13, 0f, 0f, 18f, 0f, false).Pace(1.1f), B(4, 13, 0f, 0f, 18f, 0f, false) } },
                new CampKind { id = "gn_claw", walk = 1.71f, runs = 5.6f, stride = 0.924f, k = W("Gnoll huntress", 10, 1120, 140, 2.05f, 0.42f, 0, 5, 12, 13, 150, "claw 0.6 2,pelt 0.4 2,tonic 0.15 1"), blows = new[] { B(3, 8, 1.9f, 2.1f, 1.9f, 0f, false, 0.72f, 1.3f, 1.5f, 1.92f), B(4, 10, 2f, 2.1f, 3.2f, 0f, false, 0.7f, 1.2f, 1.8f) } },
                new CampKind { id = "gn_brute", walk = 1.93f, runs = 5.6f, stride = 0.824f, heavy = true, pref = 2.5f, k = W("Gnoll skull crusher", 11, 2200, 264, 2.25f, 0.68f, 260, 11, 22, 13, 240, "bar 0.5 2,claw 0.8 3,hide 0.8 2"), blows = new[] { B(3, 25, 3f, 1.5f, 3f, 0f, true, 1.55f).Pace(1.15f), B(4, 23, 2.9f, 2.7f, 2.9f, 0f, true, 1f) } },
                new CampKind { id = "gn_boss", walk = 2.1f, runs = 5.8f, stride = 0.75f, heavy = true, chief = true, pref = 2.8f, k = W("Gnoll warlord", 12, 5160, 600, 2.6f, 0.72f, 460, 36, 60, 13, 900, "bar 1 3,claw 1 4,hide 1 3,elixir 0.5 1"), blows = new[] { B(3, 21, 3.1f, 2.6f, 3.9f, 0f, true, 1f, 2.05f), B(4, 27, 3.2f, 2.2f, 3.2f, 0f, true, 1.03f) } },
                new CampKind { id = "li_spear", walk = 1.59f, runs = 5.15f, stride = 1f, pref = 2.3f, k = W("Lizardfolk warrior", 12, 1340, 168, 2.05f, 0.44f, 0, 6, 14, 13, 150, "hide 0.5 2,claw 0.4 1,iron 0.3 1"), blows = new[] { B(3, 13, 2.7f, 1f, 2.7f, 0f, false, 0.87f, 1.77f), B(4, 11, 2.4f, 2.6f, 2.4f, 0f, false, 0.42f, 1.15f).Pace(0.9f) } },
                new CampKind { id = "li_jav", walk = 1.51f, runs = 5.4f, stride = 1f, shoots = "javelin", k = W("Lizardfolk hunter", 12, 1080, 168, 1.8f, 0.4f, 0, 6, 14, 19, 150, "hide 0.4 1,claw 0.4 2,wood 0.4 2"), blows = new[] { B(3, 14, 0f, 0f, 20f, 2.6f, false).Pace(1.1f), B(4, 13, 2.2f, 1f, 2.2f, 0f, false, 0.83f) } },
                new CampKind { id = "li_shaman", walk = 1.48f, runs = 5.27f, stride = 1f, shoots = "water", k = W("Water shaman", 13, 1160, 182, 2f, 0.42f, 0, 6, 15, 18, 150, "tonic 0.3 2,claw 0.4 1,ember 0.1 1"), blows = new[] { B(3, 12, 0f, 0f, 18f, 0f, false), B(4, 17, 0f, 0f, 18f, 0f, true).Pace(1.15f) } },
                new CampKind { id = "li_shell", walk = 1.58f, runs = 5.36f, stride = 1f, heavy = true, pref = 1.9f, k = W("Shell guard", 13, 2600, 312, 2f, 0.58f, 310, 13, 26, 13, 240, "bar 0.5 2,hide 0.8 2,iron 0.6 3"), blows = new[] { B(3, 17, 2f, 2.3f, 2f, 0f, true, 0.62f), B(4, 15, 1.9f, 1.8f, 1.9f, 0f, true, 1f) } },
                new CampKind { id = "li_boss", walk = 2.3f, runs = 5.8f, stride = 0.753f, heavy = true, chief = true, pref = 3.1f, k = W("Lizard king", 14, 6020, 700, 2.9f, 0.85f, 530, 42, 70, 13, 900, "bar 1 3,hide 1 4,claw 1 3,elixir 0.6 1"), blows = new[] { B(3, 27, 3.6f, 2.7f, 3.6f, 0f, true, 0.98f), B(4, 30, 3.8f, 1.4f, 3.8f, 0f, true, 1.55f).Pace(1.15f) } },
                new CampKind { id = "cu_blade", walk = 1.54f, runs = 5.5f, stride = 1f, k = W("Spider acolyte", 15, 1680, 210, 1.8f, 0.36f, 0, 7, 17, 13, 150, "tonic 0.3 1,ember 0.15 1,leather 0.3 1"), blows = new[] { B(3, 8, 1.8f, 2.1f, 1.8f, 0f, false, 0.72f, 1.3f, 1.5f, 1.92f), B(4, 14, 1.9f, 2f, 3.6f, 1.2f, false, 1.25f, 1.52f) } },
                new CampKind { id = "cu_venom", walk = 1.45f, runs = 5.02f, stride = 1f, shoots = "venom", k = W("Venom brewer", 15, 1340, 210, 1.75f, 0.38f, 0, 7, 17, 17, 150, "tonic 0.5 2,elixir 0.1 1,ember 0.15 1"), blows = new[] { B(3, 18, 0f, 0f, 14f, 2.5f, true), B(4, 18, 0f, 0f, 14f, 2.5f, true) } },
                new CampKind { id = "cu_weaver", walk = 1.64f, runs = 5.6f, stride = 0.964f, shoots = "web", k = W("Web witch", 15, 1340, 210, 1.85f, 0.38f, 0, 7, 17, 18, 150, "tonic 0.3 1,ember 0.25 1,feather 0.3 2"), blows = new[] { B(3, 17, 0f, 0f, 18f, 0f, true).Pace(1.2f), B(4, 12, 0f, 0f, 18f, 0f, false) } },
                new CampKind { id = "cu_guard", walk = 1.81f, runs = 5.6f, stride = 0.881f, heavy = true, pref = 2.3f, k = W("Temple guard", 16, 3200, 384, 2.1f, 0.48f, 380, 16, 32, 13, 240, "bar 0.6 2,iron 0.7 3,tonic 0.3 1"), blows = new[] { B(3, 15, 2.5f, 2.6f, 2.5f, 0f, false, 0.42f, 1.15f).Pace(0.9f), B(4, 25, 2.6f, 2.2f, 2.6f, 0f, true, 1.03f) } },
                new CampKind { id = "cu_boss", walk = 1.9f, runs = 4.2f, stride = 1.235f, heavy = true, chief = true, bolt = "web", pref = 2f, k = W("High priestess", 17, 7310, 850, 2.3f, 0.5f, 650, 51, 85, 15, 900, "bar 1 3,ember 1 2,elixir 1 1,tonic 1 3"), blows = new[] { B(3, 18, 2.2f, 2.6f, 2.2f, 0f, true, 0.42f, 1.15f).Pace(0.9f), B(4, 20, 0f, 0f, 18f, 4f, true) } },
                new CampKind { id = "og_club", walk = 2.1f, runs = 5.6f, stride = 0.875f, heavy = true, pref = 2.5f, k = W("Ogre bruiser", 18, 3600, 432, 2.6f, 0.78f, 430, 18, 36, 13, 240, "bar 0.6 2,meat 0.8 3,hide 0.6 2"), blows = new[] { B(3, 27, 3f, 1.5f, 3f, 0f, true, 1.55f).Pace(1.15f), B(4, 25, 2.6f, 1.9f, 2.6f, 0f, true, 1.2f).Pace(1.1f) } },
                new CampKind { id = "og_cook", walk = 2.11f, runs = 5.6f, stride = 0.909f, heavy = true, pref = 2.2f, k = W("Ogre camp cook", 18, 3600, 432, 2.5f, 0.8f, 430, 18, 36, 13, 240, "roast 1 3,meat 1 3,iron 0.5 3"), blows = new[] { B(3, 24, 2.5f, 2f, 2.5f, 0f, true, 1.22f).Pace(1.15f), B(4, 26, 2.6f, 2.6f, 2.6f, 0f, true, 1f) } },
                new CampKind { id = "og_rock", walk = 2.1f, runs = 5.6f, stride = 0.875f, heavy = true, shoots = "boulder", k = W("Ogre boulder thrower", 18, 3600, 432, 2.6f, 0.78f, 430, 18, 36, 20, 240, "iron 1 5,bar 0.4 2,hide 0.5 2"), blows = new[] { B(3, 28, 0f, 0f, 20f, 4f, true), B(4, 28, 0f, 0f, 20f, 4f, true) } },
                new CampKind { id = "og_guard", walk = 2.4f, runs = 5.6f, stride = 0.789f, heavy = true, pref = 2.7f, k = W("Ogre gate guard", 19, 3800, 456, 2.8f, 0.82f, 460, 19, 38, 13, 240, "bar 0.8 3,hide 0.8 2,iron 0.8 4"), blows = new[] { B(3, 30, 3.3f, 1.5f, 3.3f, 0f, true, 1.55f).Pace(1.15f), B(4, 27, 2.9f, 2.4f, 2.9f, 0f, true, 1.43f).Pace(1.1f) } },
                new CampKind { id = "og_chief", walk = 2.21f, runs = 5.8f, stride = 0.806f, heavy = true, chief = true, pref = 3.1f, k = W("Ogre chief", 20, 8600, 1000, 3.4f, 1f, 760, 60, 100, 13, 900, "bar 1 5,bearhide 1 2,elixir 1 2,ember 0.5 1"), blows = new[] { B(3, 32, 3.4f, 2.4f, 4.2f, 0f, true, 1f), B(4, 35, 3.8f, 2.6f, 3.8f, 0f, true, 0.98f) } }
            };
            foreach (var b in new[] { L[2].blows[0], L[2].blows[1], L[3].blows[0], L[4].blows[0], L[4].blows[1], L[5].blows[0], L[7].blows[0], L[9].blows[1] }) b.rate = 1.2f; L[1].blows[0].rate = 1.25f; L[1].blows[1].rate = 1.4f; L[1].blows[1].w = .5f; var D = new Dictionary<string, CampKind>(); foreach (var q in L) D[q.id] = q; return D;
        }

        /// every den of the camps, in the order of foes.txt: the same in every game. NET-FOES
        public static List<Den> Dens() { var o = new List<Den>(); if (!I || !Isle.I || Wild.Dens.Count == 0) return o; if (!I.read) I.Read(); foreach (var p in I.posts) o.Add(p.den); return o; } public static int Stamp { get; private set; }
        void Read()
        {
            read = true; Stamp++; if (!Wanted || !Camps.On) return; CampZones.Scale(Kinds); var ta = Resources.Load<TextAsset>("SpireCamps/foes/foes"); if (!ta) { Debug.LogWarning("Spire: SpireCamps/foes/foes is missing, the camps stay empty"); return; }
            foreach (var l in ta.text.Split('\n')) { var w = l.Trim().Split(' '); CampKind K; if (w.Length < 5 || !Kinds.TryGetValue(w[1], out K)) continue; Func<int, float> f = i => float.Parse(w[i], System.Globalization.CultureInfo.InvariantCulture); var c = new Vector3(f(2), 0, f(3)); c.y = Isle.I.Floor(c.x, c.z); posts.Add(new Post { K = K, yaw = f(4) * Mathf.Deg2Rad, den = new Den { k = K.k, c = c } }); }
            // animals of the wood whose place a camp took
            foreach (var d in Wild.Dens) foreach (var s in Camps.All) { float a, b; if (s.In(d.c.x, d.c.z, out a, out b) && new Vector2(d.c.x - s.x, d.c.z - s.z).magnitude < 42 * s.size) d.back = 1e9f; }
        }
        IEnumerator Bring(string id) { busy = true; var e = FoeBody.Fetch(id); while (true) { bool on; try { on = e.MoveNext(); } catch (Exception x) { Debug.LogException(x); break; } if (!on) break; yield return e.Current; } busy = false; }
        void Update()
        {
            if (!Isle.I || Fight.P == null) { if (posts.Count > 0 || read) { posts.Clear(); air.Clear(); read = false; } return; } bool on = Wild.On && !Cave.On && Game.Now == Mode.City; if (!read) { if (Wild.Dens.Count == 0) return; Read(); }
            if (!on) { foreach (var p in posts) if (p.den.f != null) { if (!p.den.f.gone) p.den.f.Remove(); p.den.f = null; } foreach (var f in air) if (f.g) Destroy(f.g.gameObject); air.Clear(); return; }
            if ((look -= Time.deltaTime) > 0) return; look = .2f; var me = Fight.P.pos; Post first = null; float best = 70 * 70; foreach (var p in posts)
            {
                var d = p.den; float x = d.c.x - me.x, z = d.c.z - me.z, D = x * x + z * z; if (D < 240 * 240 && !busy && !FoeBody.Asked(p.K.id)) StartCoroutine(Bring(p.K.id));
                if (d.f != null) { var f = d.f; if (f.gone || !Fight.Foes.Contains(f)) { if (!f.gone) f.Remove(); d.f = null; } else { x = f.pos.x - me.x; z = f.pos.z - me.z; if (f.Alive && x * x + z * z > 92 * 92) { f.Remove(); Fight.Foes.Remove(f); if (Fight.Lock == f) Fight.Lock = null; d.f = null; p.once = false; } } }
                else if (D < best && Time.time > d.back && (!p.once || D > 24 * 24) && FoeBody.Get(p.K.id) != null) { best = D; first = p; }
            }
            if (first != null) { first.once = true; var f = new CampFoe(first.K, first.den, FoeBody.Get(first.K.id), transform, first.yaw); first.den.f = f; Fight.Foes.Add(f); look = .06f; }
        }

        // ---- arrows, stones, bombs, and what the others throw ----
        static readonly Color Venom = new Color(.52f, .9f, .25f), Stone_ = new Color(.78f, .7f, .58f); static bool Lobbed(string k) { return k == "bomb" || k == "venom" || k == "boulder"; }
        public static void Shoot(CampFoe by, FoeBody b, Hero P, CampBlow w)
        {
            if (!I || b.R.shot == null) return; var g = FoeBody.Loose(b.R, I.transform).transform; var f = new Fly { g = g, by = by, kind = by.K.shoots ?? by.K.bolt, dmg = w.dmg * Wild.Gap(by.K.k.lv), p = b.Muzzle }; Vector3 mark = P.pos; bool led = NetFoes.Led(by); if (led) { mark = by.pos + new Vector3(Mathf.Sin(by.a), 0, Mathf.Cos(by.a)) * Mathf.Max(1, by.NetFar); if (new Vector2(mark.x - P.pos.x, mark.z - P.pos.z).magnitude < 1.5f) { led = false; mark = P.pos; } else mark.y = Wild.Y(mark.x, mark.z); } /* NET-FOES: he aims at whoever the other game says */ Vector3 to = mark + Vector3.up * (1.1f + (led ? 0 : P.height)); var flat = to - f.p; flat.y = 0; float D = Mathf.Max(1, flat.magnitude);
            // he shoots where he looks: whoever steps aside is missed
            var way = new Vector3(Mathf.Sin(by.a), 0, Mathf.Cos(by.a)); float off = Mathf.Abs(Mathf.DeltaAngle(by.a * Mathf.Rad2Deg, Mathf.Atan2(flat.x, flat.z) * Mathf.Rad2Deg)); if (off < 25) way = flat / D;
            if (Lobbed(f.kind)) { float T = Mathf.Clamp(.55f + D * .05f, .7f, 1.15f); f.at = off < 25 ? mark : by.pos + way * Mathf.Min(D, 8); f.at.y = Wild.Y(f.at.x, f.at.z) + .1f; f.grav = 14; f.life = T; var h = f.at - f.p; f.v = new Vector3(h.x / T, h.y / T + f.grav * T / 2, h.z / T); Sfx.Play("whoosh", .7f, 1.3f, f.p); }
            else { float s = f.kind == "arrow" ? 25 : f.kind == "javelin" ? 23 : 18; f.v = way * s; f.grav = f.kind == "arrow" ? 1.5f : 4; float T = D / s; f.v.y = (to.y - f.p.y) / T + f.grav * T / 2; f.life = 1.7f; Sfx.Play("whoosh", .8f, f.kind == "arrow" ? 1.6f : 1.35f, f.p); } g.position = f.p; I.air.Add(f);
        }
        void LateUpdate()
        {
            var P = Fight.P; if (P == null || Hud.Paused) return; float dt = Mathf.Min(Time.deltaTime, .05f) * (Fight.stop > 0 ? .08f : 1); if (dt <= 0) return; for (int i = air.Count - 1; i >= 0; i--)
            {
                var f = air[i]; f.t += dt; var was = f.p; f.v.y -= f.grav * dt; f.p += f.v * dt; bool end = f.t > f.life; if (f.g) f.g.SetPositionAndRotation(f.p, f.kind == "arrow" ? Quaternion.FromToRotation(Vector3.left, f.v.normalized) : f.kind == "javelin" ? Quaternion.FromToRotation(Vector3.up, f.v.normalized) : f.kind == "boulder" ? Quaternion.Euler(f.t * 260, f.t * 90, 0) : Quaternion.Euler(f.t * 700, f.t * 330, 0)); float floor = Wild.Y(f.p.x, f.p.z);
                if (Lobbed(f.kind))
                {
                    bool fire = f.kind == "bomb"; var tint = fire ? Fx.Fire : f.kind == "venom" ? Venom : Stone_; float R = f.kind == "boulder" ? 2.6f : 2.3f; float q = Mathf.Clamp01(f.t / f.life); var g = f.at; g.y += .05f; Fx.Ring(g, 0, R * q, tint, .10f, .38f, false); Fx.Ring(g, R - .08f, R, Fx.Gold, .8f, .8f); if (UnityEngine.Random.value < dt * (f.kind == "boulder" ? 8 : 40)) Fx.Burst(f.p, 1, tint, .8f, 0, .35f, .05f);
                    if (end) { Fx.Shock(f.at, R * 1.25f, tint, .4f); Fx.Burst(f.at + Vector3.up * .4f, 26, tint, 7, 4, .6f, .1f); Fx.Dust(f.at, 12, 5, 1); if (f.kind != "boulder") Fx.Flash(f.at + Vector3.up * .6f, 1.8f, tint); Sfx.Play(f.kind == "boulder" ? "big" : "boom", .8f, f.kind == "venom" ? 1.5f : 1.1f, f.at); Fight.Shake(.35f); var d = P.pos - f.at; float h = Mathf.Abs(d.y); d.y = 0; if (d.magnitude < R + .2f && P.height < 1.3f && h < 2.5f) { P.TakeHit(f.dmg, f.at, true, null, true); Wild.Stir(); } }
                }
                else
                {
                    Fx.Strip(was, f.p - f.v * .03f, .035f, .01f, Fx.White, .35f, 0); var c = P.pos + Vector3.up * (1.05f + P.height); var ab = f.p - was; float u = Mathf.Clamp01(Vector3.Dot(c - was, ab) / Mathf.Max(1e-6f, ab.sqrMagnitude)); var h = was + ab * u - c; if (!end && new Vector2(h.x, h.z).magnitude < .5f && Mathf.Abs(h.y) < 1.05f) { int r = P.TakeHit(f.dmg, f.p - f.v * .1f, false, null, false); Wild.Stir(); if (r != 0) { end = true; Fx.Burst(f.p, 6, r == 2 ? Fx.Teal : Fx.White, 3); } }
                    if (!end && (f.p.y < floor + .04f || Camps.Hides(f.p))) { end = true; Fx.Dust(f.p, 3, 1.5f, .4f); }
                }
                if (end) { if (f.g) Destroy(f.g.gameObject); air.RemoveAt(i); }
            }
        }
    }
}
