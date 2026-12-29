// A house of one's own: which houses there are, whose they are, what stands in them. The furniture comes from Resources/SpireRooms/furn.bytes. Decorating itself is in Nest.cs.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Text;
using UnityEngine;
using UnityEngine.Rendering;

namespace SpireTest
{
    [Serializable] public class HouseS { public int d, w, f; public string sign = ""; public bool shop; public string[] L = new string[0], goods = new string[0], log = new string[0], plans = new string[3]; public int till; public long t; }
    [Serializable] public class PieceD { public string n, k; public int cat, p, b, tint, tl, v, i, c, cv, at; public float w, d, h, y, s; public float[] q, l; public string[] x; }
    [Serializable] public class PieceFile { public string[] cats; public PieceD[] p; }
    /// a piece that stands somewhere: place on the plan of the house, height, turn, colour. area: 0 the living room, 1 the hall, 2 the gallery
    public class Put { public int k, v, area, wall = -1; public float x, z, y, a; public GameObject g; public Put on; public Put Copy() { return new Put { k = k, v = v, area = area, wall = wall, x = x, z = z, y = y, a = a }; } }

    public static class Home
    {
        // ---- the houses of the city ----
        public class Lot { public int room, price; public string n, t; public bool guild; }
        public static readonly Lot[] Lots = { new Lot { room = 31, price = 2600, n = "Rosewall House", t = "The smallest house on the square, and the easiest to heat." }, new Lot { room = 30, price = 4500, n = "Fountain House", t = "Three floors under a steep roof, right by the fountain." }, new Lot { room = 29, price = 5200, n = "Lamplighter House", t = "A tall house on the square, with a balcony and windows on every floor." } };
        // the houses of the other towns are sold at their doors
        static Lot[] far; static readonly string[] Size = { "A bed, a table and a warm hearth.", "Room for guests, or for a proper shop.", "Two rows of windows and a hearth you could roast an ox in.", "Room for the whole company, and for what it brings home.", "Three rows of tables and an echo." }; public static Lot[] Far { get { if (far == null) far = Array.ConvertAll(Towns.Lots, q => new Lot { room = q.room, price = q.price, n = q.n, guild = q.g > 0, t = "In " + (q.town == "ThreeWays" ? "the Three Ways" : q.town) + ". " + Size[Mathf.Clamp(q.s, 0, 4)] }); return far; } }
        public static Lot LotOf(int room) { return Array.Find(Lots, l => l.room == room) ?? Array.Find(Far, l => l.room == room); } public static HouseS Mine(int room) { return Array.Find(Bag.Me.hs, h => h.d == room); } public const int Most = 2, Places = 120;
        public static string Buy(int room) { var l = LotOf(room); if (l == null || Mine(room) != null) return "This house is yours already"; if (Bag.Me.hs.Length >= Most) return "Two houses are enough for one hero"; if (!Bag.Pay(l.price)) return "You need " + l.price + " marks"; Bag.Me.hs = Bag.Add(Bag.Me.hs, new HouseS { d = room, t = Now }); Bag.Save(); return ""; }
        public static void Sell(int room) { var h = Mine(room); if (h == null) return; foreach (var s in h.L) { var p = Read(s); if (p != null) Store(p.k, 1); } foreach (var g in h.goods) { string k; int n, m; Good(g, out k, out n, out m); Bag.Put(k, n); } int i = Array.IndexOf(Bag.Me.hs, h); Bag.Me.hs = Bag.Cut(Bag.Me.hs, i); Bag.Marks(LotOf(room).price / 2 + h.till); Bag.Save(); }
        public static long Now { get { return DateTimeOffset.UtcNow.ToUnixTimeSeconds(); } }

