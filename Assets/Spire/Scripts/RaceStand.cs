// A pretended rider, to try a race with one PC only (Kit, 31 December): a line like the one to the server (ILine, as TwoStand.cs), at its end somebody who speaks the game's own words. He sits on a horse near the hero,
// joins every race the hero calls, waits on the line, rides from gate to gate (straight on, also through trees) and tells his times. Without Unity. Begun from the developer menu (Race.Try).
using System;
using System.Collections.Concurrent;

namespace SpireTest
{
    public class RaceStand : ILine
    {
        public const int Him = 2, You = 1; public const float Pace = 11.2f; const double Beat = 50;
        public ConcurrentQueue<string> In { get; } = new ConcurrentQueue<string>(); public bool Dead { get; private set; } public string Why { get { return ""; } }
        readonly Func<float, float, float> ground; readonly Action<int, float[]> pose; readonly Func<string, RaceTrack> track; public readonly RaceTalk Talk; readonly NetSnap me = new NetSnap(); NetSnap last; bool placed; double at, horseAt, was = -1, joinAt = -1; float x, z, a, v; RaceClock clock; int clockNr = -1;
        public RaceStand(Func<float, float, float> ground, Action<int, float[]> pose, Func<string, RaceTrack> track, int start)
        {
            this.ground = ground; this.pose = pose; this.track = track; Talk = new RaceTalk((id, m, news) => { if (id == You) In.Enqueue("D|" + Him + "|" + m); }, () => new[] { You }, id => id != You || last == null ? new RaceSees() : new RaceSees { here = last.place == 0, rides = true, far = (float)Math.Sqrt((last.x - x) * (last.x - x) + (last.z - z) * (last.z - z)) }, () => 0, track, start) { Me = Him }; Talk.Ready += Ready; me.hp = 100;
        }
        public void Send(string s)
        {
            if (Dead || s == null) return; var q = s.Split('|'); double now = NetRoom.Now / 1000; if (q[0] == "H" && q.Length > 7) { In.Enqueue("W|" + You + "|stand|20|2|" + q[4]); In.Enqueue("J|" + Him + "|Stand-in|" + q[5] + "|" + q[6] + "|" + q[7] + "|0"); }
            else if (q[0] == "P" && q.Length > 1) In.Enqueue("p|" + q[1]); else if (q[0] == "D" && q.Length > 3 && q[2].Length > 1 && q[2][0] == 'r') Talk.Hear(You, s.Substring(s.IndexOf('|', 2) + 1), now);
        }
        public void Show(string s) { if (Dead || !s.StartsWith("S|", StringComparison.Ordinal)) return; try { last = NetSnap.Read(s.Substring(2).Split(','), 0); } catch (FormatException) { } }
        void Ready() { var t = track(Talk.Track); if (t == null) { Talk.Leave(NetRoom.Now / 1000); return; } var g = t.G[0]; float u = RaceRules.Side(Talk.Slot, Talk.Riders.Count, g.Half), c = (float)Math.Cos(g.A), s = (float)Math.Sin(g.A); x = g.X + c * u - s * RaceRules.Behind; z = g.Z - s * u - c * RaceRules.Behind; a = g.A; v = 0; clock = new RaceClock(t, Talk.Go); clockNr = Talk.Nr; }
        /// once a picture
        public void Tick()
        {
            if (Dead || last == null) return; double ms = NetRoom.Now, now = ms / 1000; float dt = was < 0 ? 0 : (float)Math.Min(.1, now - was); double before = was < 0 ? now : was; was = now; if (!placed) { placed = true; x = last.x + (float)Math.Cos(last.yaw) * 4; z = last.z - (float)Math.Sin(last.yaw) * 4; a = last.yaw; }
            Talk.Tick(now); if (!Talk.Busy && Talk.Offers.ContainsKey(You)) { if (joinAt < 0) joinAt = now + 1.5; else if (now > joinAt) { joinAt = -1; Talk.Join(You, false, now); } } else joinAt = -1;
            float want = 0, tx = last.x, tz = last.z; if (Talk.Is == RaceIs.Rides && clock != null && clockNr == Talk.Nr)
            {
                var g = clock.T.G[clock.Next]; tx = g.X + (float)Math.Sin(g.A) * 3; tz = g.Z + (float)Math.Cos(g.A) * 3; want = Pace; float d0 = Dist(g.X, g.Z); if (d0 > 9) { tx = g.X - (float)Math.Sin(g.A) * 4; tz = g.Z - (float)Math.Cos(g.A) * 4; }
            }
            else if (!Talk.Before || Talk.Is == RaceIs.Asks) { float d = Dist(tx, tz); if (d > 60) { x = tx + 4; z = tz; } else want = d > (v > 0 ? 5 : 9) ? 9 : 0; }
            v += Math.Max(-9 * dt, Math.Min(5 * dt, want - v)); if (v > .01f) { float to = NetSnap.Wrap((float)Math.Atan2(tx - x, tz - z) - a); a += Math.Max(-2.4f * dt, Math.Min(2.4f * dt, to)); float ox = x, oz = z, slow = Math.Abs(to) > .8f ? .5f : 1; x += (float)Math.Sin(a) * v * slow * dt; z += (float)Math.Cos(a) * v * slow * dt; if (Talk.Is == RaceIs.Rides && clock != null) { int had = clock.Passed, n = clock.Step(before, ox, oz, now, x, z); for (int i = 1; i <= n; i++) Talk.Passed(had + i, clock.Splits[had + i - 1], had + i == clock.T.Steps, now); if (clock.End != RaceEnd.None && clock.End != RaceEnd.Finished) Talk.Leave(now); } }
            if (ms < at) return; at = ms + Beat; float y = ground(x, z); me.t = (long)ms & int.MaxValue; me.x = x; me.z = z; me.y = y; me.yaw = a; me.speed = 0; me.flags = SteedWord.Rides; pose(1, me.pose); In.Enqueue("A|" + Him + "," + me.Write());
            if (ms > horseAt) { horseAt = ms + 1000; In.Enqueue("D|" + Him + "|" + new SteedWord { state = 1, coat = 4, cloth = 2, x = I(x), z = I(z), y = I(y), turn = I(NetSnap.Wrap(a)) }.Write()); }
        }
        float Dist(float tx, float tz) { return (float)Math.Sqrt((tx - x) * (tx - x) + (tz - z) * (tz - z)); } static int I(float f) { return (int)Math.Round(f * 100); }
        public void Dispose() { Dead = true; }
    }
}
