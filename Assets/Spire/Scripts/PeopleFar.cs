// People who stand further off get a simpler body (Owen, 30 December: the people of the city cost too many pictures a second). A person near the eye has more than a hundred thousand triangles, and each is drawn several times over: for the picture, the outline and the shadows.
// From some metres on nobody can see them. So points that lie closer together than about one and a half dots of the screen are drawn as one. Nothing has to be made beforehand: the simpler body is worked out beside the game from the finer one,
// once for each kind of body, outfit, helmet and hair, and holds the same bones, so that everybody goes on moving as before. The hero always keeps the fine one.
// Three steps: from 5.5 metres (for rooms; the three nearest before the eye stay fine there), from 10 and from 24. And from 16 metres, where cloth no longer swings, what hangs is simplified too and goes with the bones, in one piece with the outfit.
using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;

namespace SpireTest
{
    /// the simpler bodies of one person. Rig looks after it: Tend every picture, Free at the end
    public class PeopleFar
    {
        public static bool On = true; const int Steps = 3, Fine = 3, Kinds = 160; /* KIT-QUEUE: was 60. Nobody wears the same twice in one place (Alikes.cs), so forty people are more than a hundred kinds, and they threw each other out */ // Fine: how many of the nearest skip the first step. Kinds: so many are remembered
        static readonly float[] From = { 5.5f, 10, 24 }, Back = { .7f, 1.5f, 1.5f }, Cell = { .008f, .014f, .032f }; // metres from the eye, how much nearer it goes back again, and how coarse (metres on a body of the usual size)
        const float Hangs = 16.5f, Swings = 15; // hanging cloth: from here on it goes with the bones, and nearer than this it swings again
        /// what a body is made of. tex: uv is a place in a picture, and uv.z a material
        class Raw { public Vector3[] P, N; public int[] T; public Vector4[] uv; public BoneWeight[] W; public bool tex; }
        class Thin_ { public int[] from, look; public ushort[] tri; } // from: the points that stay (place and bones), look: whose paint and light they have
        class Kind { public Task work; public bool bad; public Raw own; public readonly Thin_[] t = new Thin_[Steps * 2]; public int used; } // own: only hair and helmets keep numbers of their own
        static readonly Dictionary<string, Kind> kinds = new Dictionary<string, Kind>(); static int turn, builtAt = -9, readAt = -9; static readonly List<Vector3> A = new List<Vector3>(), B = new List<Vector3>(); static readonly List<Vector4> C = new List<Vector4>();
        static readonly BodyData[] of = new BodyData[2]; static readonly Raw[] skins = new Raw[2];
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void Begin() { kinds.Clear(); reads.Clear(); builds.Clear(); turn = 0; joinedNow = joinedWas = nearNow = nearWas = piecesNow = piecesWas = 0; builtAt = readAt = lookAt = -9; On = true; of[0] = of[1] = null; skins[0] = skins[1] = null; }
        class Part { public SkinnedMeshRenderer r; public Mesh full; public uint count; public object dress, helm; public string sign; public readonly Mesh[] thin = new Mesh[Steps * 2]; public readonly float[] last = new float[Steps * 2]; public bool gone, shown; /* shown: a simpler one was put on the last time */ public bool hid; public Material mat; /* KIT-ONE: its place is taken by the whole person */ public void Drop() { for (int i = 0; i < thin.Length; i++) { if (thin[i]) UnityEngine.Object.Destroy(thin[i]); thin[i] = null; } } }
        readonly List<Part> parts = new List<Part>(); readonly int mine = turn++; int level; bool veil; // veil: what hangs goes with the bones