        // ---- the furniture ----
        public static PieceD[] P; public static string[] Cats; static byte[] raw; static int body; static readonly Dictionary<int, Mesh> made = new Dictionary<int, Mesh>();
        public static void Load()
        {
            if (P != null) return; var t = Resources.Load<TextAsset>("SpireRooms/furn"); if (!t) { P = new PieceD[0]; Cats = new string[0]; return; } using (var o = new MemoryStream()) { using (var g = new GZipStream(new MemoryStream(t.bytes), CompressionMode.Decompress)) g.CopyTo(o); raw = o.ToArray(); } int n = BitConverter.ToInt32(raw, 0); var f = JsonUtility.FromJson<PieceFile>(Encoding.UTF8.GetString(raw, 4, n)); body = 4 + n; P = f.p; Cats = f.cats; Resources.UnloadAsset(t);
            // the words of the old list
            MD.Load(); foreach (var q in P) if (q.cat >= 0) { var o = Array.Find(MD.F.furn, z => z.n == q.n); if (o != null) q.p = o.b; }
        }
        public static int Find(string n) { Load(); return Array.FindIndex(P, q => q.n == n); }
        // in the store: numbers from 1000 on are pieces of this list, smaller ones come from the first counters
        public static int Have(int k) { Load(); int c = 0; int old = Array.FindIndex(MD.F.furn, q => q.n == P[k].n); foreach (int v in Bag.Me.furn) if (v == 1000 + k || v == old && old >= 0) c++; return c; }
        public static void Store(int k, int n) { Load(); if (n > 0) for (int i = 0; i < n; i++) Bag.Me.furn = Bag.Add(Bag.Me.furn, 1000 + k); else for (int j = 0; j < -n; j++) { int i = Array.IndexOf(Bag.Me.furn, 1000 + k); if (i < 0) i = Array.IndexOf(Bag.Me.furn, Array.FindIndex(MD.F.furn, q => q.n == P[k].n)); if (i >= 0) Bag.Me.furn = Bag.Cut(Bag.Me.furn, i); } }
        static readonly VertexAttributeDescriptor[] Row = { new VertexAttributeDescriptor(VertexAttribute.Position, VertexAttributeFormat.Float32, 3), new VertexAttributeDescriptor(VertexAttribute.Normal, VertexAttributeFormat.SNorm8, 4), new VertexAttributeDescriptor(VertexAttribute.Color, VertexAttributeFormat.UNorm8, 4), new VertexAttributeDescriptor(VertexAttribute.TexCoord0, VertexAttributeFormat.UNorm8, 4), new VertexAttributeDescriptor(VertexAttribute.TexCoord1, VertexAttributeFormat.UNorm8, 4) };
        public static Mesh Shape(int k, int v)
        {
            Load(); var q = P[k]; v = q.cv > 0 ? v % q.cv : 0; int id = k * 16 + v; Mesh m; if (made.TryGetValue(id, out m) && m) return m; int n = q.v, o = body + q.at, No = o + n * 12, Ci = No + n * 4, Ao = Ci + n * 2, G = Ao + n, Pa = G + n, X = Pa + q.c * q.cv * 3; var b = new byte[n * 28]; var I = new int[q.i]; Buffer.BlockCopy(raw, X, I, 0, q.i * 4);
            for (int i = 0; i < n; i++)
            {
                int w = i * 28, c = Pa + (raw[Ci + i * 2] | raw[Ci + i * 2 + 1] << 8) * q.cv * 3 + v * 3; Buffer.BlockCopy(raw, o + i * 12, b, w, 12); Buffer.BlockCopy(raw, No + i * 4, b, w + 12, 4); byte r = raw[c], g = raw[c + 1], l = raw[c + 2]; b[w + 16] = r; b[w + 17] = g; b[w + 18] = l; b[w + 19] = (byte)(Stuff(r / 255f, g / 255f, l / 255f) * 50);
                float a = raw[Ao + i] / 255f, e = .32f + .68f * a; b[w + 20] = (byte)Mathf.Min(255, (.56f * e + .05f * (1 - a)) * 127); b[w + 21] = (byte)Mathf.Min(255, (.50f * e + .04f * (1 - a)) * 127); b[w + 22] = (byte)Mathf.Min(255, (.52f * e + .08f * (1 - a)) * 127); b[w + 24] = raw[G + i];
            }
            m = new Mesh { name = q.n, indexFormat = IndexFormat.UInt32 }; m.SetVertexBufferParams(n, Row); m.SetVertexBufferData(b, 0, 0, b.Length, 0, MeshUpdateFlags.DontRecalculateBounds | MeshUpdateFlags.DontValidateIndices); m.SetIndices(I, MeshTopology.Triangles, 0, true); m.RecalculateBounds(); made[id] = m; return m;
        }
        // wood, stone, metal or cloth, by its colour: the same rule as for the rooms
        static int Stuff(float r, float g, float b) { float x = Mathf.Max(r, Mathf.Max(g, b)), n = Mathf.Min(r, Mathf.Min(g, b)), s = (x - n) / Mathf.Max(x, 1e-6f); if (r > .75f && g > .5f && b < .42f) return 3; if (r > g * 1.12f && g > b * 1.08f && s > .28f && x < .78f) return 1; if (s < .25f && x <= .35f) return 3; if (s < .17f && x > .35f) return 2; return 0; }

