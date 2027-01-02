// A price on your head (Owen; built by Anton, 31 December): the rules alone, all their numbers, and the book in which the server keeps prices and the day's limits.
// Nothing of Unity and nothing of the line in here, so that the server (NetPriceServer.cs) and the game (Pvp.cs, PvpNetCore.cs) reckon with the very same file,
// and so that it can be tested by itself. The server program compiles this file too (C# 7.3): copy it into the folder server together with NetPriceServer.cs.
// All of it sleeps where players do not fight (PvpRule.Fights): on Floor One nothing of it happens.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace SpireRules
{
    public static class PriceRule
    {
        /// what the server puts at the end of how a player stands (the word s), so that a game knows it may say the words of this file at all
        public const string Knows = "1";
        // ---- deeds: points ----
        public const int WeakerBase = 2;        // felling somebody of a lower level whom one marked: so much, and one more for every further level below
        public const int NoAnswer = 3;          // felling somebody one marked who never landed a blow
        public const int SpreeFrom = 3;         // the third and every later player one marked and felled within SpreeFor
        public const int SpreePoints = 2;
        public const int SpreeFor = 600000;     // ms
        public const int Rob = 2;               // robbing a townsman (the game has none of it yet: PriceRule.Robbed is the one number, Pvp.Robbed the one call)
        public const int MostPoints = 30;
        /// the steps of a price: from so many points on
        static readonly int[] From = { 3, 7, 12, 18, 25 };
        /// ... and what stands on the head at each step, in marks. Never more
        static readonly int[] Sums = { 0, 10, 20, 35, 50, 70 };
        public const int Steps = 5, MostSum = 70;
        /// one point fades after so long in the game on a floor where players fight, without a bad deed
        public const int FadeEvery = 600000;
        // ---- paying ----
        public const int FundMost = 15;         // of one reward, at most so much comes from nowhere (the rest is the villain's own)
        public const int FundDay = 150;         // ... and so much in a day for the whole server
        public const int HunterHunts = 3;       // rewards one hunter can collect in a day
        public const int HunterMarks = 100;     // ... and marks
        public const int VillainPaid = 2;       // how often the price on one villain is paid out in a day
        public const int PayOffs = 2;           // how often one villain can pay the guard in a day
        public const int Company = 120;         // whoever stood within CompanyNear of the villain for so many seconds without a mark between them is his company
        public const int CompanyNear = 2000;    // cm
        public const int PurseFresh = 90000;    // what a game said of its purse counts for so long
        public const int MostPurse = 9999;

        public static int Step(int points) { int s = 0; while (s < From.Length && points >= From[s]) s++; return s; }
        public static int Sum(int step) { return Sums[step < 0 ? 0 : step > Steps ? Steps : step]; }
        public static int PointsOf(int step) { return step <= 0 ? 0 : From[(step > Steps ? Steps : step) - 1]; }
        /// what the guard takes to wipe the slate: more than the price is worth
        public static int PayOff(int sum) { return sum <= 0 ? 0 : sum + sum / 2 + 10; }

        /// what felling a player is worth in points. byMarked: the one who felled had marked the other (false: the fallen one began it, which is a fair fight).
        /// answered: the fallen one landed a blow. earlier: how many others the feller had marked and felled within SpreeFor before this one.
        /// A fallen one with a price on his own head is never a bad deed (that is hunting), and the caller does not ask for him
        public static int Deed(bool byMarked, int byLevel, int onLevel, bool answered, int earlier)
        {
            if (!byMarked) return 0; int p = 0;
            if (onLevel < byLevel) p += WeakerBase + Math.Min(3, byLevel - onLevel) - 1;
            if (!answered) p += NoAnswer;
            if (earlier + 1 >= SpreeFrom) p += SpreePoints;
            return p;
        }
        public static int Robbed(int worth) { return Rob; }

        /// who pays what of a reward. purse: the villain's marks as far as the server knows them. fundLeft: what the day's fund still holds.
        /// hunterLeft: what the hunter may still collect today
        public static void Split(int sum, int purse, int fundLeft, int hunterLeft, out int fromVillain, out int fromFund)
        {
            if (sum > MostSum) sum = MostSum; if (sum < 0) sum = 0; if (purse < 0) purse = 0; if (fundLeft < 0) fundLeft = 0; if (hunterLeft < 0) hunterLeft = 0; if (sum > hunterLeft) sum = hunterLeft;
            fromVillain = Math.Min(sum, purse); fromFund = Math.Min(Math.Min(sum - fromVillain, FundMost), fundLeft);
        }

        // why there is no reward, or no clean slate at the guard
        public const int Ok = 0, Kin = 1, SameHome = 2, PairToday = 3, HunterDone = 4, VillainDone = 5, NoPrice = 6, NotInTown = 7, TooLittle = 8, InFight = 9, GuardDone = 10, Nothing = 11;
        public static string Say(int why)
        {
            switch (why)
            {
                case Kin: return "No reward: friends and companions do not collect"; case SameHome: return "No reward for this one"; case PairToday: return "No reward: you two met once today already";
                case HunterDone: return "No reward: you have collected enough for today"; case VillainDone: return "No reward: this price was paid out twice today already"; case NoPrice: return "There is no price on your head";
                case NotInTown: return "The guard is in the city"; case TooLittle: return "Not enough marks"; case InFight: return "Not in the middle of a fight"; case GuardDone: return "The guard has taken your marks twice today. Tomorrow again"; case Nothing: return "No reward: there was nothing left to pay";
            }
            return "";
        }
        /// where somebody is, only roughly. 0: not in the game
        public static string Where(int floor) { return floor <= 0 ? "away" : floor == 1 ? "Floor One" : floor == 2 ? "Floor Two" : floor == 3 ? "Floor Three" : "Floor " + floor; }
        public static int Day(DateTime utc) { return (int)(utc.Ticks / TimeSpan.TicksPerDay); }
    }

    /// one price. key: class and name; points and the time towards the next fading
    public class PriceEntry { public string key = "", name = ""; public int points, floor; public long cleanMs; public int Step { get { return PriceRule.Step(points); } } public int Sum { get { return PriceRule.Sum(Step); } } }

    /// the server's book: prices by name, and what was paid today. One thread at a time (the server holds its gate). Keys that begin with "n:" are names and are written
    /// into the file; keys that begin with "h:" are addresses as a number of this run and are forgotten with it
    public class PriceBook
    {
        readonly Dictionary<string, PriceEntry> all = new Dictionary<string, PriceEntry>(); readonly Dictionary<string, int[]> count = new Dictionary<string, int[]>(); readonly HashSet<string> pairs = new HashSet<string>();
        int day, fund; public bool Dirty; public int Fund { get { return fund; } } public int Count { get { return all.Count; } } public int Today { get { return day; } }
        public const int Most = 2000;
        public static string KeyOf(string name, string cls) { return (cls ?? "") + ":" + (name ?? ""); }
        /// a new day forgets the day's limits, never a price
        public void Day(int d) { if (d == day) return; day = d; count.Clear(); pairs.Clear(); fund = 0; Dirty = true; }
        public PriceEntry Find(string key) { PriceEntry e; return all.TryGetValue(key, out e) ? e : null; }
        public PriceEntry Get(string key, string name)
        {
            PriceEntry e; if (all.TryGetValue(key, out e)) return e; if (all.Count >= Most) Prune(); if (all.Count >= Most) return null; all[key] = e = new PriceEntry { key = key, name = name }; return e;
        }
        /// give a price to another name (the same player came back under another one)
        public void Move(PriceEntry e, string key, string name) { if (e == null || all.ContainsKey(key)) return; all.Remove(e.key); e.key = key; e.name = name; all[key] = e; Dirty = true; }
        public void Add(PriceEntry e, int points) { if (e == null || points <= 0) return; e.points = Math.Min(PriceRule.MostPoints, e.points + points); e.cleanMs = 0; Dirty = true; }
        public void Clear(PriceEntry e) { if (e == null) return; e.points = 0; e.cleanMs = 0; Dirty = true; }
        /// so much time in the game without a bad deed: points fade. true: the step changed
        public bool Fade(PriceEntry e, long ms)
        {
            if (e == null || e.points <= 0 || ms <= 0) return false; int was = e.Step; e.cleanMs += ms; while (e.cleanMs >= PriceRule.FadeEvery && e.points > 0) { e.cleanMs -= PriceRule.FadeEvery; e.points--; Dirty = true; } if (e.points <= 0) e.cleanMs = 0; return e.Step != was;
        }
        void Prune() { var gone = new List<string>(); foreach (var e in all.Values) if (e.points <= 0) gone.Add(e.key); foreach (var k in gone) all.Remove(k); }
        int[] C(string k) { int[] c; if (!count.TryGetValue(k, out c)) { if (count.Count > 4 * Most) return new int[4]; count[k] = c = new int[4]; } return c; }
        int Seen(string k, int i) { int[] c; return k != null && count.TryGetValue(k, out c) ? c[i] : 0; }
        static string Pair(string a, string b) { return string.CompareOrdinal(a, b) < 0 ? a + ">" + b : b + ">" + a; }
        /// may this hunter collect on this villain today? Each has two keys: the name and the address. 0: yes. left: what the hunter may still collect
        public int Why(string hunterName, string hunterHome, string villainName, string villainHome, out int left)
        {
            left = 0; if (hunterHome != null && hunterHome == villainHome) return PriceRule.SameHome; if (hunterName == villainName) return PriceRule.SameHome;
            if (pairs.Contains(Pair(hunterName, villainName)) || hunterHome != null && villainHome != null && pairs.Contains(Pair(hunterHome, villainHome))) return PriceRule.PairToday;
            if (Math.Max(Seen(hunterName, 0), Seen(hunterHome, 0)) >= PriceRule.HunterHunts) return PriceRule.HunterDone; left = PriceRule.HunterMarks - Math.Max(Seen(hunterName, 1), Seen(hunterHome, 1)); if (left <= 0) { left = 0; return PriceRule.HunterDone; }
            if (Math.Max(Seen(villainName, 2), Seen(villainHome, 2)) >= PriceRule.VillainPaid) return PriceRule.VillainDone; return 0;
        }
        public int FundLeft { get { return Math.Max(0, PriceRule.FundDay - fund); } }
        /// a reward was paid: count it
        public void Paid(string hunterName, string hunterHome, string villainName, string villainHome, int marks, int fromFund)
        {
            foreach (var k in new[] { hunterName, hunterHome }) if (k != null) { var c = C(k); c[0]++; c[1] += marks; }
            foreach (var k in new[] { villainName, villainHome }) if (k != null) C(k)[2]++;
            if (pairs.Count < 8 * Most) { pairs.Add(Pair(hunterName, villainName)); if (hunterHome != null && villainHome != null) pairs.Add(Pair(hunterHome, villainHome)); } fund += fromFund < 0 ? 0 : fromFund; Dirty = true;
        }
        public bool MayPayOff(string name, string home) { return Math.Max(Seen(name, 3), Seen(home, 3)) < PriceRule.PayOffs; }
        public void PaidOff(string name, string home) { if (name != null) C(name)[3]++; if (home != null) C(home)[3]++; Dirty = true; }
        /// the highest prices, for the list in the book
        public void Top(List<PriceEntry> into, int n)
        {
            into.Clear(); foreach (var e in all.Values) { if (e.Step <= 0) continue; int i = into.Count; while (i > 0 && (into[i - 1].points < e.points || into[i - 1].points == e.points && string.CompareOrdinal(into[i - 1].key, e.key) > 0)) i--; if (i < n) { into.Insert(i, e); if (into.Count > n) into.RemoveAt(n); } }
        }

        // ---- the small file beside the server program. Lines: P|key|points|cleanMs   D|day|fund   C|key|hunts|marks|paid|guard   X|pair ----
        static string Clean(string s) { var b = new StringBuilder(); foreach (char c in s ?? "") if (c != '|' && c != '\n' && c != '\r' && !char.IsControl(c)) b.Append(c); return b.ToString(); }
        public string Text()
        {
            var b = new StringBuilder(); b.Append("D|").Append(day).Append('|').Append(fund).Append('\n');
            foreach (var e in all.Values) if (e.points > 0) b.Append("P|").Append(Clean(e.key)).Append('|').Append(e.points).Append('|').Append(e.cleanMs).Append('\n');
            foreach (var c in count) if (c.Key.StartsWith("n:", StringComparison.Ordinal)) b.Append("C|").Append(Clean(c.Key)).Append('|').Append(c.Value[0]).Append('|').Append(c.Value[1]).Append('|').Append(c.Value[2]).Append('|').Append(c.Value[3]).Append('\n');
            foreach (var p in pairs) if (p.StartsWith("n:", StringComparison.Ordinal)) b.Append("X|").Append(Clean(p)).Append('\n');
            return b.ToString();
        }
        static bool N(string s, int lo, int hi, out int v) { return int.TryParse(s, NumberStyles.None, CultureInfo.InvariantCulture, out v) && v >= lo && v <= hi; }
        /// reads what Text wrote. Lines it does not understand are left out; nothing throws. today: limits of another day are not taken over
        public void Read(string text, int today)
        {
            all.Clear(); count.Clear(); pairs.Clear(); fund = 0; day = today; if (text == null || text.Length > 4000000) return; bool sameDay = false; int a, b2, c, d;
            foreach (var raw in text.Split('\n'))
            {
                var line = raw.TrimEnd('\r'); if (line.Length < 3 || line.Length > 400 || line[1] != '|') continue; var q = line.Split('|');
                switch (line[0])
                {
                    case 'D': if (q.Length == 3 && N(q[1], 0, int.MaxValue, out a) && N(q[2], 0, 1000000, out b2)) { sameDay = a == today; if (sameDay) fund = b2; } break;
                    case 'P': if (q.Length == 4 && q[1].Length > 0 && q[1].Length <= 60 && q[1].IndexOf(':') > 0 && N(q[2], 1, PriceRule.MostPoints, out a) && N(q[3], 0, PriceRule.FadeEvery, out b2) && all.Count < Most) all[q[1]] = new PriceEntry { key = q[1], name = q[1].Substring(q[1].IndexOf(':') + 1), points = a, cleanMs = b2 }; break;
                    case 'C': if (sameDay && q.Length == 6 && q[1].StartsWith("n:", StringComparison.Ordinal) && q[1].Length <= 62 && N(q[2], 0, 100000, out a) && N(q[3], 0, 10000000, out b2) && N(q[4], 0, 100000, out c) && N(q[5], 0, 100000, out d) && count.Count < 4 * Most) count[q[1]] = new[] { a, b2, c, d }; break;
                    case 'X': if (sameDay && q.Length == 2 && q[1].StartsWith("n:", StringComparison.Ordinal) && q[1].Length <= 130 && pairs.Count < 8 * Most) pairs.Add(q[1]); break;
                }
            }
            Dirty = false;
        }
    }
}