        // ---- KIT-QUEUE: whose turn it is. There is time for one piece of work every few pictures, and it used to go to whoever asked first. As everybody asks in every sixth picture only, always the same two groups of six came first, and the others kept their full bodies for most of a minute. Now whoever has waited longest is next, and whoever waits asks in every picture. ----
        // two lines: 0 to have a simpler body worked out beside the game, 1 to have it put together, or all of it laid into one piece
        static readonly List<PeopleFar> reads = new List<PeopleFar>(), builds = new List<PeopleFar>(); readonly int[] askedAt = { -9, -9 }; readonly bool[] waits = new bool[2];
        bool Turn(int k)
        {
            var q = k == 0 ? reads : builds; askedAt[k] = Time.frameCount; if (!waits[k]) { waits[k] = true; q.Add(this); }
            while (q[0].askedAt[k] < Time.frameCount - 3) { q[0].waits[k] = false; q.RemoveAt(0); } /* he is gone, or needs it no longer */ if (q[0] != this && !Loading.Room) return false; if (Time.frameCount - (k == 0 ? readAt : builtAt) < (k == 0 ? 3 : 2) && !Loading.Room) return false;
            if (k == 0) readAt = Time.frameCount; else builtAt = Time.frameCount; waits[k] = false; q.Remove(this); return true;
        }
        // whoever did not ask any more, because he came nearer or went away, leaves the line
        void Leave(int longer) { for (int k = 0; k < 2; k++) if (waits[k] && askedAt[k] < Time.frameCount - longer) { waits[k] = false; (k == 0 ? reads : builds).Remove(this); } }
        // for the dev menu: how many are drawn in one piece, how many stand so near that they keep the fine body, and how many are in pieces though they could be one
        static int joinedNow, joinedWas, nearNow, nearWas, piecesNow, piecesWas, saidAt = -99; static string said = "";
        public static string Says()
        {
            int t = (int)(Time.unscaledTime * 2); if (t == saidAt) return said; saidAt = t; int on = 0, all = 0; foreach (var r in UnityEngine.Object.FindObjectsByType<SkinnedMeshRenderer>(FindObjectsInactive.Exclude)) { all++; if (r.enabled && !r.forceRenderingOff) on++; }
            return said = "People: " + joinedWas + " in one piece, " + nearWas + " near (fine), " + piecesWas + " in pieces (" + builds.Count + " wait). Skinned parts on: " + on + " of " + all;
        }

        // the eye in this picture, and how far off the third nearest before it stood in the last one
        static int lookAt = -9; static Vector3 eye, ahead; static float zoom; static bool sees; static readonly float[] close = new float[Fine]; static float third;
        static void Look()
        {
            if (lookAt == Time.frameCount) return; lookAt = Time.frameCount; joinedWas = joinedNow; nearWas = nearNow; piecesWas = piecesNow; joinedNow = nearNow = piecesNow = 0; third = close[Fine - 1]; for (int i = 0; i < Fine; i++) close[i] = 1e9f; var c = Cam.C; sees = On && Lean.On && !Rays.Busy && c && Time.captureDeltaTime <= 0; // the rays must not look at a body that changes (People.cs, Clothe), so with them on nothing is touched
            if (sees) { eye = c.transform.position; ahead = c.transform.forward; zoom = Mathf.Max(.2f, Mathf.Tan(c.fieldOfView * .5f * Mathf.Deg2Rad) / .577f); }
        }
        /// who: the person. at: where. hero: the one who is played, who is never simplified
        public void Tend(Figure who, Vector3 at, bool hero, bool calm = false)
        {
            Look(); if (!hero) { if (is_ >= 0) joinedNow++; else if (level == 0) nearNow++; else piecesNow++; } Leave(3); bool may = sees && !hero, before = false; float far = 0, d = 0; if (may) { var v = at - eye; far = v.magnitude; d = far * zoom; if (before = Vector3.Dot(v, ahead) > 0) { float q = far; for (int i = 0; i < Fine; i++) if (q < close[i]) { float o = close[i]; close[i] = q; q = o; } } }
            // every sixth picture is enough, only what comes near is fine at once
            bool near = level > 0 && d < From[level - 1] - Back[level - 1]; if (!near && !waits[0] && !waits[1] && (Time.frameCount + mine) % 6 != 0) return; int want = 0; for (int i = 0; may && i < Steps; i++) if (d > From[i] - (level > i ? Back[i] : 0)) want = i + 1; if (want == 1 && before && far <= third * (level > 0 ? 1 : 1.15f)) want = 0;
            if (want == 0 && level == 0) { if (parts.Count > 0) Old(); return; } level = want; one = One && calm && level > 0;
            // cloth begins to swing just where the bones hold it, so it changes over when it has begun
            veil = want > 1 && (veil ? who.plain || who.wear != null && who.wear.Fresh || far > Swings : who.plain && far > Hangs);
            foreach (var p in parts) p.gone = true; foreach (var q in who.Renderers) { var r = q as SkinnedMeshRenderer; if (!r) continue; Part p = null; foreach (var o in parts) if (o.r == r) p = o; if (p == null) parts.Add(p = new Part { r = r }); p.gone = false; Look(p, who); }
            for (int i = parts.Count - 1; i >= 0; i--) if (parts[i].gone) { parts[i].Drop(); parts.RemoveAt(i); stale = true; } if (stale) { stale = never = false; Part_(); for (int i = 0; i < whole.Length; i++) Lose(i); }
            if (!one) { Part_(); went = -1; } else { int i = Slot; if (i != went) { went = i; since = Time.unscaledTime; } /* whoever only passes by is not worth the work; but one who comes nearer gets his finer body at once */ if (!whole[i] && !never && (is_ >= 0 && level - 1 < is_ % Steps || Time.unscaledTime - since > .7f)) Join(who, i); if (whole[i] && is_ != i) Unite(who, i); else if (is_ >= 0 && moves != Dlss.Motion) Paint(is_); if (is_ >= 0) usedAt[is_] = Time.unscaledTime; } Old();
        }

