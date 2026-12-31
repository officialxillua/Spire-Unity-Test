// Two on one horse: the one in front steers, the one behind fights (Kit, 31 December; Owen: "One player steers, the other one fights.").
// Here are the rules and the words, without Unity, so that they can be tried over real lines. TwoUp.cs lays them on, TwoStand.cs pretends to be the other one.
// Every player says ONE thing about it, how he stands just now, and says it again once a second to all who are near, so that a lost word heals by itself:
//   two|nr|state|other|ride
//   nr     goes up with every change, so that a word that comes late or twice is known for what it is
//   state  0 nothing (any more), 1 I ride and ask other to climb up, 2 I ride and carry other, 3 I am asked by other and want to, 4 I sit behind other,
//          5 not now (to other), 6 I was thrown off (whoever is on that horse with me falls too)
//   ride   the number of this one asking, chosen by the one in front; the one behind only repeats it
// Who sits behind whom is only believed when BOTH say so (OwnerOf). The place of the one behind is never said here: every PC takes it from the horse of the one in front.
// Whoever knows nothing of this word reads over it, never answers, and the asking runs out.
using System;
using System.Collections.Generic;
using System.Globalization;

namespace SpireTest
{
    public enum TwoIs { None, Asks, Carries, Wants, Sits, No, Thrown }
    /// why it was over: he got off or put the horse away, a blow, he left the game or the place, his words stopped, he said no, he rides or sits elsewhere, he never answered, too far, my own place, my line
    public enum TwoEnd { Off, Thrown, Gone, Lost, Refused, Busy, Silent, Far, Place, Line }
    /// what this game sees of somebody else. here: outdoors in the same world and to be seen; rides: on a horse (his flags say so); live: news of him came within the last moments
    public struct TwoSees { public bool here, rides, live; public float far; }

    public struct TwoWord
    {
        public const string Kind = "two"; public int nr, state, other, ride;
        public string Write() { return Kind + "|" + nr + "|" + state + "|" + other + "|" + ride; }
        public static bool Is(string m) { return m != null && m.StartsWith(Kind + "|", StringComparison.Ordinal); }
        /// read with care, whatever came. false: not understood
        public static bool Read(string m, out TwoWord w)
        {
            w = new TwoWord(); if (!Is(m) || m.Length > 60) return false; var q = m.Split('|'); if (q.Length != 5) return false; var v = new int[4]; for (int i = 0; i < 4; i++) if (!int.TryParse(q[i + 1], NumberStyles.None, CultureInfo.InvariantCulture, out v[i])) return false;
            if (v[1] > 6) return false; w.nr = v[0]; w.state = v[1]; w.other = v[2]; w.ride = v[3]; return true;
        }
    }

    /// what one player's game knows and says about it. Times in seconds. For one thread
    public class TwoTalk
    {
        public const double Every = 1, AskFor = 12, WantFor = 6, ClimbFor = 6, Quiet = 6, QuietLive = 15, Rest = 4, RestNo = 15, Blink = 2.5; public const float AskFar = 6, YesFar = 9, LoseFar = 16; const int Tail = 3;
        class Rec { public int nr = -1, state, other, ride; public double at = -99, pairAt = -99; public int pairRide = -1; public double mute = -99; public int noFor = -1; }
        readonly Dictionary<int, Rec> recs = new Dictionary<int, Rec>(); readonly Action<int, string, bool> tell; readonly Action<string, bool> near; readonly Func<int, TwoSees> sees; int nr, tail; double sayAt, heard, seenAt; double wordAt;
        public int Me; public TwoIs Is { get; private set; } public int Other { get; private set; } public int Ride { get; private set; } public double Since { get; private set; } /// the one behind has said that he sits (only while carrying)
        public bool Seated { get; private set; } public double SeatedAt { get; private set; }
        /// somebody asks this player to climb up; 0: nobody
        public int Asker { get; private set; } int askRide; double askHeard, askFrom;
        /// Began: this player carries somebody or sits behind somebody now. Ended: it is over (what I was, with whom, why)
        public event Action Began; public event Action<TwoIs, int, TwoEnd> Ended;
        /// tell: to one of them; near: to everybody near and to Other. news: it must not wait. start: a number that grows from one start of the game to the next
        public TwoTalk(Action<int, string, bool> tell, Action<string, bool> near, Func<int, TwoSees> sees, int start) { this.tell = tell; this.near = near; this.sees = sees; nr = Math.Max(1, start); }
        public static int Start(long unixSeconds) { long v = (unixSeconds - 1700000000L) * 4; return (int)Math.Max(1, Math.Min(2000000000L, v)); }
        public bool Carries { get { return Is == TwoIs.Carries; } } public bool Sits { get { return Is == TwoIs.Sits; } }

