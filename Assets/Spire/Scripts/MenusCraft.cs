// The pages of the life skills and the professions, in the book under Collection, Life skills: the nine life skills with their ranks, the profession with its recipes, the satchel. And what shows while one plays: the hand at work, the brew at work.
using System;
using System.Collections.Generic;
using UnityEngine;

namespace SpireTest
{
    public static partial class Menus
    {
        static int craftV, craftN = 1, potSeen; static Vector3 benchP; static string bench = ""; static bool benchT;
        static bool AtBench(CCraft c) { return bench == c.k && P != null && (P.pos - benchP).magnitude < 7; } static bool AtTeacher(CCraft c) { return benchT && AtBench(c); }
        static void ToBench(CCraft c, bool teacher) { bench = c.k; benchT = teacher; benchP = P.pos; Open(Pg.Book); tab = 3; craftV = 1; sel = -1; craftN = 1; }
        /// in a talk: the button of a teacher. True when it was pressed
        static bool CraftTalk(string who, ref float x, float y) { if (!Crafts.On) return false; var c = Array.Find(Crafts.F.crafts, q => q.teacher == who); if (c == null) return false; if (Mx.Btn(x, y, 260, 54, Crafts.Has(c.k) ? "To the kettle" : "Teach me your craft", false, true, 20, c.sign)) { ToBench(c, true); return true; } x += 276; return false; }
        /// at a counter where one can work
        static bool CraftDoor(string kind) { if (!Crafts.On) return false; var c = Array.Find(Crafts.F.crafts, q => Array.IndexOf(q.places, kind) >= 0 && Crafts.Has(q.k)); if (c == null || !Mx.Btn(L + 26, T + 520, 278, 52, "Work here", false, true, 20, c.sign)) return false; ToBench(c, false); return true; }

        static Color Tint(CGood g) { Color c; return !string.IsNullOrEmpty(g.tint) && ColorUtility.TryParseHtmlString(g.tint, out c) ? c : Color.white; }
        static void Ware_(string k, float x, float y, float s, float a = 1) { var g = Crafts.Good(k); if (g == null) { Mx.Item(k, x, y, s, a); return; } var i = MD.Item(g.pic); if (i != null) Mx.Cell("items", i.ic, 10, 160, x, y, s, s, Mx.Of(Tint(g), a)); }
        static int RareOf(string k) { var g = Crafts.Good(k); if (g != null) return Mathf.Clamp(g.r, 0, 4); var i = MD.Item(k); return i != null ? i.r : 0; } static string TextOf(string k) { var g = Crafts.Good(k); if (g != null) return g.t; var i = MD.Item(k); return i != null ? i.t : ""; }
        static string LifeSign(string k) { switch (k) { case "fish": return "fish"; case "cook": return "pot"; case "mine": return "pick"; case "gath": return "leaf"; case "hunt": return "paw"; case "tame": return "heart"; case "make": return "hammer"; case "ride": return "horse"; case Hearing.Key: return "eye"; /* HEAR */ } return "swords"; }

        /// takes the place of the old page of life skills. False: the switch is off, the old page is drawn
        static bool CraftPage(float y)
        {
            if (Dev.Allowed) { float x = L, by = H - 48; if (Mx.Btn(x, by, 126, 34, Crafts.Wanted ? "Dev: off" : "Dev: crafts", false, true, 15)) { Crafts.Wanted = !Crafts.Wanted; sel = -1; return true; } if (Crafts.On) { if (Mx.Btn(x + 134, by, 100, 34, "Goods", false, true, 15)) Crafts.DevGoods(); if (Mx.Btn(x + 242, by, 100, 34, "+10 levels", false, true, 15)) Crafts.DevUp(); if (Mx.Btn(x + 350, by, 100, 34, "Recipes", false, true, 15)) Crafts.DevRecipes(); } }
            if (!Crafts.On) return false; if (Hands.Pot != null && Time.frameCount - potSeen > 5) Hands.Away(); bool pot = Hands.Pot != null; Mx.Dim = pot;
            var names = new[] { "Skills", Crafts.F.crafts.Length == 1 ? Crafts.F.crafts[0].n : "Professions", "Satchel" }; float cw = 40 * 3 + 16; foreach (var s in names) cw += Mx.Wide(s, 19, Mx.Bold); int f = Mx.Chips(R - cw, T, cw, names, craftV, 46, false, 19); if (f >= 0) { craftV = f; sel = -1; top = 0; }
            if (craftV == 0) Ranks_(y); else if (craftV == 1) Craft__(y, Crafts.F.crafts[0]); else Satchel_(y); Mx.Dim = false; if (pot && craftV == 1) Kettle_(y); return true;
        }

