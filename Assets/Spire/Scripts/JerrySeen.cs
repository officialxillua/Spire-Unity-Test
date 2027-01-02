// The others see Jerry Jr, and everybody in the room knows who has him, so that there is one of him only. Done the way of PetsSeen.cs: small words through the one gate for such words (SeenWords.cs).
// The words are in JerryCore.cs: "jerry" to everybody when he is called or goes, when somebody comes in, and every five seconds (who has him since when: when two called at once, the first one keeps him on every PC alike);
// "jerryat" to those who can see him, four times a second while he moves (fewer in a crowd), at once when a blow begins; "jerrysay" a line of decisions.json by its number; "jerryup" somebody else gives him a hand.
// He is only to be seen here: his blows are struck in the game of the one who called him. His holy ground mends each player in that player's own game. An older game reads over all of it.
using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

namespace SpireTest
{
    public partial class Jerry
    {
        public static readonly JerryClaims Claims = new JerryClaims(); static NetRoom room; static float proclaimAt, sayAt, checkAt; static Vector3 sentP; static int sentFlags = -1; static bool news; static double Now { get { return Time.unscaledTimeAsDouble; } } static int I_(float v) { return Mathf.RoundToInt(v); }
        static void Forget() { Claims.Clear(); room = null; proclaimAt = sayAt = checkAt = 0; sentFlags = -1; foreach (var o in others.Values) Away(o); others.Clear(); }
        static void Bind() { var r = NetPlay.Live; if (r == room) return; Unbind(); room = r; if (room != null) { room.Told += Told; room.Came += Came; room.Left += Left; proclaimAt = 0; } }
        static void Unbind() { if (room != null) { room.Told -= Told; room.Came -= Came; room.Left -= Left; } room = null; Claims.Clear(); foreach (var o in others.Values) Away(o); others.Clear(); sentFlags = -1; }

        // ---- who has him ----
        static string Claim { get { return new JerryWord { born = Called ? born : -1, level = B != null ? B.level : 1, with = MyName }.Write(); } }
        static void Proclaim() { if (room == null) return; string m = Claim; foreach (var q in room.Peers.Values) SeenWords.Tell(room, q.id, m, true); proclaimAt = Time.unscaledTime + 5; }
        static void Came(NetPeer p) { if (Called && room != null) SeenWords.Tell(room, p.id, Claim, true); }
        static void Left(NetPeer p) { Claims.Left(p.id); down.Remove(p.id); Other o; if (others.TryGetValue(p.id, out o)) { Away(o); others.Remove(p.id); } }

        // ---- mine, for those who can see him ----
        static bool Sees(NetPeer q, out Vector3 at) { at = Vector3.zero; if (q == null || q.last == null || q.last.place != 0 || (q.last.flags & 1024) != 0 || Game.Now != Mode.City) return false; at = new Vector3(q.last.x, q.last.y, q.last.z); return InsideSeen.Shows(q, at); }
        static void SayNear(string m, bool first) { if (room == null) return; int n = 0; foreach (var q in room.Peers.Values) { Vector3 w; if (n < 12 && Sees(q, out w) && Flat(w, pos) < 60) { n++; SeenWords.Tell(room, q.id, m, first); } } near = n; }
        static int near; static void SayOn(int line) { SayNear("jerrysay|" + line, true); }
        static void Seen(float dt)
        {
            if (room != null)
            {
                float T = Time.unscaledTime; if (Called)
                {
                    if (T > proclaimAt) Proclaim(); if (T > checkAt) { checkAt = T + 1; if (!Claims.Keeps(born, room.Me, Now)) { string with; int lv; Claims.Has(Now, out with, out lv); Hud.Note(W.name + " had already set out with " + with, 3); Gone(); } }
                    bool shows = ph != Ph.Away && ph != Ph.Outside && body != null && !Between && Game.Now == Mode.City; if (!shows) { if (sentFlags >= 0) { sentFlags = -1; SayNear("jerryat|-1", true); } }
                    else if (news || flagsNow != sentFlags || T > sayAt) { var at = new JerryAt { x = I_(pos.x * 100), z = I_(pos.z * 100), y = I_(pos.y * 100), turn = I_(NetSnap.Wrap(a) * 100), speed = I_(Mathf.Clamp(speed, 0, 40) * 100), life = I_(mind.Hp * 100), flags = flagsNow, move = body.Move != null ? began : 0, nr = moveNr }; SayNear(at.Write(), news || flagsNow != sentFlags); sayAt = T + (Flat(pos, sentP) > .15f || speed > .3f ? Mathf.Max(.25f, near * .06f) : 1); sentP = pos; sentFlags = flagsNow; news = false; }
                }
                else if (sentFlags >= 0) { sentFlags = -1; SayNear("jerryat|-1", true); }
                SeenWords.Pump(room);
            }
            if (others.Count > 0) Theirs(dt);
        }

