// Life skills with ranks, and professions: the rules and what a hero knows of them. The tables are in Resources/SpireMenus/crafts.json; another life skill, profession, recipe or brew is a few lines there.
// Shared files only call in here: Of (Bag.Bonus), Tick (Bag.Tick), Heard (Quests.Do), Hands (Wild.Take). While On is false each of them does nothing.
// What a hero has of it lies under a key of its own (spire.unity.<class>.craft). New goods never go into the old bag, so an older version of the game never meets a name it does not know.
using System;
using System.Collections.Generic;
using UnityEngine;

namespace SpireTest
{
    // r how rare, pic whose picture it borrows and tint its colour; e what it does when drunk, a how much, s how long
    [Serializable] public class CGood { public string k, n, t, pic, tint, e; public int v, r; public float a, s; }
    [Serializable] public class CRank { public string n; public int l; }
    [Serializable] public class CPerk { public int l; public string what, t; public float v; }
    [Serializable] public class CLife { public string k, hint, how; public string[] nodes; public float zone, seconds; public CPerk[] perks; }
    [Serializable] public class CFind { public string life, from, k; public float p, clean; public int night; }
    [Serializable] public class CCraft { public string k, n, sign, teacher, feed, t, gift, say, cask; public string[] places; public int b, again; public float lasts, stir; }
    // o what comes of it, f marks, src: start, teach (b marks at the teacher), do (ev and w n times); slow minutes in the cask
    [Serializable] public class CRecipe { public string o, c, src, ev, hint; public int lv, f, b, n, slow; public string[] i, w; }
    [Serializable] public class CraftFile { public CRank[] ranks; public CLife[] lifes; public CGood[] goods; public CFind[] finds; public CCraft[] crafts; public CRecipe[] recipes; }
    // k n the satchel; cr cp professions ever learned and their points, on those in use; rk recipes known, rm recipes made before; dk dn how far one is with a recipe that has to be earned; od which order; ck cn ct what is in the cask, how many, ready when
    [Serializable] public class CraftS { public int v = 1, od, cn; public long ct; public string ck = ""; public string[] k = new string[0], cr = new string[0], on = new string[0], rk = new string[0], rm = new string[0], dk = new string[0]; public int[] n = new int[0], cp = new int[0], dn = new int[0]; }

    public static class Crafts
    {
        /// the one switch. false: players see nothing of it. In the editor it is on, and the page itself has a button to turn it off
        public const bool ForPlayers = false; const string Pref = "spire.dev.crafts"; static int wanted = -1;
        public static bool Wanted { get { if (wanted < 0) wanted = PlayerPrefs.GetInt(Pref, 1); return wanted > 0; } set { wanted = value ? 1 : 0; PlayerPrefs.SetInt(Pref, wanted); PlayerPrefs.Save(); Stop(); Hands.Drop(); } }
        public static bool On { get { return (ForPlayers || Dev.Allowed && Wanted) && !In.Robot && Menus.On && F != null; } }
        public const int Most = 2, Top = 50, Batch = 5, Pile = 999;

        // ---- the tables ----
        static CraftFile f; static bool read; public static CraftFile F { get { if (!read) { read = true; var t = Resources.Load<TextAsset>("SpireMenus/crafts"); if (t) try { f = JsonUtility.FromJson<CraftFile>(t.text); } catch (Exception e) { Debug.LogException(e); } } return f; } }
        public static CGood Good(string k) { return Array.Find(F.goods, g => g.k == k); } public static CCraft Craft(string k) { return Array.Find(F.crafts, c => c.k == k); } public static CLife LifeOf(string k) { return Array.Find(F.lifes, l => l.k == k); }
        public static string Name(string k) { var g = Good(k); if (g != null) return g.n; var i = MD.Item(k); return i != null ? i.n : k; }
        public static int Value(string k) { var g = Good(k); if (g != null) return g.v; var i = MD.Item(k); return i != null ? i.v : 0; }
        public static List<CRecipe> Of(CCraft c) { return new List<CRecipe>(Array.FindAll(F.recipes, r => r.c == c.k)); }

