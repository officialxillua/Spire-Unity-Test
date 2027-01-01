// The server's part of players fighting players, here only for the test run in the editor. Its home is the folder server (NetPvpServer.cs, with PvpCore.cs); change it there and copy it.
#if UNITY_EDITOR
#define PVP_TRY // the editor's own server can be told to let Floor One fight, for the stand-in of the developer menu. The server program has no such line
// Players fighting players in the open land, the server's part (Anton, 31 December). The server decides, never a game: the switch, the levels, the marks,
// the place, the distance, how fast and how hard, the life. The rules and numbers are PvpRule (PvpCore.cs). Plain C#, no packages, .NET Framework 4.8 and .NET 8.
// Everything here is called with the Relay's gate held (Take, Beat, Gone), so nothing is locked again. The Relay's lines that call in here are marked NET-PVP.
// Words, all whole numbers, all begin with V|. What stands (switch, life, marks) is said again and again, so a lost word heals; a blow is asked for and answered.
//   from a game:  w|want|level          every two seconds: the switch as wanted, the hero's level
//                 m|id   u|0   a|nr     mark somebody, take the mark back, "I have shown the alert of mark nr"
//                 x|id|dmg|yaw|kb|lift|big|seq     a blow          e|id|kind|a|b     1 stun (ms), 2 slow (percent, ms), 3 pull (cm, cm)
//   to a game:    s|state|offIn|life|falls|shield|mark|ms|safe|open      state 0 off, 1 on, 2 on and going off in offIn seconds; mark: whom I marked, ms until my blows count
//                 o|id,level,f,why,nr,ms|...    the others: f 1 switch on, 2 I marked him, 4 he marked me, 8 that mark counts, 16 its alert is not confirmed; why: why I cannot mark him (0: I can)
//                 x|by|on|tenths|yaw|kb|lift|big|seq|life|why     a blow and what it took (why > 0: nothing)
//                 e|by|kind|a|b      m|nr|by|on|why  a mark ended      k|who|by  somebody fell
// A price on your head (NetPriceServer.cs) hangs on this file where a line is marked PRICE; its words are listed there.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using SpireRules;

namespace SpireServer
{
    /// what happened between players: a mark, its alert shown, its end, a fall. "A price on your head" is to be built on this
    public struct PvpEvent { public int kind, by, on, byLevel, onLevel, x, z, why; public string byName, onName, room; public long at; }

