// The first floor inside the great tower: a maze of halls and rooms. Six of them were built ahead (Resources/SpireCaves/t0..t5, the things in it from kit.bytes); whoever goes in gets another one than last time.
// The way through for its creatures, the gate that shuts behind whoever walks into the hall, Brogmar, and the small map that is drawn while one walks.
using System;
using System.Collections.Generic;
using UnityEngine;

namespace SpireTest
{
    public static partial class Cave
    {
        const int Mazes = 6, NW = 46, ND = 52; static int lastMaze = -1;
        /// inside the great tower
        public static bool Maze { get { return On && raw.d.i >= 100; } }

        // ---- the things of the kit, put together beside the game ----
        [Serializable] class KitH { public string[] names; } class Thing_ { public Vector3[] P, N; public byte[] C, G; public int[] I; } static Dictionary<string, int> kitOf; static Thing_[] kit; static readonly object gate = new object();
        static void Kit(byte[] z)
        {
            lock (gate)
            {
                if (kit != null) return; var b = Open_(z); int at = 0; Func<int> N = () => { int v = BitConverter.ToInt32(b, at); at += 4; return v; }; int hl = N(), n = N(); var h = JsonUtility.FromJson<KitH>(System.Text.Encoding.UTF8.GetString(b, at, hl)); at += hl; var K = new Thing_[n]; var D = new Dictionary<string, int>(); for (int k = 0; k < n; k++)
                {
                    D[h.names[k]] = k; int nv = N(), ni = N(); var q = K[k] = new Thing_ { P = new Vector3[nv], N = new Vector3[nv], C = new byte[nv * 4], G = new byte[nv], I = new int[ni] }; for (int i = 0; i < nv; i++) { q.P[i] = new Vector3(BitConverter.ToSingle(b, at + i * 12), BitConverter.ToSingle(b, at + i * 12 + 4), BitConverter.ToSingle(b, at + i * 12 + 8)); int o = at + nv * 12 + i * 4; q.N[i] = new Vector3((sbyte)b[o], (sbyte)b[o + 1], (sbyte)b[o + 2]) / 127f; } at += nv * 16; Buffer.BlockCopy(b, at, q.C, 0, nv * 4); at += nv * 4; Buffer.BlockCopy(b, at, q.G, 0, nv); at += (nv + 3) / 4 * 4; Buffer.BlockCopy(b, at, q.I, 0, ni * 4); at += ni * 4;
                }
                kitOf = D; kit = K;
            }
        }
        static byte[] Open_(byte[] z) { using (var o = new System.IO.MemoryStream(z.Length * 3)) { using (var g = new System.IO.Compression.GZipStream(new System.IO.MemoryStream(z), System.IO.Compression.CompressionMode.Decompress)) g.CopyTo(o); return o.ToArray(); } }
        // every thing of the maze goes into a heap with those near it; the light that falls on it was found out ahead, three numbers for each corner
        static void Things(Raw r, byte[] b, int at)
        {
            var d = r.d; int n = d.kn.Length; var cell = new Dictionary<int, List<int>>(); var from = new int[n]; for (int i = 0; i < n; i++) { from[i] = at; at += kit[d.kn[i]].P.Length * 3; int c = Mathf.FloorToInt(d.kx[i * 7] / 24) * 1000 + Mathf.FloorToInt(d.kx[i * 7 + 2] / 24); List<int> L; if (!cell.TryGetValue(c, out L)) cell[c] = L = new List<int>(); L.Add(i); }
            var all = new List<Lump>(r.m); foreach (var L in cell.Values)
            {
                int nv = 0, ni = 0; foreach (int i in L) { nv += kit[d.kn[i]].P.Length; ni += kit[d.kn[i]].I.Length; } var q = new Lump { n = nv, v = new byte[nv * 28], i = new int[ni], thing = true }; int o = 0, x = 0; var f = new float[3]; foreach (int i in L)
                {
                    var k = kit[d.kn[i]]; int e = i * 7; var R = Turn(d.kx[e + 3], d.kx[e + 4], d.kx[e + 5]); var p = new Vector3(d.kx[e], d.kx[e + 1], d.kx[e + 2]); float s = d.kx[e + 6]; int l = from[i]; for (int j = 0; j < k.P.Length; j++, l += 3) { int w = (o + j) * 28; var P = p + R.MultiplyVector(k.P[j]) * s; var N = R.MultiplyVector(k.N[j]); f[0] = P.x; f[1] = P.y; f[2] = P.z; Buffer.BlockCopy(f, 0, q.v, w, 12); q.v[w + 12] = (byte)(sbyte)Mathf.Clamp(N.x * 127, -127, 127); q.v[w + 13] = (byte)(sbyte)Mathf.Clamp(N.y * 127, -127, 127); q.v[w + 14] = (byte)(sbyte)Mathf.Clamp(N.z * 127, -127, 127); Buffer.BlockCopy(k.C, j * 4, q.v, w + 16, 4); q.v[w + 20] = b[l]; q.v[w + 21] = b[l + 1]; q.v[w + 22] = b[l + 2]; q.v[w + 24] = k.G[j]; }
                    for (int j = 0; j < k.I.Length; j++) q.i[x + j] = k.I[j] + o; x += k.I.Length; o += k.P.Length;
                }
                all.Add(q);
            }
            r.m = all.ToArray();
        }
        static Matrix4x4 Turn(float y, float x, float z) { float cy = Mathf.Cos(y), sy = Mathf.Sin(y), cx = Mathf.Cos(x), sx = Mathf.Sin(x), cz = Mathf.Cos(z), sz = Mathf.Sin(z); var Y = Matrix4x4.identity; Y.m00 = cy; Y.m02 = sy; Y.m20 = -sy; Y.m22 = cy; var X = Matrix4x4.identity; X.m11 = cx; X.m12 = -sx; X.m21 = sx; X.m22 = cx; var Z = Matrix4x4.identity; Z.m00 = cz; Z.m01 = -sz; Z.m10 = sz; Z.m11 = cz; return Y * X * Z; }
        static Mesh KitMesh(string n) { var k = kit[kitOf[n]]; var m = new Mesh { name = n, indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 }; var v = new byte[k.P.Length * 28]; var f = new float[3]; for (int j = 0; j < k.P.Length; j++) { int w = j * 28; f[0] = k.P[j].x; f[1] = k.P[j].y; f[2] = k.P[j].z; Buffer.BlockCopy(f, 0, v, w, 12); v[w + 12] = (byte)(sbyte)(k.N[j].x * 127); v[w + 13] = (byte)(sbyte)(k.N[j].y * 127); v[w + 14] = (byte)(sbyte)(k.N[j].z * 127); Buffer.BlockCopy(k.C, j * 4, v, w + 16, 4); v[w + 20] = 120; v[w + 21] = 96; v[w + 22] = 78; } m.SetVertexBufferParams(k.P.Length, Row); m.SetVertexBufferData(v, 0, 0, v.Length); m.SetIndices(k.I, MeshTopology.Triangles, 0, true); m.RecalculateBounds(); made.Add(m); return m; }

