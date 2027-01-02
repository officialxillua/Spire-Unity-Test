// Playing together, the part that knows nothing of Unity: the line to the server, who is there, and where they stand at the moment now shown.
// Set up like the browser game: everybody says how they stand, about twenty times a second, and hears it from the others. The server decides nothing.
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Net.WebSockets;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace SpireTest
{
    /// one moment of a figure: place 0 is the city, 1 to 10 a level of the Spire
    public class NetSnap
    {
        public const int Count = 39; public long t; public int place, flags, emote; public float x, y, z, yaw, speed, hp; public readonly float[] pose = new float[29];
        static float N(string s, float lo, float hi) { int v; if (!int.TryParse(s, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out v)) throw new FormatException(); return v < lo ? lo : v > hi ? hi : v; }
        // read with care, whatever the server says
        public static NetSnap Read(string[] q, int o) { if (q.Length - o != Count) throw new FormatException(); var s = new NetSnap { t = (long)N(q[o], 0, int.MaxValue), place = (int)N(q[o + 1], 0, 12), x = N(q[o + 2], -200000, 200000) / 100, y = N(q[o + 3], -5000, 200000) / 100, z = N(q[o + 4], -200000, 200000) / 100, yaw = N(q[o + 5], -400, 400) / 100, speed = N(q[o + 6], 0, 4000) / 100, hp = N(q[o + 7], 0, 100), flags = (int)N(q[o + 8], 0, 4095), emote = (int)N(q[o + 9], 0, 99) }; for (int i = 0; i < 29; i++) s.pose[i] = N(q[o + 10 + i], -900, 900) / 100; return s; }
        static int I(float v) { return float.IsNaN(v) || float.IsInfinity(v) ? 0 : (int)Math.Round(Math.Max(-1e7f, Math.Min(1e7f, v))); }
        public static float Wrap(float a) { if (float.IsNaN(a) || float.IsInfinity(a)) return 0; a %= (float)(Math.PI * 2); return a > Math.PI ? a - (float)(Math.PI * 2) : a < -Math.PI ? a + (float)(Math.PI * 2) : a; }
        public string Write() { var b = new StringBuilder(220); b.Append(t).Append(',').Append(place).Append(',').Append(I(x * 100)).Append(',').Append(I(y * 100)).Append(',').Append(I(z * 100)).Append(',').Append(I(Wrap(yaw) * 100)).Append(',').Append(I(speed * 100)).Append(',').Append(I(hp)).Append(',').Append(flags).Append(',').Append(emote); for (int i = 0; i < 29; i++) b.Append(',').Append(I(pose[i] * 100)); return b.ToString(); }
        public static NetSnap Between(NetSnap a, NetSnap b, float k) { var s = new NetSnap { t = b.t, place = b.place, flags = k < .5f ? a.flags : b.flags, emote = b.emote, x = a.x + (b.x - a.x) * k, y = a.y + (b.y - a.y) * k, z = a.z + (b.z - a.z) * k, yaw = a.yaw + Wrap(b.yaw - a.yaw) * k, speed = a.speed + (b.speed - a.speed) * k, hp = b.hp }; for (int i = 0; i < 29; i++) s.pose[i] = a.pose[i] + (b.pose[i] - a.pose[i]) * k; return s; }
    }

    /// somebody else. The picture runs a moment behind, as long as their words need and no longer, between two places that are both known
    public class NetPeer
    {
        public int id; public string name = "", cls = "", look = "", say = ""; public bool fem, was; public double sayAt = -99, heard; public int dress; public NetSnap last; readonly List<NetSnap> q = new List<NetSnap>(); double off, late, every = 60, delay = 110, shown; public double Delay { get { return delay; } }
        public void Put(NetSnap s, double now)
        {
            heard = now; bool leap = last != null && (last.place != s.place || Math.Abs(last.x - s.x) + Math.Abs(last.z - s.z) > 12); if (q.Count > 0) { var e = q[q.Count - 1]; if (s.t == e.t) return; if (s.t < e.t || s.t - e.t > 4000 || leap) q.Clear(); }
            double l = now - s.t; if (q.Count == 0) { off = l; late = 0; } else { double dt = s.t - q[q.Count - 1].t; if (dt < 400) every += (dt - every) * (dt > every ? .35 : .08); off = Math.Min(off + dt * .004, l); double w = l - off; late += (w - late) * (w > late ? .6 : .03); } q.Add(s); last = s; if (q.Count > 14) q.RemoveAt(0);
        }
        public NetSnap At(double now)
        {
            if (q.Count == 0) return last; double want = Math.Max(60, Math.Min(320, every * 1.15 + late + 25)), el = shown > 0 ? Math.Min(100, now - shown) : 0; shown = now; delay += Math.Max(-el * .12, Math.Min(el * .12, want - delay)); double t = now - off - delay;
            if (t <= q[0].t) return q[0]; for (int i = q.Count - 1; i > 0; i--) if (t >= q[i - 1].t && t <= q[i].t) return NetSnap.Between(q[i - 1], q[i], (float)((t - q[i - 1].t) / Math.Max(1, q[i].t - q[i - 1].t)));
            // nothing new came: for a moment they go on as they went
            var z = q[q.Count - 1]; if (q.Count < 2) return z; var y = q[q.Count - 2]; float k = (float)(Math.Min(140, t - z.t) / Math.Max(20, z.t - y.t)); var s = NetSnap.Between(y, z, 1); s.x += (z.x - y.x) * k; s.y += (z.y - y.y) * k * .5f; s.z += (z.z - y.z) * k; return s;
        }
    }

    public enum NetState { Off, Looking, On, Waiting, Ended }

    /// the line and the list of who is here. Everything that is public is meant for one thread, the game's own
    /// a line to the others: words that arrive in order (Send), and how one stands, of which only the newest counts (Show)
    public interface ILine : IDisposable { ConcurrentQueue<string> In { get; } bool Dead { get; } string Why { get; } void Send(string s); void Show(string s); }

    public class NetRoom : IDisposable
    {
        public const int Proto = 1; public NetState State { get; private set; } public string Note = ""; public int Me { get; private set; } public int Max { get; private set; } public double Ping { get; private set; } public string MyName { get; private set; } public readonly Dictionary<int, NetPeer> Peers = new Dictionary<int, NetPeer>(); public readonly List<string> Said = new List<string>();
        public event Action<NetPeer> Came, Left; public event Action<NetPeer, string> Spoke, Told; readonly Func<ILine> open; readonly string address, room, version; string card, token = ""; ILine link; double again, back = 1000, pingAt, heardAt; static readonly Stopwatch clock = Stopwatch.StartNew(); public static double Now { get { return clock.Elapsed.TotalMilliseconds; } } bool over;
        public NetRoom(string address, string room, string version, string name, string cls, bool fem, string look) { if (!Good(address)) throw new ArgumentException("address"); this.address = address; this.room = room; this.version = version; MyName = name; card = Card(name, cls, fem, look); State = NetState.Waiting; }
        /// without a server of its own: over a line somebody else opens
        public NetRoom(Func<ILine> open, string name, string cls, bool fem, string look) { this.open = open; address = ""; room = "hub"; version = "1"; MyName = name; card = Card(name, cls, fem, look); State = NetState.Waiting; }
        public event Action<string> Extra; public void Word(string s) { if (State == NetState.On) link.Send(s); } // NET-FOES 1: words of the game that begin with F (shared enemies, NetFoes.cs)
        /// a word for one of them alone
        public void Tell(int id, string s) { if (State == NetState.On) link.Send("D|" + id + "|" + s); }
        public string How { get { var p = link as PeerLine; return p != null ? p.How : ""; } }
        static string Card(string name, string cls, bool fem, string look) { return (name ?? "").Replace('|', ' ') + "|" + cls + "|" + (fem ? "f" : "m") + "|" + look; }
        /// only a safe line over the internet; a plain one only inside the house
        public static bool Good(string a)
        {
            Uri u; if (a == null || a.Length > 200 || !Uri.TryCreate(a, UriKind.Absolute, out u) || u.UserInfo != "") return false; if (u.Scheme == "wss") return true; if (u.Scheme != "ws") return false; if (u.Host == "localhost") return true; System.Net.IPAddress ip; if (!System.Net.IPAddress.TryParse(u.Host, out ip)) return false; if (System.Net.IPAddress.IsLoopback(ip)) return true; var b = ip.GetAddressBytes(); return b.Length == 4 && (b[0] == 10 || b[0] == 192 && b[1] == 168 || b[0] == 172 && b[1] >= 16 && b[1] < 32);
        }

        public void Dress(string name, string cls, bool fem, string look) { string c = Card(name, cls, fem, look); if (c == card) return; card = c; if (State == NetState.On) link.Send("I|" + c); }
        public void Say(string s) { if (State == NetState.On && !string.IsNullOrEmpty(s)) link.Send("C|" + s.Replace('|', '/')); }
        public void Stand(NetSnap s) { if (State != NetState.On) return; s.t = (long)Now & int.MaxValue; link.Show("S|" + s.Write()); }

        // once a picture
        public void Tick()
        {
            double now = Now; if (over) return;
            if (link == null) { if (now < again) return; State = NetState.Looking; heardAt = now; string hi = "H|" + Proto + "|" + version + "|" + room + "|" + card + "|" + token; if (open != null) { link = open(); link.Send(hi); } else link = new Link(address, hi); return; }
            string m; int n = 0; while (n++ < 400 && link.In.TryDequeue(out m)) { heardAt = now; try { Take(m, now); } catch (FormatException) { } catch (IndexOutOfRangeException) { } if (over || link == null) return; }
            if (link.Dead && link.In.IsEmpty || now - heardAt > (State == NetState.On ? 12000 : 15000)) { Lose(now, link.Why); return; }
            if (State == NetState.On && now - pingAt > 3000) { pingAt = now; link.Send("P|" + (long)now % 100000000); }
        }
        void Lose(double now, string why) { link?.Dispose(); link = null; bool was = State == NetState.On; State = NetState.Waiting; if (why != "") Note = why; else if (was) Note = "The line to the others broke. Trying again."; again = now + back * (.8 + .4 * (now * 7.13 % 1)); back = Math.Min(open == null ? 5000 : 30000, back * 2); /* a new address of the tunnel is not known everywhere at once: try often */ if (!was) Clear(); }
        void Clear() { foreach (var p in new List<NetPeer>(Peers.Values)) { Peers.Remove(p.id); Left?.Invoke(p); } }
        void Take(string m, double now)
        {
            if (m.Length < 2 || m[1] != '|') return; var q = m.Split('|'); switch (m[0])
            {
                case 'W': Knows = q.Length > 6 ? q[6] : ""; /* NET-PVP */ Me = int.Parse(q[1]); token = q[2]; Max = int.Parse(q[4]); MyName = q[5]; State = NetState.On; Note = ""; back = 1000; pingAt = now - 9000; foreach (var p in Peers.Values) p.heard = -1; settle = now + 1500; break;
                case 'J': case 'I': { int id = int.Parse(q[1]); if (id == Me) { MyName = q[2]; break; } NetPeer p; bool fresh = !Peers.TryGetValue(id, out p); if (fresh) { if (Peers.Count > 200) break; Peers[id] = p = new NetPeer { id = id }; } p.name = Clean(q[2], 18); if (p.cls != q[3] || p.fem != (q[4] == "f") || p.look != q[5]) p.dress++; p.cls = q[3]; p.fem = q[4] == "f"; p.look = q[5]; p.heard = now; if (fresh) { p.was = q.Length > 6 && q[6] == "1"; Came?.Invoke(p); } break; }
                case 'L': { NetPeer p; if (Peers.TryGetValue(int.Parse(q[1]), out p)) { Peers.Remove(p.id); Left?.Invoke(p); } break; }
                case 'A': for (int i = 1; i < q.Length; i++) { var v = q[i].Split(','); NetPeer p; int id; if (!int.TryParse(v[0], out id) || !Peers.TryGetValue(id, out p)) continue; try { p.Put(NetSnap.Read(v, 1), now); } catch (FormatException) { } } break;
                case 'C': { int id = int.Parse(q[1]); string t = Clean(q[2], 90); NetPeer p = null; if (id != 0 && id != Me && !Peers.TryGetValue(id, out p)) break; if (p != null) { p.say = t; p.sayAt = now; } Said.Add((id == 0 ? "Server" : p != null ? p.name : MyName) + ": " + t); if (Said.Count > 60) Said.RemoveAt(0); Spoke?.Invoke(p, t); break; }
                case 'D': { NetPeer p; if (Peers.TryGetValue(int.Parse(q[1]), out p)) Told?.Invoke(p, m.Substring(m.IndexOf('|', 2) + 1)); break; }
                case 'F': Extra?.Invoke(m); break; // NET-FOES 2
                case 'V': Versus?.Invoke(m); break; // NET-PVP: players fighting players (PvpNetCore.cs)
                case 'p': { double s; if (double.TryParse(q[1], out s)) Ping = Math.Max(0, now % 100000000 - s); break; }
                case 'E': { string t = q.Length > 2 ? Clean(q[2], 160) : ""; if (q[1] == "slow") { Note = t; break; } if (q[1] == "version" || q[1] == "out" || q[1] == "bad") { over = true; Note = t; link.Dispose(); link = null; State = NetState.Ended; Clear(); break; } if (q[1] == "full" || q[1] == "busy") back = Math.Max(back, 15000); token = q[1] == "closing" ? "" : token; Lose(now, t); break; }
            }
            // after a break: who did not come again is gone
            if (settle > 0 && now > settle) { settle = 0; foreach (var p in new List<NetPeer>(Peers.Values)) if (p.heard < 0) { Peers.Remove(p.id); Left?.Invoke(p); } }
        }
        double settle; /// NET-PVP: what else the server says it knows ("" for an older one or a line from player to player), and its words that begin with V
        public string Knows = ""; public event Action<string> Versus;
        static string Clean(string s, int most) { var b = new StringBuilder(); foreach (char c in s) { if (char.IsControl(c) || c >= '\u200b' && c <= '\u200f' || c >= '\u202a' && c <= '\u202e' || c >= '\u2060' && c <= '\u206f' || c == '<' || c == '>') continue; b.Append(c); if (b.Length >= most) break; } return b.ToString(); }
        public void Dispose() { over = true; link?.Dispose(); link = null; State = NetState.Off; }

        // the WebSocket itself, on threads of its own
        class Link : ILine
        {
            public ConcurrentQueue<string> In { get; } = new ConcurrentQueue<string>(); volatile bool dead_; public bool Dead { get { return dead_; } } public string Why { get { return ""; } } readonly ClientWebSocket ws = new ClientWebSocket(); readonly CancellationTokenSource stop = new CancellationTokenSource(); readonly ConcurrentQueue<string> outs = new ConcurrentQueue<string>(); string show; readonly SemaphoreSlim any = new SemaphoreSlim(0);
            public Link(string address, string hello) { var t = Task.Run(() => Run(address, hello)); }
            public void Send(string s) { if (outs.Count > 100) return; outs.Enqueue(s); any.Release(); }
            // only the newest picture counts
            public void Show(string s) { if (Interlocked.Exchange(ref show, s) == null) any.Release(); }
            async Task Run(string address, string hello)
            {
                try
                {
                    using (var late = CancellationTokenSource.CreateLinkedTokenSource(stop.Token)) { late.CancelAfter(12000); await ws.ConnectAsync(new Uri(address), late.Token).ConfigureAwait(false); } outs.Enqueue(hello); any.Release(); var w = Task.Run(Write);
                    var b = new byte[16384]; var all = new MemoryStream(); while (!stop.IsCancellationRequested) { var r = await ws.ReceiveAsync(new ArraySegment<byte>(b), stop.Token).ConfigureAwait(false); if (r.MessageType == WebSocketMessageType.Close) break; all.Write(b, 0, r.Count); if (all.Length > 131072) break; if (r.EndOfMessage) { if (r.MessageType == WebSocketMessageType.Text && In.Count < 4000) In.Enqueue(Encoding.UTF8.GetString(all.ToArray())); all.SetLength(0); } }
                }
                catch (Exception) { }
                finally { dead_ = true; try { stop.Cancel(); } catch (ObjectDisposedException) { } try { ws.Dispose(); } catch (Exception) { } }
            }
            async Task Write()
            {
                try { while (!stop.IsCancellationRequested) { await any.WaitAsync(stop.Token).ConfigureAwait(false); string s; if (!outs.TryDequeue(out s)) s = Interlocked.Exchange(ref show, null); if (s == null) continue; var d = Encoding.UTF8.GetBytes(s); await ws.SendAsync(new ArraySegment<byte>(d), WebSocketMessageType.Text, true, stop.Token).ConfigureAwait(false); } }
                catch (Exception) { dead_ = true; try { stop.Cancel(); } catch (ObjectDisposedException) { } }
            }
            public void Dispose() { dead_ = true; try { stop.Cancel(); } catch (ObjectDisposedException) { } }
        }
    }
}
