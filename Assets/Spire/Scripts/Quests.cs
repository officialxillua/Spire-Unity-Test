// The quests: the story, long tales with choices, three jobs a day, and achievements that count by themselves. The rules are those of the browser game.
// The rest of the game only calls Do(what, which, how many), and Tick(dt, where the hero stands).
// What can happen: kill gather craft craft5 shop visit hold bring talk wave parry dodge eat sell win ride fish emote place swim sneak ...
using System;
using System.Collections.Generic;
using UnityEngine;

namespace SpireTest
{
    [Serializable] public class RunS { public int v; public int[] old = new int[0]; /* a chapter: v 1, it runs in its new version; old: what had been done in the first version */ public int on, part, choice, pd; /* pd: so many parts have been paid for, also when it was given up */ public int[] a = new int[0]; }   // on: 0 not taken, 1 running, 2 to be decided, 3 done
    [Serializable] public class QuestS { public int s, day; public RunS story = new RunS(); public RunS[] tales = new RunS[0], jobs = new RunS[0], own = new RunS[0], lv = new RunS[0]; public List<string> mem = new List<string>(); public int[] n = new int[0], step = new int[0]; public int jn; public string k = ""; public string[] seen = new string[0]; /* act: 1, the errands of the first chapters have been sorted among the tales (Act I, 1 January) */ public int act; /* off: 1, the campaign is not tracked, by his own wish. trk: 1, k is from after the rule that the campaign is always tracked */ public int off, trk; }
    // one quest as the screen sees it
    public class Quest { public QuestD d; public bool many; public LineD[] say; public bool saddle; public Vector2 from; public bool gate { get { return from.x != 0 || from.y != 0; } } public string id, name, text, head, giver, brings; public GoalD[] goals; public int[] have; public int xp, marks, on, part, parts, time, noHurt; public string[] gifts; public ChoiceD[] choices; public int Done { get { int d = 0; for (int i = 0; i < goals.Length; i++) if (have[i] >= goals[i].n) d++; return d; } } public float Part { get { float a = 0; for (int i = 0; i < goals.Length; i++) a += Mathf.Min(1, have[i] / (float)goals[i].n); return goals.Length == 0 ? 1 : a / goals.Length; } } }

    public static class Quests
    {
        static QuestS me; static string at = ""; static float slow; static readonly Dictionary<string, float> clock = new Dictionary<string, float>(); static float told, toldStill, wound, lastZ = 1e9f; static Vector3 lastP; static int today; static string needs = "";
        static string Key { get { return Who.P + "spire.unity." + Wield.One(Bag.Class) + ".quests"; } } // WEAPON
        public static QuestS Me { get { if (me == null || at != Bag.Class) Load(); return me; } }
        static void Load() { if (Wield.On && me != null) { at = Bag.Class; me.own = Wield.OwnOf(at); ClassQuests.Mine = me.own = Fill(me.own, ClassQuests.Many); return; } MD.Load(); at = Bag.Class; today = Today; wound = 0; var s = PlayerPrefs.GetString(Key, ""); me = null; if (s != "" && !In.Robot) try { me = JsonUtility.FromJson<QuestS>(s); } catch (Exception) { } if (me == null) me = new QuestS(); if (Wield.On) me.own = Wield.OwnOf(at); Mend(me); clock.Clear(); foreach (var id in Running) { var g = Get(id); if (g.time > 0 && g.on == 1) Array.Clear(g.have, 0, g.have.Length); } } // WEAPON
        // the errands that were chapters once and are tales now: whoever did them as chapters has done them
        static readonly int[] Errands = { 2, 3, 4, 6 }; static void Sort(QuestS q) { if (q.act > 0) return; q.act = 1; for (int i = 0; i < Errands.Length; i++) { int t = Array.FindIndex(MD.F.tales, d => d.id == "e" + Errands[i]); if (t >= 0 && t < q.tales.Length && q.s > Errands[i]) q.tales[t].on = 3; } }
        static void Mend(QuestS q) { ClassQuests.Mine = q.own = Fill(q.own, ClassQuests.Many); q.lv = Fill(q.lv, QuietLevel.Many); q.tales = Fill(q.tales, MD.F.tales.Length); Sort(q); if (q.story == null) q.story = new RunS(); Array.Resize(ref q.n, MD.F.feats.Length); Array.Resize(ref q.step, MD.F.feats.Length); int d = Today; int all = Jobs; if (q.day != d || q.jobs == null || q.jobs.Length != 3 || (q.jn == 0 ? 15 : q.jn) != all) { q.day = d; q.jobs = Fill(null, 3); } q.jn = all; }
        static RunS[] Fill(RunS[] a, int n) { var o = new RunS[n]; for (int i = 0; i < n; i++) o[i] = a != null && i < a.Length && a[i] != null ? a[i] : new RunS(); return o; }
        public static void Save() { if (Who.Between || me == null || In.Robot || Menus.Showing || !Heroes.Has(at)) return; if (Wield.On) Wield.Keep(me, at); else PlayerPrefs.SetString(Key, JsonUtility.ToJson(me)); PlayerPrefs.Save(); } public static void Bench(QuestS q) { me = q; at = Bag.Class; Mend(q); } public static void Forget() { me = null; at = ""; clock.Clear(); } // WEAPON
        static int Today { get { var d = DateTime.Now; return d.Year * 372 + (d.Month - 1) * 31 + d.Day; } }
        // three jobs by lot from the date, the same for everybody
        public static int[] Roll(int d) { long s = (d * 7919L + 13) % 2147483647; var o = new List<int>(); while (o.Count < 3) { s = s * 16807 % 2147483647; int i = (int)(s % Jobs); if (!o.Contains(i)) o.Add(i); } return o.ToArray(); }
        // the old tales and jobs as they are with the new quests on: the same steps and rewards, more words. "of" says for which
        static MenuFile overOf; static QuestD[] overT, overJ, overS;
        static QuestD Over(QuestD[] L, QuestD[] news, ref QuestD[] o, int i) { if (!New || news == null) return L[i]; if (overOf != MD.F) { overOf = MD.F; overT = overJ = overS = null; } if (o == null) { o = new QuestD[L.Length]; foreach (var d in news) if (d.of >= 0 && d.of < o.Length) o[d.of] = d; } return o[i] ?? L[i]; }
        public static QuestD Tale(int i) { return Over(MD.F.tales, MD.F.talesNew, ref overT, i); } public static QuestD Chapter(int i) { return Over(MD.F.story, MD.F.storyNew, ref overS, i); } static bool Anew(int i) { return Chapter(i) != MD.F.story[i]; } public static QuestD Job(int i) { return Over(MD.F.jobs, MD.F.jobsNew, ref overJ, i); }
        /// how many jobs there are to draw from. New ones only count when new quests are on, so that the lot stays the same for players until then
        public static int Jobs { get { int n = 0; while (n < MD.F.jobs.Length && !Hidden(Job(n))) n++; return n; } }
        /// which version of a job it is that day
        public static int Version(int day, int job) { var v = Job(job).v; return v == null || v.Length == 0 ? -1 : (day + job) % v.Length; }
        public static string TimeLeft { get { var n = DateTime.Now; var t = n.Date.AddDays(1) - n; return t.Hours + " h " + t.Minutes + " min"; } }

