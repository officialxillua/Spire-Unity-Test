// The big tree in the game, for players and in the editor alike: it gives the hero what he has learned in it. By Abel. (The name of the file is from the time when only the editor had it.)
// His points come from the level of his weapon (Fought), which only fights raise; the level of the hero opens the second and third column.
// The rules are in OneTree.cs, how it is kept and how old skills came into it in TreeSave.cs, the page in MenusTree.cs. What only the editor has (every skill at once, open and shut, the switches in SpireData) stands at the end, inside UNITY_EDITOR; its buttons are on the developer menu.
// HOW IT HANGS ON THE GAME. Game.MakeHero calls Take: from then on the hero's abilities (Hero.c.skills), what he knows of them (own) and his ten keys (slots) are those of the tree, and the old numbers lie untouched in the hero, for the save only (Hero.Treed).
// c.skills holds everything he has learned, in the order of the tree, and nothing else: an ability has no fixed place any more, one finds it by its move. Laid out anew only when something was learned, given back, or a duel begins or ends.
// No tree: a test with a robot, and the stage where one chooses a hero.
using System;
using System.Collections.Generic;
using UnityEngine;
#if UNITY_EDITOR
using System.IO;
using System.Text.RegularExpressions;
#endif

namespace SpireTest
{
    public static class DevTree
    {
        // ---- what there is to learn stands in a book for each class (TreePeek.cs). This is the one of the hero ----
        static string cls = ""; static ClassD plain; static readonly TreeBook book = new TreeBook();
        static void Load(string c) { book.Load(c); cls = book.Cls; plain = book.Plain; }
        public static SkillD Skill(string move) { return book.Skill(move); } public static Texture2D Pic(string move) { return book.Pic(move); }

        // ---- the hero who carries it ----
        static Hero hero; static OneTree.Build build; static bool open; static string home = "", wrote = ""; static float askAt; static int use = 1, done, levelWas; // use, done: the level of the weapon and its experience
        /// the tree of the hero who stands in the game, null when he has none
        public static OneTree.Build Tree { get { var h = Game.I != null ? Game.I.hero : null; return h != null && h == hero && h.Treed ? build : null; } }
        /// for tests, like In.Robot
        public static bool Test; static bool Away { get { return In.Robot && !Test; } }
        static string Called { get { var l = Heroes.Last; if (Wield.On) return l != null ? l.name : ""; var m = Heroes.Of(cls); return m != null ? m.name : ""; } }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Begin()
        {
            cls = home = wrote = ""; plain = mine = null; hero = null; build = null; book.Forget(); TreePeek.Close(); use = 1; done = 0; kept = null; askAt = 0; laidDuel = open = false; OneTree.Forget();
#if UNITY_EDITOR
            Mended();
#endif
        }

