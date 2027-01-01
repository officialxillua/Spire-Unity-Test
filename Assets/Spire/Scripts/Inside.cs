// The rooms behind the shop doors of the city.
// A room does not exist until somebody walks up to its door: it is read and unpacked beside the game, stands ready by the time the door opens, and is thrown away once one has left.
// There is no dark moment. The doorway becomes a real opening: from the street one sees the room through it, the leaf swings, the hero walks in and the eye follows. The opening inside is as large as the door outside.
using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Text;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.Rendering;

namespace SpireTest
{
    /// one floor of a house that has as many floors as it shows outside: its height, how high things may stand, the rectangle for furniture (left, right, front, back), where one walks, what stands in the way, the flight that leads up from it
    /// (foot x, z, way up x, z, length, width, side of the room: 1, -1 or 0, height of a step), what must stay free of furniture, and which walls carry pictures (1 front, 2 right, 4 back, 8 left).
    /// h: how high a thing may be at a place: planes a + b x + c z, the lowest counts, so that a roof can slope
    [Serializable] public class LevelD { public string n; public float y, top; public float[] R, z, B, s, f, h, /* walls that go round: from x, z to x, z, the room on the left */ w, /* where new steps came into a house that may be furnished already (NestStairs.cs), seven numbers each: x, z, turn, width, depth, how high they are, up to where nothing may hang */ t; public int walls, /* 1: a landing between two flights. It is no floor: nothing stands on it and it has no number */ land; }
    [Serializable] public class RoomD { public LevelD[] lv; /* 1: the last part of the file is not drawn, it holds the eye: walls, floors, steps, no rails and beams */ public int eye; /* seats that belong to the house: x, z, height of its floor, which way one looks, how high one sits */ public float[] sit; /* where the whelp sleeps */ public float[] pet; public bool High { get { return lv != null && lv.Length > 0; } } /* how often the stairs of a house were rebuilt under the furniture */ public int turn; /* the floors without the landings: furniture is numbered by these, so that no landing ever moves the numbers in a save */ [NonSerialized] LevelD[] rooms; public LevelD[] Rooms { get { return rooms ?? (rooms = Array.FindAll(lv, l => l.land == 0)); } } /* the floor that level k of the way up is, or the one below a landing */ public int FloorOf(int k) { int n = -1; for (int i = 0; i <= k && i < lv.Length; i++) if (lv[i].land == 0) n++; return Mathf.Max(0, n); } public string n, k; public float[] R, door, st, sb, B, B1, z0, z1, counter, lamps, hearth, F, at, leaf, IR, games, /* the door as it is painted outside (DoorLeaf.cs) */ hang, pane; public float U, H, RH, zf; }
    public class Inside : MonoBehaviour
    {
        public static Inside I; public static bool On { get { return I && I.state > 0; } } public static bool Auto { get { return I && I.way.Count > 0 || Inn.Auto; } } public static int Place { get { return I ? I.state > 0 ? I.now : -1 : -1; } }
        // ---- the doors: where they are is known at once, the rooms are not ----
        class Door { public int i, f; public string n; public Vector3 at, out_; public float w, h; public ShopD shop; } static List<Door> doors; /// doors inside the walls of the city: the first 32, and 200 to 399, the houses made to the measure of their outside
        public static bool InCity(int i) { return i < 32 || i >= 200 && i < 400; }
        class Part { public Vector3[] p; public byte[] v; public int[] i; public int n; } class Raw { public RoomD d; public Part[] m; }
        int now = -1, state; Task<Raw> reading; Raw raw; GameObject room; Transform[] leaves; Mesh mesh; Task bake; MeshCollider wall; float open, want, level, camK = 5; readonly List<Vector3> way = new List<Vector3>(); bool goingIn; float autoT; Vector3 eye, look; Renderer[] street; bool streetOff; readonly Vector4[] LP = new Vector4[8], LC = new Vector4[8]; static readonly int DM = Shader.PropertyToID("_SpireDoorM"), DS = Shader.PropertyToID("_SpireDoorS");
        public static readonly List<Spot> Spots = new List<Spot>();

        public static void Build(Transform city)
        {
            Shader.SetGlobalVector(DS, Vector4.zero); if (I) Destroy(I.gameObject); var t = Resources.Load<TextAsset>("SpireRooms/doors"); if (!t) return; doors = new List<Door>(); MD.Load(); var town = Array.FindAll(MD.F.shops, s => s.town == 0);
            foreach (var l in t.text.Split('\n')) { var q = l.Trim().Split('|'); if (q.Length < 8) continue; Func<int, float> f = k => float.Parse(q[k], System.Globalization.CultureInfo.InvariantCulture); var d = new Door { i = int.Parse(q[0]), n = q[1], at = new Vector3(f(2), f(3), f(4)), out_ = new Vector3(f(5), 0, f(6)).normalized, w = f(7), h = f(8) }; d.f = q.Length > 9 ? (int)f(9) : d.i; d.shop = InCity(d.i) ? Array.Find(town, s => s.n == d.n) : Array.Find(MD.F.shops, s => s.town > 0 && s.town < 3 && s.n == d.n); doors.Add(d); }
            var g = new GameObject("Inside"); g.transform.SetParent(city.parent, false); I = g.AddComponent<Inside>(); var town_ = new List<KeyValuePair<int, Vector3>>(); foreach (var d in doors) if (InCity(d.i)) town_.Add(new KeyValuePair<int, Vector3>(d.i, d.at)); Panes.Build(city.parent, town_);
        }
        // outside the walls the ground is not level
        float Ground(Door d) { if (InCity(d.i) || !Isle.I) return 0; var p = d.at + d.out_ * 1.7f; return Isle.I.Floor(p.x, p.z); }
        /// a door by its name. Two places may have the same name (Oak & Hide: one in the city, one in Fernshade). town: 0 inside the walls, more than 0 out in the land, less: wherever, and of several the one nearest to the hero
        static Door Named(string n, int town = -1) { if (doors == null) return null; Door b = null; float m = float.MaxValue; bool one = Game.I && Game.I.hero != null; var p = one ? Game.I.hero.pos : Vector3.zero; foreach (var d in doors) { if (d.n != n || town >= 0 && InCity(d.i) != (town == 0)) continue; float x = d.at.x - p.x, z = d.at.z - p.z, k = x * x + z * z; if (b == null || one && k < m) { b = d; m = k; } } return b; }
        /// where the door of a shop is, for the map
        public static bool DoorOf(string shop, out Vector2 at, int town = -1) { at = Vector2.zero; var d = Named(shop, town); if (d == null) return false; at = new Vector2(d.at.x, d.at.z); return true; }
        /// the nearest door out in the land, if one stands before it
        public static void NearDoor(Vector3 p, ref float best, ref int i, ref string n, ref Vector3 at) { if (doors == null || !I) return; foreach (var d in doors) { if (InCity(d.i) && !Arcade.Has(d.i)) continue; var v = p - d.at; if (Mathf.Abs(v.x) > 5 || Mathf.Abs(v.z) > 5) continue; var b4 = Arcade.Before(d.i, d.at, d.out_, 1.2f); v = p - b4; v.y = 0; float m = v.magnitude; if (m < best) { best = m; i = d.i; n = d.n; at = b4; } } }
        static byte[] pack; static byte[] Leaf(int i) { if (pack == null) { var t = Resources.Load<TextAsset>("SpireRooms/leaves"); pack = t ? t.bytes : new byte[4]; } int n = BitConverter.ToInt32(pack, 0); for (int k = 0; k < n; k++) if (BitConverter.ToInt32(pack, 4 + k * 12) == i) { var b = new byte[BitConverter.ToInt32(pack, 12 + k * 12)]; Buffer.BlockCopy(pack, BitConverter.ToInt32(pack, 8 + k * 12), b, 0, b.Length); return b; } return null; }
        /// for every door of the city: the spot before it, in place of the counter that stood in the street
        public static bool Spot(string shop, List<Spot> L) { var d = Named(shop, 0); if (d == null) return false; Spot(d, L); return true; }
        static void Spot(Door d, List<Spot> L) { L.Add(new Spot { p = new Vector3(d.at.x, 0, d.at.z) + d.out_ * 1.2f, r = 1.7f, quiet = true, say = "Enter " + d.n, go = () => I.Enter(d) }); }
        /// doors of the city that are neither a trade nor a house to live in: one can go in and look round (the shops of the palace quarter, homes of townspeople)
        public static void More(List<Spot> L) { if (doors != null) foreach (var d in doors) if (InCity(d.i) && (d.f >= 60 && d.f < 70 || d.f >= 90 && d.f < 96 || d.f >= 100 && d.f < 109)) Spot(d, L); }
        public static IEnumerable<KeyValuePair<Vector3, Vector3>> Doors { get { if (doors != null) foreach (var d in doors) yield return new KeyValuePair<Vector3, Vector3>(new Vector3(d.at.x, 0, d.at.z), d.out_); } }
        public static Vector3 WayOut(string shop) { var d = Named(shop); return d == null ? Vector3.forward : d.out_; }
        public static Vector3? DoorOf(string shop) { var d = Named(shop); return d == null ? (Vector3?)null : d.at + d.out_ * 2; }

