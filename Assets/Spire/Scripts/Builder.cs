#if UNITY_EDITOR
// The world builder: dev menu (` or F1), page Build, or F4. Brushes for the ground, a shelf with every piece of the kit, trees, plants, creatures and water; move, turn, size, copy, undo, save.
// All of it exists in the Unity editor alone. What it makes is one file, Resources/SpireData/world.bytes, which the game reads (IsleEdit.cs).
using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.InputSystem;

namespace SpireTest
{
    [DefaultExecutionOrder(-200)]
    public class Builder : MonoBehaviour
    {
        public static Builder I; public static bool On { get { return I && I.on; } } bool on, wasRobot; static Isle L { get { return Isle.I; } }
        public enum Tool { Choose, Put, Scatter, Raise, Smooth, Flat, Rough, Ramp, Stamp, Paint, Erase } public static Tool Now = Tool.Choose;
        static readonly string[] ToolName = { "Select and move", "Put things down", "Scatter", "Raise and lower", "Smooth", "Flatten", "Roughen", "Ramp", "Stamp a shape", "Paint the ground", "Erase" }, ToolSign = { "mouse", "plus", "leaf", "up", "minus", "scales", "rock", "right", "tower", "drop", "cross" };
        static readonly string[] Hint = { "Click a thing, Shift for more of them. Drag it along the ground. Wheel turns, Shift and wheel sizes, Alt and wheel lifts", "Click to put it down. Wheel turns, Shift and wheel sizes, Alt and wheel lifts. Right click lets go of it", "Hold and draw. It takes what you tick on the shelf", "Hold to raise, with Shift to lower", "Hold to make it even", "Hold: the ground goes to the height you began at", "Hold to make it uneven", "Press where it begins, let go where it ends", "Click to press the shape into the ground, with Shift turned over", "Hold to paint", "Hold to take away what you ticked below" };
        static readonly string[] Shapes = { "Hill", "Plateau", "Ridge", "Crater", "Terraces", "Ring wall" }, Grounds = { "Meadow", "Deep green", "Autumn", "Forest floor", "Dirt", "Sand", "Stone", "Snow", "Road", "Ploughed" };
        public static float Size = 9, Force = .5f, Soft = .6f, Tall = 6, Dense = 6, Wild_ = .3f, Snap = 0; public static int Shape, Coat; public static bool Follow = true, Turned = true, Slope, KillTrees = true, KillGrass = true, KillThings = true; static bool flatOnly;

        // ---- what can be put down ----
        class Shelf { public string n; public List<string> k = new List<string>(); } readonly List<Shelf> shelves = new List<Shelf>(); int shelf; float scroll; public string Pick_ = ""; readonly HashSet<string> ticked = new HashSet<string>(); int tint = 0; string find = ""; bool finding; readonly BuiltD ghost = new BuiltD(); Isle.Stand ghostS;
        static string Nice(string k) { if (k == "water") return "Pond"; if (k.StartsWith("h:")) return k.Substring(2); if (k.StartsWith("t:")) { int t = int.Parse(k.Split(':')[1]), u = t - Isle.OldTrees; return u >= 0 && u < Isle.Words.trees.Length ? Isle.Words.trees[u] : "Tree " + (t + 1); } if (k.StartsWith("p:")) { int i = int.Parse(k.Substring(2)), u = i - Isle.OldPlants; if (u >= 0) { var W = Isle.Words; return u < Isle.Bushes ? u < W.bushes.Length ? W.bushes[u] : "Bush " + (u + 1) : u - Isle.Bushes < W.flowers.Length ? W.flowers[u - Isle.Bushes] : "Flower " + (u - Isle.Bushes + 1); } return new[] { "Flower", "Tall grass", "Bush", "Mushroom" }[i % 12 / 3] + " " + (char)('A' + i % 3) + " " + (i / 12 + 1); } if (k.StartsWith("w:")) return k.Substring(2); if (k.StartsWith("c:") || k.StartsWith("d:")) return k.Substring(2).Replace('_', ' '); return k.StartsWith("part") ? "Building " + k.Substring(4) : k; }
        void Fill()
        {
            shelves.Clear(); Func<string, Shelf> S = n => { var s = shelves.Find(q => q.n == n); if (s == null) shelves.Add(s = new Shelf { n = n }); return s; }; foreach (var n in new[] { "House kit", "Building", "Trees", "Bushes", "Flowers", "Plants", "Rocks", "Buildings", "Walls and gates", "Village", "Dungeon", "Kitchen", "Creatures", "Water" }) S(n); foreach (var k in L.TreeKinds()) S("Trees").k.Add(k); foreach (var k in L.KitNames) if (Isle.IsHand(k)) S(Isle.House.Contains(k) ? "House kit" : "Building").k.Add(k); Mesh hm; Material ha, hb; Matrix4x4 hq; for (int i = 0; i < Isle.Bushes * 2; i++) if (L.Look("p:" + (Isle.OldPlants + i), out hm, out ha, out hb, out hq)) S(i < Isle.Bushes ? "Bushes" : "Flowers").k.Add("p:" + (Isle.OldPlants + i)); shelves.RemoveAll(q => q.k.Count == 0 && (q.n == "House kit" || q.n == "Building" || q.n == "Bushes" || q.n == "Flowers")); for (int i = 0; i < 48; i++) S("Plants").k.Add("p:" + i); S("Water").k.Add("water");
            foreach (var k in L.KitNames) { if (k.StartsWith("part")) S("Buildings").k.Add(k); else if (k.StartsWith("crag") || k.Contains("Rock") || k.Contains("Mound")) S("Rocks").k.Add(k); else if (k.StartsWith("bridges")) S("Village").k.Add(k); else if (k.StartsWith("c:")) S(System.Text.RegularExpressions.Regex.IsMatch(k, "Wall|Gate|Tower|Roof|Portcullis|Pintle|Door|Winch|Chamber|Stair|Bridge") && !k.Contains("Rack") && !k.Contains("Torch") ? "Walls and gates" : "Village").k.Add(k); else if (k.StartsWith("d:")) S(System.Text.RegularExpressions.Regex.IsMatch(k, "ottle|owl|read|egg|utlery|ug|itcher|late|kin$|poon|Cauldron") ? "Kitchen" : "Dungeon").k.Add(k); else if (k.StartsWith("rim")) S("Rocks").k.Add(k); }
            var t = Resources.Load<TextAsset>("SpireData/wild"); if (t) foreach (var w in JsonUtility.FromJson<WildFile>(t.text).kinds) S("Creatures").k.Add("w:" + w.n); if (Pick_ == "") Pick_ = "t:0"; ticked.Clear(); ticked.Add("t:0");
        }

