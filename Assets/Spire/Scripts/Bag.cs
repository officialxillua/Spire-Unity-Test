// What a hero owns: marks, goods, gear worn and carried, stat points, horses, pets, a house. Every class keeps its own, saved in PlayerPrefs.
// Nothing here changes a fight by itself. Bonus(..) gives the numbers; the fight may ask for them.
using System;
using System.Collections.Generic;
using UnityEngine;

namespace SpireTest
{
    [Serializable] public class HorseS { public int coat, cloth; public string n; }
    [Serializable] public class PetS { public string k, n; public int a, f, o; }
    [Serializable] public class FishS { public string k; public int n, cm; }
    [Serializable]
    public class BagS
    {
        public int v = 1, m = 40, z, hd, lamp = 1, bait, pole, home = -1, horse, luck; public string name = ""; public string[] k = new string[0]; public int[] n = new int[0]; public int cf, cl; public int mk; /* 1: the mask is hidden */ public int cs, ch, ah, ca; /* ca: which parts show the armour although a costume is on */ /* the costume, and which parts are off: Costume.cs */ public string[] ma; /* how well the abilities are mastered: Mastery.Pack */ public string[] dy; /* the dyes of the outfits: Dyes.Keep */ public int[] rw, re, rc; /* how fine the gear is, only in the save: Refine.Apart */ public int[] jw, je, jc; /* necklaces, rings and earrings, only in the save: Jewel.Apart */ public int[] w = new int[12], e = new int[0], c = new int[0], sp = new int[5]; public int[] own = new int[0], poles = { 0 }, furn = new int[0]; public HorseS[] mh = new HorseS[0]; public PetS[] pt = new PetS[0]; public FishS[] fi = new FishS[0]; public string[] lk = new string[0]; public int[] ln = new int[0]; public string[] fr = new string[0]; public HouseS[] hs = new HouseS[0]; public int bk; public BankTx bt; /* the last change at the bank: Bank.cs */
    }
    public class Got { public string s, pic; public int code, rare; public float t; }

    public static class Bag
    {
        public const int Room = 24, Stack = 250 /* was 20 (Owen, 1 January); the same number in WieldCore.cs and Bank.cs */, More = 8, Chest = 60 /* the old chest: what still lands in it goes on into the bank */, StatMost = 200, StatPerLevel = 4;
        public static readonly string[] Stats = { "Health", "Energy", "Stamina", "Defence", "Attack" };
        static BagS me; static string at = "", bench; static readonly Dictionary<string, float> until = new Dictionary<string, float>(); static readonly List<Vector2> eating = new List<Vector2>();
        public static readonly List<Got> News = new List<Got>();   // what was picked up, for the corner of the screen
        static string Id { get { return Wield.As ?? bench ?? (Game.I != null && Game.I.hero != null ? Game.I.hero.c.id : "blade"); } } // WEAPON
        public static string Class { get { return Id; } } public static int HeroLevel { get { return Game.I != null && Game.I.hero != null ? Game.I.hero.level : 1; } }
        public static BagS Me { get { if (me == null || at != Wield.One(Id)) Load(); return me; } } // WEAPON
        static string Key(string id) { return Who.P + "spire.unity." + id + ".bag"; }
        static BagS Read(string id) { MD.Load(); BagS b = null; var s = PlayerPrefs.GetString(Key(id), ""); if (s != "" && !In.Robot) try { b = Wield.Read(s); } catch (Exception) { } if (b != null) { Jewel.Together(b); Refine.Together(b); } if (b != null) { Wield.Mend(b, Id); } return b ?? Fresh(id); } // WEAPON
        static void Load() { at = Wield.One(Id); me = Read(at); if (me.w == null || me.w.Length != 12) me.w = Fresh(at).w; if (me.sp == null || me.sp.Length != 5) me.sp = new int[5]; if (me.hs == null) me.hs = new HouseS[0]; if (me.home >= 0 && me.home < 3 && me.hs.Length == 0) { me.hs = new[] { new HouseS { d = Home.Lots[me.home].room } }; me.home = -1; } Commons.Join(me, at); Bank.Join(me, at); } // WEAPON
        // a new hero: the outfit of the class, an ash weapon, forty marks and something to eat
        public static BagS Fresh(string id) { if (id == Wield.Man) id = Id; var b = new BagS(); for (int s = 0; s < 6; s++) if (Gear.Has(id, 0, s)) b.w[s] = Gear.Code(s, 0); b.w[7] = Gear.Code(7, 1); b.w[8] = Gear.Code(8, 1); b.k = new[] { "bread", "tonic" }; b.n = new[] { 3, 1 }; return Wield.Fresh(b, id); } // WEAPON
        public static BagS Other(string id) { id = Wield.One(id); return id == at && me != null ? me : Read(id); } // WEAPON
        public static void Save() { if (me == null || In.Robot || Who.Between || Menus.Showing || !Heroes.Has(at)) return; Mastery.Pack(me); int[] w, e, c; Jewel.Apart(me, out w, out e, out c); string s; try { Refine.Apart(me, w, e, c); s = JsonUtility.ToJson(me); } finally { me.w = w; me.e = e; me.c = c; me.jw = me.je = me.jc = me.rw = me.re = me.rc = null; } PlayerPrefs.SetString(Key(at), s); Commons.Save(me, at); PlayerPrefs.Save(); }
        // for the photos: a bag that is never saved
        public static void Bench(BagS b, string id) { Jewel.Together(b); me = b; at = id; bench = null; } public static void Forget() { me = null; at = ""; until.Clear(); Commons.Forget(); Bank.Forget(); }