    partial class Pvp
    {
        // ---- on which floor of the world somebody is, and whether players fight there: the server's own knowledge, never a game's word ----
#if PVP_TRY
        /// only where PVP_TRY is set (the editor, the tests): let every floor fight; count everybody as on this floor
        public static bool TryAll; public static int TryFloor;
        static int FloorOf(Player p) { return TryFloor != 0 ? TryFloor : PvpRule.FloorToday; }
        static bool Fights(int floor) { return TryAll || PvpRule.Fights(floor); }
#else
        static int FloorOf(Player p) { return PvpRule.FloorToday; }
        static bool Fights(int floor) { return PvpRule.Fights(floor); }
#endif
        /// the server's clock; a test can set it ahead
        public static long Ahead; static long Clock { get { return Relay.Now + Ahead; } }
        // so much a second with a little saved up; gives what there is
        class Pail { double have, rate, most; long at; public Pail(double rate, double most) { this.rate = rate; this.most = have = most; at = Clock; } void Fill() { long t = Clock; have = Math.Min(most, have + (t - at) * rate / 1000); at = t; } public bool Take(double n = 1) { Fill(); if (have < n) return false; have -= n; return true; } public double Give(double n) { Fill(); if (n > have) n = have; if (n < 0) n = 0; have -= n; return n; } }
        class Mark { public int nr, by, on; public long at, sentAt, ackAt, blowAt, farAt, safeAt; public bool blows, back; /* PRICE: the marked one landed a blow */ }
        class Who
        {
            public int id, state, level, falls, cls, x, z, place, flags, hp = 100, wx, wz, stunN, pullN; public bool want, down, dash, any, lies, open, caught = true; public int floor = 1; public double life = 100; public long stamp = -1, levelAt, offAt, fightAt = -999999, hitAt = -999999, leaptAt = -999999, snapAt, shieldUntil, fellAt, dashAt = -999999, liesAt = -999999, saidS, saidO, wAt, stunAt, pullAt; public string lastS = "", lastO = "";
            public Mark mine; public readonly Dictionary<int, long> pause = new Dictionary<int, long>();
            /* PRICE (NetPriceServer.cs) */ public PriceEntry pr; public bool aware; public int purse; public long purseAt = -999999, listAt = -999999, fadeAt, saidQ; public string nameKey = "", homeKey = "", priceKey = "", lastQ = ""; public HashSet<int> kin; public Dictionary<int, int> near; public List<Due> due; public List<long> felled; public readonly Pail misdeeds = new Pail(1 / 30.0, 2);
            public readonly Pail words = new Pail(30, 60), hits = new Pail(PvpRule.HitRate, PvpRule.HitMost), harm = new Pail(PvpRule.HarmRate, PvpRule.HarmMost), heal = new Pail(PvpRule.HealRate, PvpRule.HealMost), dodge = new Pail(.6, 2), marks = new Pail(.1, 3), effects = new Pail(4, 8);
        }
        class Kept { public long until, at; public int level; }
        readonly Dictionary<int, Who> who = new Dictionary<int, Who>(); readonly Dictionary<string, Kept> kept = new Dictionary<string, Kept>(); readonly List<Mark> ended = new List<Mark>(); readonly List<string> old = new List<string>(); readonly List<int> ids = new List<int>(); readonly StringBuilder b = new StringBuilder(); int nr; long beatN;
        public long Hits, Refused, Falls, Marks; public int Aware { get { return who.Count; } }

        // ---- the one place where what happened is written out ----
        public static Action<string> Out; public static event Action<PvpEvent> Happened; public static readonly List<PvpEvent> Last = new List<PvpEvent>();
        void Write(Room r, int kind, Who by, Who on, int why)
        {
            var pb = Of(r, by.id, true); var po = Of(r, on.id, true); var e = new PvpEvent { kind = kind, by = by.id, on = on.id, byLevel = by.level, onLevel = on.level, x = on.x, z = on.z, why = why, byName = pb != null ? pb.name : "", onName = po != null ? po.name : "", room = r.name, at = Clock };
            lock (Last) { Last.Add(e); if (Last.Count > 64) Last.RemoveAt(0); }
            var h = Happened; if (h != null) h(e);
            var o = Out; if (o != null && kind != PvpRule.EvAlert) o(kind == PvpRule.EvFall ? e.onName + " (level " + e.onLevel + ") fell to " + e.byName + " (level " + e.byLevel + ") at " + e.x / 100 + ", " + e.z / 100 : kind == PvpRule.EvMark ? e.byName + " (level " + e.byLevel + ") marked " + e.onName + " (level " + e.onLevel + ")" : "The mark of " + e.byName + " on " + e.onName + " ended (" + why + ")");
        }

        static bool Num(string s, int lo, int hi, out int v) { return int.TryParse(s, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out v) && v >= lo && v <= hi; }
        static void Say(Player p, string s) { if (p != null && p.line != null) p.line.Say(s); }
        static Player Of(Room r, int id, bool lost = false) { Player p; return r.all.TryGetValue(id, out p) && (lost || p.line != null) ? p : null; }
        static string Key(Player p) { return (p.home ?? "") + "|" + p.cls; }

