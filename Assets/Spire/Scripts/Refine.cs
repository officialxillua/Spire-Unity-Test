// Refinement stones, the work of the smiths, and taking gear apart. The numbers are in RefineRules.cs.
// A piece of gear is one whole number (MenusData.cs); how fine it is stands in the same number, far above the rest (Gear.Plus). What draws a figure must not see it: Gear.Plain.
using System;
using System.Collections.Generic;
using UnityEngine;

namespace SpireTest
{
    public static class Refine
    {
        public const string Stone = "refstone"; static ItemD stone;
        /// the floor whose chances count. Later floors: say here which one the hero is on
        public static int Floor { get { return 1; } }
        public static ItemD Item(string k) { if (k != Stone) return null; if (stone == null) { var i = MD.Item("iron"); stone = new ItemD { k = Stone, n = "Refinement stone", t = "Red, and warm in the hand. A smith needs one for every try to make a piece of gear finer.", kind = "smith", v = 15, r = 2, ic = i != null ? i.ic : 0 }; } return stone; }

        // ---- at the smith ----
        public static int Chance(int code) { return RefineRules.Chance(Floor, Gear.Plus(code)); }
        public static bool Can(int code) { return Gear.Plus(code) < RefineRules.Most && Bag.Count(Stone) > 0; }
        /// at: a place one wears something in, or one in the bag. The stone is gone either way; the piece never gets worse. Says whether it worked
        public static bool Try(bool worn, int at)
        {
            var b = Bag.Me; var L = worn ? b.w : b.e; if (at < 0 || at >= L.Length || L[at] == 0 || !Can(L[at])) return false; int c = L[at], chance = Chance(c); if (!Bag.Take(Stone)) return false;
            bool good = UnityEngine.Random.value * 100 < chance; L = worn ? b.w : b.e; if (good) L[at] = Gear.With(c, Gear.Plus(c) + 1); Bag.Save(); Sfx.Play("metal", .8f); Sfx.Play(good ? "level" : "boom", good ? .7f : .3f); return good;
        }

        // ---- taking apart ----
        public static bool Breaks(int code) { int s = Gear.Place(code); return s >= 0 && s < 12 && s != 6; }
        /// the goods that come out of it
        public static List<KeyValuePair<string, int>> Goods(int code) { var o = new List<KeyValuePair<string, int>>(); foreach (var q in Gear.Recipe(Bag.Class, Gear.Plain(code)).i) { int n; var k = MD.Key(q, out n); o.Add(new KeyValuePair<string, int>(k, RefineRules.Back(n))); } return o; }
        public static string Says(int code) { var o = new List<string>(); foreach (var q in Goods(code)) o.Add(q.Value + " " + MD.Item(q.Key).n.ToLower()); return "Gives " + string.Join(", ", o.ToArray()) + ", and a " + Mathf.RoundToInt((float)RefineRules.FromGear * 100) + "% chance of a refinement stone."; }
        static int Piles(int n) { return (n + Bag.Stack - 1) / Bag.Stack; }
        /// one piece of the bag
        public static bool Break(int i)
        {
            var b = Bag.Me; if (i < 0 || i >= b.e.Length || !Breaks(b.e[i])) return false; int c = b.e[i]; var G = Goods(c); int room = Bag.Cap - Bag.Used + 1 - (Piles(Bag.Own(Stone) + 1) - Piles(Bag.Own(Stone))); foreach (var q in G) room -= Piles(Bag.Own(q.Key) + q.Value) - Piles(Bag.Own(q.Key)); if (room < 0) { Menus.Say("No room in your bag for what comes out of it"); return false; }
            b.e = Bag.Cut(b.e, i); foreach (var q in G) Bag.Put(q.Key, q.Value, true); bool luck = UnityEngine.Random.value < RefineRules.FromGear; if (luck) Bag.Put(Stone, 1, true); Bag.Save(); Sfx.Play("metal", .7f); if (luck) Sfx.Play("level", .5f); Menus.Say(luck ? "A refinement stone!" : "Taken apart"); return true;
        }

