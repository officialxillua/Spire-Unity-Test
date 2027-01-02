// One big tree for every class: three columns to mix from, ranks, rows, arrows, prices and limits. By Abel. Only the rules are here, no picture: DevTree.cs gives the hero what he has learned, TreeSave.cs keeps it, MenusTree.cs draws the page.
// Which ability stands where, and every number of the rules, is in SpireData/trees.json. Words, prices in mana and the numbers of the upgrades stay where they are: classes.json, otherways.json, WarlockWays.cs.
// In the game for everybody since 1 January: DevTree.cs turns OneTree.On on as long as a hero with a tree stands there. While it is false (tests with a robot, the choice of a hero) every hook in Hero.cs gives back what it was given.
// How a rank works: a hero who plays the tree carries copies of his abilities (Ranked). Their three upgrades are as strong as their ranks, and a fourth, hidden one carries the rank of the ability itself.
// So Hero.CastOf needs no change, and a hero without the tree has nothing of this about him.
using System;
using System.Collections.Generic;
using UnityEngine;

namespace SpireTest
{
    public static class OneTree
    {
        // ---- trees.json ----
        [Serializable] public class RulesD { public int first = 3, opens = 15, ranks = 3; public int[] rows; public float hit = .1f, last = .15f, wait = .1f, half = .5f, slowMost = .5f, damageMost = 1.5f, harmLeast = .5f, waitLeast = .6f; public StatD[] stats = new StatD[0]; }
        /// a buff that only helps a stat: always on, needs no key. each: what one rank gives. In the tree it is a place called "+health.0": the stat, and the way it stands in
        [Serializable] public class StatD { public string k, n, mana, t, say, mana_say, pic, color; public float each; }
        public static StatD Stat(string move) { if (!IsStat(move)) return null; StatD o; if (!statOf.TryGetValue(move, out o)) statOf[move] = o = Look(move); return o; } /* asked in every picture (Worth): looked up once */ static readonly Dictionary<string, StatD> statOf = new Dictionary<string, StatD>();
        static StatD Look(string move) { int d = move.IndexOf('.'); string k = move.Substring(1, (d < 0 ? move.Length : d) - 1); return Rules.stats == null ? null : Array.Find(Rules.stats, s => s.k == k); }
        public static bool IsStat(string move) { return !string.IsNullOrEmpty(move) && move[0] == '+'; }
        static readonly Dictionary<string, SkillD> statSkills = new Dictionary<string, SkillD>();
        /// for the rules a stat buff is an ability without upgrades, price or hits
        public static SkillD StatSkill(string move) { SkillD s; if (statSkills.TryGetValue(move, out s)) return s; var d = Stat(move); return statSkills[move] = d == null ? null : new SkillD { name = d.n, move = move, desc = d.t, hits = new HitD[0], mods = new ModD[0] }; }
        /// after: the ability above that has to be learned first. rank: what its ranks give (hit, last or wait). idle: upgrades that do nothing in this version of the game yet, 0 to 2
        [Serializable] public class NodeD { public string move, after, rank = "hit"; public int row, place; public int[] idle; /* learned once, open from the first point on, needs no key: Double jump */ public bool once; }
        [Serializable] public class ColumnD { public int way; public NodeD[] skills; }
        [Serializable] public class ReadyD { public string name, keys, picks; }
        [Serializable] public class TreeD { public string cls; public ColumnD[] columns; public ReadyD[] builds; }
        [Serializable] class FileD { public RulesD rules; public TreeD[] trees; }
        static FileD file; static FileD File_ { get { if (file == null) { var t = Resources.Load<TextAsset>("SpireData/trees"); file = t ? JsonUtility.FromJson<FileD>(t.text) : null; if (file == null) file = new FileD(); if (file.rules == null) file.rules = new RulesD(); if (file.rules.rows == null) file.rules.rows = new[] { 0 }; if (file.trees == null) file.trees = new TreeD[0]; } return file; } }
        public static RulesD Rules { get { return File_.rules; } }
        public static TreeD Of(string cls) { return Array.Find(File_.trees, t => t.cls == cls); }
        public static void Forget() { file = null; On = false; Dev = null; Mine = null; ByQuest = false; statSkills.Clear(); statOf.Clear(); }