        /// one word of a player, without the V| in front. Never throws; what it does not understand costs points
        public void Take(Room r, Player p, string rest)
        {
            try { if (!Word(r, p, rest)) { p.bad += 5; Refused++; } }
            catch (FormatException) { p.bad += 5; } catch (IndexOutOfRangeException) { p.bad += 5; } catch (ArgumentException) { p.bad += 5; } catch (OverflowException) { p.bad += 5; }
        }
        bool Word(Room r, Player p, string rest)
        {
            if (rest.Length < 3 || rest[1] != '|' || rest.Length > 120) return false; var q = rest.Split('|'); long now = Clock; Who w; who.TryGetValue(p.id, out w); int a, c;
            if (rest[0] == 'w')
            {
                if (q.Length != 3 || !Num(q[1], 0, 1, out a) || !Num(q[2], 1, PvpRule.MostLevel, out c)) return false;
                if (w == null) { if (who.Count >= 64) return true; who[p.id] = w = new Who { id = p.id, level = c, levelAt = now }; Kept k; if (kept.TryGetValue(Key(p), out k)) { if (k.level > w.level) w.level = k.level; if (k.until > now && Fights(FloorOf(p))) { w.state = 2; w.offAt = k.until; } kept.Remove(Key(p)); } PriceMeet(p, w, now); /* PRICE */ }
                else if (!w.words.Take()) { p.bad++; return true; }
                w.cls = PvpRule.ClassOf(p.cls); w.floor = FloorOf(p); w.open = Fights(w.floor); if (c > w.level && now - w.levelAt >= PvpRule.LevelEvery) { w.level++; w.levelAt = now; }
                bool want = a == 1; w.want = want; if (Priced(w)) want = true; /* PRICE: with a price on his head the switch is on, whatever he wants */ if (!w.open) w.state = 0; else if (want) w.state = 1; else if (w.state == 1) { w.state = 2; w.offAt = now + PvpRule.OffAfter; }
                Read(p, w, now); w.saidS = 0; return true;
            }
            if (w == null) return true; /* said before the first w: costs nothing, does nothing */ if (!w.words.Take()) { p.bad++; return true; }
            if (!w.open) { if (rest[0] == 'm') Say(p, "V|m|0|" + p.id + "|0|" + (100 + PvpRule.Closed)); Refused++; return rest[0] == 'm' || rest[0] == 'u' || rest[0] == 'a' || rest[0] == 'x' || rest[0] == 'e' || PriceLetter(rest[0]) /* PRICE */; } // a floor where nobody fights: nothing is weighed at all
            Who o; Player po;
            switch (rest[0])
            {
                case 'm':
                    {
                        if (q.Length != 2 || !Num(q[1], 1, int.MaxValue, out a)) return false; if (!PvpRule.Marks) return true; Read(p, w, now); who.TryGetValue(a, out o); po = Of(r, a); if (o != null && po != null) Read(po, o, now);
                        int why = o == null || po == null ? PvpRule.NotThere : WhyNot(w, o, now); if (why == 0 && !w.marks.Take()) why = PvpRule.TooOften;
                        if (why != 0) { Say(p, "V|m|0|" + p.id + "|" + a + "|" + (100 + why)); Refused++; return true; }
                        w.mine = new Mark { nr = ++nr, by = p.id, on = a, at = now, blowAt = now }; w.shieldUntil = 0; Fought(w, now); Fought(o, now); Marks++; Write(r, PvpRule.EvMark, w, o, 0); w.saidS = w.saidO = o.saidO = 0; return true;
                    }
                case 'u': if (q.Length != 2) return false; if (w.mine != null && !w.mine.blows && who.TryGetValue(w.mine.on, out o)) End(r, w, o, PvpRule.EndBack, now); return true;
                case 'a':
                    if (q.Length != 2 || !Num(q[1], 1, int.MaxValue, out a)) return false;
                    foreach (var e in who.Values) if (e.mine != null && e.mine.nr == a && e.mine.on == p.id && e.mine.ackAt == 0) { e.mine.ackAt = now; Write(r, PvpRule.EvAlert, e, w, 0); e.saidS = e.saidO = w.saidO = 0; break; }
                    return true;
                case 'x':
                    {
                        int dmg, yaw, kb, lift, big, seq; if (q.Length != 8 || !Num(q[1], 1, int.MaxValue, out a) || !Num(q[2], 1, 100000000, out dmg) || !Num(q[3], -700, 700, out yaw) || !Num(q[4], -1000, 1000, out kb) || !Num(q[5], -1000, 1000, out lift) || !Num(q[6], 0, 1, out big) || !Num(q[7], 0, 999999, out seq)) return false;
                        Read(p, w, now); who.TryGetValue(a, out o); po = Of(r, a, true); if (o != null && po != null) Read(po, o, now);
                        int why = o == null || po == null ? PvpRule.NoMark : May(w, o, now); if (why == 0 && !w.hits.Take()) why = PvpRule.TooFast;
                        if (why == 0 && dmg > PvpRule.CapHit(w.level) * 4) { why = PvpRule.TooFast; p.bad += 5; }
                        if (why == 0 && now - o.dashAt <= PvpRule.Dodge && o.dodge.Take()) why = PvpRule.Dodged;
                        double share = 0; if (why == 0) { share = w.harm.Give(PvpRule.Share(dmg, w.cls, w.level, o.cls, o.level)); if (share < .05) why = PvpRule.TooFast; }
                        if (why != 0) { Refused++; string no = "V|x|" + p.id + "|" + a + "|0|0|0|0|0|" + seq + "|" + (o != null ? (int)Math.Ceiling(o.life) : 0) + "|" + why; Say(p, no); if (why == PvpRule.Dodged) Say(po, no); return true; }
                        o.life -= share; o.hitAt = now; o.caught = false; Fought(w, now); Fought(o, now); w.shieldUntil = 0; Hits++; var m = w.mine != null && w.mine.on == o.id ? w.mine : o.mine != null && o.mine.on == w.id ? o.mine : null; if (m != null) { m.blowAt = now; m.blows = true; if (m.on == w.id) m.back = true; /* PRICE */ }
                        bool fell = o.life <= 0; if (fell) o.life = 0; string yes = "V|x|" + p.id + "|" + a + "|" + (int)Math.Round(share * 10) + "|" + yaw + "|" + kb + "|" + lift + "|" + big + "|" + seq + "|" + (int)Math.Ceiling(o.life) + "|0"; Say(p, yes); Say(po, yes);
                        if (fell) Fall(r, o, w, now); else o.saidS = 0; return true;
                    }
                case 'e':
                    {
                        int kind, v; if (q.Length != 5 || !Num(q[1], 1, int.MaxValue, out a) || !Num(q[2], 1, 3, out kind) || !Num(q[3], -60000, 60000, out c) || !Num(q[4], -60000, 60000, out v)) return false;
                        Read(p, w, now); who.TryGetValue(a, out o); po = Of(r, a); if (o == null || po == null) return true; Read(po, o, now); if (May(w, o, now) != 0 || !w.effects.Take()) { Refused++; return true; }
                        if (kind == 2) { c = c < 0 ? 0 : c > 60 ? 60 : c; v = v < 0 ? 0 : v > 3000 ? 3000 : v; }
                        else
                        {
                            bool stun = kind == 1; long at = stun ? o.stunAt : o.pullAt; int n = stun ? o.stunN : o.pullN; if (now - at > PvpRule.LessenFor) n = 0; double k = PvpRule.Lessen(n); if (k <= 0) return true; n++; if (stun) { o.stunN = n; o.stunAt = now; } else { o.pullN = n; o.pullAt = now; }
                            if (stun) { c = (int)((c < 0 ? 0 : c > 1600 ? 1600 : c) * k); v = 0; } else { double len = Math.Sqrt((double)c * c + (double)v * v), most = 600 * k; if (len > most && len > 0) { c = (int)(c * most / len); v = (int)(v * most / len); } }
                        }
                        Fought(w, now); Fought(o, now); Say(po, "V|e|" + p.id + "|" + kind + "|" + c + "|" + v); return true;
                    }
            }
            return PriceWord(r, p, w, rest, q, now); // PRICE
        }
        static void Fought(Who w, long now) { w.fightAt = now; if (w.state == 2) w.offAt = now + PvpRule.OffAfter; }

