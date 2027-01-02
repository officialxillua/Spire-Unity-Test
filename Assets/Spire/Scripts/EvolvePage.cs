// What one sees of evolving an ability (Evolved.cs) on the skill page: a quiet glow on the mark of an ability that can evolve, a line beside the tree, and the window in which one chooses. And the row in the developer menu. By Abel.
// The window lies over the page inside the same frame. EvolveUnder before the page makes the page deaf (Mx.Dim), EvolveOver after it draws the window. Nothing is drawn and nothing is asked while no window is open.
using System;
using UnityEngine;

namespace SpireTest
{
    public static partial class Menus
    {
        static string evolveOn, evolveSaid = ""; static float evolveSaidT, evolveAge; static int evolveSeen; static readonly Color EvolveLight = new Color(.76f, .42f, 1), EvolveInk_ = new Color(.42f, .18f, .58f);
        /// opens the window for this ability
        public static void EvolveOpen(string move) { if (!Grades.Shown || !Evolved.Has(move)) return; evolveOn = move; evolveSaid = ""; evolveAge = 0; evolveSeen = Time.frameCount; }
        static SkillD EvolveSkill(string m)
        {
            if (P.Treed) return DevTree.Skill(m); // TREE
            return Array.Find(P.c.skills, s => s.move == m);
        }
        static void EvolvePicture(string m, float x, float y, float s)
        {
            if (P.Treed) { Mx.Pic(DevTree.Pic(m), x, y, s, s, Color.white, 10); return; } // TREE
            SkillPic(P, Game.I.classI, Array.FindIndex(P.c.skills, q => q.move == m), x, y, s, s, Color.white, 10);
        }

        // ---- on the page ----
        // behind the five short lines of mastery (MasteryMark): x is their middle, y their upper edge
        static void EvolveMark(string move, float x, float y, float w)
        {
            if (Grades.Evolve == null) Grades.Evolve = EvolveOpen; if (!Evolved.Has(move) || !Evolved.Open(P, move) || !Evolved.AnyMade(move) && !Evolved.Unmade) return; int n = Grades.Form(P, move); Mx.Img("glow", x - w * .7f, y - 13, w * 1.4f, 29, Mx.Of(EvolveLight, n > 0 ? .55f : .30f + .30f * Mx.Pulse(1.3f))); if (n > 0) for (int i = 0; i < n; i++) Mx.Img("pip", x + w / 2 + 3 + i * 9, y - 3, 9, 9, EvolveLight);
            if (Mx.Hit(x - w / 2 - 4, y - 5, w + 8, 14)) EvolveOpen(move);
        }
        // on the paper beside the tree, under the bar of mastery. Gives back where the next thing goes
        static float EvolveLine(string move, float x, float y, float w)
        {
            if (!Evolved.Has(move)) return y; bool any = Evolved.AnyMade(move) || Evolved.Unmade, open = any && Evolved.Open(P, move); int n = Grades.Form(P, move); var f = Evolved.Of(move, n); bool o = Mx.Point(x, y, w, 32); Mx.Card(x, y, w, 32, open ? new Color(.62f, .42f, .78f, o ? .55f : f != null ? .42f : .26f + .10f * Mx.Pulse(1.3f)) : new Color(.78f, .66f, .46f, o ? .45f : .26f)); if (f != null) Mx.CardRim(x, y, w, 32, EvolveInk_);
            Mx.Text(x + 12, y + 1, w * .66f, 29, f != null ? "Evolved: " + f.name : open ? "Ready to evolve" : !any ? "New ways: being made" : "Evolves at " + Grades.Name(Evolved.From), 16, open ? EvolveInk_ : Mx.InkSoft, TextAnchor.MiddleLeft, Mx.Bold); Mx.Text(x + w * .66f, y + 1, w * .34f - 12, 29, f != null ? "Change" : open ? "Choose" : "What comes?", 15, Mx.InkSoft, TextAnchor.MiddleRight); if (Mx.Hit(x, y, w, 32)) EvolveOpen(move); return y + 40;
        }

