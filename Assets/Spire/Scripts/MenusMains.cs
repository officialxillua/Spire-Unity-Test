// The gear page: the two main weapons, and the bag beside them out of which a piece is dragged onto its place (Owen, 1 January).
using System.Collections.Generic;
using UnityEngine;

namespace SpireTest
{
    public static partial class Menus
    {
        static int gmMain;                 // which of the two main weapons is looked at while the weapon is the chosen place
        static bool gmBag;                 // the bag lies open on the paper
        static int gmDrag = -1, gmCode, gmOver = -1, gmSeen; static bool gmMoved; static Vector2 gmFrom; static float gmLast, gmTapped = -9; // the piece at the mouse: where in the bag, its number, the place under it
        const int GmMainAt = 100;          // the two main weapons as places to drop on
        static readonly List<int> GmAll = new List<int>();

        static int GmCodeOf(int k) { var m = Wield.Me; int p = m == null ? -1 : WieldCore.MainAt(m, k); return p < 0 ? 0 : p == m.at ? m.w[WieldCore.Hand] : m.aw[p]; }
        /// what lies in the chosen place
        static int GmWorn() { return Wield.Me != null && sel == WieldCore.Hand ? GmCodeOf(gmMain) : Bag.Me.w[sel]; }
        static void GmOpenBag(bool v) { gmBag = v; costume = false; top = 0; gmSeen = 0; }

        static void MainPlace(int k, float x, float y, float s)
        {
            var m = Wield.Me; int p = WieldCore.MainAt(m, k), c = GmCodeOf(k); bool on = sel == WieldCore.Hand && gmMain == k && !costume, hand = p >= 0 && p == m.at;
            if (Mx.Slot(x, y, s, c != 0 ? Gear.Rarity(m.ac[p], c) : -1, on)) { top = 0; sel = WieldCore.Hand; gmMain = k; costume = gmBag = false; }
            if (c != 0) Mx.Piece(m.ac[p], c, x + 6, y + 6, s - 12); else GmGhost(WieldCore.Hand, x, y, s, new Color(1, 1, 1, .26f));
            if (hand) GmState(x, y, s, "in hand", true); else if (c != 0) Mx.KeyCap(x - 6, y + s - 20, Wield.KeyWord, 24);
            GmTarget(GmMainAt + k, WieldCore.Hand, x, y, s); Mx.Text(x - 14, y + s + 1, s + 28, 24, "Weapon " + (k + 1), 16, on ? Mx.Gold : c == 0 ? Mx.Soft : Mx.Cream, TextAnchor.MiddleCenter, Mx.Bold);
        }

        // ---- dragging ----
        /// a place shines while a piece that belongs there is at the mouse
        static void GmTarget(int id, int place, float x, float y, float s)
        {
            if (gmDrag < 0 || !gmMoved || Gear.Place(gmCode) != place) return; bool o = Mx.Over(x - 8, y - 8, s + 16, s + 16); if (o) gmOver = id; float g = o ? 7 : 4; Mx.CardRim(x - g, y - g, s + 2 * g, s + 2 * g, o ? Mx.Gold : Mx.Of(Mx.Gold, .45f + .4f * Mx.Pulse(2)));
        }
        /// the mouse goes down on a piece of the bag: a short press is a click, a pull takes it along
        static void GmTake(int i, float x, float y, float w, float h) { if (!Mx.Click || Mx.Keys || !Mx.Over(x, y, w, h) || !Mx.TakeClick()) return; gmDrag = i; gmCode = Bag.Me.e[i]; gmFrom = Mx.Mouse; gmMoved = false; gmLast = Time.unscaledTime; Sfx.Play("tick", .5f); }
        static void GmWear(int i, int main) { if (Wield.Me != null && Gear.Place(Bag.Me.e[i]) == WieldCore.Hand) Wield.Fit(main, i); else Bag.Wear(i); }
        static void GmDragging()
        {
            if (gmDrag < 0) return; if (Time.unscaledTime - gmLast > .5f) { gmDrag = -1; return; } gmLast = Time.unscaledTime; if (!gmMoved && (Mx.Mouse - gmFrom).magnitude > 10) gmMoved = true;
            if (Mx.Held) { if (gmMoved) { float s = 88; Mx.Img("slot", Mx.Mouse.x - s / 2, Mx.Mouse.y - s / 2, s, s, Mx.Of(Color.white, .8f)); Mx.Piece(Id, gmCode, Mx.Mouse.x - s / 2 + 5, Mx.Mouse.y - s / 2 + 5, s - 10); } return; }
            var e = Bag.Me.e; int i = gmDrag < e.Length && e[gmDrag] == gmCode ? gmDrag : System.Array.IndexOf(e, gmCode), to = gmOver; gmDrag = -1; if (i < 0) return;
            if (gmMoved) { if (to < 0) return; costume = false; if (to >= GmMainAt) { sel = WieldCore.Hand; gmMain = to - GmMainAt; } else sel = to; GmWear(i, gmMain); return; }
            if (!gmBag) { GmWear(i, gmMain); return; }
            if (gmSeen == gmCode && Time.unscaledTime - gmTapped < .4f) { gmTapped = -9; GmWear(i, gmMain); } else { gmSeen = gmCode; gmTapped = Time.unscaledTime; }
        }