        /// the last thing Game.MakeHero does. Whoever has no tree yet gets one made from his old skills, once
        public static void Take(Hero h)
        {
            hero = null; build = null; kept = null; OneTree.On = false; OneTree.Mine = null; if (h == null || Away || Game.Now == Mode.Pick) return; var T = OneTree.Of(h.kin.id); if (T == null || T.columns == null || T.columns.Length == 0) return;
            try
            {
                Load(h.kin.id); home = TreeSave.K(cls, ""); wrote = PlayerPrefs.GetString(home + TreeSave.Tree, ""); var r = TreeSave.Read(wrote); string name = Called; bool his = r.any && !TreeSave.Other(r, h.level, h.xp, name); OneTree.Done = ClassQuests.ColumnsOpen; OneTree.ByQuest = ClassQuests.Of(0) != null;
#if UNITY_EDITOR
                OneTree.Dev = Forced;
#endif
                open = his && r.open || !his && h.Walked /* who has played another way before keeps it, at whatever level */; if (!his) r = new TreeSave.Rec(); TreeSave.Begin(ref r, h.level, h.xp); use = r.use; done = r.done; levelWas = h.level; var b = new OneTree.Build(cls, Skill) { level = use }; open |= OneTree.ByRule(cls, h.level); b.opened = OneTree.Opened(cls, h.level, open); int lost = 0; bool made = false;
                if (his) b.Read(r.say); else { made = true; lost = First(h, b); }
                h.Carry(); build = b; hero = h; OneTree.Mine = b; OneTree.On = true; askAt = Time.unscaledTime + 1;
                if (made) { if (Heroes.Has(cls) && !Who.Between) PlayerPrefs.SetString(home + TreeSave.Before, h.OwnText + "|" + string.Join(",", Array.ConvertAll(h.First(false), v => v.ToString())) + "|" + h.Road()); if (h.level > 1) Menus.Say(lost > 0 ? "Your skills are in the new tree. " + lost + " had no points left" : "Your skills are in the new tree now (L)"); }
                Save(h);
#if UNITY_EDITOR
                if (made && Heroes.Has(cls)) { PlayerPrefs.DeleteKey(GivenKey); PlayerPrefs.DeleteKey(OpenKey(cls)); PlayerPrefs.DeleteKey(EarnedKey); b.opened = OneTree.Opened(cls, h.level, open); } /* another hero than the one it was tried with */ Given(b);
#endif
                changed = true; Lay();
            }
            catch (Exception e) { Debug.LogException(e); hero = null; build = null; OneTree.On = false; OneTree.Mine = null; }
        }
        // the old numbers: the way he walks, and the two others, each with what was learned in it
        static int First(Hero h, OneTree.Build b)
        {
#if UNITY_EDITOR
            if (Tried(b)) return 0;
#endif
            var want = new List<string>(); var keys = new string[10]; for (int w = 0; w < 3; w++) { int[] own, slots; if (!h.Old(w, out own, out slots)) continue; var S = w == 0 ? plain.skills : Ways.Ready(cls, w) ? Ways.Class(plain, w).skills : null; want.AddRange(TreeSave.Had(S, own, slots, w == h.path ? keys : null)); }
            int lost = TreeSave.Carry(b, want); for (int i = 0; i < 10; i++) if (keys[i] == null) keys[i] = ""; TreeSave.Lay(b, keys); return lost;
        }

        // ---- what he has learned becomes what he can do ----
        static ClassD mine; static bool changed, laidDuel; static readonly float[] wait = new float[40]; static readonly List<SkillD> list = new List<SkillD>();
        static void Lay()
        {
            var h = hero; var b = build; if (h == null || b == null) return; if (changed || laidDuel != Duel.On || mine == null || h.c != mine)
            {
                changed = false; laidDuel = Duel.On; var old = h.c.skills; Array.Copy(h.ready, wait, wait.Length); list.Clear(); int most = 0, at = 0; for (int c = 0; c < b.tree.columns.Length; c++) { int n = b.In(c); if (n > most) { most = n; at = c; } foreach (var q in b.tree.columns[c].skills) { if (OneTree.IsStat(q.move) || b.Rank(q.move) < 1 || list.Count >= h.own.Length) continue; var s = b.Ranked(q.move, laidDuel); if (s != null) list.Add(s); } }
                // what is resting goes on resting, in whichever place it lies now
                mine = plain.Copy(); mine.skills = list.ToArray(); for (int i = 0; i < h.own.Length; i++) { h.own[i] = i < mine.skills.Length ? OneTree.Whole : -1; h.ready[i] = 0; if (i >= mine.skills.Length) continue; for (int o = 0; o < old.Length && o < wait.Length; o++) if (old[o].move == mine.skills[i].move) { h.ready[i] = wait[o]; break; } }
                var W = most > 0 && b.tree.columns[at].way > 0 ? Ways.Of(cls, b.tree.columns[at].way) : null; if (W != null) { mine.way = W.n; mine.role = W.r; mine.wayDesc = W.d; }
                for (int w = 1; w < 3; w++) { OneTree.Has[w] = false; for (int c = 0; c < b.tree.columns.Length; c++) if (b.tree.columns[c].way == w) OneTree.Has[w] = b.In(c) > 0; } h.c = mine;
            }
            for (int k = 0; k < 10; k++) { int s = -1; if (b.keys[k] != "") for (int i = 0; i < mine.skills.Length; i++) if (mine.skills[i].move == b.keys[k]) { s = i; break; } h.slots[k] = s; }
        }
        // something was learned, given back or put on a key
        static void Keep(bool skills = true) { if (skills) changed = true; Lay(); Save(hero); PlayerPrefs.Save(); }
        /// with the rest of the hero (Game.Save), and at once after every change
        public static void Save(Hero h)
        {
            if (h == null || h != hero || build == null || Away || Who.Between || !Heroes.Has(cls) || home != TreeSave.K(cls, "")) return;
            string say = null;
#if UNITY_EDITOR
            // every skill at once, and columns shut by the button, are for trying out and never get into the save: there the tree stays as it was. What the weapon has earned does
            if (build.given) PlayerPrefs.SetString(GivenKey, build.Say()); if (build.given || open && Forced(cls) == false) { var was = TreeSave.Read(wrote); if (was.any) say = was.say; }
#endif
            string s = TreeSave.Write(new TreeSave.Rec { level = h.level, xp = h.xp, open = open, use = use, done = done, name = Called, say = say ?? build.Say() }); if (s == wrote) return; wrote = s; PlayerPrefs.SetString(home + TreeSave.Tree, s);
        }

