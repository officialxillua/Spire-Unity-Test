// The gear page of the hero: numbers on the left, the figure free in the middle, the chosen piece on paper on the right.
// Thirteen places in three groups: clothing in one column, what is held in the other, and the jewellery as a little set under the feet.
// Every width comes from the room there is, so that 5:4, 4:3, 16:9 and 21:9 all keep the figure open.
using System.Collections.Generic;
using UnityEngine;

namespace SpireTest
{
    public static partial class Menus
    {
        // the groups, from top to bottom and from left to right. The numbers are those of Gear.Places; PoleAt is the fishing pole
        static readonly int[] GmCloth = { 0, 1, 2, 3, 4, 5 }, GmHeld = { 7, 8, 6, PoleAt }, GmGems = { 9, 10, 11 };
        static readonly string[] GmSigns = { "hero", "shirt", "shield", "walk", "boot", "party", "sun", "sword", "skills" };
        static readonly bool[] GmUp = new bool[16];   // something better for this place lies in the bag
        static bool GmHides(int i) { return i == 0 || i == 2 || i == 4 || i == 5; } // chest and legs say which outfit is seen: they cannot be hidden

        static void HeroPage()
        {
            float k = Mathf.InverseLerp(1396, 1720, R - L), w = Mathf.Lerp(372, 420, k), pw = Mathf.Lerp(400, 480, k), gap = Mathf.Lerp(10, 20, k), px = R - pw; bool two = Wield.Me != null; if (two) WieldCore.Mains(Wield.Me); if (sel < 0) { sel = 7; costume = gmBag = false; gmMain = two ? Wield.Me.mLast : 0; } gmOver = -1; GmLook();
            GmNumbers(L, w, k);
            // the two columns
            float s = Mathf.Lerp(80, 96, k), pitch = Mathf.Min((B - T - 50) / 6, s + 76); s = Mathf.Min(s, pitch - 36); float tw = s + 28, lx = L + w + gap, rx = px - gap - tw, hp = two ? Mathf.Min(pitch, (B - T - 102) / 6) : pitch, hs = Mathf.Min(s, hp - 30), hx = rx + (tw - hs) / 2, held = 46 + hp * (GmHeld.Length + (two ? 1 : 0)); // WEAPON: two main weapons, so one place more
            GmTray(lx, T, tw, 46 + pitch * GmCloth.Length, "Clothing"); GmTray(rx, T, tw, held, "In hand");
            for (int i = 0; i < GmCloth.Length; i++) Place(GmCloth[i], lx + 14, T + 42 + i * pitch, s, true); for (int i = 0; i < GmHeld.Length; i++) if (!two) Place(GmHeld[i], hx, T + 42 + i * hp, hs, false); else if (i == 0) for (int j = 0; j < 2; j++) MainPlace(j, hx, T + 42 + j * hp, hs); else Place(GmHeld[i], hx, T + 42 + (i + 1) * hp, hs, false);
            CostumeTile(rx, T + held + 10, tw, 46 + hp, hs); // MenusCostume.cs
            GmJewels(Mathf.Min(Cx - lx - tw, rx - Cx) - 12, Mathf.Min(s, 80));
            // what is left in the middle turns the figure
            if ((Mx.Over(lx + tw, T, rx - lx - tw, B - T) || Mx.Over(rx, T + held, tw, B - T - held)) && Mx.TakeClick()) holding = true;
            if (costume) CostumePage(px, T, pw, B - T); else if (gmBag) BagPaper(px, T, pw, B - T); else PiecePage(px, T, pw, B - T); GmDragging(); Foot("Mouse", "drag to turn", "O", "close", "Q E", "next page", "Esc", "back");
        }

