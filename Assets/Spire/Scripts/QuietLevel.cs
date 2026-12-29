// The quiet levels of the tower: once its lord is relieved, one may visit a level in peace. No waves, no lord to beat, but the people who live there, what they say, and their quests. By Billy.
// Words, people, things and quests stand in Resources/SpireMenus/quietlevels.json. What needs more than talking (a fight, sneaking, a puzzle on the ice) is in QuietPlay.cs.
// Off for players: "on" in that file. In the editor: menu Spire > Quiet levels. While it is off nothing here runs, and the runs with waves are never touched.
// Conditions: new:q on:q done:q dec:q (to be decided) p:q=part mem:word, ! turns one round. What an answer does: take:q do:key choose:q:n mem:word un:word run:play
using System;
using System.Collections.Generic;
using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace SpireTest
{
    public partial class QuietLevel : MonoBehaviour
    {
        [Serializable] public class StartD { public string when, go; }
        [Serializable] public class SayD { public string t, go, when, act; }
        [Serializable] public class NodeD { public string id, who, t, keep, empty, no, act, go; public SayD[] o; public string[] words; public StartD[] wrong; }
        [Serializable] public class ManD { public string id, n, trade, when, foe; public bool fem; public float x, z; public StartD[] starts; }
        [Serializable] public class ThingD { public string id, say, when, look; public float x, z, r; public StartD[] starts; }
        [Serializable] public class PlaceD { public int n; public ManD[] people; public ThingD[] things; public NodeD[] nodes; }
        [Serializable] public class TaleD { public int no, level; public string id; public QuestD q; }
        [Serializable] class FileD { public bool on; public TaleD[] quests; public PlaceD[] levels; }
        static FileD file; static FileD F { get { if (file == null) { var t = Resources.Load<TextAsset>("SpireMenus/quietlevels"); try { file = t ? JsonUtility.FromJson<FileD>(t.text) : null; } catch (Exception e) { Debug.LogException(e); } if (file == null) file = new FileD(); if (file.quests == null) file.quests = new TaleD[0]; if (file.levels == null) file.levels = new PlaceD[0]; } return file; } }

        // ---- what the rest of the game asks ----
        /// places in the save. A number in the file never changes its quest
        public const int Many = 32;
        /// only in the editor: as if it were on, and all levels were relieved
        public static bool Try;
        public static bool Any { get { return Try || F.on; } }
        /// one falls in the Spire, and has seen what hangs below it: then the page says who gave the push upwards
        public static bool Caught { get { return Any && Is("done:web"); } }
        /// one is on a quiet level now
        public static bool On { get { return L != null; } }
        public static QuestD Of(int no) { if (!Any) return null; var t = Array.Find(F.quests, q => q.no == no); return t == null ? null : t.q; }
        /// may this level be visited: it has people, and its lord is relieved
        public static bool May(int n) { return Any && Array.Exists(F.levels, l => l.n == n) && (Try || Game.I != null && Game.I.Best > n); }
        public static void Go(int n) { Game.Next = () => { Game.I.Enter(n); if (Game.Now == Mode.Spire) Arrive(n); }; }

        /// a quest is given up: what it has written down goes with it, or it could never be done again. Quests.cs says so
        public static void Dropped(string id) { int no; if (id[0] != 'l' || !int.TryParse(id.Substring(1), out no)) return; var t = Array.Find(F.quests, q => q.no == no); if (t == null) return; Mem.RemoveAll(s => Array.Exists(Own(t.id), o => s == o || o.EndsWith("*") && s.StartsWith(o.Substring(0, o.Length - 1)))); if (L != null && t.level == L.n) Halt(t.id); }
        // what a quest has written down, taken back so that it can be done again
        static string[] Own(string id) { return id == "gate" ? new[] { "s_*", "off_*", "lamp*" } : id == "step" ? new[] { "edda*", "corvin*", "halm*" } : id == "cushion" ? new[] { "seencushion" } : id == "lost" ? new[] { "hold_*", "g_*" } : id == "visit" ? new[] { "x_*", "thaw", "chart" } : id == "snow" ? new[] { "l_*" } : id == "tenth" ? new[] { "page_*" } : id == "web" ? new[] { "neworder", "rested" } : id == "knife" ? new[] { "heard_joost", "saw_blade", "joost_*" } : id == "vows" ? new[] { "vow_right" } : new string[0]; }

        // ---- being there ----
        static QuietLevel I; static PlaceD L; static Hero P; static readonly Dictionary<string, Person> men = new Dictionary<string, Person>(); static GameObject props; static string sign = "";
        static NodeD node; static ManD with; static readonly List<SayD> can = new List<SayD>(); static readonly List<string> words = new List<string>(); static float age, soon; static Spot spot; static bool held;
        static readonly List<string> notes = new List<string>(); static float quiet;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void Reset() { I = null; file = null; Try = false; L = null; P = null; men.Clear(); props = null; sign = ""; node = null; with = null; notes.Clear(); held = false; told_.Clear(); tide = 6; marks.Clear(); PlayReset(); }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)] static void Begin() { if (I || Application.isBatchMode) return; var g = new GameObject("Quiet levels"); DontDestroyOnLoad(g); I = g.AddComponent<QuietLevel>(); }

        static void Arrive(int n)
        {
            Leave(); Fight.Clear(); Fight.Floor = n; Fight.Wave = 0; P = Game.I.hero; P.peace = true; P.drawn = false; P.rig.Armed(false); L = Array.Find(F.levels, l => l.n == n); if (L == null) return; notes.Clear(); quiet = 0; PlayBegin(); Say(n == 1 ? "The Gate, in peace. Nobody is fighting here today" : DB.Floors[n - 1].n + ", in peace. Its lord has been relieved");
        }
        static void Leave() { Shut(); PlayEnd(); foreach (var m in men.Values) m.Destroy(); men.Clear(); if (props) Destroy(props); props = null; sign = ""; L = null; P = null; notes.Clear(); }

        // ---- conditions, and what follows from an answer ----
        static List<string> Mem { get { var q = Quests.Me; return q.mem ?? (q.mem = new List<string>()); } }
        static Quest Tale(string id) { var t = Array.Find(F.quests, q => q.id == id); return t == null ? null : Quests.Get("l" + t.no); }
        public static bool Is(string when)
        {
            if (string.IsNullOrEmpty(when)) return true; foreach (var w in when.Split(' '))
            {
                bool not = w[0] == '!'; var s = not ? w.Substring(1) : w; int c = s.IndexOf(':'); string k = s.Substring(0, c), v = s.Substring(c + 1); bool b;
                if (k == "mem") b = Mem.Contains(v); else { int e = v.IndexOf('='); var q = Tale(e < 0 ? v : v.Substring(0, e)); b = q != null && (k == "new" ? q.on == 0 : k == "on" ? q.on == 1 || q.on == 2 : k == "done" ? q.on == 3 : k == "dec" ? q.on == 2 : q.on == 1 && q.part == int.Parse(v.Substring(e + 1))); }
                if (b == not) return false;
            }
            return true;
        }
        static void Act_(string acts)
        {
            if (string.IsNullOrEmpty(acts)) return; foreach (var w in acts.Split(' '))
            {
                int c = w.IndexOf(':'); string k = w.Substring(0, c), v = w.Substring(c + 1);
                if (k == "take") { var t = Array.Find(F.quests, q => q.id == v); if (t != null) Quests.Accept("l" + t.no); } else if (k == "do") Quests.Do("lv", v); else if (k == "mem") Remember(v); else if (k == "un") { Mem.Remove(v); Quests.Save(); } else if (k == "run") Run(v);
                else if (k == "choose") { var s = v.Split(':'); var t = Array.Find(F.quests, q => q.id == s[0]); if (t != null) Quests.Choose("l" + t.no, int.Parse(s[1])); }
            }
        }
        static void Remember(string s) { if (!Mem.Contains(s)) Mem.Add(s); Quests.Save(); }

        // ---- talking: the words below, the answers under 1 to 8, E for the first. The game goes on, but no key of it does anything ----
        static void Talk(StartD[] starts, ManD who) { with = who; foreach (var s in starts) if (Is(s.when)) { Open(s.go); return; } }
        static void Open(string id)
        {
            node = string.IsNullOrEmpty(id) ? null : Array.Find(L.nodes, n => n.id == id); if (node == null) { Shut(); return; } age = 0; can.Clear(); if (node.words != null && node.words.Length > 0) { words.Clear(); words.AddRange(node.words); Broken(); } else foreach (var o in node.o) if (Is(o.when)) can.Add(o); if (can.Count == 0) { Shut(); return; } held = true; if (!NetPlay.Typing) In.Chat = true; Sfx.Play("tick", .4f, 1.2f);
        }
        // words that hang in the air: one breaks them off, one after the other
        static void Broken() { can.Clear(); foreach (var w in words) can.Add(new SayD { t = "Break off: " + w }); can.Add(new SayD { t = words.Count == 0 ? "Look at what is left" : "Leave it like this" }); }
        static void Shut() { node = null; with = null; can.Clear(); if (held) { held = false; if (!NetPlay.Typing) In.Chat = false; } soon = .25f; }
        static void Answer(int i)
        {
            if (node == null || i < 0 || i >= can.Count) return; if (words.Count > 0 && node.words != null && node.words.Length > 0 && i < words.Count) { words.RemoveAt(i); Sfx.Play("ice", .5f); age = 0; Broken(); return; }
            if (node.words != null && node.words.Length > 0) { string s = string.Join(" ", words), to = node.no; if (s == node.keep) { Act_(node.act); to = node.go; } else if (s == "") to = node.empty; else foreach (var w in node.wrong ?? new StartD[0]) if (w.when == s) to = w.go; Open(to); return; }
            var o = can[i]; string go = o.go; node = null; Act_(o.act); if (L == null) return; if (go != "") Open(go); else Shut();
        }
        static int Pressed()
        {
#if ENABLE_INPUT_SYSTEM
            var k = Keyboard.current; if (k != null) { if (k.escapeKey.wasPressedThisFrame) return -2; if (k.eKey.wasPressedThisFrame || k.spaceKey.wasPressedThisFrame) return 0; for (int i = 0; i < 8; i++) if (k[Key.Digit1 + i].wasPressedThisFrame) return i; } var g = Gamepad.current; if (g != null) { if (g.buttonSouth.wasPressedThisFrame) return 0; if (g.buttonEast.wasPressedThisFrame) return -2; }
#else
            if (Input.GetKeyDown(KeyCode.Escape)) return -2; if (Input.GetKeyDown(KeyCode.E) || Input.GetKeyDown(KeyCode.Space)) return 0; for (int i = 0; i < 8; i++) if (Input.GetKeyDown(KeyCode.Alpha1 + i)) return i;
#endif
            return -1;
        }
        /// drawn by Menus.cs with the rest of the screen
        public static void Draw()
        {
            if (node == null) return; float w = 1180, x = Mx.W / 2 - w / 2, th = Mx.Tall(node.t, 25, w - 110); bool hang = node.words != null && node.words.Length > 0; float h = 66 + th + (hang ? 64 : 0) + can.Count * 42 + 26, y = Mx.H - h - 74; Mx.A = Mathf.Clamp01(age * 6); Mx.Plate(x, y, w, h, .96f); if (node.who != "") { Mx.Nine("plaque", x + 34, y - 32, 360, 62, 60, 30, Color.white, 50, 26); Mx.Text(x + 64, y - 33, 300, 62, node.who, 24, Mx.Gold, TextAnchor.MiddleCenter, Mx.Bold); }
            float Y = y + 44; Mx.Text(x + 55, Y, w - 110, th, node.t, 25, Mx.Cream, TextAnchor.UpperLeft, null, true); Y += th + 14; if (hang) { Mx.Head(x, Y, w, words.Count == 0 ? "..." : string.Join("   ", words), 36, new Color(.72f, .92f, 1), TextAnchor.UpperCenter); Y += 64; }
            for (int i = 0; i < can.Count; i++) { Mx.KeyCap(x + 58, Y + 3, (i + 1).ToString(), 32); Mx.Text(x + 106, Y, w - 160, 38, can[i].t, 21, i == 0 ? Mx.Gold : Mx.Cream, TextAnchor.MiddleLeft); Y += 42; } Mx.A = 1;
        }

        static void Say(string s) { if (!string.IsNullOrEmpty(s) && !notes.Contains(s)) notes.Add(s); }
        /// at once, before everything that waits
        static void Now_(string s, float t = 2.6f) { Hud.Note(s, t); quiet = t - .3f; }

        // ---- every frame ----
        void LateUpdate()
        {
            if (L == null) { Tidings(); return; } var G = Game.I; if (G == null || G.hero != P || Game.Now != Mode.Spire || Fight.Floor != L.n || Menus.Showing) { Leave(); return; }
            float dt = Mathf.Min(Time.deltaTime, .05f); if (Hud.Paused) dt = 0; age += Time.unscaledDeltaTime; soon -= Time.unscaledDeltaTime; quiet -= dt;
            if (notes.Count > 0 && quiet <= 0 && !Hud.Open && node == null) { var s = notes[0]; notes.RemoveAt(0); quiet = Mathf.Clamp(s.Length * .062f + 1.2f, 2.6f, 7); Hud.Note(s, quiet); }
            if (node != null) { if (!NetPlay.Typing) { In.Chat = true; if (age > .18f) { int k = Pressed(); if (k == -2) Shut(); else if (k >= 0) Answer(k); if (L == null) return; } } }
            People(dt); Marks(); Scene(); spot = null; Play(dt); if (L == null) return;
            if (node != null || Fighting || Hud.Open || soon > 0 || !P.peace || NetPlay.Typing) return; float best = 1e9f; if (spot != null) best = -1;
            if (!Busy)
            {
                foreach (var m in L.people) { if (!Here_(m.id)) continue; float d = Far(m.x, m.z); if (d > 2.3f || d >= best) continue; best = d; var q = m; spot = new Spot { say = "Talk to " + m.n, go = () => Talk(q.starts, q) }; }
                foreach (var t in L.things) { float d = Far(t.x, t.z); if (d > t.r || d >= best || !Is(t.when)) continue; best = d; var q = t; spot = new Spot { say = t.say, go = () => Talk(q.starts, null) }; }
            }
            if (spot == null) return; G.here = spot; if (In.Down(Act.Use)) { var go = spot.go; spot = null; go(); }
        }
        void OnDestroy() { if (I == this) { if (L != null) Leave(); I = null; } }
        static float Far(float x, float z) { x -= P.pos.x; z -= P.pos.z; return Mathf.Sqrt(x * x + z * z); }
        static Vector3 V(float x, float z, float y = 0) { return new Vector3(x, y, z); }

        // in the city, once per level and play, until one has begun something there: that a beaten level may be visited
        static float tide = 6; static readonly HashSet<string> told_ = new HashSet<string>(); static void Tidings()
        {
            if (!Any || (tide -= Time.unscaledDeltaTime) > 0) return; tide = 5; var G = Game.I; if (G == null || G.hero == null || Game.Now != Mode.City || Hud.Open || Menus.Showing || Who.Between) return;
            foreach (var l in F.levels) if (May(l.n) && !Array.Exists(F.quests, q => { if (q.level != l.n) return false; var z = Quests.Get("l" + q.no); return z != null && z.on > 0; }) && told_.Add(Bag.Class + l.n)) { Menus.Say("Level " + l.n + " is at peace. You may visit it from the gate of the Spire"); return; }
        }
        // the same marks as in the city: gold for something new, three dots for whoever waits for a word. Not over the bed that nobody speaks of, and nothing that gives an answer away
        static int Leads(string id, int deep = 0) { var n = Array.Find(L.nodes, q => q.id == id); if (n == null || deep > 6) return 0; int r = Kind_(n.act); foreach (var o in n.o) { if (!Is(o.when)) continue; int k = Kind_(o.act); if (k == 0 && o.go != "") k = Leads(o.go, deep + 1); if (k == 1) return 1; r = Mathf.Max(r, k); } if (r == 0 && !string.IsNullOrEmpty(n.go)) r = Leads(n.go, deep + 1); return r; }
        static int Kind_(string a) { return string.IsNullOrEmpty(a) ? 0 : a.Contains("take:") ? 1 : a.Contains("do:") ? 2 : 0; }
        static int MarkOf(StartD[] starts) { foreach (var s in starts) if (Is(s.when)) return s.when.Contains("mem:hold_") ? 0 : Leads(s.go); return 0; }
        static readonly Dictionary<string, int> marks = new Dictionary<string, int>(); static float look; static void Marks()
        {
            if ((look -= Time.unscaledDeltaTime) < 0) { look = .4f; marks.Clear(); foreach (var m in L.people) marks[m.id] = Here_(m.id) ? MarkOf(m.starts) : 0; foreach (var t in L.things) marks[t.id] = t.id != "tenth" && t.id != "halves" && t.id != "pole2" && t.id != "pole3" && Is(t.when) && MarkOf(t.starts) == 1 ? 1 : 0; marks["ysmera"] = L.n == 7 ? Is("p:web=2") ? 2 : 0 : L.n == 6 && !Is("mem:thaw") && (Is("p:visit=3") || Is("dec:visit")) ? 2 : 0; }
            if (Fighting) return; int k; foreach (var m in L.people) if (marks.TryGetValue(m.id, out k) && k > 0) Mark_(V(m.x, m.z, 2.35f), k); foreach (var t in L.things) if (marks.TryGetValue(t.id, out k) && k > 0) Mark_(V(t.x, t.z, 1.7f), k); if (lord != null && marks.TryGetValue("ysmera", out k) && k > 0) Mark_(lord.pos + Vector3.up * 3.6f, k);
        }
        static void Mark_(Vector3 top, int k) { top += Vector3.up * .06f * Mathf.Sin(Time.time * 2.4f); if (k == 1) { Fx.Strip(top + Vector3.up * .12f, top + Vector3.up * .52f, .035f, .085f, Fx.Gold, 1, 1, false); Fx.Dot(top, .13f, Fx.Gold, 1, false); } else if (Cam.C) for (int i = -1; i < 2; i++) Fx.Dot(top + Cam.C.transform.right * i * .17f + Vector3.up * .1f, .13f, Fx.Teal, 1, false); Fx.Dot(top + Vector3.up * .2f, .8f, k == 1 ? Fx.Gold : Fx.Teal, .22f); }

        // one after the other, so that nobody notices how they are dressed
        static float next; static void People(float dt)
        {
            next -= dt; foreach (var m in L.people)
            {
                if (!string.IsNullOrEmpty(m.foe)) { Spinner(m, dt); continue; } Person p; bool there = men.TryGetValue(m.id, out p), want = Is(m.when); if (there && !want && with != m) { Fx.Bits(p.p + Vector3.up, 14, new Color(1, .95f, .8f), 1.4f, -.5f, .8f, .05f); p.Destroy(); men.Remove(m.id); continue; } if (!there && want && next <= 0 && Person.Ready(m.n, m.fem, m.trade == "" ? null : m.trade)) { next = .12f; men[m.id] = new Person(m.n, m.fem, m.trade == "" ? null : m.trade, V(m.x, m.z), Mathf.Atan2(-m.x, -m.z)); continue; }
                if (!there) continue; float d = Far(m.x, m.z); if (d < 5) p.Face(P.pos, dt); p.Tick(dt, with == m && node != null); if (d < .6f && d > .01f) { var o = P.pos - p.p; o.y = 0; P.pos += o.normalized * (.6f - d); }
            }
        }