        Rec Of(int id) { Rec r; if (!recs.TryGetValue(id, out r)) { if (recs.Count > 200) return null; recs[id] = r = new Rec(); } return r; }
        string Word() { return new TwoWord { nr = nr, state = (int)Is, other = Other, ride = Ride }.Write(); }
        void Set(TwoIs s, int other, int ride, double now) { nr++; Is = s; Other = other; Ride = ride; Since = now; Seated = false; heard = seenAt = now; tail = Tail; Say(now, true); }
        void Say(double now, bool news) { wordAt = now; sayAt = now + Every; string w = Word(); near(w, news); if (Other != 0) tell(Other, w, news); }
        void End(TwoEnd why, double now, bool thrown = false)
        {
            var was = Is; int who = Other, ride = Ride; if (was == TwoIs.None || was == TwoIs.No || was == TwoIs.Thrown) return; var r = Of(who); if (r != null && was == TwoIs.Asks) r.mute = now + (why == TwoEnd.Refused || why == TwoEnd.Silent ? RestNo : Rest);
            Set(thrown ? TwoIs.Thrown : TwoIs.None, who, ride, now); Ended?.Invoke(was, who, why);
        }

        // ---- what the player does ----
        public bool MayAsk(int id, double now) { Rec r; return id != 0 && id != Me && (Is == TwoIs.None || Is == TwoIs.No || Is == TwoIs.Thrown) && !(recs.TryGetValue(id, out r) && (now < r.mute || r.state == 4 && now - r.at < Quiet || r.state == 2 && now - r.at < Quiet)); }
        /// the one in front asks somebody who stands near
        public bool Ask(int id, double now, bool reins) { if (!reins || !MayAsk(id, now)) return false; var s = sees(id); if (!s.here || s.rides || s.far > AskFar) return false; Asker = 0; Set(TwoIs.Asks, id, nr + 1, now); return true; }
        /// the one who was asked says yes, or no
        public bool Yes(double now, bool foot) { if (Asker == 0 || !foot || Is == TwoIs.Asks || Is == TwoIs.Carries || Is == TwoIs.Wants || Is == TwoIs.Sits) return false; int a = Asker, r = askRide; Asker = 0; Set(TwoIs.Wants, a, r, now); return true; }
        public void No(double now) { if (Asker == 0) return; int a = Asker, r = askRide; Asker = 0; if (Is == TwoIs.None || Is == TwoIs.No || Is == TwoIs.Thrown) Set(TwoIs.No, a, r, now); }
        /// off, whichever of the two one is. thrown: by a blow, and the other one falls with him
        public void Off(double now, bool thrown = false) { End(thrown ? TwoEnd.Thrown : TwoEnd.Off, now, thrown && (Is == TwoIs.Carries || Is == TwoIs.Sits)); }