        // ---- somebody else's ----
        class Other { public JerryBody body; public JerryAt w; public Vector3 to; public float heard, sp, zone, banner, a; public int nr = -1; public Vector3 at; } static readonly Dictionary<int, Other> others = new Dictionary<int, Other>(); static readonly List<int> lost = new List<int>();
        static void Away(Other o) { if (o.body != null) o.body.Destroy(); o.body = null; }
        static void Told(NetPeer q, string m)
        {
            if (m == null || !m.StartsWith("jerry", StringComparison.Ordinal)) return; JerryWord w; if (JerryWord.Is(m)) { if (JerryWord.Read(m, out w)) { Claims.Hear(q.id, w, Now); if (w.born < 0) { Other x; if (others.TryGetValue(q.id, out x)) { Away(x); others.Remove(q.id); } } } return; }
            if (m == "jerryup|1") { Vector3 he; if (Sees(q, out he) && Flat(he, pos) < 4) HelpUp(q.name); return; } Other o; others.TryGetValue(q.id, out o); if (m == "jerryat|-1") { if (o != null) { Away(o); others.Remove(q.id); } return; }
            if (m.StartsWith("jerrysay|", StringComparison.Ordinal)) { int i; if (o != null && o.body != null && !Quiet && int.TryParse(m.Substring(9), NumberStyles.None, CultureInfo.InvariantCulture, out i)) { Load(); if (i < W.lines.Length) o.body.Say(W.lines[i].say); } return; }
            JerryAt s; Vector3 his; if (!JerryAt.Is(m) || !JerryAt.Read(m, out s) || !Sees(q, out his)) return; var at = new Vector3(s.x / 100f, s.y / 100f, s.z / 100f); if (Flat(at, his) > 130) return; string with; int lv; if (Claims.Has(Now, out with, out lv) != q.id) return; /* only the one who has him */
            if (o == null) { if (others.Count > 3) return; others[q.id] = o = new Other { at = at, a = s.turn / 100f }; } o.w = s; o.to = at; o.heard = Time.unscaledTime; if (o.nr >= 0 && s.nr != o.nr) { string v = JerryAt.Moves[s.move]; Load(); foreach (var k in W.skills) if (k.move == v) { if (k.kind == "heal") { o.zone = k.s; zoneSeen = k; zoneSeenAt = at; } else if (k.kind == "banner") { o.banner = k.s; bannerSeen = k; bannerSeenAt = at + Dir(s.turn / 100f) * 1.2f; } } } o.nr = s.nr;
        }
        static JerrySkill zoneSeen, bannerSeen; static Vector3 zoneSeenAt, bannerSeenAt;
        static void Theirs(float dt)
        {
            lost.Clear(); var me = P; foreach (var e in others)
            {
                var o = e.Value; NetPeer q; Vector3 his; bool there = room != null && room.Peers.TryGetValue(e.Key, out q) && Sees(q, out his); if (!there || me == null || Time.unscaledTime > o.heard + 4.5f) { Away(o); lost.Add(e.Key); continue; } if (o.body == null) { if (!JerryBody.Ready) continue; o.body = new JerryBody(o.at, o.a); }
                // on towards where he was last heard of, at the pace it takes, as the pets of the others go (PetsSeen.cs)
                float D = Flat(o.at, o.to), turn = o.w.turn / 100f; if (D > 12) { o.at = o.to; D = 0; o.body.Still(); } bool rides = (o.w.flags & JerryAt.Rides) != 0; float want = D < .06f ? 0 : Mathf.Clamp(D / .34f, .6f, rides ? 18 : 14); o.sp = Mathf.Lerp(o.sp, want, 1 - Mathf.Exp(-12 * dt)); if (D > .001f) { var d = o.to - o.at; d.y = 0; o.at += d / D * Mathf.Min(D, o.sp * dt); } else o.sp = 0;
                float y = o.to.y; if (Wild.On) y = Wild.Y(o.at.x, o.at.z); o.at.y = Mathf.Abs(o.at.y - y) > 3 ? y : Mathf.Lerp(o.at.y, y, 1 - Mathf.Exp(-12 * dt)); o.a += Turn(o.a, turn) * (1 - Mathf.Exp(-10 * dt)); o.body.Heard(o.w.move, o.w.nr); o.body.Tick(o.at, o.a, o.sp < .25f ? 0 : o.sp, o.w.flags, o.at + Dir(o.a) * 5, dt);
                if (o.zone > 0 && zoneSeen != null) { o.zone -= dt; Zone(zoneSeenAt, zoneSeen.r, Mathf.Clamp01(o.zone * 2)); if (Flat(me.pos, zoneSeenAt) < zoneSeen.r) me.HealQuiet(zoneSeen.part * 100 / Mathf.Max(1, zoneSeen.s) * dt); } if (o.banner > 0 && bannerSeen != null) { o.banner -= dt; Banner(bannerSeenAt, bannerSeen.r); }
                if ((o.w.flags & JerryAt.Lies) != 0 && !me.down && !Hud.Open && Flat(me.pos, o.at) < 2.2f && Game.I.here == null && In.Down(Act.Use)) { me.Bow = .55f; SeenWords.Tell(room, e.Key, "jerryup|1", true); }
            }
            foreach (int id in lost) others.Remove(id);
        }
    }
}
