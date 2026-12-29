// The quests: the story, long tales with choices, three jobs a day, and achievements that count by themselves. The rules are those of the browser game.
// The rest of the game only calls Do(what, which, how many), and Tick(dt, where the hero stands).
// What can happen: kill gather craft craft5 shop visit hold bring talk wave parry dodge eat sell win ride fish emote place swim sneak ...
using System;
using System.Collections.Generic;
using UnityEngine;

namespace SpireTest
{
    [Serializable] public class RunS { public int on, part, choice; public int[] a = new int[0]; }   // on: 0 not taken, 1 running, 2 to be decided, 3 done
    [Serializable] public class QuestS { public int s, day; public RunS story = new RunS(); public RunS[] tales = new RunS[0], jobs = new RunS[0], own = new RunS[0], lv = new RunS[0]; public List<string> mem = new List<string>(); public int[] n = new int[0], step = new int[0]; public string k = ""; public string[] seen = new string[0]; }
    // one quest as the screen sees it
    public class Quest { public string id, name, text, head, giver, brings; public GoalD[] goals; public int[] have; public int xp, marks, on, part, parts, time, noHurt; public string[] gifts; public ChoiceD[] choices; public int Done { get { int d = 0; for (int i = 0; i < goals.Length; i++) if (have[i] >= goals[i].n) d++; return d; } } public float Part { get { float a = 0; for (int i = 0; i < goals.Length; i++) a += Mathf.Min(1, have[i] / (float)goals[i].n); return goals.Length == 0 ? 1 : a / goals.Length; } } }

    public static class Quests
    {
        static QuestS me; static string at = ""; static float slow; static readonly Dictionary<string, float> clock = new Dictionary<string, float>(); static float hp = 100;
        static string Key { get { return Who.P + "spire.unity." + Bag.Class + ".quests"; } }
        public static QuestS Me { get { if (me == null || at != Bag.Class) Load(); return me; } }
        static void Load() { MD.Load(); at = Bag.Class; var s = PlayerPrefs.GetString(Key, ""); me = null; if (s != "" && !In.Robot) try { me = JsonUtility.FromJson<QuestS>(s); } catch (Exception) { } if (me == null) me = new QuestS(); Mend(me); clock.Clear(); foreach (var id in Running) { var g = Get(id); if (g.time > 0 && g.on == 1) Array.Clear(g.have, 0, g.have.Length); } }
        static void Mend(QuestS q) { ClassQuests.Mine = q.own = Fill(q.own, ClassQuests.Two); q.lv = Fill(q.lv, QuietLevel.Many); q.tales = Fill(q.tales, MD.F.tales.Length); if (q.story == null) q.story = new RunS(); Array.Resize(ref q.n, MD.F.feats.Length); Array.Resize(ref q.step, MD.F.feats.Length); int d = Today; if (q.day != d || q.jobs == null || q.jobs.Length != 3) { q.day = d; q.jobs = Fill(null, 3); } }
        static RunS[] Fill(RunS[] a, int n) { var o = new RunS[n]; for (int i = 0; i < n; i++) o[i] = a != null && i < a.Length && a[i] != null ? a[i] : new RunS(); return o; }
        public static void Save() { if (Who.Between || me == null || In.Robot || Menus.Showing || !Heroes.Has(at)) return; PlayerPrefs.SetString(Key, JsonUtility.ToJson(me)); PlayerPrefs.Save(); } public static void Bench(QuestS q) { me = q; at = Bag.Class; Mend(q); } public static void Forget() { me = null; at = ""; clock.Clear(); }
        static int Today { get { var d = DateTime.Now; return d.Year * 372 + (d.Month - 1) * 31 + d.Day; } }
        // three jobs by lot from the date, the same for everybody
        static int[] Roll(int d) { long s = (d * 7919L + 13) % 2147483647; var o = new List<int>(); while (o.Count < 3) { s = s * 16807 % 2147483647; int i = (int)(s % MD.F.jobs.Length); if (!o.Contains(i)) o.Add(i); } return o.ToArray(); }
        public static string TimeLeft { get { var n = DateTime.Now; var t = n.Date.AddDays(1) - n; return t.Hours + " h " + t.Minutes + " min"; } }

