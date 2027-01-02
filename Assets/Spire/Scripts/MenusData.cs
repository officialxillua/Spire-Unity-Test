// The tables behind the new menus, brought over from the browser game: goods, gear, shops, recipes, quests, fish, pets, houses. Read from Resources/SpireMenus/menus.json; change that file to balance, no code needed.
using System;
using System.Collections.Generic;
using UnityEngine;

namespace SpireTest
{
    // k key, n name, t text, kind which counters buy it, v what they give, b what it costs (0: not sold), h health over s seconds, bf lasts five minutes, r how rare, ic place on the sheet of pictures
    [Serializable] public class ItemD { public string k, n, t, kind; public int v, b, h, s, bf, r, ic; }
    [Serializable] public class RecipeD { public string o; public int n, f; public string[] i, k; }
    [Serializable] public class ShopD { public string n, k, t, keeper; public int town, face; public float x, z; public string[] s, buys, gear; public int[] lamps; }
    // l what the screen says, e what happens, w which, n how many, c only at night or by day, at/x/z where, r how near (0: nine metres), nd what has to be brought
    [Serializable] public class GoalD { /* near: counts only beside this creature, or with a piece of rank 5 on (worn 5); soft: whoever is beaten here lives on, 1 trots off, 2 lies down and sleeps; roam: this hunt leads from camp to camp */ public string near; public int soft, roam; /* seq: waits for the steps above it */ public int seq; /* say: the last words of whoever is led there */ public string say; public string l, e, c, at; public string[] w, nd; public int n, city; public float x, z, r; }
    // what somebody says while a part runs: n who, t the line, when under which condition (Quests.Is). WordD: how somebody greets for good afterwards, c after which answer (0: any)
    [Serializable] public class LineD { public string n, t, when; }
    /// somebody who only stands there while a part of a chapter runs, and says a few things (QuestThings.cs)
    [Serializable] public class FolkD { public string n, trade; public int fem; public float x, z; public string[] t; }
    [Serializable] public class WordD { public string n, t, when, till; public int c; }
    // r: what is answered to a choice
    [Serializable] public class ChoiceD { public string l, t, pet, r; public int m; public string[] i; }
    [Serializable] public class PartD { /* sad: counts only in the saddle; fx, fz: where the clock starts, else it starts with the first step */ public int sad; public float fx, fz; /* keep: the choice of this part is a real one and stays, though the quest goes on */ public int keep; /* q: what the page asks when all steps are done and one has to decide */ public string q; public LineD[] say; public FolkD[] folk; public string t; public int tm, nh; public GoalD[] o; public ChoiceD[] ch; }
    [Serializable] public class QuestD { /* of: which old one these are the new words for */ public int of; /* id: the name by which other quests ask for it; after: what has to be done first; nw: a new one, off for players until "newq" at the top of the file is true; end: a last word when it is over */ public string end; /* hid: nobody gives it, it begins when this happens ("look well"); gf: furniture as a reward; v: the versions of a job, the day says which */ public string hid; public string[] gf; public PartD[] v; public string id; public string[] after; public WordD[] res; public string n, t, g; public int nw, x, m, lv, tm, nh; public string[] i; public GoalD[] o; public PartD[] p; }
    [Serializable] public class FeatD { public string n, t, e; public string[] w; public int[] s; public float b; }
    [Serializable] public class GiverD { public string n, say; public int[] s, l; public int d, face, nw, fem; public float x, z; }
    [Serializable] public class WearD { public string id, weapon, off; public string[] sets, texts, pics; public int[] have; }
    [Serializable] public class FishD { public string k, n, t, water, when; public int lo, hi, r, v; }
    [Serializable] public class PoleD { public string n, t, x; public int b; }
    [Serializable] public class HorseD { public string n, t; public int b; }
    [Serializable] public class PetD { public string k, n, grown; public string[] eats, finds; }
    [Serializable] public class HomeD { public string n, t; public int b, c; public float w, d; }
    [Serializable] public class FurnD { public string n, t; public int b, cat; public string[] x; }
    [Serializable] public class LifeD { public string k, n, t; }
    [Serializable] public class NewsD { public string v, at; public string[] s; }
    [Serializable] public class MenuFile
    {
        public bool newq; public ItemD[] items; public RecipeD[] recipes; public ShopD[] shops; public QuestD[] story, jobs, tales, talesNew, jobsNew, storyNew; public FeatD[] feats; public int[] featX, featM; public GiverD[] givers;
        public string[] plain, parts, plainT, ash, lampN, lampT, comPics; public WearD[] wear; public FishD[] fish; public PoleD[] poles; public HorseD[] horses; public string[] cloths, clothC, horseNames; public PetD[] pets; public HomeD[] homes; public FurnD[] furn; public string[] furnCats, dyes, dyeNames, emotes; public LifeD[] skills; public NewsD[] log;
    }

