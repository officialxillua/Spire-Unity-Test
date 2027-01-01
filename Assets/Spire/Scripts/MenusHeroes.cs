// The way into the world: the characters somebody has made, and the making of a new one in three steps. Class, looks (the creator itself is Hud.Pick with PeopleStage), name.
using System;
using System.Collections.Generic;
using UnityEngine;

namespace SpireTest
{
    public static partial class Menus
    {
        public enum Step { List, Class, Looks, Name }
        public static Step Making = Step.List; static bool editing, climb; static string doomed, draft = "";
        /// the selector stands in the place of the old choice of a class. Robots keep the old one unless they ask
        public static bool Stepped { get { return On && !Showing && (!In.Robot || Force); } }
        /// from the main menu: the selector, and from there into the city. up: straight on to the ten levels
        public static void EnterWorld(bool up = false) { climb = up; typing = null; win = Win.Pick; age = 0; Clear(); Roster_(); Game.Next = Game.I.ToPick; }
        // called by Game.ToPick: always begins with the list
        public static void Roster_() { Making = Step.List; editing = false; doomed = null; Hud.Tab = 0; }
        public static void Go(Step s) { if (Making == Step.Looks && s != Step.Looks && !In.Robot) PeopleStage.Apply(); Making = s; age = 0; Clear(); doomed = null; Hud.Tab = s == Step.Looks ? 1 : 0; if (s == Step.Name) { typing = "hero"; field = draft; most = Heroes.Long; } }
        public static bool Editing { get { return editing; } }
        public static void Edit() { editing = true; Go(Step.Looks); }
        public static void Create() { editing = false; draft = ""; Go(Wield.On ? Step.Name : Step.Class); int i = Array.FindIndex(DB.Classes, c => Heroes.Of(c.id) == null); if (i >= 0 && Heroes.Of(DB.Classes[Game.I.classI].id) != null) Game.Next = () => Game.I.Choose(i, Game.I.female); } // WEAPON
        public static void LooksDone() { if (editing) { editing = false; var h = Game.I; Go(Step.List); Game.Next = () => { h.Save(); Heroes.Touch(); h.Choose(h.classI, h.female); }; Say("Looks saved"); } else Go(Wield.On ? Step.Class : Step.Name); } // WEAPON
        // Escape, and the button that says so
        public static void StepBack()
        {
            if (doomed != null) { doomed = typing = null; return; } switch (Making)
            {
                case Step.Name when Wield.On: case Step.Class when !Wield.On: Go(Step.List); var l = Heroes.Last; if (l != null) Game.Next = () => Game.I.Choose(l.i, l.fem); break; case Step.Name: case Step.Class: Go(Step.Looks); break; case Step.Looks: if (editing) LooksDone(); else Go(Wield.On ? Step.Name : Step.Class); break; default: Open(Win.Main); break; // WEAPON
            }
        }
        /// for the pictures
        public static void Doom(string cls) { doomed = cls; } public static void Draft(string s) { draft = s; Go(Step.Name); }
        // with no hero at all nobody stands on the stage
        static void Figure_() { if (!Stepped || Game.Now != Mode.Pick || P == null || P.rig == null || !P.rig.root) return; bool show = Heroes.Any || win == Win.Pick && Making != Step.List; var g = P.rig.root.gameObject; if (g.activeSelf != show) { g.SetActive(show); if (show) P.rig.Still(); } }