        public static Quest Get(string id)
        {
            var q = Me; if (string.IsNullOrEmpty(id)) return null; QuestD d; RunS r; var o = new Quest { id = id, gifts = new string[0], parts = 1 }; int i = 0; if (id.Length > 1) int.TryParse(id.Substring(1), out i);
            if (id == "s") { if (q.s >= MD.F.story.Length) return null; d = MD.F.story[q.s]; r = q.story; o.head = "Story"; o.part = q.s; o.parts = MD.F.story.Length; foreach (var g in MD.F.givers) if (Array.IndexOf(g.s, q.s) >= 0) o.giver = g.n; o.goals = d.o; o.text = d.t; }
            else if (id[0] == 'd') { d = MD.F.jobs[Roll(q.day)[i]]; r = q.jobs[i]; o.head = "Today"; foreach (var g in MD.F.givers) if (g.d > 0) o.giver = g.n; o.goals = d.o; o.text = d.t; o.time = d.tm; o.noHurt = d.nh; }
            else { bool own = id[0] == 'c'; bool lv = id[0] == 'l'; d = own ? ClassQuests.Of(i) : lv ? QuietLevel.Of(i) : MD.F.tales[i]; if (d == null) return null; r = own ? q.own[i] : lv ? q.lv[i] : q.tales[i]; o.head = "Tale"; o.giver = d.g; o.parts = d.p.Length; o.part = Mathf.Min(r.part, d.p.Length - 1); var p = d.p[o.part]; o.goals = p.o; o.text = p.t; o.time = p.tm; o.noHurt = p.nh; o.choices = p.ch != null && p.ch.Length > 0 ? p.ch : null; }
            if (r.a.Length != o.goals.Length) Array.Resize(ref r.a, o.goals.Length); o.name = d.n; o.on = r.on; o.have = r.a; o.xp = d.x; o.marks = d.m; o.gifts = d.i ?? o.gifts; if (o.on == 3) for (int k = 0; k < o.have.Length; k++) o.have[k] = o.goals[k].n; if (id[0] == 'c') ClassQuests.Dress(o); return o;
        }
        static RunS Run(string id) { var q = Me; if (id == "s") return q.story; int i = int.Parse(id.Substring(1)); return id[0] == 'd' ? q.jobs[i] : id[0] == 'c' ? q.own[i] : id[0] == 'l' ? q.lv[i] : q.tales[i]; }
        public static bool Open(int tale) { var q = Me; if (q.tales[tale].on > 0) return true; if (Bag.HeroLevel >= 1 + tale || tale == 0) return true; int d = 0; for (int i = 0; i < tale; i++) if (q.tales[i].on == 3) d++; return d >= Mathf.Min(tale - 1, 3); }
        public static List<string> All { get { var L = new List<string> { "s" }; for (int i = 0; i < MD.F.tales.Length; i++) L.Add("t" + i); for (int i = 0; i < ClassQuests.Two; i++) if (ClassQuests.Of(i) != null) L.Add("c" + i); if (QuietLevel.Any) for (int i = 0; i < QuietLevel.Many; i++) if (QuietLevel.Of(i) != null) L.Add("l" + i); for (int i = 0; i < 3; i++) L.Add("d" + i); return L; } }
        public static List<string> Running { get { var L = new List<string>(); foreach (var id in All) { var g = Get(id); if (g != null && (g.on == 1 || g.on == 2)) L.Add(id); } return L; } }
        // who has something new, and what
        public static List<string> Offers(GiverD g) { var L = new List<string>(); foreach (var id in All) { var q = Get(id); if (q != null && q.on == 0 && q.giver == g.n && (id[0] == 'c' ? ClassQuests.May(int.Parse(id.Substring(1))) : id[0] != 't' || Open(int.Parse(id.Substring(1))))) L.Add(id); } return L; }
        public static Quest Followed { get { var L = Running; if (L.Count == 0) return null; if (!L.Contains(Me.k)) Me.k = L[0]; return Get(Me.k); } }
        /// 1: this one has something new, 2: a running quest wants a word with them
        public static int Mark(GiverD g) { if (markAt != Time.frameCount / 20) { markAt = Time.frameCount / 20; marks.Clear(); foreach (var o in MD.F.givers) { int k = Offers(o).Count > 0 ? 1 : 0; foreach (var id in Running) { var q = Get(id); for (int i = 0; i < q.goals.Length; i++) if (q.goals[i].e == "talk" && q.have[i] < q.goals[i].n && Array.IndexOf(q.goals[i].w, o.n) >= 0) k = 2; } marks[o.n] = k; } } int v; return marks.TryGetValue(g.n, out v) ? v : 0; } static readonly Dictionary<string, int> marks = new Dictionary<string, int>(); static int markAt = -1;
        /// whoever has to be freed or led home now
        public static string Need(out GoalD g) { foreach (var id in Running) { var q = Get(id); if (q.on != 1) continue; for (int i = 0; i < q.goals.Length; i++) { var o = q.goals[i]; if (q.have[i] >= o.n) continue; if (o.e == "free") { g = o; return id + "/" + q.part + "/f"; } if (o.e == "lead" && (i == 0 || q.have[i - 1] >= q.goals[i - 1].n)) { g = o; return id + "/" + q.part + "/l"; } } } g = null; return ""; }
        public static void Follow(string id) { Me.k = id; Save(); }
        public static void Accept(string id) { var r = Run(id); if (r.on != 0) return; r.on = 1; r.a = new int[0]; r.part = 0; Me.k = id; Sfx.Play("level", .5f); Save(); }
        public static void Drop(string id) { var r = Run(id); r.on = 0; r.part = 0; r.a = new int[0]; clock.Remove(id); QuietLevel.Dropped(id); Save(); }

