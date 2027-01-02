// Somebody to fight alone, from the developer menu (Anton, 31 December): the real server of the editor on this PC (NetServer.cs, NetPvpServer.cs), this game on it,
// and one more player who is played by these few lines. So everything goes the way it goes with a friend: the switch, the mark, the alert, the server's judging.
// how 1: he has the switch on and waits; mark him and he fights back. how 2: he marks you every now and then.
// PRICE: how 3: the server puts a price on YOUR head (step 3) and he waits. how 4: the same, and he comes for you as a hunter; when you fall he collects, out of your marks.
// The editor's server then counts every name as an address of its own, or he, who plays on this very PC, could not collect. Walk out of the gate first: in the city nobody is marked.
#if UNITY_EDITOR
using System;
using UnityEngine;
using SpireRules;

namespace SpireTest
{
    public class PvpStand : MonoBehaviour
    {
        const int Port = 7792; const string Cls = "blade"; public static int Trying { get; private set; } static PvpStand I;
        SpireServer.Relay relay; NetRoom room; PvpNet net; readonly NetSnap s = new NetSnap(); Way way; Vector3 at, home; bool placed, on; float hp = 100, next, blow, down, phase, speed, markIn = 4, yaw; bool gave; NetState was = NetState.Off; int me;
        public static void Try(int how)
        {
            if (!Dev.Allowed) return; if (how == Trying) how = 0; if (I) { Destroy(I.gameObject); I = null; SpireServer.Pvp.TryAll = false; SpireServer.Pvp.TryHome = null; /* PRICE */ NetPlay.Test = false; NetPlay.Usually(); } Trying = how; if (how == 0) return;
            I = new GameObject("Player to fight, stand-in").AddComponent<PvpStand>(); Hud.Note(how == 1 ? "Outside the gate: turn the switch on (book, Players, Duels), look at him, press " + Pvp.KeyName : how == 2 ? "Outside the gate with the switch on: he marks you" : how == 3 ? "A price is put on your head. Outside the gate he can be marked, and so can you" : "A price is put on your head. Walk out of the gate: the hunter comes", 6);
        }
        void Start()
        {
            SpireServer.Pvp.TryAll = true; /* Floor One fights on this editor's own server only: to try it out */ if (Trying >= 3) SpireServer.Pvp.TryHome = (n, h) => n; /* PRICE */ try { relay = new SpireServer.Relay(new SpireServer.Settings { Port = Port, Quiet = true, PerAddress = 20 }); relay.Start(); } catch (Exception) { Hud.Note("The port of the stand-in's server is taken", 3); relay = null; }
            NetPlay.Test = true; NetPlay.Begin("ws://localhost:" + Port, "hub"); way = new Way(Cls, false); room = new NetRoom("ws://localhost:" + Port, "hub", "test", "Stand-in", Cls, false, NetPlay.Pack(Looks.Fresh(Cls, false))); net = new PvpNet(room.Word) { Want = true }; room.Versus += m => net.Heard(m, NetRoom.Now);
        }
        void OnDestroy() { if (room != null) room.Dispose(); if (relay != null) relay.Stop(); }
        void Update()
        {
            var P = Game.I ? Game.I.hero : null; if (P == null || room == null) return; float dt = Mathf.Min(Time.deltaTime, .1f); room.Tick();
            if (room.State != was) { was = room.State; if (was == NetState.On) { net.Begin(room.Knows, room.Me == me, room.Me); me = room.Me; } else net.Lost(); }
            if (room.State != NetState.On) return; net.Level = P.level; net.Tick(NetRoom.Now); int him = NetPlay.Live != null ? NetPlay.Live.Me : 0;
            if (Trying >= 3 && !gave && him != 0 && net.Open && NetPlay.Live.State == NetState.On && Pvp.Net != null && Pvp.Net.Open) { gave = true; SpireServer.Pvp.TryGiveStep = 3; SpireServer.Pvp.TryGiveId = him; } // PRICE
            if (!placed || (at - P.pos).magnitude > 70) { placed = true; at = home = P.pos + new Vector3(Mathf.Sin(P.a), 0, Mathf.Cos(P.a)) * 6; }
            while (net.Notes.Count > 0) { var n = net.Notes.Dequeue(); if (n.kind == PvpRule.EvFall && (n.on == 0 || n.on == me) && down <= 0) { down = 4; hp = 0; } }
            if (net.Cut >= 0) { hp = Mathf.Min(hp, net.Cut); net.Cut = -1; }
            if (down > 0) { down -= dt; if (down <= 0) { hp = 60; at = home; } }
            else
            {
                PvpOther o; net.Others.TryGetValue(him, out o); on = o != null && (o.MarksMe || o.Mine); var to = P.pos - at; to.y = 0; float D = to.magnitude; yaw = Mathf.Atan2(to.x, to.z); speed = 0; if (hp < 100 && !on) hp = Mathf.Min(100, hp + 4 * dt);
                if (on && !P.down) { if (D > 2.2f) { speed = 4.6f; at += to / D * Mathf.Min(speed * dt, D - 2); } blow -= dt; if (D < 3 && blow <= 0 && (o.MarksMe || o.Counts)) { blow = 1; net.Hit(him, (float)(22 * (1 + PvpRule.PerLevel * (P.level - 1))), yaw, 3, 0, false); } }
                else if ((Trying == 2 || Trying == 4) && o != null && o.why == 0 && net.Mark == 0 && (markIn -= dt) <= 0) { markIn = Trying == 4 ? 6 : 14; net.MarkHim(him); }
            }
            Game.I.Keep(ref at); phase += speed * dt * (speed > .1f ? way.Cadence(speed) : 0) * 1.1f; next -= dt; if (next > 0) return; next = .05f;
            s.place = 0; s.x = at.x; s.y = at.y; s.z = at.z; s.speed = speed; s.hp = hp; s.yaw = yaw; s.flags = 4 | (down > 0 ? 8 : 0); Array.Copy(speed > .1f ? way.Run(phase, speed, true) : way.Ease(Time.time), s.pose, 29); room.Stand(s);
        }
    }
}
#endif
