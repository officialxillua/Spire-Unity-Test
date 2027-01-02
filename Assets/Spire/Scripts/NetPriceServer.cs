// The server's part of a price on your head, here only for the test run in the editor. Its home is the folder server (NetPriceServer.cs, with PriceCore.cs); change it there and copy it.
#if UNITY_EDITOR
#define PVP_TRY // the editor's own server can be told to give somebody a price, for the stand-in of the developer menu. The server program has no such line
// A price on your head, the server's part (Owen; built by Anton, 31 December). Whoever marks and fells weaker players, players who never struck back, or many in a
// short time gets a price; whoever fells him collects it. The rules, the numbers and the book are PriceRule and PriceBook (PriceCore.cs); this file is the other half
// of the class Pvp (NetPvpServer.cs), which calls in here where a line is marked PRICE. Plain C#, no packages, .NET Framework 4.8 and .NET 8.
// It all sleeps where players do not fight: on Floor One no word of it is weighed or said.
// Words, all whole numbers, all begin with V|. A game says them only when the server's word s ended in PriceRule.Knows:
//   from a game:  b|purse|id,id,..     every four seconds: my marks (up to 9999) and who of this room is my friend or rides with me
//                 c|nr                 I have the word p with this number
//                 g|marks              I pay the guard so much to wipe my slate          l|0    the list for the book, please
//                 d|1|worth            I have robbed a townsman (the game cannot do that yet)
//   to a game:    q|id,step,sum|...    who in this room has a price on his head (said again and again)
//                 p|nr|kind|a|b        said until the game has it: 1 you collected a marks on b; 2 a of your marks went to b, your slate is clean;
//                                      3 the guard took a marks, your slate is clean; 4 the guard says no, why a; 5 a price on you, step a, b marks; 6 no reward, why a
//                 l|name,step,sum,floor|...   the highest prices; floor 0: not in the game just now
using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using SpireRules;

namespace SpireServer
{
    partial class Pvp
    {
        /// the one book of the whole server
        public static readonly PriceBook Book = new PriceBook();
        static readonly HashSet<string> here = new HashSet<string>(); static readonly Dictionary<string, string> alias = new Dictionary<string, string>(); static readonly List<PriceEntry> top = new List<PriceEntry>();
        static string keep; static long savedAt; static int dueNr = new Random().Next(1, 500000000);
        class Due { public int nr; public string text; public long at; public int kind, a; }
#if PVP_TRY
        /// only where PVP_TRY is set (the editor, the tests): where somebody comes from, made up from his name and his true address; give somebody a price
        public static Func<string, string, string> TryHome; public static volatile int TryGiveId, TryGiveStep; /* a test that sets the clock ahead does not want prices to fade meanwhile */ public static bool TryNoFade;
#endif
        static int Today { get { return PriceRule.Day(DateTime.UtcNow.AddMilliseconds(Ahead)); } }
        static string HomeOf(Player p)
        {
#if PVP_TRY
            var t = TryHome; if (t != null) return "h:" + t(p.name, p.home ?? "");
#endif
            return "h:" + (p.home ?? "");
        }
#if PVP_TRY
        static bool Fades { get { return !TryNoFade; } }
#else
        const bool Fades = true;
#endif
        static bool Priced(Who w) { return w.pr != null && w.pr.Step > 0; }
        static bool PriceLetter(char c) { return c == 'b' || c == 'c' || c == 'g' || c == 'l' || c == 'd'; }

        // ---- the small file beside the server program. Without it everything is kept only while the server runs ----
        /// read the book from this file now, and keep it there from now on
        public static void Open(string path)
        {
            lock (Book) { keep = path; try { if (File.Exists(path)) Book.Read(File.ReadAllText(path, Encoding.UTF8), Today); } catch (Exception) { } Book.Day(Today); Book.Dirty = false; }
        }
        public static void Save(bool now)
        {
            lock (Book)
            {
                if (keep == null || !Book.Dirty || !now && Relay.Now - savedAt < 20000) return; savedAt = Relay.Now; Book.Dirty = false;
                try { string tmp = keep + ".new"; File.WriteAllText(tmp, Book.Text(), new UTF8Encoding(false)); if (File.Exists(keep)) File.Replace(tmp, keep, null); else File.Move(tmp, keep); } catch (Exception) { }
            }
        }

