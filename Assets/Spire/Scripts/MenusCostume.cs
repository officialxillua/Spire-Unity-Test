// The costume on the gear page: a tile below what is held, and its page on the paper to the right. One of the class outfits one owns is worn over the armour, or none, and each part of what is seen can be left off.
// What it does to the figure and how it is kept: Costume.cs.
using System.Collections.Generic;
using UnityEngine;

namespace SpireTest
{
    public static partial class Menus
    {
        static bool costume; static readonly List<int> CoList = new List<int>();

        // the tile that opens the page
        static void CostumeTile(float x, float y, float w, float h, float s)
        {
            var b = Bag.Me; int set = Costume.On(Id, b), i = set >= 0 ? set : b.cs < 0 && Costume.Own(Id, b, -b.cs - 1) ? -b.cs - 1 : -1; GmTray(x, y, w, h, "Costume"); float X = x + 14, Y = y + 42; if (Mx.Slot(X, Y, s, set >= 0 ? Gear.Rarity(Id, Gear.Code(1, set)) : -1, costume)) { costume = !costume; top = 0; }
            if (i >= 0) Mx.Piece(Id, Gear.Code(1, i), X + 6, Y + 6, s - 12, set >= 0 ? 1 : .38f); else Mx.Sign("shirt", X + s * .28f, Y + s * .28f, s * .44f, new Color(1, 1, 1, .26f)); Mx.Text(X - 14, Y + s + 1, s + 28, 24, set >= 0 ? "On" : "Off", 16, set >= 0 ? Mx.Gold : Mx.Soft, TextAnchor.MiddleCenter, Mx.Bold);
        }

        static void CostumePage(float x, float y, float w, float h)
        {
            float pad = w < 440 ? 26 : 34, X = x + pad, ww = w - 2 * pad, Y = y + 28; Mx.Page(x, y, w, h); var b = Bag.Me; var S = MD.Wear(Id); int set = Costume.On(Id, b); CoList.Clear(); for (int i = 0; i < S.sets.Length; i++) if (Costume.Own(Id, b, i)) CoList.Add(i);
            Mx.Head(X, Y, ww, "Costume", 28, Mx.Ink); Mx.Rule(X, Y + 58, ww, Mx.InkGold); Y += 72; string t = "A class outfit worn over your armour. Only the look changes, your armour keeps its numbers."; float th = Mx.Tall(t, 17, ww); Mx.Text(X, Y, ww, th, t, 17, Mx.InkSoft, TextAnchor.UpperLeft, null, true); Y += th + 14;
            // on or off: the one chosen last comes back
            if (CoList.Count > 0) { Mx.Card(X, Y, ww, 50, new Color(.78f, .66f, .46f, .30f)); Mx.Text(X + 16, Y, ww - 120, 49, set >= 0 ? "Costume is on" : "Armour is shown", 19, Mx.Ink, TextAnchor.MiddleLeft, Mx.Bold); if (Mx.Switch(X + ww - 88, Y + 6, set >= 0)) { int old = Mathf.Abs(b.cs) - 1; b.cs = set >= 0 ? -(set + 1) : (CoList.Contains(old) ? old : CoList[0]) + 1; Bag.Save(); } Y += 62; }

            // the parts, two beside each other; what the outfit does not have is not there
            Mx.Section(X, Y, ww, set >= 0 ? "Parts of the costume" : "Parts of your armour", true); Y += 40; float g = 8, cw = (ww - g) / 2; int n = 0; bool fem = P.female;
            for (int i = 0; i < Costume.Name.Length; i++) { if (!Costume.Has(Id, b, fem, i)) continue; if (CoPart(X + n % 2 * (cw + g), Y + n / 2 * 50, cw, Costume.Name[i], Costume.Shown(Id, b, i))) { Costume.Turn(Id, b, i); Bag.Save(); } n++; }
            if (n == 0) { Mx.Text(X, Y, ww, 30, "Nothing here that comes off.", 18, Mx.InkSoft, TextAnchor.MiddleLeft); Y += 40; } else Y += (n + 1) / 2 * 50 + 10;

            Mx.Section(X, Y, ww, "Your outfits", true); Mx.Text(X, Y, ww, 32, CoList.Count + " of " + S.sets.Length, 17, Mx.InkSoft, TextAnchor.MiddleRight); Y += 40;
            if (CoList.Count == 0) { Mx.Text(X, Y, ww, 90, "You own no whole class outfit yet. The tailor in the city sells them. Every piece of it must be yours.", 18, Mx.InkSoft, TextAnchor.UpperLeft, null, true); return; }
            int rows = Mathf.Max(1, (int)((y + h - 16 - Y) / 74)), from = Scroll(X, Y, ww + 12, rows * 74 - 8, rows, CoList.Count);
            for (int j = 0; j < rows && from + j < CoList.Count; j++) if (CoRow(X, Y + j * 74, ww, CoList[from + j], CoList[from + j] == set)) { int i = CoList[from + j]; if (Mathf.Abs(b.cs) != i + 1) b.ch = 0; b.cs = i == set ? -(i + 1) : i + 1; Bag.Save(); Sfx.Play("level", .3f); break; }
        }
        static bool CoRow(float x, float y, float w, int i, bool on)
        {
            bool o = Mx.Point(x, y, w, 66); int c = Gear.Code(1, i); Mx.Card(x, y, w, 66, on ? new Color(.86f, .66f, .32f, .55f) : new Color(.78f, .66f, .46f, o ? .62f : .34f)); if (on || o) Mx.CardRim(x, y, w, 66, on ? Mx.InkGold : Mx.Of(Mx.InkGold, .8f)); Mx.Img("slot", x + 5, y + 4, 58, 58); Mx.Img("slotrare", x + 5, y + 4, 58, 58, Gear.RareC[Gear.Rarity(Id, c)]); Mx.Piece(Id, c, x + 9, y + 8, 50);
            Mx.Text(x + 74, y + 6, w - 90, 30, MD.Wear(Id).sets[i], 18, Mx.Ink, TextAnchor.MiddleLeft, Mx.Bold); Mx.Text(x + 74, y + 34, w - 90, 26, on ? "Worn. Press to take it off" : "Press to wear it", 16, on ? Mx.InkGood : Mx.InkSoft, TextAnchor.MiddleLeft); return Mx.Hit(x, y, w, 66);
        }
        // a small switch: the whole field can be pressed
        static bool CoPart(float x, float y, float w, string s, bool on)
        {
            bool o = Mx.Point(x, y, w, 42); Mx.Card(x, y, w, 42, on ? new Color(.86f, .66f, .32f, o ? .62f : .45f) : new Color(.60f, .52f, .44f, o ? .40f : .22f)); if (on || o) Mx.CardRim(x, y, w, 42, Mx.Of(Mx.InkGold, on ? .9f : .5f)); Mx.Text(x + 14, y, w - 60, 41, s, 18, on ? Mx.Ink : Mx.InkSoft, TextAnchor.MiddleLeft, Mx.Bold); Mx.Text(x + w - 60, y, 46, 41, on ? "On" : "Off", 17, on ? Mx.InkGood : Mx.InkSoft, TextAnchor.MiddleRight, Mx.Bold); return Mx.Hit(x, y, w, 42);
        }
    }
}
