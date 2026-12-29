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
    [Serializable] public class RoomD { public string n, k; public float[] R, door, st, sb, B, B1, z0, z1, counter, lamps, hearth, F, at, leaf, IR, games; public float U, H, RH, zf; }
    public class Inside : MonoBehaviour
    {
        public static Inside I; public static bool On { get { return I && I.state > 0; } } public static bool Auto { get { return I && I.way.Count > 0; } } public static int Place { get { return I ? I.state > 0 ? I.now : -1 : -1; } }
        // ---- the doors: where they are is known at once, the rooms are not ----
        class Door { public int i, f; public string n; public Vector3 at, out_; public float w, h; public ShopD shop; } static List<Door> doors;
        class Part { public Vector3[] p; public byte[] v; public int[] i; public int n; } class Raw { public RoomD d; public Part[] m; }
        int now = -1, state; Task<Raw> reading; Raw raw; GameObject room; Transform[] leaves; Mesh mesh; Task bake; MeshCollider wall; float open, want, level, camK = 5; readonly List<Vector3> way = new List<Vector3>(); bool goingIn; float autoT; Vector3 eye, look; Renderer[] street; bool streetOff; readonly Vector4[] LP = new Vector4[8], LC = new Vector4[8]; static readonly int DM = Shader.PropertyToID("_SpireDoorM"), DS = Shader.PropertyToID("_SpireDoorS");
        public static readonly List<Spot> Spots = new List<Spot>();

        public static void Build(Transform city)
        {
            Shader.SetGlobalVector(DS, Vector4.zero); if (I) Destroy(I.gameObject); var t = Resources.Load<TextAsset>("SpireRooms/doors"); if (!t) return; doors = new List<Door>(); MD.Load(); var town = Array.FindAll(MD.F.shops, s => s.town == 0);
            foreach (var l in t.text.Split('\n')) { var q = l.Trim().Split('|'); if (q.Length < 8) continue; Func<int, float> f = k => float.Parse(q[k], System.Globalization.CultureInfo.InvariantCulture); var d = new Door { i = int.Parse(q[0]), n = q[1], at = new Vector3(f(2), f(3), f(4)), out_ = new Vector3(f(5), 0, f(6)).normalized, w = f(7), h = f(8) }; d.f = q.Length > 9 ? (int)f(9) : d.i; d.shop = d.i < 32 ? Array.Find(town, s => s.n == d.n) : Array.Find(MD.F.shops, s => s.town > 0 && s.town < 3 && s.n == d.n); doors.Add(d); }
            var g = new GameObject("Inside"); g.transform.SetParent(city.parent, false); I = g.AddComponent<Inside>();
        }
        // outside the walls the ground is not level
        float Ground(Door d) { if (d.i < 32 || !Isle.I) return 0; var p = d.at + d.out_ * 1.7f; return Isle.I.Floor(p.x, p.z); }
        /// where the door of a shop is, for the map
        public static bool DoorOf(string shop, out Vector2 at) { at = Vector2.zero; var d = doors != null ? doors.Find(q => q.n == shop) : null; if (d == null) return false; at = new Vector2(d.at.x, d.at.z); return true; }
        /// the nearest door out in the land, if one stands before it
        public static void NearDoor(Vector3 p, ref float best, ref int i, ref string n, ref Vector3 at) { if (doors == null || !I) return; foreach (var d in doors) { if (d.i < 32) continue; var v = p - d.at; if (Mathf.Abs(v.x) > 5 || Mathf.Abs(v.z) > 5) continue; v = p - d.at - d.out_ * 1.2f; v.y = 0; float m = v.magnitude; if (m < best) { best = m; i = d.i; n = d.n; at = d.at + d.out_ * 1.2f; } } }
        static byte[] pack; static byte[] Leaf(int i) { if (pack == null) { var t = Resources.Load<TextAsset>("SpireRooms/leaves"); pack = t ? t.bytes : new byte[4]; } int n = BitConverter.ToInt32(pack, 0); for (int k = 0; k < n; k++) if (BitConverter.ToInt32(pack, 4 + k * 12) == i) { var b = new byte[BitConverter.ToInt32(pack, 12 + k * 12)]; Buffer.BlockCopy(pack, BitConverter.ToInt32(pack, 8 + k * 12), b, 0, b.Length); return b; } return null; }
        /// for every door of the city: the spot before it, in place of the counter that stood in the street
        public static bool Spot(string shop, List<Spot> L) { if (doors == null) return false; var d = doors.Find(q => q.n == shop); if (d == null) return false; L.Add(new Spot { p = new Vector3(d.at.x, 0, d.at.z) + d.out_ * 1.2f, r = 1.7f, say = "Enter " + d.n, go = () => I.Enter(d) }); return true; }
        public static IEnumerable<KeyValuePair<Vector3, Vector3>> Doors { get { if (doors != null) foreach (var d in doors) yield return new KeyValuePair<Vector3, Vector3>(new Vector3(d.at.x, 0, d.at.z), d.out_); } }
        public static Vector3 WayOut(string shop) { var d = doors == null ? null : doors.Find(q => q.n == shop); return d == null ? Vector3.forward : d.out_; }
        public static Vector3? DoorOf(string shop) { var d = doors == null ? null : doors.Find(q => q.n == shop); return d == null ? (Vector3?)null : d.at + d.out_ * 2; }

        // ---- reading, beside the game ----
        void Read(Door d) { Drop(); now = d.i; var t = Resources.Load<TextAsset>("SpireRooms/r" + d.f); if (!t) { now = -1; return; } var b = t.bytes; Resources.UnloadAsset(t); var l = d.i < 32 ? null : Leaf(d.i); reading = Task.Run(() => { var r = Unpack(b); if (l == null) return r; /* one room serves many houses; each has its own leaf */ var q = Unpack(l); var m = new Part[q.m.Length + 1]; m[0] = r.m[0]; for (int k = 0; k < q.m.Length; k++) m[k + 1] = q.m[k]; r.m = m; r.d.leaf = q.d.leaf; r.d.zf = q.d.zf; return r; }); }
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
            var d = doors.Find(q => q.i == now); var D = raw.d; D.n = d.n; room = new GameObject("Room, " + D.n); room.transform.SetParent(transform, false); room.transform.rotation = Quaternion.LookRotation(-d.out_); room.transform.position = d.at - room.transform.rotation * new Vector3(-D.door[0], 0, D.door[1] - .2f);
            mesh = Made(raw.m[0], D.n); var g = new GameObject("Walls and things"); g.transform.SetParent(room.transform, false); g.AddComponent<MeshFilter>().sharedMesh = mesh; var r = g.AddComponent<MeshRenderer>(); r.sharedMaterial = Mats.Get("SpireRoom"); r.shadowCastingMode = ShadowCastingMode.TwoSided; r.receiveShadows = false;
            leaves = new Transform[raw.m.Length - 1]; for (int i = 0; i < leaves.Length; i++) { var l = new GameObject("Leaf"); l.transform.SetParent(transform, false); l.transform.rotation = Quaternion.LookRotation(d.out_); l.transform.position = d.at + l.transform.rotation * new Vector3(D.leaf[i * 2], 0, D.zf); l.AddComponent<MeshFilter>().sharedMesh = Made(raw.m[i + 1], "Leaf"); var lr = l.AddComponent<MeshRenderer>(); lr.sharedMaterial = Mats.Get("SpireRoom"); lr.shadowCastingMode = ShadowCastingMode.Off; leaves[i] = l.transform; }
            var id = mesh.GetEntityId(); bake = Task.Run(() => Physics.BakeMesh(id, false)); foreach (var q in raw.m) { q.v = null; q.i = null; q.p = null; }
            var M = Matrix4x4.TRS(d.at + d.out_ * .10f, Quaternion.LookRotation(d.out_), Vector3.one).inverse; Shader.SetGlobalMatrix(DM, M); half = new Vector2(d.w / 2, d.h); Shader.SetGlobalVector("_SpireRoomFire", World(D.hearth[0], D.hearth[2], .5f)); folk = new Folk(d.f, d.shop, (x, z) => World(x, z), room.transform.eulerAngles.y * Mathf.Deg2Rad) { Floor = d.at.y }; if (D.k == "home") { Home.Load(); Nest.Begin(Home.Mine(now), D, room.transform); } Shader.SetGlobalFloat("_SpireRoomLive", D.k == "home" ? 1 : 0); spots();
        }
        Folk folk; float ember; Vector2 half; Door Dr { get { return doors.Find(q => q.i == now); } }
        void Drop() { Nest.End(); if (folk != null) folk.Drop(); folk = null; if (room) Destroy(room); if (leaves != null) foreach (var l in leaves) if (l) { Destroy(l.GetComponent<MeshFilter>().sharedMesh); Destroy(l.gameObject); } if (mesh) { if (bake != null) try { bake.Wait(); } catch (Exception) { } Destroy(mesh); } room = null; leaves = null; mesh = null; bake = null; wall = null; raw = null; reading = null; now = -1; open = want = 0; Shader.SetGlobalVector(DS, Vector4.zero); Spots.Clear(); }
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
        bool Hold(ref Vector3 p)
        {
            if (way.Count > 0 && room) { float s = Vector3.Dot(p - Dr.at, Dr.out_); p.y = Dr.i < 32 ? Mathf.Lerp(Dr.at.y, 0, Mathf.Clamp01((s - .1f) / .5f)) : s < 1.1f ? Dr.at.y : Mathf.Lerp(Mathf.Max(Dr.at.y - .08f, Ground(Dr)), Ground(Dr), Mathf.Clamp01((s - 2.0f) / .5f)); return true; } if (state == 0 || !room) return false;
            var D = raw.d; var q = Plan(p); float[] st = D.st; float u = (q.x - st[0]) * st[2] + (q.y - st[1]) * st[3], v = -(q.x - st[0]) * st[3] + (q.y - st[1]) * st[2], L = st[4], w = st[5]; bool on = Mathf.Abs(v) < w / 2;
            if (level == 0 && u > -.34f && u < 1 && on) level = .5f; else if (level == 1 && u < L + .06f && u > L - 1 && on) level = .5f;
            if (level == .5f) { v = Mathf.Clamp(v, -w / 2 + .3f, w / 2 - .3f); if (u < -.38f) level = 0; else if (u > L + .1f) level = 1; else { q = new Vector2(st[0] + st[2] * u - st[3] * v, st[1] + st[3] * u + st[2] * v); p = World(q.x, q.y, D.U * Mathf.Clamp01(u / L)); return true; } }
            for (int n = 0; n < 4; n++) { var a = Near(level == 1 ? D.z1 : D.z0, q.x, q.y); var b = Push(level == 1 ? D.B1 : D.B, a); if (level == 0) b = Push(D.sb, b); if (Nest.Here) b = Nest.Push(b, level == 1); q = b; if (b == a) break; } p = World(q.x, q.y, level == 1 ? D.U : 0); if (level == 0 && folk != null && Folk.Sitting == null) p = folk.Push(p); return true;
        }

        // ---- in and out ----
        void Enter(Door d) { if (way.Count > 0 || state > 0) return; Steed.Off(); if (now != d.i) Read(d); goingIn = true; autoT = 0; way.Clear(); way.Add(d.at + d.out_ * 1.35f); way.Add(d.at + d.out_ * .05f); way.Add(d.at - d.out_ * 2.3f); want = 1; eye = Cam.C.transform.position; look = Cam.Look; Sfx.Play("whoosh", .3f); Fight.Lock = null; }
        void Out() { if (way.Count > 0) return; var d = Dr; goingIn = false; autoT = 0; way.Add(d.at - d.out_ * 1.15f); way.Add(d.at - d.out_ * .05f); way.Add(d.at + d.out_ * 2.0f); want = 1; eye = Cam.C.transform.position; look = Cam.Look; Street(true); Sfx.Play("whoosh", .3f); }
        /// the way the hero is led while a door is passed
        public static Vector3? Lead(Vector3 p) { if (!Auto) return null; var W = I.way; var d = W[0] - p; d.y = 0; bool wait = I.goingIn && W.Count > 1 && Vector3.Dot(p - I.Dr.at, I.Dr.out_) < 1.5f && (I.room == null || I.open < .55f); if (wait) return d.normalized * .04f; return d.magnitude < .02f ? Vector3.zero : d.normalized * .40f; }
        // the fire on the hearth: tongues that rise and thin out, and a spark now and then
        void Flame()
        {
            var D = raw.d; float a = D.hearth[4], w = Mathf.Min(D.hearth[3], 1.2f) * .5f, u = UnityEngine.Random.Range(-w, w) * .62f, s = 1 - Mathf.Abs(u) / w * .6f, z0 = -.12f + UnityEngine.Random.Range(-.08f, .08f); var p = World(D.hearth[0] + Mathf.Cos(a) * u + Mathf.Sin(a) * z0, D.hearth[2] - Mathf.Sin(a) * u + Mathf.Cos(a) * z0, .14f); float h = UnityEngine.Random.Range(.35f, .6f) * s, lean = UnityEngine.Random.Range(-.08f, .08f), sz = .13f * s;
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
            Spots.Add(new Spot { p = World(D.door[0], D.door[1] + .6f), r = 1.0f, say = "Go out", go = Out });
        }
        public static readonly string[] GameSay = { "Play blackjack", "Play the ember wheel", "Try the wishing cabinet", "Spin the wheel of the day", "Talk to the cashier" };
        // a house of one's own, or one that is for sale
        void Homely()
        {
            var D = raw.d; int r = now; var h = Home.Mine(r); var l = Home.LotOf(r); var mid = World(D.door[0], D.door[1] + 2.0f); Nest.Spots(Spots);
            if (h == null && l.guild) Spots.Add(new Spot { p = World((D.IR[0] + D.IR[1]) / 2, (D.IR[2] + D.IR[3]) / 2), r = 1.6f, say = "A hall for a guild", go = () => Menus.Say("Only a guild can take this hall") }); else if (h == null) Spots.Add(new Spot { p = World((D.IR[0] + D.IR[1]) / 2, (D.IR[2] + D.IR[3]) / 2), r = 1.6f, say = "Buy " + l.n + " for " + l.price + " marks", go = () => Menus.Question(l.n, l.t + " It costs " + l.price + " marks.", () => { var e = Home.Buy(r); if (e != "") { Menus.Say(e); return; } Menus.Say(l.n + " is yours"); Sfx.Play("levelup", .7f); Nest.Begin(Home.Mine(r), raw.d, room.transform); spots(); }) });
            else { Spots.Add(new Spot { p = World((D.IR[0] + D.IR[1]) / 2, D.IR[2] + 1.2f), r = 1.2f, say = "Decorate", go = () => Nest.Start() }); Spots.Add(new Spot { p = World(D.R[0] + 1.2f, D.R[2] + 1.6f), r = 1.0f, quiet = true, say = "Sell this house for " + l.price / 2, go = () => Menus.Question("Sell " + l.n + "?", "You get " + l.price / 2 + " marks. Your furniture goes into the store.", () => { Home.Sell(r); Nest.Begin(null, raw.d, room.transform); spots(); }) }); }
            Spots.Add(new Spot { p = World(D.door[0], D.door[1] + .6f), r = 1.0f, say = "Go out", go = Out });
        }
        public void Fresh() { Nest.Begin(Home.Mine(now), raw.d, room.transform); spots(); } public void Mid() { Game.I.hero.pos = World((raw.d.IR[0] + raw.d.IR[1]) / 2 + 2, raw.d.IR[2] + 1.4f); Cam.Yaw = room.transform.eulerAngles.y * Mathf.Deg2Rad + .35f; Cam.Pitch = .15f; }
        public void Again() { if (room && raw != null) spots(); }
        /// which spots count now
        public static List<Spot> Here(List<Spot> street) { return Auto || Nest.On || Folk.Sitting != null ? none : On ? Spots : street; } static readonly List<Spot> none = new List<Spot>();

        void Update()
        {
            var H = Game.I ? Game.I.hero : null; if (H == null || doors == null) return; if (Game.Now != Mode.City) { if (now >= 0 || state > 0) Leave(); return; }
            // whoever walks up to a door has its room read; whoever walks away has it thrown out
            if (state == 0 && way.Count == 0) { Door b = null; float bd = 7; foreach (var d in doors) { float q = (H.pos - d.at).magnitude; if (q < bd) { bd = q; b = d; } } if (b != null && b.i != now && bd < 5) Read(b); else if (now >= 0 && (H.pos - Dr.at).magnitude > 14) Drop(); }
            if (reading != null && reading.IsCompleted) { if (reading.IsFaulted) { Debug.LogException(reading.Exception); reading = null; now = -1; way.Clear(); } else { raw = reading.Result; reading = null; Stand(); } }
            if (bake != null && bake.IsCompleted && mesh && !wall) { wall = room.AddComponent<MeshCollider>(); wall.sharedMesh = mesh; var c = room.AddComponent<BoxCollider>(); var D = raw.d; c.center = new Vector3(-D.door[0], 1.3f, D.door[1] - .15f); c.size = new Vector3(1.8f, 2.7f, .2f); }
            if (way.Count > 0)
            {
                autoT += Time.deltaTime; var d = way[0] - H.pos; d.y = 0; if (d.magnitude < .16f || autoT > 9) { if (autoT > 9) { H.pos = way[way.Count - 1]; way.Clear(); } else way.RemoveAt(0); }
                float s = Vector3.Dot(H.pos - Dr.at, Dr.out_); if (goingIn && state == 0 && s < 0) { state = 1; level = 0; } else if (!goingIn && state == 1 && s > 0) state = 0;
                if (way.Count == 0) { if (goingIn) { want = 0; Hud.Note(raw.d.n, 1.8f); } else want = 0; Cam.Yaw = Mathf.Atan2(look.x, look.z); Cam.Pitch = .14f; }
            }
            if (folk != null && room) { bool show = way.Count > 0 || state > 0 || open > .01f; folk.Tick(H, Mathf.Min(Time.deltaTime, .05f), show); if (show) { ember -= Time.deltaTime; if (ember <= 0) { ember = .045f; Flame(); } } }
            if (Nest.On) { if (Menus.win != Win.Nest) Nest.Stop(); else Nest.Work(Mathf.Min(Time.unscaledDeltaTime, .05f)); } else if (state > 0) Nest.Tick(Time.deltaTime);
            if (Folk.Sitting != null && !Inn.In && (state == 0 || H.pos.y > 3)) Folk.Sitting = null;
            open = Mathf.Lerp(open, room ? want : 0, 1 - Mathf.Exp(-5 * Time.deltaTime)); if (leaves != null) for (int i = 0; i < leaves.Length; i++) leaves[i].rotation = Quaternion.LookRotation(Dr.out_) * Quaternion.Euler(0, open * 88 * raw.d.leaf[i * 2 + 1], 0);
        }
        void LateUpdate()
        {
            if (!Cam.C) return; if (!room) { Shader.SetGlobalVector(DS, Vector4.zero); return; } float s = Vector3.Dot(Cam.C.transform.position - Dr.at, Dr.out_) - .10f; bool show = way.Count > 0 || state > 0 || open > .01f; Shader.SetGlobalVector(DS, new Vector4(half.x, half.y, !show ? 0 : s > 0 ? 1 : 2, 0)); room.SetActive(show); foreach (var l in leaves) l.gameObject.SetActive(show); if (state > 0 && way.Count == 0 && open < .02f && s < 0) Street(false); else Street(true);
            var H = Game.I.hero; if (H != null) Shader.SetGlobalVector("_SpireRoomHero", new Vector4(H.pos.x, H.pos.y, H.pos.z, state > 0 ? 1 : 0));
            if ((state > 0 || way.Count > 0) && raw.d.k == "home") { var D = raw.d; int n = 1; LP[0] = World(D.hearth[0] + Mathf.Sin(D.hearth[4]) * .5f, D.hearth[2] + Mathf.Cos(D.hearth[4]) * .5f, .8f); LP[0].w = 8; LC[0] = new Vector4(.85f, .48f, .22f); n = Nest.Lamps(LP, LC, n); Shader.SetGlobalVectorArray("_SpireLampP", LP); Shader.SetGlobalVectorArray("_SpireLampC", LC); Shader.SetGlobalFloat("_SpireLampN", n); }
            else if (state > 0) { var D = raw.d; int n = 0; for (int i = 0; i + 4 < D.lamps.Length && n < 8; i += 5) { LP[n] = World(D.lamps[i], D.lamps[i + 2], D.lamps[i + 1]); LP[n].w = D.lamps[i + 3] * 1.35f; LC[n++] = D.lamps[i + 4] > 0 ? new Vector4(1.1f, .62f, .30f) : new Vector4(.95f, .74f, .48f); } Shader.SetGlobalVectorArray("_SpireLampP", LP); Shader.SetGlobalVectorArray("_SpireLampC", LC); Shader.SetGlobalFloat("_SpireLampN", n); }
        }
        /// the eye: along the axis of the door while it is passed, inside held by the walls. Says whether it took the camera
        public static bool Eye(Camera C, float dt) { return I && I.Look(C, dt); }
        bool hidden; bool Look(Camera C, float dt)
        {
            if (Nest.Eye(C, dt)) { if (!hidden) { hidden = true; Game.I.hero.rig.Show(false); } return true; }
            if (hidden && (way.Count > 0 || state == 0)) { hidden = false; Game.I.hero.rig.Show(true); }
            if (!room && way.Count == 0 || way.Count == 0 && state == 0) { camK = 5; return false; } var P = Game.I.hero; Vector3 e, l; var d = Dr;
            if (way.Count > 0)
            {
                // a line through the middle of the doorway, never higher than the lintel
                var f = goingIn ? -d.out_ : d.out_; float s = Vector3.Dot(P.pos - d.at, f); var axis = d.at + f * (s - 3.0f); var body = P.pos - f * 3.0f; float k = Mathf.Clamp01(autoT * 1.4f); e = Vector3.Lerp(body, axis, k); e.y = Mathf.Min(P.pos.y + 1.72f, d.at.y + d.h - .34f); l = (P.pos + Vector3.up * 1.25f + f * 1.5f - e).normalized; float q = 1 - Mathf.Exp(-(3 + autoT * 5) * dt); eye = Vector3.Lerp(eye, e, q); look = Vector3.Slerp(look, l, q); if (autoT > 1.2f && Mathf.Abs(Vector3.Dot(eye - d.at, d.out_)) < 1) { var o = eye - d.at; float side = Vector3.Dot(o, Vector3.Cross(Vector3.up, d.out_)); eye -= Vector3.Cross(Vector3.up, d.out_) * (side - Mathf.Clamp(side, -d.w / 2 + .25f, d.w / 2 - .25f)); eye.y = Mathf.Min(eye.y, d.at.y + d.h - .3f); }
                C.fieldOfView = Mathf.Lerp(C.fieldOfView, 62, 1 - Mathf.Exp(-4 * dt)); C.transform.position = eye; C.transform.rotation = Quaternion.LookRotation(look); Cam.Eye = eye; Cam.Look = look; Cam.Yaw = Mathf.Atan2(look.x, look.z); return true;
            }
            if (!Hud.Open) { var m = In.Look * Cam.Sens * .052f; m.y *= .7f; Cam.Yaw += m.x; Cam.Pitch = Mathf.Clamp(Cam.Pitch - (SpireTest.Set.Invert ? -m.y : m.y), FirstEye.Lo(-.5f), FirstEye.Hi(1.0f)); }
            var rot = Quaternion.Euler(Cam.Pitch * Mathf.Rad2Deg, Cam.Yaw * Mathf.Rad2Deg, 0); var from = P.pos + Vector3.up * 1.5f; var back = rot * new Vector3(.32f, .1f, -3.4f); float len = back.magnitude, far = len; RaycastHit hit; if (wall && Physics.SphereCast(from, .17f, back / len, out hit, len)) far = Mathf.Max(.5f, hit.distance - .05f); camK = far < camK ? far : Mathf.Lerp(camK, far, 1 - Mathf.Exp(-4 * dt)); e = from + back / len * camK; l = rot * Vector3.forward;
            bool close = !FirstEye.On && camK < .95f; if (close != hidden) { hidden = close; P.rig.Show(!close); } eye = Vector3.Lerp(eye, e, 1 - Mathf.Exp(-16 * dt)); look = l; C.fieldOfView = Mathf.Lerp(C.fieldOfView, 64 * SpireTest.Set.Fov / 100, 1 - Mathf.Exp(-4 * dt)); C.transform.position = eye; C.transform.rotation = rot; Cam.Eye = eye; Cam.Look = l; FirstEye.Eye(C, dt); return true;
        }
        // ---- for the pictures ----
        public bool Peopled { get { return folk == null || folk.Here; } } public string Name { get { return raw != null ? raw.d.n : "?"; } } public bool Ready(int i) { return now == i && room; } public bool DoorAt(int i, out Vector3 at, out Vector3 o) { var d = doors.Find(q => q.i == i); at = o = Vector3.zero; if (d == null) return false; at = d.at; o = d.out_; return true; } public void EnterBy(int i) { Enter(doors.Find(q => q.i == i)); } public void OutNow() { if (state == 0) return; level = 0; var d = Dr; Game.I.hero.pos = d.at - d.out_ * 1.5f; Out(); }
        public bool Stand(int k)
        {
            if (state == 0 || !room) return false; var D = raw.d; var H = Game.I.hero; Vector2 q, l; level = 0; if (k == 0) { float a = D.counter[2], e = D.counter[4] / 2 + 1.6f; q = new Vector2(D.counter[0] + Mathf.Sin(a) * e, D.counter[1] + Mathf.Cos(a) * e); l = new Vector2(D.counter[0], D.counter[1]); } else if (k == 1) { q = new Vector2(D.R[0] + 1.2f, D.R[2] + 1.6f); l = new Vector2(D.R[1], D.R[3]); } else { if (D.z1.Length < 5) return false; level = 1; q = new Vector2((D.z1[0] + D.z1[1]) / 2, (D.z1[2] + D.z1[3]) / 2); l = new Vector2((D.R[0] + D.R[1]) / 2, (D.R[2] + D.R[3]) / 2); }
            var p = World(q.x, q.y); Hold(ref p); H.pos = p; q = Plan(p); var w = World(l.x, l.y) - World(q.x, q.y); Cam.Yaw = Mathf.Atan2(w.x, w.z); Cam.Pitch = k == 2 ? .45f : .12f; H.a = Cam.Yaw; return true;
        }
        void OnDestroy() { Shader.SetGlobalVector(DS, Vector4.zero); if (I == this) I = null; }
    }
}