        // ---- the numbers on the left ----
        static void GmNumbers(float x, float w, float k)
        {
            float pad = Mathf.Lerp(24, 30, k), X = x + pad, ww = w - 2 * pad, y = T + 24, f = Mathf.Lerp(84, 96, k), tx = X + f + 16, tw = ww - f - 16; var b = Bag.Me; Mx.Plate(x, T, w, B - T);
            Mx.Face("heroes", Game.I.classI * 2 + (Game.I.female ? 1 : 0), 6, 288, X, y, f, Mx.Of(Mx.Lit(Mx.Accent), .55f)); Mx.Text(tx, y - 4, tw, 40, Name, 28, Mx.Cream, TextAnchor.MiddleLeft, Mx.Bold); Mx.Text(tx, y + 32, tw, 26, P.c.name + ": " + P.c.role.ToLower(), 17, Mx.Soft, TextAnchor.MiddleLeft);
            bool max = P.level >= ZoneRules.Top; float need = DB.XpFor(P.level); XpBar(tx + 2, y + 65, tw - 2, 12); Mx.Text(tx, y + 78, tw, 24, max ? "Highest level" : P.xp + " of " + (int)need + " experience" + (Rested.Pool > 0 ? ", rested" : ""), 16, Mx.Soft, TextAnchor.MiddleLeft); y += 118;

            int free = Bag.Free; Mx.Section(X, y, ww, "Stat points"); if (free > 0) { Mx.Card(X + ww - 118, y, 118, 32, Mx.Warm(Mx.Accent)); Mx.Text(X + ww - 118, y - 1, 118, 32, free + " to spend", 17, Color.white, TextAnchor.MiddleCenter, Mx.Bold); } y += 42;
            float sx = Mathf.Lerp(9, 14, k), nx = Mathf.Lerp(42, 56, k), num = Mathf.Lerp(42, 46, k);
            for (int i = 0; i < 5; i++)
            {
                bool can = free > 0 && b.sp[i] < Bag.StatMost; float px = X + ww - 46, mx = px - 42; Mx.Card(X, y, ww, 58, new Color(.11f, .23f, .34f, .75f)); Mx.Sign(StatSign[i], X + sx, y + 15, 28, Mx.Lit(Mx.Accent));
                Mx.Text(X + nx, y + 4, mx - num - X - nx, 28, Bag.Stats[i], 20, Mx.Cream, TextAnchor.MiddleLeft, Mx.Bold); Mx.Text(X + nx, y + 29, mx - num + 2 - X - nx, 24, StatSay(i), 16, Mx.Soft, TextAnchor.MiddleLeft); Mx.Num(mx - num - 4, y, num - 6, 57, b.sp[i].ToString(), 24, b.sp[i] > 0 ? Mx.Gold : Mx.Faint, TextAnchor.MiddleRight);
                if (Mx.Mini(mx, y + 11, 36, "plus", can)) { Bag.Spend(i, 1); Sfx.Play("heal", .4f); }
                bool o = can && Mx.Point(px, y + 11, 38, 36); Mx.Card(px, y + 11, 38, 36, o ? Mx.Warm(Mx.Accent) : new Color(.16f, .30f, .42f, can ? 1 : .45f)); Mx.Text(px, y + 10, 38, 36, "+5", 17, can ? Mx.Cream : Mx.Of(Mx.Faint, .7f), TextAnchor.MiddleCenter, Mx.Bold); if (can && Mx.Hit(px, y + 11, 38, 36)) { Bag.Spend(i, 5); Sfx.Play("heal", .5f); } y += 64;
            }
            y += 4; Mx.Section(X, y, ww, "All together"); y += 36;
            Row(X, ref y, ww, "Outfit", SetName()); Row(X, ref y, ww, "Armour", Bag.Bonus("armour").ToString("0.#")); Row(X, ref y, ww, "Damage taken", "-" + ((1 - Bag.Bonus("taken")) * 100).ToString("0.0") + "%"); Row(X, ref y, ww, "Damage dealt", "+" + ((Bag.Bonus("damage") - 1) * 100).ToString("0.0") + "%");
            Row(X, ref y, ww, "Extra damage", "+" + Bag.Bonus("flat").ToString("0.#") + " each hit"); Row(X, ref y, ww, "Attack speed", "+" + ((Bag.Bonus("speed") - 1) * 100).ToString("0.0") + "%"); Row(X, ref y, ww, "Food and pace", "+" + Mathf.RoundToInt((Bag.Bonus("food") - 1) * 100) + "%, +" + Mathf.RoundToInt((Bag.Bonus("walk") - 1) * 100) + "%");
            if (B - y > 62 && Mx.Btn(X + 30, B - 66, ww - 60, 46, Sure("Take the points back"), false, free < Bag.StatPerLevel * P.level, 18)) if (Again("")) Bag.Back();
        }