        // for the pictures
        public class View { public Vector3 At; public float yaw; public string what; } public static Vector3 Middle { get { return Hall; } }
        public static string Tell() { long v = 0; foreach (var m in made) v += m.vertexCount; return "maze " + raw.d.i + ", " + made.Count + " meshes, " + v + " corners"; }
        public static List<View> Views() { var L = new List<View>(); var D = S; var done = new HashSet<int>(); for (int j = 1; j < ND - 1; j++) for (int i = 1; i < NW - 1; i++) { int q = j * NW + i; if (G_[q] != 2 || done.Contains(q)) continue; int w = 0, h = 0; while (G_[q + w] == 2) w++; while (j + h < ND && G_[q + h * NW] == 2) h++; for (int b = 0; b < h; b++) for (int a = 0; a < w; a++) done.Add(q + b * NW + a); var c0 = Mid(q); var c1 = Mid(q + (h - 1) * NW + w - 1); var at = Vector3.Lerp(c0, c1, .12f); Keep(ref at); var to = c1 - at; L.Add(new View { At = at, yaw = Mathf.Atan2(to.x, to.z), what = "room" }); } for (int k = 0, t = 0; k < 3 && t < 4000; t++) { int q = UnityEngine.Random.Range(NW, G_.Length - NW * 4); if (G_[q] == 1 && G_[q + NW] == 1 && G_[q + NW * 3] == 1) { L.Add(new View { At = Mid(q), yaw = 0, what = "hall" }); k++; } } L.Add(new View { At = new Vector3(S.ox + S.hall[3], 0, Gz - 7), yaw = 0, what = "gate" }); return L; }
        public static Vector3 Chest0() { return S.ch[0].t.position; } public static Vector3 ChestFront { get { var c = S.ch[0]; return new Vector3(Mathf.Sin(c.a), 0, Mathf.Cos(c.a)); } } public static void OpenFirst() { Open(S.ch[0]); }
        /// a place this far on foot from there
        public static Vector3 Away(Vector3 from, float m) { bool s; Way(from + Vector3.one * .01f, from, out s); far = null; farK = -1; int me = Iz(from.z) * NW + Ix(from.x); var d = new int[NW * ND]; for (int i = 0; i < d.Length; i++) d[i] = -1; var Q = new Queue<int>(); d[me] = 0; Q.Enqueue(me); while (Q.Count > 0) { int k = Q.Dequeue(); if (d[k] * 4 >= m) return Mid(k); foreach (int j in new[] { -1, 1, -NW, NW }) { int q = k + j; if (q < 0 || q >= d.Length || G_[q] == 0 || G_[q] == 3 || d[q] >= 0) continue; d[q] = d[k] + 1; Q.Enqueue(q); } } return from; }

