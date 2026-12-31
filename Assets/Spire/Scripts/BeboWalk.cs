// Dev build only (Owen, 29 December: "make it so we can see Bebo testing the game in our dev build"). Bebo walks from quest to quest over the whole floor: to whoever gives it, and then to the place of every step.
// What she tests here is real: is there a way on foot, can one stand at the place, is it above water, is the person there whom the step names. What she finds she says, and it is written to Logs/bebo_walk.txt in the project.
// What she does not do: fight, craft, solve. The tests of the rules, the rewards and the words are run elsewhere, and she says so.
// Close to the hero she runs like a person. Far from him she is quick and nobody sees her. "Come along" (Dev mode, page Bebo) keeps the hero with her.
// While she is out she does not stand in the city (CrewFolk). Nothing of this is in a build for players.
using System;
using System.Collections.Generic;
using UnityEngine;

namespace SpireTest
{
#if !UNITY_EDITOR
    public static class BeboWalk { public const bool Out = false; }
#else
    public class BeboWalk : MonoBehaviour
    {
        class Stop { public Vector3 p; public bool has; public string say, kind = "", who = ""; public float r; }
        enum St { Walks, Seeks, Looks, Notes }
        static BeboWalk I; static Rig rig; static GameObject board; static readonly float[] q = new float[29];
        static readonly List<QuestD> todo = new List<QuestD>(); static readonly List<Stop> stops = new List<Stop>(); static readonly List<Vector3> way = new List<Vector3>(); static readonly SortedDictionary<int, List<string>> book = new SortedDictionary<int, List<string>>();
        static int at = -1, stop, faults, done; static St st; static Vector3 p; static bool placed, hid, round; static float yaw, sp, t, walked, best, bestAt, lean, hold, until, rest; static string line = "", quest = "", found = "";

