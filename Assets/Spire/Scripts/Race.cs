// Mount races, laid on the game (Kit, 31 December; Owen: "Players set up a track through the woods or over the roofs and race on their mounts. The best times stay on a board.").
// The rules and the clock are in RaceCore.cs, the words in RaceTalk.cs, our own three tracks in RaceOurs.cs, posts and board in RaceSeen.cs, the window and the small panel in MenusRace.cs.
// To lay a track: the window (the board by Longstride Mounts, or the book under Collection, Horses), then ride; E sets a gate where the horse stands, E held down sets the finish. Back at the start E closes the round.
// To be kept it must be ridden once from start to finish by the one who laid it. To race: ride to a start flag, E.
// It reads where the horse is once a picture, after everything has moved, and asks of Steed.cs only two things: to stand on the line (Line) and to wait for Go (Hold).
// Riders never push one another: horses of others are only drawn (SteedSeen.cs), and nothing here changes that.
using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace SpireTest
{
    public static class Race
    {
        public enum Is { Idle, Lays, Wait, Rides, Shown }
        public static Is State { get; private set; } public static readonly RaceStore Store = new RaceStore(); public static RaceTalk Talk { get; private set; } static RaceShare share; static NetRoom room; static bool read; static int wrote; static double writeAt;
        /// the track one rides, and how
        public static RaceTrack T { get; private set; } public static RaceClock Clock { get; private set; } public static bool Two { get; private set; } public static bool Trial { get; private set; } public static bool Solo { get; private set; } static double go; static bool odd;
        /// what was just laid and has not been ridden yet
        public static RaceTrack Draft; static readonly List<RaceGate> lay = new List<RaceGate>(); public static int Laid { get { return lay.Count; } }
        /// the end of the last ride, for the small panel
        public static int LastTime, LastPay; public static bool LastBest; public static string LastWord = ""; static double shownAt; /// the start flag near him, the track chosen in the window
        public static RaceTrack Near; public static string Pick = "";
        static double Now { get { return Time.unscaledTimeAsDouble; } } static Hero P { get { return Fight.P; } }
        public static double Left { get { return go - Now; } } public static int Elapsed { get { return Mathf.Max(0, RaceRules.Hs(Now - go)); } }
        /// the horses stand on the line and wait for Go (Steed.Ride)
        public static bool Hold { get { return State == Is.Wait && Now < go; } }
        static bool Out { get { return Game.Now == Mode.City && !Cave.On && !Inside.On && !Inside.Auto && !Inn.In && !In.Robot; } }
        static bool Riding(out int mount) { int st; HorseS s; Vector3 p; float a, j; bool g; bool on = Steed.Seen(out st, out s, out p, out a, out j, out g) && st == 1; mount = !on ? 0 : ReferenceEquals(s, SteedSpirit.Lull) ? 100 : s.coat; return on; }
        public static bool OnHorse { get { int m; return Out && Riding(out m); } }
        public static string Mount(int m) { return m == 100 ? "Lull" : MD.F != null && MD.F.horses != null && m >= 0 && m < MD.F.horses.Length ? MD.F.horses[m].n : "A horse"; }
        static float Flat(Vector3 a, Vector3 b) { a.y = b.y = 0; return (a - b).magnitude; } static Vector3 At(RaceGate g) { return new Vector3(g.X, 0, g.Z); }
        static int Today { get { return (int)(DateTime.Now.Date - new DateTime(2020, 1, 1)).TotalDays; } }
        public static float ToStart(RaceTrack t) { return P == null ? 1e9f : Flat(P.pos, At(t.G[0])); } public const float StartNear = 14;
        /// the cheats of the developer menu: such a ride does not count
        static bool Cheats { get { return Dev.Breath || Dev.Fly > 0 || Dev.Speed != 1 || Dev.Run > 1.01f; } }

        // ---- on the disk ----
        static string FileName { get { return Path.Combine(Application.persistentDataPath, "races.txt"); } }
        static void Load() { if (read) return; read = true; foreach (var l in RaceOurs.Lines) { var t = RaceTrack.Read(l); if (t == null) { Debug.LogWarning("Spire races: one of our tracks cannot be read"); continue; } t.Ours = true; Store.Add(t); } try { if (File.Exists(FileName)) Store.Read(File.ReadAllText(FileName)); } catch (Exception e) { Debug.LogWarning("Spire races: " + e.Message); } wrote = Store.Change; }
        static void Save() { if (wrote == Store.Change || In.Robot) return; wrote = Store.Change; try { string f = FileName, n = f + ".new"; File.WriteAllText(n, Store.Write()); if (File.Exists(f)) File.Replace(n, f, null); else File.Move(n, f); } catch (Exception e) { Debug.LogWarning("Spire races: not written, " + e.Message); } }

        // ---- laying ----
        public static void Lay() { if (!OnHorse) { Hud.Note("Get on your horse first (" + MKeys.Names[(int)MKey.Book] + ")", 2.4f); return; } Stop(); Draft = null; lay.Clear(); State = Is.Lays; down = -1; Hud.Note("Ride your way. " + In.Name(Act.Use) + " sets a gate where you are, the first one is the start", 5); }
        public static void Undo() { if (State == Is.Lays && lay.Count > 0) { lay.RemoveAt(lay.Count - 1); Sfx.Play("tick", .4f, .8f); } }
        public static void GiveUp() { if (State == Is.Lays) { State = Is.Idle; lay.Clear(); Hud.Note("The track is given up", 2); } }
        static bool Free(float x, float z) { return Steed.Clear(new Vector3(x, 0, z)); } static float Ground(Vector3 p) { Game.I.Keep(ref p); return p.y; }
        /// the widest gate that has room here: no trunk, no wall, no steep side between the posts. 0: none
        public static float Fit(Vector3 p, float a)
        {
            float c = Mathf.Cos(a), s = Mathf.Sin(a); foreach (float h in RaceRules.Halves) { float lo = 1e9f, hi = -1e9f; bool ok = true; int n = Mathf.CeilToInt(h * 4); for (int i = 0; i <= n && ok; i++) { float u = -h + 2 * h * i / n, x = p.x + c * u, z = p.z - s * u; if (!Free(x, z)) { ok = false; break; } float y = Ground(new Vector3(x, 0, z)); if (y < -2) ok = false; lo = Mathf.Min(lo, y); hi = Mathf.Max(hi, y); } if (ok && hi - lo <= 2.6f) return h; } return 0;
        }
        // one more gate at the horse's feet. last: the finish
        static void Set(bool last)
        {
            int st; HorseS hs; Vector3 p; float a, j; bool gz; if (!Steed.Seen(out st, out hs, out p, out a, out j, out gz) || st != 1) return; if (Rounds) { Done(true); return; }
            if (lay.Count > 0) { float d = Flat(p, At(lay[lay.Count - 1])); if (d < RaceRules.LeastStep) { Hud.Note("Too close to the last gate", 1.6f); return; } if (d > RaceRules.MostStep) { Hud.Note("Too far from the last gate: at most " + RaceRules.MostStep + " m. Ride back a little", 2.6f); return; } }
            if (last && lay.Count < RaceRules.LeastBetween + 1) { Hud.Note("Not yet: " + RaceRules.LeastBetween + " gates at least between start and finish", 2.4f); return; } if (!last && lay.Count > RaceRules.MostBetween) { Hud.Note("No more gates. Hold " + In.Name(Act.Use) + " for the finish", 2.4f); return; }
            float h = Fit(p, a); if (h <= 0) { Hud.Note("No room for a gate here", 1.6f); return; } lay.Add(RaceGate.At(p.x, p.z, a, h)); Sfx.Play("wood", .45f); if (last) Done(false);
        }
        /// back at the start with enough gates: E closes the round
        static bool Rounds { get { return lay.Count > RaceRules.LeastBetween && P != null && Flat(P.pos, At(lay[0])) < 10 && Flat(At(lay[0]), At(lay[lay.Count - 1])) >= RaceRules.LeastStep; } }
        static void Done(bool round)
        {
            var t = new RaceTrack { Name = RaceNames.Of(UnityEngine.Random.Range(1, 1000000)), By = RaceNames.Clean(Menus.Name), Round = round, Mine = true, G = lay.ToArray() }; string w = t.Wrong(); if (w != null) { Hud.Note(w, 3); if (!round) lay.RemoveAt(lay.Count - 1); return; }
            Draft = t; lay.Clear(); State = Is.Idle; Sfx.Play("level", .3f); Game.Next = () => { Pick = ""; Menus.Open(Win.Race); };
        }
        static RaceTrack Sealed(RaceTrack d) { var t = new RaceTrack { Name = d.Name, By = d.By, Round = d.Round, Laps = d.Laps, Mine = true, G = d.G }; return t; }

        // ---- to the line ----
        /// alone against the clock, from where he stands near the start
        public static void Alone(RaceTrack t)
        {
            if (t == null || P == null) return; if (!OnHorse) { Hud.Note("Get on your horse first (" + MKeys.Names[(int)MKey.Book] + ")", 2.4f); return; } if (ToStart(t) > StartNear * 2) { Hud.Note("Ride to the start flag first", 2); return; } if (t == Draft) { string w = t.Wrong(); if (w != null) { Hud.Note(w, 3); return; } if (Store.Count(true) >= RaceRules.MostMine) { Hud.Note("You have " + RaceRules.MostMine + " tracks already. Take one down first", 3); return; } }
            Stop(); Trial = t == Draft; if (Trial) { t = Sealed(t); t.Seal(); } Solo = true; T = t; go = Now + RaceTalk.Hold; Line(0, 1);
        }
        public static void Call(RaceTrack t) { if (t == null || Talk == null) { Hud.Note("Nobody is here to race with", 2); return; } if (!OnHorse || ToStart(t) > StartNear * 2) { Hud.Note("Ride to the start flag first", 2); return; } Stop(); if (!Talk.Call(t.Id, TwoUp.Carries, Now)) { Hud.Note("A race on this track is called already", 2); return; } Hud.Note("You call a race. Who is near has 20 seconds to join", 3); Sfx.Play("horn", .25f); }
        static void Line(int slot, int of)
        {
            var g = T.G[0]; float c = Mathf.Cos(g.A), s = Mathf.Sin(g.A), u = RaceRules.Side(slot, of, g.Half); Vector3 p = Vector3.zero; for (int k = 0; k < 4; k++) { float back = RaceRules.Behind, side = u * (1 - k / 3f); p = new Vector3(g.X + c * side - s * back, 0, g.Z - s * side - c * back); if (Free(p.x, p.z)) break; } /* a trunk before the start: nearer to the middle */ p.y = Ground(p);
            if (!Steed.Line(p, g.A)) { Fail("You are not on your horse"); return; } Two = TwoUp.Carries; Cam.Yaw = g.A; State = Is.Wait; Clock = null; counted = 4; odd = Cheats;
        }
        static int counted;
        static void Ready() { Solo = Trial = false; T = Store.Of(Talk.Track); if (T == null || !OnHorse || ToStart(T) > 110) { Talk.Leave(Now); Hud.Note("You were not at the start", 2.4f); T = null; return; } go = Talk.Go; Line(Talk.Slot, Talk.Riders.Count); }
        static void Off(RaceOff why) { if (State == Is.Wait && !Solo) State = Is.Idle; string s = why == RaceOff.Called ? "The race is called off" : why == RaceOff.Full ? "The race is full, or already closed" : why == RaceOff.Line ? "The line to the one who called the race is gone" : ""; if (s != "") Hud.Note(s, 2.4f); }
        /// whatever he is at, it ends
        public static void Stop() { if (Talk != null && Talk.Busy) Talk.Leave(Now); if (State != Is.Lays) State = Is.Idle; else { State = Is.Idle; lay.Clear(); } Clock = null; T = null; }
        static void Fail(string why) { if (Talk != null && Talk.Busy && !Solo) Talk.Leave(Now); LastTime = LastPay = 0; LastBest = false; LastWord = why; shownAt = Now; State = Is.Shown; Clock = null; Sfx.Play("cork", .35f, .7f); }

        // ---- the ride ----
        static double t0; static Vector3 p0;
        static void Ride()
        {
            int mount; if (!Out || P.down || !Riding(out mount)) { Fail(!Out ? "Through a door: you are out" : "Off the horse: you are out"); return; } if (TwoUp.Carries != Two) { Fail(Two ? "You are no longer two: you are out" : "Two on the horse now: you are out"); return; } if (Cheats) odd = true;
            if (State == Is.Wait) { if (!Solo && Talk.Before) go = Talk.Go; double l = go - Now; int n = (int)Math.Ceiling(l); if (n < counted && n > 0 && n < 4) { counted = n; Sfx.Play("tick", .5f, .8f); } if (l > 0) { t0 = Now; p0 = P.pos; return; } State = Is.Rides; Clock = new RaceClock(T, go); Sfx.Play("horn", .3f); }
            int was = Clock.Passed, k = Clock.Step(t0, p0.x, p0.z, Now, P.pos.x, P.pos.z); t0 = Now; p0 = P.pos;
            for (int i = 1; i <= k; i++) { bool last = was + i == T.Steps; if (!Solo && Talk.Is == RaceIs.Rides) Talk.Passed(was + i, Clock.Splits[was + i - 1], last, Now); if (!last) Sfx.Play("wood", .35f, 1.15f); }
            if (Clock.End == RaceEnd.Finished) Finish(mount); else if (Clock.End != RaceEnd.None) Fail(Clock.End == RaceEnd.Away ? "You left the track" : Clock.End == RaceEnd.Late ? "That took too long" : "You were set somewhere else");
        }
        static void Finish(int mount)
        {
            int hs = Clock.Time; var own = Store.Own(T.Id, Two, Menus.Name); LastTime = hs; LastBest = own != null && hs < own.Hs; LastPay = 0; LastWord = ""; shownAt = Now; State = Is.Shown; Sfx.Play("level", .4f);
            if (odd && !T.Test) { LastWord = "With developer help: it does not count"; return; } if (!RaceRules.Possible(T, hs, Two)) { LastWord = "No horse is that fast: it does not count"; return; }
            if (Trial) { Trial = false; if (!Store.Add(T)) { LastWord = "There is no room for another track"; return; } Draft = null; Pick = T.Id; LastWord = T.Name + " is a track now"; } else if (!T.Test && !Heroes.Free) { string key = Who.P + "spire.unity.race.pay"; var pay = RacePay.Read(PlayerPrefs.GetString(key, "")); LastPay = pay.For(Today, LastBest); PlayerPrefs.SetString(key, pay.Write()); if (LastPay > 0) Bag.Marks(LastPay); }
            if (!Heroes.Free) Store.Put(T.Id, new RaceTime { Who = Menus.Name, Hs = hs, Mount = mount, Two = Two, Mine = true, Day = Today }); Save();
        }

        // ---- what E does ----
        static double down = -1; static readonly Spot set = new Spot { r = 30, go = () => down = Now }, flag = new Spot { r = 30, go = () => { var t = Near; if (t != null) { Pick = t == Draft ? "" : t.Id; Menus.Open(Win.Race); } } }, join = new Spot { r = 30, go = () => { if (offered != 0) Join(offered); } }, board = new Spot { r = 30, go = () => { Pick = Draft != null ? "" : Pick; Menus.Open(Win.Race); } };
        static readonly Spot now_ = new Spot { r = 30, say = "Start now, without waiting", go = () => { if (Talk != null) Talk.Close(Now); } }; static int offered, saidFor, setSays = -1; static RaceTrack flagFor; static int flagAt = -1; static float look;
        static void Join(int caller) { RaceOffer o; if (Talk == null || !Talk.Offers.TryGetValue(caller, out o)) return; if (!OnHorse) { Hud.Note("Get on your horse first (" + MKeys.Names[(int)MKey.Book] + ")", 2.4f); return; } Stop(); if (Talk.Join(caller, TwoUp.Carries, Now)) { Hud.Note("You ride along. At the start you are set on the line", 3); Sfx.Play("strap", .4f); } }
        static void Keys()
        {
            if (State == Is.Lays)
            {
                if (Game.Now != Mode.City) { GiveUp(); return; } if (!OnHorse) { down = -1; return; } /* he may get off and on again, and go through a door */ if (down >= 0) { if (Now - down > .6) { down = -1; Set(true); } else if (!In.Held(Act.Use)) { down = -1; Set(false); } }
                if (State != Is.Lays || Hud.Open) return; int say = Rounds ? 1000 : lay.Count; if (say != setSays) { setSays = say; set.say = Rounds ? "Close the round here" : lay.Count == 0 ? "Set the start here" : lay.Count <= RaceRules.LeastBetween ? "Set gate " + lay.Count : lay.Count <= RaceRules.MostBetween ? "Set gate " + lay.Count + ". Hold: the finish" : "Hold: the finish"; } set.p = P.pos; Wild.Here = set; return;
            }
            if (State == Is.Wait || State == Is.Rides) { Wild.Here = null; return; } if (Hud.Open || !Out || P.down) return; if (Talk != null && Talk.Is == RaceIs.Calls && !Talk.Closed && Talk.Riders.Count > 1) { Wild.Here = now_; now_.p = P.pos; return; } if (Talk != null && (Talk.Before || Talk.Is == RaceIs.Rides)) return;
            // somebody near calls a race. On foot one hears and sees nothing of races (Owen, 1 January); only the wooden board by the stable can be read
            bool horse = OnHorse; offered = 0; if (horse && Talk != null) foreach (var o in Talk.Offers.Values) if (Store.Of(o.track) == null) { if (look <= 0) share.Want(o.caller, o.track); } else if (offered == 0 && o.phase == 1 && o.riders.Length < RaceRules.MostRiders) { offered = o.caller; if (saidFor != o.nr) { saidFor = o.nr; var t = Store.Of(o.track); Hud.Note(NameOf(o.caller) + " calls a race: " + t.Name + ", " + Mathf.RoundToInt(t.Length) + " m", 4); Sfx.Play("horn", .2f); join.say = "Join the race: " + t.Name; } }
            if (offered != 0) { join.p = P.pos; Wild.Here = join; return; }
            if (look <= 0) { look = .2f; Near = null; float best = StartNear; if (Draft != null && ToStart(Draft) < best) Near = Draft; if (Near == null) foreach (var t in Store.Tracks) { float d = ToStart(t); if (d < best) { best = d; Near = t; } } if (Near != flagFor || flagAt != Store.Change) { flagFor = Near; flagAt = Store.Change; if (Near != null) { var b = Store.Best(Near.Id, false); flag.say = Near == Draft ? "Ride your new track" : Near.Name + ", " + Mathf.RoundToInt(Near.Length) + " m, " + (b != null ? "best " + RaceRules.Say(b.Hs) : "no time yet"); } } }
            if (!horse) Near = null; if (Wild.Here != null) return; if (Near != null) { flag.p = P.pos; Wild.Here = flag; } else if (RaceSeen.ByBoard(P.pos)) { board.say = "Read the race board"; board.p = P.pos; Wild.Here = board; }
        }

        // ---- the others ----
        public static string NameOf(int id) { if (room != null && id == room.Me || id == 0) return Menus.Name; NetPeer p; return room != null && room.Peers.TryGetValue(id, out p) && p.name != "" ? p.name : "Somebody"; }
        static bool Here(NetPeer p) { return p != null && p.last != null && p.last.place == 0 && (p.last.flags & (1024 | InsideRule.Indoors | BoatWord.Aboard)) == 0; }
        static RaceSees Sees(int id) { NetPeer p; if (room == null || P == null || !Out || !room.Peers.TryGetValue(id, out p) || !Here(p)) return new RaceSees(); float x = p.last.x - P.pos.x, z = p.last.z - P.pos.z; return new RaceSees { here = true, rides = (p.last.flags & SteedWord.Rides) != 0, far = Mathf.Sqrt(x * x + z * z) }; }
        static readonly List<int> near = new List<int>(); static IEnumerable<int> Around() { near.Clear(); if (room != null) foreach (var p in room.Peers.Values) { var s = Sees(p.id); if (s.here && s.far < RaceTalk.Near) near.Add(p.id); } return near; }
        static void Tell(int id, string m, bool news) { if (room != null) SeenWords.Tell(room, id, m, news); }
        static void Told(NetPeer p, string m) { if (Talk == null || m == null || m.Length < 4 || m[0] != 'r') return; Talk.Me = room.Me; if (!Talk.Hear(p.id, m, Now)) share.Hear(p.id, p.name, m, Now); }
        static void Left_(NetPeer p) { if (Talk != null) Talk.Left(p.id, Now); if (share != null) share.Left(p.id); }
        static void Bind(NetRoom r)
        {
            if (room != null) { room.Told -= Told; room.Left -= Left_; } if (Talk != null) { Talk.Cut(); if (Talk.Busy && State == Is.Rides) Solo = true; /* the line is gone: he rides on, and his time counts */ } room = r; Talk = null; share = null; if (room == null) return;
            Talk = new RaceTalk(Tell, Around, Sees, () => room != null ? Math.Max(0, Math.Min(400, room.Ping)) / 2000 : 0, id => Store.Of(id), RaceTalk.Start(DateTimeOffset.UtcNow.ToUnixTimeSeconds())) { Me = room.Me }; Talk.Ready += Ready; Talk.Off += Off; share = new RaceShare(Store, Tell); room.Told += Told; room.Left += Left_;
        }

        // ---- for the developer ----
        static RaceStand stand_; public static int Trying { get; private set; }
        /// a round track of ten gates about the place where he stands; it is never kept and never told
        public static RaceTrack TestTrack()
        {
            var me = P; if (me == null || !Out) return null; for (float r = 38; r < 75; r += 6) { var g = new List<RaceGate>(); var mid = me.pos + me.Fwd * 0 + new Vector3(Mathf.Cos(me.a), 0, -Mathf.Sin(me.a)) * r; /* he stands at the start, the ring lies to his right */ for (int i = 0; i < 10; i++) { float a = me.a - Mathf.PI / 2 + i * Mathf.PI / 5; for (int k = 0; k < 9; k++) { float q = r + (k % 2 == 0 ? 1 : -1) * (k + 1) / 2 * 2.5f; var p = mid + new Vector3(Mathf.Sin(a), 0, Mathf.Cos(a)) * q; float w = Fit(p, a + Mathf.PI / 2); if (w > 0) { g.Add(RaceGate.At(p.x, p.z, a + Mathf.PI / 2, w)); break; } } } var t = new RaceTrack { Name = "Test track 1", By = "Dev", Round = true, Laps = 1, Test = true, G = g.ToArray() }; if (t.Wrong() != null) continue; t.Seal(); foreach (var o in Store.Tracks.ToArray()) if (o.Test) Store.Remove(o.Id); Store.Add(t); return t; } return null;
        }
        /// a stand-in rides up, and joins every race you call
        public static void Try() { if (!Dev.Allowed) return; bool was = Trying != 0; stand_ = null; Trying = 0; if (was) { NetPlay.Usually(); return; } Trying = 1; NetPlay.Join(() => stand_ = new RaceStand((x, z) => Ground(new Vector3(x, 0, z)), TwoUp.Pretend, id => Store.Of(id), RaceTalk.Start(DateTimeOffset.UtcNow.ToUnixTimeSeconds()))); Hud.Note("Ride to a start flag and call a race: the stand-in joins", 4); }

        [DefaultExecutionOrder(221)] // after the others and their horses
        class Keeper : MonoBehaviour
        {
            [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)] static void Boot() { State = Is.Idle; Talk = null; share = null; room = null; stand_ = null; Trying = 0; Draft = null; T = null; Clock = null; Near = flagFor = null; lay.Clear(); down = -1; setSays = -1; Two = Trial = Solo = false; RaceSeen.Reset(); if (Application.isBatchMode) return; var g = new GameObject("Mount races"); DontDestroyOnLoad(g); g.AddComponent<Keeper>(); }
            float shareAt;
            void LateUpdate()
            {
                if (stand_ != null) stand_.Tick(); var r = NetPlay.Live; if (r != room) Bind(r); if (Game.I == null || P == null || In.Robot || !Menus.On) { RaceSeen.Hide(); return; } Load(); look -= Time.unscaledDeltaTime;
                if (Talk != null) { Talk.Me = room.Me; if (Talk.Before && State != Is.Wait && (!Out || P.down)) Talk.Leave(Now); Talk.Tick(Now); if ((shareAt -= Time.unscaledDeltaTime) <= 0) { shareAt = .25f; share.Me = Menus.Name; share.Day = Today; share.Tick(Now, room.Peers.Keys); } SeenWords.Pump(room); }
                if (State == Is.Wait || State == Is.Rides) Ride(); else if (State == Is.Shown && Now - shownAt > 9 && !(Talk != null && Talk.Is == RaceIs.Done)) { State = Is.Idle; T = null; } Keys(); if (Now > writeAt) { writeAt = Now + 20; Save(); }
                RaceSeen.Show(Out, State, T, Clock, Draft, lay, P.pos, OnHorse);
            }
            void OnDestroy() { Save(); Bind(null); RaceSeen.Hide(); }
        }
    }

    public static partial class Hud
    {
        /// developer menu, page Pets
        static void DevRace(float X, ref float y, float ww)
        {
#if UNITY_EDITOR
            int q = Row(X, ref y, ww, new[] { "Lay a test track here", "A stand-in races against me" }, Race.Trying == 1 ? 1 : -1, 2); if (q == 0) Game.Next = () => { Show(Panel.None); var t = Race.TestTrack(); Note(t == null ? "No room for a track here. Try a meadow" : "Test track: " + Mathf.RoundToInt(t.Length) + " m, you stand at its start. Get on your horse and press E", 4); }; if (q == 1) Game.Next = () => { Show(Panel.None); Race.Try(); };
#endif
        }
    }
}
