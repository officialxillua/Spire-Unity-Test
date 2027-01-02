// The window of a bank: the account at the top, the bag on the left, the vault on the right, and between them a page about what was chosen. Click and use the buttons, press twice, or drag a thing over to the other side.
// It draws any Vault (Bank.cs): the bank of the account now, the bank of a guild later. Nothing in here decides anything; it only asks the vault.
using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

namespace SpireTest
{
    public static partial class Menus
    {
        // side 0 the bag, 1 the vault. of: the class it belongs to, "" for everybody
        class Thing { public int side, n, i, code; public string k, of = "", name; public bool Same(Thing o) { return o != null && side == o.side && k == o.k && code == o.code && of == o.of; } }
        static readonly string[] Sorts = { "kind", "name", "rarity" };
        static Vault vault; static Thing thing, dragged; static Vector2 dragAt; static bool dragOn; static float pressed = -9; static string sum = "100", seek = "", sureOf = ""; static int part = 1, sortBy, topBag, topVault; static float sureTill;

        static string Nr(long n) { return n.ToString("N0", CultureInfo.InvariantCulture); }
        static string ClassName(string id) { var c = Array.Find(DB.Classes, q => q.id == id); return c == null ? "another weapon" : c.name; }
        static string Digits(string s) { var b = new System.Text.StringBuilder(); foreach (char c in s ?? "") if (c >= '0' && c <= '9' && b.Length < 10) b.Append(c); return b.ToString(); }
        /// what is dear is asked for twice
        static bool Twice(string what) { if (sureOf == what && Time.unscaledTime < sureTill) { sureOf = ""; return true; } sureOf = what; sureTill = Time.unscaledTime + 3; return false; }
        static string Asks(string what, string s) { return sureOf == what && Time.unscaledTime < sureTill ? "Press again to buy" : s; }

        /// opened with the button in the bag: only to look at. At (MenusTown.cs), the counter itself, sets it back
        static bool bankLook; static void Bank() { if (bankLook) VaultWindow(BankSeen.I, "Your bank"); else VaultWindow(SpireTest.Bank.I, "The Tidemark Exchange"); }

        static void VaultWindow(Vault v, string head)
        {
            if (vault != v || sel < 0) { sel = 0; /* Open has cleared the page */ vault = v; thing = dragged = null; dragOn = false; seek = ""; topBag = topVault = 0; part = 1; sureOf = ""; }
            Counter(head, v.Line, "chest"); if (Showing && thing == null) { var s = Things(0); if (s.Count > 1) thing = s[1]; }
            Account(v, L, T, R - L);
            // one row for both sides: which kind, a word to look for, and the order
            float y = T + 114; int f = Mx.Chips(L, y, R - L - 520, Filters, tab, 46, false, 19); if (f >= 0) { tab = f; topBag = topVault = 0; } string was = seek; Field("seek", R - 500, y, 270, ref seek, 16, "Search"); if (was != seek) topBag = topVault = 0; if (Mx.Btn(R - 216, y, 216, 46, "Sorted by " + Sorts[sortBy], false, true, 18, "sort")) { sortBy = (sortBy + 1) % Sorts.Length; topBag = topVault = 0; }
            float y0 = y + 60, mw = 400, w = (R - L - mw - 48) / 2, cx = L + w + 24, rx = cx + mw + 24; var A = Things(0); var C = Things(1); Shelf(L, y0, w, B - y0, "Your bag", A, 0, Bag.Used, Bag.Cap, ref topBag); Shelf(rx, y0, w, B - y0, v.Name, C, 1, v.Used, v.Cap, ref topVault);
            Mx.Page(cx, y0, mw, B - y0); Chosen(v, cx + 30, y0 + 24, mw - 60); Room_(v, cx + 30, B - 152, mw - 60);
            // a thing in the hand
            if (dragged != null)
            {
                if (!dragOn && (Mx.Mouse - dragAt).magnitude > 12) dragOn = true; bool left = Mx.Over(L, y0, w, B - y0), right = Mx.Over(rx, y0, w, B - y0), goes = dragged.side == 0 ? right : left;
                if (Mx.Held) { if (dragOn) { if (goes) { float x = right ? rx : L; Mx.CardRim(x - 3, y0 - 3, w + 6, B - y0 + 6, Mx.Gold); } float s = 84; Draw_(dragged, Mx.Mouse.x - s / 2, Mx.Mouse.y - s / 2, s, .9f); } }
                else { var q = dragged; dragged = null; if (dragOn && goes) Move(v, q, q.n); dragOn = false; }
            }
            if (v is BankSeen) Foot("Click", "look at it", "Wheel", "more", "Esc", "close"); else Foot("Click", "choose", "Drag or press twice", "move it all", "Wheel", "more", "Esc", "leave the counter");
        }