        static void Roster() { Mx.Pic(Hud.Fader, 640, 0, -640, H, new Color(.04f, .09f, .17f, .88f)); Mx.Pic(Hud.Fader, W - 700, 0, 700, H, new Color(.04f, .09f, .17f, .90f)); Mx.Img("clouds", 0, H - W * .1875f + 70, W, W * .1875f, new Color(.75f, .85f, 1, .16f)); if (doomed != null || Loading.On) Mx.Dim = true; if (Making == Step.Class) ClassStep(); else if (Making == Step.Name) NameStep(); else ListStep(); Mx.Dim = false; if (doomed != null) Doom_(); }
        static void Top(string s, string sub) { Mx.Head(60, 34, 700, s, 44, Mx.Cream); Mx.Text(64, 94, 700, 30, sub, 19, Mx.Soft); }
        // where one stands on the way to a new hero
        public static readonly string[] StepNames = { "Class", "Looks", "Name" }; static string StepName(int i) { return Wield.On ? i == 0 ? "Name" : i == 2 ? "Weapon" : StepNames[i] : StepNames[i]; } // WEAPON
        static void Trail(int on) { float gap = 170, x0 = Cx - gap; for (int i = 0; i < 3; i++) { float x = x0 + i * gap, r = i == on ? 25 : 20; if (i > 0) Mx.Line(x - gap + 34, 50, gap - 68, Mx.Of(Mx.Gold, i <= on ? .9f : .35f)); Mx.Img("disc", x - r, 50 - r, r * 2, r * 2); if (i <= on) Mx.Img("discfill", x - r * .84f, 50 - r * .84f, r * 1.68f, r * 1.68f, Mx.Of(Mx.Warm(Mx.Accent), i == on ? 1 : .6f)); Mx.Text(x - r, 50 - r, r * 2, r * 2, (i + 1).ToString(), 20, Mx.Cream, TextAnchor.MiddleCenter, Mx.Bold); Mx.Text(x - 70, 78, 140, 26, StepName(i), 18, i == on ? Mx.Gold : Mx.Soft, TextAnchor.MiddleCenter, i == on ? Mx.Bold : null); } } // WEAPON

