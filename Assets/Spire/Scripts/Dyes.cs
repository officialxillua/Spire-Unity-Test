// Dyes for armour and outfits. An outfit has up to ten spots (top, sleeves, legs, skirts, cape, collar, belt, trim, details, leather, boots, gloves, metal, stones, headpiece), and every spot takes one of thirty colours.
//
// Where the spots are: every piece of cloth, leather or metal gets a seat when the outfit is read (Seat below, by the bones it is bound to), and the colours of the paint divide the seats further
// (Resources/SpireWear/dyes.txt, made by Editor/SpireDyeSpots.cs, menu Spire > Find the dye spots). An outfit that is not in that list still has the spots of its shape.
// What is dyed: BagS.dy keeps it, for each outfit by its name, apart from the numbers of the gear. In the figure it travels behind the six numbers of what is worn: Rig.Outfit is then 12 long,
// three numbers for the outfit and three for the headpiece, five bits a spot. SpireWear.shader recolours the paint out of a small table (On below); whoever is not dyed has none.
// The one dye of a piece from the older versions (Gear.Dye) still counts: it is the colour of the main cloth, until something is chosen at the tailor's.
using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

namespace SpireTest
{
    public static class Dyes
    {
        // ---- the colours ----
        public const int Count = 30, Metals = 26, Kinds = 16, More = 6, Long = 12; const int Old = 10;
        static readonly string[] names = { "Snow", "Ash", "Slate", "Soot", "Umber", "Sand", "Rose", "Coral", "Wine", "Moss", "Mint", "Sky", "Midnight", "Violet", "Lilac", "Gold", "Silver", "Bronze", "Copper", "Blackened" }, hex = { "#f6f4ee", "#9a9ca3", "#56606e", "#1f1e24", "#4c3226", "#cdb083", "#e58fa6", "#ee6f57", "#64192f", "#76843a", "#8fd0b0", "#86c0e6", "#1c2a4a", "#7a4fc0", "#b9a2de", "#e6b245", "#c3cad3", "#9a6a3c", "#c9744a", "#3a3c46" };
        /// 1 to 10 are the dyes there always were (menus.json), then fifteen more, and from Metals on the finishes of metal. 0: as it was made
        public static string Name(int c) { MD.Load(); return c < 1 || c > Count ? "As made" : c <= Old ? MD.F.dyeNames[c - 1] : names[c - Old - 1]; }
        public static Color Of(int c) { MD.Load(); return c < 1 || c > Count ? Color.white : Looks.Hex(c <= Old ? MD.F.dyes[c - 1] : hex[c - Old - 1]); }
        public static readonly string[] Spot = { "Top", "Sleeves", "Legs", "Skirts", "Cape", "Collar", "Belt", "Trim", "Details", "Leather", "Boots", "Gloves", "Metal", "Second metal", "Stones", "Headpiece" }; public const int Crown = 15;

