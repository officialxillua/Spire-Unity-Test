// One hero, the weapon decides how he fights (Owen, 1 January). By Abel. The rules are in WieldCore.cs, old saves in WieldSave.cs, what one sees in WieldPage.cs, the plan in weapon/plan.md.
// There are no classes any more, only weapons, for everybody (Owen, 1 January, 15:14). Inside, the id of a class is the name of a way to use a weapon. Wield.Switch is only off when the old heroes could not be put together, until the next start, and in the tests.
// On: the game keeps its saves in a room of its own (Who.P ends in "arms."), so the real heroes are neither read after the first time nor ever written. In there the things of the person lie under "one",
// and level, skills, keys and ways of a weapon where they always lay: under the id of its class.
using System;
using System.Collections.Generic;
using UnityEngine;

namespace SpireTest
{
    public static class Wield
    {
        public const string Man = "one", Done = "spire.unity.arms.done", KeyWord = "Y"; const string Key = "spire.arms.all";
        /// what everybody gets who never touched the button
        const bool Usual = true;
        static bool read, on; static int hush; public static bool Making, Failed; /// the hero who is "played" while old saves are put together
        public static string As;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void Begin() { read = Making = Failed = false; hush = 0; As = null; todo = null; fresh = null; again = boxAt = 0; mem.Clear(); levels.Clear(); words.Clear(); pool = 100; }
        public static bool Switch { get { if (!read) { read = true; on = PlayerPrefs.GetInt(Key, Usual ? 1 : 0) == 1; } return on && !Failed; } }
        public static bool On { get { return Switch && !Making && hush == 0 && !In.Robot; } }
        /// goes behind the account in front of every key
        public static string Tail { get { return Switch && hush == 0 ? "arms." : ""; } }
        public struct Hush : IDisposable { public void Dispose() { if (hush > 0) hush--; } }
        /// the old heroes, as if the switch were off: for the hero codes, the account and the online save of old. "using var old = Wield.Old();"
        public static Hush Old() { hush++; return new Hush(); }

        // ---- whose key it is ----
        public static string One(string cls) { return On ? Man : cls; }
        static readonly HashSet<string> his = new HashSet<string> { "bag", "craft", "rest", "fog", "maps", "reach", "floor", "fem", "made", "quests", "pvp" };
        public static string Of(string cls, string key) { return On && his.Contains(key) ? Man : cls; }
        static string K(string who, string k) { return Who.P + "spire.unity." + who + "." + k; }

        // ---- the person ----
        /// for Heroes.List: he, or nobody
        public static Made Person()
        {
            levels.Clear(); if (PlayerPrefs.GetInt(K(Man, "made"), 0) != 1) return null; ManS m = null; try { m = JsonUtility.FromJson<ManS>(PlayerPrefs.GetString(K(Man, "bag"), "")); } catch (Exception) { } if (m == null) return null;
            string c = WieldCore.Class(m); int i = Array.FindIndex(DB.Classes, q => q.id == c); if (i < 0) i = Mathf.Clamp(PlayerPrefs.GetInt(Who.P + "spire.unity.class", 0), 0, DB.Classes.Length - 1); c = DB.Classes[i].id;
            return new Made { cls = c, i = i, last = 1, name = string.IsNullOrEmpty(m.name) ? DB.Classes[i].name : m.name, marks = m.m, level = Mathf.Clamp(PlayerPrefs.GetInt(K(c, "level"), 1), 1, ZoneRules.Top), xp = PlayerPrefs.GetInt(K(c, "xp"), 0), fem = PlayerPrefs.GetInt(K(Man, "fem"), 0) == 1 };
        }
        public static bool Has(string cls) { var h = Heroes.Last; return h != null && (cls == Man || cls == h.cls); }
        /// the class of the weapon in the hand
        public static string Hand { get { var h = Heroes.Last; return h == null ? "" : h.cls; } }
        public static ManS Me { get { return On ? Bag.Me as ManS : null; } }
        static readonly Dictionary<string, int> levels = new Dictionary<string, int>();
        /// has he ever learned anything with it
        public static bool Knows(string cls) { return On && PlayerPrefs.HasKey(K(cls, "level")); }
        public static int LevelOf(string cls) { var h = Game.I != null ? Game.I.hero : null; if (h != null && h.c.id == cls) return h.level; int v; if (!levels.TryGetValue(cls, out v)) levels[cls] = v = Mathf.Clamp(PlayerPrefs.GetInt(K(cls, "level"), 1), 1, ZoneRules.Top); return v; }
        /// the level of the person: that of his best weapon
        public static int Best { get { int b = 1; foreach (var c in WieldCore.Ids) b = Mathf.Max(b, LevelOf(c)); return b; } }
        /// for what asks for the person and not for the weapon. Off: the level of the hero, as ever
        public static int Level { get { return On ? Best : Bag.HeroLevel; } } public static int Stand(Hero h) { return On ? Mathf.Max(h.level, Best) : h.level; }
        public static int LevelFor(int code) { int s = Gear.Place(code); return On && s != WieldCore.Hand && s != WieldCore.Off ? Best : Bag.HeroLevel; }