        // ---- how somebody stands, from what his game says of itself ----
        static bool Field(string s, int n, out int v) { v = 0; if (s == null) return false; int i = 0; for (; n > 0 && i < s.Length; i++) if (s[i] == ',') n--; if (n > 0 || i >= s.Length) return false; bool neg = s[i] == '-'; if (neg) i++; int k = i; for (; i < s.Length && s[i] != ','; i++) { int d = s[i] - '0'; if (d < 0 || d > 9 || v > 99999999) return false; v = v * 10 + d; } if (i == k) return false; if (neg) v = -v; return true; }
        void Read(Player p, Who w, long now)
        {
            if (p.stamp == w.stamp) return; w.stamp = p.stamp; int hp, fl; if (!Field(p.snap, 7, out hp) || !Field(p.snap, 8, out fl)) return; w.any = true; w.snapAt = now; w.place = p.place; w.flags = fl; w.hp = hp;
            if (p.place == 0 && (fl & PvpRule.Elsewhere) == 0)
            {
                // whoever comes faster than anything in the game can move has leapt
                if (now - w.wAt >= 1000) { long dx = p.x - w.wx, dz = p.z - w.wz; double d = Math.Sqrt((double)dx * dx + (double)dz * dz), s = (now - w.wAt) / 1000.0; if (w.wAt > 0 && d > PvpRule.LeapSpeed * Math.Min(s, 1.5)) w.leaptAt = now; /* a silence does not make a long way a walk */ w.wx = p.x; w.wz = p.z; w.wAt = now; }
                else { long dx = p.x - w.wx, dz = p.z - w.wz; if ((double)dx * dx + (double)dz * dz > (double)PvpRule.LeapSpeed * PvpRule.LeapSpeed) { w.leaptAt = now; w.wx = p.x; w.wz = p.z; w.wAt = now; } }
                w.x = p.x; w.z = p.z;
            }
            bool d2 = (fl & 2) != 0; if (d2 && !w.dash) w.dashAt = now; w.dash = d2; bool dn = (fl & 8) != 0; if (dn && !w.lies && now - w.liesAt > 20000) w.liesAt = now; w.lies = dn; /* lying on the ground after a fall to a creature: left alone for six seconds, once in twenty */
            if (w.down) { if ((fl & 8) == 0 && hp > 0 && now - w.fellAt > 1500 || now - w.fellAt > 8000) { w.down = false; w.life = hp > 0 ? Math.Min(hp, 60) : 60; w.shieldUntil = now + PvpRule.Shield; w.saidS = 0; } return; }
            if (hp <= w.life + 1) w.caught = true; if (hp < w.life) w.life = Math.Max(1, hp);
            else if (hp > w.life && !w.caught) { if (now - w.hitAt > 4000) w.caught = true; } /* until his game has shown that it knows of the blow, what it says of its life does not raise it */
            else if (hp > w.life && now - w.hitAt > 700) { if (now - w.fightAt > PvpRule.FightHolds) w.life = hp; else w.life += w.heal.Give(hp - w.life); }
        }
        // is he on ground where nobody is hurt? What only his own game says counts once the fight is over; where he stands counts unless he leapt there out of a fight
        static bool Safe(Who w, long now)
        {
            bool fight = now - w.fightAt < PvpRule.FightHolds; if (PvpRule.Said(w.place, w.flags)) return !fight;
            return PvpRule.Town(w.floor, w.x, w.z) && !(fight && now - w.leaptAt < PvpRule.FightHolds);
        }
        static bool Lies(Who w, long now) { return w.down || w.lies && now - w.liesAt < 6000; }
        static bool SafeToStrike(Who w) { return PvpRule.SafeGround(w.floor, w.place, w.flags, w.x, w.z); }
        int MarksOn(int id) { int n = 0; foreach (var e in who.Values) if (e.mine != null && e.mine.on == id) n++; return n; }
        static long Dist2(Who a, Who b) { long dx = a.x - b.x, dz = a.z - b.z; return dx * dx + dz * dz; }
        static bool Counts(Mark m, long now) { long from = m.ackAt != 0 ? m.ackAt : m.sentAt != 0 ? m.sentAt + PvpRule.AckWait : long.MaxValue / 2; return now >= from + PvpRule.MarkWarn; }
        static int Left(Mark m, long now) { long from = m.ackAt != 0 ? m.ackAt : (m.sentAt != 0 ? m.sentAt : now) + PvpRule.AckWait; long l = from + PvpRule.MarkWarn - now; return l < 0 ? 0 : l > 99999 ? 99999 : (int)l; }
        // may a mark b now? 0: yes
        int WhyNot(Who a, Who b, long now)
        {
            if (a.state == 0) return PvpRule.YouOff; if (b.state == 0) return PvpRule.TheyOff; if (!PvpRule.Near(a.level, b.level)) return PvpRule.LevelsApart; if (!a.any || !b.any) return PvpRule.NotThere;
            if (a.down || SafeToStrike(a)) return PvpRule.YouSafe; if (Safe(b, now)) return PvpRule.TheySafe; if (Lies(b, now) || now < b.shieldUntil) return PvpRule.Shielded;
            if (a.id == b.id) return PvpRule.NotThere; if (!a.open || !b.open || a.floor != b.floor) return PvpRule.Closed; if (a.mine != null) return PvpRule.OneMark; if (b.mine != null && b.mine.on == a.id) return PvpRule.OneMark; /* he marked me: I strike back without a mark */
            if (Dist2(a, b) > (long)PvpRule.MarkReach * PvpRule.MarkReach) return PvpRule.Far; long till; if (a.pause.TryGetValue(b.id, out till)) { if (till > now) return PvpRule.Paused; a.pause.Remove(b.id); }
            if (now - a.leaptAt < PvpRule.LeapWait || now - a.snapAt > PvpRule.Fresh) return PvpRule.JustCame; if (MarksOn(b.id) >= PvpRule.MostMarks) return PvpRule.Crowded; return 0;
        }
        // may a blow of a hurt b now? 0: yes
        int May(Who a, Who b, long now)
        {
            if (a.id == b.id || a.state == 0 || b.state == 0 || !a.open || !b.open || a.floor != b.floor) return PvpRule.Off; if (!a.any || !b.any) return PvpRule.NoMark;
            if (PvpRule.Marks) { if (a.mine != null && a.mine.on == b.id) { if (!Counts(a.mine, now)) return PvpRule.Warned; } else if (!(b.mine != null && b.mine.on == a.id)) return PvpRule.NoMark; }
            else { if (!PvpRule.Near(a.level, b.level)) return PvpRule.NoMark; long till; if (now < b.shieldUntil || a.pause.TryGetValue(b.id, out till) && till > now) return PvpRule.Down; }
            if (a.down || Lies(b, now)) return PvpRule.Down; if (SafeToStrike(a) || Safe(b, now)) return PvpRule.Safe;
            if (now - a.snapAt > PvpRule.Fresh || now - a.leaptAt < PvpRule.LeapWait) return PvpRule.TooFar; long reach = PvpRule.Reach(a.cls); if (Dist2(a, b) > reach * reach) return PvpRule.TooFar; return 0;
        }