        // ---- what a hero has: read once for each class, mended if something is missing or broken ----
        static CraftS me; static string at = ""; static string Key(string cls) { return Who.P + "spire.unity." + cls + ".craft"; } static string whose = "";
        public static CraftS Me { get { if (me == null || at != Wield.One(Bag.Class) || whose != Who.P) { at = Wield.One(Bag.Class); whose = Who.P; CraftS s = null; var t = PlayerPrefs.GetString(Key(at), ""); if (t != "") try { s = JsonUtility.FromJson<CraftS>(t); } catch (Exception) { } me = Mend(s); Stop(); } return me; } } // WEAPON
        public static CraftS Mend(CraftS s)
        {
            if (s == null) s = new CraftS(); Pair(ref s.k, ref s.n, Pile); Pair(ref s.cr, ref s.cp, 9999999); Pair(ref s.dk, ref s.dn, 9999999); s.on = Once(s.on); s.rk = Once(s.rk); s.rm = Once(s.rm); s.on = Array.FindAll(s.on, k => Array.IndexOf(s.cr, k) >= 0); if (s.on.Length > Most) Array.Resize(ref s.on, Most); s.od = Mathf.Max(0, s.od); if (s.ck == null || s.cn < 1) { s.ck = ""; s.cn = 0; } s.cn = Mathf.Min(s.cn, Batch + 1); return s;
        }
        static string[] Once(string[] a) { var o = new List<string>(); if (a != null) foreach (var k in a) if (!string.IsNullOrEmpty(k) && !o.Contains(k)) o.Add(k); return o.ToArray(); }
        static void Pair(ref string[] k, ref int[] n, int most) { var K = new List<string>(); var N = new List<int>(); if (k != null && n != null) for (int i = 0; i < k.Length && i < n.Length; i++) if (!string.IsNullOrEmpty(k[i]) && n[i] >= 0 && !K.Contains(k[i])) { K.Add(k[i]); N.Add(Mathf.Min(most, n[i])); } k = K.ToArray(); n = N.ToArray(); }
        public static void Save() { if (me == null || In.Robot || Who.Between || Menus.Showing || whose != Who.P || !Heroes.Has(at)) return; PlayerPrefs.SetString(Key(at), JsonUtility.ToJson(me)); PlayerPrefs.Save(); }
        /// the hero of this class is gone, or others came down from the account
        public static void Forget() { me = null; at = ""; Stop(); }

        // ---- the satchel: goods of this system lie here, all others in the bag ----
        public static int Count(string k) { if (Good(k) == null) return Bag.Count(k); var b = Me; int i = Array.IndexOf(b.k, k); return i < 0 ? 0 : b.n[i]; }
        public static bool Room(string k, int n) { return Good(k) != null ? Count(k) + n <= Pile : Bag.Used + (Bag.Own(k) + n + Bag.Stack - 1) / Bag.Stack - (Bag.Own(k) + Bag.Stack - 1) / Bag.Stack <= Bag.Cap /* FOOD */; }
        public static void Give(string k, int n, bool tell = true) { var g = Good(k); if (g == null) { Bag.Put(k, n, tell); return; } var b = Me; int i = Array.IndexOf(b.k, k); if (i < 0) { b.k = Bag.Add(b.k, k); b.n = Bag.Add(b.n, Mathf.Min(Pile, n)); } else b.n[i] = Mathf.Min(Pile, b.n[i] + n); if (tell) { Bag.Tell(g.n + (n > 1 ? "  x" + n : "")); var q = Bag.News[Bag.News.Count - 1]; q.pic = g.pic; q.rare = g.r; } }
        public static bool Take(string k, int n) { if (Good(k) == null) return Bag.Take(k, n); var b = Me; int i = Array.IndexOf(b.k, k); if (n < 0 || i < 0 || b.n[i] < n) return false; b.n[i] -= n; if (b.n[i] == 0) { b.k = Bag.Cut(b.k, i); b.n = Bag.Cut(b.n, i); } return true; }
        public static void Sell(string k, int n) { var g = Good(k); n = Mathf.Min(n, Count(k)); if (g == null || n < 1 || !Take(k, n)) return; Save(); Bag.Marks(g.v * n, false); Sfx.Play("metal", .5f); Quests.Do("sell", "", g.v * n); }

