// Mount races: the words between the games (Kit, 31 December). Without Unity, so that they can be tried with several games over bad lines. All of them are private words through SeenWords.
// ---- tracks and best times, between all who are in the same room (RaceShare) ----
//   rd0|id,alone,two,mountA,mountB;...   the tracks I know and MY best times on them (hundredths, 0: none). rd0 to rd2, 15 tracks in each; to everybody at meeting, at a change and every 25 s
//   rq|id                                I do not know this track: tell me
//   rt|id|name|by|laps|round|gates       here it is. The id is worked out from all the rest, so it cannot be another one
//   Everybody tells only his own times, and they are kept under the name the room knows him by: nobody can tell a time for somebody else. Each is held against what a horse can do.
// ---- a race (RaceTalk) ----
//   race|nr|track|phase|left|riders      said by the one who calls, once a second and at every change: to all near him and to all who ride. nr grows from one call to the next
//                                        phase 1 who wants may join, 2 closed: these ride, 3 called off. left: ms until Go (as it will be when the server passes the word on). riders "12,15"
//   rr|caller|nr|state|two|n|t;t;t       said by every rider, once a second and at every gate: to the caller, and after Go to all who ride. state 1 let me ride, 2 I ride, 3 I am at the finish, 4 I am out
//                                        n gates passed, and the times (hundredths since Go) at the last three of them: a lost word heals with the next
// Go is the same moment for all: each game works it out from every word of the caller and believes the earliest, for a line can only make a word late, never early. From then on the caller is
// a rider like the others: if he leaves, the race goes on. Everybody's time is taken by his own game between Go and the finish, so a bad line changes when one reads a time, never the time.
// Who does not know these words reads over them: he never joins, and nobody waits for him.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace SpireTest
{
    /// tells the others of the tracks and the best times of this player, and takes in what they tell
    public class RaceShare
    {
        public const double Again = 25, AskEvery = 1.5, GiveEvery = .8; public const int Each = 15, Parts = 3; const int MostTaken = 12;
        class Peer { public double tellAt, askAt, giveAt; public int part = -1, taken; public readonly List<string> wants = new List<string>(); public readonly Dictionary<string, string> waits = new Dictionary<string, string>(); }
        readonly RaceStore store; readonly Action<int, string, bool> tell; readonly Dictionary<int, Peer> peers = new Dictionary<int, Peer>(); int seen = -1; public string Me = ""; /// the name of the hero on the stage: only his times are told
        public int Day; public RaceShare(RaceStore s, Action<int, string, bool> tell) { store = s; this.tell = tell; }
        static bool Num(string s, int most, out int v) { return int.TryParse(s, NumberStyles.None, CultureInfo.InvariantCulture, out v) && v <= most; }
        string Part(int part)
        {
            var b = new StringBuilder("rd" + part + "|"); int i = 0; foreach (var t in store.Tracks) { if (t.Test) continue; int k = i++; if (k / Each != part) continue; var a = store.Own(t.Id, false, Me); var c = store.Own(t.Id, true, Me); if (k % Each > 0) b.Append(';'); b.Append(t.Id).Append(',').Append(a != null ? a.Hs : 0).Append(',').Append(c != null ? c.Hs : 0).Append(',').Append(a != null ? a.Mount : 0).Append(',').Append(c != null ? c.Mount : 0); }
            return i > part * Each ? b.ToString() : null;
        }
        readonly string[] ready = new string[Parts]; string readyFor = ""; // made once for all, not for everybody
        public void Left(int id) { peers.Remove(id); }
        public void Clear() { peers.Clear(); }
        /// once a picture, or less often. ids: who is in the room
        public void Tick(double now, IEnumerable<int> ids)
        {
            if (seen != store.Change || readyFor != Me) { bool first = seen < 0; seen = store.Change; readyFor = Me; for (int i = 0; i < Parts; i++) ready[i] = Part(i); if (!first) foreach (var p in peers.Values) { p.part = 0; p.tellAt = Math.Min(p.tellAt, now + .5); } }
            foreach (int id in ids)
            {
                Peer p; if (!peers.TryGetValue(id, out p)) { if (peers.Count > 60) continue; peers[id] = p = new Peer { part = 0, tellAt = now + 1 + peers.Count % 10 * .2 }; }
                if (now >= p.tellAt) { if (p.part < 0) p.part = 0; string m = ready[p.part]; if (m != null) tell(id, m, false); p.part++; if (p.part >= Parts || ready[p.part] == null) { p.part = -1; p.tellAt = now + Again; } else p.tellAt = now + 1; }
                if (p.wants.Count > 0 && now >= p.askAt) { p.askAt = now + AskEvery; string w = p.wants[0]; p.wants.RemoveAt(0); if (store.Of(w) == null) tell(id, "rq|" + w, false); }
            }
        }
        /// this track is needed now (somebody calls a race on it)
        public void Want(int id, string track) { Peer p; if (peers.TryGetValue(id, out p) && RaceTrack.IsId(track) && !p.wants.Contains(track)) p.wants.Insert(0, track); }
        /// true: it was one of these words. who: the name the room knows him by
        public bool Hear(int id, string who, string m, double now)
        {
            if (m == null || m.Length < 4 || m[0] != 'r') return false; Peer p; bool rd = m[1] == 'd' && m[2] >= '0' && m[2] < '0' + Parts && m[3] == '|', rq = m.StartsWith("rq|", StringComparison.Ordinal), rt = m.StartsWith("rt|", StringComparison.Ordinal); if (!rd && !rq && !rt) return false;
            if (!peers.TryGetValue(id, out p)) { if (peers.Count > 60) return true; peers[id] = p = new Peer { part = 0, tellAt = now + 1 }; }
            if (rq) { string w = m.Substring(3); var t = RaceTrack.IsId(w) ? store.Of(w) : null; if (t != null && !t.Test && now >= p.giveAt) { p.giveAt = now + GiveEvery; tell(id, "rt|" + t.Write(), true); } return true; }
            if (rt) { if (p.taken >= MostTaken || m.Length > 620) return true; var t = RaceTrack.Read(m.Substring(3)); if (t == null || store.Of(t.Id) != null) return true; if (store.Add(t)) { p.taken++; string row; if (p.waits.TryGetValue(t.Id, out row)) { p.waits.Remove(t.Id); Row(who, row.Split(',')); } } return true; }
            if (m.Length > 620) return true; var rows = m.Substring(4).Split(';'); for (int i = 0; i < rows.Length && i < Each; i++)
            {
                var q = rows[i].Split(','); if (q.Length != 5 || !RaceTrack.IsId(q[0])) continue; if (store.Of(q[0]) != null) { Row(who, q); continue; }
                if (p.taken >= MostTaken) continue; if (p.waits.Count < 45) p.waits[q[0]] = rows[i]; if (p.wants.Count < 20 && !p.wants.Contains(q[0])) p.wants.Add(q[0]);
            }
            return true;
        }
        void Row(string who, string[] q) { int a, b, c, d; if (string.IsNullOrEmpty(who) || q.Length != 5 || !Num(q[1], 200000, out a) || !Num(q[2], 200000, out b) || !Num(q[3], 999, out c) || !Num(q[4], 999, out d)) return; if (a > 0) store.Put(q[0], new RaceTime { Who = who, Hs = a, Mount = c, Day = Day }); if (b > 0) store.Put(q[0], new RaceTime { Who = who, Hs = b, Mount = d, Two = true, Day = Day }); }
    }

    public enum RaceIs { None, Calls, Asks, Set, Rides, Done, Out }
    /// why it came to nothing before Go: called off, the line to the caller is gone, he has closed without me, I let it be
    public enum RaceOff { Called, Line, Full, Mine }
    public struct RaceWord
    {
        public int nr, phase, left; public string track; public int[] riders;
        public string Write() { return "race|" + nr + "|" + track + "|" + phase + "|" + left + "|" + string.Join(",", Array.ConvertAll(riders, v => v.ToString(CultureInfo.InvariantCulture))); }
        public static bool Is(string m) { return m != null && m.StartsWith("race|", StringComparison.Ordinal); }
        public static bool Read(string m, out RaceWord w)
        {
            w = new RaceWord(); if (!Is(m) || m.Length > 140) return false; var q = m.Split('|'); if (q.Length != 6 || !RaceTrack.IsId(q[2]) || !int.TryParse(q[1], NumberStyles.None, CultureInfo.InvariantCulture, out w.nr) || !int.TryParse(q[3], NumberStyles.None, CultureInfo.InvariantCulture, out w.phase) || !int.TryParse(q[4], NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out w.left)) return false;
            if (w.phase < 1 || w.phase > 3 || w.left > (RaceTalk.JoinFor + RaceTalk.LineUp + 1) * 1000 || w.left < -60000) return false; w.track = q[2]; var r = q[5].Split(','); if (r.Length > RaceRules.MostRiders) return false; w.riders = new int[r.Length]; for (int i = 0; i < r.Length; i++) { if (!int.TryParse(r[i], NumberStyles.None, CultureInfo.InvariantCulture, out w.riders[i])) return false; for (int k = 0; k < i; k++) if (w.riders[k] == w.riders[i]) return false; } return true;
        }
    }
    public struct RiderWord
    {
        public int caller, nr, state, n; public bool two; public int[] t;
        public string Write() { return "rr|" + caller + "|" + nr + "|" + state + "|" + (two ? 1 : 0) + "|" + n + "|" + string.Join(";", Array.ConvertAll(t, v => v.ToString(CultureInfo.InvariantCulture))); }
        public static bool Is(string m) { return m != null && m.StartsWith("rr|", StringComparison.Ordinal); }
        public static bool Read(string m, out RiderWord w)
        {
            w = new RiderWord { t = new int[0] }; if (!Is(m) || m.Length > 90) return false; var q = m.Split('|'); var v = new int[7]; if (q.Length != 7) return false; for (int i = 1; i < 6; i++) if (!int.TryParse(q[i], NumberStyles.None, CultureInfo.InvariantCulture, out v[i])) return false; if (v[3] < 1 || v[3] > 4 || v[4] > 1 || v[5] > 200) return false;
            w.caller = v[1]; w.nr = v[2]; w.state = v[3]; w.two = v[4] == 1; w.n = v[5]; var p = q[6].Length == 0 ? new string[0] : q[6].Split(';'); if (p.Length != Math.Min(3, w.n)) return false; w.t = new int[p.Length]; for (int i = 0; i < p.Length; i++) { if (!int.TryParse(p[i], NumberStyles.None, CultureInfo.InvariantCulture, out w.t[i]) || w.t[i] > RaceRules.MostRide * 100 || i > 0 && w.t[i] < w.t[i - 1]) return false; } return true;
        }
    }

    /// what this game sees of somebody else: out of doors here, on a horse, how far off
    public struct RaceSees { public bool here, rides; public float far; }

    public class RaceRider { public int id, state /* as in the word rr */, n; public bool two, lost; public double heard; public readonly Dictionary<int, int> t = new Dictionary<int, int>(); /// hundredths at the finish, 0: not there
        public int Time; }

    /// a race somebody near has called and that one could still join
    public class RaceOffer { public int caller, nr; public string track; public double go, heard; public int phase; public int[] riders; }

    /// what one player's game knows and says about races. Times in seconds. For one thread
    public class RaceTalk
    {
        /// so long may others join, then so long until Go; in the last seconds all stand on the line
        public const double JoinFor = 20, LineUp = 6, Hold = 3.5, Every = 1, Silent = 6.5, Gone = 12, TellDone = 90, Shown = 10; public const float Near = 60;
        readonly Action<int, string, bool> tell; readonly Func<IEnumerable<int>> near; readonly Func<int, RaceSees> sees; readonly Func<double> lag; readonly Func<string, RaceTrack> track; int nr; double sayAt;
        public int Me; public RaceIs Is { get; private set; } public int Caller { get; private set; } public int Nr { get; private set; } public string Track { get; private set; } /// when it starts, by the clock of this game
        public double Go { get; private set; } public bool Closed { get; private set; } public bool Two { get; private set; } public readonly List<RaceRider> Riders = new List<RaceRider>(); public readonly Dictionary<int, RaceOffer> Offers = new Dictionary<int, RaceOffer>(); double heard; bool listed;
        /// Ready: stand on the line now (place Slot of Riders.Count). Off: it came to nothing before Go. News: somebody passed a gate, came to the finish or is out
        public event Action Ready; public event Action<RaceOff> Off; public event Action<RaceRider> News;
        /// lag: how long a word of mine takes to the server, in seconds (half of the ping; 0 if nobody knows). start: a number that grows from one start of the game to the next
        public RaceTalk(Action<int, string, bool> tell, Func<IEnumerable<int>> near, Func<int, RaceSees> sees, Func<double> lag, Func<string, RaceTrack> track, int start) { this.tell = tell; this.near = near; this.sees = sees; this.lag = lag; this.track = track; nr = Math.Max(1, start); Track = ""; }
        public static int Start(long unixSeconds) { long v = (unixSeconds - 1700000000L) * 4; return (int)Math.Max(1, Math.Min(2000000000L, v)); }
        public bool Busy { get { return Is != RaceIs.None; } } public bool Before { get { return Is == RaceIs.Calls || Is == RaceIs.Asks || Is == RaceIs.Set; } }
        public RaceRider Of(int id) { foreach (var r in Riders) if (r.id == id) return r; return null; } public RaceRider Self { get { return Of(Me); } } /// where I stand in the line
        public int Slot { get { for (int i = 0; i < Riders.Count; i++) if (Riders[i].id == Me) return i; return 0; } }

        // ---- what the player does ----
        public bool Call(string id, bool two, double now) { if (Busy || track(id) == null) return false; foreach (var o in Offers.Values) if (o.track == id && o.phase == 1) return false; nr++; Begin(RaceIs.Calls, Me, nr, id, two, now); Go = now + JoinFor + LineUp; listed = true; Riders.Add(new RaceRider { id = Me, state = 1, two = two, heard = now }); SayRace(now, true); return true; }
        /// the caller does not want to wait any longer
        public void Close(double now) { if (Is != RaceIs.Calls || Closed) return; if (Go > now + LineUp) Go = now + LineUp; Closed = true; SayRace(now, true); }
        public bool Join(int caller, bool two, double now) { RaceOffer o; if (Busy || !Offers.TryGetValue(caller, out o) || o.phase != 1 || track(o.track) == null || o.riders.Length >= RaceRules.MostRiders) return false; Begin(RaceIs.Asks, caller, o.nr, o.track, two, now); Go = o.go; heard = o.heard; SayMe(now, true); return true; }
        void Begin(RaceIs s, int caller, int n, string id, bool two, double now) { Is = s; Caller = caller; Nr = n; Track = id; Two = two; anyAt = -1e9; Closed = listed = false; Riders.Clear(); sayAt = now + Every; }
        /// he does not want to, he has got off, he has left the track. After the finish: he has seen enough
        public void Leave(double now)
        {
            if (Is == RaceIs.None) return; if (Before) { if (Is == RaceIs.Calls || Caller == Me) { string m = Word(3, now); foreach (int id in Audience()) tell(id, m, true); } else Say4(now); Clear(); Off?.Invoke(RaceOff.Mine); return; }
            if (Is == RaceIs.Rides) { Is = RaceIs.Out; var r = Self; if (r != null) r.state = 4; doneAt = now; SayMe(now, true); } else Clear();
        }
        void Say4(double now) { var r = Self ?? new RaceRider { id = Me, two = Two }; r.state = 4; string m = Mine(r); tell(Caller, m, true); foreach (var q in Riders) if (q.id != Me && q.id != Caller) tell(q.id, m, true); }
        /// I have passed the n-th gate at t hundredths; last: that was the finish
        public void Passed(int n, int t, bool last, double now) { if (Is != RaceIs.Rides) return; var r = Self; if (r == null) return; r.n = n; r.t[n] = t; if (last) { r.state = 3; r.Time = t; Is = RaceIs.Done; doneAt = now; } SayMe(now, true); }
        double doneAt, anyAt; void Clear() { Is = RaceIs.None; Riders.Clear(); Caller = 0; Track = ""; Closed = listed = false; }
        /// one's own line is gone. Before Go that is the end of it; a ride goes on alone
        public void Cut() { Offers.Clear(); if (Before) { Clear(); Off?.Invoke(RaceOff.Line); } else if (Busy) foreach (var r in Riders) if (r.id != Me && r.state < 3) r.lost = true; }
        /// he has left the game
        public void Left(int id, double now) { Offers.Remove(id); if (!Busy) return; var r = Of(id); if (Is == RaceIs.Calls && r != null) { Riders.Remove(r); SayRace(now, true); return; } if (Before && id == Caller && !(Closed && listed)) { Clear(); Off?.Invoke(RaceOff.Called); return; } if (r != null && r.state < 3) { r.lost = true; News?.Invoke(r); } }

        // ---- the words ----
        readonly List<int> to = new List<int>(); List<int> Audience() { to.Clear(); foreach (var r in Riders) if (r.id != Me) to.Add(r.id); if (to.Count < 12) foreach (int id in near()) if (to.Count < 12 && id != Me && !to.Contains(id)) to.Add(id); return to; }
        string Word(int phase, double now) { var ids = new int[Riders.Count]; for (int i = 0; i < ids.Length; i++) ids[i] = Riders[i].id; return new RaceWord { nr = Nr, track = Track, phase = phase, left = (int)Math.Round((Go - now - lag()) * 1000), riders = ids }.Write(); }
        void SayRace(double now, bool news) { sayAt = now + Every; string m = Word(Closed ? 2 : 1, now); foreach (int id in Audience()) tell(id, m, news); }
        string Mine(RaceRider r) { int k = Math.Min(3, r.n); var t = new int[k]; for (int i = 0; i < k; i++) { int v; r.t.TryGetValue(r.n - k + 1 + i, out v); t[i] = v; } return new RiderWord { caller = Caller, nr = Nr, state = r.state, two = Two, n = r.n, t = t }.Write(); }
        readonly RaceRider asks = new RaceRider { state = 1 };
        void SayMe(double now, bool news) { sayAt = now + Every; var r = Is == RaceIs.Asks || Is == RaceIs.Set ? asks : Self; if (r == null) return; string m = Mine(r); if (Is == RaceIs.Asks || Is == RaceIs.Set) { tell(Caller, m, news); return; } foreach (var q in Riders) if (q.id != Me) tell(q.id, m, news); }

        /// once a picture
        public void Tick(double now)
        {
            if (Offers.Count > 0) { old.Clear(); foreach (var o in Offers.Values) if (now - o.heard > Silent || o.phase != 1 || now > o.go) old.Add(o.caller); foreach (int id in old) Offers.Remove(id); } if (Is == RaceIs.None) return;
            if (Is == RaceIs.Calls) { if (!Closed && now >= Go - LineUp) { Closed = true; SayRace(now, true); } for (int i = Riders.Count - 1; i >= 0 && !Closed; i--) { var r = Riders[i]; if (r.id != Me && now - r.heard > Silent) Riders.RemoveAt(i); } }
            if (Is == RaceIs.Asks && !(Closed && listed) && now - heard > Silent) { Clear(); Off?.Invoke(RaceOff.Line); return; }
            if ((Is == RaceIs.Calls || Is == RaceIs.Asks) && now >= Go - Hold) { if (!listed) { Say4(now); Clear(); Off?.Invoke(RaceOff.Line); return; } bool calls = Is == RaceIs.Calls; Is = RaceIs.Set; if (calls) Closed = true; Ready?.Invoke(); if (Is != RaceIs.Set) return; }
            if (Is == RaceIs.Set && now >= Go) { Is = RaceIs.Rides; foreach (var r in Riders) { r.state = r.state < 2 ? 2 : r.state; r.heard = now; } SayMe(now, true); }
            if (Busy && !Before) { bool any = false; foreach (var r in Riders) { if (r.id == Me) continue; bool was = r.lost; if (r.state < 3 && !r.lost && now - r.heard > Gone) r.lost = true; if (r.lost && !was) News?.Invoke(r); if (r.state < 3 && !r.lost) any = true; } if (any) anyAt = now; /* the result stands a moment for everybody */ if ((Is == RaceIs.Done || Is == RaceIs.Out) && (now - doneAt > TellDone || now - Math.Max(anyAt, doneAt) > Shown)) { Clear(); return; } }
            if (now < sayAt) return; if (Caller == Me && Before) SayRace(now, false); else SayMe(now, false);
        }
        readonly List<int> old = new List<int>();

        /// a private word of another game. true: it was one of these. now: when it came
        public bool Hear(int id, string m, double now)
        {
            if (RaceWord.Is(m)) { RaceWord w; if (id != Me && RaceWord.Read(m, out w)) Called(id, w, now); return true; } if (!RiderWord.Is(m)) return false; RiderWord q; if (id == Me || !RiderWord.Read(m, out q) || !Busy || q.caller != Caller || q.nr != Nr) return true; var r = Of(id);
            if (Is == RaceIs.Calls)
            {
                if (q.state == 4) { if (r != null) { Riders.Remove(r); SayRace(now, true); } return true; } if (r != null) { r.heard = now; r.two = q.two; return true; }
                if (Closed || q.state != 1 || Riders.Count >= RaceRules.MostRiders) return true; var s = sees(id); if (!s.here || s.far > Near * 1.5f) return true; Riders.Add(new RaceRider { id = id, state = 1, two = q.two, heard = now }); SayRace(now, true); return true;
            }
            if (q.state == 1 && !Before) return true; if (r == null) { if (Before || q.state < 2 || Riders.Count >= RaceRules.MostRiders) return true; r = new RaceRider { id = id }; Riders.Add(r); } /* the last list did not reach me */
            if (q.state == 4 && Before) { r.state = 4; r.heard = now; return true; } if (Before) { r.heard = now; r.two = q.two; return true; }
            bool news = q.n > r.n || q.state > r.state || r.lost; r.heard = now; r.lost = false; r.two = q.two; if (q.n >= r.n) r.n = q.n; for (int i = 0; i < q.t.Length; i++) { int k = q.n - q.t.Length + 1 + i; if (!r.t.ContainsKey(k)) r.t[k] = q.t[i]; }
            var T = track(Track); if (r.state < 3 && q.state == 3) { int time = q.t.Length > 0 ? q.t[q.t.Length - 1] : 0; if (T != null && q.n == T.Steps && RaceRules.Possible(T, time, q.two)) { r.state = 3; r.Time = time; } else r.state = 4; /* no horse can do that */ } else if (r.state < 3 && q.state == 4) r.state = 4; if (news) News?.Invoke(r); return true;
        }
        void Called(int id, RaceWord w, double now)
        {
            double go = now + w.left / 1000.0 - lag(); if (Busy && id == Caller && w.nr == Nr && Caller != Me)
            {
                if (!Before) return; heard = now; if (w.phase == 3) { if (Closed && listed) { var c = Of(id); if (c != null) c.state = 4; return; } /* he has let it be at the last moment: the others ride */ Clear(); Offers.Remove(id); Off?.Invoke(RaceOff.Called); return; }
                bool me = Array.IndexOf(w.riders, Me) >= 0; if (Is == RaceIs.Asks) { if (go < Go) Go = go; if (w.phase == 2 && !me) { Clear(); Off?.Invoke(RaceOff.Full); return; } } if (me) listed = true; if (w.phase == 2) Closed = true; if (me || w.phase == 1) List(w.riders, now); return;
            }
            RaceOffer o; if (w.phase != 1) { if (Offers.TryGetValue(id, out o) && w.nr >= o.nr) Offers.Remove(id); return; } if (!sees(id).here || sees(id).far > Near * 1.5f) return; if (!Offers.TryGetValue(id, out o)) { if (Offers.Count > 7) return; Offers[id] = o = new RaceOffer { caller = id, go = 1e18 }; }
            if (w.nr < o.nr) return; if (w.nr > o.nr) { o.nr = w.nr; o.go = 1e18; } o.track = w.track; o.phase = 1; o.riders = w.riders; o.heard = now; if (go < o.go) o.go = go;
            // two have called a race on the same track in the same moment: the one with the smaller number stays, the other one rides with him
            if (Is == RaceIs.Calls && !Closed && Track == w.track && id < Me) { bool two = Two; string m = Word(3, now); foreach (int a in Audience()) tell(a, m, true); Clear(); Join(id, two, now); }
        }
        // the riders in the order of the line, as the caller says
        void List(int[] ids, double now) { var was = new List<RaceRider>(Riders); Riders.Clear(); foreach (int i in ids) { var r = was.Find(q => q.id == i); Riders.Add(r ?? new RaceRider { id = i, state = 1, heard = now, two = i == Me && Two }); } }

        // ---- who is where ----
        static int Cmp(RaceRider a, RaceRider b)
        {
            int A = a.state == 3 ? 0 : a.state == 4 || a.lost ? 2 : 1, B = b.state == 3 ? 0 : b.state == 4 || b.lost ? 2 : 1; if (A != B) return A - B; if (A == 0) return a.Time != b.Time ? a.Time - b.Time : a.id - b.id; if (a.n != b.n) return b.n - a.n; int x, y; a.t.TryGetValue(a.n, out x); b.t.TryGetValue(b.n, out y); return x != y ? x - y : a.id - b.id;
        }
        public void Order(List<RaceRider> o) { o.Clear(); o.AddRange(Riders); o.Sort(byPlace); } static readonly Comparison<RaceRider> byPlace = Cmp;
        /// place of a rider, from 1. The same time at the finish is the same place
        public int Place(RaceRider r) { int p = 1; foreach (var q in Riders) if (q != r && Cmp(q, r) < 0 && !(q.state == 3 && r.state == 3 && q.Time == r.Time)) p++; return p; }
        /// how far behind the one before him (positive) or ahead of the one after him (negative), in hundredths, at the last gate both have passed. false: nothing to say
        public bool Gap(RaceRider r, out int gap)
        {
            gap = 0; RaceRider best = null; int p = Place(r); foreach (var q in Riders) { if (q == r || q.state == 4 || q.lost) continue; if (p > 1 ? Cmp(q, r) < 0 && (best == null || Cmp(q, best) > 0) : Cmp(q, r) > 0 && (best == null || Cmp(q, best) < 0)) best = q; } if (best == null) return false;
            for (int k = Math.Min(r.n, best.n); k > 0; k--) { int a, b; if (r.t.TryGetValue(k, out a) && best.t.TryGetValue(k, out b)) { gap = a - b; return true; } } return false;
        }
    }
}