        // somebody the server hears of for the first time: his name, his address, his price if he has one
        void PriceMeet(Player p, Who w, long now)
        {
            lock (Book)
            {
                Book.Day(Today); string key = PriceBook.KeyOf(p.name, p.cls); if (here.Contains(key)) key += "#" + p.id; /* two of the same name and class in two rooms */ here.Add(key);
                w.priceKey = key; w.nameKey = "n:" + key; w.homeKey = HomeOf(p); w.fadeAt = now; var e = Book.Find(key);
                if (e == null || e.Step == 0)
                {
                    // the same one under another name: the price comes along
                    string was; if (alias.TryGetValue(w.homeKey + "|" + p.cls, out was) && was != key && !here.Contains(was)) { var o = Book.Find(was); if (o != null && o.Step > 0) { if (e != null) Book.Clear(e); Book.Move(o, key + "~", p.name); if (o.key == key + "~") { w.priceKey = o.key; w.nameKey = "n:" + o.key; here.Remove(key); here.Add(o.key); e = o; } } }
                }
                w.pr = e; if (e != null) e.floor = w.floor;
            }
        }
        void PriceGone(Room r, Player p, Who w)
        {
            lock (Book) { here.Remove(w.priceKey); if (w.pr != null) w.pr.floor = 0; }
            if (w.due != null) foreach (var d in w.due) if (d.kind == 1) { var o = Out; if (o != null) o(d.a + " marks of a price did not reach " + p.name + ": gone"); }
        }

        void Send(Room r, Who w, int kind, int a, int b)
        {
            if (!w.aware) return; if (w.due == null) w.due = new List<Due>(); if (w.due.Count >= 8) w.due.RemoveAt(0);
            if (dueNr >= int.MaxValue - 2) dueNr = 1; var d = new Due { nr = ++dueNr, kind = kind, a = a, at = Clock }; d.text = "V|p|" + d.nr + "|" + kind + "|" + a + "|" + b; w.due.Add(d); Say(Of(r, w.id), d.text);
        }
        static bool Kin(Who a, Who b)
        {
            if (a.kin != null && a.kin.Contains(b.id) || b.kin != null && b.kin.Contains(a.id)) return true; int n;
            return a.near != null && a.near.TryGetValue(b.id, out n) && n >= PriceRule.Company || b.near != null && b.near.TryGetValue(a.id, out n) && n >= PriceRule.Company;
        }

        // more points on somebody's head
        void Give(Room r, Who w, Player p, int points, long now)
        {
            if (points <= 0) return; int was, st, sum;
            lock (Book)
            {
                Book.Day(Today); if (w.pr == null) w.pr = Book.Get(w.priceKey, p.name); if (w.pr == null) return; was = w.pr.Step; Book.Add(w.pr, points); w.pr.floor = w.floor; st = w.pr.Step; sum = w.pr.Sum;
                if (st > 0) { if (alias.Count > 4096) alias.Clear(); alias[w.homeKey + "|" + p.cls] = w.priceKey; }
            }
            w.fadeAt = now; if (st > was) { Send(r, w, 5, st, sum); var o = Out; if (o != null) o("A price is on the head of " + p.name + ": step " + st + ", " + sum + " marks"); Save(true); }
            if (st > 0 && w.open && w.state != 1) { w.state = 1; w.saidS = 0; }
        }

