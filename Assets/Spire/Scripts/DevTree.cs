// Dev build only: abilities of all three trees to pick from, on the skills page itself. By Abel. In what players get this file is empty (the same switch as Dev.Allowed).
// A class takes part by one line: DevTree.Add("warlock", way => its skills of way 1 or 2, "abelskills", open, chosen, pictures). Way 0: abilities that are in no tree yet. Two may add to the same class. A class that has not handed in anything sees nothing new.
//   file: the list of switches in Resources/SpireData; open(true): let abilities through that are switched off, because somebody tries them; chosen(move, on): a switch was turned.
// The saved hero stays what he is. While somebody tries things out, the hero who stands in the game carries other numbers in own and slots; what the game writes of them
// is put right in the same picture, before the account can send it up, and a copy lies ready in case Unity stops in between.
#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Text.RegularExpressions;
using UnityEngine;

namespace SpireTest
{
    public static class DevTree
    {
        class Entry { public bool none; public string cls, file; public Func<int, SkillD[]> skills; public Action<bool> open; public Action<string, bool> chosen; public Func<string, Texture2D> pic; }
        static readonly Dictionary<string, Entry> lists = new Dictionary<string, Entry>();
        public static void Add(string cls, Func<int, SkillD[]> skills, string file, Action<bool> open, Action<string, bool> chosen, Func<string, Texture2D> pic = null)
        {
            Entry o; if (lists.TryGetValue(cls, out o)) { var q = o; var s = skills; var a = open; var c = chosen; var t = pic; if (file == null) file = q.file; else if (q.file != null) file = q.file + "," + file; skills = w => q.skills(w) ?? s(w); open = b => { q.open(b); a(b); }; chosen = (m, b) => { if (q.chosen != null) q.chosen(m, b); if (c != null) c(m, b); }; pic = m => (q.pic != null ? q.pic(m) : null) ?? (t != null ? t(m) : null); }
            lists[cls] = new Entry { cls = cls, skills = skills, file = file, open = open, chosen = chosen, pic = pic }; if (cls == DevTree.cls) DevTree.cls = home = ""; Hand.Begin();
        }
        /// abilities of this class that are in no tree yet
        public static SkillD[] Extras { get { return E != null ? E.skills(0) ?? none : none; } } static readonly SkillD[] none = new SkillD[0];
        public static bool Has(string cls) { return cls != null && (lists.ContainsKey(cls) || One); }

        // ---- the choice: what lies on the ten keys, and which upgrades are on ----
        public static bool Mixing { get; private set; } public static int Whole { get; private set; } public static readonly string[] Keys = new string[10]; static readonly Dictionary<string, int> bits = new Dictionary<string, int>(); static string cls = ""; static Entry E; static ClassD plain, mine; static readonly Dictionary<string, SkillD> all = new Dictionary<string, SkillD>();
        static string Mem { get { return "spire.dev.tree." + cls; } }
        static void Load(string c)
        {
            if (E != null) E.open(false); cls = c; E = null; mine = null; build = null; Mixing = false; Whole = 0; bits.Clear(); all.Clear(); pics.Clear(); for (int i = 0; i < 10; i++) Keys[i] = ""; plain = Array.Find(DB.Classes, q => q.id == c); if (plain == null ) { E = null; return; } if (!lists.TryGetValue(c, out E)) E = new Entry { none = true, cls = c, skills = w => null, open = b => { } };
            foreach (var s in plain.skills) all[s.move] = s; for (int w = 0; w < 3; w++) { var S = E.skills(w); if (S != null) foreach (var s in S) all[s.move] = s; } FromData(c); LoadOne();
            var q_ = PlayerPrefs.GetString(Mem, "").Split('|'); if (q_.Length != 4) return; var k = q_[2].Split(','); for (int i = 0; i < 10 && i < k.Length; i++) if (all.ContainsKey(k[i]) && Array.IndexOf(Keys, k[i]) < 0) Keys[i] = k[i]; foreach (var b in q_[3].Split(',')) { var p = b.Split(':'); int v; if (p.Length == 2 && all.ContainsKey(p[0]) && int.TryParse(p[1], out v)) bits[p[0]] = v & 7; } int w_; if (int.TryParse(q_[1], out w_)) Whole = Mathf.Clamp(w_, 0, 2); Mixing = q_[0] == "1" && Array.Exists(Keys, x => x != "");
        }
        static void Keep() { mine = null; if (One) { KeepOne(); return; } if (cls == "") return; var b = new List<string>(); foreach (var q in bits) b.Add(q.Key + ":" + q.Value); PlayerPrefs.SetString(Mem, (Mixing ? "1" : "0") + "|" + Whole + "|" + string.Join(",", Keys) + "|" + string.Join(",", b.ToArray())); PlayerPrefs.Save(); }

        public static SkillD Skill(string move) { if (OneTree.IsStat(move)) return OneTree.StatSkill(move); SkillD s; return move != null && all.TryGetValue(move, out s) ? s : null; }
        public static int Bits(string move) { if (One) return OneTree.Whole; int v; if (bits.TryGetValue(move, out v)) return v; for (int i = 0; plain != null && i < plain.skills.Length && i < real.Length; i++) if (plain.skills[i].move == move) return Mathf.Max(0, real[i]); return 0; }
        /// what a key would do now: the ability tried out there, or the hero's own
        public static string On(int key) { if (Playing) return Now[key]; int k = slots[key]; return plain != null && k >= 0 && k < plain.skills.Length ? plain.skills[k].move : ""; }
        public static int KeyOf(string move) { for (int i = 0; i < 10; i++) if (On(i) == move) return i; return -1; }
        /// puts an ability on a key at once. From the hero's own keys on, when nothing is tried out yet. Was it on another key, the two change places
        public static void Put(int key, string move) { if (E == null || Skill(move) == null) return; if (One) { build.Put(key, move); Keep(); return; } if (!Mixing) { var o = new string[10]; for (int i = 0; i < 10; i++) o[i] = On(i); o.CopyTo(Keys, 0); Mixing = true; } int was = Array.IndexOf(Keys, move); if (was >= 0) Keys[was] = Keys[key]; Keys[key] = move; Whole = 0; Keep(); }
        public static void Turn(string move, int mod) { if (Skill(move) == null) return; bits[move] = Bits(move) ^ 1 << mod; Keep(); }
        /// a whole tree on the keys. Eleven do not fit on ten: the sixth stays away, and its name is said
        public static string Use(int way)
        {
            if (E == null) return ""; var S = E.skills(way); if (S == null) return ""; string left = ""; int k = 0; for (int i = 0; i < 10; i++) Keys[i] = ""; for (int i = 0; i < S.Length; i++) { if (S.Length > 10 && i == 5) { left = S[i].name; continue; } if (k < 10) Keys[k++] = S[i].move; } Mixing = true; Whole = way; Keep(); return left;
        }
        public static void Normal() { Mixing = false; Whole = 0; Keep(); }

