// The second and the third way to play every class (Resources/SpireData/otherways.json, pictures in SpireMenus/wayicons). They can be read in the tree, not learned yet: their movements and effects are still to be made.
// To open one later: give its ten moves to Skills.cs under the names in "move", then add "class + way" (blade1, blade2 ...) to Done.
using System;
using System.Collections.Generic;
using UnityEngine;

namespace SpireTest
{
    public static class Ways
    {
        [Serializable] public class ModW { public string n, t; } [Serializable] public class SkillW { public string name, move, desc; public float cost, cd; public int lv, pic; public ModW[] mods; } [Serializable] public class WayW { public string cls, n, r, d; public int i; public SkillW[] skills; } [Serializable] class FileW { public WayW[] ways; }
        static WayW[] all; static readonly HashSet<string> Done = new HashSet<string>();
        public static WayW Of(string cls, int i) { if (all == null) { var t = Resources.Load<TextAsset>("SpireData/otherways"); all = t ? JsonUtility.FromJson<FileW>(t.text).ways : new WayW[0]; } return Array.Find(all, w => w.cls == cls && w.i == i); }
        public static bool Ready(string cls, int i) { return i == 0 || Done.Contains(cls + i); }
    }
    public static partial class Menus
    {
        static int wayTab, waySel; static string wayOf = "";
        // the heads of the three ways, side by side
        static void WayTabs(float X, float y, float ww)
        {
            var c = P.c; if (wayOf != c.id) { wayOf = c.id; wayTab = 0; } float w = (ww - 24) / 3; for (int i = 0; i < 3; i++)
            {
                var q = Ways.Of(c.id, i); if (i > 0 && q == null) continue; string n = i == 0 ? c.way : q.n, r = i == 0 ? c.role : q.r; float x = X + i * (w + 12); bool on = wayTab == i, o = Mx.Point(x, y, w, 58); Mx.Box(x, y, w, 58, on ? new Color(.16f, .33f, .42f, .95f) : o ? new Color(.12f, .25f, .35f, .95f) : new Color(.075f, .16f, .245f, .92f), 14); if (on) Mx.CardRim(x, y, w, 58, Mx.Gold);
                Mx.Text(x + 16, y + 5, w - 32, 28, n, 20, on ? Mx.Gold : Mx.Cream, TextAnchor.MiddleLeft, Mx.Bold); Mx.Text(x + 16, y + 30, w - 32, 22, r, 15, Mx.Soft, TextAnchor.MiddleLeft); if (!Ways.Ready(c.id, i)) { Mx.Img("lock", x + w - 34, y + 17, 22, 22, Mx.Faint); } if (Mx.Hit(x, y, w, 58)) { wayTab = i; waySel = 0; }
            }
        }
        // a way that cannot be walked yet: the same chain and the same page, to be read
        static void OtherWay()
        {
            var W = Ways.Of(P.c.id, wayTab); if (W == null) { wayTab = 0; return; } float pw = 560, w = R - L - pw - 28, X = L + 40, ww = w - 80; Mx.Plate(L, T, w, B - T); var S = W.skills; int n = S.Length; if (waySel < 0 || waySel >= n) waySel = 0; Mx.Head(X, T + 22, ww - 260, W.n, 30, Mx.Cream); Mx.Text(X, T + 64, ww, 28, W.d, 18, Mx.Soft); Mx.Img("lock", X + ww - 34, T + 28, 28, 28, Mx.Gold); Mx.Text(X + ww - 260, T + 24, 218, 34, "Still being made", 19, Mx.Gold, TextAnchor.MiddleRight, Mx.Bold); WayTabs(X, T + 100, ww);
            var ord = new int[n]; for (int i = 0; i < n; i++) ord[i] = i; Array.Sort(ord, (p, q) => S[p].lv != S[q].lv ? S[p].lv - S[q].lv : p - q); int cols = (n + 1) / 2; float step = ww / cols, d = Mathf.Min(160, step * .74f), y1 = T + 262, y2 = y1 + Mathf.Clamp(B - T - 640, 196, 262); Func<int, Vector2> at = i => new Vector2(X + step * (i / 2 + (i % 2 == 0 ? .30f : .70f)), i % 2 == 0 ? y1 : y2);
            for (int i = 1; i < n; i++) { var a = at(i - 1); var b = at(i); float len = (b - a).magnitude, deg = Mathf.Atan2(b.y - a.y, b.x - a.x) * Mathf.Rad2Deg; Mx.Spin(a.x, a.y, deg); Mx.Box(a.x, a.y - 3, len, 6, new Color(1, 1, 1, .05f), 3); Mx.Box(a.x, a.y - 1, len, 2, new Color(1, 1, 1, .18f)); Mx.Even(); }
            for (int i = 0; i < n; i++) { int k = ord[i]; var s = S[k]; bool on = waySel == k; var c = at(i); float q = d * .5f; bool o = Mx.Point(c.x - q * .8f, c.y - q * .8f, q * 1.6f, q * 1.6f + 48); q *= 1 + .06f * Mx.Ease(c.x, c.y, o || on); if (on) Mx.Img("nodeglow", c.x - q * 1.28f, c.y - q * 1.28f, q * 2.56f, q * 2.56f, Mx.Gold); Mx.Img("node", c.x - q, c.y - q, q * 2, q * 2, on ? Color.white : new Color(.80f, .85f, .92f, 1)); float z = q * .86f; var own_ = WarlockWays.PetPic(s.move); if (own_) Mx.Pic(own_, c.x - z / 2, c.y - z / 2, z, z, new Color(1, 1, 1, on ? 1 : .86f)); else Mx.Cell("wayicons", s.pic, 16, 96, c.x - z / 2, c.y - z / 2, z, z, new Color(1, 1, 1, on ? 1 : .86f)); Mx.Box(c.x - 66, c.y + q + 4, 132, 44, new Color(.075f, .16f, .245f, .92f), 14); Mx.Text(c.x - step * .62f, c.y + q + 2, step * 1.24f, 26, s.name, s.name.Length > 17 ? 15 : 19, on ? Mx.Gold : Mx.Cream, TextAnchor.MiddleCenter, Mx.Bold); Mx.Text(c.x - step * .6f, c.y + q + 26, step * 1.2f, 22, "Level " + s.lv, 16, Mx.Faint, TextAnchor.MiddleCenter); Grab(c.x - q * .8f, c.y - q * .8f, q * 1.6f, q * 1.6f, s.move); if (Mx.Hit(c.x - q * .8f, c.y - q * .8f, q * 1.6f, q * 1.6f + 48)) waySel = k; }
            Mx.Text(X, B - 84, ww, 54, "You can read this way already. Its movements and effects are still to come, so it cannot be chosen yet.", 18, Mx.Soft, TextAnchor.MiddleCenter, null, true);
            var D = S[waySel]; float px = R - pw, x = px + 36, m = pw - 72, Y = T + 30; Mx.Page(px, T, pw, B - T); var pet_ = WarlockWays.PetPic(D.move); if (pet_) Mx.Pic(pet_, x, Y, 112, 112, Color.white); else Mx.Cell("wayicons", D.pic, 16, 96, x, Y, 112, 112, Color.white); Mx.CardRim(x - 2, Y - 2, 116, 116, Mx.InkGold); Mx.Head(x + 132, Y - 4, m - 132, D.name, 32, Mx.Ink); string res = P.c.res == "mana" ? "mana" : P.c.res == "drunk" ? "drink" : "energy"; Mx.Sign("bolt", x + 132, Y + 48, 24, Mx.InkGold); Mx.Text(x + 162, Y + 46, 200, 28, D.cost + " " + res, 18, Mx.Ink, TextAnchor.MiddleLeft, Mx.Bold); Mx.Sign("clock", x + 132, Y + 80, 24, Mx.InkGold); Mx.Text(x + 162, Y + 78, 260, 28, "Ready again after " + D.cd.ToString("0.#") + " s", 18, Mx.Ink, TextAnchor.MiddleLeft, Mx.Bold); Y += 128; float th = Mx.Tall(D.desc, 20, m); Mx.Text(x, Y, m, th, D.desc, 20, Mx.Ink, TextAnchor.UpperLeft, null, true); Y += th + 16;
            Mx.Btn(x, Y, m, 56, "Still being made", false, false, 22); Y += 70; Mx.Section(x, Y, m, "Three ways to change it", true, 19); Y += 40; float mh = Mathf.Min(124, (B - 40 - Y) / 3 - 10); foreach (var q in D.mods) { Mx.Card(x, Y, m, mh, new Color(.78f, .66f, .46f, .30f)); Mx.Img("pip", x + 16, Y + 18, 20, 20, new Color(.55f, .42f, .28f, .5f)); Mx.Text(x + 48, Y + 10, m - 70, 34, q.n, 21, Mx.Ink, TextAnchor.MiddleLeft, Mx.Bold); Mx.Text(x + 48, Y + 44, m - 70, mh - 48, q.t, 17, Mx.InkSoft, TextAnchor.UpperLeft, null, true); Y += mh + 10; } Foot("Click", "choose", "L", "close", "Q E", "next page", "Esc", "back");
        }
    }
}
