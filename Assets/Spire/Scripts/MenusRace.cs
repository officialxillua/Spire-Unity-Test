// Mount races on the screen (Kit, 31 December): the window with the tracks and the board of each (RaceWindow), and while one rides a small panel at the left, in the place the house has indoors (RaceHud).
// The window opens at the board by Longstride Mounts, at a start flag, in the book under Collection, Horses, and by itself when a track was just laid.
using System.Collections.Generic;
using UnityEngine;

namespace SpireTest
{
    public static partial class Menus
    {
        static bool raceTwo; static string raceName = "", raceSaid = ""; static RaceTrack raceOf; static readonly List<RaceTime> raceTop = new List<RaceTime>(); static int raceAt = -1; static string raceFor = ""; static bool raceForTwo;
        static string RaceMetres(float m) { return m < 1000 ? Mathf.RoundToInt(m) + " m" : (m / 1000).ToString("0.0", System.Globalization.CultureInfo.InvariantCulture) + " km"; }
        static string About(RaceTrack t) { int n = t.Round ? t.G.Length - 1 : t.G.Length - 2; return RaceMetres(t.Length) + ", " + n + " gates" + (t.Round ? t.Laps > 1 ? ", " + t.Laps + " laps" : ", one lap" : ""); }
        static void RaceWindow()
        {
            Counter("Mount races", "Every track has a board of its own. Ride to its start flag to race", "horse"); var S = Race.Store; var d = Race.Draft; float w = 560; Mx.Plate(L, T, w, B - T); float X = L + 26, ww = w - 52, Y = T + 26; Mx.Section(X, Y, ww, "Tracks"); Y += 44; bool lays = Race.State == Race.Is.Lays;
            // the list: what was just laid first
            int extra = d != null ? 1 : 0, all = S.Tracks.Count + extra; float h = 78, foot = B - 90; int rows = Mathf.Max(1, (int)((foot - Y) / (h + 8))), t0 = Scroll(X, Y, ww + 12, rows * (h + 8) - 8, rows, all); RaceTrack now = d != null && Race.Pick == "" ? d : S.Of(Race.Pick); if (now == null) { now = d ?? (S.Tracks.Count > 0 ? S.Tracks[0] : null); Race.Pick = now == null || now == d ? "" : now.Id; }
            for (int i = t0; i < Mathf.Min(all, t0 + rows); i++)
            {
                var t = i < extra ? d : S.Tracks[i - extra]; bool on = t == now, o = Mx.Point(X, Y, ww, h); float e = Mx.Ease(X, Y, o || on); Mx.Card(X, Y, ww, h, on ? Color.Lerp(Mx.Warm(Mx.Accent), Mx.Night2, .25f) : new Color(.11f, .23f, .34f, .8f)); Mx.CardRim(X, Y, ww, h, Mx.Of(Mx.Gold, on ? 1 : .5f * e)); var b = t == d ? null : S.Best(t.Id, false);
                Mx.Text(X + 20, Y + 8, ww - 190, 34, t == d ? raceName == "" ? d.Name : raceName : t.Name, 23, Mx.Cream, TextAnchor.MiddleLeft, Mx.Bold); Mx.Text(X + 20, Y + 42, ww - 190, 26, About(t), 17, Mx.Soft, TextAnchor.MiddleLeft); Mx.Text(X + ww - 170, Y + 8, 150, 34, t == d ? "New" : b != null ? RaceRules.Say(b.Hs) : "No time yet", b != null ? 23 : 18, b != null ? Mx.Gold : t == d ? Mx.Mint : Mx.Faint, TextAnchor.MiddleRight, b != null ? Mx.Bold : null); Mx.Text(X + ww - 170, Y + 42, 150, 26, t == d ? "" : t.Mine ? "Yours" : "By " + t.By, 16, Mx.Soft, TextAnchor.MiddleRight);
                if (Mx.Hit(X, Y, ww, h)) { Race.Pick = t == d ? "" : t.Id; typing = null; now = t; } Y += h + 8;
            }
            float by = B - 74; if (lays) { if (Mx.Btn(X, by, (ww - 14) / 2, 50, "Take back the last gate", false, Race.Laid > 0, 18)) Race.Undo(); if (Mx.Btn(X + (ww + 14) / 2, by, (ww - 14) / 2, 50, Sure("Give this track up"), false, true, 18)) if (Again("")) { Game.Next = () => { Close(); Race.GiveUp(); }; } }
            else if (Mx.Btn(X, by, ww, 50, "Lay a track", now != d, Race.OnHorse && !Racing, 21, "horse")) { typing = null; Game.Next = () => { Close(); Race.Lay(); }; }
            float px = L + w + 28, pw = R - px, x = px + 50, W_ = pw - 100, y = T + 36; Mx.Page(px, T, pw, B - T); if (now == null) { Mx.Empty(px, T, pw, B - T, "No track yet", "Get on your horse and lay one.", true); Foot("Esc", "close"); return; } if (now == d) RaceNew(d, x, y, W_); else RaceBoard_(now, x, y, W_); Foot("Wheel", "more tracks", "Esc", "close");
        }
        static bool Racing { get { return Race.State == Race.Is.Wait || Race.State == Race.Is.Rides || Race.Talk != null && Race.Talk.Before; } }
        static void RaceWay(RaceTrack t, float x, float y, float w) { if (Mx.Btn(x, y, w, 54, "Show me the way", false, true, 20, "map", true)) { Mark.Set(new Vector2(t.G[0].X, t.G[0].Z), "Start of " + t.Name); Close(); } }

