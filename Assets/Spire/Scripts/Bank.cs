// The bank of an account (Owen, 30 December): marks, goods and gear that all characters of a player have together, so that one hero can hand them to another. The window is MenusBank.cs.
// A Vault is anything that window can show. The bank here is kept on this computer and goes up with the rest (Cloud.cs). A guild bank would be another Vault that asks a server (see the note of Penny, part 02).
// It lies under a key of its own, Who.P + "spire.unity.bank", so that an older version of the game, which knows nothing of it, cannot throw it away.
// Nothing gets lost or doubled when the game is turned off in the middle: bank and bag are two entries, and one could be written without the other. So every change has a number and stands in both of them; whoever is found one step behind is brought up to date (Join). Before each change the last good state is kept under ".last".
using System;
using System.Collections.Generic;
using UnityEngine;

namespace SpireTest
{
    /// one change, as the bag sees it. m marks, k and n goods, e gear with s 1 in or -1 out, c pieces that leave the old chest; a: the marks of the account, z: places bought
    [Serializable] public class BankTx { public int no, m, z; public long a; public string[] k = new string[0]; public int[] n = new int[0], e = new int[0], s = new int[0], c = new int[0]; }
    /// o: whose piece it is ("" everybody may have it, else a class). who, no, tx: for every hero the number of his last change, and that change
    [Serializable] public class BankS { public int v = 1, z; public long t, m; public string[] k = new string[0]; public int[] n = new int[0], e = new int[0]; public string[] o = new string[0], who = new string[0]; public int[] no = new int[0]; public BankTx[] tx = new BankTx[0]; }

    /// what the window of a bank needs to know, whoever keeps it
    public abstract class Vault
    {
        public const int Stack = 2000000000;   // of one kind of goods that lie in one place: as many as anybody can have (Owen, 1 January)
        public abstract string Name { get; } public abstract string Line { get; }
        public abstract BankS In { get; } public abstract int Cap { get; }
        /// null: open. Else why nothing can be done now (no hero, no server, no right to it)
        public abstract string Shut { get; }
        /// the most marks that may be taken out now: for a guild the limit of the rank
        public virtual long Most { get { return In.m; } }
        /// the price of more places, 0 when there are no more
        public abstract int NextPrice { get; } public virtual int NextRoom { get { return 0; } }
        public abstract bool Pay(long n); public abstract bool Draw(long n);
        public abstract int Put(string k, int n); public abstract int Take(string k, int n);
        public abstract bool Put(int bagIndex); public abstract bool Take(int code, string of);
        public abstract bool Grow();

        public static int Piles(long n) { return n > 0 ? 1 : 0; }
        public int Used { get { var b = In; int u = b.e.Length; foreach (int n in b.n) u += Piles(n); return u; } }
        public int Count(string k) { var b = In; int i = Array.IndexOf(b.k, k); return i < 0 ? 0 : b.n[i]; }
        /// how many more of these go in
        public int Fits(string k) { int c = Count(k), free = Cap - Used; return c > 0 || free > 0 ? Stack - c : 0; }
        /// how many more of these the bag of the hero takes
        public static int BagFits(string k) { int c = Bag.Own(k) /* FOOD */, free = Bag.Cap - Bag.Used; return free < 0 ? 0 : free * Bag.Stack + (c + Bag.Stack - 1) / Bag.Stack * Bag.Stack - c; }
        /// a number means something else for every class (its own outfits, its own weapon). Those pieces stay with the class; all others are for everybody
        public static string Whose(string cls, int c) { if (Wield.On) return ""; int s = Gear.Place(c), n = Gear.Kind(c); return !Jewel.Is(c) && (s < 6 && n < 20 || (s == 7 || s == 8) && n < 32) ? cls : ""; } // WEAPON
        public static bool May(string cls, string of) { return of == "" || of == cls; }
    }

    /// the same vault, seen from anywhere (Owen, 1 January): one may look at everything, and nothing can be moved, paid or bought
    public class BankSeen : Vault
    {
        public static readonly BankSeen I = new BankSeen(); static Vault B { get { return Bank.I; } } const string No = "You can only look from here. Go to the bank to use it";
        public override string Name { get { return B.Name; } } public override string Line { get { return No; } } public override BankS In { get { return B.In; } } public override int Cap { get { return B.Cap; } } public override string Shut { get { return No; } } public override int NextPrice { get { return B.NextPrice; } } public override int NextRoom { get { return B.NextRoom; } }
        public override bool Pay(long n) { return false; } public override bool Draw(long n) { return false; } public override int Put(string k, int n) { return 0; } public override int Take(string k, int n) { return 0; } public override bool Put(int i) { return false; } public override bool Take(int code, string of) { return false; } public override bool Grow() { return false; }
    }

