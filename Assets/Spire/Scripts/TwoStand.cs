// A pretended player, to try the two on one horse with one PC only (Kit, 31 December). It is a line like the one to the server (ILine), with one player at its end who speaks the
// game's own words: so everything goes the way it goes with a real friend, over NetRoom, SteedSeen and TwoUp. Without Unity. Begun from the developer menu (TwoUp.cs).
// leads false: he stands beside you and climbs up behind you when you ask him. leads true: he sits on a horse, asks you, and once you sit rides a circle.
using System;
using System.Collections.Concurrent;
using System.Globalization;

namespace SpireTest
{
    public class TwoStand : ILine
    {
        public const int Him = 2, You = 1; public const float Radius = 15, Pace = 8; const double Beat = 50;
        public ConcurrentQueue<string> In { get; } = new ConcurrentQueue<string>(); public bool Dead { get; private set; } public string Why { get { return ""; } }
        readonly bool leads; readonly Func<float, float, float> ground; readonly Action<int, float[]> pose; // 0 standing, 1 in front, 2 behind
        public readonly TwoTalk Talk; readonly NetSnap me = new NetSnap(); bool placed; double at, horseAt, askAt, yesAt = -1, was = -1; float x, z, a, v, cx, cz, turn, up; NetSnap last;
        public TwoStand(bool leads, Func<float, float, float> ground, Action<int, float[]> pose, int start)
        {
            this.leads = leads; this.ground = ground; this.pose = pose; Talk = new TwoTalk((id, m, news) => In.Enqueue("D|" + Him + "|" + m), (m, news) => { }, Sees, start) { Me = Him }; me.hp = 100;
        }
        TwoSees Sees(int id) { if (id != You || last == null) return new TwoSees(); float dx = last.x - x, dz = last.z - z; return new TwoSees { here = last.place == 0 && (last.flags & (1024 | InsideRule.Indoors | BoatWord.Aboard)) == 0, rides = (last.flags & SteedWord.Rides) != 0, live = true, far = (float)Math.Sqrt(dx * dx + dz * dz) }; }
        bool Foot { get { return !leads; } }
        public void Send(string s)
        {
            if (Dead || s == null) return; var q = s.Split('|'); double now = NetRoom.Now / 1000; if (q[0] == "H" && q.Length > 7) { In.Enqueue("W|" + You + "|stand|20|2|" + q[4]); In.Enqueue("J|" + Him + "|Stand-in|" + q[5] + "|" + q[6] + "|" + q[7] + "|0"); }
            else if (q[0] == "P" && q.Length > 1) In.Enqueue("p|" + q[1]); else if (q[0] == "D" && q.Length > 3 && q[2] == TwoWord.Kind) Talk.Hear(You, s.Substring(s.IndexOf('|', 2) + 1), now, leads && placed, Foot);
        }
        public void Show(string s) { if (Dead || !s.StartsWith("S|", StringComparison.Ordinal)) return; try { last = NetSnap.Read(s.Substring(2).Split(','), 0); } catch (FormatException) { } }
        /// once a picture
        public void Tick()
        {
            if (Dead || last == null) return; double ms = NetRoom.Now, now = ms / 1000; float dt = was < 0 ? 0 : (float)Math.Min(.1, now - was); was = now;
            if (!placed) { placed = true; float s = (float)Math.Sin(last.yaw), c = (float)Math.Cos(last.yaw); x = last.x + s * (leads ? 3.4f : 2.6f) + c * 1.2f; z = last.z + c * (leads ? 3.4f : 2.6f) - s * 1.2f; a = leads ? last.yaw + 1.5708f : last.yaw + 3.1416f; askAt = now + 2; }
            Talk.Tick(now, leads, Foot, true); var see = Sees(You);
            if (Talk.Asker == You) { if (yesAt < 0) yesAt = now + 1; else if (now > yesAt) { Talk.Yes(now, Foot); yesAt = -1; } } else yesAt = -1;
            bool sits = Talk.Sits; float want = 0; up = Talk.Carries && see.rides ? up + dt : 0;
            if (leads)
            {
                if (Talk.Is == TwoIs.None && now > askAt && !see.rides && see.here && see.far < TwoTalk.AskFar && v < .5f) { askAt = now + 6; Talk.Ask(You, now, true); }
                if (Talk.Carries && Talk.Seated && up > 1.3f) { if (turn == 0) { turn = 1; cx = x + Radius * (float)Math.Cos(a); cz = z - Radius * (float)Math.Sin(a); } want = Pace; } else { turn = 0; if (Talk.Carries || v > .1f) askAt = now + 6; }
                v += Math.Max(-9 * dt, Math.Min(4 * dt, want - v)); if (turn != 0) { a += v / Radius * dt; x = cx - Radius * (float)Math.Cos(a); z = cz + Radius * (float)Math.Sin(a); } else if (v > 0) { x += (float)Math.Sin(a) * v * dt; z += (float)Math.Cos(a) * v * dt; }
            }
            else if (sits) { x = last.x; z = last.z; a = last.yaw; v = 0; }
            else { float dx = last.x - x, dz = last.z - z, d = (float)Math.Sqrt(dx * dx + dz * dz); v = d > (v > 0 ? 2.6f : 5) ? 5.2f : 0; if (d > 60) { x = last.x + 2; z = last.z; } else if (v > 0) { a = (float)Math.Atan2(dx, dz); x += dx / d * v * dt; z += dz / d * v * dt; } }
            if (ms < at) return; at = ms + Beat; float y = ground(x, z); me.t = (long)ms & int.MaxValue; me.x = x; me.z = z; me.y = sits ? last.y : y; me.yaw = a; me.speed = leads || sits ? 0 : v; me.flags = leads || sits ? SteedWord.Rides : 0; pose(leads ? 1 : sits ? 2 : 0, me.pose); In.Enqueue("A|" + Him + "," + me.Write());
            if (leads && ms > horseAt) { horseAt = ms + 1000; In.Enqueue("D|" + Him + "|" + new SteedWord { state = 1, coat = 2, cloth = 3, x = I(x), z = I(z), y = I(y), turn = (int)(NetSnap.Wrap(a) * 100) }.Write()); }
        }
        static int I(float v) { return (int)Math.Round(v * 100); }
        public void Dispose() { Dead = true; }
    }
}
