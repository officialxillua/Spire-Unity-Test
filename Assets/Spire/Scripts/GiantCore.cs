// Fishing with giants (Felix, 31 December; Owen: "Most fish are normal. Now and then somebody hooks one so big that other players have to help pull it in."
// and: "Have it big fish that will sometimes surface as a mini boss. The harder the fish the more people it needs to catch, the stronger the mini boss and
// the more likely. These drop the fish and a trophy if its a really big fish").
// Here are the rules, the numbers and the words, without Unity, so that they can be tried alone and over bad lines. Giants.cs lays them on the game,
// GiantBody.cs draws the fish, GiantFoe.cs is the fish when it has come up to fight.
// ONE game decides: that of the player who hooked it (GiantHost). It says how the fight stands once a second and at every change to all who are near:
//   giant|nr|kind|step|phase|age|seed|x|z|y|line|hands|bx|bz|byaw|hp|max|atk|akind|aage|ayaw|cm|why|paid
//   nr    the number of this fight, it grows from one start of a game to the next. kind which giant, step 0 big to 3 legendary
//   phase 1 they pull, 2 it comes up (announced), 3 it fights on the bank, 4 landed, 5 it got away. age ms since the fight began (so everybody knows the beats)
//   x z y where it was hooked, cm. line 0 (at the bank) to 1000 (all line out). hands: who holds the line, "12,15"
//   bx bz byaw where it lies on the bank; hp max its life; atk the how-manieth blow, akind 0 tail 1 wave 2 lunge, aage ms since it began, ayaw where it goes (hundredths)
//   cm its length, why: 0 landed, 1 beaten on the bank, 2 the line ran out, 3 the hook tore out, 4 the angler let go, 5 it slid back into the water
//   paid: who gets a share, decided by the one game, the same for all
// Everybody else says ONE thing to the one who hooked it, again once a second, so that a lost word heals:
//   gp|nr|hold|beat|good|bad|dmg    hold 1 I have the line; beat the newest beat I know; good/bad: bits for that beat and the 23 before it (pulled in time / pulled when
//   it ran); dmg all the harm I have done to it on the bank so far. Sums and bits, never "one more": twice or late does no harm.
// Whoever knows nothing of these words reads over them.
using System;
using System.Collections.Generic;
using System.Globalization;

