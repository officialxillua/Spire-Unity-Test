// One hero, the weapon decides (Owen, 1 January): the rules, without a word of Unity, so that they can be tried alone (weapon/tests).
// 1. Gear: pieces whose number means something else for every class get a kind of their own, 340 + 13 x class + kind. So they can lie in one bag.
// 2. What a hero carries: three weapons, one of them in the hand, and with each its off hand, its stat points and its costume.
// 3. Old saves: many heroes become one. Nothing is lost, nothing doubled. Who calls it: WieldSave.cs.
using System;
using System.Collections.Generic;

namespace SpireTest
{
    /// what belongs to a weapon and lies in the bag of an old hero: stat points and costume
    [Serializable] public class WieldPageS { public string c = ""; public int[] sp = new int[5]; public int cs, ch; }
    /// the bag of the one hero: an old bag and what he carries. ac, aw, ao: class, weapon and off hand of each place; the one in the hand (at) lies in w[7] and w[8], and its aw and ao are 0
    [Serializable]
    public class ManS : BagS
    {
        public string[] ac = new string[0]; public int[] aw = new int[0], ao = new int[0]; public int at; public WieldPageS[] pg = new WieldPageS[0];
        /// the two main weapons, by their class, and which of them was in the hand last (0 or 1). The third one carried is a spare
        public string m1 = "", m2 = ""; public int mLast;
        /// what found no room: goods of the crafts. They come by themselves
        public string[] xk = new string[0]; public int[] xn = new int[0];
    }
    /// an old hero as he lies in the save. The first in the list was played last
    public class WieldOld { public string cls = ""; public BagS b; public CraftS craft; public QuestS quests; public int floor = 1, maps, reach = 1, pool; public byte[] fog; public bool pvp; }
    public class WieldNew { public ManS man; public CraftS craft; public QuestS quests; public int floor = 1, maps, reach = 1, pool, given /* ash weapons for those who had sold theirs */, back /* marks for what was bought twice */; public byte[] fog; public bool pvp; }

    public static class WieldCore
    {
        /// the order is part of the saves: new ones only at the end
        public static readonly string[] Ids = { "blade", "shield", "archer", "wizard", "warlock", "necro", "dance", "healer", "brawl", "ironfist", "cleric", "druid" };
        public const int From = 340, Each = 13, Places = 3, Hand = 7, Off = 8, Lamp = 6, Room = 24, More = 8, Stack = 250; const int Full = 2000000000;

        // ---- gear ----
        static int Place(int c) { return ((c & 0xFFFFFF /* above it: how fine it is, Gear.Plus */) >> 13) - 1; } static int Kind(int c) { return c >> 4 & 511; } static int Code(int place, int kind) { return (place + 1) * 8192 + kind * 16; }
        public static bool Is(int c) { return (uint)((c >> 4 & 511) - From) < 12 * Each; }
        /// whose piece it is, and the number it has there. false: nothing special about it
        public static bool Open(ref string cls, ref int c) { int n = (c >> 4 & 511) - From; if ((uint)n >= 12 * Each) return false; cls = Ids[n / Each]; c = c & ~(511 << 4) | n % Each << 4; return true; }
        public static string Of(int c) { string s = ""; Open(ref s, ref c); return s; }
        /// the number of a piece of this class that holds in every bag. Pieces that are the same for everybody stay what they are
        public static int Tag(string cls, int c)
        {
            if (c == 0) return 0; int s = Place(c), n = Kind(c), i = Array.IndexOf(Ids, cls); if (i < 0 || n >= Each || !(s < Lamp || s == Hand || s == Off)) return c; return c & ~(511 << 4) | From + i * Each + n << 4;
        }
        /// before it is tagged: the two who may use the Spire weapons of another class get their own make of it, of the same rank, so that it stays theirs
        public static int Own(string cls, int c) { int n = Kind(c), k = cls == "cleric" ? 1 : cls == "druid" ? 7 : -1; return k >= 0 && Place(c) == Hand && n >= 32 + k * 3 && n < 35 + k * 3 ? c & ~(511 << 4) | 320 + (cls == "cleric" ? 3 : 6) + (n - 32 - k * 3) << 4 : c; }

