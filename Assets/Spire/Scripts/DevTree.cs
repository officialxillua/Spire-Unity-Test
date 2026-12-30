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

        public static SkillD Skill(string move) { SkillD s; return move != null && all.TryGetValue(move, out s) ? s : null; }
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
        const string OneKey = "spire.dev.onetree."; static OneTree.Build build; public static OneTree.Build Tree { get { return build; } } static bool one, oneRead, mineDuel; static int level = 50;
        public static bool One { get { if (!oneRead) { oneRead = true; one = PlayerPrefs.GetInt(OneKey + "on2", 1) == 1; /* since 29 December the big tree is the skills page of the dev build */ level = Mathf.Clamp(PlayerPrefs.GetInt(OneKey + "level", 50), 1, 50); } return one; } }
        /// does the hero in the game carry something he only tries out
        public static bool Playing { get { return One && build != null || Mixing; } } static string[] Now { get { return One && build != null ? build.keys : Keys; } }
        public static void SwitchOne(bool on) { if (One == on) return; one = on; PlayerPrefs.SetInt(OneKey + "on2", on ? 1 : 0); PlayerPrefs.Save(); mine = null; if (build == null) LoadOne(); }
        // the button of the dev page, once pressed for a class, answers before the quest does
        static bool? OpenKept(string c) { int v = PlayerPrefs.GetInt(OneKey + "open." + c, -1); return v != 0; /* here all three ways are open until somebody presses "Quest" */ }
        // before the quest and after it there are two sets of points, so that nothing is lost by turning the button to and fro
        static string BuildKey { get { return OneKey + (build.opened ? "all." : "first.") + cls; } }
        // the quest answers as soon as it is switched on (classquests.json, or Spire > Class quests > Try them now). Until then it counts as not done, and the button on the page stands in for it
        static bool Quested(string c) { return ClassQuests.Of(0) != null && ClassQuests.ColumnsOpen(c); }
        static void LoadOne() { OneTree.Dev = OpenKept; if (OneTree.Done == null) OneTree.Done = Quested; if (plain == null || cls == "") return; if (!oneRead && One) mine = null; build = new OneTree.Build(cls, Skill) { level = level, opened = OneTree.Opened(cls) }; string s = PlayerPrefs.GetString(BuildKey, ""); if (s == "" && build.opened) s = PlayerPrefs.GetString(OneKey + "first." + cls, ""); build.Read(s); if (build.Spent == 0) Seed(); mine = null; }
        // nobody stands there with empty hands: the first ready build, or something of every way, the upper rows first, then upgrades
        static void Seed()
        {
            var B = build.tree.builds; if (B != null && B.Length > 0 && build.opened) { build.Read(B[0].picks + "|" + B[0].keys); if (build.Spent > 0) return; }
            int learned = 0; for (int round = 0; round < 6 && learned < 10; round++) foreach (var C in build.tree.columns) foreach (var n in C.skills) if (learned < 10 && n.row <= round && build.Rank(n.move) == 0 && build.Add(n.move)) { learned++; build.Add(n.move, 1); break; }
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
        public static string Nothing() { if (Fighting) return "Not in a fight"; build.Clear(); KeepOne(); return null; }
        public static string Ready(OneTree.ReadyD d) { if (Fighting) return "Not in a fight"; if (!build.opened && Array.Exists(d.picks.Split(' '), q => { int c; return build.Node(q.Split(':')[0], out c) != null && c > 0; })) Quest(true); build.Read(d.picks + "|" + d.keys); KeepOne(); return null; }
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
                var more = new List<SkillD>(mine.skills); foreach (var m in Boxes.Moves(h)) { if (more.Count >= h.own.Length || Array.IndexOf(K, m) >= 0) continue; var s = One ? build.Rank(m) > 0 ? build.Ranked(m, mineDuel) : null : Skill(m); if (s == null || more.FindIndex(plain.skills.Length, q => q.move == m) >= 0) continue; int o = Array.FindIndex(old, q => q.move == m); h.ready[more.Count] = o >= 0 && o < wait.Length ? wait[o] : 0; more.Add(s); } mine.skills = more.ToArray();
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
            if (E == null) return; if (One && build != null && build.opened != OneTree.Opened(cls)) LoadOne(); bool rest = leaving || Who.Between || Game.Now == Mode.Pick || Menus.Showing || Menus.FirstTree;
            // the second or third way is played (OtherWays.cs): it is left alone, unless somebody tries something out here now
            if (h.path > 0) { if (!Playing || rest) { OneTree.On = false; if (shown) { shown = false; Paint(false); } return; } h.Walk(0); Learn(h); }
            if (Playing && !rest) { OneTree.On = One; if (!held) { Note(); held = true; } E.open(true); Carry(h); Mend(); if (!shown) { shown = true; Paint(true); } return; }
            OneTree.On = false; if (shown) { shown = false; Paint(false); } if (held || Menus.OtherTree) { Give(h); Mend(); held = false; Free(); } else if (!leaving) Learn(h); E.open(Playing);
        }
        /// the hero goes over to the second or third way: what is tried out ends, and his own numbers are back before they are written down
        public static void Down(Hero h) { if (h != seen) return; if (held) { Give(h); Mend(); held = false; Free(); } OneTree.On = false; if (shown) { shown = false; Paint(false); } if (One) SwitchOne(false); if (Mixing) Normal(); }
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
        static bool BookPage { get { return Mine && !Showing && win == Win.Book && page == Pg.Skills && !petView && askHead == null && prize == null && !MapView.Open && Game.I != null && P != null && wayOf == P.c.id; } } static bool TreePage { get { return BookPage && DevTree.Has(P.c.id); } }
        /// the first tree is open: there the hero is what he is, and what is changed there counts
        public static bool FirstTree { get { return TreePage && wayTab == 0 && !DevTree.One; } } public static bool OtherTree { get { return TreePage && (wayTab > 0 || DevTree.One); } }
        static bool devClick; static string devSaid = ""; static float devSaidT;
        static Rect DevRight { get { return new Rect(R - 560, T, 560, B - T); } } static Rect DevFoot { get { return new Rect(L + 40, B - 94, R - L - 668, 70); } } static Rect DevStrip { get { return new Rect(L + 40, B - 232, R - L - 668, 58); } }
        static Rect DevPets { get { return new Rect(L + 40, B - 176, R - L - 668, 74); } }
        // is the chosen ability there to be used? If not, the page of OtherWays.cs stays as it is
        static bool DevMade { get { var W = Ways.Of(P.c.id, wayTab); return W != null && waySel >= 0 && waySel < W.skills.Length && DevTree.Skill(W.skills[waySel].move) != null; } }
        static bool In_(Rect r) { var m = MKeys.Mouse; var o = OnSheet(new Vector2(m.x / Mx.Scale, (Screen.height - m.y) / Mx.Scale)); float x = o.x, y = o.y; return x >= r.x && x <= r.xMax && y >= r.y && y <= r.yMax; }
        // a click on what is drawn here must not reach the page that lies under it. The ability keys on the page put the chosen one there
        public static void DevClaim()
        {
            devClick = devBack = false; if (!BookPage) return; if (Mx.Click && MKeys.Click && !Mx.Keys && (In_(OneBtn) || LookOf != null && In_(LookBtn) || PetPage && In_(PetBtn))) { Mx.Click = false; devClick = true; return; } if (DevTree.One) { OneClaim(); return; } if (!TreePage) return; if (Mx.Click && MKeys.Click && !Mx.Keys && (wayTab > 0 ? DevMade && In_(DevRight) || In_(DevFoot) || (P.c.id == WarlockWays.Cls || DevTree.Extras.Length > 0) && In_(DevPets) : In_(DevStrip))) { Mx.Click = false; devClick = true; }
            if (wayTab == 0) return; if (sel < 0) sel = 0; var W = Ways.Of(P.c.id, wayTab); if (W == null || waySel < 0 || waySel >= W.skills.Length || In.Chat) return; for (int i = 0; i < 10; i++) if (In.Down(Act.S1 + i)) DevTree.Put(i, W.skills[waySel].move);
        }
        static void DevSay(string s) { devSaid = s; devSaidT = Time.unscaledTime + 4; }
        static void DevMark(float x, float y, float w, float h, string s) { Mx.Card(x, y, w, h, new Color(.60f, .22f, .12f, 1)); Mx.CardRim(x, y, w, h, Mx.Gold); Mx.Text(x + 8, y - 1, w - 16, h, s, 17, Mx.Cream, TextAnchor.MiddleCenter, Mx.Bold); }
        // ten small places; says which one was pressed
        static int DevKeys(float x, float y, float s, float gap, string move, out int over) { int hit = -1; over = -1; for (int i = 0; i < 10; i++) { float X = x + i * (s + gap); string k = DevTree.On(i); if (Mx.Slot(X, y, s, -1, k == move)) hit = i; if (Mx.Over(X, y, s, s)) over = i; if (k != "") Mx.Pic(DevTree.Pic(k), X + 4, y + 4, s - 8, s - 8, Color.white, 6); Mx.KeyCap(X + s / 2 - 10, y + s - 6, In.SlotKey[i], 20); } return hit; }
        public static void DevDraw()
        {
            if (!BookPage || Cam.Watch != null || Game.NoHud || tabAge < .05f) return; Mx.Begin(); WinEnter(); Mx.TextSize = Set.Text; Mx.A = Mathf.Clamp01(age * 6) * Mathf.Clamp01(tabAge * 5); Mx.Click = devClick; devClick = false; try { OneSwitch(); LookSwitch(); PetSwitch(); if (DevTree.One) OnePage(); else if (!TreePage) { } else if (wayTab == 0) DevFirst(); else DevOther(); } finally { Mx.Leave(); Mx.Click = devBack = false; Mx.A = 1; CarryDraw(); GUI.color = Color.white; GUI.matrix = Matrix4x4.identity; }
        }
        // on the page of the first tree: a strip, so that its abilities can be mixed in
        static void DevFirst()
        {
            var S = P.c.skills; if (sel < 0 || sel >= S.Length) return; var m = S[sel].move; var r = DevStrip; Mx.Card(r.x, r.y, r.width, r.height, new Color(.09f, .17f, .26f, 1)); Mx.CardRim(r.x, r.y, r.width, r.height, Mx.Of(Mx.Gold, .6f)); DevMark(r.x + 8, r.y + 12, 56, 34, "Dev"); bool wide = r.width > 940; float s = 38, g = 8, all = 10 * s + 9 * g, ux = r.xMax - 122, x = ux - 16 - all;
            if (wide) { Mx.Text(r.x + 76, r.y + 4, x - r.x - 88, 26, "Try " + S[sel].name, 18, Mx.Cream, TextAnchor.MiddleLeft, Mx.Bold); Mx.Text(r.x + 76, r.y + 28, x - r.x - 88, 24, DevTree.Mixing ? "among those you try out" : "your saved hero stays as he is", 15, Mx.Soft, TextAnchor.MiddleLeft); }
            int o, hit = DevKeys(x, r.y + 3, s, g, m, out o); if (hit >= 0) DevTree.Put(hit, m); Mx.Text(ux, r.y + 2, 116, 22, "Upgrades", 15, Mx.Soft, TextAnchor.MiddleCenter); int b = DevTree.Bits(m); for (int i = 0; i < 3; i++) { float X = ux + 8 + i * 36; bool on = (b >> i & 1) == 1; if (Mx.Hit(X, r.y + 24, 28, 28)) DevTree.Turn(m, i); Mx.Img("pip", X, r.y + 24, 28, 28, on ? Mx.Gold : new Color(.10f, .19f, .29f)); Mx.Img("piprim", X, r.y + 24, 28, 28, on ? Mx.Cream : new Color(1, 1, 1, .35f)); }
        }
        // an ability that is called something else by now than in otherways.json: its new name under its picture
        static void DevNames(Ways.WayW W, float X, float ww)
        {
            var S = W.skills; int n = S.Length; var ord = new int[n]; for (int i = 0; i < n; i++) ord[i] = i; Array.Sort(ord, (p, q) => S[p].lv != S[q].lv ? S[p].lv - S[q].lv : p - q); int cols = (n + 1) / 2; float step = ww / cols, d = Mathf.Min(160, step * .74f), y1 = T + 262, y2 = y1 + Mathf.Clamp(B - T - 640, 196, 262);
            for (int i = 0; i < n; i++) { var s = S[ord[i]]; var k = DevTree.Skill(s.move); if (k == null || k.name == s.name) continue; float cx = X + step * (i / 2 + (i % 2 == 0 ? .30f : .70f)), cy = i % 2 == 0 ? y1 : y2, q = d * .5f; bool on = waySel == ord[i]; if (on) q *= 1.06f; Mx.Box(cx - 66, cy + q + 3, 132, 24, new Color(.075f, .16f, .245f, 1), 10); Mx.Text(cx - 64, cy + q + 2, 128, 26, k.name, 19, on ? Mx.Gold : Mx.Cream, TextAnchor.MiddleCenter, Mx.Bold); }
        }
        // an ability that is in no tree yet: its keys, upgrades and switch in one row
        static void DevExtra()
        {
            var X = DevTree.Extras; if (X.Length == 0) return; var S = X[0]; string m = S.move; var r = DevPets; Mx.Card(r.x, r.y, r.width, r.height, new Color(.09f, .17f, .26f, 1)); Mx.CardRim(r.x, r.y, r.width, r.height, Mx.Of(Mx.Gold, .6f)); Mx.Pic(DevTree.Pic(m), r.x + 10, r.y + 9, 56, 56, Color.white, 9); Grab(r.x + 10, r.y + 9, 56, 56, m); bool wide = r.width > 1000; float s = wide ? 38 : 31, g = 7, all = 10 * s + 9 * g, x = r.xMax - 224 - all;
            if (wide) { Mx.Text(r.x + 78, r.y + 8, x - r.x - 92, 28, S.name, 20, Mx.Cream, TextAnchor.MiddleLeft, Mx.Bold); int at = DevTree.KeyOf(m); Mx.Text(r.x + 78, r.y + 38, x - r.x - 92, 24, at >= 0 ? "on key " + In.SlotKey[at] : "new: put it on a key", 16, at >= 0 ? Mx.Mint : Mx.Soft, TextAnchor.MiddleLeft); }
            int o, hit = DevKeys(x, r.y + 10, s, g, m, out o); if (hit >= 0) DevTree.Put(hit, m); int b = DevTree.Bits(m); float ux = r.xMax - 212; for (int i = 0; i < 3; i++) { float px = ux + i * 36; bool on = (b >> i & 1) == 1, ov = Mx.Over(px, r.y + 10, 28, 28); if (Mx.Hit(px, r.y + 10, 28, 28)) DevTree.Turn(m, i); Mx.Img("pip", px, r.y + 10, 28, 28, on ? Mx.Gold : new Color(.10f, .19f, .29f)); Mx.Img("piprim", px, r.y + 10, 28, 28, on || ov ? Mx.Cream : new Color(1, 1, 1, .35f)); if (ov) { over = S.mods[i].n + ": " + S.mods[i].t; } }
            Mx.Text(ux - 4, r.y + 43, 112, 22, "Upgrades", 14, Mx.Soft, TextAnchor.MiddleCenter); if (over != null) { DevSay(over); over = null; } int inn = DevTree.InGame(m); if (inn >= 0 && Mx.Switch(r.xMax - 92, r.y + 6, inn > 0)) DevTree.Switch(m, inn == 0); if (inn >= 0) Mx.Text(r.xMax - 98, r.y + 45, 90, 22, inn > 0 ? "In the game" : "Not in yet", 13, inn > 0 ? Mx.Mint : Mx.Soft, TextAnchor.MiddleCenter);
        }
        static string over;
        // the three pets: call one, and its switch
        static void DevPets_()
        {
            var r = DevPets; Mx.Card(r.x, r.y, r.width, r.height, new Color(.09f, .17f, .26f, 1)); Mx.CardRim(r.x, r.y, r.width, r.height, Mx.Of(Mx.Gold, .6f)); int all = WarlockWays.Pets.Length; float w = (r.width - 28) / (all - 1); for (int k = 1; k < all; k++)
            {
                var K = WarlockWays.Pets[k]; float x = r.x + 14 + (k - 1) * w; bool here = WarlockWays.PetOut == k; int inn = DevTree.InGame(K.id); Mx.Text(x, r.y + 6, w - 92, 28, WarlockWays.KeyName(k) + "  " + K.name, 17, here ? Mx.Mint : Mx.Cream, TextAnchor.MiddleLeft, Mx.Bold); if (Mx.Btn(x, r.y + 37, Mathf.Min(76, w - 96), 30, here ? "Away" : "Call", here, true, 14)) WarlockWays.Call(here ? -1 : k); if (inn >= 0 && Mx.Switch(x + w - 88, r.y + 6, inn > 0)) DevTree.Switch(K.id, inn == 0); if (inn >= 0) Mx.Text(x + w - 92, r.y + 45, 86, 22, inn > 0 ? "In the game" : "Not in yet", 13, inn > 0 ? Mx.Mint : Mx.Soft, TextAnchor.MiddleCenter);
            }
        }
        static void DevOther()
        {
            var W = Ways.Of(P.c.id, wayTab); if (W == null || waySel < 0 || waySel >= W.skills.Length) return; var D = W.skills[waySel]; string m = D.move; var K = DevTree.Skill(m); bool whole = Array.Exists(W.skills, q => DevTree.Skill(q.move) != null); float ww = R - L - 668, X = L + 40;
            if (whole || DevTree.Extras.Length > 0) DevMark(X + ww - 268, T + 20, 270, 42, "Dev page, for trying out"); else return;
            // the foot of the tree
            var r = DevFoot; Mx.Card(r.x, r.y, r.width, r.height, new Color(.09f, .17f, .26f, 1)); Mx.CardRim(r.x, r.y, r.width, r.height, Mx.Of(Mx.Gold, .6f)); float bw = Mathf.Min(230, r.width * .27f); string st = Time.unscaledTime < devSaidT ? devSaid : !DevTree.Mixing ? "You play your own hero as he is" : DevTree.Whole > 0 ? "Trying out all of " + Ways.Of(P.c.id, DevTree.Whole).n : "Trying out your own mix of all three trees"; Mx.Text(r.x + 18, r.y, r.width - 2 * bw - 52, r.height, st, 19, Mx.Cream, TextAnchor.MiddleLeft, Mx.Bold);
            if (Mx.Btn(r.xMax - 2 * bw - 22, r.y + 12, bw, 46, whole ? "Use this whole tree" : "Tree still being made", whole, whole, 18)) { string left = DevTree.Use(wayTab); DevSay(left == "" ? "All ten are on your keys" : "On your keys, all but " + left + ": ten keys, eleven abilities"); } if (Mx.Btn(r.xMax - bw - 12, r.y + 12, bw, 46, "Back to normal", false, DevTree.Mixing, 18)) { DevTree.Normal(); DevSay("Your own hero again, as he was"); }
            if (P.c.id == WarlockWays.Cls) DevPets_(); else DevExtra(); DevNames(W, X, ww); if (K == null) return;
            // the page of the chosen one
            float px = R - 560, x = px + 36, w = 488, Y = T + 30; Mx.Nine("plate", px, T, 560, B - T, 56, 28, new Color(.955f, .90f, .79f)); Mx.Pic(Mx.T("paper"), px + 13, T + 1.5f, 534, B - T - 3, Color.white); Mx.Nine("frameink", px + 5, T + 5, 550, B - T - 10, 56, 28, new Color(.66f, .48f, .27f, .85f));
            Mx.Pic(DevTree.Pic(m), x, Y, 112, 112, Color.white, 14); Mx.CardRim(x - 2, Y - 2, 116, 116, Mx.InkGold); Mx.Head(x + 132, Y - 4, w - 132, K.name, 32, Mx.Ink); string res = P.c.res == "mana" ? "mana" : P.c.res == "drunk" ? "drink" : "energy"; Mx.Sign("bolt", x + 132, Y + 48, 24, Mx.InkGold); Mx.Text(x + 162, Y + 46, 200, 28, D.cost + " " + res, 18, Mx.Ink, TextAnchor.MiddleLeft, Mx.Bold); Mx.Sign("clock", x + 132, Y + 80, 24, Mx.InkGold); Mx.Text(x + 162, Y + 78, 320, 28, "Ready again after " + D.cd.ToString("0.#") + " s", 18, Mx.Ink, TextAnchor.MiddleLeft, Mx.Bold); Y += 124; float th = Mathf.Min(170, Mx.Tall(K.desc, 20, w)); Mx.Text(x, Y, w, th, K.desc, 20, Mx.Ink, TextAnchor.UpperLeft, null, true); Y += th + 10;
            Mx.Section(x, Y, w, "Put it on a key", true, 19); Y += 36; int o, hit = DevKeys(x, Y, 42, (w - 420) / 9f, m, out o); if (hit >= 0) DevTree.Put(hit, m); Y += 62; int at = DevTree.KeyOf(m); string there = o >= 0 ? DevTree.On(o) : ""; Mx.Text(x, Y, w, 24, o >= 0 ? In.SlotKey[o] + ": " + (there == "" ? "nothing on it" : DevTree.Skill(there).name) : at >= 0 ? "It is on key " + In.SlotKey[at] : "On no key yet. Click a place, or press the key", 16, at >= 0 && o < 0 ? Mx.InkGood : Mx.InkSoft, TextAnchor.MiddleLeft); Y += 28;
            Mx.Section(x, Y, w, "Upgrades: click to turn on or off", true, 19); Y += 36; float end = B - 28, low = end - 96, mh = Mathf.Clamp((low - 8 - Y) / 3 - 6, 44, 78); int b = DevTree.Bits(m); for (int i = 0; i < K.mods.Length && i < 3; i++) { bool on = (b >> i & 1) == 1, ov = Mx.Point(x, Y, w, mh); Mx.Card(x, Y, w, mh, on ? new Color(.93f, .74f, .38f, .60f) : new Color(.78f, .66f, .46f, ov ? .50f : .30f)); if (on) Mx.CardRim(x, Y, w, mh, Mx.InkGold); Mx.Text(x + 18, Y + 3, w - 76, 26, K.mods[i].n, 19, Mx.Ink, TextAnchor.MiddleLeft, Mx.Bold); Mx.Text(x + 18, Y + 28, w - 76, mh - 30, K.mods[i].t, 16, Mx.InkSoft, TextAnchor.UpperLeft, null, true); if (on) Mx.Img("check", x + w - 46, Y + mh / 2 - 15, 30, 30, Mx.InkGood); if (Mx.Hit(x, Y, w, mh)) DevTree.Turn(m, i); Y += mh + 6; }
            // for everybody
            int inn = DevTree.InGame(m); Mx.Line(x, low, w, Mx.Of(Mx.InkGold, .75f)); Mx.Text(x, low + 6, w - 92, 38, inn < 0 ? "It has no switch yet" : inn > 0 ? "In the game: on" : "In the game: off", 21, inn > 0 ? Mx.InkGood : Mx.Ink, TextAnchor.MiddleLeft, Mx.Bold); if (inn >= 0 && Mx.Switch(x + w - 80, low + 6, inn > 0)) DevTree.Switch(m, inn == 0); Mx.Text(x, low + 48, w, 46, "On: players get it with the next version, once trees can be chosen. Off: only for trying out here.", 16, Mx.InkSoft, TextAnchor.UpperLeft, null, true);
        }

        // ================ one big tree: three columns, ranks, rows, points. Drawn over the page that lies under it ================
        static string oneSel = "", oneOf = ""; static bool devBack; static int oneReady = -1;
        static Rect OneBtn { get { return new Rect(L, B + 10, 236, 42); } }