namespace SpireTest
{
    public static class GiantRules
    {
        // ==== THE NUMBERS, all in one place. Where there are four: big, huge, giant, legendary ====
        public const int Steps = 4; public static readonly string[] StepName = { "big", "huge", "giant", "legendary" };
        /// one strike in so many hooks a giant, a little more with a higher fishing level (times 1 + PerLevel for every level above 1, at most times Most). Never the very first catch
        public const double HookOneIn = 40, HookPerLevel = .04, HookMost = 1.6;
        /// after a giant the same player hooks no other one before so many catches AND so many seconds
        public const int RestCatches = 12; public const double RestSeconds = 900;
        /// of a thousand giants so many are of this step: the harder, the rarer
        public static readonly int[] StepOf1000 = { 600, 270, 100, 30 };
        /// THE one number of a step: how many people pulling in time it takes to hold it even. Everything else about its strength follows from it
        public static readonly double[] Pull = { 1.08, 1.95, 2.9, 4.8 };
        /// so it is said to the players
        public static readonly string[] People = { "one or two", "two or three", "three or four", "five or six" };
        /// of a hundred so many come up to fight as a mini boss before they are landed
        public static readonly int[] BossOf100 = { 15, 30, 50, 75 };
        /// its life on the bank: HpBase for the level of the place, times BossHp of the step, times (HpAlone + HpEach for every one who pulled, at most six)
        public static readonly double[] BossHp = { 1, 1.4, 1.8, 2.4 }; public const double HpAlone = .55, HpEach = .45;
        public static double HpBase(int lv) { return 260 + 60 * lv * lv; }
        /// its blows: HitBase for the level of the place, times BossHit of the step, times the kind of blow (tail, wave, lunge)
        public static readonly double[] BossHit = { 1, 1.15, 1.3, 1.5 }, BlowHit = { 1, .8, 1.25 }; public static double HitBase(int lv) { return 7 + 3.5 * lv; }
        /// how long it is, in cm (the longest common fish has 260)
        public static readonly int[] CmLo = { 280, 340, 420, 520 }, CmHi = { 340, 420, 520, 650 };
        /// what n people pulling in time are worth. More than six add nothing
        public static readonly double[] Haul = { 0, 1, 1.9, 2.75, 3.55, 4.3, 5.1 };
        /// the line: it begins at Start, 0 is the bank, 1 all line out. A strength of one moves it by GainASecond; no crowd lands it before MaxInSeconds, and it never runs out all the line before MaxOutSeconds.
        /// When it darts off (Hesper) it takes RestRun, and Strain more for everybody who pulls against it
        public const double Start = .5, GainASecond = .04, MaxInSeconds = 21, MaxOutSeconds = 14, RestRun = .012, Strain = .015;
        /// one fish is stronger than another of its step (Mood0 to Mood1, thrown once), it pulls harder or softer from beat to beat (Wave0 to Wave1), and it tires (Tire of its strength is gone at MaxSeconds)
        public const double Mood0 = .7, Mood1 = 1.3, Wave0 = .6, Wave1 = 1.4, Tire = .42;
        /// the fight at the line: the first beat comes after Lead, it is over at MaxSeconds at the latest (then the hook tears out)
        public const double Lead = 3.2, MaxSeconds = 58;
        /// in time: so far from the beat, in seconds, before or after. The one game waits Grace longer for the words of the others. A hold lasts HoldFor
        public const double Window = .36, Grace = .55, HoldFor = .9;
        /// it comes up when the line is at Surface, lies and waits Announce seconds, and slides back after BossIdle seconds in which nobody hurt it, or after BossMost
        public const double Surface = .16, Announce = 3.2, BossIdle = 16, BossMost = 110;
        /// its blows on the bank: the first after BlowFirst, then every BlowEvery seconds (less by BlowFaster for every step). Wind: how long each is announced (tail, wave, lunge)
        public const double BlowFirst = 2.5, BlowEvery = 5.2, BlowFaster = .45; public static readonly double[] Wind = { 1.15, 1.45, 1.05 }, BlowLasts = { .55, 1.1, .6 };
        /// what everybody gets who helped a fair part: so many pieces of the fish of the water, of this rarity (2 rare, 3 epic, 4 legendary), fishing points, experience
        public static readonly int[] Pieces = { 2, 3, 4, 5 }, Rarity = { 2, 2, 3, 4 }, Points = { 60, 120, 220, 400 }, Xp = { 40, 80, 140, 250 };
        /// from this step on there is a trophy as well, one for each
        public const int TrophyFrom = 2;
        /// a fair part: pulled in time at FairShare of all beats and at least FairLeast times, or did FairDamage of its life on the bank
        public const double FairShare = .34, FairDamage = .10; public const int FairLeast = 4;
        /// at most so many can hold the line, the words are said Every seconds, a fight that is silent for Silent seconds is over for the others, the end is said for EndFor seconds
        public const int MostHands = 6; public const double Every = 1, Silent = 5.5, EndFor = 8, HandQuiet = 4.5;
        // ==== end of the numbers ====

        public class Kind { public string key, name, water, fish, says; public double beat; public int lv, way; }
        /// the giants: each has its water and its way to pull. way 0: a steady heave. way 1: quick, and now and then it darts off: let it run. way 2: long hauls, hold on through each
        public static readonly Kind[] Kinds =
        {
            new Kind { key = "giant_sallow", name = "Dame Sallow", water = "The Broadmere", fish = "reedcarp", lv = 2, way = 0, beat = 2.0, says = "A carp as old as the lake, pale gold and slow." },
            new Kind { key = "giant_hesper", name = "Hesper the Long", water = "The Broadmere", fish = "coppereel", lv = 5, way = 1, beat = 1.6, says = "An eel as long as a boat, quick as a whip." },
            new Kind { key = "giant_merebell", name = "The Mere-Bell", water = "The Broadmere", fish = "bellbream", lv = 6, way = 2, beat = 2.6, says = "A bream as round as a church bell, from the deepest part of the mere." },
        };
        /// giants live in the lake only (Owen, 1 January: "Dont let big fish be inside small ponds and rivers"). u, 0 to 1: which of those that live there
        public static int Pick(string water, double u) { int n = 0; foreach (var k in Kinds) if (k.water == water) n++; if (n == 0) return -1; int at = Math.Min(n - 1, (int)(u * n)); for (int i = 0; i < Kinds.Length; i++) if (Kinds[i].water == water && at-- == 0) return i; return -1; }
        public static int KindOf(string water) { for (int i = 0; i < Kinds.Length; i++) if (Kinds[i].water == water) return i; return -1; }
        public static int KindOfKey(string key) { for (int i = 0; i < Kinds.Length; i++) if (Kinds[i].key == key) return i; return -1; }