        // ---- three places ----
        static T[] Add<T>(T[] a, T v) { a = a ?? new T[0]; var o = new T[a.Length + 1]; a.CopyTo(o, 0); o[a.Length] = v; return o; }
        static T[] Cut<T>(T[] a, int i) { var o = new List<T>(a); o.RemoveAt(i); return o.ToArray(); }
        public static string Class(ManS m) { return m.ac != null && m.at >= 0 && m.at < m.ac.Length ? m.ac[m.at] : ""; }
        public static int At(ManS m, string cls) { return Array.IndexOf(m.ac, cls); }
        /// rows that belong together are equally long, and somebody is always at hand
        public static void Mend(ManS m, string cls)
        {
            m.ac = m.ac ?? new string[0]; int n = m.ac.Length; Array.Resize(ref m.aw, n); Array.Resize(ref m.ao, n); m.pg = m.pg ?? new WieldPageS[0]; m.xk = m.xk ?? new string[0]; Array.Resize(ref m.xn, m.xk.Length);
            if (n == 0) { m.ac = new[] { cls }; m.aw = new int[1]; m.ao = new int[1]; m.at = 0; } m.at = Math.Max(0, Math.Min(m.ac.Length - 1, m.at)); m.cs = Suit(Class(m), m.cs);
            // what lies in the hand is not also in its place; should it ever be, the hand is right, and a second piece goes into the bag
            foreach (bool off in new[] { false, true }) { var a = off ? m.ao : m.aw; int s = off ? Off : Hand; if (a[m.at] == 0) continue; if (m.w[s] == 0) m.w[s] = a[m.at]; else if (m.w[s] != a[m.at]) m.e = Add(m.e, a[m.at]); a[m.at] = 0; }
            Mains(m);
        }

