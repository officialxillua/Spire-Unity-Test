// The dye table at the tailor's: every outfit one owns (or looks at) on the left, the figure in the middle, its spots and the colours on the right. What is chosen is seen at once and kept with "Dye it".
// Dyes cost nothing, as before: only an outfit that is not yet one's own is paid for. The colours, the spots and what is kept: Dyes.cs.
using System;
using System.Collections.Generic;
using UnityEngine;

namespace SpireTest
{
    public static partial class Menus
    {
        class Robe { public string id, name; public int kind, code; public int[] w; public bool mine, crown; /* crown: only its headpiece is one's own */ }
        static readonly List<Robe> robes = new List<Robe>(); static string robe = ""; static int spot; static byte[] tint = new byte[Dyes.Kinds]; static bool changed; static float shine; static Dyes.Spots spots; static Robe on_; static BagS robesOf; static int[] robesW, robesE, robesC;

        // the button in the list of outfits that leads here
        static void DyeButton(float x, ref float y, float w)
        {
            string body, head; Dyes.Seen(Id, Suit.Set(Id, sel), out body, out head); var s = Dyes.Get(body, P.female); Mx.Section(x, y, w, "Dyes", true); y += 42; if (s == null) return; var c = Dyes.Kept(Bag.Me, body); float d = 30; for (int i = 0; i < s.kinds.Length; i++) Dab(x + i * (d + 5), y, d, c[s.kinds[i]] > 0 ? Dyes.Of(c[s.kinds[i]]) : s.made[i]);
            y += 42; if (Mx.Btn(x, y, w, 50, "Dye it, " + s.kinds.Length + " spots", false, true, 20, null, true)) { tab = 1; top = 0; robe = body; Gather(sel); Take(body); }
        }
        static void Dab(float x, float y, float d, Color c) { Mx.Img("pip", x, y, d, d, new Color(.35f, .22f, .16f)); Mx.Img("pip", x + d * .09f, y + d * .09f, d * .82f, d * .82f, c); }
        /// the old single dye of an outfit one owns stays with it when it is put on
        static int OldDye(int set) { foreach (var L in new[] { Bag.Me.w, Bag.Me.e, Bag.Me.c, SpireTest.Bank.Pieces(Id) }) foreach (int c in L) if (c != 0 && Gear.Same(c, Wield.Tag(Id, Gear.Code(1, set)))) return Gear.Dye(c) < 11 ? Gear.Dye(c) : 0; return 0; } // WEAPON

        // all outfits that can be dyed: what is worn first, then what lies in the bag and in the chest, and the one that is looked at
        static void Gather(int look = -1)
        {
            var b = Bag.Me; robes.Clear(); robesOf = b; robesW = b.w; robesE = b.e; robesC = b.c; var all = new List<int>(); foreach (var L in new[] { b.w, b.e, b.c, SpireTest.Bank.Pieces(Id) }) foreach (int c in L) if (c != 0 && Gear.Place(c) < 6) all.Add(c); var seen = new HashSet<int>(); if (look >= 0) all.Add(-1 - look);
            foreach (int c in all)
            {
                int k = c < 0 ? -1 - c : Gear.Kind(c); if (!seen.Add(k)) continue; var mine = all.FindAll(v => v > 0 && Gear.Kind(v) == k); bool own = c > 0, set = k < 20; var w = new int[6]; Array.Copy(Gear.Plain(b.w), w, 6); if (set) { var s = Suit.Set(Id, k); for (int i = 0; i < 6; i++) if (s[i] != 0 && (!own || mine.Exists(v => Gear.Place(v) == i))) w[i] = s[i]; } else foreach (int v in mine) w[Gear.Place(v)] = Gear.Plain(v) & ~15;
                string body, head; Dyes.Seen(Id, w, out body, out head); var only = new int[6]; { int f = mine.Count > 0 ? mine[0] : Gear.Code(1, k); foreach (int v in mine) if (Gear.Place(v) == 1) f = v; only[Gear.Place(f)] = Gear.Plain(f) & ~15; } string id, ih; Dyes.Seen(Id, only, out id, out ih); if (id == "") id = ih; else foreach (int v in only) if (v != 0) id = Gowns.One(Id, v); bool crown = !Mix.Holds(body, id); if (crown && id != head || robes.Exists(q => q.id == id)) continue; int show = Gear.Code(crown ? 0 : 1, k), named = mine.Find(v => Gear.Place(v) == (crown ? 0 : 1)); if (named == 0) named = mine.Count > 0 ? mine[0] : show; robes.Add(new Robe { id = id, kind = k, w = w, mine = own, crown = crown, code = named & ~15, name = set && !crown ? Wield.SetName(Id, k) : Gear.Name(Id, named) }); // WEAPON
            }
        }
        static void Take(string id)
        {
            on_ = robes.Find(q => q.id == id); if (on_ == null && robes.Count > 0) on_ = robes[0]; if (on_ == null) { spots = null; return; } robe = on_.id; spots = Dyes.Get(robe, P.female); tint = Dyes.Kept(Bag.Me, robe); changed = false; spot = 0; shine = 0;
            if (spots != null && !Dyes.Has(Bag.Me, robe)) { int k = -1; int d = OldDye(on_.kind); if (d > 0) foreach (int q in spots.kinds) { k++; if (spots.main[k]) tint[q] = (byte)d; } }
        }
        static bool Seen_(int i) { return on_ == null || !on_.crown || spots.crown[i]; }