        static void ListStep()
        {
            var G = Game.I; var L = Heroes.List; if (L.Count == 0)
            {
                Top("Your characters", "Everybody begins with one"); float pw = 620, ph = 330, px = Cx - pw / 2, py = H / 2 - ph / 2; Mx.Plate(px, py, pw, ph, .95f); Mx.Sign("hero", Cx - 32, py + 34, 64, Mx.Lit(Mx.Accent)); Mx.Head(px, py + 106, pw, "No characters yet", 34, Mx.Cream, TextAnchor.UpperCenter); Mx.Text(px + 50, py + 158, pw - 100, 56, Wield.On ? "Give your hero a name and a face, take a weapon, and walk into the city." : "Choose a class, give your hero a face and a name, and walk into the city.", 19, Mx.Soft, TextAnchor.UpperCenter, null, true); // WEAPON
                if (Mx.Btn(Cx - 190, py + ph - 92, 380, 62, "Create a character", true, true, 25, "play")) Create(); if (Mx.Btn(60, H - 92, 200, 50, "Main menu", false, true, 19)) StepBack(); return;
            }
            Top("Your characters", L.Count == 1 ? "One hero" : L.Count + " heroes"); var me = Heroes.Of(DB.Classes[G.classI].id); if (me == null) { var l = L[0]; if (Game.Next == null) Game.Next = () => G.Choose(l.i, l.fem); me = l; }
            float y0 = 146, cw = 430, room = H - y0 - 190, h = Mathf.Min(98, room / L.Count), z = h - 20; for (int i = 0; i < L.Count; i++)
            {
                var q = L[i]; var c = DB.Classes[q.i]; bool on = q == me, o = Mx.Point(60, y0 + i * h, cw, h - 8); var kc = Looks.Hex(c.color); float e = Mx.Ease(60, y0 + i * h, o || on), x = 60 + 14 * e, y = y0 + i * h; Mx.Card(x, y, cw, h - 8, on ? Color.Lerp(Mx.Warm(kc), Mx.Night2, .15f) : new Color(.09f, .19f, .29f, .76f + .22f * e)); Mx.CardRim(x, y, cw, h - 8, on ? Mx.Gold : Mx.Of(Mx.Lit(kc), .30f + .5f * e));
                Mx.Cell("heroes", q.i * 2 + (q.fem ? 1 : 0), 6, 288, x + 10, y + 6, z, z, Color.white); Mx.Text(x + z + 24, y + h * .06f, cw - z - 130, h * .46f, q.name, h > 70 ? 25 : 20, on ? Color.white : Mx.Cream, TextAnchor.MiddleLeft, Mx.Bold); Mx.Text(x + z + 24, y + h * .47f, cw - z - 130, h * .36f, c.name, 17, on ? Mx.Cream : Mx.Soft, TextAnchor.MiddleLeft); Mx.Text(x + cw - 112, y, 92, h - 8, "Level " + q.level, 19, Mx.Gold, TextAnchor.MiddleRight, Mx.Bold);
                if (Mx.Hit(60, y, cw + 14, h - 8) && !on) Game.Next = () => G.Choose(q.i, q.fem);
            }
            bool space = !Wield.On && L.Count < DB.Classes.Length; if (Mx.Btn(60, H - 164, cw, 56, space ? "Create a character" : Wield.On ? "One hero, every weapon" : "Every class has its hero", false, space, 21, space ? "plus" : null)) Create(); if (Mx.Btn(60, H - 92, 200, 50, "Main menu", false, true, 19)) StepBack(); // WEAPON
            // who stands here
            var K = DB.Classes[me.i]; float w = 460, X = W - w - 60, Y = H / 2 - 250, hh = 470; Mx.Plate(X, Y, w, hh, .95f); float ix = X + 38, iw = w - 76; Mx.Head(ix, Y + 28, iw, me.name, Mathf.Max(26, Mathf.Min(38, 700 / Mathf.Max(1, me.name.Length))), Mx.Cream); Mx.Text(ix, Y + 84, iw, 30, K.name + ", " + (me.fem ? "woman" : "man"), 21, Mx.Gold, TextAnchor.MiddleLeft, Mx.Bold); Mx.Text(ix, Y + 116, iw, 28, K.way + ". " + K.role, 18, Mx.Soft, TextAnchor.MiddleLeft);
            int need = DB.XpFor(me.level); Mx.Text(ix, Y + 160, iw, 30, "Level " + me.level, 22, Mx.Cream, TextAnchor.MiddleLeft, Mx.Bold); Mx.Text(ix, Y + 160, iw, 30, me.level >= ZoneRules.Top ? "The highest" : me.xp + " / " + need, 17, Mx.Soft, TextAnchor.MiddleRight); Mx.Bar(ix, Y + 196, iw, 14, me.level >= ZoneRules.Top ? 1 : me.xp / (float)Mathf.Max(1, need), Rested.Plain); Mx.Coin(ix, Y + 222, 30, me.marks.ToString("N0"), 19, Mx.Cream);
            if (Mx.Btn(ix, Y + 272, iw, 68, climb ? "Climb the Spire" : "Play", true, true, 28, "play")) Enter_(); float half = (iw - 14) / 2; if (Mx.Btn(ix, Y + 356, half, 50, "Change looks", false, true, 19)) Edit(); if (Mx.Btn(ix + half + 14, Y + 356, half, 50, "Delete", false, true, 19)) { doomed = me.cls; doomName = field = ""; typing = "doom"; most = Heroes.Long; } Mx.Text(ix, Y + 414, iw, 26, "Hold the mouse on your hero to turn", 16, Mx.Faint, TextAnchor.MiddleCenter);
            if (!Mx.Dragging && Mx.Over(520, 140, W - 1080, H - 260) && Mx.TakeClick()) Hud.TurnBy(true);
        }
        static void Enter_(bool main = false) { if (Loading.On) return; var G = Game.I; bool up = climb; climb = false; /* the menu stays until the picture covers it */ Heroes.Enter(DB.Classes[G.classI].id); Loading.Go("The city", () => { win = Win.None; G.ToCity(true); if (up && Game.Now == Mode.City) Hud.Show(Panel.Levels); }, main ? 1.1f : .55f, main); }
        // gone is gone: only whoever writes the name of the hero can do it (Owen, 1 January)
        static string doomName = "";
        static void Doom_()
        {
            var h = Heroes.Of(doomed); if (h == null) { doomed = null; return; } Mx.Wash(.6f); float w = 640, hh = 372, x = Cx - w / 2, y = H / 2 - hh / 2; Mx.Plate(x, y, w, hh, .98f); Mx.Head(x, y + 30, w, "Delete " + h.name + "?", 32, Mx.Gold, TextAnchor.UpperCenter); Mx.Text(x + 50, y + 84, w - 100, 70, DB.Classes[h.i].name + ", level " + h.level + ". Everything this hero owns goes too. This cannot be undone.", 20, Mx.Cream, TextAnchor.UpperCenter, null, true);
            Mx.Text(x + 50, y + 164, w - 100, 30, "Type " + h.name + " to confirm", 19, Mx.Soft, TextAnchor.MiddleCenter, Mx.Bold); Field("doom", x + 130, y + 202, w - 260, ref doomName, Heroes.Long, "The name of your hero"); bool same = string.Equals(doomName.Trim(), h.name.Trim(), StringComparison.OrdinalIgnoreCase);
            if (Mx.Btn(x + 50, y + hh - 88, 260, 56, "Keep the hero", true, true, 21)) { doomed = typing = null; return; } if (Mx.Btn(x + w - 310, y + hh - 88, 260, 56, "Delete for good", false, same, 21) && same) { typing = null; string c = doomed, n = h.name; doomed = null; Game.Next = () => { Heroes.Delete(c); Game.I.Gone(); }; Say(n + " is gone"); }
        }