        /// once a picture. reins: he sits in front on a horse that carries two; foot: he could climb up now; stay: he can go on sitting behind (outdoors, alive, the horse is there)
        public void Tick(double now, bool reins, bool foot, bool stay)
        {
            if (Asker != 0) { var a = sees(Asker); if (!foot || !a.here || a.far > YesFar || now - askHeard > 3.5 * Every || now - askFrom > AskFor + 2) Asker = 0; }
            TwoSees s; switch (Is)
            {
                case TwoIs.None: case TwoIs.No: case TwoIs.Thrown: if (tail > 0 && now >= sayAt) { tail--; Say(now, false); } return;
                case TwoIs.Asks: s = sees(Other); if (!reins) End(TwoEnd.Off, now); else if (!s.here) End(TwoEnd.Gone, now); else if (s.rides) End(TwoEnd.Busy, now); else if (s.far > LoseFar) End(TwoEnd.Far, now); else if (now - Since > AskFor) End(TwoEnd.Silent, now); break;
                case TwoIs.Carries: s = sees(Other); if (s.here) seenAt = now; if (!reins) End(TwoEnd.Off, now); else if (!Seated && now - Since > ClimbFor) End(TwoEnd.Silent, now); else if (now - seenAt > Blink) End(TwoEnd.Gone, now); else if (now - heard > (s.live && s.rides ? QuietLive : Quiet)) End(TwoEnd.Lost, now); break;
                case TwoIs.Wants: s = sees(Other); if (!foot) End(TwoEnd.Place, now); else if (!s.here) End(TwoEnd.Gone, now); else if (now - Since > WantFor) End(TwoEnd.Silent, now); break;
                case TwoIs.Sits: s = sees(Other); if (s.here) seenAt = now; if (!stay) End(TwoEnd.Place, now); else if (now - seenAt > Blink) End(TwoEnd.Gone, now); else if (now - heard > (s.live && s.rides ? QuietLive : Quiet)) End(TwoEnd.Lost, now); break;
            }
            if (now >= sayAt && (Is == TwoIs.Asks || Is == TwoIs.Carries || Is == TwoIs.Wants || Is == TwoIs.Sits)) Say(now, false);
        }

        /// a private word of another game that begins with two|
        public void Hear(int id, string m, double now, bool reins, bool foot)
        {
            TwoWord w; if (id == Me || id == 0 || !TwoWord.Read(m, out w)) return; var r = Of(id); if (r == null || w.nr < r.nr) return; /* an old word that came late */ r.nr = w.nr; r.state = w.state; r.other = w.other; r.ride = w.ride; r.at = now;
            bool me = w.other == Me; var st = (TwoIs)w.state; bool about = me && w.ride == Ride; Pair(id, r, now);
            if (Asker == id && !(st == TwoIs.Asks && me)) Asker = 0;
            if (st == TwoIs.Asks && me)
            {
                bool free = Is == TwoIs.None || Is == TwoIs.No || Is == TwoIs.Thrown; if (free && foot) { if (Is == TwoIs.No && Other == id && Ride == w.ride) return; if (Asker == 0 || Asker == id) { if (Asker != id || askRide != w.ride) askFrom = now; Asker = id; askRide = w.ride; askHeard = now; } return; }
                if (free) { if (r.noFor != w.ride) { r.noFor = w.ride; Set(TwoIs.No, id, w.ride, now); } return; } // he cannot just now (he swims, he rides, he is in a talk): said once
                if (Other != id) return; // who rides or sits says so himself every second, and the asking one hears it
                if (Is == TwoIs.Asks) End(TwoEnd.Busy, now); /* both ask each other: both ride, so nobody climbs up */ else if (Is != TwoIs.Wants || w.ride != Ride) End(TwoEnd.Off, now); return; // the same one asks anew: what was before is over
            }
            if (id != Other) return; switch (Is)
            {
                case TwoIs.Asks:
                    if (st == TwoIs.Wants && about) { var s = sees(id); if (!reins) End(TwoEnd.Off, now); else if (!s.here || s.far > YesFar) End(TwoEnd.Far, now); else { Set(TwoIs.Carries, id, Ride, now); Began?.Invoke(); } }
                    else if ((st == TwoIs.No || st == TwoIs.None) && about) End(TwoEnd.Refused, now); else if (st == TwoIs.Asks || st == TwoIs.Carries || st == TwoIs.Wants && !me || st == TwoIs.Sits) End(TwoEnd.Busy, now); break;
                case TwoIs.Carries:
                    if (about && st == TwoIs.Wants) { heard = now; if (now - wordAt > .3) Say(now, true); } /* he has not heard yet that he may */ else if (about && st == TwoIs.Sits) { heard = now; if (!Seated) { Seated = true; SeatedAt = now; } }
                    else End(about && st == TwoIs.Thrown ? TwoEnd.Thrown : TwoEnd.Off, now); break;
                case TwoIs.Wants: if (about && st == TwoIs.Carries) { if (!foot) { End(TwoEnd.Place, now); break; } Set(TwoIs.Sits, id, Ride, now); Began?.Invoke(); } else if (!(about && st == TwoIs.Asks)) End(TwoEnd.Busy, now); break;
                case TwoIs.Sits: if (about && st == TwoIs.Carries) heard = now; else End(about && st == TwoIs.Thrown ? TwoEnd.Thrown : TwoEnd.Off, now); break;
            }
        }
        /// he left the game, or lost his line for good
        public void Left(int id, double now) { recs.Remove(id); if (Asker == id) Asker = 0; if (id == Other) End(TwoEnd.Gone, now); }
        /// one's own line is gone: nobody hears anything any more
        public void Clear(double now) { var was = Is; int who = Other; recs.Clear(); Asker = 0; Is = TwoIs.None; Other = 0; tail = 0; nr++; if (was == TwoIs.Carries || was == TwoIs.Sits || was == TwoIs.Asks || was == TwoIs.Wants) Ended?.Invoke(was, who, TwoEnd.Line); }