        // ---- the quest that opens the second and the third column ----
        /// ONE place for it: whether it is done is asked here and nowhere else. DevTree.Take hangs in ClassQuests.ColumnsOpen
        public static Func<string, bool> Done;
        /// is the quest in the game at all ("columns" in classquests.json)? While it is not, the level alone opens them: "opens" in trees.json
        public static bool ByQuest;
        /// a button of the developer menu may say yes or no before all others; null: it says nothing
        public static Func<string, bool?> Dev;
        public static bool ByRule(string cls, int level) { return ByQuest ? Done != null && Done(cls) : level >= OpensAt; }
        /// ever: they have been open for this hero before, and nobody is locked out again
        public static bool Opened(string cls, int level, bool ever) { bool? d = Dev != null ? Dev(cls) : null; return d ?? (ever || ByRule(cls, level)); }
        public static int OpensAt { get { return Rules.opens; } }

        /// points that come with this level of the weapon (DevTree.UseLevel): 52 at level 50
        public static int Points(int level) { return Rules.first + Mathf.Clamp(level, 1, 50) - 1; }

        // ---- what somebody has chosen ----
        public class Build
        {
            public readonly TreeD tree; public int level = 50; public bool opened, given; /* given: by the dev menu, everything at once: neither points nor rows count */ readonly Func<string, SkillD> skill;
            /// for each ability: its rank, then the ranks of its three upgrades
            public readonly Dictionary<string, int[]> picks = new Dictionary<string, int[]>(); public readonly string[] keys = new string[10];
            /// skill: the ability as the game has it, or null where it is not made yet
            public Build(string cls, Func<string, SkillD> skill) { tree = Of(cls) ?? new TreeD { cls = cls, columns = new ColumnD[0] }; this.skill = m => IsStat(m) ? StatSkill(m) : skill(m); for (int i = 0; i < 10; i++) keys[i] = ""; }
            /// what the stat buffs of this hero give together: .06 is 6%
            public float Gives(string stat) { float g = 0; foreach (var q in picks) if (IsStat(q.Key)) { var d = Stat(q.Key); if (d != null && d.k == stat) g += d.each * q.Value[0]; } return g; }

            public NodeD Node(string move, out int col) { for (col = 0; col < tree.columns.Length; col++) foreach (var n in tree.columns[col].skills) if (n.move == move) return n; col = -1; return null; }
            public bool Made(string move) { return skill(move) != null; }
            public int Rank(string move, int part = 0) { int[] p; return picks.TryGetValue(move, out p) ? p[part] : 0; }
            /// how many ranks there are to have. 0: not made yet, or an upgrade that does nothing in this version
            public int Most(string move, int part = 0)
            {
                int c; var n = Node(move, out c); var s = n != null ? skill(move) : null; if (s == null) return 0; /* an ability is learned once; what makes it better is its mastery (Mastery.cs). Only the stat buffs still have ranks */ if (part == 0) return n.once || !IsStat(move) ? 1 : Rules.ranks; if (part > 0) return 0; if (part > s.mods.Length || n.idle != null && Array.IndexOf(n.idle, part - 1) >= 0) return 0;
                var m = s.mods[part - 1]; if (Same(m, new ModD())) return 0; return Same(Grown(m, 1), Grown(m, 2)) ? 1 : 2;
            }
            static int Sum(int[] p) { return p[0] + p[1] + p[2] + p[3]; }
            public int In(int col, int below = 99) { int n = 0; int[] p; foreach (var q in tree.columns[col].skills) if (q.row < below && picks.TryGetValue(q.move, out p)) n += Sum(p); return n; }
            public int Spent { get { int n = 0; foreach (var p in picks.Values) n += Sum(p); return n; } }
            public int All { get { return Points(level); } } public int Left { get { return given ? Mathf.Max(1, All - Spent) : All - Spent; } }
            public bool Shut(int col) { return col > 0 && !opened && !given; }
            /// points a row asks for in the rows above it. Never more than can be had there while a column is still being made
            public int Needs(int col, int row) { int need = Mathf.CeilToInt(Rules.rows[Mathf.Clamp(row, 0, Rules.rows.Length - 1)] / 3.5f) /* an ability took up to nine points, now it takes one */, can = 0; foreach (var q in tree.columns[col].skills) if (q.row < row) for (int i = 0; i < 4; i++) can += Most(q.move, i); return Mathf.Min(need, can); }
            public bool Open(int col, int row) { return given || !Shut(col) && In(col, row) >= Needs(col, row); }