        // ---- the spots of an outfit ----
        /// kinds: which of Spot it has, in the order of the page. made: how each looks undyed. main: those that are of the main cloth. crown: those that are seen on the headpiece
        public class Spots { public int[] kinds; public Color[] made; public bool[] main, crown; public int[] of; public Vector4[] key; public byte[] can; public const int Cells = 80, Each = 8; }
        static Dictionary<string, Spots> all; static readonly Dictionary<string, Spots> thought = new Dictionary<string, Spots>();
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void Begin() { all = null; thought.Clear(); tables.Clear(); last = null; shown = null; lastDy = null; lastCls = ""; }
        /// the spots of an outfit for one of the two bodies. null: it cannot be dyed
        public static Spots Get(string id, bool fem)
        {
            if (string.IsNullOrEmpty(id) || id == "under") return null; if (all == null) { all = new Dictionary<string, Spots>(); var t = Resources.Load<TextAsset>("SpireWear/dyes"); if (t) foreach (var l in t.text.Split('\n')) try { Read(l.Trim()); } catch (Exception e) { Debug.LogException(e); } }
            Spots s; string k = id + (fem ? "_f" : "_m"); if (all.TryGetValue(k, out s) || thought.TryGetValue(k, out s)) return s; return thought[k] = Think(WearData.Get(id, fem));
        }
        static void Read(string l)
        {
            var q = l.Split('|'); if (q.Length < 4 || l[0] == '#') return; var s = new Spots(); var a = q[1].Split(' '); int n = a.Length; s.kinds = new int[n]; s.made = new Color[n]; s.main = new bool[n]; s.crown = new bool[n]; for (int i = 0; i < n; i++) { int c = a[i].IndexOf(':'); s.main[i] = a[i][c - 1] == '*'; s.kinds[i] = int.Parse(a[i].Substring(0, s.main[i] ? c - 1 : c), CultureInfo.InvariantCulture); s.made[i] = Hex(a[i].Substring(c + 1)); }
            a = q[2].Split(' '); s.of = new int[a.Length]; s.key = new Vector4[a.Length]; for (int i = 0; i < a.Length; i++) { var p = a[i].Split(':'); var c = Hex(p[1]); s.of[i] = int.Parse(p[0], CultureInfo.InvariantCulture); s.key[i] = new Vector4(c.r, c.g, c.b, int.Parse(p[2], CultureInfo.InvariantCulture) / 100f); }
            s.can = new byte[Spots.Cells * Spots.Each]; foreach (var w in q[3].Split(' ')) { int c = w.IndexOf(':'), at = int.Parse(w.Substring(0, c), CultureInfo.InvariantCulture); var p = w.Substring(c + 1).Split(','); for (int i = 0; i < p.Length && i < Spots.Each; i++) { int k = int.Parse(p[i], CultureInfo.InvariantCulture); s.can[at * Spots.Each + i] = (byte)(k + 1); if (at < 8) s.crown[s.of[k]] = true; } } all[q[0]] = s;
        }
        static Color Hex(string s) { int v = int.Parse(s, NumberStyles.HexNumber, CultureInfo.InvariantCulture); return new Color((v >> 16) / 255f, (v >> 8 & 255) / 255f, (v & 255) / 255f); }
        // an outfit nobody has looked at yet: its spots out of the shape alone, without the paint
        static Spots Think(WearData d)
        {
            if (d == null) return null; int[] own = { Crown, 0, 1, 2, 3, 4, 10, 11, 6, 5 }; var at = new int[Kinds]; for (int i = 0; i < Kinds; i++) at[i] = -1; var has = new bool[Spots.Cells]; foreach (var u in d.uv) { int z = (int)(u.z + .5f), c = z / 32 * 8 + (z & 7); if (c < Spots.Cells) has[c] = true; }
            var K = new List<int>(); Func<int, int> kind = c => { int m = c & 7, s = c >> 3; return m == 2 ? 12 : m == 4 ? 14 : m == 1 && s != 0 && s != 6 && s != 7 && s != 8 ? 9 : own[Mathf.Min(9, s)]; }; for (int k = 0; k < Kinds; k++) { bool on = false; for (int c = 0; c < Spots.Cells; c++) on |= has[c] && kind(c) == k; if (on && K.Count < 10) { at[k] = K.Count; K.Add(k); } }
            int n = K.Count; if (n == 0) return null; var o = new Spots { kinds = K.ToArray(), made = new Color[n], main = new bool[n], crown = new bool[n], of = new int[n], key = new Vector4[n], can = new byte[Spots.Cells * Spots.Each] }; for (int i = 0; i < n; i++) { o.made[i] = new Color(.6f, .6f, .6f); o.main[i] = K[i] < 7; o.of[i] = i; o.key[i] = new Vector4(.5f, .5f, .5f, .5f); } for (int c = 0; c < Spots.Cells; c++) if (has[c]) { int k = at[kind(c)]; if (k < 0) k = 0; o.can[c * Spots.Each] = (byte)(k + 1); if (c < 8) o.crown[k] = true; } return o;
        }