        // ---- marks ----
        static void Account(Vault v, float x, float y, float w)
        {
            Mx.Plate(x, y, w, 100); long there = v.In.m, most = Math.Min(there, v.Most), purse = Bag.Me.m, hi = Math.Max(most, purse); Mx.Text(x + 30, y + 12, 200, 26, "On the account", 18, Mx.Soft); Mx.Coin(x + 28, y + 40, 44, Nr(there), 30, Mx.Gold); Mx.Text(x + 254, y + 12, 170, 26, "In your purse", 18, Mx.Soft); Mx.Coin(x + 252, y + 42, 38, Nr(purse), 24, Mx.Cream);
            float bw = 206, X = x + 440, r = x + w - 28, m = r - 2 * bw - 14 - 24 - X, fw = Mathf.Min(190, m * .36f), g = 10, qw = (m - fw - 3 * g) / 3; if (typing == "sum") field = Digits(field); Field("sum", X, y + 8, fw, ref sum, 10, "How many"); if (typing == "sum") sum = field;
            if (Mx.Btn(X + fw + g, y + 8, qw, 46, "100", false, true, 19)) Sum("100"); if (Mx.Btn(X + fw + 2 * g + qw, y + 8, qw, 46, "1,000", false, true, 19)) Sum("1000"); if (Mx.Btn(X + fw + 3 * g + 2 * qw, y + 8, qw, 46, "All", sum == "all", true, 19)) Sum("all");
            bool all = sum == "all"; long n; long.TryParse(sum, out n); if (hi > 0) { float s = all ? hi : Mathf.Min(n, hi), step = hi <= 200 ? 1 : hi <= 5000 ? 10 : hi <= 100000 ? 100 : 1000; if (Mx.Slide(871, X + 12, y + 57, m - 24, ref s, 0, hi, step)) { Sum(s >= hi ? hi.ToString() : ((long)Mathf.Max(0, s)).ToString()); long.TryParse(sum, out n); all = false; } }
            long pay = all ? purse : n, draw = all ? most : n; bool open = v.Shut == null, a = open && pay > 0 && pay <= purse, b = open && draw > 0 && draw <= most;
            if (Mx.Btn(r - 2 * bw - 14, y + 21, bw, 58, a ? "Pay in " + Nr(pay) : "Pay in", true, a, 21)) { if (v.Pay(pay)) Say(Nr(pay) + " marks paid in"); } if (Mx.Btn(r - bw, y + 21, bw, 58, b ? "Take out " + Nr(draw) : "Take out", false, b, 21)) { if (v.Draw(draw)) Say(Nr(draw) + " marks taken out"); }
        }
        static void Sum(string s) { sum = s; if (typing == "sum") typing = null; }