#if ENABLE_INPUT_SYSTEM
        static bool RightClick { get { var m = UnityEngine.InputSystem.Mouse.current; return m != null && m.rightButton.wasPressedThisFrame; } }
#else
        static bool RightClick { get { return Input.GetMouseButtonDown(1); } }
#endif
        // the look of the chosen ability, old or new (WarlockLook.cs)
        static Rect LookBtn { get { var r = OneBtn; return new Rect(r.xMax + 10, r.y, 236, r.height); } } static string LookOf { get { if (P.c.id != WarlockWays.Cls) return null; string m = null; if (DevTree.One) m = oneSel; else if (wayTab == 0) { var S = P.c.skills; if (sel >= 0 && sel < S.Length) m = S[sel].move; } else { var W = Ways.Of(P.c.id, wayTab); if (W != null && waySel >= 0 && waySel < W.skills.Length) m = W.skills[waySel].move; } return WarlockLook.Has(m) ? m : null; } }
        static void LookSwitch() { string m = LookOf; if (m == null) return; var r = LookBtn; bool on = WarlockLook.New(m); if (Mx.Btn(r.x, r.y, r.width, r.height, on ? "Dev: its new look" : "Dev: its old look", on, true, 16)) { WarlockLook.Turn(m); DevSay(OneName(m) + (on ? ": the old look again" : ": the new look")); } }
        // what the pets do, each something of its own or as before (WarlockPets3.cs)
        static Rect PetBtn { get { return new Rect(R - 236, B + 10, 236, 42); } } static bool PetPage { get { if (P.c.id != WarlockWays.Cls) return false; if (!DevTree.One) return wayTab == 1; int c; return DevTree.Tree != null && DevTree.Tree.Node(oneSel, out c) != null && c == 1; } }
        static void PetSwitch() { if (!PetPage) return; var r = PetBtn; bool on = WarlockWays.PetsOwn; if (Mx.Btn(r.x, r.y, r.width, r.height, on ? "Dev: each pet its own way" : "Dev: pets as before", on, true, 16)) { WarlockWays.PetsOwnTurn(); DevSay(on ? "Pets and their abilities as before" : "Every ability does something else for each pet"); } }
        static void OneSwitch() { var r = OneBtn; if (Mx.Btn(r.x, r.y, r.width, r.height, DevTree.One ? "Dev: the three old pages" : "Dev: the big tree", !DevTree.One, true, 16)) { DevTree.SwitchOne(!DevTree.One); DevSay(DevTree.One ? "Try what you like. Your saved hero stays as he is" : ""); } }
        // everything on the page is this page's
        static void OneClaim()
        {
            if (DevTree.Tree == null) return; var a = new Rect(L, T, R - L, B - T); if (In_(a)) { if (Mx.Click && MKeys.Click && !Mx.Keys) { Mx.Click = false; devClick = true; } if (RightClick) devBack = true; }
            if (oneOf != P.c.id) { oneOf = P.c.id; oneSel = ""; oneReady = -1; } if (oneSel == "" && DevTree.Tree.tree.columns.Length > 0) oneSel = DevTree.Tree.tree.columns[0].skills[0].move; if (sel < 0) sel = 0; if (In.Chat) return; for (int i = 0; i < 10; i++) if (In.Down(Act.S1 + i)) OneKey(i);
        }
        static void OneKey(int i) { if (DevTree.Tree.Rank(oneSel) > 0) { DevTree.Put(i, oneSel); Sfx.Play("tick"); } else DevSay("Learn it first, then put it on a key"); }
        static bool Back(float x, float y, float w, float h) { if (!devBack || !Mx.Over(x, y, w, h)) return false; devBack = false; return true; }
        static void OneMore(string m, int part) { string no = DevTree.More(m, part); if (no != null) DevSay(no); else Sfx.Play("level", .3f); }
        static void OneLess(string m, int part) { string no = DevTree.Less(m, part); if (no != null) DevSay(no); else Sfx.Play("tick"); }
        static string OneName(string m) { var s = DevTree.Skill(m); if (s != null) return s.name; for (int w = 1; w < 3; w++) { var W = Ways.Of(P.c.id, w); if (W != null) foreach (var q in W.skills) if (q.move == m) return q.name; } return m; }
        static void OnePage()
        {
            var b = DevTree.Tree; if (b == null || b.tree.columns.Length == 0 || oneSel == "") return; bool slim = R - L < 1600; float pw = slim ? 400 : 500, w = R - L - pw - 24, X = L + (slim ? 20 : 30), ww = w - (X - L) * 2; Mx.Box(L - 2, T - 2, R - L + 4, B - T + 4, new Color(.05f, .11f, .18f, 1), 26); Mx.Plate(L, T, w, B - T, 1);
            Mx.Head(X, T + 14, 270, "The " + P.c.name, slim ? 24 : 28, Mx.Cream); if (!slim) Mx.Text(X + 286, T + 20, ww - 286 - 330, 34, "Mix what you like from all three ways", 18, Mx.Soft, TextAnchor.MiddleLeft); int left = b.Left; Mx.Img("star", X + ww - 236, T + 16, 40, 40, left > 0 ? Mx.Gold : Mx.Faint); Mx.Num(X + ww - 194, T + 15, 46, 42, left.ToString(), 32, left > 0 ? Mx.Gold : Mx.Soft); Mx.Text(X + ww - 142, T + 15, 142, 42, "of " + b.All + " points left", 17, Mx.Soft, TextAnchor.MiddleLeft);
            float gap = 14, cw = (ww - 2 * gap) / 3; for (int c = 0; c < b.tree.columns.Length && c < 3; c++) OneColumn(b, c, X + c * (cw + gap), cw); OneKeys(b, X, ww, slim); OneSide(b, R - pw, pw); SkillClips.Draw(L + 14, R - 14);
        }
        static void OneColumn(OneTree.Build b, int c, float x, float cw)
        {
            const float rh = 99, ns = 62; var C = b.tree.columns[c]; var W = Ways.Of(P.c.id, C.way); float y0 = T + 127, iw = (cw - 46) / 3; bool shut = b.Shut(c); int made = 0; foreach (var n in C.skills) if (b.Made(n.move)) made++;
            Mx.Box(x, T + 66, cw, B - T - 216, new Color(.04f, .095f, .157f, .55f), 16); Mx.Card(x, T + 66, cw, 52, new Color(.07f, .16f, .243f, .95f)); Mx.CardRim(x, T + 66, cw, 52, Mx.Of(Mx.Gold, .6f)); Mx.Text(x + 16, T + 68, cw - 80, 28, C.way == 0 || W == null ? OnePlain.way : W.n, 20, Mx.Gold, TextAnchor.MiddleLeft, Mx.Bold);
            Mx.Text(x + 16, T + 93, cw - 80, 20, made == 0 ? "Not made yet" : made < C.skills.Length ? made + " of " + C.skills.Length + " are made" : C.way == 0 || W == null ? OnePlain.role : W.r, 14, made < C.skills.Length ? Mx.Rose : Mx.Soft, TextAnchor.MiddleLeft); Mx.Img("disc", x + cw - 54, T + 70, 44, 44); Mx.Num(x + cw - 54, T + 70, 44, 43, b.In(c).ToString(), 20, Mx.Cream);
            Func<OneTree.NodeD, Vector2> at = n => new Vector2(x + 42 + n.place * iw + iw / 2, y0 + n.row * rh + 4 + ns / 2);
            for (int r = 0; r < OneTree.Rules.rows.Length; r++)
            {
                if (!Array.Exists(C.skills, n => n.row == r)) continue; float y = y0 + r * rh; bool op = b.Open(c, r); int need = b.Needs(c, r); if (r > 0) Mx.Box(x + 10, y - 7, cw - 20, 1, Mx.Of(Mx.Gold, op ? .24f : .10f)); if (r == 0) { if (!shut) Mx.Text(x + 3, y + 14, 38, 20, "open", 12, Mx.Mint, TextAnchor.MiddleCenter); }
                else { Mx.Num(x + 5, y + 14, 34, 20, need.ToString(), 17, op ? Mx.Mint : Mx.Faint); Mx.Img(op ? "check" : "lock", x + 14, y + 37, 16, 16, op ? Mx.Mint : Mx.Faint); }
            }
            // arrows go straight down
            foreach (var n in C.skills)
            {
                if (string.IsNullOrEmpty(n.after)) continue; int q; var up = b.Node(n.after, out q); if (up == null) continue; var p = at(up); var d = at(n); bool lit = b.Rank(up.move) > 0, got = b.Rank(n.move) > 0; var k = got ? Mx.Of(Mx.Gold, .9f) : lit && !shut ? Mx.Of(Mx.Gold, .5f) : new Color(1, 1, 1, .18f); float y1 = p.y + ns / 2 + 25, y2 = d.y - ns / 2 - 6; Mx.Box(d.x - 1.5f, y1, 3, y2 - y1, k); Mx.Sign("down", d.x - 9, y2 - 11, 18, k);
            }
            foreach (var n in C.skills)
            {
                string m = n.move; int k = b.Rank(m), most = b.Most(m); bool made_ = most > 0, op = b.Why(m) == null || k > 0, on = oneSel == m; var c_ = at(n); float hw = Mathf.Min(iw, 110), q = ns / 2; bool over_ = Mx.Point(c_.x - hw / 2, c_.y - q - 2, hw, ns + 26); if (over_ && carry == "") SkillClips.Over(P.kin.id, m, OneName(m), c_, q, n.row < 3); q += 4 * Mx.Ease(c_.x, c_.y, on || over_); if (on) Mx.Img("nodeglow", c_.x - q * 1.42f, c_.y - q * 1.42f, q * 2.84f, q * 2.84f, Mx.Gold); Mx.Img("node", c_.x - q - 4, c_.y - q - 4, q * 2 + 8, q * 2 + 8, k > 0 ? Color.white : op ? new Color(.80f, .85f, .92f) : new Color(.47f, .53f, .63f)); float z = q + 6; Mx.Pic(DevTree.Pic(m), c_.x - z / 2, c_.y - z / 2, z, z, k > 0 ? Color.white : op ? new Color(.68f, .74f, .83f, .92f) : new Color(.40f, .45f, .54f, .7f), 8);
                float bw = made_ ? 36 : 48, bx = c_.x + ns / 2 - 15 - (bw - 36) / 2, by = c_.y + ns / 2 - 17; Mx.Box(bx - 1, by - 1, bw + 2, 22, new Color(.03f, .07f, .12f), 8); Mx.Box(bx, by, bw, 20, !made_ ? new Color(.30f, .16f, .18f) : k >= most ? new Color(.59f, .39f, .12f) : k > 0 ? new Color(.09f, .34f, .30f) : new Color(.12f, .19f, .27f), 7); Mx.Num(bx, by - 1, bw, 20, made_ ? k + "/" + most : "not yet", made_ ? 14 : 12, k > 0 || op ? Mx.Cream : Mx.Faint);
                if (k > 0) for (int i = 1; i < 4; i++) { int v = b.Rank(m, i), mx = b.Most(m, i); if (mx == 0) continue; float px = c_.x - q - 6, py = c_.y - 35 + i * 15; Mx.Img("pip", px - 7, py - 7, 14, 14, v >= mx ? Mx.Gold : v > 0 ? new Color(.35f, .67f, .59f) : new Color(.10f, .19f, .29f)); Mx.Img("piprim", px - 7, py - 7, 14, 14, v > 0 ? Mx.Cream : new Color(1, 1, 1, .35f)); }
                Mx.Text(c_.x - iw / 2, c_.y + ns / 2 + 5, iw, 20, OneName(m), 15, on ? Mx.Gold : k > 0 ? Mx.Cream : op ? Mx.Soft : Mx.Faint, TextAnchor.MiddleCenter, k > 0 ? Mx.Bold : null); if (Floating) Grab(c_.x - hw / 2, c_.y - ns / 2 - 2, hw, ns + 26, m, on ? () => OneMore(m, 0) : (Action)null); if (Mx.Hit(c_.x - hw / 2, c_.y - ns / 2 - 2, hw, ns + 26)) { if (on && !Floating) OneMore(m, 0); oneSel = m; } if (Back(c_.x - hw / 2, c_.y - ns / 2 - 2, hw, ns + 26)) { oneSel = m; OneLess(m, 0); }
            }
            if (shut) { float y = y0 + 2 * rh + 6; Mx.Box(x + 20, y, cw - 40, 82, new Color(.05f, .12f, .19f, .97f), 14); Mx.CardRim(x + 20, y, cw - 40, 82, Mx.Of(Mx.Gold, .7f)); Mx.Img("lock", x + 34, y + 27, 28, 28, Mx.Gold); Mx.Text(x + 74, y + 12, cw - 108, 28, "Still closed", 19, Mx.Gold, TextAnchor.MiddleLeft, Mx.Bold); Mx.Text(x + 74, y + 40, cw - 108, 26, "A quest at about level " + OneTree.OpensAt + " opens it", 15, Mx.Soft, TextAnchor.MiddleLeft); }
        }
        static void OneKeys(OneTree.Build b, float X, float ww, bool slim)
        {
            float ky = B - 140, bw = slim ? 252 : 296, s = Mathf.Min(68, (ww - bw - 20 - 9 * 10) / 10); bool say = Time.unscaledTime < devSaidT && devSaid != ""; Mx.Text(X, ky - 1, say ? ww : 200, 28, say ? devSaid : "Your ten keys", 18, say ? Mx.Cream : Mx.Gold, TextAnchor.MiddleLeft, Mx.Bold); if (!say) Mx.Line(X + 140, ky + 13, ww - 140, Mx.Of(Mx.Gold, .75f));
            for (int i = 0; i < 10; i++) { float x = X + i * (s + 10), y = ky + 36; string k = b.keys[i]; if (Mx.Slot(x, y, s, -1, k != "" && k == oneSel)) OneKey(i); if (k != "") Mx.Pic(DevTree.Pic(k), x + 7, y + 7, s - 14, s - 14, Color.white, 8); Mx.KeyCap(x - 5, y + s - 14, In.SlotKey[i], 22); }
            float u = (bw - 8) / 2, bx = X + ww - bw; var P_ = b.tree.builds; bool any = P_ != null && P_.Length > 0; string no = null;
            if (Mx.Btn(bx, ky + 34, u, 40, "All points back", false, b.Spent > 0, 15)) { no = DevTree.Nothing(); DevSay(no ?? "All points are back"); } if (Mx.Btn(bx + u + 8, ky + 34, u, 40, any && oneReady >= 0 ? P_[oneReady].name : "Ready builds", false, any, 15)) { int q = (oneReady + 1) % P_.Length; no = DevTree.Ready(P_[q]); if (no == null) oneReady = q; DevSay(no ?? P_[q].name + ", ready to play"); }
            if (Mx.Btn(bx, ky + 80, u, 40, b.opened ? "Quest: done" : "Quest: not done", b.opened, true, 15)) { if (DevTree.Fighting) DevSay("Not in a fight"); else { DevTree.Quest(!b.opened); DevSay(DevTree.Tree.opened ? "All three ways are open" : "Only the first way, as before the quest"); } }
            if (Mx.Btn(bx + u + 8, ky + 80, u, 40, "Level " + b.level, false, true, 15)) { if (DevTree.Fighting) DevSay("Not in a fight"); else { int l = b.level; DevTree.Level = l >= 50 ? 1 : l < 15 ? 15 : l < 30 ? 30 : 50; DevSay("Level " + DevTree.Level + " has " + DevTree.Tree.All + " points"); } }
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
            string m = oneSel; int c; var n = b.Node(m, out c); if (n == null) return; var S = DevTree.Skill(m); var W = Ways.Of(P.c.id, b.tree.columns[c].way); SkillD D = W != null && b.tree.columns[c].way > 0 ? Array.Find(W.skills, q => q.move == m) : null; int k = b.Rank(m); var now = S != null && k > 0 ? b.Ranked(m, false) : null; float cost = S != null ? S.cost : D != null ? D.cost : 0, cd = S != null ? S.cd : D != null ? D.cd : 0, d = 1, l = 1, reach = 1; if (now != null) foreach (var q in now.mods) { cost *= q.C; cd *= q.T; d *= q.D; l *= q.L; reach *= q.R; }
            Mx.Page(px, T, pw, B - T); bool slim = pw < 450; float x = px + (slim ? 26 : 34), w = pw - (x - px) * 2, Y = T + 26, i_ = slim ? 84 : 104; Mx.Pic(DevTree.Pic(m), x, Y, i_, i_, S != null ? Color.white : new Color(.7f, .7f, .7f), 14); Mx.CardRim(x - 2, Y - 2, i_ + 4, i_ + 4, Mx.InkGold); float tx = x + i_ + 16, tw = w - i_ - 16; Mx.Head(tx, Y - 4, tw, OneName(m), slim ? 24 : 28, Mx.Ink); Mx.Text(tx, Y + (slim ? 30 : 38), tw, 24, (c == 0 || W == null ? OnePlain.way : W.n) + (string.IsNullOrEmpty(n.after) ? "" : ", after " + OneName(n.after)), 16, Mx.InkSoft, TextAnchor.MiddleLeft);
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