        // ---- life skills: the points are those the hero always had (Bag.Life); here they get names and gifts ----
        public static CRank Rank(int level) { var o = F.ranks[0]; foreach (var r in F.ranks) if (level >= r.l) o = r; return o; }
        public static CRank Next(int level) { foreach (var r in F.ranks) if (level < r.l) return r; return null; }
        public static int LevelOf(string life) { return Bag.LifeLevel(Bag.Life(life)); }
        public static float Perk(CLife l, string what, float none = 0) { int lv = LevelOf(l.k); float v = none; foreach (var p in l.perks) if (p.what == what && lv >= p.l) v = p.v; return v; }
        /// what a pick brings beside itself
        public static void Find(CLife l, string node, bool clean)
        {
            bool sure = clean && Perk(l, "sure") > 0, got = false; CFind best = null; foreach (var q in F.finds)
            {
                if (q.life != l.k || q.from != node) continue; best = q; float p = clean ? q.clean : q.p; if (q.night > 0 && !Quests.Night && Perk(l, "day") <= 0) p *= .5f; if (UnityEngine.Random.value < p) { Give(q.k, 1); got = true; }
            }
            if (sure && !got && best != null) Give(best.k, 1); Save();
        }

        // ---- professions ----
        /// from one level to the next it takes 50 points and 10 more each time
        public static int From(int level) { int l = level - 1; return 40 * l + 5 * l * (l + 1); }
        public static int Points(string c) { var b = Me; int i = Array.IndexOf(b.cr, c); return i < 0 ? 0 : b.cp[i]; }
        public static int Level(string c) { int p = Points(c), l = 1; while (l < Top && p >= From(l + 1)) l++; return l; }
        public static bool Has(string c) { return Array.IndexOf(Me.on, c) >= 0; } public static bool Had(string c) { return Array.IndexOf(Me.cr, c) >= 0; }
        public static bool Knows(CRecipe r) { return Has(r.c) && (r.src == "start" || Array.IndexOf(Me.rk, r.o) >= 0); }
        public static int Price(CCraft c) { return Had(c.k) ? c.again : c.b; }
        public static bool Learn(CCraft c) { if (Has(c.k)) return false; if (Me.on.Length >= Most) { Menus.Say("Two professions are the most. Put one aside first"); return false; } if (!Bag.Pay(Price(c))) return false; var b = Me; if (!Had(c.k)) { b.cr = Bag.Add(b.cr, c.k); b.cp = Bag.Add(b.cp, 0); } b.on = Bag.Add(b.on, c.k); Save(); Sfx.Play("level", .6f); Menus.Say("You are a " + c.n + " now"); return true; }
        /// put aside, not forgotten: level and recipes stay
        public static void Aside(CCraft c) { int i = Array.IndexOf(Me.on, c.k); if (i < 0) return; Me.on = Bag.Cut(Me.on, i); Save(); }
        public static bool LearnRecipe(CRecipe r) { if (!Has(r.c) || Knows(r) || r.src != "teach" || Level(r.c) < r.lv || !Bag.Pay(r.b)) return false; Me.rk = Bag.Add(Me.rk, r.o); Save(); Sfx.Play("level", .5f); return true; }
        public static int Did(CRecipe r) { int i = Array.IndexOf(Me.dk, r.o); return i < 0 ? 0 : Mathf.Min(r.n, Me.dn[i]); }
        static void Gain(string c, float p) { int i = Array.IndexOf(Me.cr, c); if (i < 0 || p <= 0) return; int was = Level(c); Me.cp[i] = Mathf.Min(From(Top), Me.cp[i] + Mathf.Max(1, Mathf.RoundToInt(p))); int now = Level(c); if (now > was) { Bag.Tell(Craft(c).n + " level " + now); Sfx.Play("level", .5f); foreach (var r in F.recipes) if (r.c == c && r.src == "teach" && r.lv > was && r.lv <= now) Bag.Tell(Craft(c).teacher + " can teach you: " + Name(r.o)); } }
        /// what one piece teaches: less the further it lies behind one, never nothing
        public static float Teaches(CRecipe r, int level) { int d = level - r.lv; return (10 + r.lv * .9f) * (d <= 8 ? 1 : d <= 16 ? .5f : .15f); }
        public static int Can(CRecipe r) { int n = r.f > 0 ? Bag.Me.m / r.f : Batch; foreach (var s in r.i) { int q; var k = MD.Key(s, out q); n = Mathf.Min(n, Count(k) / Mathf.Max(1, q)); } return Mathf.Clamp(n, 0, Batch); }
        public static int Yield(int n, int fine) { return n + (fine > 1 && n >= 3 ? 1 : 0); }
        public static bool CaskFull { get { return Me.ck != ""; } } public static long CaskLeft { get { return Math.Max(0, Me.ct - Home.Now); } }
        /// fine: 0 sound, 1 fine, 2 bright. Everything is asked again here, so a late click cannot make something of nothing
        public static bool Make(CRecipe r, int n, int fine)
        {
            n = Mathf.Min(n, Can(r)); if (n < 1 || !Knows(r) || Level(r.c) < r.lv) return false; int give = Yield(n, fine); if (r.slow > 0) { if (CaskFull) { Menus.Say("The cask is still in use"); return false; } } else if (!Room(r.o, give)) { Menus.Say("No room for it"); return false; }
            foreach (var s in r.i) { int q; var k = MD.Key(s, out q); Take(k, q * n); } Bag.Me.m -= r.f * n; int lv = Level(r.c); float p = Teaches(r, lv) * n * (fine > 1 ? 1.3f : fine > 0 ? 1.15f : 1); if (Array.IndexOf(Me.rm, r.o) < 0) { Me.rm = Bag.Add(Me.rm, r.o); p += Teaches(r, r.lv) * 5; Bag.Tell("First " + Name(r.o)); }
            if (r.slow > 0) { Me.ck = r.o; Me.cn = give; Me.ct = Home.Now + r.slow * 60; } else Give(r.o, give); Gain(r.c, p); Save(); Bag.Save(); Quests.Do("craft", r.o, give); return true;
        }
        public static void Empty() { if (!CaskFull || CaskLeft > 0) return; var g = Good(Me.ck); if (g == null && MD.Item(Me.ck) == null) { Me.ck = ""; Me.cn = 0; Save(); return; } if (!Room(Me.ck, Me.cn)) { Menus.Say("No room for it"); return; } Give(Me.ck, Me.cn); Me.ck = ""; Me.cn = 0; Save(); Sfx.Play("gulp", .5f); }