        // ---- who sits behind whom, for every PC that has them in the picture ----
        // only when both say it, about the same ride
        void Pair(int id, Rec r, double now) { if (r.state != 4 && r.state != 2) return; int g = r.state == 4 ? id : r.other, o = r.state == 4 ? r.other : id; Rec G = r.state == 4 ? r : null, O = r.state == 2 ? r : null; if (G == null) recs.TryGetValue(g, out G); if (O == null) recs.TryGetValue(o, out O); if (G == null || G.pairRide == r.ride) return; bool both = o == Me ? Is == TwoIs.Carries && Other == g && Ride == G.ride : O != null && O.state == 2 && O.other == g && O.ride == G.ride && G.state == 4 && G.other == o; if (both && G.state == 4) { G.pairRide = G.ride; G.pairAt = now; } }
        /// the number of the one in front of him, 0: he sits behind nobody. since: for how long both have said so. Makes nothing anew
        public int OwnerOf(int id, double now, out double since)
        {
            since = 0; Rec g, o; if (id == Me) { if (Is != TwoIs.Sits) return 0; since = now - Since; return Other; } if (!recs.TryGetValue(id, out g) || g.state != 4 || now - g.at > QuietLive) return 0;
            if (g.other == Me) { if (Is != TwoIs.Carries || Other != id || Ride != g.ride) return 0; } else if (!recs.TryGetValue(g.other, out o) || o.state != 2 || o.other != id || o.ride != g.ride || now - o.at > QuietLive) return 0;
            since = g.pairRide == g.ride ? now - g.pairAt : 0; return g.other;
        }
        /// everybody who says he sits behind somebody
        public void Guests(List<int> to) { to.Clear(); foreach (var e in recs) if (e.Value.state == 4) to.Add(e.Key); }
    }

