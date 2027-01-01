// The helpers of the team as people of the city, with their names over their heads. Who is at work just now walks about the square and works, who is not rests: on a bench, by the fountain, dozing, reading, talking to a neighbour.
// What they are doing comes from CrewNews, their places and poses from CrewPlaces. They start by themselves. Out of the city, in a photo run or a test there are none of them. They can neither be fought nor hurt.
// They carry boxes, sweep and more. Who has finished something walks to Bebo and says so, and she goes to look at it (the visits, below).
// Who builds a house stands at that house and hammers at its wall: which one it is stands in SpireData/works.txt, or newer in the file, and the places are in SpireData/worksites.txt.
// A new helper needs nothing here: whoever stands in the file under an unknown id gets a plain look. For a look of their own, add a line to Known.
using System;
using System.Collections.Generic;
using UnityEngine;

namespace SpireTest
{
    public class CrewFolk : MonoBehaviour
    {
        // ---- who they are ----
        class Kind { public string id, name, job, gown; public PersonLook look; public CrewSpot[] work; public int seat, sits; public float pace = 1.25f; public string[] busy, idle; }
        // seat: a place of CrewPlaces.Seats, -1 by the water. sits: 0 looks about, 1 dozes, 2 reads, 3 talks to the neighbour
        static Kind[] known; static Kind[] Known
        {
            get
            {
                return known ?? (known = new[] {
                    new Kind { id = "jerry-jr", name = "Jerry Jr", job = "Lead worker", gown = "blade2", look = Person_(false, 0, "mwind", "#c04430", "", "#f3b89c", "#3fa468", "age=10 height=10 weight=-20"), work = CrewPlaces.Jerry, seat = -1, pace = 2.7f,
                        busy = new[] { "Walk with me, I am on my way to the next one.", "Seven people, one list. I make sure nobody does the same thing twice." }, idle = new[] { "Everything on the list is ticked off. I looked twice.", "I am having a rest by the water. It is louder than I thought.", "Got an idea for the game? Tell Owen or Dalton and it lands on my list." } },
                    new Kind { id = "jimmy", name = "Jimmy", job = "Animations", gown = "blade3", look = Person_(false, 3, "mtail", "#231c2a", "", "#dc9a78", "#c98a2b", "age=14 height=25 muscle=35 shoulders=15"), work = CrewPlaces.Jimmy, seat = 0, sits = 3,
                        busy = new[] { "Watch the back foot. If the foot lies, the whole blow lies.", "Once more from the start. It has to look easy, and that is the hard part." }, idle = new[] { "Even my shadow is sitting down today.", "Abel says a spark needs no footwork. We are still talking about that." } },
                    new Kind { id = "terry", name = "Terry", job = "Clothing, bugs and buildings", gown = "brawl2|brawl2", look = Person_(false, 5, "mbun", "#8a5230", "", "#b87552", "#3fa468", "age=44 height=-10 weight=30 muscle=30"), work = CrewPlaces.Terry, seat = 4, sits = 1,
                        busy = new[] { "Measure twice, cut once. With walls it is the same.", "A seam, a door, a bug: whatever does not sit straight comes to me." }, idle = new[] { "Mm? I was only resting my eyes.", "Nothing crooked in sight. I can sit." } },
                    new Kind { id = "bebo", name = "Bebo", job = "Tests and criticism", gown = "wizard4|wizard4", look = Person_(true, 4, "bob", "#efeaf6", "#3d7fb8", "#ffd9cd", "#7d55c7", "age=30 height=5"), work = CrewPlaces.Bebo, seat = 3, sits = 0,
                        busy = new[] { "I have walked round it three times. There is a gap. There is always a gap.", "I only write down what I can see twice." }, idle = new[] { "This bench? Solid. A little short on one side.", "I am not testing anything. I am only looking. Closely." } },
                    new Kind { id = "billy", name = "Billy", job = "Quests and lore", gown = "wizard3|wizard3", look = Person_(false, 7, "mpart", "#8f8c9a", "", "#ffcdc0", "#8a5a3c", "age=66 weight=15"), work = CrewPlaces.Billy, seat = 2, sits = 2,
                        busy = new[] { "People tell you a story if you stand still long enough.", "Every notice on that board was somebody's bad day once." }, idle = new[] { "One more page. I say that on every page.", "Sit down if you like. This chapter is about the island." } },
                    new Kind { id = "abel", name = "Abel", job = "Abilities", gown = "wizard6", look = Person_(true, 1, "wavy", "#ffd36b", "#e8894a", "#8a5239", "#4be07a", "age=18 height=15"), work = CrewPlaces.Abel, seat = 1, sits = 3,
                        busy = new[] { "Stand a little to the left. No reason.", "It should feel good in the hand before it looks good in the air." }, idle = new[] { "No sparks today. My sleeves have to dry.", "Jimmy says I wave my arms too much. I call it spellwork." } },
                    new Kind { id = "gordo", name = "Gordo", job = "Sound and music", gown = "archer2", look = Person_(false, 6, "mlion", "#3a2620", "", "#c98a63", "#8a5a3c", "age=36 height=20 weight=45 muscle=25 shoulders=20"), work = CrewPlaces.Gordo, seat = 5, sits = 0,
                        busy = new[] { "Shh. Hear that? The fountain is a little flat today.", "Every door in this city creaks in its own key. I am writing them all down." }, idle = new[] { "Quiet is a sound too. I am enjoying it.", "Terry snores in three quarter time. I may use it." } },
                    new Kind { id = "tilda", name = "Tilda", job = "Buildings", gown = "tunic", look = Person_(true, 2, "braid", "#a5563a", "", "#e8b595", "#4c7fb0", "age=34 height=8 muscle=25 weight=8"), work = CrewPlaces.Tilda, seat = 6, sits = 0,
                        busy = new[] { "Mind the nails. I have counted them, and I want them all back.", "If the window is on the outside, it is on the inside too. That is my whole secret." }, idle = new[] { "My ears still hear hammering. Lovely, really.", "Good walls in this city. A few of them are mine." } } });
            }
        }
        static PersonLook Person_(bool fem, int face, string hair, string colour, string tip, string skin, string eyes, string more) { var l = new PersonLook(fem); FaceLook.Of(fem)[face].Put(l); l.hair = hair; l.hairColor = colour; l.tipColor = tip; l.browColor = ""; l.skin = skin; l.eyeColor = eyes; l.makeup = fem ? 1 : 0; foreach (var s in more.Split(' ')) { var q = s.Split('='); l[q[0]] = int.Parse(q[1]); } return l; }
        // somebody nobody has made a look for: thought up from the id, always the same, in plain clothes. n counts them from 0
        static readonly string[] anyBusy = { "New here, but I have found the tools already." }, anyIdle = { "Just resting my feet for a while.", "A good square to sit in, this one." };
        static Kind Plain(string id, int n)
        {
            int h = 17; foreach (char c in id) h = h * 31 + c; var R = new System.Random(h); const bool fem = false; /* Owen, 29 December: Abel and Bebo are women, everyone else is a man */ var hair = new[] { "short", "layer", "mside", "mpart", "mwave", "mback" };
            var l = Person_(fem, R.Next(8), hair[R.Next(hair.Length)], People.Hairs[R.Next(9)], "", People.Skins[R.Next(People.Skins.Length)], People.Eyes[R.Next(7)], "age=" + (10 + R.Next(50)) + " height=" + (R.Next(60) - 30)); int m = CrewPlaces.Any.Length;
            return new Kind { id = id, name = id, job = "", gown = "tunic", look = l, seat = 7 + n % 5, sits = 3, work = new[] { CrewPlaces.Any[n % m], CrewPlaces.Any[(n + 3) % m], CrewPlaces.Any[(n + 6) % m] }, busy = anyBusy, idle = anyIdle };
        }