        // ---- the places round the figure ----
        static void GmTray(float x, float y, float w, float h, string name) { Mx.Nine("shadow", x - 24, y - 20, w + 48, h + 48, 96, 44, Mx.Of(Color.white, .5f)); Mx.Card(x, y, w, h, new Color(.055f, .125f, .20f, .80f)); Mx.CardRim(x, y, w, h, Mx.Of(Mx.Gold, .45f)); if (name != null) { Mx.Text(x + 6, y + 6, w - 12, 28, name, 18, Mx.Gold, TextAnchor.MiddleCenter, Mx.Bold); Mx.Box(x + w / 2 - 18, y + 34, 36, 1.5f, Mx.Of(Mx.Gold, .6f)); } }

        static void Place(int i, float x, float y, float s, bool left)
        {
            var b = Bag.Me; bool pole = i == PoleAt; int c = pole ? 0 : b.w[i]; bool on = sel == i && !costume, hid = c != 0 && GmHides(i) && (b.hd >> i & 1) == 1;
            if (Mx.Slot(x, y, s, c != 0 ? Gear.Rarity(Id, c) : -1, on)) { if (on && i == 6 && c != 0) { b.lamp = 1 - b.lamp; Bag.Save(); } if (!on) top = 0; sel = i; costume = gmBag = false; }
            if (!pole) GmTarget(i, i, x, y, s); if (pole) Mx.Cell("poles", b.pole, 8, 160, x + 8, y + 8, s - 16, s - 16, Color.white); else if (c != 0) Mx.Piece(Id, c, x + 6, y + 6, s - 12, hid ? .38f : 1); else GmGhost(i, x, y, s, new Color(1, 1, 1, .26f));
            if (hid) { float q = s * .30f, ex = x + s - q - 5, ey = y + 5; Mx.Img("disc", ex, ey, q, q); Mx.Sign("eye", ex + q * .2f, ey + q * .2f, q * .6f, Mx.Soft); Mx.Spin(ex + q / 2, ey + q / 2, 45); Mx.Box(ex + q * .14f, ey + q / 2 - 1.2f, q * .72f, 2.4f, Mx.Rose, 1); Mx.Even(); }
            if (i == 6 && c != 0) GmState(x, y, s, b.lamp > 0 ? "lit" : "out", b.lamp > 0); if (i == 0 && c != 0 && HasMask(c)) GmState(x, y, s, b.mk == 1 ? "no mask" : "mask", b.mk != 1);
            if (!pole && GmUp[i]) { float q = s * .30f, m = 2 * Mx.Pulse(2.4f); Mx.Img("disc", x - 5, y - 5, q, q); Mx.Img("discfill", x - 5 + q * .1f, y - 5 + q * .1f, q * .8f, q * .8f, new Color(.13f, .52f, .43f)); Mx.Sign("up", x - 5 + q * .22f, y - 5 + q * .20f - m * .5f, q * .56f, Color.white); }
            Mx.Text(x - 14, y + s + 1, s + 28, 24, pole ? "Pole" : Gear.Places[i], 16, on ? Mx.Gold : c == 0 && !pole ? Mx.Soft : Mx.Cream, TextAnchor.MiddleCenter, Mx.Bold);
        }
        static void GmState(float x, float y, float s, string t, bool on) { Mx.Ring(x, y + s - 30, s - 11, 24, t, 16, on ? Mx.Gold : Mx.Soft, TextAnchor.MiddleRight); }
        // what would lie in an empty place, as a shadow. Jewellery has no sign on the sheet, so it is drawn from circles and drops
        static void GmGhost(int i, float x, float y, float s, Color c)
        {
            if (i < GmSigns.Length) { Mx.Sign(GmSigns[i], x + s * .28f, y + s * .28f, s * .44f, c); return; } float m = x + s / 2, t = Mathf.Max(2, s * .035f);
            if (i == 9) { Mx.Edge(m - s * .22f, y + s * .18f, s * .44f, s * .44f, c, t, s * .22f); Mx.Img("pip", m - s * .11f, y + s * .58f, s * .22f, s * .22f, c); }
            else if (i == 10) { Mx.Edge(m - s * .19f, y + s * .38f, s * .38f, s * .38f, c, t * 1.4f, s * .19f); Mx.Img("pip", m - s * .12f, y + s * .20f, s * .24f, s * .24f, c); }
            else for (int j = -1; j < 2; j += 2) { float e = m + j * s * .15f; Mx.Edge(e - s * .06f, y + s * .24f, s * .12f, s * .12f, c, t * .8f, s * .06f); Mx.Sign("drop", e - s * .13f, y + s * .38f, s * .26f, c); }
        }