#if UNITY_EDITOR
        const string M = "Spire/Quiet levels/";
        static bool Ready { get { if (Application.isPlaying && Game.I != null && Game.I.hero != null && Game.Now != Mode.Pick) return true; Debug.Log("Quiet levels: press Play and enter the city first"); return false; } }
        static void Jump(int n, string id)
        {
            if (!Ready) return; Try = true; var t = Array.Find(F.quests, q => q.id == id); if (t == null) { Go(n); return; } if (Quests.Get("l" + t.no) == null) { Debug.Log("Quiet levels: the lines in Quests.cs are missing"); return; }
            Quests.Drop("l" + t.no); if (id == "cushion") Quests.Me.lv[1].on = 3; if (id == "halves") Quests.Me.lv[14].on = Quests.Me.lv[19].on = 3; Quests.Save(); Go(n); Debug.Log("Quiet levels: " + t.q.n + ". Look for " + t.q.g);
        }
        [UnityEditor.MenuItem(M + "Visit level 1", priority = 100)] static void J0() { Jump(1, ""); }
        [UnityEditor.MenuItem(M + "Level 1/The wrong side of the door", priority = 101)] static void J1() { Jump(1, "gate"); }
        [UnityEditor.MenuItem(M + "Level 1/The three on the step", priority = 102)] static void J2() { Jump(1, "step"); }
        [UnityEditor.MenuItem(M + "Level 1/Flag talk", priority = 103)] static void J3() { Jump(1, "flags"); }
        [UnityEditor.MenuItem(M + "Level 1/A cushion for the Gatekeeper", priority = 104)] static void J4() { Jump(1, "cushion"); }
        [UnityEditor.MenuItem(M + "Level 1/The longest goodbye", priority = 105)] static void J5() { Jump(1, "bye"); }
        [UnityEditor.MenuItem(M + "Level 1/Lost property", priority = 106)] static void J6() { Jump(1, "lost"); }
        [UnityEditor.MenuItem(M + "Visit level 6", priority = 110)] static void J7() { Jump(6, ""); }
        [UnityEditor.MenuItem(M + "Level 6/Visiting hours", priority = 111)] static void J8() { Jump(6, "visit"); }
        [UnityEditor.MenuItem(M + "Level 6/Once over the ice", priority = 112)] static void J9() { Jump(6, "ice"); }
        [UnityEditor.MenuItem(M + "Level 6/The frozen quarrel", priority = 113)] static void J10() { Jump(6, "quarrel"); }
        [UnityEditor.MenuItem(M + "Level 6/Night round", priority = 114)] static void J11() { Jump(6, "bells"); }
        [UnityEditor.MenuItem(M + "Level 6/The court plays at stones", priority = 115)] static void J12() { Jump(6, "stones"); }
        [UnityEditor.MenuItem(M + "Level 6/A likeness in snow", priority = 116)] static void J13() { Jump(6, "snow"); }
        [UnityEditor.MenuItem(M + "Level 6/The tenth bed", priority = 117)] static void J14() { Jump(6, "tenth"); }
        [UnityEditor.MenuItem(M + "Visit level 7", priority = 120)] static void J15() { Jump(7, ""); }
        [UnityEditor.MenuItem(M + "Level 7/What the web is for", priority = 121)] static void J16() { Jump(7, "web"); }
        [UnityEditor.MenuItem(M + "Level 7/The knot nobody opens", priority = 122)] static void J17() { Jump(7, "knot"); }
        [UnityEditor.MenuItem(M + "Level 7/He could reach the knife", priority = 123)] static void J18() { Jump(7, "knife"); }
        [UnityEditor.MenuItem(M + "Level 7/Woven vows", priority = 124)] static void J19() { Jump(7, "vows"); }
        [UnityEditor.MenuItem(M + "Level 7/Lullaby in bells", priority = 125)] static void J20() { Jump(7, "lull"); }
        [UnityEditor.MenuItem(M + "Level 7/The swinging post", priority = 126)] static void J21() { Jump(7, "post"); }
        [UnityEditor.MenuItem(M + "Level 7/The other halves", priority = 127)] static void J22() { Jump(7, "halves"); }
        [UnityEditor.MenuItem(M + "Count the step I am at as done", priority = 130)] static void DoStep() { if (!Ready) return; var q = Quests.Followed; if (q == null || q.on != 1 || q.id[0] != 'l') { Debug.Log("Quiet levels: follow one of these quests first (N)"); return; } for (int i = 0; i < q.goals.Length; i++) if (q.have[i] < q.goals[i].n) { Debug.Log("Quiet levels: " + q.goals[i].l); Quests.Do("lv", q.goals[i].w[0], q.goals[i].n); return; } }
        [UnityEditor.MenuItem(M + "Also in the list of levels, as players would see it", priority = 131)] static void List_() { Try = !Try; Debug.Log("Quiet levels: " + (Try ? "on for this play" : "as the file says")); }
#endif
    }
}
