// The steps of the class quests that need more than being somewhere: press E at a thing, in the right order or against somebody who undoes it; judge; answer a dancer; keep still; chase. By Billy.
// What is played where stands in classquests.json under "play". Nothing runs while no class quest runs. Only things the game has: the E prompt, notes, emotes, dust and sparks.
// how: use (E at a place), ask (yes or no, one after the other), copy (answer with emotes), still (do not press E), slow (an emote, not too fast), ring (somebody who runs in circles), run (from place to place),
//      nododge (a dodge starts the fights again), after (only once the steps before it are done), near (an emote counts only at its place), say (a line when it is done), wrong (the reply to a wrong answer)
using System;
using System.Collections.Generic;
using UnityEngine;

namespace SpireTest
{
    public partial class ClassPlay : MonoBehaviour
    {
        // more ways to play a step, for the pet quests (PetQuests.cs). Null: there are none
        public delegate bool StepOf(Quest q, int i, ClassQuests.PlayD p, Hero P, float dt, ref float best); public static StepOf More; public static Func<Quest, int, ClassQuests.PlayD, string> Veto; public static Action<Hero, float> Always; public static Action<Quest, string> Shown;
        static ClassPlay I; public static bool Free; // Free: the editor counts a step without its rules
        static readonly Dictionary<string, string> wrong = new Dictionary<string, string>(); static readonly Dictionary<string, float> since = new Dictionary<string, float>(); static readonly List<KeyValuePair<float, string>> notes = new List<KeyValuePair<float, string>>(); static readonly HashSet<string> told = new HashSet<string>();
        static string at = ""; static float clock, quiet, puff, cue, last = -99, dodged = -99, tease, ang, turn = 1, rest, wait, news = 3; static bool shown, asked; static Spot spot;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void Reset() { I = null; Free = false; wrong.Clear(); since.Clear(); notes.Clear(); told.Clear(); at = ""; clock = quiet = 0; last = dodged = -99; news = 3; spot = null; }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)] static void Begin() { if (I || Application.isBatchMode) return; var g = new GameObject("Class quests"); DontDestroyOnLoad(g); I = g.AddComponent<ClassPlay>(); }

        // ---- what Quests.cs asks ----
        static ClassQuests.PlayD Of(Quest q, int goal, bool answer = false) { var e = ClassQuests.Entry(Bag.Class, q.id[1] - '0'); return e == null || e.play == null ? null : Array.Find(e.play, p => p.part == q.part && p.goal == goal && p.how == "wrong" == answer); }
        static Vector3 Me { get { var P = Game.I != null ? Game.I.hero : null; return P == null ? Vector3.zero : P.pos; } }
        static float Far(GoalD o) { var p = Me; float x = o.x - p.x, z = o.z - p.z; return Mathf.Sqrt(x * x + z * z); }
        static bool Hour(GoalD o) { return !(o.c == "night" && !Quests.Night || o.c == "day" && Quests.Night); }
        /// may this step count now
        public static bool Counts(Quest q, int i)
        {
            if (Free) return true; var o = q.goals[i]; if (o.e == "emote" && (o.x != 0 || o.z != 0) && Far(o) > 14) { Note("Not here. Look for: " + o.at); return false; }
            var p = Of(q, i); if (p != null && p.how == "after") for (int k = 0; k < i; k++) if (q.have[k] < q.goals[k].n) { Note(p.no, .6f); return false; } if (p != null && p.how == "nododge" && clock - dodged < 20) { dodged = -99; Note("That one does not count. You got out of its way"); return false; } if (p != null && Veto != null) { var s = Veto(q, i, p); if (s != null) { Note(s); return false; } } return true;
        }
        /// a step has gone on; q still shows how it was
        public static void Did(Quest q, int i)
        {
            var p = Of(q, i); if (p == null || q.have[i] < q.goals[i].n) return; bool own = p.how == "ring" || p.how == "run" || p.how == "still" || p.how == "copy" || p.how == "slow" || p.how == "far" || p.how == "back" || p.how == "load" || p.how == "blows"; string s = own ? p.say : p.lines != null && p.lines.Length > 0 ? p.lines[0] : p.say; Note(s, q.goals[i].e == "cave" ? 3.2f : .5f);
        }
        /// a wrong answer has a reply on the page, and one may choose again
        public static bool Wrong(Quest q, int n) { var p = Free ? null : Of(q, n, true); string k = q.id + "/" + q.part; if (p == null) { wrong.Remove(k); return false; } wrong[k] = p.say; Sfx.Play("tick", .5f); return true; }
        public static string Answer(Quest q) { string s; return wrong.TryGetValue(q.id + "/" + q.part, out s) ? s : null; }
        /// everything the game tells the quests passes here first
        public static void Heard(string what, string which)
        {
            if (what != "emote" && what != "dodge" || Free || !ClassQuests.Any) return; foreach (var id in Ids) { var q = Quests.Get(id); if (q == null || q.on != 1) continue; for (int i = 0; i < q.goals.Length; i++)
                {
                    var o = q.goals[i]; if (q.have[i] >= o.n) continue; var p = Of(q, i); if (p == null) continue;
                    if (p.how == "nododge" && what == "dodge") { if (q.have[i] > 0) { q.have[i] = 0; Note(p.no); } dodged = clock; }
                    if (what != "emote" || Far(o) > 14) continue;
                    if (p.how == "slow" && which == p.moves[0]) { float t = clock - last; last = clock; if (q.have[i] > 0 && t < p.t) { q.have[i] = 0; Note(p.no); } else { Note(p.lines[Mathf.Min(q.have[i], p.lines.Length - 1)]); Quests.Do(o.e, o.w[0]); } return; }
                    if (p.how == "copy" && shown) { shown = false; cue = 2.6f; if (which == p.moves[q.have[i]]) { Fx.Burst(Me + Vector3.up * 1.2f, 14, new Color(.75f, .92f, 1), 3); Quests.Do(o.e, o.w[0]); } else { cue = 4; Note(p.no); } return; }
                } }
        }
        static readonly string[] Ids = { "c0", "c1", "c2", "c3", "c4", "c5" };

        // ---- words on the screen, one after the other, and never behind a window ----
        static void Note(string s, float after = 0) { if (string.IsNullOrEmpty(s) || notes.Exists(n => n.Value == s)) return; if (notes.Count > 3) notes.RemoveAt(0); notes.Add(new KeyValuePair<float, string>(clock + after, s)); }
        static float Long(string s) { return Mathf.Clamp(s.Length * .062f + 1.2f, 2.6f, 7); }

        // ---- every frame ----
        void LateUpdate()
        {
            var G = Game.I; var P = G != null ? G.hero : null; if (P == null || In.Robot || !Menus.On || Menus.Showing || Who.Between || !ClassQuests.Any) return; float dt = Mathf.Min(Time.deltaTime, .05f); clock += dt; quiet -= dt; puff -= dt; tease -= dt; rest -= dt; wait -= dt;
            if (at != Bag.Class) { at = Bag.Class; wrong.Clear(); since.Clear(); notes.Clear(); shown = asked = false; cue = 1; last = dodged = -99; }
            if (notes.Count > 0 && quiet <= 0 && !Hud.Open && notes[0].Key <= clock) { var s = notes[0].Value; notes.RemoveAt(0); quiet = Long(s); Hud.Note(s, quiet); quiet -= .4f; }
            if ((news -= dt) < 0) { news = 4; for (int i = 0; i < ClassQuests.Many; i++) if (ClassQuests.May(i) && ClassQuests.Mine != null && Quests.Me != null && ClassQuests.Mine[i].on == 0 && told.Add(Bag.Class + i)) Menus.Say(ClassQuests.Entry(Bag.Class, i).q.g + " has work that only you can do"); }
            if (Always != null) Always(P, dt); if (Game.Now != Mode.City || Cave.On || Inside.On || Inside.Auto || Duel.On || P.down) return; spot = null; float best = 1e9f;
            foreach (var id in Ids) { var q = Quests.Get(id); if (q == null || q.on != 1) continue; int part = q.part; for (int i = 0; i < q.goals.Length; i++) { var p = Of(q, i); if (p != null) Step(q, i, p, P, dt, ref best); var now = Quests.Get(id); if (now == null || now.on != 1 || now.part != part) break; } }
            // doors, counters and people come first
            if (spot != null && Wild.Here == null && !Steed.Riding && !Hud.Open && !Asking) Wild.Here = spot;
        }
        static bool Asking { get { return asked; } }
        static void Offer(GoalD o, float r, string say, Action go, ref float best) { float d = Far(o); if (d > r || d >= best) return; best = d; spot = new Spot { p = new Vector3(o.x, 0, o.z), r = r, say = say, go = go }; }
        static Vector3 On(float x, float z) { return new Vector3(x, Wild.Y(x, z), z); }
        static readonly Color Gold = new Color(1, .82f, .42f), Glim = new Color(.62f, .90f, 1);

        static void Step(Quest q, int i, ClassQuests.PlayD p, Hero P, float dt, ref float best)
        {
            if (!Quests.Due(q, i)) return; if (More != null && More(q, i, p, P, dt, ref best)) return; var o = q.goals[i]; bool done = q.have[i] >= o.n; string key = q.id + "/" + q.part + "/" + i; float far = Far(o);
            switch (p.how)
            {
                case "use":
                    if (done) { if (p.t > 0) { float t; if (!since.TryGetValue(key, out t) || t > clock) since[key] = t = clock; if (clock - t > p.t) { q.have[i] = 0; since.Remove(key); Fx.Burst(On(o.x, o.z) + Vector3.up * 1.4f, 16, Gold, 3); Note(p.no); Sfx.Play("whoosh", .4f); } } return; }
                    if (!Hour(o)) return; if (puff < 0 && far < 45) { puff = .28f; for (int k = 0; k < q.goals.Length; k++) { var u = Of(q, k); if (u == null || u.how != "use" || q.have[k] >= q.goals[k].n) continue; var g = q.goals[k]; Fx.Bits(On(g.x, g.z) + Vector3.up * (u.t > 0 ? 1.5f : .5f), u.t > 0 ? 7 : 3, Gold, .7f, -.6f, 1.1f, .045f); } }
                    Offer(o, p.r > 0 ? p.r : 3, p.press, () => Use(q.id, q.part, i), ref best); return;
                case "ask": if (!done && Hour(o)) { if (puff < 0 && far < 45) { puff = .28f; Fx.Bits(On(o.x, o.z) + Vector3.up * .5f, 3, Gold, .7f, -.6f, 1.1f, .045f); } if (asked) { if (wait <= 0 && far < 12 && !Hud.Open) Ask(q.id, q.part, i); else if (far >= 12) asked = false; } else Offer(o, p.r > 0 ? p.r : 3.5f, p.press, () => { asked = true; wait = 0; }, ref best); } return;
                case "still":
                    if (done || far > 9 || q.have[i] == 0 && !Hour(o) || Hud.Open) return; var go = P.velocity; go.y = 0; float s; since.TryGetValue(key, out s); if (go.magnitude < .4f && !Steed.Riding) s += dt; /* still means still */ if (s < 1) { since[key] = s; } else { since[key] = s - 1; int h = q.have[i], n = p.lines.Length; Quests.Do(o.e, o.w[0]); int step = o.n / n; if (h % step == Mathf.Min(8, step - 1) && h / step < n) { Note(p.lines[h / step]); Sfx.Play("strap", .25f, .7f); } if (h % 3 == 0) Fx.Bits(On(o.x, o.z) + Vector3.up * 1.6f, 4, new Color(.93f, .88f, 1), .5f, -.4f, 1.6f, .05f); }
                    if (q.have[i] > 9 && q.have[i] < o.n) Offer(o, 9, p.press, () => { var now = Quests.Get(q.id); if (now == null || now.on != 1 || now.part != q.part) return; now.have[i] = 0; since[key] = -4; Note(p.no); Sfx.Play("heal", .4f, .7f); }, ref best); return;
                case "copy":
                    if (done || far > 13 || Hud.Open) return; cue -= dt; if (!shown) { if (cue < 0 && notes.Count == 0) { shown = true; if (Shown != null) Shown(q, p.moves[q.have[i]]); cue = p.moves[q.have[i]] == "" ? 7 : p.t; Hud.Note(p.lines[q.have[i]], cue - .3f); quiet = 1.5f; Fx.Ring(On(o.x, o.z) + Vector3.up * .1f, .6f, 1.4f, Glim, .4f, .8f); } return; }
                    if (cue > 0) return; shown = false; cue = 2.6f; if (p.moves[q.have[i]] == "") Quests.Do(o.e, o.w[0]); else Note(p.no); return;
                case "ring": if (!done && far < 45) Ring(q, i, p, o, P, dt); return;
                case "run":
                    if (done) return; int at_ = q.have[i]; float X = p.pts[at_ * 2], Z = p.pts[at_ * 2 + 1]; o.x = X; o.z = Z; /* the star on the compass goes on with it */ var c = On(X, Z); if (puff < 0 && Far(o) < 90) { puff = .12f; Fx.Bits(c + Vector3.up * 1.3f, 6, Glim, 1.5f, -.5f, .9f, .06f); }
                    if (Far(o) < (p.r > 0 ? p.r : 5) && !Steed.Riding) { Fx.Burst(c + Vector3.up * 1.3f, 22, Glim, 5); Sfx.Play("level", .3f, 1.3f); Hud.Note(p.lines[Mathf.Min(at_, p.lines.Length - 1)], 2.4f); quiet = 1; Quests.Do(o.e, o.w[0]); } return;
            }
        }
        // E at a thing. With an order, a wrong one puts all of them back
        static void Use(string id, int part, int i)
        {
            var q = Quests.Get(id); if (q == null || q.on != 1 || q.part != part || q.have[i] >= q.goals[i].n) return; var p = Of(q, i); var o = q.goals[i]; if (p == null) return;
            if (p.order > 0) { int next = 1; for (int k = 0; k < q.goals.Length; k++) { var u = Of(q, k); if (u != null && u.order > 0 && q.have[k] >= q.goals[k].n) next++; } if (p.order != next) { for (int k = 0; k < q.goals.Length; k++) { var u = Of(q, k); if (u != null && u.order > 0) q.have[k] = 0; } Note(p.no); Sfx.Play("cork", .6f, .8f); Quests.Save(); return; } }
            var lacks = Quests.Lacks(o); if (lacks != "") { Note("You still need " + lacks); return; } Quests.Paid(o); since[id + "/" + part + "/" + i] = clock; Fx.Burst(On(o.x, o.z) + Vector3.up, 14, Gold, 3); Sfx.Play("pick", .6f); Quests.Do(o.e, o.w[0]);
        }
        // one question after the other, by Y and N
        static void Ask(string id, int part, int i)
        {
            if (wait > 0) return; wait = 45; /* should something else take its place on the screen, it is asked once more */ var q = Quests.Get(id); var p = Of(q, i); var a = p.asks[Mathf.Min(q.have[i], p.asks.Length - 1)]; Action<bool> say = yes => { wait = 45; var now = Quests.Get(id); if (now == null || now.on != 1 || now.part != part) { asked = false; return; } bool ok = yes == a.yes; string s = ok ? a.right : a.wrong; Note(s); wait = Long(s) + .4f; Sfx.Play(ok ? "pick" : "cork", .5f); if (ok) { bool end = now.have[i] + 1 >= now.goals[i].n; Quests.Do(now.goals[i].e, now.goals[i].w[0]); if (end) asked = false; } };
            Menus.Question(a.h, a.t, () => say(true), () => say(false));
        }
        // somebody nobody sees runs in a ring. From behind there is no catching them, and they hop round whoever stands still
        static void Ring(Quest q, int i, ClassQuests.PlayD p, GoalD o, Hero P, float dt)
        {
            ang += turn * p.t / p.r * dt; var at_ = On(p.pts[0] + Mathf.Sin(ang) * p.r, p.pts[1] + Mathf.Cos(ang) * p.r); var dir = new Vector3(Mathf.Cos(ang), 0, -Mathf.Sin(ang)) * turn; if (puff < 0) { puff = .07f; Fx.Dust(at_, 3, 2.4f, 1); Fx.Bits(at_ + Vector3.up * .3f, 3, new Color(.80f, .72f, .45f), 2, 7, .5f, .04f); }
            if (rest > 0) return; var d = at_ - P.pos; d.y = 0; if (d.magnitude > 2.3f) return; var v = P.velocity; v.y = 0; if (v.magnitude < 1.5f || Steed.Riding || Vector3.Dot(v.normalized, dir) > -.3f) { if (tease <= 0) { tease = 7; Note(p.no); } rest = .8f; return; }
            rest = 2.2f; turn = -turn; Fx.Burst(at_ + Vector3.up * .8f, 24, new Color(.86f, .74f, .5f), 6); Fx.Dust(at_, 12, 4); Sfx.Play("cloth", .6f, 1.2f); Note(p.lines[Mathf.Min(q.have[i], p.lines.Length - 1)]); Quests.Do(o.e, o.w[0]);
        }
    }
}