        // ---- the jewellery: three places on one chain ----
        // which set the three belong to and how many of them do; -1 when nothing is worn
        static int GmSet(out int n) { var w = Bag.Me.w; int a = 0, b = 0; foreach (int i in GmGems) if (w[i] != 0) { if (Jewel.Set(w[i]) == 0) a++; else b++; } n = Mathf.Max(a, b); return n == 0 ? -1 : a >= b ? 0 : 1; }
        static string GmSetName(int set) { foreach (int i in GmGems) { int c = Bag.Me.w[i]; if (c != 0 && Jewel.Set(c) == set) return Jewel.SetName(c); } return ""; }
        static string GmSetSay() { int n, set = GmSet(out n); return set < 0 ? "None worn" : n == 3 ? GmSetName(set) + " set" : n == 2 ? "2 of 3 match" : "No set yet"; }
        static void GmChain(float x, float y, float s, float g) { var w = Bag.Me.w; for (int i = 0; i < 2; i++) { int a = w[9 + i], b = w[10 + i]; bool one = a != 0 && b != 0 && Jewel.Set(a) == Jewel.Set(b); var c = one ? Mx.Gold : Mx.Of(Mx.Faint, .45f); float X = x + s + i * (s + g), Y = y + s / 2; Mx.Box(X - 2, Y - 1.5f, g + 4, 3, c, 1.5f); float p = Mathf.Min(14, g - 2); Mx.Img("pip", X + g / 2 - p / 2, Y - p / 2, p, p, c); } }
        static void GmJewels(float half, float s)
        {
            int n; GmSet(out n); bool all = n == 3, side = half >= 206, wide = half >= 238; if (!wide) s = Mathf.Min(s, side ? 76 : 72);
            // the words stand beside the three places, or above them where the window is narrow. Low enough to leave the shoes free
            float g = wide || !side ? 24 : 12, word = !side ? 0 : wide ? 132 : 126, sw = 3 * s + 2 * g, tw = sw + 32 + word, th = s + 40 + (side ? 0 : 26), x = Cx - tw / 2, y = B - th + (side ? 0 : 8), X = x + 16 + word, Y = y + 10 + (side ? 0 : 26); var say = all ? Mx.Gold : Mx.Soft;
            GmTray(x, y, tw, th, null); if (all) Mx.CardRim(x, y, tw, th, Mx.Of(Mx.Gold, .6f + .3f * Mx.Pulse(1.6f)));
            if (side) { Mx.Text(x + 18, y + th / 2 - 31, word - 8, 30, "Jewellery", 20, Mx.Gold, TextAnchor.MiddleLeft, Mx.Bold); Mx.Text(x + 18, y + th / 2 - 1, word - 8, 26, GmSetSay(), 16, say, TextAnchor.MiddleLeft, all ? Mx.Bold : null); }
            else { Mx.Text(x + 16, y + 6, sw / 2, 26, "Jewellery", 18, Mx.Gold, TextAnchor.MiddleLeft, Mx.Bold); Mx.Text(x + 16 + sw / 2 - 20, y + 6, sw / 2 + 20, 26, GmSetSay(), 16, say, TextAnchor.MiddleRight, all ? Mx.Bold : null); }
            GmChain(X, Y, s, g); for (int i = 0; i < 3; i++) Place(GmGems[i], X + i * (s + g), Y, s, false);
        }