        // ---- the seats: written into the paint coordinates (z), 32 for each. The outfit looks the same with them ----
        const int Head = 0, Top = 1, Sleeve = 2, Leg = 3, Hang = 4, Cape = 5, Boot = 6, Glove = 7, Belt = 8, Collar = 9;
        enum Bit { Head, Neck, Chest, Hips, UpArm, LowArm, Hand, UpLeg, LowLeg, Foot }
        static Bit Of(string s) { if (s.EndsWith("Head", StringComparison.Ordinal)) return Bit.Head; if (s == "Neck") return Bit.Neck; if (s.EndsWith("UpperLeg", StringComparison.Ordinal)) return Bit.UpLeg; if (s.EndsWith("LowerLeg", StringComparison.Ordinal)) return Bit.LowLeg; if (s.EndsWith("Foot", StringComparison.Ordinal) || s.EndsWith("Toes", StringComparison.Ordinal)) return Bit.Foot; if (s.EndsWith("UpperArm", StringComparison.Ordinal) || s.EndsWith("Shoulder", StringComparison.Ordinal)) return Bit.UpArm; if (s.EndsWith("LowerArm", StringComparison.Ordinal)) return Bit.LowArm; if (s.StartsWith("Left", StringComparison.Ordinal) || s.StartsWith("Right", StringComparison.Ordinal)) return s.EndsWith("Eye", StringComparison.Ordinal) ? Bit.Head : Bit.Hand; return s == "Hips" ? Bit.Hips : s == "Spine" || s.EndsWith("Chest", StringComparison.Ordinal) ? Bit.Chest : Bit.Head; }
        /// which seat every triangle has. Pieces that hang together are one: where most of it is bound tells what it is
        public static int[] Seats(WearData d, string[] bones)
        {
            int nt = d.tri.Length / 3, nw = d.nw; var up = new int[nw]; for (int i = 0; i < nw; i++) up[i] = i; Func<int, int> top = i => { while (up[i] != i) i = up[i] = up[up[i]]; return i; };
            for (int t = 0; t < nt; t++) { int a = top(d.weld[d.tri[t * 3]]); up[top(d.weld[d.tri[t * 3 + 1]])] = a; up[top(d.weld[d.tri[t * 3 + 2]])] = a; }
            var bit = new Bit[bones.Length]; for (int i = 0; i < bit.Length; i++) bit[i] = Of(bones[i]); const int F = 18; var id = new int[nw]; int n = 0; for (int i = 0; i < nw; i++) id[i] = top(i) == i ? n++ : -1; var s = new float[n * F]; var lo = new float[n]; var hi = new float[n]; for (int i = 0; i < n; i++) { lo[i] = 9; hi[i] = -9; }
            var part = new int[nt]; for (int p = 0; p < d.parts.Length; p++) for (int t = d.parts[p].from / 3; t < (d.parts[p].from + d.parts[p].n) / 3; t++) part[t] = p; var named = new int[n];
            for (int t = 0; t < nt; t++)
            {
                int a = d.weld[d.tri[t * 3]], b = d.weld[d.tri[t * 3 + 1]], c = d.weld[d.tri[t * 3 + 2]], k = id[top(a)]; float A = Vector3.Cross(d.P[b] - d.P[a], d.P[c] - d.P[a]).magnitude * .5f; int z = (int)d.uv[d.tri[t * 3]].z % 32; s[k * F] += A; named[k] = part[t]; for (int q = 0; q < 3; q++) { int v = d.tri[t * 3 + q]; s[k * F + 1 + (int)bit[d.W[v].boneIndex0]] += A / 3; float y = d.P[d.weld[v]].y; if (y < lo[k]) lo[k] = y; if (y > hi[k]) hi[k] = y; int zz = (int)d.uv[v].z % 32; if (zz > 15) s[k * F + 11] += A / 3; else if (zz > 7) s[k * F + 12] += A / 3; } s[k * F + 13 + Math.Min(4, z & 7)] += A;
            }
            var seat = new int[n]; for (int k = 0; k < n; k++)
            {
                float A = Math.Max(1e-9f, s[k * F]); Func<Bit, float> r = b => s[k * F + 1 + (int)b] / A; float cape = s[k * F + 11] / A, hang = s[k * F + 12] / A, cloth = s[k * F + 13] / A, high = hi[k] - lo[k]; string nm = d.parts[named[k]].name; float arm = r(Bit.UpArm) + r(Bit.LowArm), leg = r(Bit.UpLeg) + r(Bit.LowLeg), trunk = r(Bit.Chest) + r(Bit.Hips);
                seat[k] = nm == "helmet" ? Head : nm.Contains("scarf") || nm.Contains("collar") ? Collar : nm.Contains("sash") || nm.Contains("belt") ? Belt : cape > .5f || nm == "cloak" ? Cape : hang > .30f ? Hang : r(Bit.Hand) > .30f ? Glove : r(Bit.Foot) > .15f ? Boot : r(Bit.LowLeg) > .5f ? (r(Bit.UpLeg) > .08f ? Leg : Boot) : r(Bit.LowArm) > .5f ? (r(Bit.UpArm) > .08f ? Sleeve : Glove) : arm > .5f ? Sleeve
                    : r(Bit.Head) + r(Bit.Neck) > .6f || lo[k] > 1.46f && high < .20f && r(Bit.UpArm) < .3f ? Collar : high < .16f && lo[k] > .92f && hi[k] < 1.28f && r(Bit.Hips) + r(Bit.UpLeg) + r(Bit.Chest) > .6f ? Belt : leg > .40f ? Leg : hi[k] < 1.10f && r(Bit.Hips) > .5f ? Leg : Top;
            }
            // what hangs down behind from the waist alone is the back of the skirt. A cape begins at the shoulders
            { bool cape = false; for (int k = 0; k < n; k++) if (seat[k] == Cape && hi[k] > 1.35f && lo[k] < 1.25f) cape = true; if (!cape) for (int k = 0; k < n; k++) if (seat[k] == Cape && hi[k] < 1.30f) seat[k] = Hang; }
            // a sleeve or a trouser leg that is cut at the elbow or the knee belongs together: the lower half touches the upper one
            {
                Func<Vector3, long> cell = p => ((long)Math.Floor(p.x * 80) + 4096) << 28 | ((long)Math.Floor(p.y * 80) + 4096) << 14 | ((long)Math.Floor(p.z * 80) + 4096); var near = new Dictionary<long, int>(); var n_ = new int[n]; var hit = new int[n]; for (int i = 0; i < nw; i++) { int k = id[top(i)]; if ((seat[k] == Sleeve || seat[k] == Leg) && s[k * F + 13] > s[k * F] * .5f) near[cell(d.P[i])] = seat[k]; }
                for (int i = 0; i < nw; i++) { int k = id[top(i)]; if (seat[k] != Glove && seat[k] != Boot || s[k * F + 13] < s[k * F] * .5f || s[k * F + 1 + (int)Bit.Hand] + s[k * F + 1 + (int)Bit.Foot] > s[k * F] * .22f) continue; n_[k]++; int w; if (near.TryGetValue(cell(d.P[i]), out w) && w == (seat[k] == Glove ? Sleeve : Leg)) hit[k]++; }
                for (int k = 0; k < n; k++) if (n_[k] > 0 && hit[k] > n_[k] * .06f) seat[k] = seat[k] == Glove ? Sleeve : Leg;
            }
            var o = new int[nt]; for (int t = 0; t < nt; t++) o[t] = seat[id[top(d.weld[d.tri[t * 3]])]]; return o;
        }
        /// called once for every outfit that is read, also beside the game: touches nothing but this one
        public static WearData Seat(WearData d, BodyData body) { var s = Seats(d, body.names); for (int t = 0; t < s.Length; t++) for (int k = 0; k < 3; k++) { int v = d.tri[t * 3 + k]; d.uv[v].z = d.uv[v].z % 32 + 32 * s[t]; } return d; }

