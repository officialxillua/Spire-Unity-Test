// The seven camps of the enemies on Floor One (31 December): bandits, ogres, spider cult, poachers, lizardfolk, kobolds, gnolls. And how the wizard tower in the royal quarter is loaded (WizardTower.cs).
//   Camps.On       false leaves the island as it was: nothing of its files was changed. Set Wanted to false below and start the game
//   Camps.Level    lays the ground level where a camp stands, with its yard, its way to the road and soft slopes round it. Called by Isle.Land
//   Camps.Woods    takes out the trees that stood there and plants new ones round it. Camps.Solids the same for what one bumps into
//   Camps.Push     what one cannot walk through, Camps.Floor the planks and floors one stands on, Camps.Look how far the camera can go back
// Resources/SpireCamps: land (ground, trees), pond, walk (a net of half a metre for every camp), and for each of them the pieces in two coarser grades, "_near" the full ones (only read when one comes close), "_pics" the pictures.
using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace SpireTest
{
    public class Camps : MonoBehaviour
    {
        const bool Wanted = true; const string Dir = "SpireCamps/"; const float Load = 900, Close = 170;
        public class Shape { public string name; public Mesh[] m; public Material a; public bool far; }
        public class Part { public Transform t; public MeshFilter f, shade; public MeshRenderer r, shader; public Shape s; public Bounds box; public int now = -9; public float size; }
        public class Site
        {
            public string id, name, text; public float x, y, z, yaw, size = 1; public Transform root; public readonly List<Shape> shapes = new List<Shape>(); public readonly List<Part> parts = new List<Part>(); public int state; /* 0 not here, 1 comes, 2 stands, 3 the full pieces come, 4 all here */
            public int w, h; public float x0, z0, side; public sbyte[] far; public byte[] floor, top;
            public void To(float X, float Z, out float u, out float v) { X -= x; Z -= z; float a = yaw * Mathf.Deg2Rad, s = Mathf.Sin(a), c = Mathf.Cos(a); u = (X * c - Z * s) / size; v = (X * s + Z * c) / size; }
            public bool In(float X, float Z, out float a, out float b) { a = b = 0; if (far == null || Mathf.Abs(X - x) > 150 || Mathf.Abs(Z - z) > 150) return false; float u, v; To(X, Z, out u, out v); a = (u - x0) / side - .5f; b = (v - z0) / side - .5f; return a > 1 && b > 1 && a < w - 3 && b < h - 3; }
            public float Free(float a, float b) { int i = Mathf.FloorToInt(a), j = Mathf.FloorToInt(b), k = j * w + i; if (i < 0 || j < 0 || i > w - 2 || j > h - 2) return 9; a -= i; b -= j; return ((far[k] * (1 - a) + far[k + 1] * a) * (1 - b) + (far[k + w] * (1 - a) + far[k + w + 1] * a) * b) * .05f; }
            public float Up(float a, float b) { int i = Mathf.FloorToInt(a), j = Mathf.FloorToInt(b), k = j * w + i; a -= i; b -= j; return ((floor[k] * (1 - a) + floor[k + 1] * a) * (1 - b) + (floor[k + w] * (1 - a) + floor[k + w + 1] * a) * b) * .01f; }
        }
        public static readonly Site[] All =
        {
            new Site { id = "bandit", name = "Bandit Fort", text = "A fort of stolen timber between the two rivers", x = 450, y = 1.35f, z = -980, yaw = 175 },
            new Site { id = "ogre", name = "Ogre Camp", text = "Bones, boulders and a pot that is never empty", x = 653, y = .76f, z = -250, yaw = 80 },
            new Site { id = "cult", name = "Cult of the Spider", text = "Five rings of web in the Oldwood", x = -696, y = .38f, z = -572, yaw = 280 },
            new Site { id = "poach", name = "Poachers' Camp", text = "Cages, hides and watchful eyes in the birches", x = -558, y = 3.6f, z = -1272, yaw = 150 },
            new Site { id = "liz", name = "Lizardfolk Village", text = "Huts on stilts over the green water", x = 489, y = 1.26f, z = -1545, yaw = 150 },
            new Site { id = "kob", name = "Kobold Mine", text = "Something glows down in the shafts", x = 174, y = .14f, z = -523, yaw = 15, size = .85f },
            new Site { id = "gnoll", name = "Gnoll War Camp", text = "Drums beat behind the spikes", x = -334, y = 2.6f, z = -980, yaw = 235, size = .86f }
        };
        static bool read, on; static byte[] land, mask; static int nx, nz, many, old, gone, moved; static float X0, Z0, S; static int[] out_;
        public static bool On { get { if (!read) Read(); return on; } }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void Again() { read = on = false; land = mask = null; foreach (var s in All) { s.root = null; s.shapes.Clear(); s.parts.Clear(); s.state = 0; s.far = null; } }
        public static byte[] File(string n) { var t = Resources.Load<TextAsset>(Dir + n); if (!t) throw new Exception("Spire: " + Dir + n + " is missing"); var b = t.bytes; Resources.UnloadAsset(t); return b; }
        static void Read()
        {
            read = true; on = false; if (!Wanted) return; try
            {
                var h = Resources.Load<Shader>("SpireShaders/SpireCamp"); if (!h || !h.isSupported) throw new Exception("the shader SpireCamp does not run here");
                land = File("land"); nx = BitConverter.ToInt32(land, 0); nz = BitConverter.ToInt32(land, 4); many = BitConverter.ToInt32(land, 8); old = BitConverter.ToInt32(land, 12); gone = BitConverter.ToInt32(land, 16); moved = BitConverter.ToInt32(land, 20); X0 = BitConverter.ToSingle(land, 24); Z0 = BitConverter.ToSingle(land, 28); S = BitConverter.ToSingle(land, 32);
                mask = new byte[nx * nz]; for (int i = 0, o = 36; i < many; i++, o += 12) mask[BitConverter.ToInt32(land, o)] = land[o + 7];
                var d = File("walk"); int c = BitConverter.ToInt32(d, 0), e = 4; for (int i = 0; i < c; i++) { string id = Word(d, ref e); int len = BitConverter.ToInt32(d, e); e += 4; var s = Array.Find(All, q => q.id == id); if (s != null) { int w = BitConverter.ToInt32(d, e), n = BitConverter.ToInt32(d, e + 4); s.w = w; s.h = n; s.x0 = BitConverter.ToSingle(d, e + 8); s.z0 = BitConverter.ToSingle(d, e + 12); s.side = BitConverter.ToSingle(d, e + 16); s.far = new sbyte[w * n]; Buffer.BlockCopy(d, e + 20, s.far, 0, w * n); s.floor = new byte[w * n]; Buffer.BlockCopy(d, e + 20 + w * n, s.floor, 0, w * n); s.top = new byte[w * n]; Buffer.BlockCopy(d, e + 20 + 2 * w * n, s.top, 0, w * n); } e += len; } foreach (var s in All) if (s.far == null) throw new Exception("the net of " + s.id + " is missing");
                on = true;
            }
            catch (Exception e) { Debug.LogError("Spire: the camps stay away. " + e.Message); foreach (var s in All) s.far = null; }
        }

        // ---- the ground ----
        // where trees and rocks made room
        public static bool Gone(float x, float z) { if (!On) return false; int i = Mathf.RoundToInt((x - X0) / S), j = Mathf.RoundToInt((z - Z0) / S); return i >= 0 && j >= 0 && i < nx && j < nz && (mask[j * nx + i] & 1) != 0; }
        public static void Level(short[] H, Color32[] col, Color32[] aux, byte[] bare, int w, int h)
        {
            CityWalls.Level(bare, w, h, -920, -1681, 2); if (!On) return; if (w != nx || h != nz) { Debug.LogError("Spire: the land has another size than the camps were laid out for. They stay away"); on = false; return; }
            for (int i = 0, o = 36; i < many; i++, o += 12) { int k = BitConverter.ToInt32(land, o); H[k] = BitConverter.ToInt16(land, o + 4); aux[k].r = land[o + 6]; bare[k] |= (byte)(land[o + 7] & 3); col[k].r = land[o + 8]; col[k].g = land[o + 9]; col[k].b = land[o + 10]; }
        }
        static int Extra { get { return 36 + many * 12 + gone * 4 + moved * 8; } }
        // the list of the trees: a number, then 32 bytes for each
        public static byte[] Woods(byte[] d) { return CityWalls.Woods(Grown(d)); }
        static byte[] Grown(byte[] d)
        {
            if (!On) return d; int n = BitConverter.ToInt32(d, 0); if (n != old) { Debug.LogWarning("Spire: the woods were planted anew since the camps were laid out, so no tree makes room by number"); return d; }
            int o = 36 + many * 12; var no = new bool[n]; for (int i = 0; i < gone; i++, o += 4) no[BitConverter.ToInt32(land, o)] = true; var e = (byte[])d.Clone(); for (int i = 0; i < moved; i++) Buffer.BlockCopy(land, o + moved * 4 + i * 4, e, 4 + BitConverter.ToInt32(land, o + i * 4) * 32 + 4, 4);
            int add = BitConverter.ToInt32(land, Extra); var r = new byte[4 + (n - gone + add) * 32]; int k = 4; for (int i = 0; i < n; i++) if (!no[i]) { Buffer.BlockCopy(e, 4 + i * 32, r, k, 32); k += 32; } Buffer.BlockCopy(land, Extra + 4, r, k, add * 32); Buffer.BlockCopy(BitConverter.GetBytes(n - gone + add), 0, r, 0, 4); return r;
        }
        public static void Solids(ref float[] solid)
        {
            CityWalls.Solids(ref solid); if (!On) return; var L = new List<float>(solid.Length + 6000); for (int i = 0; i + 3 < solid.Length; i += 4) if (!Gone(solid[i], solid[i + 1])) for (int k = 0; k < 4; k++) L.Add(solid[i + k]);
            int n = BitConverter.ToInt32(land, Extra); for (int i = 0, o = Extra + 4; i < n; i++, o += 32) { L.Add(BitConverter.ToSingle(land, o)); L.Add(BitConverter.ToSingle(land, o + 8)); L.Add(.43f); L.Add(6); } solid = L.ToArray();
        }
        public static void Names(ref Isle.Place[] places) { if (!On) return; var L = new List<Isle.Place>(places); foreach (var s in All) L.Add(new Isle.Place { x = s.x, z = s.z, name = s.name, text = CampZones.Words(s.id, s.text), kind = "camp", big = 0 }); places = L.ToArray(); }
        public static void Pond(List<Vector3> P, List<Vector3> U, List<int> T)
        {
            var d = File("pond"); int n = BitConverter.ToInt32(d, 0), m = BitConverter.ToInt32(d, 4), o = 8; for (int i = 0; i < n; i++, o += 24) { P.Add(new Vector3(BitConverter.ToSingle(d, o), BitConverter.ToSingle(d, o + 4), BitConverter.ToSingle(d, o + 8))); U.Add(new Vector3(BitConverter.ToSingle(d, o + 12), BitConverter.ToSingle(d, o + 16), BitConverter.ToSingle(d, o + 20))); } for (int i = 0; i < m; i++, o += 4) T.Add(BitConverter.ToInt32(d, o));
        }

        // ---- walking ----
        public static float Floor(float x, float z, float h) { if (!On) return h; foreach (var s in All) { float a, b; if (!s.In(x, z, out a, out b)) continue; float f = s.Up(a, b); return f > .02f ? Mathf.Max(h, s.y + f * s.size) : h; } return h; }
        public static void Push(ref Vector3 p)
        {
            if (!On) return; foreach (var s in All)
            {
                float a, b; if (!s.In(p.x, p.z, out a, out b)) continue; for (int n = 0; n < 6; n++)
                {
                    float d = s.Free(a, b) * s.size - .34f; if (d >= 0) return; float ga = s.Free(a + .7f, b) - s.Free(a - .7f, b), gb = s.Free(a, b + .7f) - s.Free(a, b - .7f), m = Mathf.Sqrt(ga * ga + gb * gb); if (m < .01f) { ga = .6f; gb = .8f; m = 1; }
                    float g = Mathf.Min(1.5f, .01f - d) / m, q = s.yaw * Mathf.Deg2Rad, si = Mathf.Sin(q), co = Mathf.Cos(q); ga *= g; gb *= g; p.x += ga * co + gb * si; p.z += -ga * si + gb * co; if (!s.In(p.x, p.z, out a, out b)) return;
                }
                return;
            }
        }
        // does a wall or a house of a camp stand between
        public static bool Hides(Vector3 q) { if (!On) return false; foreach (var s in All) { float a, b; if (!s.In(q.x, q.z, out a, out b)) continue; int k = Mathf.RoundToInt(b) * s.w + Mathf.RoundToInt(a); return s.far[k] < 3 && q.y < s.y + s.top[k] * .25f * s.size; } return false; }

        // ---- building ----
        static Camps I; readonly List<UnityEngine.Object> made = new List<UnityEngine.Object>(); readonly Dictionary<string, Material> paint = new Dictionary<string, Material>(); static readonly WaitForSeconds beat = new WaitForSeconds(.5f);
        static readonly VertexAttributeDescriptor At = new VertexAttributeDescriptor(VertexAttribute.Position, VertexAttributeFormat.Float32, 3), Way = new VertexAttributeDescriptor(VertexAttribute.Normal, VertexAttributeFormat.SNorm8, 4);
        static readonly VertexAttributeDescriptor[] Lay = { At, Way, new VertexAttributeDescriptor(VertexAttribute.TexCoord0, VertexAttributeFormat.UNorm16, 2) }, LayWide = { At, Way, new VertexAttributeDescriptor(VertexAttribute.TexCoord0, VertexAttributeFormat.Float32, 2) }, LayCol = { At, Way, new VertexAttributeDescriptor(VertexAttribute.Color, VertexAttributeFormat.UNorm8, 4) };
        public static Camps Make(Transform up) { if (I) return I; var g = new GameObject("Camps"); g.transform.SetParent(up, false); return I = g.AddComponent<Camps>(); }
        public static void Build(Transform up)
        {
            CityWalls.Build(up, up.parent); if (!On) return; var me = Make(up); foreach (var s in All) { s.shapes.Clear(); s.parts.Clear(); s.state = 0; me.Root(s); }
            // rocks and such of the island that stand in a camp
            int n = 0; var m = up.Find("Models"); if (m) foreach (Transform t in m) { var p = t.localPosition; int i = Mathf.RoundToInt((p.x - X0) / S), j = Mathf.RoundToInt((p.z - Z0) / S); if (i >= 0 && j >= 0 && i < nx && j < nz && (mask[j * nx + i] & 4) != 0) { t.gameObject.SetActive(false); n++; } } me.watch = me.Watch(); if (me.isActiveAndEnabled) me.StartCoroutine(me.watch); Debug.Log("Spire: the camps are laid out, " + n + " old pieces put away");
        }
        void Root(Site s) { var g = new GameObject(s.id); g.transform.SetParent(transform, false); g.transform.localPosition = new Vector3(s.x, s.y, s.z); g.transform.localRotation = Quaternion.Euler(0, s.yaw, 0); g.transform.localScale = Vector3.one * s.size; s.root = g.transform; }
        // the island sleeps while one fights in the Spire, and whatever was on its way with it: it goes on where it stopped
        IEnumerator watch; void OnEnable() { looked = false; if (watch != null) StartCoroutine(watch); }
        IEnumerator Watch()
        {
            while (true)
            {
                var c = Camera.main; Site next = null; float best = 1e9f; if (c) foreach (var s in All) { var e = c.transform.position; float d = new Vector2(e.x - s.x, e.z - s.z).magnitude; if ((s.state == 0 && d < Load || s.state == 2 && d < Close) && d < best) { best = d; next = s; } }
                if (next == null) { yield return beat; continue; }
                var go = next.state == 0 ? Raise(next, false) : Near(next, false); bool ok = true; while (true) { try { if (!go.MoveNext()) break; } catch (Exception x) { Debug.LogException(x); next.state = 9; ok = false; } if (!ok) break; yield return go.Current; }
            }
        }
        public void Whole(Site s) { Root(s); var a = Raise(s, true); while (a.MoveNext()) { } a = Near(s, true); while (a.MoveNext()) { } }
        public Mesh Shaped(string name, byte[] d, ref int o, VertexAttributeDescriptor[] lay, int st)
        {
            int nv = BitConverter.ToInt32(d, o), ni = BitConverter.ToInt32(d, o + 4); o += 8; var m = new Mesh { name = name, indexFormat = nv > 65535 ? IndexFormat.UInt32 : IndexFormat.UInt16 }; made.Add(m); m.SetVertexBufferParams(nv, lay); m.SetVertexBufferData(d, o, 0, nv * st, 0, MeshUpdateFlags.DontRecalculateBounds); o += nv * st;
            var J = new int[ni]; Buffer.BlockCopy(d, o, J, 0, ni * 4); o += ni * 4; m.SetTriangles(J, 0, false); m.RecalculateBounds(); m.UploadMeshData(true); return m;
        }
        public Mesh Coloured(string name, byte[] d, ref int o) { return Shaped(name, d, ref o, LayCol, 20); }
        public void Keep(UnityEngine.Object o) { made.Add(o); }
        static string Word(byte[] d, ref int o) { int l = d[o]; var s = System.Text.Encoding.ASCII.GetString(d, o + 1, l); o += 1 + l; return s; }
        Texture2D Pic(string n, byte[] jpg) { var t = Kept.Pic("camp_" + n, jpg); t.name = n; t.wrapMode = TextureWrapMode.Repeat; t.filterMode = FilterMode.Trilinear; t.anisoLevel = 8; made.Add(t); return t; }
        // the file of a camp, read beside the game unless it has to be there at once
        class Box { public byte[] d; }
        static IEnumerator Fetch(string n, Box to, bool now) { if (now) { to.d = File(n); yield break; } var q = Resources.LoadAsync<TextAsset>(Dir + n); while (!q.isDone) yield return null; var t = q.asset as TextAsset; if (!t) throw new Exception("Spire: " + Dir + n + " is missing"); to.d = t.bytes; Resources.UnloadAsset(t); }
        IEnumerator Raise(Site s, bool now)
        {
            s.state = 1; var b = new Box(); var f = Fetch(s.id, b, now); while (f.MoveNext()) yield return f.Current; var d = b.d; f = Fetch(s.id + "_pics", b, now); while (f.MoveNext()) yield return f.Current; var g = b.d; b.d = null; var where = new Dictionary<string, int>(); { int c = BitConverter.ToInt32(g, 0), e = 4; for (int i = 0; i < c; i++) { string n = Word(g, ref e); where[n] = e; e += 4 + BitConverter.ToInt32(g, e); } } Func<string, byte[]> jpg = n => { int e = where[n]; var x = new byte[BitConverter.ToInt32(g, e)]; Buffer.BlockCopy(g, e + 4, x, 0, x.Length); return x; };
            int o = 0; var mats = new Material[BitConverter.ToInt32(d, o)]; o += 4;
            for (int i = 0; i < mats.Length; i++)
            {
                string n = Word(d, ref o); bool cut = d[o] != 0, glow = d[o + 1] != 0; o += 2; if (paint.TryGetValue(n, out mats[i])) continue; var a = new Material(Resources.Load<Shader>("SpireShaders/SpireCamp")) { name = "Camp " + n }; made.Add(a); a.SetTexture("_Pic", Pic(n + "_c", jpg(n + "_c"))); if (!now) yield return null; if (glow) a.SetTexture("_Gold", Pic(n + "_g", jpg(n + "_g"))); a.SetFloat("_World", 1); a.SetFloat("_Line", 0); a.SetFloat("_Cut", cut ? 1 : 0); a.SetFloat("_Hand", n.EndsWith("hand") ? 1 : 0); paint[n] = mats[i] = a; if (!now) yield return null;
            }
            int units = BitConverter.ToInt32(d, o); o += 4; for (int i = 0; i < units; i++)
            {
                string n = Word(d, ref o); var q = new Shape { name = n, a = mats[BitConverter.ToInt32(d, o)], m = new Mesh[BitConverter.ToInt32(d, o + 4)] }; o += 8; for (int l = 1; l < q.m.Length; l++) q.m[l] = Shaped(s.id + " " + n + " " + l, d, ref o, Lay, 20); s.shapes.Add(q); int c = BitConverter.ToInt32(d, o); o += 4;
                for (int k = 0; k < c; k++, o += 20) Put(s, q, new Vector3(BitConverter.ToSingle(d, o), BitConverter.ToSingle(d, o + 4), BitConverter.ToSingle(d, o + 8)), BitConverter.ToSingle(d, o + 12), BitConverter.ToSingle(d, o + 16)); if (!now) yield return null;
            }
            var hand = mats[BitConverter.ToInt32(d, o)]; int hands = BitConverter.ToInt32(d, o + 4); o += 8; for (int i = 0; i < hands; i++) { var q = new Shape { name = "hand " + i, a = hand, m = new Mesh[BitConverter.ToInt32(d, o)], far = true }; o += 4; for (int l = 1; l < q.m.Length; l++) q.m[l] = Shaped(s.id + " hand " + i + " " + l, d, ref o, LayWide, 24); s.shapes.Add(q); Put(s, q, Vector3.zero, 0, 1); if (!now && i % 3 == 2) yield return null; }
            s.state = 2;
        }
        // the full pieces, for who stands close
        IEnumerator Near(Site s, bool now) { s.state = 3; var b = new Box(); var f = Fetch(s.id + "_near", b, now); while (f.MoveNext()) yield return f.Current; int o = 0; foreach (var q in s.shapes) { q.m[0] = Shaped(s.id + " " + q.name + " 0", b.d, ref o, q.far ? LayWide : Lay, q.far ? 24 : 20); if (!now) yield return null; } s.state = 4; looked = false; }
        void Put(Site s, Shape q, Vector3 at, float yaw, float size)
        {
            var g = new GameObject(q.name); g.transform.SetParent(s.root, false); g.transform.localPosition = at; g.transform.localRotation = Quaternion.Euler(0, yaw, 0); g.transform.localScale = Vector3.one * size; var p = new Part { t = g.transform, s = q, f = g.AddComponent<MeshFilter>() }; int last = q.m.Length - 1; p.f.sharedMesh = q.m[last]; p.r = g.AddComponent<MeshRenderer>(); p.r.sharedMaterial = q.a; p.r.shadowCastingMode = ShadowCastingMode.Off; p.box = p.r.bounds; p.size = p.box.extents.magnitude; p.r.enabled = false;
            // a coarser one throws the shadow: that is drawn several times for each picture
            var h = new GameObject("shadow"); h.transform.SetParent(g.transform, false); p.shade = h.AddComponent<MeshFilter>(); p.shade.sharedMesh = q.m[last]; p.shader = h.AddComponent<MeshRenderer>(); p.shader.sharedMaterial = q.a; p.shader.shadowCastingMode = ShadowCastingMode.ShadowsOnly; p.shader.enabled = false; s.parts.Add(p); looked = false;
        }
        Vector3 last_; bool looked; public readonly List<Site> More = new List<Site>();
        void LateUpdate()
        {
            var c = Camera.main; if (!c) return; var eye = c.transform.position; if (looked && (eye - last_).sqrMagnitude < .04f) return; looked = true; last_ = eye; if (On) foreach (var s in All) Grades(s, eye); foreach (var s in More) Grades(s, eye);
        }
        static void Grades(Site s, Vector3 eye)
        {
            foreach (var p in s.parts)
            {
                float d = Mathf.Sqrt(p.box.SqrDistance(eye)); int n = p.s.m.Length; float near = 14 + Mathf.Min(p.size, 12) * .7f, mid = 60 + Mathf.Min(p.size, 30) * 3; int l = d > 130 + p.size * 48 ? -1 : d < near * (p.now == 0 ? 1.1f : 1) ? 0 : d < mid * (p.now == 1 ? 1.1f : 1) ? 1 : 2; if (l >= n) l = n - 1; if (l == 0 && !p.s.m[0]) l = 1; if (l == p.now) continue; p.now = l; p.r.enabled = l >= 0; bool dark = l >= 0 && d < 260; p.shader.enabled = dark; if (l < 0) continue; p.f.sharedMesh = p.s.m[l]; p.shade.sharedMesh = p.s.m[Mathf.Min(n - 1, Mathf.Max(1, l + (l == 0 ? 1 : 0)))];
            }
        }
        void OnDestroy() { foreach (var m in made) if (m) Destroy(m); if (I == this) I = null; }
    }
}