        // ---- the bag on the paper ----
        static void BagPaper(float x, float y, float w, float h)
        {
            float pad = w < 440 ? 26 : 34, X = x + pad, ww = w - 2 * pad, Y = y + 28; Mx.Page(x, y, w, h); var b = Bag.Me; Mx.Head(X, Y, ww, "Your bag", 28, Mx.Ink); Mx.Text(X, Y, ww, 44, Bag.Used + " of " + Bag.Cap + " places", 17, Mx.InkSoft, TextAnchor.MiddleRight); Mx.Rule(X, Y + 58, ww, Mx.InkGold); Y += 70;
            Mx.Text(X, Y, ww, 48, "Drag a piece onto its place, or press it twice.", 17, Mx.InkSoft, TextAnchor.UpperLeft, null, true); Y += 50; float foot = y + h - 70; if (Mx.Btn(X, foot, ww, 48, "Close the bag", false, true, 19, null, true)) { GmOpenBag(false); return; }
            GmAll.Clear(); for (int i = 0; i < b.e.Length; i++) GmAll.Add(i); GmAll.Sort((p, q) => { int a = Gear.Place(b.e[p]) == sel ? 0 : 1, c = Gear.Place(b.e[q]) == sel ? 0 : 1; if (a != c) return a - c; int d = Gear.Rank(Id, b.e[q]) - Gear.Rank(Id, b.e[p]); return d != 0 ? d : p - q; });
            if (GmAll.Count == 0) { Mx.Text(X, Y, ww, 80, "No gear in your bag. Smiths, tailors and tanners sell it, and the lords of the Spire drop it.", 18, Mx.InkSoft, TextAnchor.UpperLeft, null, true); return; }
            float info = foot - 84, g = 8; int cols = Mathf.Max(3, (int)((ww - 12 + g) / 92)); float s = (ww - 12 + g) / cols - g; int rows = Mathf.Max(1, (int)((info - 10 - Y + g) / (s + g))), lines = (GmAll.Count + cols - 1) / cols, t0 = Scroll(X, Y, ww + 12, rows * (s + g) - g, rows, lines), told = gmDrag >= 0 ? gmCode : gmSeen;
            for (int j = 0; j < rows * cols; j++)
            {
                int n = t0 * cols + j; if (n >= GmAll.Count) break; int i = GmAll[n], c = b.e[i]; float xx = X + j % cols * (s + g), yy = Y + j / cols * (s + g); bool can = Bag.CanWear(c); GmTake(i, xx, yy, s, s);
                if (Mx.Slot(xx, yy, s, Gear.Rarity(Id, c), gmSeen == c, can, true)) { GmWear(i, gmMain); break; } if (gmDrag < 0 && Mx.Over(xx, yy, s, s)) told = c; Mx.Piece(Id, c, xx + 6, yy + 6, s - 12, gmDrag == i && gmMoved ? .25f : can ? 1 : .45f);
            }
            if (told != 0) { Mx.Text(X, info, ww, 30, Gear.Name(Id, told), 19, Mx.Ink, TextAnchor.MiddleLeft, Mx.Bold); bool can = Bag.CanWear(told); Mx.Text(X, info + 30, ww, 26, can ? (Gear.Place(told) == WieldCore.Hand ? "Weapon" : Gear.Places[Gear.Place(told)]) + ", rank " + Gear.Rank(Id, told) : Wield.On ? Wield.WhyNot(told) : Gear.Fits(Id, told) ? "Needs level " + Gear.Level(Id, told) : "Made for another class", 16, can ? Mx.InkSoft : Mx.InkBad, TextAnchor.MiddleLeft); }
        }
    }
}
