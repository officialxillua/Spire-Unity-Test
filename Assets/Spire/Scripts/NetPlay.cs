// Playing together: the others in the city, their names, and a few words to each other.
// Off unless a file server.json lies beside the game (the launcher brings it with a release) and says so. Without it, without a server or without
// the internet nothing here exists and the game is exactly as it was. Nothing else in the project knows about this file.
//   server.json   { "on": true, "address": "", "lookup": "https://.../live.json", "room": "hub" }
// Without that file (since 30 December) the game asks the place where the accounts are whether a server runs just now (server_where): Owen starts one on his PC
// (Spire Server). While it runs everybody plays over it; without it, as before, everybody tells everybody else once he is logged in (NetCloud.cs).
// address wins; lookup is asked for the address of the day, in the same form. Never put anything secret in either: everybody can read them.
// Keys: Enter to talk. Words that begin with a stroke: /name Dalton, /who, /quiet (their words on or off), /offline, /online.
using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.Networking;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace SpireTest
{
    [DefaultExecutionOrder(900)]
    public partial class NetPlay : MonoBehaviour /* HUD-LAY: the chat and the server line are drawn in HudPlaces.cs */
    {
        // is the server on this very computer? Then the game goes to it straight and not through the internet and back
        static class Beside
        {
            public const string Address = "ws://127.0.0.1:7777"; public static volatile bool Here; static int busy;
            public static void Look()
            {
                if (System.Threading.Interlocked.Exchange(ref busy, 1) == 1) return; System.Threading.Tasks.Task.Run(() =>
                {
                    bool yes = false; try { using (var c = new System.Net.Sockets.TcpClient()) { var w = c.BeginConnect(System.Net.IPAddress.Loopback, 7777, null, null); if (w.AsyncWaitHandle.WaitOne(400) && c.Connected) { c.ReceiveTimeout = 800; var n = c.GetStream(); var q = System.Text.Encoding.ASCII.GetBytes("GET / HTTP/1.1\r\nHost: 127.0.0.1\r\n\r\n"); n.Write(q, 0, q.Length); var b = new byte[1024]; int k = 0, m; while (k < b.Length && (m = n.Read(b, k, b.Length - k)) > 0) k += m; yes = System.Text.Encoding.ASCII.GetString(b, 0, k).Contains("Spire server."); } } } catch (Exception) { }
                    Here = yes; System.Threading.Interlocked.Exchange(ref busy, 0);
                });
            }
        }

        [Serializable] class Config { public bool on; public string address, lookup, room; }
        public static NetPlay I; public static bool Typing { get { return I && I.typing; } } public static NetRoom Live { get { return I && I.room != null && I.room.State == NetState.On ? I.room : null; } } public NetRoom Room { get { return room; } } Config set; NetRoom room; string live; float ask; UnityWebRequest asking;
        class Figure { public Rig rig; public int dress = -1; public Vector3 at; public bool seen; public MoveD blow; public float blowAt, calm, side; public int word; public Hue hue = Hue.Usual; /* MASTERY */ } readonly Dictionary<int, Figure> figures = new Dictionary<int, Figure>(); float build, sendIn, lookAt /* Otto 4/02 */; readonly NetSnap mine = new NetSnap(); Hero dressed; string dressedLook = "";
        class Bubble { public string text; public float until, w, h; /* HUD-LAY: measured once */ } readonly Dictionary<int, Bubble> bubbles = new Dictionary<int, Bubble>(); class Row { public string s; public float at, tall; /* HUD-LAY */ public bool plain, all; /* all: the server to everybody */ } readonly List<Row> rows = new List<Row>(); bool typing, naming, quiet, letGo; string text = ""; Font body, bold; GUIStyle st;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            I = null; Config c = null; try { string f = Path.Combine(Application.dataPath, "..", "server.json"); if (File.Exists(f) && new FileInfo(f).Length < 4096) c = JsonUtility.FromJson<Config>(File.ReadAllText(f)); } catch (Exception) { }
            if (c == null) c = Usual(); if (c != null && c.on && !Application.isBatchMode) Begin(c);
        }
        [Serializable] class Home_ { public string url, key; }
        static Config Usual() { var t = Resources.Load<TextAsset>("SpireData/server"); Home_ w = null; try { if (t) w = JsonUtility.FromJson<Home_>(t.text); } catch (Exception) { } if (w == null || w.url == null || w.key == null || !w.url.StartsWith("https://")) return null; return new Config { on = true, room = "hub", lookup = w.url.TrimEnd('/') + "/rest/v1/rpc/server_where?apikey=" + Uri.EscapeDataString(w.key) }; }
        static void Begin(Config c) { var g = new GameObject("Together"); DontDestroyOnLoad(g); I = g.AddComponent<NetPlay>(); I.set = c; if (string.IsNullOrEmpty(c.room)) c.room = "hub"; if (NetRoom.Good(c.address)) I.live = c.address; }
        // over the servers of the browser game, once somebody is logged in
        Func<ILine> line; public static void Join() { if (Application.isBatchMode) return; Func<ILine> l = () => new PeerLine(new CloudBus(SpireTest.Cloud.U)); if (I && !string.IsNullOrEmpty(I.set.lookup)) { if (I.room != null && I.over) I.Leave(); I.line = l; return; } if (I && I.line == null && I.live != null) return; Join(l); }
        public static void Join(Func<ILine> l) { if (I) DestroyImmediate(I.gameObject); Begin(new Config { on = true, room = "hub" }); I.line = l; } public static void End() { if (!I || I.line == null) return; if (string.IsNullOrEmpty(I.set.lookup)) { DestroyImmediate(I.gameObject); return; } I.line = null; if (I.over) I.Leave(); }
        bool over; // the line of now goes from player to player, not over the server
        /// for the pause menu: how it stands with the server. 0 nothing there, 1 on the way or only from player to player, 2 on the server
        public static int Line(out string head, out string text)
        {
            head = "Server offline"; text = "You play on your own. The game joins by itself when the server is started."; if (!I) return 0; if (Offline) { head = "Playing alone"; text = "You chose this. Say /online to look for the others."; return 0; } var r = I.room; if (r == null) return 0;
            if (r.State == NetState.On) { int n = r.Peers.Count + 1; head = I.over ? "Connected to the other players" : "Connected to the Spire server"; text = (n == 1 ? "Nobody else is here yet" : n + " playing") + (I.over ? ". The server itself is offline." : "     " + Mathf.Max(1, Mathf.RoundToInt((float)r.Ping)) + " ms"); return I.over ? 1 : 2; }
            if (r.State == NetState.Ended) { head = "Not connected"; text = r.Note; return 0; } if (I.over) return 0; head = "Connecting to the server"; text = "One moment."; return 1;
        }
        /// playing over Owen's server just now
        public static bool Served { get { return Live != null && !I.over; } }
        // for the test run in the editor: a server on this computer, and the robot that plays may be connected too
        public static bool Test; public static void Begin(string address, string room) { if (I) DestroyImmediate(I.gameObject); Begin(new Config { on = true, address = address, room = room }); }
        static readonly List<Vector3> near = new List<Vector3>(); public static List<Vector3> Near() { near.Clear(); if (I != null) foreach (var f in I.figures.Values) if (f.seen) near.Add(f.at); return near; }
        public Rig RigOf(int id) { Figure f; return figures.TryGetValue(id, out f) && f.seen && f.rig != null && f.rig.root && f.rig.root.gameObject.activeSelf ? f.rig : null; } // NET-FISH: the figure of another player, to put something into its hands (FishSeen.cs)
        public Vector3? Where(int id) { Figure f; return figures.TryGetValue(id, out f) && f.seen ? f.at : (Vector3?)null; }
        static bool Offline { get { return !Test && PlayerPrefs.GetInt("spire.net.off", 0) == 1; } set { PlayerPrefs.SetInt("spire.net.off", value ? 1 : 0); PlayerPrefs.Save(); } }
        /// TWO: back to the line this game begins with, after a pretended one (TwoUp.cs)
        public static void Usually() { if (I) DestroyImmediate(I.gameObject); Boot(); if (Cloud.U != null) Join(); }
        static string Called { get { return PlayerPrefs.GetString("spire.net.name", ""); } set { PlayerPrefs.SetString("spire.net.name", value); PlayerPrefs.Save(); } }
        string MyName(Hero h) { return Test ? "Dalton" : Menus.On && !string.IsNullOrEmpty(Bag.Me.name) ? Bag.Me.name : Called != "" ? Called : Menus.On ? Menus.Name : h.c.name; }

        // ---- the look of a figure as whole numbers, and back ----
        static int Rgb(Color c) { Color32 q = c; return q.r << 16 | q.g << 8 | q.b; } static Color Rgb(int v) { return new Color32((byte)(v >> 16), (byte)(v >> 8), (byte)v, 255); } static int P(float v) { return Mathf.RoundToInt(Mathf.Clamp(v, -1, 1) * 100); }
        public static string Pack(Look l) { return string.Join(",", new[] { Rgb(l.skin), Rgb(l.hair), Rgb(l.eye), Rgb(l.tip), l.style, l.hat, l.eyes, l.brows, l.fade ? 1 : 0, P(l.fat), P(l.muscle), P(l.strong), P(l.curve), P(l.height), P(l.head), P(l.shoulders), P(l.chest), P(l.waist), P(l.hips), P(l.arms), P(l.legs), P(l.thighs), P(l.eyeSize), P(l.browHeight), P(l.browTilt), P(l.mouth) }); }
        // what is worn goes along behind the look, six more numbers
        static string Full(Hero H) { return Pack(People.Short(PeopleStage.Of(H.c.id, H.female))) + "," + Dyes.Send(H.c.id, Suit.Mine(H.c.id), H.female); }
        static int[] Worn(string s, string cls) { var q = (s ?? "").Split(','); var o = Suit.Class(cls); if (q.Length != 32) return o; for (int i = 0; i < 6; i++) { int v; if (!int.TryParse(q[26 + i], out v) || v != 0 && (v < 0 || Gear.Place(i == 0 ? v & ~(Masks.NoMask | Masks.Only | Parts.All) : v & 0xffff) != i)) return Suit.Class(cls); o[i] = v; } return o; }
        public static Look Unpack(string s, string cls, bool fem)
        {
            var l = Looks.Fresh(cls, fem); var q = (s ?? "").Split(','); if (q.Length != 26 && q.Length != 32) return l; var v = new int[26]; for (int i = 0; i < 26; i++) if (!int.TryParse(q[i], out v[i])) return l; Func<int, float> f = i => Mathf.Clamp(v[i], -100, 100) / 100f;
            l.skin = Rgb(v[0]); l.hair = Rgb(v[1]); l.eye = Rgb(v[2]); l.tip = Rgb(v[3]); l.style = Mathf.Clamp(v[4], 0, Looks.Styles.Length - 1); l.eyes = Mathf.Clamp(v[6], 0, Looks.EyeNames.Length - 1); l.brows = Mathf.Clamp(v[7], 0, Looks.BrowNames.Length - 1); l.fade = v[8] == 1;
            l.fat = f(9); l.muscle = f(10); l.strong = f(11); l.curve = f(12); l.height = f(13); l.head = f(14); l.shoulders = f(15); l.chest = f(16); l.waist = f(17); l.hips = f(18); l.arms = f(19); l.legs = f(20); l.thighs = f(21); l.eyeSize = f(22); l.browHeight = f(23); l.browTilt = f(24); l.mouth = f(25); return l;
        }

        void Start() { useGUILayout = false; }
        void Update()
        {
            using var mark_ = Mark_.Net.Auto(); /* Otto 5/03: a mark for the profiler, nothing else */
            if (letGo) { letGo = false; In.Chat = false; } var G = Game.I; var H = G ? G.hero : null; if (H == null || In.Robot && !Test) { if (typing) Hush(); return; }
            if (Offline) { if (room != null) { Leave(); Tell("You play alone now. /online brings the others back."); } }
            else
            {
                Look_up(); if (room == null && (live != null || line != null)) Enter(H); if (room != null)
                {
                    if (H != dressed || Time.unscaledTime > build + 2 && Game.Now != Mode.Pick && Time.unscaledTime >= lookAt /* Otto 4/02: twice a second is enough, it was every picture */) { lookAt = Time.unscaledTime + .5f; string k = Full(H); if (H != dressed || k != dressedLook) { dressed = H; dressedLook = k; room.Dress(MyName(H), H.c.id, H.female, k); } }
                    var was = room.State; room.Tick(); if (room.State != was) { if (room.State == NetState.On) { Tell((over ? "You are connected." : "You are on the Spire server.") + (room.Peers.Count == 0 ? " Nobody else is here yet." : "")); if (Called == "" && string.IsNullOrEmpty(Bag.Me.name) && !Test && !typing && Game.Now == Mode.City && !Hud.Open) Type(true); } else if (room.Note != "" && (was == NetState.On || room.State == NetState.Ended)) Tell(room.Note); }
                    Stand(H);
                }
            }
            Others(); Keys();
        }

        // ---- where the server is ----
        void Look_up()
        {
            if (asking != null) { if (!asking.isDone) return; try { if (asking.result == UnityWebRequest.Result.Success && asking.downloadedBytes < 4096) { var c = JsonUtility.FromJson<Config>(asking.downloadHandler.text); string a = c != null && c.on && NetRoom.Good(c.address) ? c.address : null; if (a != null && Beside.Here) a = Beside.Address; if (a != live && (room == null || room.State != NetState.On || over && a != null)) { live = a; if (room != null) Leave(); } } } catch (Exception) { } asking.Dispose(); asking = null; return; }
            if (string.IsNullOrEmpty(set.lookup) || !set.lookup.StartsWith("https://") || NetRoom.Good(set.address) || Time.unscaledTime < ask || room != null && !over && (room.State == NetState.On || room.State == NetState.Ended) || over && Game.Now == Mode.Duel) return; ask = Time.unscaledTime + 12; Beside.Look(); asking = UnityWebRequest.Get(set.lookup); asking.timeout = 10; asking.SendWebRequest();
        }
        void Enter(Hero H) { Application.runInBackground = true; dressed = H; dressedLook = Full(H); over = live == null; room = over ? new NetRoom(line, MyName(H), H.c.id, H.female, dressedLook) : new NetRoom(live, set.room, Version(), MyName(H), H.c.id, H.female, dressedLook); room.Told += Duel.Told; room.Left += Duel.Gone; room.Came += p => { if (!p.was) Tell(p.name + " came in"); }; room.Left += p => { Tell(p.name + " left"); Away(p.id, true); }; room.Spoke += Heard; }
        static string Version() { var b = new System.Text.StringBuilder(); foreach (char c in Application.version) if (b.Length < 20 && (c >= '0' && c <= '9' || c >= 'a' && c <= 'z' || c >= 'A' && c <= 'Z' || c == '.' || c == '-')) b.Append(c); return b.Length == 0 ? "0" : b.ToString(); }
        void Leave() { room?.Dispose(); room = null; foreach (var id in new List<int>(figures.Keys)) Away(id, false); bubbles.Clear(); }
        void OnDestroy() { Leave(); In.Chat = false; asking?.Dispose(); if (I == this) I = null; }

        // ---- which blow somebody strikes, in a number that every moment of a figure has room for and that nobody used (NetSnap.emote): its place among the blows of the class in the order of the alphabet, from 1; plus 50 every other time, so that the same blow twice is seen twice. An older game reads over it ----
        static readonly Dictionary<string, string[]> order = new Dictionary<string, string[]>(); MoveD said; float saidT; int turn;
        static string[] Order(string cls) { WayMoves.Add(); string[] o; if (order.TryGetValue(cls, out o)) return o; WarlockWays.Known(); LittleFox.Known(); PaladinCall.Known(); /* TREE */ var c = Blows.Of(cls); o = c == null ? new string[0] : new List<string>(c.moves.Keys).ToArray(); Array.Sort(o, (a, b) => WaySkills.Has(a) != WaySkills.Has(b) ? WaySkills.Has(a) ? 1 : -1 : string.CompareOrdinal(a, b)); /* the first ways first, as older games know them */ if (cls == LittleFox.Cls || cls == PaladinCall.Cls) { var l = new List<string>(o); foreach (string m in new[] { LittleFox.Move, PaladinCall.Move }) if (l.Remove(m)) l.Add(m); o = l.ToArray(); } /* TREE: two that came later stand behind all others, so that the numbers of those stay */ if (cls == "dance") { var more = new List<string>(o); foreach (string m in new[] { "nC1", "nC2", "nC3" }) if (DB.Moves.ContainsKey(m) && !more.Contains(m)) more.Add(m); o = more.ToArray(); } /* the ends of her chain, which only Waltz knows: at the very end, so that the numbers of all others stay */ return order[cls] = o; }
        /// for the tests: the number of a blow, and the figure of somebody else
        public static int Number(string cls, string move) { return Array.IndexOf(Order(cls), move) + 1; } public Rig Another { get { foreach (var f in figures.Values) return f.rig; return null; } }
        int Word(Hero H) { var m = H.move; if (m == null || H.hurt > 0 || H.Dashing) { said = null; return 0; } if (m != said || H.t < saidT) turn ^= 1; said = m; saidT = H.t; int i = Array.IndexOf(Order(H.c.id), m.id); if (i < 0) { var b = Blows.Find(H.c.id, m.id); if (b != null) i = Array.IndexOf(Order(H.c.id), b.id); } return i < 0 || i > 48 ? 0 : i + 1 + 50 * turn; }
        static void Hear(Figure f, string cls, int word) { if (word == f.word) return; f.word = word; f.blow = null; int i = word % 50 - 1; var o = Order(cls); if (word <= 0 || i < 0 || i >= o.Length) return; if (DB.Moves.TryGetValue(o[i], out f.blow)) f.blowAt = Time.time; }

        /// whose figure is this, and what does he wear (InspectPeople.cs)
        public NetPeer PeerOf(Transform t, out string wears) { wears = ""; if (room != null) foreach (var q in figures) { if (q.Value.rig == null || q.Value.rig.root != t) continue; NetPeer p; if (!room.Peers.TryGetValue(q.Key, out p)) return null; try { var w = Worn(p.look, p.cls); if (w != null && w.Length > 1 && w[1] != 0) wears = Gear.Name(p.cls, w[1]); } catch (Exception) { } return p; } return null; }

        // ---- me, as the others see me ----
        void Stand(Hero H)
        {
            if (Loading.On) return; /* the others see him when he is in */ sendIn -= Time.unscaledDeltaTime; if (sendIn > 0) return; bool city = Game.Now == Mode.City, moves = H.speed > .15f || H.height > 0 || H.Dashing || H.move != null; sendIn = Game.Now == Mode.Duel ? .045f : !city ? .5f : moves ? .05f : .1f;
            mine.place = Game.Now == Mode.Spire ? Mathf.Clamp(Fight.Floor, 1, 10) : Game.Now == Mode.Duel ? Duel.Free ? 12 : 11 : 0; mine.x = H.pos.x; mine.y = H.pos.y + H.height; mine.z = H.pos.z; mine.yaw = H.a + H.turn; mine.speed = H.speed; mine.hp = H.hp; mine.flags = (H.height > 0 ? 1 : 0) | (H.Dashing ? 2 : 0) | (H.peace && !H.drawn ? 0 : 4) | (H.down ? 8 : 0) | (H.hurt > 0 ? 16 : 0) | (city || Game.Now == Mode.Spire || Game.Now == Mode.Duel ? 0 : 1024); mine.flags |= InsideSeen.Bit; /* NET-IN: says "indoors" (InsideSeen.cs) */ mine.emote = Word(H); mine.flags |= Grades.Said(H); /* MASTERY */ if (Steed.Riding && (Steed.Seat - H.pos).sqrMagnitude < 9) { mine.x = Steed.Seat.x; mine.y = Steed.Seat.y; mine.z = Steed.Seat.z; mine.flags |= SteedWord.Rides; if (Steed.Behind) mine.yaw = TwoUp.Yaw; /* TWO: he sits as the horse goes; where he looks is in the pose */ } /* NET-STEED: on horseback his place is the saddle's (SteedSeen.cs) */ if (Afloat.On) { var seat = Afloat.NetSeat; if ((seat - H.pos).sqrMagnitude < 16) { mine.x = seat.x; mine.y = seat.y; mine.z = seat.z; } if (Afloat.Aboard) mine.flags |= BoatWord.Aboard; } /* NET-BOAT: in a boat his place is the seat's (BoatSeen.cs) */ Array.Copy(H.rig.cur, mine.pose, 29); room.Stand(mine);
        }

        // ---- the others ----
        void Others()
        {
            bool city = Game.Now == Mode.City; foreach (var f in figures.Values) f.seen = false; float dt = Mathf.Min(Time.deltaTime, .05f); double now = NetRoom.Now; if (room != null) foreach (var p in room.Peers.Values)
            {
                var s = city ? p.At(now) : null; if (s == null || p.last.place != 0 || (p.last.flags & 1024) != 0 || Lean.On && (new Vector3(s.x, s.y, s.z) - Cam.Eye).sqrMagnitude > Lean.See * Lean.See) continue; Figure f; figures.TryGetValue(p.id, out f); var at = new Vector3(s.x, s.y, s.z); if (!InsideSeen.Shows(p, at)) continue; /* NET-IN: nobody is drawn inside walls, or outside them from indoors */ float yaw = s.yaw; TwoUp.Place(p.id, ref at, ref yaw); /* TWO: who sits behind somebody is drawn on that horse */
                if (f == null || f.dress != p.dress) { if (Time.unscaledTime < build || !Gowns.Ready(p.cls, Dyes.Heard(p.cls, Worn(p.look, p.cls), p.fem), p.fem)) { if (f == null) continue; } else { build = Time.unscaledTime + .2f; if (f != null) f.rig.Destroy(); var r = Make(p); if (r == null) continue; if (f == null) { figures[p.id] = f = new Figure(); Fx.Burst(at + Vector3.up, 14, Fx.Teal, 3, -3); } f.rig = r; f.dress = p.dress; Array.Copy(s.pose, r.cur, 29); } }
                if (f.rig.Fitting()) { f.seen = true; f.at = at; continue; } f.seen = true; if (!f.rig.root.gameObject.activeSelf) { f.rig.root.gameObject.SetActive(true); f.rig.Still(); } if ((f.at - at).sqrMagnitude > 25) f.rig.Still(); if (p.cls == "dance") Dances(f, s, at, dt); f.at = at; f.rig.Armed((s.flags & 4) != 0); f.rig.Air = (s.flags & 1) != 0; f.rig.Free = (s.flags & 7) == 0 && (s.speed > .3f || f.calm > .25f); f.rig.Steps = (s.flags & 3) == 0 && s.speed > .3f; f.rig.Dashing((s.flags & 2) != 0, at, p.last.yaw); if ((s.flags & 24) != 0) f.rig.Halt(); { var b_ = f.blow; float t_ = f.blowAt; Hear(f, p.cls, s.emote); if (f.blow != null && (f.blow != b_ || f.blowAt != t_)) f.hue = Grades.Seen(p.cls, at, s.flags); } /* MASTERY */ if (f.blow != null && ((s.flags & 24) != 0 || Time.time - f.blowAt >= f.blow.d * .97f)) f.blow = null; bool hits = f.blow != null && (s.flags & 4) != 0; f.rig.Ready = !hits && (s.flags & 31) == 4 && s.speed <= .3f && f.rig.Rests(s.pose); f.rig.Saddle = (s.flags & SteedWord.Rides) != 0; /* TWO */ f.rig.Set(at, yaw, s.pose, 40, dt); if (hits) { f.rig.Blow = f.blow.id; f.rig.BlowT = Time.time - f.blowAt; f.rig.Steps = false; } if ((at - Cam.Eye).sqrMagnitude < 90 * 90) { Hue.Now = hits ? f.hue : Hue.Usual; f.rig.After(dt); Hue.Now = Hue.Usual; } /* MASTERY */
            }
            foreach (var f in figures.Values) if (!f.seen && f.rig.root.gameObject.activeSelf) { f.rig.root.gameObject.SetActive(false); f.rig.Still(); }
        }
        // the Blade Dancer of another player moves by the same recordings as one's own (Waltz.cs). They have to be told what only the hero himself knew: that she dashes, that she goes sideways, and that she just stands there and does not sit or play an emote
        static void Dances(Figure f, NetSnap s, Vector3 at, float dt)
        {
            f.rig.Busy = (s.flags & 18) != 0; bool still = (s.flags & 31) == 0 && s.speed <= .3f && f.rig.Eases(s.pose); f.calm = still ? f.calm + dt : 0;
            var d = at - f.at; d.y = 0; float a = 0; if ((s.flags & 4) != 0 && s.speed > .6f && d.sqrMagnitude > 1e-6f) a = Mathf.Abs(Mathf.DeltaAngle(Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg, s.yaw * Mathf.Rad2Deg)); f.side = Mathf.Lerp(f.side, a, 1 - Mathf.Exp(-9 * dt)); f.rig.Side = f.side > 35;
        }
        static Rig Make(NetPeer p)
        {
            ClassD c = null; foreach (var q in DB.Classes) if (q.id == p.cls) c = q; if (c == null) return null; var r = new Rig("other", 1, 1, c.stance); r.Outfit = Dyes.Heard(p.cls, Worn(p.look, p.cls), p.fem); r.Gown = Masks.Gown(p.cls, r.Outfit); r.WearSoon(c.id, p.fem, Unpack(p.look, c.id, p.fem)); r.WearArms(Geo.Body("arm_" + c.id)); Sheath.On(r); if (c.id == "shield" || c.id == "warlock" || c.id == "archer") r.freeLeft = true; r.Armed(false); return r;
        }
        void Away(int id, bool show) { Figure f; if (!figures.TryGetValue(id, out f)) return; if (show && f.seen) Fx.Burst(f.at + Vector3.up, 16, Fx.Teal, 3, -3); f.rig.Destroy(); figures.Remove(id); bubbles.Remove(id); }

        // ---- words ----
        void Tell(string s) { rows.Add(new Row { s = s, at = Time.unscaledTime, plain = true }); if (rows.Count > 40) rows.RemoveAt(0); }
        void Heard(NetPeer p, string t) { if (quiet && p != null) return; rows.Add(new Row { s = room.Said[room.Said.Count - 1], at = Time.unscaledTime, all = p == null && room.Said[room.Said.Count - 1].StartsWith("Server:") /* HUD-LAY */ }); if (rows.Count > 40) rows.RemoveAt(0); int id = p != null ? p.id : room.Said[room.Said.Count - 1].StartsWith("Server:") ? -1 : 0; if (id >= 0) bubbles[id] = new Bubble { text = t, until = Time.unscaledTime + Mathf.Clamp(3 + t.Length * .07f, 4, 9) }; }
        void Type(bool name) { typing = true; naming = name; text = ""; for (int i = 0; i < In.RHeld.Length; i++) In.RHeld[i] = In.RDown[i] = false; In.RFire = In.RFireDown = In.RAim = false; In.RLook = Vector2.zero; In.Chat = true; }
        // the keys come back one picture later, so that the Esc or Enter that ended it does nothing else
        void Hush() { typing = naming = false; text = ""; letGo = true; }
        void Send()
        {
            string s = text.Trim(); if (naming) { if (s != "") Name(s); Hush(); return; } Hush(); if (s == "") return; if (Jerry.Heard(s)) return; /* JERRY: an order for him */ if (s[0] != '/') { if (room != null && room.State == NetState.On) room.Say(s); else Tell("Nobody can hear you right now."); return; }
            var q = s.Substring(1).Split(new[] { ' ' }, 2); switch (q[0].ToLowerInvariant())
            {
                case "name": if (q.Length > 1) Name(q[1].Trim()); break; case "quiet": quiet = !quiet; Tell(quiet ? "You do not hear the others now." : "You hear the others again."); break; case "offline": Offline = true; break; case "online": Offline = false; ask = 0; if (room != null && room.State == NetState.Ended) Leave(); Tell("Looking for the others."); break;
                case "who": if (room == null || room.State != NetState.On) { Tell("Not connected."); break; } var o = new List<string>(); foreach (var p in room.Peers.Values) o.Add(p.name + (p.last != null && p.last.place > 10 ? " (in the arena)" : p.last != null && p.last.place > 0 ? " (level " + p.last.place + ")" : "")); Tell(o.Count == 0 ? "Nobody else is here." : "Here: " + string.Join(", ", o)); break;
                default: Tell("You can say /name, /who, /quiet, /offline or /online."); break;
            }
        }
        void Name(string s) { var b = new System.Text.StringBuilder(); foreach (char c in s) if (b.Length < 18 && (char.IsLetterOrDigit(c) || c == ' ' || c == '\'' || c == '.' || c == '-' || c == '_')) b.Append(c); s = b.ToString().Trim(); if (s == "") return; Called = s; dressed = null; Tell("The others call you " + s + " now."); }

        float wipeAt; // when the next letter goes while Backspace is held
        void Keys()
        {
            bool talk = false, enter = false, esc = false, wipe = false, rub = false;
#if ENABLE_INPUT_SYSTEM
            var k = Keyboard.current; if (k == null) return; if (listens != k) { if (listens != null) listens.onTextInput -= Letter; listens = k; k.onTextInput += Letter; } enter = k.enterKey.wasPressedThisFrame || k.numpadEnterKey.wasPressedThisFrame; esc = k.escapeKey.wasPressedThisFrame; wipe = k.backspaceKey.wasPressedThisFrame; rub = k.backspaceKey.isPressed; talk = k.tKey.wasPressedThisFrame;
#else
            foreach (char c in Input.inputString) Letter(c); enter = Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter); esc = Input.GetKeyDown(KeyCode.Escape); wipe = Input.GetKeyDown(KeyCode.Backspace); rub = Input.GetKey(KeyCode.Backspace); talk = Input.GetKeyDown(KeyCode.T);
#endif
            if (!typing) { if ((enter || talk && Game.I.hero.peace) && !letGo && Live != null && !Hud.Open && Game.Now != Mode.Pick) Type(false); return; } if (Hud.Open || esc) { Hush(); return; } // one letter at once; held down, after a moment one after the other
            float now = Time.unscaledTime; int less = 0; if (wipe) { less = 1; wipeAt = now + .4f; } else if (rub) while (now >= wipeAt && less < 6) { less++; wipeAt += .03f; } if (now > wipeAt + .2f) wipeAt = now;
            for (; less > 0 && text.Length > 0; less--) text = text.Substring(0, text.Length - (text.Length > 1 && char.IsLowSurrogate(text[text.Length - 1]) ? 2 : 1)); if (enter) Send();
        }
