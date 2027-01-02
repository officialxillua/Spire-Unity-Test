// What one reads of mastery (Grades.cs): on the skill page a small mark with each ability, the bar of the chosen one, and the row in the developer menu. By Abel.
using System;
using UnityEngine;

namespace SpireTest
{
    public static partial class Menus
    {
        // five short lines under an ability, one lit for each step that was reached, and the next one filling up. x, y: the middle of its upper edge
        static void MasteryMark(string move, float x, float y, float w = 72)
        {
            if (!Grades.Shown || !Grades.Can(move)) return; EvolveMark(move, x, y, w); /* EVOLVE */ int s = Grades.Step(P, move); float way = Grades.Way(P, move), g = 3, b = (w - 4 * g) / 5; x -= w / 2; Color c = s >= MasteryCore.Top ? Mx.Gold : Mx.Mint;
            for (int i = 0; i < 5; i++) { float X = x + i * (b + g); Mx.Box(X, y, b, 3, new Color(1, 1, 1, .14f), 1.5f); float f = i < s ? 1 : i == s ? way : 0; if (f > .02f) Mx.Box(X, y, b * f, 3, Mx.Of(c, i < s ? .95f : .6f), 1.5f); }
        }
        // on the paper beside the tree: the name of the step, what it gives, and the way to the next. Gives back where the next thing goes
        static float MasteryBar(string move, float x, float y, float w)
        {
            if (!Grades.Shown || !Grades.Can(move)) return y; int s = Grades.Step(P, move); bool top = s >= MasteryCore.Top; int more = Mathf.RoundToInt(MasteryCore.Each * s * 100); char k = Grades.Kind(P.kin.id, move);
            Mx.Text(x, y, w * .4f, 24, Grades.Name(s), 17, Mx.InkGold, TextAnchor.MiddleLeft, Mx.Bold); Mx.Text(x + w * .3f, y, w * .7f, 24, s == 0 ? "Use it to master it" : more + "% " + (k == 'l' ? "longer" : k == 'w' ? "sooner" : "stronger") + (top ? "" : ", next " + Grades.Name(s + 1)), 14, Mx.InkSoft, TextAnchor.MiddleRight);
            Mx.Box(x, y + 26, w, 6, new Color(.55f, .42f, .28f, .30f), 3); float f = Grades.Way(P, move); if (f > .004f) Mx.Box(x, y + 26, Mathf.Max(6, w * f), 6, Mx.InkGold, 3);
            // EVOLVE 2: the place for the window in which an ability gets another design. A click on the mastery of the chosen ability ends here
            if (Grades.Evolve != null && Mx.Hit(x, y, w, 34)) Grades.Evolve(move);
            return EvolveLine(move, x, y + 40, w); // EVOLVE
        }
        // in the place of Dalton's panel (MenusMastery.cs) while the ranks are on: the bar, and the three upgrades with the rank that brings each
        static void GradesPanel(SkillD s, float x, float Y, float w, float low)
        {
            Y = MasteryBar(s.move, x, Y, w) + 4; int n = Mathf.Min(3, s.mods.Length), have = Grades.Step(P, s.move); if (n < 1) return; if (low - Y > 200) { Mx.Section(x, Y, w, "Upgrades", true, 18); Y += 34; }
            float h = Mathf.Clamp((low - Y) / n - 6, 40, 76); for (int i = 0; i < n && Y + h <= low + 1; i++, Y += h + 6) { bool got = have >= Grades.FirstUp + i; MasteryCard(x, Y, w, h, s.mods[i].n, s.mods[i].t, got, false, got ? "" : "At " + Grades.Name(Grades.FirstUp + i)); }
        }
    }

#if UNITY_EDITOR
    public static partial class Hud
    {
        static float masterSure;
        /// on the page Hero, below "Learn every skill": changes the save, for every weapon (Owen, 1 January)
        static void DevMasterAll(float X, ref float y, float ww)
        {
            var P = Game.I != null ? Game.I.hero : null; if (P == null) return; Title(X, ref y, "Which mastery"); int which = Row(X, ref y, ww, new[] { "Ranks and evolving (Owen)", "Levels 1 to 100 (Dalton)" }, Grades.On ? 0 : 1, 2); if (which >= 0 && Grades.On != (which == 0)) { Grades.Mine_(); Grades.On = which == 0; Note(which == 0 ? "Owen's ranks are on, Dalton's levels rest" : "Dalton's levels are on, Owen's ranks rest", 2.4f); }
            bool sure = Time.unscaledTime < masterSure; int q = Row(X, ref y, ww, new[] { "Master every ability", sure ? "Sure? Press again" : "Reset all mastery" }, -1, 2);
            if (!Grades.On) { if (q == 0 || q == 1 && sure) { masterSure = 0; Mastery.Dev(P.c.skills, q == 0 ? 100 : -100); Note(q == 0 ? "Every skill of this weapon is level 100" : "Every skill of this weapon is level 1 again", 2); } else if (q == 1) masterSure = Time.unscaledTime + 4; return; }
            if (q == 0) { Grades.On = true; int n = Grades.All(P, true); masterSure = 0; Note(n > 0 ? "All " + n + " abilities are mastered" : "Not now", 2); } if (q == 1) { if (!sure) masterSure = Time.unscaledTime + 4; else { masterSure = 0; Grades.On = true; Note(Grades.All(P, false) > 0 ? "All mastery is back at Novice" : "Not now", 2); } }
        }
        static void DevMastery(float X, ref float y, float ww)
        {
            var P = Game.I != null ? Game.I.hero : null; if (P == null) return; if (!Grades.On) return; /* which one plays is chosen on the page Hero */ Title(X, ref y, "Mastery of abilities");
            int q = Row(X, ref y, ww, MasteryCore.Names, -1, 6); if (q >= 0) { Grades.Play(P, q); Note("All abilities on your bar: " + Grades.Name(q), 1.8f); }
            q = Row(X, ref y, ww, new[] { "One step more", Grades.Pretending ? "Back to my own steps" : "These are my own steps" }, -1, 2); if (q == 0) { var p = P; Game.Next = () => { Show(Panel.None); Grades.PlayMore(p); }; } if (q == 1) Grades.Mine_(); EvolveRow(X, ref y, ww); // EVOLVE
            Text(X, y, ww, 44, "Only played: your real mastery stays. To change it for real, see the page Hero.", 16, Dim, TextAnchor.UpperLeft, false, true); y += 46;
        }
    }
#endif
}