        // ---- the two shelves ----
        static List<Thing> Things(int side)
        {
            var o = new List<Thing>(); var b = Bag.Me; string look = seek.Trim(); string[] K; int[] N;
            if (side == 0) { K = b.k; N = b.n; if (tab < 2) for (int i = 0; i < b.e.Length; i++) o.Add(new Thing { i = i, n = 1, code = b.e[i], of = Vault.Whose(Id, b.e[i]), name = Gear.Name(Id, b.e[i]) }); }
            else { var v = vault.In; K = v.k; N = v.n; if (tab < 2) for (int i = 0; i < v.e.Length; i++) { string of = i < v.o.Length ? v.o[i] : ""; o.Add(new Thing { side = 1, i = i, n = 1, code = v.e[i], of = of, name = Gear.Name(of == "" ? Id : of, v.e[i]) }); } }
            if (tab != 1) for (int i = 0; i < K.Length; i++) { var d = MD.Item(K[i]); if (tab == 0 || d != null && In_(d.kind, K[i], tab)) o.Add(new Thing { side = side, i = i, k = K[i], n = N[i], name = d == null ? K[i] : d.n }); }
            if (look != "") o.RemoveAll(q => q.name.IndexOf(look, StringComparison.OrdinalIgnoreCase) < 0);
            o.Sort((p, q) => { int d = sortBy == 2 ? Rare_(q) - Rare_(p) : sortBy == 0 ? Order(p) - Order(q) : 0; if (d == 0) d = string.Compare(p.name, q.name, StringComparison.OrdinalIgnoreCase); if (d == 0) d = p.code - q.code; return d != 0 ? d : p.i - q.i; }); return o;
        }
        static int Rare_(Thing t) { if (t.k == null) return Gear.Rarity(t.of == "" ? Id : t.of, t.code); var d = MD.Item(t.k); return d == null ? 0 : d.r; }
        static int Order(Thing t) { if (t.k == null) return Gear.Place(t.code); var d = MD.Item(t.k); return 20 + (d == null ? 9 : Mathf.Max(0, Array.IndexOf(KindRow, d.kind))); } static readonly string[] KindRow = { "food", "alch", "smith", "hide", "cloth", "bait" };
        static void Draw_(Thing t, float x, float y, float s, float a = 1) { if (t.k != null) Mx.Item(t.k, x + 6, y + 6, s - 12, a); else Mx.Piece(t.of == "" ? Id : t.of, t.code, x + 5, y + 5, s - 10, a); }
        static void Shelf(float x, float y, float w, float h, string head, List<Thing> A, int side, int used, int cap, ref int from)
        {
            Mx.Plate(x, y, w, h); bool full = used >= cap; Mx.Head(x + 28, y + 16, w - 230, head, 26, Mx.Cream); Mx.Text(x + w - 200, y + 16, 172, 38, used + " of " + cap + " places", 18, full ? Mx.Rose : Mx.Soft, TextAnchor.MiddleRight, Mx.Bold); Mx.Bar(x + 28, y + 58, w - 56, 10, cap > 0 ? used / (float)cap : 1, full ? Mx.Rose : Mx.Lit(Mx.Accent));
            float g = 10, X = x + 28, ww = w - 72, y0 = y + 82; int cols = Mathf.Max(4, (int)((ww + g) / 104)); float s = (ww + g) / cols - g; int rows = Mathf.Max(1, (int)((h - 98 + g) / (s + g))), free = tab == 0 && seek.Trim() == "" ? Mathf.Max(0, cap - used) : 0, lines = (A.Count + free + cols - 1) / cols; int keep = top; top = from; int t0 = Scroll(X, y0, ww + 18, rows * (s + g) - g, rows, lines); from = top; top = keep;
            if (A.Count == 0 && free == 0) { Mx.Empty(x, y0, w, h - 100, "Nothing here", seek.Trim() != "" ? "No thing with \"" + seek.Trim() + "\" in its name." : "Nothing of this kind."); return; }
            for (int j = 0; j < rows * cols; j++)
            {
                int i = t0 * cols + j; float xx = X + j % cols * (s + g), yy = y0 + j / cols * (s + g); if (i >= A.Count) { if (i < A.Count + free) Mx.Img("slot", xx, yy, s, s, Mx.Of(Color.white, .5f)); continue; }
                var t = A[i]; bool on = t.Same(thing), mine = t.k != null || Gear.Fits(Id, t.code) && Vault.May(Id, t.of); int r = t.k != null && Rare_(t) == 0 ? -1 : Rare_(t); if (Mx.Click && !Mx.Keys && Mx.Over(xx, yy, s, s)) { dragged = t; dragAt = Mx.Mouse; dragOn = false; }
                bool hit = Mx.Slot(xx, yy, s, r, on); Draw_(t, xx, yy, s, mine ? 1 : .5f); if (t.n > 1) Mx.Ring(xx, yy + s - 32, s - 9, 28, Nr(t.n), 19, Mx.Cream, TextAnchor.MiddleRight); if (!mine) Mx.Img("lock", xx + s - 30, yy + s - 32, 20, 20, Mx.Rose);
                if (hit) { if (on && Time.unscaledTime - pressed < .4f) { dragged = null; pressed = -9; Move(vault, t, t.n); } else { if (!on) part = t.n; thing = t; pressed = Time.unscaledTime; } }
            }
        }
        /// from one side to the other. The list may be older than the bag, so it is looked up again
        static void Move(Vault v, Thing t, int n)
        {
            if (v.Shut != null) { Say(v.Shut); return; } if (t.k != null) { int got = t.side == 0 ? v.Put(t.k, n) : v.Take(t.k, n); if (got > 0) { if (got < n) Say("Only " + Nr(got) + " of " + Nr(n) + " had room"); part = 1; } return; }
            if (t.side == 0) { var e = Bag.Me.e; int i = t.i < e.Length && e[t.i] == t.code ? t.i : Array.IndexOf(e, t.code); if (i >= 0 && v.Put(i)) thing = null; } else if (v.Take(t.code, t.of)) thing = null;
        }