        // ---- chance: u from 0 to 1 ----
        public static double HookChance(int fishingLevel) { return Math.Min(HookMost, 1 + HookPerLevel * Math.Max(0, fishingLevel - 1)) / HookOneIn; }
        /// catches: how many fish he has caught in his life. sinceCatches, sinceSeconds: since his last giant (large numbers when there was none)
        public static bool Hooks(int catches, int sinceCatches, double sinceSeconds, int fishingLevel, double u) { return catches >= 1 && sinceCatches >= RestCatches && sinceSeconds >= RestSeconds && u < HookChance(fishingLevel); }
        public static int Step(double u) { double x = u * 1000; for (int s = 0; s < Steps; s++) { x -= StepOf1000[s]; if (x < 0) return s; } return 0; }
        public static bool Boss(int step, double u) { return u * 100 < BossOf100[In(step, 0, Steps - 1)]; }
        public static int Cm(int step, double u) { step = In(step, 0, Steps - 1); return (int)Math.Round(CmLo[step] + (CmHi[step] - CmLo[step]) * Math.Max(0, Math.Min(1, u))); }
        public static int In(int v, int lo, int hi) { return v < lo ? lo : v > hi ? hi : v; }

        // ---- the beats: everybody reckons them alike from the number of the fight's seed ----
        public const int Heave = 0, Run = 1, Hold = 2;
        static uint Mix(uint a, uint b) { uint h = a * 2654435761u ^ (b + 0x9e3779b9u) * 2246822519u; h ^= h >> 15; h *= 2654435761u; h ^= h >> 13; return h; }
        /// what the n-th beat asks for: Heave press once, Run do not pull, Hold press and hold on
        public static int BeatKind(int kind, int seed, int n)
        {
            int way = Kinds[In(kind, 0, Kinds.Length - 1)].way; if (way == 2) return Hold; if (way == 0 || n < 2) return Heave;
            bool run = Mix((uint)seed, (uint)n) % 100 < 30, before = Mix((uint)seed, (uint)(n - 1)) % 100 < 30 && n - 1 >= 2; return run && !before ? Run : Heave; // never two runs in a row
        }
        public static double BeatLen(int kind) { return Kinds[In(kind, 0, Kinds.Length - 1)].beat; }
        /// when the n-th beat is, in seconds after the fight began
        public static double BeatAt(int kind, int n) { return Lead + n * BeatLen(kind); }
        public static int Beats(int kind) { return (int)Math.Floor((MaxSeconds - Lead) / BeatLen(kind)); }
        /// the beat nearest to this moment, and how far off it is (negative: still to come). -1: before the first
        public static int Nearest(int kind, double t, out double off) { double T = BeatLen(kind); int n = (int)Math.Round((t - Lead) / T); if (n < 0) n = 0; off = t - BeatAt(kind, n); return n; }
        /// what a strength of one moves in one beat of this giant (Hesper has beats at which nobody pulls: the others count for more)
        public static double Gain(int kind) { return GainASecond * BeatLen(kind) * (Kinds[In(kind, 0, Kinds.Length - 1)].way == 1 ? 1.3 : 1); }
        /// between these the line must be when n beats are reckoned
        public static double Least(int kind, int n) { return Math.Max(0, Start * (1 - n * BeatLen(kind) / (MaxInSeconds - Lead))); }
        public static double Most(int kind, int n) { return Math.Min(1, Start + (1 - Start) * n * BeatLen(kind) / (MaxOutSeconds - Lead)); }
        /// when the one game reckons the n-th beat: when everybody's word can be there
        public static double ReckonAt(int kind, int seed, int n) { return BeatAt(kind, n) + Window + Grace + (BeatKind(kind, seed, n) == Hold ? HoldFor : 0); }
        public static int BossLife(int kind, int step, int pulled) { return (int)Math.Round(2 * /* twice the life, like every enemy: Foe.Life */ HpBase(Kinds[In(kind, 0, Kinds.Length - 1)].lv) * BossHp[In(step, 0, Steps - 1)] * (HpAlone + HpEach * In(pulled, 1, 6))); }
        public static double BossBlow(int kind, int step, int blow) { return HitBase(Kinds[In(kind, 0, Kinds.Length - 1)].lv) * BossHit[In(step, 0, Steps - 1)] * BlowHit[In(blow, 0, 2)]; }