        // ---- the heart of it ----
        static bool Match(string[] w, string x) { return w == null || w.Length == 0 || Array.IndexOf(w, x) >= 0 || Array.IndexOf(w, "any") >= 0; }
        public static void Do(string what, string which = "", int n = 1)
        {
            if (n <= 0 || Menus.Showing) return; ClassPlay.Heard(what, which); var q = Me; foreach (var id in Running) { var g = Get(id); if (g.on != 1) continue; bool any = false; for (int i = 0; i < g.goals.Length; i++) { var o = g.goals[i]; if (o.e != what || !Match(o.w, which) || g.have[i] >= o.n || id[0] == 'c' && !ClassPlay.Counts(g, i)) continue; Run(id).a[i] = Mathf.Min(o.n, g.have[i] + n); if (id[0] == 'c') ClassPlay.Did(g, i); any = true; if (g.time > 0 && !clock.ContainsKey(id)) clock[id] = g.time; } if (any && Get(id).Done == g.goals.Length) Finish(id); }
            for (int i = 0; i < MD.F.feats.Length; i++) { var f = MD.F.feats[i]; if (f.e != what || !Match(f.w, which) || q.step[i] > 3) continue; q.n[i] += n; while (q.step[i] < 4 && q.n[i] >= f.s[q.step[i]]) { int s = q.step[i]++; Bag.Tell("Achievement: " + f.n + ", step " + (s + 1)); Pay(Mathf.RoundToInt(MD.F.featX[s] * f.b), Mathf.RoundToInt(MD.F.featM[s] * f.b), null); } }
            Skill(what, which, n); Crafts.Heard(what, which, n); Save();
        }
        // the life skills learn from the same things
        static void Skill(string e, string w, int n)
        {
            if (e == "fish") { var f = Array.Find(MD.F.fish, q => q.k == w); if (f != null) Bag.Learn("fish", new[] { 4, 9, 22, 55, 150 }[f.r] * n); } else if (e == "craft") { bool food = Array.IndexOf(new[] { "roast", "pie", "stew", "grilled", "troutdish" }, w) >= 0; Bag.Learn(food ? "cook" : "make", (food ? 9 : w == "gear" ? 20 : 6) * n); } else if (e == "gather") Bag.Learn(w == "iron" ? "mine" : "gath", 7 * n); else if (e == "kill") Bag.Learn("hunt", 6 * n); else if (e == "ride") Bag.Learn("ride", n / 20f); else if (e == "win") Bag.Learn("duel", 25 * n);
        }
        static void Pay(int xp, int marks, string[] gifts) { if (marks > 0) Bag.Marks(marks); if (gifts != null) foreach (var s in gifts) { int n; var k = MD.Key(s, out n); int got = Bag.Put(k, n, true); if (got < n) Bag.Marks((n - got) * Mathf.Max(1, MD.Item(k).v)); } if (xp > 0 && Game.I != null && Game.I.hero != null) { Game.I.hero.GainXp(xp); Bag.Tell(xp + " experience"); Game.I.Save(); } }
        static void Finish(string id)
        {
            var g = Get(id); var r = Run(id); clock.Remove(id); if (g.choices != null) { r.on = 2; Menus.Say(g.name + ": you have to decide (N)"); return; } if ((id[0] == 't' || id[0] == 'c' || id[0] == 'l') && g.part + 1 < g.parts) { r.part++; r.a = new int[0]; if (id[0] != 'c' && id[0] != 'l') Pay(Mathf.RoundToInt(g.xp * .12f), 0, null); Menus.Say(g.name + ", part " + (r.part + 1)); return; }
            Close(id, g);
        }
        static void Close(string id, Quest g) { var q = Me; Pay(g.xp, g.marks, g.gifts); Menus.Finished(g.brings ?? g.name, g.xp, g.marks, g.gifts); if (id == "s") { q.s++; q.story = new RunS(); } else Run(id).on = 3; if (q.k == id) q.k = ""; Save(); }
        public static void Choose(string id, int n) { var g = Get(id); if (g.on != 2 || id[0] == 'c' && ClassPlay.Wrong(g, n)) return; var c = g.choices[n]; var r = Run(id); r.choice = n + 1; if (c.m > 0) Bag.Marks(c.m); Pay(0, 0, c.i); if (!string.IsNullOrEmpty(c.pet)) Bag.AddPet(c.pet); if (g.part + 1 < g.parts) { r.on = 1; r.part++; r.a = new int[0]; Save(); return; } Close(id, g); }