        // ---- gear ----
        public static void Open(ref string cls, ref int c) { WieldCore.Open(ref cls, ref c); }
        public static int Tag(string cls, int c) { return On ? WieldCore.Tag(cls, c) : c; }
        /// the same for the number of a whole outfit
        public static void OpenSet(ref string cls, ref int set) { int n = set - WieldCore.From; if ((uint)n < 12 * WieldCore.Each) { cls = WieldCore.Ids[n / WieldCore.Each]; set = n % WieldCore.Each; } }
        public static string Title(string cls) { var c = Array.Find(DB.Classes, q => q.id == cls); return c == null ? "" : c.name; }
        // the class is called by its weapon while the switch is on (Owen, 1 January): everywhere a player reads it, since all of them ask for this name
        static ClassD[] named; static string[] asWas; static bool weaponNames; static readonly Dictionary<string, string> called = new Dictionary<string, string> { { "blade", "Longsword" }, { "shield", "Mace and shield" }, { "archer", "Bow" }, { "wizard", "Staff" }, { "warlock", "Hex rod" }, { "necro", "Scythe" }, { "dance", "Twin blades" }, { "healer", "Crook" }, { "brawl", "Fist wraps" }, { "ironfist", "Gauntlets" }, { "cleric", "Lamp mace" }, { "druid", "Sickle staff" } };
        static void Names() { if (named != DB.Classes) { named = DB.Classes; asWas = Array.ConvertAll(named, q => q.name); } weaponNames = Switch; for (int i = 0; i < named.Length; i++) { string w; named[i].name = weaponNames && called.TryGetValue(named[i].id, out w) ? w : asWas[i]; } words.Clear(); }
        /// "Class outfit" says nothing when twelve of them lie in one bag
        public static string SetName(string cls, int n) { var s = MD.Wear(cls).sets[n]; return On && n == 0 ? Title(cls) + " outfit" : s; }
        /// the name of the set when everything worn is of it, null: it has none
        public static string SetOf(string cls, int kind) { OpenSet(ref cls, ref kind); var s = MD.Wear(cls).sets; return kind < s.Length ? SetName(cls, kind) : null; }
        public static BagS Read(string json) { if (!On) return JsonUtility.FromJson<BagS>(json); return JsonUtility.FromJson<ManS>(json); }
        /// an old number that got in counts for the weapon in the hand
        public static void Mend(BagS b, string cls) { var m = b as ManS; if (m == null) return; foreach (var l in new[] { m.w, m.e, m.c }) if (l != null) for (int i = 0; i < l.Length; i++) l[i] = WieldCore.Tag(cls, l[i]); if (m.w != null && m.w.Length == 12) WieldCore.Mend(m, cls); }
        /// the things a new hero begins with are those of his first weapon, as ever
        public static BagS Fresh(BagS b, string cls) { if (!On) return b; var m = new ManS { k = b.k, n = b.n }; for (int i = 0; i < b.w.Length; i++) m.w[i] = WieldCore.Tag(cls, b.w[i]); WieldCore.Mend(m, cls); return m; }
        /// which way this weapon is used: the one in the hand if it fits there, else one he carries, else the one he knows best
        public static string Choose(int code)
        {
            string o = WieldCore.Of(code); if (o != "") return o; if (Gear.Fits(Bag.Class, code)) return Bag.Class; var m = Me; if (m != null) foreach (var c in m.ac) if (Gear.Fits(c, code)) return c;
            string best = ""; int top = 0; foreach (var c in WieldCore.Ids) if (Gear.Fits(c, code) && LevelOf(c) > top) { top = LevelOf(c); best = c; } return best;
        }
        public static bool Can(int code) { if (Gear.Place(code) != WieldCore.Hand) return Gear.Fits(Bag.Class, code) && LevelFor(code) >= Gear.Level(Bag.Class, code); string c = Choose(code); return c != "" && LevelOf(c) >= Gear.Level(c, code); }
        /// why a piece cannot be put on
        public static string WhyNot(int code) { if (Gear.Place(code) != WieldCore.Hand) return Gear.Fits(Bag.Class, code) ? "Needs level " + Gear.Level(Bag.Class, code) : "Goes with another weapon"; string c = Choose(code); return "Needs " + Title(c) + " level " + Gear.Level(c, code); }
        /// what a smith has beside the weapons for the one in the hand: a plain one of every other kind, to begin with
        public static void Stock(string place, string ranks, List<int> L) { if (!On || Array.IndexOf(ranks.Split(','), "1") < 0) return; foreach (var s in place.Split(',')) if (s == "7" || s == "8") foreach (var c in WieldCore.Ids) if (c != Bag.Class) L.Add(WieldCore.Tag(c, Gear.Code(int.Parse(s), 1))); }
        /// a lord leaves a weapon: two times out of three one for the hand, else any
        public static string Found(string cls) { return On && UnityEngine.Random.value < 1 / 3f ? WieldCore.Ids[UnityEngine.Random.Range(0, WieldCore.Ids.Length)] : cls; }