        // ---- one big tree (OneTree.cs): its own switch, its own keys in PlayerPrefs, nothing of it in a hero's save ----
        const string OneKey = "spire.dev.onetree."; static OneTree.Build build; public static OneTree.Build Tree { get { return build; } } static bool oneRead, mineDuel; static int level = 50;
public static bool One { get { if (!oneRead) { oneRead = true; level = Mathf.Clamp(PlayerPrefs.GetInt(OneKey + "level", 50), 1, 50); } return true; } }
        /// does the hero in the game carry something he only tries out
        public static bool Playing { get { return One && build != null || Mixing; } } static string[] Now { get { return One && build != null ? build.keys : Keys; } }
        // the button of the dev page, once pressed for a class, answers before the quest does
        static bool? OpenKept(string c) { int v = PlayerPrefs.GetInt(OneKey + "open." + c, -1); return v != 0; /* here all three ways are open until somebody presses "Quest" */ }
        // before the quest and after it there are two sets of points, so that nothing is lost by turning the button to and fro
        static string BuildKey { get { return OneKey + (build.opened ? "all." : "first.") + cls; } }
        // the quest answers as soon as it is switched on (classquests.json, or Spire > Class quests > Try them now). Until then it counts as not done, and the button on the page stands in for it
        static bool Quested(string c) { return ClassQuests.Of(0) != null && ClassQuests.ColumnsOpen(c); }
        static void LoadOne() { OneTree.Dev = OpenKept; if (OneTree.Done == null) OneTree.Done = Quested; if (plain == null || cls == "") return; if (!oneRead && One) mine = null; build = new OneTree.Build(cls, Skill) { level = level, opened = OneTree.Opened(cls), given = PlayerPrefs.GetInt(OneKey + "given." + cls, 0) == 1 }; string s = PlayerPrefs.GetString(BuildKey, ""); if (s == "" && build.opened) s = PlayerPrefs.GetString(OneKey + "first." + cls, ""); build.Read(s); if (build.Spent == 0) Seed(); mine = null; }
        // nobody stands there with empty hands: the first ready build, or something of every way, the upper rows first, then upgrades
        static void Seed()
        {
            var B = build.tree.builds; if (B != null && B.Length > 0 && build.opened) { build.Read(B[0].picks + "|" + B[0].keys); if (build.Spent > 0) return; }
            int learned = 0; for (int round = 0; round < 6 && learned < 10; round++) foreach (var C in build.tree.columns) foreach (var n in C.skills) if (learned < 10 && !OneTree.IsStat(n.move) && n.row <= round && build.Rank(n.move) == 0 && build.Add(n.move)) { learned++; build.Add(n.move, 1); break; }
            for (int part = 1; part < 5; part++) foreach (var m in new List<string>(build.picks.Keys)) while (build.Add(m, part % 4)) { }
        }
        static void KeepOne() { mine = null; if (build == null || cls == "") return; PlayerPrefs.SetString(BuildKey, build.Say()); PlayerPrefs.Save(); }
        /// the quest, done or not done: until it is written, this is it
        public static void Quest(bool done) { if (cls == "") return; KeepOne(); PlayerPrefs.SetInt(OneKey + "open." + cls, done ? 1 : 0); LoadOne(); KeepOne(); }
        public static int Level { get { return level; } set { if (build == null) return; level = Mathf.Clamp(value, 1, 50); PlayerPrefs.SetInt(OneKey + "level", level); build.level = level; build.Trim(); KeepOne(); } }
        /// points are given back outside a fight only. The dummy that only stands there is no fight
        public static bool Fighting { get { var h = Fight.P; return Duel.On || h != null && !h.peace && !h.down && Fight.Active && Fight.Foes.Exists(f => f.Alive && !f.passive && (!Wild.On || f.Hunting)); } }
        public static string More(string move, int part) { string w = build.Why(move, part); if (w == null) { build.Add(move, part); KeepOne(); } return w; }
        public static string Less(string move, int part) { string w = Fighting ? "Not in a fight" : build.WhyKeep(move, part); if (w == null) { build.Take(move, part); KeepOne(); } return w; }
        /// the dev menu: every ability of all three ways, and with upgrades every rank. What was chosen before is kept, for the way back
        public static int Everything(bool upgrades) { if (build == null || cls == "") return 0; if (!build.given) PlayerPrefs.SetString(OneKey + "before." + cls, build.Say()); int n = build.Fill(upgrades); PlayerPrefs.SetInt(OneKey + "given." + cls, 1); KeepOne(); return n; }
        public static void Before() { if (build == null || cls == "" || !build.given) return; build.given = false; PlayerPrefs.DeleteKey(OneKey + "given." + cls); build.Read(PlayerPrefs.GetString(OneKey + "before." + cls, "")); KeepOne(); }
        public static string Nothing() { if (Fighting) return "Not in a fight"; build.given = false; PlayerPrefs.DeleteKey(OneKey + "given." + cls); build.Clear(); KeepOne(); return null; }
        public static string Ready(OneTree.ReadyD d) { if (Fighting) return "Not in a fight"; if (!build.opened && Array.Exists(d.picks.Split(' '), q => { int c; return build.Node(q.Split(':')[0], out c) != null && c > 0; })) Quest(true); build.Read(d.picks + "|" + d.keys); KeepOne(); return null; }
        // ---- builds somebody has saved for himself: a name and what Say() says, for each class, in PlayerPrefs like the tree itself ----
        public const int Shelf = 8; public class Saved { public string name, say; } static List<Saved> mineKept; static string keptOf; static string ShelfKey { get { return OneKey + "saved." + cls; } }
        public static List<Saved> Kept { get { if (mineKept != null && keptOf == cls) return mineKept; keptOf = cls; mineKept = new List<Saved>(); foreach (var l in PlayerPrefs.GetString(ShelfKey, "").Split('\n')) { var p = l.Split('\t'); if (p.Length == 2 && p[0] != "" && mineKept.Count < Shelf) mineKept.Add(new Saved { name = p[0], say = p[1] }); } return mineKept; } }
        static void KeepShelf() { PlayerPrefs.SetString(ShelfKey, string.Join("\n", Kept.ConvertAll(q => q.name + "\t" + q.say).ToArray())); PlayerPrefs.Save(); }
        public static string Named(string s) { return (s ?? "").Replace('\t', ' ').Replace('\n', ' ').Trim(); }
        public static int KeptAt(string name) { name = Named(name); return Kept.FindIndex(q => string.Equals(q.name, name, StringComparison.OrdinalIgnoreCase)); }
        /// what lies in the tree now under this name; one with the same name is written over. Null: done, otherwise why not
        public static string SaveAs(ref string name) { name = Named(name); if (build == null || cls == "") return "Nothing to save"; if (build.Spent == 0) return "Spend some points first"; if (name == "") for (int n = 1; KeptAt(name = "Build " + n) >= 0; n++) { } int i = KeptAt(name); if (i < 0 && Kept.Count >= Shelf) return "Eight are the most. Delete one first"; var q = new Saved { name = name, say = build.Say() }; if (i >= 0) Kept[i] = q; else Kept.Add(q); KeepShelf(); return null; }
        public static void Unsave(int i) { if (i < 0 || i >= Kept.Count) return; Kept.RemoveAt(i); KeepShelf(); }
        static bool Beyond(string picks) { return Array.Exists(picks.Split(' '), q => { int c; return build.Node(q.Split(':')[0], out c) != null && c > 0; }); }
        /// how many points a saved line is worth
        public static int Points(string say) { int n = 0; foreach (var q in say.Split('|')[0].Split(' ')) { var p = q.Split(':'); if (p.Length == 2) foreach (char d in p[1]) if (d >= '0' && d <= '9') n += d - '0'; } return n; }
        public static string Load(Saved q) { if (Fighting) return "Not in a fight"; if (!build.opened && Beyond(q.say.Split('|')[0])) Quest(true); build.Read(q.say); KeepOne(); return null; }
        // a way that has been opened in Ways (OtherWays.cs) and whose moves the game knows: its abilities are taken from otherways.json, numbers of the upgrades included, as soon as they stand there
static void FromData(string c) { for (int w = 1; w < 3; w++) { var W = Ways.Ready(c, w) ? Ways.Of(c, w) : null; if (W != null) foreach (var s in W.skills) if (!all.ContainsKey(s.move) && DB.Moves.ContainsKey(s.move)) all[s.move] = s; } }

        // ---- in the game for good: the switch in the list ----
        static string Path_(string f) { return Application.dataPath + "/Spire/Resources/SpireData/" + f + ".json"; } static string text; static float readAt = -9;
        static Regex Line(string move) { return new Regex("(\"on\"\\s*:\\s*)(true|false)(\\s*,\\s*\"move\"\\s*:\\s*\"" + Regex.Escape(move) + "\")"); }
        /// 1 on, 0 off, -1: it has no switch
        public static int InGame(string move) { if (E == null || E.file == null) return -1; if (text == null || Time.unscaledTime > readAt + 2) { readAt = Time.unscaledTime; try { string all_ = ""; foreach (var f in E.file.Split(',')) if (File.Exists(Path_(f))) all_ += File.ReadAllText(Path_(f)); text = all_; } catch (IOException) { text = text ?? ""; } } var m = Line(move).Match(text); return !m.Success ? -1 : m.Groups[2].Value == "true" ? 1 : 0; }
        public static bool Switch(string move, bool on)
        {
            if (E == null || E.file == null) return false; string file = null; try { var r = Line(move); foreach (var f in E.file.Split(',')) { if (!File.Exists(Path_(f))) continue; var s = File.ReadAllText(Path_(f)); if (!r.IsMatch(s)) continue; s = r.Replace(s, "${1}" + (on ? "true" : "false") + "${3}", 1); File.WriteAllText(Path_(f), s); file = f; text = null; break; } if (file == null) return false; } catch (Exception e) { Debug.LogWarning("Dev: the switch could not be written. " + e.Message); return false; }
            UnityEditor.AssetDatabase.ImportAsset("Assets/Spire/Resources/SpireData/" + file + ".json"); if (E.chosen != null) E.chosen(move, on); return true;
        }