        // ---- a plan as words: piece x z y turn colour area wall ----
        static readonly CultureInfo Inv = CultureInfo.InvariantCulture;
        public static string Write(Put p) { return string.Format(Inv, "{0} {1:0.###} {2:0.###} {3:0.###} {4:0.##} {5} {6} {7}", P[p.k].n.Replace(' ', '_'), p.x, p.z, p.y, p.a * Mathf.Rad2Deg, p.v, p.area, p.wall); }
        public static Put Read(string s) { Load(); var q = s.Split(' '); if (q.Length < 8) return null; int k = Find(q[0].Replace('_', ' ')); float x, z, y, a; int v, r, w; if (k < 0 || P[k].cat < 0 || !float.TryParse(q[1], NumberStyles.Float, Inv, out x) || !float.TryParse(q[2], NumberStyles.Float, Inv, out z) || !float.TryParse(q[3], NumberStyles.Float, Inv, out y) || !float.TryParse(q[4], NumberStyles.Float, Inv, out a) || !int.TryParse(q[5], out v) || !int.TryParse(q[6], out r) || !int.TryParse(q[7], out w)) return null; return new Put { k = k, x = x, z = z, y = y, a = a * Mathf.Deg2Rad, v = Mathf.Clamp(v, 0, 7), area = Mathf.Clamp(r, 0, 2), wall = Mathf.Clamp(w, -1, 3) }; }

        // ---- walls and floors ----
        public class Paper { public string n; public int p, k; public string c, b, d; }
        public static readonly Paper[] Walls = { new Paper { n = "Lime plaster", p = 0, k = 0, c = "#efe0c0", b = "#efe0c0", d = "#8a5c3a" }, new Paper { n = "Sage plaster", p = 60, k = 0, c = "#b9cba4", b = "#b9cba4", d = "#7a5236" }, new Paper { n = "Dusky rose", p = 60, k = 0, c = "#e3b3a4", b = "#e3b3a4", d = "#efe3cb" }, new Paper { n = "Harbour blue", p = 60, k = 0, c = "#9fc3cf", b = "#9fc3cf", d = "#efe3cb" }, new Paper { n = "Ochre plaster", p = 60, k = 0, c = "#e6bb6c", b = "#e6bb6c", d = "#6b4630" }, new Paper { n = "Pine boards", p = 110, k = 4, c = "#c9965c", b = "#b9854e", d = "#8a5c3a" }, new Paper { n = "Cream stripes", p = 160, k = 1, c = "#f0e2c4", b = "#d9b98c", d = "#8a5c3a" }, new Paper { n = "Teal stripes", p = 160, k = 1, c = "#4f9698", b = "#79b5af", d = "#efe3cb" }, new Paper { n = "Small flowers", p = 220, k = 2, c = "#ead9e0", b = "#c86f8c", d = "#efe3cb" }, new Paper { n = "Evening lozenges", p = 260, k = 3, c = "#5a5a8c", b = "#e0b45c", d = "#4c3530" }, new Paper { n = "Forest stripes", p = 180, k = 1, c = "#4d6b52", b = "#5f8062", d = "#6b4630" }, new Paper { n = "Night stars", p = 280, k = 5, c = "#2f3a5e", b = "#f0d48a", d = "#4c3530" } };
        public static readonly Paper[] Floors = { new Paper { n = "Oak boards", p = 0, k = 0, c = "#b98a58", b = "#a67a4c" }, new Paper { n = "Dark boards", p = 80, k = 0, c = "#7f573b", b = "#6d4a32" }, new Paper { n = "Flagstones", p = 80, k = 1, c = "#b3aa98", b = "#a39a88" }, new Paper { n = "Terracotta tiles", p = 120, k = 2, c = "#c97a52", b = "#b86a46" }, new Paper { n = "Chequered tiles", p = 200, k = 2, c = "#e9dcc4", b = "#4e7f86" }, new Paper { n = "Herringbone", p = 240, k = 3, c = "#b27c4a", b = "#9c6a3e" }, new Paper { n = "White boards", p = 120, k = 0, c = "#dcd0b8", b = "#cfc2a8" }, new Paper { n = "Rose tiles", p = 220, k = 2, c = "#f0dcd0", b = "#c98a94" } };
        static Vector4 Hex(string s, float k) { Color c; ColorUtility.TryParseHtmlString(s, out c); return new Vector4(c.r, c.g, c.b, k); }
        public static void Paint(int w, int f) { var a = Walls[Mathf.Clamp(w, 0, Walls.Length - 1)]; var b = Floors[Mathf.Clamp(f, 0, Floors.Length - 1)]; Shader.SetGlobalVector("_SpireHomeC", Hex(a.c, a.k)); Shader.SetGlobalVector("_SpireHomeB", Hex(a.b, 0)); Shader.SetGlobalVector("_SpireHomeD", Hex(a.d, 0)); Shader.SetGlobalVector("_SpireFloorC", Hex(b.c, b.k)); Shader.SetGlobalVector("_SpireFloorB", Hex(b.b, 0)); }