        static void ClassStep()
        {
            var G = Game.I; var K = DB.Classes; var c = K[G.classI]; var has = Heroes.Of(c.id); Top("New character", Wield.On ? "Choose your first weapon" : "Choose a class"); Trail(Wield.On ? 2 : 0); // WEAPON
            float LX = 60, y0 = 146, h = Mathf.Min(66, (H - y0 - 120) / K.Length); for (int i = 0; i < K.Length; i++)
            {
                var q = Heroes.Of(K[i].id); bool on = G.classI == i, o = Mx.Point(LX, y0 + i * h, 400, h - 8); var kc = Mx.Lit(Looks.Hex(K[i].color)); float e = Mx.Ease(LX, y0 + i * h, o || on), dx = 14 * e, z = h - 14, a = q != null ? .55f : 1; Mx.Card(LX + dx, y0 + i * h, 400, h - 8, on ? Color.Lerp(Mx.Warm(Looks.Hex(K[i].color)), Mx.Night2, .15f) : new Color(.09f, .19f, .29f, .72f + .25f * e)); Mx.CardRim(LX + dx, y0 + i * h, 400, h - 8, on ? Mx.Gold : Mx.Of(kc, .30f + .5f * e));
                Mx.Cell("heroes", i * 2 + (G.female ? 1 : 0), 6, 288, LX + dx + 8, y0 + i * h + 3, z, z, new Color(1, 1, 1, a)); Mx.Text(LX + dx + z + 22, y0 + i * h, 220, h - 8, K[i].name, on ? 23 : 21, Mx.Of(on ? Color.white : Mx.Cream, a), TextAnchor.MiddleLeft, Mx.Bold); if (q != null) Mx.Text(LX + dx + 400 - 156, y0 + i * h, 142, h - 8, "Has a hero", 16, Mx.Gold, TextAnchor.MiddleRight); else Mx.Pic(Mx.Skill(i, 12), LX + dx + 400 - z, y0 + i * h + 10, z - 14, z - 14, on ? Color.white : new Color(1, 1, 1, .65f), 7);
                if (Mx.Hit(LX, y0 + i * h, 414, h - 8) && !on) { int j = i; Game.Next = () => G.Choose(j, G.female); }
            }
            float w = 560, x = W - w - 50, y = 130, hh = H - 250; Mx.Page(x, y, w, hh); float X = x + 40, ww = w - 80, foot = y + hh - 28; y += 28; Mx.Head(X, y, ww, c.name, 42, Mx.Ink); y += 58; Mx.Text(X, y, ww, 28, c.way + ". " + c.role, 19, Mx.InkGold, TextAnchor.MiddleLeft, Mx.Bold); y += 34; float th = Mx.Tall(c.blurb, 19, ww); Mx.Text(X, y, ww, th, c.blurb, 19, Mx.InkSoft, TextAnchor.UpperLeft, null, true); y += th + 12;
            int n = c.skills.Length, over = -1; float rh = Mathf.Min(54, (foot - y - 128) / n); for (int i = 0; i < n; i++) { float Y = y + i * rh; bool o = Mx.Point(X - 8, Y, ww + 16, rh - 4); if (o) over = i; if (o || sel == i) Mx.Card(X - 8, Y, ww + 16, rh - 4, new Color(.86f, .70f, .42f, .5f)); Mx.Pic(Mx.Skill(G.classI, i), X, Y + 3, rh - 10, rh - 10, Color.white, 7); Mx.Text(X + rh + 6, Y, ww - rh - 140, rh - 4, c.skills[i].name, 19, Mx.Ink, TextAnchor.MiddleLeft, Mx.Bold); Mx.Text(X + ww - 134, Y, 134, rh - 4, c.skills[i].lv <= 1 ? "from the start" : "" /* TREE: nothing waits for a level any more */, 16, Mx.InkSoft, TextAnchor.MiddleRight); if (Mx.Hit(X - 8, Y, ww + 16, rh - 4)) sel = i; }
            int sh = over >= 0 ? over : sel >= 0 && sel < n ? sel : 0; Mx.Rule(x + 40, foot - 114, w - 80, Mx.Of(Mx.InkGold, .8f)); Mx.Text(X, foot - 98, ww, 28, c.skills[sh].name, 19, Mx.InkGold, TextAnchor.MiddleLeft, Mx.Bold); Mx.Text(X, foot - 70, ww, 72, c.skills[sh].desc, 17, Mx.InkSoft, TextAnchor.UpperLeft, null, true);
            Bodies(); if (has != null) Mx.Text(W - 610, H - 122, 560, 26, has.name + " is your " + c.name + ". One hero for each class", 17, Mx.Gold, TextAnchor.MiddleCenter); if (Wield.On) { if (Mx.Btn(W - 410, H - 92, 360, 62, "Create", true, Heroes.Wrong(draft) == null, 24, "play")) Born(); } else if (Mx.Btn(W - 410, H - 92, 360, 62, "Next: looks", true, has == null, 24, "play")) Go(Step.Looks); if (Mx.Btn(60, H - 92, 200, 50, "Back", false, true, 19)) StepBack(); // WEAPON
            if (!Mx.Dragging && Mx.Over(520, 140, W - 1160, H - 260) && Mx.TakeClick()) Hud.TurnBy(true);
        }
        static void Born() { var G = Game.I; var c = DB.Classes[G.classI]; string n = draft; typing = null; Game.Next = () => { if (!Heroes.Make(c.id, n, G.female)) { Say("That did not work"); return; } Bag.Forget(); Quests.Forget(); if (!In.Robot) PeopleStage.Apply(); G.Fresh_(); Go(Step.List); Say(Heroes.Clean(n) + " is ready"); }; } // WEAPON: the same as the button of NameStep
        static void Bodies() { var G = Game.I; string[] mf = { "Male", "Female" }; for (int i = 0; i < 2; i++) if (Mx.Btn(Cx - 154 + i * 158, H - 88, 148, 54, mf[i], G.female == (i == 1), true, 20)) { int j = i; if (G.female != (j == 1)) Game.Next = () => G.Choose(G.classI, j == 1); } }