        /// she is on her rounds, and not in the city
        public static bool Out { get { return Wanted && placed; } }
        public static bool Wanted { get { return CrewFolk.Wanted && PlayerPrefs.GetInt("spire.dev.bebo", 1) == 1; } set { PlayerPrefs.SetInt("spire.dev.bebo", value ? 1 : 0); PlayerPrefs.Save(); if (!value) { Along = false; Drop(); placed = false; } } }
        /// the hero stays with her: when she is off to a far place, he is put down beside her there
        public static bool Along;
        public static string Now { get { return quest == "" ? "Nothing yet" : quest + ", step " + Mathf.Min(stop + 1, stops.Count) + " of " + stops.Count; } }
        public static string Sum { get { return done + (done == 1 ? " quest" : " quests") + " walked, " + faults + (faults == 1 ? " fault" : " faults") + " found"; } }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void Reset() { I = null; rig = null; board = null; todo.Clear(); stops.Clear(); way.Clear(); book.Clear(); at = -1; stop = faults = done = 0; placed = Along = false; quest = line = found = ""; until = 0; }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)] static void Begin() { if (I || Application.isBatchMode) return; var g = new GameObject("Bebo on her rounds"); DontDestroyOnLoad(g); I = g.AddComponent<BeboWalk>(); I.useGUILayout = false; }
        static void Drop() { if (rig != null) rig.Destroy(); rig = null; board = null; }
        void OnDestroy() { Drop(); }

        // ---- what there is to test ----
        static void List_()
        {
            MD.Load(); todo.Clear(); Action<QuestD[]> all = L => { if (L != null) foreach (var d in L) if (d != null && !string.IsNullOrEmpty(d.n) && d.p != null && d.p.Length > 0 && string.IsNullOrEmpty(Of(d, "hid") as string)) todo.Add(d); };
            // the new ones that players do not have yet are in lists of their own, or not there at all in an older state of the game
            Func<string, QuestD[]> more = n => { var f = MD.F.GetType().GetField(n); return f == null ? null : f.GetValue(MD.F) as QuestD[]; }; all(MD.F.story); all(MD.F.tales); all(more("talesNew")); all(more("storyNew")); for (int i = 0; i < ClassQuests.Two; i++) foreach (var c in DB.Classes) { var e = ClassQuests.Entry(c.id, i); if (e != null) all(new[] { e.q }); }
        }
        // fields that an older state of the game does not have
        static object Of(object o, string n) { var f = o.GetType().GetField(n); return f == null ? null : f.GetValue(o); }
        static GiverD Who_(string n) { return Array.Find(MD.F.givers, g => g.n == n); }
        static void Take(int i)
        {
            if (todo.Count == 0) List_(); if (todo.Count == 0) return; at = (i % todo.Count + todo.Count) % todo.Count; PlayerPrefs.SetInt("spire.dev.bebo.at", at); var d = todo[at]; quest = d.n; stops.Clear(); stop = 0; book[at] = new List<string>(); var g = Who_(d.g);
            stops.Add(new Stop { has = g != null, p = g != null ? Giver.Place(g) : p, say = "This one starts with " + d.g, kind = "talk", who = d.g, r = 3 });
            foreach (var a in d.p) if (a.o != null) foreach (var o in a.o) { bool place = o.x != 0 || o.z != 0; stops.Add(new Stop { has = place, p = new Vector3(o.x, 0, o.z), say = o.l, kind = o.e, who = o.e == "talk" && o.w != null && o.w.Length > 0 ? o.w[0] : "", r = Of(o, "r") is float f && f > 0 ? f : 9 }); }
            Say(quest, 4); Off();
        }
        public static void Next() { if (Wanted && placed) Take(at + 1); }
        // the way there. Between the city and the land it leads through the great gate
        static void Off() { way.Clear(); st = St.Walks; t = walked = 0; lean = hold = 0; round = false; if (stop >= stops.Count) return; var s = stops[stop]; if (!s.has) return; bool a = Isle.Outside(p), b = Isle.Outside(s.p); if (a != b) { var G = new[] { new Vector3(0, 0, -48), new Vector3(0, 0, -72), new Vector3(0, 0, -106) }; if (a) Array.Reverse(G); way.AddRange(G); } way.Add(s.p); best = 1e9f; bestAt = 0; }

        // ---- the test of one place ----
        static Vector3 Settle(Vector3 v) { for (int i = 0; i < 14; i++) { var w = v; Game.I.Keep(ref v); w.y = v.y; if ((w - v).sqrMagnitude < 1e-6f) break; } return v; }
        static void Test(Stop s, bool walkedThere)
        {
            found = ""; if (!s.has) { if (stop == 0) Fault("nobody called " + s.who + " gives this quest"); else Write("ok    " + s.say + " (no place of its own)"); return; } var v = Settle(s.p); var d = v - s.p; d.y = 0; bool wet = s.kind == "fish" || s.kind == "catch" || s.kind == "sail" || s.kind == "ring";
            if (d.magnitude > s.r) Fault(s.say + ": one gets no nearer than " + d.magnitude.ToString("0") + " metres, and it has to be " + s.r.ToString("0")); else if (!wet && Isle.Outside(v) && v.y < -2.6f) Fault(s.say + ": the place is under water"); else if (s.who != "" && Who_(s.who) == null && !Known(s.who)) Fault(s.say + ": there is nobody called " + s.who);
            else Write("ok    " + s.say); if (!walkedThere) Write("way   " + s.say + ": I found no way on foot and had to jump");
        }
        // somebody of the quests who stands out in the land, or behind a counter
        static bool Known(string n) { return MD.F.shops != null && Array.Exists(MD.F.shops, s => s.keeper == n || s.n == n || s.k == n) || Array.Exists(MD.F.givers, g => g.n.IndexOf(n, StringComparison.OrdinalIgnoreCase) >= 0); }
        static void Fault(string s) { faults++; found = s; Write("FAULT " + s); } static void Write(string s) { List<string> L; if (book.TryGetValue(at, out L)) L.Add(s); }
        static void Keep_()
        {
            try { var b = new System.Text.StringBuilder("Bebo's walk, " + DateTime.Now.ToString("yyyy-MM-dd HH:mm") + ". " + Sum + "\n"); foreach (var k in book) { if (k.Key >= todo.Count) continue; b.Append("\n").Append(todo[k.Key].n).Append("\n"); foreach (var s in k.Value) b.Append("  ").Append(s).Append("\n"); } var dir = System.IO.Path.Combine(Application.dataPath, "../Logs"); System.IO.Directory.CreateDirectory(dir); System.IO.File.WriteAllText(System.IO.Path.Combine(dir, "bebo_walk.txt"), b.ToString()); } catch (Exception) { }
        }

        static void Say(string s, float secs) { line = s; until = Time.unscaledTime + secs; }
        static string Word(string e)
        {
            switch (e) { case "kill": return "The place is right. I do not fight here, I only look."; case "talk": return "I can get to them. Good."; case "gather": return "I can reach it. I leave it for you."; case "fish": case "catch": return "I can stand by the water."; case "cave": return "The way in is where it says."; case "hold": return "I can stand here and hold it."; default: return "I can get here. That works."; }
        }

        // ---- on foot ----
        static readonly float[] turns = { 0, .45f, -.45f, .9f, -.9f, 1.4f, -1.4f, 1.9f, -1.9f, 2.4f, -2.4f };
        // one small step: straight on, or past what is in the way, and for a while along it
        static bool Step(Vector3 to, float len)
        {
            var d = to - p; d.y = 0; float a = Mathf.Atan2(d.x, d.z), sign = lean < 0 ? -1 : 1; if (hold > 0) hold -= len; else lean = Mathf.MoveTowards(lean, 0, .5f);
            foreach (float u in turns) { float b = a + (lean != 0 && u == 0 ? lean : lean + u * sign); if (Mathf.Abs(b - a) > 2.6f) continue; var w = p + new Vector3(Mathf.Sin(b), 0, Mathf.Cos(b)) * len; var v = w; Game.I.Keep(ref v); var m = v - w; m.y = 0; var n = v - p; n.y = 0; if (m.magnitude > len * .55f || n.magnitude < len * .5f) continue; if (u != 0) { lean = b - a; hold = 2.2f; } p = v; yaw += Mathf.DeltaAngle(yaw * Mathf.Rad2Deg, b * Mathf.Rad2Deg) * Mathf.Deg2Rad * .28f; return true; }
            lean = lean == 0 ? 1.2f : -lean; hold = 1; return false;
        }
        // when straight on does not do: a way round, over squares of two metres, a part of it each picture
        class Node { public int from; public float g; public Vector3 p; } const float Cell = 2; static readonly Dictionary<long, Node> seenAt = new Dictionary<long, Node>(); static readonly List<Node> nodes = new List<Node>(); static readonly SortedSet<(float, int)> open = new SortedSet<(float, int)>(); static readonly HashSet<int> shut = new HashSet<int>(); static Vector3 aim; static float reach_;
        static long Sq(Vector3 v) { return (long)Mathf.FloorToInt(v.x / Cell) << 32 ^ (uint)Mathf.FloorToInt(v.z / Cell); }
        static bool Clear(Vector3 a, Vector3 b) { int n = Mathf.Max(1, Mathf.CeilToInt(Flat(a, b) / .5f)); for (int i = 1; i <= n; i++) { var w = Vector3.Lerp(a, b, i / (float)n); var v = w; Game.I.Keep(ref v); if (Flat(v, w) > .11f) return false; } return true; }
        static void Seek(Vector3 to, float near) { seenAt.Clear(); nodes.Clear(); open.Clear(); shut.Clear(); aim = Settle(to); reach_ = Mathf.Max(near, 2.2f); var s = new Node { from = -1, p = p }; nodes.Add(s); seenAt[Sq(p)] = s; open.Add((Flat(p, aim), 0)); }
        /// 0 not yet, 1 there is one (it lies in way, before what was there already), -1 there is none
        static int Sought(int budget)
        {
            while (budget-- > 0)
            {
                if (open.Count == 0 || nodes.Count > 60000) return -1; var top = open.Min; open.Remove(top); int i = top.Item2; if (!shut.Add(i)) continue; var a = nodes[i]; if (Flat(a.p, aim) < reach_) { var L = new List<Vector3>(); for (int k = i; k > 0; k = nodes[k].from) L.Add(nodes[k].p); L.Reverse(); way.InsertRange(0, L); return 1; }
                for (int dx = -1; dx < 2; dx++) for (int dz = -1; dz < 2; dz++)
                {
                    if (dx == 0 && dz == 0) continue; var c = new Vector3((Mathf.FloorToInt(a.p.x / Cell) + dx + .5f) * Cell, 0, (Mathf.FloorToInt(a.p.z / Cell) + dz + .5f) * Cell); long key = Sq(c); float g = a.g + (dx != 0 && dz != 0 ? 2.83f : 2); Node b; if (seenAt.TryGetValue(key, out b) && b.g <= g + .01f) continue; if (!Clear(a.p, c)) continue; var n = new Node { from = i, g = g, p = c }; seenAt[key] = n; nodes.Add(n); open.Add((g + 1.25f * Flat(c, aim), nodes.Count - 1));
                }
            }
            return 0;
        }
        static float Flat(Vector3 a, Vector3 b) { a.y = b.y = 0; return (a - b).magnitude; }
        static bool Busy(Hero H) { return H.down || Steed.Riding || Hud.Open || Menus.win != Win.None || H.height > .5f; }
        /// the hero beside her
        public static void Go() { var H = Game.I ? Game.I.hero : null; if (H == null || !placed || !City(H)) return; Beside(H); }
        static void Beside(Hero H) { var v = Settle(p - new Vector3(Mathf.Sin(yaw), 0, Mathf.Cos(yaw)) * 3.5f + new Vector3(Mathf.Cos(yaw), 0, -Mathf.Sin(yaw)) * 1.5f); if (Flat(v, p) > 14) v = Settle(p + Vector3.right * 1.5f); H.pos = v; Cam.Yaw = yaw; }
        static bool City(Hero H) { return Game.Now == Mode.City && !Cave.On && !Inside.On; }

        void LateUpdate()
        {
            var G = Game.I; var H = G ? G.hero : null; if (!Wanted || In.Robot || Time.captureDeltaTime > 0 || H == null || Game.Now != Mode.City || !Menus.On) { if (rig != null) Drop(); return; } if (!City(H)) { if (rig != null && rig.root) rig.root.gameObject.SetActive(false); return; }
            float dt = Mathf.Min(Time.deltaTime, .05f); if (dt <= 0) return; if (!placed) { if ((rest -= dt) > -2) return; /* the world has to stand first */ p = Settle(new Vector3(3, 0, -14)); placed = true; Take(PlayerPrefs.GetInt("spire.dev.bebo.at", 0)); return; } if (stops.Count == 0) return;
            float D = Flat(H.pos, p), left = 0; bool seen = D < 45; hid = false; t += dt; float want = 0;
            if (st == St.Walks)
            {
                if (way.Count == 0) { st = St.Looks; t = 0; Test(stops[stop], true); }
                else
                {
                    left = Flat(way[way.Count - 1], p); bool quick = !seen || Along && walked > 16 && left > 34; hid = quick; float speed = quick ? 55 : 5.2f, go = speed * dt; want = quick ? 0 : 5.2f; bool stuck = false;
                    while (go > 0 && way.Count > 0) { float near = way.Count > 1 ? round ? .7f : 2.5f : round ? Near(stops[stop]) : Mathf.Min(stops[stop].kind == "talk" ? 1.5f : 1.1f, stops[stop].r), m = Flat(way[0], p); if (m < near) { way.RemoveAt(0); best = 1e9f; bestAt = walked; lean = hold = 0; continue; } float len = Mathf.Min(.25f, go); go -= len; walked += len; Step(way[0], len); m = Flat(way[0], p); if (m < best - .5f) { best = m; bestAt = walked; } if (walked - bestAt > 22) { stuck = true; break; } if (quick && Along && way.Count == 1 && m < 26) break; }
                    // no nearer for a while: she looks for a way round. When there is none either, she jumps and writes it down
                    if (stuck) { if (round) Give(); else { st = St.Seeks; t = 0; round = true; var last = way[way.Count - 1]; Seek(last, Near(stops[stop])); way.Clear(); way.Add(last); if (seen && !hid) Say("Not this way. Let me look for a way round.", 3); } } else if (way.Count == 0) { st = St.Looks; t = 0; Test(stops[stop], true); }
                    if (quick && Along && (way.Count == 0 || Flat(way[way.Count - 1], p) < 27) && !Busy(H)) { if (Flat(H.pos, p) > 20) Beside(H); hid = false; }
                }
            }
            else if (st == St.Seeks) { int f = Sought(400); if (f > 0) { st = St.Walks; best = 1e9f; bestAt = walked; lean = hold = 0; } else if (f < 0) Give(); }
            else if (st == St.Looks)
            {
                if (t > (seen ? 2.6f : .5f)) { st = St.Notes; t = 0; if (seen) Say(found != "" ? "Wait. " + found : stops[stop].has ? Word(stops[stop].kind) : "That is done on the spot. Nothing to walk to.", 5); }
            }
            else if (t > (seen ? found != "" ? 6 : 3.4f : .5f))
            {
                stop++; if (stop >= stops.Count) { done++; Keep_(); int f = book.ContainsKey(at) ? book[at].FindAll(s => s.StartsWith("FAULT")).Count : 0; Take(at + 1); if (seen) Say(f == 0 ? "Every place of that one is right. Next: " + quest : f + (f == 1 ? " fault" : " faults") + " written down. Next: " + quest, 5); } else { Off(); if (seen) Say("Next step: " + stops[stop].say, 5); }
            }
            if (Along && !hid && Flat(H.pos, p) > 30 && !Busy(H)) Beside(H);
            Body(H, dt, want);
        }
        // how near is near enough: it counts for the quest, and she could not get right onto the spot
        static float Near(Stop s) { return s.kind == "talk" ? 2.2f : Mathf.Min(s.r * .6f, 5.5f); }
        static void Give() { var s = stops[stop]; var v = Settle(s.p); bool close = Flat(p, v) < 4 || Flat(p, s.p) < s.r * .9f; p = v; way.Clear(); Test(s, close); st = St.Looks; t = 0; }
        static void Body(Hero H, float dt, float want)
        {
            float D = Flat(H.pos, p); if (D > 70) { if (rig != null) Drop(); return; } if (rig == null) { if (D > 58 || hid) return; rig = CrewFolk.Likeness("bebo"); if (rig == null) return; board = CrewFolk.Clipboard(rig.root); } if (!rig.root) { rig = null; return; }
            var g = rig.root.gameObject; if (rig.Fitting() || hid) { if (g.activeSelf) g.SetActive(false); return; } if (!g.activeSelf) { g.SetActive(true); rig.Still(); }
            sp = Mathf.Lerp(sp, want, 1 - Mathf.Exp(-8 * dt)); bool notes = st == St.Notes, still = sp < .3f; float rate = 9; float[] o = q;
            if (!still) { o = rig.Stride(Person.Rest, sp, dt); rate = 20; rig.Free = rig.Steps = true; } else { bool legs = CrewPlaces.Pose(notes ? CrewAct.Notes : CrewAct.Inspect, Time.time, .4f, q); rig.Free = false; rig.Steps = !legs; }
            rig.Set(p, yaw, o, rate, dt); rig.After(dt); if (board) { bool on = notes && still; if (board.activeSelf != on) board.SetActive(on); if (on) { var y = Quaternion.Euler(0, yaw * Mathf.Rad2Deg, 0); board.transform.SetPositionAndRotation(rig.b[15].position + y * new Vector3(.05f, .035f, .06f), y * Quaternion.Euler(-38, 8, 0)); } }
        }

        // ---- her name, what she says, and where she is ----
        static GUIStyle style; static Font body, bold; static readonly GUIContent c = new GUIContent();
        void OnGUI()
        {
            if (Event.current.type != EventType.Repaint || !Out || !Cam.C || Game.NoHud || Dev.NoText || Game.Now != Mode.City || Hud.Open || Menus.win != Win.None || !Game.I || Game.I.hero == null || !City(Game.I.hero)) return; if (style == null) { style = new GUIStyle(GUI.skin.label) { richText = false, clipping = TextClipping.Overflow }; body = Resources.Load<Font>("SpireFonts/Kanit-Regular"); bold = Resources.Load<Font>("SpireFonts/Kanit-SemiBold"); }
            float k = Screen.height / 1080f, W = Screen.width / k; var keep = GUI.matrix; GUI.matrix = Matrix4x4.Scale(new Vector3(k, k, 1)); GUI.depth = 6; float D = Flat(Game.I.hero.pos, p); Put(W / 2 - 500, 100, 1000, 26, "Bebo is testing: " + Now + (hid || D > 6 ? "   " + D.ToString("0") + " m away" : ""), 17, new Color(1, .90f, .62f, .95f), true);
            if (rig != null && !hid && rig.root && rig.root.gameObject.activeSelf)
            {
                var v = Cam.C.WorldToScreenPoint(p + Vector3.up * 2.12f); if (v.z > .3f && v.z < 45)
                {
                    float x = v.x / k, y = (Screen.height - v.y) / k; Put(x - 200, y - 44, 400, 26, "Bebo", 19, new Color(1, .90f, .62f), true); Put(x - 200, y - 22, 400, 20, "Tests and criticism, working", 14, new Color(.92f, .95f, 1), false);
                    if (Time.unscaledTime < until && line != "") { style.font = body; style.fontSize = 19; c.text = line; style.wordWrap = false; float w = Mathf.Min(380, style.CalcSize(c).x + 8); style.wordWrap = true; float h = style.CalcHeight(c, w), top = y - 58 - h; var was = GUI.color; GUI.color = new Color(.07f, .09f, .20f, .80f); GUI.DrawTexture(new Rect(x - w / 2 - 12, top - 4, w + 24, h + 10), Texture2D.whiteTexture); GUI.color = was; Put(x - w / 2, top, w, h, line, 19, Color.white, false); }
                }
            }
            GUI.matrix = keep;
        }
        static void Put(float x, float y, float w, float h, string s, int size, Color col, bool strong) { style.wordWrap = w < 399; style.font = strong ? bold : body; style.fontSize = size; style.alignment = TextAnchor.UpperCenter; style.normal.textColor = new Color(.05f, .03f, .14f, col.a * .75f); GUI.Label(new Rect(x + 1, y + 2, w, h), s, style); style.normal.textColor = col; GUI.Label(new Rect(x, y, w, h), s, style); }
    }
#endif
}