        // ---- in and out ----
        public static void Toggle() { if (On) { I.Close(true); return; } if (!L || Game.Now != Mode.City || Inside.On || Cave.On) { Hud.Note("Only out on Floor One or in the city", 2); return; } if (!I) { var g = new GameObject("World builder"); I = g.AddComponent<Builder>(); } I.Open_(); }
        Vector3 eye; float yaw, pitch; GameObject held_; int before; float saidT; string said = "";
        void Open_() { on = true; Hud.Show(Panel.None); wasRobot = In.Robot; In.Robot = true; Array.Clear(In.RHeld, 0, In.RHeld.Length); Array.Clear(In.RDown, 0, In.RDown.Length); In.RFire = In.RFireDown = In.RAim = false; In.RLook = Vector2.zero; Cursor.lockState = CursorLockMode.None; Cursor.visible = true; eye = Cam.C.transform.position + Vector3.up * 6; yaw = Cam.Yaw * Mathf.Rad2Deg; pitch = 28; Cam.Watch = Look; if (shelves.Count == 0) Fill(); Say("World builder. Hold the right mouse button to look round, W A S D to fly"); }
        void Close(bool here) { on = false; Drop(); Picked.Clear(); if (dirtyWalls) { L.Rewall(); dirtyWalls = false; } Cam.Watch = null; MKeys.RClick = MKeys.RHeld = false; MKeys.RMouse = new Vector2(-99, -99); In.Robot = wasRobot; if (here && !wasRobot) { var p = eye; p.y = 0; Game.I.hero.pos = p; Game.I.Keep(ref Game.I.hero.pos); Cam.Yaw = yaw * Mathf.Deg2Rad; Cursor.lockState = CursorLockMode.Locked; Cursor.visible = false; } }
        void Look(Camera c) { c.transform.position = eye; c.transform.rotation = Quaternion.Euler(pitch, yaw, 0); c.fieldOfView = 60; }
        void Say(string s) { said = s; saidT = 4; }
        void OnDestroy() { if (on) { on = false; Cam.Watch = null; In.Robot = false; } if (I == this) I = null; foreach (var t in thumbs.Values) if (t) t.Release(); }

        // ---- undo: what a step changed, before and after ----
        class Step { public Dictionary<int, Isle.Cell_> c0, c1; public List<BuiltD> b0, b1; public List<MovedD> m0, m1; } readonly List<Step> steps = new List<Step>(); int at; bool dirtyWalls; public bool Unsaved; Dictionary<int, Isle.Cell_> stroke; List<BuiltD> sb; List<MovedD> sm;
        static List<BuiltD> Things() { var l = new List<BuiltD>(); foreach (var b in L.Built) l.Add(b.Copy()); return l; } static List<MovedD> Shifts() { var l = new List<MovedD>(); foreach (var m in L.Moved.Values) l.Add(m.Copy()); return l; }
        void Begin() { if (sb == null) { sb = Things(); sm = Shifts(); stroke = new Dictionary<int, Isle.Cell_>(); } }
        void Touch(int k) { if (!stroke.ContainsKey(k)) stroke[k] = L.Now(k); }
        void End()
        {
            if (sb == null) return; var c1 = new Dictionary<int, Isle.Cell_>(); foreach (var k in stroke.Keys) c1[k] = L.Now(k); if (stroke.Count > 0) { int i0, j0, i1, j1; Span(stroke.Keys, out i0, out j0, out i1, out j1); Vector2 a = Spot(i0, j0), b = Spot(i1, j1); if (Follow) Carry(); L.Freshen(a.x - 4, a.y - 4, b.x + 4, b.y + 4, true); } if (at < steps.Count) steps.RemoveRange(at, steps.Count - at); steps.Add(new Step { c0 = stroke, c1 = c1, b0 = sb, b1 = Things(), m0 = sm, m1 = Shifts() }); if (steps.Count > 80) steps.RemoveAt(0); at = steps.Count; stroke = null; sb = null; sm = null; dirtyWalls = Unsaved = true; L.Regrow();
        }
        // things that were put down go up and down with the ground under them
        void Carry() { var now = new Dictionary<int, short>(); foreach (var q in stroke) now[q.Key] = L.Now(q.Key).h; foreach (var s in L.Stands) { float g1 = Isle.Ground(s.d.x, s.d.z), g0 = Was(s.d.x, s.d.z); if (Mathf.Abs(g1 - g0) > .001f && s.d.k != "water") { s.d.y += g1 - g0; L.Fit(s); } } }
        float Was(float x, float z) { float a = (x - L.From.x) / L.Step_, b = (z - L.From.y) / L.Step_; int i = Mathf.FloorToInt(a), j = Mathf.FloorToInt(b); float u = a - i, v = b - j; Func<int, int, float> h = (p, q) => { int k = Mathf.Clamp(q, 0, L.NZ - 1) * L.NX + Mathf.Clamp(p, 0, L.NX - 1); Isle.Cell_ c; return stroke.TryGetValue(k, out c) ? c.h / 400f : L.RawHeight(k); }; return u + v < 1 ? h(i, j) + (h(i + 1, j) - h(i, j)) * u + (h(i, j + 1) - h(i, j)) * v : h(i + 1, j + 1) + (h(i, j + 1) - h(i + 1, j + 1)) * (1 - u) + (h(i + 1, j) - h(i + 1, j + 1)) * (1 - v); }
        void Span(IEnumerable<int> ks, out int i0, out int j0, out int i1, out int j1) { i0 = j0 = int.MaxValue; i1 = j1 = 0; foreach (int k in ks) { int i = k % L.NX, j = k / L.NX; i0 = Mathf.Min(i0, i); i1 = Mathf.Max(i1, i); j0 = Mathf.Min(j0, j); j1 = Mathf.Max(j1, j); } }
        Vector2 Spot(int i, int j) { return new Vector2(L.From.x + i * L.Step_, L.From.y + j * L.Step_); }
        void Back(Step s, bool undo)
        {
            Picked.Clear(); var c = undo ? s.c0 : s.c1; if (c.Count > 0) { foreach (var q in c) L.Change(q.Key, q.Value); int i0, j0, i1, j1; Span(c.Keys, out i0, out j0, out i1, out j1); L.Repaint(i0, j0, i1, j1); Vector2 a = Spot(i0, j0), b = Spot(i1, j1); L.Freshen(a.x - 4, a.y - 4, b.x + 4, b.y + 4, true); }
            foreach (var t in L.Stands.ToArray()) L.Fell(t); L.Built.Clear(); foreach (var b in undo ? s.b0 : s.b1) { var q = b.Copy(); L.Built.Add(q); L.Raise(q); } var gone = new HashSet<int>(L.Moved.Keys); L.Moved.Clear(); foreach (var m in undo ? s.m0 : s.m1) { var q = m.Copy(); L.Moved[q.i] = q; L.Settle(q); gone.Remove(q.i); } foreach (int i in gone) { MovedD m = first.ContainsKey(i) ? first[i] : null; if (m != null) L.Settle(m); } L.Regrow(); dirtyWalls = Unsaved = true;
        }
        readonly Dictionary<int, MovedD> first = new Dictionary<int, MovedD>(); // where the island's own things stood
        public void Undo() { End(); if (at == 0) { Say("Nothing to undo"); return; } Back(steps[--at], true); Say("Undone"); } public void Redo() { End(); if (at >= steps.Count) { Say("Nothing to redo"); return; } Back(steps[at++], false); Say("Done again"); }

        // ---- the file ----
        public static string File_ { get { return Path.Combine(Application.dataPath, "Spire/Resources/" + Isle.BuiltName + ".bytes"); } }
        public void Save()
        {
            End(); try { var d = L.WriteBuilt(); if (File.Exists(File_)) { string b = Path.Combine(Application.dataPath, "../World backups"); Directory.CreateDirectory(b); File.Copy(File_, Path.Combine(b, "world " + DateTime.Now.ToString("yyyy-MM-dd HH-mm-ss") + ".bytes"), true); var all = new List<string>(Directory.GetFiles(b, "world *.bytes")); all.Sort(); while (all.Count > 30) { File.Delete(all[0]); all.RemoveAt(0); } } File.WriteAllBytes(File_, d); UnityEditor.AssetDatabase.ImportAsset("Assets/Spire/Resources/" + Isle.BuiltName + ".bytes"); Unsaved = false; Say("Saved: " + L.Built.Count + " things, " + L.Changed.Count + " places of the ground, " + (d.Length / 1024 + 1) + " KB"); } catch (Exception e) { Say("Not saved: " + e.Message); }
        }

