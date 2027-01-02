// The page of the big tree: three columns to mix from, the paper about the chosen ability beside them, the ten keys below, and the builds. By Abel. It is the skill page of every hero, in the book and in the window over the game.
// SkillPage (MenusHero.cs) calls TreePage. The rules are in OneTree.cs, the hero who carries the tree in DevTree.cs. At the end, in the editor only: what Owen needs for trying things out, on the developer menu, page Hero.
using System;
using System.Collections.Generic;
using UnityEngine;

namespace SpireTest
{
    public static partial class Menus
    {
        // whose tree lies open: his own, or that of another class which he only looks at (TreePeek.cs). Everything that is drawn asks here; everything that changes something asks the hero alone and does nothing while he looks
        static OneTree.Build OneB { get { return TreePeek.On ? TreePeek.Tree : DevTree.Tree; } } static ClassD OneC { get { return TreePeek.On ? TreePeek.Class : P.c; } }
        static SkillD OneSkill(string m) { return TreePeek.On ? TreePeek.Skill(m) : DevTree.Skill(m); } static Texture2D OnePic(string m) { return TreePeek.On ? TreePeek.Pic(m) : DevTree.Pic(m); }
        // ================ one big tree: three columns, ranks, rows, points. ================
        static string oneSel = "", oneOf = ""; static bool devBack, oneShelf; static string shelfSel = "", oneCalled = ""; static int oneKill = -1; static float oneKillT;
#if ENABLE_INPUT_SYSTEM
        static bool RightClick { get { var m = UnityEngine.InputSystem.Mouse.current; return m != null && m.rightButton.wasPressedThisFrame; } }
#else
        static bool RightClick { get { return Input.GetMouseButtonDown(1); } }
#endif
        static string devSaid = ""; static float devSaidT; static void DevSay(string s) { devSaid = s; devSaidT = Time.unscaledTime + 4; }
        /// called by SkillPage (MenusHero.cs): in the book, and in the window that lies over the game
        static void TreePage()
        {
            TreePeek.Seen(P); var b = OneB; string of = OneC.id; if (oneOf != of) { oneOf = of; oneSel = ""; oneShelf = false; oneCalled = ""; oneKill = -1; if (typing == "build") typing = null; } int c; if (b.Node(oneSel, out c) == null) oneSel = b.tree.columns[0].skills[0].move; if (sel < 0) sel = 0; /* something is chosen: Menus.Tick gives the ability keys to this page */
            devBack = RightClick && !Mx.Dim && !Showing && !TreePeek.On; string to = null; OnePage(ref to); devBack = false; if (to != null) OneLook(to); if (TreePeek.On) Foot("Click", "choose", "L", "close", "Esc", "back"); else Foot("Click", "choose", "Click again", "learn", "Right click", "take back", "Its key", "put it there", "L", "close", "Esc", "back");
        }
        // another class, or back to his own. Between two pictures of the page, never in the middle of one
        static void OneLook(string cls) { evolveOn = null; arm = 0; if (typing == "build") typing = null; oneShelf = false; devSaidT = 0; if (cls == P.c.id) TreePeek.Close(); else TreePeek.Open(cls); Sfx.Play("tick"); }
        const float LookH = 54;
        // the twelve classes: small pictures in one row, or in two where there is little room. Gives back the one that was clicked
        static void OneTabs(float x, float y, float w, ref string to)
        {
            var K = DB.Classes; int n = K.Length, per = n; float g = 6, s = Mathf.Min(42, (w - (n - 1) * g) / n); if (s < 30) { per = (n + 1) / 2; s = Mathf.Min(25, (w - (per - 1) * g) / per); } float y0 = y + (LookH - (per < n ? 2 * s + 4 : s)) / 2; int over = -1; float ox = 0, oy = 0;
            for (int i = 0; i < n; i++)
            {
                float X = x + i % per * (s + g), Y = y0 + i / per * (s + 4); bool his = K[i].id == P.c.id, on = K[i].id == OneC.id, o = Mx.Point(X, Y, s, s); if (o) { over = i; ox = X + s / 2; oy = Y + s; } Mx.Box(X - 2, Y - 2, s + 4, s + 4, on ? Mx.Gold : his ? Mx.Of(Mx.Mint, .9f) : new Color(1, 1, 1, o ? .45f : .12f), 9); Mx.Pic(Mx.Skill(i, 12), X, Y, s, s, on || o || his ? Color.white : new Color(.72f, .76f, .84f, .85f), 7); if (his) Mx.Img("check", X + s - 13, Y + s - 13, 15, 15, Mx.Mint); if (Mx.Hit(X, Y, s, s) && !on) to = K[i].id;
            }
            if (over < 0) return; string say = K[over].name + (K[over].id == P.c.id ? ", yours" : ""); float q = Mx.Wide(say, 17, Mx.Bold) + 28; Mx.Box(ox - q / 2, oy + 6, q, 30, new Color(.03f, .07f, .12f, .97f), 9); Mx.CardRim(ox - q / 2, oy + 6, q, 30, Mx.Of(Mx.Gold, .6f)); Mx.Text(ox - q / 2, oy + 5, q, 30, say, 17, Mx.Cream, TextAnchor.MiddleCenter, Mx.Bold);
        }
        // an ability key while the page is open, or a click on one of the ten places (Menus.Tick)
        static void OneKey(int i) { if (!OneMay()) return; if (Combat.For(P)) Combat.Put(P, i, oneSel); else DevTree.Put(i, oneSel); Sfx.Play("tick"); }
        static void OneBox(int i) { if (!OneMay()) return; Boxes.Fill(P, i, oneSel); Sfx.Play("tick"); }
        static bool OneMay() { if (TreePeek.On) { DevSay(TreePeek.Say); return false; } var b = DevTree.Tree; if (b == null || oneSel == "") return false; if (OneTree.IsStat(oneSel)) DevSay("It is always on and needs no key"); else if (b.Rank(oneSel) < 1) DevSay("Learn it first, then put it on a key"); else if (oneSel == DoubleJump.Move) DevSay("Needs no key: jump again in the air"); else return true; return false; }
        static bool Back(float x, float y, float w, float h) { if (!devBack || !Mx.Over(x, y, w, h)) return false; devBack = false; return true; }
        static void OneMore(string m, int part) { if (TreePeek.On) return; string no = DevTree.More(m, part); if (no != null) DevSay(no); else Sfx.Play("level", .3f); }
        static void OneLess(string m, int part) { if (TreePeek.On) return; string no = DevTree.Less(m, part); if (no != null) DevSay(no); else Sfx.Play("tick"); }
        static string OneName(string m) { var u = OneTree.Stat(m); if (u != null) return OneC.res == "mana" && !string.IsNullOrEmpty(u.mana) ? u.mana : u.n; var s = OneSkill(m); if (s != null) return s.name; for (int w = 1; w < 3; w++) { var W = Ways.Of(P.c.id, w); if (W != null) foreach (var q in W.skills) if (q.move == m) return q.name; } return m; }
        static void OnePage(ref string to)
        {
            var b = OneB; bool look = TreePeek.On; if (b == null || b.tree.columns.Length == 0 || oneSel == "") return; bool slim = R - L < 1600; float pw = slim ? 400 : 500, w = R - L - pw - 24, X = L + (slim ? 20 : 30), ww = w - (X - L) * 2; Mx.Box(L - 2, T - 2, R - L + 4, B - T + 4, new Color(.05f, .11f, .18f, 1), 26); Mx.Plate(L, T, w, B - T, 1);
            int use = look ? TreePeek.Level : DevTree.UseLevel; float way = look ? TreePeek.Way : DevTree.UseWay; Mx.Head(X, T + 9, 270, "The " + OneC.name, slim ? 22 : 26, Mx.Cream); Mx.Text(X, T + 40, 150, 20, use < 1 ? "Not played yet" : (Wield.On ? "Weapon level " : "Skill level ") + use, 15, use < 1 ? Mx.Faint : Mx.Gold, TextAnchor.MiddleLeft, Mx.Bold); if (use > 0) Mx.Bar(X + 128, T + 47, 130, 6, way, Mx.Gold);
            int left = b.Left; float px_ = X + ww - 236; if (use > 0) { Mx.Img("star", px_, T + 16, 40, 40, left > 0 ? Mx.Gold : Mx.Faint); Mx.Num(px_ + 42, T + 15, 46, 42, left.ToString(), 32, left > 0 ? Mx.Gold : Mx.Soft); Mx.Text(px_ + 94, T + 15, 142, 42, "of " + b.All + " points left", 17, Mx.Soft, TextAnchor.MiddleLeft); }
            float gap = 14, cw = (ww - 2 * gap) / 3; for (int c = 0; c < b.tree.columns.Length && c < 3; c++) OneColumn(b, c, X + c * (cw + gap), cw); if (look) OneAway(X, ww, ref to); else OneKeys(b, X, ww, slim); if (oneShelf && shelfSel != oneSel) { oneShelf = false; typing = null; } if (oneShelf) OneShelf(b, R - pw, pw); else OneSide(b, R - pw, pw); SkillClips.Draw(L + 14, R - 14); OneTabs(X + 284, T + 6, ww - 284 - 250, ref to);
        }
        // in the place of the keys while he looks at another class
        static void OneAway(float X, float ww, ref string to) { float ky = B - 140; Mx.Line(X, ky + 13, ww, Mx.Of(Mx.Gold, .75f)); Mx.Text(X, ky + 36, ww - 320, 68, TreePeek.Say, 22, Mx.Cream, TextAnchor.MiddleLeft, Mx.Bold, true); if (Mx.Btn(X + ww - 296, ky + 46, 296, 48, "Back to your own", true, true, 19)) to = P.c.id; }
        static void OneColumn(OneTree.Build b, int c, float x, float cw)
        {
            const float rh = 99, ns = 62; var C = b.tree.columns[c]; var W = Ways.Of(OneC.id, C.way); float y0 = T + 127, iw = (cw - 46) / 3; bool shut = b.Shut(c); int made = 0, all = 0; foreach (var n in C.skills) if (!OneTree.IsStat(n.move)) { all++; if (b.Made(n.move)) made++; }
            Mx.Box(x, T + 66, cw, B - T - 216, new Color(.04f, .095f, .157f, .55f), 16); Mx.Card(x, T + 66, cw, 52, new Color(.07f, .16f, .243f, .95f)); Mx.CardRim(x, T + 66, cw, 52, Mx.Of(Mx.Gold, .6f)); Mx.Text(x + 16, T + 68, cw - 80, 28, C.way == 0 || W == null ? OnePlain.way : W.n, 20, Mx.Gold, TextAnchor.MiddleLeft, Mx.Bold);
            Mx.Text(x + 16, T + 93, cw - 80, 20, made == 0 ? "Not made yet" : made < all ? made + " of " + all + " are made" : C.way == 0 || W == null ? OnePlain.role : W.r, 14, made < all ? Mx.Rose : Mx.Soft, TextAnchor.MiddleLeft); Mx.Img("disc", x + cw - 54, T + 70, 44, 44); Mx.Num(x + cw - 54, T + 70, 44, 43, b.In(c).ToString(), 20, Mx.Cream);
            Func<OneTree.NodeD, Vector2> at = n => new Vector2(x + 42 + n.place * iw + iw / 2, y0 + n.row * rh + 4 + ns / 2);
            for (int r = 0; r < OneTree.Rules.rows.Length; r++)
            {
                if (!Array.Exists(C.skills, n => n.row == r)) continue; float y = y0 + r * rh; bool op = b.Open(c, r); int need = b.Needs(c, r); if (r > 0) Mx.Box(x + 10, y - 7, cw - 20, 1, Mx.Of(Mx.Gold, op ? .24f : .10f)); if (r == 0) { if (!shut) Mx.Text(x + 3, y + 14, 38, 20, "open", 12, Mx.Mint, TextAnchor.MiddleCenter); }
                else { Mx.Num(x + 5, y + 14, 34, 20, need.ToString(), 17, op ? Mx.Mint : Mx.Faint); Mx.Img(op ? "check" : "lock", x + 14, y + 37, 16, 16, op ? Mx.Mint : Mx.Faint); }
            }
            // arrows go straight down
            foreach (var n in C.skills)
            {
                if (string.IsNullOrEmpty(n.after)) continue; int q; var up = b.Node(n.after, out q); if (up == null) continue; var p = at(up); var d = at(n); bool lit = b.Rank(up.move) > 0, got = b.Rank(n.move) > 0; var k = got ? Mx.Of(Mx.Gold, .9f) : lit && !shut ? Mx.Of(Mx.Gold, .5f) : new Color(1, 1, 1, .18f); float y1 = p.y + ns / 2 + 25, y2 = d.y - ns / 2 - 6; // a stat buff stands in the way: around it
                bool round_ = Array.Exists(C.skills, z => OneTree.IsStat(z.move) && z.place == n.place && z.row > up.row && z.row < n.row); if (!round_) Mx.Box(d.x - 1.5f, y1, 3, y2 - y1, k); else { float sx = d.x - iw / 2 + 1, y3 = y2 - 5; Mx.Box(sx - 1.5f, y1, d.x - sx + 3, 3, k); Mx.Box(sx - 1.5f, y1 + 3, 3, y3 - y1 - 3, k); Mx.Box(sx - 1.5f, y3, d.x - sx + 3, 3, k); Mx.Box(d.x - 1.5f, y3 + 3, 3, y2 - y3 - 3, k); }
                Mx.Sign("down", d.x - 9, y2 - 11, 18, k);
            }
            foreach (var n in C.skills)
            {
                string m = n.move; int k = b.Rank(m), most = b.Most(m); bool made_ = most > 0, op = b.Why(m) == null || k > 0, on = oneSel == m; var c_ = at(n); float hw = Mathf.Min(iw, 110), q = ns / 2; bool over_ = Mx.Point(c_.x - hw / 2, c_.y - q - 2, hw, ns + 26); if (over_ && carry == "" && !OneTree.IsStat(m)) SkillClips.Over(OneC.id, m, OneName(m), c_, q, n.row < 3); q += 4 * Mx.Ease(c_.x, c_.y, on || over_); var st = OneTree.Stat(m); if (on && st != null) Mx.Img("ringglow", c_.x - q * 1.5f, c_.y - q * 1.5f, q * 3, q * 3, Mx.Gold); else if (on) Mx.Img("nodeglow", c_.x - q * 1.42f, c_.y - q * 1.42f, q * 2.84f, q * 2.84f, Mx.Gold); if (st != null) OneStat(st, c_.x, c_.y, q - 4, k > 0 ? 1 : op ? .72f : .42f); else Mx.Img("node", c_.x - q - 4, c_.y - q - 4, q * 2 + 8, q * 2 + 8, k > 0 ? Color.white : op ? new Color(.80f, .85f, .92f) : new Color(.47f, .53f, .63f)); float z = q + 6; if (st == null) Mx.Pic(OnePic(m), c_.x - z / 2, c_.y - z / 2, z, z, k > 0 ? Color.white : op ? new Color(.68f, .74f, .83f, .92f) : new Color(.40f, .45f, .54f, .7f), 8);
                bool lv_ = !TreePeek.On && !Grades.On /* GRADES */ && made_ && st == null && k > 0 && m != DoubleJump.Move; int ml_ = lv_ ? Mastery.Level(m) : 0; float bw = made_ && !lv_ ? 36 : 48, bx = c_.x + ns / 2 - 15 - (bw - 36) / 2, by = c_.y + ns / 2 - 17; Mx.Box(bx - 1, by - 1, bw + 2, 22, new Color(.03f, .07f, .12f), 8); Mx.Box(bx, by, bw, 20, !made_ ? new Color(.30f, .16f, .18f) : lv_ && ml_ < 100 ? new Color(.09f, .34f, .30f) : k >= most ? new Color(.59f, .39f, .12f) : k > 0 ? new Color(.09f, .34f, .30f) : new Color(.12f, .19f, .27f), 7); Mx.Num(bx, by - 1, bw, 20, lv_ ? "Lv " + ml_ : made_ ? k + "/" + most : "not yet", made_ ? 14 : 12, k > 0 || op ? Mx.Cream : Mx.Faint);
                if (k > 0) for (int i = 1; i < 4; i++) { int v = b.Rank(m, i), mx = b.Most(m, i); if (mx == 0) continue; float px = c_.x - q - 6, py = c_.y - 35 + i * 15; Mx.Img("pip", px - 7, py - 7, 14, 14, v >= mx ? Mx.Gold : v > 0 ? new Color(.35f, .67f, .59f) : new Color(.10f, .19f, .29f)); Mx.Img("piprim", px - 7, py - 7, 14, 14, v > 0 ? Mx.Cream : new Color(1, 1, 1, .35f)); }
                if (lv_ && Mastery.Waiting(Mastery.Of(m)) > 0) Mx.Img("pip", c_.x - ns / 2 - 6, c_.y + ns / 2 - 18, 20, 20, Mx.Of(Mx.Mint, .6f + .4f * Mx.Pulse())); if (st == null && !TreePeek.On) KeyRow(m, c_.x, c_.y - ns / 2 - 11, 20);
                Mx.Text(c_.x - iw / 2, c_.y + ns / 2 + 5, iw, 20, OneName(m), 15, on ? Mx.Gold : k > 0 ? Mx.Cream : op ? Mx.Soft : Mx.Faint, TextAnchor.MiddleCenter, k > 0 ? Mx.Bold : null); if (made_ && k > 0 && !TreePeek.On) MasteryMark(m, c_.x, c_.y + ns / 2 + 23, 62); /* MASTERY */ if (Floating && st == null && !TreePeek.On) Grab(c_.x - hw / 2, c_.y - ns / 2 - 2, hw, ns + 26, m, on ? () => OneMore(m, 0) : (Action)null); if (Mx.Hit(c_.x - hw / 2, c_.y - ns / 2 - 2, hw, ns + 26)) { if (on && (!Floating || st != null)) OneMore(m, 0); oneSel = m; } if (Back(c_.x - hw / 2, c_.y - ns / 2 - 2, hw, ns + 26)) { oneSel = m; OneLess(m, 0); }
            }
            if (shut) { float y = y0 + 2 * rh + 6; Mx.Box(x + 20, y, cw - 40, 82, new Color(.05f, .12f, .19f, .97f), 14); Mx.CardRim(x + 20, y, cw - 40, 82, Mx.Of(Mx.Gold, .7f)); Mx.Img("lock", x + 34, y + 27, 28, 28, Mx.Gold); Mx.Text(x + 74, y + 12, cw - 108, 28, "Still closed", 19, Mx.Gold, TextAnchor.MiddleLeft, Mx.Bold); Mx.Text(x + 74, y + 40, cw - 108, 26, OneTree.ByQuest ? "A quest at about level " + OneTree.OpensAt + " opens it" : "It opens at character level " + OneTree.OpensAt, 15, Mx.Soft, TextAnchor.MiddleLeft); }
        }
        // a round one: colour and sign say which stat
        static void OneStat(OneTree.StatD s, float x, float y, float r, float light) { Color c; if (!ColorUtility.TryParseHtmlString(s.color, out c)) c = Mx.Gold; Mx.Img("disc", x - r, y - r, r * 2, r * 2, new Color(light, light, light, 1)); float i = r * .84f; Mx.Img("discfill", x - i, y - i, i * 2, i * 2, new Color(c.r * light, c.g * light, c.b * light, 1)); float g = r * .54f; Mx.Sign(s.pic, x - g, y - g, g * 2, new Color(1, .97f, .88f, light)); }
        static string OneGives(OneTree.StatD s, float v) { return Pct(v) + " " + (OneC.res == "mana" && !string.IsNullOrEmpty(s.mana_say) ? s.mana_say : s.say); }
        // the page of a stat buff: what a rank gives, and what all of them give together
        static void OneStatSide(OneTree.Build b, OneTree.StatD s, string m, int c, float px, float pw)
        {
            var W = Ways.Of(OneC.id, b.tree.columns[c].way); int k = b.Rank(m), most = b.Most(m); Mx.Page(px, T, pw, B - T); bool slim = pw < 450; float x = px + (slim ? 26 : 34), w = pw - (x - px) * 2, Y = T + 26, i_ = slim ? 84 : 104; OneStat(s, x + i_ / 2, Y + i_ / 2, i_ / 2, 1); float tx = x + i_ + 16, tw = w - i_ - 16; Mx.Head(tx, Y - 4, tw, OneName(m), slim ? 24 : 28, Mx.Ink); Mx.Text(tx, Y + (slim ? 30 : 38), tw, 24, c == 0 || W == null ? OnePlain.way : W.n, 16, Mx.InkSoft, TextAnchor.MiddleLeft); Mx.Text(tx, Y + (slim ? 56 : 70), tw, 26, "Always on, needs no key", 17, Mx.Ink, TextAnchor.MiddleLeft, Mx.Bold); Y += i_ + 14;
            float th = Mathf.Min(80, Mx.Tall(s.t, 18, w)); Mx.Text(x, Y, w, th, s.t, 18, Mx.Ink, TextAnchor.UpperLeft, null, true); Y += th + 8; Mx.Section(x, Y, w, "Ranks", true, 18); Y += 33; float rw = (w - 16) / 3;
            for (int i = 0; i < 3 && i < most; i++) { bool got = k > i; float X = x + i * (rw + 8); Mx.Card(X, Y, rw, 52, got ? new Color(.93f, .74f, .38f, .62f) : new Color(.78f, .66f, .46f, .28f)); if (got) Mx.CardRim(X, Y, rw, 52, Mx.InkGold); Mx.Text(X + 6, Y + 4, rw - 12, 24, "Rank " + (i + 1), 17, Mx.Ink, TextAnchor.MiddleCenter, Mx.Bold); Mx.Text(X + 6, Y + 27, rw - 12, 20, Pct(s.each * (i + 1)), 15, Mx.InkSoft, TextAnchor.MiddleCenter); if (Mx.Hit(X, Y, rw, 52)) { if (k > i) OneLess(m, 0); else OneMore(m, 0); } if (Back(X, Y, rw, 52)) OneLess(m, 0); } Y += 58;
            string why = TreePeek.On && TreePeek.Level < 1 ? "Not played yet" : b.Why(m); Mx.Text(x, Y, w, 24, k > 0 ? "Now " + OneGives(s, s.each * k) : why ?? "Can be learned", 16, k > 0 || why == null ? Mx.InkGood : Mx.InkBad, TextAnchor.MiddleLeft, Mx.Bold); Y += 34;
            Mx.Section(x, Y, w, "All your stat buffs", true, 18); Y += 34; float low = B - 78; int n = 0; foreach (var q in OneTree.Rules.stats) { float g = b.Gives(q.k); if (g <= 0 || Y + 34 > low - 34) continue; n++; OneStat(q, x + 14, Y + 14, 14, 1); Mx.Text(x + 38, Y, w - 38, 28, OneGives(q, g), 17, q.k == s.k ? Mx.InkGold : Mx.Ink, TextAnchor.MiddleLeft, q.k == s.k ? Mx.Bold : null); Y += 34; } if (n == 0) Mx.Text(x, Y, w, 26, "None yet", 16, Mx.InkSoft, TextAnchor.MiddleLeft);
            Mx.Text(x, low - 28, w, 24, "They do not count in duels", 14, Mx.InkSoft, TextAnchor.MiddleCenter); if (TreePeek.On) return; if (Mx.Btn(x, low, (w - 10) / 2, 46, "Take one back", false, k > 0, 16, null, true)) OneLess(m, 0); if (Mx.Btn(x + (w + 10) / 2, low, (w - 10) / 2, 46, why == null ? k == 0 ? "Learn, 1 point" : "One more rank" : k >= most ? "All ranks taken" : "Locked", true, why == null, 16, null, true)) OneMore(m, 0);
        }
        static void OneKeys(OneTree.Build b, float X, float ww, bool slim)
        {
            float ky = B - 140, bw = slim ? 252 : 296, s = Mathf.Min(68, (ww - bw - 20 - 9 * 10) / 10); bool say = Time.unscaledTime < devSaidT && devSaid != ""; Mx.Text(X, ky - 1, say ? ww : 200, 28, say ? devSaid : "Your ten keys", 18, say ? Mx.Cream : Mx.Gold, TextAnchor.MiddleLeft, Mx.Bold); if (!say) { const float hw = 330; Mx.Line(X + 140, ky + 13, ww - 140 - hw - 12, Mx.Of(Mx.Gold, .75f)); Mx.Text(X + ww - hw, ky - 1, hw, 28, DevTree.UseLevel >= ZoneRules.TreeTop ? "You have every point there is" : Wield.On ? "Fight with this weapon to earn points" : "Fight with this class to earn points", 17, Mx.Soft, TextAnchor.MiddleRight); }
            for (int i = 0; i < 10; i++) { float x = X + i * (s + 10), y = ky + 36; bool bold = Combat.For(P); string k = bold ? Combat.At(P, i) : b.keys[i]; if (Mx.Slot(x, y, s, -1, k != "" && k == oneSel)) { OneKey(i); } if (k != "") Mx.Pic(DevTree.Pic(k), x + 7, y + 7, s - 14, s - 14, Color.white, 8); Mx.KeyCap(x - 5, y + s - 14, In.SlotKey[i], 22); }
            float bx = X + ww - bw; if (Mx.Btn(bx, ky + 34, bw, 40, Sure("All points back"), false, b.Spent > 0, 16) && Again("")) DevSay(DevTree.Nothing() ?? "All points are back"); if (Mx.Btn(bx, ky + 80, bw, 40, "Builds", oneShelf, true, 16)) { oneShelf = !oneShelf; shelfSel = oneSel; typing = null; }
        }
        // the page of the builds: save what lies in the tree now, take up one that was saved, or one that comes with the class
        static string OneSplit(OneTree.Build b, string say) { var n = new int[3]; foreach (var q in say.Split('|')[0].Split(' ')) { int c; if (b.Node(q.Split(':')[0], out c) != null && c < 3) n[c] += DevTree.Points(q); } var a = new List<string>(); for (int c = 0; c < 3 && c < b.tree.columns.Length; c++) if (n[c] > 0) { var W = Ways.Of(P.c.id, b.tree.columns[c].way); a.Add((b.tree.columns[c].way == 0 || W == null ? OnePlain.way : W.n) + " " + n[c]); } return string.Join(", ", a.ToArray()); }
        static bool OneBuild(float x, float y, float w, float h, string name, string sub, bool now) { bool o = Mx.Point(x, y, w, h); Mx.Card(x, y, w, h, now ? new Color(.93f, .74f, .38f, .62f) : new Color(.78f, .66f, .46f, o ? .50f : .28f)); if (now) Mx.CardRim(x, y, w, h, Mx.InkGold); Mx.Text(x + 14, y + 3, w - 28, 26, name, 18, Mx.Ink, TextAnchor.MiddleLeft, Mx.Bold); Mx.Text(x + 14, y + 27, w - 28, 20, sub, 14, Mx.InkSoft, TextAnchor.MiddleLeft); return Mx.Hit(x, y, w, h); }
        static void OneShelf(OneTree.Build b, float px, float pw)
        {
            Mx.Page(px, T, pw, B - T); bool slim = pw < 450; float x = px + (slim ? 26 : 34), w = pw - (x - px) * 2, Y = T + 22; Mx.Head(x, Y, w, "Builds", slim ? 26 : 30, Mx.Ink); Y += 46; Mx.Text(x, Y, w, 22, "Points and keys, for the " + P.c.name + " only", 15, Mx.InkSoft, TextAnchor.MiddleLeft); Y += 32;
            float sw = slim ? 104 : 124; Field("build", x, Y, w - sw - 10, ref oneCalled, 18, "Name it", true); bool over = DevTree.KeptAt(oneCalled) >= 0; if (Mx.Btn(x + w - sw, Y + 1, sw, 44, over ? "Save over" : "Save", true, true, 17, null, true)) { typing = null; string no = DevTree.SaveAs(ref oneCalled); DevSay(no ?? oneCalled + " is saved"); if (no == null) Sfx.Play("level", .3f); oneKill = -1; } Y += 58;
            var K = DevTree.Kept; string now = b.Say(); Mx.Section(x, Y, w, "Yours, " + K.Count + " of " + DevTree.Shelf, true, 18); Y += 32; if (K.Count == 0) { Mx.Text(x, Y, w, 48, "None yet. Spend your points, give it a name and press Save.", 16, Mx.InkSoft, TextAnchor.UpperLeft, null, true); Y += 54; }
            for (int i = 0; i < K.Count; i++)
            {
                var q = K[i]; bool sure = oneKill == i && Time.unscaledTime < oneKillT; float dw = sure ? 92 : 44; if (OneBuild(x, Y, w - dw - 6, 50, q.name, OneSplit(b, q.say), q.say == now)) { typing = null; oneKill = -1; int had = DevTree.Points(q.say); string no = DevTree.Load(q); if (no == null) { oneCalled = q.name; Sfx.Play("level", .3f); int lost = had - DevTree.Tree.Spent; no = lost > 0 ? q.name + ": " + lost + (lost == 1 ? " point does" : " points do") + " not fit any more" : q.name + ", ready to play"; } DevSay(no); return; }
                if (Mx.Btn(x + w - dw, Y + 5, dw, 40, sure ? "Delete?" : "x", sure, true, sure ? 15 : 18, null, true)) { if (sure) { DevSay(q.name + " is deleted"); DevTree.Unsave(i); oneKill = -1; return; } oneKill = i; oneKillT = Time.unscaledTime + 3; } Y += 55;
            }
            var P_ = b.tree.builds; if (P_ == null || P_.Length == 0) return; Y += 6; Mx.Section(x, Y, w, "Ready to play", true, 18); Y += 32; foreach (var d in P_) { if (OneBuild(x, Y, w, 50, d.name, OneSplit(b, d.picks), false)) { typing = null; oneKill = -1; string no = DevTree.Ready(d); if (no == null) { Sfx.Play("level", .3f); b = DevTree.Tree; no = d.name + (b.Left < 1 && b.level < 50 ? ", as far as your points reach" : ", ready to play"); } DevSay(no); return; } Y += 55; }
        }
        static ClassD OnePlain { get { string id = OneC.id; return Array.Find(DB.Classes, q => q.id == id) ?? P.c; } }
        static string Pct(float v) { return Mathf.RoundToInt(v * 100) + "%"; }
        // the upgrades of an ability of another class, with what brings each. Neither mastery is asked how far he is: both belong to the hero of now
        static void OnePeekSide(OneTree.Build b, SkillD S, string m, int k, float x, float Y, float w, float low)
        {
            int n = Mathf.Min(3, S.mods.Length); if (n > 0) { Mx.Section(x, Y, w, "Upgrades", true, 18); Y += 34; float h = Mathf.Clamp((low - 40 - Y) / n - 6, 40, 84); for (int i = 0; i < n && Y + h <= low - 34; i++, Y += h + 6) MasteryCard(x, Y, w, h, S.mods[i].n, S.mods[i].t, false, false, Grades.On ? "At " + Grades.Name(Grades.FirstUp + i) : "At skill level " + (i + 1) * 25); }
            string why = k > 0 ? "Learned" : TreePeek.Level < 1 ? "Not played yet" : b.Why(m) ?? "Can be learned"; Mx.Text(x, low, w, 46, why, 18, k > 0 ? Mx.InkGood : Mx.InkSoft, TextAnchor.MiddleCenter, Mx.Bold);
        }
        static void OneSide(OneTree.Build b, float px, float pw)
        {
            string m = oneSel; int c; var n = b.Node(m, out c); if (n == null) return; var u_ = OneTree.Stat(m); if (u_ != null) { OneStatSide(b, u_, m, c, px, pw); return; } var S = OneSkill(m); var W = Ways.Of(OneC.id, b.tree.columns[c].way); SkillD D = W != null && b.tree.columns[c].way > 0 ? Array.Find(W.skills, q => q.move == m) : null; int k = b.Rank(m); var now = S != null && k > 0 && !TreePeek.On ? b.Ranked(m, false) : null; float cost = S != null ? S.cost : D != null ? D.cost : 0, cd = S != null ? S.cd : D != null ? D.cd : 0; if (now != null) { var z_ = Mastery.Shown(S); cost *= z_.C; cd *= z_.T; }
            Mx.Page(px, T, pw, B - T); bool slim = pw < 450; float x = px + (slim ? 26 : 34), w = pw - (x - px) * 2, Y = T + 26, i_ = slim ? 84 : 104; Mx.Pic(OnePic(m), x, Y, i_, i_, S != null ? Color.white : new Color(.7f, .7f, .7f), 14); Mx.CardRim(x - 2, Y - 2, i_ + 4, i_ + 4, Mx.InkGold); if (!TreePeek.On) KeyRow(m, x + i_ / 2, Y + i_ - 18, 25); float tx = x + i_ + 16, tw = w - i_ - 16; Mx.Head(tx, Y - 4, tw, OneName(m), slim ? 24 : 28, Mx.Ink); Mx.Text(tx, Y + (slim ? 30 : 38), tw, 24, (c == 0 || W == null ? OnePlain.way : W.n) + (string.IsNullOrEmpty(n.after) ? "" : ", after " + OneName(n.after)), 16, Mx.InkSoft, TextAnchor.MiddleLeft);
            string res = OneC.res == "mana" ? "mana" : OneC.res == "drunk" ? "drink" : "energy"; float sy = Y + (slim ? 58 : 72); Mx.Sign("bolt", tx, sy, 22, Mx.InkGold); Mx.Text(tx + 25, sy - 2, tw * .45f - 25, 26, cost.ToString("0.#") + " " + res, 17, Mx.Ink, TextAnchor.MiddleLeft, Mx.Bold); Mx.Sign("clock", tx + tw * .47f, sy, 22, Mx.InkGold); Mx.Text(tx + tw * .47f + 25, sy - 2, tw * .53f - 25, 26, cd.ToString("0.#") + " seconds", 17, Mx.Ink, TextAnchor.MiddleLeft, Mx.Bold); Y += i_ + 14;
            string desc = S != null ? S.desc : D != null ? D.desc : ""; float th = Mathf.Min(118, Mx.Tall(desc, 18, w)); Mx.Text(x, Y, w, th, desc, 18, Mx.Ink, TextAnchor.UpperLeft, null, true); Y += th + 8;
            if (S == null) { Mx.Card(x, Y, w, 64, new Color(.72f, .40f, .34f, .30f)); Mx.Text(x + 16, Y + 6, w - 32, 28, "Not made yet", 20, Mx.InkBad, TextAnchor.MiddleLeft, Mx.Bold); Mx.Text(x + 16, Y + 34, w - 32, 24, "One can read it here, but not learn it.", 15, Mx.InkSoft, TextAnchor.MiddleLeft); return; }
            float low = B - 78; if (TreePeek.On) { OnePeekSide(b, S, m, k, x, Y, w, low); return; } MasteryPanel(S, x, Y, w, low - 6, k > 0); string why = b.Why(m); if (Mx.Btn(x, low, (w - 10) / 2, 46, "Take one back", false, k > 0, 16, null, true)) OneLess(m, 0); if (Mx.Btn(x + (w + 10) / 2, low, (w - 10) / 2, 46, why == null ? "Learn, 1 point" : k > 0 ? "Learned" : "Locked", true, why == null, 16, null, true)) OneMore(m, 0);
        }
    }

#if UNITY_EDITOR
    public static partial class Hud
    {
        /// what used to stand on the page itself: open and shut, who has an ability, and the looks of the Warlock
        static void DevOneTree(float X, ref float y, float ww)
        {
            var b = DevTree.Tree; if (b == null) return; Title(X, ref y, "Skill tree"); int f = DevTree.Force, q = Row(X, ref y, ww, new[] { "Columns as for players", "Shut, nothing is saved", "All three open" }, f + 1, 3); if (q >= 0) DevTree.Force = q - 1;
            int at = DevTree.UseLevel; float u = at; Slide(207, X, y, ww, "Weapon level", ref u, 1, ZoneRules.TreeTop, 1, v => v.ToString("0")); if ((int)u != at) DevTree.SetUse((int)u); y += 46; q = Row(X, ref y, ww, new[] { "1", "15", "30", "50", DevTree.Changed ? "Back to what it earned" : "As it earned it" }, DevTree.Changed ? -1 : 4, 5); if (q == 4) DevTree.Earned(); else if (q >= 0) DevTree.SetUse(new[] { 1, 15, 30, 50 }[q]);
            string m = Menus.TreeChosen; int on = DevTree.InGame(m); q = Row(X, ref y, ww, new[] { "Made anew from the old skills", on < 0 ? "Chosen skill: has no switch" : Menus.TreeCalled(m) + (on > 0 ? ": players have it" : ": not yet") }, on > 0 ? 1 : -1, 2); if (q == 0) { DevTree.Anew(); Note("The tree is made from the old skills", 1.8f); } if (q == 1 && on >= 0) DevTree.Switch(m, on == 0);
            if (Game.I.hero.c.id != WarlockWays.Cls) return; bool has = WarlockLook.Has(m); q = Row(X, ref y, ww, new[] { !has ? "Chosen skill: has one look" : WarlockLook.New(m) ? "Its new look" : "Its old look", WarlockWays.PetsOwn ? "Each pet its own way" : "Pets as before" }, WarlockWays.PetsOwn ? 1 : -1, 2); if (q == 0 && has) WarlockLook.Turn(m); if (q == 1) WarlockWays.PetsOwnTurn();
        }
    }
    public static partial class Menus { public static string TreeChosen { get { return oneSel; } } public static string TreeCalled(string m) { return OneName(m); } }
#endif
}