        // ---- better or not ----
        // more than 0: the piece q is better than the worn c. A jewel only when neither of its two numbers gets worse
        static float GmBetter(int q, int c)
        {
            int s = Gear.Place(q); if (Jewel.Is(q)) { float a = Jewel.Speed(q) - (c == 0 ? 0 : Jewel.Speed(c)), d = Jewel.Flat(q) - (c == 0 ? 0 : Jewel.Flat(c)); return a >= 0 && d >= 0 ? a + d : a <= 0 && d <= 0 ? a + d : 0; }
            return s == 6 ? Gear.Rank(Id, q) - (c == 0 ? 0 : Gear.Rank(Id, c)) : Better(q, c);
        }
        static void GmLook() { for (int i = 0; i < GmUp.Length; i++) GmUp[i] = false; var b = Bag.Me; foreach (int q in b.e) { int s = Gear.Place(q); if (s >= 0 && s < b.w.Length && !GmUp[s] && !(Wield.On && s == WieldCore.Hand && !Gear.Fits(Id, q)) && Bag.CanWear(q) && GmBetter(q, b.w[s]) > .04f) GmUp[s] = true; } } // WEAPON

        // ---- the page about one piece, and what the bag has for the same place ----
        static void PiecePage(float x, float y, float w, float h)
        {
            float pad = w < 440 ? 26 : 34, X = x + pad, ww = w - 2 * pad, Y = y + 28; Mx.Page(x, y, w, h); var b = Bag.Me; if (sel == PoleAt) { Poles(X, y + 26, ww, h - 52); return; }
            if (Mx.Btn(X, y + h - 64, ww, 46, "Open your bag", false, true, 19, null, true)) { GmOpenBag(true); return; } h -= 60;
            int c = GmWorn(); bool gem = sel >= 9;
            if (c == 0) { Mx.Head(X, Y, ww, Gear.Places[sel], 28, Mx.Ink); Mx.Rule(X, Y + 58, ww, Mx.InkGold); Mx.Text(X, Y + 78, ww, 30, "Nothing worn here.", 19, Mx.InkSoft); Y += 122; if (gem) GmSetCard(X, ref Y, ww); }
            else
            {
                if (gem) { GmGemHead(X, ref Y, ww, c); GmSetCard(X, ref Y, ww); } else PieceHead(X, ref Y, ww, c, 0);
                if (sel == 7 && Gear.Plus(c) >= WeaponGlow.From && GmShow(X, ref Y, ww, "Weapon glow", !WeaponGlow.Hidden)) { WeaponGlow.Hidden = !WeaponGlow.Hidden; Sfx.Play("tick", .5f); }
                if (sel == 0 && HasMask(c))
                {   // two things on one head, each shown by itself
                    if (GmShow(X, ref Y, ww, "Hood or helmet", (b.hd & 1) == 0)) { b.hd ^= 1; Bag.Save(); } if (GmShow(X, ref Y, ww, "Mask", b.mk != 1)) { b.mk = b.mk == 1 ? 0 : 1; Bag.Save(); } Y += 4;
                    if (Mx.Btn(X, Y, ww, 48, "Take it off", false, true, 19, null, true)) Bag.Off(sel);
                }
                else
                {
                    int other = Wield.Me != null && sel == WieldCore.Hand && gmMain != Wield.Me.mLast ? WieldCore.MainAt(Wield.Me, gmMain) : -1; /* the main weapon that is not in the hand */ bool two = GmHides(sel); float bw = two || other >= 0 ? ww / 2 - 6 : ww; if (other >= 0 && Mx.Btn(X + ww / 2 + 6, Y, bw, 48, "Take in hand", false, true, 19, null, true)) Wield.Take(other); if (two && Mx.Btn(X + ww / 2 + 6, Y, bw, 48, (b.hd >> sel & 1) == 1 ? "Show it" : "Hide it", false, true, 19, null, true)) { b.hd ^= 1 << sel; Bag.Save(); }
                    if (Mx.Btn(X, Y, bw, 48, sel == 6 ? b.lamp > 0 ? "Put it out" : "Light it" : "Take it off", false, true, 19, null, true)) { if (sel == 6) { b.lamp = 1 - b.lamp; Bag.Save(); } else if (other >= 0) Wield.Lay(other); else Bag.Off(sel); }
                }
                Y += 66;
            }
            if (Wield.On && sel == WieldCore.Hand) CarriedRow(X, ref Y, ww); c = GmWorn(); Mx.Section(X, Y, ww, "In your bag", true); Y += 40; GmList.Clear(); for (int i = 0; i < b.e.Length; i++) if (Gear.Place(b.e[i]) == sel) GmList.Add(i); GmList.Sort((p, q) => { int d = Gear.Rank(Id, b.e[q]) - Gear.Rank(Id, b.e[p]); return d != 0 ? d : p - q; }); // WEAPON
            if (GmList.Count == 0) { Mx.Text(X, Y, ww, 80, gem ? (c == 0 ? "No " : "No other ") + Gear.Places[sel].ToLower() + " in your bag." : "Nothing for this place. Smiths, tailors and tanners sell gear, and the lords of the Spire drop it.", 18, Mx.InkSoft, TextAnchor.UpperLeft, null, true); return; }
            int rows = Mathf.Max(1, (int)((y + h - 16 - Y) / 74)), from = Scroll(X, Y, ww + 12, rows * 74 - 8, rows, GmList.Count);
            for (int i = 0; i < rows && from + i < GmList.Count; i++) { GmTake(GmList[from + i], X, Y + i * 74, ww, 66); if (GmRow(X, Y + i * 74, ww, b.e[GmList[from + i]], c)) { GmWear(GmList[from + i], gmMain); break; } }
        }
        static readonly List<int> GmList = new List<int>();