        // ---- choosing and moving ----
        public class Pick { public Isle.Stand s; public int own = -1; } public readonly List<Pick> Picked = new List<Pick>(); Vector3 dragFrom; bool dragging; List<Vector3> dragAt; float copied;
        Bounds BoxOf(Pick p) { return p.s != null ? p.s.box : L.OwnBox(p.own); }
        Pick Under(Ray r, Vector3? ground)
        {
            Pick best = null; float bd = ground != null ? (ground.Value - r.origin).magnitude + 1.2f : 900; foreach (var s in L.Stands) { float d; if (s.d.k == "water") continue; if (Hits(s.t, s.mesh, s.box, r, out d) && d < bd) { bd = d; best = new Pick { s = s }; } }
            for (int i = 0; i < L.Owns; i++) { if (!L.Loose(i) || !L.Own(i).gameObject.activeSelf) continue; var b = L.OwnBox(i); float d; if (!b.IntersectRay(r, out d) || d > bd || b.Contains(r.origin)) continue; var f = L.Own(i).GetComponentInChildren<MeshFilter>(); if (Hits(f.transform, f.sharedMesh, b, r, out d) && d < bd) { bd = d; best = new Pick { own = i }; } }
            if (best == null && ground != null) foreach (var s in L.Stands) if (s.d.k == "water" && new Vector2(ground.Value.x - s.d.x, ground.Value.z - s.d.z).magnitude < s.d.s) best = new Pick { s = s }; return best;
        }
        static bool Hits(Transform t, Mesh m, Bounds b, Ray r, out float d) { d = 0; if (!b.IntersectRay(r, out d)) return false; if (!t || !m) return true; var q = new Ray(t.InverseTransformPoint(r.origin), t.InverseTransformDirection(r.direction)); float e; if (!m.bounds.IntersectRay(q, out e)) return false; d = (t.TransformPoint(q.GetPoint(e)) - r.origin).magnitude; return true; }
        MovedD Mine(int i) { MovedD m; if (!L.Moved.TryGetValue(i, out m)) { m = L.Rest(i); if (!first.ContainsKey(i)) first[i] = m.Copy(); L.Moved[i] = m; } return m; }
        Vector3 PosOf(Pick p) { if (p.s != null) return new Vector3(p.s.d.x, p.s.d.y, p.s.d.z); var m = L.Rest(p.own); return new Vector3(m.x, m.y, m.z); }
        void Shift(Pick p, Vector3 to, float turn = 0, float size = 1) { if (p.s != null) { var d = p.s.d; d.x = to.x; d.y = to.y; d.z = to.z; d.ry = Mathf.Repeat(d.ry + turn, 360); d.s = Mathf.Clamp(d.s * size, .05f, 200); L.Fit(p.s); if (Isle.IsTree(d.k) || Isle.IsPlant(d.k)) again = true; } else { var m = Mine(p.own); m.x = to.x; m.y = to.y; m.z = to.z; m.ry = Mathf.Repeat(m.ry + turn, 360); m.s = Mathf.Clamp(m.s * size, .02f, 200); L.Settle(m); } }
        bool again;
        public void Remove() { if (Picked.Count == 0) return; Begin(); foreach (var p in Picked) if (p.s != null) { L.Built.Remove(p.s.d); L.Fell(p.s); } else { var m = Mine(p.own); m.gone = true; L.Settle(m); } Picked.Clear(); End(); }
        public void Copy_() { if (Picked.Count == 0) return; Begin(); var l = new List<Pick>(); foreach (var p in Picked) { BuiltD d; if (p.s != null) d = p.s.d.Copy(); else { var m = L.Rest(p.own); d = new BuiltD { k = L.OwnName(p.own), x = m.x, y = m.y, z = m.z, rx = m.rx, ry = m.ry, rz = m.rz, s = m.s }; } d.x += 2; d.z += 2; d.y += Isle.Ground(d.x, d.z) - Isle.Ground(d.x - 2, d.z - 2); L.Built.Add(d); l.Add(new Pick { s = L.Raise(d) }); } Picked.Clear(); Picked.AddRange(l); End(); Say("Copied. Drag it where it belongs"); }
        void Down_() { if (Picked.Count == 0) return; Begin(); foreach (var p in Picked) { var q = PosOf(p); q.y = Isle.Ground(q.x, q.z); Shift(p, q); } End(); }

        /// for the tests as well: puts one thing down
        public Isle.Stand Put(string k, Vector3 p, float yaw_ = 0, float s = 1) { var d = new BuiltD { k = k, x = p.x, y = p.y, z = p.z, ry = yaw_, s = s }; L.Built.Add(d); return L.Raise(d); }
        float First(string k) { if (k.StartsWith("t:")) return 9; if (k.StartsWith("p:")) return int.Parse(k.Substring(2)) >= Isle.OldPlants ? 1 : 1.4f; if (k == "water") return 8; return 1; }
        void Drop() { if (ghostS != null) { L.Fell(ghostS); ghostS = null; } }
        string Full(string k) { return k.StartsWith("t:") && k.Split(':').Length < 3 ? k + ":" + tint : k; }