        // ---- the level of the weapon: only what is beaten with it in the hand raises it (Hero.GainXp, called with fought by Fight.cs and Wild.cs). It goes to ZoneRules.TreeTop, by the same steps as the hero's own ----
        public static int UseLevel { get { return use; } } /// how far to the next one, 0 to 1
        public static float UseWay { get { return use >= ZoneRules.TreeTop ? 1 : Mathf.Clamp01(done / (float)DB.XpFor(use)); } }
        public static void Fought(Hero h, int n) { if (h == null || h != hero || build == null || Away || !TreeSave.Fought(ref use, ref done, n)) return; int had = build.level; build.level = use; Keep(false); Menus.Say(h.c.name + " level " + use + (use - had > 1 ? ". " + (use - had) + " skill points (L)" : ". A skill point (L)")); }

        /// once in every picture. Nothing is made here as long as nothing changes
        static void Step()
        {
            var h = Game.I != null ? Game.I.hero : null; if (h == null || h != hero || build == null || Away) { if (OneTree.On) OneTree.On = false; return; } OneTree.On = true;
            if (h.level != levelWas) { levelWas = h.level; askAt = 0; }
            if (laidDuel != Duel.On) Lay(); if (build.opened || Time.unscaledTime < askAt) return; askAt = Time.unscaledTime + 1; OneTree.ByQuest = ClassQuests.Of(0) != null; if (OneTree.ByRule(cls, h.level)) open = true; if (!OneTree.Opened(cls, h.level, open)) return;
            build.opened = true; Keep(false); Menus.Say("Your two other skill columns are open (L)");
        }