        // ---- the hero: his own numbers, and those he only carries ----
        static readonly int[] real = new int[11], slots = new int[10]; static string home = ""; static Hero seen; static bool held; const string Copy = "spire.dev.tree.copy";
        static string Say(int[] a) { return string.Join(",", Array.ConvertAll(a, v => v.ToString())); }
        static bool Same(int[] a, int[] b) { for (int i = 0; i < b.Length; i++) if (a[i] != b[i]) return false; return true; }
        static void Learn(Hero h) { Array.Copy(h.own, real, 11); Array.Copy(h.slots, slots, 10); }
        static void Give(Hero h) { if (h.c != plain && plain != null && h.c.id == plain.id) h.c = plain; if (!Same(h.own, real)) Array.Copy(real, h.own, 11); for (int i = 11; i < h.own.Length; i++) h.own[i] = -1; if (!Same(h.slots, slots)) Array.Copy(slots, h.slots, 10); }
        // what was written of the numbers he only carries is written over again
        static void Mend() { if (home == "") return; string o = Say(real), s = Say(slots); bool bad = false; if (PlayerPrefs.HasKey(home + "own") && PlayerPrefs.GetString(home + "own") != o) { PlayerPrefs.SetString(home + "own", o); bad = true; } if (PlayerPrefs.HasKey(home + "slots") && PlayerPrefs.GetString(home + "slots") != s) { PlayerPrefs.SetString(home + "slots", s); bad = true; } if (bad) PlayerPrefs.Save(); }
        static void Note() { string v = home + "|" + Say(real) + "|" + Say(slots); if (PlayerPrefs.GetString(Copy, "") != v) { PlayerPrefs.SetString(Copy, v); PlayerPrefs.Save(); } }
        // Unity stopped while somebody tried things out: before any hero is read, his own numbers are put back
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Begin()
        {
            lists.Clear(); all.Clear(); bits.Clear(); pics.Clear(); old.Clear(); cls = home = ""; E = null; build = null; oneRead = false; OneTree.Forget(); plain = mine = null; seen = null; held = Mixing = leaving = false; Whole = 0; text = null; shown = false; readAt = -9;
            var q = PlayerPrefs.GetString(Copy, "").Split('|'); if (q.Length == 3 && q[0] != "") { if (PlayerPrefs.HasKey(q[0] + "own")) PlayerPrefs.SetString(q[0] + "own", q[1]); if (PlayerPrefs.HasKey(q[0] + "slots")) PlayerPrefs.SetString(q[0] + "slots", q[2]); PlayerPrefs.DeleteKey(Copy); PlayerPrefs.Save(); }
        }
        static int boxed = -1;
        static void Carry(Hero h)
        {
            var K = Now; if (mine == null || mineDuel != (One && Duel.On) || boxed != Boxes.Turned)
            {
                mineDuel = One && Duel.On; boxed = Boxes.Turned; var old = h.c.skills; var wait = (float[])h.ready.Clone(); mine = (ClassD)typeof(object).GetMethod("MemberwiseClone", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(plain, null); mine.skills = (SkillD[])plain.skills.Clone();
                // a key keeps what lies on it, and what lies on it keeps its waiting time: nothing gets ready sooner by moving it about
                for (int i = 0; i < 10; i++) { var s = One ? build.Ranked(K[i], mineDuel) : Skill(K[i]); if (s == null) { h.ready[i] = 0; continue; } int o = Array.FindIndex(old, q => q.move == s.move); h.ready[i] = o >= 0 && o < wait.Length ? wait[o] : 0; mine.skills[i] = s; }
                // what lies on an added box and on none of the ten keys is carried behind them
                var more = new List<SkillD>(mine.skills); foreach (var m in Combat.With(h, Boxes.Moves(h))) { if (more.Count >= h.own.Length || Array.IndexOf(K, m) >= 0) continue; var s = One ? build.Rank(m) > 0 ? build.Ranked(m, mineDuel) : null : Skill(m); if (s == null || more.FindIndex(plain.skills.Length, q => q.move == m) >= 0) continue; int o = Array.FindIndex(old, q => q.move == m); h.ready[more.Count] = o >= 0 && o < wait.Length ? wait[o] : 0; more.Add(s); } mine.skills = more.ToArray();
                mine.way = One ? "One big tree" : Whole > 0 ? Ways.Of(cls, Whole).n : "A mix"; if (shown) Paint(true);
            }
            if (One) for (int w = 1; w < 3; w++) { OneTree.Has[w] = false; for (int c = 0; c < build.tree.columns.Length; c++) if (build.tree.columns[c].way == w) OneTree.Has[w] = build.In(c) > 0; }
            h.c = mine; for (int i = 0; i < 10; i++) { bool on = K[i] != "" && Skill(K[i]) != null; h.slots[i] = on ? i : -1; h.own[i] = on ? Bits(K[i]) : -1; } for (int i = 10; i < h.own.Length; i++) h.own[i] = i >= plain.skills.Length && i < mine.skills.Length ? Bits(mine.skills[i].move) : -1;
        }
        /// once after everything else that happens in a picture
        public static void Step()
        {
            var h = Game.I != null ? Game.I.hero : null; if (h == null || In.Robot && !Test) { OneTree.On = false; return; } string at = Who.P + "spire.unity." + h.c.id + ".";
            if (h != seen || at != home) { if (!(held && at == home)) { if (held && h == seen) Give(h); if (held) Mend(); held = false; Free(); if (h.c.id != cls) Load(h.c.id); home = at; if (h.path == 0) { if (plain != null) h.c = plain; Learn(h); } } seen = h; }
            if (E == null) return; if (One && build != null && build.opened != OneTree.Opened(cls)) LoadOne(); bool rest = leaving || Who.Between || Game.Now == Mode.Pick || Menus.Showing;
            // the second or third way is played (OtherWays.cs): it is left alone, unless somebody tries something out here now
            if (h.path > 0) { if (!Playing || rest) { OneTree.On = false; if (shown) { shown = false; Paint(false); } return; } h.Walk(0); Learn(h); }
            if (Playing && !rest) { OneTree.On = One; OneTree.Mine = One ? build : null; if (!held) { Note(); held = true; } E.open(true); Carry(h); Mend(); if (!shown) { shown = true; Paint(true); } return; }
            OneTree.On = false; if (shown) { shown = false; Paint(false); } if (held || Menus.OtherTree) { Give(h); Mend(); held = false; Free(); } else if (!leaving) Learn(h); E.open(Playing);
        }
        /// the hero goes over to the second or third way: what is tried out ends, and his own numbers are back before they are written down
        public static void Down(Hero h) { if (h != seen) return; if (held) { Give(h); Mend(); held = false; Free(); } OneTree.On = false; if (shown) { shown = false; Paint(false); } if (Mixing) Normal(); }
        static void Free() { if (PlayerPrefs.HasKey(Copy)) PlayerPrefs.DeleteKey(Copy); }
        /// for tests, like In.Robot
        public static bool Test; static bool leaving; public static void Leave() { leaving = true; Step(); }

        // ---- pictures. The key bar asks for the picture of a place, not of an ability: while somebody tries things out, other pictures lie in those places ----
        static readonly Dictionary<string, Texture2D> pics = new Dictionary<string, Texture2D>(); static readonly Dictionary<int, Texture2D> old = new Dictionary<int, Texture2D>(); static bool shown; static Texture2D sheet;
        static int Row { get { return Array.FindIndex(DB.Classes, c => c.id == cls); } }
        static Texture2D Own(int i) { Texture2D t; int k = Row * 14 + i; if (old.TryGetValue(k, out t) && t) return t; return Mx.Skill(Row, i); }
        public static Texture2D Pic(string move) { return WarlockWays.PetPic(move) ?? Plain_(move); }
        // as it is without a pet: what lies in the key bar (Paint) must not keep the picture of a pet that has gone
        static Texture2D Plain_(string move)
        {
            Texture2D t; if (pics.TryGetValue(move, out t) && t) return t; if (E != null && E.pic != null && (t = E.pic(move))) return pics[move] = t; for (int i = 0; i < plain.skills.Length; i++) if (plain.skills[i].move == move) return Own(i);
            for (int w = 1; w < 3; w++) { var W = Ways.Of(cls, w); if (W == null) continue; foreach (var s in W.skills) if (s.move == move) { if (!sheet) { var a = Resources.Load<TextAsset>("SpireMenus/wayicons"); if (!a) return Texture2D.whiteTexture; sheet = new Texture2D(2, 2, TextureFormat.RGBA32, false, Mx.Linear); sheet.LoadImage(a.bytes, false); } int x = s.pic % 16 * 96, y = sheet.height - (s.pic / 16 + 1) * 96; if (y < 0 || x + 96 > sheet.width) return Texture2D.whiteTexture; t = new Texture2D(96, 96, TextureFormat.RGBA32, true, Mx.Linear) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Trilinear }; t.SetPixels(sheet.GetPixels(x, y, 96, 96)); t.Apply(true, true); return pics[move] = t; } }
            return Texture2D.whiteTexture;
        }
        static void Paint(bool on)
        {
            var f = typeof(Mx).GetField("cut", BindingFlags.Static | BindingFlags.NonPublic); var cut = f != null ? f.GetValue(null) as Dictionary<int, Texture2D> : null; if (cut == null || plain == null) return; int r = Row * 14;
            if (!on) { foreach (var q in old) cut[q.Key] = q.Value; old.Clear(); return; } if (!Looks.Icons) { shown = false; return; }
            for (int i = 0; i < 10; i++) { if (!old.ContainsKey(r + i)) old[r + i] = Mx.Skill(Row, i); } var K = Now; for (int i = 0; i < 10; i++) cut[r + i] = K[i] != "" ? Plain_(K[i]) : old[r + i];
        }