        // ---- reading, beside the game ----
        void Read(Door d) { Drop(); now = d.i; var t = Resources.Load<TextAsset>("SpireRooms/r" + d.f); if (!t) { now = -1; return; } var b = t.bytes; Resources.UnloadAsset(t); var l = InCity(d.i) ? DoorLeaf.Of(d.i) : Leaf(d.i); bool land = !InCity(d.i); var fit = Arcade.For(d.i); var tint = Dwellers.Colours(d.i); /* a shared room, fitted to its house: Arcade.cs */ var fine = Fine.For(d.i); /* a house to live in, of which there are several: Fine.cs */ reading = Task.Run(() => { var r = Unpack(b); if (fine != null) { fine.Fit(r.m[0].v, r.m[0].n, r.m[0].i, false); var last = r.m[r.m.Length - 1]; if (r.d.eye > 0) fine.Fit(last.v, last.n, last.i, true); Fine.Plan(fine, r.d); } if (tint != null) Dwellers.Tint(tint, r.m[0].v, r.m[0].n); if (fit != null) { fit.Fit(r.m[0].v, r.m[0].n, ref r.m[0].i, 0); var e = r.m[r.m.Length - 1]; if (r.d.eye > 0) fit.Fit(e.v, e.n, ref e.i, 1); r.d.B = r.d.lv[0].B = fit.Boxes(r.d.lv[0].B); } if (land) LandDoors.Wide(r.m[0].v, r.m[0].n, r.d.door); if (l == null) return r; /* one room serves many houses; each has its own leaf */ var q = Unpack(l); int own = r.d.eye > 0 ? 1 : 0; var m = new Part[q.m.Length + 1 + own]; m[0] = r.m[0]; for (int k = 0; k < q.m.Length; k++) m[k + 1] = q.m[k]; if (own > 0) m[m.Length - 1] = r.m[r.m.Length - 1]; r.m = m; r.d.leaf = q.d.leaf; r.d.zf = q.d.zf; r.d.hang = q.d.hang; r.d.pane = q.d.pane; return r; }); }
        static Raw Unpack(byte[] z)
        {
            byte[] b; using (var o = new MemoryStream(z.Length * 3)) { using (var g = new GZipStream(new MemoryStream(z), CompressionMode.Decompress)) g.CopyTo(o); b = o.ToArray(); }
            int at = 0; Func<int> N = () => { int v = BitConverter.ToInt32(b, at); at += 4; return v; }; int hl = N(), parts = N(); var r = new Raw { m = new Part[parts] }; r.d = JsonUtility.FromJson<RoomD>(Encoding.UTF8.GetString(b, at, hl)); at += hl;
            for (int k = 0; k < parts; k++)
            {
                int n = N(), ni = N(); var q = new Part { n = n, p = new Vector3[n], v = new byte[n * 28], i = new int[ni] }; int P = at, No = P + n * 12, C = No + n * 4, L = C + n * 4, G = L + n * 4, X = G + (n + 3) / 4 * 4;
                // one row: place 12, direction 4, colour 4, light 4, glow 4
                for (int i = 0; i < n; i++) { int o = i * 28; Buffer.BlockCopy(b, P + i * 12, q.v, o, 12); Buffer.BlockCopy(b, No + i * 4, q.v, o + 12, 4); Buffer.BlockCopy(b, C + i * 4, q.v, o + 16, 4); Buffer.BlockCopy(b, L + i * 4, q.v, o + 20, 4); q.v[o + 24] = b[G + i]; }
                Buffer.BlockCopy(b, X, q.i, 0, ni * 4); at = X + ni * 4; r.m[k] = q;
            }
            return r;
        }
        static readonly VertexAttributeDescriptor[] Row = { new VertexAttributeDescriptor(VertexAttribute.Position, VertexAttributeFormat.Float32, 3), new VertexAttributeDescriptor(VertexAttribute.Normal, VertexAttributeFormat.SNorm8, 4), new VertexAttributeDescriptor(VertexAttribute.Color, VertexAttributeFormat.UNorm8, 4), new VertexAttributeDescriptor(VertexAttribute.TexCoord0, VertexAttributeFormat.UNorm8, 4), new VertexAttributeDescriptor(VertexAttribute.TexCoord1, VertexAttributeFormat.UNorm8, 4) };
        static Mesh Made(Part q, string n) { var m = new Mesh { name = n, indexFormat = IndexFormat.UInt32 }; m.SetVertexBufferParams(q.n, Row); m.SetVertexBufferData(q.v, 0, 0, q.v.Length, 0, MeshUpdateFlags.DontRecalculateBounds | MeshUpdateFlags.DontValidateIndices); m.SetIndices(q.i, MeshTopology.Triangles, 0, true); m.RecalculateBounds(); return m; }
        // the room is set behind its door, turned as the house is
        void Stand()
        {
            Lean.Lap(""); /* Juno: the marks cost nothing unless somebody counts (Lean.Laps) */ var d = doors.Find(q => q.i == now); var D = raw.d; D.n = d.n; room = new GameObject("Room, " + D.n); room.transform.SetParent(transform, false); room.transform.rotation = Quaternion.LookRotation(-d.out_); room.transform.position = d.at - room.transform.rotation * new Vector3(-D.door[0], 0, D.door[1] - .2f);
            Outlook.Open(now, room); Lean.Lap("room, views"); hang = new DoorLeaf(now, D, d.at, d.out_, d.w, d.h); Lean.Lap("room, door"); mesh = Made(raw.m[0], D.n); Lean.Lap("room, mesh"); var g = new GameObject("Walls and things"); g.transform.SetParent(room.transform, false); g.AddComponent<MeshFilter>().sharedMesh = mesh; var r = g.AddComponent<MeshRenderer>(); r.sharedMaterial = Mats.Get("SpireRoom"); r.shadowCastingMode = ShadowCastingMode.TwoSided; r.receiveShadows = false; whole = r; shell = null; /* KIT-SHADE 1 */ Lean.Lap(""); Works.Open(d.f, room); Lean.Lap("room, works"); /* what turns in it, Works.cs */
            leaves = new Transform[raw.m.Length - 1 - (D.eye > 0 ? 1 : 0)]; for (int i = 0; i < leaves.Length; i++) { var l = new GameObject("Leaf"); l.transform.SetParent(transform, false); l.transform.rotation = Quaternion.LookRotation(d.out_); l.transform.position = d.at + l.transform.rotation * new Vector3(D.leaf[i * 2], 0, D.zf); l.AddComponent<MeshFilter>().sharedMesh = Made(raw.m[i + 1], "Leaf"); var lr = l.AddComponent<MeshRenderer>(); lr.sharedMaterial = Mats.Get("SpireRoom"); lr.shadowCastingMode = ShadowCastingMode.Off; leaves[i] = l.transform; hang.Glass(l, i); } Lean.Lap("room, leaves");
            solid = D.eye > 0 ? Made(raw.m[raw.m.Length - 1], "Holds the eye") : mesh; turn = lift = turnTo = liftTo = slope = 0; shoulder = 1; var id = solid.GetEntityId(); bake = Task.Run(() => Physics.BakeMesh(id, false)); foreach (var q in raw.m) { q.v = null; q.i = null; q.p = null; } Lean.Lap("room, what holds the eye");
            Shader.SetGlobalMatrix(DM, hang.Plane); half = hang.Half; Shader.SetGlobalVector("_SpireDoorB", hang.Before); Shader.SetGlobalVector("_SpireRoomFire", World(D.hearth[0], D.hearth[2], .5f + D.hearth[1])); folk = new Folk(Arcade.Has(d.i) || Dwellers.Has(d.i) ? d.i : d.f, d.shop, (x, z) => World(x, z), room.transform.eulerAngles.y * Mathf.Deg2Rad) { Floor = d.at.y }; Lean.Lap("room, list of people"); if (D.k == "home") { Home.Load(); Nest.Begin(Home.Mine(now), D, room.transform); Lean.Lap("room, furniture"); } Shader.SetGlobalFloat("_SpireRoomLive", D.k == "home" ? 1 : 0); spots(); Lean.Lap("room, spots");
        }
        // KIT-SHADE 2: a test, off unless switched on in the dev menu (DevMenu.cs). Every small thing of a room is drawn into the shadows once more; with this only what holds the eye throws them: walls, floors, steps.
        // Rooms without such a part stay as they are, and all of them while the rays are on (Rays.cs takes the shadows from "Walls and things")
        public static bool SimpleShade; MeshRenderer whole, shell; public static bool HasShell { get { return I && I.room && I.solid && I.solid != I.mesh; } }
        void Shade()
        {
            if (!whole) return; bool on = SimpleShade && HasShell && !Rays.On; if (on == (whole.shadowCastingMode == ShadowCastingMode.Off)) return;
            if (on && !shell) { var g = new GameObject("Throws the shadow"); g.transform.SetParent(room.transform, false); g.AddComponent<MeshFilter>().sharedMesh = solid; shell = g.AddComponent<MeshRenderer>(); shell.sharedMaterial = whole.sharedMaterial; shell.shadowCastingMode = ShadowCastingMode.ShadowsOnly; shell.receiveShadows = false; }
            if (shell) shell.enabled = on; whole.shadowCastingMode = on ? ShadowCastingMode.Off : ShadowCastingMode.TwoSided;
        }
        DoorLeaf hang; Mesh solid; Folk folk; float ember; Vector2 half; Door Dr { get { return doors.Find(q => q.i == now); } }
        void Drop() { Outlook.Shut(this); Nest.End(); if (folk != null) folk.Drop(); folk = null; if (room) Destroy(room); if (leaves != null) foreach (var l in leaves) if (l) { Destroy(l.GetComponent<MeshFilter>().sharedMesh); Destroy(l.gameObject); } if (hang != null) hang.Drop(); hang = null; if (mesh) { if (bake != null) try { bake.Wait(); } catch (Exception) { } Destroy(mesh); } if (solid && solid != mesh) Destroy(solid); solid = null; room = null; eyeIn = closing = stood = false; roof = 0; leaves = null; mesh = null; bake = null; wall = null; raw = null; reading = null; now = -1; open = want = 0; inward = false; Shader.SetGlobalVector(DS, Vector4.zero); Spots.Clear(); }
        public static void Leave() { if (!I) return; I.way.Clear(); I.state = 0; I.Street(true); I.Drop(); }