        // ---- the trophy: a thing in the bag whose name says it all. "gt.kind.step.cm.yymmdd" ----
        public static string Trophy(int kind, int step, int cm, int yymmdd) { return "gt." + In(kind, 0, Kinds.Length - 1) + "." + In(step, 0, Steps - 1) + "." + In(cm, 0, 2000) + "." + In(yymmdd, 0, 991231).ToString("000000", CultureInfo.InvariantCulture); }
        public static bool IsTrophy(string k) { return k != null && k.Length > 3 && k[0] == 'g' && k[1] == 't' && k[2] == '.'; }
        public static bool ReadTrophy(string k, out int kind, out int step, out int cm, out int day)
        {
            kind = step = cm = day = 0; if (!IsTrophy(k) || k.Length > 30) return false; var q = k.Split('.'); if (q.Length != 5) return false;
            return int.TryParse(q[1], NumberStyles.None, CultureInfo.InvariantCulture, out kind) && int.TryParse(q[2], NumberStyles.None, CultureInfo.InvariantCulture, out step) && int.TryParse(q[3], NumberStyles.None, CultureInfo.InvariantCulture, out cm) && int.TryParse(q[4], NumberStyles.None, CultureInfo.InvariantCulture, out day) && kind < Kinds.Length && step < Steps;
        }
        static readonly string[] Months = { "January", "February", "March", "April", "May", "June", "July", "August", "September", "October", "November", "December" };
        public static string Day(int yymmdd) { int m = yymmdd / 100 % 100, d = yymmdd % 100; return d + " " + Months[In(m, 1, 12) - 1] + " " + (2000 + yymmdd / 10000); }
        public static string TrophyName(int kind, int cm) { return "Trophy: " + Kinds[kind].name + ", " + cm + " cm"; }
        public static string TrophyText(int kind, int step, int cm, int day) { return "The head of " + Kinds[kind].name + ", a " + StepName[step] + " one of " + cm + " cm, pulled out of " + (Kinds[kind].water.StartsWith("The ") ? "the " + Kinds[kind].water.Substring(4) : Kinds[kind].water) + " on " + Day(day) + ". You had a hand on the line. Something for the wall at home."; }
        public static string Why(int why) { switch (why) { case 0: return "Landed!"; case 1: return "Beaten and landed!"; case 2: return "It ran out all the line and is gone"; case 3: return "The hook tore out. It is gone"; case 4: return "The line went slack. It is gone"; default: return "It slid back into the deep"; } }
    }

    /// which of the last beats somebody pulled at: a bit for the newest known beat and each of the 23 before it
    public struct GiantBits
    {
        public const int Width = 24; public int top; public uint bits;
        public bool Has(int n) { int i = top - n; return i >= 0 && i < Width && (bits >> i & 1) != 0; }
        public void Set(int n) { if (bits == 0) { top = n; bits = 1; return; } if (n > top) { int by = n - top; bits = by >= Width ? 0 : bits << by & ((1u << Width) - 1); top = n; } int i = top - n; if (i < Width) bits |= 1u << i; }
        /// the same bits as seen from a newer beat
        public uint From(int beat) { int by = beat - top; return by < 0 ? 0 : by >= Width ? 0 : bits << by & ((1u << Width) - 1); }
    }

    public struct GiantWord
    {
        public const string Kind = "giant"; public int nr, kind, step, phase, age, seed, x, z, y, line, bx, bz, byaw, hp, max, atk, akind, aage, ayaw, cm, why; public int[] hands, paid;
        static readonly int[] none = new int[0];
        static string List(int[] a) { return a == null || a.Length == 0 ? "" : string.Join(",", Array.ConvertAll(a, v => v.ToString(CultureInfo.InvariantCulture))); }
        public string Write() { return Kind + "|" + nr + "|" + kind + "|" + step + "|" + phase + "|" + age + "|" + seed + "|" + x + "|" + z + "|" + y + "|" + line + "|" + List(hands) + "|" + bx + "|" + bz + "|" + byaw + "|" + hp + "|" + max + "|" + atk + "|" + akind + "|" + aage + "|" + ayaw + "|" + cm + "|" + why + "|" + List(paid); }
        public static bool Is(string m) { return m != null && m.StartsWith(Kind + "|", StringComparison.Ordinal); }
        static bool Ids(string s, out int[] o) { o = none; if (s.Length == 0) return true; var q = s.Split(','); if (q.Length > 12) return false; o = new int[q.Length]; for (int i = 0; i < q.Length; i++) if (!int.TryParse(q[i], NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out o[i])) return false; return true; }
        /// read with care, whatever came. false: not understood
        public static bool Read(string m, out GiantWord w)
        {
            w = new GiantWord { hands = none, paid = none }; if (!Is(m) || m.Length > 260) return false; var q = m.Split('|'); if (q.Length != 24) return false; var v = new int[24];
            for (int i = 1; i < 24; i++) { if (i == 11 || i == 23) continue; if (!int.TryParse(q[i], NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out v[i])) return false; }
            if (v[1] < 1 || v[2] < 0 || v[2] >= GiantRules.Kinds.Length || v[3] < 0 || v[3] >= GiantRules.Steps || v[4] < 1 || v[4] > 5 || v[5] < 0) return false; if (!Ids(q[11], out w.hands) || !Ids(q[23], out w.paid)) return false;
            w.nr = v[1]; w.kind = v[2]; w.step = v[3]; w.phase = v[4]; w.age = Math.Min(v[5], 400000); w.seed = v[6]; w.x = GiantRules.In(v[7], -200000, 200000); w.z = GiantRules.In(v[8], -200000, 200000); w.y = GiantRules.In(v[9], -5000, 200000); w.line = GiantRules.In(v[10], 0, 1000);
            w.bx = GiantRules.In(v[12], -200000, 200000); w.bz = GiantRules.In(v[13], -200000, 200000); w.byaw = GiantRules.In(v[14], -700, 700); w.max = GiantRules.In(v[16], 0, 10000000); w.hp = GiantRules.In(v[15], 0, w.max); w.atk = GiantRules.In(v[17], 0, 100000); w.akind = GiantRules.In(v[18], 0, 2); w.aage = GiantRules.In(v[19], 0, 60000); w.ayaw = GiantRules.In(v[20], -700, 700); w.cm = GiantRules.In(v[21], 0, 2000); w.why = GiantRules.In(v[22], 0, 5); return true;
        }
    }

