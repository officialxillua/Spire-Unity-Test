// Where the story goes on. When a chapter or a tale is over, a line says whom to speak to next, and the list on the right shows that as a step of its own, with the star on the compass and the map, until something else is followed. By Sadie.
// Nothing is kept and nothing is written by hand: it is read from the order of the chapters and from what this hero has done, each time anew. So it is right too for whoever does things in another order, and new chapters are found by themselves.
// First the chapter of the story that waits to be taken; while a chapter runs there is no next one. After the last chapter come the tales: one that goes on from the tale just ended, else the first that is open, else the one that opens at the lowest level.
using System;
using UnityEngine;

namespace SpireTest
{
    public static class QuestNext
    {
        /// what comes next. level 0: it can be taken now; above: only from that level on
        public class Step { public string id, name, giver; public int level, best; }
        public const string Id = "next"; static bool lead; static string last = ""; static float at; static Quest shown; static string key = ""; static int runs; static bool placed;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void Reset() { lead = false; last = key = ""; at = 0; shown = null; runs = 0; near = null; nearOf = ""; }

        // ---- which one ----
        /// null: a chapter runs, or there is nothing left
        public static Step Find()
        {
            var q = Quests.Me; if (q.s < Quests.Chapters) { if (q.story.on != 0) return null; var g = Quests.Get("s"); return g == null || string.IsNullOrEmpty(g.giver) ? null : new Step { id = "s", name = g.name, giver = g.giver, best = g.d.lv }; }
            Step open = null, later = null; for (int i = 0; i < q.tales.Length; i++)
            {
                var d = Quests.Tale(i); if (q.tales[i].on != 0 || !string.IsNullOrEmpty(d.hid) || string.IsNullOrEmpty(d.g) || d.nw > 0 && !Quests.New) continue; bool after = true, goesOn = false; if (d.after != null) foreach (var k in d.after) { if (!Quests.Done(k)) after = false; if (k == last && last != "") goesOn = true; } if (!after) continue;
                if (Quests.Open(i)) { if (open == null || goesOn) open = new Step { id = "t" + i, name = d.n, giver = d.g, best = d.lv }; if (goesOn) break; continue; } int n = Level(i, d, q); if (n > Wield.Level && (later == null || n < later.level)) later = new Step { id = "t" + i, name = d.n, giver = d.g, level = n };
            }
            return open ?? later;
        }
        // from which level on a tale is open: the same sums as in Quests.Open
        static int Level(int i, QuestD d, QuestS q) { int done = 0; for (int k = 0; k < i; k++) if (q.tales[k].on == 3) done++; int n = d.lv > 0 ? d.lv : 1 + i; return i > 1 && done >= Mathf.Min(i - 1, 3) && d.lv > 0 ? Mathf.Min(n, d.lv - 2) : n; }

        // ---- what is said when one is over ----
        /// a chapter or a tale has just ended. followed: it was the one on the screen. Called by Quests.Close
        public static void Ended(string id, string name, bool followed)
        {
            if (id[0] != 's' && id[0] != 't') return; last = name ?? ""; at = 0; shown = null; var n = Find(); lead = followed && n != null; foreach (var s in Lines(id == "s", n)) Menus.Say(s);
        }
        public static string[] Lines(bool story, Step n)
        {
            var q = Quests.Me; bool over = q.s >= Quests.Chapters; if (!over && n == null) { var g = story ? null : Quests.Get("s"); return g == null ? new string[0] : new[] { "Your story goes on: " + g.name }; }
            if (over && story) return n == null ? new[] { End } : new[] { End, "Until then, " + Lower(Word(n)) }; if (n != null) return new[] { Word(n) }; return Quests.Running.Count > 0 ? new string[0] : new[] { End };
        }
        public const string End = "The story goes on with the next floor"; static string Lower(string s) { return s.Substring(0, 1).ToLower() + s.Substring(1); }
        static string Word(Step n) { return n.level > 0 ? "Next at level " + n.level + ": " + n.name + ", from " + n.giver : "Next: speak to " + n.giver + Near(n.giver); }
        /// for the journal, while nothing runs
        public static string Journal { get { var n = Find(); return n == null ? "Look under People with work: somebody always needs a hand." : Word(n) + "."; } }
        // beside which counter of the city somebody stands, or by which place outside
        static string nearOf = "", near; static string Near(string giver)
        {
            if (near != null && nearOf == giver) return near; nearOf = giver; near = ""; var g = Array.Find(MD.F.givers, k => k.n == giver); if (g == null) return near; float b = 15; foreach (var s in MD.F.shops) { if (s.town != 0) continue; float d = Mathf.Sqrt((s.x - g.x) * (s.x - g.x) + (s.z - g.z) * (s.z - g.z)); if (d < b) { b = d; near = ", near " + s.n; } }
            if (near == "" && Isle.I != null && Isle.I.plan != null && Mathf.Abs(g.x) + Mathf.Abs(g.z) > 150) { b = 120; foreach (var p in Isle.I.plan.places) { if (string.IsNullOrEmpty(p.name)) continue; float d = Mathf.Sqrt((p.x - g.x) * (p.x - g.x) + (p.z - g.z) * (p.z - g.z)); if (d < b) { b = d; near = ", near " + p.name; } } } return near;
        }

        // ---- in the list on the right, and for the star ----
        /// another quest was taken or chosen: that one counts
        public static void Else() { lead = false; at = 0; }
        /// the step that leads to the next one, or null while a quest is followed. running: how many quests run
        public static Quest Shown(int running)
        {
            runs = running; if (running > 0 && !lead && !Quests.Waits || Quests.Me.off == 1 && Quests.Me.s < Quests.Chapters && !lead) return null; if (shown != null && Time.unscaledTime < at && at - Time.unscaledTime < 2) return shown; at = Time.unscaledTime + .5f; var n = Find(); if (n == null) { lead = false; shown = null; return null; } string k = n.id + "/" + n.name + "/" + n.level; /* indoors and in the Spire the ground is another one: the place is looked up outside */ bool open = Game.Now == Mode.City && !Inside.On && !Inn.In && !Cave.On; if (shown != null && k == key && (placed || !open)) return shown; key = k; placed = open;
            var g = new GoalD { e = n.level > 0 ? "level" : "talk", l = n.level > 0 ? "Next at level " + n.level + ": " + n.giver : "Next: speak to " + n.giver, w = new[] { n.giver }, nd = new string[0], at = n.giver, n = 1 }; var v = Array.Find(MD.F.givers, p => p.n == n.giver); if (v != null && n.level == 0) { g.x = v.x; g.z = v.z; if (Place != null && open) { var p = Place(v); g.x = p.x; g.z = p.z; } }
            Best = n.best; Level_ = n.level; return shown = new Quest { id = Id, name = n.name, giver = n.giver, on = 1, parts = 1, goals = new[] { g }, have = new int[1], gifts = new string[0], head = "Story" };
        }
        public static int Best, Level_; /// where a giver really stands (QuestHints.cs)
        public static Func<GiverD, Vector3> Place;
        public static Quest Star { get { return Shown(Quests.Running.Count); } }
        /// the list leaves out the line for other quests when there are none: so much it reckons too little then
        public static float Gap(Quest q) { return q != null && q.id == Id && runs == 0 && Game.I.hero.peace ? 35 : 0; }
    }
}