    public class Bank : Vault
    {
        public const int Room = 100, More = 20; public const long Full = 2000000000;
        /// what the next twenty places cost, one after the other
        public static readonly int[] Prices = { 2000, 4000, 8000, 15000, 30000, 50000, 80000, 120000 };
        public static readonly Bank I = new Bank();
        static BankS now; static BagS whose; static string cls = "", wrote = ""; static bool may, demo;
        static string Key { get { return Who.P + "spire.unity.bank"; } }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] public static void Forget() { now = null; whose = null; wrote = cls = ""; may = demo = false; }

        // ---- reading and writing ----
        static BankS Open(string s)
        {
            if (string.IsNullOrEmpty(s)) return null; try { var b = JsonUtility.FromJson<BankS>(s); if (b == null || b.v < 1) return null; Mend(b); return b; } catch (Exception) { return null; }
        }
        // rows that belong together are equally long, nothing is below zero
        static void Mend(BankS b)
        {
            b.m = Math.Max(0, b.m); b.z = Mathf.Clamp(b.z, 0, Prices.Length); var k = new List<string>(); var n = new List<int>(); for (int i = 0; b.k != null && b.n != null && i < b.k.Length && i < b.n.Length; i++) if (!string.IsNullOrEmpty(b.k[i]) && b.n[i] > 0) { int j = k.IndexOf(b.k[i]); if (j < 0) { k.Add(b.k[i]); n.Add(b.n[i]); } else n[j] += b.n[i]; } b.k = k.ToArray(); b.n = n.ToArray();
            var e = new List<int>(); var o = new List<string>(); for (int i = 0; b.e != null && i < b.e.Length; i++) if (b.e[i] > 0) { e.Add(b.e[i]); o.Add(b.o != null && i < b.o.Length ? b.o[i] ?? "" : ""); } b.e = e.ToArray(); b.o = o.ToArray(); int w = b.who == null ? 0 : b.who.Length; b.who = b.who ?? new string[0]; Array.Resize(ref b.no, w); Array.Resize(ref b.tx, w);
        }
        static BankS Read()
        {
            string s = PlayerPrefs.GetString(Key, ""); var b = Open(s); if (b != null) { wrote = s; return b; } if (s != "") PlayerPrefs.SetString(Key + ".broken", s); /* kept, should somebody want to look at it */ string l = PlayerPrefs.GetString(Key + ".last", ""); b = Open(l); wrote = b != null ? l : ""; return b ?? new BankS();
        }
        // the bank first, then the bag, which also puts both on the disk
        static void Write() { if (demo) return; now.t = DateTimeOffset.UtcNow.ToUnixTimeSeconds(); string s = JsonUtility.ToJson(now); if (wrote != "") PlayerPrefs.SetString(Key + ".last", wrote); PlayerPrefs.SetString(Key, s); wrote = s; }
        static int No(BankS b, string c) { int i = Array.IndexOf(b.who, c); return i < 0 ? 0 : b.no[i]; }
        static BankTx Tx(BankS b, string c) { int i = Array.IndexOf(b.who, c); return i < 0 ? null : b.tx[i]; }
        static void Mark(BankS b, string c, int no, BankTx x) { int i = Array.IndexOf(b.who, c); if (i < 0) { i = b.who.Length; b.who = Bag.Add(b.who, c); b.no = Bag.Add(b.no, 0); b.tx = Bag.Add(b.tx, null); } b.no[i] = no; b.tx[i] = x; }

