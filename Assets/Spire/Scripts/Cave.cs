// The hidden caves and the three dungeons of Floor One. A door in the open land leads into a hollow of its own, far out beside the island: walls, vault and floor were found cell by cell, their light is baked.
// Resources/SpireCaves: list.json (the doors), c0..c9.bytes (one place each: head, ground plan, body), bits.bytes (doors, chests, creatures). Lengths in metres from the middle of a place; x runs as in the browser game, World() turns it over.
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
    public static partial class Cave
    {
        [Serializable] public class MouthD { public int i; public string k, n, t, d; public float x, z, a; [NonSerialized] public float r = 2.7f; } [Serializable] class ListD { public MouthD[] l; }
        [Serializable] public class DoorD { public string k; public float x, z, a, w, h; [NonSerialized] public float o; [NonSerialized] public bool on, was; [NonSerialized] public int sd; [NonSerialized] public Transform t; }
        [Serializable] public class ChestD { public int i, big, w, m, ok; public float x, z, a, h; public int[] L; public string[] it; public string no; [NonSerialized] public bool got; [NonSerialized] public Transform t, lid; [NonSerialized] public float o; }
        [Serializable] class PlaceD { public int i, nat, nx, nz; public string k, n; public float x, z, a, ox, oz, gx, gz, gs; public float[] way, up, mote, amb, lamps, ob, st; public DoorD[] doors; public ChestD[] ch; public int[] kn; public float[] kx, hall, fo, boss; public string grid; }
        class Lump { public byte[] v; public int[] i; public int n; public Bounds b; public bool thing; } class Raw { public PlaceD d; public short[] D, Y, H; public Lump[] m; }
        class Use { public float x, z, r; public Func<string> t; public Action f; }

        static MouthD[] mouths; static Raw raw; static Task<Raw> work; static int working = -1; static GameObject room; static readonly List<Mesh> made = new List<Mesh>(); static readonly List<Use> uses = new List<Use>(); static readonly Dictionary<int, List<Den>> homes = new Dictionary<int, List<Den>>(); static List<Den> here; static float dark; static int step; static Action then; static float near = 1, soon;
        /// inside one of them
        public static bool On { get; private set; } public static string Name { get { return On ? raw.d.n : ""; } } public static float Dark { get { return dark; } } public static bool Going { get { return step > 0; } } public static MouthD[] Mouths { get { Load(); return mouths; } } public static string Key { get { return On ? raw.d.k : ""; } }
        /// where one is on the map of the floor: in there, at its door
        public static Vector3 Out { get { return On && raw != null ? new Vector3(S.x, 0, S.z) : P != null ? P.pos : Vector3.zero; } }
        public static void Out_() { if (On) Outside(); }
        /// for the pictures: goes to a place of the plan, does what can be done there, says what it is
        public static void Put(float x, float z, float yaw) { P.pos = World(x, z); P.a = Cam.Yaw = yaw; P.rig.Still(); near = 1; } public static Vector3 Spot(float x, float z, float up = 0) { return World(x, z, up); } public static string Poke(float x, float z) { Put(x, z, Cam.Yaw); Use best = null; float bs = 1e9f; foreach (var u in uses) { float d = new Vector2(u.x - x, u.z - z).magnitude; if (d < u.r && d < bs && u.t() != null) { bs = d; best = u; } } if (best == null) return "nothing"; string s = best.t(); best.f(); return s; } public static string State { get { return string.Join(" ", Array.ConvertAll(S.doors, d => d.k + (d.on ? "+" : "-"))) + " water " + water.ToString("0.00"); } } public static List<Den> Folk { get { return here; } }
        static Hero P { get { return Game.I ? Game.I.hero : null; } } static PlaceD S { get { return raw.d; } }
        // NET-FOES: for the shared enemies and for who is seen in a cave (NetFoes.cs, InsideSeen.cs). Number: which cave, -1 none (100 and more: the great tower, each one's own).
        // NetFolk: its dens, in the order every game has them. Holds: does this spot lie within this cave's ground?
        public static int Number { get { return On && raw != null && raw.d != null ? raw.d.i : -1; } } public static List<Den> NetFolk { get { return On ? here : null; } }
        public static bool Holds(Vector3 p) { if (!On || raw == null || raw.d == null) return false; var D = raw.d; float u = (D.gx - (p.x - D.ox)) / D.gs, v = (p.z - D.oz - D.gz) / D.gs; return u > -2 && u < D.nx + 2 && v > -2 && v < D.nz + 2; }
        static void Load() { if (mouths != null) return; var t = Resources.Load<TextAsset>("SpireCaves/list"); var L = new List<MouthD>(t ? JsonUtility.FromJson<ListD>(t.text).l : new MouthD[0]); L.Add(new MouthD { i = 100 + UnityEngine.Random.Range(0, Mazes), k = "tower", n = "The Great Tower", t = "Enter the great tower", x = 0, z = -698.6f, a = 0, r = 6 }); mouths = L.ToArray(); }

        // ---- reading, beside the game ----
        static void Read(int i) { if (working == i || raw != null && raw.d.i == i) return; var t = Resources.Load<TextAsset>("SpireCaves/" + (i > 99 ? "t" + (i - 100) : "c" + i)); if (!t) return; var b = t.bytes; Resources.UnloadAsset(t); working = i; byte[] kb = null; if (i > 99) Geo.Hall(); if (i > 99 && kit == null) { var q = Resources.Load<TextAsset>("SpireCaves/kit"); kb = q.bytes; Resources.UnloadAsset(q); } work = Task.Run(() => { if (kb != null) Kit(kb); return Unpack(b); }); }
        static Raw Unpack(byte[] z)
        {
            byte[] b; using (var o = new MemoryStream(z.Length * 3)) { using (var g = new GZipStream(new MemoryStream(z), CompressionMode.Decompress)) g.CopyTo(o); b = o.ToArray(); } int at = 0; Func<int> N = () => { int v = BitConverter.ToInt32(b, at); at += 4; return v; }; int hl = N(), parts = N(); var r = new Raw { d = JsonUtility.FromJson<PlaceD>(Encoding.UTF8.GetString(b, at, hl)), m = new Lump[parts] }; at += hl; int c = r.d.nx * r.d.nz; r.D = new short[c]; r.Y = new short[c]; r.H = new short[c]; foreach (var q in new[] { r.D, r.Y, r.H }) { Buffer.BlockCopy(b, at, q, 0, c * 2); at += c * 2; } at = (at + 3) / 4 * 4;
            for (int k = 0; k < parts; k++) { int n = N(), ni = N(); var q = new Lump { n = n, v = new byte[n * 28], i = new int[ni] }; int A = at, No = A + n * 12, C = No + n * 4, L = C + n * 4, G = L + n * 4, X = G + (n + 3) / 4 * 4; for (int i = 0; i < n; i++) { int o = i * 28; Buffer.BlockCopy(b, A + i * 12, q.v, o, 12); Buffer.BlockCopy(b, No + i * 4, q.v, o + 12, 4); Buffer.BlockCopy(b, C + i * 4, q.v, o + 16, 4); Buffer.BlockCopy(b, L + i * 4, q.v, o + 20, 4); q.v[o + 24] = b[G + i]; } Buffer.BlockCopy(b, X, q.i, 0, ni * 4); at = X + ni * 4; r.m[k] = q; }
            if (r.d.kn != null && r.d.kn.Length > 0) Things(r, b, at); return r;
        }
        static readonly VertexAttributeDescriptor[] Row = { new VertexAttributeDescriptor(VertexAttribute.Position, VertexAttributeFormat.Float32, 3), new VertexAttributeDescriptor(VertexAttribute.Normal, VertexAttributeFormat.SNorm8, 4), new VertexAttributeDescriptor(VertexAttribute.Color, VertexAttributeFormat.UNorm8, 4), new VertexAttributeDescriptor(VertexAttribute.TexCoord0, VertexAttributeFormat.UNorm8, 4), new VertexAttributeDescriptor(VertexAttribute.TexCoord1, VertexAttributeFormat.UNorm8, 4) };
        static void Stand()
        {
            var D = S; Shader.SetGlobalFloat("_SpireCaveN", D.k == "oak" ? 2 : D.k == "tower" ? 3 : D.nat); room = new GameObject(D.n); room.transform.position = new Vector3(D.ox, 0, D.oz); foreach (var q in raw.m) { var m = new Mesh { name = D.n, indexFormat = IndexFormat.UInt32 }; m.SetVertexBufferParams(q.n, Row); m.SetVertexBufferData(q.v, 0, 0, q.v.Length, 0, MeshUpdateFlags.DontRecalculateBounds | MeshUpdateFlags.DontValidateIndices); m.SetIndices(q.i, MeshTopology.Triangles, 0, true); m.RecalculateBounds(); made.Add(m); var g = new GameObject("Hollow"); g.transform.SetParent(room.transform, false); g.AddComponent<MeshFilter>().sharedMesh = m; var r = g.AddComponent<MeshRenderer>(); r.sharedMaterial = Mats.Get("SpireRoom"); r.shadowCastingMode = q.thing || D.i > 99 ? ShadowCastingMode.Off : ShadowCastingMode.TwoSided; r.receiveShadows = false; q.v = null; q.i = null; }
            foreach (var G in D.doors) { if (D.i > 99) continue; var m = Stiff.Part("g_" + G.k); if (!m) continue; G.t = Geo.Put(m, room.transform, Vector3.zero).transform; G.t.localScale = new Vector3(G.w / 1.6f, 1, 1); G.t.localRotation = Quaternion.Euler(0, G.a * Mathf.Rad2Deg, 0); }
            foreach (var c in D.ch) { c.t = Geo.Put(Stiff.Part("chb" + c.big), room.transform, Vector3.zero).transform; c.t.position = World(-c.x, c.z, c.h); c.t.localRotation = Quaternion.Euler(0, c.a * Mathf.Rad2Deg, 0); c.t.localScale = Vector3.one * (c.big > 0 ? 1.35f : 1); c.lid = Geo.Put(Stiff.Part("chl" + c.big), c.t, new Vector3(0, .49f, -.34f)).transform; if (D.i > 99) Fill(c); c.o = Got(c) ? 1 : 0; }
        }
        static void Free()
        {
            if (here != null) { foreach (var d in here) { if (d.f != null) { d.f.Remove(); Fight.Foes.Remove(d.f); if (Fight.Lock == d.f) Fight.Lock = null; d.f = null; } Wild.Dens.Remove(d); } here = null; } if (room) UnityEngine.Object.Destroy(room); room = null; foreach (var m in made) UnityEngine.Object.Destroy(m); made.Clear(); uses.Clear(); raw = null; props.Clear(); On = false; Shader.SetGlobalFloat("_SpireCaveN", 0); Isle.Off = 0; Shader.SetGlobalVector(RoomHero, Vector4.zero); working = -1; work = null;
        }
        static readonly int RoomHero = Shader.PropertyToID("_SpireRoomHero");

        // ---- the hollow ----
        /// from the plan of the place (x as in the browser game) into the world
        static Vector3 World(float x, float z, float up = 0) { return new Vector3(S.ox - x, Floor(S.ox - x, S.oz + z) + up, S.oz + z); }
        static float At(short[] F, float X, float Z) { var D = S; float u = Mathf.Clamp((D.gx - (X - D.ox)) / D.gs, 0, D.nx - 1.001f), v = Mathf.Clamp((Z - D.oz - D.gz) / D.gs, 0, D.nz - 1.001f); int i = (int)u, j = (int)v, k = i * D.nz + j; u -= i; v -= j; return ((F[k] * (1 - u) + F[k + D.nz] * u) * (1 - v) + (F[k + 1] * (1 - u) + F[k + D.nz + 1] * u) * v) * .01f; }
        static float Wall(float X, float Z) { return At(raw.D, X, Z); }
        /// how high one stands there
        public static float Floor(float X, float Z) { if (raw == null) return 0; float y = At(raw.Y, X, Z); if (S.k == "bell" && Mathf.Abs(Z - S.oz + 22) < 3.4f) { float x = S.ox - X; if (x > 12 && x < 24 && water > .8f) y = -3 + .02f * Mathf.Sin(Time.time * 1.7f); } return y; }
        static float Vault(float X, float Z) { return At(raw.H, X, Z); }
        static bool Block(int i) { return i != wellOb || water > .55f; } static int wellOb = -1;
        public static bool Keep(ref Vector3 p)
        {
            if (!On || raw == null) return false; float X = p.x, Z = p.z; const float m = .36f; var D = S; for (int n = 0; n < 2; n++)
            {
                for (int k = 0; k < 5; k++) { float d = Wall(X, Z); if (d <= -m) break; if (d > 8) { var w = World(D.way[0] * -1, D.way[1]); X = w.x; Z = w.z; break; } Push(ref X, ref Z, Mathf.Min(d + m, 2.6f) + .004f); }
                for (int i = 0; i + 4 < D.ob.Length; i += 5) { if (!Block(i / 5)) continue; float a = X - D.ox - D.ob[i], b = Z - D.oz - D.ob[i + 1], q = D.ob[i + 2] + m - .06f, l = Mathf.Sqrt(a * a + b * b); if (l < q && l > .001f) { X += a / l * (q - l); Z += b / l * (q - l); } }
                foreach (var G in D.doors) { if (G.o > .6f) continue; float a = X - D.ox - G.x, b = Z - D.oz - G.z, c = Mathf.Cos(G.a), s = Mathf.Sin(G.a), u = a * c - b * s, v = a * s + b * c; if (Mathf.Abs(u) < G.w + .5f && Mathf.Abs(v) < .34f + m) { float t = (v < 0 ? -1 : 1) * (.35f + m) - v; X += s * t; Z += c * t; } }
            }
            { float d = Wall(X, Z); if (d > -m * .6f) Push(ref X, ref Z, Mathf.Min(d + m * .6f, 2.6f)); } p = new Vector3(X, Floor(X, Z), Z); return true;
        }
        static void Push(ref float X, ref float Z, float q) { const float e = .2f; float a = Wall(X + e, Z) - Wall(X - e, Z), b = Wall(X, Z + e) - Wall(X, Z - e), l = Mathf.Sqrt(a * a + b * b); if (l < 1e-5f) return; X -= a / l * q; Z -= b / l * q; }

        // ---- in and out ----
        static void Go(Action a) { if (step > 0) return; step = 1; then = a; Sfx.Play("whoosh", .4f, .7f); Fight.Lock = null; Acts.Stop(); }
        public static void Enter(int i) { var me = P; if (me == null || me.down || On) return; if (Steed.Riding) { Menus.Say("Not on horseback. The horse agrees"); return; } Read(i); Go(() => Arrive(i)); }
        static void Arrive(int i)
        {
            raw = work.Result; work = null; working = -1; On = true; Stand(); Isle.Off = 7; Trick(); var D = S; var me = P; me.pos = World(-D.way[0], D.way[1]); me.a = Cam.Yaw = D.way[2]; Cam.Pitch = .14f; me.velocity = Vector3.zero; me.rig.Still(); near = 1; foreach (var q in Wild.Dens) if (q.f != null) { q.f.Remove(); q.f = null; } Fight.Foes.Clear(); Fight.Orbs.Clear(); Hazard.All.Clear(); if (i > 99) { lastMaze = i; Enter2(); here = Folk2(); } else if (!homes.TryGetValue(i, out here)) homes[i] = here = Live(); foreach (var d in here) { d.f = null; if (!Wild.Dens.Contains(d)) Wild.Dens.Add(d); }
            foreach (var c in D.ch) { var q = c; uses.Add(new Use { x = -(c.x + Mathf.Sin(c.a) * .7f), z = c.z + Mathf.Cos(c.a) * .7f, r = 1.9f, t = () => Got(q) ? null : q.ok > 0 && !Ready() ? q.no : "Open the chest", f = () => { if (q.ok > 0 && !Ready()) { Menus.Say(q.no); Sfx.Play("tick"); } else Open(q); } }); }
            uses.Add(new Use { x = -D.way[0], z = D.way[1] - 1.2f, r = 1.7f, t = () => "Go back outside", f = Leave }); if (D.up.Length > 1) uses.Add(new Use { x = -D.up[0], z = D.up[1], r = 1.9f, t = () => "Climb out by the back way", f = Leave });
            var b = Bag.Me; if (i > 99) { Hud.Note("The great tower", 2.4f); foreach (var q in mouths) if (q.i > 99) q.i = 100 + (i - 100 + UnityEngine.Random.Range(1, Mazes)) % Mazes; } else if ((b.cf >> i & 1) == 0) { b.cf |= 1 << i; Bag.Save(); Fight.Later(1.2f, () => { Hud.Note("Found: " + D.n, 2.8f); Sfx.Play("level", .5f); }); } else Hud.Note(D.n, 2); Quests.Do("cave", D.k);
        }
        public static void Leave() { if (!On) return; if (Shut) { Hud.Note("The gate is shut. No way out until he falls", 2.2f); return; } Go(Outside); }
        static void Outside() { var D = S; var at = new Vector3(D.x + Mathf.Sin(D.a) * 2.3f, 0, D.z + Mathf.Cos(D.a) * 2.3f); Free(); var me = P; if (me == null) return; me.pos = at; Game.I.Keep(ref me.pos); me.a = Cam.Yaw = D.a; me.velocity = Vector3.zero; me.rig.Still(); }
        /// the hero fell in there: he wakes before the door
        public static void Carried() { if (Maze) { var D = S; shutM = false; if (!fallen) D.doors[0].on = true; Put(-D.way[0], D.way[1], D.way[2]); P.hp = 100; Fx.Shock(P.pos, 2.6f, Fx.Teal, .6f); } else if (On) Outside(); } public static void Reset() { if (On) { Outside(); } else if (raw != null) Free(); homes.Clear(); step = 0; dark = 0; }

        // ---- chests ----
        static bool Got(ChestD c) { return c.i > 99 ? c.got : (Bag.Me.cl >> c.i & 1) == 1; }
        static void Open(ChestD c)
        {
            if (Got(c)) return; var b = Bag.Me; if (c.i > 99) c.got = true; else b.cl |= 1 << c.i; Bag.Save(); var at = c.t.position; Sfx.Play("boom", .3f, 1.4f); Fx.Shock(at, 3.5f, c.big > 0 ? Fx.Gold : new Color(.75f, .52f, 1), .8f); Fx.Burst(at + Vector3.up, 40, c.big > 0 ? Fx.Gold : new Color(.75f, .52f, 1), 5, 3, 1.3f, .055f); var L = new List<int>(); if (c.w > 0) L.Add(c.w); L.AddRange(c.L); int n = 0; foreach (int g in L) { int code = g; if (Bag.Full) { if (b.c.Length < Bag.Chest) { b.c = Bag.Add(b.c, code); Bank.Sweep(); Bag.Tell(Gear.Name(Bag.Class, code) + " (in your bank)"); } else Bag.Marks(Gear.Worth(Bag.Class, code)); } else Bag.Give(code, true); if (n++ == 0) Fight.Later(.6f, () => { Hud.Note(Gear.Name(Bag.Class, code), 3); Sfx.Play("level", .6f); }); }
            if (c.m > 0) Bag.Marks(c.m); foreach (var s in c.it) { int m; var k = MD.Key(s, out m); if (MD.Item(k) != null) Bag.Put(k, m, true); } Bag.Save(); Quests.Do("chest", S.k); if (c.w > 0 && !Gear.Fits(Bag.Class, c.w)) Fight.Later(3.6f, () => Menus.Say("Scratched inside the lid: yours is " + Gear.CaveHint(Bag.Class)));
        }

        // ---- every step ----
        public static void Tick(float dt)
        {
            Load(); var me = P; if (me == null) return; if (Game.Now != Mode.City) { if (On) Free(); step = 0; dark = 0; return; }
            if (step == 1) { dark = Mathf.MoveTowards(dark, 1, dt * 3.2f); if (dark >= 1 && (On || work != null && work.IsCompleted)) { if (!On && work.IsFaulted) { Debug.LogException(work.Exception); work = null; working = -1; step = 2; return; } step = 2; then(); soon = .25f; } }
            else if (step == 2) { soon -= dt; if (soon < 0) dark = Mathf.MoveTowards(dark, 0, dt * 2.2f); if (dark <= 0) step = 0; }
            if (!On) { if (Inside.On || Inside.Auto || !Isle.Outside(me.pos)) return; Hatch(); MouthD b = null; float bd = 26; foreach (var m in mouths) { float d = new Vector2(m.x - me.pos.x, m.z - me.pos.z).magnitude - m.r + 2.7f; if (d < bd) { bd = d; b = m; } } if (b == null) { if (work != null && step == 0 && work.IsCompleted) { work = null; working = -1; } return; } if (step == 0) Read(b.i); if (bd < 2.7f && step == 0 && !me.down && !Hud.Open) { int k = b.i; bool shut_ = k > 99 && Crystals.Shut; /* CRYSTAL: the great tower opens when all five crystals are clean */ Wild.Here = new Spot { p = new Vector3(b.x, me.pos.y, b.z), r = 9, say = shut_ ? "The gate is shut. Crystals " + Crystals.Cleaned + " of " + Crystals.Count : b.t, go = () => { if (shut_) { Hud.Note("It opens when all five crystals are clean", 2.6f); Sfx.Play("tick", .5f); } else Enter(k); } }; } return; }
            var D = S; foreach (var G in D.doors) { G.o = Mathf.Clamp01(G.o + (G.on ? dt * .55f : -dt * 1.2f)); if (G.on && !G.was) Sfx.Play("boom", .35f, .7f, World(-G.x, G.z)); G.was = G.on; if (G.t) { G.t.position = World(-G.x, G.z, -G.h * Rig.Smooth(0, 1, G.o)); G.t.gameObject.SetActive(G.o < .99f); } }
            foreach (var c in D.ch) { c.o = Mathf.Lerp(c.o, Got(c) ? 1 : 0, 1 - Mathf.Exp(-5 * dt)); c.lid.localRotation = Quaternion.Euler(-109 * Rig.Smooth(0, 1, c.o), 0, 0); if (c.o < .02f && Near(c.t.position, 24)) Fx.Dot(c.t.position + Vector3.up * .7f, .5f + .06f * Mathf.Sin(Time.time * 2.4f), Fx.Gold, .16f); }
            if (Maze) Play2(dt); else Play(dt); Air(dt); if (me.down || step > 0 || Hud.Open) return; Use best = null; float bs = 1e9f; string say = null; foreach (var u in uses) { float d = new Vector2(D.ox - u.x - me.pos.x, D.oz + u.z - me.pos.z).magnitude; if (d > u.r || d > bs) continue; var t = u.t(); if (t == null) continue; bs = d; best = u; say = t; } if (best != null) Wild.Here = new Spot { p = World(best.x, best.z), r = 4, say = say, go = best.f };
        }
        static bool Near(Vector3 p, float r) { return (p - P.pos).sqrMagnitude < r * r; }
        static readonly int[] pick = new int[8];
        public static int Lamps(Vector4[] LP, Vector4[] LC, int n0)
        {
            if (!On || raw == null || P == null) return n0; if (n0 > 2) n0 = 2; int room8 = 8 - n0; var L = S.lamps; int n = L.Length / 9, c = 0; var p = P.pos; Span<float> ds = stackalloc float[8]; for (int i = 0; i < n; i++) { float x = S.ox + L[i * 9] - p.x, y = L[i * 9 + 1] - p.y - 1, z = S.oz + L[i * 9 + 2] - p.z, d = Mathf.Sqrt(x * x + y * y + z * z) - L[i * 9 + 3] * .5f; int k = c < room8 ? c++ : -1; if (k < 0) { k = room8 - 1; if (d >= ds[k]) continue; } while (k > 0 && ds[k - 1] > d) { ds[k] = ds[k - 1]; pick[k] = pick[k - 1]; k--; } ds[k] = d; pick[k] = i; }
            for (int i = 0; i < c; i++) { int o = pick[i] * 9; LP[n0 + i] = new Vector4(S.ox + L[o], L[o + 1], S.oz + L[o + 2], L[o + 3] * 1.25f); float k = L[o + 4] * .62f; LC[n0 + i] = new Vector4(L[o + 5] * k, L[o + 6] * k, L[o + 7] * k); } Shader.SetGlobalVector(RoomHero, new Vector4(p.x, p.y, p.z, 1)); return n0 + c;
        }
        // flames on the lamps that burn, light from above, and dust that hangs in the air
        static float puff; static void Air(float dt)
        {
            var L = S.lamps; float T = Time.time; for (int i = 0; i * 9 < L.Length; i++)
            {
                int o = i * 9; var q = new Vector3(S.ox + L[o], L[o + 1], S.oz + L[o + 2]); int t = (int)L[o + 8]; if (t == 0 || !Near(q, 42)) continue; if (t == 1) { Fx.Dot(q, 1.25f, new Color(Mathf.Min(1, L[o + 5]), Mathf.Min(1, L[o + 6]), Mathf.Min(1, L[o + 7])), .10f); continue; }
                if (t == 4) { Fx.Strip(q + Vector3.down * 7, q + Vector3.up * 3, 1.5f, .7f, new Color(.85f, .95f, 1), .02f, .09f); continue; } float k = t == 2 ? 1 : t == 3 ? 2.1f : .45f; Fx.Dot(q + Vector3.up * .1f * k, 1.2f * k, new Color(1, .55f, .22f), .15f); for (int j = 0; j < (k < .6f ? 3 : 5); j++) { float v = Mathf.Repeat(T * 1.1f + i * .37f + j / 5f, 1), w = (1 - v) * Mathf.Sin(Mathf.Min(1, v * 5) * Mathf.PI / 2); Fx.Dot(q + new Vector3(Mathf.Sin(T * 6 + j * 2.1f) * .05f * k * (1 + v * 2), (-.12f + .62f * v) * k, 0), .19f * k * w, new Color(1, Mathf.Lerp(.80f, .30f, v), Mathf.Lerp(.36f, .06f, v)), .8f); }
            }
            var c = new Color(S.mote[0], S.mote[1], S.mote[2]); var p = P.pos; for (int i = 0; i < 26; i++) { float e = i * 12.9f, x = Mathf.Repeat(e * 7.3f + T * .18f - p.x, 16) - 8 + p.x, z = Mathf.Repeat(e * 3.7f + T * .12f - p.z, 16) - 8 + p.z; if (Wall(x, z) > -.2f) continue; Fx.Dot(new Vector3(x, Floor(x, z) + .4f + Mathf.Repeat(i * .37f + T * .05f + Mathf.Sin(T * .5f + i) * .2f, 3.4f), z), .016f + .012f * (i % 3), c, .30f + .22f * Mathf.Sin(T + i)); }
            if ((puff -= dt) < 0) { puff = UnityEngine.Random.Range(1.6f, 6f); Sfx.Play("drip", .25f, UnityEngine.Random.Range(.8f, 1.3f)); }
        }

        // ---- the eye stays in the hollow, and under the vault ----
        public static bool Eye(Camera C, float dt)
        {
            if (!On || raw == null) return false; var me = P; if (!Hud.Open) { var m = In.Look * Cam.Sens * .052f; m.y *= .7f; Cam.Yaw += m.x; Cam.Pitch = Mathf.Clamp(Cam.Pitch - (SpireTest.Set.Invert ? -m.y : m.y), FirstEye.Lo(-.5f), FirstEye.Hi(1.1f)); Cam.Closer(); } if (Fight.Lock != null && !Hud.Open) { var d = Fight.Lock.pos - me.pos; Cam.Yaw += Mathf.DeltaAngle(Cam.Yaw * Mathf.Rad2Deg, Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg) * Mathf.Deg2Rad * (1 - Mathf.Exp(-5 * dt)); }
            var from = me.pos + Vector3.up * (1.5f + me.height * .55f); var rot = Quaternion.Euler(Cam.Pitch * Mathf.Rad2Deg, Cam.Yaw * Mathf.Rad2Deg, 0); var back = rot * new Vector3(.32f, .05f, -Mathf.Min(Cam.Dist, 6.4f)); float len = back.magnitude; int N = Mathf.CeilToInt(len / .15f); float k = 1; for (int i = 1; i <= N; i++) { var q = from + back * (i / (float)N); float w = Wall(q.x, q.z), y = Floor(q.x, q.z); if (w > -.24f || q.y > y + Vault(q.x, q.z) - .30f || q.y < y + .25f) { k = (i - 1f) / N; break; } }
            // pillars and arches keep the eye out as well
            { var o = S.ob; float ax = from.x - S.ox, az = from.z - S.oz; for (int i = 0; i + 4 < o.Length; i += 5) { if (o[i + 3] < 2.2f) continue; float dx = o[i] - ax, dz = o[i + 1] - az; if (dx * dx + dz * dz > 70) continue; float R = o[i + 2] + .22f, q = back.x * back.x + back.z * back.z; if (q < .01f) continue; float t = (dx * back.x + dz * back.z) / q, e2 = dx * dx + dz * dz - t * t * q; if (t < 0 || e2 > R * R) continue; float h = t - Mathf.Sqrt((R * R - e2) / q); if (h > .05f && h < k) k = h; } }
            foreach (var G in S.doors) if (G.o < .6f) { float a = from.x - S.ox - G.x, b = from.z - S.oz - G.z, s = Mathf.Sin(G.a), c = Mathf.Cos(G.a), v0 = a * s + b * c, v1 = v0 + back.x * s + back.z * c; if (v0 * v1 < 0 && Mathf.Abs(a * c - b * s) < G.w + 1) k = Mathf.Min(k, Mathf.Max(.12f, Mathf.Abs(v0) / Mathf.Abs(v1 - v0) - .08f)); }
            near = k < near ? Mathf.Lerp(near, k, 1 - Mathf.Exp(-24 * dt)) : Mathf.Lerp(near, k, 1 - Mathf.Exp(-4 * dt)); var e = from + back * Mathf.Max(.02f, near); e.y += .45f * Mathf.Clamp01(1 - near * 2.2f); float g = Floor(e.x, e.z); e.y = Mathf.Max(g + .5f, Mathf.Min(e.y, g + Mathf.Max(1.2f, Vault(e.x, e.z)) - .24f)); float sh = Fight.trauma * Fight.trauma * .22f * SpireTest.Set.Shake / 100; e += new Vector3(Mathf.PerlinNoise(Time.unscaledTime * 25, 0) - .5f, Mathf.PerlinNoise(0, Time.unscaledTime * 25) - .5f, 0) * sh; C.fieldOfView = 62 * SpireTest.Set.Fov / 100; C.transform.SetPositionAndRotation(e, rot); Cam.Eye = e; Cam.Look = rot * Vector3.forward; FirstEye.Eye(C, dt); if (Cam.Watch != null) Cam.Watch(C); return true;
        }
    }
}
