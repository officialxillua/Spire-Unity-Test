// Playing together, tried in the editor: a server on this computer and three others who walk, stand and talk. Pictures and a report in "Self-test/together". Menu Spire > Playing together.
#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace SpireTest
{
    public class NetTest : MonoBehaviour
    {
        public const string Flag = "Temp/spire-together"; const string Dir = "Self-test/together"; const int Port = 7790; static int errors, bad; static readonly HashSet<string> seen = new HashSet<string>();
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Begin() { if (!File.Exists(Flag) || Game.I == null) return; File.Delete(Flag); new GameObject("Playing together, test").AddComponent<NetTest>(); }
        static void Say(string s) { File.AppendAllText(Dir + "/report.txt", s + "\n"); } static void Check(string n, bool ok, string more = "") { if (!ok) bad++; Say((ok ? "ok    " : "FAIL  ") + n + (more == "" ? "" : "  (" + more + ")")); }
        static void Heard(string s, string stack, LogType t) { if (t == LogType.Log || t == LogType.Warning && !s.StartsWith("Spire")) return; errors++; if (seen.Count < 20 && seen.Add(s)) Say("ERROR " + s + "\n" + stack); }
        IEnumerator Shot(string n) { yield return new WaitForEndOfFrame(); var t = ScreenCapture.CaptureScreenshotAsTexture(); File.WriteAllBytes(Dir + "/" + n + ".jpg", t.EncodeToJPG(92)); Destroy(t); yield return null; }
        static SpireServer.Relay Serve() { var r = new SpireServer.Relay(new SpireServer.Settings { Port = Port, Quiet = true, PerAddress = 20 }); r.Start(); return r; }

        class Bot
        {
            public NetRoom room; public Way way; readonly NetSnap s = new NetSnap(); public Vector3 c; public float r, w, a, phase, next, speed; public string cls; public bool fem;
            public Bot(string name, string cls, bool fem, Vector3 c, float r, float w) { this.cls = cls; this.fem = fem; this.c = c; this.r = r; this.w = w; speed = Mathf.Abs(r * w); way = new Way(cls, fem); room = new NetRoom("ws://localhost:" + Port, "hub", "test", name, cls, fem, NetPlay.Pack(Looks.Fresh(cls, fem))); }
            public Vector3 At { get { return c + new Vector3(Mathf.Sin(a), 0, Mathf.Cos(a)) * r; } }
            public void Tick(float dt)
            {
                room.Tick(); a += w * dt; phase += speed * dt * (speed > .1f ? way.Cadence(speed) : 0) * 1.1f; next -= dt; if (next > 0) return; next = .05f; var p = At; s.place = 0; s.x = p.x; s.y = 0; s.z = p.z; s.speed = speed; s.hp = 100; s.yaw = speed > .1f ? a + Mathf.Sign(w) * Mathf.PI / 2 : Mathf.Atan2(Game.I.hero.pos.x - p.x, Game.I.hero.pos.z - p.z); Array.Copy(speed > .1f ? way.Run(phase, speed, true) : way.Ease(Time.time), s.pose, 29); room.Stand(s);
            }
        }
        readonly List<Bot> bots = new List<Bot>(); SpireServer.Relay relay; float frames, time;
        void Update() { foreach (var b in bots) b.Tick(Time.deltaTime); frames++; time += Time.unscaledDeltaTime; }
        IEnumerator For(float s) { float e = Time.realtimeSinceStartup + s; while (Time.realtimeSinceStartup < e) yield return null; }

        IEnumerator Start()
        {
            Directory.CreateDirectory(Dir); File.WriteAllText(Dir + "/report.txt", ""); errors = bad = 0; seen.Clear(); Application.logMessageReceived += Heard; Application.runInBackground = true; In.Robot = true; var G = Game.I; int cls = Array.FindIndex(DB.Classes, c => c.id == "dance"); if (cls >= 0) G.Choose(cls, true); G.ToCity(true); G.hero.pos = new Vector3(0, 0, -17); G.hero.a = Cam.Yaw = 0; Cam.Pitch = .13f; yield return For(1); frames = time = 0; yield return For(2); float alone = frames / time;
            relay = Serve(); NetPlay.Test = true; NetPlay.Begin("ws://localhost:" + Port, "hub"); Menus.Force = true; yield return For(.5f); var N = NetPlay.I; float from = Time.realtimeSinceStartup; while (Time.realtimeSinceStartup < from + 10 && (N.Room == null || N.Room.State != NetState.On)) yield return null; Say("      connected after " + (Time.realtimeSinceStartup - from).ToString("f1") + " s"); Check("connected", N.Room != null && N.Room.State == NetState.On);
            bots.Add(new Bot("Mira", "wizard", true, new Vector3(-1.9f, 0, -12.6f), 0, 0)); bots.Add(new Bot("Oskar", "shield", false, new Vector3(1.6f, 0, -10.5f), 2.4f, 2.1f)); bots.Add(new Bot("Fenn", "druid", false, new Vector3(2.9f, 0, -13.4f), 0, 0)); yield return For(4);
            Say("      note: " + (N.Room != null ? N.Room.State + " " + N.Room.Note : "no room") + " / " + bots[0].room.State + " " + bots[0].room.Note); Check("three others are known", N.Room.Peers.Count == 3, N.Room.Peers.Count + ""); int figures = 0; foreach (var b in bots) if (N.Where(b.room.Me) != null) figures++; Check("three others stand in the city", figures == 3, figures + "");
            bots[0].room.Say("Hello! So this is the square."); yield return For(.6f); bots[2].room.Say("Race you to the gate"); yield return For(.5f); yield return Shot("1_together");
            // how evenly the one who runs is seen
            var o = bots[1]; Vector3? last = null; float worst = 0, sum = 0; int n = 0, still = 0; float till = Time.realtimeSinceStartup + 5; while (Time.realtimeSinceStartup < till) { yield return null; var q = N.Where(o.room.Me); if (q == null) continue; if (last != null && Time.unscaledDeltaTime > 0) { float v = (q.Value - last.Value).magnitude / Time.unscaledDeltaTime; sum += v; n++; worst = Mathf.Max(worst, v); if (v < .5f) still++; } last = q; } float mean = sum / Mathf.Max(1, n);
            Check("the runner is seen running evenly", mean > o.speed * .85f && mean < o.speed * 1.15f && still < n * .03f, "says " + o.speed.ToString("f1") + " m/s, seen " + mean.ToString("f1") + ", still in " + still + " of " + n + " pictures"); yield return Shot("2_running");
            frames = time = 0; yield return For(2); Say("      pictures a second: alone " + alone.ToString("f0") + ", with three others " + (frames / time).ToString("f0") + ", delay " + N.Room.Ping.ToString("f0") + " ms");
            N.Room.Say("Good evening"); yield return For(.6f); yield return Shot("3_talking"); Menus.Open(Pg.People); yield return For(.6f); yield return Shot("5_who"); Menus.Close(); yield return For(.2f);
            // somebody leaves, the server falls away and comes back
            var fenn = bots[2]; bots.Remove(fenn); fenn.room.Dispose(); yield return For(17); Check("who leaves is gone", N.Room.Peers.Count == 2 && N.Where(fenn.room.Me) == null, N.Room.Peers.Count + ""); relay.Stop(); yield return For(2); Check("the server falls away, the game goes on", N.Room.State != NetState.On && G.hero != null); yield return Shot("4_alone_again");
            relay = Serve(); yield return For(12); Check("connected again by itself", N.Room.State == NetState.On, N.Room.State + ""); Check("the others too", N.Room.Peers.Count == 2, N.Room.Peers.Count + "");
            G.Enter(1); yield return For(2); Check("in the Spire nobody of the city is drawn", N.Where(bots[0].room.Me) == null); G.ToCity(); yield return For(2); Check("back in the city they are there again", N.Where(bots[0].room.Me) != null);
            foreach (var b in bots) b.room.Dispose(); bots.Clear(); DestroyImmediate(N.gameObject); relay.Stop(); NetPlay.Test = false; Menus.Force = false; yield return For(1); Say(bad == 0 && errors == 0 ? "All good." : bad + " failed, " + errors + " errors"); Application.logMessageReceived -= Heard; In.Robot = false; UnityEditor.EditorApplication.isPlaying = false;
        }
        void OnDestroy() { foreach (var b in bots) b.room.Dispose(); relay?.Stop(); NetPlay.Test = false; Application.logMessageReceived -= Heard; }
    }
}
#endif