        // a track that was just laid: its name, its laps, and that it has to be ridden once
        static void RaceNew(RaceTrack d, float x, float y, float w)
        {
            if (raceOf != d) { raceOf = d; raceName = d.Name; } Mx.Head(x, y, w, "Your new track", 32, Mx.Ink); y += 54; Mx.Text(x, y, w, 30, About(d), 20, Mx.InkGold, TextAnchor.MiddleLeft, Mx.Bold); y += 48; Field("race", x, y, Mathf.Min(360, w - 210), ref raceName, 18, "A name", true); if (Mx.Btn(x + Mathf.Min(360, w - 210) + 16, y - 2, 190, 50, "Another name", false, true, 18, null, true)) { typing = null; raceName = RaceNames.Of(Random.Range(1, 1000000)); } y += 54;
            string wrong = RaceNames.Wrong(raceName); d.Name = wrong == null ? RaceNames.Clean(raceName) : d.Name; Mx.Text(x, y, w, 28, wrong ?? (d.Name == raceName.Trim() ? "A good name" : "It will read: " + d.Name), 17, wrong == null ? Mx.InkGood : Mx.InkBad, TextAnchor.MiddleLeft); y += 44;
            if (d.Round) { Mx.Section(x, y, w, "Laps", true); y += 42; int l = Mx.Chips(x, y, 320, RaceLaps, d.Laps - 1, 46, true, 20); if (l >= 0) d.Laps = l + 1; y += 66; } string bad = d.Wrong(); string s = bad ?? "Ride it once yourself, from start to finish. Then it is kept, and who is in the same game gets it too. So no track is impossible."; float th = Mx.Tall(s, 20, w); Mx.Text(x, y, w, th, s, 20, bad != null ? Mx.InkBad : Mx.InkSoft, TextAnchor.UpperLeft, null, true); y += th + 24;
            bool near = Race.ToStart(d) < Race.StartNear * 2, can = near && wrong == null && bad == null && Race.OnHorse && !Racing; float bw = (w - 16) / 2; if (near) { if (Mx.Btn(x, y, bw, 54, "Ride it now", true, can, 20, "play", true)) { typing = null; Game.Next = () => { Close(); Race.Alone(d); }; } } else RaceWay(d, x, y, bw); if (Mx.Btn(x + bw + 16, y, bw, 54, Sure("Throw it away"), false, true, 20, null, true)) if (Again("")) { typing = null; Race.Draft = null; raceOf = null; raceName = ""; }
            if (near && !Race.OnHorse) Mx.Text(x, y + 62, w, 28, "Get on your horse first", 17, Mx.InkSoft, TextAnchor.MiddleLeft);
        }
        static readonly string[] RaceLaps = { "1", "2", "3", "4", "5" }, RaceTabs = { "Alone", "Two on a horse" }, RaceNth = { "", "1st", "2nd", "3rd", "4th", "5th", "6th", "7th", "8th" };