        // ---- the ground plan: x and z as the plan of the house has them ----
        Vector3 World(float x, float z, float y = 0) { return room.transform.TransformPoint(new Vector3(-x, y, z)); }
        Vector2 Plan(Vector3 w) { var q = room.transform.InverseTransformPoint(w); return new Vector2(-q.x, q.z); }
        static Vector2 Near(float[] Z, float x, float z) { var b = new Vector2(x, z); float bd = 1e9f; for (int i = 0; i + 4 < Z.Length; i += 5) { float m = Z[i + 4] < 0 ? .32f : Z[i + 4], a = Z[i] + m, A = Z[i + 1] - m, c = Z[i + 2] + m, C = Z[i + 3] - m; var q = new Vector2(a > A ? (a + A) / 2 : Mathf.Clamp(x, a, A), c > C ? (c + C) / 2 : Mathf.Clamp(z, c, C)); float d = (q - new Vector2(x, z)).sqrMagnitude; if (d < 1e-9f) return q; if (d < bd) { bd = d; b = q; } } return b; }
        /// out of one box
        static readonly float[] box = new float[5]; public static Vector2 Box(Vector2 q, float x, float z, float a, float w, float d) { box[0] = x; box[1] = z; box[2] = a; box[3] = w; box[4] = d; return Push(box, q); }
        static Vector2 Push(float[] B, Vector2 q, float R = .25f)
        {
            for (int i = 0; i + 4 < B.Length; i += 5) { float c = Mathf.Cos(B[i + 2]), s = Mathf.Sin(B[i + 2]), dx = q.x - B[i], dz = q.y - B[i + 1], u = dx * c - dz * s, v = dx * s + dz * c, W = B[i + 3] / 2, D = B[i + 4] / 2, cu = Mathf.Clamp(u, -W, W), cv = Mathf.Clamp(v, -D, D), U = u, V = v; if (cu == u && cv == v) { if (W - Mathf.Abs(u) < D - Mathf.Abs(v)) U = (u < 0 ? -1 : 1) * (W + R); else V = (v < 0 ? -1 : 1) * (D + R); } else { float e = u - cu, f = v - cv, l = Mathf.Sqrt(e * e + f * f); if (l >= R) continue; U = cu + e / l * R; V = cv + f / l * R; } q = new Vector2(B[i] + U * c + V * s, B[i + 1] - U * s + V * c); }
            return q;
        }
        /// can somebody of the room walk straight from here to there? Asked by the guests (Folk)
        public static bool Clear(Vector3 a, Vector3 b)
        {
            if (!I || !I.room || I.raw == null) return false; var D = I.raw.d; int n = Mathf.CeilToInt((b - a).magnitude / .18f); for (int i = 0; i <= n; i++) { var p = I.Plan(Vector3.Lerp(a, b, i / (float)Mathf.Max(1, n))); float R = i == n ? .34f : i < 3 ? .02f : .24f; var q = Near(D.z0, p.x, p.y); q = Push(D.B, q, R); q = Push(D.sb, q, R); if ((q - p).magnitude > .03f) return false; } return true;
        }
        /// where one can stand. Says true if the room has a say
        public static bool Keep(ref Vector3 p) { if (!I) return false; return I.Hold(ref p); }
        /// JERRY: the same for somebody who is not the hero: he has a floor of his own, lv and cm are his
        public static bool KeepFor(ref Vector3 p, ref float lv, ref Vector2 cm) { if (!I) return false; float l = I.level; var c = I.came; I.level = lv; I.came = cm; try { return I.Hold(ref p); } finally { lv = I.level; cm = I.came; I.level = l; I.came = c; } } // JERRY
        bool Hold(ref Vector3 p)
        {
            if (way.Count > 0 && room) { float s = Vector3.Dot(p - Dr.at, Dr.out_); p.y = InCity(Dr.i) ? Mathf.Lerp(Dr.at.y, 0, Mathf.Clamp01((s - .1f) / .5f)) : s < 1.1f ? Dr.at.y : Mathf.Lerp(Mathf.Max(Dr.at.y - .08f, Ground(Dr)), Ground(Dr), Mathf.Clamp01((s - 2.0f) / .5f)); return true; } if (state == 0 || !room) return false;
            var D = raw.d; var q = Plan(p); if (D.High) return Climb(ref p, q); float[] st = D.st; float u = (q.x - st[0]) * st[2] + (q.y - st[1]) * st[3], v = -(q.x - st[0]) * st[3] + (q.y - st[1]) * st[2], L = st[4], w = st[5]; bool on = Mathf.Abs(v) < w / 2;
            if (level == 0 && u > -.34f && u < 1 && on) level = .5f; else if (level == 1 && u < L + .06f && u > L - 1 && on) level = .5f;
            if (level == .5f) { v = Mathf.Clamp(v, -w / 2 + .3f, w / 2 - .3f); if (u < -.38f) level = 0; else if (u > L + .1f) level = 1; else { q = new Vector2(st[0] + st[2] * u - st[3] * v, st[1] + st[3] * u + st[2] * v); p = World(q.x, q.y, D.U * Mathf.Clamp01(u / L)); return true; } }
            for (int n = 0; n < 4; n++) { var a = Near(level == 1 ? D.z1 : D.z0, q.x, q.y); var b = Push(level == 1 ? D.B1 : D.B, a); if (level == 0) b = Push(D.sb, b); if (Nest.Here) b = Nest.Push(b, level == 1); q = b; if (b == a) break; } p = World(q.x, q.y, level == 1 ? D.U : 0); if (level == 0 && folk != null && Folk.Sitting == null) p = folk.Push(p); return true;
        }