        // ---- in the save ----
        // Older versions of the game do not know refined gear and would trip over its number. In the save it lies apart, like the jewels (Jewel.Apart). w, e, c: what one really has
        public static void Apart(BagS b, int[] w, int[] e, int[] c)
        {
            b.rw = Array.ConvertAll(w, v => Gear.Plus(v)); b.re = Array.FindAll(e, v => Gear.Plus(v) > 0); b.rc = Array.FindAll(c, v => Gear.Plus(v) > 0); b.w = Gear.Plain(b.w); b.e = Gear.Plain(b.e); b.c = Gear.Plain(b.c); b.jw = Gear.Plain(b.jw); b.je = Gear.Plain(b.je); b.jc = Gear.Plain(b.jc);
        }
        public static void Together(BagS b)
        {
            if (b.w != null && b.rw != null) for (int i = 0; i < b.w.Length && i < b.rw.Length; i++) if (b.w[i] != 0 && b.rw[i] > 0) b.w[i] = Gear.With(b.w[i], b.rw[i]);
            Back(b.e, b.re); Back(b.c, b.rc); b.rw = b.re = b.rc = null;
        }
        static void Back(int[] L, int[] fine) { if (L == null || fine == null) return; foreach (int v in fine) { int i = Array.IndexOf(L, Gear.Plain(v)); if (i >= 0) L[i] = v; } }
    }

