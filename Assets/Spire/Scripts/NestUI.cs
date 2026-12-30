// The page beside the room while one decorates: things to put up, walls and floors, plans to keep, and the shop in one's own house.
using System;
using System.Collections.Generic;
using UnityEngine;

namespace SpireTest
{
    public static partial class Nest
    {
        static int tab, cat, top, ware = -1; static bool owned; static int price;
        static readonly string[] Areas = { "Living room", "Hall", "Gallery" };
        public static void Gui()
        {
            Home.Load(); float W = Mx.W, Hh = Mx.H, w = 440, x = W - w - 22, y = 22, h = Hh - 44; var b = Bag.Me; Mx.Plate(x, y, w, h, .95f);
            Mx.Head(x + 28, y + 18, w - 200, "Decorate", 30, Mx.Gold); Mx.Coin(x + w - 30, y + 24, 30, b.m.ToString("N0", System.Globalization.CultureInfo.InvariantCulture), 21, Mx.Gold, TextAnchor.MiddleRight); int t = Mx.Chips(x + 22, y + 66, w - 44, new[] { "Things", "Walls", "Plans", "Shop" }, tab, 40, false, 18); if (t >= 0) { tab = t; top = 0; ware = -1; }
            float X = x + 24, ww = w - 48, Y = y + 122, B = y + h - 24; if (tab == 0) Things(X, Y, ww, B); else if (tab == 1) Papers(X, Y, ww, B); else if (tab == 2) Plans(X, Y, ww, B); else Trade(X, Y, ww, B);
            // which part of the house
            float aw = Count > 3 ? 620 : 480, ax = (W - w) / 2 - aw / 2; Mx.Plate(ax - 16, 16, aw + 32, 64, .85f); int a = Mx.Chips(ax, 27, aw, Parts, area, 42, false, 19); if (a >= 0 && a != area) { if (held != null) Away(); area = a; var r = Rect(a); mid = new Vector3((r.x + r.y) / 2, 0, (r.z + r.w) / 2); dist = Mathf.Clamp(Mathf.Max(r.y - r.x, r.w - r.z) * 1.05f + 1, 6, 13); }
            float cx = (W - w) / 2; if (held != null) { var o = Home.P[held.k]; string s = why != "" ? why : o.n + (o.tint > 0 ? ", " + Colour(o, held.v) : ""); float sw = Mx.Wide(s, 22, Mx.Bold) + 60; Mx.Plate(cx - sw / 2, Hh - 172, sw, 46, .9f); Mx.Text(cx - sw / 2, Hh - 172, sw, 46, s, 22, why != "" ? Mx.Rose : Mx.Cream, TextAnchor.MiddleCenter, Mx.Bold); }
            else { var p = Mx.Mouse.x < x - 10 && Mx.Mouse.y < Hh - 120 && Mx.Mouse.y > 90 ? Pick() : null; if (p != null) { string s = Home.P[p.k].n; float sw = Mx.Wide(s, 20) + 40; Mx.Plate(Mx.Mouse.x + 18, Mx.Mouse.y + 14, sw, 36, .9f); Mx.Text(Mx.Mouse.x + 18, Mx.Mouse.y + 14, sw, 36, s, 20, Mx.Cream, TextAnchor.MiddleCenter); } }
            Mx.Hints(cx, Hh - 106, held != null ? new[] { "Click", "put down", "Shift", "and one more", "R", fine ? "turn a little" : "turn", "C", "colour", "X", "into the store" } : new[] { "Click", "pick up", "C", "colour", "X", "into the store", "Z", "take back", "Q E", "look round" });
            Mx.Hints(cx, Hh - 66, "F", fine ? "fine steps: on" : "fine steps: off", "G", loose ? "anywhere: on" : "anywhere: off", "Right mouse", "turn the room", "Wheel", held != null && (Home.P[held.k].k == "w" || Home.P[held.k].k == "c") ? "higher, lower" : "closer", "Esc", "done");
        }
        static readonly string[] Cn = { "red", "teal", "green", "violet", "gold", "rose", "blue", "cream" }, Wn = { "oak", "walnut", "pine", "dark oak", "cherry", "grey wash", "white paint", "green paint" }; static string Colour(PieceD o, int v) { return o.n.Contains("chair") && o.n != "Armchair" || o.n.Contains("table") && !o.n.Contains("Round") || o.n.Contains("shel") || o.n.Contains("case") || o.n.Contains("cup") || o.n.Contains("Ward") ? Wn[v % 8] : Cn[v % 8]; }
        static void Things(float x, float y, float w, float B)
        {
            if (Mx.Mini(x, y, 42, "left")) { cat = (cat + Home.Cats.Length - 1) % Home.Cats.Length; top = 0; } if (Mx.Mini(x + w - 42, y, 42, "right")) { cat = (cat + 1) % Home.Cats.Length; top = 0; } Mx.Text(x + 46, y, w - 92, 42, owned ? "In your store" : Home.Cats[cat], 24, Mx.Cream, TextAnchor.MiddleCenter, Mx.Bold); y += 52; if (Mx.Switch(x, y, owned)) { owned = !owned; top = 0; } Mx.Text(x + 92, y, w - 92, 38, "Only what I own already", 18, Mx.Soft, TextAnchor.MiddleLeft); y += 52;
            var A = new List<int>(); for (int i = 0; i < Home.P.Length; i++) { var o = Home.P[i]; if (o.cat < 0 || (owned ? Home.Have(i) < 1 : o.cat != cat)) continue; if (area == 2 && o.k == "h" && !D.High) continue; A.Add(i); } int cols = 3; float g = 10, cw = (w - 14 - g * (cols - 1)) / cols, ch = cw + 46; int rows = Mathf.Max(1, (int)((B - y + g) / (ch + g))), all = (A.Count + cols - 1) / cols; float q = Mx.Wheel(x - 20, y, w + 40, B - y); if (q != 0) top -= (int)Mathf.Sign(q); top = Mathf.Clamp(top, 0, Mathf.Max(0, all - rows)); Mx.Bar_(x + w - 4, y, B - y, top, rows, all);
            if (A.Count == 0) Mx.Empty(x, y, w, B - y, "Nothing here", owned ? "What you take down comes here." : "Try the next shelf."); for (int j = 0; j < rows * cols && top * cols + j < A.Count; j++)
            {
                int i = A[top * cols + j]; var o = Home.P[i]; float cx = x + j % cols * (cw + g), cy = y + j / cols * (ch + g); bool on = Mx.Point(cx, cy, cw, ch); float e = Mx.Ease(cx, cy, on); int have = Home.Have(i); bool can = have > 0 || Bag.Me.m >= o.p; Mx.Card(cx, cy, cw, ch, new Color(.13f + .08f * e, .26f + .12f * e, .37f + .12f * e, .85f)); var pic = Pic(i); if (pic) Mx.Pic(pic, cx + 6, cy + 2, cw - 12, cw - 12, can ? Color.white : new Color(.6f, .6f, .65f, .8f)); Mx.CardRim(cx, cy, cw, ch, Mx.Of(have > 0 ? Mx.Mint : Mx.Gold, .2f + .6f * e));
                Mx.Text(cx + 4, cy + cw - 14, cw - 8, 26, o.n, 15, Mx.Cream, TextAnchor.MiddleCenter, Mx.Bold); if (have > 0) Mx.Text(cx, cy + ch - 32, cw, 26, "yours x" + have, 16, Mx.Mint, TextAnchor.MiddleCenter, Mx.Bold); else Mx.Coin(cx + cw / 2, cy + ch - 32, 24, o.p.ToString(), 17, can ? Mx.Gold : Mx.Rose, TextAnchor.MiddleCenter); if (Mx.Hit(cx, cy, cw, ch)) Take(i);
            }
        }
        static void Papers(float x, float y, float w, float B)
        {
            Mx.Section(x, y, w, "Walls"); y += 40; for (int s = 0; s < 2; s++)
            {
                var A = s == 0 ? Home.Walls : Home.Floors; int now = s == 0 ? H.w : H.f; float cw = (w - 12) / 2, ch = 46; for (int i = 0; i < A.Length; i++) { float cx = x + i % 2 * (cw + 12), cy = y + i / 2 * (ch + 7); bool on = Mx.Point(cx, cy, cw, ch), mine = now == i, can = Bag.Me.m >= A[i].p; float e = Mx.Ease(cx, cy, on || mine); Color c, d; ColorUtility.TryParseHtmlString(A[i].c, out c); ColorUtility.TryParseHtmlString(A[i].b, out d); Mx.Card(cx, cy, cw, ch, new Color(.13f, .26f, .37f, .7f + .25f * e)); Mx.Box(cx + 7, cy + 7, 32, ch - 14, c); Mx.Box(cx + 23, cy + 7, 16, ch - 14, d); Mx.CardRim(cx, cy, cw, ch, mine ? Mx.Gold : Mx.Of(Mx.Gold, .15f + .4f * e)); Mx.Text(cx + 48, cy + 3, cw - 54, 24, A[i].n, 16, Mx.Cream, TextAnchor.MiddleLeft, Mx.Bold); if (mine) Mx.Text(cx + 48, cy + 23, cw - 54, 20, "on now", 14, Mx.Mint, TextAnchor.MiddleLeft); else if (A[i].p == 0) Mx.Text(cx + 48, cy + 23, cw - 54, 20, "free", 14, Mx.Soft, TextAnchor.MiddleLeft); else Mx.Coin(cx + 48, cy + 23, 18, A[i].p.ToString(), 14, can ? Mx.Gold : Mx.Rose); if (Mx.Hit(cx, cy, cw, ch) && !mine && (A[i].p == 0 || Bag.Pay(A[i].p))) { if (s == 0) H.w = i; else H.f = i; Home.Paint(H.w, H.f); Sfx.Play("step", .7f); Bag.Save(); } }
                y += (A.Length + 1) / 2 * (ch + 7) + 14; if (s == 0) { Mx.Section(x, y, w, "Floor"); y += 40; }
            }
            Mx.Text(x, y, w, 60, D.High ? "Walls and floors of the whole house, from the door to the roof." : "Walls and floor of the living room. The hall belongs to the house and stays as it is.", 16, Mx.Soft, TextAnchor.UpperLeft, null, true);
        }
        static void Plans(float x, float y, float w, float B)
        {
            Mx.Text(x, y, w, 66, "Keep up to three ways to furnish this house and change between them. Everything goes through your store, nothing is lost.", 17, Mx.Soft, TextAnchor.UpperLeft, null, true); y += 80; for (int i = 0; i < 3; i++)
            {
                if (H.plans == null || H.plans.Length != 3) H.plans = new string[3]; bool full = !string.IsNullOrEmpty(H.plans[i]); int n = full ? H.plans[i].Split('|').Length : 0; Mx.Card(x, y, w, 116, new Color(.13f, .26f, .37f, .85f)); Mx.CardRim(x, y, w, 116, Mx.Of(Mx.Gold, .3f)); Mx.Text(x + 18, y + 10, w - 36, 32, "Plan " + (i + 1), 22, Mx.Cream, TextAnchor.MiddleLeft, Mx.Bold); Mx.Text(x + 18, y + 10, w - 36, 32, full ? n + " things" : "empty", 17, Mx.Soft, TextAnchor.MiddleRight); float bw = (w - 48) / 2;
                if (Mx.Btn(x + 16, y + 56, bw, 46, "Keep this", false, true, 18)) { if (held != null) Away(); Keep(); H.plans[i] = string.Join("|", H.L); Bag.Save(); Menus.Say("Plan " + (i + 1) + " is kept"); } if (Mx.Btn(x + 32 + bw, y + 56, bw, 46, "Put up", full, full, 18)) { if (held != null) Away(); Mark(); int miss = Lay(H.plans[i].Split('|')); Bag.Save(); if (miss > 0) Menus.Say(miss + " things of this plan are not yours any more"); } y += 130;
            }
            if (Mx.Btn(x, y + 6, w, 48, "Take everything down", false, All.Count > 0, 18)) { if (held != null) Away(); Mark(); Lay(new string[0]); Bag.Save(); } y += 70; Mx.Text(x, y, w, 30, All.Count + " of " + Home.Places + " things in the house", 17, Mx.Soft, TextAnchor.MiddleCenter);
        }
        static void Trade(float x, float y, float w, float B)
        {
            Keep(); int slots = Home.Slots(H); if (Mx.Switch(x, y, H.shop)) { H.shop = !H.shop; H.t = Home.Now; Bag.Save(); } Mx.Text(x + 92, y, w - 92, 38, H.shop ? "The shop is open" : "Open a shop here", 21, H.shop ? Mx.Gold : Mx.Cream, TextAnchor.MiddleLeft, Mx.Bold); y += 48; Mx.Text(x, y, w, 64, slots == 0 ? "A counter, a display table or shelves give room for goods. You find them under Shop." : "Customers come while you are away, too. They buy what has a fair price.", 16, Mx.Soft, TextAnchor.UpperLeft, null, true); y += 66;
            Mx.Card(x, y, w, 52, new Color(.13f, .26f, .37f, .85f)); Mx.Text(x + 16, y, 200, 52, "In the till", 19, Mx.Cream, TextAnchor.MiddleLeft); Mx.Coin(x + 130, y + 12, 28, H.till.ToString(), 20, Mx.Gold); if (Mx.Btn(x + w - 134, y + 5, 126, 42, "Take it", H.till > 0, H.till > 0, 18)) { Bag.Marks(H.till); H.till = 0; Bag.Save(); } y += 64;
            Mx.Section(x, y, w, "For sale, " + H.goods.Length + " of " + slots); y += 38; for (int i = 0; i < Mathf.Min(6, H.goods.Length); i++) { string k; int n, m; Home.Good(H.goods[i], out k, out n, out m); var it = MD.Item(k); Mx.Card(x, y, w, 42, new Color(.10f, .21f, .31f, .8f)); Mx.Item(k, x + 6, y + 3, 36); Mx.Text(x + 50, y, w - 220, 42, (it != null ? it.n : k) + " x" + n, 17, Mx.Cream, TextAnchor.MiddleLeft); if (Mx.Mini(x + w - 172, y + 5, 32, "minus")) { m = Mathf.Max(1, m - Mathf.Max(1, m / 10)); H.goods[i] = k + "*" + n + "*" + m; } Mx.Coin(x + w - 98, y + 10, 22, m.ToString(), 17, Mx.Gold, TextAnchor.MiddleCenter); if (Mx.Mini(x + w - 68, y + 5, 32, "plus")) { m += Mathf.Max(1, m / 10); H.goods[i] = k + "*" + n + "*" + m; } if (Mx.Mini(x + w - 34, y + 5, 32, "cross")) { int got = Bag.Put(k, n); if (got == n) H.goods = Bag.Cut(H.goods, i); else if (got > 0) H.goods[i] = k + "*" + (n - got) + "*" + m; else Menus.Say("Your bag is full"); Bag.Save(); break; } y += 47; }
            y += 6; Mx.Section(x, y, w, "From your bag"); y += 38; var b = Bag.Me; float s = 58; int cols = (int)(w / (s + 8)); for (int i = 0; i < Mathf.Min(b.k.Length, cols * 3); i++) { float cx = x + i % cols * (s + 8), cy = y + i / cols * (s + 8); if (cy + s > B - 120) break; Mx.Slot(cx, cy, s, -1, false); Mx.Item(b.k[i], cx + 4, cy + 4, s - 8); Mx.Text(cx, cy + s - 24, s - 5, 22, b.n[i].ToString(), 15, Mx.Cream, TextAnchor.MiddleRight, Mx.Bold); if (Mx.Hit(cx, cy, s, s)) { if (H.goods.Length >= slots) Menus.Say(slots == 0 ? "Put up a counter or shelves first" : "All places are taken"); else { string k = b.k[i]; int n = Mathf.Min(b.n[i], 5); var it = MD.Item(k); if (Bag.Take(k, n)) { H.goods = Bag.Add(H.goods, k + "*" + n + "*" + Mathf.Max(1, Mathf.RoundToInt(it.v * 1.6f))); Bag.Save(); } } break; } }
            if (H.log.Length > 0) { float ly = B - 24 * Mathf.Min(4, H.log.Length); for (int i = Mathf.Max(0, H.log.Length - 4); i < H.log.Length; i++) { Mx.Text(x, ly, w, 24, H.log[i], 15, Mx.Soft, TextAnchor.MiddleLeft); ly += 24; } }
        }
    }
}