        // a house with any number of floors. level: 0, 1, 2 ... on a floor, and a half more on the flight that leads up from it
        int Storey { get { return Mathf.Clamp(Mathf.FloorToInt(level + .01f), 0, raw.d.lv.Length - 1); } }
        /// the floor one stands on, for furnishing it
        public static int Floor { get { return I && I.raw != null && I.raw.d.High ? I.raw.d.FloorOf(I.Storey) : 0; } }
        static bool Flight(RoomD D, int k, Vector2 q, out float u, out float v) { u = v = 0; if (k < 0 || k >= D.lv.Length - 1) return false; var s = D.lv[k].s; if (s == null || s.Length < 7) return false; float x = q.x - s[0], z = q.y - s[1]; u = x * s[2] + z * s[3]; v = -x * s[3] + z * s[2]; return true; }
        bool Climb(ref Vector3 p, Vector2 q)
        {
            // a flight takes hold only of somebody who walks towards it, not of one who passes its foot on the way to another
            Vector2 go = q - came; float far = Mathf.Sqrt(go.sqrMagnitude); var D = raw.d; int k = Storey; bool on = level - k > .25f; float u, v;
            if (!on)
            {
                // up from here, or down to the floor below
                if (Flight(D, k, q, out u, out v)) { var s = D.lv[k].s; float w = s[5] / 2; if (u < 1 && go.x * s[2] + go.y * s[3] > far * (s[6] == 0 ? .7f : u < .25f ? .2f : -.5f) && (s[6] == 0 ? u > -.34f && Mathf.Abs(v) < w - .12f : u > -.1f && v * s[6] < w - .22f && v * s[6] > -w)) { on = true; level = k + .5f; } }
                if (!on && Flight(D, k - 1, q, out u, out v)) { var s = D.lv[k - 1].s; if (u < s[4] + .12f && u > s[4] - 1 && Mathf.Abs(v) < s[5] / 2) { on = true; k--; level = k + .5f; } }
            }
            if (on && Flight(D, k, q, out u, out v))
            {
                var s = D.lv[k].s; float w = s[5] / 2, L = s[4], side = s[6]; if (side == 0 ? u < -.38f : u < .62f && v * side > w - .06f) { level = k; } else if (u > L + .2f) level = ++k;
                else
                {
                    // where the flight begins its side to the room is open; higher up there is the rail
                    float a = side == 0 ? w - .3f : Mathf.Lerp(w, w - .3f, Mathf.InverseLerp(.42f, .78f, u)), b = w - .3f; float v1 = side < 0 ? Mathf.Clamp(v, -a, b) : Mathf.Clamp(v, -b, a); v = Mathf.MoveTowards(v, v1, Time.deltaTime * (5 + 20 * Mathf.Abs(v - v1))); if (side != 0 && u < .18f) u = Mathf.MoveTowards(u, .18f, Time.deltaTime * (5 + 8 * (.18f - u)));
                    q = new Vector2(s[0] + s[2] * u - s[3] * v, s[1] + s[3] * u + s[2] * v); return Put(ref p, q, Mathf.Min(D.lv[k + 1].y, Mathf.Lerp(D.lv[k].y, D.lv[k + 1].y, Mathf.Clamp01(u / L)) + (s.Length > 7 ? s[7] * .5f * Mathf.Clamp01(u / .15f) : 0)));
                }
            }
            var F = D.lv[k]; for (int n = 0; n < 5; n++) { var a = Near(F.z, q.x, q.y); var b = Push(F.B, a); if (Nest.Here) b = Nest.PushOn(b, k); q = b; if (b == a) break; }
            Put(ref p, q, F.y); if (k == 0 && folk != null && Folk.Sitting == null) p = folk.Push(p); return true;
        }
        // onto a step in a short moment, not at once
        Vector2 came; bool Put(ref Vector3 p, Vector2 q, float y) { came = q; float was = p.y; p = World(q.x, q.y, y); if (Mathf.Abs(was - p.y) < 1.1f) p.y = Mathf.MoveTowards(was, p.y, Time.deltaTime * (3.4f + 12 * Mathf.Abs(was - p.y))); return true; }