        public static Quest Get(string id)
        {
            var q = Me; if (string.IsNullOrEmpty(id)) return null; QuestD d; RunS r; var o = new Quest { id = id, gifts = new string[0], parts = 1 }; int i = 0; if (id.Length > 1) int.TryParse(id.Substring(1), out i);
            if (id == "s") { int all = Chapters; if (q.s >= all) return null; Turned(q); d = Chapter(q.s); r = q.story; o.head = "Story"; o.part = q.s; o.parts = all; foreach (var g in MD.F.givers) if (Array.IndexOf(g.s, q.s) >= 0) o.giver = g.n; if (!string.IsNullOrEmpty(d.g)) o.giver = d.g; if (d.p != null && d.p.Length > 0) { Parts(o, d, r); Credit(q, o, r); } else { o.goals = d.o; o.text = d.t; } }
            else if (id[0] == 'd') { int job = Roll(q.day)[i], ver = Version(q.day, job); d = Job(job); r = q.jobs[i]; o.head = "Today"; foreach (var g in MD.F.givers) if (g.d > 0) o.giver = g.n; o.goals = d.o; o.text = d.t; o.time = d.tm; o.noHurt = d.nh; if (ver >= 0) { var p = d.v[ver]; Run_(o, p); o.text = p.t; } }
            else { bool own = id[0] == 'c'; bool lv = id[0] == 'l'; d = own ? ClassQuests.Of(i) : lv ? QuietLevel.Of(i) : Tale(i); if (d == null) return null; r = own ? q.own[i] : lv ? q.lv[i] : q.tales[i]; o.head = "Tale"; o.giver = d.g; Parts(o, d, r); }
            if (r.a.Length != o.goals.Length) Array.Resize(ref r.a, o.goals.Length); o.d = d; o.name = d.n; o.on = r.on; o.have = r.a; o.xp = d.x; o.marks = d.m; o.gifts = d.i ?? o.gifts; if (o.on == 3) for (int k = 0; k < o.have.Length; k++) o.have[k] = o.goals[k].n; if (id[0] == 'c') ClassQuests.Dress(o); return o;
        }
        static void Run_(Quest o, PartD p) { o.goals = p.o; o.time = p.tm; o.noHurt = p.nh; o.say = p.say; o.saddle = p.sad > 0; o.from = new Vector2(p.fx, p.fz); }
        // the switch was turned in the middle of a chapter: it goes on in the other version, and what was done in the one counts in the other
        static void Turned(QuestS q)
        {
            var r = q.story; bool now = Anew(q.s); int v_ = !now ? 0 : q.s < 9 ? 2 : 1; /* 2: the first act as it was told anew. Whoever was in the middle of an old chapter begins the new one at its beginning */ if (r.v == v_) return; if (v_ == 2) { r.v = 2; r.part = r.pd = r.choice = 0; r.a = new int[0]; r.old = new int[0]; if (r.on > 1) r.on = 1; return; } var first = MD.F.story[q.s].o; if (r.on == 0) { r.v = now ? 1 : 0; r.part = r.pd = 0; r.a = new int[0]; r.old = new int[0]; return; }
            if (now) { r.old = (int[])r.a.Clone(); r.a = new int[0]; }
            else
            {
                var d = Array.Find(MD.F.storyNew, s => s.of == q.s); var a = new int[first.Length]; for (int j = 0; j < a.Length; j++)
                {
                    int sum = 0; if (d != null) for (int k = 0; k <= r.part && k < d.p.Length; k++) for (int i = 0; i < d.p[k].o.Length; i++) if (Same(d.p[k].o[i], first[j])) sum += k < r.part || r.on == 2 ? d.p[k].o[i].n : i < r.a.Length ? r.a[i] : 0;
                    a[j] = Mathf.Min(first[j].n, sum + (r.old != null && j < r.old.Length ? r.old[j] : 0));
                }
                r.a = a; r.old = new int[0];
            }
            r.v = now ? 1 : 0; r.part = r.pd = r.choice = 0; r.on = 1;
        }
        static bool Same(GoalD a, GoalD b) { return a.e == b.e && (a.w == null || a.w.Length == 0 || b.w == null || b.w.Length == 0 || Array.Exists(a.w, x => Array.IndexOf(b.w, x) >= 0)); }
        // once for each part: the steps that were done in the first version
        static void Credit(QuestS q, Quest o, RunS r)
        {
            if (r.v == 0 || r.on != 1 || r.old == null || r.old.Length == 0 || r.pd > r.part) return; r.pd = r.part + 1; Array.Resize(ref r.a, o.goals.Length); var first = MD.F.story[q.s].o;
            for (int i = 0; i < o.goals.Length; i++) for (int j = 0; j < first.Length && j < r.old.Length; j++) if (Same(o.goals[i], first[j])) { int n = Mathf.Min(o.goals[i].n - r.a[i], r.old[j]); r.a[i] += n; r.old[j] -= n; }
        }
        // a quest in several parts: a tale, or a chapter of the story that is told like one
        static void Parts(Quest o, QuestD d, RunS r) { o.many = true; o.parts = d.p.Length; o.part = Mathf.Min(r.part, d.p.Length - 1); var p = d.p[o.part]; Run_(o, p); o.text = r.on == 2 && !string.IsNullOrEmpty(p.q) ? p.q : Thought(d, r, o.part) + p.t; o.choices = p.ch != null && p.ch.Length > 0 ? p.ch : null; }
        // after a question to work out, the page begins with what came of the answer
        static string Thought(QuestD d, RunS r, int part) { if (part < 1) return ""; var c = d.p[part - 1].ch; return c == null || d.p[part - 1].keep > 0 || r.choice < 1 || r.choice > c.Length || string.IsNullOrEmpty(c[r.choice - 1].r) ? "" : c[r.choice - 1].r + " "; }
        static RunS Run(string id) { var q = Me; if (id == "s") return q.story; int i = int.Parse(id.Substring(1)); return id[0] == 'd' ? q.jobs[i] : id[0] == 'c' ? q.own[i] : id[0] == 'l' ? q.lv[i] : q.tales[i]; }
        public static bool Open(int tale) { var q = Me; if (Hidden(Tale(tale))) return false; if (q.tales[tale].on > 0) return true; if (Tale(tale).after != null) foreach (var s in Tale(tale).after) if (!Done(s)) return false; int lv = Tale(tale).lv; if (Wield.Level >= (lv > 0 ? lv : 1 + tale)) return true; int d = 0; for (int i = 0; i < tale; i++) if (q.tales[i].on == 3) d++; return tale > 1 && d >= Mathf.Min(tale - 1, 3) && (lv <= 0 || Wield.Level >= lv - 2); } // WEAPON
        // Otto 4/10: the names of the quests ("t7", "d2") were put together anew at every call, some sixty small texts, and this list is asked for in every picture out in the wild (Need) and by every user of Running. Now each name is made once and kept
        static readonly Dictionary<int, string> names = new Dictionary<int, string>(); static string Id(char kind, int i) { int k = kind * 65536 + i; string n; if (!names.TryGetValue(k, out n)) names[k] = n = kind.ToString() + i; return n; }
        public static List<string> All { get { var L = new List<string> { "s" }; for (int i = 0; i < MD.F.tales.Length; i++) if (!Hidden(Tale(i))) L.Add(Id('t', i)); for (int i = 0; i < ClassQuests.Many; i++) if (ClassQuests.Of(i) != null) L.Add(Id('c', i)); if (QuietLevel.Any) for (int i = 0; i < QuietLevel.Many; i++) if (QuietLevel.Of(i) != null) L.Add(Id('l', i)); for (int i = 0; i < 3; i++) L.Add(Id('d', i)); return L; } }
        // Otto 4/08: whether a quest runs stands in its record (Run(id).on, which is what Get copies into the quest). So no quest has to be built to make this list; only the story is, because building it is what notices a change of its version
        public static List<string> Running { get { var L = new List<string>(); foreach (var id in All) { if (id == "s") { var g = Get(id); if (g != null && (g.on == 1 || g.on == 2)) L.Add(id); } else { int on = Run(id).on; if (on == 1 || on == 2) L.Add(id); } } return L; } }
        // who has something new, and what
        public static List<string> Offers(GiverD g) { var L = new List<string>(); foreach (var id in All) { var q = Get(id); if (q != null && q.on == 0 && q.giver == g.n && string.IsNullOrEmpty(q.d.hid) && (id[0] == 'c' ? ClassQuests.May(int.Parse(id.Substring(1))) : id[0] != 't' || Open(int.Parse(id.Substring(1))))) L.Add(id); } return L; }
        public static Quest Followed { get { var k = Pick(Running); return k == "" ? null : Get(k); } }
        // Owen, 1 January: "make it so you always track the main quest unless you go and make it unactive". Me.k is only what somebody chose in the journal; as long as that runs it is shown, else the campaign, else whatever runs
        public static string Pick(List<string> L) { var q = Me; if (q.trk == 0) { q.trk = 1; q.k = ""; } if (q.k != "" && L.Contains(q.k) && !(q.k == "s" && q.off == 1)) return q.k; if (q.off == 0 && L.Contains("s")) return "s"; foreach (var id in L) if (id != "s") return id; return ""; }
        static int trackedAt = -1; static string tracked = ""; public static string Tracked { get { if (trackedAt != Time.frameCount) { trackedAt = Time.frameCount; tracked = Pick(Running); } return tracked; } }
        /// the next chapter waits to be taken, and that is what is shown
        public static bool Waits { get { var q = Me; if (q.off == 1 || q.s >= Chapters || q.story.on != 0) return false; if (q.k == "" || q.k == "s") return true; var r = Run(q.k); return r == null || r.on != 1 && r.on != 2; } }
        /// the campaign is not tracked any more, until somebody tracks it again or takes the next chapter
        public static void Untrack() { Me.off = 1; if (Me.k == "s") Me.k = ""; trackedAt = -1; QuestNext.Else(); Save(); }
        /// 1: this one has something new, 2: a running quest wants a word with them
        // Otto, round 4, step 01: all quests are gone through once for all givers, and no longer once for each of them. The answers are the same
        public static int Mark(GiverD g)
        {
            if (markAt != Time.frameCount / 20)
            {
                markAt = Time.frameCount / 20; marks.Clear(); mains.Clear(); foreach (var o in MD.F.givers) marks[o.n] = 0;
                foreach (var id in All)
                {
                    var q = Get(id); if (q == null) continue; int k;
                    // something new (as in Offers)
                    if (q.on == 0) { if (q.giver != null && marks.TryGetValue(q.giver, out k) && k == 0 && string.IsNullOrEmpty(q.d.hid) && (id[0] == 'c' ? ClassQuests.May(int.Parse(id.Substring(1))) : id[0] != 't' || Open(int.Parse(id.Substring(1))))) { marks[q.giver] = 1; if (id == "s") mains.Add(q.giver); } }
                    // a running quest wants a word with somebody: that counts more
                    else if (q.on == 1 || q.on == 2) for (int i = 0; i < q.goals.Length; i++) if (q.goals[i].e == "talk" && q.have[i] < q.goals[i].n && Due(q, i) && q.goals[i].w != null) foreach (var w in q.goals[i].w) if (w != null && marks.ContainsKey(w)) { marks[w] = 2; if (id == "s") mains.Add(w); }
                }
            }
            int v; return marks.TryGetValue(g.n, out v) ? v : 0;
        }
        /// the mark of this one is the campaign's (Cine.cs): ask Mark first
        public static bool MarkMain(GiverD g) { return mains.Contains(g.n); } static readonly HashSet<string> mains = new HashSet<string>();
        static readonly Dictionary<string, int> marks = new Dictionary<string, int>(); static int markAt = -1;
        /// whoever has to be freed or led home now. If several quests want that: the quest one follows, else whoever is being led, else the nearest one
        public static string Need(out GoalD g)
        {
            g = null; string best = ""; float bd = 1e9f; var P = Game.I.hero.pos; foreach (var id in All) // Otto 4/06: was "in Running", which builds every quest of the game, in every picture out in the wild. What a quest stands at is in its record; only those that run are built
            {
                if (id != "s" && Run(id).on != 1) continue; var q = Get(id); if (q == null || q.on != 1) continue; for (int i = 0; i < q.goals.Length; i++)
                {
                    var o = q.goals[i]; if (q.have[i] >= o.n) continue; bool lead = o.e == "lead" && (i == 0 || q.have[i - 1] >= q.goals[i - 1].n); if (o.e != "free" && !lead) continue; var s = id + "/" + q.part + (lead ? "/l" : "/f"); float dx = o.x - P.x, dz = o.z - P.z, d = lead ? 0 : 20 + Mathf.Sqrt(dx * dx + dz * dz) - (s == needs ? 15 : 0); if (id == Me.k) d -= 1e6f;
                    if (d < bd) { bd = d; best = s; g = o; } break;
                }
            }
            return needs = best;
        }
        public static void Follow(string id) { QuestNext.Else(); /* QHINT */ Me.k = id; if (id == "s") Me.off = 0; trackedAt = -1; Save(); }
        public static void Accept(string id) { if (id == "s") Get(id); var r = Run(id); if (r.on != 0) return; r.on = 1; r.a = new int[0]; r.part = 0; QuestNext.Else(); /* QHINT */ if (id == "s") { Me.k = id; Me.off = 0; } else if (Me.off == 1 || Me.s >= Chapters) Me.k = id; /* else the campaign stays on the screen */ trackedAt = -1; Sfx.Play("level", .5f); Save(); }
        public static void Drop(string id) { var r = Run(id); r.on = 0; r.part = 0; r.a = new int[0]; clock.Remove(id); QuietLevel.Dropped(id); Save(); }

