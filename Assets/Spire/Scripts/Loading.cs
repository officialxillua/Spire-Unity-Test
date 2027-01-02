// The picture that covers the game until a place is ready (Owen, 30 December: "it waits to put you in so it loads the area first ... just a loading screen").
// It comes when a hero is chosen, on the way back from the Spire, into its levels, and by itself whenever the hero is suddenly far away (travel, dying, dev menu, into and out of the great tower). Not at the doors of houses.
// Behind it the eye turns once round the hero, so that everything there has been drawn once; the people close by are dressed several at a time instead of one after the other; and it goes when the pictures come evenly.
// Nobody can walk or be hurt meanwhile (In.Chat, Hero.inv), and the others see the hero only afterwards (NetPlay.Stand). At least 1 second, at most 20 after the work itself.
// At the very start it covers the making of the world, which Game does in parts (Game.Building, Game.Built): the bar shows how far that is, and nothing is counted until it stands.
// It also keeps count of what is made (Lean.Lap): a loading says where its time went, and a long picture while walking in Floor One is said in the Console
// with what was made in it (at most 60 lines in a session), so that the next thing to spread out is known and not guessed.
// It can not stay: a self-test (In.Robot) ends it at once and is never held by it, a fault in what it counts is said once and counted as nothing, and after 30 seconds of running pictures it goes whatever happens.
using System;
using System.Collections.Generic;
using UnityEngine;

namespace SpireTest
{
    [DefaultExecutionOrder(-950)]
    public class Loading : MonoBehaviour
    {
        /// how far the work is, and when it is done. Knows nothing of Unity, so that it can be tried out alone
        public class Gauge
        {
            public const float Least = 1, Most = 20, Stuck = 4, Thin = 3; const int Even = 8; public float Short = Least; public bool Plain; // Short: the least time of this one. Plain: over a menu, where nothing is to be made: two quick pictures one after the other are enough (measured in Owen's editor: 12 s of waiting for even ones there)
            public float T, Bar; public bool Done, Late; readonly Dictionary<string, float> took = new Dictionary<string, float>(); readonly float[] last = new float[Even]; int calm, was = -1, most, quick; float moved, thin, still, lead, longest; bool first = true;
            /// one picture. dt: how long the last one took; seen: the share of the views that have been drawn; left: how many people are still missing
            public void Step(float dt, float seen, int left, bool works, bool sounds)
            {
                if (Done) return; if (first) lead = dt; /* the work itself, in the first picture, is no waiting */ T += dt; if (left != was) { was = left; moved = T; } most = Math.Max(most, left);
                bool people = left > 0 && T - moved < Stuck; works &= thin < Thin; // whoever does not get on is not waited for
                bool first_ = first; string now = first ? "place" : seen < 1 ? "first pictures" : people ? "people" : works ? "simpler bodies" : sounds && T < 8 ? "sounds" : "evening out"; first = false; float v; took.TryGetValue(now, out v); took[now] = v + dt;
                if (now == "simpler bodies") thin += dt; if (now == "evening out") { last[calm % Even] = dt; calm++; still += dt; quick = dt < .2f ? quick + 1 : 0; } else calm = quick = 0; if (!first_) longest = Math.Max(longest, dt);
                bool even = false; if (calm >= Even) { float a = 1e9f, b = 0; foreach (float q in last) { a = Math.Min(a, q); b = Math.Max(b, q); } even = b <= a * 1.7f + .005f; }
                bool ready = Plain ? quick >= 2 || calm >= Even : even || still > 2; Late = T - lead >= Most; Done = Late || T >= Short && ready;
                float want = .35f * seen + (seen < 1 ? 0 : .5f * (people ? 1 - left / (float)most : 1) + (people ? 0 : (works ? 0 : .05f) + .1f * Math.Min(1, calm / (float)Even)));
                Bar = Done ? 1 : Math.Max(Bar, Short <= 0 ? want : Math.Min(want, T / Short)); // never back
            }
            public string Says() { var l = new List<KeyValuePair<string, float>>(took); l.Sort((a, b) => b.Value.CompareTo(a.Value)); var c = System.Globalization.CultureInfo.InvariantCulture; string s = "Spire: loading " + T.ToString("0.0", c) + " s"; foreach (var q in l) if (q.Value >= .05f) s += ", " + q.Key + " " + q.Value.ToString("0.0", c); return s + ", longest picture " + longest.ToString("0.00", c) + (Late ? " (stopped waiting)" : ""); }
        }