        // ---- the way through ----
        static byte[] G_; static int[] far; static readonly Queue<int> Q_ = new Queue<int>(); static float farT; static int farK; static int Ix(float X) { return Mathf.Clamp(Mathf.FloorToInt((S.ox - X + 92) / 4), 0, NW - 1); } static int Iz(float Z) { return Mathf.Clamp(Mathf.FloorToInt((Z - S.oz + 8) / 4), 0, ND - 1); } static Vector3 Mid(int k) { return new Vector3(S.ox - (k % NW * 4 - 90), 0, S.oz + k / NW * 4 - 6); }
        /// is there stone at this place
        public static bool Stone(Vector3 p) { return Maze && G_[Iz(p.z) * NW + Ix(p.x)] == 0; }
        /// can one see from here to there
        public static bool See(Vector3 a, Vector3 b, float w = 0) { if (!Maze) return true; var d = b - a; d.y = 0; float l = d.magnitude; if (l < .5f) return true; var side = new Vector3(d.z, 0, -d.x) / l * w; int n = Mathf.CeilToInt(l / .8f); for (int i = 1; i < n; i++) { var p = a + d * (i / (float)n); if (w > 0 ? Stone(p + side) || Stone(p - side) : Stone(p)) return false; } return !(shutM && (a.z - Gz) * (b.z - Gz) < 0); }
        /// where a creature that wants to be with the hero has to go first; straight: nothing is in between
        public static Vector3 Way(Vector3 at, Vector3 to, out bool straight)
        {
            straight = true; if (!Maze || See(at, to, .5f)) return to; straight = false; int me = Iz(to.z) * NW + Ix(to.x); if (far == null || farK != me || farT > .6f && far.Length > 0) { farK = me; farT = 0; if (far == null) far = new int[NW * ND]; for (int i = 0; i < far.Length; i++) far[i] = -1; Q_.Clear(); if (G_[me] > 0) { far[me] = 0; Q_.Enqueue(me); } while (Q_.Count > 0) { int k = Q_.Dequeue(); for (int j = 0; j < 4; j++) { int q = k + (j == 0 ? -1 : j == 1 ? 1 : j == 2 ? -NW : NW); if (q < 0 || q >= far.Length || G_[q] == 0 || far[q] >= 0) continue; far[q] = far[k] + 1; Q_.Enqueue(q); } } }
            int n = Iz(at.z) * NW + Ix(at.x); if (far[n] < 0) return at; var best = at; for (int s = 0; s < 5; s++) { int m = n; for (int j = 0; j < 4; j++) { int q = n + (j == 0 ? -1 : j == 1 ? 1 : j == 2 ? -NW : NW); if (q >= 0 && q < far.Length && far[q] >= 0 && far[q] < far[m]) m = q; } if (m == n) break; var c = Mid(m); if (s > 0 && !See(at, c, .5f)) break; best = c; n = m; } return best;
        }