        static void DyePage()
        {
            Counter(shop != null ? shop.n : "Thimble & Thread", "Every spot in a colour of its own. Dyeing costs nothing", "shirt"); var b = Bag.Me; if (robesOf != b || robesW != b.w || robesE != b.e || robesC != b.c || robes.Count == 0) { string keep = robe; int look = on_ != null && !on_.mine ? on_.kind : -1; Gather(look); if (on_ == null || !robes.Exists(q => q.id == keep)) Take(keep); else { on_ = robes.Find(q => q.id == keep); } }
            if (Mx.Btn(L, T, 420, 46, "Back to the outfits", false, true, 19)) { tab = 0; top = 0; sel = on_ != null && on_.kind < MD.Wear(Id).sets.Length ? on_.kind : 0; Shine(0); return; }
            float w = 420, y0 = T + 60; Mx.Plate(L, y0, w, B - y0); float X = L + 20, ww = w - 40, h = 78; int rows = Mathf.Max(1, (int)((B - y0 - 28) / (h + 8))), t0 = Scroll(X, y0 + 16, ww + 14, B - y0 - 32, rows, robes.Count); if (robes.Count == 0) Mx.Empty(L, y0, w, B - y0, "Nothing to dye", "Buy an outfit first.");
            for (int j = 0; j < rows && t0 + j < robes.Count; j++) { var r = robes[t0 + j]; float y = y0 + 16 + j * (h + 8); bool on = r == on_, o = Mx.Point(X, y, ww, h); float e = Mx.Ease(X, y, o || on); Mx.Card(X, y, ww, h, on ? Color.Lerp(Mx.Warm(Mx.Accent), Mx.Night2, .30f) : new Color(.11f, .23f, .34f, .65f + .35f * e)); Mx.CardRim(X, y, ww, h, on ? Mx.Gold : Mx.Of(Mx.Gold, .5f * e)); Mx.Img("slot", X + 6, y + 6, h - 12, h - 12); Mx.Piece(Id, r.code, X + 11, y + 11, h - 22); Mx.Text(X + h + 6, y + 8, ww - h - 16, 34, r.name, 20, Mx.Cream, TextAnchor.MiddleLeft, Mx.Bold); Mx.Text(X + h + 6, y + 40, ww - h - 16, 28, r.mine ? Dyes.Has(b, r.id) ? "Dyed" : "As it was made" : "Not yours yet", 16, r.mine ? Mx.Soft : Mx.Gold, TextAnchor.MiddleLeft); if (Mx.Hit(X, y, ww, h) && !on) Take(r.id); }
            float pw = 540, px = R - pw, x = px + 32, w_ = pw - 64, Y = T + 24; Mx.Page(px, T, pw, B - T); if (on_ == null || spots == null) { Mx.Empty(px, T, pw, B - T, "Choose an outfit", "Its spots are shown here.", true); Shine(0); return; }
            Suit.Try = Dyes.Tried(Id, on_.w, P.female, b, robe, tint); Mx.Head(x, Y, w_, on_.name, 28, Mx.Ink); Y += 46; Mx.Section(x, Y, w_, "Spots", true); Y += 38;
            // the spots, two beside each other. Q and E go from one to the next
            var S = new List<int>(); for (int i = 0; i < spots.kinds.Length; i++) if (Seen_(i)) S.Add(i); if (S.Count == 0) return; if (!S.Contains(spot)) spot = S[0]; if (MKeys.Down(MKey.Prev)) Pick_(S, -1); else if (MKeys.Down(MKey.Next)) Pick_(S, 1);
            float cw = (w_ - 12) / 2, ch = 44; for (int j = 0; j < S.Count; j++) { int i = S[j], c = tint[spots.kinds[i]]; float xx = x + j % 2 * (cw + 12), yy = Y + j / 2 * (ch + 6); bool on = i == spot, o = Mx.Point(xx, yy, cw, ch); float e = Mx.Ease(xx, yy, o || on); Mx.Card(xx, yy, cw, ch, on ? new Color(.86f, .70f, .42f, .95f) : new Color(1, .97f, .89f, .55f + .4f * e)); Mx.CardRim(xx, yy, cw, ch, Mx.Of(Mx.InkGold, on ? 1 : .35f + .5f * e)); Dab(xx + 8, yy + 7, 30, c > 0 ? Dyes.Of(c) : spots.made[i]); Mx.Text(xx + 46, yy, cw - 52, ch, Dyes.Spot[spots.kinds[i]], 18, Mx.Ink, TextAnchor.MiddleLeft, Mx.Bold); if (c > 0) Mx.Text(xx + 46, yy, cw - 58, ch, Dyes.Name(c), 15, Mx.InkSoft, TextAnchor.MiddleRight); if (Mx.Hit(xx, yy, cw, ch)) { spot = i; shine = 1; } }
            Y += (S.Count + 1) / 2 * (ch + 6) + 8; int kind = spots.kinds[spot], now = tint[kind]; string say = Dyes.Spot[kind] + ": " + (now > 0 ? Dyes.Name(now) : "as it was made"); float ty = Y; Y += 40;
            // the colours: as made, the cloth dyes, and below them the finishes of metal
            const int cols = 9; float d = Mathf.Min(46, (w_ - 8 * (cols - 1)) / cols), gx = (w_ - d) / (cols - 1), gy = d + 8; for (int c = 0; c <= Dyes.Count; c++) { int at = c < Dyes.Metals ? c : c - Dyes.Metals + 27; float xx = x + at % cols * gx, yy = Y + at / cols * gy; bool o = Mx.Point(xx, yy, d, d); float e = Mx.Ease(xx, yy, o || now == c); if (now == c) Mx.Img("star", xx - 10, yy - 10, d + 20, d + 20, new Color(.72f, .46f, .16f, .9f)); Dab(xx - 2 * e, yy - 2 * e, d + 4 * e, c == 0 ? spots.made[spot] : Dyes.Of(c)); if (c == 0) Mx.Sign("cross", xx + d * .32f, yy + d * .32f, d * .36f, Dyes_Dark(spots.made[spot]) ? Mx.Cream : Mx.Ink); else if (c >= Dyes.Metals) Mx.Img("glow", xx + d * .10f, yy + d * .04f, d * .5f, d * .5f, new Color(1, 1, 1, .85f)); if (o) say = c == 0 ? "As it was made" : Dyes.Name(c); if (Mx.Hit(xx, yy, d, d) && now != c) { tint[kind] = (byte)c; changed = true; shine = 0; } }
            Mx.Section(x, ty, w_, say, true); int cost = on_.mine ? 0 : Gear.Outfit(on_.kind); bool can = b.m >= cost, any = Array.Exists(tint, v => v > 0);
            if (Mx.Btn(x, B - 140, w_, 46, "Everything as it was made", false, any, 18, null, true)) { tint = new byte[Dyes.Kinds]; changed = true; shine = 0; }
            if (Mx.Btn(x, B - 84, w_, 56, on_.mine ? changed ? "Dye it" : "Nothing changed" : can ? "Buy, dye and wear for " + cost : "Needs " + (cost - b.m) + " more marks", true, on_.mine ? changed : can, 21) && (on_.mine || Bag.Pay(cost))) { bool was = on_.mine; string id = robe; int k = on_.kind; Dyes.Store(b, id, k, tint); if (!was) Bag.WearSet(k, Dyes.Main(id, P.female, tint), true); else Bag.Save(); Sfx.Play("level", .5f); Say(on_.name + (was ? any ? " is dyed" : " is as it was made" : " is yours")); int s = spot; robes.Clear(); on_ = null; Gather(); Take(id); spot = s; }
            shine = Mathf.MoveTowards(shine, 0, Time.unscaledDeltaTime * 1.1f); Shine(shine * (.55f + .45f * Mathf.Cos(shine * 14)));
            float l0 = L + w + 10; if (Mx.Over(l0, T, px - l0 - 10, B - T) && Mx.TakeClick()) holding = true; float mid = (L + w + px) / 2; Mx.Nine("plaque", mid - 210, B - 92, 420, 64, 60, 30, Color.white, 50, 26); Mx.Text(mid - 180, B - 93, 360, 64, changed ? "Not kept yet" : "This is how it looks now", 17, Mx.Soft, TextAnchor.MiddleCenter); Foot("Mouse", "drag to turn", "Q E", "next spot", "Wheel", "more outfits", "Esc", "leave the counter");
        }
        static bool Dyes_Dark(Color c) { return c.r * .3f + c.g * .59f + c.b * .11f < .5f; }
        static void Pick_(List<int> S, int by) { spot = S[(S.IndexOf(spot) + by + S.Count) % S.Count]; shine = 1; Sfx.Play("tick", .5f); }
        static void Shine(float k) { var r = P.rig; if (r != null && r.man != null) Dyes.Show(r.man, robe, spots == null ? -1 : spots.kinds[Mathf.Min(spot, spots.kinds.Length - 1)], k); }
    }
}