        // ---- asked and told by the page ----
        /// points he can still spend, for the signs on the screen
        public static int Left { get { var b = Tree; return b == null || b.given ? 0 : Mathf.Max(0, b.Left); } }
        /// puts an ability on a key. Was it on another key, the two change places
        public static void Put(int key, string move) { if (Tree == null || Skill(move) == null) return; build.Put(key, move); Keep(false); }
        /// points are given back outside a fight only. The dummy that only stands there is no fight
        public static bool Fighting { get { var h = Fight.P; return Duel.On || h != null && !h.peace && !h.down && Fight.Active && Fight.Foes.Exists(f => f.Alive && !f.passive && (!Wild.On || f.Hunting)); } }
        const string NotNow = "Not in a fight";
        /// null: done, otherwise why not
        public static string More(string move, int part) { if (Tree == null) return "Not now"; string w = build.Why(move, part); if (w == null) { build.Add(move, part); Keep(); } return w; }
        public static string Less(string move, int part) { if (Tree == null) return "Not now"; string w = Fighting ? NotNow : build.WhyKeep(move, part); if (w == null) { build.Take(move, part); Keep(); } return w; }
        public static string Nothing() { if (Tree == null) return "Not now"; if (Fighting) return NotNow;
#if UNITY_EDITOR
            if (build.given) { Before(); return null; }
#endif
            build.Clear(); Keep(); return null; }
        static bool Beyond(string picks) { return Array.Exists(picks.Split(' '), q => { int c; return build.Node(q.Split(':')[0], out c) != null && c > 0; }); }
        static string Wear(string picks, string say) { if (Tree == null) return "Not now"; if (Fighting) return NotNow; if (!build.opened && Beyond(picks)) return "For this one your other columns must be open"; Honest(); build.Read(say); Keep(); return null; }
        /// one of the builds that come with the class
        public static string Ready(OneTree.ReadyD d) { return Wear(d.picks, d.picks + "|" + d.keys); }
        public static string Load(Saved q) { return Wear(q.say.Split('|')[0], q.say); }

        // ---- builds he has saved by name: one line each, kept with the hero ----
        public const int Shelf = 8; public class Saved { public string name, say; } static List<Saved> kept; static readonly List<Saved> noBuilds = new List<Saved>();
        public static List<Saved> Kept { get { if (Tree == null) return noBuilds; if (kept != null) return kept; kept = new List<Saved>(); foreach (var l in PlayerPrefs.GetString(home + TreeSave.Builds, "").Split('\n')) { var p = l.Split('\t'); if (p.Length == 2 && p[0] != "" && kept.Count < Shelf) kept.Add(new Saved { name = p[0], say = p[1] }); } return kept; } }
        static void KeepShelf() { if (Away || Who.Between || !Heroes.Has(cls) || home != TreeSave.K(cls, "")) return; PlayerPrefs.SetString(home + TreeSave.Builds, string.Join("\n", Kept.ConvertAll(q => q.name + "\t" + q.say).ToArray())); PlayerPrefs.Save(); }
        public static string Named(string s) { return (s ?? "").Replace('\t', ' ').Replace('\n', ' ').Trim(); }
        public static int KeptAt(string name) { name = Named(name); return Kept.FindIndex(q => string.Equals(q.name, name, StringComparison.OrdinalIgnoreCase)); }
        /// what lies in the tree now under this name; one with the same name is written over. Null: done, otherwise why not
        public static string SaveAs(ref string name) { name = Named(name); if (Tree == null || build.Spent == 0) return "Spend some points first"; if (name == "") for (int n = 1; KeptAt(name = "Build " + n) >= 0; n++) { } int i = KeptAt(name); if (i < 0 && Kept.Count >= Shelf) return "Eight are the most. Delete one first"; var q = new Saved { name = name, say = build.Say() }; if (i >= 0) Kept[i] = q; else Kept.Add(q); KeepShelf(); return null; }
        public static void Unsave(int i) { if (i < 0 || i >= Kept.Count) return; Kept.RemoveAt(i); KeepShelf(); }
        /// how many points a saved line is worth
        public static int Points(string say) { int n = 0; foreach (var q in say.Split('|')[0].Split(' ')) { var p = q.Split(':'); if (p.Length == 2) foreach (char d in p[1]) if (d >= '0' && d <= '9') n += d - '0'; } return n; }