        // ---- goods ----
        public static int Count(string k) { var b = Me; return FoodCore.All(b.k, b.n, k); } /* of all rarities */ public static int Own(string k) { var b = Me; return FoodCore.Own(b.k, b.n, k); } /* this pile alone */ public static bool Fits(string k, int n) { int c = Own(k), more = Piles(c + n) - Piles(c); return more == 0 || Used + more <= Cap; } // FOOD
        static void Set(string k, int n) { var b = Me; int i = Array.IndexOf(b.k, k); if (i < 0) { if (n <= 0) return; b.k = Add(b.k, k); b.n = Add(b.n, n); } else if (n > 0) b.n[i] = n; else { b.k = Cut(b.k, i); b.n = Cut(b.n, i); } }
        public static T[] Add<T>(T[] a, T v) { var o = new T[a.Length + 1]; a.CopyTo(o, 0); o[a.Length] = v; return o; } public static T[] Cut<T>(T[] a, int i) { var o = new List<T>(a); o.RemoveAt(i); return o.ToArray(); }
        public static int Cap { get { return Room + Me.z * More + (int)Sum(3); } }
        static int Piles(int n) { return (n + Stack - 1) / Stack; }
        public static int Used { get { var b = Me; int u = b.e.Length; foreach (int n in b.n) u += Piles(n); return u; } }
        public static bool Full { get { return Used >= Cap; } }
        public static int Put(string k, int n = 1, bool tell = false) { int was = Own(k), got = 0; for (; got < n; got++) { if (Piles(was + got + 1) > Piles(was + got) && Used + Piles(was + got) - Piles(was) >= Cap) break; } if (got > 0) { Set(k, was + got); if (tell) Tell(k, got); } if (got < n) Menus.Say("Your bag is full"); Save(); return got; } // FOOD
        public static bool Take(string k, int n = 1) { if (Count(k) < n) return false; while (n > 0) { var q = FoodCore.Least(Me.k, Me.n, k); if (q == null) break; int c = Own(q), t = Math.Min(n, c); Set(q, c - t); n -= t; } Save(); return true; } // FOOD: the least first
        public static void Tell(string k, int n) { var i = MD.Item(k); News.Add(new Got { s = i.n + (n > 1 ? "  x" + n : ""), pic = k, rare = i.r }); if (News.Count > 6) News.RemoveAt(0); }
        public static void Tell(string s) { News.Add(new Got { s = s }); if (News.Count > 6) News.RemoveAt(0); }
        public static void Marks(int n, bool tell = true) { Me.m = Mathf.Max(0, Me.m + n); if (tell && n > 0) News.Add(new Got { s = n + " marks", pic = "$" }); Save(); }
        // eat, drink, or rub in
        public static bool Use(string k)
        {
            k = FoodCore.Least(Me.k, Me.n, k) ?? k; /* FOOD */ var i = MD.Item(k); var P = Game.I.hero; if (i == null || P.down) return false; if (i.bf > 0) { if (!Take(k)) return false; until[k] = Time.time + 300; Menus.Say(i.n + ", five minutes"); Sfx.Play("gulp", .8f); Quests.Do("eat", k); return true; } if (i.h <= 0) return false; if (P.hp >= 100) { Menus.Say("You are in full health"); return false; } if (!Take(k)) return false;
            float h = i.h * (i.kind == "food" ? 1 + Sum(1) / 100 : 1); if (i.s > 0) eating.Add(new Vector2(h / i.s, i.s)); else P.HealQuiet(h); Sfx.Play(i.kind == "food" ? "heal" : "gulp", .7f); Quests.Do("eat", FoodCore.Base(k)); return true; // FOOD
        }
        public static float Left(string k) { float t; return until.TryGetValue(k, out t) ? Mathf.Max(0, t - Time.time) : 0; }
        static readonly string[] quick = { "tonic", "elixir", "stew", "roast", "pie", "troutdish", "grilled", "venison", "meat", "bread", "game" }; public static string Quick { get { foreach (var k in quick) if (Count(k) > 0) return k; return null; } } // HUD-LAY: asked for in every picture
        public static void Tick(float dt) { Crafts.Tick(dt); for (int i = eating.Count - 1; i >= 0; i--) { var e = eating[i]; Game.I.hero.HealQuiet(e.x * Mathf.Min(dt, e.y)); e.y -= dt; if (e.y <= 0) eating.RemoveAt(i); else eating[i] = e; } }