        // ---- orders: always one, no clock on it; another one if it does not suit ----
        public static CRecipe Order(CCraft c, out int n) { var L = Of(c).FindAll(r => Knows(r) && Level(c.k) >= r.lv && r.slow == 0); n = 0; if (L.Count == 0) return null; if (L.Count > 6) L.RemoveRange(0, L.Count - 6); int h = (Me.od * 7919 + 13) % 9973; n = 2 + h % 3; return L[h / 3 % L.Count]; }
        public static int OrderPay(CRecipe r, int n) { return Mathf.CeilToInt(Value(r.o) * n * 1.4f) + 5; }
        public static bool Hand(CCraft c) { int n; var r = Order(c, out n); if (r == null || Count(r.o) < n || !Take(r.o, n)) return false; Me.od = (Me.od + 1) % 100000; int pay = OrderPay(r, n); Gain(c.k, Teaches(r, Level(c.k)) * n * 1.5f); Save(); Bag.Marks(pay); Sfx.Play("metal", .6f); return true; }
        public static void Skip() { Me.od = (Me.od + 1) % 100000; Save(); }

        // ---- a brew at work. One at a time, never in a duel, and never on top of the ember draught or the stone salve ----
        static CGood brew; static float until; static float healed; public static CGood Brew { get { return brew != null && Time.time < until ? brew : null; } } public static float Left { get { return Brew == null ? 0 : until - Time.time; } }
        static void Stop() { brew = null; until = 0; }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void Fresh() { read = false; f = null; wanted = -1; healed = 0; Forget(); Hands.Drop(); Hands.Away(); }
        public static float Lasts(CGood g) { foreach (var r in F.recipes) if (r.o == g.k && Has(r.c)) return g.s * Craft(r.c).lasts; return g.s; }
        public static bool Drink(string k) { var g = Good(k); var P = Game.I != null ? Game.I.hero : null; if (g == null || string.IsNullOrEmpty(g.e) || P == null || P.down || Duel.On || !Take(k, 1)) return false; brew = g; until = Time.time + Lasts(g); Save(); Menus.Say(g.n + ", " + Mathf.RoundToInt(Lasts(g) / 60) + " minutes"); Sfx.Play("gulp", .8f); Quests.Do("eat", k); return true; }
        static bool Works(string e) { return Brew != null && brew.e == e && !Duel.On; }
        public static float Eye { get { return On && Works("eye") ? brew.a : 0; } }
        /// the factor Bag.Bonus takes over; 1 when nothing is at work
        public static float Of(string stat) { return Of_(stat) * Body.Worth(stat); /* BODY: the skills of the body */ }
        static float Of_(string stat)
        {
            if (!On || Brew == null || Duel.On) return 1; switch (stat) { case "damage": return Bag.Left("ember") > 0 ? 1 : brew.e == "damage" ? 1 + brew.a : brew.e == "night" ? 1 + brew.a * (Quests.Night ? 1 : .3f) : 1; case "taken": return brew.e == "taken" && Bag.Left("salve") <= 0 ? 1 - brew.a : 1; case "energy": case "stamina": case "walk": return brew.e == stat ? 1 + brew.a : 1; }
            return 1;
        }
        public static string Does(CGood g)
        {
            string p = Mathf.RoundToInt(g.a * 100) + "%"; switch (g.e) { case "walk": return "You walk " + p + " faster while nobody fights"; case "energy": return "Abilities cost less: your energy counts for " + p + " more"; case "stamina": return "Your stamina counts for " + p + " more"; case "taken": return "Creatures hurt you " + p + " less"; case "damage": return "Your blows do " + p + " more to creatures"; case "night": return "By night your blows do " + p + " more to creatures, by day " + Mathf.RoundToInt(g.a * 30) + "%"; case "dodge": return "Every dodge gives back " + g.a + " stamina"; case "parry": return "Every parry gives back " + g.a + " health"; case "kill": return "Whatever you beat gives back " + g.a + " health"; case "eye": return "One more from " + p + " of all you gather"; case "lamp": return "Once, when you fall below a quarter of your health, it gives back " + g.a + " and is used up"; } return "";
        }