            /// null: it can be had. Otherwise the reason why not, in plain words
            public string Why(string move, int part = 0)
            {
                int c; var n = Node(move, out c); if (n == null) return "Not in this tree"; if (!Made(move)) return "Not made yet"; int most = Most(move, part); if (most == 0) return "Comes with its skill level"; if (Rank(move, part) >= most) return part == 0 ? "All ranks taken" : "Full"; if (Shut(c)) return ByQuest ? "Opened by a quest at about level " + OpensAt : "Opens at character level " + OpensAt;
                if (!n.once && !Open(c, n.row)) return "Needs " + Needs(c, n.row) + " points in the rows above"; if (!string.IsNullOrEmpty(n.after) && Made(n.after) && Rank(n.after) < 1) return "First learn " + skill(n.after).name; if (part > 0 && Rank(move) < 1) return "Learn the ability first"; return Left < 1 ? "No points left" : null;
            }
            public bool Add(string move, int part = 0)
            {
                if (Why(move, part) != null) return false; int[] p; if (!picks.TryGetValue(move, out p)) picks[move] = p = new int[4]; p[part]++; if (part == 0 && p[0] == 1 && !IsStat(move) && move != DoubleJump.Move && Array.IndexOf(keys, move) < 0) { int k = Array.IndexOf(keys, ""); if (k >= 0) keys[k] = move; } return true;
            }
            /// every ability there is, and every upgrade of it when asked for
            public int Fill(bool upgrades)
            {
                given = true; int n = 0; foreach (var c in tree.columns) foreach (var q in c.skills) { int most = Most(q.move); if (most < 1) continue; int[] p; if (!picks.TryGetValue(q.move, out p)) picks[q.move] = p = new int[4]; p[0] = Mathf.Max(p[0], upgrades ? most : 1); if (upgrades) for (int i = 1; i < 4; i++) p[i] = Most(q.move, i); if (IsStat(q.move)) continue; n++; if (q.move == DoubleJump.Move || Array.IndexOf(keys, q.move) >= 0) continue; int k = Array.IndexOf(keys, ""); if (k >= 0) keys[k] = q.move; } return n;
            }
            /// null: a rank can be given back. The last rank of an ability takes its upgrades with it
            public string WhyKeep(string move, int part = 0) { if (Rank(move, part) < 1) return "Nothing to take back"; var old = Copy(picks); Drop(move, part); string bad = Wrong(); picks.Clear(); foreach (var q in old) picks[q.Key] = q.Value; return bad; }
            public bool Take(string move, int part = 0) { if (WhyKeep(move, part) != null) return false; Drop(move, part); if (Rank(move) < 1) { int k = Array.IndexOf(keys, move); if (k >= 0) keys[k] = ""; } return true; }
            void Drop(string move, int part) { var p = picks[move]; p[part]--; if (p[0] < 1) picks.Remove(move); }
            static Dictionary<string, int[]> Copy(Dictionary<string, int[]> a) { var b = new Dictionary<string, int[]>(); foreach (var q in a) b[q.Key] = (int[])q.Value.Clone(); return b; }
            public void Clear() { picks.Clear(); for (int i = 0; i < 10; i++) keys[i] = ""; }
            /// the first rule that is broken, or null
            public string Wrong()
            {
                if (!given && Spent > All) return "More points than there are"; foreach (var q in picks)
                {
                    int c; var n = Node(q.Key, out c); if (n == null || !Made(q.Key)) return "Not made yet"; for (int i = 0; i < 4; i++) if (q.Value[i] < 0 || q.Value[i] > Most(q.Key, i)) return "Too many ranks"; if (q.Value[0] < 1) return "An upgrade without its ability";
                    if (n.once ? Shut(c) : !Open(c, n.row)) return Shut(c) ? "That column is not opened yet" : skill(q.Key).name + " needs the points above it"; if (!string.IsNullOrEmpty(n.after) && Made(n.after) && Rank(n.after) < 1) return skill(q.Key).name + " needs " + skill(n.after).name;
                }
                return null;
            }
            /// after the rules, the level or the abilities have changed: what no longer fits is given back, from the bottom up
            public bool Trim()
            {
                bool cut = false; for (int guard = 0; guard < 400 && Wrong() != null; guard++)
                {
                    cut = true; string worst = null; int deep = -1; foreach (var q in picks) { int c; var n = Node(q.Key, out c); int d = n == null || !Made(q.Key) || Shut(c) || q.Value[0] < 1 ? 99 : n.row; if (d > deep) { deep = d; worst = q.Key; } } if (worst == null) break; if (deep == 99) { picks.Remove(worst); continue; }
                    bool over = false; foreach (var q in picks) for (int i = 0; i < 4; i++) { int m = Most(q.Key, i); if (q.Value[i] > m) { q.Value[i] = m; over = true; } } if (over) continue; var p = picks[worst]; int j = 3; while (j > 0 && p[j] == 0) j--; Drop(worst, j);
                }
                for (int i = 0; i < 10; i++) if (keys[i] != "" && Rank(keys[i]) < 1) keys[i] = ""; return cut;
            }
            public void Put(int key, string move) { if (Rank(move) < 1 || IsStat(move) || move == DoubleJump.Move) return; int was = Array.IndexOf(keys, move); if (was >= 0) keys[was] = keys[key]; keys[key] = move; }

