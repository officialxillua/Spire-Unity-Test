// What was built by hand on top of the island (dev menu > Build): changed ground, things put down, moved or taken away. Read when the island is made, in the game that goes to players too.
// Only the file and how it is laid over the island live here. The tool that makes it is Builder.cs and exists in the Unity editor alone.
using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Text;
using UnityEngine;
using UnityEngine.Rendering;

namespace SpireTest
{
    /// a thing put down by hand. k: "c:..", "d:.." and the like a piece of the kit, "t:3:5" a tree and its colours, "p:14" a plant, "w:Boar" a creature that lives there, "water" a pond
    [Serializable] public class BuiltD { public string k; public float x, y, z, rx, ry, rz, s = 1; public BuiltD Copy() { return (BuiltD)MemberwiseClone(); } }
    /// one of the island's own things, moved or taken away
    [Serializable] public class MovedD { public int i; public bool gone; public float x, y, z, rx, ry, rz, s = 1; public MovedD Copy() { return (MovedD)MemberwiseClone(); } }

    public partial class Isle
    {
        public struct Cell_ { public short h; public Color32 c, a, b; public byte bare; }
        [Serializable] class BuiltFile { public int v = 1; public BuiltD[] all = new BuiltD[0]; public MovedD[] moved = new MovedD[0]; }
        public const string BuiltName = "SpireData/world"; public readonly Dictionary<int, Cell_> Changed = new Dictionary<int, Cell_>(); public readonly List<BuiltD> Built = new List<BuiltD>(); public readonly Dictionary<int, MovedD> Moved = new Dictionary<int, MovedD>();
        // bare: 1 none of the island's own trees, 2 no grass and flowers
        byte[] bare; class Kit { public string n; public Mesh[] m; public Vector4[] foot; public Material mat; } readonly Dictionary<string, Kit> kit = new Dictionary<string, Kit>(); readonly List<Transform> own = new List<Transform>(); readonly List<string> ownName = new List<string>(); readonly List<Vector3> felled = new List<Vector3>(); float[] solid0, walls0;
        public class Stand { public BuiltD d; public int own = -1; public Transform t; public Bounds box; public Mesh mesh; public Material mat; internal Thing thing; } public readonly List<Stand> Stands = new List<Stand>(); Transform hand; readonly List<Cell> grown = new List<Cell>();
        public ICollection<string> KitNames { get { return kit.Keys; } } public int NX { get { return nx; } } public int NZ { get { return nz; } } public float Step_ { get { return S; } } public Vector2 From { get { return new Vector2(X0, Z0); } }

        void ReadBuilt()
        {
            bare = new byte[nx * nz]; byte[] f = null; try
            {
#if UNITY_EDITOR
                string disk = Path.Combine(Application.dataPath, "Spire/Resources/" + BuiltName + ".bytes"); if (System.IO.File.Exists(disk)) f = System.IO.File.ReadAllBytes(disk);
#else
                var t = Resources.Load<TextAsset>(BuiltName); if (t) f = t.bytes;
#endif
                if (f == null) return; byte[] d; using (var o = new MemoryStream()) { using (var g = new GZipStream(new MemoryStream(f), CompressionMode.Decompress)) g.CopyTo(o); d = o.ToArray(); } if (Encoding.ASCII.GetString(d, 0, 4) != "SPW1") return; int n = BitConverter.ToInt32(d, 4), p = 8;
                for (int i = 0; i < n; i++, p += 20) { int k = BitConverter.ToInt32(d, p); if (k < 0 || k >= bare.Length) continue; Func<int, Color32> c = q => new Color32(d[p + q], d[p + q + 1], d[p + q + 2], d[p + q + 3]); Change(k, new Cell_ { h = BitConverter.ToInt16(d, p + 4), bare = d[p + 6], c = c(8), a = c(12), b = c(16) }); }
                int l = BitConverter.ToInt32(d, p); var w = JsonUtility.FromJson<BuiltFile>(Encoding.UTF8.GetString(d, p + 4, l)); Built.AddRange(w.all); StonePaths.Aside(Built); foreach (var m in w.moved) Moved[m.i] = m;
            }
            catch (Exception e) { Debug.LogError("Spire: the hand made world could not be read (" + e.Message + ")"); }
        }
        public byte[] WriteBuilt()
        {
            var o = new MemoryStream(); var w = new BinaryWriter(o); w.Write(Encoding.ASCII.GetBytes("SPW1")); w.Write(Changed.Count); foreach (var q in Changed) { w.Write(q.Key); w.Write(q.Value.h); w.Write(q.Value.bare); w.Write((byte)0); foreach (var c in new[] { q.Value.c, q.Value.a, q.Value.b }) { w.Write(c.r); w.Write(c.g); w.Write(c.b); w.Write(c.a); } }
            var m = new MovedD[Moved.Count]; Moved.Values.CopyTo(m, 0); var j = Encoding.UTF8.GetBytes(JsonUtility.ToJson(new BuiltFile { all = Built.ToArray(), moved = m })); w.Write(j.Length); w.Write(j); w.Flush(); var z = new MemoryStream(); using (var g = new GZipStream(z, System.IO.Compression.CompressionLevel.Optimal, true)) g.Write(o.ToArray(), 0, (int)o.Length); return z.ToArray();
        }

