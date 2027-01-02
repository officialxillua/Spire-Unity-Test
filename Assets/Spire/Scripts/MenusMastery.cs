// The mastery of one ability on its page: its level, the twelve steps beside each other, and below them what the chosen step gives. Used by the big tree (DevTree.cs) and by the plain skill page (MenusHero.cs).
using UnityEngine;

namespace SpireTest
{
    public static partial class Menus
    {
        static string maOf = "", maSaid = ""; static int maStep = 10; static float maSaidT, maSureT; static char maSure;
        /// s: as the game has it. From Y down to low. mine: the hero has learned it
        static void MasteryPanel(SkillD s, float x, float Y, float w, float low, bool mine)
        {
            if (s == null || DoubleJump.Is(s)) return; if (Grades.On) { GradesPanel(s, x, Y, w, low); return; } /* GRADES */ var e = Mastery.Of(s); if (maOf != s.move) { maOf = s.move; maSure = '\0'; maSaid = ""; int wait = Mastery.Waiting(e); maStep = wait > 0 ? wait : System.Array.Find(MasteryRules.Steps, q => q > e.level); if (maStep == 0) maStep = 100; }
            bool top = e.level >= MasteryRules.Top; Mx.Section(x, Y, w, top ? "Mastered" : "Skill level " + e.level, true, 18); Y += 32; float a = MasteryRules.From(e.level), b = MasteryRules.From(e.level + 1); Mx.Bar(x, Y, w, 12, top ? 1 : Mathf.Clamp01((e.xp - a) / Mathf.Max(1, b - a)), Mx.InkGold); Y += 15;
            Mx.Text(x, Y, w, 20, top ? "There is nothing left to learn here" : e.can.help ? "Grows each time you use it in a fight" : "Grows each time you use it and it hits", 14, Mx.InkSoft, TextAnchor.MiddleLeft); if (!top) Mx.Text(x, Y, w, 20, Mathf.FloorToInt((e.xp - a) / Mathf.Max(1, b - a) * 100) + "%", 14, Mx.InkSoft, TextAnchor.MiddleRight, Mx.Bold); Y += 24;
            // the steps
            int n = MasteryRules.Steps.Length; float g = 4, bw = (w - g * (n - 1)) / n; for (int i = 0; i < n; i++)
            {
                int q = MasteryRules.Steps[i], fix = MasteryRules.Fixed(q); bool got = e.level >= q, open = got && fix < 0 && e.picks[MasteryRules.Choice(q)] == '\0', on = q == maStep; float X = x + i * (bw + g); bool o = Mx.Point(X, Y, bw, 30);
                Mx.Box(X, Y, bw, 30, open ? Mx.Of(Mx.InkGood, .55f + .35f * Mx.Pulse()) : got ? new Color(.90f, .68f, .30f, .95f) : new Color(.55f, .42f, .28f, o ? .34f : .18f), 8); if (on) Mx.CardRim(X - 2, Y - 2, bw + 4, 34, Mx.InkGold); Mx.Num(X, Y, bw, 29, q.ToString(), fix >= 0 ? 15 : 13, open ? Color.white : got ? Mx.Ink : Mx.InkSoft); if (fix >= 0) Mx.Box(X + 4, Y + 25, bw - 8, 2, got ? Mx.Ink : Mx.InkSoft, 1); if (Mx.Hit(X, Y, bw, 30)) { maStep = q; maSure = '\0'; maSaid = ""; }
            }
            Y += 38; int step = maStep, f = MasteryRules.Fixed(step); bool has = e.level >= step; string head = f == 3 ? "Level 100, the master's upgrade" : f >= 0 ? "Level " + step + ", an upgrade" : !has ? "Level " + step + ", one of these three" : e.picks[MasteryRules.Choice(step)] == '\0' ? "Level " + step + ": choose one" : "Level " + step + ": chosen";
            bool say = Time.unscaledTime < maSaidT && maSaid != ""; Mx.Text(x, Y, w, 24, say ? maSaid : head, 17, say ? Mx.InkBad : Mx.Ink, TextAnchor.MiddleLeft, Mx.Bold); Y += 28; float mh = Mathf.Clamp((low - Y) / 3 - 7, 46, 76);
            if (f >= 0) { string t, d; if (f == 3) { var c = MasteryRules.Crown(s.move, e.can); t = c.n; d = c.t; } else { t = f < s.mods.Length ? s.mods[f].n : ""; d = f < s.mods.Length ? s.mods[f].t : ""; } MasteryCard(x, Y, w, Mathf.Max(mh, 64), t, d, has, false, has ? "" : "Not yet"); return; }
            int at = MasteryRules.Choice(step); for (int i = 0; i < 3 && i < e.deck[at].Length; i++)
            {
                char k = e.deck[at][i]; var c = MasteryRules.Of(k, at, e.can); bool mineNow = e.picks[at] == k; bool sure = maSure == k && Time.unscaledTime < maSureT; string right = mineNow ? "" : !has ? "" : sure ? "Press again, " + MasteryRules.Price(step) + " marks" : "";
                if (MasteryCard(x, Y, w, mh, c.n, c.t, mineNow, has && !mineNow, right)) { if (e.picks[at] != '\0' && !sure) { maSure = k; maSureT = Time.unscaledTime + 4; } else { maSure = '\0'; string no = mine ? Mastery.Choose(e, step, k) : "Learn the ability first"; if (no != null) { maSaid = no; maSaidT = Time.unscaledTime + 4; } else Sfx.Play("level", .4f); } } Y += mh + 7;
            }
        }
        static bool MasteryCard(float x, float y, float w, float h, string n, string t, bool on, bool can, string right)
        {
            bool o = can && Mx.Point(x, y, w, h); Mx.Card(x, y, w, h, on ? new Color(.93f, .74f, .38f, .62f) : new Color(.78f, .66f, .46f, o ? .52f : .28f)); if (on || o) Mx.CardRim(x, y, w, h, Mx.Of(Mx.InkGold, on ? 1 : .6f)); if (on) Mx.Img("check", x + w - 34, y + 7, 22, 22, Mx.InkGood); Mx.Text(x + 14, y + 4, w - 50, 24, n, 17, Mx.Ink, TextAnchor.MiddleLeft, Mx.Bold); if (right != "") Mx.Text(x + 14, y + 4, w - 28, 24, right, 14, Mx.InkBad, TextAnchor.MiddleRight, Mx.Bold);
            Mx.Text(x + 14, y + 27, w - 28, h - 28, t, 14, Mx.InkSoft, TextAnchor.UpperLeft, null, true); return can && Mx.Hit(x, y, w, h);
        }
    }
}