        // ---- who lives there ----
        static readonly WildK[] Kinds_ = { K("Goblin runt", "g", 6, .28f, 1.15f, 360, 38, 1, 3, 6.2f, 0, "a9b84a", "scrap 0.35 1", "gobtooth 0.2 1"), K("Tunnel digger", "g2", 7, .42f, 1.55f, 840, 84, 3, 7, 4.8f, 0, "a8764a", "scrap 0.6 2", "bar 0.2 1", "gobtooth 0.3 1"), K("Goblin knifer", "g", 7, .36f, 1.4f, 870, 102, 4, 9, 6.4f, 0, "6f93ad", "scrap 0.5 2", "gobtooth 0.45 1"), K("Goblin firepot", "g4", 7, .46f, 1.5f, 950, 106, 4, 9, 4.4f, 0, "c98d2e", "scrap 0.5 2", "gobtooth 0.35 1", "meat 0.4 1"), K("Goblin hexer", "g4", 8, .4f, 1.7f, 1370, 150, 6, 13, 4.2f, 150, "857a9c", "gobtooth 0.8 2", "scrap 0.4 1", "feather 0.7 3"), K("Goblin doorward", "g3", 7, .5f, 1.7f, 1470, 140, 5, 12, 3.6f, 220, "4f8a78", "scrap 0.95 3", "bar 0.35 1", "wood 0.6 2"), K("Chained brute", "g3", 8, .74f, 2.2f, 2800, 250, 10, 20, 4.6f, 290, "7d8f5c", "scrap 1 4", "bar 0.5 2", "gobtooth 0.9 2") };
        static WildK K(string n, string m, int lv, float r, float h, float hp, float xp, int m0, int m1, float v, float po, string coat, params string[] ld) { return new WildK { n = n, m = m, lv = lv, r = r, h = h, s = h / 1.3f, hp = (int)hp, xp = (int)xp, m0 = m0, m1 = m1, v = v, po = po, coat = "#" + coat, ld = ld, res = 1e8f, rm = 2.4f, wv = 1.1f, wd = 13, fs = 18, ag = 13, at = new WildAt[0] }; }
        static readonly WildK Ogre_ = K("Brogmar the Gatebreaker", "ogre", 9, 1.45f, 5.1f, 9000, 1300, 60, 95, 4.9f, 100, "728a58", "bar 1 4", "scrap 1 6", "gobtooth 1 3");
        /// one more small one, out of a corner of the hall
        public static void Runt(int i) { float a = i * 2.1f + UnityEngine.Random.value; var d = new Den { k = Kinds_[0], c = Hall + new Vector3(Mathf.Sin(a) * 17, 0, Mathf.Cos(a) * 17), extra = true }; here.Insert(0, d); Wild.Dens.Add(d); Wild.Wake(d); Fx.Dust(d.c, 12, 4); var g = d.f as Gob; if (g != null) g.Come(); }
        static List<Den> Folk2() { var L = new List<Den>(); var F = S.fo; for (int i = 0; i + 3 < F.Length; i += 4) { int k = (int)F[i]; var q = k < 7 ? Kinds_[k] : Wild.Kind(k == 7 ? "Red goblin" : k == 8 ? "Goblin spearman" : "Goblin bruiser"); L.Add(new Den { k = q, c = new Vector3(S.ox + F[i + 1], 0, S.oz + F[i + 2]), extra = true }); } if (S.boss.Length > 1) L.Add(new Den { k = Ogre_, c = new Vector3(S.ox + S.boss[0], 0, S.oz + S.boss[1]), extra = true }); return L; }