        // ---- KIT-ONE: the whole person in one piece. Body, hair, helmet and outfit are three or four skins, and the main thread has work with every one of them in every picture: where it is, who sees it, its bones. ----
        // From the first step on, where everybody has a simpler body anyway, they are laid together into one skin with a material for each part: the same corners, the same paint, the same bones. The hero, the three nearest, and whoever has a weapon in his hand stay in pieces.
        public static bool One = true; bool one, stale; int is_ = -1, went = -1; float since; bool never; readonly Mesh[] whole = new Mesh[Steps * 2]; readonly Transform[][] limbs = new Transform[Steps * 2][]; readonly Material[][] paints = new Material[Steps * 2][]; readonly float[] usedAt = new float[Steps * 2]; SkinnedMeshRenderer body; FigureWear hung;
        int Slot { get { return level - 1 + (veil ? Steps : 0); } }
        void Lose(int i) { if (whole[i]) UnityEngine.Object.Destroy(whole[i]); whole[i] = null; limbs[i] = null; paints[i] = null; }
        /// before somebody is dressed anew: hair and helmet take their bones with them
        public void Apart() { Part_(); stale = true; }
        // in pieces again
        void Part_()
        {
            if (is_ < 0) return; is_ = -1; if (body) body.enabled = false; foreach (var p in parts) { if (p.hid && p.r) p.r.enabled = true; p.hid = false; } if (hung != null && hung.hang) hung.hang.forceRenderingOff = false; hung = null;
        }
        void Unite(Figure who, int i)
        {
            if (!body) { var g = new GameObject("Whole person"); g.transform.SetParent(who.root, false); body = g.AddComponent<SkinnedMeshRenderer>(); body.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On; }
            Paint(i); body.bones = limbs[i]; body.sharedMesh = whole[i]; who.Soft(body); body.enabled = true; is_ = i; foreach (var p in parts) if (p.r.enabled) { p.r.enabled = false; p.hid = true; } hung = who.wear; if (hung != null && hung.hang) hung.hang.forceRenderingOff = i >= Steps;
        }
        // KIT-MOTION: with DLSS on every skin has a second material that only tells how it moved (Dlss.cs). The whole person has it too, on a part of its own that holds all triangles, and it comes and goes with DLSS
        static readonly List<Material> two = new List<Material>(); static bool Single(Renderer r) { r.GetSharedMaterials(two); return two.Count == 1 || two.Count == 2 && two[1] == Dlss.Motion; }
        Material moves; void Paint(int i) { var a = paints[i]; moves = Dlss.Motion; if (moves) { int n = a.Length; Array.Resize(ref a, n + 1); a[n] = moves; body.motionVectorGenerationMode = MotionVectorGenerationMode.Object; } body.sharedMaterials = a; }
        // lays the simpler pieces together, when all of them are there. Not in one picture with another piece of work
        void Join(Figure who, int i)
        {
            int nv = 0, nt = 0; foreach (var p in parts) { bool outfit = who.wear != null && p.r == who.wear.skin; var m = p.thin[level - 1 + (outfit && veil && who.wear.hang ? Steps : 0)]; if (!m || !m.isReadable || !p.r.enabled && !p.hid || p.r.transform.parent != who.root || !Single(p.r)) return; nv += m.vertexCount; nt++; }
            if (nt < 2 || !Turn(1)) return; var P = new List<Vector3>(nv); var N = new List<Vector3>(nv); var T = new List<Vector4>(nv); var U = new List<Vector4>(nv); var W = new List<BoneWeight>(nv); var tri = new List<int[]>(); var from = new List<int>(); var bones = new List<Transform>(); var rest = new List<Matrix4x4>(); var at = new Dictionary<Transform, int>(); var mats = new List<Material>();
            foreach (var p in parts)
            {
                bool outfit = who.wear != null && p.r == who.wear.skin; var m = p.thin[level - 1 + (outfit && veil && who.wear.hang ? Steps : 0)]; int n = m.vertexCount, o = P.Count; var b = p.r.bones; var r = m.bindposes; if (b.Length < r.Length) { never = true; return; } var to = new int[r.Length];
                for (int k = 0; k < r.Length; k++) { int x; if (!b[k]) { never = true; return; } if (at.TryGetValue(b[k], out x) && rest[x] == r[k]) { to[k] = x; continue; } at[b[k]] = to[k] = bones.Count; bones.Add(b[k]); rest.Add(r[k]); } if (bones.Count > 255) { never = true; return; }
                P.AddRange(m.vertices); N.AddRange(m.normals); var t = m.tangents; if (t.Length == n) T.AddRange(t); else for (int k = 0; k < n; k++) T.Add(Vector4.zero); m.GetUVs(0, C); if (C.Count == n) U.AddRange(C); else for (int k = 0; k < n; k++) U.Add(Vector4.zero);
                foreach (var w in m.boneWeights) W.Add(new BoneWeight { boneIndex0 = to[w.boneIndex0], boneIndex1 = to[w.boneIndex1], boneIndex2 = to[w.boneIndex2], boneIndex3 = to[w.boneIndex3], weight0 = w.weight0, weight1 = w.weight1, weight2 = w.weight2, weight3 = w.weight3 }); tri.Add(m.triangles); from.Add(o); mats.Add(p.mat = p.r.sharedMaterial);
            }
            var q = new Mesh { name = "Whole person" }; if (P.Count > 65000) q.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32; q.SetVertices(P); q.SetNormals(N); q.SetTangents(T); q.SetUVs(0, U); q.boneWeights = W.ToArray(); q.bindposes = rest.ToArray(); q.subMeshCount = tri.Count + 1; var every = new List<int>(); for (int k = 0; k < tri.Count; k++) { q.SetTriangles(tri[k], k, false, from[k]); if (mats[k].renderQueue <= 2500) foreach (int c in tri[k]) every.Add(c + from[k]); } q.SetTriangles(every, tri.Count, false); /* KIT-MOTION: without a material for it this part is not drawn */ q.bounds = new Bounds(new Vector3(0, 1, 0), new Vector3(2.6f, 2.8f, 2.6f)); q.UploadMeshData(true);
            whole[i] = q; limbs[i] = bones.ToArray(); paints[i] = mats.ToArray(); foreach (var p in parts) for (int k = 0; k < p.thin.Length; k++) if (p.thin[k]) p.last[k] = Mathf.Min(p.last[k], Time.unscaledTime - 19); // the pieces go soon
        }
        /// whether it throws a shadow just now (Rig.cs, Weigh)
        public void Shade(bool on) { if (!body) return; var m = on ? UnityEngine.Rendering.ShadowCastingMode.On : UnityEngine.Rendering.ShadowCastingMode.Off; if (body.shadowCastingMode != m) body.shadowCastingMode = m; }
        // what nobody has looked at for a while is given back
        void Old() { float t = Time.unscaledTime; for (int i = 0; i < whole.Length; i++) if (whole[i] && i != is_ && t - usedAt[i] > 20) Lose(i); foreach (var p in parts) for (int i = 0; i < p.thin.Length; i++) if (p.thin[i] && t - p.last[i] > 20 && (!p.r || p.r.sharedMesh != p.thin[i])) { UnityEngine.Object.Destroy(p.thin[i]); p.thin[i] = null; } }
        void Look(Part p, Figure who)
        {
            var now = p.r.sharedMesh; if (!now) return; int which = -1; for (int i = 0; i < p.thin.Length; i++) if (p.thin[i] && now == p.thin[i]) which = i; var wear = who.wear; object dress = wear != null ? wear.d : null, helm = who.helm != null ? who.helm.h : null; bool outfit = wear != null && p.r == wear.skin;
            // another body, or the same one worked out anew: the simpler ones no longer fit
            if (which < 0 && (now != p.full || p.shown)) { p.Drop(); p.full = now; p.sign = null; stale = true; } p.shown = false; if (!p.full) { p.Drop(); return; }
            if (p.sign == null || p.count != p.full.GetIndexCount(0) || p.dress != dress || p.helm != helm || p.hid && p.mat != p.r.sharedMaterial) { stale = true; if (which >= 0) Put(p, p.full); which = -1; p.Drop(); p.count = p.full.GetIndexCount(0); p.dress = dress; p.helm = helm; p.sign = Sign(p, who, outfit); }
            int slot = level - 1 + (outfit && veil && wear.hang ? Steps : 0);
            if (level == 0) { if (which >= 0) Put(p, p.full); which = -1; }
            else if (one && whole[Slot]) { if (which >= 0) Put(p, p.full); which = -1; } /* KIT-ONE */
            else { if (!p.thin[slot]) Make(p, slot, who, outfit); if (p.thin[slot]) { if (which != slot) Put(p, p.thin[slot]); which = slot; } if (which >= 0) { p.shown = true; p.last[which] = Time.unscaledTime; } }
            if (outfit && wear.hang && is_ < 0) wear.hang.forceRenderingOff = which >= Steps;
        }
        static void Put(Part p, Mesh m) { var b = p.r.localBounds; p.r.sharedMesh = m; p.r.localBounds = b; }
        // the skin differs by the outfit that hides it, and the same cut of hair hangs from other bones beneath a hood, though it has as many points
        static string Sign(Part p, Figure who, bool outfit) { string s = (who.body.female ? "f " : "m ") + p.full.name + "|" + p.full.vertexCount + "|" + p.count; if (p.r == who.Skin) return s + "|" + (who.wear != null ? who.wear.d.id : ""); return outfit || who.helm == null ? s : s + "|" + System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode(who.helm.h); }
        // body and outfit lie ready in their own data. Nothing of them is copied out of a mesh
        static Raw Skin(BodyData b)
        {
            int i = b.female ? 0 : 1; if (of[i] == b) return skins[i]; int n = b.n; var r = new Raw { P = new Vector3[n], N = b.nor.ToArray(), uv = b.uv, W = b.SoftW }; for (int k = 0; k < n; k++) r.P[k] = new Vector3(-b.uv[k].x, b.uv[k].y, b.uv[k].z); of[i] = b; return skins[i] = r;
        }
        static Raw Cloth(WearData d, BoneWeight[] w, bool hang)
        {
            int n = d.n; var r = new Raw { P = new Vector3[n], N = d.N, uv = d.uv, W = w, T = d.still, tex = true }; for (int i = 0; i < n; i++) r.P[i] = d.P[d.weld[i]]; if (d.src != null) { /* what is of different sets has different paint: 320 for each, beyond all seats (Dyes.Seat) */ r.uv = (Vector4[])d.uv.Clone(); for (int i = 0; i < n; i++) r.uv[i].z += 320 * d.src[i]; } if (!hang || d.net == null) return r;
            int m = d.still.Length; r.T = new int[m + d.free.Length]; Array.Copy(d.still, r.T, m); for (int i = 0; i < d.free.Length; i++) r.T[m + i] = d.corner[d.free[i]]; return r; // the mesh of an outfit holds the corners of its hanging cloth as well, it only does not draw them
        }
        static Raw Copy(Mesh m, bool tex) { m.GetUVs(0, C); return new Raw { P = m.vertices, N = m.normals, T = m.triangles, W = m.boneWeights, uv = C.ToArray(), tex = tex }; }
        // at most one step in a picture for everybody together
        void Make(Part p, int slot, Figure who, bool outfit)
        {
            var m = p.full; bool skin = p.r == who.Skin; if (!m.isReadable || m.subMeshCount != 1 && !(outfit && who.wear.d.from != null) || m.vertexCount < 400) return; Kind k; if (!kinds.TryGetValue(p.sign, out k)) { Room(); kinds[p.sign] = k = new Kind(); } k.used = Time.frameCount; if (k.bad) return; Loading.Thins();
            if (k.work != null) { if (!k.work.IsCompleted) return; if (k.work.IsFaulted) { k.bad = true; Debug.LogWarning("Spire: no simpler body for " + p.sign + ". " + k.work.Exception); k.work = null; return; } k.work = null; }
            BoneWeight[] W = null; if (outfit) W = who.wear.d.Soft(who.body); var t = k.t[slot];
            if (t == null)
            {
                if (!Turn(0)) return; float cell = Cell[slot % Steps]; int n = m.vertexCount;
                if (skin) { var s = Skin(who.body); var tri = who.wear != null ? who.wear.d.skin : who.body.tris; k.work = Task.Run(() => { k.t[slot] = Do(s, tri, cell); }); }
                else if (outfit) { var d = who.wear.d; bool hang = slot >= Steps; k.work = Task.Run(() => { var s = Cloth(d, W, hang); k.t[slot] = Do(s, s.T, cell); }); }
                // hair and helmets are read once for all their steps
                else { var s = k.own = Copy(m, who.helm != null && p.r == who.helm.skin); if (s.N.Length != n || s.W.Length != n) { k.bad = true; return; } k.work = Task.Run(() => { for (int i = 0; i < Steps; i++) k.t[i] = Do(s, s.T, Cell[i]); s.P = s.N = null; s.T = null; }); }
                return;
            }
            if (!Turn(1)) return; var uv = outfit ? who.wear.d.uv : skin ? who.body.uv : k.own.uv; if (W == null) W = skin ? who.body.SoftW : k.own.W; int c = t.from.Length; if (W.Length != m.vertexCount) { k.bad = true; return; }
            var v = new Vector3[c]; var o = new Vector3[c]; var w = new BoneWeight[c]; m.GetVertices(A); m.GetNormals(B); if (A.Count == 0 || B.Count != A.Count) return; for (int i = 0; i < c; i++) { int a = t.from[i]; v[i] = A[a]; w[i] = W[a]; o[i] = B[t.look[i]]; }
            var q = new Mesh { name = m.name + ", far" }; q.vertices = v; q.normals = o; if (!outfit) m.GetTangents(C); else C.Clear(); /* clothes are drawn without */ if (C.Count == A.Count) { var g = new Vector4[c]; for (int i = 0; i < c; i++) g[i] = C[t.from[i]]; q.tangents = g; } if (uv.Length == A.Count) { var u = new Vector4[c]; for (int i = 0; i < c; i++) u[i] = uv[t.look[i]]; q.SetUVs(0, u); }
            q.boneWeights = w; q.bindposes = m.bindposes; if (outfit && who.wear.d.from != null) { var d = who.wear.d; q.subMeshCount = d.from.Length; for (int s = 0; s < d.from.Length; s++) { var T = new List<int>(); for (int i = 0; i < t.tri.Length; i += 3) if (d.src[t.look[t.tri[i]]] == s) { T.Add(t.tri[i]); T.Add(t.tri[i + 1]); T.Add(t.tri[i + 2]); } q.SetTriangles(T, s, false); } } else q.SetTriangles(t.tri, 0, false); q.bounds = m.bounds; q.UploadMeshData(!One); p.thin[slot] = q; p.last[slot] = Time.unscaledTime;
        }
        // whoever was not asked for the longest goes first
        static void Room() { if (kinds.Count < Kinds) return; string old = null; int at = int.MaxValue; foreach (var e in kinds) if (e.Value.used < at && (e.Value.work == null || e.Value.work.IsCompleted)) { at = e.Value.used; old = e.Key; } if (old != null) kinds.Remove(old); }
        static Thin_ Do(Raw r, int[] T, float cell) { var t = new Thin_(); int[] tri; Thin(r.P, r.N, r.uv.Length == r.P.Length ? r.uv : null, r.tex, T, cell, out t.from, out t.look, out tri); if (t.from.Length > 65535) throw new Exception("too many points"); t.tri = new ushort[tri.Length]; for (int i = 0; i < tri.Length; i++) t.tri[i] = (ushort)tri[i]; return t; }