    public static class MD
    {
        public static MenuFile F; static readonly Dictionary<string, ItemD> by = new Dictionary<string, ItemD>(); static readonly Dictionary<string, WearD> wear = new Dictionary<string, WearD>(); static readonly Dictionary<string, int> pic = new Dictionary<string, int>();
        public static void Load()
        {
            if (F != null) return; var t = Resources.Load<TextAsset>("SpireMenus/menus"); if (t == null) throw new Exception("Spire: menus.json is missing from Resources/SpireMenus"); F = JsonUtility.FromJson<MenuFile>(t.text); F.skills = Hearing.Enlist(F.skills); /* HEAR */ if (!F.newq && !Quests.Editor) F.givers = Array.FindAll(F.givers, g => g.nw == 0);
            foreach (var i in F.items) by[i.k] = i; foreach (var w in F.wear) { wear[w.id] = w; for (int i = 0; i < w.pics.Length; i++) pic[w.id + "_" + w.pics[i]] = i; } for (int i = 0; i < F.comPics.Length; i++) pic["com_" + F.comPics[i]] = i;
        }
        public static ItemD Item(string k) { Load(); ItemD i; if (by.TryGetValue(k, out i)) return i; i = Food.Make(k); if (i == null) i = Refine.Item(k); if (i == null) i = BossParts.Item(k); /* PART: a piece of a boss */ if (i == null) i = Giants.Item(k); /* GIANT: a trophy, a giant as the longest fish */ if (i != null) by[k] = i; return i; } // FOOD: a better one is made from the plain one, once
        public static WearD Wear(string id) { Load(); return wear[id]; }
        public static int Pic(string k) { int i; return pic.TryGetValue(k, out i) ? i : -1; }
        // "meat 2" is two pieces of meat
        public static string Key(string s, out int n) { int i = s.IndexOf(' '); n = 1; if (i < 0) return s; int.TryParse(s.Substring(i + 1), out n); return s.Substring(0, i); }
        public static string List(string[] L) { var o = new List<string>(); foreach (var s in L) { int n; var k = Key(s, out n); o.Add((n > 1 ? n + " " : "") + Item(k).n); } return string.Join(", ", o.ToArray()); }
    }