        // ---- the class quests stay with the weapon ----
        [Serializable] class OwnS { public RunS[] own = new RunS[0]; }
        public static RunS[] OwnOf(string cls) { try { var s = PlayerPrefs.GetString(K(cls, "quests"), ""); var d = s == "" ? null : JsonUtility.FromJson<OwnS>(s); if (d != null && d.own != null) return d.own; } catch (Exception) { } return new RunS[0]; }
        public static void Keep(QuestS q, string cls) { var own = q.own; string s; try { q.own = new RunS[0]; s = JsonUtility.ToJson(q); } finally { q.own = own; } PlayerPrefs.SetString(K(Man, "quests"), s); PlayerPrefs.SetString(K(cls, "quests"), JsonUtility.ToJson(new OwnS { own = own })); }

        // ---- words: "class" is "weapon" now ----
        static readonly Dictionary<string, string> words = new Dictionary<string, string>();
        public static string Word(string s) { if (!On || string.IsNullOrEmpty(s)) return s; string o; if (!words.TryGetValue(s, out o)) words[s] = o = s.Replace("Classes", "Weapons").Replace("classes", "weapons").Replace("Class", "Weapon").Replace("class", "weapon"); return o; }

        // ---- changing ----
        // what a weapon remembers while another is in the hand: when each ability is ready again, by its name (the big tree lays them in another order), and how drunk he was
        class Mem { public readonly Dictionary<string, float> ready = new Dictionary<string, float>(); public float move, drunk = 40; }
        static readonly Dictionary<string, Mem> mem = new Dictionary<string, Mem>(); static float pool = 100, again, due, late, freshTill; static Func<ManS, bool> todo; static Hero fresh;
        static Mem Of(string cls) { Mem m; if (!mem.TryGetValue(cls, out m)) mem[cls] = m = new Mem(); return m; }
        /// why he cannot change now, in words; null: he can, or in a moment
        public static string Why()
        {
            var P = Game.I != null ? Game.I.hero : null; if (!On || P == null || Game.Now == Mode.Pick) return "Not here"; if (Bag.Class != Hand) return "This one is only tried out"; if (Game.Now == Mode.Duel || Duel.On) return "Not in a duel"; if (P.down) return "Not now";
            if (Steed.Riding || Steed.Behind) return "Not in the saddle"; if (Afloat.On) return "Not in the boat"; if (Acts.On) return "Your hands are full"; if (Folk.Sitting != null) return "Stand up first"; return null;
        }
        static bool Busy(Hero P) { return P.Striking || P.Dashing || P.hurt > 0 || P.guard > 0 || P.blocking || P.height > 0 || Loading.On; }
        static bool Ask(Func<ManS, bool> f) { string w = Why(); if (w != null) { Menus.Say(w); return false; } if (Time.unscaledTime < again || todo != null) return false; todo = f; var P = Game.I.hero; due = Time.unscaledTime + (P.peace && !P.drawn ? 0 : .5f); late = due + 1.5f; Sfx.Play("whoosh", .5f); return true; }
        /// the weapon of that place
        public static bool Take(int place) { var m = Me; if (m == null || place == m.at || place < 0 || place >= m.ac.Length) return false; return Ask(q => WieldCore.Hold(q, place)); }
        /// the other one of the two main weapons
        public static void Next() { var m = Me; if (m == null) return; WieldCore.Mains(m); int p = WieldCore.MainAt(m, 1 - m.mLast); if (p < 0) { Menus.Say(Why() ?? "You carry no other weapon"); return; } Take(p); }
        /// a carried weapon becomes main weapon k (0 or 1)
        public static bool Pick(int k, int place)
        {
            var m = Me; if (m == null || place < 0 || place >= m.ac.Length) return false; string c = m.ac[place]; WieldCore.Mains(m); if (WieldCore.Main(m, k) == c) return false; if (k == m.mLast && WieldCore.Main(m, 1 - k) != c) return Take(place); if (!WieldCore.Pick(m, k, c)) return false; Bag.Save(); Sfx.Play("metal", .5f); return true;
        }
        /// a weapon of the bag becomes main weapon k. Into the hand it only comes where the hand is
        public static bool Fit(int k, int i)
        {
            var m = Me; if (m == null || i < 0 || i >= m.e.Length || Gear.Place(m.e[i]) != WieldCore.Hand) return false; int code = m.e[i]; string c = Choose(code); if (c == "" || !Can(code)) { Menus.Say(c == "" ? "Nobody can use that" : WhyNot(code)); return false; } WieldCore.Mains(m);
            if (c == Hand) { if (!Bag.Wear(i)) return false; if (WieldCore.Pick(m, k, c)) Bag.Save(); return true; }
            if (k == m.mLast) return Ask(q => { int j = i < q.e.Length && q.e[i] == code ? i : Array.IndexOf(q.e, code); if (j < 0 || !WieldCore.Draw(q, j, c, Bag.Cap - Bag.Used)) return false; WieldCore.Pick(q, k, c); return true; });
            if (!WieldCore.Stow(m, i, c, k, Bag.Cap - Bag.Used)) { Menus.Say("Your bag is full"); return false; } Bag.Save(); Sfx.Play("metal", .6f); return true;
        }
        /// for Bag.Wear: -1 nothing of ours, 0 it cannot be, 1 it will be in the hand in a moment
        public static int Wear(int i)
        {
            var m = Me; if (m == null || i < 0 || i >= m.e.Length || Gear.Place(m.e[i]) != WieldCore.Hand) return -1; int code = m.e[i]; string c = Choose(code); if (c == "" || !Can(code)) { Menus.Say(c == "" ? "Nobody can use that" : WhyNot(code)); return 0; } if (c == Hand && Bag.Class == Hand) return -1;
            return Ask(q => { int j = i < q.e.Length && q.e[i] == code ? i : Array.IndexOf(q.e, code); return j >= 0 && WieldCore.Draw(q, j, c, Bag.Cap - Bag.Used); }) ? 1 : 0;
        }
        /// a carried weapon goes into the bag
        public static bool Lay(int place)
        {
            var m = Me; if (m == null) return false; if (m.ac.Length < 2) { Menus.Say("Your only weapon stays in your hand"); return false; } if (place == m.at) return Ask(q => WieldCore.Lay(q, q.at, Bag.Cap - Bag.Used));
            if (!WieldCore.Lay(m, place, Bag.Cap - Bag.Used)) { Menus.Say("Your bag is full"); return false; } Bag.Save(); Sfx.Play("whoosh", .5f); return true;
        }
        public static int Place { get { var m = Me; return m == null ? 0 : m.at; } }