        // ---- two main weapons (Owen, 1 January) ----
        public static string Main(ManS m, int k) { return k == 1 ? m.m2 : m.m1; }
        /// its place, -1: there is none
        public static int MainAt(ManS m, int k) { return At(m, Main(m, k)); }
        static void Main(ManS m, int k, string c) { if (k == 1) m.m2 = c; else m.m1 = c; }
        /// both are carried and not the same, and what is in the hand is one of them: whatever else comes into the hand takes the place of the one that was there
        public static void Mains(ManS m)
        {
            string c = Class(m); if (c == "") return; if (At(m, m.m1) < 0) m.m1 = ""; if (At(m, m.m2) < 0 || m.m2 == m.m1) m.m2 = ""; if (c != m.m1 && c != m.m2) Main(m, Main(m, m.mLast) == "" ? m.mLast : m.m1 == "" ? 0 : m.m2 == "" ? 1 : m.mLast, c);
            foreach (var q in m.ac) if (q != m.m1 && q != m.m2) { if (m.m1 == "") m.m1 = q; else if (m.m2 == "") m.m2 = q; } m.mLast = c == m.m2 ? 1 : 0;
        }
        /// a carried weapon becomes this main weapon. Was it the other one, the two change places. The hand keeps what it has, so a spare cannot come where the hand is: Hold does that
        public static bool Pick(ManS m, int k, string cls)
        {
            if (At(m, cls) < 0 || Main(m, k) == cls) return false; if (Main(m, 1 - k) == cls) { Main(m, 1 - k, Main(m, k)); Main(m, k, cls); } else if (k == m.mLast) return false; else Main(m, k, cls); Mains(m); return true;
        }
        /// a weapon of the bag becomes the main weapon that is not in the hand. false: the bag is full
        public static bool Stow(ManS m, int i, string cls, int k, int room)
        {
            int code = m.e[i], j = At(m, cls), old, off = 0; if (j == m.at) return false;
            if (j < 0 && m.ac.Length < Places) { m.e = Cut(m.e, i); m.ac = Add(m.ac, cls); m.aw = Add(m.aw, code); m.ao = Add(m.ao, 0); Main(m, k, cls); Mains(m); return true; }
            if (j < 0) { j = MainAt(m, k); if (j < 0 || j == m.at) return false; off = m.ao[j]; if (off != 0 && m.aw[j] != 0 && room < 1) return false; m.ac[j] = cls; m.ao[j] = 0; }
            old = m.aw[j]; m.aw[j] = code; if (old != 0) m.e[i] = old; else m.e = Cut(m.e, i); if (off != 0) m.e = Add(m.e, off); Main(m, k, cls); Mains(m); return true;
        }
        public static WieldPageS Page(ManS m, string cls) { foreach (var p in m.pg) if (p != null && p.c == cls) { if (p.sp == null || p.sp.Length != 5) p.sp = new int[5]; return p; } var q = new WieldPageS { c = cls }; m.pg = Add(m.pg, q); return q; }
        static void Away(ManS m) { var p = Page(m, Class(m)); p.sp = (int[])m.sp.Clone(); } static void Here(ManS m) { var p = Page(m, Class(m)); m.sp = (int[])p.sp.Clone(); }
        // the costume is the person's: it stays on whatever he holds (Owen, 1 January), so the number also says of which weapon it is. 1 up: worn, below 0: chosen but off
        public const int Suits = 100;
        public static int Suit(string cls, int cs) { int a = Math.Abs(cs), i = Array.IndexOf(Ids, cls); return a == 0 || a >= Suits || i < 0 ? cs : Math.Sign(cs) * (a + (i + 1) * Suits); }
        public static void OpenSuit(ref string cls, ref int set) { int a = set + 1; if (a < Suits || a / Suits > Ids.Length) return; cls = Ids[a / Suits - 1]; set = a % Suits - 1; }
        /// the weapon of another place comes into the hand
        public static bool Hold(ManS m, int i)
        {
            if (i < 0 || i >= m.ac.Length || i == m.at) return false; Away(m); m.aw[m.at] = m.w[Hand]; m.ao[m.at] = m.w[Off]; m.at = i; m.w[Hand] = m.aw[i]; m.w[Off] = m.ao[i]; m.aw[i] = m.ao[i] = 0; Here(m); Mains(m); return true;
        }
        /// a weapon of the bag comes into the hand, as this class. What has to make room goes into the bag: room, how many more pieces it takes. false: it is full
        public static bool Draw(ManS m, int i, string cls, int room)
        {
            int code = m.e[i], j = At(m, cls); if (j >= 0)
            {
                int old = j == m.at ? m.w[Hand] : m.aw[j]; if (j == m.at) m.w[Hand] = code; else m.aw[j] = code; if (old != 0) m.e[i] = old; else m.e = Cut(m.e, i); if (j != m.at) Hold(m, j); return true;
            }
            if (m.ac.Length < Places) { m.e = Cut(m.e, i); m.ac = Add(m.ac, cls); m.aw = Add(m.aw, code); m.ao = Add(m.ao, 0); Hold(m, m.ac.Length - 1); return true; }
            // all three places are taken: the one in the hand makes room, its off hand too
            int h = m.w[Hand], o = m.w[Off]; if (h != 0 && o != 0 && room < 1) return false; Away(m); if (h != 0) m.e[i] = h; else m.e = Cut(m.e, i); if (o != 0) m.e = Add(m.e, o); m.ac[m.at] = cls; m.w[Hand] = code; m.w[Off] = 0; Here(m); Mains(m); return true;
        }
        /// a carried weapon goes into the bag, with its off hand. Never the last one. If it was in the hand, the next one comes
        public static bool Lay(ManS m, int i, int room)
        {
            if (i < 0 || i >= m.ac.Length || m.ac.Length < 2) return false; bool hand = i == m.at; int w = hand ? m.w[Hand] : m.aw[i], o = hand ? m.w[Off] : m.ao[i], n = (w != 0 ? 1 : 0) + (o != 0 ? 1 : 0); if (n > room) return false;
            if (hand) Hold(m, (i + 1) % m.ac.Length); if (w != 0) m.e = Add(m.e, w); if (o != 0) m.e = Add(m.e, o); m.ac = Cut(m.ac, i); m.aw = Cut(m.aw, i); m.ao = Cut(m.ao, i); if (m.at > i) m.at--; Mains(m); return true;
        }

        // ---- many heroes become one ----
        static int Piles(long n, int s) { return (int)((n + s - 1) / s); }
        static int Plus(int a, int b) { return (int)Math.Min(Full, (long)a + b); }
        static void Goods(ref string[] K, ref int[] N, string k, int d) { K = K ?? new string[0]; N = N ?? new int[0]; int i = Array.IndexOf(K, k); if (i < 0) { K = Add(K, k); N = Add(N, d); } else N[i] = Plus(N[i], d); }
        static int Used(BagS b) { int u = b.e.Length; foreach (int n in b.n) u += Piles(n, Stack); return u; }