        void End(Room r, Who by, Who on, int why, long now)
        {
            var m = by.mine; if (m == null) return; by.mine = null; by.pause[on.id] = now + (why == PvpRule.EndFall ? PvpRule.PauseFall : m.blows ? PvpRule.PauseUsed : PvpRule.PauseUnused); if (by.pause.Count > 64) { ids.Clear(); foreach (var e in by.pause) if (e.Value <= now) ids.Add(e.Key); foreach (var k in ids) by.pause.Remove(k); }
            string s = "V|m|" + m.nr + "|" + by.id + "|" + on.id + "|" + why; Say(Of(r, by.id), s); Say(Of(r, on.id), s); by.saidS = by.saidO = on.saidO = 0; Write(r, PvpRule.EvEnd, by, on, why);
        }
        void Fall(Room r, Who o, Who by, long now)
        {
            PriceFall(r, o, by, by.mine != null && by.mine.on == o.id ? by.mine : o.mine != null && o.mine.on == by.id ? o.mine : null, now); /* PRICE */ o.falls++; o.life = 0; o.down = true; o.fellAt = now; o.shieldUntil = now + PvpRule.Shield + 8000; o.stunN = o.pullN = 0; Falls++; Write(r, PvpRule.EvFall, by, o, 0);
            ended.Clear(); foreach (var e in who.Values) if (e.mine != null && (e.mine.on == o.id || e == o)) ended.Add(e.mine);
            foreach (var m in ended) { Who a, c; if (who.TryGetValue(m.by, out a) && who.TryGetValue(m.on, out c)) End(r, a, c, PvpRule.EndFall, now); }
            if (!PvpRule.Marks) by.pause[o.id] = now + PvpRule.PauseFall;
            string s = "V|k|" + o.id + "|" + by.id; Say(Of(r, o.id), s); Say(Of(r, by.id), s); o.saidS = by.saidS = 0;
        }