        // ---- the ground ----
        public Cell_ Now(int k) { return new Cell_ { h = H[k], c = col[k], a = aux[k], b = reg[k], bare = bare[k] }; }
        readonly Dictionary<int, short> was = new Dictionary<int, short>(); public void Change(int k, Cell_ c) { if (!was.ContainsKey(k)) was[k] = H[k]; Changed[k] = c; H[k] = c.h; col[k] = c.c; aux[k] = c.a; reg[k] = c.b; bare[k] = c.bare; }
        /// as it was before anybody built here
        public void Forget(int k, Cell_ was) { Change(k, was); Changed.Remove(k); }
        /// how much higher the ground is than the island had it
        public float Lift(float x, float z)
        {
            if (was.Count == 0) return 0; float a = (x - X0) / S, b = (z - Z0) / S; int i = Mathf.FloorToInt(a), j = Mathf.FloorToInt(b); float u = a - i, v = b - j; Func<int, int, float> h = (p, q) => { int k = At(p, q); short w; return was.TryGetValue(k, out w) ? H[k] - w : 0; }; return (u + v < 1 ? h(i, j) + (h(i + 1, j) - h(i, j)) * u + (h(i, j + 1) - h(i, j)) * v : h(i + 1, j + 1) + (h(i, j + 1) - h(i + 1, j + 1)) * (1 - u) + (h(i + 1, j) - h(i + 1, j + 1)) * (1 - v)) / 400f;
        }
        // the trees of one square once more: they ride on the ground, and those that were felled are left out
        void Redo(Cell c)
        {
            close.Clear();             var M = new List<Matrix4x4>(); var A = new List<Vector3>(); var K = new List<int>(); bool one = true; for (int i = 0; i < c.m0.Length; i++) { var p = c.at0[i]; if (Bare(p.x, p.z, 1)) { felled.Add(p); continue; } var m = c.m0[i]; float l = Lift(p.x, p.z); m.m13 += l; p.y += l; M.Add(m); A.Add(p); K.Add(c.kind0[i]); float h = m.m11, w = new Vector2(m.m00, m.m20).magnitude; var b = new Bounds(p + Vector3.up * h * .5f, new Vector3(w, h, w) * 1.1f); if (one) c.box = b; else c.box.Encapsulate(b); one = false; }
            c.m = M.ToArray(); c.at = A.ToArray(); c.kind = K.ToArray(); if (one) c.box = new Bounds(new Vector3(0, -9999, 0), Vector3.one); c.Bundle(false);
        }
        /// after the ground was changed between these two corners: squares, trees, houses, grass. whole: with the far grades too
        public void Freshen(float x0, float z0, float x1, float z1, bool whole)
        {
            foreach (var t in things) if (t.ground) { float ax = X0 + t.cx * S - S, az = Z0 + t.cz * S - S, w = 34 * S; if (ax > x1 || ax + w < x0 || az > z1 || az + w < z0) continue; int now = Mathf.Max(0, t.now); for (int l = 0; l < 4; l++) if (whole || l == now) { made.Remove(t.m[l]); Destroy(t.m[l]); t.m[l] = Square(t.cx, t.cz, 1 << l); } t.f.sharedMesh = t.m[now]; }
            if (!whole) return; foreach (var c in cells) if (c.m0 != null) { bool hit = false; for (int i = 0; i < c.at0.Length && !hit; i++) hit = c.at0[i].x > x0 && c.at0[i].x < x1 && c.at0[i].z > z0 && c.at0[i].z < z1; if (hit) Redo(c); }
            Ride(x0, z0, x1, z1); Mow(x0, z0, x1, z1);
        }
        void Ride(float x0, float z0, float x1, float z1) { for (int i = 0; i < own.Count; i++) { Bounds b; if (Moved.ContainsKey(i) || !Loose(i) || !home.TryGetValue(i, out b)) continue; if (b.max.x < x0 || b.min.x > x1 || b.max.z < z0 || b.min.z > z1) continue; var p = own[i].localPosition; p.y = ownY[i] + Lift(b.center.x, b.center.z); own[i].localPosition = p; } }
        public void Mow(float x0, float z0, float x1, float z1) { old.Clear(); foreach (var q in lawn) if (q.Value.x * Side < x1 && q.Value.x * Side + Side > x0 && q.Value.z * Side < z1 && q.Value.z * Side + Side > z0) old.Add(q.Key); foreach (var k in old) { if (lawn[k].slot >= 0) slots.Push(lawn[k].slot); lawn.Remove(k); } old.Clear(); foreach (var q in beds) if (q.Value.x * BedSide < x1 && q.Value.x * BedSide + BedSide > x0 && q.Value.z * BedSide < z1 && q.Value.z * BedSide + BedSide > z0) old.Add(q.Key); foreach (var k in old) beds.Remove(k); }
        // the pictures of the ground, made anew so that they can be painted on
        Texture2D[] paint; Color32[] strip; void Paintable() { if (paint != null) return; paint = new Texture2D[3]; var c = new[] { col, aux, reg }; for (int i = 0; i < 3; i++) { bool mips = i != 1; var t = paint[i] = new Texture2D(nx, nz, TextureFormat.RGBA32, mips, true) { wrapMode = TextureWrapMode.Clamp, filterMode = mips ? FilterMode.Trilinear : FilterMode.Bilinear, anisoLevel = mips ? 4 : 1 }; t.SetPixels32(c[i]); t.Apply(mips, false); made.Add(t); land.SetTexture(i == 0 ? "_LandC" : i == 1 ? "_LandA" : "_LandB", t); } }
        public void Repaint(int i0, int j0, int i1, int j1) { Paintable(); i0 = Mathf.Clamp(i0, 0, nx - 1); i1 = Mathf.Clamp(i1, 0, nx - 1); j0 = Mathf.Clamp(j0, 0, nz - 1); j1 = Mathf.Clamp(j1, 0, nz - 1); int w = i1 - i0 + 1, h = j1 - j0 + 1; var s = new Color32[w * h]; var c = new[] { col, aux, reg }; for (int q = 0; q < 3; q++) { for (int j = 0; j < h; j++) Array.Copy(c[q], (j0 + j) * nx + i0, s, j * w, w); paint[q].SetPixels32(i0, j0, w, h, s); paint[q].Apply(q != 1, false); } }
        public void Rewall() { BuiltWalls(); Walls(); }
        public float RawHeight(int k) { return H[k] / 400f; } public static short Pack(float y) { return (short)Mathf.Clamp(Mathf.RoundToInt(y * 400), -32767, 32767); }
        public string[] TreeKinds() { var l = new List<string>(); for (int i = 0; i < shape.Length; i++) l.Add("t:" + i); return l.ToArray(); }
        /// a mesh, its stuffs and its size for a small picture of a thing
        public bool Look(string k, out Mesh m, out Material a, out Material b, out Matrix4x4 at)
        {
            m = null; a = b = null; at = Matrix4x4.identity; if (k.StartsWith("t:")) { var q = k.Split(':'); int s, t; int.TryParse(q[1], out s); int.TryParse(q.Length > 2 ? q[2] : "0", out t); if (s < 0 || s >= shape.Length || shape[s] == null) return false; m = shape[s][0]; a = bark; b = tint[Mathf.Clamp(t, 0, 8)]; return true; }
            if (IsPlant(k)) { int i; if (herbs == null || !int.TryParse(k.Substring(2), out i) || i >= herbs.Length || herbs[i] == null) return false; m = herbs[i].k.mesh; a = herbs[i].k.a; b = herbs[i].k.b; return true; } Kit c; if (!kit.TryGetValue(k, out c)) return false; m = c.m[0]; a = c.mat ? c.mat : props; float w = c.foot[0].w > 0 ? c.foot[0].w : 1; at = Matrix4x4.TRS(c.foot[0].w > 0 ? (Vector3)c.foot[0] : Vector3.zero, Quaternion.identity, Vector3.one * w); return true;
        }
        bool Bare(float x, float z, int what) { return (bare[At(Mathf.RoundToInt((x - X0) / S), Mathf.RoundToInt((z - Z0) / S))] & what) != 0; }