    public struct GiantPullWord
    {
        public const string Kind = "gp"; public int nr, hold, beat, dmg; public uint good, bad;
        public string Write() { return Kind + "|" + nr + "|" + hold + "|" + beat + "|" + good + "|" + bad + "|" + dmg; }
        public static bool Is(string m) { return m != null && m.StartsWith(Kind + "|", StringComparison.Ordinal); }
        public static bool Read(string m, out GiantPullWord w)
        {
            w = new GiantPullWord(); if (!Is(m) || m.Length > 90) return false; var q = m.Split('|'); if (q.Length != 7) return false; long[] v = new long[7]; for (int i = 1; i < 7; i++) if (!long.TryParse(q[i], NumberStyles.None, CultureInfo.InvariantCulture, out v[i])) return false;
            if (v[1] < 1 || v[1] > int.MaxValue || v[2] > 1 || v[3] > 100000 || v[4] >= 1L << GiantBits.Width || v[5] >= 1L << GiantBits.Width) return false; w.nr = (int)v[1]; w.hold = (int)v[2]; w.beat = (int)v[3]; w.good = (uint)v[4]; w.bad = (uint)v[5]; w.dmg = (int)Math.Min(v[6], 10000000); return true;
        }
    }

    /// one player's hands at the line, on his own PC (the one who hooked it has one too): presses become beats pulled. Times in seconds since the fight began
    public class GiantHands
    {
        public GiantBits good, bad; public int kind, seed; int holdBeat = -1; double holdFrom; public int Last = -1; public int LastHow; /// 1 in time, 2 pulled when it ran, 3 out of time, 4 let go too early
        public double LastAt = -99; public int Dmg;
        public GiantHands(int kind, int seed) { this.kind = kind; this.seed = seed; }
        /// the key went down. What it was: 1 in time, 2 he pulled when it ran, 3 out of time, 5 a hold has begun (in time so far)
        public int Press(double t)
        {
            double off; int n = GiantRules.Nearest(kind, t, out off); LastAt = t; if (Math.Abs(off) > GiantRules.Window || good.Has(n) || bad.Has(n) || n == holdBeat) return LastHow = 3; int k = GiantRules.BeatKind(kind, seed, n); Last = n;
            if (k == GiantRules.Run) { bad.Set(n); return LastHow = 2; } if (k == GiantRules.Hold) { holdBeat = n; holdFrom = t; return LastHow = 5; } good.Set(n); return LastHow = 1;
        }
        /// every picture: is the key still down? A hold counts when it lasted
        public void Held(double t, bool down) { if (holdBeat < 0) return; if (t - holdFrom >= GiantRules.HoldFor) { good.Set(holdBeat); LastHow = 1; holdBeat = -1; } else if (!down) { LastHow = 4; holdBeat = -1; } }
        public bool Holding { get { return holdBeat >= 0; } }
        public GiantPullWord Word(int nr, bool hold, double t) { double off; int n = Math.Max(GiantRules.Nearest(kind, t, out off), Math.Max(good.top, bad.top)); return new GiantPullWord { nr = nr, hold = hold ? 1 : 0, beat = n, good = good.From(n), bad = bad.From(n), dmg = Dmg }; }
    }

    public enum GiantPhase { None, Pull, Rises, Bank, Landed, Away }