        /// somebody left for good (15 s after his line broke), or was sent away
        public void Gone(Room r, Player p)
        {
            int id = p.id; Who w; if (!who.TryGetValue(id, out w)) return; long now = Clock; ended.Clear(); foreach (var e in who.Values) if (e.mine != null && (e.mine.on == id || e == w)) ended.Add(e.mine);
            foreach (var m in ended) { Who a, c; if (who.TryGetValue(m.by, out a) && who.TryGetValue(m.on, out c)) End(r, a, c, PvpRule.EndGone, now); }
            { if (kept.Count > 256) { old.Clear(); foreach (var e in kept) if (now - e.Value.at > 600000) old.Add(e.Key); foreach (var k in old) kept.Remove(k); if (kept.Count > 256) kept.Clear(); } kept[Key(p)] = new Kept { at = now, level = w.level, until = w.state == 0 ? 0 : w.state == 2 ? w.offAt : now + PvpRule.OffAfter }; }
            PriceGone(r, p, w); /* PRICE */ who.Remove(id);
        }

        /// twenty times a second
        public void Beat(Room r)
        {
            beatN++; if (who.Count == 0 || beatN % 5 != 0) return; long now = Clock; bool any = false; if (beatN % 20 == 0) PriceBeat(r, now); /* PRICE: once a second */
            foreach (var w in who.Values) { var p = Of(r, w.id, true); if (p == null) continue; Read(p, w, now); w.floor = FloorOf(p); w.open = Fights(w.floor); if (!w.open && w.state != 0) { w.state = 0; w.saidS = 0; } if (w.state == 2 && now >= w.offAt && w.mine == null && MarksOn(w.id) == 0 && !Priced(w) /* PRICE */) { w.state = 0; w.saidS = 0; } if (w.state != 0) any = true; }
            // marks that are over
            ended.Clear(); foreach (var a in who.Values)
            {
                var m = a.mine; if (m == null) continue; Who o; if (!who.TryGetValue(m.on, out o)) { ended.Add(m); m.farAt = -1; continue; }
                if (m.sentAt == 0 && Of(r, o.id) == null && now - m.at > 1000) m.sentAt = m.at; /* his line is broken: the time runs without him */
                long since = Math.Max(m.blowAt, m.at); if (now - since > PvpRule.MarkIdle + PvpRule.MarkWarn + PvpRule.AckWait) { m.farAt = -2; ended.Add(m); continue; }
                if (a.state == 0 || o.state == 0) { m.farAt = -4; ended.Add(m); continue; }
                bool far = Dist2(a, o) > (long)PvpRule.MarkFar * PvpRule.MarkFar; if (!far) m.farAt = 0; else if (m.farAt == 0) m.farAt = now; else if (now - m.farAt > PvpRule.FarFor) { m.farAt = -3; ended.Add(m); continue; }
                bool safe = Safe(o, now) || SafeToStrike(a) && now - a.fightAt >= PvpRule.FightHolds; if (!safe) m.safeAt = 0; else if (m.safeAt == 0) m.safeAt = now; else if (now - m.safeAt > PvpRule.FarFor) { m.farAt = -5; ended.Add(m); }
            }
            foreach (var m in ended) { Who a, o; if (!who.TryGetValue(m.by, out a)) continue; if (!who.TryGetValue(m.on, out o)) { a.mine = null; a.saidS = a.saidO = 0; continue; } End(r, a, o, m.farAt == -2 ? PvpRule.EndIdle : m.farAt == -3 ? PvpRule.EndFar : m.farAt == -4 ? PvpRule.EndOff : m.farAt == -5 ? PvpRule.EndSafe : PvpRule.EndGone, now); }
            // to each how he stands, and how the others stand for him: at once when it changed, else now and then
            foreach (var w in who.Values)
            {
                var p = Of(r, w.id); if (p == null) continue; var m = w.mine;
                b.Length = 0; b.Append("V|s|").Append(w.state).Append('|').Append(w.state == 2 ? (int)Math.Max(0, (w.offAt - now + 999) / 1000) : 0).Append('|').Append((int)Math.Ceiling(w.life)).Append('|').Append(w.falls).Append('|').Append(now < w.shieldUntil ? (int)((w.shieldUntil - now + 999) / 1000) : 0).Append('|').Append(m != null ? m.on : 0).Append('|').Append(m != null ? (Left(m, now) + 499) / 500 * 500 : 0).Append('|').Append(SafeToStrike(w) ? 1 : 0).Append('|').Append(w.open ? 1 : 0).Append('|').Append(PriceRule.Knows); /* PRICE: an older game reads over it */
                string s = b.ToString(); if (s != w.lastS || now - w.saidS >= 1000) { w.lastS = s; w.saidS = now; p.line.Say(s); }
                if (!any && w.lastO == "V|o") continue; b.Length = 0; b.Append("V|o");
                foreach (var o in who.Values)
                {
                    if (o == w) continue; bool iHim = m != null && m.on == o.id, heMe = o.mine != null && o.mine.on == w.id; if (o.state == 0 && !iHim && !heMe) continue; var rel = iHim ? m : heMe ? o.mine : null;
                    if (heMe && o.mine.sentAt == 0) o.mine.sentAt = now; int f = (o.state != 0 ? 1 : 0) | (iHim ? 2 : 0) | (heMe ? 4 : 0) | (rel != null && Counts(rel, now) ? 8 : 0) | (heMe && o.mine.ackAt == 0 ? 16 : 0);
                    b.Append('|').Append(o.id).Append(',').Append(o.level).Append(',').Append(f).Append(',').Append(PvpRule.Marks ? WhyNot(w, o, now) : MayStand(w, o, now)).Append(',').Append(rel != null ? rel.nr : 0).Append(',').Append(rel != null ? (Left(rel, now) + 499) / 500 * 500 : 0);
                }
                s = b.ToString(); if (s != w.lastO || now - w.saidO >= 2000) { w.lastO = s; w.saidO = now; p.line.Say(s); }
            }
        }
        // without marks: can the two hurt each other as they stand (distance aside)?
        int MayStand(Who a, Who b, long now) { if (!a.open || !b.open || a.floor != b.floor) return PvpRule.Closed; if (a.state == 0) return PvpRule.YouOff; if (b.state == 0) return PvpRule.TheyOff; if (!PvpRule.Near(a.level, b.level)) return PvpRule.LevelsApart; if (a.down || SafeToStrike(a)) return PvpRule.YouSafe; if (Safe(b, now)) return PvpRule.TheySafe; long till; if (b.down || now < b.shieldUntil) return PvpRule.Shielded; if (a.pause.TryGetValue(b.id, out till) && till > now) return PvpRule.Paused; return 0; }
    }
}
#endif