        /// bags: what the larger bags cost, one after the other; poles: what the fishing poles cost; pile: the most of one kind in the satchel. The houses, pets and furniture are not here: all heroes share them already (Commons)
        public static WieldNew Merge(List<WieldOld> L, BankS bank, int[] bags, int[] poles, int pile)
        {
            var R = new WieldNew(); var m = R.man = new ManS(); Settle(bank); if (L.Count == 0) return R; var first = L[0]; var b = first.b; var spare = new List<int>(); long marks = 0;
            // the one who was played last is the person: his name, his switches, his clothes
            m.name = b.name; m.hd = b.hd; m.mk = b.mk; m.ah = b.ah; m.lamp = b.lamp; m.bait = b.bait; m.pole = b.pole; m.horse = b.horse; m.w = new int[12]; m.home = -1; m.poles = new int[0]; m.v = b.v; m.cs = Suit(first.cls, b.cs); m.ch = b.ch;
            foreach (var h in L) m.z = Math.Max(m.z, h.b.z); bool big = false;
            foreach (var h in L)
            {
                var q = h.b; string c = h.cls; bool me = h == first; marks += Math.Max(0, q.m); Mended(q);
                // the larger bag counts once; who bought it too gets his marks back
                if (q.z == m.z && !big) big = true; else for (int i = 0; i < q.z && i < bags.Length; i++) { marks += bags[i]; R.back += bags[i]; }
                foreach (int p in q.poles) if (Array.IndexOf(m.poles, p) < 0) m.poles = Add(m.poles, p); else if (p > 0 && p < poles.Length) { marks += poles[p]; R.back += poles[p]; }
                // what he wears: the first keeps it on
                for (int s = 0; s < 12; s++) { if (s == Hand || s == Off || q.w[s] == 0) continue; int code = Tag(c, q.w[s]); if (me) m.w[s] = code; else spare.Add(code); }
                // his weapon, or one he has in the bag, or a plain one: nobody loses what he has learned
                var E = new List<int>(); foreach (int x in q.e) E.Add(Tag(c, Own(c, x))); foreach (int x in q.c ?? new int[0]) if (x != 0) E.Add(Tag(c, Own(c, x)));
                int arm = Tag(c, Own(c, q.w[Hand])), off = Tag(c, q.w[Off]); if (arm == 0) { int j = E.FindIndex(x => Place(x) == Hand && Of(x) == c); if (j >= 0) { arm = E[j]; E.RemoveAt(j); } else { arm = Tag(c, Code(Hand, 1)); R.given++; } }
                if (m.ac.Length < Places) { m.ac = Add(m.ac, c); m.aw = Add(m.aw, arm); m.ao = Add(m.ao, off); } else { spare.Add(arm); if (off != 0) spare.Add(off); }
                var pg = Page(m, c); pg.sp = (int[])q.sp.Clone(); pg.cs = q.cs; pg.ch = q.ch;
                if (me) { foreach (int x in E) m.e = Add(m.e, x); for (int i = 0; i < q.k.Length; i++) if (q.n[i] > 0) Goods(ref m.k, ref m.n, q.k[i], q.n[i]); } else spare.AddRange(E);
                // what is only counted
                foreach (var x in q.mh ?? new HorseS[0]) if (x != null) m.mh = Add(m.mh, x);
                foreach (var x in q.fi ?? new FishS[0]) { if (x == null) continue; var f = Array.Find(m.fi, y => y.k == x.k); if (f == null) m.fi = Add(m.fi, new FishS { k = x.k, n = x.n, cm = x.cm }); else { f.n = Plus(f.n, x.n); f.cm = Math.Max(f.cm, x.cm); } }
                for (int i = 0; q.lk != null && q.ln != null && i < q.lk.Length && i < q.ln.Length; i++) Goods(ref m.lk, ref m.ln, q.lk[i], q.ln[i]);
                m.cf |= q.cf; m.cl |= q.cl; m.luck = Math.Max(m.luck, q.luck); foreach (var d in q.dy ?? new string[0]) if (d != null && !Array.Exists(m.dy ?? new string[0], y => Head(y) == Head(d))) m.dy = Add(m.dy, d); foreach (var x in q.fr ?? new string[0]) if (Array.IndexOf(m.fr, x) < 0) m.fr = Add(m.fr, x);
                R.floor = Math.Max(R.floor, h.floor); R.reach = Math.Max(R.reach, h.reach); R.maps |= h.maps; R.pool = Math.Max(R.pool, h.pool); if (me) R.pvp = h.pvp; R.fog = Or(R.fog, h.fog);
            }
            m.at = 0; m.w[Hand] = m.aw[0]; m.w[Off] = m.ao[0]; m.aw[0] = m.ao[0] = 0; Here(m);
            // the rest of the goods and gear: into the bag as far as it goes, then into the bank, which takes it beyond its places
            int cap = Room + m.z * More; for (int h = 1; h < L.Count; h++) { var q = L[h].b; for (int i = 0; i < q.k.Length; i++) { int n = q.n[i]; if (n <= 0) continue; int j = Array.IndexOf(m.k, q.k[i]), have = j < 0 ? 0 : m.n[j]; if (Used(m) + Piles((long)have + n, Stack) - Piles(have, Stack) <= cap) Goods(ref m.k, ref m.n, q.k[i], n); else Goods(ref bank.k, ref bank.n, q.k[i], n); } }
            foreach (int x in spare) if (Used(m) < cap) m.e = Add(m.e, x); else { bank.e = Add(bank.e, x); bank.o = Add(bank.o, ""); }
            // a purse holds two thousand million; more goes to the account
            m.m = (int)Math.Min(Full, marks); bank.m += marks - m.m; R.craft = Satchel(L, m, pile); R.quests = Told(L); return R;
        }
        static string Head(string s) { int i = s.IndexOf(' '); return i < 0 ? s : s.Substring(0, i); }
        static void Mended(BagS q) { q.e = Array.FindAll(q.e ?? new int[0], x => x != 0); q.k = q.k ?? new string[0]; q.n = q.n ?? new int[0]; if (q.n.Length != q.k.Length) { int n = Math.Min(q.n.Length, q.k.Length); Array.Resize(ref q.k, n); Array.Resize(ref q.n, n); } q.poles = q.poles ?? new[] { 0 }; if (q.sp == null || q.sp.Length != 5) q.sp = new int[5]; if (q.w == null || q.w.Length != 12) Array.Resize(ref q.w, 12); }
        static byte[] Or(byte[] a, byte[] b) { if (b == null || b.Length == 0) return a; if (a == null || a.Length != b.Length) return a == null ? (byte[])b.Clone() : a; for (int i = 0; i < a.Length; i++) a[i] |= b[i]; return a; }
        /// the bank of the account: what belonged to a class carries that in its number now, and the notes about the last change of each hero are of no use any more
        static void Settle(BankS b)
        {
            for (int i = 0; i < b.e.Length; i++) { string o = i < b.o.Length ? b.o[i] ?? "" : ""; if (o != "") b.e[i] = Tag(o, Own(o, b.e[i])); } b.o = new string[b.e.Length]; for (int i = 0; i < b.o.Length; i++) b.o[i] = ""; b.who = new string[0]; b.no = new int[0]; b.tx = new BankTx[0];
        }