        // ---- his hall, and the bars that shut it ----
        static bool shutM; static Den ogre; static float glow; static float Gz { get { return S.oz + S.hall[4]; } } static Vector3 Hall { get { return new Vector3(S.ox + S.hall[0], 0, S.oz + S.hall[1]); } } static bool Won { get { return ogre != null && (ogre.f != null ? !ogre.f.Alive : ogre.back > 1e8f && step == 0 && fallen); } } static bool fallen;
        public static bool Shut { get { return Maze && shutM; } } public static void OgreFell() { fallen = true; glow = 0; Hud.Note("The gate falls open", 2.6f); }
        static void Enter2()
        {
            G_ = new byte[NW * ND]; for (int i = 0; i < G_.Length; i++) G_[i] = (byte)(S.grid[i] - '0'); far = null; shutM = fallen = false; glow = 0; ogre = null; S.doors[0].on = true; S.doors[0].o = 1; S.doors[0].was = true; S.doors[0].t = Geo.Put(KitMesh("Gate"), room.transform, Vector3.zero).transform; S.doors[0].t.GetComponent<Renderer>().sharedMaterial = Mats.Get("SpireRoom"); seen = new bool[NW * ND]; if (!sheet) { sheet = new Texture2D(NW * 4, ND * 4, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.HideAndDontSave }; } var c = new Color32[NW * ND * 16]; for (int i = 0; i < c.Length; i++) c[i] = Dark_; sheet.SetPixels32(c); sheet.Apply(false); seenK = -1;
            uses.Add(new Use { x = -S.hall[0], z = S.hall[1], r = 2.6f, t = () => fallen && glow > .9f ? "Step into the light: leave the tower" : null, f = Leave });
        }
        static void Play2(float dt)
        {
            farT += dt; var me = P; if (ogre == null && here != null && here.Count > 0) ogre = here[here.Count - 1]; var G = S.doors[0]; bool inside = me.pos.z > Gz + 4.2f && (me.pos - Hall).sqrMagnitude < 27 * 27; if (!shutM && !fallen && !me.down && inside && ogre != null && ogre.f != null && ogre.f.Alive) { shutM = true; G.on = false; Sfx.Play("boom", 1, .8f); Fight.Shake(.6f); Hud.Note("The gate slams shut", 2); Fx.Dust(new Vector3(S.ox + S.hall[3], 0, Gz), 24, 5); var o = ogre.f as Ogre; if (o != null) o.Wake(); } if (shutM && fallen) { shutM = false; G.on = true; }
            if (fallen) { glow = Mathf.Min(1, glow + dt / 3); var h = Hall; float T = Time.time; for (int i = 0; i < 3; i++) Fx.Ring(h + Vector3.up * (.05f + .02f * i), 1.5f - i * .35f, 1.62f - i * .35f, new Color(.45f, 1, .9f), .5f * glow, .8f * glow); Fx.Strip(h, h + Vector3.up * 5, 1.5f, 1.1f, new Color(.4f, 1, .9f), .25f * glow, 0); if (UnityEngine.Random.value < dt * 26) { float a = UnityEngine.Random.value * 6.28f; Fx.Burst(h + new Vector3(Mathf.Sin(a) * 1.7f, .1f, Mathf.Cos(a) * 1.7f), 1, new Color(.5f, 1, .9f), 1.2f, -1.5f, 1.2f); } }
            Seen();
        }

        // ---- the map that grows with every step ----
        static readonly Color32 Dark_ = new Color32(18, 24, 38, 255), Hall_ = new Color32(122, 63, 56, 255), Room_ = new Color32(141, 127, 105, 255), Lane_ = new Color32(95, 102, 112, 255), Edge_ = new Color32(233, 220, 188, 255); static bool[] seen; static int seenK; static Texture2D sheet;
        /// the sheet of what one has seen, and where on it one stands; it lies like the island's: north is up
        public static Texture2D MazeMap { get { return sheet; } } public static Vector2 MazeAt { get { var p = P.pos; return new Vector2((p.x - (S.ox - 92)) / 184f, (p.z - (S.oz - 8)) / 208f); } } public static Vector2 MazeSize(float reach) { return new Vector2(reach / 184f, reach / 208f); }
        static void Seen()
        {
            int i0 = Ix(P.pos.x), j0 = Iz(P.pos.z), k = j0 * NW + i0; if (k == seenK) return; seenK = k; bool more = false; for (int j = Mathf.Max(0, j0 - 7); j <= Mathf.Min(ND - 1, j0 + 7); j++) for (int i = Mathf.Max(0, i0 - 7); i <= Mathf.Min(NW - 1, i0 + 7); i++) { int q = j * NW + i; if (G_[q] == 0 || seen[q]) continue; var m = Mid(q); float d = new Vector2(m.x - P.pos.x, m.z - P.pos.z).magnitude; if (d < 27 && (d < 6 || See(P.pos, m))) { seen[q] = true; more = true; } } if (!more) return;
            for (int j = 0; j < ND; j++) for (int i = 0; i < NW; i++) { int q = j * NW + i; if (!seen[q]) continue; var c = G_[q] == 3 ? Hall_ : G_[q] == 2 ? Room_ : Lane_; for (int v = 0; v < 4; v++) for (int u = 0; u < 4; u++) { bool e = u == 0 && (i == 0 || G_[q - 1] == 0) || u == 3 && (i == NW - 1 || G_[q + 1] == 0) || v == 0 && (j == 0 || G_[q - NW] == 0) || v == 3 && (j == ND - 1 || G_[q + NW] == 0); sheet.SetPixel((NW - 1 - i) * 4 + 3 - u, j * 4 + v, e ? Edge_ : c); } } sheet.Apply(false);
        }
        // what a chest in there holds
        static void Fill(ChestD c) { var R = new System.Random(); c.m = R.Next(45, 120); var I = new List<string> { new[] { "tonic 2", "elixir 1", "bar 2", "scrap 5", "stew 2" }[R.Next(5)] }; if (R.NextDouble() < .5) I.Add(new[] { "elixir 1", "gobtooth 3", "bar 1", "moonwort 2" }[R.Next(4)]); c.it = I.ToArray(); c.L = R.NextDouble() < .45 ? new[] { Gear.Code(R.Next(6), 24 + R.Next(5)) } : new int[0]; }
    }