        static Loading me; static bool on; static Gauge g; static Action act; static readonly List<Action> after = new List<Action>(); static string place = "", tip = ""; static float fade, shown, began, asked, up; static int painted, views, thinAt = -9; static bool fast, told, making; static float from; const int Round = 16; const float Wall = 30, Made = .9f; // Made: how much of the bar the making of the world takes at the start // two pictures for each of eight views
        /// true while the picture covers the game
        public static bool On { get { return on && !In.Robot; } } // never in the way of a self-test, not even in the picture before Update has seen it
        /// true while nothing of the game is to be seen behind it: what draws itself beside the HUD stays away (the pet button lay on the loading screen)
        public static bool Hides { get { return fade >= 1 && !In.Robot; } }
        /// while it is up there is time for more in one picture: is some of it left?
        public static bool Room { get { return on && act == null && Time.realtimeSinceStartup - began < .045f; } }
        /// PeopleFar works at a simpler body
        public static void Thins() { thinAt = Time.frameCount; }
        /// for what should be seen when the picture has gone; at once if there is none
        public static void After(Action a) { if (on) after.Add(a); else a(); }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void Zero() { me = null; on = false; g = null; act = null; after.Clear(); fade = 0; thinAt = -9; fast = told = making = false; from = 0; whom = null; laps.Clear(); whole.Clear(); usual = 1 / 60f; saidAt = -9; saidN = 0; }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)] static void Boot() { if (me || Application.isBatchMode || !Game.I) return; var o = new GameObject("Loading"); DontDestroyOnLoad(o); me = o.AddComponent<Loading>(); me.useGUILayout = false; Begin("Spire: Floor One"); }

        /// the picture first, then the work behind it
        /// takes: how long it comes over what was there. glide: from the main menu, the logo moves from its place there to the one here while the rest changes (Owen, 1 January: a smooth way over)
        static float takes = .18f; static bool glide; static float Soft(float v) { v = Mathf.Clamp01(v); return v * v * (3 - 2 * v); }
        /// 0 to 1: how far the main menu is gone already, 0 while nobody leaves it
        public static float Leaving { get { return on && glide && act != null ? Mathf.Clamp01(fade) : 0; } }
        public static void Go(string name, Action a, float takes = .18f, bool glide = false) { Loading.takes = Mathf.Max(.05f, takes); Loading.glide = glide; Go_(name, a); }
        static void Go_(string name, Action a) { if (!me || In.Robot || on) { if (on && act == null) place = name; Game.Next = a; return; } float f = fade; Begin(name); if (!on) { Game.Next = a; return; } act = a; fade = f; painted = 0; asked = Time.unscaledTime; }
        /// from now on the game is covered until the place round the hero is ready
        public static void Begin(string name = null)
        {
            if (!me || In.Robot) return;
            // already up and at work, and now it is another place: the same picture, counted anew
            if (on) { if (act == null && g != null && g.T > 0 && !making) { g = new Gauge(); views = 0; shown = 0; from = 0; place = name ?? Spot_(); } return; }
            on = true; whole.Clear(); g = new Gauge(); act = null; fade = 1; shown = 0; views = 0; up = 0; told = making = false; from = 0; began = Time.realtimeSinceStartup; place = name ?? Spot_(); try { tip = Tip(); } catch (Exception) { tip = ""; }
            // the keeper does not measure meanwhile: Lean.Tick asks Loading.On. (Lean.Still is left alone: a self-test sets it in its first picture, while the picture of the start is still up.)
        }
        static string Spot_() { try { return Menus.Spot(); } catch (Exception) { return "Floor One"; } }
        static void Fault(Exception e) { if (!told) { told = true; Debug.LogException(e); } }
        static bool Resting { get { return Lean.Rest && !Application.isFocused && !Application.isEditor; } }
        static void End(bool rates = true)
        {
            if (!on) return; on = false; act = null; if (fast && rates && !Resting) QualitySettings.vSyncCount = Gfx.Sync; fast = false; if (Calm.On && rates) GC.Collect(); /* a whole round of collecting now, while the picture still covers the game, so that the next one is far off when one plays (run 7: every round ends with a piece of 11 to 12 ms) */ foreach (var a in after) try { a(); } catch (Exception e) { Debug.LogException(e); } after.Clear();
        }

        // ---- what was made, and the long pictures ----
        static readonly Dictionary<string, double> laps = new Dictionary<string, double>(), whole = new Dictionary<string, double>(); static float usual = 1 / 60f, saidAt = -9; static int saidN;
        static string Top(Dictionary<string, double> d, double least) { var l = new List<KeyValuePair<string, double>>(d); l.Sort((a, b) => b.Value.CompareTo(a.Value)); string s = ""; int n = 0; foreach (var q in l) if (q.Value >= least && n++ < 7) s += (s == "" ? "" : ", ") + q.Key + " " + q.Value.ToString("0", System.Globalization.CultureInfo.InvariantCulture); return s; }
        // once for every picture, before anything else: laps holds what was made in the picture before
        static void Long()
        {
            if (In.Robot || Time.captureDeltaTime > 0) { if (Lean.Laps == laps) Lean.Laps = null; return; } /* a test counts for itself */ if (Lean.Laps == null) Lean.Laps = laps; if (Lean.Laps != laps) return;
            float dt = Time.unscaledDeltaTime; if (on) { foreach (var q in laps) { double v; whole.TryGetValue(q.Key, out v); whole[q.Key] = v + q.Value; } laps.Clear(); return; }
            bool play = fade <= 0 && Game.I && !Game.Building && Game.Now == Mode.City && Game.I.hero != null && !Hud.Open && Application.isFocused && Cam.Watch == null;
            if (play && dt > .05f && dt > usual * 2.2f && saidN < 60 && Time.unscaledTime - saidAt > 1.5f)
            {
                saidAt = Time.unscaledTime; saidN++; var p = Game.I.hero.pos; string made = Top(laps, .5);
                Debug.Log("Spire: a long picture, " + (dt * 1000).ToString("0") + " ms (usual " + (usual * 1000).ToString("0") + ") at " + p.x.ToString("0") + " " + p.z.ToString("0") + (Inside.On ? ", in a room" : Cave.On ? ", in a cave" : "") + ", " + Spot_() + ". Made in it, ms: " + (made == "" ? "nothing that is counted" : made));
            }
            if (play && dt < .25f) usual = Mathf.Lerp(usual, dt, .05f); laps.Clear();
        }

        void Update()
        {
            try { Long(); Calm.Collector(); } catch (Exception e) { Fault(e); }
            began = Time.realtimeSinceStartup; if (!on) { fade = Mathf.MoveTowards(fade, 0, Mathf.Min(Time.unscaledDeltaTime, .05f) / .6f); return; } if (In.Robot || !Game.I) { var a = act; End(false); fade = 0; if (a != null) Game.Next = a; return; } // a test sets its own rate
            if (!Game.Building) up += Mathf.Min(Time.unscaledDeltaTime, .25f); if (up > Wall) { Debug.LogWarning("Spire: the loading picture was taken away after " + Wall + " s of pictures. " + (g != null ? g.Says() : "") + ". " + place); var a = act; End(); if (a != null) Game.Next = a; return; } // whatever went wrong: nobody stays behind it
            if (act != null) { fade = Mathf.MoveTowards(fade, 1, Mathf.Min(Time.unscaledDeltaTime, .05f) / takes); if ((fade < 1 || painted < 2) && Time.unscaledTime - asked < 1 + takes) return; var a = act; act = null; try { a(); } catch (Exception e) { Debug.LogException(e); } }
            var H = Game.I.hero; if (H != null) { H.inv = Mathf.Max(H.inv, .1f); Hero.Calmly = Time.unscaledTime + .4f; }
        }

        // ---- whoever is suddenly somewhere else ----
        static Hero whom; static Vector3 at; static bool maze, cave, room;
        static void Watch()
        {
            var H = Game.I ? Game.I.hero : null; bool city = H != null && Game.Now == Mode.City; if (!city) { whom = null; return; }
            bool in_ = Inside.On || Inn.In, same = whom == H, far = (H.pos - at).sqrMagnitude > 60 * 60, tower = Cave.Maze != maze, hole = Cave.On != cave || in_ != room; whom = H; at = H.pos; maze = Cave.Maze; cave = Cave.On; room = in_; if (!same || on || In.Robot || Cam.Watch != null) return;
            // the caves have a darkness of their own, and a door is a door
            if (tower || far && !hole && !Cave.On) Begin();
        }

        void LateUpdate()
        {
            try { Watch(); } catch (Exception e) { Fault(e); } if (!on && Game.Building) Begin("Spire: Floor One"); /* a world made anew without a new start of the program */ if (!on || act != null || In.Robot) return;
            // the world is still being made (Game.Awake in parts): the bar is how far that is, and nothing is counted yet
            if (Game.Building) { making = true; shown = Mathf.MoveTowards(shown, Game.Built * Made, Time.unscaledDeltaTime * 2.5f); return; }
            if (Cloud.Settling) { making = true; shown = Mathf.MoveTowards(shown, Made, Time.unscaledDeltaTime * 2.5f); return; } /* the account may still bring other heroes */
            // it stands. Only the menu is to come: no least time, just a few even pictures
            if (making) { making = false; from = Made; g = new Gauge { Short = .6f /* the hero on the stage puts his things on */, Plain = true }; Debug.Log("Spire: " + Game.Woke + (Isle.I ? "island: " + Isle.I.Report : "no island") + "; pictures: " + Kept.Taken + " taken from this computer (" + Kept.Early + " read ahead), " + Kept.Made + " pressed anew, " + Kept.Ms.ToString("0") + " ms on the main thread"); }
            bool pick = Game.Now == Mode.Pick; int left = 0; bool sounds = false;
            // whatever goes wrong in the counting: then there is nobody to wait for
            try { if (!pick) left = Towns.Left() + Giver.Left(); sounds = Soundscape.Waits; } catch (Exception e) { Fault(e); left = 0; }
            // where there is something to make, the screen's own rate would only hold it up. Not over the menu, and so never when a self-test begins
            if (!pick && !fast && !Resting) { fast = true; QualitySettings.vSyncCount = 0; }
            // the first step counts what came before it: the work itself
            g.Plain = pick; g.Step(Time.unscaledDeltaTime, pick ? 1 : views / (float)Round, left, Time.frameCount - thinAt < 8, sounds); shown = Mathf.MoveTowards(shown, from + (1 - from) * g.Bar, Time.unscaledDeltaTime * 2.5f);
            if (g.Done) { string made = Top(whole, 20); Debug.Log(g.Says() + ". " + place + (made == "" ? "" : ". Made, ms: " + made)); End(); return; }
            if (!pick && views < Round && Cam.C) { int k = views++ / 2 + 1; Cam.C.transform.rotation = Quaternion.Euler(4, Cam.Yaw * Mathf.Rad2Deg + k * 45, 0); }
        }

        // ---- what one sees ----
        static string K(Act a) { return In.Name(a); }
        static int said = -1;
        static string Tip()
        {
            var T = new[] { K(Act.Map) + " opens the map. The mist on it lifts where you have been", "A gold sign over somebody's head: there is work for you", "Hold " + K(Act.Sprint) + " to run", K(Act.Dodge) + " dodges. Dodge at the last moment and it is a perfect one", "Ctrl lets the mouse go", K(Act.LockOn) + " keeps your eye on one enemy", K(Act.Photo) + " takes a photo", "Turn the mouse wheel to come closer or stand further off", "Tab opens your book: hero, bag, skills and quests", "The shops have doors, and most of them are open", "Travellers with a wagon trade on the road", "Look into the wells and hollows of Floor One. Some go deeper than they seem" };
            int i = UnityEngine.Random.Range(0, T.Length); if (i == said) i = (i + 1) % T.Length; said = i; return T[i];
        }
        void OnGUI()
        {
            GUI.depth = -2000; /* always, also when nothing is painted: else it loses its place on top */ if (fade <= 0 || In.Robot || Event.current.type != EventType.Repaint) return; try { Mx.Begin(); bool over = Leaving > 0; Mx.A = over ? Soft(fade * 1.15f) : Soft(fade); Paint(place, tip, on ? shown : 1, over ? Soft(fade) : 1); } catch (Exception e) { Fault(e); } finally { Mx.A = 1; GUI.color = Color.white; GUI.matrix = Matrix4x4.identity; painted++; }
        }
        static void Paint(string name, string tip, float bar, float way = 1)
        {
            float W = Mx.W, H = Mx.H, c = W / 2; Mx.Box(0, 0, W, H, new Color(.045f, .10f, .165f)); Mx.Img("clouds", 0, H - W * .1875f + 40, W, W * .1875f, new Color(.80f, .88f, 1, .20f));
            // on the way from the main menu: the logo is there all the time and only moves (MainMenu draws it at 96, 26, 420 wide); the words come last and rise a little
            float mine = Mx.A, late = way < 1 ? Soft((way - .5f) / .5f) : 1, up = (1 - late) * 18; if (Looks.Logo) { if (way < 1) Mx.A = 1; float z = Mathf.Lerp(420, 380, way); Mx.Pic(Looks.Logo, Mathf.Lerp(96, c - 190, way), Mathf.Lerp(26, H * .5f - 400, way), z, z, Color.white); Mx.A = mine * late; }
            Mx.Head(c - 600, H * .5f + 20 + up, 1200, name, 50, Mx.Cream, TextAnchor.UpperCenter);
            float w = 520, y = H * .5f + 122 + up; Mx.Box(c - w / 2, y, w, 5, new Color(1, 1, 1, .13f), 2.5f); if (bar > .01f) Mx.Box(c - w / 2, y, w * bar, 5, Mx.Gold, 2.5f);
            Mx.Text(c - 600, y + 34, 1200, 32, tip, 20, Mx.Soft, TextAnchor.MiddleCenter);
        }
    }
    public static partial class Menus { /// the name of where the hero is
        public static string Spot() { if (Game.Now == Mode.Spire && Fight.Floor > 0) return DB.Floors[Fight.Floor - 1].n; string s = NearName(); return s == "" ? "Floor One" : s; } }
}
