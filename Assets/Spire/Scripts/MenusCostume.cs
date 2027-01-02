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
            var b = Bag.Me; int set = Costume.On(Id, b), i = set >= 0 ? set : b.cs < 0 && Costume.Own(Id, b, -b.cs - 1) ? -b.cs - 1 : -1; GmTray(x, y, w, h, "Costume"); float X = x + (w - s) / 2, Y = y + 42; string of = Id; int k = i; Costume.Open(ref of, ref k); if (Mx.Slot(X, Y, s, set >= 0 ? Gear.Rarity(of, Gear.Code(1, k)) : -1, costume)) { costume = !costume; top = 0; }
            if (i >= 0) Mx.Piece(of, Gear.Code(1, k), X + 6, Y + 6, s - 12, set >= 0 ? 1 : .38f); else Mx.Sign("shirt", X + s * .28f, Y + s * .28f, s * .44f, new Color(1, 1, 1, .26f)); Mx.Text(X - 14, Y + s + 1, s + 28, 24, set >= 0 ? "On" : "Off", 16, set >= 0 ? Mx.Gold : Mx.Soft, TextAnchor.MiddleCenter, Mx.Bold);
        }

        static void CostumePage(float x, float y, float w, float h)
        {
            float pad = w < 440 ? 26 : 34, X = x + pad, ww = w - 2 * pad, Y = y + 28; Mx.Page(x, y, w, h); var b = Bag.Me; var S = MD.Wear(Id); int set = Costume.On(Id, b); CoList.Clear(); if (Wield.On) { CoOf(Id, b); foreach (var c in WieldCore.Ids) if (c != Id) CoOf(c, b); } else for (int i = 0; i < S.sets.Length; i++) if (Costume.Own(Id, b, i)) CoList.Add(i);
            Mx.Head(X, Y, ww, "Costume", 28, Mx.Ink); Mx.Rule(X, Y + 58, ww, Mx.InkGold); Y += 72; string t = Wield.On ? "An outfit worn over your armour. It stays on, whatever weapon you hold. Only the look changes. For each part, choose what is seen." : "A class outfit worn over your armour. Only the look changes. For each part, choose what is seen."; float th = Mx.Tall(t, 17, ww); Mx.Text(X, Y, ww, th, t, 17, Mx.InkSoft, TextAnchor.UpperLeft, null, true); Y += th + 14;
            // on or off: the one chosen last comes back
            if (CoList.Count > 0) { Mx.Card(X, Y, ww, 50, new Color(.78f, .66f, .46f, .30f)); Mx.Text(X + 16, Y, ww - 120, 49, set >= 0 ? "Costume is on" : "Armour is shown", 19, Mx.Ink, TextAnchor.MiddleLeft, Mx.Bold); if (Mx.Switch(X + ww - 88, Y + 6, set >= 0)) { int old = Mathf.Abs(b.cs) - 1; b.cs = set >= 0 ? -(set + 1) : (CoList.Contains(old) ? old : CoList[0]) + 1; Bag.Save(); } Y += 62; }

            // the parts, two beside each other; what the outfit does not have is not there
            Mx.Section(X, Y, ww, set >= 0 ? "Parts of the costume" : "Parts of your armour", true); Y += 40; float g = 8, cw = (ww - g) / 2; int n = 0; bool fem = P.female;
            if (set >= 0)
            {   // nothing, the armour or the costume, for each part by itself
                for (int j = 0; j < CoOrder.Length; j++) { CoCan[j] = Costume.Can(Id, b, fem, CoOrder[j]); if (Many(CoCan[j])) n++; } float rh = n == 0 ? 46 : Mathf.Clamp((y + h - 16 - 74 - 50 - Y) / n, 36, 46);
                for (int j = 0; j < CoOrder.Length; j++) if (Many(CoCan[j])) { int i = CoOrder[j], now = Costume.State(b, i, CoCan[j]), to = CoThree(X, Y, ww, rh - 6, Costume.Name[i], now, CoCan[j], i == 1 || i == 5 || i == 6); if (to >= 0 && to != now) { Costume.Pick(b, i, to); Bag.Save(); } Y += rh; }
                Y += 10; n = -1;
            }
            else for (int i = 0; i < Costume.Chest; i++) { if (!Costume.Has(Id, b, fem, i)) continue; if (CoPart(X + n % 2 * (cw + g), Y + n / 2 * 50, cw, Costume.Name[i], Costume.Shown(Id, b, i))) { Costume.Turn(Id, b, i); Bag.Save(); } n++; }
            if (n < 0) { } else if (n == 0) { Mx.Text(X, Y, ww, 30, "Nothing here that comes off.", 18, Mx.InkSoft, TextAnchor.MiddleLeft); Y += 40; } else Y += (n + 1) / 2 * 50 + 10;

            Mx.Section(X, Y, ww, "Your outfits", true); Mx.Text(X, Y, ww, 32, Wield.On ? CoList.Count.ToString() : CoList.Count + " of " + S.sets.Length, 17, Mx.InkSoft, TextAnchor.MiddleRight); Y += 40;
            if (CoList.Count == 0) { Mx.Text(X, Y, ww, 90, Wield.On ? "You own no whole outfit yet. The tailor in the city sells them. Every piece of it must be yours." : "You own no whole class outfit yet. The tailor in the city sells them. Every piece of it must be yours.", 18, Mx.InkSoft, TextAnchor.UpperLeft, null, true); return; }
            int rows = Mathf.Max(1, (int)((y + h - 16 - Y) / 74)), from = Scroll(X, Y, ww + 12, rows * 74 - 8, rows, CoList.Count);
            for (int j = 0; j < rows && from + j < CoList.Count; j++) if (CoRow(X, Y + j * 74, ww, CoList[from + j], CoList[from + j] == set)) { int i = CoList[from + j]; if (Mathf.Abs(b.cs) != i + 1) b.ch = b.ca = 0; b.cs = i == set ? -(i + 1) : i + 1; Bag.Save(); Sfx.Play("level", .3f); break; }
        }
        static void CoOf(string c, BagS b) { int n = MD.Wear(c).sets.Length; for (int i = 0; i < n; i++) { int k = WieldCore.Suit(c, i + 1) - 1; if (Costume.Own(c, b, k)) CoList.Add(k); } } // WEAPON
        static bool CoRow(float x, float y, float w, int i, bool on)
        {
            string Id = Menus.Id; Costume.Open(ref Id, ref i); bool o = Mx.Point(x, y, w, 66); int c = Gear.Code(1, i); Mx.Card(x, y, w, 66, on ? new Color(.86f, .66f, .32f, .55f) : new Color(.78f, .66f, .46f, o ? .62f : .34f)); if (on || o) Mx.CardRim(x, y, w, 66, on ? Mx.InkGold : Mx.Of(Mx.InkGold, .8f)); Mx.Img("slot", x + 5, y + 4, 58, 58); Mx.Img("slotrare", x + 5, y + 4, 58, 58, Gear.RareC[Gear.Rarity(Id, c)]); Mx.Piece(Id, c, x + 9, y + 8, 50);
            Mx.Text(x + 74, y + 6, w - 90, 30, Wield.SetName(Id, i), 18, Mx.Ink, TextAnchor.MiddleLeft, Mx.Bold); Mx.Text(x + 74, y + 34, w - 90, 26, on ? "Worn. Press to take it off" : "Press to wear it", 16, on ? Mx.InkGood : Mx.InkSoft, TextAnchor.MiddleLeft); return Mx.Hit(x, y, w, 66);
        }
        static readonly int[] CoOrder = { 0, 1, Costume.Chest, 2, 3, Costume.Legs, 4, 5, 6 }, CoCan = new int[9]; static readonly string[] CoWords = { "Off", "Armour", "Costume" }; static bool Many(int can) { return (can & can - 1) != 0; }
        // one part and what may be seen there, beside each other. plain: only off or on. Gives the one that was pressed, or -1
        static int CoThree(float x, float y, float w, float h, string s, int now, int can, bool plain)
        {
            int o = -1; float lw = Mathf.Min(112, w * .29f), g = 5, sw = (w - lw - 2 * g) / 3; Mx.Text(x + 4, y, lw, h - 1, s, 17, Mx.Ink, TextAnchor.MiddleLeft, Mx.Bold);
            for (int k = 0; k < 3; k++)
            {
                if (plain && k == 1) continue; bool on = now == k, may = (can >> k & 1) == 1; float xx = x + lw + (plain && k == 2 ? 1 : k) * (sw + g), ww = plain && k == 2 ? 2 * sw + g : sw; bool over = may && Mx.Point(xx, y, ww, h);
                Mx.Card(xx, y, ww, h, on ? new Color(.86f, .66f, .32f, .62f) : new Color(.60f, .52f, .44f, !may ? .07f : over ? .40f : .20f)); if (on || over) Mx.CardRim(xx, y, ww, h, Mx.Of(Mx.InkGold, on ? .95f : .5f));
                Mx.Text(xx, y, ww, h - 1, plain && k == 2 ? "On" : CoWords[k], 16, on ? Mx.Ink : may ? Mx.InkSoft : Mx.Of(Mx.InkSoft, .35f), TextAnchor.MiddleCenter, Mx.Bold); if (may && Mx.Hit(xx, y, ww, h)) o = k;
            }
            return o;
        }
        // a small switch: the whole field can be pressed
        static bool CoPart(float x, float y, float w, string s, bool on)
        {
            bool o = Mx.Point(x, y, w, 42); Mx.Card(x, y, w, 42, on ? new Color(.86f, .66f, .32f, o ? .62f : .45f) : new Color(.60f, .52f, .44f, o ? .40f : .22f)); if (on || o) Mx.CardRim(x, y, w, 42, Mx.Of(Mx.InkGold, on ? .9f : .5f)); Mx.Text(x + 14, y, w - 60, 41, s, 18, on ? Mx.Ink : Mx.InkSoft, TextAnchor.MiddleLeft, Mx.Bold); Mx.Text(x + w - 60, y, 46, 41, on ? "On" : "Off", 17, on ? Mx.InkGood : Mx.InkSoft, TextAnchor.MiddleRight, Mx.Bold); return Mx.Hit(x, y, w, 42);
        }
    }
}