        static CraftS Satchel(List<WieldOld> L, ManS m, int pile)
        {
            var o = new CraftS(); bool none = true; foreach (var h in L)
            {
                var c = h.craft; if (c == null) continue; none = false;
                for (int i = 0; c.k != null && c.n != null && i < c.k.Length && i < c.n.Length; i++) { if (c.n[i] <= 0) continue; int j = Array.IndexOf(o.k, c.k[i]), have = j < 0 ? 0 : o.n[j], n = Math.Min(c.n[i], Math.Max(0, pile - have)); if (n > 0) Goods(ref o.k, ref o.n, c.k[i], n); if (c.n[i] > n) Goods(ref m.xk, ref m.xn, c.k[i], c.n[i] - n); }
                for (int i = 0; c.cr != null && c.cp != null && i < c.cr.Length && i < c.cp.Length; i++) Goods(ref o.cr, ref o.cp, c.cr[i], c.cp[i]); for (int i = 0; c.dk != null && c.dn != null && i < c.dk.Length && i < c.dn.Length; i++) Goods(ref o.dk, ref o.dn, c.dk[i], c.dn[i]);
                foreach (var r in c.rk ?? new string[0]) if (Array.IndexOf(o.rk, r) < 0) o.rk = Add(o.rk, r); foreach (var r in c.rm ?? new string[0]) if (Array.IndexOf(o.rm, r) < 0) o.rm = Add(o.rm, r);
                // the crafts he works at are those of whoever was played last, and after that whatever is still free. There is one cask: what ripens in the others is his at once
                foreach (var k in c.on ?? new string[0]) if (o.on.Length < 2 && Array.IndexOf(o.on, k) < 0) o.on = Add(o.on, k); o.od = Math.Max(o.od, c.od); if (!string.IsNullOrEmpty(c.ck) && c.cn > 0) { if (o.ck == "") { o.ck = c.ck; o.cn = c.cn; o.ct = c.ct; } else Goods(ref m.xk, ref m.xn, c.ck, c.cn); }
            }
            return none ? null : o;
        }