        // ---- in and out ----
        void Enter(Door d) { if (way.Count > 0 || state > 0) return; if (Visits.Ask(d.i, () => Enter(d))) return; /* NET-VISIT: somebody lets the hero into his house: visit, or one's own? */ Steed.Off(); if (now != d.i) Read(d); goingIn = true; DoorSeen.Went(d.i, true); /* NET-DOOR 3 */ autoT = 0; way.Clear(); way.Add(d.at + d.out_ * 1.35f); way.Add(d.at + d.out_ * .05f); way.Add(d.at - d.out_ * 2.3f); want = 1; if (open < .03f) inward = true; closing = false; eye = Cam.C.transform.position; look = Cam.Look; Fight.Lock = null; }
        void Out() { if (way.Count > 0) return; var d = Dr; goingIn = false; DoorSeen.Went(d.i, false); /* NET-DOOR 4 */ autoT = 0; way.Add(d.at - d.out_ * 1.15f); way.Add(d.at - d.out_ * .05f); if (Arcade.Bend(d.i)) way.Add(d.at + d.out_ * 1.35f); way.Add(Arcade.Before(d.i, d.at, d.out_, 2.3f)); want = 1; /* who turns back at once finds it still open */ if (open < .03f) inward = false; closing = false; eye = Cam.C.transform.position; look = Cam.Look; Street(true); }
        /// the way the hero is led while a door is passed
        public static Vector3? Lead(Vector3 p) { if (Inn.Auto) return Inn.Lead(p); if (!Auto) return null; var W = I.way; var d = W[0] - p; d.y = 0; bool wait = I.goingIn && W.Count > 1 && Vector3.Dot(p - I.Dr.at, I.Dr.out_) < 1.5f && (I.room == null || I.open < .55f); if (!I.goingIn && W.Count == (Arcade.Bend(I.now) ? 3 : 2) && I.open < .5f && Vector3.Dot(p - I.Dr.at, I.Dr.out_) < -.7f) wait = true; if (wait) return d.normalized * .04f; return d.magnitude < .02f ? Vector3.zero : d.normalized * .40f; }
        // the fire on the hearth: tongues that rise and thin out, and a spark now and then
        void Flame()
        {
            var D = raw.d; /* hearth[1]: how high the fire lies, in a forge or an oven */ float a = D.hearth[4], w = Mathf.Min(D.hearth[3], 1.2f) * .5f, u = UnityEngine.Random.Range(-w, w) * .62f, s = 1 - Mathf.Abs(u) / w * .6f, z0 = -.12f + UnityEngine.Random.Range(-.08f, .08f); var p = World(D.hearth[0] + Mathf.Cos(a) * u + Mathf.Sin(a) * z0, D.hearth[2] - Mathf.Sin(a) * u + Mathf.Cos(a) * z0, .14f + D.hearth[1]); float h = UnityEngine.Random.Range(.35f, .6f) * s, lean = UnityEngine.Random.Range(-.08f, .08f), sz = .13f * s;
            var hot = new Color(1, .78f, .34f); var red = new Color(1, .40f, .12f); Fx.Add(.42f, k => { var q = p + new Vector3(lean * k, h * k, 0); Fx.Dot(q, sz * (1.15f - k), Color.Lerp(hot, red, k), .85f * Mathf.Sin(Mathf.Min(1, k * 1.25f + .1f) * Mathf.PI) + .05f); }); if (UnityEngine.Random.value < .06f) Fx.Burst(p + Vector3.up * .2f, 1, hot, .8f, -.6f, .9f, .025f);
        }
        void Street(bool on)
        {
            if (streetOff == !on) return; streetOff = !on; if (street == null) { var L = new List<Renderer>(); foreach (Transform c in transform.parent) if (c != transform && c.name == "City") L.AddRange(c.GetComponentsInChildren<Renderer>(true)); street = L.ToArray(); } foreach (var r in street) if (r) r.forceRenderingOff = !on; Isle.Off = on ? 0 : 7;
        }
        void spots()
        {
            Spots.Clear(); var D = raw.d; var s = Dr.shop; if (D.k == "home") { Homely(); return; } if (D.games != null) for (int i = 0; i + 4 < D.games.Length; i += 5) { int g = (int)D.games[i]; float ga = D.games[i + 3], gd = D.games[i + 4] / 2 + .6f; Spots.Add(new Spot { p = World(D.games[i + 1] + Mathf.Sin(ga) * gd, D.games[i + 2] + Mathf.Cos(ga) * gd), r = g == 2 ? .75f : 1.5f, quiet = g == 2, say = GameSay[g], go = () => Menus.Table(g) }); } float a = D.counter[2], cx = D.counter[0], cz = D.counter[1], dd = D.counter[4] / 2 + .55f; if (s != null) Spots.Add(new Spot { p = World(cx + Mathf.Sin(a) * dd, cz + Mathf.Cos(a) * dd), r = 1.5f, say = s.keeper == "" ? "Trade" : "Talk to " + s.keeper, go = () => Menus.At(s) });
            if (folk != null) foreach (var f in folk.Free) { var seat = f; Spots.Add(new Spot { p = seat.p, r = .75f, quiet = true, say = "Sit down", go = () => { Folk.Sitting = seat; } }); }
            if (Dwellers.Has(Dr.i)) Dwellers.Talk(Dr.i, Spots, (x, z) => World(x, z)); else Works.Talk(Dr.f, Spots, (x, z) => World(x, z)); Arcade.Talk(Dr.i, Spots, (x, z) => World(x, z)); Spots.Add(new Spot { p = World(D.door[0], D.door[1] + .6f), r = 1.0f, quiet = true, say = "Go out", go = Out });
        }
        public static readonly string[] GameSay = { "Play blackjack", "Play the ember wheel", "Try the wishing cabinet", "Spin the wheel of the day", "Talk to the cashier" };
        /// the house one stands in: 0 none, 1 for sale, 2 one's own, 3 a hall for guilds
        public static int House { get { if (Visits.On /* NET-VISIT: a visitor's house is not his: nothing to decorate, buy or sell */ || !On || Auto || I.raw == null || I.raw.d == null || I.raw.d.k != "home" || !I.room) return 0; var l = Home.LotOf(I.now); return l == null ? 0 : Home.Mine(I.now) != null ? 2 : l.guild ? 3 : 1; } } public static Home.Lot HouseLot { get { return Home.LotOf(I.now); } }
        /// buy the house one stands in
        public void Deal() { int r = now; var l = Home.LotOf(r); if (l == null || Home.Mine(r) != null) return; if (l.guild) { Menus.Say("Only a guild can take this hall"); return; } Menus.Question(l.n, l.t + " It costs " + Home.N(l.price) + " marks, and " + Home.N(HomeFee.Fee(l)) + " a month from the second month on.", () => { var e = Home.Buy(r); if (e != "") { Menus.Say(e); return; } Menus.Say(l.n + " is yours"); Sfx.Play("levelup", .7f); Nest.Begin(Home.Mine(r), raw.d, room.transform); spots(); }); }
        // a house of one's own, or one that is for sale
        void Homely()
        {
            var D = raw.d; int r = now; var h = Home.Mine(r); var l = Home.LotOf(r); var mid = World(D.door[0], D.door[1] + 2.0f); Nest.Spots(Spots);
            if (D.sit != null) for (int i = 0; i + 4 < D.sit.Length; i += 5) { var seat = new Folk.Seat { p = World(D.sit[i], D.sit[i + 1], D.sit[i + 2]), a = room.transform.eulerAngles.y * Mathf.Deg2Rad - D.sit[i + 3], h = D.sit[i + 4] }; Spots.Add(new Spot { p = seat.p, r = .95f, quiet = true, say = "Sit down", go = () => { Folk.Sitting = seat; } }); }
            // bought in the house itself, right behind its door, and decorated with the button on the screen (MenusHouse.cs): no circles on the floor
            if (Visits.On) { /* NET-VISIT: a visitor neither buys nor sells here */ } else if (h == null) Spots.Add(new Spot { p = mid, r = 1.3f, quiet = true, say = l.guild ? "A hall for a guild" : "Buy " + l.n + " for " + Home.N(l.price) + " marks", go = Deal });
            else Spots.Add(new Spot { p = World(D.R[0] + 1.2f, D.R[2] + 1.6f), r = 1.0f, quiet = true, say = "Sell this house for " + Home.N(Home.Back(r)), go = () => Menus.Question("Sell " + l.n + "?", "You get " + Home.N(Home.Back(r)) + " marks, half of what was paid for it. Your furniture goes into the store.", () => { Home.Sell(r); Nest.Begin(null, raw.d, room.transform); spots(); }) });
            Spots.Add(new Spot { p = World(D.door[0], D.door[1] + .6f), r = 1.0f, quiet = true, say = "Go out", go = Out });
        }
        public void Fresh() { Nest.Begin(Home.Mine(now), raw.d, room.transform); spots(); } public void Mid() { Game.I.hero.pos = World((raw.d.IR[0] + raw.d.IR[1]) / 2 + 2, raw.d.IR[2] + 1.4f); Cam.Yaw = room.transform.eulerAngles.y * Mathf.Deg2Rad + .35f; Cam.Pitch = .15f; }
        public void Again() { if (room && raw != null) spots(); }
        /// which spots count now
        public static List<Spot> Here(List<Spot> street) { return Auto || Nest.On || Folk.Sitting != null ? none : On ? I.Level(Spots) : street; }
        // in a house of several floors only what lies on the floor one stands on
        static readonly List<Spot> same = new List<Spot>(); List<Spot> Level(List<Spot> L) { if (raw == null || raw.d == null || !raw.d.High || !room || Game.I.hero == null) return L; same.Clear(); float y = Game.I.hero.pos.y - World(0, 0).y; foreach (var s in L) { float h = s.p.y - World(0, 0).y; if (h > y - 1.3f && h < y + 1.3f) same.Add(s); } return same; } static readonly List<Spot> none = new List<Spot>();

