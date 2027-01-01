// The servers of the browser game, used by this version too: accounts with e-mail and password, saves, and the channel in which players find each other (Supabase).
// Once two have found each other they speak directly, computer to computer (UDP). If their routers do not let them, their words go through the channel, more seldom.
// This file knows nothing of Unity. The key is the one every player's game carries; what somebody may see and write is decided by the server from who is logged in.
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Net.Sockets;
using System.Net.WebSockets;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace SpireTest
{
    /// a small reader and writer of JSON: numbers are double, lists List, objects Dictionary
    public static class Js
    {
        class Reader
        {
            readonly string s; int i; public Reader(string s) { this.s = s; }
            public object All() { var o = Value(0); Skip(); if (i != s.Length) throw new FormatException(); return o; }
            void Skip() { while (i < s.Length && char.IsWhiteSpace(s[i])) i++; } char Next() { Skip(); return s[i]; } bool Eat(char c) { if (Next() != c) return false; i++; return true; }
            object Value(int deep)
            {
                if (deep > 32) throw new FormatException(); char c = Next(); if (c == '{') { i++; var d = new Dictionary<string, object>(); if (Eat('}')) return d; do { Skip(); var k = Text(); if (!Eat(':')) throw new FormatException(); d[k] = Value(deep + 1); } while (Eat(',')); if (!Eat('}')) throw new FormatException(); return d; }
                if (c == '[') { i++; var l = new List<object>(); if (Eat(']')) return l; do l.Add(Value(deep + 1)); while (Eat(',')); if (!Eat(']')) throw new FormatException(); return l; } if (c == '"') return Text(); foreach (var q in new[] { "true", "false", "null" }) if (string.CompareOrdinal(s, i, q, 0, q.Length) == 0) { i += q.Length; return q == "null" ? null : (object)(q == "true"); }
                int a = i; while (i < s.Length && "+-0123456789.eE".IndexOf(s[i]) >= 0) i++; return double.Parse(s.Substring(a, i - a), NumberStyles.Float, CultureInfo.InvariantCulture);
            }
            string Text()
            {
                if (s[i++] != '"') throw new FormatException(); var b = new StringBuilder(); while (s[i] != '"') { char c = s[i++]; if (c == '\\') { c = s[i++]; switch (c) { case 'n': c = '\n'; break; case 't': c = '\t'; break; case 'r': c = '\r'; break; case 'b': case 'f': c = ' '; break; case 'u': c = (char)int.Parse(s.Substring(i, 4), NumberStyles.HexNumber, CultureInfo.InvariantCulture); i += 4; break; } } b.Append(c); }
                i++; return b.ToString();
            }
        }
        /// null when it is no JSON
        public static object Read(string s) { try { return s == null ? null : new Reader(s).All(); } catch (Exception) { return null; } }
        public static object Get(object o, string k) { var d = o as Dictionary<string, object>; object v; return d != null && d.TryGetValue(k, out v) ? v : null; }
        public static string Str(object o, string k) { return Get(o, k) as string ?? ""; }
        public static double Num(object o, string k, double no = 0) { var v = Get(o, k); return v is double ? (double)v : no; }
        public static string Q(string s) { var b = new StringBuilder("\""); foreach (char c in s ?? "") if (c == '"' || c == '\\') b.Append('\\').Append(c); else if (c < ' ' || c == '\u2028' || c == '\u2029') b.Append("\\u").Append(((int)c).ToString("x4")); else b.Append(c); return b.Append('"').ToString(); }
    }

    /// who is logged in, and what the server keeps for him
    public class CloudUser
    {
        public class Oops : Exception { public readonly string Code; public Oops(string c, string m) : base(m) { Code = c; } }
        static readonly Dictionary<string, string> words = new Dictionary<string, string> { { "invalid_credentials", "E-mail or password is wrong." }, { "email_not_confirmed", "Open the link in the e-mail we sent you first, then log in." }, { "user_already_exists", "There is an account with this e-mail already. Log in instead." }, { "email_exists", "There is an account with this e-mail already. Log in instead." }, { "weak_password", "Choose a longer password, at least 8 characters." }, { "over_email_send_rate_limit", "Too many new accounts at the moment. Try again in an hour." }, { "over_request_rate_limit", "Too many tries. Wait a few minutes." }, { "email_address_invalid", "That e-mail address does not work." }, { "validation_failed", "That e-mail address does not work." }, { "signup_disabled", "New accounts are closed at the moment." } };
        public readonly string Url, Key; readonly HttpClient web = new HttpClient { Timeout = TimeSpan.FromSeconds(20) }; string access = "", refresh = ""; DateTime until; readonly SemaphoreSlim one = new SemaphoreSlim(1, 1);
        public string Id { get; private set; } = ""; public string Mail { get; private set; } = ""; public bool On { get { return Id != "" && refresh != ""; } } public string Refresh { get { return refresh; } } public event Action Changed;
        /// the server only keeps saves of a game that says how new it is. The browser counts from 1, Unity from 100000. Without this every save of this game was refused until 1 January
        public const string Mark = "100000"; // WEAPON
        public CloudUser(string url, string key) { Url = url.TrimEnd('/'); Key = key; }
        async Task<object> Ask(HttpMethod how, string path, string body, bool mine, string prefer = null)
        {
            var q = new HttpRequestMessage(how, Url + path); q.Headers.TryAddWithoutValidation("apikey", Key); q.Headers.TryAddWithoutValidation("x-spire-v", Mark); /* WEAPON */ if (mine) q.Headers.TryAddWithoutValidation("authorization", "Bearer " + await Token().ConfigureAwait(false)); if (prefer != null) q.Headers.TryAddWithoutValidation("prefer", prefer); if (body != null) q.Content = new StringContent(body, Encoding.UTF8, "application/json");
            HttpResponseMessage r; try { r = await web.SendAsync(q).ConfigureAwait(false); } catch (Exception) { throw new Oops("offline", "The server does not answer. Is the internet there?"); }
            using (r) { string t = await r.Content.ReadAsStringAsync().ConfigureAwait(false); var o = t == "" ? null : Js.Read(t); if (r.IsSuccessStatusCode) return o; string c = Js.Str(o, "error_code"); if (c == "") c = Js.Str(o, "code"); string w; throw new Oops(c == "" ? "http" + (int)r.StatusCode : c, words.TryGetValue(c, out w) ? w : "The server said no (" + (int)r.StatusCode + ")."); }
        }
        bool Take(object r) { string a = Js.Str(r, "access_token"), f = Js.Str(r, "refresh_token"); var u = Js.Get(r, "user"); if (a == "" || f == "" || Js.Str(u, "id") == "") return false; access = a; refresh = f; until = DateTime.UtcNow.AddSeconds(Math.Max(60, Js.Num(r, "expires_in", 3600)) - 60); Id = Js.Str(u, "id"); Mail = Js.Str(u, "email"); Changed?.Invoke(); return true; }
        /// true: in. false: a new account waits for the link in the e-mail
        public async Task<bool> Enter(string mail, string password, bool fresh) { return Take(await Ask(HttpMethod.Post, fresh ? "/auth/v1/signup" : "/auth/v1/token?grant_type=password", "{\"email\":" + Js.Q(mail) + ",\"password\":" + Js.Q(password) + "}", false).ConfigureAwait(false)); }
        /// with what was kept from the last time
        public async Task<bool> Again(string kept) { try { return Take(await Ask(HttpMethod.Post, "/auth/v1/token?grant_type=refresh_token", "{\"refresh_token\":" + Js.Q(kept) + "}", false).ConfigureAwait(false)); } catch (Oops e) { if (e.Code == "offline") throw; return false; } }
        public async Task<string> Token() { await one.WaitAsync().ConfigureAwait(false); try { if (DateTime.UtcNow < until) return access; if (refresh == "" || !await Again(refresh).ConfigureAwait(false)) throw new Oops("out", "Log in again."); return access; } finally { one.Release(); } }
        public async Task Leave() { var t = access; Id = Mail = access = refresh = ""; Changed?.Invoke(); if (t == "") return; var q = new HttpRequestMessage(HttpMethod.Post, Url + "/auth/v1/logout?scope=local"); q.Headers.TryAddWithoutValidation("apikey", Key); q.Headers.TryAddWithoutValidation("authorization", "Bearer " + t); try { using (await web.SendAsync(q).ConfigureAwait(false)) { } } catch (Exception) { } }
        /// one of the things kept for him, or null
        public async Task<object> Load(string k) { var r = await Ask(HttpMethod.Get, "/rest/v1/saves?select=v&user_id=eq." + Id + "&k=eq." + Uri.EscapeDataString(k), null, true).ConfigureAwait(false) as List<object>; if (r == null) throw new Oops("bad", "The server did not answer properly."); return r.Count == 0 ? null : Js.Get(r[0], "v"); }
        /// v is JSON. This version writes only under names of its own that begin with "unity": what the browser game keeps stays as it is
        public Task Keep(string k, string v) { if (!k.StartsWith("unity")) throw new ArgumentException("k"); return Ask(HttpMethod.Post, "/rest/v1/saves?on_conflict=user_id,k", "{\"user_id\":" + Js.Q(Id) + ",\"k\":" + Js.Q(k) + ",\"v\":" + v + "}", true, "resolution=merge-duplicates,return=minimal"); }
    }

    /// a way to call out to everybody who plays: small words, seldom
    public interface IBus : IDisposable { bool On { get; } bool Dead { get; } string Why { get; } void Cast(string name, string json); event Action<string, object> Heard; }

    /// a channel of its own on the servers of the browser game. The closed one there ("world") lets nobody in, whoever is logged in, so this one is open:
    /// only who is there and how to reach him is said in it, everything between two players carries their seal
    public class CloudBus : IBus
    {
        readonly ClientWebSocket ws = new ClientWebSocket(); readonly CancellationTokenSource stop = new CancellationTokenSource(); readonly SemaphoreSlim one = new SemaphoreSlim(1, 1); int n = 1; public bool On { get; private set; } public bool Dead { get; private set; } public string Why { get; private set; } = ""; public event Action<string, object> Heard; const string Topic = "realtime:spire-unity";
        public CloudBus(CloudUser u) { Task.Run(() => Run(u.Url, u.Key, u.Token)); } public CloudBus(string url, string key, Func<Task<string>> token) { Task.Run(() => Run(url, key, token)); }
        async Task Put(string s) { await one.WaitAsync(stop.Token).ConfigureAwait(false); try { await ws.SendAsync(new ArraySegment<byte>(Encoding.UTF8.GetBytes(s)), WebSocketMessageType.Text, true, stop.Token).ConfigureAwait(false); } finally { one.Release(); } }
        string Msg(string ev, string payload, string topic = Topic, bool join = true, int no = 0) { return "{\"topic\":\"" + topic + "\",\"event\":\"" + ev + "\",\"payload\":" + payload + ",\"ref\":\"" + (no > 0 ? no : Interlocked.Increment(ref n)) + "\",\"join_ref\":" + (join ? "\"1\"" : "null") + "}"; }
        public void Cast(string name, string json) { if (!On || Dead) return; var s = Msg("broadcast", "{\"type\":\"broadcast\",\"event\":" + Js.Q(name) + ",\"payload\":" + json + "}"); Task.Run(async () => { try { await Put(s).ConfigureAwait(false); } catch (Exception) { } }); }
        async Task Run(string url, string key, Func<Task<string>> token)
        {
            try
            {
                string t = await token().ConfigureAwait(false); using (var late = CancellationTokenSource.CreateLinkedTokenSource(stop.Token)) { late.CancelAfter(15000); await ws.ConnectAsync(new Uri("ws" + url.Substring(4) + "/realtime/v1/websocket?vsn=1.0.0&apikey=" + Uri.EscapeDataString(key)), late.Token).ConfigureAwait(false); }
                await Put(Msg("phx_join", "{\"config\":{\"broadcast\":{\"ack\":false,\"self\":false},\"presence\":{\"enabled\":false,\"key\":\"\"},\"postgres_changes\":[],\"private\":false}" + (t == "" ? "" : ",\"access_token\":" + Js.Q(t)) + "}", Topic, true, 1)).ConfigureAwait(false);
                var beat = Task.Run(async () => { try { for (int i = 0; ; i++) { await Task.Delay(24000, stop.Token).ConfigureAwait(false); await Put(Msg("heartbeat", "{}", "phoenix", false)).ConfigureAwait(false); var now = await token().ConfigureAwait(false); if (now != t) { t = now; await Put(Msg("access_token", "{\"access_token\":" + Js.Q(t) + "}")).ConfigureAwait(false); } } } catch (Exception) { stop.Cancel(); } });
                var b = new byte[16384]; var all = new MemoryStream(); while (!stop.IsCancellationRequested) { var r = await ws.ReceiveAsync(new ArraySegment<byte>(b), stop.Token).ConfigureAwait(false); if (r.MessageType == WebSocketMessageType.Close) break; all.Write(b, 0, r.Count); if (all.Length > 262144) break; if (!r.EndOfMessage) continue; var m = Js.Read(Encoding.UTF8.GetString(all.ToArray())); all.SetLength(0); if (m == null) continue; string ev = Js.Str(m, "event"); var p = Js.Get(m, "payload"); if (ev == "phx_reply" && Js.Str(m, "ref") == "1") { if (Js.Str(p, "status") == "ok") On = true; else { Why = "The server did not let you to the others: " + Js.Str(Js.Get(p, "response"), "reason"); break; } } else if (ev == "broadcast") { try { Heard?.Invoke(Js.Str(p, "event"), Js.Get(p, "payload")); } catch (Exception) { } } else if ((ev == "phx_close" || ev == "phx_error") && Js.Str(m, "topic") == Topic) break; }
            }
            catch (CloudUser.Oops e) { Why = e.Message; } catch (Exception e) { if (!On && Why == "") Why = "No way to the others: " + e.GetBaseException().Message; }
            On = false; Dead = true; stop.Cancel(); try { ws.Dispose(); } catch (Exception) { }
        }
        public void Dispose() { stop.Cancel(); }
    }

    /// speaks the words of the little server (NetServer.cs) to NetRoom, but there is none: everybody tells everybody else
    public class PeerLine : ILine
    {
        public ConcurrentQueue<string> In { get; } = new ConcurrentQueue<string>(); public bool Dead { get { return dead || bus.Dead; } } public string Why { get { return bus.Why; } }
        public const int Most = 24; readonly IBus bus; readonly string me; readonly byte[] key = new byte[16]; readonly Socket udp; volatile bool dead; readonly object gate = new object(); string card = "", show; readonly Dictionary<string, Other> others = new Dictionary<string, Other>(); int next = 2; bool greeted; double helloAt = -1e9, stunAt = -1e9, soon = 1e9; IPEndPoint seen; readonly List<string> homes = new List<string>(); static readonly Stopwatch clock = Stopwatch.StartNew(); static double Now { get { return clock.Elapsed.TotalMilliseconds; } }
        static readonly string[] Stuns = { "stun.l.google.com:19302", "stun.cloudflare.com:3478", "stun1.l.google.com:19302" }; readonly bool local; IPEndPoint[] stuns = new IPEndPoint[0]; public bool OnlyBus; // for tests
        class Other { public string name; public int id; public byte[] mac; public List<IPEndPoint> at = new List<IPEndPoint>(); public IPEndPoint way; public double born, heard, punch = -1e9, sent = -1e9, relay = -1e9, cardAt; public uint outN, inN, relN, gotN, showN; public readonly SortedDictionary<uint, byte[]> wait = new SortedDictionary<uint, byte[]>(); public readonly SortedDictionary<uint, string> early = new SortedDictionary<uint, string>(); public bool here; public double resend; public bool Straight { get { return way != null; } } public double wayAt; }
        public PeerLine(IBus bus, bool local = false)
        {
            this.bus = bus; this.local = local; using (var r = RandomNumberGenerator.Create()) { r.GetBytes(key); var b = new byte[9]; r.GetBytes(b); me = string.Concat(b.Select(v => "0123456789abcdefghijklmnopqrstuv"[v & 31])) + "u"; }
            udp = new Socket(AddressFamily.InterNetwork, SocketType.Dgram, ProtocolType.Udp); try { udp.IOControl(-1744830452, new byte[] { 0, 0, 0, 0 }, null); } catch (Exception) { } udp.Bind(new IPEndPoint(local ? IPAddress.Loopback : IPAddress.Any, 0)); int port = ((IPEndPoint)udp.LocalEndPoint).Port; if (local) homes.Add("127.0.0.1:" + port); else Task.Run(() => { var L = new List<IPEndPoint>(); foreach (var s in Stuns) try { var q = s.Split(':'); foreach (var a in Dns.GetHostAddresses(q[0])) if (a.AddressFamily == AddressFamily.InterNetwork) { L.Add(new IPEndPoint(a, int.Parse(q[1]))); break; } } catch (Exception) { } stuns = L.ToArray(); try { foreach (var a in Dns.GetHostAddresses(Dns.GetHostName())) if (a.AddressFamily == AddressFamily.InterNetwork && !IPAddress.IsLoopback(a)) lock (gate) if (homes.Count < 3) homes.Add(a + ":" + port); } catch (Exception) { } });
            bus.Heard += Bus; new Thread(Loop) { IsBackground = true, Name = "Spire players" }.Start();
        }

        // ---- from the game ----
        public void Send(string s)
        {
            if (s.Length < 2) return; lock (gate) switch (s[0])
            {
                case 'H': { var q = s.Split(new[] { '|' }, 5); int c = q[4].LastIndexOf('|'); card = q[4].Substring(0, c); break; }
                case 'I': card = s.Substring(2); foreach (var o in others.Values) if (o.here) Firm(o, "I" + card); break;
                case 'C': { In.Enqueue("C|1|" + s.Substring(2)); foreach (var o in others.Values) if (o.here) Firm(o, "C" + s.Substring(2)); break; }
                // a word for one alone: D|whom|what
                case 'D': { var q = s.Split(new[] { '|' }, 3); int id; if (int.TryParse(q[1], out id)) foreach (var o in others.Values) if (o.id == id && o.here) Firm(o, "D" + q[2]); break; }
                case 'P': In.Enqueue("p|" + s.Substring(2)); break;
            }
        }
        public void Show(string s) { lock (gate) { show = s.Substring(2); foreach (var o in others.Values) o.showN++; } }

        // ---- the channel: who is there and how to reach him ----
        string Hello() { var a = new List<string>(homes); if (seen != null) a.Insert(0, seen.ToString()); return "{\"i\":\"" + me + "\",\"k\":\"" + Convert.ToBase64String(key) + "\",\"p\":" + NetRoom.Proto + ",\"a\":[" + string.Join(",", a.Distinct().Take(4).Select(Js.Q)) + "]}"; }
        static bool Name(string s) { return s.Length == 10 && s.All(c => c >= '0' && c <= '9' || c >= 'a' && c <= 'v'); }
        void Bus(string ev, object p)
        {
            if (dead || p == null) return; string i = Js.Str(p, "i"); if (!Name(i) || i == me) return; if (ev == "uhi") lock (gate)
                {
                    if ((int)Js.Num(p, "p") != NetRoom.Proto) return; byte[] k; try { k = Convert.FromBase64String(Js.Str(p, "k")); } catch (FormatException) { return; } if (k.Length != 16) return; Other o; double now = Now; if (!others.TryGetValue(i, out o)) { if (others.Count >= Most) return; others[i] = o = new Other { name = i, id = next++, born = now, cardAt = -1e9 }; soon = Math.Min(soon, now + 150); }
                    byte[] a = string.CompareOrdinal(me, i) < 0 ? key : k, b = a == key ? k : key; using (var h = SHA256.Create()) o.mac = h.ComputeHash(a.Concat(b).ToArray()); o.heard = now; o.at.Clear(); var L = Js.Get(p, "a") as List<object>; if (L != null) foreach (var q in L.Take(4)) { var e = End(q as string); if (e != null) o.at.Add(e); }
                }
            else if (ev == "uto" && Js.Str(p, "to") == me) lock (gate) { Other o; if (!others.TryGetValue(i, out o)) return; o.heard = Now; byte[] d; try { d = Convert.FromBase64String(Js.Str(p, "d")); } catch (FormatException) { return; } Packet(d, null); }
            else if (ev == "ubye") lock (gate) Gone(i);
        }
        static IPEndPoint End(string s) { if (s == null) return null; int c = s.LastIndexOf(':'); IPAddress a; int p; if (c < 0 || !IPAddress.TryParse(s.Substring(0, c), out a) || a.AddressFamily != AddressFamily.InterNetwork || !int.TryParse(s.Substring(c + 1), out p) || p < 1024 || p > 65535) return null; var b = a.GetAddressBytes(); return b[0] == 0 || b[0] >= 224 ? null : new IPEndPoint(a, p); }
        void Gone(string i) { Other o; if (!others.TryGetValue(i, out o)) return; others.Remove(i); if (o.here) In.Enqueue("L|" + o.id); }

        // ---- packets: SPU1, whose, kind, number, words, a seal of eight bytes. Kinds: 0 here I am, 1 how I stand, 2 a word that must arrive, 3 it did ----
        static readonly byte[] Magic = Encoding.ASCII.GetBytes("SPU1");
        byte[] Pack(Other o, byte kind, uint no, byte[] body) { var b = new byte[4 + 10 + 1 + 4 + body.Length + 8]; Magic.CopyTo(b, 0); Encoding.ASCII.GetBytes(me).CopyTo(b, 4); b[14] = kind; BitConverter.GetBytes(no).CopyTo(b, 15); body.CopyTo(b, 19); using (var h = new HMACSHA256(o.mac)) Array.Copy(h.ComputeHash(b, 0, b.Length - 8), 0, b, b.Length - 8, 8); return b; }
        void Firm(Other o, string s) { if (o.wait.Count > 60) return; o.wait[++o.relN] = Pack(o, 2, o.relN, Encoding.UTF8.GetBytes(s)); o.resend = 0; }
        void Out(Other o, byte[] b, bool must) { if (o.Straight) { try { udp.SendTo(b, o.way); } catch (SocketException) { } } else if (must) bus.Cast("uto", "{\"i\":\"" + me + "\",\"to\":\"" + o.name + "\",\"d\":\"" + Convert.ToBase64String(b) + "\"}"); }
        void Packet(byte[] b, IPEndPoint from)
        {
            if (b.Length < 27 || b.Length > 4000) return; for (int i = 0; i < 4; i++) if (b[i] != Magic[i]) return; Other o; if (!others.TryGetValue(Encoding.ASCII.GetString(b, 4, 10), out o) || o.mac == null) return; using (var h = new HMACSHA256(o.mac)) { var s = h.ComputeHash(b, 0, b.Length - 8); int d = 0; for (int i = 0; i < 8; i++) d |= s[i] ^ b[b.Length - 8 + i]; if (d != 0) return; }
            double now = Now; o.heard = now; uint no = BitConverter.ToUInt32(b, 15); string w = Encoding.UTF8.GetString(b, 19, b.Length - 27); if (from != null && !OnlyBus) { if (!o.Straight || !o.way.Equals(from) && now - o.wayAt > 3000) o.way = from; if (o.way.Equals(from)) o.wayAt = now; }
            switch (b[14])
            {
                case 0: if (from != null && w == "?") try { udp.SendTo(Pack(o, 0, 0, Encoding.ASCII.GetBytes("!")), from); } catch (SocketException) { } break;
                case 1: if (no > o.inN) { o.inN = no; if (o.here) In.Enqueue("A|" + o.id + "," + w); } break;
                case 2: { Out(o, Pack(o, 3, no, new byte[0]), true); if (no <= o.gotN || no > o.gotN + 80) break; o.early[no] = w; string q; while (o.early.TryGetValue(o.gotN + 1, out q)) { o.early.Remove(++o.gotN); Word(o, q); } break; }
                case 3: o.wait.Remove(no); break;
            }
        }
        void Word(Other o, string w)
        {
            if (w.Length < 1) return; string s = w.Substring(1); switch (w[0]) { case 'I': if (s.Length < 900 && s.Split('|').Length == 4) { In.Enqueue((o.here ? "I|" : "J|") + o.id + "|" + s); o.here = true; } break; case 'C': if (o.here && s.Length < 400) In.Enqueue("C|" + o.id + "|" + s.Replace('|', '/')); break; case 'D': if (o.here && s.Length < 1200) In.Enqueue("D|" + o.id + "|" + s); break; }
        }

        void Loop()
        {
            var b = new byte[4096]; EndPoint e = new IPEndPoint(IPAddress.Any, 0); while (!dead)
            {
                try { if (udp.Poll(12000, SelectMode.SelectRead)) for (int i = 0; i < 200 && udp.Available > 0; i++) { int n; try { n = udp.ReceiveFrom(b, ref e); } catch (SocketException) { continue; } var c = new byte[n]; Array.Copy(b, c, n); lock (gate) { if (n >= 20 && (c[0] & 0xC0) == 0 && c[4] == 0x21 && c[5] == 0x12) Stun(c); else Packet(c, (IPEndPoint)e); } } lock (gate) Step(Now); }
                catch (ObjectDisposedException) { break; } catch (Exception) { Thread.Sleep(20); }
            }
        }
        void Step(double now)
        {
            if (!local && now - stunAt > (seen == null ? 1500 : 15000)) { stunAt = now; var q = new byte[20]; q[1] = 1; q[4] = 0x21; q[5] = 0x12; q[6] = 0xA4; q[7] = 0x42; for (int i = 8; i < 20; i++) q[i] = key[i - 8]; foreach (var s in stuns) try { udp.SendTo(q, s); } catch (SocketException) { } }
            if (!bus.On) return; if (!greeted) { if (card == "" || !local && seen == null && now < 2500) return; greeted = true; In.Enqueue("W|1|x|0|" + (Most + 1) + "|" + card.Split('|')[0]); }
            if (now - helloAt > 12000 || now > soon) { helloAt = now; soon = 1e9; bus.Cast("uhi", Hello()); }
            foreach (var o in others.Values.ToArray())
            {
                if (now - o.heard > (o.Straight ? 9000 : 30000)) { if (o.Straight) { o.way = null; o.born = now; o.heard = now - 15000; continue; } Gone(o.name); continue; } if (o.mac == null) continue;
                // knock on every door until one opens, and keep it open
                if (now - o.punch > (o.Straight ? 2500 : now - o.born < 12000 ? 200 : 4000)) { o.punch = now; if (!OnlyBus) { var p = Pack(o, 0, 0, Encoding.ASCII.GetBytes("?")); if (o.Straight) Out(o, p, false); else foreach (var a in o.at) try { udp.SendTo(p, a); } catch (SocketException) { } } }
                bool open = o.Straight || now - o.born > 6000; if (open && o.cardAt < 0) { o.cardAt = now; Firm(o, "I" + card); }
                if (open && o.wait.Count > 0 && now - o.resend > (o.Straight ? 160 : 1500)) { o.resend = now; foreach (var w in o.wait.Values.Take(o.Straight ? 12 : 3).ToArray()) Out(o, w, true); }
                if (show != null && o.here && o.showN > 0 && now - o.sent > (o.Straight ? 40 : Math.Max(300, 100 * others.Count))) { o.sent = now; o.showN = 0; Out(o, Pack(o, 1, ++o.outN, Encoding.ASCII.GetBytes(show)), true); }
            }
        }
        void Stun(byte[] c) { for (int i = 0; i < 12; i++) if (c[8 + i] != key[i]) return; if (c[0] != 1 || c[1] != 1) return; for (int o = 20; o + 8 <= c.Length;) { int t = c[o] << 8 | c[o + 1], l = c[o + 2] << 8 | c[o + 3]; if (t == 0x20 && l >= 8 && o + 12 <= c.Length && c[o + 5] == 1) { int p = (c[o + 6] ^ 0x21) << 8 | c[o + 7] ^ 0x12; var a = new IPAddress(new[] { (byte)(c[o + 8] ^ 0x21), (byte)(c[o + 9] ^ 0x12), (byte)(c[o + 10] ^ 0xA4), (byte)(c[o + 11] ^ 0x42) }); var e = new IPEndPoint(a, p); if (seen == null || !seen.Equals(e)) { seen = e; soon = Math.Min(soon, Now + 100); } return; } o += 4 + (l + 3 & ~3); } }
        /// how many are reached straight, and how many through the channel
        public string How { get { lock (gate) { int a = 0, b = 0; foreach (var o in others.Values) if (o.here) { if (o.Straight) a++; else b++; } return a + " straight, " + b + " through the channel"; } } }
        public void Dispose() { if (dead) return; dead = true; bus.Heard -= Bus; bus.Cast("ubye", "{\"i\":\"" + me + "\"}"); var x = bus; Task.Delay(400).ContinueWith(_ => { x.Dispose(); try { udp.Close(); } catch (Exception) { } }); }
    }
}
