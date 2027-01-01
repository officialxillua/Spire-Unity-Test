// Mount races (Kit, 31 December; Owen: "Players set up a track through the woods or over the roofs and race on their mounts. The best times stay on a board.")
// Here are the tracks, the clock, the board and the pay, without Unity, so that they can be tried alone. The words between the games are in RaceTalk.cs,
// Race.cs lays all of it on the game, RaceSeen.cs draws the posts and the board, MenusRace.cs the window, RaceStand.cs pretends to be another rider.
// A track is its gates: start, 3 to 20 gates, finish; or round and round, then the start is the finish too. Its number (Id) is worked out from what it is,
// so the same track has the same number in every game, and nobody can give out another track under it.
// A time is told in hundredths of a second since "Go", by the one who rode it. What others tell is held against what a horse can do (Least).
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace SpireTest
{
    public static class RaceRules
    {
        // ==== THE NUMBERS, all in one place ====
        /// gates between start and finish; a round track has no finish of its own
        public const int LeastBetween = 3, MostBetween = 20, MostLaps = 5;
        /// metres: from one gate to the next, and the whole ride with all its laps
        public const float LeastStep = 10, MostStep = 160, LeastLong = 200, MostLong = 8000;
        /// half the way between the two posts: the widest that has room is taken
        public static readonly float[] Halves = { 3.5f, 3, 2.5f, 2 };
        /// a horse at its fastest (Steed.Gallop), and with two on it (TwoRules.Slower). Slack: what is forgiven for rounding
        public const float Gallop = 14.1f, WithTwo = .9f, Slack = 1.01f; /* from standing to that speed costs at least so many seconds */ public const float GetGoing = .9f;
        /// off the track: so far from the straight line between two gates (or so much of its length, if that is more), for so many seconds
        public const float AwayLeast = 45, AwayPart = .6f, AwayFor = 5; /* a step so long is no ride */ public const float Leap = 14;
        /// nobody rides longer than this (seconds)
        public const double MostRide = 1200;
        /// the line before the start: how far behind it, how far apart, and how many
        public const float Behind = 3, Apart = 1.6f; public const int MostRiders = 8;
        /// one's own tracks, those of others that are kept, rows of the board
        public const int MostMine = 6, MostOthers = 34, Rows = 10;
        /// marks: for a ride to the finish, for beating one's own best time, and how often a day each is paid
        public const int PayFinish = 6, PayBest = 12, FinishesADay = 5, BestsADay = 3;
        // ==== end of the numbers ====

        public static int In(int v, int lo, int hi) { return v < lo ? lo : v > hi ? hi : v; }
        /// "1:02.33", or "42.07"
        public static string Say(int hs) { int m = hs / 6000, s = hs / 100 % 60, h = hs % 100; var c = CultureInfo.InvariantCulture; return m > 0 ? m + ":" + s.ToString("00", c) + "." + h.ToString("00", c) : s + "." + h.ToString("00", c); }
        public static int Hs(double seconds) { return (int)Math.Floor(seconds * 100 + 1e-6); }
        /// where the n-th of so many riders stands before the start: metres to the right of the middle. All stand equally far from the line
        public static float Side(int n, int of, float half) { if (of < 2) return 0; float w = Math.Min(Apart, 2 * (half - .5f) / (of - 1)); return (n - (of - 1) / 2f) * w; }
        /// could this time have been ridden on this track?
        public static bool Possible(RaceTrack t, int hs, bool two) { return t != null && hs >= t.Least(two) && hs <= MostRide * 100; }
    }

    /// one gate: x, z in tenths of a metre, which way one rides through it (hundredths of a radian), half its width in tenths of a metre
    public struct RaceGate
    {
        public int x, z, a, w; public float X { get { return x / 10f; } } public float Z { get { return z / 10f; } } public float A { get { return a / 100f; } } public float Half { get { return w / 10f; } }
        public static RaceGate At(float x, float z, float yaw, float half) { double a = Math.IEEERemainder(yaw, Math.PI * 2); return new RaceGate { x = (int)Math.Round(x * 10), z = (int)Math.Round(z * 10), a = (int)Math.Round(a * 100), w = (int)Math.Round(half * 10) }; }
        /// one of the two posts; side -1 left, 1 right
        public void Post(int side, out float px, out float pz) { double c = Math.Cos(A), s = Math.Sin(A); px = X + (float)c * Half * side; pz = Z - (float)s * Half * side; }
        /// does the step from one place to the next lead through between the posts, the right way? k: how far along the step (0 to 1)
        public bool Crossed(float x0, float z0, float x1, float z1, out double k)
        {
            k = 0; double s = Math.Sin(A), c = Math.Cos(A), d0 = (x0 - X) * s + (z0 - Z) * c, d1 = (x1 - X) * s + (z1 - Z) * c; if (!(d0 < 0 && d1 >= 0)) return false; k = d0 / (d0 - d1);
            double u = (x0 + (x1 - x0) * k - X) * c - (z0 + (z1 - z0) * k - Z) * s; return Math.Abs(u) <= Half + .3;
        }
    }

    public class RaceTrack
    {
        public string Id = "", Name = "", By = ""; public int Laps = 1; public bool Round; public RaceGate[] G = new RaceGate[0];
        public bool Mine, Ours, Test; /// laid by this player; one of the game's own; only for trying things out: never kept, never told
        /// gates to be passed after the start, to the finish
        public int Steps { get { return Round ? G.Length * Laps : G.Length - 1; } } /// which gate the k-th of them is (k from 1)
        public int Gate(int k) { return Round ? k % G.Length : Math.Min(k, G.Length - 1); }
        static double Sq(double x, double z) { return x * x + z * z; }
        float Far(int a, int b) { return (float)Math.Sqrt(Sq(G[a].X - G[b].X, G[a].Z - G[b].Z)); }
        float length = -1, least = -1; /// metres, from the middle of one gate to the middle of the next
        public float Length { get { if (length < 0) { length = 0; for (int k = 1; k <= Steps; k++) length += Far(Gate(k - 1), Gate(k)); } return length; } }
        // the shortest way from anywhere between the posts of one gate to anywhere between those of the next
        static double Point(double px, double pz, double ax, double az, double bx, double bz) { double dx = bx - ax, dz = bz - az, t = Math.Max(0, Math.Min(1, ((px - ax) * dx + (pz - az) * dz) / Math.Max(1e-9, dx * dx + dz * dz))); return Math.Sqrt(Sq(px - ax - dx * t, pz - az - dz * t)); }
        static float Shortest(RaceGate a, RaceGate b)
        {
            float ax, az, bx, bz, cx, cz, dx, dz; a.w += 3; b.w += 3; a.Post(-1, out ax, out az); a.Post(1, out bx, out bz); b.Post(-1, out cx, out cz); b.Post(1, out dx, out dz); double d1 = Turn(ax, az, bx, bz, cx, cz), d2 = Turn(ax, az, bx, bz, dx, dz), d3 = Turn(cx, cz, dx, dz, ax, az), d4 = Turn(cx, cz, dx, dz, bx, bz); if (d1 * d2 < 0 && d3 * d4 < 0) return 0;
            return (float)Math.Min(Math.Min(Point(ax, az, cx, cz, dx, dz), Point(bx, bz, cx, cz, dx, dz)), Math.Min(Point(cx, cz, ax, az, bx, bz), Point(dx, dz, ax, az, bx, bz)));
        }
        static double Turn(double ax, double az, double bx, double bz, double px, double pz) { return (bx - ax) * (pz - az) - (bz - az) * (px - ax); }
        /// the shortest time there can be, in hundredths: every bend cut as tight as the posts allow, at a full gallop, begun standing
        public int Least(bool two) { if (least < 0) { least = 0; for (int k = 1; k <= Steps; k++) least += Shortest(G[Gate(k - 1)], G[Gate(k)]); } return (int)((least / (RaceRules.Gallop * (two ? RaceRules.WithTwo : 1) * RaceRules.Slack) + RaceRules.GetGoing) * 100); }

        // ---- as words ----
        string Gates() { var b = new StringBuilder(); foreach (var g in G) { if (b.Length > 0) b.Append(';'); b.Append(g.x).Append(',').Append(g.z).Append(',').Append(g.a).Append(',').Append(g.w); } return b.ToString(); }
        string Body() { return Name + "|" + By + "|" + Laps + "|" + (Round ? 1 : 0) + "|" + Gates(); }
        static string Number(string s) { ulong h = 14695981039346656037UL; foreach (char c in s) { h ^= c; h *= 1099511628211UL; } h ^= h >> 32; h %= 2821109907456UL; var o = new char[8]; for (int i = 7; i >= 0; i--) { int d = (int)(h % 36); o[i] = (char)(d < 10 ? '0' + d : 'a' + d - 10); h /= 36; } return new string(o); }
        public void Seal() { Id = Number(Body()); length = least = -1; }
        public string Write() { return Id + "|" + Body(); }
        public static bool IsId(string s) { if (s == null || s.Length != 8) return false; foreach (char c in s) if (!(c >= '0' && c <= '9' || c >= 'a' && c <= 'z')) return false; return true; }
        /// read with care, whatever came. null: not a track
        public static RaceTrack Read(string m)
        {
            if (m == null || m.Length > 620) return null; var q = m.Split('|'); int laps; if (q.Length != 6 || !IsId(q[0]) || RaceNames.Wrong(q[1]) != null || RaceNames.Clean(q[1]) != q[1] || q[2].Length > 18 || RaceNames.Clean(q[2]) != q[2] || !int.TryParse(q[3], NumberStyles.None, CultureInfo.InvariantCulture, out laps) || q[4] != "0" && q[4] != "1") return null;
            var g = q[5].Split(';'); if (g.Length > RaceRules.MostBetween + 2) return null; var t = new RaceTrack { Name = q[1], By = q[2], Laps = laps, Round = q[4] == "1", G = new RaceGate[g.Length] };
            for (int i = 0; i < g.Length; i++) { var v = g[i].Split(','); int x, z, a, w; if (v.Length != 4 || !N(v[0], 20000, out x) || !N(v[1], 20000, out z) || !N(v[2], 315, out a) || !N(v[3], 35, out w)) return null; t.G[i] = new RaceGate { x = x, z = z, a = a, w = w }; }
            if (t.Wrong() != null) return null; t.Seal(); return t.Id == q[0] ? t : null;
        }
        static bool N(string s, int most, out int v) { return int.TryParse(s, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out v) && v >= -most && v <= most; }
        /// null: it is a track. Otherwise what is wrong with it, for the one who lays it
        public string Wrong()
        {
            int between = Round ? G.Length - 1 : G.Length - 2; if (between < RaceRules.LeastBetween) return "A track has at least " + RaceRules.LeastBetween + " gates between start and finish"; if (between > RaceRules.MostBetween) return "A track has at most " + RaceRules.MostBetween + " gates between start and finish";
            if (Laps < 1 || Laps > RaceRules.MostLaps || !Round && Laps != 1) return "One to " + RaceRules.MostLaps + " laps, and only round and round"; foreach (var g in G) if (g.w < 20 || g.w > 35) return "A gate is too narrow or too wide";
            for (int i = 0; i + 1 < G.Length + (Round ? 1 : 0); i++) { float d = Far(i, (i + 1) % G.Length); if (d < RaceRules.LeastStep - .2f) return "Two gates stand too close together"; if (d > RaceRules.MostStep + .2f) return "Two gates stand too far apart"; }
            length = least = -1; if (Length < RaceRules.LeastLong) return "The ride is too short: at least " + RaceRules.LeastLong + " m"; if (Length > RaceRules.MostLong) return "The ride is too long: at most " + RaceRules.MostLong / 1000 + " km"; return null;
        }
    }

    /// names for tracks: out of our own words with a number, or typed. What is typed goes through the same sieve as the names of friends (FriendsCore.cs): letters, digits, space ' . - _ and 18 of them
    public static class RaceNames
    {
        static readonly string[] First = { "Amber", "Barley", "Bracken", "Bramble", "Clover", "Fern", "Fox", "Hare", "Hawk", "Hazel", "Heron", "Lantern", "Lark", "Meadow", "Misty", "Moss", "Oak", "Otter", "Owl", "Raven", "Thistle", "Willow", "Wolf", "Wren" }, Last = { "Chase", "Dash", "Loop", "Mile", "Ride", "Ring", "Run", "Trail" };
        /// a name out of our words. any: any number at all
        public static string Of(int any) { uint h = (uint)any * 2654435761u; h ^= h >> 15; return First[h % (uint)First.Length] + " " + Last[h / 97 % (uint)Last.Length] + " " + (h / 7919 % 99 + 1); }
        public static string Clean(string s) { return FriendBook.Name(s); }
        /// null: a good name
        public static string Wrong(string s) { s = Clean(s); if (s.Length < 3) return "A name has 3 to 18 letters"; int n = 0; foreach (char c in s) if (char.IsLetter(c)) n++; return n < 2 ? "A name needs a few letters" : null; }
    }

    public enum RaceEnd { None, Finished, Away, Late, Leapt }

    /// one ride against the clock, in the game of the one who rides. Nothing that comes over a line has a say in it. Times in seconds of any clock that runs on
    public class RaceClock
    {
        public readonly RaceTrack T; public readonly double Go; public int Passed { get; private set; } /// how many gates since the start
        public readonly List<int> Splits = new List<int>(); /// hundredths since Go at each of them
        public RaceEnd End { get; private set; } public int Time { get { return End == RaceEnd.Finished ? Splits[Splits.Count - 1] : 0; } } double awayAt = -1; public bool Strays { get { return awayAt >= 0 && End == RaceEnd.None; } }
        public RaceClock(RaceTrack t, double go) { T = t; Go = go; }
        public int Next { get { return T.Gate(Passed + 1); } } /// the one after it, -1: there is none
        public int After { get { return Passed + 2 <= T.Steps ? T.Gate(Passed + 2) : -1; } } public int Lap { get { return T.Round ? Math.Min(T.Laps, Passed / T.G.Length + 1) : 1; } }
        /// from one picture to the next: where he was, where he is. Says how many gates he passed
        public int Step(double t0, float x0, float z0, double t1, float x1, float z1)
        {
            if (End != RaceEnd.None || t1 <= Go || t1 <= t0) return 0; if ((x1 - x0) * (x1 - x0) + (z1 - z0) * (z1 - z0) > RaceRules.Leap * RaceRules.Leap) { End = RaceEnd.Leapt; return 0; } int n = 0; double k, from = 0;
            while (Passed < T.Steps && T.G[Next].Crossed(x0, z0, x1, z1, out k) && k >= from) { double at = t0 + (t1 - t0) * k; if (at <= Go) break; Passed++; n++; from = k; Splits.Add(RaceRules.Hs(at - Go)); if (Passed == T.Steps) { End = RaceEnd.Finished; return n; } }
            var a = T.G[T.Gate(Passed)]; var b = T.G[Next]; double dx = b.X - a.X, dz = b.Z - a.Z, L = Math.Sqrt(dx * dx + dz * dz), q = Math.Max(0, Math.Min(1, ((x1 - a.X) * dx + (z1 - a.Z) * dz) / Math.Max(1e-6, L * L))), ox = x1 - a.X - dx * q, oz = z1 - a.Z - dz * q;
            if (Math.Sqrt(ox * ox + oz * oz) > Math.Max(RaceRules.AwayLeast, RaceRules.AwayPart * L)) { if (awayAt < 0) awayAt = t1; else if (t1 - awayAt > RaceRules.AwayFor) End = RaceEnd.Away; } else awayAt = -1;
            if (t1 - Go > RaceRules.MostRide) End = RaceEnd.Late; return n;
        }
    }

    public class RaceTime { public string Who = ""; public int Hs, Mount, Day; public bool Two, Mine; }

    /// the tracks this game knows and the best times on them
    public class RaceStore
    {
        public readonly List<RaceTrack> Tracks = new List<RaceTrack>(); readonly Dictionary<string, RaceTrack> byId = new Dictionary<string, RaceTrack>(); readonly Dictionary<string, List<RaceTime>> times = new Dictionary<string, List<RaceTime>>(); /// goes up with everything that changes
        public int Change { get; private set; }
        public RaceTrack Of(string id) { RaceTrack t; return id != null && byId.TryGetValue(id, out t) ? t : null; }
        public int Count(bool mine) { int n = 0; foreach (var t in Tracks) if (!t.Ours && !t.Test && t.Mine == mine) n++; return n; }
        /// false: no room, or it is here already
        public bool Add(RaceTrack t)
        {
            if (t == null || t.Id == "" || byId.ContainsKey(t.Id)) return false; if (!t.Ours && !t.Test && Count(t.Mine) >= (t.Mine ? RaceRules.MostMine : RaceRules.MostOthers)) { if (t.Mine) return false; RaceTrack old = null; foreach (var q in Tracks) if (!q.Ours && !q.Mine && !q.Test && Own(q.Id, false) == null && Own(q.Id, true) == null) { old = q; break; } if (old == null) return false; Remove(old.Id); } /* the oldest of somebody else on which this player has no time */
            byId[t.Id] = t; Tracks.Add(t); Change++; return true;
        }
        public void Remove(string id) { RaceTrack t; if (!byId.TryGetValue(id, out t) || t.Ours) return; byId.Remove(id); Tracks.Remove(t); times.Remove(id); Change++; }
        static readonly List<RaceTime> none = new List<RaceTime>();
        List<RaceTime> All(string id) { List<RaceTime> l; return id != null && times.TryGetValue(id, out l) ? l : none; }
        /// the board of one track: the best first. Alone and two on a horse are lists of their own
        public void Top(string id, bool two, List<RaceTime> to) { to.Clear(); foreach (var t in All(id)) if (t.Two == two && to.Count < RaceRules.Rows) to.Add(t); }
        public RaceTime Best(string id, bool two) { foreach (var t in All(id)) if (t.Two == two) return t; return null; }
        /// the best time of the heroes of this PC, or of one of them
        public RaceTime Own(string id, bool two, string who = null) { foreach (var t in All(id)) if (t.Two == two && t.Mine && (who == null || t.Who == who)) return t; return null; }
        /// true: the board has changed. One row for each name; the better time stays. What others tell never touches a time that was ridden on this PC
        public bool Put(string id, RaceTime n)
        {
            var T = Of(id); if (T == null || n == null || n.Who == "" || n.Who.Length > 24 || !RaceRules.Possible(T, n.Hs, n.Two)) return false; List<RaceTime> l; if (!times.TryGetValue(id, out l)) times[id] = l = new List<RaceTime>();
            int i = l.FindIndex(t => t.Two == n.Two && t.Who == n.Who); if (i >= 0) { if (l[i].Mine && !n.Mine || l[i].Hs <= n.Hs && (l[i].Mine || !n.Mine)) return false; l.RemoveAt(i); }
            i = l.FindIndex(t => t.Hs > n.Hs || t.Hs == n.Hs && string.CompareOrdinal(t.Who, n.Who) > 0); l.Insert(i < 0 ? l.Count : i, n); int k = 0; bool kept = true; for (int j = 0; j < l.Count; j++) if (l[j].Two == n.Two && ++k > RaceRules.Rows && !l[j].Mine) { if (l[j] == n) kept = false; l.RemoveAt(j--); } if (kept) Change++; return kept;
        }

        // ---- on the disk: lines of text ----
        public string Write()
        {
            var b = new StringBuilder("spire races 1\n"); foreach (var t in Tracks) if (!t.Test && !t.Ours) b.Append("t|").Append(t.Mine ? 1 : 0).Append('|').Append(t.Write()).Append('\n');
            foreach (var t in Tracks) if (!t.Test) foreach (var q in All(t.Id)) b.Append("b|").Append(t.Id).Append('|').Append(q.Hs).Append('|').Append(q.Two ? 1 : 0).Append('|').Append(q.Mine ? 1 : 0).Append('|').Append(q.Mount).Append('|').Append(q.Day).Append('|').Append(q.Who).Append('\n'); return b.ToString();
        }
        /// what cannot be read is left out, line by line
        public void Read(string s)
        {
            foreach (var line in (s ?? "").Split('\n'))
            {
                var m = line.TrimEnd('\r'); if (m.StartsWith("t|", StringComparison.Ordinal) && m.Length > 5) { var t = RaceTrack.Read(m.Substring(4)); if (t != null) { t.Mine = m[2] == '1'; Add(t); } continue; } if (!m.StartsWith("b|", StringComparison.Ordinal)) continue;
                var q = m.Split(new[] { '|' }, 8); int hs, mount, day; if (q.Length == 8 && int.TryParse(q[2], out hs) && int.TryParse(q[5], out mount) && int.TryParse(q[6], out day)) Put(q[1], new RaceTime { Hs = hs, Two = q[3] == "1", Mine = q[4] == "1", Mount = RaceRules.In(mount, 0, 999), Day = day, Who = q[7] });
            }
        }
    }

    /// what a ride pays. A day is a day of the PC; the counts are kept with the account
    public struct RacePay
    {
        public int Day, Finishes, Bests;
        /// marks for this ride; counts it. best: he beat his own time (the first ride of a track beats nothing)
        public int For(int today, bool best) { if (today != Day) { Day = today; Finishes = Bests = 0; } int m = 0; if (Finishes < RaceRules.FinishesADay) { Finishes++; m += RaceRules.PayFinish; } if (best && Bests < RaceRules.BestsADay) { Bests++; m += RaceRules.PayBest; } return m; }
        public string Write() { return Day + "," + Finishes + "," + Bests; }
        public static RacePay Read(string s) { var p = new RacePay(); var q = (s ?? "").Split(','); int a, b, c; if (q.Length == 3 && int.TryParse(q[0], out a) && int.TryParse(q[1], out b) && int.TryParse(q[2], out c)) { p.Day = a; p.Finishes = Math.Max(0, b); p.Bests = Math.Max(0, c); } return p; }
    }
}