        static void Do()
        {
            var f = todo; todo = null; var G = Game.I; if (f == null || G == null || G.hero == null || Why() != null) return; var P = G.hero; var m = Me; if (m == null) return; string was = Hand; G.Save(); Quests.Save(); Crafts.Save();
            if (!f(m)) { Menus.Say("Your bag is full"); return; } Bag.Save(); Heroes.Touch(); string c = WieldCore.Class(m); again = Time.unscaledTime + 1; if (c == was) return; int i = Array.FindIndex(DB.Classes, q => q.id == c); if (i < 0) return;
            // what was called or laid down with the old weapon goes with it; what flies goes on
            Put(P, was); foreach (var q in Fight.Minions) q.rig.Destroy(); Fight.Minions.Clear(); Fight.Zones.Clear(); Fight.Lamps.Clear();
            var at = P.pos; float yaw = P.a, hp = P.hp, breath = P.stamina, rest = P.rest, slow = P.slowUntil, by = P.slowBy, wait = P.parryWait; bool peace = P.peace, drawn = P.drawn; var hold = Fight.Lock;
            G.classI = i; G.MakeHero(at, yaw); var N = G.hero; N.peace = peace; N.drawn = drawn; N.hp = hp; N.stamina = breath; N.rest = rest; N.slowUntil = slow; N.slowBy = by; N.parryWait = wait; Fight.Lock = hold; Back(N); N.rig.Armed(!peace || drawn); G.Save(); Sfx.Play("metal", .6f); Hud.Note(N.c.name + ", level " + N.level, 1.6f);
        }
        static void Put(Hero P, string cls) { var q = Of(cls); q.ready.Clear(); for (int i = 0; i < P.c.skills.Length && i < P.ready.Length; i++) if (P.ready[i] > Fight.T) q.ready[P.c.skills[i].move] = P.ready[i]; q.move = P.classReady; if (P.c.res == "drunk") q.drunk = P.energy; else pool = P.energy; }
        // never more than he had: neither energy nor an ability comes back by changing to and fro
        static void Back(Hero P) { var q = Of(P.c.id); P.energy = P.c.res == "drunk" ? q.drunk : pool; P.classReady = Mathf.Max(P.classReady, q.move); Waits(P, q); fresh = P; freshTill = Time.unscaledTime + 1.5f; }
        static void Waits(Hero P, Mem q) { if (q.ready.Count == 0) return; float t; for (int i = 0; i < P.c.skills.Length && i < P.ready.Length; i++) if (q.ready.TryGetValue(P.c.skills[i].move, out t) && t > P.ready[i]) P.ready[i] = t; }