        // one line of the bag. Says whether it was pressed
        static bool GmRow(float x, float y, float w, int q, int c)
        {
            bool can = Bag.CanWear(q), gem = Jewel.Is(q), o = Mx.Point(x, y, w, 66); float side = gem ? 118 : 76, tw = w - 74 - side; Mx.Card(x, y, w, 66, new Color(.78f, .66f, .46f, o ? .62f : .34f)); if (o) Mx.CardRim(x, y, w, 66, Mx.Of(Mx.InkGold, .8f));
            Mx.Img("slot", x + 5, y + 4, 58, 58); Mx.Img("slotrare", x + 5, y + 4, 58, 58, Gear.RareC[Gear.Rarity(Id, q)]); Mx.Piece(Id, q, x + 9, y + 8, 50, can ? 1 : .5f); Mx.Text(x + 74, y + 6, tw, 30, Gear.Name(Id, q), 18, Mx.Ink, TextAnchor.MiddleLeft, Mx.Bold);
            Mx.Text(x + 74, y + 34, tw, 26, can ? "Rank " + Gear.Rank(Id, q) : Wield.On ? Wield.WhyNot(q) : Gear.Fits(Id, q) ? "Needs level " + Gear.Level(Id, q) : "Made for another class", 16, can ? Mx.InkSoft : Mx.InkBad, TextAnchor.MiddleLeft); // WEAPON
            if (gem) { GmMore(x + w - side, y + 8, side - 10, Jewel.Speed(q) - (c == 0 ? 0 : Jewel.Speed(c)), "% speed"); GmMore(x + w - side, y + 34, side - 10, Jewel.Flat(q) - (c == 0 ? 0 : Jewel.Flat(c)), " damage"); }
            else { float d = GmBetter(q, c); if (Mathf.Abs(d) > .04f) { var col = d > 0 ? Mx.InkGood : Mx.InkBad; Mx.Sign(d > 0 ? "up" : "down", x + w - 40, y + (sel == 6 ? 21 : 12), 24, col); if (sel != 6) Mx.Text(x + w - 84, y + 36, 72, 24, (d > 0 ? "+" : "") + d.ToString("0.#"), 16, col, TextAnchor.MiddleRight, Mx.Bold); } }
            return Mx.Hit(x, y, w, 66);
        }
        static void GmMore(float x, float y, float w, float d, string of) { bool no = Mathf.Abs(d) < .04f; Mx.Text(x, y, w, 24, (no ? "Same" : (d > 0 ? "+" : "") + d.ToString("0.#")) + (no ? of.Replace("%", "") : of), 16, no ? Mx.InkSoft : d > 0 ? Mx.InkGood : Mx.InkBad, TextAnchor.MiddleRight, no ? null : Mx.Bold); }