        // ---- the hand that does it, once everything else of a picture has happened ----
        class Hand : MonoBehaviour
        {
            static Hand I; [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)] static void Boot() { if (I || Application.isBatchMode) return; var g = new GameObject("Skill tree"); DontDestroyOnLoad(g); I = g.AddComponent<Hand>(); I.useGUILayout = false; }
            void LateUpdate() { Step(); TreePeek.Step(); }
        }

#if UNITY_EDITOR
        // ================ only in the editor ================
        const string D = "spire.dev.tree."; static string GivenKey { get { return D + "given." + Who.P + cls; } } static string OpenKey(string c) { return D + "open." + Who.P + c; }
        static void Honest() { build.given = false; PlayerPrefs.DeleteKey(GivenKey); }
        // open and shut without the quest and without the level, as long as the button says so. It does not get into the save
        static bool? Forced(string c) { int v = PlayerPrefs.GetInt(OpenKey(c), -1); return v < 0 ? (bool?)null : v == 1; }
        /// -1 as for players, 0 shut, 1 open
        public static int Force { get { return Tree == null ? -1 : PlayerPrefs.GetInt(OpenKey(cls), -1); } set { if (Tree == null || Fighting) return; if (value < 0) PlayerPrefs.DeleteKey(OpenKey(cls)); else PlayerPrefs.SetInt(OpenKey(cls), value); build.opened = OneTree.Opened(cls, hero.level, open); Read(); } }
        // what is written, read again
        static void Read() { var r = TreeSave.Read(wrote); if (r.any) build.Read(r.say); else build.Trim(); changed = true; Lay(); }
        static void Given(OneTree.Build b) { string s = PlayerPrefs.GetString(GivenKey, ""); if (s == "") return; b.given = true; b.Read(s); }
        /// every ability of all three ways, whatever the level. What he had before comes back with Before
        public static int Everything(bool upgrades) { if (Tree == null) return 0; Save(hero); int n = build.Fill(upgrades); Keep(); return n; }
        public static void Before() { if (Tree == null || !build.given) return; Honest(); Read(); PlayerPrefs.Save(); }
        /// for the copy the dev menu keeps of a hero
        public static string Copy { get { if (Tree == null) return ""; Save(hero); return wrote; } set { if (Tree == null || string.IsNullOrEmpty(value)) return; Honest(); wrote = value; var r = TreeSave.Read(value); open |= r.open; TreeSave.Begin(ref r, hero.level, hero.xp); use = r.use; done = r.done; build.level = use; Read(); Save(hero); } }
        // another weapon level for trying things out. What was earned is kept as it was before the first change, with the tree of that moment, and comes back by the last button
        static string EarnedKey { get { return D + "earned." + Who.P + cls; } } public static bool Changed { get { return Tree != null && PlayerPrefs.HasKey(EarnedKey); } }
        public static void SetUse(int n) { if (Tree == null || Fighting) return; if (!PlayerPrefs.HasKey(EarnedKey)) PlayerPrefs.SetString(EarnedKey, Copy); use = Mathf.Clamp(n, 1, ZoneRules.TreeTop); done = 0; build.level = use; build.Trim(); Keep(); }
        public static void Earned() { if (!Changed || Fighting) return; string s = PlayerPrefs.GetString(EarnedKey, ""); PlayerPrefs.DeleteKey(EarnedKey); Copy = s; PlayerPrefs.Save(); }
        /// the tree is thrown away and made from the old numbers once more
        public static void Anew() { if (Tree == null || Fighting) return; Honest(); var h = hero; build.Clear(); var want = new List<string>(); var keys = new string[10]; for (int w = 0; w < 3; w++) { int[] own, slots; if (h.Old(w, out own, out slots)) want.AddRange(TreeSave.Had(w == 0 ? plain.skills : Ways.Ready(cls, w) ? Ways.Class(plain, w).skills : null, own, slots, w == h.OldPath ? keys : null)); } TreeSave.Carry(build, want); TreeSave.Lay(build, keys); Keep(); }
        // the tree he has tried out on this computer before there was a real one: it counts more than the old numbers. Once, for the first hero of the class who comes along
        const string Once = "spire.dev.onetree.";
        static bool Tried(OneTree.Build b)
        {
            if (!Heroes.Has(cls) || Who.Between) return false; string shelf = PlayerPrefs.GetString(Once + "saved." + cls, ""); if (shelf != "" && !PlayerPrefs.HasKey(home + TreeSave.Builds)) { PlayerPrefs.SetString(home + TreeSave.Builds, shelf); PlayerPrefs.DeleteKey(Once + "saved." + cls); }
            bool wide = PlayerPrefs.GetInt(Once + "open." + cls, -1) != 0; string s = PlayerPrefs.GetInt(Once + "given." + cls, 0) == 1 ? PlayerPrefs.GetString(Once + "before." + cls, "") : PlayerPrefs.GetString(Once + (wide ? "all." : "first.") + cls, ""); if (s == "") s = PlayerPrefs.GetString(Once + "first." + cls, ""); if (s == "") return false;
            foreach (var k in new[] { "all.", "first.", "before.", "given.", "open." }) { string q = Once + k + cls; if (!PlayerPrefs.HasKey(q)) continue; if (k != "given." && k != "open.") PlayerPrefs.SetString("spire.dev.oldtree." + k + cls, PlayerPrefs.GetString(q)); PlayerPrefs.DeleteKey(q); } b.Read(s); return b.Spent > 0;
        }
        // Unity stopped in the days when the tree only lay over the hero: his own numbers are put back, once
        static void Mended() { const string was = "spire.dev.tree.copy"; var q = PlayerPrefs.GetString(was, "").Split('|'); if (q.Length == 3 && q[0] != "") { if (PlayerPrefs.HasKey(q[0] + "own")) PlayerPrefs.SetString(q[0] + "own", q[1]); if (PlayerPrefs.HasKey(q[0] + "slots")) PlayerPrefs.SetString(q[0] + "slots", q[2]); } if (PlayerPrefs.HasKey(was)) { PlayerPrefs.DeleteKey(was); PlayerPrefs.Save(); } }