    /// what can be done from behind the saddle, and which back has room
    public static class TwoRules
    {
        public const float Slower = .9f, Behind = .36f /* so far behind the middle of the horse's own measure sits the second one */, LeastBack = .50f, LeastWide = .22f; // metres: hip to hip, and half the width of the croup
        /// length: from the rider's hip to the second one's; wide: half the width of the back there (metres)
        public static bool Room(float length, float wide) { return length >= LeastBack && wide >= LeastWide; }
        // what needs his own feet, by the name of the move: one short word for the box it lies in. Whoever is not named here goes from the saddle too.
        // A step forward that belongs to an ordinary blow is simply not taken: he reaches less far, never further
        static readonly Dictionary<string, string> feet = Table(); static Dictionary<string, string> Table()
        {
            var d = new Dictionary<string, string>(); foreach (var l in new[] {
                "dash S1 bT6 bl1_2 bl2_2 sk0 wT8 wz1_5 wz2_3 xT4 wl1_3 nT3 hn2_5 dT4 br1_6 br2_4 br2_8 iT3 if2_2 cl0_4 cl2_3 dr0_1 dr2_2 dn1_0 dn1_1 dn1_3 dn1_4 dn1_6 dn1_7 dn1_8 dn1_9 nT6",
                "leap S2 bl2_5 sh1_2 ak2 ar1_2 nT8 br2_6 iT4 if1_8 if2_5 cl1_2 cl2_8 dr1_3 dr2_6",
                "whirl S0 bl1_6 sh1_5 gk2 n4 nk0 nk1 nT9 nC1 nC2 nC3 dn1_2 dk2 if2_3 cl1_8 dr2_8",
                "dance dn2_1 dn2_2 dn2_3 dn2_5", "kick d3 d4 i4 dLA aLA ik1 br1_1",
                "ground bT8 ik2 iT5 if2_0 if2_7 if2_8 if2_9 cl2_2 dr0_8 br2_1 br2_2 br2_7" }) { var w = l.Split(' '); for (int i = 1; i < w.Length; i++) d[w[i]] = w[0]; } return d;
        }
        /// the moves of these classes (key Z) carry them away: blink, pass through, light step
        public static bool Class(string cls) { return cls == "wizard" || cls == "dance" || cls == "healer"; }
        /// null: it goes from the saddle. Otherwise the short word
        public static string Needs(string move) { string w; return move != null && feet.TryGetValue(move, out w) ? w : null; }
        public static string Why(string word) { switch (word) { case "dash": return "Not from the saddle: a dash needs your own feet"; case "leap": return "Not from the saddle: a leap needs your own feet"; case "whirl": return "Not from the saddle: no room to whirl round"; case "dance": return "Not from the saddle: it has to be danced"; case "kick": return "Not from the saddle: a kick needs your own feet"; case "ground": return "Not from the saddle: for that you stand on the ground"; } return "Not from the saddle"; }
        public static IEnumerable<string> All { get { return feet.Keys; } }
        /// the next blow of a chain: one that needs feet is left out and the chain begins anew
        public static int Chain(string[] chain, int i) { i %= chain.Length; if (Needs(chain[i]) == null) return i; for (int k = 0; k < chain.Length; k++) if (Needs(chain[k]) == null) return k; return i; }
        /// how far the body turns to where he looks (radians, to the right +), and what is left for the head
        public static float Twist(float turn, out float head) { const float most = 1.95f; float t = turn < -most ? -most : turn > most ? most : turn, h = turn - t; head = h < -.7f ? -.7f : h > .7f ? .7f : h; return t; }
        public static string Says(TwoEnd why, bool front, string name)
        {
            switch (why) { case TwoEnd.Off: return front ? name + " got off" : name + " put an end to the ride"; case TwoEnd.Thrown: return "You were both thrown off"; case TwoEnd.Gone: return name + " is gone"; case TwoEnd.Lost: return "The line to " + name + " is too bad to ride together"; case TwoEnd.Refused: return name + " cannot come up just now"; case TwoEnd.Busy: return name + " is on a horse too"; case TwoEnd.Silent: return name + " did not answer"; case TwoEnd.Far: return name + " is too far away"; case TwoEnd.Line: return "The line to the others broke"; } return "";
        }
    }
}