    // A piece of gear is one whole number, the same as in the browser game: (place + 1) * 8192 + kind * 16 + dye.
    // Kinds: 0 the outfit of the class, 1 to 12 its other outfits, 20 and 21 plain clothes, 22 to 28 the gear of the shops, 29 to 40 what the Spire leaves behind. Lanterns 1 to 5. Weapons and off hands 1 to 7, weapons of the Spire from 32
    public static class Gear
    {
        public static readonly string[] Places = { "Head", "Chest", "Hands", "Legs", "Feet", "Back", "Lantern", "Weapon", "Off hand", "Necklace", "Ring", "Earrings" }, Rare = { "Common", "Uncommon", "Rare", "Epic", "Legendary" }; static readonly string[] Bits = { "headgear", "top", "gloves", "lower part", "boots", "back" }, Kin = { "blade", "shield", "archer", "wizard", "warlock", "necro", "dance", "healer", "brawl" }, Kin2 = { "ironfist", "cleric", "druid" };
        /// the weapons that the Spire has for the three newer classes: kinds 320 to 328. Which class (or -1)
        static int Newer(int c) { int n = Kind(c); return Place(c) == 7 && n > 319 && n < 329 ? (n - 320) / 3 : -1; }
        /// the weapon of the Spire for a class: r 0 to 2. 0: there is none
        public static int Spire(string id, int r) { int k = Array.IndexOf(Kin2, id); if (k >= 0) return Code(7, 320 + k * 3 + r); k = Array.IndexOf(Kin, id); return k < 0 ? 0 : Code(7, 32 + k * 3 + r); }
        public static readonly Color[] RareC = { new Color(.96f, .95f, .90f), new Color(.52f, .86f, .62f), new Color(.38f, .70f, 1), new Color(.76f, .50f, 1), new Color(1, .77f, .28f) };
        static readonly float[] W = { .5f, 1, .4f, .8f, .4f, .3f, 0, 0, .5f, 0, 0, 0 }, PW = { .8f, 1.4f, .8f, 1.1f, .8f, .8f, 0, 1.6f, 1, 1, 1, 1 }; static readonly int[] LampR = { 0, 1, 3, 4, 6, 7 }, LampP = { 0, 60, 180, 450, 900, 2000 }, Three = { 5, 7, 10 }, Up = { 8, 8, 9, 9, 10, 10, 11, 11, 11 }, Sold = { 8, 25, 90, 50, 50, 55, 55, 100, 100, 110, 110, 140 }; public static readonly int[] MoreBag = { 150, 400, 1000, 2500 };
        public static int Code(int place, int kind, int dye = 0) { return (place + 1) * 8192 + kind * 16 + dye; } /* how fine it is, 0 to 10 (Refine.cs): far above all the rest */ const int PlusAt = 24, PlusMask = 15 << PlusAt; public static int Plus(int c) { return (c & PlusMask) >> PlusAt; } public static int Plain(int c) { return c & ~PlusMask; } public static int With(int c, int plus) { return c & ~PlusMask | Mathf.Clamp(plus, 0, RefineRules.Most) << PlusAt; } public static int[] Plain(int[] L) { if (L == null) return null; var o = new int[L.Length]; for (int i = 0; i < o.Length; i++) o[i] = Plain(L[i]); return o; } public static int Place(int c) { return (Plain(c) >> 13) - 1; } public static int Kind(int c) { return c >> 4 & 511; } public static int Dye(int c) { return c & 15; } public static bool Same(int a, int b) { return Plain(a) >> 4 == Plain(b) >> 4; }
        // what lies hidden in the caves: ten weapons, one for each class, and three outfits that fit everybody. Kinds from 64 up: five for each piece, the last of them says how rare
        static readonly int[] CaveL = { 9, 7, 8, 7, 8, 10, 6, 6, 6, 10, 8, 9, 10 }; static readonly string[] CaveC = { "blade", "shield", "archer", "wizard", "warlock", "necro", "dance", "healer", "brawl", "ironfist" }, CaveN = { "Heartwood", "Pot Lid and Ladle", "Long Winter", "The Second Thought", "A Short Book of Long Nights", "Low Tide", "Left and Right of the Fall", "Bucket and Blessing", "The Badger's Nightcap", "Two Cold Handshakes", "Comb Warden|veiled hat|comb plate|smoke gloves|wax apron|bee boots|honey cloak", "Diving Ringer|brass helm|bell plate|net gloves|cork skirt|lead boots|weed cloak", "Weathercock|vane helm|storm coat|wire gloves|kite tails|roof boots|pennant cloak" },
            CaveT = { "The oak let go of it. It still puts out a leaf in spring.", "Stolen from a very good kitchen.", "Ice that never got round to melting.", "It hums when the first one was wrong.", "Mostly blank. It reads you.", "It comes in, and then it goes out.", "One for each bank.", "The twelfth bucket. The others were never good enough.", "For cold evenings. There are no others.", "Left at the watch by somebody in a hurry.", "From the Heart Oak. The bees have been told.", "From the Drowned Bell. It has been under for a while.", "From Windgrave Watch. Always knows where the wind is." },
            CaveW = { "under the oldest oak on the floor", "with the pots in somebody else's cellar by the Broadmere", "kept cool behind the ferns in the cliff west of Fernshade", "in the crack that hums by the crags of Slatewick", "in nobody's garden, south of the Broadmere", "where the lake keeps its bell", "behind falling water at the edge of the world", "at the bottom of a well on the Long Lea", "with the badgers of Emberleaf", "under the watch in the north, where it blows" };
        /// which of them it is, or -1
        public static int Hidden(int c) { int n = Kind(c); return Place(c) != 6 && n >= 239 && n < 304 ? (n - 64) / 5 - 35 : -1; } public static string CaveHint(string id) { int i = Array.IndexOf(CaveC, As(id)); return i < 0 ? "somewhere else" : CaveW[i]; }
        static string As(string id) { return id == "cleric" ? "shield" : id == "druid" ? "healer" : id; }
        public static bool Has(string id, int set, int place) { Wield.OpenSet(ref id, ref set); var w = MD.Wear(id); return set < w.have.Length && (w.have[set] >> place & 1) == 1; } // WEAPON
        public static int Rank(string id, int c) { Wield.Open(ref id, ref c); if (Jewel.Is(c)) return Jewel.Rank(c); int h = Hidden(c); if (h >= 0) return CaveL[h]; int s = Place(c), n = Kind(c); return s == 6 ? LampR[Mathf.Clamp(n, 0, 5)] : s == 7 && n == 59 ? 11 : s > 6 ? n > 31 ? Three[(n - 32) % 3] : n : n > 31 ? Up[n - 32] : n > 28 ? Three[n - 29] : n > 21 ? n - 21 : n > 19 ? 0 : n > 0 ? Mathf.Min(7, 3 + (int)Math.Floor((n - 1) * 4.99 / Mathf.Max(1, MD.Wear(id).sets.Length - 1))) : 2; } // WEAPON
        /// Floor One has only common and uncommon gear (Owen, 1 January): whatever its rank is, it shows as one of these two. Rank, strength and price stay as they are. Rare, epic and legendary wait for the floors above: their pieces will need a mark of their own here
        public static int Rarity(string id, int c) { return Jewel.Is(c) ? Jewel.Rare(c) > 1 ? 1 : 0 : Hidden(c) >= 0 ? 1 : Rank(id, c) > 4 ? 1 : 0; }
        /// the colour by its strength, as it was before: what a dead enemy lets fall is chosen by it (Zones.Piece)
        public static int Grade(string id, int c) { if (Jewel.Is(c)) return Jewel.Rare(c); if (Hidden(c) >= 0) return (Kind(c) - 64) % 5; int r = Rank(id, c); return r > 9 ? 4 : r > 7 ? 3 : r > 5 ? 2 : r > 2 ? 1 : 0; }
        public static int Level(string id, int c) { return Place(c) == 6 ? 1 : Mathf.Clamp(Rank(id, c), 1, 10); }
        public static float Armour(string id, int c) { return Mathf.Floor((float)RefineRules.Up(Rank(id, c) * W[Place(c)], Plus(c), .1) * 10 + .5f) / 10; }
        public static int Damage(string id, int c) { return Place(c) == 7 ? Mathf.RoundToInt((float)RefineRules.Up(Rank(id, c) * 2, Plus(c), .6)) : 0; }
        // the small extras: f food gives this much more, w faster in town, b more room in the bag
        public static void Extra(string id, int c, out int f, out int w, out int b)
        {
            Wield.Open(ref id, ref c); f = w = b = 0; int s = Place(c), n = Kind(c); if (Hidden(c) >= 0) { if (s == 4) w = 12; else if (s == 3) b = 6; else if (s == 1) f = 25; return; } if (s > 5 || n == 20 || n == 21) return; if (n == 40) { b = 8; return; } // WEAPON
            if (n > 31) { bool L = n > 35; if (s == 4) w = L ? 12 : 10; else if (s == 3) b = L ? 6 : 4; else if (s == 1) f = L ? 25 : 20; return; }
            if (n > 21) { switch (s * 10 + n - 21) { case 51: w = 5; break; case 32: b = 2; break; case 3: f = 10; break; case 44: w = 8; break; case 54: f = 15; break; case 36: b = 4; break; case 57: w = 10; break; case 7: f = 10; break; } return; }
            if (n % 3 == 0 && s == 4) w = 8; else if (n % 3 == 1 && s == 3) b = 4; else if (n % 3 == 2 && s == 1) f = 15;
        }
        public static string ExtraSay(string id, int c) { if (Jewel.Is(c)) return Jewel.Say(c); int f, w, b; Extra(id, c, out f, out w, out b); return f > 0 ? "Food gives " + f + "% more" : w > 0 ? "Walks " + w + "% faster in town" : b > 0 ? b + " more places in the bag" : ""; }
        public static int Outfit(int n) { return 1500 + 550 * n; }
        static int Five(double v) { return (int)Math.Floor(v / 5 + .5) * 5; }
        public static int Price(string id, int c) { Wield.Open(ref id, ref c); int s = Place(c), n = Kind(c), r = Rank(id, c); return s == 6 ? LampP[n] : s < 6 && n < 20 ? Five(Outfit(n) * (double)PW[s] / 5.7) : s < 6 && n < 22 ? 5 : Five(50 * Math.Pow(1.55, r - 1) * PW[s]); } // WEAPON
        public static int Worth(string id, int c) { return Mathf.RoundToInt(Worth_(id, c) * (1 + .15f * Plus(c))); } static int Worth_(string id, int c) { Wield.Open(ref id, ref c);if (Jewel.Is(c)) return Jewel.Worth(c); if (Hidden(c) >= 0) return 40 + 25 * Grade(id, c); int s = Place(c), n = Kind(c); return s == 7 && n == 59 ? 140 : s == 7 && n > 31 ? Sold[(n - 32) % 3] : s < 6 && n > 28 ? Sold[n - 29] : s < 6 && n < 20 ? (int)Math.Floor(12 * PW[s] + .5f) : s < 6 && n < 22 ? 1 : Mathf.Max(1, Price(id, c) / 5); } // WEAPON
        public static string Name(string id, int c) { int p = Plus(c); return p > 0 ? "+" + p + " " + Named(id, c) : Named(id, c); }
        static string Named(string id, int c)
        {
            Wield.Open(ref id, ref c); if (Jewel.Is(c)) return Jewel.Name(c); int s = Place(c), n = Kind(c), h = Hidden(c); if (Newer(c) >= 0) return MD.F.plain[7 + (n - 320) % 3] + " " + MD.Wear(Kin2[Newer(c)]).weapon.ToLower(); if (h >= 0) { var q = CaveN[h].Split('|'); return q.Length > 1 ? q[0] + " " + q[Mathf.Min(s, 5) + 1] : q[0]; } var w = MD.Wear(id); if (s == 6) return MD.F.lampN[n]; if (s == 7 && n == 59) return "Brogmar's club"; if (s == 7 && n > 31) { var k = Kin[(n - 32) / 3]; return MD.F.plain[7 + (n - 32) % 3] + " " + (As(id) == k ? w.weapon : MD.Wear(k).weapon); } // WEAPON
            if (s > 6) return MD.F.ash[n - 1] + " " + (s == 7 ? w.weapon : w.off); if (n == 20 || n == 21) return new[] { "Cap", n == 21 ? "Plain robe" : "Linen tunic", "Linen wraps", "Plain trousers", "Plain shoes", "Cape" }[s]; if (n > 21) return MD.F.plain[n - 22] + " " + MD.F.parts[n - 22].Split(',')[s]; return Wield.SetName(id, n) + ", " + Bits[s]; // WEAPON
        }
        public static string Text(string id, int c) { return Wield.Word(Text_(id, c)); } // WEAPON
        static string Text_(string id, int c)
        {
            Wield.Open(ref id, ref c); if (Jewel.Is(c)) return Jewel.Text(c); int s = Place(c), n = Kind(c), h = Hidden(c); if (h >= 0) return CaveT[h] + (s == 7 && !Fits(id, c) && !Wield.On ? " Made for another class." : ""); if (s == 6) return MD.F.lampT[n]; if (s == 7 && n == 59) return "Ironwood, tusks and old embers. It broke the gate of the Ascent once."; if (s == 7 && n > 31) return Wield.On ? "From a lord of the Spire." : Fits(id, c) ? "From a lord of the Spire. Made for your hands." : "From a lord of the Spire. Made for another class, so you can only sell it.";
            if (s == 7) return "Your weapon keeps its shape. A better one hits creatures harder."; if (s == 8) return "Carried in the other hand or at the belt."; if (n < 20) return MD.Wear(id).texts[n]; if (n < 22) return "Simple and clean, nothing special."; return MD.F.plainT[n - 22];
        }
        public static bool Fits(string id, int c) { if (WieldCore.Is(c)) return Place(c) < 6 || WieldCore.Of(c) == id; if (Jewel.Is(c)) return true; if (Newer(c) >= 0) return Kin2[Newer(c)] == id; int n = Kind(c), h = Hidden(c); if (h >= 0) return Place(c) != 7 || h < 10 && CaveC[h] == As(id); return Place(c) != 7 || n < 32 || (n == 59 ? id == "blade" : Kin[(n - 32) / 3] == As(id)); } // WEAPON
        // the sheet of pictures and the place on it
        public static string Sheet(string id, int c, out int i)
        {
            Wield.Open(ref id, ref c); if (Jewel.Is(c)) { i = Jewel.Pic(c); return "gear_jewel"; } if (Newer(c) >= 0) { i = 36 + Kind(c) - 320; return "gear_jewel"; } int s = Place(c), n = Kind(c), h = Hidden(c); if (h >= 0) { i = MD.Pic("com_" + s + "_" + (h + 35)); return "gear_com"; } if (s < 6 && n > 19 || s == 6) { i = MD.Pic("com_" + s + "_" + (n == 21 ? 20 : n)); if (i < 0) i = MD.Pic("com_" + s + "_22"); return "gear_com"; } // WEAPON
            i = MD.Pic(id + "_" + s + "_" + n); if (i < 0 && s == 7 && n > 31 && n < 59) { var k = Kin[(n - 32) / 3]; i = MD.Pic(k + "_7_" + n); if (i >= 0) return "gear_" + k; } for (int k = 0; i < 0 && k < 3; k++) i = MD.Pic(id + "_" + s + "_" + k); return "gear_" + id;
        }
        public static RecipeD Recipe(string id, int c)
        {
            int s = Place(c), r = Rank(id, c); float w = PW[s]; var o = new Dictionary<string, int>(); Action<string, float> a = (k, n) => { int v; o.TryGetValue(k, out v); o[k] = v + Mathf.Max(1, (int)Math.Floor(n + .5f)); };
            if (s > 6 || r > 4) a("bar", (1 + r * .75f) * w * .8f); if (s < 6) a(r < 2 ? "bristle" : "leather", r < 2 ? 3 * w : (1 + r * .6f) * w * .75f); if (s == 7) a("wood", 1 + r * .3f); if (r == 1 && s < 6) a("pelt", 1); if (r == 2) a("bristle", 2 * w); if (r == 3) a(s == 7 ? "tusk" : "pelt", 1); if (r == 4) a("tusk", 2 * w); if (r == 5) a("claw", 3 * w); if (r == 6) a(s < 6 ? "wolfpelt" : "antler", 2 * w); if (r == 7) a(s < 6 ? "bearhide" : "greatantler", 1);
            var L = new List<string>(); foreach (var q in o) L.Add(q.Key + " " + q.Value); return new RecipeD { o = "#" + c, n = 1, f = (int)Math.Floor(Price(id, c) * .15f + .5f), i = L.ToArray(), k = new string[0] };
        }
        // what a shop has on its shelves
        public static List<int> Stock(ShopD S) { var L = new List<int>(); foreach (var g in S.gear) { var q = g.Split('|'); foreach (var r in q[1].Split(',')) foreach (var s in q[0].Split(',')) { int R = int.Parse(r), P = int.Parse(s); L.Add(Code(P, P > 5 ? R : 21 + R)); } Wield.Stock(q[0], q[1], L); } foreach (int n in S.lamps) L.Add(Code(6, n)); return L; } // WEAPON
    }
}