        // o fell to by. mk: the mark that stood between them
        void PriceFall(Room r, Who o, Who by, Mark mk, long now)
        {
            Player pb = Of(r, by.id, true), po = Of(r, o.id, true); if (pb == null || po == null || !by.open) return;
            if (Priced(o)) { Reward(r, by, o, pb, po, now); return; }
            if (Kin(by, o) || by.homeKey == o.homeKey) return; /* friends, and two games in one house, make no villain */
            bool byMarked = mk != null && mk.by == by.id; int earlier = 0;
            if (byMarked) { if (by.felled == null) by.felled = new List<long>(); by.felled.RemoveAll(t => now - t > PriceRule.SpreeFor); earlier = by.felled.Count; if (by.felled.Count < 16) by.felled.Add(now); }
            Give(r, by, pb, PriceRule.Deed(byMarked, by.level, o.level, mk != null && mk.back, earlier), now);
        }
        void Reward(Room r, Who h, Who v, Player ph, Player pv, long now)
        {
            var o = Out; if (!h.aware) { if (o != null) o(pv.name + " (a price on his head) fell to " + ph.name + ", whose game is too old to collect"); return; }
            int why, left = 0, fromV = 0, fromFund = 0, sum;
            lock (Book)
            {
                Book.Day(Today); sum = v.pr.Sum; why = Kin(h, v) ? PriceRule.Kin : Book.Why(h.nameKey, h.homeKey, v.nameKey, v.homeKey, out left);
                if (why == 0) { PriceRule.Split(sum, v.aware && now - v.purseAt <= PriceRule.PurseFresh ? v.purse : 0, Book.FundLeft, left, out fromV, out fromFund); if (fromV + fromFund <= 0) why = PriceRule.Nothing; }
                if (why == 0) { Book.Paid(h.nameKey, h.homeKey, v.nameKey, v.homeKey, fromV + fromFund, fromFund); Book.Clear(v.pr); }
            }
            if (why != 0) { Send(r, h, 6, why, v.id); if (o != null) o(pv.name + " (a price on his head) fell to " + ph.name + ": no reward (" + why + ")"); return; }
            Send(r, h, 1, fromV + fromFund, v.id); Send(r, v, 2, fromV, h.id); v.purse = Math.Max(0, v.purse - fromV); if (v.near != null) v.near.Clear(); if (v.felled != null) v.felled.Clear();
            if (o != null) o(ph.name + " collected the price on " + pv.name + ": " + (fromV + fromFund) + " marks (" + fromV + " his own)"); Save(true);
        }
        void PayOff(Room r, Player p, Who w, int marks, long now)
        {
            int why = 0, cost = 0;
            if (!Priced(w)) why = PriceRule.NoPrice;
            else if (w.place != 0 || !w.any || !PvpRule.Town(w.floor, w.x, w.z)) why = PriceRule.NotInTown;
            else if (w.mine != null || MarksOn(w.id) > 0 || now - w.fightAt < PvpRule.FightHolds) why = PriceRule.InFight;
            else lock (Book)
                {
                    Book.Day(Today); cost = PriceRule.PayOff(w.pr.Sum); if (marks < cost) why = PriceRule.TooLittle; else if (!Book.MayPayOff(w.nameKey, w.homeKey)) why = PriceRule.GuardDone;
                    else { Book.PaidOff(w.nameKey, w.homeKey); Book.Clear(w.pr); }
                }
            if (why != 0) { Send(r, w, 4, why, 0); return; }
            Send(r, w, 3, cost, 0); if (w.near != null) w.near.Clear(); if (w.felled != null) w.felled.Clear(); var o = Out; if (o != null) o(p.name + " paid the guard " + cost + " marks: the slate is clean"); Save(true);
        }