        // ---- gear ----
        public static bool CanWear(int c) { return Wield.On ? Wield.Can(c) : Gear.Fits(Id, c) && HeroLevel >= Gear.Level(Id, c); } // WEAPON
        // from = 0 the bag, 1 the chest. What was worn goes back to the same place
        public static bool Wear(int i, bool chest = false) { if (Wield.On && !chest) { int k_ = Wield.Wear(i); if (k_ >= 0) return k_ == 1; } var b = Me; var L = chest ? b.c : b.e; if (i < 0 || i >= L.Length) return false; int c = L[i], s = Gear.Place(c), o = b.w[s]; if (!Gear.Fits(Id, c)) { Menus.Say(Wield.Word("Made for another class")); return false; } if (Wield.LevelFor(c) < Gear.Level(Id, c)) { Menus.Say("You need level " + Gear.Level(Id, c)); return false; } if (o != 0) L[i] = o; else L = Cut(L, i); if (chest) b.c = L; else b.e = L; b.w[s] = c; Sfx.Play("metal", .6f); Save(); return true; } // WEAPON
        public static bool Off(int s) { if (Wield.On && s == WieldCore.Hand) return Wield.Lay(Wield.Place); var b = Me; int c = b.w[s]; if (c == 0) return false; int f, w, x; Gear.Extra(Id, c, out f, out w, out x); if (Used + 1 > Cap - x) { Menus.Say("Your bag is full"); return false; } b.w[s] = 0; b.e = Add(b.e, c); Sfx.Play("whoosh", .5f); Save(); return true; } // WEAPON
        public static bool Give(int c, bool tell = false) { c = Wield.Tag(Id, c); if (Full) { Menus.Say("Your bag is full"); return false; } Me.e = Add(Me.e, c); if (tell) News.Add(new Got { s = Gear.Name(Id, c), code = c, rare = Gear.Rarity(Id, c) }); Save(); return true; } // WEAPON
        // 0 armour, 1 food, 2 pace in town, 3 room, 4 damage: of all one wears
        static float Sum(int q) { float o = 0; var id = Id; foreach (int c in Me.w) if (c != 0) { int f, w, b; Gear.Extra(id, c, out f, out w, out b); o += q == 0 ? Gear.Armour(id, c) : q == 1 ? f : q == 2 ? w : q == 3 ? b : Gear.Damage(id, c); } return o; }