        void Update()
        {
            using var mark_ = Mark_.Rooms.Auto(); /* Otto 5/03: a mark for the profiler, nothing else */
            var H = Game.I ? Game.I.hero : null; if (H == null || doors == null) return; if (Game.Now != Mode.City) { if (now >= 0 || state > 0) Leave(); return; }
            // whoever walks up to a door has its room read; whoever walks away has it thrown out
            if (state == 0 && way.Count == 0 && open < .01f) { Door b = null; float bd = 7; foreach (var d in doors) { float q = (H.pos - d.at).magnitude; if (q < bd) { bd = q; b = d; } } int nd = DoorSeen.Wanted(H.pos, now); /* NET-DOOR 1: the door another player is using nearby gets the leaves */ if (nd >= 0) { if (nd != now) { var q = doors.Find(x => x.i == nd); if (q != null) Read(q); } } else if (b != null && b.i != now && bd < 5) Read(b); else if (now >= 0 && (H.pos - Dr.at).magnitude > 14) Drop(); }
            if (reading != null && reading.IsCompleted) { if (reading.IsFaulted) { Debug.LogException(reading.Exception); reading = null; now = -1; way.Clear(); } else { raw = reading.Result; reading = null; Stand(); } }
            if (bake != null && bake.IsCompleted && mesh && !wall) { wall = room.AddComponent<MeshCollider>(); wall.sharedMesh = solid; var c = room.AddComponent<BoxCollider>(); var D = raw.d; c.center = new Vector3(-D.door[0], 1.3f, D.door[1] - .2f - hang.Back - .1f); c.size = new Vector3(Mathf.Max(1.8f, half.x * 2 + .3f), Mathf.Max(2.7f, half.y * 2 - 2.3f), .2f); }
            if (way.Count > 0)
            {
                autoT += Time.deltaTime; var d = way[0] - H.pos; d.y = 0; if (d.magnitude < .16f || autoT > 9) { if (autoT > 9) { H.pos = way[way.Count - 1]; way.Clear(); } else way.RemoveAt(0); }
                float s = Vector3.Dot(H.pos - Dr.at, Dr.out_); if (goingIn && state == 0 && s < 0) { state = 1; level = 0; } else if (!goingIn && state == 1 && s > 0) state = 0;
                if (way.Count == 0) { closing = true; shut = Time.time + .4f; if (goingIn) Hud.Note(raw.d.n, 1.8f); if (!FirstEye.On) { Cam.Yaw = Mathf.Atan2(look.x, look.z); Cam.Pitch = -Mathf.Asin(Mathf.Clamp(look.y, -.5f, .5f)); } Handover(); }
            }
            if (folk != null && room) { bool show = way.Count > 0 || state > 0 || open > .01f; folk.Tick(H, Mathf.Min(Time.deltaTime, .05f), show); if (show) { ember -= Time.deltaTime; if (ember <= 0 && raw.d.hearth[3] > 0) { /* a store without a hearth has no fire */ ember = .045f; Flame(); } } }
            if (Nest.On) { if (Menus.win != Win.Nest) Nest.Stop(); else Nest.Work(Mathf.Min(Time.unscaledDeltaTime, .05f)); } else if (state > 0) Nest.Tick(Time.deltaTime);
            if (Folk.Sitting != null && !Inn.In && (state == 0 || H.pos.y > 3 && !(raw != null && raw.d.High))) Folk.Sitting = null;
            // whoever goes in sees the door swing open before him, into the room (Owen, 29 December); on the way out it opens into the street. It falls shut behind him as soon as neither he nor the eye stands where the leaf passes.
            // Is it in the way of the eye, it waits as long as one sees it, but no more than four seconds; out of sight it changes to the other side and shuts from there
            if (way.Count > 0) closing = false; bool clear = true; if (room && way.Count == 0 && (closing || want == 0 && open > 0))
            {
                clear = hang.Free(H.pos, inward, open) && (!Cam.C || hang.Free(Cam.C.transform.position, inward, open)); if (closing && clear && Time.time > shut) { closing = false; want = 0; }
                else if (closing && Time.time > shut + .6f && Cam.C && (Time.time > shut + 4 || !hang.Seen(Cam.C)) && hang.Free(H.pos, !inward, open) && hang.Free(Cam.C.transform.position, !inward, open)) { inward = !inward; closing = false; want = 0; clear = true; }
            }
            if (room && hang != null) DoorSeen.Sway(now, Dr.at, Dr.out_, half.x > 0 ? half.x : Dr.w / 2, way.Count > 0 || closing, hang, open, ref want, ref inward, ref clear); // NET-DOOR 2: others on their way through hold it open
            float was = open; open = room ? clear || want > 0 ? Mathf.MoveTowards(open, want, Time.deltaTime / (inward ? .8f : .65f)) : open : 0; if (room && open > was && !stood) { stood = true; Sfx.Play("door_o", .45f, 1, Dr.at + Vector3.up); } if (stood && room && want == 0 && open < .06f) { stood = false; Sfx.Play("door_c", .40f, 1, Dr.at + Vector3.up); }
            if (leaves != null && hang != null) for (int i = 0; i < leaves.Length; i++) hang.Turn(leaves[i], i, open, inward);
        }
        void LateUpdate()
        {
            using var mark_ = Mark_.RoomsLate.Auto(); /* Otto 5/03: a mark for the profiler, nothing else */
            if (!Cam.C) return; if (!room) { Shader.SetGlobalVector(DS, Vector4.zero); return; } Shade(); /* KIT-SHADE 3 */ float s = Vector3.Dot(Cam.C.transform.position - Dr.at, Dr.out_) - hang.Z; /* the plane of the door says street or room, but a tower or a bent wing reaches out beyond it: who is in, with nobody passing the door, looks from within, unless the eye stands in the open doorway itself (Broadgable Hall, Owen 31 December) */ if (s > -.5f && state > 0 && way.Count == 0 && (open < .02f || Mathf.Abs(Vector3.Dot(Cam.C.transform.position - Dr.at, Vector3.Cross(Vector3.up, Dr.out_))) > half.x + .4f)) s = -1; bool show = way.Count > 0 || state > 0 || open > .01f; Shader.SetGlobalVector(DS, new Vector4(half.x, half.y, !show ? 0 : s > 0 ? 1 : 2, hang.Round)); room.SetActive(show); if (dusk == null) dusk = new MaterialPropertyBlock(); dusk.SetFloat("_Dusk", Mathf.Clamp01(s / .8f + .5f)); foreach (var l in leaves) { l.gameObject.SetActive(show); if (show) l.GetComponent<Renderer>().SetPropertyBlock(dusk); } eyeIn = (state > 0 || way.Count > 0 || easing < 1) && s < 0; if (state > 0 && way.Count == 0 && open < .02f && s < 0) Street(false); else Street(true); hang.Look(!streetOff, s);
            var H = Game.I.hero; if (H != null) Shader.SetGlobalVector("_SpireRoomHero", new Vector4(H.pos.x, H.pos.y, H.pos.z, roof = Mathf.MoveTowards(roof, state > 0 ? 1 : 0, Time.deltaTime / .5f)));
            if ((state > 0 || way.Count > 0) && raw.d.k == "home") { var D = raw.d; int n = 1; LP[0] = World(D.hearth[0] + Mathf.Sin(D.hearth[4]) * .5f, D.hearth[2] + Mathf.Cos(D.hearth[4]) * .5f, .8f); LP[0].w = 8; LC[0] = new Vector4(.85f, .48f, .22f); n = Nest.Lamps(LP, LC, n); Shader.SetGlobalVectorArray("_SpireLampP", LP); Shader.SetGlobalVectorArray("_SpireLampC", LC); Shader.SetGlobalFloat("_SpireLampN", n); }
            else if (state > 0) { var D = raw.d; int n = 0; for (int i = 0; i + 4 < D.lamps.Length && n < 8; i += 5) { LP[n] = World(D.lamps[i], D.lamps[i + 2], D.lamps[i + 1]); LP[n].w = D.lamps[i + 3] * 1.35f; LC[n++] = D.lamps[i + 4] > 0 ? new Vector4(1.1f, .62f, .30f) : new Vector4(.95f, .74f, .48f); } Shader.SetGlobalVectorArray("_SpireLampP", LP); Shader.SetGlobalVectorArray("_SpireLampC", LC); Shader.SetGlobalFloat("_SpireLampN", n); }
        }
        /// the eye: along the axis of the door while it is passed, inside held by the walls. Says whether it took the camera
        public static bool Eye(Camera C, float dt) { return Inn.Eye(C, dt) || I && I.Look(C, dt); }
        // when the way through a door ends, the camera of the street or of the room takes over from where the eye is, in a soft moment: no cut back into the house and no pull through the doorway (Bebo's test of the doors, 30 December).
        // Called by FirstEye.Eye, which stands at the end of both
        static Vector3 fromEye; static Quaternion fromLook; static float easing = 1; bool stood, eyeIn, closing; float roof, rest; MaterialPropertyBlock dusk;
        void Handover() { if (FirstEye.On || Game.I.hero == null || !Cam.C) return; fromEye = Cam.C.transform.position - Game.I.hero.pos; fromLook = Cam.C.transform.rotation; easing = 0; }
        /// the same for the tavern (InnDoor.cs)
        public static void Hand() { if (I) I.Handover(); }
        public static void Ease(Camera C, float dt)
        {
            if (easing >= 1) return; if (!I || Auto || FirstEye.On || Cam.Watch != null || Game.I.hero == null) { easing = 1; return; } easing = Mathf.Min(1, easing + dt / .6f); float w = Mathf.SmoothStep(0, 1, easing); var e = Vector3.Lerp(Game.I.hero.pos + fromEye, C.transform.position, w);
            C.transform.SetPositionAndRotation(e, Quaternion.Slerp(fromLook, C.transform.rotation, w)); Cam.Eye = e; Cam.Look = C.transform.forward;
        }
        /// the eye, not only the hero, is under a roof: rain, lamps and the like go by this, so that nothing in the street vanishes while one still looks at it
        public static bool EyeIn { get { return I && I.room && I.eyeIn; } } /// the same, with the tavern, which stands in the city itself
        public static bool Roofed { get { return EyeIn || Inn.EyeIn; } }
        bool inward; float shut; bool hidden; bool Look(Camera C, float dt)
        {
            if (Nest.Eye(C, dt)) { if (!hidden) { hidden = true; Game.I.hero.rig.Show(false); } return true; }
            if (hidden && (way.Count > 0 || state == 0)) { hidden = false; Game.I.hero.rig.Show(true); }
            if (!room && way.Count == 0 || way.Count == 0 && state == 0) { camK = 5; return false; } var P = Game.I.hero; Vector3 e, l; var d = Dr;
            if (way.Count > 0)
            {
                // a line through the middle of the doorway, never higher than the lintel
                var f = goingIn ? -d.out_ : d.out_; float s = Vector3.Dot(P.pos - d.at, f); float behind = goingIn ? Mathf.Lerp(3.0f, 2.0f, Mathf.SmoothStep(0, 1, (s + 1.5f) / 3f)) : 3.0f; var axis = d.at + f * (s - behind); var body = P.pos - f * behind; float k = Mathf.Clamp01(autoT * 1.4f); e = Vector3.Lerp(body, axis, k); float top = half.y > 0 ? half.y : d.h, wide = (half.x > 0 ? half.x : d.w / 2) - .25f; e.y = Mathf.Min(P.pos.y + 1.72f, d.at.y + top - .34f); l = (P.pos + Vector3.up * 1.25f + f * 1.5f - e).normalized; float q = 1 - Mathf.Exp(-(3 + autoT * 5) * dt); eye = Vector3.Lerp(eye, e, q); look = Vector3.Slerp(look, l, q); if (autoT > 1.2f && Mathf.Abs(Vector3.Dot(eye - d.at, d.out_)) < 1) { var o = eye - d.at; float side = Vector3.Dot(o, Vector3.Cross(Vector3.up, d.out_)); eye -= Vector3.Cross(Vector3.up, d.out_) * (side - Mathf.Clamp(side, -wide, wide)); eye.y = Mathf.Min(eye.y, d.at.y + top - .3f); }
                C.fieldOfView = Mathf.Lerp(C.fieldOfView, 62, 1 - Mathf.Exp(-4 * dt)); C.transform.position = eye; C.transform.rotation = Quaternion.LookRotation(look); Cam.Eye = eye; Cam.Look = look; if (!FirstEye.On) Cam.Yaw = Mathf.Atan2(look.x, look.z);
                else
                {
                    // out of his own eyes one looks where one likes while one is led; as long as the mouse rests the view turns to the way
                    var m = Hud.Open ? Vector2.zero : In.Look * Cam.Sens * .052f; m.y *= .7f; if (autoT < Time.deltaTime * 1.5f) rest = 1; rest = m.sqrMagnitude > 1e-9f ? 0 : rest + dt; Cam.Yaw += m.x; Cam.Pitch = Mathf.Clamp(Cam.Pitch - (SpireTest.Set.Invert ? -m.y : m.y), FirstEye.Lo(-.5f), FirstEye.Hi(1.0f));
                    if (rest > .8f) { float g = 1 - Mathf.Exp(-3.5f * dt); Cam.Yaw += Mathf.DeltaAngle(Cam.Yaw * Mathf.Rad2Deg, Mathf.Atan2(f.x, f.z) * Mathf.Rad2Deg) * Mathf.Deg2Rad * g; Cam.Pitch = Mathf.Lerp(Cam.Pitch, .05f, g); }
                    FirstEye.Eye(C, dt); look = Cam.Look;
                }
                return true;
            }
            if (!Hud.Open) { var m = In.Look * Cam.Sens * .052f; m.y *= .7f; Cam.Yaw += m.x; Cam.Pitch = Mathf.Clamp(Cam.Pitch - (SpireTest.Set.Invert ? -m.y : m.y), FirstEye.Lo(-.5f), FirstEye.Hi(1.0f)); Cam.Closer(); }
            var from = P.pos + Vector3.up * 1.5f; if (raw.d.High && wall && !FirstEye.On) Help(from, dt); else { turn = lift = turnTo = liftTo = slope = 0; shoulder = 1; } var rot = Quaternion.Euler((Cam.Pitch + lift + slope) * Mathf.Rad2Deg, (Cam.Yaw + turn) * Mathf.Rad2Deg, 0); var back = rot * new Vector3(.32f * shoulder, .1f, -Cam.Indoors); float len = back.magnitude, far = len; RaycastHit hit; if (wall && Physics.SphereCast(from, .17f, back / len, out hit, len)) far = Mathf.Max(raw.d.High ? .12f : .5f, hit.distance - .05f); camK = far < camK ? far : Mathf.Lerp(camK, far, 1 - Mathf.Exp((raw.d.High ? -9 : -4) * dt)); e = from + back / len * camK; l = rot * Vector3.forward;
            bool close = !FirstEye.On && camK < (raw.d.High ? .6f : .95f); if (close != hidden) { hidden = close; P.rig.Show(!close); } eye = Vector3.Lerp(eye, e, 1 - Mathf.Exp(-16 * dt)); look = l; C.fieldOfView = Mathf.Lerp(C.fieldOfView, 64 * SpireTest.Set.Fov / 100, 1 - Mathf.Exp(-4 * dt)); C.transform.position = eye; C.transform.rotation = rot; Cam.Eye = eye; Cam.Look = l; FirstEye.Eye(C, dt); return true;
        }
        // On a flight the eye stands straight behind him and looks along the steps, a little from below when he climbs: at his shoulder the wall stood in its way, and from above the next floor.
        // In a narrow place, on the stairs and under the roof, the eye comes round the side or rises a little, so that one sees one's hero. It asks eight times a second, moves slowly, stays with a choice until another is clearly better,
        // and goes back behind him as soon as there is room again
        float turn, lift, turnTo, liftTo, ask, slope, shoulder = 1; static readonly float[] Rises = { 0, .25f, .5f, .75f }, Turns = { 0, .35f, -.35f, .7f, -.7f, 1.05f, -1.05f };
        float Space(Vector3 from, float yaw, float pitch) { var b = Quaternion.Euler(pitch * Mathf.Rad2Deg, yaw * Mathf.Rad2Deg, 0) * new Vector3(.32f * shoulder, .1f, -3.4f); float len = b.magnitude; RaycastHit hit; return Physics.SphereCast(from, .17f, b / len, out hit, len) ? hit.distance : len; }
        static float Worth(float space, float turn, float lift) { return Mathf.Min(space, 2.0f) - .45f * Mathf.Abs(turn) - .45f * lift; }
        // how much one looks up the flight one stands on: 1 along it, 0 across or down
        float Uphill { get { int k = Storey; if (level - k < .25f || k >= raw.d.lv.Length - 1) return 0; var s = raw.d.lv[k].s; return s == null || s.Length < 4 ? 0 : Mathf.Max(0, Ahead(s[2], s[3])); } }
        float Ahead(float x, float z) { var v = room.transform.TransformDirection(new Vector3(-x, 0, z)); return v.x * Mathf.Sin(Cam.Yaw) + v.z * Mathf.Cos(Cam.Yaw); }
        void Help(Vector3 from, float dt)
        {
            bool stairs = level - Mathf.Floor(level) > .25f; float soft = 1 - Mathf.Exp(-5 * dt); shoulder = Mathf.Lerp(shoulder, stairs ? 0 : 1, soft); slope = Mathf.Lerp(slope, stairs ? -.6f * Uphill : 0, soft);
            if ((ask -= dt) <= 0)
            {
                ask = .2f; bool helped = turnTo != 0 || liftTo != 0; bool flight = stairs; float pitch = Cam.Pitch + slope; if (Space(from, Cam.Yaw, pitch) > (flight ? helped ? .9f : .6f : helped ? 1.5f : 1.0f)) turnTo = liftTo = 0;
                else { float best = Worth(Space(from, Cam.Yaw + turnTo, pitch + liftTo), turnTo, liftTo) + (flight ? .95f : .7f), bt = turnTo, bl = liftTo; foreach (float l in Rises) foreach (float t in Turns) { if (!flight && l > .6f || flight && Mathf.Abs(t) > 1) continue; float w = Worth(Space(from, Cam.Yaw + t, pitch + l), t, l); if (w > best) { best = w; bt = t; bl = l; } } turnTo = bt; liftTo = bl; }
            }
            float k = 1 - Mathf.Exp(-3.5f * dt); turn += Mathf.Clamp((turnTo - turn) * k, -1.3f * dt, 1.3f * dt); lift += Mathf.Clamp((liftTo - lift) * k, -1.0f * dt, 1.0f * dt);
        }
        // ---- for the pictures ----
        /// NET-IN: does this spot lie in the room the hero is in? Never in a house that is somebody's own: those are private for now (InsideSeen.cs)
        public bool Holds(Vector3 p, bool guest = false /* NET-VISIT: he is in this house as furnished by the same owner */) { if (state == 0 || !room || raw == null || raw.d == null || raw.d.R == null || raw.d.R.Length < 4 || raw.d.k == "home" && !guest) return false; var D = raw.d; var q = room.transform.InverseTransformPoint(p); float x = -q.x; return x > D.R[0] - .6f && x < D.R[1] + .6f && q.z > D.R[2] - .6f && q.z < D.R[3] + .6f && q.y > -1.5f && q.y < 16; }
        public bool Peopled { get { return folk == null || folk.Here; } } public string Name { get { return raw != null ? raw.d.n : "?"; } } public bool Ready(int i) { return now == i && room; } public bool DoorAt(int i, out Vector3 at, out Vector3 o) { var d = doors.Find(q => q.i == i); at = o = Vector3.zero; if (d == null) return false; at = d.at; o = d.out_; return true; } public void EnterBy(int i) { Enter(doors.Find(q => q.i == i)); } public void OutNow() { if (state == 0) return; level = 0; var d = Dr; Game.I.hero.pos = d.at - d.out_ * 1.5f; Out(); }
        public bool Stand(int k)
        {
            if (state == 0 || !room) return false; var D = raw.d; var H = Game.I.hero; Vector2 q, l; level = 0; if (D.High) { /* k: 0, 1, 2 ... the first corner of each floor; from 100 on every corner of every floor, four to a floor */ int fl = k >= 100 ? (k - 100) / 4 : k, co = k >= 100 ? (k - 100) % 4 : 0; if (fl >= D.lv.Length) return false; level = fl; k = fl; var r = D.lv[k].R; var c = new Vector2(co % 2 == 0 ? r[0] + .7f : r[1] - .7f, co < 2 ? r[2] + .6f : r[3] - .6f); var e = new Vector2(r[0] + r[1] - c.x, r[2] + r[3] - c.y); var o = World(c.x, c.y, D.lv[k].y); H.pos = o; Hold(ref o); H.pos = o; var t = World(e.x, e.y, D.lv[k].y) - o; Cam.Yaw = H.a = Mathf.Atan2(t.x, t.z); Cam.Pitch = .12f; return true; } if (k == 0) { float a = D.counter[2], e = D.counter[4] / 2 + 1.6f; q = new Vector2(D.counter[0] + Mathf.Sin(a) * e, D.counter[1] + Mathf.Cos(a) * e); l = new Vector2(D.counter[0], D.counter[1]); } else if (k == 1) { q = new Vector2(D.R[0] + 1.2f, D.R[2] + 1.6f); l = new Vector2(D.R[1], D.R[3]); } else { if (D.z1.Length < 5) return false; level = 1; q = new Vector2((D.z1[0] + D.z1[1]) / 2, (D.z1[2] + D.z1[3]) / 2); l = new Vector2((D.R[0] + D.R[1]) / 2, (D.R[2] + D.R[3]) / 2); }
            var p = World(q.x, q.y); Hold(ref p); H.pos = p; q = Plan(p); var w = World(l.x, l.y) - World(q.x, q.y); Cam.Yaw = Mathf.Atan2(w.x, w.z); Cam.Pitch = k == 2 ? .45f : .12f; H.a = Cam.Yaw; return true;
        }
        void OnDestroy() { Shader.SetGlobalVector(DS, Vector4.zero); if (I == this) I = null; }
    }
}