        // ---- brushes ----
        float Fall(float d) { float u = Mathf.Clamp01(d / Size); return u >= 1 ? 0 : u < 1 - Soft ? 1 : 1 - Mathf.SmoothStep(0, 1, (u - (1 - Soft)) / Mathf.Max(.001f, Soft)); }
        void Each(Vector3 c, float r, Action<int, int, int, float> f) { int i0 = Mathf.CeilToInt((c.x - r - L.From.x) / L.Step_), i1 = Mathf.FloorToInt((c.x + r - L.From.x) / L.Step_), j0 = Mathf.CeilToInt((c.z - r - L.From.y) / L.Step_), j1 = Mathf.FloorToInt((c.z + r - L.From.y) / L.Step_); for (int j = Mathf.Max(1, j0); j <= Mathf.Min(L.NZ - 2, j1); j++) for (int i = Mathf.Max(1, i0); i <= Mathf.Min(L.NX - 2, i1); i++) { var p = Spot(i, j); float d = new Vector2(p.x - c.x, p.y - c.z).magnitude; if (d <= r) f(j * L.NX + i, i, j, d); } }
        void High(int k, float y) { Touch(k); var c = L.Now(k); c.h = Isle.Pack(y); L.Change(k, c); }
        float flat0; Vector3 ramp0; bool ramping;
        /// one touch of the brush
        public void Brush(Tool t, Vector3 c, float dt, bool turned)
        {
            Begin(); var set = new List<KeyValuePair<int, float>>(); float f = Force; Each(c, Size, (k, i, j, d) =>
            {
                float w = Fall(d), y = L.RawHeight(k); if (w <= 0) return; int X = L.NX; switch (t)
                {
                    case Tool.Raise: y += (turned ? -1 : 1) * w * f * 14 * dt; break; case Tool.Smooth: { float m = (L.RawHeight(k - 1) + L.RawHeight(k + 1) + L.RawHeight(k - X) + L.RawHeight(k + X) + L.RawHeight(k - X - 1) + L.RawHeight(k + X + 1) + L.RawHeight(k - X + 1) + L.RawHeight(k + X - 1)) / 8; y = Mathf.Lerp(y, m, Mathf.Clamp01(w * f * 14 * dt)); break; }
                    case Tool.Flat: y = Mathf.Lerp(y, flat0, Mathf.Clamp01(w * f * 12 * dt)); break; case Tool.Rough: { var p = Spot(i, j); y += (Mathf.PerlinNoise(p.x * .13f + 300, p.y * .13f + 300) + .5f * Mathf.PerlinNoise(p.x * .37f + 90, p.y * .37f + 90) - .72f) * w * f * 9 * dt; break; }
                } set.Add(new KeyValuePair<int, float>(k, y));
            }); foreach (var q in set) High(q.Key, q.Value); L.Freshen(c.x - Size, c.z - Size, c.x + Size, c.z + Size, false);
        }
        public void Stamp(Vector3 c, bool turned)
        {
            Begin(); float s = turned ? -1 : 1, H = Tall * s, ca = Mathf.Cos(yaw * Mathf.Deg2Rad), sa = Mathf.Sin(yaw * Mathf.Deg2Rad); var set = new List<KeyValuePair<int, float>>(); Each(c, Size, (k, i, j, d) =>
            {
                float u = d / Size, w = 0, y = L.RawHeight(k); var p = Spot(i, j); switch (Shape)
                {
                    case 0: w = Mathf.Pow(Mathf.Cos(u * Mathf.PI / 2), 2) * (1 + .18f * (Mathf.PerlinNoise(p.x * .16f + 50, p.y * .16f) - .5f)); break; case 1: w = 1 - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(1 - Soft * .7f - .05f, 1, u)); break;
                    case 2: { float v = ((p.x - c.x) * ca - (p.y - c.z) * sa) / (Size * .38f), l = ((p.x - c.x) * sa + (p.y - c.z) * ca) / Size; w = Mathf.Exp(-v * v * 1.6f) * (1 - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.55f, 1, Mathf.Abs(l)))) * (1 - u * u * u) * (.85f + .3f * Mathf.PerlinNoise(l * 3 + 7, 3)); break; }
                    case 3: w = u < .62f ? Mathf.Lerp(-.75f, 1, Mathf.SmoothStep(0, 1, u / .62f)) : 1 - Mathf.SmoothStep(0, 1, (u - .62f) / .38f); break; case 4: { float v = (1 - u) * 4, n = Mathf.Floor(v); w = (n + Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.72f, 1, v - n))) / 4; break; } case 5: w = Mathf.Exp(-Mathf.Pow((u - .72f) / .13f, 2)); break;
                } set.Add(new KeyValuePair<int, float>(k, y + w * H));
            }); foreach (var q in set) High(q.Key, q.Value); End();
        }
        public void Ramp(Vector3 a, Vector3 b) { Begin(); var d = b - a; d.y = 0; float l = d.magnitude; if (l < 1) { End(); return; } d /= l; float r = Size; var set = new List<KeyValuePair<int, float>>(); Each((a + b) / 2, l / 2 + r, (k, i, j, _) => { var p = Spot(i, j); float u = (p.x - a.x) * d.x + (p.y - a.z) * d.z, v = Mathf.Abs((p.x - a.x) * d.z - (p.y - a.z) * d.x), e = Mathf.Max(0, Mathf.Max(-u, u - l)); float w = Fall(Mathf.Sqrt(v * v + e * e)); if (w > 0) set.Add(new KeyValuePair<int, float>(k, Mathf.Lerp(L.RawHeight(k), Mathf.Lerp(a.y, b.y, Mathf.Clamp01(u / l)), w))); }); foreach (var q in set) High(q.Key, q.Value); End(); }
        static readonly Color32[] Coats = { new Color32(131, 188, 92, 170), new Color32(86, 150, 78, 190), new Color32(196, 158, 80, 170), new Color32(92, 128, 70, 90), new Color32(178, 140, 104, 90), new Color32(232, 212, 168, 60), new Color32(158, 150, 160, 40), new Color32(238, 243, 252, 40), new Color32(188, 158, 120, 60), new Color32(140, 102, 74, 80) };
        public void PaintAt(Vector3 c, float dt)
        {
            Begin(); int i0 = int.MaxValue, j0 = i0, i1 = 0, j1 = 0; Each(c, Size, (k, i, j, d) =>
            {
                float w = Coat == 8 ? 1 : Mathf.Clamp01(Fall(d) * Force * 16 * dt + (dt >= 1 ? 1 : 0)); if (w <= 0) return; Touch(k); var q = L.Now(k); if (Coat == 8) { float road = Mathf.Clamp((d - Mathf.Max(.2f, Size - 2.6f)) * 16, 0, 255); if (road < q.a.r) q.a.r = (byte)road; if (d < Size - .5f) q.c = Color32.Lerp(q.c, Coats[8], .5f); }
                else { var to = Coats[Coat]; float n = Mathf.PerlinNoise(i * .31f + 9, j * .31f + 4) * .16f + .92f; to = new Color32((byte)Mathf.Min(255, to.r * n), (byte)Mathf.Min(255, to.g * n), (byte)Mathf.Min(255, to.b * n), to.a); q.c = Color32.Lerp(q.c, to, w); q.a.r = (byte)Mathf.Lerp(q.a.r, 255, w); q.b.g = (byte)Mathf.Lerp(q.b.g, Coat == 2 ? 220 : 0, w); q.b.a = (byte)Mathf.Lerp(q.b.a, Coat == 3 ? 150 : Mathf.Min((int)q.b.a, 60), w); if (Coat < 4 && w > .3f) q.bare &= 253; if (Coat >= 4 && w > .5f) q.bare |= 2; }
                L.Change(k, q); i0 = Mathf.Min(i0, i); i1 = Mathf.Max(i1, i); j0 = Mathf.Min(j0, j); j1 = Mathf.Max(j1, j);
            }); if (i1 >= i0) L.Repaint(i0, j0, i1, j1);
        }
        public void EraseAt(Vector3 c)
        {
            Begin(); if (KillThings) foreach (var s in L.Stands.ToArray()) if (s != ghostS && new Vector2(s.d.x - c.x, s.d.z - c.z).magnitude < Size) { L.Built.Remove(s.d); L.Fell(s); again = true; } int b = (KillTrees ? 1 : 0) | (KillGrass ? 2 : 0); if (b > 0) { bool any = false; Each(c, Size + 1, (k, i, j, d) => { var q = L.Now(k); if ((q.bare & b) == b) return; Touch(k); q.bare |= (byte)b; L.Change(k, q); any = true; }); if (any) L.Freshen(c.x - Size - 2, c.z - Size - 2, c.x + Size + 2, c.z + Size + 2, true); }
        }
        float scatterIn; readonly System.Random R = new System.Random(); float Rnd(float a, float b) { return a + (b - a) * (float)R.NextDouble(); }
        public int ScatterAt(Vector3 c, int tries)
        {
            if (ticked.Count == 0) { Say("Tick something on the shelf first"); return 0; } Begin(); var all = new List<string>(ticked); int n = 0; for (int i = 0; i < tries; i++)
            {
                string k = Full(all[R.Next(all.Count)]); float a = Rnd(0, 6.283f), r = Size * Mathf.Sqrt(Rnd(0, 1)), x = c.x + Mathf.Sin(a) * r, z = c.z + Mathf.Cos(a) * r, s = First(k) * Rnd(1 - Wild_, 1 + Wild_), gap = (k.StartsWith("t:") ? s * .34f : k.StartsWith("p:") ? .5f * s : 1.6f * s) * Mathf.Lerp(2.2f, .55f, Dense / 10); float y = Isle.Ground(x, z); if (y < -.6f && !k.StartsWith("w:")) continue; bool near = false; foreach (var q in L.Stands) if (q != ghostS) { float dx = q.d.x - x, dz = q.d.z - z; if (dx * dx + dz * dz < gap * gap) { near = true; break; } } if (near) continue; float sl = Mathf.Max(Mathf.Abs(Isle.Ground(x + 1, z) - y), Mathf.Abs(Isle.Ground(x, z + 1) - y)); if (sl > .9f && !k.Contains("rag") && !k.Contains("Rock")) continue; Put(k, new Vector3(x, y - (k.StartsWith("t:") ? .1f : .03f), z), Rnd(0, 360), s); n++; again = true;
            } return n;
        }

        // ---- the hand ----
        Vector3? hitG; static readonly bool[] was_ = new bool[3]; float strokeT; Vector3 lastAt;
        static Vector3? Land(Ray r) { float t = 0, st = .5f; var p = r.origin; float d0 = p.y - Isle.Ground(p.x, p.z); if (d0 < 0) return null; while (t < 1500) { t += st; p = r.GetPoint(t); float d = p.y - Isle.Ground(p.x, p.z); if (d < 0) { float a = t - st, b = t; for (int i = 0; i < 14; i++) { float m = (a + b) / 2; var q = r.GetPoint(m); if (q.y < Isle.Ground(q.x, q.z)) b = m; else a = m; } p = r.GetPoint(b); p.y = Isle.Ground(p.x, p.z); return p; } st = Mathf.Clamp(d * .4f, .3f, 12); } return null; }
        // the pieces of the kit find their own place: on a grid of a metre and a half, on top of the piece one points at, or level with the piece next door
        Vector3 Fitted(Ray r, Vector3 land)
        {
            float g = Snap > 0 ? Snap : 1.5f, best = (land - r.origin).magnitude, d; Isle.Stand on = null; foreach (var s in L.Stands) if (s != ghostS && Isle.House.Contains(s.d.k) && Hits(s.t, s.mesh, s.box, r, out d) && d < best) { best = d; on = s; } Func<Vector3, float, float, Vector3> at = (q, x, z) => new Vector3(x + Mathf.Round((q.x - x) / g) * g, 0, z + Mathf.Round((q.z - z) / g) * g);
            if (on != null) { var p = at(r.GetPoint(best), on.d.x, on.d.z); float h = on.mesh.bounds.max.y * on.d.s; p.y = on.d.y + (h > 2.6f && h < 3.6f ? 3 * on.d.s : h < .3f ? .12f * on.d.s : h); return p; }
            Isle.Stand by = null; float n = 5.2f; foreach (var s in L.Stands) if (s != ghostS && Isle.House.Contains(s.d.k)) { float e = new Vector2(s.d.x - land.x, s.d.z - land.z).magnitude; if (e < n || by != null && Mathf.Abs(e - n) < .01f && s.d.y < by.d.y) { n = e; by = s; } } if (by == null) { var p = at(land, 0, 0); p.y = Isle.Ground(p.x, p.z); return p; } { var p = at(land, by.d.x, by.d.z); float low = by.d.y; foreach (var s in L.Stands) if (s != ghostS && Isle.House.Contains(s.d.k) && new Vector2(s.d.x - land.x, s.d.z - land.z).magnitude < 7) low = Mathf.Min(low, s.d.y); p.y = Mathf.Abs(low - Isle.Ground(p.x, p.z)) < 2 ? low : Isle.Ground(p.x, p.z); return p; }
        }
        Vector3 Snapped(Vector3 p) { if (Snap <= 0) return p; p.x = Mathf.Round(p.x / Snap) * Snap; p.z = Mathf.Round(p.z / Snap) * Snap; return p; }
        void Update()
        {
            var K = Keyboard.current; if (K == null) return; if (!on) return; var M = Mouse.current; float dt = Time.unscaledDeltaTime; saidT -= dt; var mp = M.position.ReadValue(); MKeys.RMouse = mp; MKeys.RClick = M.leftButton.wasPressedThisFrame; MKeys.RHeld = M.leftButton.isPressed; MKeys.RWheel = 0; Mx.Feed(MKeys.RClick, MKeys.RHeld, Over_ ? Mathf.Clamp(M.scroll.ReadValue().y, -1, 1) : 0);
            bool ctrl = K.leftCtrlKey.isPressed, shift = K.leftShiftKey.isPressed, alt = K.leftAltKey.isPressed; if (finding) return;
            // the eye
            if (M.rightButton.isPressed) { var d = M.delta.ReadValue(); yaw += d.x * .16f; pitch = Mathf.Clamp(pitch - d.y * .16f, -85, 89); } if (!ctrl) { var go = Quaternion.Euler(pitch, yaw, 0) * new Vector3((K.dKey.isPressed ? 1 : 0) - (K.aKey.isPressed ? 1 : 0), 0, (K.wKey.isPressed ? 1 : 0) - (K.sKey.isPressed ? 1 : 0)) + Vector3.up * ((K.eKey.isPressed ? 1 : 0) - (K.qKey.isPressed ? 1 : 0)); float high = Mathf.Max(2, eye.y - Isle.Ground(eye.x, eye.z)); eye += go * dt * Mathf.Clamp(high * .9f, 7, 70) * (shift && M.rightButton.isPressed || shift && !M.leftButton.isPressed ? 3 : 1); eye.y = Mathf.Max(eye.y, Isle.Ground(eye.x, eye.z) + .6f); }
            if (ctrl && K.zKey.wasPressedThisFrame) { if (shift) Redo(); else Undo(); return; } if (ctrl && K.yKey.wasPressedThisFrame) { Redo(); return; } if (ctrl && K.sKey.wasPressedThisFrame) { Save(); return; } if (ctrl && K.dKey.wasPressedThisFrame) { Copy_(); return; } if (K.deleteKey.wasPressedThisFrame) { Remove(); return; } if (K.escapeKey.wasPressedThisFrame) { if (Picked.Count > 0) Picked.Clear(); else Now = Tool.Choose; } if (K.fKey.wasPressedThisFrame && Picked.Count > 0) { var b = BoxOf(Picked[0]); eye = b.center - Quaternion.Euler(pitch, yaw, 0) * Vector3.forward * (b.extents.magnitude * 2.2f + 3); } if (K.endKey.wasPressedThisFrame) Down_();
            if (K.leftBracketKey.isPressed) Size = Mathf.Max(1.5f, Size * (1 - dt)); if (K.rightBracketKey.isPressed) Size = Mathf.Min(80, Size * (1 + dt)); if (K.gKey.wasPressedThisFrame) Snap = Snap <= 0 ? 1 : 0;
            var ray = Cam.C.ScreenPointToRay(mp); hitG = Over_ || M.rightButton.isPressed ? null : Land(ray); float wh = Over_ ? 0 : Mathf.Clamp(M.scroll.ReadValue().y, -1, 1); Hand(ray, M.leftButton.wasPressedThisFrame && !Over_, M.leftButton.isPressed, M.leftButton.wasReleasedThisFrame, M.rightButton.wasPressedThisFrame, wh, shift, alt, dt); if (again && sb == null) { again = false; L.Regrow(); } else if (again && Time.frameCount % 6 == 0) L.Regrow(); if (dirtyWalls && !M.leftButton.isPressed && Time.unscaledTime > wallT) { wallT = Time.unscaledTime + 3; dirtyWalls = false; L.Rewall(); }
        }
        float wallT;
        void Hand(Ray ray, bool press, bool hold, bool free, bool right, float wh, bool shift, bool alt, float dt)
        {
            if (Now != Tool.Put) Drop(); bool brush = Now >= Tool.Scatter && Now != Tool.Ramp; if (hitG != null && (brush || Now == Tool.Ramp)) { Ring(hitG.Value, Size, Now == Tool.Erase || shift && (Now == Tool.Raise || Now == Tool.Stamp) ? Fx.Fire : Fx.Teal); Ring(hitG.Value, Size * (1 - Soft), new Color(1, 1, 1), .35f); if (wh != 0) Size = Mathf.Clamp(Size * (1 + wh * .12f), 1.5f, 80); }
            switch (Now)
            {
                case Tool.Choose:
                    if (press) { var p = Under(ray, hitG); if (p == null) { if (!shift) Picked.Clear(); } else { var have = Picked.Find(q => q.s == p.s && q.own == p.own); if (shift && have != null) Picked.Remove(have); else if (have == null) { if (!shift) Picked.Clear(); Picked.Add(p); } if (hitG != null) { dragging = true; dragFrom = hitG.Value; dragAt = new List<Vector3>(); foreach (var q in Picked) dragAt.Add(PosOf(q)); } } }
                    else if (hold && dragging && hitG != null) { var d = hitG.Value - dragFrom; if (sb == null && new Vector2(d.x, d.z).magnitude < .25f) break; Begin(); for (int i = 0; i < Picked.Count && i < dragAt.Count; i++) { var o = dragAt[i]; var q = Snapped(new Vector3(o.x + d.x, 0, o.z + d.z)); q.y = o.y + (Picked[i].s != null && Picked[i].s.d.k == "water" ? 0 : Isle.Ground(q.x, q.z) - Isle.Ground(o.x, o.z)); Shift(Picked[i], q); } }
                    if (free) { dragging = false; if (sb != null) End(); } if (wh != 0 && Picked.Count > 0) { Begin(); wheelT = .35f; foreach (var p in Picked) { var q = PosOf(p); if (alt) q.y += wh * .1f; Shift(p, q, shift || alt ? 0 : wh * (Snap > 0 ? 15 : 5), shift ? 1 + wh * .05f : 1); } } if (wheelT > 0 && (wheelT -= dt) <= 0 && !dragging && sb != null) End(); break;
                case Tool.Put:
                    if (right) { Now = Tool.Choose; break; } string k = Full(Pick_); if (ghostS != null && ghostS.d.k != k) Drop(); if (hitG == null) { if (ghostS != null) { ghostS.d.y = -999; L.Fit(ghostS); } break; } if (ghostS == null) { ghost.k = k; ghost.s = First(k); ghost.y = 0; lift = 0; ghostS = L.Raise(ghost); }
                    bool fit = Isle.House.Contains(k); if (wh != 0) { if (alt) lift += wh * (fit ? .5f : .1f); else if (fit && !shift) ghost.ry = Mathf.Repeat(Mathf.Round((ghost.ry + Mathf.Sign(wh) * 90) / 90) * 90, 360); else if (shift) ghost.s = Mathf.Clamp(ghost.s * (1 + wh * .06f), .05f, 100); else ghost.ry = Mathf.Repeat(ghost.ry + wh * 15, 360); } { var p = fit ? Fitted(ray, hitG.Value) : Snapped(hitG.Value); ghost.x = p.x; ghost.z = p.z; ghost.y = (fit ? p.y : Isle.Ground(p.x, p.z)) + lift - (k == "water" ? .05f : 0); if (Slope && k != "water" && !fit) { float e = .8f; var n = new Vector3(Isle.Ground(p.x - e, p.z) - Isle.Ground(p.x + e, p.z), 2 * e, Isle.Ground(p.x, p.z - e) - Isle.Ground(p.x, p.z + e)).normalized; var q = (Quaternion.FromToRotation(Vector3.up, n) * Quaternion.Euler(0, ghost.ry, 0)).eulerAngles; ghost.rx = q.x; ghost.rz = q.z; } else ghost.rx = ghost.rz = 0; L.Fit(ghostS); if (Isle.IsTree(k) || Isle.IsPlant(k)) { L.Sketch(ghost); } Box_(ghostS.box, Fx.Teal); }
                    if (press) { Begin(); var d = ghost.Copy(); L.Built.Add(d); L.Raise(d); End(); if (Turned && !Isle.IsHand(k) && !k.StartsWith("part") && !k.Contains("Wall")) ghost.ry = Rnd(0, 360); Sfx.Play("tick", .5f); } break;
                case Tool.Scatter: if (hold && hitG != null && !Over_) { scatterIn -= dt; if (scatterIn <= 0) { scatterIn = .07f; ScatterAt(hitG.Value, Mathf.CeilToInt(Size * .25f)); } } if (free) End(); break;
                case Tool.Raise: case Tool.Smooth: case Tool.Flat: case Tool.Rough: if (press && hitG != null) { flat0 = hitG.Value.y; working = true; } if (hold && working && hitG != null) Brush(Now, hitG.Value, Mathf.Min(dt, .05f), shift); if (free) { working = false; End(); } break;
                case Tool.Stamp: if (press && hitG != null) Stamp(hitG.Value, shift); break;
                case Tool.Ramp: if (press && hitG != null) { ramp0 = hitG.Value; ramping = true; } if (ramping && hitG != null) { Ring(ramp0, Size, Fx.Gold); Fx.Strip(ramp0 + Vector3.up * .5f, hitG.Value + Vector3.up * .5f, .12f, .12f, Fx.Gold, 1, 1, false); if (free) { ramping = false; Ramp(ramp0, hitG.Value); } } break;
                case Tool.Paint: if (press) working = true; if (hold && working && hitG != null) PaintAt(hitG.Value, Mathf.Min(dt, .05f)); if (free) { working = false; End(); } break;
                case Tool.Erase: if (press) working = true; if (hold && working && hitG != null) { if (sb == null || (hitG.Value - lastAt).magnitude > Size * .25f) { lastAt = hitG.Value; EraseAt(hitG.Value); } } if (free) { working = false; End(); } break;
            }
            foreach (var p in Picked) Box_(BoxOf(p), Fx.Gold);
        }
        bool working; float wheelT, lift;
        static void Ring(Vector3 c, float r, Color k, float a = 1) { int n = Mathf.Clamp((int)(r * 5), 24, 96); Vector3 o = Vector3.zero; for (int i = 0; i <= n; i++) { float g = i * Mathf.PI * 2 / n; var p = new Vector3(c.x + Mathf.Sin(g) * r, 0, c.z + Mathf.Cos(g) * r); p.y = Isle.Ground(p.x, p.z) + .12f; if (i > 0) Fx.Strip(o, p, .05f + r * .004f, .05f + r * .004f, k, a, a, false); o = p; } }
        static void Box_(Bounds b, Color k) { Vector3 a = b.min, c = b.max; float w = .02f + b.extents.magnitude * .008f; Action<float, float, float, float, float, float> l = (x, y, z, X, Y, Z) => Fx.Strip(new Vector3(x, y, z), new Vector3(X, Y, Z), w, w, k, 1, 1, false); foreach (float y in new[] { a.y, c.y }) { l(a.x, y, a.z, c.x, y, a.z); l(c.x, y, a.z, c.x, y, c.z); l(c.x, y, c.z, a.x, y, c.z); l(a.x, y, c.z, a.x, y, a.z); } foreach (float x in new[] { a.x, c.x }) foreach (float z in new[] { a.z, c.z }) l(x, a.y, z, x, c.y, z); }

        // ---- small pictures of the things ----
        readonly Dictionary<string, RenderTexture> thumbs = new Dictionary<string, RenderTexture>(); readonly Queue<string> want = new Queue<string>(); Camera cam; int thumbAt = -1;
        Texture Thumb(string k) { RenderTexture t; k = Full(k); if (thumbs.TryGetValue(k, out t)) return t; if (!want.Contains(k) && want.Count < 40) want.Enqueue(k); return null; }
        void LateUpdate()
        {
            if (!on || want.Count == 0 || Time.frameCount % 2 == 0) return; string k = want.Dequeue(); Mesh m; Material a, b; Matrix4x4 at; var rt = new RenderTexture(128, 128, 24) { antiAliasing = 4 }; thumbs[k] = rt; if (!L.Look(k, out m, out a, out b, out at)) { thumbs[k] = null; rt.Release(); return; }
            if (!cam) { var g = new GameObject("thumb"); g.transform.SetParent(transform, false); cam = g.AddComponent<Camera>(); cam.enabled = false; cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color(.10f, .20f, .30f); cam.fieldOfView = 24; cam.farClipPlane = 400; cam.nearClipPlane = .05f; }
            var o = new Vector3(3000, 500, 3000); var B = m.bounds; float s = (k.StartsWith("t:") ? 3f : 2f) / Mathf.Max(.01f, (B.size).magnitude * at.lossyScale.x), w = s * at.lossyScale.x; var q = new GameObject("thing"); q.transform.position = o - B.center * w; q.transform.localScale = Vector3.one * w; q.AddComponent<MeshFilter>().sharedMesh = m; var r = q.AddComponent<MeshRenderer>(); r.sharedMaterials = b && m.subMeshCount > 1 ? new[] { a, b } : new[] { a }; cam.transform.position = o + new Vector3(2.6f, 1.7f, 4.2f); cam.transform.LookAt(o); cam.targetTexture = rt; cam.Render(); cam.targetTexture = null; DestroyImmediate(q);
        }

        // ---- the panels ----
        bool Over_; float W, H;
        void OnGUI()
        {
            if (!on) return; var e = Event.current; if (finding && e.type == EventType.KeyDown) { if (e.keyCode == KeyCode.Escape || e.keyCode == KeyCode.Return) finding = false; else if (e.keyCode == KeyCode.Backspace) { if (find.Length > 0) find = find.Substring(0, find.Length - 1); } else if (e.character >= ' ' && find.Length < 20) find += e.character; scroll = 0; e.Use(); return; } if (e.type != EventType.Repaint) return; GUI.depth = -10; Mx.Begin(); W = Mx.W; H = Mx.H; bool over = false; Action<float, float, float, float> pan = (x, y, w, h) => { Mx.Plate(x, y, w, h, .95f); if (Mx.Over(x, y, w, h)) over = true; };
            // the tools
            float px = 14, py = 74, pw = 262, ph = ToolName.Length * 46 + 26; pan(px, py, pw, ph); for (int i = 0; i < ToolName.Length; i++) { float y = py + 13 + i * 46; bool a = (int)Now == i, o = Mx.Point(px + 12, y, pw - 24, 42); float q = Mx.Ease(px, y, a || o); Mx.Card(px + 12, y, pw - 24, 42, a ? Mx.Warm(Mx.Accent) : new Color(.11f, .23f, .34f, .5f + .5f * q)); if (a) Mx.CardRim(px + 12, y, pw - 24, 42, Mx.Gold); Mx.Sign(ToolSign[i], px + 22, y + 9, 24, a ? Color.white : Mx.Soft); Mx.Text(px + 56, y, pw - 74, 41, ToolName[i], 18, a ? Color.white : Mx.Cream, TextAnchor.MiddleLeft, Mx.Bold); if (Mx.Hit(px + 12, y, pw - 24, 42)) { Now = (Tool)i; End(); } }
            // the head
            pan(14, 12, W - 28, 54); Mx.Head(34, 18, 260, "World builder", 26, Mx.Cream); float X = 290; if (Mx.Btn(X, 18, 100, 40, "Undo", false, at > 0, 18)) Undo(); if (Mx.Btn(X + 108, 18, 100, 40, "Redo", false, at < steps.Count, 18)) Redo(); if (Mx.Btn(X + 216, 18, 130, 40, Unsaved ? "Save" : "Saved", Unsaved, true, 18)) Save(); X += 366; int c = Mx.Chips(X, 19, 330, new[] { "Free", "0.5 m", "1 m", "2 m", "5 m" }, Snap <= 0 ? 0 : Snap < .6f ? 1 : Snap < 1.5f ? 2 : Snap < 3 ? 3 : 4, 38, false, 17); if (c >= 0) Snap = new[] { 0, .5f, 1, 2, 5 }[c]; Mx.Text(X + 340, 18, 300, 40, hitG != null ? "x " + hitG.Value.x.ToString("0.0") + "   z " + hitG.Value.z.ToString("0.0") + "   height " + hitG.Value.y.ToString("0.0") : "", 17, Mx.Soft, TextAnchor.MiddleLeft); if (Mx.Btn(W - 190, 18, 160, 40, "Play from here", true, true, 18)) { Mx.End(); Close(true); return; }
            // what the tool can be set to
            float sx = 14, sy = py + ph + 10, sw = 262, sh = H - sy - 14, y0 = sy + 14; pan(sx, sy, sw, sh); Func<int, string, float, float, float, float, string, float> bar = (id, n, v, lo, hi, st, u) => { Mx.Text(sx + 16, y0, 130, 24, n, 16, Mx.Soft, TextAnchor.MiddleLeft); Mx.Text(sx + sw - 96, y0, 80, 24, v.ToString(st < .1f ? "0.00" : st < 1 ? "0.0" : "0") + u, 16, Mx.Cream, TextAnchor.MiddleRight, Mx.Bold); Mx.Slide(id, sx + 20, y0 + 18, sw - 40, ref v, lo, hi, st); y0 += 54; return v; }; Action<string, bool, Action> tick = (n, v, f) => { Mx.Text(sx + 16, y0, sw - 110, 38, n, 16, Mx.Cream, TextAnchor.MiddleLeft); if (Mx.Switch(sx + sw - 92, y0, v)) f(); y0 += 42; };
            if (Now >= Tool.Scatter) Size = bar(801, "Size of the brush", Size, 1.5f, 80, .5f, " m"); if (Now == Tool.Raise || Now == Tool.Smooth || Now == Tool.Flat || Now == Tool.Rough || Now == Tool.Paint) Force = bar(802, "Strength", Force, .05f, 1, .05f, ""); if (Now >= Tool.Raise && Now <= Tool.Ramp || Now == Tool.Paint || Now == Tool.Stamp && Shape == 1) Soft = bar(803, "Soft edge", Soft, .05f, 1, .05f, ""); if (Now == Tool.Stamp) Tall = bar(804, "Height", Tall, .5f, 60, .5f, " m"); if (Now == Tool.Scatter) { Dense = bar(805, "How dense", Dense, 0, 10, .5f, ""); Wild_ = bar(806, "Different sizes", Wild_, 0, .8f, .05f, ""); }
            if (Now == Tool.Stamp) for (int i = 0; i < Shapes.Length; i++) { if (Mx.Btn(sx + 14 + i % 2 * 118, y0 + i / 2 * 44, 114, 38, Shapes[i], Shape == i, true, 16)) Shape = i; } if (Now == Tool.Paint) for (int i = 0; i < Grounds.Length; i++) { float bx = sx + 14 + i % 2 * 118, by = y0 + i / 2 * 40; Mx.Card(bx, by, 114, 36, (Color)new Color32(Coats[i].r, Coats[i].g, Coats[i].b, 255)); if (Coat == i) Mx.CardRim(bx, by, 114, 36, Mx.Gold); Mx.Point(bx, by, 114, 36); Mx.Text(bx, by, 114, 35, Grounds[i], 15, Mx.Ink, TextAnchor.MiddleCenter, Mx.Bold); if (Mx.Hit(bx, by, 114, 36)) Coat = i; }
            if (Now == Tool.Erase) { tick("Trees", KillTrees, () => KillTrees = !KillTrees); tick("Grass and flowers", KillGrass, () => KillGrass = !KillGrass); tick("What I put down", KillThings, () => KillThings = !KillThings); } if (Now == Tool.Put) { tick("Turn each at random", Turned, () => Turned = !Turned); tick("Lean with the slope", Slope, () => Slope = !Slope); } if (Now >= Tool.Raise && Now <= Tool.Stamp && Now != Tool.Stamp) tick("Things follow", Follow, () => Follow = !Follow);
            if (Now == Tool.Choose) { if (Picked.Count == 0) Mx.Text(sx + 16, y0, sw - 32, 120, "Nothing chosen. Houses, props and rocks of the island can be chosen too, not only what you put down.", 16, Mx.Soft, TextAnchor.UpperLeft, null, true); else { var p = Picked[0]; Mx.Text(sx + 16, y0, sw - 32, 26, Picked.Count > 1 ? Picked.Count + " things" : Nice(p.s != null ? p.s.d.k : L.OwnName(p.own)), 19, Mx.Gold, TextAnchor.MiddleLeft, Mx.Bold); y0 += 30; var v = PosOf(p); Mx.Text(sx + 16, y0, sw - 32, 22, "x " + v.x.ToString("0.0") + "  z " + v.z.ToString("0.0") + "  up " + (v.y - Isle.Ground(v.x, v.z)).ToString("0.0"), 15, Mx.Soft, TextAnchor.MiddleLeft); y0 += 30; if (Mx.Btn(sx + 14, y0, 114, 38, "Copy", false, true, 16)) Copy_(); if (Mx.Btn(sx + 132, y0, 114, 38, "Take away", false, true, 16)) Remove(); y0 += 44; if (Mx.Btn(sx + 14, y0, 114, 38, "To the ground", false, true, 15)) Down_(); if (Mx.Btn(sx + 132, y0, 114, 38, "Look at it", false, true, 16) && Picked.Count > 0) { var b = BoxOf(Picked[0]); eye = b.center - Quaternion.Euler(pitch, yaw, 0) * Vector3.forward * (b.extents.magnitude * 2.2f + 3); } } }
            // the shelf
            if (Now == Tool.Put || Now == Tool.Scatter)
            {
                float w = 372, x = W - w - 14, y = 74, h = H - 88; pan(x, y, w, h); float cy = y + 14; for (int i = 0; i < shelves.Count; i++) { float bx = x + 14 + i % 3 * 116, by = cy + i / 3 * 36; if (Mx.Btn(bx, by, 112, 32, shelves[i].n, shelf == i && find == "", true, 14)) { shelf = i; scroll = 0; find = ""; } } cy += (shelves.Count + 2) / 3 * 36 + 6; Mx.Card(x + 14, cy, w - 28, 36, new Color(.05f, .11f, .18f, .95f)); Mx.CardRim(x + 14, cy, w - 28, 36, finding ? Mx.Gold : Mx.Of(Mx.Faint, .6f)); Mx.Point(x + 14, cy, w - 28, 36); Mx.Text(x + 28, cy, w - 56, 35, find == "" && !finding ? "Search" : find + (finding && Mx.Pulse(8) > .5f ? "|" : ""), 17, find == "" ? Mx.Faint : Mx.Cream, TextAnchor.MiddleLeft); if (Mx.Hit(x + 14, cy, w - 28, 36)) finding = true; else if (Mx.Click && finding) finding = false; cy += 44;
                var l = shelves[shelf].k; if (find != "") { l = new List<string>(); foreach (var s in shelves) foreach (var k in s.k) if (Nice(k).IndexOf(find, StringComparison.OrdinalIgnoreCase) >= 0) l.Add(k); } if (find == "" && shelves[shelf].n == "Trees") { for (int i = 0; i < 9; i++) { float bx = x + 14 + i * 38.6f; Color q = TintOf(i); Mx.Img("disc", bx, cy, 36, 36); Mx.Img("discfill", bx + 4, cy + 4, 28, 28, q); if (tint == i) Mx.Img("star", bx + 10, cy + 10, 16, 16, Color.white); Mx.Point(bx, cy, 36, 36); if (Mx.Hit(bx, cy, 36, 36)) tint = i; } cy += 44; }
                float ih = y + h - cy - 12, cs = 108, g = 8; int rows = (l.Count + 2) / 3; float all = rows * (cs + g + 14); float wh = Mx.Wheel(x, cy, w, ih); if (wh != 0) scroll = Mathf.Clamp(scroll - wh * 122, 0, Mathf.Max(0, all - ih)); int r0 = Mathf.FloorToInt(scroll / 130); for (int i = r0 * 3; i < l.Count; i++) { float bx = x + 14 + i % 3 * (cs + g), by = cy + (i / 3 - r0) * 130; if (by + 122 > cy + ih) break; string k = l[i]; bool a = Now == Tool.Scatter ? ticked.Contains(k) : Pick_ == k, o = Mx.Point(bx, by, cs, 122); Mx.Card(bx, by, cs, 122, new Color(.10f, .20f, .30f, .95f)); var t = Thumb(k); if (t) Mx.Pic(t, bx + 4, by + 4, cs - 8, 90, Color.white, 6); else if (k.StartsWith("w:")) Mx.Sign("paw", bx + 34, by + 26, 40, Mx.Soft); else if (k == "water") Mx.Sign("drop", bx + 34, by + 26, 40, Fx.Ice); Mx.Text(bx + 4, by + 95, cs - 8, 24, Nice(k), 14, a ? Mx.Gold : Mx.Cream, TextAnchor.MiddleCenter, Mx.Bold); if (a || o) Mx.CardRim(bx, by, cs, 122, a ? Mx.Gold : Mx.Of(Mx.Gold, .5f)); if (Mx.Hit(bx, by, cs, 122)) { if (Now == Tool.Scatter) { if (!ticked.Remove(k)) ticked.Add(k); } else Pick_ = k; } } if (all > ih) Mx.Bar_(x + w - 12, cy, ih, Mathf.RoundToInt(scroll), Mathf.RoundToInt(ih), Mathf.RoundToInt(all));
            }
            string s_ = saidT > 0 ? said : Hint[(int)Now]; float tw = Mathf.Min(Mx.Wide(s_, 18) + 50, W - 700); Mx.Box(W / 2 - tw / 2, H - 56, tw, 40, new Color(.05f, .11f, .19f, .9f), 10); Mx.Text(W / 2 - tw / 2 + 10, H - 57, tw - 20, 40, s_, 18, saidT > 0 ? Mx.Gold : Mx.Cream, TextAnchor.MiddleCenter); Over_ = over || Mx.Dragging; Mx.End();
        }
        Color TintOf(int i) { Mesh m; Material a, b; Matrix4x4 q; if (!L.Look("t:0:" + i, out m, out a, out b, out q) || !b) return Color.green; var c = b.GetVector("_C2"); return new Color(c.x, c.y, c.z); }
        // for the tests
        public void See(Vector3 p, float y, float x) { eye = p; yaw = y; pitch = x; } public void Tick_(string k) { ticked.Clear(); foreach (var q in k.Split(',')) ticked.Add(q); } public void Done() { End(); } public void Shelf_(string n) { int i = shelves.FindIndex(q => q.n == n); if (i >= 0) { shelf = i; scroll = 0; find = ""; if (shelves[i].k.Count > 0) Pick_ = shelves[i].k[0]; } } public string State { get { return L.Built.Count + " things, " + L.Changed.Count + " cells, " + L.Moved.Count + " moved, " + at + " steps"; } } public int Find(string n) { for (int i = 0; i < L.Owns; i++) if (L.OwnName(i) == n) return i; return -1; } public void MoveOwn(int i, Vector3 by) { Begin(); var p = new Pick { own = i }; Shift(p, PosOf(p) + by, 30); End(); }
    }
}
#endif