        // ---- stat points: four for every level ----
        public static int Free { get { int n = StatPerLevel * HeroLevel; foreach (int v in Me.sp) n -= v; return Mathf.Max(0, n); } }
        public static void Spend(int i, int n) { n = Mathf.Min(n, Mathf.Min(Free, StatMost - Me.sp[i])); if (n < 1) return; Me.sp[i] += n; Save(); } public static void Back() { Me.sp = new int[5]; Save(); }
        // what gear, points and draughts are worth: "armour" points; "health", "energy", "stamina" and "damage" as factors (1.1 is a tenth more); "taken" is what is left of a blow; "food", "walk" as factors; "room" places
        public static float Bonus(string stat) { return Bonus_(stat) * Crafts.Of(stat) * OneTree.Worth(stat); }
        static float Bonus_(string stat)
        {
            var p = Me.sp; switch (stat) { case "armour": return Sum(0); case "health": return 1 + .01f * p[0]; case "energy": return 1 + .01f * p[1]; case "stamina": return 1 + .01f * p[2]; case "taken": return (Left("salve") > 0 ? .8f : 1) / (1 + .0065f * Sum(0)) / (1 + .0025f * p[3]); case "damage": return (1 + .0025f * p[4]) * (1 + Sum(4) / 100) * (Left("ember") > 0 ? 1.15f : 1); case "food": return 1 + Sum(1) / 100; case "walk": return 1 + Sum(2) / 100; case "room": return Sum(3); case "speed": { float o = 0; foreach (int c in Me.w) o += Jewel.Speed(c); return 1 + o / 100; } case "flat": { float o = 0; foreach (int c in Me.w) o += Jewel.Flat(c); return o; } }
            return 1;
        }

        // ---- the counters ----
        public static bool Pay(int n) { if (Me.m < n) { Menus.Say("You need " + (n - Me.m) + " more marks"); return false; } Me.m -= n; Sfx.Play("metal", .35f); Save(); return true; }
        public static bool Buy(string k, int n = 1) { var i = MD.Item(k); if (i.b <= 0 || Full && Own(k) % Stack == 0 || !Pay(i.b * n)) { if (Full) Menus.Say("Your bag is full"); return false; } int got = Put(k, n); if (got < n) Marks((n - got) * i.b, false); return got > 0; } // FOOD
        public static bool Buy(int c) { if (Full) { Menus.Say("Your bag is full"); return false; } if (!Pay(Gear.Price(Id, c))) return false; return Give(c); }
        public static void Sell(string k, int n) { n = Mathf.Min(n, Own(k)); if (n < 1 || !Take(k, n)) return; int v = MD.Item(k).v * n; Marks(v, false); Sfx.Play("metal", .5f); Quests.Do("sell", "", v); } // FOOD
        public static void Sell(int i) { var b = Me; int v = Gear.Worth(Id, b.e[i]); b.e = Cut(b.e, i); Marks(v, false); Sfx.Play("metal", .5f); Quests.Do("sell", "", v); }
        public static bool Can(RecipeD r) { if (Me.m < r.f) return false; foreach (var s in r.i) { int n; var k = MD.Key(s, out n); if (Count(k) < n) return false; } return true; }
        public static bool Make(RecipeD r) { if (!Can(r)) return false; if (Food.Dish(r.o)) return Food.Cook(r); /* FOOD */ bool gear = r.o[0] == '#'; if (gear && Full) { Menus.Say("Your bag is full"); return false; } foreach (var s in r.i) { int n; var k = MD.Key(s, out n); Take(k, n); } Me.m -= r.f; if (gear) { int c = int.Parse(r.o.Substring(1)); Give(c); Quests.Do("craft", "gear"); if (Gear.Rank(Id, c) > 4) Quests.Do("craft5", ""); } else { Put(r.o, r.n); Quests.Do("craft", r.o, r.n); } Sfx.Play("metal", .8f); Save(); return true; }
        public static bool BiggerBag() { if (Me.z >= Gear.MoreBag.Length || !Pay(Gear.MoreBag[Me.z])) return false; Me.z++; Save(); return true; }
        public static bool Owns(int set) { var b = Me; var id = Id; for (int s = 0; s < 6; s++) if (Gear.Has(id, set, s)) { int c = Wield.Tag(id, Gear.Code(s, set)); if (!Gear.Same(b.w[s], c) && !Array.Exists(b.e, v => Gear.Same(v, c)) && !Array.Exists(b.c, v => Gear.Same(v, c)) && !Bank.Holds(id, c)) return false; } return true; } // WEAPON
        // a whole outfit: pieces one has are put on, missing ones are made when it was paid for
        public static void WearSet(int set, int dye, bool make) { var b = Me; var id = Id; for (int s = 0; s < 6; s++) { if (!Gear.Has(id, set, s)) continue; int c = Wield.Tag(id, Gear.Code(s, set, dye)), o = b.w[s], fine = Gear.Plus(o); if (!Gear.Same(o, c)) { fine = 0; if (!Array.Exists(b.e, v => Gear.Same(v, c))) Bank.Fetch(id, c); int i = Array.FindIndex(b.e, v => Gear.Same(v, c)), j = Array.FindIndex(b.c, v => Gear.Same(v, c)); if (i >= 0) { fine = Gear.Plus(b.e[i]); b.e = Cut(b.e, i); } else if (j >= 0) { fine = Gear.Plus(b.c[j]); b.c = Cut(b.c, j); } else if (!make) continue; if (o != 0) { if (!Full) b.e = Add(b.e, o); else b.c = Add(b.c, o); } } b.w[s] = Gear.With(c, fine); } Save(); Bank.Sweep(); } // WEAPON