        // the words of this file. false: not understood
        bool PriceWord(Room r, Player p, Who w, string rest, string[] q, long now)
        {
            int a, c;
            switch (rest[0])
            {
                case 'b':
                    {
                        if (q.Length != 3 || !Num(q[1], 0, PriceRule.MostPurse, out a)) return false; if (w.kin != null) w.kin.Clear();
                        if (q[2].Length > 0) { var ids = q[2].Split(','); if (ids.Length > 16) return false; foreach (var s in ids) { if (!Num(s, 1, int.MaxValue, out c)) return false; if (c == p.id) continue; if (w.kin == null) w.kin = new HashSet<int>(); w.kin.Add(c); } }
                        w.aware = true; w.purse = a; w.purseAt = now; return true;
                    }
                case 'c': if (q.Length != 2 || !Num(q[1], 1, int.MaxValue, out a)) return false; if (w.due != null) for (int i = w.due.Count - 1; i >= 0; i--) if (w.due[i].nr == a) w.due.RemoveAt(i); return true;
                case 'g': if (q.Length != 2 || !Num(q[1], 0, 1000000, out a)) return false; if (!w.aware) return true; PayOff(r, p, w, a, now); return true;
                case 'l':
                    {
                        if (q.Length != 2) return false; if (now - w.listAt < 2500) return true; w.listAt = now; b.Length = 0; b.Append("V|l");
                        lock (Book) { Book.Top(top, 8); foreach (var e in top) b.Append('|').Append(e.name).Append(',').Append(e.Step).Append(',').Append(e.Sum).Append(',').Append(e.floor); }
                        Say(p, b.ToString()); return true;
                    }
                case 'd': if (q.Length != 3 || !Num(q[1], 1, 1, out a) || !Num(q[2], 0, 1000000, out c)) return false; if (!w.misdeeds.Take()) return true; Give(r, w, p, PriceRule.Robbed(c), now); return true;
            }
            return false;
        }

        // once a second: fading, the switch of whoever has a price, his company, the words that must arrive, the sign at the names
        void PriceBeat(Room r, long now)
        {
            bool anyAware = false, anyPriced = false;
#if PVP_TRY
            { int gid = TryGiveId; Who g; if (gid != 0 && who.TryGetValue(gid, out g)) { TryGiveId = 0; var pg = Of(r, gid, true); if (pg != null) { lock (Book) { if (g.pr != null) Book.Clear(g.pr); } Give(r, g, pg, PriceRule.PointsOf(TryGiveStep), now); } } }
#endif
            foreach (var w in who.Values)
            {
                var p = Of(r, w.id); if (w.aware) anyAware = true;
                if (w.pr != null && w.pr.points > 0) { if (p != null && w.open && Fades) lock (Book) Book.Fade(w.pr, now - w.fadeAt); w.pr.floor = w.floor; }
                w.fadeAt = now; bool pr = Priced(w) && w.open;
                if (pr)
                {
                    anyPriced = true; if (w.state != 1) { w.state = 1; w.saidS = 0; }
                    // who keeps him company: near him for long, and no mark between the two
                    if (w.any && w.place == 0) foreach (var o in who.Values)
                        {
                            if (o == w || !o.any || o.place != 0 || o.floor != w.floor || w.mine != null && w.mine.on == o.id || o.mine != null && o.mine.on == w.id || Dist2(w, o) > (long)PriceRule.CompanyNear * PriceRule.CompanyNear) continue;
                            if (w.near == null) w.near = new Dictionary<int, int>(); int n; w.near.TryGetValue(o.id, out n); if (n < 100000 && (n > 0 || w.near.Count < 64)) w.near[o.id] = n + 1;
                        }
                }
                if (w.due != null && w.due.Count > 0 && p != null) foreach (var d in w.due) if (now - d.at >= 900) { d.at = now; p.line.Say(d.text); }
            }
            if (anyAware)
            {
                b.Length = 0; b.Append("V|q"); if (anyPriced) foreach (var w in who.Values) if (Priced(w) && w.open) b.Append('|').Append(w.id).Append(',').Append(w.pr.Step).Append(',').Append(w.pr.Sum);
                string s = b.ToString(); foreach (var w in who.Values) { if (!w.aware) continue; var p = Of(r, w.id); if (p == null) continue; if (s != w.lastQ || now - w.saidQ >= 3000) { w.lastQ = s; w.saidQ = now; p.line.Say(s); } }
            }
            Save(false);
        }
    }
}
#endif