    // ---- the page at the counter ----
    public static partial class Menus
    {
        class Rough { public int code, at; public bool worn; } static string refSaid = ""; static float refT; static bool refGood; static int breakAt = -1; static float breakT;
        static List<Rough> Roughs() { var o = new List<Rough>(); var b = Bag.Me; for (int i = 0; i < b.w.Length; i++) if (b.w[i] != 0 && RefineRules.Takes(shop.k, Gear.Place(b.w[i]))) o.Add(new Rough { code = b.w[i], at = i, worn = true }); for (int i = 0; i < b.e.Length; i++) if (RefineRules.Takes(shop.k, Gear.Place(b.e[i]))) o.Add(new Rough { code = b.e[i], at = i }); return o; }
        // what one number of the piece becomes
        static void RefLine(float x, ref float y, float w, string n, string a, string b) { Mx.Text(x, y, w * .44f, 32, n, 18, Mx.InkSoft, TextAnchor.MiddleLeft); Mx.Text(x + w * .44f, y, w * .22f, 32, a, 20, Mx.Ink, TextAnchor.MiddleRight, Mx.Bold); Mx.Sign("up", x + w * .70f, y + 6, 20, Mx.InkGood); Mx.Text(x + w * .76f, y, w * .24f, 32, b, 20, Mx.InkGood, TextAnchor.MiddleRight, Mx.Bold); y += 34; }
        static void Refining(float x, float w, float X, float ww, float px, float pw)
        {
            var A = Roughs(); if (sel < 0 || sel >= A.Count) sel = 0; int have = Bag.Count(Refine.Stone); int cols = Mathf.Max(2, (int)(ww / 250)); float g = 12, cw = (ww - 14 - g * (cols - 1)) / cols, ch = 104, y0 = T + 88; int rows = (int)((B - y0 - 16 + g) / (ch + g)), all = (A.Count + cols - 1) / cols, t0 = Scroll(X, y0, ww + 4, rows * (ch + g) - g, rows, all);
            if (A.Count == 0) Mx.Empty(x, y0, w, B - y0 - 20, "Nothing to refine", shop.k == "weapon" ? "Bring a weapon or something for the other hand." : shop.k == "armour" ? "Bring armour, a necklace, a ring or earrings." : "Bring any piece of gear.");
            for (int j = 0; j < rows * cols; j++)
            {
                int k = t0 * cols + j; if (k >= A.Count) break; var q = A[k]; float xx = X + j % cols * (cw + g), y = y0 + j / cols * (ch + g); bool on = sel == k, o = Mx.Point(xx, y, cw, ch); float e = Mx.Ease(xx, y, o || on); int p = Gear.Plus(q.code); Mx.Card(xx, y, cw, ch, on ? Color.Lerp(Mx.Warm(Mx.Accent), Mx.Night2, .30f) : new Color(.11f, .23f, .34f, .65f + .35f * e)); Mx.CardRim(xx, y, cw, ch, on ? Mx.Gold : Mx.Of(Mx.Gold, .5f * e));
                Mx.Img("slot", xx + 8, y + 10, 84, 84); Mx.Img("slotrare", xx + 8, y + 10, 84, 84, Gear.RareC[Gear.Rarity(Id, q.code)]); Mx.Piece(Id, q.code, xx + 13, y + 15, 74); Mx.Text(xx + 104, y + 10, cw - 114, 50, Gear.Name(Id, q.code), 18, Mx.Cream, TextAnchor.UpperLeft, Mx.Bold, true); Mx.Text(xx + 104, y + ch - 38, cw - 116, 28, q.worn ? "Worn" : "", 16, Mx.Mint, TextAnchor.MiddleLeft); Mx.Text(xx + 104, y + ch - 38, cw - 116, 28, p >= RefineRules.Most ? "Finest" : Refine.Chance(q.code) + "%", 18, Mx.Gold, TextAnchor.MiddleRight, Mx.Bold); if (Mx.Hit(xx, y, cw, ch)) { sel = k; refSaid = ""; }
            }
            float x_ = px + 34, w_ = pw - 68, Y = T + 28; Mx.Page(px, T, pw, B - T); if (A.Count == 0) { Mx.Empty(px, T, pw, B - T, "Nothing chosen", "Choose something to make finer.", true); return; }
            var c = A[sel]; int was = Gear.Plus(c.code); PieceHead(x_, ref Y, w_, c.code, 0); if (was >= RefineRules.Most) { Mx.Section(x_, Y, w_, "Refined to +" + was, true); Y += 42; Mx.Text(x_, Y, w_, 60, "No smith can make it any finer.", 19, Mx.InkSoft, TextAnchor.UpperLeft, null, true); return; }
            int next = Gear.With(c.code, was + 1), chance = Refine.Chance(c.code); Mx.Section(x_, Y, w_, "From +" + was + " to +" + (was + 1), true); Y += 42; int s = Gear.Place(c.code); if (Jewel.Is(c.code)) { RefLine(x_, ref Y, w_, "Extra damage", "+" + Jewel.Flat(c.code).ToString("0.##"), "+" + Jewel.Flat(next).ToString("0.##")); RefLine(x_, ref Y, w_, "Attack speed", "+" + Jewel.Speed(c.code).ToString("0.##") + "%", "+" + Jewel.Speed(next).ToString("0.##") + "%"); } else if (s == 7) RefLine(x_, ref Y, w_, "Damage", "+" + Gear.Damage(Id, c.code) + "%", "+" + Gear.Damage(Id, next) + "%"); else RefLine(x_, ref Y, w_, "Armour", Gear.Armour(Id, c.code).ToString("0.#"), Gear.Armour(Id, next).ToString("0.#"));
            Y += 6; Mx.Text(x_, Y, w_ * .6f, 36, "Chance", 20, Mx.Ink, TextAnchor.MiddleLeft, Mx.Bold); Mx.Text(x_ + w_ * .5f, Y, w_ * .5f, 36, chance + "%", 28, chance >= 70 ? Mx.InkGood : chance >= 45 ? Mx.InkGold : Mx.InkBad, TextAnchor.MiddleRight, Mx.Bold); Y += 42; Mx.Img("slot", x_, Y, 52, 52); Mx.Item(Refine.Stone, x_ + 4, Y + 4, 44); Mx.Text(x_ + 64, Y, w_ - 160, 52, "Refinement stone", 19, Mx.Ink, TextAnchor.MiddleLeft); Mx.Text(x_ + w_ - 100, Y, 100, 52, have + " / 1", 20, have > 0 ? Mx.InkGood : Mx.InkBad, TextAnchor.MiddleRight, Mx.Bold); Y += 58;
            bool told = refSaid != "" && Time.unscaledTime - refT < 4; Mx.Text(x_, B - 142, w_, 48, told ? refSaid : "If it fails the stone is lost. Your gear stays as it is.", told ? 19 : 16, !told ? Mx.InkSoft : refGood ? Mx.InkGood : Mx.InkBad, TextAnchor.MiddleCenter, told ? Mx.Bold : null, true);
            if (Mx.Btn(x_, B - 88, w_, 58, have > 0 ? "Refine to +" + (was + 1) : "No refinement stone", true, have > 0, 22, have > 0 ? "hammer" : null)) { refGood = Refine.Try(c.worn, c.at); refT = Time.unscaledTime; refSaid = refGood ? "It worked! Now +" + (was + 1) : "It failed. Still +" + was; }
        }
        // in the bag: the second button under a piece of gear
        static void BreakButton(int i, int code, float x, float y, float w) { bool sure = breakAt == i * 4096 + (code & 4095) && Time.unscaledTime < breakT; string t = Refine.Says(code); Mx.Text(x - w - 16, y - 50, 2 * w + 16, 44, t, 15, Mx.InkSoft, TextAnchor.LowerLeft, null, true); if (!Mx.Btn(x, y, w, 56, sure ? "Press again" : "Dismantle", false, true, 20, null, true)) return; if (!sure) { breakAt = i * 4096 + (code & 4095); breakT = Time.unscaledTime + 3; return; } breakAt = -1; if (Refine.Break(i)) sel = 0; }
    }
}