        // ---- five bits for each spot, six spots in a number ----
        public static int Spot_(int[] w, int from, int kind) { return w == null || w.Length < Long ? 0 : w[from + kind / 6] >> kind % 6 * 5 & 31; }
        static void Set(int[] w, int from, int kind, int c) { int i = from + kind / 6, s = kind % 6 * 5; w[i] = w[i] & ~(31 << s) | c << s; }
        static bool None(int[] w) { for (int i = More; i < Long; i++) if (w[i] != 0) return false; return true; }

        // ---- what a hero has dyed, in his bag: "steel 0.12 4.7" is the steel armour, its top in Ash and its cape in Plum ----
        public static byte[] Kept(BagS b, string id)
        {
            var o = new byte[Kinds]; var l = b == null ? null : Line(b, id); if (l == null) return o; var q = l.Split(' '); for (int i = 1; i < q.Length; i++) { int p = q[i].IndexOf('.'), k, c; if (p > 0 && int.TryParse(q[i].Substring(0, p), out k) && int.TryParse(q[i].Substring(p + 1), out c) && k >= 0 && k < Kinds && c > 0 && c <= Count) o[k] = (byte)c; } return o;
        }
        static string Line(BagS b, string id) { if (b.dy != null) foreach (var l in b.dy) if (l != null && l.Length > id.Length && l[id.Length] == ' ' && l.StartsWith(id, StringComparison.Ordinal)) return l; return null; }
        public static bool Has(BagS b, string id) { return b != null && Line(b, id) != null; }
        public static void Keep(BagS b, string id, byte[] c)
        {
            var o = new List<string>(); if (b.dy != null) foreach (var l in b.dy) if (!string.IsNullOrEmpty(l) && !l.StartsWith(id + " ", StringComparison.Ordinal)) o.Add(l); string s = id; for (int k = 0; k < Kinds; k++) if (c != null && c[k] > 0) s += " " + k + "." + c[k]; if (s != id) o.Add(s); b.dy = o.ToArray();
        }