    /// the one game that decides: that of the player who hooked it. Times in seconds (any clock that runs on). For one thread
    public class GiantHost
    {
        public class Hand { public int id; public GiantBits good, bad; public int pulls, strains, dmg, from; public double heard; public bool holds, ghost; public double skill; }
        public readonly int Nr, Kind, Step, Seed, Me, Cm; public readonly bool Boss; public readonly double Began, Mood; readonly Random rnd; public readonly List<Hand> Hands = new List<Hand>(); public readonly GiantHands Mine;
        public GiantPhase Phase { get; private set; } public double Line { get; private set; } public int Why { get; private set; } public int Beat { get; private set; } /// beats reckoned so far
        public double Since { get; private set; } /// when this phase began
        public int Hp { get; private set; } public int Max { get; private set; } public int Atk { get; private set; } public int AtkKind { get; private set; } public double AtkAt { get; private set; } public double AtkYaw; double nextBlow, hurtAt; int own;
        public int X, Z, Y, Bx, Bz, Byaw; public int[] Paid = new int[0]; public double Last { get; private set; } /// how the last beat went: what they hauled against what it pulled
        public int LastCount { get; private set; }
        /// Struck: a blow of the fish begins (set AtkYaw in it). Ended: it is over
        public event Action Struck, Ended, Rose;
        public GiantHost(int nr, int kind, int step, bool boss, int seed, int me, double now)
        {
            Nr = Math.Max(1, nr); Kind = GiantRules.In(kind, 0, GiantRules.Kinds.Length - 1); Step = GiantRules.In(step, 0, GiantRules.Steps - 1); Boss = boss; Seed = seed; Me = me; Began = Since = now; rnd = new Random(seed * 7919 + nr); Cm = GiantRules.Cm(Step, rnd.NextDouble()); Mood = GiantRules.Mood0 + (GiantRules.Mood1 - GiantRules.Mood0) * rnd.NextDouble(); Line = GiantRules.Start; Phase = GiantPhase.Pull;
            Mine = new GiantHands(Kind, seed); Hands.Add(new Hand { id = me, holds = true, heard = now });
        }
        public static int Start(long unixSeconds) { long v = (unixSeconds - 1700000000L) * 4; return (int)Math.Max(1, Math.Min(2000000000L, v)); }
        public bool Over { get { return Phase == GiantPhase.Landed || Phase == GiantPhase.Away; } }
        public double T(double now) { return now - Began; }
        Hand Of(int id) { foreach (var h in Hands) if (h.id == id) return h; return null; }
        public int Holding { get { int n = 0; foreach (var h in Hands) if (h.holds) n++; return n; } }
        /// somebody who is not a player lends a hand (a fisherman of the town, a stand-in): he pulls in time skill of the beats
        public void Ghost(int id, double skill, double now) { if (Over || Holding >= GiantRules.MostHands) return; var was = Of(id); if (was != null) { if (was.ghost) was.holds = true; return; } Hands.Add(new Hand { id = id, ghost = true, skill = skill, holds = true, heard = now, from = Beat }); }
        public void GhostOff(int id) { var h = Of(id); if (h != null && h.ghost) h.holds = false; }

        /// a word of somebody else came
        public void Hear(int from, string m, double now)
        {
            GiantPullWord w; if (Over || from == Me || !GiantPullWord.Read(m, out w) || w.nr != Nr) return; var h = Of(from);
            if (h == null) { if (Hands.Count >= 40) return; h = new Hand { id = from, from = Beat }; Hands.Add(h); }
            h.heard = now; bool may = w.hold == 1 && Phase == GiantPhase.Pull && (h.holds || Holding < GiantRules.MostHands); h.holds = may;
            // the bits: what is new counts. A beat that was reckoned already still counts for his share, and a little for the line
            for (int i = GiantBits.Width - 1; i >= 0; i--)
            {
                int n = w.beat - i; if (n < 0 || n > Beat + 1) continue; /* nobody can have pulled at a beat that is not there yet */
                if ((w.good >> i & 1) != 0 && !h.good.Has(n) && !h.bad.Has(n) && GiantRules.BeatKind(Kind, Seed, n) != GiantRules.Run && (h.holds || h.pulls > 0) && n > h.good.top - GiantBits.Width) { h.good.Set(n); h.pulls++; if (n < Beat && Phase == GiantPhase.Pull) Move(-GiantRules.Gain(Kind) * .8); }
                if ((w.bad >> i & 1) != 0 && !h.bad.Has(n) && !h.good.Has(n) && n > h.bad.top - GiantBits.Width) { h.bad.Set(n); h.strains++; }
            }
            if (w.dmg > h.dmg && Phase == GiantPhase.Bank) { int most = h.dmg + Math.Max(200, Max / 2); h.dmg = Math.Min(w.dmg, most); /* no single word fells it */ hurtAt = now; Life(now); }
        }
        public void Left(int id) { var h = Of(id); if (h != null && !h.ghost) h.holds = false; }
        /// my own blow on the bank
        public void Hit(int dmg, double now) { if (Phase != GiantPhase.Bank || dmg <= 0) return; own += dmg; hurtAt = now; Life(now); }
        void Life(double now) { long all = own; foreach (var h in Hands) all += h.dmg; Hp = (int)Math.Max(0, Max - all); if (Hp <= 0) End(1, now); }
        void Move(double by) { Line = Math.Max(GiantRules.Least(Kind, Beat + 1), Math.Min(GiantRules.Most(Kind, Beat + 1), Line + by)); }