        // ---- the things ----
        static readonly string[] Fixed = { "rim", "tower", "leaf", "greatgate", "hubback", "swords", "bridges" };
        public bool Loose(int i) { foreach (var f in Fixed) if (ownName[i].StartsWith(f)) return false; return true; } public string OwnName(int i) { return ownName[i]; } public int Owns { get { return own.Count; } } public Transform Own(int i) { return own[i]; }
        void PutBuilt()
        {
            if (hand) return; HandMade(); hand = new GameObject("Built by hand").transform; hand.SetParent(transform, false); if (Changed.Count > 0) Ride(-1e6f, -1e6f, 1e6f, 1e6f); foreach (var m in Moved.Values) if (m.i >= 0 && m.i < own.Count) Settle(m); foreach (var b in Built) Raise(b); Regrow();
        }
        public MovedD Rest(int i) { MovedD m; if (Moved.TryGetValue(i, out m)) return m; var t = own[i]; var e = t.localEulerAngles; return new MovedD { i = i, x = t.localPosition.x, y = t.localPosition.y, z = t.localPosition.z, rx = e.x, ry = e.y, rz = e.z, s = t.localScale.x }; }
        public void Settle(MovedD m) { var t = own[m.i]; t.gameObject.SetActive(!m.gone); t.localPosition = new Vector3(m.x, m.y, m.z); t.localRotation = Quaternion.Euler(m.rx, m.ry, m.rz); t.localScale = Vector3.one * m.s; foreach (var q in things) if (q.r && q.r.transform.parent == t) { var b = q.r.bounds; q.c = b.center; q.rad = b.extents.magnitude; } }
        public static bool IsTree(string k) { return k.StartsWith("t:"); } public static bool IsPlant(string k) { return k.StartsWith("p:"); } public static bool IsBeast(string k) { return k.StartsWith("w:"); }
        /// makes the thing stand in the world. Trees and plants are drawn together (Regrow)
        public Stand Raise(BuiltD b)
        {
            var s = new Stand { d = b }; Stands.Add(s); if (IsTree(b.k) || IsPlant(b.k) || IsBeast(b.k)) { Fit(s); return s; } if (b.k == "water") { var g = new GameObject("water"); g.transform.SetParent(hand, false); s.t = g.transform; s.mesh = Pond(); g.AddComponent<MeshFilter>().sharedMesh = s.mesh; var r = g.AddComponent<MeshRenderer>(); r.sharedMaterial = s.mat = stream; r.shadowCastingMode = ShadowCastingMode.Off; Fit(s); return s; }
            Kit k; if (!kit.TryGetValue(b.k, out k)) return s; var piv = new GameObject(b.k).transform; piv.SetParent(hand, false); s.t = piv; piv.localPosition = new Vector3(b.x, b.y, b.z); piv.localRotation = Quaternion.Euler(b.rx, b.ry, b.rz); piv.localScale = Vector3.one * b.s; var t = new Thing { m = k.m }; Put(t, "model", piv, k.foot[0], k.mat ? k.mat : props); t.foot = k.foot; s.thing = t; s.mesh = k.m[0]; s.mat = k.mat ? k.mat : props; Fit(s); return s;
        }
        public void Fit(Stand s)
        {
            var b = s.d; var p = new Vector3(b.x, b.y, b.z); if (s.t) { s.t.localPosition = p; s.t.localRotation = Quaternion.Euler(b.rx, b.ry, b.rz); s.t.localScale = Vector3.one * b.s; } if (s.thing != null) { var q = s.thing.r.bounds; s.thing.c = q.center; s.thing.rad = q.extents.magnitude; s.box = q; s.thing.now = -9; Grade(s.thing, Cam.C ? Cam.C.transform.position : p); }
            else if (IsTree(b.k)) s.box = new Bounds(p + Vector3.up * b.s * .5f, new Vector3(b.s * .35f, b.s, b.s * .35f)); else if (IsPlant(b.k)) s.box = new Bounds(p + Vector3.up * .3f * b.s, Vector3.one * .7f * b.s); else if (IsBeast(b.k)) s.box = new Bounds(p + Vector3.up, new Vector3(1.4f, 2, 1.4f)); else if (s.t) s.box = s.t.GetComponent<MeshRenderer>().bounds;
        }
        public void Fell(Stand s) { Stands.Remove(s); if (s.thing != null) { things.Remove(s.thing); weaving.Remove(s.thing); turn = 0; } if (s.t) Destroy(s.t.gameObject); }
        Mesh pond; Mesh Pond()
        {
            if (pond) return pond; var P = new List<Vector3> { Vector3.zero }; var U = new List<Vector3> { new Vector3(0, 0, 2) }; var T = new List<int>(); for (int r = 1; r <= 4; r++) for (int i = 0; i < 48; i++) { float a = i / 48f * Mathf.PI * 2, q = r / 4f; P.Add(new Vector3(Mathf.Sin(a) * q, 0, Mathf.Cos(a) * q)); U.Add(new Vector3(a * 6, q, 2)); int k = 1 + (r - 1) * 48 + i, n = 1 + (r - 1) * 48 + (i + 1) % 48; if (r == 1) { T.Add(0); T.Add(k); T.Add(n); } else { int b = k - 48, c = n - 48; T.Add(b); T.Add(k); T.Add(n); T.Add(b); T.Add(n); T.Add(c); } }
            pond = new Mesh { name = "Pond" }; pond.SetVertices(P); pond.SetUVs(0, U); pond.SetTriangles(T, 0); pond.RecalculateNormals(); pond.RecalculateBounds(); made.Add(pond); return pond;
        }
        /// trees and plants that were put down, in squares like those of the woods
        public void Regrow()
        {
            close.Clear(); foreach (var c in grown) cells.Remove(c); grown.Clear(); var by = new Dictionary<long, List<BuiltD>>(); foreach (var b in Built) if (IsTree(b.k)) { long k = Key(Mathf.FloorToInt(b.x / 64), Mathf.FloorToInt(b.z / 64)); List<BuiltD> l; if (!by.TryGetValue(k, out l)) by[k] = l = new List<BuiltD>(); l.Add(b); }
            foreach (var l in by.Values) { var c = new Cell { m = new Matrix4x4[l.Count], at = new Vector3[l.Count], kind = new int[l.Count] }; for (int i = 0; i < l.Count; i++) { var b = l[i]; var q = b.k.Split(':'); int sh, ti; int.TryParse(q[1], out sh); int.TryParse(q.Length > 2 ? q[2] : "0", out ti); var p = new Vector3(b.x, b.y, b.z); c.at[i] = p; c.kind[i] = Mathf.Clamp(sh, 0, shape.Length - 1) * 9 + Mathf.Clamp(ti, 0, 8); c.m[i] = Matrix4x4.TRS(p, Quaternion.Euler(b.rx, b.ry, b.rz), Vector3.one * b.s); var x = new Bounds(p + Vector3.up * b.s * .5f, Vector3.one * b.s * 1.1f); if (i == 0) c.box = x; else c.box.Encapsulate(x); } c.Bundle(false); cells.Add(c); grown.Add(c); }
            plantsAt.Clear(); foreach (var b in Built) if (IsPlant(b.k)) plantsAt.Add(b);
        }
        /// a tree or plant that is only held over the ground: seen for this picture alone
        public void Sketch(BuiltD b) { sketch = b; sketchAt = Time.frameCount; } BuiltD sketch; int sketchAt = -9;
        void DrawSketch(Vector3 eye) { if (sketch == null || Time.frameCount > sketchAt + 1) return; var p = new Vector3(sketch.x, sketch.y, sketch.z); var m = Matrix4x4.TRS(p, Quaternion.Euler(sketch.rx, sketch.ry, sketch.rz), Vector3.one * sketch.s); if (IsTree(sketch.k)) { var q = sketch.k.Split(':'); int k = int.Parse(q[1]) * 9 + int.Parse(q[2]); Tree(ref m, k, 0, 1); } else if (IsPlant(sketch.k)) { int i = int.Parse(sketch.k.Substring(2)); if (herbs != null && i < herbs.Length && herbs[i] != null) herbs[i].k.Add(ref m); } }
        readonly List<BuiltD> plantsAt = new List<BuiltD>();
        void DrawPlanted(Vector3 eye) { if (herbs == null) return; if (sketch != null && IsPlant(sketch.k)) DrawSketch(eye); foreach (var b in plantsAt) { var p = new Vector3(b.x, b.y, b.z); if ((p - eye).sqrMagnitude > 130 * 130) continue; int i; if (!int.TryParse(b.k.Substring(2), out i) || i < 0 || i >= herbs.Length || herbs[i] == null) continue; var m = Matrix4x4.TRS(p, Quaternion.Euler(b.rx, b.ry, b.rz), Vector3.one * b.s); herbs[i].k.Add(ref m); } }
        /// nobody walks through what was built, and what was taken away stands in nobody's way
        void BuiltWalls()
        {
            if (solid0 == null) { solid0 = plan.solid; walls0 = plan.walls; } if (Changed.Count == 0 && Built.Count == 0 && Moved.Count == 0) { plan.solid = solid0; plan.walls = walls0; return; } var off = new List<Bounds>(); foreach (var m in Moved.Values) { Bounds b; if (home.TryGetValue(m.i, out b)) off.Add(b); } Func<float, float, bool> away = (x, z) => { foreach (var b in off) if (x > b.min.x - .1f && x < b.max.x + .1f && z > b.min.z - .1f && z < b.max.z + .1f) return true; return false; };
            var So = new List<float>(); var W = new List<float>(); for (int i = 0; i < solid0.Length; i += 4) { float x = solid0[i], z = solid0[i + 1]; if (off.Count > 0 && away(x, z)) continue; if (Bare(x, z, 1)) { bool f = false; foreach (var q in felled) if (Mathf.Abs(q.x - x) < .5f && Mathf.Abs(q.z - z) < .5f) { f = true; break; } if (f) continue; } for (int k = 0; k < 4; k++) So.Add(solid0[i + k]); }
            for (int i = 0; i < walls0.Length; i += 6) { if (off.Count > 0 && away(walls0[i], walls0[i + 1])) continue; for (int k = 0; k < 6; k++) W.Add(walls0[i + k]); }
            Action<Mesh, Vector4, Transform> box = (m, foot, t) => { var b = m.bounds; float w = foot.w > 0 ? foot.w : 1; var c = t.TransformPoint((Vector3)foot + b.center * w); var e = b.extents * w * t.localScale.x; if (e.y * 2 < .45f || c.y - e.y > Ground(c.x, c.z) + 1.8f) return; float a = t.localEulerAngles.y * Mathf.Deg2Rad; if (Mathf.Max(e.x, e.z) < .55f) { So.Add(c.x); So.Add(c.z); So.Add(Mathf.Max(e.x, e.z) * .8f); So.Add(e.y * 2); } else { W.Add(c.x); W.Add(c.z); W.Add(a); W.Add(e.x * .94f); W.Add(e.z * .94f); W.Add(e.y * 2); } };
            foreach (var s in Stands) { if (s.thing != null) box(s.thing.m[0], s.thing.foot[0], s.t); else if (IsTree(s.d.k) && s.d.s > 1.5f) { So.Add(s.d.x); So.Add(s.d.z); So.Add(Mathf.Clamp(s.d.s * .035f, .15f, .7f)); So.Add(s.d.s); } } foreach (var m in Moved.Values) if (!m.gone) { Kit k; if (kit.TryGetValue(ownName[m.i], out k)) box(k.m[0], k.foot[0], own[m.i]); } plan.solid = So.ToArray(); plan.walls = W.ToArray();
        }
        readonly Dictionary<int, Bounds> home = new Dictionary<int, Bounds>(); readonly List<float> ownY = new List<float>(); void Homes() { for (int i = 0; i < own.Count; i++) { ownY.Add(own[i].localPosition.y); var r = own[i].GetComponentInChildren<MeshRenderer>(); if (r) home[i] = r.bounds; } }
        public Bounds OwnBox(int i) { var r = own[i].GetComponentInChildren<MeshRenderer>(true); return r ? r.bounds : new Bounds(own[i].position, Vector3.one); }
    }
}