        // one track and its ten best
        static void RaceBoard_(RaceTrack t, float x, float y, float w)
        {
            var S = Race.Store; Mx.Head(x, y, w, t.Name, 34, Mx.Ink); y += 54; Mx.Text(x, y, w, 30, About(t) + (t.Ours ? "" : ". Laid by " + (t.Mine ? "you" : t.By)), 19, Mx.InkGold, TextAnchor.MiddleLeft, Mx.Bold); y += 44; int q = Mx.Chips(x, y, 420, RaceTabs, raceTwo ? 1 : 0, 44, true, 19); if (q >= 0) raceTwo = q == 1; y += 60;
            if (raceAt != S.Change || raceFor != t.Id || raceForTwo != raceTwo) { raceAt = S.Change; raceFor = t.Id; raceForTwo = raceTwo; S.Top(t.Id, raceTwo, raceTop); } float foot = B - 100, rh = Mathf.Min(46, (foot - 44 - y) / RaceRules.Rows);
            for (int i = 0; i < raceTop.Count; i++) { var r = raceTop[i]; float Y = y + i * rh; if (r.Mine) Mx.Card(x - 10, Y + 1, w + 20, rh - 3, new Color(.86f, .70f, .42f, .45f)); Mx.Text(x, Y, 44, rh, (i + 1).ToString(), 20, i < 3 ? Mx.InkGold : Mx.InkSoft, TextAnchor.MiddleCenter, Mx.Bold); Mx.Text(x + 56, Y, w * .42f, rh, r.Who, 21, Mx.Ink, TextAnchor.MiddleLeft, Mx.Bold); Mx.Text(x + 64 + w * .42f, Y, w * .58f - 200, rh, Race.Mount(r.Mount), 17, Mx.InkSoft, TextAnchor.MiddleLeft); Mx.Text(x + w - 130, Y, 130, rh, RaceRules.Say(r.Hs), 22, Mx.Ink, TextAnchor.MiddleRight, Mx.Bold); }
            if (raceTop.Count == 0) Mx.Text(x, y + 20, w, 60, raceTwo ? "Nobody has ridden it with two on a horse yet." : "Nobody has ridden it yet. Be the first.", 20, Mx.InkSoft, TextAnchor.UpperLeft, Mx.Slant, true); var own = S.Own(t.Id, raceTwo, Name); Mx.Text(x, foot - 36, w, 28, own != null ? "Your best: " + RaceRules.Say(own.Hs) : "You have no time here yet", 18, Mx.InkSoft, TextAnchor.MiddleLeft);
            bool near = Race.ToStart(t) < Race.StartNear * 2, can = near && Race.OnHorse && !Racing && Race.State != Race.Is.Lays; float n = t.Mine ? 3 : 2, bw = (w - 16 * (n - 1)) / n, by = B - 84;
            if (Racing && Race.Talk != null && Race.Talk.Before) { if (Mx.Btn(x, by, bw, 54, Race.Talk.Caller == Race.Talk.Me ? "Call the race off" : "Do not ride along", false, true, 19, null, true)) Game.Next = () => { Close(); Race.Stop(); }; }
            else if (near) { if (Mx.Btn(x, by, bw, 54, "Ride alone", true, can, 20, "clock", true)) Game.Next = () => { Close(); Race.Alone(t); }; if (Mx.Btn(x + bw + 16, by, bw, 54, "Call a race", false, can && Race.Talk != null && (!t.Test || Race.Trying == 1), 20, "people", true)) Game.Next = () => { Close(); Race.Call(t); }; if (!can && !Race.OnHorse) Mx.Text(x, foot - 36, w, 28, "Get on your horse first", 18, Mx.InkBad, TextAnchor.MiddleRight); } else RaceWay(t, x, by, bw);
            if (t.Mine && !Racing && Mx.Btn(x + 2 * (bw + 16), by, bw, 54, Sure("Take it down"), false, true, 19, null, true)) if (Again("")) { S.Remove(t.Id); Race.Pick = ""; }
        }