        // ---- the nine life skills, and what the ranks of the chosen one bring ----
        static void Ranks_(float y)
        {
            var S = MD.F.skills; int co = S.Length > 9 ? 4 : 3; /* HEAR: ten of them now, four beside each other */ float pw = 500, g = 16, w = (R - L - pw - 28 - (co - 1) * g) / co, h = (B - y - 2 * g) / 3; if (sel < 0 || sel >= S.Length) sel = Mathf.Max(0, Array.FindIndex(S, s => Crafts.LifeOf(s.k) != null));
            for (int i = 0; i < S.Length; i++)
            {
                float x = L + i % co * (w + g), Y = y + i / co * (h + g); int v = Bag.Life(S[i].k), l = Bag.LifeLevel(v), a = Bag.LifeFrom(l), n = Bag.LifeFrom(l + 1); bool on = sel == i, o = Mx.Point(x, Y, w, h); float e = Mx.Ease(x, Y, o || on);
                Mx.Plate(x, Y, w, h, .93f, false); Mx.CardRim(x + 2, Y + 2, w - 4, h - 4, on ? Mx.Gold : Mx.Of(Mx.Gold, .22f + .4f * e)); Mx.Img("disc", x + 20, Y + 24, 92, 92); Mx.Sign(LifeSign(S[i].k), x + 43, Y + 47, 46, l > 1 ? Mx.Gold : Mx.Faint); Mx.Text(x + 126, Y + 24, w - 140, 36, S[i].n, 24, Mx.Cream, TextAnchor.MiddleLeft, Mx.Bold); Mx.Text(x + 126, Y + 58, w - 140, 28, Crafts.Rank(l).n, 19, l > 1 ? Mx.Gold : Mx.Soft, TextAnchor.MiddleLeft, Mx.Bold); Mx.Text(x + 126, Y + 86, w - 140, 26, "Level " + l, 17, Mx.Soft, TextAnchor.MiddleLeft);
                Mx.Text(x + 24, Y + 128, w - 48, 50, S[i].t + (S[i].t.EndsWith(".") ? "" : "."), 16, Mx.Soft, TextAnchor.UpperLeft, null, true); Mx.Bar(x + 24, Y + h - 50, w - 48, 11, (v - a) / (float)(n - a), l > 1 ? Mx.Gold : Mx.Lit(Mx.Accent)); Mx.Text(x + 24, Y + h - 35, w - 48, 24, n - v + " points to level " + (l + 1), 15, Mx.Soft, TextAnchor.MiddleRight); if (Mx.Hit(x, Y, w, h)) sel = i;
            }
            var d = S[sel]; var life = Crafts.LifeOf(d.k); int lv = Crafts.LevelOf(d.k); float px = R - pw, X = px + 36, ww = pw - 72, q = y + 28; Mx.Page(px, y, pw, B - y); Mx.Head(X, q, ww, d.n, 32, Mx.Ink); q += 48; Mx.Text(X, q, ww, 28, Crafts.Rank(lv).n + ", level " + lv, 20, Mx.InkGold, TextAnchor.MiddleLeft, Mx.Bold); q += 38;
            string how = life != null ? life.how : d.k == Hearing.Key ? Hearing.How /* HEAR */ : "The rank counts already. What it brings, and something to do with the hands, comes in a later step."; float th = Mx.Tall(how, 18, ww); Mx.Text(X, q, ww, th, how, 18, Mx.InkSoft, TextAnchor.UpperLeft, null, true); q += th + 18; if (d.k == Hearing.Key) { HearRanks(X, q, ww); return; } /* HEAR */ Mx.Section(X, q, ww, "Ranks", true); q += 42;
            foreach (var r in Crafts.F.ranks) { bool has = lv >= r.l; Mx.Img(has ? "check" : "piprim", X + 2, q + 7, 20, 20, has ? Mx.InkGood : Mx.InkGold); Mx.Text(X + 34, q, ww - 130, 32, r.n, 20, has ? Mx.Ink : Mx.InkSoft, TextAnchor.MiddleLeft, Mx.Bold); Mx.Text(X + ww - 100, q, 100, 32, "level " + r.l, 17, Mx.InkSoft, TextAnchor.MiddleRight); q += 32; if (life != null) foreach (var p in life.perks) if (p.l == r.l) { th = Mx.Tall(p.t, 17, ww - 34); Mx.Text(X + 34, q, ww - 34, th, p.t, 17, has ? Mx.InkGood : Mx.InkSoft, TextAnchor.UpperLeft, null, true); q += th; } q += 10; }
        }