        // ---- places and time ----
        public static float Clock(string id) { float t; return clock.TryGetValue(id, out t) ? t : -1; }
        public static bool Night { get { return Weather.Night > .5f; } }   // as dark as the sky is: some 34 of the 90 minutes a day lasts
        public static void Tick(float dt, Vector3 p, bool city)
        {
            foreach (var id in new List<string>(clock.Keys)) { clock[id] -= dt; if (clock[id] <= 0) { clock.Remove(id); var r = Run(id); for (int i = 0; i < r.a.Length; i++) r.a[i] = 0; Menus.Say("Out of time. Start this part again"); } }
            float h = Game.I.hero.hp; if (h < hp - .5f) foreach (var id in Running) { var g = Get(id); if (g.noHurt > 0 && g.on == 1) { var r = Run(id); for (int i = 0; i < r.a.Length; i++) if (g.goals[i].e == "kill") r.a[i] = 0; } } hp = h;
            slow += dt; if (slow < 1 || !city) return; slow = 0;
            foreach (var id in Running) { var g = Get(id); if (g.on != 1) continue; for (int i = 0; i < g.goals.Length; i++) { var o = g.goals[i]; if (g.have[i] >= o.n || o.x == 0 && o.z == 0) continue; if (o.c == "night" && !Night || o.c == "day" && Night) continue; float dx = o.x - p.x, dz = o.z - p.z; if (dx * dx + dz * dz > 81) continue; if (o.e == "visit" || o.e == "bring" && Paid(o)) { Do(o.e, o.w.Length > 0 ? o.w[0] : ""); return; } if (o.e == "hold") { Do("hold", o.w.Length > 0 ? o.w[0] : "", 1); return; } } }
            if (Isle.I && Isle.I.plan != null) foreach (var s in Isle.I.plan.places) { if (string.IsNullOrEmpty(s.name) || Array.IndexOf(Me.seen, s.name) >= 0) continue; float dx = s.x - p.x, dz = s.z - p.z; if (dx * dx + dz * dz < 400) { Me.seen = Bag.Add(Me.seen, s.name); Do("place", s.name); } }
        }
        static bool Paid(GoalD o) { if (o.nd == null) return true; foreach (var s in o.nd) { int n; if (Bag.Count(MD.Key(s, out n)) < n) return false; } foreach (var s in o.nd) { int n; var k = MD.Key(s, out n); Bag.Take(k, n); } return true; }
    }
}
