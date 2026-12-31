// The picture that covers the game until a place is ready (Owen, 30 December: "it waits to put you in so it loads the area first ... just a loading screen").
// It comes when a hero is chosen, on the way back from the Spire, into its levels, and by itself whenever the hero is suddenly far away (travel, dying, dev menu, into and out of the great tower). Not at the doors of houses.
// Behind it the eye turns once round the hero, so that everything there has been drawn once; the people close by are dressed several at a time instead of one after the other; and it goes when the pictures come evenly.
// Nobody can walk or be hurt meanwhile (In.Chat, Hero.inv), and the others see the hero only afterwards (NetPlay.Stand). At least 1 second, at most 20.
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
            public const float Least = 1, Most = 20, Stuck = 4, Thin = 3; const int Even = 8;
            public float T, Bar; public bool Done, Late; readonly Dictionary<string, float> took = new Dictionary<string, float>(); readonly float[] last = new float[Even]; int calm, was = -1, most; float moved, thin, still; bool first = true;
            /// one picture. dt: how long the last one took; seen: the share of the views that have been drawn; left: how many people are still missing
            public void Step(float dt, float seen, int left, bool works, bool sounds)
            {
                if (Done) return; T += dt; if (left != was) { was = left; moved = T; } most = Math.Max(most, left);
                bool people = left > 0 && T - moved < Stuck; works &= thin < Thin; // whoever does not get on is not waited for
                string now = first ? "place" : seen < 1 ? "first pictures" : people ? "people" : works ? "simpler bodies" : sounds && T < 8 ? "sounds" : "evening out"; first = false; float v; took.TryGetValue(now, out v); took[now] = v + dt;
                if (now == "simpler bodies") thin += dt; if (now == "evening out") { last[calm % Even] = dt; calm++; still += dt; } else calm = 0;
                bool even = false; if (calm >= Even) { float a = 1e9f, b = 0; foreach (float q in last) { a = Math.Min(a, q); b = Math.Max(b, q); } even = b <= a * 1.7f + .005f; }
                bool ready = even || still > 2; Late = T >= Most; Done = Late || T >= Least && ready;
                float want = .35f * seen + (seen < 1 ? 0 : .5f * (people ? 1 - left / (float)most : 1) + (people ? 0 : (works ? 0 : .05f) + .1f * Math.Min(1, calm / (float)Even)));
                Bar = Done ? 1 : Math.Max(Bar, Math.Min(want, T / Least)); // never back
            }
            public string Says() { var l = new List<KeyValuePair<string, float>>(took); l.Sort((a, b) => b.Value.CompareTo(a.Value)); var c = System.Globalization.CultureInfo.InvariantCulture; string s = "Spire: loading " + T.ToString("0.0", c) + " s"; foreach (var q in l) if (q.Value >= .05f) s += ", " + q.Key + " " + q.Value.ToString("0.0", c); return s + (Late ? " (stopped waiting)" : ""); }
        }

        static Loading me; static bool on; static Gauge g; static Action act; static readonly List<Action> after = new List<Action>(); static string place = "", tip = ""; static float fade, shown, began, asked; static int painted, views, thinAt = -9; static bool still; const int Round = 16; // two pictures for each of eight views
        /// true while the picture covers the game
        public static bool On { get { return on; } }
        /// while it is up there is time for more in one picture: is some of it left?
        public static bool Room { get { return on && act == null && Time.realtimeSinceStartup - began < .045f; } }
        /// PeopleFar works at a simpler body
        public static void Thins() { thinAt = Time.frameCount; }
        /// for what should be seen when the picture has gone; at once if there is none
        public static void After(Action a) { if (on) after.Add(a); else a(); }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void Zero() { me = null; on = false; g = null; act = null; after.Clear(); fade = 0; thinAt = -9; }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)] static void Boot() { if (me || Application.isBatchMode || !Game.I) return; var o = new GameObject("Loading"); DontDestroyOnLoad(o); me = o.AddComponent<Loading>(); me.useGUILayout = false; Begin("Spire: Floor One"); }

        /// the picture first, then the work behind it
        public static void Go(string name, Action a) { if (!me || In.Robot || on) { Game.Next = a; return; } float f = fade; Begin(name); if (!on) { Game.Next = a; return; } act = a; fade = f; painted = 0; asked = Time.unscaledTime; }
        /// from now on the game is covered until the place round the hero is ready
        public static void Begin(string name = null)
        {
            if (!me || In.Robot || on) return; on = true; g = new Gauge(); act = null; fade = 1; shown = 0; views = 0; began = Time.realtimeSinceStartup; place = name ?? Menus.Spot(); tip = Tip(); still = Lean.Still; Lean.Still = true; // a loading is no measure of how quick the game is
            if (!Resting) QualitySettings.vSyncCount = 0;
        }
        static bool Resting { get { return Lean.Rest && !Application.isFocused && !Application.isEditor; } }
        static void End(bool rates = true)
        {
            if (!on) return; on = false; act = null; Lean.Still = still; if (rates && !Resting) QualitySettings.vSyncCount = Gfx.Sync; foreach (var a in after) try { a(); } catch (Exception e) { Debug.LogException(e); } after.Clear();
        }

        void Update()
        {
            began = Time.realtimeSinceStartup; if (!on) { fade = Mathf.MoveTowards(fade, 0, Mathf.Min(Time.unscaledDeltaTime, .05f) / .6f); return; } if (In.Robot || !Game.I) { var a = act; End(false); fade = 0; if (a != null) Game.Next = a; return; } // a test sets its own rate
            if (act != null) { fade = Mathf.MoveTowards(fade, 1, Mathf.Min(Time.unscaledDeltaTime, .05f) / .18f); if ((fade < 1 || painted < 2) && Time.unscaledTime - asked < 1) return; var a = act; act = null; try { a(); } catch (Exception e) { Debug.LogException(e); } }
            var H = Game.I.hero; if (H != null) H.inv = Mathf.Max(H.inv, .1f);
        }

        // ---- whoever is suddenly somewhere else ----
        static Hero whom; static Vector3 at; static bool maze, cave;
        static void Watch()
        {
            var H = Game.I ? Game.I.hero : null; bool city = H != null && Game.Now == Mode.City; if (!city) { whom = null; return; }
            bool same = whom == H, far = (H.pos - at).sqrMagnitude > 60 * 60, tower = Cave.Maze != maze, hole = Cave.On != cave; whom = H; at = H.pos; maze = Cave.Maze; cave = Cave.On; if (!same || on || Cam.Watch != null) return;
            // the caves have a darkness of their own
            if (tower || far && !hole && !Cave.On) Begin();
        }

        void LateUpdate()
        {
            Watch(); if (!on || act != null) return; bool pick = Game.Now == Mode.Pick;
            // the first step counts what came before it: the work itself
            g.Step(Time.unscaledDeltaTime, pick ? 1 : views / (float)Round, pick ? 0 : Towns.Left() + Giver.Left(), Time.frameCount - thinAt < 8, Soundscape.Waits); shown = Mathf.MoveTowards(shown, g.Bar, Time.unscaledDeltaTime * 2.5f);
            if (g.Done) { Debug.Log(g.Says() + ". " + place); End(); return; }
            if (!pick && views < Round && Cam.C) { int k = views++ / 2 + 1; Cam.C.transform.rotation = Quaternion.Euler(4, Cam.Yaw * Mathf.Rad2Deg + k * 45, 0); }
        }

        // ---- what one sees ----
        static string K(Act a) { return In.KeyText(In.Keys[(int)a]); }
        static int said = -1;
        static string Tip()
        {
            var T = new[] { K(Act.Map) + " opens the map. The mist on it lifts where you have been", "A gold sign over somebody's head: there is work for you", "Hold " + K(Act.Sprint) + " to run", K(Act.Dodge) + " dodges. Dodge at the last moment and it is a perfect one", "Ctrl lets the mouse go", K(Act.LockOn) + " keeps your eye on one enemy", K(Act.Photo) + " takes a photo", "Turn the mouse wheel to come closer or stand further off", "Tab opens your book: hero, bag, skills and quests", "The shops have doors, and most of them are open", "Travellers with a wagon trade on the road", "Look into the wells and hollows of Floor One. Some go deeper than they seem" };
            int i = UnityEngine.Random.Range(0, T.Length); if (i == said) i = (i + 1) % T.Length; said = i; return T[i];
        }
        void OnGUI()
        {
            if (fade <= 0 || Event.current.type != EventType.Repaint) return; GUI.depth = -2000; Mx.Begin(); Mx.A = fade * fade * (3 - 2 * fade); Paint(place, tip, on ? shown : 1); Mx.A = 1; GUI.color = Color.white; GUI.matrix = Matrix4x4.identity; painted++;
        }
        static void Paint(string name, string tip, float bar)
        {
            float W = Mx.W, H = Mx.H, c = W / 2; Mx.Box(0, 0, W, H, new Color(.045f, .10f, .165f)); Mx.Img("clouds", 0, H - W * .1875f + 40, W, W * .1875f, new Color(.80f, .88f, 1, .20f));
            if (Looks.Logo) Mx.Pic(Looks.Logo, c - 190, H * .5f - 400, 380, 380, Color.white);
            Mx.Head(c - 600, H * .5f + 20, 1200, name, 50, Mx.Cream, TextAnchor.UpperCenter);
            float w = 520, y = H * .5f + 122; Mx.Box(c - w / 2, y, w, 5, new Color(1, 1, 1, .13f), 2.5f); if (bar > .01f) Mx.Box(c - w / 2, y, w * bar, 5, Mx.Gold, 2.5f);
            Mx.Text(c - 600, y + 34, 1200, 32, tip, 20, Mx.Soft, TextAnchor.MiddleCenter);
        }
    }
    public static partial class Menus { /// the name of where the hero is
        public static string Spot() { if (Game.Now == Mode.Spire && Fight.Floor > 0) return DB.Floors[Fight.Floor - 1].n; string s = NearName(); return s == "" ? "Floor One" : s; } }
}