        // ---- a profession ----
        static void Craft__(float y, CCraft c)
        {
            float pw = 520, w = R - L - pw - 28, px = R - pw, X = px + 34, ww = pw - 68; if (!Crafts.Has(c.k)) { Teach_(y, c); return; }
            int lv = Crafts.Level(c.k), pts = Crafts.Points(c.k); bool there = AtBench(c), teacher = AtTeacher(c); Mx.Plate(L, y, w, B - y); Mx.Img("disc", L + 24, y + 22, 92, 92); Mx.Sign(c.sign, L + 47, y + 45, 46, Mx.Gold); Mx.Head(L + 134, y + 22, 300, c.n, 28, Mx.Cream); Mx.Text(L + 134, y + 60, 300, 28, "Level " + lv, 20, Mx.Gold, TextAnchor.MiddleLeft, Mx.Bold); float lo = Crafts.From(lv), hi = Crafts.From(lv + 1); Mx.Bar(L + 136, y + 96, 260, 11, lv >= Crafts.Top ? 1 : (pts - lo) / (hi - lo), Mx.Gold); Mx.Text(L + 134, y + 110, 300, 24, lv >= Crafts.Top ? "Nothing left to teach you here" : hi - pts + " points to level " + (lv + 1), 15, Mx.Soft, TextAnchor.MiddleLeft);
            // the order and the cask
            float bx = L + 430, bw = (w - 430 - 24 - 14) / 2, bh = 122; int n; var od = Crafts.Order(c, out n); Mx.Card(bx, y + 18, bw, bh, new Color(.10f, .22f, .33f, .9f)); Mx.Text(bx + 14, y + 22, bw - 28, 28, "An order", 17, Mx.Gold, TextAnchor.MiddleLeft, Mx.Bold); if (od != null) { int have = Crafts.Count(od.o); Ware_(od.o, bx + 12, y + 52, 40); Mx.Text(bx + 58, y + 52, bw - 70, 40, n + " " + Crafts.Name(od.o) + ", " + Crafts.OrderPay(od, n) + " marks", 16, Mx.Cream, TextAnchor.MiddleLeft); if (Mx.Btn(bx + 12, y + 98, bw * .55f - 16, 34, teacher ? "Hand over" : have + " of " + n, true, teacher && have >= n, 15)) Crafts.Hand(c); if (Mx.Btn(bx + bw * .55f + 4, y + 98, bw * .45f - 16, 34, "Another", false, teacher, 15)) Crafts.Skip(); }
            bx += bw + 14; Mx.Card(bx, y + 18, bw, bh, new Color(.10f, .22f, .33f, .9f)); Mx.Text(bx + 14, y + 22, bw - 28, 28, c.cask, 17, Mx.Gold, TextAnchor.MiddleLeft, Mx.Bold); if (!Crafts.CaskFull) Mx.Text(bx + 14, y + 54, bw - 28, 60, "Empty. Slow brews ripen in it, also while you are away.", 16, Mx.Soft, TextAnchor.UpperLeft, null, true); else { long s = Crafts.CaskLeft; Ware_(Crafts.Me.ck, bx + 12, y + 52, 40); Mx.Text(bx + 58, y + 52, bw - 70, 40, Crafts.Me.cn + " " + Crafts.Name(Crafts.Me.ck), 16, Mx.Cream, TextAnchor.MiddleLeft); if (Mx.Btn(bx + 12, y + 98, bw - 24, 34, s > 0 ? "Ready in " + (s + 59) / 60 + " min" : there ? "Take it out" : "Ready, and it keeps", true, s <= 0 && there, 15)) Crafts.Empty(); }
            // the recipes
            var A = Crafts.Of(c); A.Sort((a, b) => a.lv - b.lv); if (sel < 0 || sel >= A.Count) sel = 0; float y0 = y + 156, rh = 78, g = 10, cwid = (w - 48 - 14 - g) / 2; int rows = Mathf.Max(1, (int)((B - y0 - 12) / rh)), all = (A.Count + 1) / 2, t0 = Scroll(L + 24, y0, w - 44, rows * rh - g, rows, all);
            for (int j = 0; j < rows * 2; j++)
            {
                int k = t0 * 2 + j; if (k >= A.Count) break; var r = A[k]; float x = L + 24 + j % 2 * (cwid + g), Y = y0 + j / 2 * rh; bool on = sel == k, o = Mx.Point(x, Y, cwid, rh - g), know = Crafts.Knows(r), may = lv >= r.lv; float e = Mx.Ease(x, Y, o || on); Mx.Card(x, Y, cwid, rh - g, on ? Color.Lerp(Mx.Warm(Mx.Accent), Mx.Night2, .30f) : new Color(.11f, .23f, .34f, .65f + .35f * e)); Mx.CardRim(x, Y, cwid, rh - g, on ? Mx.Gold : Mx.Of(Mx.Gold, .5f * e));
                Mx.Img("slot", x + 7, Y + 6, 56, 56); if (RareOf(r.o) > 0) Mx.Img("slotrare", x + 7, Y + 6, 56, 56, Mx.Of(Gear.RareC[RareOf(r.o)], know ? 1 : .4f)); Ware_(r.o, x + 11, Y + 10, 48, know ? 1 : .35f); Mx.Text(x + 74, Y + 6, cwid - 84, 30, Crafts.Name(r.o), 18, know ? Mx.Cream : Mx.Faint, TextAnchor.MiddleLeft, Mx.Bold); int can = know && may ? Crafts.Can(r) : 0; string s = !may ? "Level " + r.lv : !know ? r.src == "teach" ? c.teacher.Split(' ')[1] + " teaches it" : r.hint : can > 0 ? "Enough for " + can : "Something is missing"; Mx.Text(x + 74, Y + 35, cwid - 84, 26, s, 15, can > 0 ? Mx.Mint : Mx.Soft, TextAnchor.MiddleLeft); if (Mx.Hit(x, Y, cwid, rh - g)) { sel = k; craftN = 1; }
            }
            // the chosen one
            Mx.Page(px, y, pw, B - y); if (Hands.Pot != null) return; var q = A[sel]; var good = Crafts.Good(q.o); float z = y + 26; Mx.Img("slot", X, z, 96, 96); if (RareOf(q.o) > 0) Mx.Img("slotrare", X, z, 96, 96, Gear.RareC[RareOf(q.o)]); Ware_(q.o, X + 8, z + 8, 80); Mx.Text(X + 112, z, ww - 112, 40, Crafts.Name(q.o), 26, Mx.Ink, TextAnchor.MiddleLeft, Mx.Bold); Mx.Text(X + 112, z + 40, ww - 112, 26, "Level " + q.lv + ". You have " + Crafts.Count(q.o), 17, Mx.InkSoft, TextAnchor.MiddleLeft); Mx.Text(X + 112, z + 66, ww - 112, 26, "Teaches " + Mathf.RoundToInt(Crafts.Teaches(q, lv)) + " points", 17, Mx.InkGold, TextAnchor.MiddleLeft); z += 110;
            string does = good != null && !string.IsNullOrEmpty(good.e) ? Crafts.Does(good) + ". " + Mathf.RoundToInt(Crafts.Lasts(good) / 60) + " minutes." : ""; float th; if (does != "") { th = Mx.Tall(does, 18, ww); Mx.Text(X, z, ww, th, does, 18, Mx.InkGood, TextAnchor.UpperLeft, null, true); z += th + 6; } var txt = TextOf(q.o); th = Mx.Tall(txt, 17, ww); Mx.Text(X, z, ww, th, txt, 17, Mx.InkSoft, TextAnchor.UpperLeft, null, true); z += th + 14;
            Mx.Section(X, z, ww, "Takes", true); z += 40; foreach (var s in q.i) { int m; var k = MD.Key(s, out m); int have = Crafts.Count(k); Mx.Img("slot", X, z, 46, 46); Ware_(k, X + 4, z + 4, 38); Mx.Text(X + 58, z, ww - 170, 46, Crafts.Name(k), 18, Mx.Ink, TextAnchor.MiddleLeft); Mx.Text(X + ww - 110, z, 110, 46, have + " / " + m * craftN, 19, have >= m * craftN ? Mx.InkGood : Mx.InkBad, TextAnchor.MiddleRight, Mx.Bold); z += 50; }
            float yb = B - 78;
            if (!Crafts.Knows(q))
            {
                if (q.src == "teach") { bool can = teacher && lv >= q.lv && Bag.Me.m >= q.b; if (Mx.Btn(X, yb, ww, 54, lv < q.lv ? "Needs level " + q.lv : !teacher ? c.teacher + " teaches it for " + q.b : "Learn it for " + q.b, true, can, 20)) Crafts.LearnRecipe(q); }
                else { Mx.Text(X, yb - 34, ww, 30, q.hint, 19, Mx.Ink, TextAnchor.MiddleCenter, Mx.Bold); Mx.Bar(X + 20, yb + 10, ww - 40, 14, Crafts.Did(q) / (float)q.n, Mx.Lit(Mx.Accent), true); Mx.Text(X, yb + 26, ww, 26, Crafts.Did(q) + " of " + q.n, 17, Mx.InkSoft, TextAnchor.MiddleCenter); }
                 return;
            }
            { int can = Crafts.Can(q); craftN = Mathf.Clamp(craftN, 1, Crafts.Batch); bool ok = there && lv >= q.lv && can >= craftN && !(q.slow > 0 && Crafts.CaskFull); float yn = yb - 64; if (Mx.Mini(X + 4, yn + 6, 38, "minus", craftN > 1, true)) craftN--; Mx.Num(X + 46, yn, 50, 50, craftN.ToString(), 26, Mx.Ink); if (Mx.Mini(X + 100, yn + 6, 38, "plus", craftN < Crafts.Batch, true)) craftN++; Mx.Coin(X + ww, yn + 8, 34, (q.f * craftN).ToString(), 19, Bag.Me.m >= q.f * craftN ? Mx.InkGold : Mx.InkBad, TextAnchor.MiddleRight); if (q.slow > 0) Mx.Text(X + 150, yn, ww - 230, 50, q.slow + " min in the cask", 16, Mx.InkSoft, TextAnchor.MiddleLeft);
                float hw = (ww - 14) * .56f; if (Mx.Btn(X, yb, hw, 54, !there ? "At a kettle only" : lv < q.lv ? "Needs level " + q.lv : can < craftN ? "Not enough" : q.slow > 0 && Crafts.CaskFull ? "The cask is full" : "By hand", true, ok, 20, ok ? "drop" : null)) { Hands.Begin(q, craftN); potSeen = Time.frameCount; } if (Mx.Btn(X + hw + 14, yb, ww - hw - 14, 54, "Let it brew", false, ok, 19, null, true)) { if (Crafts.Make(q, craftN, 0)) Say("Sound: " + Crafts.Name(q.o)); } }

        }
        // the kettle on the paper: the heat, the gold, and how well it goes
        static void Kettle_(float y)
        {
            potSeen = Time.frameCount; var c = Crafts.Craft(Hands.Pot.c); float pw = 520, px = R - pw, X = px + 34, ww = pw - 68, z = y + 30; Mx.Head(X, z, ww, Hands.Many > 1 ? Hands.Many + " " + Crafts.Name(Hands.Pot.o) : Crafts.Name(Hands.Pot.o), 30, Mx.Ink, TextAnchor.UpperCenter); z += 52; float th = Mx.Tall(c.say, 18, ww); Mx.Text(X, z, ww, th, c.say, 18, Mx.InkSoft, TextAnchor.UpperCenter, null, true); z += th + 30;
            float bh = Mathf.Max(200, B - z - 170), bw = 96, bx = X + ww / 2 - bw / 2; Mx.Box(bx, z, bw, bh, new Color(.12f, .20f, .30f, .95f), 26); float gy = z + bh * (1 - Hands.Gold - Hands.Wide), gh = bh * Hands.Wide * 2; bool good = Mathf.Abs(Hands.Heat - Hands.Gold) <= Hands.Wide; Mx.Box(bx + 8, gy, bw - 16, gh, new Color(1, .80f, .36f, good ? .85f : .5f), 14); float hy = z + bh * (1 - Hands.Heat); Mx.Img("glow", bx + bw / 2 - 70, hy - 70, 140, 140, new Color(1, .6f, .25f, .7f)); Mx.Box(bx - 14, hy - 5, bw + 28, 10, good ? Color.white : new Color(1, .56f, .40f), 5); Ware_(Hands.Pot.o, bx + bw + 40, z + bh / 2 - 60, 120, .5f + .5f * (1 - Hands.PotLeft));
            z += bh + 22; int f = Hands.Fine(Hands.PotGood); Mx.Text(X, z, ww, 32, new[] { "Sound", "Fine", "Bright" }[f] + " so far", 22, f > 1 ? Mx.InkGood : f > 0 ? Mx.InkGold : Mx.InkSoft, TextAnchor.MiddleCenter, Mx.Bold); Mx.Bar(X + 40, z + 42, ww - 80, 12, Hands.PotLeft, Mx.Lit(Mx.Accent), true); Mx.Text(X, z + 62, ww, 26, "Bright gives one more from three on. Leave the page and nothing is lost.", 15, Mx.InkSoft, TextAnchor.MiddleCenter);
            if (Hands.Boil(Time.unscaledDeltaTime, MKeys.Held || In.Held(Act.Dodge))) Mx.Drop();
        }
        static void Teach_(float y, CCraft c)
        {
            float w = Mathf.Min(980, R - L), x = Cx - w / 2, X = x + 60, ww = w - 120, z = y + 40; bool near = AtTeacher(c), had = Crafts.Had(c.k); Mx.Page(x, y, w, B - y); var g = Array.Find(MD.F.givers, v => v.n == c.teacher); if (g != null) Mx.Face("givers", g.face, 4, 512, X, z, 220, new Color(.40f, .58f, .62f)); Mx.Head(X + 250, z, ww - 250, c.n, 40, Mx.Ink); float th = Mx.Tall(c.t, 20, ww - 250); Mx.Text(X + 250, z + 62, ww - 250, th, c.t, 20, Mx.InkSoft, TextAnchor.UpperLeft, null, true); Mx.Text(X + 250, z + 180, ww - 250, 30, "Taught by " + c.teacher + ", by the alchemist in the city", 18, Mx.InkGold, TextAnchor.MiddleLeft, Mx.Bold); z += 250; Mx.Section(X, z, ww, "What it gives", true); z += 42;
            foreach (var s in new[] { c.gift, "A hero may have " + (Crafts.Most == 2 ? "two" : Crafts.Most.ToString()) + " professions. One can be put aside; its level and its recipes stay.", "None of it counts in a duel, and a brew does not add to the ember draught or the stone salve.", "Herbs come from the life skill Gathering, which everybody has." }) { th = Mx.Tall(s, 18, ww - 34); Mx.Img("pip", X + 4, z + 8, 12, 12, Mx.InkGold); Mx.Text(X + 34, z, ww - 34, th, s, 18, Mx.InkSoft, TextAnchor.UpperLeft, null, true); z += th + 10; }
            int b = Crafts.Price(c); bool can = near && Bag.Me.m >= b; if (Mx.Btn(X + ww / 2 - 220, B - 100, 440, 62, !near ? "Speak to " + c.teacher : Bag.Me.m < b ? "Needs " + b + " marks" : had ? "Take it up again for " + b : "Learn it for " + b, true, can, 23)) Crafts.Learn(c);
        }