        /// what was chosen at the tailor's goes into the bag. The pieces get the old single dye too, where there is one like it, so that an older version still knows the colour of the main cloth
        public static void Store(BagS b, string id, int kind, byte[] c) { Keep(b, id, c); int d = Main(id, Fem, c); foreach (var L in new[] { b.w, b.e, b.c }) for (int i = 0; L != null && i < L.Length; i++) if (L[i] != 0 && Gear.Place(L[i]) < 6 && Gear.Kind(L[i]) == kind) L[i] = L[i] & ~15 | d; }
        public static int Main(string id, bool fem, byte[] c) { var s = Get(id, fem); if (s != null) for (int i = 0; i < s.kinds.Length; i++) if (s.main[i]) return c[s.kinds[i]] <= Old ? c[s.kinds[i]] : 0; return 0; }

        /// the outfit and the headpiece that are seen when this is worn
        public static void Seen(string cls, int[] w, out string body, out string head) { var g = Gowns.Of(cls, w); int bar = g.IndexOf('|'); body = bar < 0 ? g : g.Substring(0, bar); head = bar < 0 ? "" : g.Substring(bar + 1); }
        static readonly int[] First = { 1, 3, 5, 2, 4 };
        static int Leads(int[] w) { foreach (int s in First) if (s < w.Length && w[s] != 0) return s; return -1; }
        // the single dye of the older versions: the main cloth of the piece, and with it whatever is of the same cloth
        static void Before(int[] w, int[] o, string body, string head, bool fem, bool forBody, bool forHead)
        {
            int l = Leads(w), c = l < 0 ? 0 : Gear.Dye(w[l]); if (forBody && l >= 0) { var s = Get(body, fem); if (s != null) for (int i = 0; i < s.kinds.Length; i++) { int k = s.kinds[i]; if (!s.main[i] || k == Crown) continue; int p = k == 2 || k == 3 ? 3 : k == 4 ? 5 : 1, d = w[p] != 0 && Gear.Kind(w[p]) == Gear.Kind(w[l]) ? Gear.Dye(w[p]) : c; if (d > 0 && d <= Old) Set(o, More, k, d); } }
            if (forHead && w[0] != 0) { int d = Gear.Dye(w[0]); if (d > 0 && d <= Old) Set(o, More + 3, Crown, d); }
        }
        static int[] last; static string[] lastDy; static string lastCls = ""; static bool lastFem; static readonly int[] lastW = new int[6]; static BagS lastBag;
        static bool Fem { get { return Game.I == null || Game.I.female; } }
        /// what is worn, with its dyes behind it. Asked for in every picture: as long as nothing changes the answer is the one from before
        public static int[] With(string cls, int[] w) { return With(cls, w, Fem, Bag.Class == cls ? Bag.Me : null); }
        public static int[] With(string cls, int[] w, bool fem, BagS b)
        {
            if (w == null || w.Length != 6) return w; bool any = b != null && b.dy != null && b.dy.Length > 0; for (int i = 0; i < 6; i++) any |= Gear.Dye(w[i]) != 0; if (!any) return w; var dy = b == null ? null : b.dy;
            if (last != null && lastBag == b && lastDy == dy && lastCls == cls && lastFem == fem) { bool same = true; for (int i = 0; i < 6; i++) same &= lastW[i] == w[i]; if (same) return last; }
            var o = Make(cls, w, fem, b, null, null); Array.Copy(w, lastW, 6); lastBag = b; lastDy = dy; lastCls = cls; lastFem = fem; return last = o;
        }
        /// the same, with an outfit in colours that are only tried on
        public static int[] Tried(string cls, int[] w, bool fem, BagS b, string id, byte[] c) { return Make(cls, w, fem, b, id, c); }
        static int[] Make(string cls, int[] w, bool fem, BagS b, string id, byte[] c)
        {
            var o = new int[Long]; Array.Copy(w, o, 6); string body, head; Seen(cls, w, out body, out head); for (int part = 0; part < 2; part++) { string n = part == 0 ? body : head; if (n == "") continue; bool tried = c != null && n == id; if (tried || Has(b, n)) { var q = tried ? c : Kept(b, n); for (int k = 0; k < Kinds; k++) if (q[k] > 0) Set(o, More + part * 3, k, q[k]); } else Before(w, o, body, head, fem, part == 0, part == 1); } if (!None(o)) return o; var p = new int[6]; Array.Copy(w, p, 6); return p;
        }
        /// has he to be dressed anew? Other colours alone do not need that: they are put on here
        public static bool Changed(Rig r, string cls)
        {
            if (shown != null && Time.frameCount > shownAt + 2) { var f = shown; shown = null; Show(f, "", -1, 0); shown = null; } /* the page was closed while a spot shone */ int[] a = r.Outfit, b = Suit.Mine(cls); if (a == b) return false; if (a == null || b == null) return true; for (int i = 0; i < 6; i++) if (a[i] != b[i]) return true; bool same = a.Length == b.Length; if (same) for (int i = 6; i < a.Length; i++) same &= a[i] == b[i]; if (same) return false; r.Outfit = b; if (r.man != null) On(r.man, b); return false;
        }