        public void Tick(double now)
        {
            if (Over) return; double t = T(now);
            if (Phase == GiantPhase.Pull)
            {
                foreach (var h in Hands) if (h.holds && !h.ghost && h.id != Me && now - h.heard > GiantRules.HandQuiet) h.holds = false;
                // my own pulls go the same way as everybody's
                var me = Hands[0]; for (int n = Math.Max(0, Beat - 2); n <= Beat + 1; n++) { if (Mine.good.Has(n) && !me.good.Has(n)) { me.good.Set(n); me.pulls++; } if (Mine.bad.Has(n) && !me.bad.Has(n)) { me.bad.Set(n); me.strains++; } }
                while (!Over && Phase == GiantPhase.Pull && t >= GiantRules.ReckonAt(Kind, Seed, Beat)) Reckon(now);
                if (!Over && Phase == GiantPhase.Pull && t >= GiantRules.MaxSeconds) End(3, now);
            }
            else if (Phase == GiantPhase.Rises) { if (now - Since >= GiantRules.Announce) { Phase = GiantPhase.Bank; Since = hurtAt = now; nextBlow = now + GiantRules.BlowFirst; } }
            else if (Phase == GiantPhase.Bank)
            {
                if (now - hurtAt > GiantRules.BossIdle || now - Since > GiantRules.BossMost) { End(5, now); return; }
                bool busy = Atk > 0 && now - AtkAt < GiantRules.Wind[AtkKind] + GiantRules.BlowLasts[AtkKind] + .8;
                if (!busy && now >= nextBlow) { int k = rnd.Next(3); if (k == AtkKind && Atk > 0) k = (k + 1 + rnd.Next(2)) % 3; Atk++; AtkKind = k; AtkAt = now; nextBlow = now + GiantRules.BlowEvery - GiantRules.BlowFaster * Step + rnd.NextDouble(); Struck?.Invoke(); }
            }
        }
        // one beat is over: who pulled, and what the fish did
        void Reckon(double now)
        {
            int n = Beat, k = GiantRules.BeatKind(Kind, Seed, n), count = 0, bad = 0; foreach (var h in Hands)
            {
                if (h.ghost && h.holds) { if (k != GiantRules.Run && rnd.NextDouble() < h.skill) { h.good.Set(n); h.pulls++; } }
                if (!h.holds && !h.good.Has(n)) continue; if (h.good.Has(n)) count++; else if (h.bad.Has(n)) bad++;
            }
            count = Math.Min(count, GiantRules.Haul.Length - 1); LastCount = count;
            if (k == GiantRules.Run) { Last = 0; Move(GiantRules.RestRun + GiantRules.Strain * Math.Min(bad, 6)); }
            else
            {
                double tire = 1 - GiantRules.Tire * Math.Min(1, GiantRules.BeatAt(Kind, n) / GiantRules.MaxSeconds), wave = GiantRules.Wave0 + (GiantRules.Wave1 - GiantRules.Wave0) * rnd.NextDouble();
                double by = GiantRules.Gain(Kind) * (GiantRules.Pull[Step] * Mood * wave * tire - GiantRules.Haul[count]); Last = -by; Move(by);
            }
            Beat = n + 1;
            if (Line >= 1) End(2, now); else if (Boss && Line <= GiantRules.Surface) Rise(now); else if (Line <= 0) End(0, now);
        }
        void Rise(double now) { int pulled = 0; foreach (var h in Hands) if (h.pulls > 0) pulled++; Max = Hp = GiantRules.BossLife(Kind, Step, pulled); Phase = GiantPhase.Rises; Since = now; foreach (var h in Hands) if (h.id != Me) h.holds = false; Rose?.Invoke(); }
        /// the angler let go, went away, fell, left the place
        public void Drop(double now) { if (!Over) End(4, now); }
        /// for the developer: the fish comes up now / is landed now
        public void Force(bool rise, double now) { if (Over || Phase != GiantPhase.Pull) return; if (rise) Rise(now); else { Line = 0; End(0, now); } }
        public bool Fair(Hand h) { if (h.ghost) return false; int beats = Math.Max(1, Beat); return h.pulls >= GiantRules.FairLeast && h.pulls >= GiantRules.FairShare * beats || Max > 0 && (h.id == Me ? own : h.dmg) >= GiantRules.FairDamage * Max; }
        void End(int why, double now)
        {
            if (Over) return; Why = why; Phase = why <= 1 ? GiantPhase.Landed : GiantPhase.Away; Since = now; if (why <= 1) { var L = new List<int>(); foreach (var h in Hands) if (h.id == Me || Fair(h)) { if (L.Count < 12) L.Add(h.id); } Paid = L.ToArray(); } /* whoever hooked it and brought it in is paid in any case */
            foreach (var h in Hands) h.holds = false; Ended?.Invoke();
        }
        /// to be said now to everybody near
        public string Word(double now)
        {
            var hs = new List<int>(); foreach (var h in Hands) if (h.holds && !h.ghost && hs.Count < 12) hs.Add(h.id);
            return new GiantWord { nr = Nr, kind = Kind, step = Step, phase = (int)Phase, age = (int)Math.Round(T(now) * 1000), seed = Seed, x = X, z = Z, y = Y, line = (int)Math.Round(Line * 1000), hands = hs.ToArray(), bx = Bx, bz = Bz, byaw = Byaw, hp = Hp, max = Max, atk = Atk, akind = AtkKind, aage = Atk > 0 ? (int)Math.Min(60000, Math.Round((now - AtkAt) * 1000)) : 0, ayaw = (int)Math.Round(AtkYaw * 100), cm = Over || Phase != GiantPhase.Pull ? Cm : 0, why = Why, paid = Paid }.Write();
        }
    }