        // ---- the satchel ----
        static void Satchel_(float y)
        {
            float pw = 500, w = R - L - pw - 28, px = R - pw, X = px + 34, ww = pw - 68; var L_ = new List<CGood>(); foreach (var k in Crafts.F.goods) if (Crafts.Count(k.k) > 0) L_.Add(k); Mx.Plate(L, y, w, B - y); Mx.Page(px, y, pw, B - y); if (L_.Count == 0) { Mx.Empty(L, y, w, B - y, "An empty satchel", "What life skills and professions bring lies here, and takes no room in your bag."); Mx.Empty(px, y, pw, B - y, "Nothing chosen", "Pick moonwort with a steady hand, and see what else is in it.", true); return; }
            if (sel < 0 || sel >= L_.Count) sel = 0; float s = 108, g = 16; int cols = Mathf.Max(3, (int)((w - 60 + g) / (s + g))), rows = Mathf.Max(1, (int)((B - y - 50 + g) / (s + g))), t0 = Scroll(L + 30, y + 28, w - 50, rows * (s + g), rows, (L_.Count + cols - 1) / cols); for (int j = 0; j < rows * cols; j++) { int i = t0 * cols + j; if (i >= L_.Count) break; float x = L + 30 + j % cols * (s + g), Y = y + 28 + j / cols * (s + g); if (Mx.Slot(x, Y, s, L_[i].r, sel == i)) sel = i; Ware_(L_[i].k, x + 10, Y + 10, s - 20); Mx.Ring(x, Y + s - 32, s - 10, 26, Crafts.Count(L_[i].k).ToString(), 19, Mx.Cream, TextAnchor.MiddleRight); }
            var q = L_[sel]; float z = y + 30; Mx.Head(X, z, ww, q.n, 28, Mx.Ink); z += 50; Mx.Img("slot", X, z, 140, 140); Mx.Img("slotrare", X, z, 140, 140, Gear.RareC[q.r]); Ware_(q.k, X + 12, z + 12, 116); Mx.Text(X + 160, z + 10, ww - 160, 28, "You have " + Crafts.Count(q.k), 19, Mx.Ink, TextAnchor.MiddleLeft, Mx.Bold); Mx.Coin(X + 160, z + 46, 30, q.v + " each", 17, Mx.InkSoft); z += 158; bool brew = !string.IsNullOrEmpty(q.e); string t = brew ? Crafts.Does(q) + ". " + Mathf.RoundToInt(Crafts.Lasts(q) / 60) + " minutes, and only one brew at a time." : "For the kettle."; float th = Mx.Tall(t, 18, ww); Mx.Text(X, z, ww, th, t, 18, Mx.InkGood, TextAnchor.UpperLeft, null, true); z += th + 10; Mx.Text(X, z, ww, 80, q.t, 17, Mx.InkSoft, TextAnchor.UpperLeft, null, true);
            if (brew && Mx.Btn(X, B - 142, ww, 54, "Drink it", true, true, 21, "flask")) Crafts.Drink(q.k); bool sell = Array.Exists(Crafts.F.crafts, c => AtTeacher(c)); if (Mx.Btn(X, B - 78, (ww - 14) / 2, 48, sell ? "Sell one" : "Teachers buy it", false, sell, 18, null, true)) Crafts.Sell(q.k, 1); if (Mx.Btn(X + (ww + 14) / 2, B - 78, (ww - 14) / 2, 48, Sure("Sell all"), false, sell, 18, null, true)) if (Again("")) Crafts.Sell(q.k, 9999);
        }

        // ---- while one plays: the hand at work, and the brew ----
        static void CraftHud()
        {
            RaceHud(); /* RACE: MenusRace.cs */ GiantHud_(); /* GIANT: the panel of somebody who helps at a giant's line (Giants.cs) */ if (!Crafts.On) return; /* HUD-LAY: the brew stands below the face, HudPlaces.cs */ if (!Hands.Busy || win != SpireTest.Win.None || !Put("craft")) return;
            float w = 360, x = Cx - w / 2, y = H * .66f, v = Hands.At, a = Hands.Mid - Hands.Half, b = Hands.Half * 2; Mx.Veil(x, y - 6, w, 66, .8f); Mx.Text(x, y - 8, w, 30, Hands.Hint, 18, Mx.Cream, TextAnchor.MiddleCenter, Mx.Bold); Mx.Bar(x, y + 32, w, 14, v, Mx.Lit(Mx.Accent)); Mx.Box(x + w * a, y + 29, w * b, 20, new Color(1, .82f, .38f, Hands.Good(v) ? .95f : .6f), 6); Mx.Img("star", x + w * v - 15, y + 24, 30, 30, Hands.Good(v) ? Color.white : Mx.Gold); Off(); // HUD-LAY
        }
    }
}