        // ---- onto the figure ----
        static readonly int Table = Shader.PropertyToID("_Dyes"), Flag = Shader.PropertyToID("_Dyed"), Glow = Shader.PropertyToID("_DyeShow");
        public static void On(Figure f, int[] w)
        {
            if (f == null) return; bool fem = f.body.female; if (f.wear != null) Put(f.wear.skin.sharedMaterial, f.wear.d.id, fem, w, More); if (f.helm != null) Put(f.helm.skin.sharedMaterial, f.helm.h.d.id, fem, w, More + 3);
        }
        static void Put(Material m, string id, bool fem, int[] w, int from)
        {
            Texture2D t = null; if (w != null && w.Length >= Long && (w[from] | w[from + 1] | w[from + 2]) != 0) t = Read(id, fem, w[from], w[from + 1], w[from + 2]); if (t == null) { m.SetFloat(Flag, 0); return; } m.SetTexture(Table, t); m.SetFloat(Flag, 1);
        }
        /// lets one spot shine for a moment, so that one sees which it is. how: 0 to 1, none: 0
        static Figure shown; static int shownAt; public static void Show(Figure f, string id, int kind, float how)
        {
            if (f == null) return; shown = how > 0 ? f : null; shownAt = Time.frameCount; for (int part = 0; part < 2; part++) { var r = part == 0 ? f.wear != null ? f.wear.skin : null : f.helm != null ? f.helm.skin : null; if (r == null) continue; string n = part == 0 ? f.wear.d.id : f.helm.h.d.id; var m = r.sharedMaterial; int at = -1; var s = n == id ? Get(id, f.body.female) : null; if (s != null) at = Array.IndexOf(s.kinds, kind); m.SetVector(Glow, at < 0 || how <= 0 ? Vector4.zero : new Vector4(at + 1, how, 0, 0)); if (at >= 0 && how > 0 && m.GetFloat(Flag) < .5f) { m.SetTexture(Table, Read(id, f.body.female, 0, 0, 0)); m.SetFloat(Flag, 1); } }
        }
        // the table of one outfit in one set of colours: 80 wide and 4 high. Rows 0 and 1: which keys may lie on a seat and material (eight, as key + 1). Row 2: the keys, a colour of the paint and how light its cloth is.
        // Row 3: the dye of each key, and in a: twice its spot, and one more if it is dyed. Who wears the same in the same colours shares one
        static readonly Dictionary<Dress, Texture2D> tables = new Dictionary<Dress, Texture2D>(); struct Dress : IEquatable<Dress> { public string id; public bool fem; public int a, b, c; public bool Equals(Dress o) { return a == o.a && b == o.b && c == o.c && fem == o.fem && id == o.id; } public override int GetHashCode() { return ((id.GetHashCode() * 31 + a) * 31 + b) * 31 + c + (fem ? 7 : 0); } public override bool Equals(object o) { return o is Dress && Equals((Dress)o); } }
        static Texture2D Read(string id, bool fem, int a, int b, int c)
        {
            var k = new Dress { id = id, fem = fem, a = a, b = b, c = c }; Texture2D t; if (tables.TryGetValue(k, out t) && t) return t; var s = Get(id, fem); if (s == null) return null; if (tables.Count > 300) tables.Clear(); // those still worn stay with their wearers, the others go with the next clean-up of Unity
            t = new Texture2D(Spots.Cells, 4, TextureFormat.RGBAFloat, false, true) { name = "Dyes " + id, filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp }; t.SetPixels(Fill(s, new[] { a, b, c })); t.Apply(false, true); return tables[k] = t;
        }
        public static Color[] Fill(Spots s, int[] w)
        {
            const int W = Spots.Cells; var p = new Color[W * 4]; for (int i = 0; i < W; i++) { int o = i * Spots.Each; p[i] = new Color(s.can[o], s.can[o + 1], s.can[o + 2], s.can[o + 3]); p[W + i] = new Color(s.can[o + 4], s.can[o + 5], s.can[o + 6], s.can[o + 7]); }
            for (int i = 0; i < s.key.Length && i < W; i++) { var q = s.key[i]; p[2 * W + i] = new Color(q.x, q.y, q.z, q.w); int k = s.kinds[s.of[i]], c = w[k / 6] >> k % 6 * 5 & 31; var d = Of(c); p[3 * W + i] = new Color(d.r, d.g, d.b, s.of[i] * 2 + (c > 0 ? 1 : 0)); } return p;
        }