#if ENABLE_INPUT_SYSTEM
        Keyboard listens; void OnDisable() { if (listens != null) listens.onTextInput -= Letter; listens = null; }
#endif
        void Letter(char c) { if (typing && !char.IsControl(c) && text.Length < (naming ? 18 : 90)) text += c; }

        // ---- on the screen ----
        void Put(float x, float y, float w, float h, string s, int size, Color c, TextAnchor a, bool strong) { st.font = strong ? bold : body; st.fontSize = size; st.alignment = a; st.normal.textColor = new Color(.05f, .03f, .14f, c.a * .75f); GUI.Label(new Rect(x + 1, y + 2, w, h), s, st); st.normal.textColor = c; GUI.Label(new Rect(x, y, w, h), s, st); }
        static void Box(float x, float y, float w, float h, float a) { var o = GUI.color; GUI.color = new Color(.07f, .09f, .20f, a); GUI.DrawTexture(new Rect(x, y, w, h), Texture2D.whiteTexture); GUI.color = o; }
        void OnGUI()
        {
            using var mark_ = Mark_.NetGui.Auto(); /* Otto 5/03: a mark for the profiler, nothing else */
            if (Event.current.type != EventType.Repaint || Loading.Hides || Cam.Watch != null || !Cam.C || Game.Now == Mode.Pick || Hud.Open || room == null && rows.Count == 0) return; if (st == null) { st = new GUIStyle(GUI.skin.label) { richText = false, wordWrap = false, clipping = TextClipping.Overflow }; body = Resources.Load<Font>("SpireFonts/Kanit-Regular"); bold = Resources.Load<Font>("SpireFonts/Kanit-SemiBold"); }
            float k = Screen.height / 1080f, T = Time.unscaledTime; var keep = GUI.matrix; GUI.matrix = Matrix4x4.Scale(new Vector3(k, k, 1)); GUI.depth = 5; // HUD-LAY: without W and H
            if (room != null && Game.Now == Mode.City) { foreach (var p in room.Peers.Values) { Figure f; if (!figures.TryGetValue(p.id, out f) || !f.seen) continue; Over(f.at + Vector3.up * SteedSeen.Lift(p.id) /* NET-STEED */, p.id, p.name, k, T); } if (Game.I.hero != null) Over(Game.I.hero.pos + Vector3.up * Game.I.hero.height, 0, "", k, T); }
            Words(T); // HUD-LAY: the chat and the line of the server (HudPlaces.cs)
            PvpGui(T); // NET-PVP: who marked me, and whom I look at (Pvp.cs)
            GUI.matrix = keep;
        }
        void Over(Vector3 at, int id, string name, float k, float T)
        {
            var v = Cam.C.WorldToScreenPoint(at + Vector3.up * 2.12f); if (v.z < .3f || v.z > 55 || v.x < -800 * k || v.y < -400 * k || v.x > Screen.width + 800 * k || v.y > Screen.height + 400 * k) return; /* HUD-LAY: nor beside the screen */ float x = v.x / k, y = (Screen.height - v.y) / k, A = Mathf.Clamp01((55 - v.z) / 12), A0 = A; if (name != "" && Menus.WOn(HudPlan.WNames)) { A *= Menus.WClear(HudPlan.WNames); var m_ = Menus.WAt(HudPlan.WNames, x, y); Put(x - 200, y - 26, 400, 26, name, 19, PvpName(id, x, y, Menus.Tint(HudPlan.WNames, new Color(1, .97f, .88f, A))) /* HUD-LAY; NET-PVP: red when we can fight, a sign for the switch (Pvp.cs) */, TextAnchor.MiddleCenter, true); GUI.matrix = m_; } A = A0 * Menus.WClear(HudPlan.WWords); // HUD-LAY
            Bubble b; if (!bubbles.TryGetValue(id, out b)) return; if (T > b.until) { bubbles.Remove(id); return; } if (!Menus.WOn(HudPlan.WWords)) return; var k_ = Menus.WAt(HudPlan.WWords, x, y - 30); /* HUD-LAY */ st.font = body; st.fontSize = 19; st.wordWrap = true; if (b.w == 0) { said_.text = b.text; b.w = Mathf.Min(320, st.CalcSize(said_).x + 8); b.h = st.CalcHeight(said_, b.w); } float w = b.w, h = b.h; A *= Mathf.Clamp01((b.until - T) * 2); Box(x - w / 2 - 12, y - 40 - h, w + 24, h + 10, .78f * A); Put(x - w / 2, y - 36 - h, w, h, b.text, 19, new Color(1, 1, 1, A), TextAnchor.UpperCenter, false); st.wordWrap = false; GUI.matrix = k_; // HUD-LAY
        }
    }
}