            // one line of text, for the save (TreeSave.cs): "xk0:3202 xT5:1000|xk0,xT5,,"
            public string Say() { var a = new List<string>(); foreach (var q in picks) a.Add(q.Key + ":" + q.Value[0] + q.Value[1] + q.Value[2] + q.Value[3]); return string.Join(" ", a.ToArray()) + "|" + string.Join(",", keys); }
            public void Read(string s)
            {
                Clear(); var h = (s ?? "").Split('|'); foreach (var q in h[0].Split(' ')) { var p = q.Split(':'); if (p.Length != 2 || p[1].Length != 4) continue; var v = new int[4]; bool ok = true; for (int i = 0; i < 4; i++) { v[i] = p[1][i] - '0'; if (v[i] < 0 || v[i] > 9) ok = false; } if (ok) picks[p[0]] = v; }
                if (h.Length > 1) { var k = h[1].Split(','); for (int i = 0; i < 10 && i < k.Length; i++) if (Array.IndexOf(keys, k[i]) < 0) keys[i] = k[i]; } Trim();
            }
            /// the ability as this hero has it. duel: only first ranks count
            public SkillD Ranked(string move, bool duel) { int c; var n = Node(move, out c); int[] p; return n == null || skill(move) == null || !picks.TryGetValue(move, out p) ? null : Make(skill(move), n, p, duel, duel ? 1 : 1 - Gives("wait"), duel ? 1 : 1 + Gives("last")); }
        }