        // ---- the page in the middle ----
        static void Chosen(Vault v, float x, float y, float w)
        {
            if (thing != null) { var now = thing.side == 0 ? Bag.Me.k : v.In.k; if (thing.k != null) { int i = Array.IndexOf(now, thing.k); if (i < 0) thing = null; else thing.n = (thing.side == 0 ? Bag.Me.n : v.In.n)[i]; } else if (Array.IndexOf(thing.side == 0 ? Bag.Me.e : v.In.e, thing.code) < 0) thing = null; }
            if (thing == null) { Mx.Img("lantern", x + w / 2 - 50, y + 20, 100, 150); Mx.Text(x, y + 186, w, 120, v is BankSeen ? v.Shut + "." : "Choose something on either side, or drag it across. All your characters share what lies here.", 19, Mx.InkSoft, TextAnchor.UpperCenter, null, true); return; }
            var t = thing; bool open = v.Shut == null, put = t.side == 0; float yb = B - 218;
            if (t.k == null)
            {
                bool may = Vault.May(Id, t.of), fits = Gear.Fits(Id, t.code); if (may) PieceHead(x, ref y, w, t.code, fits ? Bag.Me.w[Gear.Place(t.code)] : 0);
                else { int r = Rare_(t), pl = Gear.Place(t.code); Mx.Text(x, y, w, 40, t.name, 27, Mx.Ink, TextAnchor.MiddleLeft, Mx.Bold); y += 42; Mx.Text(x, y, w, 26, Gear.Rare[r] + " " + Gear.Places[pl].ToLower() + ", from level " + Gear.Level(t.of, t.code), 17, Mx.InkSoft, TextAnchor.MiddleLeft, Mx.Bold); y += 34; Mx.Img("slot", x, y, 150, 150); Mx.Img("slotrare", x, y, 150, 150, Gear.RareC[r]); Mx.Piece(t.of, t.code, x + 10, y + 10, 130); y += 164; }
                if (!may || !fits) { string who = ClassName(may ? For(t.code) : t.of); Mx.Text(x, y, w, 52, "Made for the " + who + "." + (may ? "" : " Play that character to take it out."), 18, Mx.InkBad, TextAnchor.UpperLeft, Mx.Bold, true); }
                if (Mx.Btn(x, yb, w, 54, put ? "Put it in" : may ? "Take it out" : "For the " + ClassName(t.of), true, open && may, 21)) Move(v, t, 1); return;
            }
            int inBag = Bag.Own(t.k) /* FOOD */, there = v.Count(t.k), room = put ? v.Fits(t.k) : Vault.BagFits(t.k), most = Mathf.Min(t.n, room); var d = MD.Item(t.k); if (d != null) ItemHead(x, ref y, w, d, inBag + there); else { Mx.Text(x, y, w, 40, t.k, 27, Mx.Ink, TextAnchor.MiddleLeft, Mx.Bold); y += 50; }
            y = Mathf.Min(y, yb - 84); Mx.Text(x, y, w, 26, "In your bag " + Nr(inBag) + ", in the bank " + Nr(there), 17, Mx.Ink, TextAnchor.MiddleLeft, Mx.Bold); y += 34; part = Mathf.Clamp(part, 1, Mathf.Max(1, most));
            if (most > 1) { if (Mx.Mini(x, y, 40, "minus", part > 1, true)) part--; float q = part; if (Mx.Slide(872, x + 60, y + 2, w - 200, ref q, 1, most, 1, true)) part = Mathf.Clamp(Mathf.RoundToInt(q), 1, most); if (Mx.Mini(x + w - 124, y, 40, "plus", part < most, true)) part++; Mx.Text(x + w - 76, y, 76, 40, Nr(part), 24, Mx.Ink, TextAnchor.MiddleRight, Mx.Bold); }
            else if (most < 1) Mx.Text(x, y, w, 40, put ? "The bank is full" : "Your bag is full", 18, Mx.InkBad, TextAnchor.MiddleLeft, Mx.Bold);
            float bw = (w - 12) / 2; if (Mx.Btn(x, yb, bw, 54, (put ? "Put in " : "Take ") + Nr(part), true, open && most > 0, 20)) Move(v, t, part); if (Mx.Btn(x + bw + 12, yb, bw, 54, most < t.n && most > 0 ? "What fits, " + Nr(most) : "All " + Nr(t.n), false, open && most > 0, 20, null, true)) Move(v, t, most);
        }
        // the class a weapon of the Spire was made for
        static string For(int code) { foreach (var c in DB.Classes) if (Gear.Fits(c.id, code)) return c.id; return ""; }
        static void Room_(Vault v, float x, float y, float w)
        {
            Mx.Section(x, y, w, "More room", true); y += 38; float h = 46; int p = v.NextPrice; if (p > 0) { if (Mx.Btn(x, y, w, h, Asks("vault", v.NextRoom + " places here, " + Nr(p)), false, v.Shut == null && Math.Max(v.In.m, (long)Bag.Me.m) >= p, 18, "chest", true) && Twice("vault") && v.Grow()) Say(v.NextRoom + " more places in the bank"); } else Mx.Text(x, y, w, h, "The bank has no more room to sell.", 17, Mx.InkSoft, TextAnchor.MiddleLeft); y += h + 8;
            var b = Bag.Me; if (b.z < Gear.MoreBag.Length) { int c = Gear.MoreBag[b.z]; if (Mx.Btn(x, y, w, h, Asks("bag", Bag.More + " places in your bag, " + Nr(c)), false, b.m >= c && !(v is BankSeen), 18, "bag", true) && Twice("bag")) Bag.BiggerBag(); } else Mx.Text(x, y, w, h, "Your bag is as large as they come.", 17, Mx.InkSoft, TextAnchor.MiddleLeft);
        }
    }
}