        // ---- the heart of it ----
        static bool Match(string[] w, string x) { return w == null || w.Length == 0 || Array.IndexOf(w, x) >= 0 || Array.IndexOf(w, "any") >= 0; }
        public static void Do(string what, string which = "", int n = 1)
        {
            if (n <= 0 || Menus.Showing) return; ClassPlay.Heard(what, which); Found(what, which); var q = Me; foreach (var id in Running) { var g = Get(id); if (g.on != 1) continue; bool any = false; for (int i = 0; i < g.goals.Length; i++) { var o = g.goals[i]; if (o.e != what || !Match(o.w, which) || g.have[i] >= o.n || id[0] == 'c' && !ClassPlay.Counts(g, i) || !Due(g, i) || id[0] != 'c' && id[0] != 'l' && !Hour(o, true)) continue; if (what == "kill" && g.noHurt > 0 && wound > 0) { Hint("You are wounded. Put the weapon away, then begin again"); continue; } if (!string.IsNullOrEmpty(o.near) && !AnyHour && Beside != null && !Beside(o.near)) { if (o.near == "worn 5") Hint("Put on what you had made. This is about the gear"); continue; } if (Early(id, g)) { Hint(Gate); continue; } if (g.saddle && !AnyHour && !Steed.Riding) { Hint("That counts only in the saddle"); continue; } Run(id).a[i] = Mathf.Min(o.n, g.have[i] + n); if (id[0] == 'c') ClassPlay.Did(g, i); any = true; if (g.time > 0 && !clock.ContainsKey(id)) clock[id] = g.time; } if (any && Get(id).Done == g.goals.Length) Finish(id); }
            for (int i = 0; i < MD.F.feats.Length; i++) { var f = MD.F.feats[i]; if (f.e != what || !Match(f.w, which) || q.step[i] > 3) continue; q.n[i] += n; while (q.step[i] < 4 && q.n[i] >= f.s[q.step[i]]) { int s = q.step[i]++; Bag.Tell("Achievement: " + f.n + ", step " + (s + 1)); Pay(Mathf.RoundToInt(MD.F.featX[s] * f.b), Mathf.RoundToInt(MD.F.featM[s] * f.b), null); } }
            Skill(what, which, n); Crafts.Heard(what, which, n); Save();
        }
        /// is this near, or worn (QuestCamps.cs)
        public static Func<string, bool> Beside;
        /// whoever is beaten for this step lives on: 1 trots off, 2 lies down. 0: as always (Wild.cs)
        public static int Soft(string who) { foreach (var id in Running) { var q = Get(id); if (q.on == 1) for (int i = 0; i < q.goals.Length; i++) { var o = q.goals[i]; if (o.soft > 0 && o.e == "kill" && q.have[i] < o.n && Array.IndexOf(o.w, who) >= 0) return o.soft; } } return 0; }
        /// a step may wait for those above it (seq)
        public static bool Due(Quest g, int i) { if (g.goals[i].seq > 0) for (int k = 0; k < i; k++) if (g.have[k] < g.goals[k].n) return false; return true; }
        // the same thing is not said again and again
        static void Hint(string s) { if (told > 0) return; told = 20; Menus.Say(s); }
        /// is it the right time of day for this step? Says so if not. AnyHour: only for the menu of the editor
        public static bool AnyHour; static bool Hour(GoalD o, bool say) { bool ok = AnyHour || !(o.c == "night" && !Night || o.c == "day" && Night); if (!ok && say) Hint((o.c == "night" ? "That counts only at night." : "That counts only by day.") + ClassQuests.Wait(o) + (New ? " The Drowsy Lantern has a bed." /* QHINT: not every tavern has one */ : "")); return ok; }
        // the life skills learn from the same things
        static void Skill(string e, string w, int n)
        {
            if (e == "fish") { var f = Array.Find(MD.F.fish, q => q.k == w); if (f != null) Bag.Learn("fish", new[] { 4, 9, 22, 55, 150 }[f.r] * n); } else if (e == "craft") { bool food = Array.IndexOf(new[] { "roast", "pie", "stew", "grilled", "troutdish" }, w) >= 0; Bag.Learn(food ? "cook" : "make", (food ? 9 : w == "gear" ? 20 : 6) * n); } else if (e == "gather") Bag.Learn(w == "iron" ? "mine" : "gath", 7 * n); else if (e == "kill") Bag.Learn("hunt", 6 * n); else if (e == "ride") Bag.Learn("ride", n / 20f); else if (e == "win") Bag.Learn("duel", 25 * n);
        }
        static void Pay(int xp, int marks, string[] gifts) { if (marks > 0) Bag.Marks(marks); if (gifts != null) foreach (var s in gifts) { int n; var k = MD.Key(s, out n); int got = Bag.Put(k, n, true); if (got < n) Bag.Marks((n - got) * Mathf.Max(1, MD.Item(k).v)); } if (xp > 0 && Game.I != null && Game.I.hero != null) { Game.I.hero.GainXp(xp); Bag.Tell(xp + " experience"); Game.I.Save(); } }
        static void Finish(string id)
        {
            var g = Get(id); var r = Run(id); clock.Remove(id); if (g.choices != null) { r.on = 2; Menus.Say(g.name + ": you have to decide (N)"); return; } if (g.many && g.part + 1 < g.parts) { r.part++; r.a = new int[0]; if (id == "s" && r.v > 0) { } /* the first 21 chapters pay what they always paid */ else if (id[0] != 'c' && id[0] != 'l' && g.part >= r.pd) { r.pd = g.part + 1; Pay(Mathf.RoundToInt(g.xp * .12f), 0, null); } Menus.Say(g.name + ", part " + (r.part + 1)); return; }
            Close(id, g);
        }
        static void Close(string id, Quest g) { var q = Me; bool led = Pick(Running) == id; trackedAt = -1; /* QHINT */ if (!string.IsNullOrEmpty(g.d.end)) Menus.Say(g.d.end); Pay(g.xp, g.marks, g.gifts); if (g.d.gf != null) foreach (var f in g.d.gf) { int k = Home.Find(f); if (k >= 0) { Home.Store(k, 1); Bag.Tell(f + ", for your house"); } } Menus.Main_ = id == "s"; Menus.Finished(g.brings ?? g.name, g.xp, g.marks, g.gifts); if (id == "s") { q.s++; q.story = new RunS(); } else Run(id).on = 3; if (q.k == id) q.k = ""; QuestNext.Ended(id, g.d.id, led); /* QHINT: whom to speak to next */ Save(); }
        public static void Choose(string id, int n) { var g = Get(id); if (g.on != 2 || id[0] == 'c' && ClassPlay.Wrong(g, n)) return; var c = g.choices[n]; if (!string.IsNullOrEmpty(c.pet) && !Bag.AddPet(c.pet)) return; /* no room for the animal: the answer can wait */ var r = Run(id); r.choice = n + 1; bool stays = g.part + 1 >= g.parts || g.many && g.d.p[g.part].keep > 0; if (!string.IsNullOrEmpty(c.r) && stays) Reply = c.r; /* in between, the next page says it: Thought */ if (!string.IsNullOrEmpty(g.d.id) && stays) { if (Me.mem == null) Me.mem = new List<string>(); Me.mem.RemoveAll(s => s.StartsWith(g.d.id + ":")); Me.mem.Add(g.d.id + ":" + (n + 1)); } if (c.m > 0) Bag.Marks(c.m); Pay(0, 0, c.i); if (g.many && g.part + 1 < g.parts) { r.on = 1; r.part++; r.a = new int[0]; Save(); return; } Close(id, g); }