        // ---- ranks into numbers ----
        static bool Same(ModD a, ModD b) { return Near(a.R, b.R) && Near(a.D, b.D) && Near(a.T, b.T) && Near(a.C, b.C) && Near(a.L, b.L) && Near(a.k, b.k) && Near(a.num, b.num) && Near(a.x, b.x) && Near(a.g, b.g) && Near(a.b, b.b) && Near(a.s, b.s) && Near(a.H, b.H) && Near(a.i, b.i) && Near(a.v, b.v) && Near(a.h, b.h) && Near(a.l, b.l) && Near(a.u, b.u) && Near(a.w, b.w); }
        static bool Near(float a, float b) { return Mathf.Abs(a - b) < .001f; }
        static float More(float v, float f) { return 1 + (v - 1) * f; }
        /// an upgrade at a rank: 0 nothing, 1 as it is today, 2 half as much again. One more of something, or something that is simply there, does not grow
        public static ModD Grown(ModD m, int rank)
        {
            if (rank < 1) return new ModD { n = m.n, t = m.t }; float f = rank > 1 ? 1 + Rules.half : 1; var r = Rules;
            return new ModD { n = m.n, t = m.t, R = More(m.R, f), D = More(m.D, f), T = Least(m.T, f, r.waitLeast), C = Least(m.C, f, r.waitLeast), L = More(m.L, f), k = More(m.k, f), num = m.num, x = m.x, g = m.g * f, b = m.b * f, s = rank > 1 ? Mathf.Max(m.s, Mathf.Min(m.s * f, r.slowMost)) : m.s, H = m.H * f, i = m.i * f, v = m.v * f, h = m.h * f, l = m.l * f, u = m.u * f, w = m.w * f };
        }
        static float Least(float v, float f, float least) { return Mathf.Max(Mathf.Min(v, least), More(v, f)); }
        /// the ability with four parts: its upgrades as strong as their ranks, and the rank of the ability itself
        public static SkillD Make(SkillD s, NodeD n, int[] p, bool duel, float wait = 1, float last = 1)
        {
            var r = Rules; int up = duel ? 0 : Mathf.Clamp(p[0], 1, r.ranks) - 1; var a = new ModD[4]; for (int i = 0; i < 3; i++) a[i] = i < s.mods.Length ? Grown(s.mods[i], 1) : new ModD(); var own = a[3] = new ModD { n = "Rank", t = "" };
            if (n.rank == "last") own.L = 1 + r.last * up; else if (n.rank == "wait") own.T = 1 - r.wait * up; else own.D = 1 + r.hit * up; own.T *= wait; own.L *= last;
            // the limits of one ability: together with its upgrades it is ready at most 40% sooner, and slows by no more than half. What it gives back of its damage is not made stronger twice
            float T = 1, sl = 0, H = 0; for (int i = 0; i < 4; i++) { T *= a[i].T; sl += a[i].s; H += a[i].H; } if (T < r.waitLeast) own.T *= r.waitLeast / T; if (sl > r.slowMost) own.s = r.slowMost - sl; if (own.D > 1) own.H = H * (1 / own.D - 1);
            return new SkillD { name = s.name, move = s.move, desc = s.desc, cost = s.cost, cd = s.cd, lv = s.lv, pic = s.pic, hits = s.hits, mods = a };
        }
        /// everything taken, when each has one bit
        public const int Whole = 15;

        // ---- the hooks: four short calls in Hero.cs ----
        /// is the hero playing the tree now? DevTree.cs says so
        public static bool On;
        /// does this hero walk that way: on the big tree every way of which he has learned something, otherwise the one he has taken. Asked by WaySkills for what a way gathers (Weights, Gusts, Verses ...)
        public static bool Walks(Hero h, int way) { return On && h == Fight.P ? h.path == way || Has[way] : h.path == way; }
        /// set by whoever hands the tree to the hero (DevTree.cs)
        public static readonly bool[] Has = new bool[3];
        /// the hero's tree, for its stat buffs. Set by whoever hands the tree to the hero (DevTree.cs)
        public static Build Mine;
        /// Bag.Bonus asks here: a factor, 1 when there is nothing. They do not count in duels, as gear does not
        public static float Worth(string stat) { if (!On || Mine == null || Duel.On) return 1; switch (stat) { case "damage": case "health": case "energy": case "stamina": case "speed": return 1 + Mine.Gives(stat); case "taken": return 1 - Mine.Gives(stat); } return 1; }
        /// Heal and HealQuiet: an ability of a higher rank heals more
        public static float Mends() { var x = On ? Fight.cx : null; return x == null || x.s == null || x.s.mods.Length < 4 ? 1 : x.s.mods[3].D * (Mine == null || Duel.On ? 1 : 1 + Mine.Gives("heal")); }
        /// Strike: everything on the hero and on his enemy that makes his blows harder, together at most half as much again
        public static float Fair(Hero h, Foe f) { if (!On) return 1; float m = 1; foreach (var b in h.buffs) m *= b.D; if (h.awake > Fight.T) m *= 1.4f; if (f != null && f.markUntil > Fight.T) m *= f.markD; return m > Rules.damageMost ? Rules.damageMost / m : 1; }
        /// TakeHit: everything that takes from a blow, together at most half of it
        public static float Guard(Hero h) { if (!On) return 1; float m = h.ward > Fight.T ? .5f : 1; foreach (var b in h.buffs) m *= b.G; if (h.bark > 0) m *= 1 - .05f * h.bark; return m > 0 && m < Rules.harmLeast ? Rules.harmLeast / m : 1; }
    }
}