        // a line with a switch: is this part seen?
        static bool GmShow(float x, ref float y, float w, string s, bool on) { Mx.Card(x, y, w, 50, new Color(.78f, .66f, .46f, .30f)); Mx.Text(x + 16, y, w - 200, 49, s, 19, Mx.Ink, TextAnchor.MiddleLeft, Mx.Bold); Mx.Text(x + w - 184, y, 86, 49, on ? "Shown" : "Hidden", 17, on ? Mx.InkGood : Mx.InkSoft, TextAnchor.MiddleRight); bool hit = Mx.Switch(x + w - 88, y + 6, on); y += 56; return hit; }

        // name, picture and the two numbers of a jewel
        static void GmGemHead(float x, ref float y, float w, int c)
        {
            int r = Gear.Rarity(Id, c); float ps = 150; Mx.Text(x, y, w, 40, Gear.Name(Id, c), 27, Mx.Ink, TextAnchor.MiddleLeft, Mx.Bold); y += 42; Mx.Text(x, y, w, 26, Gear.Rare[r] + " " + Gear.Places[Gear.Place(c)].ToLower() + ", rank " + Gear.Rank(Id, c) + ", from level " + Gear.Level(Id, c), 17, Color.Lerp(Gear.RareC[r], new Color(.25f, .18f, .20f), r == 0 ? .55f : .42f), TextAnchor.MiddleLeft, Mx.Bold); y += 34;
            Mx.Img("slot", x, y, ps, ps); Mx.Img("slotrare", x, y, ps, ps, Gear.RareC[r]); Mx.Piece(Id, c, x + 10, y + 10, ps - 20); float X = x + ps + 20, Y = y; Big(X, ref Y, w - ps - 20, "Attack speed", "+" + Jewel.Speed(c).ToString("0.#") + "%", 0); Big(X, ref Y, w - ps - 20, "Extra damage", "+" + Jewel.Flat(c).ToString("0.#"), 0); y += ps + 12;
            string t = Gear.Text(Id, c); float th = Mx.Tall(t, 18, w); Mx.Text(x, y, w, th, t, 18, Mx.InkSoft, TextAnchor.UpperLeft, null, true); y += th + 14;
        }
        // the three of them on one card: which match, and a way from one to the next
        static void GmSetCard(float x, ref float y, float w)
        {
            int n, set = GmSet(out n); bool all = n == 3; float s = 50, g = 12, X = x + w - 3 * s - 2 * g - 12; Mx.Card(x, y, w, 70, all ? new Color(.86f, .66f, .32f, .50f) : new Color(.78f, .66f, .46f, .30f)); if (all) Mx.CardRim(x, y, w, 70, Mx.InkGold);
            Mx.Text(x + 14, y + 8, X - x - 24, 28, GmSetSay(), 18, all ? Mx.InkGold : Mx.Ink, TextAnchor.MiddleLeft, Mx.Bold); Mx.Text(x + 14, y + 35, X - x - 24, 24, all ? "All three match" : n == 2 ? GmSetName(set) : "Your jewellery", 16, Mx.InkSoft, TextAnchor.MiddleLeft);
            for (int i = 0; i < 3; i++) { int j = GmGems[i], c = Bag.Me.w[j]; float sx = X + i * (s + g); if (Mx.Slot(sx, y + 10, s, c != 0 ? Gear.Rarity(Id, c) : -1, sel == j) && sel != j) { sel = j; top = 0; } if (c != 0) Mx.Piece(Id, c, sx + 4, y + 14, s - 8); else GmGhost(j, sx, y + 10, s, new Color(1, 1, 1, .34f)); } y += 84;
        }
    }
}
