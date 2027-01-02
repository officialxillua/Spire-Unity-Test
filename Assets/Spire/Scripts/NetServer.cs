// The server of playing together, here only for the test run in the editor (menu Spire > Playing together). Its home is the folder server; change it there and copy it.
#if UNITY_EDITOR
// The meeting place of Spire: every player says how they stand, everybody in the same room hears it. It decides nothing about the game.
// One file, no packages. Runs on Windows as it is (.NET Framework), and with Mono or .NET on a rented machine.
// It keeps nothing: no accounts, no files, no list of addresses. Players only ever see each other's number, name, look and place.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Security.Cryptography;
using System.Text;
using System.Threading;

namespace SpireServer
{
    public class Settings
    {
        public int Port = 7777, MaxPlayers = 16, MaxRooms = 8, MaxAll = 64, PerAddress = 6, Tick = 20; public bool Lan, Proxy, Quiet, NoKeys;
        public static Settings Read(string[] a)
        {
            var s = new Settings(); string e = Environment.GetEnvironmentVariable("PORT"); if (e != null) int.TryParse(e, out s.Port);
            for (int i = 0; i < a.Length; i++)
            {
                Func<int, int, int> num = (lo, hi) => { int v; if (i + 1 >= a.Length || !int.TryParse(a[++i], out v) || v < lo || v > hi) throw new ArgumentException(a[i > 0 ? i - 1 : 0] + " needs a number from " + lo + " to " + hi); return v; };
                switch (a[i])
                {
                    case "--port": s.Port = num(1, 65535); break; case "--players": s.MaxPlayers = num(2, 32); break; case "--rooms": s.MaxRooms = num(1, 100); break; case "--all": s.MaxAll = num(2, 500); break; case "--per-address": s.PerAddress = num(1, 500); break;
                    case "--public": s.Lan = true; break; case "--behind-proxy": s.Proxy = true; break; case "--quiet": s.Quiet = true; break; case "--no-keys": s.NoKeys = true; break;
                    default: throw new ArgumentException("I do not know " + a[i]);
                }
            }
            return s;
        }
    }

    // so many a second, with a little saved up
    class Bucket { double have, rate, most; long at; public Bucket(double rate, double most) { this.rate = rate; this.most = have = most; at = Relay.Now; } public bool Take(double n = 1) { long t = Relay.Now; have = Math.Min(most, have + (t - at) * rate / 1000); at = t; if (have < n) return false; have -= n; return true; } }