        // ---- every frame, and whatever happens in the game ----
        public static void Tick(float dt)
        {
            if (!On) { if (Hands.Busy) Hands.Drop(); return; } Hands.Tick(dt); var P = Game.I != null ? Game.I.hero : null; if (P == null) return; if (Works("lamp") && !P.down && P.hp > 0 && P.hp < 25) { float a = brew.a; Stop(); P.Heal(a); Fx.Pillar(P.pos, 1, Fx.Gold); Hud.Note("The last lantern", 1.6f); }
        }
        public static void Heard(string what, string which, int n)
        {
            if (!On || n < 1) return; var P = Game.I != null ? Game.I.hero : null; if (P != null && !P.down) { if (what == "parry" && Works("parry")) P.HealQuiet(brew.a); else if (what == "dodge" && Works("dodge") && !P.peace) P.stamina = Mathf.Min(100, P.stamina + brew.a / P.Pool); else if (what == "kill" && Works("kill") && Time.time > healed) { healed = Time.time + .1f; /* a lord is told of three times */ P.HealQuiet(brew.a); } }
            bool any = false; foreach (var r in F.recipes) { if (r.src != "do" || !Has(r.c) || Array.IndexOf(Me.rk, r.o) >= 0) continue; if (!(r.ev == what || r.ev == "night" && what == "gather" && Quests.Night) || r.w != null && r.w.Length > 0 && Array.IndexOf(r.w, which) < 0) continue; var b = Me; int i = Array.IndexOf(b.dk, r.o); if (i < 0) { b.dk = Bag.Add(b.dk, r.o); b.dn = Bag.Add(b.dn, 0); i = b.dk.Length - 1; } b.dn[i] = Mathf.Min(r.n, b.dn[i] + n); any = true; if (b.dn[i] >= r.n) { b.rk = Bag.Add(b.rk, r.o); Bag.Tell("New recipe: " + Name(r.o)); Sfx.Play("level", .5f); } } if (any) Save();
        }

        // ---- to try things out in the editor ----
        public static void DevUp() { foreach (var c in F.crafts) { int i = Array.IndexOf(Me.cr, c.k); if (i >= 0) Me.cp[i] = From(Mathf.Min(Top, Level(c.k) + 10)); } Save(); }
        public static void DevGoods() { foreach (var g in F.goods) if (string.IsNullOrEmpty(g.e)) Give(g.k, 10, false); foreach (var r in F.recipes) foreach (var s in r.i) { int n; var k = MD.Key(s, out n); if (Good(k) == null && Bag.Count(k) < 10) Bag.Put(k, 10 - Bag.Count(k)); } Save(); }
        public static void DevRecipes() { foreach (var r in F.recipes) if (r.src != "start" && Array.IndexOf(Me.rk, r.o) < 0) Me.rk = Bag.Add(Me.rk, r.o); Save(); }
    }
}
