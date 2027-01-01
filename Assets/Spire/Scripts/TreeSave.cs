// How the big tree (OneTree.cs) is kept with a hero, how it is made once from the old skills, and how it gets through the online save. By Abel. Nothing here needs a picture or the figure of a hero.
// Three keys under every class, beside "own", "slots" and "ways": "tree" (what is learned and what lies on the keys), "builds" (what he has saved by name), "tree.before" (the old numbers as they were on the day they were carried over).
// "own", "slots" and "ways" themselves are never changed again once there is a tree: an older version of the game still reads a hero in them.
using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

namespace SpireTest
{
    public static class TreeSave
    {
        public const string Tree = "tree", Before = "tree.before", Builds = "builds";
        public static string K(string cls, string k) { return Who.P + "spire.unity." + cls + "." + k; }

        // ---- one line: 2~level~experience~open~weapon level~its experience~name, a new line, and what Build.Say says. Lines that begin with 1 are from the first day and have no weapon level ----
        /// open: his second and third column have been open once. They stay so, whatever becomes of the quest or of the level that opens them
        /// use: the level of the weapon, which the points come from; 0: not known yet
        public struct Rec { public bool any, open; public int level, xp, use, done; public string name, say; }
        public static string Write(Rec r) { var c = CultureInfo.InvariantCulture; return "2~" + r.level.ToString(c) + "~" + r.xp.ToString(c) + "~" + (r.open ? "1" : "0") + "~" + r.use.ToString(c) + "~" + r.done.ToString(c) + "~" + Plain(r.name) + "\n" + r.say; }
        public static Rec Read(string s)
        {
            var r = new Rec { name = "", say = "" }; if (string.IsNullOrEmpty(s)) return r; int n = s.IndexOf('\n'); if (n < 0) return r; bool two = s.StartsWith("2~", StringComparison.Ordinal); var h = s.Substring(0, n).Split(new[] { '~' }, two ? 7 : 5); if (h.Length != (two ? 7 : 5) || two && (!int.TryParse(h[4], out r.use) || !int.TryParse(h[5], out r.done)) || !int.TryParse(h[1], out r.level) || !int.TryParse(h[2], out r.xp)) return r; r.open = h[3] == "1"; r.name = h[h.Length - 1]; r.use = Mathf.Clamp(r.use, 0, ZoneRules.TreeTop); r.done = Mathf.Max(0, r.done); r.say = s.Substring(n + 1); r.any = r.say.IndexOf('|') >= 0; return r;
        }
        static string Plain(string s) { return (s ?? "").Replace('\n', ' ').Replace('~', ' '); }
        /// an older version can delete a hero and make another of the same class, and leaves the tree lying there. A hero never loses levels: whoever has less than is written here, and another name, is somebody else
        public static bool Other(Rec r, int level, int xp, string name) { return (level < r.level || level == r.level && xp < r.xp) && Plain(name) != r.name; }

        /// where there is no weapon level yet it begins with what the hero has reached with this class: nobody loses a point
        public static void Begin(ref Rec r, int level, int xp) { if (r.use > 0) return; r.use = Mathf.Clamp(level, 1, ZoneRules.TreeTop); r.done = level < ZoneRules.TreeTop ? Mathf.Max(0, xp) : 0; }
        /// so much experience from a fight. True: one level up, or several
        public static bool Fought(ref int use, ref int done, int n) { if (n <= 0 || use >= ZoneRules.TreeTop) return false; int was = use; done += n; while (use < ZoneRules.TreeTop && done >= DB.XpFor(use)) { done -= DB.XpFor(use); use++; } if (use >= ZoneRules.TreeTop) done = 0; return use > was; }

        // ---- made once from the old skills ----
        /// want: every ability he had, in whichever order. What stands above them is learned with them where the rules ask for it, always the cheapest. Gives back how many he had that there were no points for
        public static int Carry(OneTree.Build b, ICollection<string> want)
        {
            var all = new HashSet<string>(); foreach (var m in want) { string q = m; for (int guard = 0; guard < 9 && !string.IsNullOrEmpty(q) && b.Made(q) && all.Add(q); guard++) { int c; var n = b.Node(q, out c); if (n == null) { all.Remove(q); break; } q = n.after; } }
            // first the column where he has most, so that it is the last to go short
            var cols = new List<int>(); for (int c = 0; c < b.tree.columns.Length; c++) cols.Add(c); var many = cols.ConvertAll(c => Array.FindAll(b.tree.columns[c].skills, n => all.Contains(n.move)).Length); cols.Sort((p, q) => many[p] != many[q] ? many[q] - many[p] : p - q);
            int deepest = 0; foreach (var C in b.tree.columns) foreach (var n in C.skills) deepest = Mathf.Max(deepest, n.row);
            for (int r = 0; r <= deepest; r++) foreach (int c in cols)
            {
                if (b.Shut(c)) continue; foreach (var n in b.tree.columns[c].skills)
                {
                    if (n.row != r || !all.Contains(n.move) || b.Rank(n.move) > 0) continue; int short_ = n.once ? 0 : b.Needs(c, r) - b.In(c, r); if (short_ + 1 > b.Left) continue;
                    for (int k = 0; k < short_; k++) if (!Any(b, c, r, all)) break; b.Add(n.move);
                }
            }
            int lost = 0; foreach (var m in want) if (b.Made(m) && b.Rank(m) < 1) lost++; return lost;
        }
        // one more point above this row: the highest that can be had, and none he is going to learn anyway
        static bool Any(OneTree.Build b, int c, int below, HashSet<string> all) { for (int r = 0; r < below; r++) foreach (var n in b.tree.columns[c].skills) if (n.row == r && !all.Contains(n.move) && b.Why(n.move) == null) return b.Add(n.move); return false; }