    // ---- Brogmar the Gatebreaker: he sleeps in his hall until somebody walks in ----
    public class Ogre : Foe
    {
        readonly WildK k; readonly Den den; bool up; public override int Lv { get { return k.lv; } } float rocks = 9, song, leash; int calls; public override bool Hunting { get { return up && Alive; } } static KindD shape;
        static KindD Shape(WildK k) { if (shape != null) return shape; shape = JsonUtility.FromJson<KindD>(JsonUtility.ToJson(DB.Kinds["boss"])); shape.s = k.h / 1.95f; shape.r = k.r; shape.sp = 3.4f; return shape; }
        public Ogre(Den d, Vector3 at) : base("boss", Shape(d.k), at, "tw_brogmar") { den = d; k = d.k; hp = max = k.hp * Life; name = k.n; boss = true; reach = 1.75f; a = Mathf.PI; st = "move"; paid = () => { Cave.OgreFell(); Wild.Pay(den, this); if (Menus.On) { Quests.Do("kill", "ogre"); if (UnityEngine.Random.value < .2f && Bag.Class == "blade") Bag.Give(Gear.Code(7, 59), true); if (UnityEngine.Random.value < .3f) Bag.Give(Gear.Code(5, 40), true); } }; }
        public void Wake() { if (up) return; up = true; Sfx.Play("roar", 1, .7f, pos); Fight.Shake(1); Fx.Shock(pos, 8, Fx.Fire, .8f); st = "roar"; t = 0; Fight.Later(1.2f, () => Hud.Note("Brogmar the Gatebreaker", 2.6f)); }
        public override void Tick(float dt)
        {
            power = Zones.Blow(k) * 1.5f; var P = Fight.P; if (!up && Alive) { clock += dt; hp = max; var o = (float[])d.stand.Clone(); float s = Mathf.Sin(clock * 1.1f); o[1] = -.62f; o[4] = .75f + .05f * s; o[7] = .55f + .04f * s; o[19] = o[23] = -1.35f; o[20] = o[24] = 1.7f; Game.I.Keep(ref pos); rig.Set(pos, a, o, 5, dt); if (UnityEngine.Random.value < dt * .5f) Fx.Dot(pos + Vector3.up * 3.4f, .1f, Fx.White, .4f); return; }
            if (Alive && P.down) { leash += dt; if (leash > 3) { up = false; st = "move"; hp = max; rage = false; phase = 1; calls = 0; pos = den.c; leash = 0; Hazard.All.Clear(); return; } } else leash = 0;
            // stones out of the roof, a call for the small ones
            if (Alive && st != "stun" && st != "roar" && (rocks -= dt) < 0) { rocks = phase > 2 ? 9 : 14; int n = phase > 2 ? 7 : phase > 1 ? 5 : 3; Sfx.Play("roar", .7f, .8f, pos); for (int i = 0; i < n; i++) { float w = UnityEngine.Random.value * 6.28f, q = i == 0 ? 0 : UnityEngine.Random.Range(2.4f, 8); var at = P.pos + new Vector3(Mathf.Sin(w) * q, 0, Mathf.Cos(w) * q); Fight.Later(i * .16f, () => { if (Alive && !Cave.Stone(at)) Hazard.Circle(at, 1.9f, 1.25f, 14 * power, true); }); } }
            if (Alive && calls < phase - 1) { calls++; Hud.Note("He bangs his club on the stones. Something small answers", 2.4f); for (int i = 0; i < 2 + calls; i++) Cave.Runt(i); } base.Tick(dt);
        }
    }
}