        static RunS Copy(RunS r) { return new RunS { v = r.v, old = (int[])(r.old ?? new int[0]).Clone(), on = r.on, part = r.part, choice = r.choice, pd = r.pd, a = (int[])(r.a ?? new int[0]).Clone() }; }
        // who is further with it
        static long Far(RunS r) { if (r == null) return -1; long n = 0; foreach (int x in r.a ?? new int[0]) n += x; return (r.on == 3 ? 3 : r.on > 0 ? 1 : 0) * 1000000000000L + Math.Max(0, r.part) * 10000000000L + (r.on == 2 ? 5000000000L : 0) + Math.Min(n, 4000000000L); }
        static RunS[] Best(RunS[] a, RunS[] b) { int n = Math.Max(a == null ? 0 : a.Length, b == null ? 0 : b.Length); var o = new RunS[n]; for (int i = 0; i < n; i++) { var x = a != null && i < a.Length ? a[i] : null; var y = b != null && i < b.Length ? b[i] : null; var z = Far(y) > Far(x) ? y : x; o[i] = z == null ? new RunS() : ReferenceEquals(z, x) ? x : Copy(y); if (x != null && y != null) o[i].pd = Math.Max(x.pd, y.pd); } return o; }
        /// the class quests (own) are not here: they stay with the weapon
        static QuestS Told(List<WieldOld> L)
        {
            QuestS o = null; foreach (var h in L)
            {
                var q = h.quests; if (q == null) continue;
                if (o == null) { o = new QuestS { s = q.s, day = q.day, story = Copy(q.story ?? new RunS()), tales = Best(null, q.tales), jobs = Best(null, q.jobs), lv = Best(null, q.lv), mem = new List<string>(q.mem ?? new List<string>()), n = (int[])(q.n ?? new int[0]).Clone(), step = (int[])(q.step ?? new int[0]).Clone(), jn = q.jn, k = q.k ?? "", seen = (string[])(q.seen ?? new string[0]).Clone() }; continue; }
                if (q.s > o.s || q.s == o.s && Far(q.story) > Far(o.story)) { int pd = q.s == o.s ? o.story.pd : 0; o.s = q.s; o.story = Copy(q.story ?? new RunS()); o.story.pd = Math.Max(pd, o.story.pd); } o.tales = Best(o.tales, q.tales); o.lv = Best(o.lv, q.lv); if (q.day == o.day && q.jn == o.jn) o.jobs = Best(o.jobs, q.jobs);
                foreach (var w in q.mem ?? new List<string>()) { int c = w.IndexOf(':'); string id = c < 0 ? w : w.Substring(0, c + 1); if (!o.mem.Exists(x => x == w || c >= 0 && x.StartsWith(id, StringComparison.Ordinal))) o.mem.Add(w); } foreach (var w in q.seen ?? new string[0]) if (Array.IndexOf(o.seen, w) < 0) o.seen = Add(o.seen, w);
                // the counters add up, and no step is paid twice
                int n = Math.Max(o.n.Length, (q.n ?? new int[0]).Length); Array.Resize(ref o.n, n); Array.Resize(ref o.step, n); for (int i = 0; i < n; i++) { if (q.n != null && i < q.n.Length) o.n[i] = Plus(o.n[i], q.n[i]); if (q.step != null && i < q.step.Length) o.step[i] = Math.Max(o.step[i], q.step[i]); }
            }
            return o;
        }
    }
}