        // ---- to the others ----
        // The line between the players knows six numbers for what is worn, and old servers and old versions take no more. But of the five pieces of the body only one is seen, the one that leads: so the dyes go into the places of the
        // other four, as kinds no gear has (from 304 on), and into the four bits of the old dye. Older versions look at the leading piece and see the outfit undyed.
        const int Free = 304; const long Room_ = (512 - Free) * 16;
        public static string Send(string cls, int[] w, bool fem) { return string.Join(",", w == null || w.Length < Long ? w : Packed(cls, w, fem)); }
        public static int[] Packed(string cls, int[] w, bool fem)
        {
            var o = new int[6]; Array.Copy(w, o, 6); int l = Leads(w); string body, head; Seen(cls, w, out body, out head); int n; var L = Order(l, body, head, fem, w[0] != 0, out n); if (n == 0) return o; long v = 0; for (int i = n - 1; i >= 0; i--) v = v * 31 + (L[i] < 0 || L[i] == Crown ? Spot_(w, More + 3, Crown) : Spot_(w, More, L[i])); if (v == 0) return o;
            o[l] = o[l] & ~15 | (int)(v & 15); v >>= 4; if (o[0] != 0) { o[0] = o[0] & ~15 | (int)(v & 15); v >>= 4; } bool on = false; foreach (int s in First) { if (s == l) { on = true; continue; } if (!on) continue; int q = (int)(v % Room_); v /= Room_; o[s] = Gear.Code(s, Free + q / 16, q % 16); } return o;
        }
        /// what came from another player, with the dyes at their place again
        public static int[] Heard(string cls, int[] w, bool fem)
        {
            if (w == null || w.Length != 6) return w; int l = Leads(w); bool on = false, ours = false; foreach (int s in First) { if (s == l) { on = true; continue; } if (on && w[s] != 0 && Gear.Kind(w[s]) >= Free) ours = true; } if (!ours) return Make(cls, w, fem, null, null, null);
            var o = new int[Long]; Array.Copy(w, o, 6); long v = 0, by = 1; on = false; foreach (int s in First) { if (s == l) { on = true; continue; } if (!on) continue; int k = Gear.Kind(w[s]); if (k < Free) return Make(cls, w, fem, null, null, null); v += by * ((k - Free) * 16 + Gear.Dye(w[s])); by *= Room_; o[s] = 0; }
            if (w[0] != 0) { v = v << 4 | (long)(uint)Gear.Dye(w[0]); o[0] &= ~15; } v = v << 4 | (long)(uint)Gear.Dye(w[l]); o[l] &= ~15; string body, head; Seen(cls, o, out body, out head); int n; var L = Order(l, body, head, fem, w[0] != 0, out n); for (int i = 0; i < n; i++) { int c = (int)(v % 31); v /= 31; if (L[i] < 0) Set(o, More + 3, Crown, c); else { Set(o, More, L[i], c); if (head == body) Set(o, More + 3, L[i], c); } } return o;
        }
        // which spots go along, and in which order: those of the outfit, and of a headpiece from another set its own colour (~kind). As many as there is room for
        static int[] Order(int l, string body, string head, bool fem, bool capped, out int n)
        {
            var o = new int[12]; n = 0; if (l < 0) return o; int free = 0; bool on = false; foreach (int s in First) { if (s == l) on = true; else if (on) free++; } if (free == 0) return o; double bits = free * Math.Log(Room_, 2) + (capped ? 8 : 4); int most = Math.Min(12, (int)(bits / Math.Log(31, 2))); bool other = head != "" && head != body; var q = Get(body, fem);
            if (other) o[n++] = ~Crown; if (q != null) foreach (int k in q.kinds) if (n < most && !(other && k == Crown)) o[n++] = k; return o;
        }
    }
}
