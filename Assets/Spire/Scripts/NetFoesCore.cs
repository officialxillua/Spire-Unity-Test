// Shared enemies, the part that knows nothing of Unity (Felix, 30 December): the words to and from the server (design: ready/felix/1/design.md),
// the table of the dens this game has awake, who leads each, the one life, and where a den led by somebody else is to be shown just now
// (between two states that are both known, as NetPeer.At does it for people). NetFoes.cs lays it onto the game; the test runs it against the real server.
// Meant for one thread, the game's own.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace SpireTest
{
    public enum FoeRole { Alone, Lead, Follow }
    /// how an enemy stands: place in cm, turn in hundredths, st the state (FoeNet.States), blow and nr which blow and the how-manieth, t its time in ms,
    /// flags 1 after somebody, 2 fleeing, 4 going home, 8 enraged; speed cm/s, height cm
    public struct FoeState { public int x, z, yaw, st, blow, nr, t, flags, speed, h; public long tm; }
    public class FoeShown { public float x, z, yaw, speed, h, t; public int st, blow, nr, flags; public bool leap; }
    public class FoeEvent { public const int Ready = 0, Role = 1, Hit = 2, Kill = 3, Effect = 4, No = 5, Dead = 6; public int kind, den, by, dmg, hp, a, b, c, d; public long ms; public bool pay; }

    public class FoeDen
    {
        public int id, hp, max, leader; public FoeRole role; public bool asked, answered; public object tag;
        internal readonly Dictionary<int, int> pend = new Dictionary<int, int>(); internal double pendAt, sentAt = -1e9, wantAt = -1e9; internal FoeState sent; internal bool any;
        /// the life to show: the server's, less what this game has dealt and not heard back yet
        public int Life { get { int v = hp; foreach (var e in pend.Values) v -= e; return v < 1 ? 1 : v; } }
        // ---- led by somebody else: his states, and the moment now shown ----
        readonly List<FoeState> q = new List<FoeState>(); readonly List<double> came = new List<double>(); double off, late, every = 110, delay = 140, shown; public int Count { get { return q.Count; } } public double Delay { get { return delay; } }
        internal void Clear() { q.Clear(); came.Clear(); }
        internal void Put(FoeState s, double now)
        {
            if (q.Count > 0) { var e = q[q.Count - 1]; if (s.tm == e.tm) return; long dx = s.x - e.x, dz = s.z - e.z; if (s.tm < e.tm || s.tm - e.tm > 3000 || dx * dx + dz * dz > 1500L * 1500) Clear(); /* another leader's clock, or a leap */ }
            double l = now - s.tm; if (q.Count == 0) { off = l; late = 0; } else { double dt = s.tm - q[q.Count - 1].tm; if (dt < 450) every += (dt - every) * (dt > every ? .5 : .15); off = Math.Min(off + dt * .004, l); double w = l - off; late += (w - late) * (w > late ? .6 : .03); }
            q.Add(s); came.Add(now); if (q.Count > 10) { q.RemoveAt(0); came.RemoveAt(0); }
        }
        static float Wrap(float a) { a %= 6.2831853f; return a > 3.1415927f ? a - 6.2831853f : a < -3.1415927f ? a + 6.2831853f : a; }
        internal bool At(double now, FoeShown o)
        {
            if (q.Count == 0) return false; double want = Math.Max(70, Math.Min(480, every * 1.2 + late + 25)), el = shown > 0 ? Math.Min(100, now - shown) : 0; shown = now; delay += Math.Max(-el * .12, Math.Min(el * .12, want - delay)); double t = now - off - delay;
            FoeState a = q[0], b = q[0]; float k = 0; if (t > q[0].tm) { a = b = q[q.Count - 1]; for (int i = q.Count - 1; i > 0; i--) if (t >= q[i - 1].tm && t <= q[i].tm) { a = q[i - 1]; b = q[i]; k = (float)((t - a.tm) / Math.Max(1, b.tm - a.tm)); break; } }
            o.x = (a.x + (b.x - a.x) * k) / 100f; o.z = (a.z + (b.z - a.z) * k) / 100f; o.yaw = a.yaw / 100f + Wrap((b.yaw - a.yaw) / 100f) * k; o.speed = (a.speed + (b.speed - a.speed) * k) / 100f; o.h = (a.h + (b.h - a.h) * k) / 100f; o.leap = false;
            if (a.tm == b.tm && t > b.tm && q.Count > 1) { var y = q[q.Count - 2]; float e = (float)(Math.Min(160, t - b.tm) / Math.Max(20, b.tm - y.tm)); if (b.speed > 20) { o.x += (b.x - y.x) / 100f * e; o.z += (b.z - y.z) / 100f * e; } } // nothing new came: for a moment it goes on as it went
            o.st = a.st; o.blow = a.blow; o.nr = a.nr; o.flags = a.flags; o.t = (float)((a.t + Math.Max(0, Math.Min(2000, t - a.tm))) / 1000); return true;
        }
    }

    public class FoeNet
    {
        /// the states, as numbers on the line. 0 to 2 are a blow: drawing back, striking, standing easy again
        public static readonly string[] States = { "move", "wind", "swing", "rec", "hurt", "stun", "air", "down", "roar", "spawn", "die" };
        public static int StateOf(string s) { int i = Array.IndexOf(States, s); return i < 0 ? 0 : i; }
        readonly Action<string> send; public bool On { get; private set; } public bool Asked { get; private set; } public int Me; public readonly Dictionary<int, FoeDen> Dens = new Dictionary<int, FoeDen>(); public readonly Queue<FoeEvent> Events = new Queue<FoeEvent>();
        readonly StringBuilder batch = new StringBuilder(); int seq; public long Sent, Heard_; // letters out and in, for the count
        public FoeNet(Action<string> send) { this.send = send; }
        void Say(string s) { Sent += s.Length; send(s); }
        static int I(float v) { return float.IsNaN(v) || float.IsInfinity(v) ? 0 : (int)Math.Round(Math.Max(-2e6f, Math.Min(2e6f, v))); }
        static int N(string s) { return int.Parse(s, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture); }
        static int In(int v, int lo, int hi) { return v < lo ? lo : v > hi ? hi : v; }

        /// once the line stands: how many dens this game knows, their mark, the hero's level
        public void Hello(int dens, int mark, int level) { Asked = true; Say("F|h|" + dens + "|" + mark + "|" + In(level, 1, 99)); }
        /// the line broke, or the hero went where nothing is shared: every den is this game's own again, from where it stands
        public void Lost() { On = Asked = false; foreach (var d in Dens.Values) { d.role = FoeRole.Alone; d.asked = d.answered = false; d.pend.Clear(); d.Clear(); } Dens.Clear(); batch.Length = 0; Events.Clear(); }
        /// an enemy woke here. hp: its life if it is not a new one (after a break in the line)
        public FoeDen Claim(int den, int max, int lv, int res, float x, float z, int hp = 0)
        {
            if (!On || den < 0 || den >= 4096) return null; FoeDen d; if (!Dens.TryGetValue(den, out d)) Dens[den] = d = new FoeDen { id = den }; d.max = max; d.hp = hp > 0 ? hp : max; d.role = FoeRole.Alone; d.asked = true; d.answered = false; d.pend.Clear(); d.Clear();
            Say("F|c|" + den + "|" + Math.Max(1, max) + "|" + In(lv, 0, 99) + "|" + Math.Max(1, res) + "|" + I(x * 100) + "|" + I(z * 100) + (hp > 0 ? "|" + hp : "")); return d;
        }
        /// it is not awake here any more (too far, or the hero left the open land)
        public void Release(FoeDen d) { if (d == null) return; if (On && d.asked && Dens.ContainsKey(d.id)) Say("F|r|" + d.id); Dens.Remove(d.id); d.role = FoeRole.Alone; d.asked = false; d.pend.Clear(); d.Clear(); }
        /// the leader says how it stands; said on the line ten times a second in a fight, less often when calm, at once when a blow begins
        public void Put(FoeDen d, FoeState s, double now)
        {
            if (!On || d.role != FoeRole.Lead) return; bool busy = s.st != 0 || (s.flags & 3) != 0, news = !d.any || s.st != d.sent.st || s.nr != d.sent.nr || s.flags != d.sent.flags; double every = busy || s.speed > 150 ? 100 : s.speed > 5 ? 200 : 400;
            if (!news && now - d.sentAt < every) return; if (news && now - d.sentAt < 30) return; d.sentAt = now; d.sent = s; d.any = true; if (batch.Length > 1700) Flush(now);
            batch.Append('|').Append(d.id).Append(',').Append(s.x).Append(',').Append(s.z).Append(',').Append(s.yaw).Append(',').Append(s.st).Append(',').Append(s.blow).Append(',').Append(s.nr).Append(',').Append(s.t).Append(',').Append(s.flags).Append(',').Append(s.speed).Append(',').Append(s.h);
        }
        /// once a picture, after the Puts
        public void Flush(double now)
        {
            if (batch.Length > 0) { Say("F|s|" + ((long)now & int.MaxValue) + batch); batch.Length = 0; }
            foreach (var d in Dens.Values) if (d.pend.Count > 0 && now - d.pendAt > 3000) d.pend.Clear(); // a hit nobody answered: the server's life counts
        }
        /// where a den that somebody else leads is to be shown now. false: nothing known yet
        public bool At(FoeDen d, double now, FoeShown o) { return d.role == FoeRole.Follow && d.At(now, o); }
        /// a blow of this game's hero landed (the damage as today's Hurt reckoned it)
        public void Hit(FoeDen d, float dmg, float yaw, float kb, float lift, bool big, double now)
        {
            if (!On || d == null || !d.answered) return; int n = Math.Max(1, I(dmg)); seq = (seq + 1) % 1000000; d.pend[seq] = n; d.pendAt = now; while (yaw > 3.1416f) yaw -= 6.2832f; while (yaw < -3.1416f) yaw += 6.2832f;
            Say("F|x|" + d.id + "|" + n + "|" + I(yaw * 100) + "|" + In(I(kb * 10), -1000, 1000) + "|" + In(I(lift * 10), -1000, 1000) + "|" + (big ? 1 : 0) + "|" + seq);
        }
        /// something this game's hero did to an enemy somebody else leads: 1 stun (a ms), 2 slow (a percent, b ms), 3 parried (a 1: near)
        public void Did(FoeDen d, int kind, int a, int b) { if (On && d != null && d.role == FoeRole.Follow) Say("F|e|" + d.id + "|" + kind + "|" + In(a, 0, 60000) + "|" + In(b, 0, 60000)); }
        /// a calm one noticed this game's hero: he would lead it now (asked at most once a second)
        public void Want(FoeDen d, double now) { if (!On || d == null || d.role != FoeRole.Follow || now - d.wantAt < 1000) return; d.wantAt = now; Say("F|a|" + d.id); }
        /// this game's hero fell: somebody else should lead
        public void Give(FoeDen d) { if (On && d != null && d.role == FoeRole.Lead) Say("F|g|" + d.id); }

        /// a word of the server that begins with F|
        public void Hear(string m, double now)
        {
            Heard_ += m.Length; try { Take(m, now); } catch (FormatException) { } catch (IndexOutOfRangeException) { } catch (OverflowException) { }
        }
        void Take(string m, double now)
        {
            if (m.Length < 4 || m[0] != 'F' || m[1] != '|' || m[3] != '|') return; var q = m.Split('|'); FoeDen d;
            switch (m[2])
            {
                case 'h': On = q[2] == "1"; Events.Enqueue(new FoeEvent { kind = FoeEvent.Ready, a = On ? 1 : 0 }); break;
                case 'z': for (int i = 2; i < q.Length; i++) { var v = q[i].Split(','); Events.Enqueue(new FoeEvent { kind = FoeEvent.Dead, den = N(v[0]), ms = Math.Max(0, Math.Min(90000000L, long.Parse(v[1], CultureInfo.InvariantCulture))) }); } break;
                case 'l':
                    {
                        if (!Dens.TryGetValue(N(q[2]), out d)) break; int who = N(q[3]); var was = d.role; bool first = !d.answered; d.leader = who; d.max = Math.Max(1, N(q[5])); d.hp = In(N(q[4]), 0, d.max); d.answered = true; d.role = who == Me ? FoeRole.Lead : FoeRole.Follow;
                        if (d.role != was || first) { if (d.role == FoeRole.Lead) { d.any = false; d.sentAt = -1e9; } else if (was != FoeRole.Follow) d.Clear(); Events.Enqueue(new FoeEvent { kind = FoeEvent.Role, den = d.id, by = who }); } break;
                    }
                case 's':
                    for (int i = 2; i < q.Length; i++)
                    {
                        var v = q[i].Split(','); if (v.Length != 12 || !Dens.TryGetValue(N(v[0]), out d) || d.role != FoeRole.Follow) continue;
                        d.Put(new FoeState { x = In(N(v[1]), -200000, 200000), z = In(N(v[2]), -200000, 200000), yaw = In(N(v[3]), -700, 700), st = In(N(v[4]), 0, States.Length - 1), blow = In(N(v[5]), 0, 255), nr = In(N(v[6]), 0, 99), t = In(N(v[7]), 0, 60000), flags = In(N(v[8]), 0, 255), speed = In(N(v[9]), 0, 4000), h = In(N(v[10]), 0, 5000), tm = N(v[11]) }, now);
                    }
                    break;
                case 'x':
                    {
                        if (!Dens.TryGetValue(N(q[2]), out d)) break; int by = N(q[3]), dmg = In(N(q[4]), 0, 100000000); if (dmg > 0 || by != Me) d.hp = In(N(q[5]), 0, d.max); if (by == Me) { d.pend.Remove(N(q[10])); break; }
                        if (dmg > 0) Events.Enqueue(new FoeEvent { kind = FoeEvent.Hit, den = d.id, by = by, dmg = dmg, hp = d.hp, a = In(N(q[6]), -700, 700), b = In(N(q[7]), -1000, 1000), c = In(N(q[8]), -1000, 1000), d = q[9] == "1" ? 1 : 0 }); break;
                    }
                case 'k':
                    {
                        int den = N(q[2]); long ms = Math.Max(0, Math.Min(90000000L, long.Parse(q[3], CultureInfo.InvariantCulture))); bool pay = false; foreach (var s in q[5].Split(',')) if (s == Me.ToString(CultureInfo.InvariantCulture)) pay = true;
                        bool mine = Dens.TryGetValue(den, out d); if (mine) { Dens.Remove(den); d.hp = 0; d.pend.Clear(); d.asked = false; } Events.Enqueue(new FoeEvent { kind = mine ? FoeEvent.Kill : FoeEvent.Dead, den = den, by = N(q[4]), ms = ms, pay = pay && mine }); break;
                    }
                case 'e': if (Dens.TryGetValue(N(q[2]), out d) && d.role == FoeRole.Lead) Events.Enqueue(new FoeEvent { kind = FoeEvent.Effect, den = d.id, a = In(N(q[3]), 1, 3), b = In(N(q[4]), 0, 60000), c = In(N(q[5]), 0, 60000) }); break;
                case 'n': { int den = N(q[2]); if (Dens.TryGetValue(den, out d)) { Dens.Remove(den); d.role = FoeRole.Alone; d.asked = false; } Events.Enqueue(new FoeEvent { kind = FoeEvent.No, den = den, ms = Math.Max(0, Math.Min(90000000L, long.Parse(q[3], CultureInfo.InvariantCulture))) }); break; }
            }
        }
    }
}
