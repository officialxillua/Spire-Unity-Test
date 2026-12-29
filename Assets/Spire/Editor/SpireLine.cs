// Menu Spire > Check the line to the others: opens the channel in which the players find each other, step by step, and writes what the server says into Self-test/line.txt. Neither key nor login is written down.
using System;
using System.IO;
using System.Net.WebSockets;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using UnityEditor;
using UnityEngine;

namespace SpireTest
{
    public static class SpireLine
    {
        [Serializable] class Where { public string url, key; }
        const string Out = "Self-test/line.txt"; static readonly object gate = new object();
        static void Say(string s) { lock (gate) File.AppendAllText(Out, DateTime.Now.ToString("HH:mm:ss.fff ") + s + "\n"); }
        [MenuItem("Spire/Check the line to the others", priority = 27)]
        public static void Go()
        {
            Directory.CreateDirectory("Self-test"); File.WriteAllText(Out, ""); var w = JsonUtility.FromJson<Where>(File.ReadAllText("Assets/Spire/Resources/SpireData/server.json")); string url = w.url.TrimEnd('/'), key = w.key;
            Task.Run(async () => { await Try(url, key, true, false, "as the game does it, without a login"); await Try(url, key, true, true, "with presence, as the old launcher does it"); await Try(url, key, false, false, "an open channel"); Say("finished"); });
        }
        // two players who meet over the real server, with everything the game itself uses for it. Nobody has to be logged in
        [MenuItem("Spire/Two players over the real server", priority = 27)]
        public static void Two()
        {
            Directory.CreateDirectory("Self-test"); File.WriteAllText(Out, ""); var w = JsonUtility.FromJson<Where>(File.ReadAllText("Assets/Spire/Resources/SpireData/server.json")); string url = w.url.TrimEnd('/'), key = w.key;
            Task.Run(async () =>
            {
                foreach (bool bus in new[] { false, true })
                {
                    Say(bus ? "---- only through the channel" : "---- straight if it can be"); var R = new NetRoom[2]; var was = new NetState[2]; var got = new int[2]; var snap = new NetSnap(); var born = DateTime.UtcNow; bool talked = false; for (int i = 0; i < 2; i++) { int k = i; string n = i == 0 ? "Anna" : "Ben"; R[i] = new NetRoom(() => new PeerLine(new CloudBus(url, key, () => Task.FromResult(""))) { OnlyBus = bus }, n, "shield", i == 0, "1,2,3"); R[i].Came += p => Say(n + " sees " + p.name + " after " + (DateTime.UtcNow - born).TotalSeconds.ToString("0.0") + " s"); R[i].Spoke += (p, t) => { if (p != null) Say(n + " hears " + p.name + ": " + t); }; }
                    try
                    {
                        while ((DateTime.UtcNow - born).TotalSeconds < 24)
                        {
                            for (int i = 0; i < 2; i++) { R[i].Tick(); if (R[i].State != was[i]) { was[i] = R[i].State; Say((i == 0 ? "Anna " : "Ben ") + R[i].State + (R[i].Note != "" ? ", " + R[i].Note : "")); } snap.x = i * 10 + (float)(DateTime.UtcNow - born).TotalSeconds; R[i].Stand(snap); foreach (var p in R[i].Peers.Values) if (p.last != null) got[i]++; }
                            if (!talked && R[0].Peers.Count > 0 && R[1].Peers.Count > 0) { talked = true; R[0].Say("hello"); R[1].Say("hello back"); } await Task.Delay(33);
                        }
                        for (int i = 0; i < 2; i++) { string s = (i == 0 ? "Anna" : "Ben") + ": " + R[i].State + ", " + R[i].Peers.Count + " others, " + R[i].How; foreach (var p in R[i].Peers.Values) s += ", " + p.name + " stands at x " + (p.last == null ? "nowhere" : p.last.x.ToString("0.0")); Say(s); }
                    }
                    catch (Exception e) { Say(e.ToString()); }
                    R[0].Dispose(); R[1].Dispose(); await Task.Delay(1500);
                }
                Say("finished");
            });
        }
        // the same with the login the launcher keeps. Not while the game runs: both would use up the same login
        [MenuItem("Spire/Check the line with the saved login", priority = 27)]
        public static void Mine()
        {
            Directory.CreateDirectory("Self-test"); File.WriteAllText(Out, ""); if (System.Diagnostics.Process.GetProcessesByName("Spire").Length > 0) { Say("Spire is still open: close it first"); return; }
            var w = JsonUtility.FromJson<Where>(File.ReadAllText("Assets/Spire/Resources/SpireData/server.json")); const System.Reflection.BindingFlags F = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static; var C = typeof(Cloud); string book = (string)C.GetProperty("Book", F).GetValue(null); var kept = C.GetMethod("Kept", F).Invoke(null, null); string old = Js.Str(kept, "refresh"); if (old == "") { Say("no saved login"); return; } var turn = C.GetMethod("Turn", F); string url = w.url.TrimEnd('/'), key = w.key;
            Task.Run(async () =>
            {
                try
                {
                    var u = new CloudUser(url, key); if (!await u.Again(old)) { Say("the saved login is not taken any more"); return; }
                    var b = (byte[])turn.Invoke(null, new object[] { Encoding.UTF8.GetBytes("{\"refresh\":" + Js.Q(u.Refresh) + ",\"id\":" + Js.Q(u.Id) + ",\"mail\":" + Js.Q(u.Mail) + "}"), true }); File.WriteAllBytes(book, b); Say("logged in, and the new login is kept"); string t = await u.Token();
                    await Try(url, key, true, false, "as the game does it", t); await Try(url, key, true, true, "with presence, as the old launcher does it", t); Say("finished");
                }
                catch (Exception e) { Say(e.GetType().Name + ": " + e.Message); }
            });
        }
        static async Task Try(string url, string key, bool closed, bool presence, string what, string token = null)
        {
            Say("---- " + what); var stop = new CancellationTokenSource(20000); var ws = new ClientWebSocket();
            try
            {
                await ws.ConnectAsync(new Uri("ws" + url.Substring(4) + "/realtime/v1/websocket?vsn=1.0.0&apikey=" + Uri.EscapeDataString(key)), stop.Token).ConfigureAwait(false); Say("socket " + ws.State);
                string join = "{\"topic\":\"realtime:world\",\"event\":\"phx_join\",\"payload\":{\"config\":{\"broadcast\":{\"ack\":false,\"self\":false},\"presence\":{\"enabled\":" + (presence ? "true,\"key\":\"abc\"" : "false,\"key\":\"\"") + "},\"postgres_changes\":[],\"private\":" + (closed ? "true" : "false") + "}" + (token == null ? "" : ",\"access_token\":\"" + token + "\"") + "},\"ref\":\"1\",\"join_ref\":\"1\"}";
                await ws.SendAsync(new ArraySegment<byte>(Encoding.UTF8.GetBytes(join)), WebSocketMessageType.Text, true, stop.Token).ConfigureAwait(false); if (token != null) { string cast = "{\"topic\":\"realtime:world\",\"event\":\"broadcast\",\"payload\":{\"type\":\"broadcast\",\"event\":\"utest\",\"payload\":{}},\"ref\":\"2\",\"join_ref\":\"1\"}"; await Task.Delay(1500); await ws.SendAsync(new ArraySegment<byte>(Encoding.UTF8.GetBytes(cast)), WebSocketMessageType.Text, true, stop.Token).ConfigureAwait(false); } var b = new byte[65536]; var until = DateTime.UtcNow.AddSeconds(6);
                while (DateTime.UtcNow < until) { using (var few = CancellationTokenSource.CreateLinkedTokenSource(stop.Token)) { few.CancelAfter(6000); var r = await ws.ReceiveAsync(new ArraySegment<byte>(b), few.Token).ConfigureAwait(false); if (r.MessageType == WebSocketMessageType.Close) { Say("closed: " + r.CloseStatus + " " + r.CloseStatusDescription); break; } string m = Encoding.UTF8.GetString(b, 0, r.Count).Replace(key, "KEY").Replace(token ?? "-none-", "TOKEN"); Say(m.Length > 600 ? m.Substring(0, 600) : m); } }
            }
            catch (OperationCanceledException) { Say("nothing more came, socket " + ws.State); }
            catch (Exception e) { for (var x = e; x != null; x = x.InnerException) Say(x.GetType().Name + ": " + x.Message.Replace(key, "KEY").Replace(token ?? "-none-", "TOKEN").Replace(url.Substring(8), "HOST")); }
            finally { try { ws.Dispose(); } catch (Exception) { } }
        }
    }
}
