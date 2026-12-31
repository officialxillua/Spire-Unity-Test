// The wood, handed to the picture with less work on the main thread (Juno, 31 December). Isle.DrawForest stays as it is and can be switched back to in the dev menu (World > Wood),
// so that the two can be measured against each other. What is different here:
//   - the choice of the trees is ForestPick.cs: the same trees in the same order (run against the old lines outside Unity), from a table instead of a dictionary;
//   - its lists are handed to the kinds as they are, not copied tree by tree;
//   - when nothing at all has changed since the last picture (eye, view, sun, settings, the wood itself: compared exactly, not nearly) the lists of the last picture are drawn again.
// What is the same: one call to Unity for every list of up to 1000 trees. Counted outside Unity that is about 220 calls a picture in the woods, and they, not the choosing,
// are most of the "Spire forest" time. The marks "Spire forest, choosing" and "Spire forest, calls" show the two parts in the Profiler; Says gives the numbers for the dev menu.
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace SpireTest
{
    public partial class Isle
    {
        /// 0: the old lines (DrawForest). 1: these. 2: these, and the leaves of all nine colours of a shape in one call (Spire/WoodMany; falls back to 1 where that can not be).
        /// 3: as 2, and the choice is made beside the game: begun when the eye has its place (Game.Step, after Cam.Tick), taken over in LateUpdate if the eye is still exactly there, made again at once if not
        public static int Fast = 4; /* 4 (the standard since run 7): position 3 outside the city's walls, where it gains, and position 2 inside them, where the thread cost more than it saved */ int fastWas = -1, fastNow = 2;
        static int Eff() { if (Fast != 4) return Fast; var g = Game.I; return g && g.hero != null && Game.Now == Mode.City && Outside(g.hero.pos) ? 3 : 2; } /// in which picture the planes of the view were last worked out by the quicker way; and how many squares of grass were in reach and how many were handed on
        int planesAt = -1, lawnNear, lawnDrawn; public string MeadowSays { get { return "grass: " + lawnDrawn + " squares handed on of " + lawnNear + " in reach"; } }
        static readonly Unity.Profiling.ProfilerMarker markChoose = new Unity.Profiling.ProfilerMarker("Spire forest, choosing"), markCalls = new Unity.Profiling.ProfilerMarker("Spire forest, calls");
        readonly ForestPick pick = new ForestPick(); ForestPick.Wood[] woods = new ForestPick.Wood[0];
        // what the last choice was made from
        bool chosen; Vector3 cEye, cRay; Matrix4x4 cView, cLens; float cA1, cA2, cFar; bool cRough; long cWood; int forestTrees, forestLists, forestCalls, forestAnew, forestSeen;
        /// for the dev menu: "wood: 2743 trees in 222 lists, 223 calls; chosen anew in 60 of the last 60 pictures"
        public string ForestSays { get { return fastNow == 0 ? "wood: the old lines" : (Fast == 4 ? "(by place) " : "") + (fastNow == 3 && many ? "wood, chosen beside the game (" + besideUsed + " of the last " + forestSeen + " taken over): " : "") + (fastNow >= 2 ? many ? "wood, colours together: " : "wood (colours together can not be here: " + manyWhy + "): " : "wood: ") + forestTrees + " trees in " + forestLists + " lists, " + forestCalls + " calls; chosen anew in " + forestAnew + " of the last " + forestSeen + " pictures"; } }

        void ForestDraw(Camera cam)
        {
            // the two ways keep their lists differently: after a change of the switch both begin with empty ones
            fastNow = Eff(); if (fastNow != fastWas) { Home_(); foreach (var q in kinds.Values) q.n = 0; foreach (var q in trunks.Values) q.n = 0; chosen = chosen3 = false; fastWas = fastNow; }
            if (fastNow == 0) { DrawForest(cam); return; }
            // a fault in the quicker way must never cost a tree: it is said once, the switch goes back to the old lines, and they draw this very picture
            try { if (fastNow == 3) DrawForest3(cam); else DrawForestFast(cam); } catch (Exception e) { job = null; chosen3 = false; Debug.LogError("Spire: the quicker way of the wood failed and is switched off (Isle.Fast = 0): " + e); Fast = 0; fastWas = 0; foreach (var q in kinds.Values) q.n = 0; foreach (var q in trunks.Values) q.n = 0; chosen = false; DrawForest(cam); }
        }
        void DrawForestFast(Camera cam)
        {
            // the first lines are DrawForest's own: the planes are also used by the meadow
            var eye = cam.transform.position; GeometryUtility.CalculateFrustumPlanes(cam, planes); for (int i = 0; i < 6; i++) broad[i] = new Plane(planes[i].normal, planes[i].distance + 12);
            ray = Gfx.Sun ? Gfx.Sun.transform.forward : Vector3.down; lean_ = 1 / Mathf.Max(.2f, -ray.y); float a1 = 58 * Trees_, a2 = 250 * Trees_, far = Gfx.Shades; bool rough = Gfx.Slices < 4; planesAt = Time.frameCount;
            bool sketching = sketch != null && IsTree(sketch.k);
            // the squares of the wood as they are now: the builder may have put other arrays in their place
            int n = cells.Count; if (woods.Length < n) woods = new ForestPick.Wood[n + 64]; long wood = n;
            for (int i = 0; i < n; i++) { var c = cells[i]; woods[i].box = c.box; woods[i].wide = c.wide; woods[i].m = c.m; woods[i].at = c.at; woods[i].kind = c.kind; woods[i].sort = c.sort; woods[i].all = c.all; wood = wood * 31 + System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode(c.m) + c.m.Length; }
            Matrix4x4 view = cam.worldToCameraMatrix, lens = cam.projectionMatrix;
            bool same = chosen && !sketching && cEye.Equals(eye) && cRay.Equals(ray) && cView.Equals(view) && cLens.Equals(lens) && cA1 == a1 && cA2 == a2 && cFar == far && cRough == rough && cWood == wood;
            if (forestSeen >= 60) { forestSeen = 0; forestAnew = 0; } forestSeen++;
            if (!same)
            {
                markChoose.Begin(); forestAnew++;
                foreach (var q in kinds.Values) q.n = 0; foreach (var q in trunks.Values) q.n = 0;
                pick.Run(woods, n, eye, planes, broad, ray, lean_, a1, a2, far, rough);
                // Kin sets the band of a kind when it gets its first tree, as it always did; then the kind takes the whole list
                for (int i = 0; i < pick.usedN; i++) { int key = pick.used[i]; var q = Kin(key / 10, key % 10); q.list = pick.list[key]; q.n = pick.n[key]; }
                if (sketching) DrawSketch(eye);
                // the trunks of all nine colours together, as in DrawForest
                int trees = 0, lists = 0, calls = 0;
                foreach (var e in kinds) { var q = e.Value; if (q.n == 0) continue; trees += q.n; lists++; calls += (q.n + 999) / 1000; int g = e.Key % 10, k = e.Key / 90 * 10 + g; Kind t; if (!trunks.TryGetValue(k, out t)) trunks[k] = t = new Kind { mesh = q.mesh, a = bark, shade = q.shade, block = q.block }; if (t.n == 0) t.block = q.block; t.Add(q.list, q.n); }
                foreach (var t in trunks.Values) if (t.n > 0) { lists++; calls += (t.n + 999) / 1000; }
                if (fastNow >= 2 && Many()) { Together(); lists = calls = 0; foreach (var t in trunks.Values) if (t.n > 0) { lists++; calls += (t.n + 999) / 1000; } foreach (var t in together.Values) if (t.n > 0) { lists++; calls += (t.n + 999) / 1000; } }
                forestTrees = trees; forestLists = lists; forestCalls = calls;
                chosen = !sketching; cEye = eye; cRay = ray; cView = view; cLens = lens; cA1 = a1; cA2 = a2; cFar = far; cRough = rough; cWood = wood;
                markChoose.End();
            }
            markCalls.Begin(); Keep(trunks.Values, eye); if (fastNow >= 2 && many) KeepTogether(eye); else Keep(kinds.Values, eye); markCalls.End();
        }
        // ---- the choice beside the game (Fast == 3) ----
        // The eye has its place when Cam.Tick is through, in Game.Step; the wood is drawn in Isle.LateUpdate, after everybody's Update and most LateUpdates. In between the choice
        // (ForestPick.Run and Join, which call nothing of Unity) runs on another thread. In LateUpdate it is taken over only if eye, view, sun, settings and wood are exactly what it was
        // made for; if anything moved the eye after Cam.Tick, the choice is made again on the spot, as with position 2. So the picture is the same and no tree can come late.
        System.Threading.Tasks.Task job; readonly ForestPick pick3 = new ForestPick(); readonly Plane[] jPlanes = new Plane[6], jBroad = new Plane[6]; Vector3 jEye, jRay; Matrix4x4 jView, jLens; float jA1, jA2, jFar, jLean; bool jRough, chosen3; long jWood, woodVer; int jN, woodsN = -1, besideUsed, tonesAt = -999; Action jobRun;
        void Home_() { if (job != null) { try { job.Wait(); } catch (Exception) { } job = null; } }
        // the squares of the wood as they are now. Only what the builder has changed is taken anew, and then the wood counts as another one. Never while the other thread reads
        int SyncWoods()
        {
            int n = cells.Count; if (woods.Length < n) { Array.Resize(ref woods, n + 64); } if (n != woodsN) { woodsN = n; woodVer++; }
            for (int i = 0; i < n; i++) { var c = cells[i]; if (ReferenceEquals(woods[i].m, c.m) && ReferenceEquals(woods[i].all, c.all) && ReferenceEquals(woods[i].at, c.at)) continue; woods[i].box = c.box; woods[i].wide = c.wide; woods[i].m = c.m; woods[i].at = c.at; woods[i].kind = c.kind; woods[i].sort = c.sort; woods[i].all = c.all; woodVer++; }
            return n;
        }
        /// called by Game.Step when the eye has its place
        public void ForestAhead()
        {
            if (Eff() != 3 || (Off & 1) != 0 || H == null || !stands) return; var cam = Camera.main; if (!cam) return;
            try
            {
                if (!Many() || sketch != null && IsTree(sketch.k)) return; Home_();
                var eye = cam.transform.position; GeometryUtility.CalculateFrustumPlanes(cam, jPlanes); for (int i = 0; i < 6; i++) jBroad[i] = new Plane(jPlanes[i].normal, jPlanes[i].distance + 12);
                Vector3 r = Gfx.Sun ? Gfx.Sun.transform.forward : Vector3.down; float a1 = 58 * Trees_, a2 = 250 * Trees_, far = Gfx.Shades; bool rough = Gfx.Slices < 4; Matrix4x4 view = cam.worldToCameraMatrix, lens = cam.projectionMatrix; int n = SyncWoods();
                // nothing has changed since the last choice: its lists stand
                if (chosen3 && cEye.Equals(eye) && cRay.Equals(r) && cView.Equals(view) && cLens.Equals(lens) && cA1 == a1 && cA2 == a2 && cFar == far && cRough == rough && cWood == woodVer) return;
                jEye = eye; jRay = r; jLean = 1 / Mathf.Max(.2f, -r.y); jView = view; jLens = lens; jA1 = a1; jA2 = a2; jFar = far; jRough = rough; jWood = woodVer; jN = n;
                if (jobRun == null) jobRun = () => { pick3.Run(woods, jN, jEye, jPlanes, jBroad, jRay, jLean, jA1, jA2, jFar, jRough, true); pick3.Join(setOf); };
                job = System.Threading.Tasks.Task.Run(jobRun);
            }
            catch (Exception e) { Debug.LogError("Spire: the choice of the wood beside the game failed and is switched off (Isle.Fast = 2): " + e); job = null; Fast = 2; }
        }
        void DrawForest3(Camera cam)
        {
            bool sketching = sketch != null && IsTree(sketch.k); if (sketching || !Many()) { Home_(); chosen3 = false; DrawForestFast(cam); return; } // the builder's tree in the hand, or no shader: as position 2 (or 1)
            var eye = cam.transform.position; GeometryUtility.CalculateFrustumPlanes(cam, planes); for (int i = 0; i < 6; i++) broad[i] = new Plane(planes[i].normal, planes[i].distance + 12);
            ray = Gfx.Sun ? Gfx.Sun.transform.forward : Vector3.down; lean_ = 1 / Mathf.Max(.2f, -ray.y); float a1 = 58 * Trees_, a2 = 250 * Trees_, far = Gfx.Shades; bool rough = Gfx.Slices < 4; planesAt = Time.frameCount;
            bool ran = job != null; if (ran) { var j = job; job = null; j.Wait(); /* a fault in it comes out here and ends the quicker way (ForestDraw) */ }
            int n = SyncWoods(); Matrix4x4 view = cam.worldToCameraMatrix, lens = cam.projectionMatrix;
            bool fresh = ran && jEye.Equals(eye) && jRay.Equals(ray) && jView.Equals(view) && jLens.Equals(lens) && jA1 == a1 && jA2 == a2 && jFar == far && jRough == rough && jWood == woodVer;
            bool same = !ran && chosen3 && cEye.Equals(eye) && cRay.Equals(ray) && cView.Equals(view) && cLens.Equals(lens) && cA1 == a1 && cA2 == a2 && cFar == far && cRough == rough && cWood == woodVer;
            if (forestSeen >= 60) { forestSeen = 0; forestAnew = 0; besideUsed = 0; } forestSeen++; if (fresh) besideUsed++;
            if (!fresh && !same) { markChoose.Begin(); forestAnew++; pick3.Run(woods, n, eye, planes, broad, ray, lean_, a1, a2, far, rough, true); pick3.Join(setOf); markChoose.End(); }
            if (!same)
            {
                int trees = 0, lists = 0, calls = 0; foreach (var s in pick3.sheaves) if (s.n > 0) { lists++; calls += (s.n + 999) / 1000; if (s.leaves) trees += s.n; }
                forestTrees = trees; forestLists = lists; forestCalls = calls; chosen3 = true; cEye = eye; cRay = ray; cView = view; cLens = lens; cA1 = a1; cA2 = a2; cFar = far; cRough = rough; cWood = woodVer;
            }
            markCalls.Begin(); Tones();
            foreach (var s in pick3.sheaves)
            {
                if (s.n == 0) continue; int grade = s.grade, l = grade == 9 ? 1 : grade % 3; var mesh = shape[s.shape][l]; var mat = s.leaves ? manyMat[s.set] : bark; if (!mat || (s.leaves ? 1 : 0) >= mesh.subMeshCount) continue;
                var block = s.block as MaterialPropertyBlock; if (block == null) s.block = block = new MaterialPropertyBlock();
                block.SetVector(Band, new Vector4(l == 0 || grade == 9 ? 0 : (l == 1 ? 58 : 250) * Trees_, l == 0 ? 58 * Trees_ : l == 1 ? 250 * Trees_ : 1e6f, 0, 0)); var shade = grade < 2 ? ShadowCastingMode.On : grade < 6 ? ShadowCastingMode.Off : ShadowCastingMode.ShadowsOnly;
                for (int o = 0; o < s.n; o += 1000) { int c = Mathf.Min(1000, s.n - o); if (s.leaves) { Array.Copy(s.tint, o, thousand, 0, c); block.SetFloatArray(TintId, thousand); } Graphics.RenderMeshInstanced(new RenderParams(mat) { matProps = block, worldBounds = new Bounds(eye, Vector3.one * 5000), shadowCastingMode = shade, receiveShadows = true }, mesh, s.leaves ? 1 : 0, s.list, c, o); }
            }
            markCalls.End();
        }
        // the tones of the nine colours, for Spire/WoodMany: read from the materials now and then (they do not change while one plays)
        void Tones()
        {
            if (Time.frameCount - tonesAt < 30) return; tonesAt = Time.frameCount; for (int i = 0; i < 9; i++) { w0[i] = tint[i].GetVector(C0_); w1[i] = tint[i].GetVector(C1_); w2[i] = tint[i].GetVector(C2_); w3[i] = tint[i].GetVector(C3_); }
            Shader.SetGlobalVectorArray(W0, w0); Shader.SetGlobalVectorArray(W1, w1); Shader.SetGlobalVectorArray(W2, w2); Shader.SetGlobalVectorArray(W3, w3);
        }
        // ---- the leaves of all colours together (Fast == 2) ----
        // A list of leaves was one shape, one grade and ONE colour, because the colour sat in the material: nine lists where the trunks need one. Spire/WoodMany takes the colour
        // for each tree instead (its number, 0 to 8, goes along with the tree; the tones of the nine lie in four lists that every wood material shares). So the leaves go as the trunks do.
        // Colours whose materials differ in more than the tones (another leaf picture, say) are not put together: each such set keeps lists of its own.
        class Leaves_ { public Matrix4x4[] list = new Matrix4x4[64]; public float[] tint = new float[64]; public int n, shape, grade, set; public MaterialPropertyBlock block; public void Add(Matrix4x4[] m, int c, float t) { while (n + c > list.Length) { Array.Resize(ref list, list.Length * 2); Array.Resize(ref tint, tint.Length * 2); } Array.Copy(m, 0, list, n, c); for (int i = 0; i < c; i++) tint[n + i] = t; n += c; } }
        readonly Dictionary<int, Leaves_> together = new Dictionary<int, Leaves_>(); readonly int[] setOf = new int[9]; Material[] manyMat; bool many, manyTried; string manyWhy = ""; readonly float[] thousand = new float[1000];
        static readonly int TintId = Shader.PropertyToID("_Tint"), W0 = Shader.PropertyToID("_WoodC0"), W1 = Shader.PropertyToID("_WoodC1"), W2 = Shader.PropertyToID("_WoodC2"), W3 = Shader.PropertyToID("_WoodC3"), C0_ = Shader.PropertyToID("_C0"), C1_ = Shader.PropertyToID("_C1"), C2_ = Shader.PropertyToID("_C2"), C3_ = Shader.PropertyToID("_C3"), Main_ = Shader.PropertyToID("_MainTex"), Leaf_ = Shader.PropertyToID("_Leaf"), Cull_ = Shader.PropertyToID("_Cull"), Wind_ = Shader.PropertyToID("_Wind");
        readonly Vector4[] w0 = new Vector4[9], w1 = new Vector4[9], w2 = new Vector4[9], w3 = new Vector4[9];
        // can it be done here? Once: the shader must be there and run, and all nine leaf materials must be Spire/Wood
        bool Many()
        {
            if (manyTried) return many; manyTried = true; var s = Resources.Load<Shader>("SpireShaders/SpireWoodMany"); if (!s || !s.isSupported) { manyWhy = "the shader SpireWoodMany is missing or does not run"; return false; }
            for (int i = 0; i < 9; i++) if (!tint[i] || tint[i].shader.name != "Spire/Wood") { manyWhy = "leaf colour " + i + " is not drawn by Spire/Wood"; return false; }
            // which colours may share a material: the same in everything but the tones
            var mats = new List<Material>(); for (int i = 0; i < 9; i++) { int g = -1; for (int j = 0; j < i && g < 0; j++) { Material a = tint[i], b = tint[j]; if (a.GetTexture(Main_) == b.GetTexture(Main_) && a.GetFloat(Leaf_) == b.GetFloat(Leaf_) && a.GetFloat(Cull_) == b.GetFloat(Cull_) && a.GetFloat(Wind_) == b.GetFloat(Wind_) && a.renderQueue == b.renderQueue) g = setOf[j]; } if (g < 0) { g = mats.Count; int rq = tint[i].renderQueue; var m = new Material(tint[i]) { name = "Leaves, all colours " + g, shader = s, enableInstancing = true }; m.renderQueue = rq; made.Add(m); mats.Add(m); } setOf[i] = g; }
            manyMat = mats.ToArray(); many = true; return true;
        }
        // from the lists of the kinds (which the trunks were made from as well) to lists for each shape and grade
        void Together()
        {
            foreach (var t in together.Values) t.n = 0; Tones();
            foreach (var e in kinds) { var q = e.Value; if (q.n == 0) continue; int grade = e.Key % 10, kind = e.Key / 10, colour = kind % 9, shape_ = kind / 9, k = setOf[colour] * 1000000 + shape_ * 10 + grade; /* any number of shapes */ Leaves_ t; if (!together.TryGetValue(k, out t)) together[k] = t = new Leaves_ { shape = shape_, grade = grade, set = setOf[colour], block = new MaterialPropertyBlock() }; t.Add(q.list, q.n, colour); }
        }
        void KeepTogether(Vector3 eye)
        {
            foreach (var t in together.Values)
            {
                if (t.n == 0) continue; int grade = t.grade, l = grade == 9 ? 1 : grade % 3; var mesh = shape[t.shape][l]; if (mesh.subMeshCount < 2) continue;
                // the band and the kind of shadow of this grade: Kin's own lines
                t.block.SetVector(Band, new Vector4(l == 0 || grade == 9 ? 0 : (l == 1 ? 58 : 250) * Trees_, l == 0 ? 58 * Trees_ : l == 1 ? 250 * Trees_ : 1e6f, 0, 0)); var shade = grade < 2 ? ShadowCastingMode.On : grade < 6 ? ShadowCastingMode.Off : ShadowCastingMode.ShadowsOnly;
                for (int s = 0; s < t.n; s += 1000) { int c = Mathf.Min(1000, t.n - s); Array.Copy(t.tint, s, thousand, 0, c); t.block.SetFloatArray(TintId, thousand); /* always a thousand long: a block keeps the length it was first given */ Graphics.RenderMeshInstanced(new RenderParams(manyMat[t.set]) { matProps = t.block, worldBounds = new Bounds(eye, Vector3.one * 5000), shadowCastingMode = shade, receiveShadows = true }, mesh, 1, t.list, c, s); }
            }
        }
        // Draw without forgetting: the lists stay for the next picture
        void Keep(IEnumerable<Kind> all, Vector3 eye)
        {
            foreach (var q in all) for (int s = 0; s < q.n; s += 1000) for (int k = 0; k < 2; k++) { var m = k == 0 ? q.a : q.b; if (!m || k >= q.mesh.subMeshCount) continue; Graphics.RenderMeshInstanced(new RenderParams(m) { matProps = q.block, worldBounds = new Bounds(eye, Vector3.one * 5000), shadowCastingMode = q.shade, receiveShadows = true }, q.mesh, k, q.list, Mathf.Min(1000, q.n - s), s); }
        }
    }
}