    // ---- what may be said, and how it is made clean ----
    public static class Words
    {
        public const int Proto = 1, NameMax = 18, SayMax = 90, SnapCount = 39, LookCount = 26, MessageMax = 2048; public static readonly string[] Classes = { "blade", "shield", "archer", "wizard", "warlock", "necro", "dance", "healer", "brawl", "ironfist", "cleric", "druid" };
        static bool Hidden(char c) { return char.IsControl(c) || c >= '\u200b' && c <= '\u200f' || c >= '\u202a' && c <= '\u202e' || c >= '\u2060' && c <= '\u206f' || c == '\ufeff' || c == '|' || c == '\u2028' || c == '\u2029'; }
        public static string Name(string s)
        {
            var b = new StringBuilder(); bool gap = true; foreach (char c in s ?? "") { bool sp = c == ' '; if (!(char.IsLetterOrDigit(c) || sp || c == '\'' || c == '.' || c == '_' || c == '-')) continue; if (sp && gap) continue; gap = sp; b.Append(c); if (b.Length >= NameMax) break; }
            return b.ToString().Trim();
        }
        public static string Say(string s) { var b = new StringBuilder(); foreach (char c in s ?? "") { if (Hidden(c)) continue; b.Append(c); if (b.Length >= SayMax) break; } if (b.Length > 0 && char.IsHighSurrogate(b[b.Length - 1])) b.Length--; return b.ToString().Trim(); }
        public static string Plain(string s) { var b = new StringBuilder(s.Length); foreach (char c in s) if (!char.IsControl(c)) b.Append(c); return b.ToString(); }
        public static bool Room(string s) { if (s == null || s.Length < 1 || s.Length > 24) return false; foreach (char c in s) if (!(c >= 'a' && c <= 'z' || c >= '0' && c <= '9' || c == '-')) return false; return true; }
        // whole numbers with commas, each held between bounds. null: not that many numbers
        public static int[] Ints(string s, int count) { if (s == null) return null; var q = s.Split(','); if (q.Length != count) return null; var o = new int[count]; for (int i = 0; i < count; i++) if (!int.TryParse(q[i], NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out o[i])) return null; return o; }
        static int In(int v, int lo, int hi) { return v < lo ? lo : v > hi ? hi : v; }
        // time ms, place 0..10 (11 and 12: the arenas), x y z in cm, turn, speed, life, flags, emote; then the 29 numbers of the pose in hundredths
        public static string Snap(string s, out int place, out int x, out int z)
        {
            place = x = z = 0; var v = Ints(s, SnapCount); if (v == null) return null; if (v[0] < 0) return null; v[1] = place = In(v[1], 0, 12); v[2] = x = In(v[2], -200000, 200000); v[3] = In(v[3], -5000, 200000); v[4] = z = In(v[4], -200000, 200000); v[5] = In(v[5], -400, 400); v[6] = In(v[6], 0, 4000); v[7] = In(v[7], 0, 100); v[8] = In(v[8], 0, 4095); v[9] = In(v[9], 0, 99); for (int i = 10; i < v.Length; i++) v[i] = In(v[i], -900, 900); return string.Join(",", v);
        }
        // the look of a figure: 4 colours (0xRRGGBB), style, hat, eyes, brows, fade, then 17 measures in hundredths
        public static string Look(string s) { var v = Ints(s, LookCount) ?? Ints(s, LookCount + 6); /* with six more numbers: what is worn */ if (v == null) return null; for (int i = 0; i < 4; i++) v[i] = In(v[i], 0, 0xffffff); v[4] = In(v[4], 0, 90); v[5] = In(v[5], 0, 30); v[6] = In(v[6], 0, 10); v[7] = In(v[7], 0, 10); v[8] = In(v[8], 0, 1); for (int i = 9; i < v.Length; i++) v[i] = i < LookCount ? In(v[i], -100, 100) : In(v[i], 0, 0xffffff); return string.Join(",", v); }
        public static bool Class(string s) { return Array.IndexOf(Classes, s) >= 0; }
        public static bool Version(string s) { if (string.IsNullOrEmpty(s) || s.Length > 24) return false; foreach (char c in s) if (!(char.IsLetterOrDigit(c) && c < 128 || c == '.' || c == '-')) return false; return true; }
    }