        static void NameStep()
        {
            var G = Game.I; var c = DB.Classes[G.classI]; Top("New character", Wield.On ? "How shall the others call you" : c.name); Trail(Wield.On ? 0 : 2); float w = 480, h = 330, x = W - w - 90, y = H / 2 - h / 2, X = x + 38, ww = w - 76; Mx.Plate(x, y, w, h, .95f); Mx.Head(X, y + 28, ww, "Name your hero", 32, Mx.Cream); Mx.Text(X, y + 78, ww, 28, "This is how the others see you", 18, Mx.Soft); Field("hero", X, y + 120, ww, ref draft, Heroes.Long, "A name"); // WEAPON
            string wrong = Heroes.Wrong(draft); Mx.Text(X, y + 176, ww, 28, draft.Trim() == "" ? "3 to 18 letters" : wrong ?? "A good name", 17, draft.Trim() == "" ? Mx.Soft : wrong != null ? Mx.Gold : Mx.Mint, TextAnchor.MiddleLeft); if (Wield.On) { if (Mx.Btn(X, y + h - 100, ww, 64, "Next: looks", true, wrong == null, 26, "play")) Go(Step.Looks); } else if (Mx.Btn(X, y + h - 100, ww, 64, "Create", true, wrong == null, 26, "play")) { string n = draft; typing = null; Game.Next = () => { if (!Heroes.Make(c.id, n, G.female)) { Say("That did not work"); return; } Bag.Forget(); Quests.Forget(); if (!In.Robot) PeopleStage.Apply(); G.Fresh_(); Go(Step.List); Say(Heroes.Clean(n) + " is ready"); }; } // WEAPON
            if (Mx.Btn(60, H - 92, 200, 50, "Back", false, true, 19)) StepBack(); if (!Mx.Dragging && Mx.Over(520, 140, W - 1140, H - 260) && Mx.TakeClick()) Hud.TurnBy(true);
        }
    }
}