        // ---- new quests, what was done and chosen, and what people say ----
        /// New quests are on in the editor. For players they are off until "newq" in menus.json is true. AsPlayer: the editor sees what players see
        public static bool AsPlayer;
#if UNITY_EDITOR
        public const bool Editor = true; public static bool New { get { return !AsPlayer || MD.F.newq; } }
#else
        public const bool Editor = false; public static bool New { get { return MD.F.newq; } }
#endif
        static bool Hidden(QuestD d) { return d.nw > 0 && !New; }
        /// how many chapters the story has now
        public static int Chapters { get { int n = 0; while (n < MD.F.story.Length && !Hidden(MD.F.story[n])) n++; return n; } }
        /// "story 20": the chapter of that number, else the id of a quest
        public static bool Done(string k) { if (k.StartsWith("story ")) return Me.s > int.Parse(k.Substring(6)); for (int i = 0; i < MD.F.story.Length; i++) if (Chapter(i).id == k) return Me.s > i; for (int i = 0; i < MD.F.tales.Length; i++) if (Tale(i).id == k) return Me.tales[i].on == 3; return false; }
        static bool Chose(string k) { if (Me.mem != null && Me.mem.Contains(k)) return true; int c = k.IndexOf(':'); for (int i = 0; i < MD.F.tales.Length; i++) if (Tale(i).id == k.Substring(0, c)) return Me.tales[i].on == 3 && Me.tales[i].choice.ToString() == k.Substring(c + 1); return false; }
        /// all of these words have to be true: "s1" that quest is done, "s1:2" the second answer was given in it, ! turns one round
        public static bool Is(string when) { if (string.IsNullOrEmpty(when)) return true; foreach (var w in when.Split(' ')) { bool not = w[0] == '!'; var k = not ? w.Substring(1) : w; if ((k.IndexOf(':') > 0 ? Chose(k) : Done(k)) == not) return false; } return true; }
        /// whoever stands somewhere because of the chapter that runs
        public static FolkD[] Folk { get { var q = Get("s"); if (q == null || q.on != 1 && q.on != 2 || !q.many) return null; return q.d.p[Mathf.Min(Me.story.part, q.d.p.Length - 1)].folk; } }
        /// in which part a running tale stands, by its id. -1: it does not run
        public static int PartOf(string id) { for (int i = 0; i < MD.F.tales.Length; i++) { var d = Tale(i); if (d.id == id && !Hidden(d)) return Me.tales[i].on == 1 || Me.tales[i].on == 2 ? Me.tales[i].part : -1; } return -1; }
        /// does a running quest ask for just this fish, and may it be caught now (Acts.cs). Only where one or two kinds are named, and once: whoever gives up and begins again has to be patient
        public static bool Asks(string what, string which) { foreach (var id in Running) { var q = Get(id); if (q.on != 1 || q.many && Run(id).pd > q.part) continue; for (int i = 0; i < q.goals.Length; i++) { var o = q.goals[i]; if (o.e == what && q.have[i] < o.n && o.w != null && o.w.Length < 3 && Array.IndexOf(o.w, which) >= 0 && Due(q, i) && Hour(o, false)) return true; } } return false; }
        // a quest that nobody gives: it begins when something is found
        static void Found(string what, string which) { for (int i = 0; i < MD.F.tales.Length; i++) { var d = Tale(i); if (string.IsNullOrEmpty(d.hid) || d.hid != what + " " + which || Me.tales[i].on != 0 || !Open(i)) continue; Accept("t" + i); Menus.Say(d.n + ". It stands in your journal (N)"); } }
        /// is this a running quest that the page beside this person should show: his own, or one that has to be decided here
        public static bool Concerns(string id, string who) { var q = Get(id); return q.giver == who || q.on == 2 && Array.Exists(q.goals, g => g.e == "talk" && Array.IndexOf(g.w, who) >= 0); }
        /// does a running quest still wait for this step
        public static bool Wants(string what, string which) { foreach (var id in Running) { var q = Get(id); if (q.on != 1) continue; for (int i = 0; i < q.goals.Length; i++) if (q.goals[i].e == what && q.have[i] < q.goals[i].n && Match(q.goals[i].w, which)) return true; } return false; }
        /// the answer to the last choice. Whoever shows it takes it away
        public static string Reply;
        /// what this person says about that quest, in the part where it stands
        public static List<string> Lines(string id, string who) { var L = new List<string>(); var q = Get(id); if (q == null || q.on == 1 && Array.Exists(q.goals, o => o.e == "talk" && o.seq > 0 && Array.IndexOf(o.w, who) >= 0 && !Due(q, Array.IndexOf(q.goals, o)))) return L; /* what one comes to report has not happened yet */ if (q.on != 3 && q.say != null) foreach (var l in q.say) if (l.n == who && Is(l.when)) L.Add(l.t); return L; }
        /// what this person says when spoken to: about the quest that waits for a word with them, else about another that runs, else about the one they offer
        public static List<string> Lines(string who) { var best = new List<string>(); foreach (var id in Running) { var L = Lines(id, who); if (L.Count == 0) continue; var q = Get(id); if (q.on == 1 && Array.Exists(q.goals, g => g.e == "talk" && Array.IndexOf(g.w, who) >= 0)) return L; if (best.Count == 0) best = L; } if (best.Count > 0) return best; var v = Array.Find(MD.F.givers, g => g.n == who); var A = v != null ? Offers(v) : new List<string>(); if (A.Count > 0) best = Lines(A[0], who); var first = best.Count > 0 ? Urgent(who) : null; if (first != null) best.Insert(0, first); return best; }
        // what somebody says before all else, as long as a certain quest has not begun
        static string Urgent(string who) { for (int i = 0; i < MD.F.story.Length && i < Me.s; i++) { var d = Chapter(i); if (d.res != null && !Hidden(d)) foreach (var w in d.res) if (w.n == who && !string.IsNullOrEmpty(w.till) && Untouched(w.till) && Is(w.when)) return w.t; } return null; }
        static bool Untouched(string k) { for (int i = 0; i < MD.F.tales.Length; i++) if (Tale(i).id == k) return Me.tales[i].on == 0; return false; }
        /// how this person greets for good since one of the choices; what was decided last counts. Null: as always
        public static string Greeting(string who) { string s = Urgent(who); if (s != null) return s; int best = -2; for (int i = 0; i < MD.F.story.Length && i < Me.s; i++) Greet(Chapter(i), who, ref s, ref best); for (int i = 0; i < MD.F.tales.Length; i++) if (Me.tales[i].on == 3) Greet(Tale(i), who, ref s, ref best); return s; }
        static void Greet(QuestD d, string who, ref string s, ref int best) { if (d.res == null || Hidden(d)) return; int at = Me.mem == null ? -1 : Me.mem.FindIndex(m => m.StartsWith(d.id + ":")); if (at < best) return; foreach (var w in d.res) if (w.n == who && (w.c == 0 || Chose(d.id + ":" + w.c)) && string.IsNullOrEmpty(w.till) && Is(w.when)) { s = w.t; best = at; } }