        // what waits in the box of the crafts
        static float boxAt;
        static void Box()
        {
            var m = Me; if (m == null || m.xk.Length == 0 || Time.unscaledTime < boxAt || Game.Now != Mode.City) return; boxAt = Time.unscaledTime + 5; bool any = false;
            for (int i = m.xk.Length - 1; i >= 0; i--)
            {
                string k = m.xk[i]; bool craft = Crafts.Good(k) != null; if (!craft && MD.Item(k) == null) continue; int n = Mathf.Min(m.xn[i], craft ? Crafts.Pile - Crafts.Count(k) : Vault.BagFits(k)); if (n <= 0) continue;
                if (n == m.xn[i]) { m.xk = Bag.Cut(m.xk, i); m.xn = Bag.Cut(m.xn, i); } else m.xn[i] -= n; Crafts.Give(k, n); any = true;
            }
            if (any) { Crafts.Save(); Bag.Save(); }
        }

        /// the button. Each side keeps its own heroes; what is not of a hero (friends, the marks of the day) goes along
        public static void Turn(bool v)
        {
            if (v == Switch && !Failed || In.Robot || Who.Between) return; var G = Game.I; G.Save(); Bag.Save(); Quests.Save(); Crafts.Save(); MapView.Keep_(); var with = new List<KeyValuePair<string, string>>(); foreach (var k in WieldSave.Shared) if (PlayerPrefs.HasKey(Who.P + k)) with.Add(new KeyValuePair<string, string>(k, PlayerPrefs.GetString(Who.P + k)));
            read = true; on = v; Failed = false; PlayerPrefs.SetInt(Key, v ? 1 : 0); foreach (var q in with) PlayerPrefs.SetString(Who.P + q.Key, q.Value); PlayerPrefs.Save(); Again();
        }
        /// back to the choice of a hero, with the saves of now. Who stands there writes nothing any more
        public static void Again() { Forget(); var G = Game.I; if (G.hero != null) G.hero.rig.Destroy(); G.hero = null; Fight.P = null; G.Reload(); }
        /// nothing in memory is of the heroes of now any more
        public static void Forget() { todo = null; mem.Clear(); levels.Clear(); words.Clear(); pool = 100; Heroes.Touch(); Bag.Forget(); Quests.Forget(); Crafts.Forget(); MapView.ForgetFog(); foreach (var c in WieldCore.Ids) Looks.Forget(c); Looks.Forget(Man); }

        class Clock : MonoBehaviour
        {
            static Clock I; static int key;
            [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)] static void Boot() { if (Application.isBatchMode || I) return; key = 0; var g = new GameObject("Weapon in the hand"); DontDestroyOnLoad(g); I = g.AddComponent<Clock>(); g.AddComponent<WieldCloud>(); }
            void Update()
            {
                if (DB.Classes != null && (named != DB.Classes || weaponNames != Switch)) Names(); if (!On || Game.I == null || Game.I.hero == null) { todo = null; return; } var P = Game.I.hero; if (key == 0) key = In.KeyOf(KeyWord);
                if (todo != null) { if (Time.unscaledTime >= due) { if (!Busy(P)) { if (Game.Next == null) Game.Next = Do; } else if (Time.unscaledTime > late) todo = null; } }
                else if (Game.Now != Mode.Pick && !Hud.Open && !MapView.Open && !NetPlay.Typing && !Menus.Asking && In.Code(key)) Next();
                if (P == fresh && Time.unscaledTime < freshTill) Waits(P, Of(P.c.id)); Box();
            }
        }
    }
}