        // ---- the switches in SpireData: does the game have this ability, or this pet, at all ----
        static readonly string[] Files = { "abelskills", "abelpets", "abelfox", "abelextras" }; static string text; static float readAt = -9;
        static string Path_(string f) { return Application.dataPath + "/Spire/Resources/SpireData/" + f + ".json"; }
        static Regex Line(string move) { return new Regex("(\"on\"\\s*:\\s*)(true|false)(\\s*,\\s*\"move\"\\s*:\\s*\"" + Regex.Escape(move) + "\")"); }
        /// 1 on, 0 off, -1: it has no switch
        public static int InGame(string move) { if (text == null || Time.unscaledTime > readAt + 2) { readAt = Time.unscaledTime; try { string s = ""; foreach (var f in Files) if (File.Exists(Path_(f))) s += File.ReadAllText(Path_(f)); text = s; } catch (IOException) { text = text ?? ""; } } var m = Line(move).Match(text); return !m.Success ? -1 : m.Groups[2].Value == "true" ? 1 : 0; }
        public static bool Switch(string move, bool on)
        {
            string file = null; try { var r = Line(move); foreach (var f in Files) { if (!File.Exists(Path_(f))) continue; var s = File.ReadAllText(Path_(f)); if (!r.IsMatch(s)) continue; File.WriteAllText(Path_(f), r.Replace(s, "${1}" + (on ? "true" : "false") + "${3}", 1)); file = f; text = null; break; } if (file == null) return false; } catch (Exception e) { Debug.LogWarning("Skill tree: the switch could not be written. " + e.Message); return false; }
            UnityEditor.AssetDatabase.ImportAsset("Assets/Spire/Resources/SpireData/" + file + ".json"); WarlockWays.Picked(move, on); if (move == PaladinCall.Move) PaladinCall.Picked(on); if (move == LittleFox.Move) LittleFox.Picked(on); if (Tree != null) { string c = cls; book.Forget(); Load(c); Read(); } return true;
        }
#else
        static void Honest() { }
#endif
    }
}
