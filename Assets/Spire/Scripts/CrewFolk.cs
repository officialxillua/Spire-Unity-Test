// The helpers of the team as people of the city, with their names over their heads. Who is at work just now walks about the square and works, who is not rests: on a bench, by the fountain, dozing, reading, talking to a neighbour.
// What they are doing comes from CrewNews, their places and poses from CrewPlaces. They start by themselves. Out of the city, in a photo run or a test there are none of them. They can neither be fought nor hurt.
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
                        busy = new[] { "Walk with me, I am on my way to the next one.", "Six people, one list. I make sure nobody does the same thing twice." }, idle = new[] { "Everything on the list is ticked off. I looked twice.", "I am having a rest by the water. It is louder than I thought.", "Got an idea for the game? Tell Owen or Dalton and it lands on my list." } },
                    new Kind { id = "jimmy", name = "Jimmy", job = "Animations", gown = "blade3", look = Person_(false, 3, "mtail", "#231c2a", "", "#dc9a78", "#c98a2b", "age=14 height=25 muscle=35 shoulders=15"), work = CrewPlaces.Jimmy, seat = 0, sits = 3,
                        busy = new[] { "Watch the back foot. If the foot lies, the whole blow lies.", "Once more from the start. It has to look easy, and that is the hard part." }, idle = new[] { "Even my shadow is sitting down today.", "Abel says a spark needs no footwork. We are still talking about that." } },
                    new Kind { id = "terry", name = "Terry", job = "Clothing, bugs and buildings", gown = "brawl2|brawl2", look = Person_(true, 3, "braid", "#8a5230", "", "#b87552", "#3fa468", "age=44 height=-15 weight=30 muscle=20"), work = CrewPlaces.Terry, seat = 4, sits = 1,
                        busy = new[] { "Measure twice, cut once. With walls it is the same.", "A seam, a door, a bug: whatever does not sit straight comes to me." }, idle = new[] { "Mm? I was only resting my eyes.", "Nothing crooked in sight. I can sit." } },
                    new Kind { id = "bebo", name = "Bebo", job = "Tests and criticism", gown = "wizard4|wizard4", look = Person_(true, 4, "bob", "#efeaf6", "#3d7fb8", "#ffd9cd", "#7d55c7", "age=30 height=5"), work = CrewPlaces.Bebo, seat = 3, sits = 0,
                        busy = new[] { "I have walked round it three times. There is a gap. There is always a gap.", "I only write down what I can see twice." }, idle = new[] { "This bench? Solid. A little short on one side.", "I am not testing anything. I am only looking. Closely." } },
                    new Kind { id = "billy", name = "Billy", job = "Quests and lore", gown = "wizard3|wizard3", look = Person_(false, 7, "mpart", "#8f8c9a", "", "#ffcdc0", "#8a5a3c", "age=66 weight=15"), work = CrewPlaces.Billy, seat = 2, sits = 2,
                        busy = new[] { "People tell you a story if you stand still long enough.", "Every notice on that board was somebody's bad day once." }, idle = new[] { "One more page. I say that on every page.", "Sit down if you like. This chapter is about the island." } },
                    new Kind { id = "abel", name = "Abel", job = "Abilities", gown = "wizard6", look = Person_(false, 1, "mside", "#ffd36b", "#e8894a", "#8a5239", "#4be07a", "age=18 height=15"), work = CrewPlaces.Abel, seat = 1, sits = 3,
                        busy = new[] { "Stand a little to the left. No reason.", "It should feel good in the hand before it looks good in the air." }, idle = new[] { "No sparks today. My sleeves have to dry.", "Jimmy says I wave my arms too much. I call it spellwork." } } });
            }
        }
        static PersonLook Person_(bool fem, int face, string hair, string colour, string tip, string skin, string eyes, string more) { var l = new PersonLook(fem); FaceLook.Of(fem)[face].Put(l); l.hair = hair; l.hairColor = colour; l.tipColor = tip; l.browColor = ""; l.skin = skin; l.eyeColor = eyes; l.makeup = fem ? 1 : 0; foreach (var s in more.Split(' ')) { var q = s.Split('='); l[q[0]] = int.Parse(q[1]); } return l; }
        // somebody nobody has made a look for: thought up from the id, always the same, in plain clothes. n counts them from 0
        static readonly string[] anyBusy = { "New here, but I have found the tools already." }, anyIdle = { "Just resting my feet for a while.", "A good square to sit in, this one." };
        static Kind Plain(string id, int n)
        {
            int h = 17; foreach (char c in id) h = h * 31 + c; var R = new System.Random(h); bool fem = R.NextDouble() < .5; var hair = fem ? new[] { "bob", "long", "pony", "braid", "wavy", "knot" } : new[] { "short", "layer", "mside", "mpart", "mwave", "mback" };
            var l = Person_(fem, R.Next(8), hair[R.Next(hair.Length)], People.Hairs[R.Next(9)], "", People.Skins[R.Next(People.Skins.Length)], People.Eyes[R.Next(7)], "age=" + (10 + R.Next(50)) + " height=" + (R.Next(60) - 30)); int m = CrewPlaces.Any.Length;
            return new Kind { id = id, name = id, job = "", gown = "tunic", look = l, seat = 6 + n % 6, sits = 3, work = new[] { CrewPlaces.Any[n % m], CrewPlaces.Any[(n + 3) % m], CrewPlaces.Any[(n + 6) % m] }, busy = anyBusy, idle = anyIdle };
        }

        // ---- one of them ----
        enum Ph { Stands, Walks, Down, Sits, Up }
        class One
        {
            public Kind k; public int i, at, step, said, fails; public string name, under, now = ""; public bool works, soon; public Rig rig; public Ph ph; public Vector2 p, drawn; public float yaw, sp, t, seed, talk, stuck, pass; public readonly List<Vector2> way = new List<Vector2>(40); public Spot spot;
            public GameObject[] things; public string line = ""; public float until, lw, lh; public bool open; public Vector3 head; public float far;
            public CrewSpot Spot_ { get { return works ? k.work[at % k.work.Length] : CrewPlaces.Water; } } public bool Seated { get { return ph == Ph.Sits || ph == Ph.Down || ph == Ph.Up; } }
        }
        static readonly List<One> all = new List<One>(); static readonly float[] q = new float[29]; static float wait, look; static int turn = -1; static bool fresh, dirty = true; static Game whose; static CrewFolk I; CrewNames names;
        /// 0 as the file says, 1 all at work, -1 all at rest (menu Spire, in the editor)
        public static int Try; /// a photo run may want them on its pictures. The file is not read there all the same
        public static bool Show;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void Reset() { all.Clear(); known = null; turn = -1; fresh = false; dirty = true; whose = null; I = null; Try = 0; Show = false; meshes = null; board = null; clips = null; opening = null; CrewPlaces.Stands.Clear(); CrewPlaces.Open = null; }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)] static void Begin() { if (I || Application.isBatchMode) return; var g = new GameObject("Crew"); DontDestroyOnLoad(g); I = g.AddComponent<CrewFolk>(); I.names = g.AddComponent<CrewNames>(); I.names.enabled = false; }
        static bool Robot { get { return In.Robot || Application.isBatchMode || Time.captureDeltaTime > 0; } }
        // on the streets, not in one of the rooms
        static bool Street { get { return !Inside.On; } }

        void LateUpdate()
        {
            var G = Game.I; var H = G ? G.hero : null; if (whose != G) { Clear(); whose = G; } bool city = H != null && Game.Now == Mode.City && !Cave.On && new Vector2(H.pos.x, H.pos.z).magnitude < 90 && (!Robot || Show); if (!city) { if (all.Count > 0 || names.enabled) Clear(); return; }
            if (!Robot && !Isle.Outside(H.pos)) CrewNews.Tick(); if ((look -= Time.unscaledDeltaTime) < 0) { look = 1; Listen(); } if (all.Count == 0) return; if (!Street) { foreach (var o in all) if (o.rig != null && o.rig.root && o.rig.root.gameObject.activeSelf) o.rig.root.gameObject.SetActive(false); names.enabled = false; if (board) board.SetActive(false); return; }
            float dt = Mathf.Min(Time.deltaTime, .05f); wait -= Time.unscaledDeltaTime; bool any = false; float best = 2.4f; One who = null; planned = false; Clips();
            foreach (var o in all) { Tick(o, H, dt); if (o.rig == null || o.soon) continue; any = true; float d = o.far; if (d < best) { best = d; who = o; } } names.enabled = any; if (board && !board.activeSelf) board.SetActive(true);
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
            foreach (var o in all) { var s = l == null ? null : l.Find(e => e.id == o.k.id); if (s != null) { o.name = s.name; if (s.job != "") o.k.job = s.job; } o.works = Try > 0 || Try == 0 && s != null && s.working; o.now = s != null && s.working && s.now != "" ? s.now : ""; o.under = (o.k.job == "" ? "" : o.k.job + ", ") + (o.works ? "working" : "resting"); o.spot.say = "Talk to " + o.name; }
        }
        static int tried; static One Find(string id) { foreach (var o in all) if (o.k.id == id) return o; return null; }
        static void Add(Kind k) { int i = 0; while (all.Exists(e => e.i == i)) i++; var o = new One { k = k, i = i, name = k.name, seed = i * 1.37f + .4f, soon = true }; o.spot = new Spot { r = 2.4f, say = "Talk to " + k.name, go = () => Speak(o) }; all.Add(o); }
        // the same rules that hold for the hero, and the people who always stand in one place
        static void Rules()
        {
            CrewPlaces.Open = (x, z) => { var a = new Vector3(x, 0, z); var b = a; Game.I.Keep(ref b); return (b - a).sqrMagnitude < 1e-5f; }; CrewPlaces.Stands.Clear();
            Strollers.Each((n, fem, W, L, a, x, z) => { if (W == null) CrewPlaces.Stands.Add(new Vector3(x, z, .75f)); }); if (Menus.On) { MD.Load(); foreach (var g in MD.F.givers) { var p = Giver.Place(g); CrewPlaces.Stands.Add(new Vector3(p.x, p.z, 1.1f)); } }
        }

        // ---- every picture ----
        static bool planned;
        static void Tick(One o, Hero H, float dt)
        {
            var at = o.rig == null ? Home(o) : o.drawn; float D = new Vector2(at.x - H.pos.x, at.y - H.pos.z).magnitude; o.far = D;
            if (o.rig == null) { if (D < 58 && wait <= 0 && Ready(o.k)) { wait = .35f; Make(o); } return; } if (D > 70 || !o.rig.root) { Away(o); return; }
            o.soon = o.rig.Fitting(); var g = o.rig.root.gameObject; if (o.soon) { if (g.activeSelf) g.SetActive(false); return; } if (!g.activeSelf) { g.SetActive(true); o.rig.Still(); }
            o.t += dt; o.talk = Mathf.Max(0, o.talk - dt); if (D > 7) o.talk = 0; Move(o, H, dt); if (o.rig != null) Hold(o, H, dt);
        }
        static Vector2 Home(One o) { return !o.works && o.k.seat >= 0 ? CrewPlaces.Seats[o.k.seat].p : o.Spot_.p; }
        static bool Ready(Kind k) { int b = k.gown.IndexOf('|'); return WearData.Warm(b < 0 ? k.gown : k.gown.Substring(0, b), k.look.female); }
        static void Make(One o)
        {
            var k = o.k; var r = new Rig("crew " + k.id, 1, 1, Person.Rest); r.Gown = k.gown; r.Who = () => k.look; var R = new System.Random(o.i * 7 + 3); r.WearSoon("healer", k.look.female, Looks.Fresh("healer", k.look.female), k.gown == "tunic" ? Garb.Pick(R, k.look.female, null) : null); r.Armed(false); r.cls = "healer"; Array.Copy(Person.Rest, r.cur, 29); o.rig = r; o.soon = true; o.way.Clear(); o.sp = 0; o.t = 0; o.talk = 0; o.until = 0;
            // they are simply there, wherever they belong at this moment
            if (!o.works && k.seat >= 0) { o.ph = Ph.Sits; o.p = CrewPlaces.Seats[k.seat].p; o.yaw = CrewPlaces.Seats[k.seat].yaw; } else { o.ph = Ph.Stands; if (o.works) for (int n = 0; n < k.work.Length && Taken(o, k.work[o.at % k.work.Length].p); n++) o.at++; o.p = o.Spot_.p; o.yaw = Toward(o.p, o.Spot_.to); } o.drawn = o.p; Things(o);
        }
        static float Toward(Vector2 a, Vector2 b) { return Mathf.Atan2(b.x - a.x, b.y - a.y); }
        static void Turn_(One o, float to, float k, float dt) { o.yaw += Mathf.DeltaAngle(o.yaw * Mathf.Rad2Deg, to * Mathf.Rad2Deg) * Mathf.Deg2Rad * (1 - Mathf.Exp(-k * dt)); }
        static bool Taken(One o, Vector2 p) { foreach (var e in all) if (e != o && e.rig != null) { if ((e.p - p).sqrMagnitude < 1.1f) return true; if (e.ph == Ph.Walks && e.way.Count > 0 && (e.way[e.way.Count - 1] - p).sqrMagnitude < 1.1f) return true; } return false; }
        // off to where one belongs. One way a picture is worked out, not more
        static void Go(One o, Vector2 to) { if (planned || o.pass > 0 && o.fails > 0) return; planned = true; if (CrewPlaces.Way(o.p, to, o.i, o.way)) { o.ph = Ph.Walks; o.step = 0; o.stuck = 0; o.t = 0; o.fails = 0; return; } /* there is no way: never through a wall. Another try in a second, and after three of them they are taken away and stand anew where they belong */ o.ph = Ph.Stands; o.t = 0; o.at++; o.pass = 1; if (++o.fails > 3) { o.fails = 0; o.pass = 0; Away(o); } }
        static void Move(One o, Hero H, float dt)
        {
            var k = o.k; bool sit = !o.works && k.seat >= 0; var seat = k.seat >= 0 ? CrewPlaces.Seats[k.seat] : null; float want = 0; o.pass -= dt;
            switch (o.ph)
            {
                case Ph.Stands:
                    {
                        if (o.talk > 0) { Turn_(o, Toward(o.p, new Vector2(H.pos.x, H.pos.z)), 5, dt); break; } if (sit) { Go(o, seat.front); break; } var s = o.Spot_; if ((s.p - o.p).sqrMagnitude > .04f) { if (o.works && Taken(o, s.p)) { o.at++; break; } Go(o, s.p); break; } Turn_(o, Toward(o.p, s.to), 4, dt);
                        if (o.works && o.t > s.wait + o.i) { o.t = 0; for (int n = 1; n < k.work.Length; n++) if (!Taken(o, k.work[(o.at + n) % k.work.Length].p)) { o.at += n; break; } } break;
                    }
                case Ph.Walks:
                    {
                        // told otherwise on the way: turn round at the next step
                        var end = sit ? seat.front : o.Spot_.p; if ((o.way[o.way.Count - 1] - end).sqrMagnitude > .01f) { Go(o, end); break; }
                        var d = o.way[o.step] - o.p; float m = d.magnitude; if (m < .06f) { if (++o.step < o.way.Count) break; o.ph = sit ? Ph.Down : Ph.Stands; o.t = 0; break; } d /= m;
                        // somebody of the crew is in the way: the one with the smaller number goes first, and nobody waits for ever
                        bool held = false; if (o.pass <= 0) foreach (var e in all) if (e != o && e.rig != null && (e.ph != Ph.Walks || e.i < o.i)) { var v = e.drawn - o.p; float f = v.magnitude; if (f < 1 && Vector2.Dot(v, d) > .45f * f) { held = true; break; } } if (held) { o.stuck += dt; if (o.stuck > 2.5f) { o.stuck = 0; o.pass = 2.5f; } } else o.stuck = 0;
                        if (o.talk > 0) held = true; want = held ? 0 : Mathf.Min(o.works ? k.pace : 1.15f, .5f + m * (o.step == o.way.Count - 1 ? 1.6f : 9)); o.sp = Mathf.Lerp(o.sp, want, 1 - Mathf.Exp(-6 * dt)); o.p += d * Mathf.Min(m, o.sp * dt); if (o.talk > 0) Turn_(o, Toward(o.p, new Vector2(H.pos.x, H.pos.z)), 5, dt); else Turn_(o, Mathf.Atan2(d.x, d.y), 7, dt); Place(o, H, dt); return;
                    }
                // turn round, one step back, sit
                case Ph.Down: Turn_(o, seat.yaw, 6, dt); o.p = Vector2.Lerp(seat.front, seat.p, .5f * Mathf.SmoothStep(0, 1, (o.t - .8f) / .8f) + .5f * Mathf.SmoothStep(0, 1, (o.t - 1.6f) / .7f)); if (o.t > 2.4f) { o.ph = Ph.Sits; o.t = 0; } break;
                case Ph.Sits: o.p = seat.p; o.yaw = seat.yaw; if (!sit && o.talk <= 0) { o.ph = Ph.Up; o.t = 0; } break;
                case Ph.Up: o.p = Vector2.Lerp(seat.p, seat.front, Mathf.SmoothStep(0, 1, o.t / 1.3f)); if (o.t > 1.4f) { o.ph = Ph.Stands; o.t = 0; } break;
            }
            if (o.rig == null) return; o.sp = Mathf.Lerp(o.sp, 0, 1 - Mathf.Exp(-6 * dt)); Place(o, H, dt);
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
            if (o.ph == Ph.Walks && !(o.talk > 0 && o.sp < .2f) || o.sp > .2f) { rate = 20; if (o.works && o.k.pace > 2 && o.talk <= 0) { CrewPlaces.Carry(T, q); thing = 0; } else { Array.Copy(Person.Rest, q, 29); free = true; } }
            else if (o.ph == Ph.Sits || o.ph == Ph.Down && o.t > 1.6f || o.ph == Ph.Up && o.t < .5f) { legs = true; rate = 6; Bench(o, H, T); if (o.k.sits == 2 && o.ph == Ph.Sits && o.talk <= 0) thing = 1; }
            else if (o.talk > 0) { CrewPlaces.Talk(T, s, q); }
            else if (!still || !o.works) { Array.Copy(Person.Rest, q, 29); free = true; }
            else if ((act == CrewAct.Moves || act == CrewAct.Juggle) && Clip(act, o, dt, q, out lift, out off)) { legs = true; rate = 30; }
            else { legs = CrewPlaces.Pose(act == CrewAct.Moves ? CrewAct.Stance : act == CrewAct.Juggle ? CrewAct.Spark : act, T, s, q); thing = act == CrewAct.List || act == CrewAct.Notes ? 0 : act == CrewAct.Read ? 1 : act == CrewAct.Hammer ? 2 : act == CrewAct.Cloth ? 3 : -1; }
            // the head follows whoever is close, as far as a neck goes
            if (o.far < 3.6f && !free && !(o.ph == Ph.Sits && o.k.sits == 1 && o.talk <= 0) && (o.talk > 0 || o.ph == Ph.Sits)) { float a = Mathf.DeltaAngle(o.yaw * Mathf.Rad2Deg, Toward(o.drawn, new Vector2(H.pos.x, H.pos.z)) * Mathf.Rad2Deg) * Mathf.Deg2Rad; if (Mathf.Abs(a) < 1.7f) { q[8] = -Mathf.Clamp(a, -1.05f, 1.05f) * .85f; q[7] = 0; } }
            r.Free = free; r.Steps = !legs; r.Busy = legs && o.ph == Ph.Stands; r.Set(new Vector3(o.drawn.x + off.x, lift, o.drawn.y + off.y), o.yaw, q, rate, dt); r.After(dt); o.head = new Vector3(o.drawn.x, o.Seated && o.ph == Ph.Sits ? 1.62f : 2.12f, o.drawn.y); Carry(o, thing); if (still && o.works && o.talk <= 0 && o.far < 26) Extra(o, act, T, dt);
        }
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
            if (meshes == null) meshes = new Mesh[5]; if (meshes[i]) return meshes[i]; var c = new Wild.Clay();
            if (i == 0) { Block(c, 0, 0, 0, .20f, .012f, .28f, "#6b4630", "#8a5c3a"); Block(c, 0, .012f, -.005f, .175f, .006f, .245f, "#f3ead2", "#fff8e6"); Block(c, 0, .014f, .125f, .07f, .014f, .025f, "#c98a2b", "#ffd36b"); for (int k = 0; k < 6; k++) Block(c, -.015f + .012f * (k % 2), .0185f, .075f - k * .032f, .11f - .02f * (k % 3), .0012f, .006f, "#6a6076"); }
            else if (i == 1) { foreach (int s in new[] { -1, 1 }) { Block(c, s * .088f, .012f, 0, .176f, .010f, .25f, "#7a2f3a", "#a33b48", 0, 0, s * 9); Block(c, s * .082f, .022f, 0, .160f, .016f, .23f, "#e9dcc0", "#fff6e0", 0, 0, s * 9); } }
            else if (i == 2) { c.Turn(new[] { .012f, 0, .014f, .14f, .012f, .30f }, 8, M(0, 0, -.06f, 90, 0, 0), "#7a4a28", "#b07a48"); Block(c, 0, -.055f, .235f, .045f, .11f, .045f, "#6f7488", "#b9c0d2"); }
            else if (i == 3) { Block(c, 0, -.30f, 0, 1, .30f, .006f, "#b5473c", "#d96a55"); Block(c, 0, -.06f, 0, 1.002f, .02f, .010f, "#ffd36b"); }
            else
            {
                foreach (int s in new[] { -1, 1 }) { Block(c, s * 1.32f, 0, 0, .13f, 2.35f, .13f, "#5b4032", "#7d5a42"); Block(c, s * 1.32f, 0, 0, .26f, .16f, .26f, "#8d8478", "#b7ad9c"); } Block(c, 0, .86f, 0, 2.52f, 1.16f, .06f, "#94694a", "#b98a5e"); Block(c, 0, .80f, .01f, 2.62f, .08f, .12f, "#5b4032", "#7d5a42"); Block(c, 0, 2.0f, .01f, 2.62f, .08f, .12f, "#5b4032", "#7d5a42"); Block(c, 0, 2.36f, .17f, 3.0f, .05f, .48f, "#35717c", "#4c97a2", 24); Block(c, 0, 2.36f, -.17f, 3.0f, .05f, .48f, "#2b5d67", "#3f8590", -24);
                var paper = new[] { "#fff3d6", "#f4e2b8", "#ffe9e0", "#e6f0e4", "#fff3d6" }; var R = new System.Random(5); for (int k = 0; k < 9; k++) { float w = .24f + .10f * (float)R.NextDouble(), h = .28f + .12f * (float)R.NextDouble(), x = -1.02f + (k % 5) * .50f + (k > 4 ? .24f : 0), y = k > 4 ? .93f : 1.45f; if (Mathf.Abs(x) > 1.08f) continue; Block(c, x, y, .036f, w, h, .008f, paper[k % 5], null, 0, 0, (float)R.NextDouble() * 9 - 4.5f); c.Ball(new Vector3(x, y + h - .03f, .05f), Vector3.one * .016f, "#b5473c", "#e0705c", 0, 1, 6); for (int n = 0; n < 4; n++) Block(c, x, y + h * .72f - n * .055f, .046f, w * (n == 3 ? .4f : .66f), .010f, .003f, "#6a6076"); }
            }
            return meshes[i] = c.Made("Crew thing " + i);
        }
        static GameObject Thing(int i, Transform up) { var g = new GameObject("Crew thing " + i); g.transform.SetParent(up, false); g.AddComponent<MeshFilter>().sharedMesh = Shape(i); var r = g.AddComponent<MeshRenderer>(); r.sharedMaterial = Mats.Actor; r.shadowCastingMode = i == 4 ? UnityEngine.Rendering.ShadowCastingMode.On : UnityEngine.Rendering.ShadowCastingMode.Off; return g; }
        static void Things(One o)
        {
            o.things = new GameObject[4]; Action<int> need = i => { if (o.things[i]) return; o.things[i] = Thing(i, o.rig.root); o.things[i].SetActive(false); }; if (o.k.sits == 2) need(1); foreach (var s in o.k.work) { if (s.act == CrewAct.List || s.act == CrewAct.Notes) need(0); if (s.act == CrewAct.Read) need(1); if (s.act == CrewAct.Hammer) need(2); if (s.act == CrewAct.Cloth) need(3); }
            if (!board) { board = Thing(4, null); board.name = "Notice board"; board.transform.SetPositionAndRotation(new Vector3(CrewPlaces.Board.x, 0, CrewPlaces.Board.y), Quaternion.Euler(0, CrewPlaces.BoardYaw * Mathf.Rad2Deg, 0)); }
        }
        // the palms are where the body has them; what lies in them is laid level to the eyes
        static void Carry(One o, int which)
        {
            for (int i = 0; i < 4; i++) { var g = o.things[i]; if (g && g.activeSelf != (i == which)) g.SetActive(i == which); } if (which < 0 || !o.things[which]) return; Vector3 R = o.rig.b[11].position, L = o.rig.b[15].position; var y = Quaternion.Euler(0, o.yaw * Mathf.Rad2Deg, 0); var t = o.things[which].transform;
            if (which == 0) t.SetPositionAndRotation(L + y * new Vector3(.05f, .035f, .06f), y * Quaternion.Euler(-38, 8, 0)); else if (which == 1) t.SetPositionAndRotation((L + R) / 2 + y * new Vector3(0, .02f, .04f), y * Quaternion.Euler(-42, 0, 0)); else if (which == 2) t.SetPositionAndRotation(R, o.rig.b[11].rotation);
            else { var d = R - L; float w = d.magnitude; if (w < .02f) { d = y * Vector3.right; w = .02f; } t.SetPositionAndRotation((L + R) / 2 + Vector3.up * .02f, Quaternion.LookRotation(Vector3.Cross(d, Vector3.up).sqrMagnitude > 1e-6f ? Vector3.Cross(d, Vector3.up) : y * Vector3.forward, Vector3.up)); t.localScale = new Vector3(w + .04f, 1, 1); }
        }
        // a little light and noise with it
        static readonly Color Mint = new Color(.45f, .95f, .80f), Amber = new Color(1, .72f, .32f), Rose = new Color(1, .50f, .62f); static float beatWas = -1;
        static void Extra(One o, CrewAct act, float T, float dt)
        {
            if (act == CrewAct.Hammer) { float u = CrewPlaces.Beat(T, o.seed); if (u >= .78f && beatWas < .78f && beatWas >= 0) { var p = o.rig.b[11].TransformPoint(0, 0, .22f); Fx.Bits(p, 3, Amber, 1.2f, 4, .3f, .022f); if (o.far < 11) Sfx.Play("tick", .30f, .75f, p); } beatWas = u; }
            else if (act == CrewAct.Spark) { float k = CrewPlaces.Flare(T, o.seed); var p = o.rig.b[11].position + Vector3.up * (.12f + .10f * k); var c = Color.Lerp(Mint, Amber, .5f + .5f * Mathf.Sin(o.seed + T * .5f)); if (k > .03f) { Fx.Dot(p, .05f + .12f * k, c, .55f * k); Fx.Star(p, .05f + .09f * k, T * 3, c, .9f * k); if (k > .5f && UnityEngine.Random.value < dt * 5) Fx.Bits(p, 1, c, .6f, -.6f, .7f, .022f); } }
            else if (act == CrewAct.Juggle && clips != null) { float u = Mathf.Repeat(o.t, 7.6f); if (u > .5f && u < 5.4f) { float s = Mathf.Sin(o.yaw), z = Mathf.Cos(o.yaw); var f = new Vector3(s, 0, z); var r = new Vector3(z, 0, -s); for (int i = 0; i < 3; i++) { float k = Mathf.Repeat(u * 1.1f + i / 3f, 1); Fx.Star(new Vector3(o.drawn.x, 1.25f + 2.4f * k * (1 - k), o.drawn.y) + f * .35f + r * Mathf.Lerp(-.3f, .3f, k), .13f, T * 6, i == 0 ? Mint : i == 1 ? Amber : Rose, .95f); } } }
        }

        // ---- a word ----
        static void Speak(One o)
        {
            var l = o.works ? o.k.busy : o.k.idle; bool tells = o.works && o.now != ""; int n = l.Length + (tells ? 1 : 0), i = o.said++ % n; o.line = tells ? i == 0 ? "Right now: " + o.now : l[i - 1] : l[i]; o.lw = 0; o.talk = 5.5f; o.until = Time.unscaledTime + 5.5f; foreach (var e in all) if (e != o) e.until = 0; Sfx.Play("tick", .4f, 1.2f);
        }
        static void Away(One o) { if (o.rig != null) o.rig.Destroy(); o.rig = null; o.things = null; o.soon = true; o.way.Clear(); o.until = 0; o.talk = 0; }
        void Clear() { foreach (var o in all) Away(o); all.Clear(); if (names) names.enabled = false; if (board) Destroy(board); board = null; if (meshes != null) foreach (var m in meshes) if (m) Destroy(m); meshes = null; clips = null; opening = null; gone = false; known = null; dirty = true; look = 0; CrewPlaces.Stands.Clear(); CrewNews.Drop(); }

        // ---- names over their heads, and what they say. Drawn like the names of the other players (NetPlay) ----
        class CrewNames : MonoBehaviour
        {
            GUIStyle st; Font body, bold; readonly GUIContent c = new GUIContent();
            void Awake() { useGUILayout = false; }
            void OnGUI()
            {
                if (Event.current.type != EventType.Repaint || Cam.Watch != null || !Cam.C || Game.NoHud || Game.Now != Mode.City || Hud.Open || Menus.win != Win.None) return; if (st == null) { st = new GUIStyle(GUI.skin.label) { richText = false, wordWrap = false, clipping = TextClipping.Overflow }; body = Resources.Load<Font>("SpireFonts/Kanit-Regular"); bold = Resources.Load<Font>("SpireFonts/Kanit-SemiBold"); }
                float k = Screen.height / 1080f; var keep = GUI.matrix; GUI.matrix = Matrix4x4.Scale(new Vector3(k, k, 1)); GUI.depth = 6; foreach (var o in all) if (o.rig != null && !o.soon) One_(o, k); GUI.matrix = keep;
            }
            void One_(One o, float k)
            {
                var v = Cam.C.WorldToScreenPoint(o.head); if (v.z < .3f || v.z > 34) return; float x = v.x / k, y = (Screen.height - v.y) / k, A = Mathf.Clamp01((34 - v.z) / 8), near = Mathf.Clamp01((15 - v.z) / 4); Put(x - 200, y - 26 - 18 * near, 400, 26, o.name, 19, o.works ? new Color(1, .90f, .62f, A) : new Color(.86f, .90f, 1, A), true); if (near > 0) Put(x - 200, y - 22, 400, 20, o.under, 14, new Color(.92f, .95f, 1, A * near), false);
                float T = Time.unscaledTime; if (T > o.until) return; st.font = body; st.fontSize = 19; st.alignment = TextAnchor.UpperCenter; if (o.lw == 0) { c.text = o.line; st.wordWrap = false; o.lw = Mathf.Min(340, st.CalcSize(c).x + 8); st.wordWrap = true; o.lh = st.CalcHeight(c, o.lw); }
                float a = Mathf.Clamp01((o.until - T) * 2), top = y - 58 - o.lh; var was = GUI.color; GUI.color = new Color(.07f, .09f, .20f, .80f * a); GUI.DrawTexture(new Rect(x - o.lw / 2 - 12, top - 4, o.lw + 24, o.lh + 10), Texture2D.whiteTexture); GUI.color = was; st.wordWrap = true; Put(x - o.lw / 2, top, o.lw, o.lh, o.line, 19, new Color(1, 1, 1, a), false); st.wordWrap = false;
            }
            void Put(float x, float y, float w, float h, string s, int size, Color c, bool strong) { st.font = strong ? bold : body; st.fontSize = size; st.alignment = TextAnchor.UpperCenter; st.normal.textColor = new Color(.05f, .03f, .14f, c.a * .75f); GUI.Label(new Rect(x + 1, y + 2, w, h), s, st); st.normal.textColor = c; GUI.Label(new Rect(x, y, w, h), s, st); }
        }

#if UNITY_EDITOR
        // to see both without waiting for the file: while the game plays, in the city
        [UnityEditor.MenuItem("Spire/Agents in the city/All at work", priority = 60)] static void TryWork() { Try = 1; look = 0; }
        [UnityEditor.MenuItem("Spire/Agents in the city/All resting", priority = 61)] static void TryRest() { Try = -1; look = 0; }
        [UnityEditor.MenuItem("Spire/Agents in the city/As the file says", priority = 62)] static void TryFile() { Try = 0; look = 0; }
#endif
    }
}