        /// All places in one small cube that face the same way become the one that lies nearest to their middle. Where the paint has a seam there are several points in one place: they stay in one place, so that no gap opens, but each side keeps its own paint and its own material.
        /// from: the points whose place and bones stay, look: whose paint and light goes with it, tri: the triangles between them
        /// What hangs lies in thin layers, an apron on a skirt: made too coarse one would come through the other. So it is never coarser than Layer
        public static float Layer = .018f;
        public static void Thin(Vector3[] P, Vector3[] N, Vector4[] uv, bool tex, int[] T, float cell, out int[] from, out int[] look, out int[] tri)
        {
            // points in one and the same place are one. Only those that are drawn count
            int n = P.Length; var on = new bool[n]; for (int i = 0; i < T.Length; i++) on[T[i]] = true; var weld = new int[n]; var hangs = new List<bool>(n / 2); var at = new Dictionary<long, int>(n / 2); var first = new List<int>(n / 2); var way = new List<Vector3>(n / 2);
            for (int i = 0; i < n; i++) { if (!on[i]) continue; var p = P[i]; long key = (((long)Math.Round(p.x * 20000) + 1048576) << 42) ^ (((long)Math.Round(p.y * 20000) + 1048576) << 21) ^ ((long)Math.Round(p.z * 20000) + 1048576); int k; if (!at.TryGetValue(key, out k)) { at[key] = k = first.Count; first.Add(i); way.Add(new Vector3(0, 0, 0)); hangs.Add(false); } weld[i] = k; way[k] = way[k] + N[i]; if (tex && uv != null && uv[i].z % 32 > 7) hangs[k] = true; }
            // the cubes
            int nw = first.Count; var of = new int[nw]; var cubes = new Dictionary<long, int>(nw / 3); var sum = new List<Vector4>(); float whole = 1 / cell, layer = 1 / Math.Min(cell, Layer);
            for (int i = 0; i < nw; i++)
            {
                var p = P[first[i]]; var q = way[i]; float c = hangs[i] ? layer : whole; float x = Math.Abs(q.x), y = Math.Abs(q.y), z = Math.Abs(q.z); int side = x >= y && x >= z ? q.x > 0 ? 1 : 0 : y >= z ? q.y > 0 ? 3 : 2 : q.z > 0 ? 5 : 4; long key = ((((long)Math.Floor(p.x * c) + 1024) * 4096 + (long)Math.Floor(p.y * c) + 1024) * 4096 + (long)Math.Floor(p.z * c) + 1024) * 16 + side + (hangs[i] ? 8 : 0);
                int k; if (!cubes.TryGetValue(key, out k)) { cubes[key] = k = sum.Count; sum.Add(new Vector4(0, 0, 0, 0)); } of[i] = k; var s = sum[k]; s.x += p.x; s.y += p.y; s.z += p.z; s.w += 1; sum[k] = s;
            }
            int m = sum.Count; var best = new int[m]; var how = new float[m]; for (int k = 0; k < m; k++) how[k] = float.MaxValue; for (int i = 0; i < nw; i++) { int k = of[i], a = first[i]; var s = sum[k]; float x = P[a].x - s.x / s.w, y = P[a].y - s.y / s.w, z = P[a].z - s.z / s.w, d = x * x + y * y + z * z; if (d < how[k]) { how[k] = d; best[k] = a; } }
            // how far apart two points of one cube can lie in the picture, if no seam is between them
            float apart = float.MaxValue; if (tex && uv != null) { double flat = 0, real = 0; for (int i = 0; i + 2 < T.Length; i += 3) { Vector4 a = uv[T[i]], b = uv[T[i + 1]], d = uv[T[i + 2]]; flat += Math.Abs((b.x - a.x) * (d.y - a.y) - (b.y - a.y) * (d.x - a.x)); Vector3 A = P[T[i]], u = P[T[i + 1]] - A, v = P[T[i + 2]] - A; float x = u.y * v.z - u.z * v.y, y = u.z * v.x - u.x * v.z, z = u.x * v.y - u.y * v.x; real += Math.Sqrt(x * x + y * y + z * z); } apart = 4 * cell * (float)Math.Sqrt(flat / Math.Max(1e-9, real)); apart *= apart; }
            // the looks in one cube: material, side and piece of the picture
            var head = new int[m]; for (int k = 0; k < m; k++) head[k] = -1; var next = new List<int>(m); var seed = new List<int>(m); var mean = new List<int>(m); var off = new List<float>(m); var mark = new int[n];
            for (int i = 0; i < n; i++)
            {
                if (!on[i]) continue; int k = of[weld[i]], e = head[k]; while (e >= 0) { int s = seed[e]; if (N[i].x * N[s].x + N[i].y * N[s].y + N[i].z * N[s].z > 0) { if (!tex || uv == null) break; float x = uv[i].x - uv[s].x, y = uv[i].y - uv[s].y; if (uv[i].z == uv[s].z && x * x + y * y < apart) break; } e = next[e]; }
                if (e < 0) { e = seed.Count; seed.Add(i); mean.Add(i); off.Add(float.MaxValue); next.Add(head[k]); head[k] = e; } mark[i] = e; var r = P[i] - P[best[k]]; float d = r.x * r.x + r.y * r.y + r.z * r.z; if (d < off[e]) { off[e] = d; mean[e] = i; }
            }
            var place = new int[seed.Count]; for (int k = 0; k < place.Length; k++) place[k] = -1; var had = new HashSet<long>(); var I = new List<int>(T.Length / 3); var K = new List<int>(m); var L = new List<int>(m);
            for (int i = 0; i + 2 < T.Length; i += 3)
            {
                int a = of[weld[T[i]]], b = of[weld[T[i + 1]]], d = of[weld[T[i + 2]]]; if (a == b || b == d || a == d) continue; int A = mark[T[i]], B = mark[T[i + 1]], D = mark[T[i + 2]], lo = Math.Min(A, Math.Min(B, D)), hi = Math.Max(A, Math.Max(B, D)), mid = A + B + D - lo - hi; if (!had.Add(((long)lo << 42) | ((long)mid << 21) | (long)hi)) continue;
                for (int j = 0; j < 3; j++) { int e = j == 0 ? A : j == 1 ? B : D; if (place[e] < 0) { place[e] = K.Count; K.Add(best[j == 0 ? a : j == 1 ? b : d]); L.Add(mean[e]); } I.Add(place[e]); }
            }
            from = K.ToArray(); look = L.ToArray(); tri = I.ToArray();
        }
        public void Free() { Leave(-9); Part_(); for (int i = 0; i < whole.Length; i++) Lose(i); if (body) UnityEngine.Object.Destroy(body.gameObject); body = null; foreach (var p in parts) { if (p.r && p.full && p.r.sharedMesh != p.full) p.r.sharedMesh = p.full; p.Drop(); } parts.Clear(); level = 0; veil = false; }
    }
}