    // ---- one line to one player: the WebSocket of RFC 6455, text only, small messages only ----
    class Line
    {
        readonly Socket sock; readonly NetworkStream net; readonly object gate = new object(); readonly Queue<byte[]> queue = new Queue<byte[]>(); int waiting; bool closing; public volatile bool Dead; public string From;
        public Line(Socket s) { sock = s; sock.NoDelay = true; sock.SendTimeout = 8000; sock.ReceiveTimeout = 5000; net = new NetworkStream(s, false); }
        string Head() { var b = new byte[8192]; int n = 0; long till = Relay.Now + 5000; while (n < b.Length && Relay.Now < till) { int c = net.ReadByte(); if (c < 0) return null; b[n++] = (byte)c; if (n > 3 && b[n - 1] == 10 && b[n - 2] == 13 && b[n - 3] == 10 && b[n - 4] == 13) return Encoding.ASCII.GetString(b, 0, n); } return null; }
        // true when it is a player; anything else gets a short word and is gone
        public bool Greet(Settings set, Func<string> about)
        {
            string h = Head(); if (h == null) return false; var L = h.Split(new[] { "\r\n" }, StringSplitOptions.None); var first = L[0].Split(' '); if (first.Length != 3 || first[0] != "GET") { Answer("405 Method Not Allowed", "no"); return false; }
            var d = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase); for (int i = 1; i < L.Length; i++) { int k = L[i].IndexOf(':'); if (k > 0) d[L[i].Substring(0, k).Trim()] = L[i].Substring(k + 1).Trim(); }
            Func<string, string> get = k => { string v; return d.TryGetValue(k, out v) ? v : ""; }; var end = (IPEndPoint)sock.RemoteEndPoint; From = end.Address.ToString(); if (set.Proxy || IPAddress.IsLoopback(end.Address)) { string f = get("CF-Connecting-IP"); if (f == "") { f = get("X-Forwarded-For"); if (f.IndexOf(',') > 0) f = f.Substring(0, f.IndexOf(',')); } if (f != "" && f.Length < 64) From = f; }
            if (get("Upgrade").ToLowerInvariant() != "websocket") { Answer("200 OK", about()); return false; }
            string key = get("Sec-WebSocket-Key"); byte[] raw; try { raw = Convert.FromBase64String(key); } catch (FormatException) { raw = new byte[0]; } if (raw.Length != 16 || get("Sec-WebSocket-Version") != "13") { Answer("400 Bad Request", "no"); return false; }
            if (d.ContainsKey("Origin")) { Answer("403 Forbidden", "This is for the game, not for web pages."); return false; }
            string acc; using (var sha = SHA1.Create()) acc = Convert.ToBase64String(sha.ComputeHash(Encoding.ASCII.GetBytes(key + "258EAFA5-E914-47DA-95CA-C5AB0DC85B11"))); Raw(Encoding.ASCII.GetBytes("HTTP/1.1 101 Switching Protocols\r\nUpgrade: websocket\r\nConnection: Upgrade\r\nSec-WebSocket-Accept: " + acc + "\r\n\r\n")); sock.ReceiveTimeout = 20000; return true;
        }
        void Answer(string code, string text) { var b = Encoding.UTF8.GetBytes(text); Raw(Encoding.ASCII.GetBytes("HTTP/1.1 " + code + "\r\nContent-Type: text/plain; charset=utf-8\r\nContent-Length: " + b.Length + "\r\nCache-Control: no-store\r\nConnection: close\r\n\r\n")); Raw(b); }
        void Raw(byte[] b) { net.Write(b, 0, b.Length); }
        bool Fill(byte[] b, int n) { int o = 0; while (o < n) { int k = net.Read(b, o, n - o); if (k <= 0) return false; o += k; } return true; }
        // the next whole message; null when the line is over
        public string Hear()
        {
            var all = new MemoryStream(); var h = new byte[8]; bool started = false;
            while (!Dead)
            {
                if (!Fill(h, 2)) return null; bool fin = (h[0] & 128) != 0; int op = h[0] & 15; if ((h[0] & 112) != 0 || (h[1] & 128) == 0) return null; long n = h[1] & 127; if (n == 127) return null; if (n == 126) { if (!Fill(h, 2)) return null; n = h[0] << 8 | h[1]; } if (n + all.Length > Words.MessageMax || op > 7 && (n > 125 || !fin)) return null;
                var mask = new byte[4]; if (!Fill(mask, 4)) return null; var p = new byte[n]; if (!Fill(p, (int)n)) return null; for (int i = 0; i < p.Length; i++) p[i] ^= mask[i & 3];
                if (op == 8) return null; if (op == 9) { Frame(10, p, false); continue; } if (op == 10) continue; if (op == 1 && !started) started = true; else if (!(op == 0 && started)) return null;
                all.Write(p, 0, p.Length); if (fin) { try { return new UTF8Encoding(false, true).GetString(all.ToArray()); } catch (ArgumentException) { return null; } }
            }
            return null;
        }
        void Frame(int op, byte[] p, bool show)
        {
            var b = new byte[p.Length + (p.Length < 126 ? 2 : p.Length < 65536 ? 4 : 10)]; b[0] = (byte)(128 | op); int o = 2; if (p.Length < 126) b[1] = (byte)p.Length; else if (p.Length < 65536) { b[1] = 126; b[2] = (byte)(p.Length >> 8); b[3] = (byte)p.Length; o = 4; } else { b[1] = 127; for (int i = 0; i < 8; i++) b[2 + i] = (byte)((long)p.Length >> 8 * (7 - i)); o = 10; } Buffer.BlockCopy(p, 0, b, o, p.Length);
            // whoever is slow misses pictures first; whoever is far too slow is let go
            lock (gate) { if (closing || Dead) return; if (show && waiting > 24000) return; if (waiting > 260000) { Drop(); return; } queue.Enqueue(b); waiting += b.Length; Monitor.Pulse(gate); }
        }
        public void Say(string s, bool show = false) { Frame(1, Encoding.UTF8.GetBytes(s), show); }
        public void Close() { Frame(8, new byte[] { 3, 232 }, false); lock (gate) { closing = true; Monitor.Pulse(gate); } }
        public void Writer() { try { while (true) { byte[] b; lock (gate) { while (queue.Count == 0) { if (Dead || closing) { Drop(); return; } Monitor.Wait(gate, 1000); } b = queue.Dequeue(); waiting -= b.Length; } Raw(b); } } catch (Exception) { Drop(); } }
        public void Drop() { if (Dead) return; Dead = true; try { sock.Shutdown(SocketShutdown.Both); } catch (Exception) { } try { sock.Close(); } catch (Exception) { } lock (gate) Monitor.PulseAll(gate); }
    }

    class Player
    {
        public int id, place, x, z; public string name = "", cls = "", sex = "m", look = "", snap, token; public Line line; public long heard, lostAt, stamp; public bool fresh; public readonly Bucket snaps = new Bucket(26, 40), others = new Bucket(3, 12), says = new Bucket(.5, 5), whispers = new Bucket(40, 80), bytes = new Bucket(24000, 48000); public int bad; public string home; /* NET-PVP 2: from where, as a number that means nothing after this run */
        public string Card() { return id + "|" + name + "|" + cls + "|" + sex + "|" + look; }
    }
    class Room { public string name; public readonly Foes foes = new Foes(); /* NET-FOES 1 */ public readonly Pvp pvp = new Pvp(); /* NET-PVP 1 */ public readonly Dictionary<int, Player> all = new Dictionary<int, Player>(); }

    public class Relay
    {
        static readonly System.Diagnostics.Stopwatch clock = System.Diagnostics.Stopwatch.StartNew(); public static long Now { get { return clock.ElapsedMilliseconds; } }
        readonly Settings set; readonly object gate = new object(); readonly Dictionary<string, Room> rooms = new Dictionary<string, Room>(); readonly Dictionary<string, int> lines = new Dictionary<string, int>(); readonly HashSet<string> shut = new HashSet<string>(); readonly byte[] salt = new byte[16]; TcpListener ear; volatile bool stop; int next = 1, open; long beat; public long In, Out, Refused; static readonly RandomNumberGenerator rng = RandomNumberGenerator.Create();
        public const int Keep = 15000, Silent = 20000;
        public Relay(Settings s) { set = s; rng.GetBytes(salt); Pvp.Out = Log; /* NET-PVP 3 */ }
        void Log(string s) { if (!set.Quiet) Console.WriteLine(DateTime.Now.ToString("HH:mm:ss") + "  " + s); }
        // addresses are only kept as a number that means nothing after this run, to count lines and to keep out who was sent away
        string Mark(string from) { using (var h = new HMACSHA256(salt)) return Convert.ToBase64String(h.ComputeHash(Encoding.UTF8.GetBytes(from ?? ""))).Substring(0, 12); }
        static string Token() { var b = new byte[18]; rng.GetBytes(b); return Convert.ToBase64String(b).Replace('+', '-').Replace('/', '_'); }
        public void Start() { ear = new TcpListener(set.Lan ? IPAddress.Any : IPAddress.Loopback, set.Port); ear.Start(64); new Thread(Accept) { IsBackground = true, Name = "door" }.Start(); new Thread(Beat) { IsBackground = true, Name = "beat" }.Start(); Log("Open on port " + set.Port + (set.Lan ? ", for the whole network" : ", for this computer only (a tunnel can pass it on)") + ". Up to " + set.MaxPlayers + " players in a room."); }
        public void Stop() { stop = true; try { ear.Stop(); } catch (Exception) { } lock (gate) foreach (var r in rooms.Values) foreach (var p in r.all.Values) if (p.line != null) { p.line.Say("E|closing|The server is closing. The game goes on, only without the others."); p.line.Close(); } Thread.Sleep(300); }
        string About() { lock (gate) { int n = 0; foreach (var r in rooms.Values) n += r.all.Count; return "Spire server. Playing now: " + n; } }

        void Accept()
        {
            while (!stop)
            {
                Socket s; try { s = ear.AcceptSocket(); } catch (Exception) { if (stop) return; Thread.Sleep(50); continue; }
                if (Interlocked.Increment(ref open) > set.MaxAll + 24) { Interlocked.Decrement(ref open); Refused++; try { s.Close(); } catch (Exception) { } continue; }
                new Thread(() => { try { Serve(s); } catch (Exception) { } finally { try { s.Close(); } catch (Exception) { } Interlocked.Decrement(ref open); } }, 256 * 1024) { IsBackground = true }.Start();
            }
        }

        void Serve(Socket s)
        {
            var line = new Line(s); if (!line.Greet(set, About)) return; string mark = Mark(line.From); bool over; lock (gate) { int n; lines.TryGetValue(mark, out n); over = n >= set.PerAddress || shut.Contains(mark); lines[mark] = n + 1; }
            var w = new Thread(line.Writer, 128 * 1024) { IsBackground = true }; w.Start(); Player p = null; Room r = null;
            try
            {
                if (over) { Refused++; No(line, "busy", "The server does not take more players from here right now."); return; }
                string hello = line.Hear(); if (hello == null) return; var q = hello.Split('|'); int proto;
                if (q.Length < 8 || q[0] != "H" || !int.TryParse(q[1], out proto) || !Words.Version(q[2]) || !Words.Room(q[3])) { Refused++; No(line, "bad", "The server did not understand the game."); return; }
                if (proto != Words.Proto) { Refused++; No(line, "version", proto < Words.Proto ? "Your game is older than the server. Start it from the launcher to update." : "The server is older than your game."); return; }
                string cls = q[5], sex = q[6] == "f" ? "f" : "m", look = Words.Look(q[7]), name = Words.Name(q[4]), token = q.Length > 8 ? q[8] : ""; if (!Words.Class(cls) || look == null) { Refused++; No(line, "bad", "The server did not understand the figure."); return; }
                lock (gate)
                {
                    if (!rooms.TryGetValue(q[3], out r)) { if (rooms.Count >= set.MaxRooms) { Refused++; No(line, "full", "The server is full."); return; } rooms[q[3]] = r = new Room { name = q[3] }; }
                    if (token.Length == 24) foreach (var o in r.all.Values) if (Same(o.token, token)) { p = o; break; }
                    bool back = p != null; if (!back) { int total = 0; foreach (var x in rooms.Values) total += x.all.Count; if (r.all.Count >= set.MaxPlayers || total >= set.MaxAll) { Refused++; No(line, "full", "The server is full. It tries again by itself."); if (r.all.Count == 0) rooms.Remove(r.name); return; } p = new Player { id = next++, token = Token() }; r.all[p.id] = p; }
                    else if (p.line != null) { p.line.Close(); }
                    p.line = line; p.home = mark; /* NET-PVP 4 */ p.lostAt = 0; p.heard = Now; p.snap = null; p.fresh = false; Dress(r, p, name, cls, sex, look);
                    line.Say("W|" + p.id + "|" + p.token + "|" + set.Tick + "|" + set.MaxPlayers + "|" + p.name + "|" + SpireRules.PvpRule.Welcome /* NET-PVP 5: an older game reads over it */); foreach (var o in r.all.Values) if (o != p) line.Say("J|" + o.Card() + "|1"); Tell(r, (back ? "I|" : "J|") + p.Card() + (back ? "" : "|0"), p);
                    Log(p.name + (back ? " is back" : " came in") + " (" + r.name + ", " + r.all.Count + " here)");
                }
                string m; while ((m = line.Hear()) != null) { Interlocked.Add(ref In, m.Length); if (!Take(r, p, m)) break; }
            }
            catch (IOException) { } catch (ObjectDisposedException) { } catch (SocketException) { }
            finally
            {
                lock (gate) { int n; if (lines.TryGetValue(mark, out n)) { if (n <= 1) lines.Remove(mark); else lines[mark] = n - 1; } if (p != null && p.line == line) { p.line = null; p.lostAt = Now; } } line.Close(); w.Join(1500); line.Drop();
            }
        }
        static bool Same(string a, string b) { int d = a.Length ^ b.Length; for (int i = 0; i < a.Length && i < b.Length; i++) d |= a[i] ^ b[i]; return d == 0; }
        static void No(Line l, string code, string text) { l.Say("E|" + code + "|" + text); }
        // a name is given once: the second Dalton is Dalton 2
        void Dress(Room r, Player p, string name, string cls, string sex, string look)
        {
            if (name == "") name = "Wanderer"; string n = name; for (int k = 2; ; k++) { bool taken = false; foreach (var o in r.all.Values) if (o != p && string.Equals(o.name, n, StringComparison.OrdinalIgnoreCase)) taken = true; if (!taken) break; string e = " " + k; n = (name.Length + e.Length > Words.NameMax ? name.Substring(0, Words.NameMax - e.Length).TrimEnd() : name) + e; } p.name = n; p.cls = cls; p.sex = sex; p.look = look;
        }
        void Tell(Room r, string s, Player but) { foreach (var o in r.all.Values) if (o != but && o.line != null) o.line.Say(s); }

        // one message of a player. false: enough of this one
        bool Take(Room r, Player p, string m)
        {
            lock (gate)
            {
                if (p.line == null) return false; p.heard = Now; if (!p.bytes.Take(m.Length + 8)) { if (++p.bad > 200) { Kick(p, "Too much at once."); return false; } return true; }
                bool ok = m.Length > 1 && m[1] == '|'; string rest = ok ? m.Substring(2) : ""; switch (ok ? m[0] : ' ')
                {
                    case 'S': if (!p.snaps.Take()) { p.bad++; break; } int pl, x, z; string s = Words.Snap(rest, out pl, out x, out z); if (s == null) { p.bad += 5; break; } p.snap = s; p.place = pl; p.x = x; p.z = z; p.fresh = true; p.stamp++; if (p.bad > 0 && p.stamp % 40 == 0) p.bad--; break;
                    case 'P': if (!p.others.Take()) { p.bad++; break; } if (rest.Length > 16) { p.bad += 5; break; } foreach (char c in rest) if (c < '0' || c > '9') rest = "0"; p.line.Say("p|" + rest); break;
                    case 'I': { if (!p.others.Take(2)) { p.bad++; break; } var q = rest.Split('|'); string lk = q.Length == 4 ? Words.Look(q[3]) : null; if (lk == null || !Words.Class(q[1])) { p.bad += 5; break; } Dress(r, p, Words.Name(q[0]), q[1], q[2] == "f" ? "f" : "m", lk); Tell(r, "I|" + p.Card(), null); break; }
                    case 'C': { if (!p.says.Take()) { p.line.Say("E|slow|A little slower, please."); p.bad++; break; } string t = Words.Say(rest); if (t != "") Tell(r, "C|" + p.id + "|" + t, null); break; }
                    // a word of the game itself for one player alone (duels, pets): passed on as it is, without what cannot be seen
                    case 'D': { if (!p.whispers.Take()) { p.bad++; break; } int k = rest.IndexOf('|'), id; Player o; if (k < 1 || k > 9 || rest.Length > 1800 || !int.TryParse(rest.Substring(0, k), NumberStyles.None, CultureInfo.InvariantCulture, out id)) { p.bad += 5; break; } if (id != p.id && r.all.TryGetValue(id, out o) && o.line != null) o.line.Say("D|" + p.id + "|" + Words.Plain(rest.Substring(k + 1))); break; }
                    case 'F': r.foes.Take(r, p, rest); break; // NET-FOES 2: shared enemies (NetFoesServer.cs)
                    case 'V': r.pvp.Take(r, p, rest); break; // NET-PVP 6: players fighting players (NetPvpServer.cs)
                    default: p.bad += 10; break;
                }
                if (p.bad > 200) { Kick(p, "The server did not understand your game any more."); return false; } return true;
            }
        }
        void Kick(Player p, string why) { Refused++; foreach (var r in rooms.Values) if (r.all.ContainsKey(p.id)) { r.foes.Gone(r, p.id); /* NET-FOES 5 */ r.pvp.Gone(r, p); /* NET-PVP 7 */ } if (p.line != null) { p.line.Say("E|out|" + why); p.line.Close(); } p.line = null; p.lostAt = Now - Keep; Log(p.name + " was sent away"); }

        // twenty times a second: to each what is new about the others. Who is far away is told less often, who is in another place hardly at all
        void Beat()
        {
            var b = new StringBuilder(); long at = Now; while (!stop)
            {
                at += 1000 / set.Tick; long w = at - Now; if (w > 0) Thread.Sleep((int)w); else if (w < -1000) at = Now; beat++;
                lock (gate)
                {
                    List<string> empty = null; foreach (var r in rooms.Values)
                    {
                        List<Player> gone = null; foreach (var p in r.all.Values) { if (p.line != null && Now - p.heard > Silent) { p.line.Drop(); p.line = null; p.lostAt = Now; } if (p.line == null && Now - p.lostAt >= Keep) (gone ?? (gone = new List<Player>())).Add(p); }
                        if (gone != null) foreach (var p in gone) { r.all.Remove(p.id); r.foes.Gone(r, p.id); /* NET-FOES 3 */ r.pvp.Gone(r, p); /* NET-PVP 8 */ Tell(r, "L|" + p.id, null); Log(p.name + " left (" + r.name + ", " + r.all.Count + " here)"); } if (r.all.Count == 0) { (empty ?? (empty = new List<string>())).Add(r.name); continue; }
                        foreach (var me in r.all.Values)
                        {
                            if (me.line == null) continue; b.Length = 0; b.Append('A'); foreach (var o in r.all.Values)
                            {
                                if (o == me || o.snap == null) continue; int every = 1; if (o.place != me.place || o.place > 0 && o.place < 11) every = 20; /* the levels of the Spire are climbed alone; the city (0) and the arena (11, 12) are not */ else { long dx = (o.x - me.x) / 100, dz = (o.z - me.z) / 100, d = dx * dx + dz * dz; if (d > 150 * 150) every = 10; else if (d > 60 * 60) every = 4; }
                                if (every == 1 ? o.fresh : (beat + o.id) % every == 0) b.Append('|').Append(o.id).Append(',').Append(o.snap);
                            }
                            if (b.Length > 1) { me.line.Say(b.ToString(), true); Interlocked.Add(ref Out, b.Length); }
                        }
                        foreach (var p in r.all.Values) p.fresh = false; r.foes.Beat(r); /* NET-FOES 4 */ r.pvp.Beat(r); /* NET-PVP 9 */
                    }
                    if (empty != null) foreach (var n in empty) rooms.Remove(n);
                }
            }
        }

        public string Do(string cmd)
        {
            var q = (cmd ?? "").Trim().Split(new[] { ' ' }, 2); var o = new StringBuilder(); int id = 0; if (q.Length > 1) int.TryParse(q[1], out id); lock (gate) switch (q[0].ToLowerInvariant())
            {
                case "": return ""; case "list": foreach (var r in rooms.Values) foreach (var p in r.all.Values) o.AppendLine("  " + p.id + "  " + p.name + "  " + p.cls + "  " + r.name + (p.place > 0 ? "  level " + p.place : "") + (p.line == null ? "  (lost the line)" : "")); return o.Length == 0 ? "  Nobody is here." : o.ToString().TrimEnd();
                case "kick": case "ban": foreach (var r in rooms.Values) { Player p; if (r.all.TryGetValue(id, out p)) { if (q[0] == "ban" && p.line != null) shut.Add(Mark(p.line.From)); Kick(p, q[0] == "ban" ? "You cannot come back until the server starts anew." : "You were sent out."); return "  Done."; } } return "  No player has that number. Type list.";
                case "say": if (q.Length > 1) { string t = Words.Say(q[1]); foreach (var r in rooms.Values) Tell(r, "C|0|" + t, null); } return "  Said.";
                default: return "  list          who is here\n  say <words>   a word to everybody\n  kick <number> send somebody out\n  ban <number>  ... until the server starts anew\n  quit          close";
            }
        }
    }

    static class Program
    {
        static int Main(string[] a)
        {
            Settings s; try { s = Settings.Read(a); } catch (ArgumentException e) { Console.WriteLine(e.Message + "\nOptions: --port 7777  --players 16  --rooms 8  --all 64  --per-address 6  --public  --behind-proxy  --no-keys  --quiet"); return 2; }
            var r = new Relay(s); try { r.Start(); } catch (SocketException) { Console.WriteLine("Port " + s.Port + " is taken. Is the server already running?"); if (!s.NoKeys) Console.ReadLine(); return 1; }
            var end = new ManualResetEvent(false); Console.CancelKeyPress += (o, e) => { e.Cancel = true; end.Set(); }; AppDomain.CurrentDomain.ProcessExit += (o, e) => r.Stop();
            if (s.NoKeys) { end.WaitOne(); r.Stop(); return 0; } Console.WriteLine("Type help for what you can do here, quit to close."); string l; while ((l = Console.ReadLine()) != null) { if (l.Trim() == "quit") { r.Stop(); return 0; } var t = r.Do(l); if (t != "") Console.WriteLine(t); } end.WaitOne(); r.Stop(); return 0;
        }
    }
}
#endif