        // ---- the hand that does it ----
        [DefaultExecutionOrder(-1000)]
        class Hand : MonoBehaviour
        {
            static Hand I; public static void Begin() { if (I || Application.isBatchMode) return; var g = new GameObject("Dev tree"); DontDestroyOnLoad(g); I = g.AddComponent<Hand>(); UnityEditor.EditorApplication.playModeStateChanged -= End; UnityEditor.EditorApplication.playModeStateChanged += End; }
            // before the game and the account write for the last time
            static void End(UnityEditor.PlayModeStateChange s) { if (s != UnityEditor.PlayModeStateChange.ExitingPlayMode) return; UnityEditor.EditorApplication.playModeStateChanged -= End; Leave(); }
            void OnApplicationQuit() { Leave(); }
            void Update() { if (held) Mend(); }
            void LateUpdate() { if (F8() && !In.Chat && !In.Robot && E != null && !E.none && !One) { if (!Mixing) Use(1); else if (Whole == 1) Use(2); else Normal(); Hud.Note(Mixing ? "Trying out: " + Ways.Of(cls, Whole).n : "Back to normal", 2); } Step(); Menus.DevClaim(); }
            void OnGUI() { GUI.depth = -5; if (Event.current.type == EventType.Repaint) Menus.DevDraw(); }
            static bool F8()
            {
#if ENABLE_INPUT_SYSTEM
                var k = UnityEngine.InputSystem.Keyboard.current; return k != null && k.f8Key.wasPressedThisFrame;
#else
                return Input.GetKeyDown(KeyCode.F8);
#endif
            }
        }
    }