        // ---- what a lord of the Spire leaves behind: marks, and now and then a piece of his armour or a weapon. Called by the game when a lord falls ----
        /// what a lord may leave besides marks: a third of the time a piece of armour, else now and then a weapon for this class. And, apart from that, a necklace, a ring or earrings
        public static List<int> Roll(int floor)
        {
            var l = new List<int>(); int r = floor < 5 ? 0 : floor < 8 ? 1 : 2; if (UnityEngine.Random.value < .35f) l.Add(Gear.Code(UnityEngine.Random.Range(0, 6), 29 + r)); else if (UnityEngine.Random.value < .15f) { int c = Gear.Spire(Wield.Found(Id), r); if (c != 0) l.Add(c); } // WEAPON
            int j = Jewel.Roll(floor); if (j != 0) l.Add(j); return l;
        }

        // ---- horses, pets, houses, fish ----
        public static bool BuyHorse(int coat, string n) { if (Me.mh.Length >= 4) { Menus.Say("Four horses are the most"); return false; } if (!Pay(MD.F.horses[coat].b)) return false; Me.mh = Add(Me.mh, new HorseS { coat = coat, n = n }); Save(); return true; }
        public static bool AddPet(string k) { if (Me.pt.Length >= 6) { Menus.Say("Six animals are the most"); return false; } foreach (var q in Me.pt) q.o = 0; var d = Array.Find(MD.F.pets, p => p.k == k); Me.pt = Add(Me.pt, new PetS { k = k, n = d.n, o = 1 }); Save(); return true; }
        public static bool Feed(int i) { var q = Me.pt[i]; var d = Array.Find(MD.F.pets, p => p.k == q.k); foreach (var f in d.eats) if (Count(f) > 0) { Take(f); Quests.Do("feed"); bool was = q.a >= 100; q.a = Mathf.Min(100, q.a + (f == "mash" ? 10 : 6)); Menus.Say(q.n + " likes the " + MD.Item(f).n.ToLower()); if (!was && q.a >= 100) Menus.Say(q.n + " has grown up"); Save(); return true; } Menus.Say("Nothing " + q.n + " would eat in your bag"); return false; }
        public static FishS Fish(string k) { return Array.Find(Me.fi, f => f.k == k); }
        public static void Caught(string k, int cm) { var f = Fish(k); if (f == null) { f = new FishS { k = k }; Me.fi = Add(Me.fi, f); } f.n++; f.cm = Mathf.Max(f.cm, cm); Food.Find(k, 1); Quests.Do("fish", k); Save(); } // FOOD

        // ---- life skills: points for each, a level every 25 times a square ----
        public static int Life(string k) { int i = Array.IndexOf(Me.lk, k); return i < 0 ? 0 : Me.ln[i]; } public static int LifeLevel(int x) { return 1 + (int)Math.Floor(Math.Sqrt(x / 25.0)); } public static int LifeFrom(int l) { return 25 * (l - 1) * (l - 1); }
        public static void Learn(string k, float n) { if (n <= 0) return; int a = Life(k), b = a + Mathf.Max(1, Mathf.RoundToInt(n)), i = Array.IndexOf(Me.lk, k); if (i < 0) { Me.lk = Add(Me.lk, k); Me.ln = Add(Me.ln, b); } else Me.ln[i] = b; if (LifeLevel(b) > LifeLevel(a)) Tell(Array.Find(MD.F.skills, s => s.k == k).n + " level " + LifeLevel(b)); }
    }
}