        // ---- one of them ----
        enum Ph { Stands, Walks, Down, Sits, Up }
        class One
        {
            public Kind k; public int i, at, step, said, fails; public string name, under = "", now = ""; public bool says, soon; public int label = -1; public Rig rig; public Ph ph; public Vector2 p, drawn; public float yaw, sp, t, seed, talk, stuck, pass; public readonly List<Vector2> way = new List<Vector2>(40); public Spot spot;
            public GameObject[] things; public string line = ""; public float on; /* how far the hammer has come up since one stands at the wall */ public float until, lw, lh; public bool open; public Vector3 head; public float far = 1e9f; public bool near; /* one of the few who may stand there just now (Crowd) */
            // boxes: what belongs to them, which one is in their arms, how far they are bent, and how long they still stand
            public Load load; public Box box; public float bend, low, hold; /// after a visit: a rest, whatever the file says
            public float pause; /// taking part in a visit: where one stands for it. 0 none, 1 says something, 2 listens, 3 waits for a turn
            public int visit; public bool speaks; public readonly CrewSpot own = new CrewSpot(0, 0, 0, 0, CrewAct.Look, 1e9f); public readonly List<CrewSpot> looks = new List<CrewSpot>(); /* what Bebo still has to look at */ public float shown = 1, peek; public bool seen = true;
            public bool works { get { return says && pause <= 0; } }
            /* the house one works at, and the trestle there */ public CrewSite site; public GameObject trestle; public float beat = -1; public CrewPlaces.Blow blow; public CrewSpot[] Jobs { get { return site != null ? site.jobs : k.work; } }
            CrewSpot Work { get { var w = Jobs[at % Jobs.Length]; return w.haul >= 0 && load != null ? load.h.stand[load.from] : w; } }
            /// a box is always brought to its place first; then the visit, then something to look at, then the day's work
            public CrewSpot Spot_ { get { return box != null ? load.h.stand[1 - load.from] : visit > 0 ? own : looks.Count > 0 ? looks[0] : works ? Work : CrewPlaces.Water; } }
            public bool Daily { get { return box == null && visit == 0 && looks.Count == 0 && works; } } public bool Sit { get { return box == null && visit == 0 && looks.Count == 0 && !works && k.seat >= 0; } } public bool Seated { get { return ph == Ph.Sits || ph == Ph.Down || ph == Ph.Up; } }
        }
        class Box { public GameObject g; public int pile, slot; public One by; public float w, turn; }
        class Load { public CrewHaul h; public int from; public Box[] boxes; public GameObject cart; public int Count(int pile) { int n = 0; foreach (var b in boxes) if (b.by == null && b.pile == pile) n++; return n; } public Box Top(int pile) { Box t = null; foreach (var b in boxes) if (b.by == null && b.pile == pile && (t == null || b.slot > t.slot)) t = b; return t; } }
        static readonly List<One> all = new List<One>(); static readonly float[] q = new float[29]; static float wait, look; static int turn = -1; static bool fresh, dirty = true; static Game whose; static CrewFolk I; CrewNames names;
        /// 0 as the file says, 1 all at work, -1 all at rest (menu Spire, in the editor)
        public static int Try; /// a photo run may want them on its pictures. The file is not read there all the same
        public static bool Show;
        /// the helpers are in the game only when somebody wants them (Owen, 30 December): dev menu, page Agents. Bebo's walk through the quests goes with it
        public static bool Wanted { get { if (shown < 0) shown = PlayerPrefs.GetInt("spire.dev.crew", 0); return shown == 1; } set { shown = value ? 1 : 0; PlayerPrefs.SetInt("spire.dev.crew", shown); PlayerPrefs.Save(); } } static int shown = -1;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void Reset() { all.Clear(); known = null; turn = -1; fresh = false; dirty = true; whose = null; I = null; owed.Clear(); cur = null; Try = 0; Show = false; shown = -1; meshes = null; board = null; clips = null; opening = null; CrewPlaces.Stands.Clear(); CrewPlaces.Open = null; }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)] static void Begin() { if (I || Application.isBatchMode) return; var g = new GameObject("Crew"); DontDestroyOnLoad(g); I = g.AddComponent<CrewFolk>(); I.names = g.AddComponent<CrewNames>(); I.names.enabled = false; }
        static bool Robot { get { return In.Robot || Application.isBatchMode || Time.captureDeltaTime > 0; } }
        // on the streets, not in one of the rooms
        static bool Street { get { return !Inside.On; } }

        void LateUpdate()
        {
            var G = Game.I; var H = G ? G.hero : null; if (whose != G) { Clear(); whose = G; } bool city = H != null && Game.Now == Mode.City && !Cave.On && new Vector2(H.pos.x, H.pos.z).magnitude < 90 && (Robot ? Show : Wanted); if (!city) { if (all.Count > 0 || names.enabled) Clear(); return; }
            if (!Robot && !Isle.Outside(H.pos)) CrewNews.Tick(); if ((look -= Time.unscaledDeltaTime) < 0) { look = 1; Listen(); } if (all.Count == 0) return; if (!Street) { foreach (var o in all) { if (o.rig != null && o.rig.root && o.rig.root.gameObject.activeSelf) o.rig.root.gameObject.SetActive(false); Boxed(o, false); if (o.trestle && o.trestle.activeSelf) o.trestle.SetActive(false); } names.enabled = false; if (board) board.SetActive(false); return; }
            float dt = Mathf.Min(Time.deltaTime, .05f); wait -= Time.unscaledDeltaTime; bool any = false; float best = 2.4f; One who = null; planned = false; Clips(); Crowd(H); Visits(dt);
            foreach (var o in all) { Tick(o, H, dt); if (o.rig == null || o.soon) continue; any = true; float d = o.far; if (d < best && !(cur != null && cur.stage > 0 && (o == cur.who || o == cur.host))) { best = d; who = o; } } names.enabled = any; if (board && !board.activeSelf) board.SetActive(true);
            // whoever gives quests, a door or a counter comes first
            if (who != null && Wild.Here == null && !Steed.Riding && !H.down && !Inside.Auto && !Hud.Open) { who.spot.p = new Vector3(who.drawn.x, 0, who.drawn.y); Wild.Here = who.spot; }
        }
        void OnDestroy() { Clear(); CrewNews.Drop(); if (I == this) I = null; }
        void OnApplicationQuit() { Clear(); CrewNews.Drop(); }

        // ---- what the file says ----
        static void Listen()
        {
            var l = Robot ? null : CrewNews.Now; if (l != null != fresh || CrewNews.Turn != turn) { fresh = l != null; turn = CrewNews.Turn; dirty = true; } if (all.Count == 0) { dirty = true; Rules(); } if (!dirty && tried == Try) return; dirty = false; tried = Try;
            foreach (var k in Known) if (Find(k.id) == null) Add(k); int plain = 0; foreach (var o in all) if (Array.IndexOf(Known, o.k) < 0) plain++;
            if (l != null)
            {
                foreach (var s in l) if (Find(s.id) == null && all.Count < CrewNews.Most) Add(Plain(s.id, plain++));
                // one who is no longer in the file and has no look of their own goes
                for (int i = all.Count - 1; i >= 0; i--) if (Array.IndexOf(Known, all[i].k) < 0 && !l.Exists(s => s.id == all[i].k.id)) { Away(all[i]); all.RemoveAt(i); }
            }
            foreach (var o in all) { var s = l == null ? null : l.Find(e => e.id == o.k.id); if (s != null) { o.name = s.name; if (s.job != "") o.k.job = s.job; if (CrewNews.Finished(s.id, s.finished, DateTimeOffset.UtcNow.ToUnixTimeMilliseconds())) Owe(s.id, s.finished); } int at = s != null && s.works > -2 ? s.works : CrewPlaces.WorksAt(o.k.id); var site = at < 0 ? null : CrewPlaces.SiteOf(at); if (site != o.site) { o.site = site; o.at = 0; if (o.trestle) Destroy(o.trestle); o.trestle = null; } /* no news: then what the game was made with */ o.says = Try > 0 || Try == 0 && (s != null ? s.working : l == null && site != null); o.now = s != null && s.working && s.now != "" ? s.now : ""; o.label = -1; o.spot.say = "Talk to " + o.name; }
        }
        static int tried; static One Find(string id) { foreach (var o in all) if (o.k.id == id) return o; return null; }
        static void Add(Kind k) { int i = 0; while (all.Exists(e => e.i == i)) i++; var o = new One { k = k, i = i, name = k.name, seed = i * 1.37f + .4f, soon = true }; o.spot = new Spot { r = 2.4f, say = "Talk to " + k.name, go = () => Speak(o) }; all.Add(o); }
        // the same rules that hold for the hero, and the people who always stand in one place
        static void Rules()
        {
            CrewPlaces.Open = (x, z) => { var a = new Vector3(x, 0, z); var b = a; Game.I.Keep(ref b); return (b - a).sqrMagnitude < 1e-5f; }; CrewPlaces.Stands.Clear();
            Strollers.Each((n, fem, W, L, a, x, z) => { if (W == null) CrewPlaces.Stands.Add(new Vector3(x, z, .75f)); }); if (Menus.On) { MD.Load(); foreach (var g in MD.F.givers) { var p = Giver.Place(g); CrewPlaces.Stands.Add(new Vector3(p.x, p.z, 1.1f)); } }
        }
        // the line under the name
        static void Label(One o) { int l = o.visit == 1 || o.visit == 3 ? 2 : o.works ? 1 : 0; if (l == o.label) return; o.label = l; o.under = (o.k.job == "" ? "" : o.k.job + ", ") + (l == 2 ? "ready for review" : l == 1 ? o.site != null ? "at work on " + o.site.n : "working" : "resting"); }

        // ---- a visit: who has finished something tells Bebo, and Bebo herself tells Jerry Jr. One after the other ----
        class Debt { public string id; public long at; public float since; } static readonly List<Debt> owed = new List<Debt>();
        class Visit { public One who, host; public int stage; public float t, all; public Debt d; } static Visit cur; static int saidA, saidB;
        static readonly string[] ready = { "Ready for review!", "It is done. Do you want to have a look?", "Finished! Be honest. Gentle, but honest.", "I think this one is good. Ready when you are." }, answer = { "Good. I will get my notes.", "Already? Then I will look twice.", "On my way. Nobody touch anything.", "Nice work. Let me walk round it once or thrice." };
        static readonly string[] readyB = { "My review is done. It can go on the list.", "All looked at, twice. Here are my notes.", "Done. Three small things and one big smile." }, answerB = { "Straight onto the list. Thank you!", "Good eye. I will pass it on.", "Then we are one step further. Well done!" };
        static void Owe(string id, long at) { if (owed.Exists(e => e.id == id)) return; int i = 0; while (i < owed.Count && owed[i].at <= at) i++; owed.Insert(i, new Debt { id = id, at = at, since = Time.unscaledTime }); }
        static One Host(string id) { return Find(id == "bebo" ? "jerry-jr" : "bebo"); }
        static bool Here(One o) { return o != null && o.rig != null && !o.soon; } static bool There(One o) { return o.ph == Ph.Stands && (o.own.p - o.p).sqrMagnitude < .05f && o.box == null; }
        static void Say(One o, string s, float secs) { o.line = s; o.lw = 0; o.until = Time.unscaledTime + secs; }
        // nobody of the crew stands there or is about to
        static One asks; static readonly Func<Vector2, bool> occupied = p => { foreach (var e in all) if (e != asks && e.rig != null && ((e.p - p).sqrMagnitude < .8f || e.visit > 0 && (e.own.p - p).sqrMagnitude < .8f)) return true; return false; };
        static void End(bool over) { if (cur == null) return; cur.who.visit = cur.host.visit = 0; cur.who.speaks = cur.host.speaks = false; if (over) owed.Remove(cur.d); foreach (var o in all) if (o.visit == 3) o.visit = 0; cur = null; }
        static void Visits(float dt)
        {
            if (owed.Count == 0 && cur == null) return;
            if (cur == null)
            {
                for (int i = 0; i < owed.Count; i++)
                {
                    var d = owed[i]; if (Time.unscaledTime - d.since > 1800) { owed.RemoveAt(i--); continue; } One w = Find(d.id), h = Host(d.id); if (!Here(w) || !Here(h) || w.box != null || h.box != null || w.talk > 0 || h.talk > 0) continue;
                    // she stays where she is, or gets up, or goes on to where she was going
                    h.own.p = h.Seated ? CrewPlaces.Seats[h.k.seat].front : h.ph == Ph.Walks && h.way.Count > 0 ? h.way[h.way.Count - 1] : h.p; asks = w; Vector2 at; if (!CrewPlaces.Beside(h.own.p, w.p, 1.15f, occupied, out at)) { d.since -= 300 * dt; continue; } w.own.p = at; w.own.to = h.own.p; h.own.to = at; w.visit = 1; h.visit = 2; cur = new Visit { who = w, host = h, d = d }; break;
                }
                if (cur == null) return;
            }
            var a = cur.who; var b = cur.host; if (!Here(a) || !Here(b)) { End(false); return; } cur.all += dt; if (cur.all > 90) { End(true); return; } b.own.to = a.drawn; a.own.to = b.drawn;
            // the others who have something to tell stand a little way off
            if (cur.stage == 0 || cur.stage == 1) foreach (var d in owed) { if (d == cur.d) continue; var w = Find(d.id); if (!Here(w) || w == b || w.visit != 0 || w.box != null || Host(d.id) != b) continue; asks = w; Vector2 at; if (CrewPlaces.Beside(b.own.p, w.p, 2.7f, occupied, out at)) { w.own.p = at; w.own.to = b.own.p; w.visit = 3; } }
            if (cur.stage == 0) { if (There(a) && There(b)) { cur.stage = 1; cur.t = 0; } return; } cur.t += dt; bool mine = b.k.id != "bebo"; float t = cur.t;
            if (cur.stage == 1 && t > .7f) { cur.stage = 2; var l = mine ? readyB : ready; Say(a, l[saidA++ % l.Length], 3.6f); a.speaks = true; } else if (cur.stage == 2 && t > 4.2f) { cur.stage = 3; var l = mine ? answerB : answer; Say(b, l[saidB++ % l.Length], 3.8f); a.speaks = false; b.speaks = true; }
            else if (cur.stage == 3 && t > 8.1f) { a.pause = 45; if (!mine && !b.looks.Exists(e => (e.p - Shown(a).p).sqrMagnitude < .1f)) b.looks.Add(Shown(a)); a.t = b.t = 0; End(true); }
        }
        // something of theirs to look at: the place of their first work
        static CrewSpot Shown(One o) { return o.k.work[0]; }

        // ---- every picture ----
        static bool planned;
        // A person is a costly thing to draw, so only the nearest few of the crew stand there at a time (Owen, 30 December: they cost too many pictures a second). Whoever stands there already keeps the place until somebody is clearly nearer,
        // and nobody goes while one looks at them from close by
        const int Most = 4; const float Reach = 30; static int out_; static float sorted_; static readonly List<One> line_ = new List<One>();
        static void Crowd(Hero H)
        {
            out_ = 0; foreach (var o in all) if (o.rig != null) out_++; if ((sorted_ -= Time.unscaledDeltaTime) > 0) return; sorted_ = .4f; line_.Clear();
            foreach (var o in all) { o.near = false; if (BeboWalk.Out && o.k.id == "bebo") continue; var at = o.rig == null ? Home(o) : o.drawn; o.far = new Vector2(at.x - H.pos.x, at.y - H.pos.z).magnitude; if (o.far < Reach + (o.rig != null ? 6 : 0)) line_.Add(o); }
            line_.Sort((a, b) => (a.far - (a.rig != null ? 5 : 0)).CompareTo(b.far - (b.rig != null ? 5 : 0))); for (int i = 0; i < line_.Count && i < Most; i++) line_[i].near = true;
        }
        static bool OnScreen(Vector2 p) { var c = Cam.C; if (!c) return false; var v = c.WorldToViewportPoint(new Vector3(p.x, 1, p.y)); return v.z > 0 && v.x > -.1f && v.x < 1.1f && v.y > -.2f && v.y < 1.2f; }
        static void Tick(One o, Hero H, float dt)
        {
            if (BeboWalk.Out && o.k.id == "bebo") { if (o.rig != null) Away(o); return; } // she is out on her rounds (BeboWalk.cs, dev only)
            var at = o.rig == null ? Home(o) : o.drawn; float D = new Vector2(at.x - H.pos.x, at.y - H.pos.z).magnitude; o.far = D;
            if (o.rig == null) { if (o.near && wait <= 0 && out_ < Most && Ready(o.k)) { wait = .35f; Make(o); } return; } if (!o.rig.root || !o.near && (D > 18 || !OnScreen(o.drawn))) { Away(o); return; }
            o.soon = o.rig.Fitting(); var g = o.rig.root.gameObject; if (o.soon) { if (g.activeSelf) g.SetActive(false); return; } if (!g.activeSelf) { g.SetActive(true); o.rig.Still(); Boxed(o, true); }
            o.t += dt; o.pause = Mathf.Max(0, o.pause - dt); Label(o); Peek(o, dt); o.talk = Mathf.Max(0, o.talk - dt); if (D > 7) o.talk = 0; Move(o, H, dt); if (o.rig != null) { Trestle(o, H); Hold(o, H, dt); Stack(o, dt); Aside(o, H); }
        }
        /// one of them once more, for somewhere else than the city, and the board to write on (BeboWalk.cs)
        public static Rig Likeness(string id) { var k = Array.Find(Known, e => e.id == id); if (k == null || !Ready(k)) return null; var r = new Rig("crew out " + id, 1, 1, Person.Rest); r.Gown = k.gown; r.Who = () => k.look; r.WearSoon("healer", k.look.female, Looks.Fresh("healer", k.look.female), null); r.Armed(false); r.cls = "healer"; Array.Copy(Person.Rest, r.cur, 29); return r; }
        public static GameObject Clipboard(Transform up) { var g = Thing(0, up); var f = g.GetComponent<MeshFilter>(); f.sharedMesh = Instantiate(f.sharedMesh); g.SetActive(false); return g; }
        // planks on a trestle and the box of tools, by the house one works at. The hero walks round them
        static void Trestle(One o, Hero H)
        {
            if (o.site == null || o.site.prop.w < .5f) return; var p = new Vector3(o.site.prop.x, 0, o.site.prop.y); if (!o.trestle) { o.trestle = Thing(10, null); o.trestle.transform.SetPositionAndRotation(p, Quaternion.Euler(0, o.site.prop.z, 0)); } if (!o.trestle.activeSelf) o.trestle.SetActive(true);
            if (Steed.Riding || H.height > 1.2f) return; var t = o.trestle.transform; var q = t.InverseTransformPoint(new Vector3(H.pos.x, 0, H.pos.z)); float dx = .95f - Mathf.Abs(q.x), dz = .55f - Mathf.Abs(q.z); if (dx <= 0 || dz <= 0) return; if (dx < dz) q.x += q.x < 0 ? -dx : dx; else q.z += dz; /* always towards the street, never into the wall */ var w = t.TransformPoint(q); H.pos.x = w.x; H.pos.z = w.z;
        }
        static Vector2 Home(One o) { return o.Sit ? CrewPlaces.Seats[o.k.seat].p : o.Spot_.p; }
        static bool Ready(Kind k) { int b = k.gown.IndexOf('|'); return WearData.Warm(b < 0 ? k.gown : k.gown.Substring(0, b), k.look.female); }
        static void Make(One o)
        {
            var k = o.k; var r = new Rig("crew " + k.id, 1, 1, Person.Rest); r.Gown = k.gown; r.Who = () => k.look; var R = new System.Random(o.i * 7 + 3); r.WearSoon("healer", k.look.female, Looks.Fresh("healer", k.look.female), k.gown == "tunic" ? Garb.Pick(R, k.look.female, null) : null); r.Armed(false); r.cls = "healer"; Array.Copy(Person.Rest, r.cur, 29); o.rig = r; o.soon = true; o.way.Clear(); o.sp = 0; o.t = 0; o.talk = 0; o.until = 0; o.visit = 0; o.looks.Clear(); o.hold = o.bend = 0; Boxes(o);
            // they are simply there, wherever they belong at this moment
            if (o.Sit) { o.ph = Ph.Sits; o.p = CrewPlaces.Seats[k.seat].p; o.yaw = CrewPlaces.Seats[k.seat].yaw; } else { o.ph = Ph.Stands; if (o.works) for (int n = 0; n < o.Jobs.Length && Taken(o, o.Jobs[o.at % o.Jobs.Length].p); n++) o.at++; o.p = o.Spot_.p; o.yaw = Toward(o.p, o.Spot_.to); } o.drawn = o.p; Things(o);
        }
        static float Toward(Vector2 a, Vector2 b) { return Mathf.Atan2(b.x - a.x, b.y - a.y); }
        static void Turn_(One o, float to, float k, float dt) { o.yaw += Mathf.DeltaAngle(o.yaw * Mathf.Rad2Deg, to * Mathf.Rad2Deg) * Mathf.Deg2Rad * (1 - Mathf.Exp(-k * dt)); }
        static bool Taken(One o, Vector2 p) { foreach (var e in all) if (e != o && e.rig != null) { if ((e.p - p).sqrMagnitude < 1.1f) return true; if (e.ph == Ph.Walks && e.way.Count > 0 && (e.way[e.way.Count - 1] - p).sqrMagnitude < 1.1f) return true; } return false; }
        // off to where one belongs. One way a picture is worked out, not more
        static void Go(One o, Vector2 to) { if (planned || o.pass > 0 && o.fails > 0) return; planned = true; if (CrewPlaces.Way(o.p, to, o.i, o.way)) { o.ph = Ph.Walks; o.step = 0; o.stuck = 0; o.t = 0; o.fails = 0; return; } /* there is no way: never through a wall. Another try in a second, and after three of them they are taken away and stand anew where they belong */ o.ph = Ph.Stands; o.t = 0; o.at++; o.pass = 1; if (++o.fails > 3) { o.fails = 0; o.pass = 0; Away(o); } }
        static void Move(One o, Hero H, float dt)
        {
            var k = o.k; bool sit = o.Sit; var seat = k.seat >= 0 ? CrewPlaces.Seats[k.seat] : null; float want = 0; o.pass -= dt; o.bend = 0;
            switch (o.ph)
            {
                case Ph.Stands:
                    {
                        if (o.hold > 0) { o.hold -= dt; o.bend = Mathf.Sin(Mathf.Clamp01((o.t - .5f) / 1.2f) * Mathf.PI); break; } if (o.talk > 0) { if (o.box != null || o.Spot_.act == CrewAct.Haul) o.t = 0; Turn_(o, Toward(o.p, new Vector2(H.pos.x, H.pos.z)), 5, dt); break; } if (sit) { Go(o, seat.front); break; } var s = o.Spot_; if ((s.p - o.p).sqrMagnitude > .04f) { if (o.Daily && Taken(o, s.p)) { o.at++; break; } Go(o, s.p); break; } Turn_(o, Toward(o.p, s.to), 4, dt); if (s.act == CrewAct.Haul) { Haul(o, dt); break; } if (o.visit == 0 && o.looks.Count > 0) { if (o.t > 12) { o.looks.RemoveAt(0); o.t = 0; } break; }
                        if (o.Daily && o.t > s.wait + o.i) { o.t = 0; for (int n = 1; n < o.Jobs.Length; n++) if (!Taken(o, o.Jobs[(o.at + n) % o.Jobs.Length].p)) { o.at += n; break; } } break;
                    }
                case Ph.Walks:
                    {
                        // told otherwise on the way: turn round at the next step
                        var end = sit ? seat.front : o.Spot_.p; if ((o.way[o.way.Count - 1] - end).sqrMagnitude > .01f) { Go(o, end); break; }
                        var d = o.way[o.step] - o.p; float m = d.magnitude; if (m < .06f) { if (++o.step < o.way.Count) break; o.ph = sit ? Ph.Down : Ph.Stands; o.t = 0; break; } d /= m;
                        // somebody of the crew is in the way: the one with the smaller number goes first, and nobody waits for ever
                        bool held = false; if (o.pass <= 0) foreach (var e in all) if (e != o && e.rig != null && (e.ph != Ph.Walks || e.i < o.i)) { var v = e.drawn - o.p; float f = v.magnitude; if (f < 1 && Vector2.Dot(v, d) > .45f * f) { held = true; break; } } if (held) { o.stuck += dt; if (o.stuck > 2.5f) { o.stuck = 0; o.pass = 2.5f; } } else o.stuck = 0;
                        if (o.talk > 0) held = true; want = held ? 0 : Mathf.Min(o.box != null ? .95f : o.visit == 1 ? 1.7f : o.Daily ? k.pace : 1.15f, .5f + m * (o.step == o.way.Count - 1 ? 1.6f : 9)); o.sp = Mathf.Lerp(o.sp, want, 1 - Mathf.Exp(-6 * dt)); o.p += d * Mathf.Min(m, o.sp * dt); if (o.talk > 0) Turn_(o, Toward(o.p, new Vector2(H.pos.x, H.pos.z)), 5, dt); else Turn_(o, Mathf.Atan2(d.x, d.y), 7, dt); Place(o, H, dt); return;
                    }
                // turn round, one step back, sit
                case Ph.Down: Turn_(o, seat.yaw, 6, dt); o.p = Vector2.Lerp(seat.front, seat.p, .5f * Mathf.SmoothStep(0, 1, (o.t - .8f) / .8f) + .5f * Mathf.SmoothStep(0, 1, (o.t - 1.6f) / .7f)); if (o.t > 2.4f) { o.ph = Ph.Sits; o.t = 0; } break;
                case Ph.Sits: o.p = seat.p; o.yaw = seat.yaw; if (!sit && o.talk <= 0) { o.ph = Ph.Up; o.t = 0; } break;
                case Ph.Up: o.p = Vector2.Lerp(seat.p, seat.front, Mathf.SmoothStep(0, 1, o.t / 1.3f)); if (o.t > 1.4f) { o.ph = Ph.Stands; o.t = 0; } break;
            }
            if (o.rig == null) return; o.sp = Mathf.Lerp(o.sp, 0, 1 - Mathf.Exp(-6 * dt)); Place(o, H, dt);
        }
        // at a pile: down, take the uppermost box or put it down, up again. When nothing is left there the next time goes the other way
        static void Haul(One o, float dt)
        {
            var L = o.load; if (L == null) { o.at++; return; } bool puts = o.box != null; int pile = puts ? 1 - L.from : L.from; var top = puts ? o.box : L.Top(pile); if (top == null) { L.from = 1 - L.from; o.at++; o.t = 0; return; } int slot = puts ? L.Count(pile) : top.slot; o.low = 1 - Mathf.Clamp01(CrewPlaces.Slot(L.h, pile, slot).y / .9f); o.bend = Mathf.Sin(Mathf.Clamp01((o.t - .5f) / 1.2f) * Mathf.PI); if (o.t < 1.1f) return;
            if (puts) { o.box.by = null; o.box.pile = pile; o.box.slot = slot; o.box = null; if (o.far < 14) Sfx.Play("tick", .35f, .6f, CrewPlaces.Slot(L.h, pile, slot)); } else { top.by = o; o.box = top; } o.hold = .65f;
        }
        static void Boxed(One o, bool on) { if (o.load == null) return; foreach (var b in o.load.boxes) if (b.g && b.g.activeSelf != on) b.g.SetActive(on); if (o.load.cart && o.load.cart.activeSelf != on) o.load.cart.SetActive(on); }
        static void Boxes(One o)
        {
            o.box = null; o.load = null; foreach (var w in o.k.work) if (w.haul >= 0) { var h = CrewPlaces.Hauls[w.haul]; var L = new Load { h = h, boxes = new Box[4] }; for (int i = 0; i < 4; i++) { L.boxes[i] = new Box { g = Thing(6 + h.kind, null), slot = i, turn = (i * 37 % 13 - 6) * 1.1f }; } if (h.cart) { L.cart = Thing(9, null); L.cart.transform.SetPositionAndRotation(new Vector3(h.pile[1].x, 0, h.pile[1].y), Quaternion.Euler(0, h.yaw[1] * Mathf.Rad2Deg, 0)); } o.load = L; Stack(o, 0); }
        }
        // where the boxes are: in their pile, in the arms, or on the way from one to the other
        static void Stack(One o, float dt)
        {
            var L = o.load; if (L == null) return; foreach (var b in L.boxes)
            {
                bool held = b.by != null; if (!held && b.w <= 0 && dt > 0) continue; b.w = Mathf.MoveTowards(b.w, held ? 1 : 0, dt / .35f); float w = Mathf.SmoothStep(0, 1, b.w), y = L.h.yaw[b.pile] * Mathf.Rad2Deg + b.turn; var p = CrewPlaces.Slot(L.h, b.pile, b.slot);
                if (w > 0) { var f = new Vector3(Mathf.Sin(o.yaw), 0, Mathf.Cos(o.yaw)); var at = (o.rig.b[11].position + o.rig.b[15].position) / 2 + f * .03f - Vector3.up * (CrewPlaces.BoxSize * .5f); p = Vector3.Lerp(p, at, w); y += Mathf.DeltaAngle(y, o.yaw * Mathf.Rad2Deg) * w; } b.g.transform.SetPositionAndRotation(p, Quaternion.Euler(0, y, 0));
            }
        }
        // the hero does not walk through a pile or the cart
        static void Aside(One o, Hero H) { if (o.load == null || Steed.Riding || H.height > 1.2f) return; for (int i = 0; i < 2; i++) { bool cart = i == 1 && o.load.h.cart; if (!cart && o.load.Count(i) == 0) continue; float r = cart ? .85f : .68f, x = H.pos.x - o.load.h.pile[i].x, z = H.pos.z - o.load.h.pile[i].y, l = Mathf.Sqrt(x * x + z * z); if (l < r && l > .01f) H.pos += new Vector3(x / l, 0, z / l) * (r - l); } }
        // is a house between the eye and the head? The city has no colliders to send a ray at, so the line is walked over its ground plan, as the camera does. Three times a second for each
        static void Peek(One o, float dt)
        {
            if ((o.peek -= dt) < 0 && Cam.C) { o.peek = .3f + .02f * o.i; var c = Cam.C.transform.position; var d = c - o.head; float n = new Vector2(d.x, d.z).magnitude; o.seen = true; if (n < 45) { for (float m = .5f; m < n - 1.2f; m += .9f) { var p = o.head + d * (m / n); p.y = 0; if ((Game.Walls(p, .6f) - p).sqrMagnitude > .01f) { o.seen = false; break; } } if (o.seen && Inn.Free(o.head, d) < .97f) o.seen = false; } } o.shown = Mathf.MoveTowards(o.shown, o.seen ? 1 : 0, dt * 4);
        }
        // round the hero, not through him; and the hero not through them
        static void Place(One o, Hero H, float dt)
        {
            var h = new Vector2(H.pos.x, H.pos.z); var to = o.p; if (o.ph == Ph.Walks) { var v = to - h; float m = v.magnitude; if (m < .75f) to = h + (m > .01f ? v / m : Vector2.right) * .75f; } o.drawn = o.ph == Ph.Walks || (o.drawn - to).sqrMagnitude > 1e-4f ? Vector2.Lerp(o.drawn, to, 1 - Mathf.Exp(-12 * dt)) : to; if ((o.drawn - to).sqrMagnitude > 4) o.drawn = to;
            if (Steed.Riding || H.height > 1.2f) return; var d = h - o.drawn; float r = o.Seated ? .5f : .55f, l = d.magnitude; if (l < r && l > .01f) H.pos += new Vector3(d.x / l, 0, d.y / l) * (r - l);
        }

        // ---- how they hold themselves ----
        static void Hold(One o, Hero H, float dt)
        {
            var r = o.rig; float T = Time.time, rate = 8; bool legs = false, free = false; CrewAct act = o.Spot_.act; int thing = -1; bool still = o.ph == Ph.Stands && (o.Spot_.p - o.p).sqrMagnitude < .05f; float s = o.seed; float lift = 0; var off = Vector2.zero;
            if (o.bend > 0) { CrewPlaces.Lift(o.bend, o.low, q); legs = true; rate = 12; }
            else if (o.box != null) { CrewPlaces.Load(T, o.sp, q); rate = 14; }
            else if (o.ph == Ph.Walks && !(o.talk > 0 && o.sp < .2f) || o.sp > .2f) { rate = 20; if (o.Daily && o.k.pace > 2 && o.talk <= 0) { CrewPlaces.Carry(T, q); thing = 0; } else { Array.Copy(Person.Rest, q, 29); free = true; } }
            else if (o.ph == Ph.Sits || o.ph == Ph.Down && o.t > 1.6f || o.ph == Ph.Up && o.t < .5f) { legs = true; rate = 6; Bench(o, H, T); if (o.k.sits == 2 && o.ph == Ph.Sits && o.talk <= 0) thing = 1; }
            else if (o.talk > 0) { CrewPlaces.Talk(T, s, q); }
            else if (still && o.visit > 0) { if (o.speaks) CrewPlaces.Talk(T, s, q); else if (o.visit == 3) { Array.Copy(Person.Rest, q, 29); free = true; } else CrewPlaces.Pose(CrewAct.Listen, T, s, q); }
            else if (still && o.looks.Count > 0) { act = o.t < 6 ? CrewAct.Inspect : CrewAct.Notes; CrewPlaces.Pose(act, T, s, q); if (o.t >= 6) thing = 0; }
            else if (!still || !o.works) { Array.Copy(Person.Rest, q, 29); free = true; }
            else if ((act == CrewAct.Moves || act == CrewAct.Juggle) && Clip(act, o, dt, q, out lift, out off)) { legs = true; rate = 30; }
            else if (act == CrewAct.Nail) { var sp = o.Spot_; o.blow = CrewPlaces.Nail(T, s, new Vector3(sp.p.x, 0, sp.p.y), Toward(sp.p, sp.to), sp.high, q); legs = true; rate = 18; thing = 2; }
            else { legs = CrewPlaces.Pose(act == CrewAct.Moves ? CrewAct.Stance : act == CrewAct.Juggle ? CrewAct.Spark : act, T, s, q); thing = act == CrewAct.List || act == CrewAct.Notes ? 0 : act == CrewAct.Read ? 1 : act == CrewAct.Hammer ? 2 : act == CrewAct.Cloth ? 3 : act == CrewAct.Sweep ? 4 : -1; }
            // the head follows whoever is close, as far as a neck goes
            if (o.far < 3.6f && !free && o.bend <= 0 && o.visit == 0 && !(o.ph == Ph.Sits && o.k.sits == 1 && o.talk <= 0) && (o.talk > 0 || o.ph == Ph.Sits)) { float a = Mathf.DeltaAngle(o.yaw * Mathf.Rad2Deg, Toward(o.drawn, new Vector2(H.pos.x, H.pos.z)) * Mathf.Rad2Deg) * Mathf.Deg2Rad; if (Mathf.Abs(a) < 1.7f) { q[8] = -Mathf.Clamp(a, -1.05f, 1.05f) * .85f; q[7] = 0; } }
            r.Free = free; r.Steps = !legs; r.Busy = legs && o.ph == Ph.Stands; r.Set(new Vector3(o.drawn.x + off.x, lift, o.drawn.y + off.y), o.yaw, q, rate, dt); if (thing == 4) { CrewPlaces.Broom(T, new Vector3(o.drawn.x, 0, o.drawn.y), o.yaw, out broomAt, out broomTo); r.Reach(0, broomAt + broomTo * .16f, new Vector3(.7f, -.4f, -.6f)); r.Reach(1, broomAt + broomTo * .52f, new Vector3(-.7f, -.4f, -.6f)); } bool nails = thing == 2 && act == CrewAct.Nail; if (nails) { var B = o.blow; o.on = Mathf.MoveTowards(o.on, 1, dt * 2); float on = B.on * o.on; if (on > .001f) r.Reach(0, Vector3.Lerp(r.b[11].position, B.hand, on), new Vector3(.75f, -.6f, -.25f)); var brow = r.b[2].position + new Vector3(Mathf.Sin(o.yaw), 0, Mathf.Cos(o.yaw)) * .15f + Vector3.up * .13f + r.root.right * (.09f * Mathf.Sin(T * 2.4f)); float lf = Mathf.Max(B.left, B.brow) * o.on; if (lf > .001f) r.Reach(1, Vector3.Lerp(r.b[15].position, B.brow > .001f ? brow : B.other, lf), new Vector3(-.75f, -.6f, -.1f)); } else o.on = 0; r.After(dt); o.head = new Vector3(o.drawn.x, o.Seated && o.ph == Ph.Sits ? 1.62f : 2.12f, o.drawn.y); Carry(o, thing); if (still && o.Daily && o.bend <= 0 && o.talk <= 0 && o.far < 26) Extra(o, act, T, dt);
        }
        static Vector3 broomAt, broomTo;
        static void Bench(One o, Hero H, float T)
        {
            One by = null; int other = o.k.seat ^ 1; foreach (var e in all) if (e.k.seat == other && e.rig != null && !e.soon && e.ph == Ph.Sits) by = e; int kind = o.k.sits; if (kind == 3 && by == null) kind = 0; if (o.talk > 0 && kind != 0) kind = 0; bool first = (o.k.seat & 1) == 0; float side = first ? -1 : 1;
            CrewPlaces.Sit(T, o.seed, kind, side, kind == 3 && Mathf.Sin(T * .45f + (o.k.seat >> 1)) > 0 == first, q); if (o.talk > 0) { q[10] = -.80f; q[13] = -1.15f - .3f * Mathf.Sin(T * 3.1f); }
        }

        // ---- two moves recorded for the emotes of the game: shadow boxing and juggling stars. Unpacked beside the game when the first of them is needed ----
        [Serializable] class ClipD { public string n; public float d; public int F, f, at; } [Serializable] class ClipsD { public float fps; public ClipD[] clips; }
        class Rolls { public ClipsD d; public float[] v; } static Rolls clips; static System.Threading.Tasks.Task<byte[]> opening; const int Wide = 33; static bool gone;
        static void Clips()
        {
            if (clips != null || gone) return; if (opening == null) { bool need = false; foreach (var o in all) if (o.works && o.rig != null && !o.soon) need = true; if (!need) return; var t = Resources.Load<TextAsset>("SpireData/emotes"); if (!t) { gone = true; return; } var z = t.bytes; Resources.UnloadAsset(t); opening = System.Threading.Tasks.Task.Run(() => { using (var m = new System.IO.MemoryStream()) { using (var g = new System.IO.Compression.GZipStream(new System.IO.MemoryStream(z), System.IO.Compression.CompressionMode.Decompress)) g.CopyTo(m); return m.ToArray(); } }); return; }
            if (!opening.IsCompleted) return; try { var b = opening.Result; int n = BitConverter.ToInt32(b, 0); var d = JsonUtility.FromJson<ClipsD>(System.Text.Encoding.UTF8.GetString(b, 4, n)); d.clips = Array.FindAll(d.clips, c => c.n == "Shadow boxing" || c.n == "Juggle stars"); int size = 0; foreach (var c in d.clips) size += c.f * Wide; var v = new float[size]; int o = 0; foreach (var c in d.clips) { Buffer.BlockCopy(b, 4 + n + c.at * 4, v, o * 4, c.f * Wide * 4); c.at = o; o += c.f * Wide; } clips = new Rolls { d = d, v = v }; } catch (Exception) { gone = true; } opening = null;
        }
        // the clip, and a breath between two rounds of it
        static bool Clip(CrewAct act, One o, float dt, float[] q, out float lift, out Vector2 off)
        {
            lift = 0; off = Vector2.zero; if (clips == null) return false; string n = act == CrewAct.Moves ? "Shadow boxing" : "Juggle stars"; int F = o.k.look.female ? 1 : 0; ClipD c = null; foreach (var e in clips.d.clips) if (e.F == F && e.n == n) c = e; if (c == null) return false; float len = (c.f - 1) / clips.d.fps, u = Mathf.Repeat(o.t, len + 1.6f); if (u > len) { CrewPlaces.Pose(CrewAct.Look, Time.time, o.seed, q); return true; }
            float x = Mathf.Min(u * clips.d.fps, c.f - 1.001f); int i = (int)x; x -= i; int A = c.at + i * Wide, B = A + Wide; var v = clips.v; for (int k = 0; k < 29; k++) { float a = v[A + k], b = v[B + k]; if (Mathf.Abs(b - a) > 3) b += a > b ? Mathf.PI * 2 : -Mathf.PI * 2; q[k] = a + (b - a) * x; } float sx = Mathf.Lerp(v[A + 29], v[B + 29], x), fz = Mathf.Lerp(v[A + 30], v[B + 30], x); lift = Mathf.Lerp(v[A + 31], v[B + 31], x); var f = new Vector2(Mathf.Sin(o.yaw), Mathf.Cos(o.yaw)); off = new Vector2(f.y, -f.x) * -sx + f * fz; return true;
        }

        // ---- what they hold: a list, a book, a hammer, a length of cloth; and the notice board ----
        static Mesh[] meshes; static GameObject board;
        static Matrix4x4 M(float x, float y, float z, float rx, float ry, float rz, float sx = 1, float sy = 1, float sz = 1) { return Matrix4x4.TRS(new Vector3(x, y, z), Quaternion.Euler(rx, ry, rz), new Vector3(sx, sy, sz)); }
        // a block, w wide, h high and d deep, standing on its place: four corners turned by 45 degrees
        static void Block(Wild.Clay c, float x, float y, float z, float w, float h, float d, string low, string high = null, float rx = 0, float ry = 0, float rz = 0) { c.Turn(new[] { .0001f, 0, .7071f, 0, .7071f, .02f, .7071f, .98f, .7071f, 1, .0001f, 1 }, 4, Matrix4x4.TRS(new Vector3(x, y, z), Quaternion.Euler(rx, ry, rz), new Vector3(w, h, d)) * Matrix4x4.Rotate(Quaternion.Euler(0, 45, 0)), low, high); }
        static Mesh Shape(int i)
        {
            if (meshes == null) meshes = new Mesh[11]; if (meshes[i]) return meshes[i]; var c = new Wild.Clay();
            if (i == 0) { Block(c, 0, 0, 0, .20f, .012f, .28f, "#6b4630", "#8a5c3a"); Block(c, 0, .012f, -.005f, .175f, .006f, .245f, "#f3ead2", "#fff8e6"); Block(c, 0, .014f, .125f, .07f, .014f, .025f, "#c98a2b", "#ffd36b"); for (int k = 0; k < 6; k++) Block(c, -.015f + .012f * (k % 2), .0185f, .075f - k * .032f, .11f - .02f * (k % 3), .0012f, .006f, "#6a6076"); }
            else if (i == 1) { foreach (int s in new[] { -1, 1 }) { Block(c, s * .088f, .012f, 0, .176f, .010f, .25f, "#7a2f3a", "#a33b48", 0, 0, s * 9); Block(c, s * .082f, .022f, 0, .160f, .016f, .23f, "#e9dcc0", "#fff6e0", 0, 0, s * 9); } }
            else if (i == 2) { c.Turn(new[] { .012f, 0, .014f, .14f, .012f, .30f }, 8, M(0, 0, -.06f, 90, 0, 0), "#7a4a28", "#b07a48"); Block(c, 0, -.055f, .235f, .045f, .11f, .045f, "#6f7488", "#b9c0d2"); }
            else if (i == 3) { Block(c, 0, -.30f, 0, 1, .30f, .006f, "#b5473c", "#d96a55"); Block(c, 0, -.06f, 0, 1.002f, .02f, .010f, "#ffd36b"); }
            // a broom, from the upper hand downwards
            else if (i == 5) { c.Turn(new[] { .013f, .12f, .015f, -.5f, .015f, -1.12f }, 8, Matrix4x4.identity, "#b07a48", "#7a4a28"); c.Turn(new[] { .02f, -1.08f, .05f, -1.14f, .085f, -1.38f, .0001f, -1.39f }, 10, Matrix4x4.identity, "#d9a94e", "#f0cf7a", .06f, 3); c.Turn(new[] { .03f, -1.10f, .058f, -1.12f, .062f, -1.17f, .03f, -1.18f }, 10, Matrix4x4.identity, "#b5473c", "#d96a55"); }
            // a wooden box with slats, a bound bale of straw, an open box of jars
            else if (i == 6) { Block(c, 0, .01f, 0, .39f, .39f, .39f, "#7d5a3a", "#a9794c"); foreach (int s in new[] { -1, 1 }) { foreach (int u in new[] { -1, 1 }) Block(c, s * .19f, 0, u * .19f, .055f, .42f, .055f, "#94694a", "#c4945f"); foreach (float y in new[] { 0, .36f }) { Block(c, 0, y, s * .195f, .34f, .06f, .035f, "#a9794c", "#d0a06a"); Block(c, s * .195f, y, 0, .035f, .06f, .34f, "#a9794c", "#d0a06a"); } Block(c, 0, .18f, s * .200f, .34f, .05f, .02f, "#94694a", "#c4945f"); } }
            else if (i == 7) { Block(c, 0, 0, 0, .42f, .41f, .40f, "#c99a3e", "#f0cf7a"); foreach (int s in new[] { -1, 1 }) Block(c, s * .11f, -.003f, 0, .035f, .418f, .412f, "#7a4a28", "#a06a3c"); }
            else if (i == 8) { Block(c, 0, 0, 0, .41f, .20f, .39f, "#35506e", "#4c779e"); Block(c, 0, .18f, 0, .425f, .03f, .405f, "#c98a2b", "#ffd36b"); foreach (int s in new[] { -1, 1 }) foreach (int u in new[] { -1, 1 }) { string l = s * u > 0 ? "#45c9a8" : "#ff9f6b", h = s * u > 0 ? "#c4ffe9" : "#ffe0b8"; c.Ball(new Vector3(s * .098f, .27f, u * .092f), new Vector3(.075f, .085f, .075f), l, h); Block(c, s * .098f, .34f, u * .092f, .06f, .05f, .06f, "#7a4a28", "#b07a48"); } }
            // two legs of a trestle with planks over them, a box of tools, and a few planks more on the ground
            else if (i == 10)
            {
                foreach (int s in new[] { -1, 1 }) { foreach (int u in new[] { -1, 1 }) Block(c, s * .48f, 0, u * .17f, .055f, .62f, .055f, "#6b4a32", "#94694a", -u * 13); Block(c, s * .48f, .56f, 0, .08f, .06f, .34f, "#7d5a3a", "#a9794c"); }
                Block(c, .02f, .62f, -.07f, 1.62f, .035f, .16f, "#c4945f", "#e0b57c", 0, 1.5f); Block(c, -.05f, .62f, .10f, 1.50f, .035f, .15f, "#b98553", "#d6a76e", 0, -2); Block(c, .10f, .655f, -.05f, 1.20f, .035f, .14f, "#c99a66", "#e6bf8a", 0, 4);
                Block(c, -.42f, .655f, .06f, .30f, .13f, .17f, "#35506e", "#4c779e"); Block(c, -.42f, .82f, .06f, .24f, .022f, .025f, "#c98a2b", "#ffd36b"); foreach (int s in new[] { -1, 1 }) Block(c, -.42f + s * .11f, .775f, .06f, .02f, .06f, .025f, "#c98a2b", "#ffd36b"); Block(c, -.36f, .75f, .09f, .02f, .12f, .02f, "#b5473c", "#d96a55", 0, 0, -14);
                Block(c, .06f, 0, .02f, 1.30f, .04f, .15f, "#b98553", "#d6a76e", 0, 3); Block(c, -.02f, .04f, -.02f, 1.22f, .04f, .14f, "#c4945f", "#e0b57c", 0, -4);
            }
            // a hand cart: a bed on two wheels, two legs and two shafts
            else if (i == 9)
            {
                Block(c, 0, .44f, 0, 1.16f, .07f, .62f, "#7d5a3a", "#b98553"); foreach (int s in new[] { -1, 1 }) { Block(c, 0, .50f, s * .30f, 1.16f, .10f, .035f, "#94694a", "#c4945f"); Block(c, .95f, .47f, s * .22f, .80f, .05f, .05f, "#7d5a3a", "#b07a48"); Block(c, .52f, 0, s * .24f, .06f, .46f, .06f, "#5b4032", "#7d5a42"); var m = M(-.12f, .33f, s * .39f, 90, 0, 0); c.Turn(new[] { .29f, -.03f, .33f, -.03f, .33f, .03f, .29f, .03f, .29f, -.03f }, 20, m, "#5b4032", "#7d5a42"); c.Turn(new[] { .0001f, -.05f, .06f, -.05f, .06f, .05f, .0001f, .05f }, 10, m, "#6f7488", "#b9c0d2"); for (int k = 0; k < 3; k++) Block(c, -.12f + Mathf.Sin(k * Mathf.PI / 3) * -.30f, .33f - Mathf.Cos(k * Mathf.PI / 3) * .30f, s * .39f, .04f, .60f, .03f, "#94694a", "#b98553", 0, 0, -k * 60); }
            }
            else
            {
                foreach (int s in new[] { -1, 1 }) { Block(c, s * 1.32f, 0, 0, .13f, 2.35f, .13f, "#5b4032", "#7d5a42"); Block(c, s * 1.32f, 0, 0, .26f, .16f, .26f, "#8d8478", "#b7ad9c"); } Block(c, 0, .86f, 0, 2.52f, 1.16f, .06f, "#94694a", "#b98a5e"); Block(c, 0, .80f, .01f, 2.62f, .08f, .12f, "#5b4032", "#7d5a42"); Block(c, 0, 2.0f, .01f, 2.62f, .08f, .12f, "#5b4032", "#7d5a42"); Block(c, 0, 2.36f, .17f, 3.0f, .05f, .48f, "#35717c", "#4c97a2", 24); Block(c, 0, 2.36f, -.17f, 3.0f, .05f, .48f, "#2b5d67", "#3f8590", -24);
                var paper = new[] { "#fff3d6", "#f4e2b8", "#ffe9e0", "#e6f0e4", "#fff3d6" }; var R = new System.Random(5); for (int k = 0; k < 9; k++) { float w = .24f + .10f * (float)R.NextDouble(), h = .28f + .12f * (float)R.NextDouble(), x = -1.02f + (k % 5) * .50f + (k > 4 ? .24f : 0), y = k > 4 ? .93f : 1.45f; if (Mathf.Abs(x) > 1.08f) continue; Block(c, x, y, .036f, w, h, .008f, paper[k % 5], null, 0, 0, (float)R.NextDouble() * 9 - 4.5f); c.Ball(new Vector3(x, y + h - .03f, .05f), Vector3.one * .016f, "#b5473c", "#e0705c", 0, 1, 6); for (int n = 0; n < 4; n++) Block(c, x, y + h * .72f - n * .055f, .046f, w * (n == 3 ? .4f : .66f), .010f, .003f, "#6a6076"); }
            }
            return meshes[i] = c.Made("Crew thing " + i);
        }
        static GameObject Thing(int i, Transform up) { var g = new GameObject("Crew thing " + i); g.transform.SetParent(up, false); g.AddComponent<MeshFilter>().sharedMesh = Shape(i); var r = g.AddComponent<MeshRenderer>(); r.sharedMaterial = Mats.Actor; r.shadowCastingMode = i == 4 || i > 5 ? UnityEngine.Rendering.ShadowCastingMode.On : UnityEngine.Rendering.ShadowCastingMode.Off; return g; }
        static void Things(One o)
        {
            o.things = new GameObject[5]; Action<int> need = i => { if (o.things[i]) return; o.things[i] = Thing(i == 4 ? 5 : i, o.rig.root); o.things[i].SetActive(false); }; if (o.k.sits == 2) need(1); if (o.k.id == "bebo") need(0); foreach (var s in o.k.work) { if (s.act == CrewAct.List || s.act == CrewAct.Notes) need(0); if (s.act == CrewAct.Read) need(1); if (s.act == CrewAct.Hammer) need(2); if (s.act == CrewAct.Cloth) need(3); if (s.act == CrewAct.Sweep) need(4); }
            if (!board) { board = Thing(4, null); board.name = "Notice board"; board.transform.SetPositionAndRotation(new Vector3(CrewPlaces.Board.x, 0, CrewPlaces.Board.y), Quaternion.Euler(0, CrewPlaces.BoardYaw * Mathf.Rad2Deg, 0)); }
        }
        // the palms are where the body has them; what lies in them is laid level to the eyes
        static void Carry(One o, int which)
        {
            for (int i = 0; i < 5; i++) { var g = o.things[i]; if (g && g.activeSelf != (i == which)) g.SetActive(i == which); } if (which == 2 && !o.things[2]) o.things[2] = Thing(2, o.rig.root); if (which < 0 || !o.things[which]) return; Vector3 R = o.rig.b[11].position, L = o.rig.b[15].position; var y = Quaternion.Euler(0, o.yaw * Mathf.Rad2Deg, 0); var t = o.things[which].transform;
            if (which == 0) t.SetPositionAndRotation(L + y * new Vector3(.05f, .035f, .06f), y * Quaternion.Euler(-38, 8, 0)); else if (which == 1) t.SetPositionAndRotation((L + R) / 2 + y * new Vector3(0, .02f, .04f), y * Quaternion.Euler(-42, 0, 0)); else if (which == 2) t.SetPositionAndRotation(R, o.on > 0 ? Quaternion.Slerp(o.rig.b[11].rotation, o.blow.turn, o.blow.on * o.on) : o.rig.b[11].rotation); else if (which == 4) t.SetPositionAndRotation(broomAt, Quaternion.FromToRotation(Vector3.down, broomTo));
            else { var d = R - L; float w = d.magnitude; if (w < .02f) { d = y * Vector3.right; w = .02f; } t.SetPositionAndRotation((L + R) / 2 + Vector3.up * .02f, Quaternion.LookRotation(Vector3.Cross(d, Vector3.up).sqrMagnitude > 1e-6f ? Vector3.Cross(d, Vector3.up) : y * Vector3.forward, Vector3.up)); t.localScale = new Vector3(w + .04f, 1, 1); }
        }
        // a little light and noise with it
        static readonly Color Mint = new Color(.45f, .95f, .80f), Amber = new Color(1, .72f, .32f), Rose = new Color(1, .50f, .62f); static readonly Color Dust = new Color(.80f, .66f, .46f); static float beatWas = -1;
        static void Extra(One o, CrewAct act, float T, float dt)
        {
            if (act == CrewAct.Hammer) { float u = CrewPlaces.Beat(T, o.seed); if (u >= .78f && beatWas < .78f && beatWas >= 0) { var p = o.rig.b[11].TransformPoint(0, 0, .22f); Fx.Bits(p, 3, Amber, 1.2f, 4, .3f, .022f); if (o.far < 11) Sfx.Play("tick", .30f, .75f, p); } beatWas = u; }
            else if (act == CrewAct.Nail) { float u = o.blow.hit; if (u == 0 && o.beat > .9f && o.blow.on > .9f && o.on > .9f) { if (o.far < 20) Fx.Bits(o.blow.wall, 2, Dust, .8f, 4, .3f, .018f); if (o.far < 11) Sfx.Play("tick", .22f, .72f + .05f * Mathf.Sin(T * 3), o.blow.wall); } o.beat = u; }
            else if (act == CrewAct.Spark) { float k = CrewPlaces.Flare(T, o.seed); var p = o.rig.b[11].position + Vector3.up * (.12f + .10f * k); var c = Color.Lerp(Mint, Amber, .5f + .5f * Mathf.Sin(o.seed + T * .5f)); if (k > .03f) { Fx.Dot(p, .05f + .12f * k, c, .55f * k); Fx.Star(p, .05f + .09f * k, T * 3, c, .9f * k); if (k > .5f && UnityEngine.Random.value < dt * 5) Fx.Bits(p, 1, c, .6f, -.6f, .7f, .022f); } }
            else if (act == CrewAct.Juggle && clips != null) { float u = Mathf.Repeat(o.t, 7.6f); if (u > .5f && u < 5.4f) { float s = Mathf.Sin(o.yaw), z = Mathf.Cos(o.yaw); var f = new Vector3(s, 0, z); var r = new Vector3(z, 0, -s); for (int i = 0; i < 3; i++) { float k = Mathf.Repeat(u * 1.1f + i / 3f, 1); Fx.Star(new Vector3(o.drawn.x, 1.25f + 2.4f * k * (1 - k), o.drawn.y) + f * .35f + r * Mathf.Lerp(-.3f, .3f, k), .13f, T * 6, i == 0 ? Mint : i == 1 ? Amber : Rose, .95f); } } }
        }

        /// for a try: somebody of those who are there has finished something this moment
        public static void SomebodyDone() { var l = all.FindAll(o => o.rig != null && !owed.Exists(d => d.id == o.k.id)); if (l.Count == 0) return; int n = UnityEngine.Random.Range(0, l.Count); if (l[n].k.id == "bebo" && l.Count > 1 && UnityEngine.Random.value < .6f) n = (n + 1) % l.Count; Owe(l[n].k.id, DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()); }

        // ---- a word ----
        static void Speak(One o)
        {
            var l = o.works ? o.k.busy : o.k.idle; if (o.works && o.site != null) l = new[] { "This is " + o.site.n + ". Give me a while and you will not know it again." , l[0], l[1] }; bool tells = o.works && o.now != ""; int n = l.Length + (tells ? 1 : 0), i = o.said++ % n; o.line = tells ? i == 0 ? "Right now: " + o.now : l[i - 1] : l[i]; o.lw = 0; o.talk = 5.5f; o.until = Time.unscaledTime + 5.5f; foreach (var e in all) if (e != o && e.visit == 0) e.until = 0; Sfx.Play("tick", .4f, 1.2f);
        }
        static void Away(One o) { if (o.load != null) { foreach (var b in o.load.boxes) if (b.g) Destroy(b.g); if (o.load.cart) Destroy(o.load.cart); } if (o.trestle) Destroy(o.trestle); o.trestle = null; o.on = 0; o.beat = -1; o.load = null; o.box = null; o.visit = 0; o.speaks = false; o.looks.Clear(); if (o.rig != null) o.rig.Destroy(); o.rig = null; o.things = null; o.soon = true; o.way.Clear(); o.until = 0; o.talk = 0; }
        void Clear() { cur = null; foreach (var o in all) Away(o); all.Clear(); if (names) names.enabled = false; if (board) Destroy(board); board = null; if (meshes != null) foreach (var m in meshes) if (m) Destroy(m); meshes = null; clips = null; opening = null; gone = false; known = null; dirty = true; look = 0; CrewPlaces.Stands.Clear(); CrewNews.Drop(); }

        // ---- names over their heads, and what they say. Drawn like the names of the other players (NetPlay) ----
        class CrewNames : MonoBehaviour
        {
            GUIStyle st; Font body, bold; readonly GUIContent c = new GUIContent();
            void Awake() { useGUILayout = false; }
            void OnGUI()
            {
                if (Event.current.type != EventType.Repaint || Loading.Hides || Cam.Watch != null || !Cam.C || Game.NoHud || Game.Now != Mode.City || Hud.Open || Menus.win != Win.None) return; if (st == null) { st = new GUIStyle(GUI.skin.label) { richText = false, wordWrap = false, clipping = TextClipping.Overflow }; body = Resources.Load<Font>("SpireFonts/Kanit-Regular"); bold = Resources.Load<Font>("SpireFonts/Kanit-SemiBold"); }
                float k = Screen.height / 1080f; var keep = GUI.matrix; GUI.matrix = Matrix4x4.Scale(new Vector3(k, k, 1)); GUI.depth = 6; if (Menus.WOn(HudPlan.WCrew)) /* HUD-LAY */ foreach (var o in all) if (o.rig != null && !o.soon) One_(o, k); GUI.matrix = keep;
            }
            void One_(One o, float k)
            {
                var v = Cam.C.WorldToScreenPoint(o.head); if (v.z < .3f || v.z > 34 || o.shown <= 0) return; float x = v.x / k, y = (Screen.height - v.y) / k, A = Mathf.Clamp01((34 - v.z) / 8) * o.shown * Menus.WClear(HudPlan.WCrew), near = Mathf.Clamp01((15 - v.z) / 4); var m_ = Menus.WAt(HudPlan.WCrew, x, y); /* HUD-LAY */ Put(x - 200, y - 26 - 18 * near, 400, 26, o.name, 19, o.works ? new Color(1, .90f, .62f, A) : new Color(.86f, .90f, 1, A), true); if (near > 0) Put(x - 200, y - 22, 400, 20, o.under, 14, new Color(.92f, .95f, 1, A * near), false);
                float T = Time.unscaledTime; if (T > o.until) { GUI.matrix = m_; return; } // HUD-LAY
                st.font = body; st.fontSize = 19; st.alignment = TextAnchor.UpperCenter; if (o.lw == 0) { c.text = o.line; st.wordWrap = false; o.lw = Mathf.Min(340, st.CalcSize(c).x + 8); st.wordWrap = true; o.lh = st.CalcHeight(c, o.lw); }
                float a = Mathf.Clamp01((o.until - T) * 2) * o.shown * Menus.WClear(HudPlan.WCrew), top = y - 58 - o.lh; var was = GUI.color; GUI.color = new Color(.07f, .09f, .20f, .80f * a); GUI.DrawTexture(new Rect(x - o.lw / 2 - 12, top - 4, o.lw + 24, o.lh + 10), Texture2D.whiteTexture); GUI.color = was; st.wordWrap = true; Put(x - o.lw / 2, top, o.lw, o.lh, o.line, 19, new Color(1, 1, 1, a), false); st.wordWrap = false; GUI.matrix = m_; // HUD-LAY
            }
            void Put(float x, float y, float w, float h, string s, int size, Color c, bool strong) { st.font = strong ? bold : body; st.fontSize = size; st.alignment = TextAnchor.UpperCenter; st.normal.textColor = new Color(.05f, .03f, .14f, c.a * .75f); GUI.Label(new Rect(x + 1, y + 2, w, h), s, st); st.normal.textColor = c; GUI.Label(new Rect(x, y, w, h), s, st); }
        }

#if UNITY_EDITOR
        // to see both without waiting for the file: while the game plays, in the city
        [UnityEditor.MenuItem("Spire/Agents in the city/All at work", priority = 60)] static void TryWork() { Try = 1; look = 0; }
        [UnityEditor.MenuItem("Spire/Agents in the city/All resting", priority = 61)] static void TryRest() { Try = -1; look = 0; }
        [UnityEditor.MenuItem("Spire/Agents in the city/As the file says", priority = 62)] static void TryFile() { Try = 0; look = 0; }
        [UnityEditor.MenuItem("Spire/Agents in the city/Somebody is done", priority = 63)] static void TryDone() { SomebodyDone(); }
#endif
    }
}