    /// what another game knows of a fight that somebody else decides. Times in seconds
    public class GiantSeen
    {
        public readonly int Host; public GiantWord W; public double Began = double.MaxValue, Heard, EndAt = -1, AtkAt; public int AtkSeen; public GiantHands Mine; public bool Want; public bool Paid; /// the share of this fight was taken
        public bool Fresh; /// a blow began that was not seen before
        public int Me; double sayAt, dmgAt; bool saidWant; int saidDmg, saidTop; uint saidG, saidB;
        public GiantSeen(int host) { Host = host; }
        public GiantPhase Phase { get { return (GiantPhase)W.phase; } } public bool Over { get { return W.phase >= 4; } }
        public double T(double now) { return now - Began; }
        public bool Holds { get { return Want && W.hands != null && Array.IndexOf(W.hands, Me) >= 0; } }
        public bool MyShare { get { return W.phase == 4 && W.paid != null && Array.IndexOf(W.paid, Me) >= 0; } }
        /// false: not for this fight (an older one of the same player, or nonsense)
        public bool Hear(GiantWord w, double now)
        {
            if (w.nr < W.nr) return false; if (w.nr > W.nr) { Began = double.MaxValue; Mine = null; Want = false; Paid = false; AtkSeen = 0; EndAt = -1; saidDmg = 0; saidWant = false; saidG = saidB = 0; saidTop = 0; } else if (w.phase < W.phase) return true; /* a word that was overtaken: the phases only go on */
            // the beats: the word that came quickest says best when the fight began
            double b = now - w.age / 1000.0; if (b < Began) Began = b; if (w.atk > AtkSeen) { AtkSeen = w.atk; AtkAt = now - w.aage / 1000.0; Fresh = true; }
            if (w.phase >= 4 && W.phase < 4 || w.phase >= 4 && EndAt < 0) EndAt = now; W = w; Heard = now; if (Mine == null) Mine = new GiantHands(w.kind, w.seed); if (w.phase != 1) Want = false; return true;
        }
        /// I take hold of the line / let go
        public void Take(bool on) { Want = on && W.phase == 1; }
        /// what to say to the one who hooked it, null: nothing now. news: it must not wait
        public string Say(double now, out bool news)
        {
            news = false; if (Mine == null) return null; bool dmg = Mine.Dmg != saidDmg && now >= dmgAt; news = Want != saidWant || Mine.good.bits != saidG || Mine.good.top != saidTop || Mine.bad.bits != saidB;
            if (!news && !dmg && (now < sayAt || Over || !(Want || Mine.Dmg > 0))) return null; var w = Mine.Word(W.nr, Want, T(now)); sayAt = now + GiantRules.Every; dmgAt = now + .4; saidWant = Want; saidDmg = Mine.Dmg; saidG = Mine.good.bits; saidB = Mine.bad.bits; saidTop = Mine.good.top; return w.Write();
        }
        public bool Silent(double now) { return now - Heard > (Over ? GiantRules.EndFor : GiantRules.Silent); }
    }
}
