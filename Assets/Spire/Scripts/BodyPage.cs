// The page of all skills (Owen, 1 January: "a stats button that shows all your skills like strength"): left the skills of the body, right the weapons and the life skills. A page of the book, beside Skills. By Jerry Jr.
using System.Collections.Generic;
using UnityEngine;

namespace SpireTest
{
    public static partial class Menus
    {
        static string Gives(int i, int l) { float p = Body.PartAt(i, l) * 100; return "+" + p.ToString(p < .995f ? "0.00" : p < 9.95f ? "0.0" : "0") + "% " + Body.All[i].gives; }
        static void StatsPage()
        {
            float pw = Mathf.Min(560, (R - L) * .36f), g = 14, w = (R - L - pw - 28 - g) / 2, rows = (Body.All.Length + 1) / 2, h = (B - T - (rows - 1) * g) / rows;
            for (int i = 0; i < Body.All.Length; i++)
            {
                var s = Body.All[i]; float x = L + i % 2 * (w + g), y = T + i / 2 * (h + g); int l = Body.Level(i); bool on = Body.Has(i), o = Mx.Point(x, y, w, h), top = l >= Body.Top; float e = Mx.Ease(x, y, o), p = Body.Points(i), a = Body.From(l), b = Body.From(l + 1);
                Mx.Plate(x, y, w, h, .93f, false); Mx.CardRim(x + 2, y + 2, w - 4, h - 4, on ? Mx.Gold : Mx.Of(Mx.Gold, .18f + .4f * e)); float d = Mathf.Min(84, h - 96); Mx.Img("disc", x + 20, y + 20, d, d); Mx.Sign(s.sign, x + 20 + d * .25f, y + 20 + d * .25f, d * .5f, on ? Mx.Gold : Mx.Faint);
                float X = x + 34 + d; Mx.Text(X, y + 16, w - d - 130, 34, s.n, 25, on ? Mx.Cream : Mx.Soft, TextAnchor.MiddleLeft, Mx.Bold); Mx.Num(x + w - 104, y + 14, 84, 40, on ? l.ToString() : "", 32, on ? Mx.Gold : Mx.Faint, TextAnchor.MiddleRight); Mx.Text(X, y + 48, w - d - 54, 26, l == 1 ? "up to " + Gives(i, Body.Top) : Gives(i, l), 18, on ? Mx.Mint : Mx.Faint, TextAnchor.MiddleLeft, Mx.Bold); Mx.Text(X, y + 74, w - d - 54, 48, s.how, 16, Mx.Soft, TextAnchor.UpperLeft, null, true);
                Mx.Bar(x + 22, y + h - 30, w - 44, 11, top ? 1 : (p - a) / (b - a), on ? Mx.Gold : Mx.Faint); Mx.Text(x + 22, y + h - 56, w - 44, 24, !on ? "Not learned yet" : top ? "As good as it gets" : Mathf.CeilToInt(b - p) + " points to level " + (l + 1), 15, Mx.Soft, TextAnchor.MiddleLeft);
            }
            float px = R - pw, q = T + 28, Q = px + 36, ww = pw - 72; Mx.Page(px, T, pw, B - T); Mx.Head(Q, q, ww, Name, 32, Mx.Ink); q += 46; Mx.Text(Q, q, ww, 28, Wield.On ? "Best weapon: level " + Wield.Level : P.c.name + ", level " + P.level, 19, Mx.InkGold, TextAnchor.MiddleLeft, Mx.Bold); q += 40;
            if (Wield.On) { Mx.Section(Q, q, ww, "Weapons", true); q += 38; foreach (var c in WieldCore.Ids) if (Wield.Knows(c)) Line_(Q, ref q, ww, Wield.Title(c), "level " + Wield.LevelOf(c), c == Id); q += 10; }
            Mx.Section(Q, q, ww, "Life skills", true); q += 38; foreach (var s in MD.F.skills) { if (s.k == "ride") continue; /* stands on the left */ if (q > B - 44) break; Line_(Q, ref q, ww, s.n, "level " + Bag.LifeLevel(Bag.Life(s.k)), false); } Foot("P", "close", "Q E", "next page", "Esc", "back");
        }
        static void Line_(float x, ref float y, float w, string a, string b, bool now) { if (y > B - 34) return; Mx.Text(x, y, w * .65f, 27, a, 18, now ? Mx.Ink : Mx.InkSoft, TextAnchor.MiddleLeft, now ? Mx.Bold : null); Mx.Text(x + w * .5f, y, w * .5f, 27, b, 18, Mx.Ink, TextAnchor.MiddleRight, Mx.Bold); y += 28; }
    }
}