        /// a blow has cost health (Hero.TakeHit). What a hero pays with his own health for a spell is no wound
        public static bool Wound { get { return wound > 0; } } /* QHINT */ public static Action Struck; public static void Wounded(string where = "") { wound = 6; if (Struck != null) Struck(); Do("struck", where); foreach (var id in Running) { var g = Get(id); if (g.noHurt > 0 && g.on == 1) { var r = Run(id); for (int i = 0; i < r.a.Length; i++) if (g.goals[i].e == "kill") r.a[i] = 0; } } }

        // ---- places and time ----
        // a clock that runs from a gate: nothing counts before one has gone out through it, and after running out one has to go through it again
        static bool Early(string id, Quest g) { return g.time > 0 && g.gate && !AnyHour && !clock.ContainsKey(id); }
        const string Gate = "Go out through the great gate. The time runs from there";
        public static float Clock(string id) { float t; return clock.TryGetValue(id, out t) ? t : -1; }
        public static bool Night { get { return Weather.Night > .5f; } }   // as dark as the sky is: some 34 of the 90 minutes a day lasts
        public static void Tick(float dt, Vector3 p, bool city)
        {
            foreach (var id in new List<string>(clock.Keys)) { clock[id] -= dt; if (clock[id] <= 0) { clock.Remove(id); var r = Run(id); for (int i = 0; i < r.a.Length; i++) r.a[i] = 0; Menus.Say(Get(id).gate ? "Too late. Begin again at the great gate" : "Out of time. Start this part again"); } }
            if (wound > 0 && !Game.I.hero.drawn) wound -= dt; // a wound counts until the weapon has been put away
            told -= dt; toldStill -= dt; slow += dt; if (slow < 1) return; slow = 0;
            // after midnight the board has three others, also for whoever plays through the night
            if (today != Today) { today = Today; for (int i = 0; i < 3; i++) clock.Remove("d" + i); Mend(Me); Menus.Say("A new day. Pim has three new jobs"); }
            // a step that asks for less than it did when it was saved must not wait for ever
            foreach (var id in Running) { var g = Get(id); if (g.on == 1 && g.Done == g.goals.Length) { Finish(id); return; } if ((id[0] == 't' || id == "s") && g.on == 2 && g.choices == null) { Close(id, g); return; } /* asked with the new words, and the switch is off now */ }
            float went = new Vector2(p.x - lastP.x, p.z - lastP.z).magnitude; lastP = p; bool still = went < 1.1f && !Steed.Riding; // whoever is to stand somewhere stands
            if (!city) return;
            foreach (var id in Running) { var g = Get(id); if (g.on != 1) continue; bool own = id[0] == 'c' || id[0] == 'l'; if (Early(id, g) && lastZ >= g.from.y - 5 && p.z < g.from.y - 5 && Mathf.Abs(p.x - g.from.x) < 20 && p.z > g.from.y - 30) { clock[id] = g.time; Menus.Say(g.name + ": " + g.time + " seconds, from here"); } for (int i = 0; i < g.goals.Length; i++) { var o = g.goals[i]; if (g.have[i] >= o.n || o.x == 0 && o.z == 0 || !Due(g, i)) continue; float dx = o.x - p.x, dz = o.z - p.z, R = o.r > 0 ? o.r : 9; if (dx * dx + dz * dz > R * R || o.e != "visit" && o.e != "hold" && o.e != "bring" || !Hour(o, !own)) continue; if (Early(id, g)) { Hint(Gate); continue; } if (o.e == "bring" && !own) { var s = Lacks(o); if (s != "") { Hint("You still need " + s); continue; } } if (o.e == "visit" || o.e == "bring" && Paid(o)) { Do(o.e, o.w.Length > 0 ? o.w[0] : ""); return; } if (o.e == "hold" && !still) { if (toldStill <= 0) { toldStill = 8; Menus.Say("Stand still for that"); } continue; } if (o.e == "hold") { Do("hold", o.w.Length > 0 ? o.w[0] : "", 1); return; } } }
            lastZ = p.z; if (Isle.I && Isle.I.plan != null) foreach (var s in Isle.I.plan.places) { if (string.IsNullOrEmpty(s.name) || Array.IndexOf(Me.seen, s.name) >= 0) continue; float dx = s.x - p.x, dz = s.z - p.z; if (dx * dx + dz * dz < 400) { Me.seen = Bag.Add(Me.seen, s.name); Do("place", s.name); } }
        }
        public static string Lacks(GoalD o) { if (o.nd == null) return ""; var L = new List<string>(); foreach (var s in o.nd) { int n; var k = MD.Key(s, out n); n -= Bag.Count(k); if (n > 0) L.Add(k + " " + n); } return L.Count == 0 ? "" : MD.List(L.ToArray()).ToLower(); }
        public static bool Paid(GoalD o) { if (o.nd == null) return true; foreach (var s in o.nd) { int n; if (Bag.Count(MD.Key(s, out n)) < n) return false; } foreach (var s in o.nd) { int n; var k = MD.Key(s, out n); Bag.Take(k, n); } return true; }
    }
}