    // ---- the page: drawn over the one of OtherWays.cs, in the same measures ----
    public static partial class Menus
    {
        static bool BookPage { get { return Mine && !Showing && win == Win.Book && page == Pg.Skills && !petView && askHead == null && prize == null && !MapView.Open && Game.I != null && P != null && wayOf == P.c.id; } }
        /// the big tree lies open. The old pages, one for each way, are gone from the dev build (Owen, 29 December)
        public static bool OtherTree { get { return BookPage; } }
        static bool devClick; static string devSaid = ""; static float devSaidT;
        static bool In_(Rect r) { var m = MKeys.Mouse; var o = OnSheet(new Vector2(m.x / Mx.Scale, (Screen.height - m.y) / Mx.Scale)); float x = o.x, y = o.y; return x >= r.x && x <= r.xMax && y >= r.y && y <= r.yMax; }
        // a click on what is drawn here must not reach the page that lies under it. The ability keys on the page put the chosen one there
        public static void DevClaim()
        {
            devClick = devBack = false; if (!BookPage) return; if (Mx.Click && MKeys.Click && !Mx.Keys && (OneInGame >= 0 && In_(OneBtn) || LookOf != null && In_(LookBtn) || PetPage && In_(PetBtn))) { Mx.Click = false; devClick = true; return; } OneClaim();
        }
        static void DevSay(string s) { devSaid = s; devSaidT = Time.unscaledTime + 4; }
        public static void DevDraw()
        {
            if (!BookPage || Cam.Watch != null || Game.NoHud || tabAge < .05f) return; Mx.Begin(); WinEnter(); Mx.TextSize = Set.Text; Mx.A = Mathf.Clamp01(age * 6) * Mathf.Clamp01(tabAge * 5); Mx.Click = devClick; devClick = false; try { OneSwitch(); LookSwitch(); PetSwitch(); OnePage(); } finally { Mx.Leave(); Mx.Click = devBack = false; Mx.A = 1; CarryDraw(); GUI.color = Color.white; GUI.matrix = Matrix4x4.identity; }
        }
        // ================ one big tree: three columns, ranks, rows, points. Drawn over the page that lies under it ================
        static string oneSel = "", oneOf = ""; static bool devBack, oneShelf; static string shelfSel = "", oneCalled = ""; static int oneKill = -1; static float oneKillT;
        static Rect OneBtn { get { return new Rect(L, B + 10, 236, 42); } }
#if ENABLE_INPUT_SYSTEM
        static bool RightClick { get { var m = UnityEngine.InputSystem.Mouse.current; return m != null && m.rightButton.wasPressedThisFrame; } }
#else
        static bool RightClick { get { return Input.GetMouseButtonDown(1); } }
#endif
        // the look of the chosen ability, old or new (WarlockLook.cs)
        static Rect LookBtn { get { var r = OneBtn; return new Rect(r.xMax + 10, r.y, 236, r.height); } } static string LookOf { get { if (P.c.id != WarlockWays.Cls) return null; string m = oneSel; return WarlockLook.Has(m) ? m : null; } }
        static void LookSwitch() { string m = LookOf; if (m == null) return; var r = LookBtn; bool on = WarlockLook.New(m); if (Mx.Btn(r.x, r.y, r.width, r.height, on ? "Dev: its new look" : "Dev: its old look", on, true, 16)) { WarlockLook.Turn(m); DevSay(OneName(m) + (on ? ": the old look again" : ": the new look")); } }
        // what the pets do, each something of its own or as before (WarlockPets3.cs)
        static Rect PetBtn { get { return new Rect(R - 236, B + 10, 236, 42); } } static bool PetPage { get { if (P.c.id != WarlockWays.Cls) return false; int c; return DevTree.Tree != null && DevTree.Tree.Node(oneSel, out c) != null && c == 1; } }
        static void PetSwitch() { if (!PetPage) return; var r = PetBtn; bool on = WarlockWays.PetsOwn; if (Mx.Btn(r.x, r.y, r.width, r.height, on ? "Dev: each pet its own way" : "Dev: pets as before", on, true, 16)) { WarlockWays.PetsOwnTurn(); DevSay(on ? "Pets and their abilities as before" : "Every ability does something else for each pet"); } }
// what players get: the switch of the chosen ability, where it has one (the files in SpireData that begin with abel)
        static int OneInGame { get { return oneSel == "" || OneTree.IsStat(oneSel) ? -1 : DevTree.InGame(oneSel); } }
        static void OneSwitch() { int inn = OneInGame; if (inn < 0) return; var r = OneBtn; if (Mx.Btn(r.x, r.y, r.width, r.height, inn > 0 ? "Players: have it" : "Players: not yet", inn > 0, true, 16) && DevTree.Switch(oneSel, inn == 0)) DevSay(inn == 0 ? OneName(oneSel) + ": players get it with the next version" : OneName(oneSel) + ": players do not get it"); }
        // everything on the page is this page's
        static void OneClaim()
        {
            if (DevTree.Tree == null) return; var a = new Rect(L, T, R - L, B - T); if (In_(a)) { if (Mx.Click && MKeys.Click && !Mx.Keys) { Mx.Click = false; devClick = true; } if (RightClick) devBack = true; }
            if (oneOf != P.c.id) { oneOf = P.c.id; oneSel = ""; oneShelf = false; oneCalled = ""; oneKill = -1; if (typing == "build") typing = null; } if (oneSel == "" && DevTree.Tree.tree.columns.Length > 0) oneSel = DevTree.Tree.tree.columns[0].skills[0].move; if (sel < 0) sel = 0; if (In.Chat || typing != null) return; for (int i = 0; i < 10; i++) if (In.Down(Act.S1 + i)) OneKey(i);
        }
        static void OneKey(int i) { if (OneTree.IsStat(oneSel)) DevSay("It is always on and needs no key"); else if (DevTree.Tree.Rank(oneSel) > 0) { DevTree.Put(i, oneSel); Sfx.Play("tick"); } else DevSay("Learn it first, then put it on a key"); }
        static bool Back(float x, float y, float w, float h) { if (!devBack || !Mx.Over(x, y, w, h)) return false; devBack = false; return true; }
        static void OneMore(string m, int part) { string no = DevTree.More(m, part); if (no != null) DevSay(no); else Sfx.Play("level", .3f); }
        static void OneLess(string m, int part) { string no = DevTree.Less(m, part); if (no != null) DevSay(no); else Sfx.Play("tick"); }
        static string OneName(string m) { var u = OneTree.Stat(m); if (u != null) return P.c.res == "mana" && !string.IsNullOrEmpty(u.mana) ? u.mana : u.n; var s = DevTree.Skill(m); if (s != null) return s.name; for (int w = 1; w < 3; w++) { var W = Ways.Of(P.c.id, w); if (W != null) foreach (var q in W.skills) if (q.move == m) return q.name; } return m; }
        static void OnePage()
        {
            var b = DevTree.Tree; if (b == null || b.tree.columns.Length == 0 || oneSel == "") return; bool slim = R - L < 1600; float pw = slim ? 400 : 500, w = R - L - pw - 24, X = L + (slim ? 20 : 30), ww = w - (X - L) * 2; Mx.Box(L - 2, T - 2, R - L + 4, B - T + 4, new Color(.05f, .11f, .18f, 1), 26); Mx.Plate(L, T, w, B - T, 1);
            Mx.Head(X, T + 14, 270, "The " + P.c.name, slim ? 24 : 28, Mx.Cream); if (!slim) Mx.Text(X + 286, T + 20, ww - 286 - 330, 34, "Mix what you like from all three ways", 18, Mx.Soft, TextAnchor.MiddleLeft); int left = b.Left; Mx.Img("star", X + ww - 236, T + 16, 40, 40, left > 0 ? Mx.Gold : Mx.Faint); Mx.Num(X + ww - 194, T + 15, 46, 42, left.ToString(), 32, left > 0 ? Mx.Gold : Mx.Soft); Mx.Text(X + ww - 142, T + 15, 142, 42, "of " + b.All + " points left", 17, Mx.Soft, TextAnchor.MiddleLeft);
            float gap = 14, cw = (ww - 2 * gap) / 3; for (int c = 0; c < b.tree.columns.Length && c < 3; c++) OneColumn(b, c, X + c * (cw + gap), cw); OneKeys(b, X, ww, slim); if (oneShelf && shelfSel != oneSel) { oneShelf = false; typing = null; } if (oneShelf) OneShelf(b, R - pw, pw); else OneSide(b, R - pw, pw); SkillClips.Draw(L + 14, R - 14);
        }
        static void OneColumn(OneTree.Build b, int c, float x, float cw)
        {
            const float rh = 99, ns = 62; var C = b.tree.columns[c]; var W = Ways.Of(P.c.id, C.way); float y0 = T + 127, iw = (cw - 46) / 3; bool shut = b.Shut(c); int made = 0, all = 0; foreach (var n in C.skills) if (!OneTree.IsStat(n.move)) { all++; if (b.Made(n.move)) made++; }
            Mx.Box(x, T + 66, cw, B - T - 216, new Color(.04f, .095f, .157f, .55f), 16); Mx.Card(x, T + 66, cw, 52, new Color(.07f, .16f, .243f, .95f)); Mx.CardRim(x, T + 66, cw, 52, Mx.Of(Mx.Gold, .6f)); Mx.Text(x + 16, T + 68, cw - 80, 28, C.way == 0 || W == null ? OnePlain.way : W.n, 20, Mx.Gold, TextAnchor.MiddleLeft, Mx.Bold);
            Mx.Text(x + 16, T + 93, cw - 80, 20, made == 0 ? "Not made yet" : made < all ? made + " of " + all + " are made" : C.way == 0 || W == null ? OnePlain.role : W.r, 14, made < all ? Mx.Rose : Mx.Soft, TextAnchor.MiddleLeft); Mx.Img("disc", x + cw - 54, T + 70, 44, 44); Mx.Num(x + cw - 54, T + 70, 44, 43, b.In(c).ToString(), 20, Mx.Cream);
            Func<OneTree.NodeD, Vector2> at = n => new Vector2(x + 42 + n.place * iw + iw / 2, y0 + n.row * rh + 4 + ns / 2);
            for (int r = 0; r < OneTree.Rules.rows.Length; r++)
            {
                if (!Array.Exists(C.skills, n => n.row == r)) continue; float y = y0 + r * rh; bool op = b.Open(c, r); int need = b.Needs(c, r); if (r > 0) Mx.Box(x + 10, y - 7, cw - 20, 1, Mx.Of(Mx.Gold, op ? .24f : .10f)); if (r == 0) { if (!shut) Mx.Text(x + 3, y + 14, 38, 20, "open", 12, Mx.Mint, TextAnchor.MiddleCenter); }
                else { Mx.Num(x + 5, y + 14, 34, 20, need.ToString(), 17, op ? Mx.Mint : Mx.Faint); Mx.Img(op ? "check" : "lock", x + 14, y + 37, 16, 16, op ? Mx.Mint : Mx.Faint); }
            }
            // arrows go straight down
            foreach (var n in C.skills)
            {
                if (string.IsNullOrEmpty(n.after)) continue; int q; var up = b.Node(n.after, out q); if (up == null) continue; var p = at(up); var d = at(n); bool lit = b.Rank(up.move) > 0, got = b.Rank(n.move) > 0; var k = got ? Mx.Of(Mx.Gold, .9f) : lit && !shut ? Mx.Of(Mx.Gold, .5f) : new Color(1, 1, 1, .18f); float y1 = p.y + ns / 2 + 25, y2 = d.y - ns / 2 - 6; // a stat buff stands in the way: around it
                bool round_ = Array.Exists(C.skills, z => OneTree.IsStat(z.move) && z.place == n.place && z.row > up.row && z.row < n.row); if (!round_) Mx.Box(d.x - 1.5f, y1, 3, y2 - y1, k); else { float sx = d.x - iw / 2 + 1, y3 = y2 - 5; Mx.Box(sx - 1.5f, y1, d.x - sx + 3, 3, k); Mx.Box(sx - 1.5f, y1 + 3, 3, y3 - y1 - 3, k); Mx.Box(sx - 1.5f, y3, d.x - sx + 3, 3, k); Mx.Box(d.x - 1.5f, y3 + 3, 3, y2 - y3 - 3, k); }
                Mx.Sign("down", d.x - 9, y2 - 11, 18, k);
            }
            foreach (var n in C.skills)
            {
                string m = n.move; int k = b.Rank(m), most = b.Most(m); bool made_ = most > 0, op = b.Why(m) == null || k > 0, on = oneSel == m; var c_ = at(n); float hw = Mathf.Min(iw, 110), q = ns / 2; bool over_ = Mx.Point(c_.x - hw / 2, c_.y - q - 2, hw, ns + 26); if (over_ && carry == "" && !OneTree.IsStat(m)) SkillClips.Over(P.kin.id, m, OneName(m), c_, q, n.row < 3); q += 4 * Mx.Ease(c_.x, c_.y, on || over_); var st = OneTree.Stat(m); if (on && st != null) Mx.Img("ringglow", c_.x - q * 1.5f, c_.y - q * 1.5f, q * 3, q * 3, Mx.Gold); else if (on) Mx.Img("nodeglow", c_.x - q * 1.42f, c_.y - q * 1.42f, q * 2.84f, q * 2.84f, Mx.Gold); if (st != null) OneStat(st, c_.x, c_.y, q - 4, k > 0 ? 1 : op ? .72f : .42f); else Mx.Img("node", c_.x - q - 4, c_.y - q - 4, q * 2 + 8, q * 2 + 8, k > 0 ? Color.white : op ? new Color(.80f, .85f, .92f) : new Color(.47f, .53f, .63f)); float z = q + 6; if (st == null) Mx.Pic(DevTree.Pic(m), c_.x - z / 2, c_.y - z / 2, z, z, k > 0 ? Color.white : op ? new Color(.68f, .74f, .83f, .92f) : new Color(.40f, .45f, .54f, .7f), 8);
                float bw = made_ ? 36 : 48, bx = c_.x + ns / 2 - 15 - (bw - 36) / 2, by = c_.y + ns / 2 - 17; Mx.Box(bx - 1, by - 1, bw + 2, 22, new Color(.03f, .07f, .12f), 8); Mx.Box(bx, by, bw, 20, !made_ ? new Color(.30f, .16f, .18f) : k >= most ? new Color(.59f, .39f, .12f) : k > 0 ? new Color(.09f, .34f, .30f) : new Color(.12f, .19f, .27f), 7); Mx.Num(bx, by - 1, bw, 20, made_ ? k + "/" + most : "not yet", made_ ? 14 : 12, k > 0 || op ? Mx.Cream : Mx.Faint);
                if (k > 0) for (int i = 1; i < 4; i++) { int v = b.Rank(m, i), mx = b.Most(m, i); if (mx == 0) continue; float px = c_.x - q - 6, py = c_.y - 35 + i * 15; Mx.Img("pip", px - 7, py - 7, 14, 14, v >= mx ? Mx.Gold : v > 0 ? new Color(.35f, .67f, .59f) : new Color(.10f, .19f, .29f)); Mx.Img("piprim", px - 7, py - 7, 14, 14, v > 0 ? Mx.Cream : new Color(1, 1, 1, .35f)); }
                if (st == null) KeyRow(m, c_.x, c_.y - ns / 2 - 11, 20);
                Mx.Text(c_.x - iw / 2, c_.y + ns / 2 + 5, iw, 20, OneName(m), 15, on ? Mx.Gold : k > 0 ? Mx.Cream : op ? Mx.Soft : Mx.Faint, TextAnchor.MiddleCenter, k > 0 ? Mx.Bold : null); if (Floating && st == null) Grab(c_.x - hw / 2, c_.y - ns / 2 - 2, hw, ns + 26, m, on ? () => OneMore(m, 0) : (Action)null); if (Mx.Hit(c_.x - hw / 2, c_.y - ns / 2 - 2, hw, ns + 26)) { if (on && (!Floating || st != null)) OneMore(m, 0); oneSel = m; } if (Back(c_.x - hw / 2, c_.y - ns / 2 - 2, hw, ns + 26)) { oneSel = m; OneLess(m, 0); }
            }
            if (shut) { float y = y0 + 2 * rh + 6; Mx.Box(x + 20, y, cw - 40, 82, new Color(.05f, .12f, .19f, .97f), 14); Mx.CardRim(x + 20, y, cw - 40, 82, Mx.Of(Mx.Gold, .7f)); Mx.Img("lock", x + 34, y + 27, 28, 28, Mx.Gold); Mx.Text(x + 74, y + 12, cw - 108, 28, "Still closed", 19, Mx.Gold, TextAnchor.MiddleLeft, Mx.Bold); Mx.Text(x + 74, y + 40, cw - 108, 26, "A quest at about level " + OneTree.OpensAt + " opens it", 15, Mx.Soft, TextAnchor.MiddleLeft); }
        }
        // a round one: colour and sign say which stat
        static void OneStat(OneTree.StatD s, float x, float y, float r, float light) { Color c; if (!ColorUtility.TryParseHtmlString(s.color, out c)) c = Mx.Gold; Mx.Img("disc", x - r, y - r, r * 2, r * 2, new Color(light, light, light, 1)); float i = r * .84f; Mx.Img("discfill", x - i, y - i, i * 2, i * 2, new Color(c.r * light, c.g * light, c.b * light, 1)); float g = r * .54f; Mx.Sign(s.pic, x - g, y - g, g * 2, new Color(1, .97f, .88f, light)); }
        static string OneGives(OneTree.StatD s, float v) { return Pct(v) + " " + (P.c.res == "mana" && !string.IsNullOrEmpty(s.mana_say) ? s.mana_say : s.say); }
        // the page of a stat buff: what a rank gives, and what all of them give together
        static void OneStatSide(OneTree.Build b, OneTree.StatD s, string m, int c, float px, float pw)
        {
            var W = Ways.Of(P.c.id, b.tree.columns[c].way); int k = b.Rank(m), most = b.Most(m); Mx.Page(px, T, pw, B - T); bool slim = pw < 450; float x = px + (slim ? 26 : 34), w = pw - (x - px) * 2, Y = T + 26, i_ = slim ? 84 : 104; OneStat(s, x + i_ / 2, Y + i_ / 2, i_ / 2, 1); float tx = x + i_ + 16, tw = w - i_ - 16; Mx.Head(tx, Y - 4, tw, OneName(m), slim ? 24 : 28, Mx.Ink); Mx.Text(tx, Y + (slim ? 30 : 38), tw, 24, c == 0 || W == null ? OnePlain.way : W.n, 16, Mx.InkSoft, TextAnchor.MiddleLeft); Mx.Text(tx, Y + (slim ? 56 : 70), tw, 26, "Always on, needs no key", 17, Mx.Ink, TextAnchor.MiddleLeft, Mx.Bold); Y += i_ + 14;
            float th = Mathf.Min(80, Mx.Tall(s.t, 18, w)); Mx.Text(x, Y, w, th, s.t, 18, Mx.Ink, TextAnchor.UpperLeft, null, true); Y += th + 8; Mx.Section(x, Y, w, "Ranks", true, 18); Y += 33; float rw = (w - 16) / 3;
            for (int i = 0; i < 3 && i < most; i++) { bool got = k > i; float X = x + i * (rw + 8); Mx.Card(X, Y, rw, 52, got ? new Color(.93f, .74f, .38f, .62f) : new Color(.78f, .66f, .46f, .28f)); if (got) Mx.CardRim(X, Y, rw, 52, Mx.InkGold); Mx.Text(X + 6, Y + 4, rw - 12, 24, "Rank " + (i + 1), 17, Mx.Ink, TextAnchor.MiddleCenter, Mx.Bold); Mx.Text(X + 6, Y + 27, rw - 12, 20, Pct(s.each * (i + 1)), 15, Mx.InkSoft, TextAnchor.MiddleCenter); if (Mx.Hit(X, Y, rw, 52)) { if (k > i) OneLess(m, 0); else OneMore(m, 0); } if (Back(X, Y, rw, 52)) OneLess(m, 0); } Y += 58;
            string why = b.Why(m); Mx.Text(x, Y, w, 24, k > 0 ? "Now " + OneGives(s, s.each * k) : why ?? "Can be learned", 16, k > 0 || why == null ? Mx.InkGood : Mx.InkBad, TextAnchor.MiddleLeft, Mx.Bold); Y += 34;
            Mx.Section(x, Y, w, "All your stat buffs", true, 18); Y += 34; float low = B - 78; int n = 0; foreach (var q in OneTree.Rules.stats) { float g = b.Gives(q.k); if (g <= 0 || Y + 34 > low - 34) continue; n++; OneStat(q, x + 14, Y + 14, 14, 1); Mx.Text(x + 38, Y, w - 38, 28, OneGives(q, g), 17, q.k == s.k ? Mx.InkGold : Mx.Ink, TextAnchor.MiddleLeft, q.k == s.k ? Mx.Bold : null); Y += 34; } if (n == 0) Mx.Text(x, Y, w, 26, "None yet", 16, Mx.InkSoft, TextAnchor.MiddleLeft);
            Mx.Text(x, low - 28, w, 24, "They do not count in duels", 14, Mx.InkSoft, TextAnchor.MiddleCenter); if (Mx.Btn(x, low, (w - 10) / 2, 46, "Take one back", false, k > 0, 16, null, true)) OneLess(m, 0); if (Mx.Btn(x + (w + 10) / 2, low, (w - 10) / 2, 46, why == null ? k == 0 ? "Learn, 1 point" : "One more rank" : k >= most ? "All ranks taken" : "Locked", true, why == null, 16, null, true)) OneMore(m, 0);
        }
        static void OneKeys(OneTree.Build b, float X, float ww, bool slim)
        {
            float ky = B - 140, bw = slim ? 252 : 296, s = Mathf.Min(68, (ww - bw - 20 - 9 * 10) / 10); bool say = Time.unscaledTime < devSaidT && devSaid != ""; Mx.Text(X, ky - 1, say ? ww : 200, 28, say ? devSaid : "Your ten keys", 18, say ? Mx.Cream : Mx.Gold, TextAnchor.MiddleLeft, Mx.Bold); if (!say) Mx.Line(X + 140, ky + 13, ww - 140, Mx.Of(Mx.Gold, .75f));
            for (int i = 0; i < 10; i++) { float x = X + i * (s + 10), y = ky + 36; bool bold = Combat.For(P); string k = bold ? Combat.At(P, i) : b.keys[i]; if (Mx.Slot(x, y, s, -1, k != "" && k == oneSel)) { if (bold && b.Rank(oneSel) > 0) { Combat.Put(P, i, oneSel); Sfx.Play("tick"); } else OneKey(i); } if (k != "") Mx.Pic(DevTree.Pic(k), x + 7, y + 7, s - 14, s - 14, Color.white, 8); Mx.KeyCap(x - 5, y + s - 14, In.SlotKey[i], 22); }
            float u = (bw - 8) / 2, bx = X + ww - bw; string no = null;
            if (Mx.Btn(bx, ky + 34, u, 40, "All points back", false, b.Spent > 0, 15)) { no = DevTree.Nothing(); DevSay(no ?? "All points are back"); } if (Mx.Btn(bx + u + 8, ky + 34, u, 40, "Builds", oneShelf, true, 15)) { oneShelf = !oneShelf; shelfSel = oneSel; typing = null; }
            if (Mx.Btn(bx, ky + 80, u, 40, b.opened ? "Quest: done" : "Quest: not done", b.opened, true, 15)) { if (DevTree.Fighting) DevSay("Not in a fight"); else { DevTree.Quest(!b.opened); DevSay(DevTree.Tree.opened ? "All three ways are open" : "Only the first way, as before the quest"); } }
            if (Mx.Btn(bx + u + 8, ky + 80, u, 40, "Level " + b.level, false, true, 15)) { if (DevTree.Fighting) DevSay("Not in a fight"); else { int l = b.level; DevTree.Level = l >= 50 ? 1 : l < 15 ? 15 : l < 30 ? 30 : 50; DevSay("Level " + DevTree.Level + " has " + DevTree.Tree.All + " points"); } }
        }
        // the page of the builds: save what lies in the tree now, take up one that was saved, or one that comes with the class
        static string OneSplit(OneTree.Build b, string say) { var n = new int[3]; foreach (var q in say.Split('|')[0].Split(' ')) { int c; if (b.Node(q.Split(':')[0], out c) != null && c < 3) n[c] += DevTree.Points(q); } var a = new List<string>(); for (int c = 0; c < 3 && c < b.tree.columns.Length; c++) if (n[c] > 0) { var W = Ways.Of(P.c.id, b.tree.columns[c].way); a.Add((b.tree.columns[c].way == 0 || W == null ? OnePlain.way : W.n) + " " + n[c]); } return string.Join(", ", a.ToArray()); }
        static bool OneBuild(float x, float y, float w, float h, string name, string sub, bool now) { bool o = Mx.Point(x, y, w, h); Mx.Card(x, y, w, h, now ? new Color(.93f, .74f, .38f, .62f) : new Color(.78f, .66f, .46f, o ? .50f : .28f)); if (now) Mx.CardRim(x, y, w, h, Mx.InkGold); Mx.Text(x + 14, y + 3, w - 28, 26, name, 18, Mx.Ink, TextAnchor.MiddleLeft, Mx.Bold); Mx.Text(x + 14, y + 27, w - 28, 20, sub, 14, Mx.InkSoft, TextAnchor.MiddleLeft); return Mx.Hit(x, y, w, h); }
        static void OneShelf(OneTree.Build b, float px, float pw)
        {
            Mx.Page(px, T, pw, B - T); bool slim = pw < 450; float x = px + (slim ? 26 : 34), w = pw - (x - px) * 2, Y = T + 22; Mx.Head(x, Y, w, "Builds", slim ? 26 : 30, Mx.Ink); Y += 46; Mx.Text(x, Y, w, 22, "Points and keys, for the " + P.c.name + " only", 15, Mx.InkSoft, TextAnchor.MiddleLeft); Y += 32;
            float sw = slim ? 104 : 124; Field("build", x, Y, w - sw - 10, ref oneCalled, 18, "Name it", true); bool over = DevTree.KeptAt(oneCalled) >= 0; if (Mx.Btn(x + w - sw, Y + 1, sw, 44, over ? "Save over" : "Save", true, true, 17, null, true)) { typing = null; string no = DevTree.SaveAs(ref oneCalled); DevSay(no ?? oneCalled + " is saved"); if (no == null) Sfx.Play("level", .3f); oneKill = -1; } Y += 58;
            var K = DevTree.Kept; string now = b.Say(); Mx.Section(x, Y, w, "Yours, " + K.Count + " of " + DevTree.Shelf, true, 18); Y += 32; if (K.Count == 0) { Mx.Text(x, Y, w, 48, "None yet. Spend your points, give it a name and press Save.", 16, Mx.InkSoft, TextAnchor.UpperLeft, null, true); Y += 54; }
            for (int i = 0; i < K.Count; i++)
            {
                var q = K[i]; bool sure = oneKill == i && Time.unscaledTime < oneKillT; float dw = sure ? 92 : 44; if (OneBuild(x, Y, w - dw - 6, 50, q.name, OneSplit(b, q.say), q.say == now)) { typing = null; oneKill = -1; int had = DevTree.Points(q.say); string no = DevTree.Load(q); if (no == null) { oneCalled = q.name; Sfx.Play("level", .3f); int lost = had - DevTree.Tree.Spent; no = lost > 0 ? q.name + ": " + lost + (lost == 1 ? " point does" : " points do") + " not fit any more" : q.name + ", ready to play"; } DevSay(no); return; }
                if (Mx.Btn(x + w - dw, Y + 5, dw, 40, sure ? "Delete?" : "x", sure, true, sure ? 15 : 18, null, true)) { if (sure) { DevSay(q.name + " is deleted"); DevTree.Unsave(i); oneKill = -1; return; } oneKill = i; oneKillT = Time.unscaledTime + 3; } Y += 55;
            }
            var P_ = b.tree.builds; if (P_ == null || P_.Length == 0) return; Y += 6; Mx.Section(x, Y, w, "Ready to play", true, 18); Y += 32; foreach (var d in P_) { if (OneBuild(x, Y, w, 50, d.name, OneSplit(b, d.picks), false)) { typing = null; oneKill = -1; string no = DevTree.Ready(d); if (no == null) Sfx.Play("level", .3f); DevSay(no ?? d.name + ", ready to play"); return; } Y += 55; }
        }
        static ClassD OnePlain { get { string id = P.c.id; return Array.Find(DB.Classes, q => q.id == id) ?? P.c; } }
        static string Pct(float v) { return Mathf.RoundToInt(v * 100) + "%"; }
        // what an upgrade gives at a rank, in a few words
        static string OneSays(ModD m)
        {
            var a = new List<string>(); if (m.D != 1) a.Add(Pct(m.D - 1) + " stronger"); if (m.R != 1) a.Add(Pct(m.R - 1) + " further"); if (m.L != 1) a.Add(Pct(m.L - 1) + " longer"); if (m.T != 1) a.Add("ready " + Pct(1 - m.T) + " sooner"); if (m.C != 1) a.Add(Pct(1 - m.C) + " cheaper"); if (m.k != 1) a.Add(Pct(m.k - 1) + " more push"); if (m.s != 0) a.Add("slows by " + Pct(m.s)); if (m.b != 0) a.Add("burns for " + m.b.ToString("0.#")); if (m.H != 0) a.Add(Pct(m.H) + " of the damage heals"); if (m.h != 0) a.Add("heals " + m.h.ToString("0.#")); if (m.i != 0) a.Add("untouchable " + m.i.ToString("0.##") + " s"); if (m.v != 0) a.Add("faster for " + m.v.ToString("0.#") + " s"); if (m.g != 0) a.Add(m.g.ToString("0.#") + " back for each enemy"); if (m.u != 0) a.Add("stuns " + m.u.ToString("0.##") + " s"); if (m.l != 0) a.Add("throws higher"); return string.Join(", ", a.ToArray());
        }
        static void OneSide(OneTree.Build b, float px, float pw)
        {
            string m = oneSel; int c; var n = b.Node(m, out c); if (n == null) return; var u_ = OneTree.Stat(m); if (u_ != null) { OneStatSide(b, u_, m, c, px, pw); return; } var S = DevTree.Skill(m); var W = Ways.Of(P.c.id, b.tree.columns[c].way); SkillD D = W != null && b.tree.columns[c].way > 0 ? Array.Find(W.skills, q => q.move == m) : null; int k = b.Rank(m); var now = S != null && k > 0 ? b.Ranked(m, false) : null; float cost = S != null ? S.cost : D != null ? D.cost : 0, cd = S != null ? S.cd : D != null ? D.cd : 0, d = 1, l = 1, reach = 1; if (now != null) foreach (var q in now.mods) { cost *= q.C; cd *= q.T; d *= q.D; l *= q.L; reach *= q.R; }
            Mx.Page(px, T, pw, B - T); bool slim = pw < 450; float x = px + (slim ? 26 : 34), w = pw - (x - px) * 2, Y = T + 26, i_ = slim ? 84 : 104; Mx.Pic(DevTree.Pic(m), x, Y, i_, i_, S != null ? Color.white : new Color(.7f, .7f, .7f), 14); Mx.CardRim(x - 2, Y - 2, i_ + 4, i_ + 4, Mx.InkGold); KeyRow(m, x + i_ / 2, Y + i_ - 18, 25); float tx = x + i_ + 16, tw = w - i_ - 16; Mx.Head(tx, Y - 4, tw, OneName(m), slim ? 24 : 28, Mx.Ink); Mx.Text(tx, Y + (slim ? 30 : 38), tw, 24, (c == 0 || W == null ? OnePlain.way : W.n) + (string.IsNullOrEmpty(n.after) ? "" : ", after " + OneName(n.after)), 16, Mx.InkSoft, TextAnchor.MiddleLeft);
            string res = P.c.res == "mana" ? "mana" : P.c.res == "drunk" ? "drink" : "energy"; float sy = Y + (slim ? 58 : 72); Mx.Sign("bolt", tx, sy, 22, Mx.InkGold); Mx.Text(tx + 25, sy - 2, tw * .45f - 25, 26, cost.ToString("0.#") + " " + res, 17, Mx.Ink, TextAnchor.MiddleLeft, Mx.Bold); Mx.Sign("clock", tx + tw * .47f, sy, 22, Mx.InkGold); Mx.Text(tx + tw * .47f + 25, sy - 2, tw * .53f - 25, 26, cd.ToString("0.#") + " seconds", 17, Mx.Ink, TextAnchor.MiddleLeft, Mx.Bold); Y += i_ + 14;
            string desc = S != null ? S.desc : D != null ? D.desc : ""; float th = Mathf.Min(118, Mx.Tall(desc, 18, w)); Mx.Text(x, Y, w, th, desc, 18, Mx.Ink, TextAnchor.UpperLeft, null, true); Y += th + 8;
            if (S == null) { Mx.Card(x, Y, w, 64, new Color(.72f, .40f, .34f, .30f)); Mx.Text(x + 16, Y + 6, w - 32, 28, "Not made yet", 20, Mx.InkBad, TextAnchor.MiddleLeft, Mx.Bold); Mx.Text(x + 16, Y + 34, w - 32, 24, "One can read it here, but not learn it.", 15, Mx.InkSoft, TextAnchor.MiddleLeft); return; }
            Mx.Section(x, Y, w, "Ranks", true, 18); Y += 33; float rw = (w - 16) / 3; var ru = OneTree.Rules; for (int i = 0; i < 3; i++) { bool got = k > i; float X = x + i * (rw + 8), step = n.rank == "last" ? ru.last : n.rank == "wait" ? ru.wait : ru.hit; string t = i == 0 ? "as today" : Pct(step * i) + (n.rank == "last" ? " longer" : n.rank == "wait" ? " sooner" : " stronger"); Mx.Card(X, Y, rw, 52, got ? new Color(.93f, .74f, .38f, .62f) : new Color(.78f, .66f, .46f, .28f)); if (got) Mx.CardRim(X, Y, rw, 52, Mx.InkGold); Mx.Text(X + 6, Y + 4, rw - 12, 24, "Rank " + (i + 1), 17, Mx.Ink, TextAnchor.MiddleCenter, Mx.Bold); Mx.Text(X + 6, Y + 27, rw - 12, 20, t, 14, Mx.InkSoft, TextAnchor.MiddleCenter); if (Mx.Hit(X, Y, rw, 52)) { if (k > i) OneLess(m, 0); else OneMore(m, 0); } if (Back(X, Y, rw, 52)) OneLess(m, 0); } Y += 58;
            string sum = ""; if (now != null) { if (d > 1.001f) sum += Pct(d - 1) + " stronger, "; if (reach > 1.001f) sum += Pct(reach - 1) + " further, "; if (l > 1.001f) sum += Pct(l - 1) + " longer, "; sum = sum == "" ? "Now as it is today" : "Now " + sum.Substring(0, sum.Length - 2) + " than the plain one"; } else sum = b.Why(m) ?? "Can be learned"; Mx.Text(x, Y, w, 24, sum, 16, now != null || b.Why(m) == null ? Mx.InkGood : Mx.InkBad, TextAnchor.MiddleLeft, Mx.Bold); Y += 28;
            Mx.Section(x, Y, w, "Upgrades", true, 18); Y += 33; float low = B - 78, mh = Mathf.Clamp((low - 34 - Y) / 3 - 7, 50, 74); for (int i = 1; i <= 3 && i <= S.mods.Length; i++)
            {
                int v = b.Rank(m, i), mx = b.Most(m, i); var q = S.mods[i - 1]; bool ov = Mx.Point(x, Y, w, mh); Mx.Card(x, Y, w, mh, v > 0 ? new Color(.93f, .74f, .38f, .60f) : new Color(.78f, .66f, .46f, ov ? .48f : .28f)); if (v > 0) Mx.CardRim(x, Y, w, mh, Mx.InkGold); Mx.Text(x + 14, Y + 4, w - 86, 25, q.n, 18, mx > 0 ? Mx.Ink : Mx.InkSoft, TextAnchor.MiddleLeft, Mx.Bold);
                Mx.Text(x + 14, Y + 28, w - 28, mh - 30, mx == 0 ? q.t + " (does nothing in the game yet)" : mx < 2 ? q.t : q.t + (w < 380 ? " Rank 2: half more." : (v > 1 ? " Now " : " Rank 2: ") + OneSays(OneTree.Grown(q, 2)) + "."), 14, Mx.InkSoft, TextAnchor.UpperLeft, null, true); for (int j = 0; j < mx; j++) { float X = x + w - 14 - (mx - j) * 24; Mx.Img("pip", X, Y + 8, 20, 20, j < v ? Mx.InkGold : new Color(.55f, .42f, .28f, .35f)); }
                if (Mx.Hit(x, Y, w, mh)) OneMore(m, i); if (Back(x, Y, w, mh)) OneLess(m, i); Y += mh + 7;
            }
            Mx.Text(x, low - 28, w, 24, "Click a card for a rank, right click takes it back", 14, Mx.InkSoft, TextAnchor.MiddleCenter); string why = b.Why(m); if (Mx.Btn(x, low, (w - 10) / 2, 46, "Take one back", false, k > 0, 16, null, true)) OneLess(m, 0); if (Mx.Btn(x + (w + 10) / 2, low, (w - 10) / 2, 46, why == null ? k == 0 ? "Learn, 1 point" : "One more rank" : k >= 3 ? "All ranks taken" : "Locked", true, why == null, 16, null, true)) OneMore(m, 0);
        }
    }
}
#endif