        // ---- a shop in one's own house: goods with a price, and people who come while one is away ----
        public static void Good(string s, out string k, out int n, out int price) { var q = s.Split('*'); k = q[0]; n = q.Length > 1 ? int.Parse(q[1]) : 1; price = q.Length > 2 ? int.Parse(q[2]) : 1; }
        static readonly string[] Names = { "Brannoch", "Sefa", "Tolliver", "Maribel", "Odo", "Yarrow", "Petra", "Hesper", "Corwen", "Linnet", "Bastian", "Imogen", "Wendel", "Asha", "a traveller", "a guard of the gate" };
        public static int Slots(HouseS h) { int n = 0; foreach (var s in h.L) { var p = Read(s); if (p != null) n += SlotsOf(P[p.k].n); } return Mathf.Min(24, n); } static int SlotsOf(string n) { switch (n) { case "Shop counter": return 3; case "Display table": return 3; case "Display shelves": return 6; case "Table with samples": return 3; case "Store shelves": return 4; case "Rail of clothes": return 2; case "Shelves of bread": return 3; } return 0; }
        /// one customer: looks at one thing, and buys it if the price is fair. Says what was bought
        public static string Visit(HouseS h, System.Random R) { if (!h.shop || h.goods.Length == 0) return null; int i = R.Next(h.goods.Length); string k; int n, m; Good(h.goods[i], out k, out n, out m); var it = MD.Item(k); if (it == null) return null; double fair = Mathf.Max(1, it.v) * 2.2, want = fair / Mathf.Max(1, m); if (R.NextDouble() > Math.Min(.9, want * want * .5)) return null; n--; h.till += m; if (n <= 0) h.goods = Bag.Cut(h.goods, i); else h.goods[i] = k + "*" + n + "*" + m; string s = Names[R.Next(Names.Length)] + " bought " + it.n.ToLower() + " for " + m; var log = new List<string>(h.log) { s }; if (log.Count > 6) log.RemoveAt(0); h.log = log.ToArray(); return s; }
        /// what happened while nobody was looking: a customer every twelve minutes, forty at most
        public static int Away(HouseS h) { if (h.t <= 0) h.t = Now; int c = (int)Math.Min(40, (Now - h.t) / 720), sold = 0; if (c > 0) { var R = new System.Random((int)(h.t % 100000) + h.d); for (int i = 0; i < c; i++) if (Visit(h, R) != null) sold++; h.t = Now; } return sold; }
    }
}