        // ---- one change, on both sides ----
        static void Goods(ref string[] K, ref int[] N, string k, int d) { int i = Array.IndexOf(K, k); if (i < 0) { if (d > 0) { K = Bag.Add(K, k); N = Bag.Add(N, d); } return; } int n = N[i] + d; if (n > 0) { N = (int[])N.Clone(); N[i] = n; } else { K = Bag.Cut(K, i); N = Bag.Cut(N, i); } }
        static void InBag(BagS b, BankTx x) { b.m = (int)Math.Min(Full, Math.Max(0, (long)b.m + x.m)); for (int i = 0; i < x.k.Length; i++) Goods(ref b.k, ref b.n, x.k[i], x.n[i]); for (int i = 0; i < x.e.Length; i++) if (x.s[i] > 0) b.e = Bag.Add(b.e, x.e[i]); else { int j = Array.IndexOf(b.e, x.e[i]); if (j >= 0) b.e = Bag.Cut(b.e, j); } foreach (int c in x.c) { int j = Array.IndexOf(b.c, c); if (j >= 0) b.c = Bag.Cut(b.c, j); } }
        static void Lay(BankS b, string c, int code) { b.e = Bag.Add(b.e, code); b.o = Bag.Add(b.o, Whose(c, code)); }
        static void InBank(BankS b, string c, BankTx x) { b.m = Math.Max(0, b.m + x.a); b.z = Mathf.Clamp(b.z + x.z, 0, Prices.Length); for (int i = 0; i < x.k.Length; i++) Goods(ref b.k, ref b.n, x.k[i], -x.n[i]); for (int i = 0; i < x.e.Length; i++) if (x.s[i] < 0) Lay(b, c, x.e[i]); else { int j = Find(b, c, x.e[i]); if (j >= 0) { b.e = Bag.Cut(b.e, j); b.o = Bag.Cut(b.o, j); } } foreach (int q in x.c) Lay(b, c, q); }
        static int Find(BankS b, string c, int code) { for (int i = 0; i < b.e.Length; i++) if (b.e[i] == code && May(c, b.o[i])) return i; return -1; }
        static bool Do(BankTx x) { var b = Bag.Me; if (I.Shut != null) { Menus.Say(I.Shut); return false; } x.no = No(now, cls) + 1; InBank(now, cls, x); InBag(b, x); Mark(now, cls, x.no, x); b.bk = x.no; b.bt = x; Write(); Bag.Save(); return true; }

        /// a hero comes on the stage (Bag.Load, after the houses). What lies in his old chest moves over by itself, also when the bank is full: then nothing more goes in until there is room again
        public static void Join(BagS b, string id)
        {
            Forget(); if (SpireTest.In.Robot || Who.Between || Menus.Showing) return; whose = b; cls = id; may = Heroes.Has(id); now = Read(); if (!may) return; bool changed = false;
            // the bags of the others: was one of them written and the bank not?
            if (!Wield.On) foreach (var q in DB.Classes) if (q.id != id && Heroes.Has(q.id)) { var o = Bag.Other(q.id); if (o != null && Ahead(o, q.id)) changed = true; } // WEAPON
            int n = No(now, id), k = b.bk; var x = Tx(now, id); if (k <= 0) { b.bk = Math.Max(1, n); b.bt = null; Mark(now, id, b.bk, null); changed = true; } /* a new hero, or an older version of the game has written the bag since: then the bag is right as it is */
            else if (n == k + 1 && x != null && x.no == n) { InBag(b, x); b.bk = n; b.bt = x; changed = true; } else if (Ahead(b, id)) changed = true; else if (n != k) { b.bk = Math.Max(n, k); b.bt = null; Mark(now, id, b.bk, null); changed = true; }
            if (changed) { Write(); Bag.Save(); } Sweep();
        }
        static bool Ahead(BagS b, string id) { int n = No(now, id); if (b.bk != n + 1 || b.bt == null || b.bt.no != b.bk || b.bt.k == null || b.bt.e == null || b.bt.c == null) return false; InBank(now, id, b.bt); Mark(now, id, b.bk, b.bt); return true; }
        /// what lies in the old chest goes into the bank
        public static void Sweep() { var b = whose; if (b == null || b.c == null || b.c.Length == 0 || I.Shut != null) return; int n = b.c.Length; if (Do(new BankTx { c = (int[])b.c.Clone() })) Menus.Say(n == 1 ? "One piece of yours lies in the bank now" : n + " pieces of yours lie in the bank now"); }

        // ---- what the window asks for ----
        public override string Name { get { return "The bank"; } } public override string Line { get { return "One vault for all your characters. No interest, no fee"; } }
        public override BankS In { get { var b = Bag.Me; if (SpireTest.In.Robot || Menus.Showing) { if (!demo || !ReferenceEquals(whose, b)) Sample(b); } return now ?? (now = new BankS()); } }
        public override int Cap { get { return Room + In.z * More; } }
        public override string Shut { get { var b = Bag.Me; var q = In; return demo || now != null && may && ReferenceEquals(b, whose) ? null : "Make a hero of this class first"; } }
        public override int NextPrice { get { int z = In.z; return z < Prices.Length ? Prices[z] : 0; } } public override int NextRoom { get { return More; } }