        /// the abilities in the old numbers of one way, in their order; keys: what lay on the ten keys, as names
        public static List<string> Had(SkillD[] S, int[] own, int[] slots, string[] keys)
        {
            var l = new List<string>(); if (S == null || own == null) return l; for (int i = 0; i < S.Length && i < own.Length && i < 11; i++) if (own[i] >= 0) l.Add(S[i].move); if (keys != null && slots != null) for (int i = 0; i < 10 && i < slots.Length; i++) { int v = slots[i]; keys[i] = v >= 0 && v < S.Length && v < own.Length && own[v] >= 0 ? S[v].move : ""; } return l;
        }
        /// the old numbers of a class that is not played just now, out of the save: for looking at it (TreePeek.cs)
        public static List<string> Had(string cls, ClassD plain)
        {
            var l = Had(plain.skills, Nums(PlayerPrefs.GetString(K(cls, "own"), "")), null, null); var q = PlayerPrefs.GetString(K(cls, "ways"), "").Split('|'); if (q.Length == 5) for (int w = 1; w < 3; w++) if (q[w * 2 - 1] != "" && Ways.Ready(cls, w)) l.AddRange(Had(Ways.Class(plain, w).skills, Nums(q[w * 2 - 1]), null, null)); return l;
        }
        static int[] Nums(string s) { return s == "" ? new[] { 0, 0, 0 } : Array.ConvertAll(s.Split(','), x => { int v; return int.TryParse(x, out v) ? v : -1; }); }
        /// his keys as they were. What he has beside them goes on keys that are free
        public static void Lay(OneTree.Build b, string[] keys)
        {
            for (int i = 0; i < 10; i++) b.keys[i] = ""; for (int i = 0; i < 10; i++) if (!string.IsNullOrEmpty(keys[i]) && b.Rank(keys[i]) > 0 && Array.IndexOf(b.keys, keys[i]) < 0) b.Put(i, keys[i]);
            foreach (var C in b.tree.columns) foreach (var n in C.skills) { if (b.Rank(n.move) < 1 || Array.IndexOf(b.keys, n.move) >= 0) continue; int k = Array.IndexOf(b.keys, ""); if (k >= 0) b.Put(k, n.move); }
        }

        // ---- another save comes in (the account): a version that knows nothing of the tree sends none, and nobody loses his. Who was deleted there stays deleted; where a tree comes, that one counts ----
        public static string[] Hold() { var a = new string[WieldCore.Ids.Length * 2]; for (int i = 0; i < a.Length; i++) { string k = K(WieldCore.Ids[i / 2], i % 2 == 0 ? Tree : Builds); a[i] = PlayerPrefs.HasKey(k) ? PlayerPrefs.GetString(k) : null; } return a; }
        public static void Back(string[] was) { for (int i = 0; i < was.Length; i++) { string c = WieldCore.Ids[i / 2], k = K(c, i % 2 == 0 ? Tree : Builds); if (was[i] == null || !PlayerPrefs.HasKey(K(c, "level"))) continue; if (!PlayerPrefs.HasKey(k)) PlayerPrefs.SetString(k, was[i]); else if (i % 2 == 0) Longer(k, Read(was[i]), Read(PlayerPrefs.GetString(k))); } }
        // the tree that comes counts, but of two weapon levels of the same hero the higher one stays
        static void Longer(string k, Rec old, Rec now) { if (!old.any || !now.any || old.use < 1 || now.use < 1 || old.name != now.name || now.level < old.level || now.level == old.level && now.xp < old.xp) return; if (old.use < now.use || old.use == now.use && old.done <= now.done) return; now.use = old.use; now.done = old.done; PlayerPrefs.SetString(k, Write(now)); }
    }
}