        // ---- the window ----
        static bool evolveDim;
        static void EvolveUnder(bool dev) { if (evolveOn == null) return; if (Time.frameCount - evolveSeen > 8 || !Grades.Shown || EvolveSkill(evolveOn) == null) { evolveOn = null; return; } evolveDim = Mx.Dim; Mx.Dim = true; }
        static void EvolveOver(bool dev)
        {
            if (evolveOn == null) return; if (evolveSeen == 0 || !Mx.Dim) { evolveSeen = Time.frameCount; return; /* it was opened by a click just now: from the next picture on */ } Mx.Dim = evolveDim; evolveSeen = Time.frameCount; evolveAge += Time.unscaledDeltaTime; float a0 = Mx.A; Mx.A *= Mathf.Clamp01(evolveAge * 7); try { EvolveWindow(evolveOn); } finally { Mx.A = a0; } if (evolveOn != null && Mx.Click) Mx.TakeClick();
        }
        static void EvolveWindow(string m)
        {
            var S = EvolveSkill(m); float w = Mathf.Min(R - L - 40, 1240), h = Mathf.Min(B - T - 24, 590), x = (L + R - w) / 2, y = (T + B - h) / 2; bool any = Evolved.AnyMade(m) || Evolved.Unmade, open = Evolved.Open(P, m); int now = Grades.Form(P, m), step = Grades.Step(P, m);
            Mx.Box(L - 2, T - 2, R - L + 4, B - T + 4, new Color(.03f, .05f, .10f, .62f), 26); bool away = !Mx.Over(x, y, w, h); Mx.Page(x, y, w, h); float X = x + 34, ww = w - 68, Y = y + 26; EvolvePicture(m, X, Y, 72); Mx.CardRim(X - 2, Y - 2, 76, 76, Mx.InkGold); Mx.Head(X + 92, Y - 2, ww - 160, S.name, 30, Mx.Ink);
            string say = Time.unscaledTime < evolveSaidT ? evolveSaid : ""; Mx.Text(X + 92, Y + 42, ww - 160, 26, say != "" ? say : !any ? "These two are still being made. Here you can read what will come." : open ? "Choose how it works. Key, price and mastery stay the same, and you can change your mind outside a fight." : "You are " + Grades.Name(step) + ". At " + Grades.Name(Evolved.From) + " you can choose one of these. What you see is what comes.", 17, say != "" ? Mx.InkBad : Mx.InkSoft, TextAnchor.MiddleLeft); if (Mx.Mini(x + w - 66, Y - 2, 40, "cross", true, true)) { evolveOn = null; return; } Y += 88;
            if (!open) { float q = Grades.Far(P, m, Evolved.From); Mx.Box(X, Y, ww, 8, new Color(.55f, .42f, .28f, .30f), 4); if (q > .003f) Mx.Box(X, Y, Mathf.Max(8, ww * q), 8, Mx.InkGold, 4); Mx.Text(X, Y + 9, ww, 22, Mathf.FloorToInt(q * 100) + "% of the way", 15, Mx.InkSoft, TextAnchor.MiddleRight); Y += 32; }
            float g = 16, cw = (ww - 2 * g) / 3, ch = y + h - 28 - Y; for (int i = 0; i < 3; i++)
            {
                var f = Evolved.Of(m, i); float cx = X + i * (cw + g), c = Y + 14, tw = cw - 32; bool made = i == 0 || f != null && f.Made, can = open && Evolved.Ready(m, i), on = open && now == i, o = can && !on && Mx.Point(cx, Y, cw, ch); Mx.Card(cx, Y, cw, ch, on ? new Color(.66f, .48f, .80f, .42f) : new Color(.78f, .66f, .46f, o ? .48f : .28f)); if (on) Mx.CardRim(cx, Y, cw, ch, EvolveInk_);
                Mx.Text(cx + 16, c, tw, 28, f != null ? f.name : S.name, 21, Mx.Ink, TextAnchor.MiddleLeft, Mx.Bold); c += 29; Mx.Text(cx + 16, c, tw, 22, !made ? "Being made" : f != null ? f.sort : "As it was made", 15, !made ? Mx.InkSoft : f != null ? EvolveInk_ : Mx.InkGold, TextAnchor.MiddleLeft, Mx.Bold); c += 32; float low = Y + ch - 62; string t = f != null ? f.text : S.desc; float th = Mathf.Min(low - c, Mx.Tall(t, 17, tw)); Mx.Text(cx + 16, c, tw, th, t, 17, Mx.Ink, TextAnchor.UpperLeft, null, true); c += th + 10;
                if (f != null && f.nums != "" && low - c > 20) Mx.Text(cx + 16, c, tw, low - c, f.nums, 15, Mx.InkSoft, TextAnchor.UpperLeft, null, true); bool hit = Mx.Btn(cx + 16, Y + ch - 56, tw, 42, on ? "This is how you play it" : !made && !can ? "Being made" : !open ? "Opens at " + Grades.Name(Evolved.From) : i == 0 ? "As it was made" : "Evolve", !on && can && i > 0, can && !on, 17, null, true);
                if (hit || o && Mx.Hit(cx, Y, cw, ch)) { string no = Evolved.Choose(P, m, i); evolveSaid = no ?? ""; evolveSaidT = Time.unscaledTime + 3; if (no == null) Sfx.Play("level", .3f); }
            }
            if (away && Mx.Click && evolveAge > .2f) { Mx.TakeClick(); evolveOn = null; }
        }
    }

#if UNITY_EDITOR
    public static partial class Hud
    {
        // one row under mastery (MasteryPage.cs): evolving open whatever the step, and every form on the bar in turn
        static void EvolveRow(float X, ref float y, float ww)
        {
            int q = Row(X, ref y, ww, new[] { Evolved.AllOpen ? "Evolving: open for all" : "Evolving: from " + Grades.Name(Evolved.From) + " on", "On your bar: " + (Evolved.Try < 0 ? "as chosen" : Evolved.Try == 0 ? "all as made" : Evolved.Try == 1 ? "all first forms" : "all second forms"), Evolved.Unmade ? "Being made: can be chosen (not saved)" : "Being made: shut" }, Evolved.AllOpen ? 0 : -1, 2); if (q == 0) Evolved.AllOpen = !Evolved.AllOpen; if (q == 2) Evolved.Unmade = !Evolved.Unmade; if (q == 1) { Evolved.Try = Evolved.Try >= 2 ? -1 : Evolved.Try + 1; Note(Evolved.Try < 0 ? "Forms as you chose them" : Evolved.Try == 0 ? "Everything as it was made" : "Form " + Evolved.Try + " of every ability that has one", 1.8f); }
        }
    }
#endif
}
