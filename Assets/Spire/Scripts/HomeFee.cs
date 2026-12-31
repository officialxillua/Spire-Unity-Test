// What a house costs every month (Owen, 30 December 2026). One pays at the house, for as much as three months ahead and no more.
// Whoever has not paid for three months loses the house, without a refund. So with a full money box it takes six months away from the game.
// The furniture, the goods and the till of a shop belong to the player and stay his. A room in a tavern will cost nothing a month.
// The time is one number in the save, HouseS.pu: until when the house is paid. Houses from before begin with three months paid.
using System;
using System.Globalization;
using UnityEngine;

namespace SpireTest
{
    public static class HomeFee
    {
        public const int Ahead = 3, Behind = 3, Days = 30; public const long Month = Days * 86400L; const float Part = .20f;
        /// a month costs a fifth of the price of the house (Owen)
        public static int Fee(Home.Lot l) { return l == null ? 0 : Mathf.Max(100, Mathf.RoundToInt(l.price * Part / 10) * 10); }
        /// whoever has a house that grew larger under him goes on paying a fifth of what he paid
        public static int Fee(HouseS h) { var l = Home.LotOf(h.d); return l != null && l.from > 0 && h.paid > 0 && h.paid < l.price ? Mathf.Max(100, Mathf.RoundToInt(h.paid * Part / 10) * 10) : Fee(l); }
        /// a house that was just bought: the first month is in the price
        public static void Begin(HouseS h, long now) { h.pu = now + Month; }
        /// a save from before this rule, or a clock that stood far ahead when it was written: three months paid
        public static bool Set(HouseS h, long now)
        {
            bool set = false; /* the clock was once behind (a flat battery) and is right again: what he had paid counts */ if (h.pk > 0 && h.pk > h.pu && h.pk <= now + Ahead * Month + 86400) { h.pu = h.pk; h.pk = 0; set = true; }
            if (h.pw != 0 && now < h.pu + Behind * Month) { h.pw = 0; set = true; } if (h.pu > 0 && h.pu <= now + Ahead * Month + 86400) return set;
            if (h.pu > h.pk) h.pk = h.pu; h.pu = now + Ahead * Month; return true;
        }
        /// not paid for three months
        public static bool Lapsed(HouseS h, long now) { return h.pu > 0 && now >= h.pu + Behind * Month; }
        /// the last day: it is lost only if it is still unpaid a day after that was first seen, so that a clock that is wrong once takes no house
        public static bool Lost(HouseS h, long now, ref bool changed) { if (!Lapsed(h, now)) return false; if (h.pw <= 0 || h.pw > now) { h.pw = now; changed = true; return false; } return now >= h.pw + 86400; }
        /// what it costs from now until so many days ahead of today are paid; 0 if they are
        public static int Cost(HouseS h, long to) { long s = to - h.pu; return s <= 0 ? 0 : (int)((s * Fee(h) + Month - 1) / Month); }
        public static long Full(long now) { return now + Ahead * Month; }
        /// as far as his marks reach: until when that would be. The whole three months, or as many days as they buy
        public static long Reach(HouseS h, long now, int marks) { long to = Full(now); if (Cost(h, to) <= marks) return to; long s = marks * Month / Mathf.Max(1, Fee(h)) / 86400 * 86400; return h.pu + s; }
        public static bool Pay(HouseS h, long to, long now) { if (to > Full(now)) to = Full(now); int c = Cost(h, to); if (c <= 0 || !Bag.Pay(c)) return false; h.pu = to; h.pk = 0; h.pw = 0; Bag.Save(); return true; }

        public static string Day(long t) { return DateTimeOffset.FromUnixTimeSeconds(t).LocalDateTime.ToString("d MMMM yyyy", CultureInfo.InvariantCulture); }
        static string In(long s) { long d = Math.Max(1, (s + 86399) / 86400); return d == 1 ? "1 day" : d + " days"; }
        /// one line for whoever comes back, or nothing: a week before it runs out, and as long as it is not paid
        public static string Word(HouseS h, long now)
        {
            var l = Home.LotOf(h.d); if (l == null || h.pu <= 0) return ""; if (now >= h.pu) return l.n + " is not paid. Pay there within " + In(h.pu + Behind * Month - now) + " or you lose it"; return h.pu - now < 7 * 86400 ? l.n + " is paid for " + In(h.pu - now) + " more" : "";
        }
        /// the button in the house: says how it stands and takes as much as fits
        public static void Ask(int room)
        {
            var h = Home.Mine(room); var l = Home.LotOf(room); if (h == null || l == null) return; long now = Home.Now; Set(h, now); string how = now >= h.pu ? "Not paid since " + Day(h.pu) + ". You lose it on " + Day(h.pu + Behind * Month) + ". " : "Paid until " + Day(h.pu) + ". ";
            if (Cost(h, Full(now)) < 1 || h.pu - now > (Ahead * Days - 1) * 86400L) { Menus.Say(l.n + ": three months are paid, more does not fit"); return; }
            long to = Reach(h, now, Bag.Me.m); int c = Cost(h, to); if (to < h.pu + 86400 || c < 1) { Menus.Say(how + "A month costs " + Home.N(Fee(h)) + " marks"); return; }
            Menus.Question(l.n, how + "A month costs " + Home.N(Fee(h)) + " marks. Pay " + Home.N(c) + " now, until " + Day(to) + "?", () => { if (Pay(h, to, Home.Now)) Menus.Say(l.n + " is paid until " + Day(h.pu)); });
        }
    }
}