        public override bool Pay(long n) { var b = Bag.Me; n = Math.Min(Math.Min(n, b.m), Full - In.m); if (n < 1 || !Do(new BankTx { m = -(int)n, a = n })) return false; Sfx.Play("metal", .5f); return true; }
        public override bool Draw(long n) { var b = Bag.Me; n = Math.Min(Math.Min(n, Most), Full - b.m); if (n < 1 || !Do(new BankTx { m = (int)n, a = -n })) return false; Sfx.Play("metal", .5f); return true; }
        public override int Put(string k, int n) { n = Math.Min(n, Bag.Own(k)) /* FOOD */; int f = Fits(k); if (n > 0 && f < 1) Menus.Say("The bank is full"); n = Math.Min(n, f); if (n < 1 || !Do(new BankTx { k = new[] { k }, n = new[] { -n } })) return 0; Sfx.Play("whoosh", .4f); return n; }
        public override int Take(string k, int n) { n = Math.Min(n, Count(k)); int f = BagFits(k); if (n > 0 && f < 1) Menus.Say("Your bag is full"); n = Math.Min(n, f); if (n < 1 || !Do(new BankTx { k = new[] { k }, n = new[] { n } })) return 0; Sfx.Play("whoosh", .4f); return n; }
        public override bool Put(int i) { var b = Bag.Me; if (i < 0 || i >= b.e.Length) return false; if (Used >= Cap) { Menus.Say("The bank is full"); return false; } if (!Do(new BankTx { e = new[] { b.e[i] }, s = new[] { -1 } })) return false; Sfx.Play("whoosh", .4f); return true; }
        public override bool Take(int code, string of) { if (!May(Bag.Class, of)) { Menus.Say(Wield.Word("Made for another class")); return false; } if (Bag.Full) { Menus.Say("Your bag is full"); return false; } if (Find(In, Bag.Class, code) < 0 || !Do(new BankTx { e = new[] { code }, s = new[] { 1 } })) return false; Sfx.Play("whoosh", .4f); return true; } // WEAPON
        /// from the account when enough lies there, else from the purse
        public override bool Grow() { int p = NextPrice; if (p <= 0) return false; bool here = In.m >= p; if (!here && Bag.Me.m < p) { Menus.Say("You need " + p.ToString("N0", System.Globalization.CultureInfo.InvariantCulture) + " marks"); return false; } if (!Do(here ? new BankTx { a = -p, z = 1 } : new BankTx { m = -p, z = 1 })) return false; Sfx.Play("metal", .7f); return true; }

        // ---- for the tailor: an outfit that lies in the bank is one's own too ----
        public static bool Holds(string id, int c) { var b = I.In; for (int i = 0; i < b.e.Length; i++) if (Gear.Same(b.e[i], c) && May(id, b.o[i])) return true; return false; }
        public static bool Fetch(string id, int c) { var b = I.In; for (int i = 0; i < b.e.Length; i++) if (Gear.Same(b.e[i], c) && May(id, b.o[i])) return Do(new BankTx { e = new[] { b.e[i] }, s = new[] { 1 } }); return false; }
        public static int[] Pieces(string id) { var b = I.In; var o = new List<int>(); for (int i = 0; i < b.e.Length; i++) if (May(id, b.o[i])) o.Add(b.e[i]); return o.ToArray(); }

        // for the pictures: a bank that is never saved
        static void Sample(BagS b)
        {
            Forget(); demo = true; whose = b; cls = Bag.Class; string other = cls == "warlock" ? "blade" : "warlock"; now = new BankS { m = 14250, z = 1, k = new[] { "iron", "wood", "moonwort", "leather", "bar", "tonic", "roast", "worm", "wolfpelt", "bearhide" }, n = new[] { 240, 85, 64, 37, 22, 12, 9, 130, 18, 3 } };
            foreach (int c in b.c) Lay(now, cls, c); b.c = new int[0]; Lay(now, cls, Gear.Code(1, 2)); Lay(now, other, Gear.Code(1, 3)); Lay(now, other, Gear.Code(7, 6)); Lay(now, "archer", Gear.Spire("archer", 1)); Lay(now, cls, Jewel.Code(1, 1, 3)); if (Used_(now) == 0) now.z = 0;
        }
        static int Used_(BankS b) { return b.e.Length + b.k.Length; }
    }
}