        // ---- while one rides ----
        static bool RaceShown { get { return win == SpireTest.Win.None && (Race.State != Race.Is.Idle || Race.Talk != null && Race.Talk.Busy); } }
        static readonly string[] RaceDigits = { "0", "1", "2", "3", "4", "5", "6", "7", "8", "9" };
        // a running clock, drawn sign by sign from signs that are there already: no new text in any picture
        static void RaceTime_(float x, float y, int hs, int size, Color c) { float a = size * .60f, n = size * .30f; int m = hs / 6000, s = hs / 100 % 60; if (m >= 10) { Mx.Num(x, y, a, size * 1.3f, RaceDigits[m / 10 % 10], size, c); x += a; } if (m > 0) { Mx.Num(x, y, a, size * 1.3f, RaceDigits[m % 10], size, c); x += a; Mx.Num(x, y, n, size * 1.3f, ":", size, c); x += n; } if (m > 0 || s > 9) { Mx.Num(x, y, a, size * 1.3f, RaceDigits[s / 10], size, c); x += a; } Mx.Num(x, y, a, size * 1.3f, RaceDigits[s % 10], size, c); x += a; Mx.Num(x, y, n, size * 1.3f, ".", size, c); x += n; Mx.Num(x, y, a, size * 1.3f, RaceDigits[hs / 10 % 10], size, c); x += a; Mx.Num(x, y, a, size * 1.3f, RaceDigits[hs % 10], size, c); }
        // texts that change now and then: made when their number changes
        static int gateWas = -1, gapWas, placeWas = -1, waitWas = -1; static string gateSays = "", placeSays = "", waitSays = ""; static RaceTrack gateOf; static readonly List<RaceRider> raceOrder = new List<RaceRider>();
        static void RaceHud()
        {
            if (!RaceShown || !Put("house")) return; float x = 40, y = H * .44f; var K = Race.Talk; var t = Race.T; Mx.Plate(x, y, 340, 182, .86f); float X = x + 24, w = 292; bool many = K != null && K.Busy && !K.Before && !Race.Solo;
            if (Race.State == Race.Is.Lays) { if (gateWas != 5000 + Race.Laid) { gateWas = 5000 + Race.Laid; gateOf = null; gateSays = Race.Laid == 0 ? "The start comes first" : Race.Laid - 1 + (Race.Laid == 2 ? " gate" : " gates") + " after the start"; } Mx.Text(X, y + 14, w, 34, "Laying a track", 24, Mx.Gold, TextAnchor.MiddleLeft, Mx.Bold); Mx.Text(X, y + 52, w, 28, gateSays, 19, Mx.Cream, TextAnchor.MiddleLeft); Mx.Text(X, y + 84, w, 84, "Back at the start you can close the round. To undo or give up: the book, Collection, Horses, Races", 16, Mx.Soft, TextAnchor.UpperLeft, null, true); }
            else if (K != null && K.Before && Race.State != Race.Is.Wait) { int left = Mathf.Max(0, Mathf.CeilToInt((float)(K.Go - Time.unscaledTimeAsDouble))), sig = left * 10 + K.Riders.Count; if (sig != waitWas) { waitWas = sig; waitSays = "Start in " + left + " s, " + K.Riders.Count + (K.Riders.Count == 1 ? " rider" : " riders"); } var T_ = Race.Store.Of(K.Track); Mx.Text(X, y + 14, w, 34, T_ != null ? T_.Name : "A race", 24, Mx.Gold, TextAnchor.MiddleLeft, Mx.Bold); Mx.Text(X, y + 52, w, 28, waitSays, 20, Mx.Cream, TextAnchor.MiddleLeft, Mx.Bold); Mx.Text(X, y + 88, w, 74, "Stay near the start, on your horse. You are set on the line", 17, Mx.Soft, TextAnchor.UpperLeft, null, true); }
            else if (Race.State == Race.Is.Wait && t != null) { Mx.Text(X, y + 14, w, 34, t.Name, 24, Mx.Gold, TextAnchor.MiddleLeft, Mx.Bold); int n = Mathf.Clamp(Mathf.CeilToInt((float)Race.Left), 1, 9); Mx.Num(X, y + 52, w, 100, RaceDigits[n], 76, Mx.Cream); }
            else if (Race.State == Race.Is.Rides && t != null && Race.Clock != null)
            {
                var c = Race.Clock; RaceTime_(X, y + 12, Race.Elapsed, 38, Mx.Cream); if (gateWas != c.Passed || gateOf != t) { gateWas = c.Passed; gateOf = t; gateSays = "Gate " + Mathf.Min(c.Passed + 1, t.Steps) + " of " + t.Steps + (t.Laps > 1 ? ", lap " + c.Lap : ""); } Mx.Text(X, y + 66, w, 28, c.Strays ? "Back to the track!" : gateSays, 19, c.Strays ? Mx.Rose : Mx.Soft, TextAnchor.MiddleLeft, c.Strays ? Mx.Bold : null);
                // where the next gate is, seen from the way one looks
                var g = t.G[c.Next]; float dx = g.X - P.pos.x, dz = g.Z - P.pos.z, turn = Mathf.DeltaAngle(Cam.Yaw * Mathf.Rad2Deg, Mathf.Atan2(dx, dz) * Mathf.Rad2Deg); Mx.Spin(x + 290, y + 48, turn); Mx.Sign("up", x + 268, y + 26, 44, Mx.Gold); Mx.Even(); if (many) Standing_(K, X, y + 104, w); else { if (raceBestFor != t) { raceBestFor = t; var raceBest = Race.Store.Own(t.Id, Race.Two, Name); raceSaid = raceBest != null ? "Your best: " + RaceRules.Say(raceBest.Hs) : Race.Trial ? "To the finish, and it is kept" : ""; } Mx.Text(X, y + 104, w, 28, raceSaid, 18, Mx.Cream, TextAnchor.MiddleLeft); }
            }
            else { raceBestFor = null; if (Race.LastTime > 0 && Race.State == Race.Is.Shown) { RaceTime_(X, y + 12, Race.LastTime, 38, Race.LastBest ? Mx.Mint : Mx.Cream); Mx.Text(X, y + 66, w, 28, Race.LastWord != "" ? Race.LastWord : Race.LastBest ? "Your best time yet!" : "At the finish", 19, Race.LastBest ? Mx.Mint : Mx.Soft, TextAnchor.MiddleLeft, Mx.Bold); } else Mx.Text(X, y + 14, w, 60, Race.LastWord, 20, Mx.Cream, TextAnchor.UpperLeft, Mx.Bold, true); if (many) Result_(K, X, y + 98, w); }
            Off();
        }
        static RaceTrack raceBestFor;
        static void Standing_(RaceTalk K, float x, float y, float w) { var me = K.Self; if (me == null) return; int gap, p = K.Place(me); bool has = K.Gap(me, out gap); if (!has) gap = int.MinValue; if (p * 10 + K.Riders.Count != placeWas || gap != gapWas) { placeWas = p * 10 + K.Riders.Count; gapWas = gap; placeSays = RaceNth[Mathf.Clamp(p, 0, 8)] + " of " + K.Riders.Count + (has ? "   " + (gap < 0 ? "-" : "+") + RaceRules.Say(Mathf.Abs(gap)) : ""); } Mx.Text(x, y, w, 32, placeSays, 24, p == 1 ? Mx.Gold : Mx.Cream, TextAnchor.MiddleLeft, Mx.Bold); }
        // the first three, and oneself
        static string[] resName = new string[4], resTime = new string[4]; static int resSig = -1, resN;
        static void Result_(RaceTalk K, float x, float y, float w)
        {
            K.Order(raceOrder); int sig = K.Nr; foreach (var r in raceOrder) sig = sig * 31 + r.id * 7 + r.state * 3 + r.Time + (r.lost ? 1 : 0); if (sig != resSig) { resSig = sig; resN = 0; for (int i = 0; i < raceOrder.Count && resN < 3; i++) { var r = raceOrder[i]; bool me = r.id == K.Me; if (resN == 2 && !me && raceOrder.FindIndex(q => q.id == K.Me) > i) continue; resName[resN] = K.Place(r) + ".  " + Race.NameOf(r.id) + (r.two ? " (two)" : ""); resTime[resN++] = r.state == 3 ? RaceRules.Say(r.Time) : r.state == 4 || r.lost ? "out" : "riding"; } }
            for (int i = 0; i < resN; i++) { Mx.Text(x, y + i * 25, w - 90, 25, resName[i], 17, Mx.Cream, TextAnchor.MiddleLeft); Mx.Text(x + w - 90, y + i * 25, 90, 25, resTime[i], 17, Mx.Gold, TextAnchor.MiddleRight, Mx.Bold); }
        }
    }
}
