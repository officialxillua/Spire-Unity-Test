// Food in rarities, in the game: what is found, what a dish becomes, and the page at the counter where one cooks. The rules and all numbers stand in FoodCore.cs.
// What counts as food follows from the recipes (menus.json): a dish is a recipe that makes "food", and what goes into it of the kinds "food" and "alch" can be found in rarities. A new dish needs no code.
using System;
using System.Collections.Generic;
using UnityEngine;

namespace SpireTest
{
    public static class Food
    {
        static HashSet<string> dishes, raw; static readonly FoodPlan plan = new FoodPlan();
        static void Load() { if (dishes != null) return; MD.Load(); var d = new HashSet<string>(); var w = new HashSet<string>(); foreach (var r in MD.F.recipes) { if (r.o[0] == '#' || MD.Item(r.o).kind != "food") continue; d.Add(r.o); foreach (var s in r.i) { int n; var k = MD.Key(s, out n); if (Counts(k)) w.Add(k); } } raw = w; dishes = d; }
        static bool Counts(string k) { var i = MD.Item(k); return i.kind == "food" || i.kind == "alch"; }
        public static bool Dish(string k) { Load(); return k != null && dishes.Contains(k); } public static bool Raw(string k) { Load(); return k != null && raw.Contains(k); }

        /// "meat~2" has no line in the table: made from the plain one, once. Null for what is no food (MD.Item)
        public static ItemD Make(string k)
        {
            if (!FoodCore.Marked(k)) return null; var p = MD.Item(FoodCore.Base(k)); if (p == null) return null; int up = FoodCore.Rare(k, p.r); int h = FoodCore.HealthOf(p.h, up, p.r), s = FoodCore.SecondsOf(p.s, up, p.r);
            string t = p.t.Replace("Gives back " + p.h + " health over " + p.s + " seconds", "Gives back " + h + " health over " + s + " seconds").Replace(Gear.Rare[p.r] + " fish.", Gear.Rare[up] + " fish.");
            return new ItemD { k = k, n = Named(p.n, up), t = t, kind = p.kind, v = FoodCore.PriceOf(p.v, up, p.r), b = 0, h = h, s = s, bf = p.bf, r = up, ic = p.ic };
        }
        static string Named(string n, int r) { return Gear.Rare[r] + " " + n.Substring(0, 1).ToLowerInvariant() + n.Substring(1); }

        /// something is found in the wild or on the hook: food gets its rarity here. Without room for a pile of its own it goes to the best pile below that has room, so that nothing is lost that would have fitted before
        public static int Find(string k, int n)
        {
            Fished = null; if (!Raw(k)) return Bag.Put(k, n, true); int low = MD.Item(k).r, r = Mathf.Max(low, FoodCore.Roll(UnityEngine.Random.value)); while (r > low && !Bag.Fits(FoodCore.Key(k, r, low), n)) r--; Fished = FoodCore.Key(k, r, low); return Bag.Put(Fished, n, true);
        }
        static string Fished; /// for the page of the angler: how good the one was that he just caught
        public static string Seen(string k) { return Fished != null && FoodCore.Base(Fished) == k ? Fished : k; }

        // ---- cooking ----
        /// which rarity is wanted: -1 the least that can be made, so that nobody uses up his best by accident
        public static int Want = -1;
        public static FoodPlan Plan(RecipeD r)
        {
            if (!plan.For(r)) { Want = -1; int n = r.i.Length; var k = new string[n]; var q = new int[n]; var low = new int[n]; var f = new bool[n]; for (int i = 0; i < n; i++) { k[i] = MD.Key(r.i[i], out q[i]); low[i] = MD.Item(k[i]).r; f[i] = Counts(k[i]); } plan.Set(r, k, q, low, f); } plan.Look(Bag.Me.k, Bag.Me.n); return plan;
        }
        /// what the dish at the counter becomes
        public static string Becomes(RecipeD r) { return FoodCore.Key(r.o, Mathf.Max(0, Plan(r).Choose(Want)), MD.Item(r.o).r); }
        /// Bag.Make, for a dish
        public static bool Cook(RecipeD r)
        {
            var b = Bag.Me; if (b.m < r.f) return false; var p = Plan(r); int to = p.Choose(Want); if (to < 0) return false; if (!p.Cook(ref b.k, ref b.n, to, FoodCore.Key(r.o, to, MD.Item(r.o).r), r.n, Bag.Stack, b.e.Length, Bag.Cap)) { Menus.Say("Your bag is full"); return false; }
            b.m -= r.f; Quests.Do("craft", r.o, r.n); Sfx.Play("metal", .8f); Bag.Save(); return true;
        }

        /// for trying it out (developer menu, Money): what a stew needs in every rarity, or a stew of every rarity
        public static void Try(bool done) { foreach (var k in done ? new[] { "stew" } : new[] { "meat", "game", "moonwort" }) for (int r = 0; r < FoodCore.Rares; r++) if (Bag.Put(FoodCore.Key(k, r), 1) < 1) return; Sfx.Play("pick", .5f); }
    }

    public static partial class Menus
    {
        static readonly Color noSlot = new Color(1, 1, 1, .35f);
        /// the lower half of the page at a counter, for a dish: how good it shall be, what it takes for that, and the button
        static void Cook_(RecipeD r, float x, float y, float w)
        {
            var p = Food.Plan(r); int to = p.Choose(Food.Want), low = MD.Item(r.o).r; Mx.Section(x, y, w, "How good shall it be?", true, 19); y += 36; float g = 10, s = Mathf.Min(66, (w - 4 * g) / 5);
            for (int i = 0; i < FoodCore.Rares; i++) { float X = x + i * (s + g); if (p.can[i]) { if (Mx.Slot(X, y, s, i, to == i)) Food.Want = i; Mx.Item(r.o, X + 6, y + 6, s - 12); } else { Mx.Img("slot", X, y, s, s, noSlot); Mx.Item(r.o, X + 6, y + 6, s - 12, .22f); } } y += s + 6;
            Mx.Text(x, y, w, 40, "The average of the food that goes in, rounded down. Only what you have enough for can be chosen.", 15, Mx.InkSoft, TextAnchor.UpperLeft, null, true); y += 44; Mx.Section(x, y, w, "Takes", true, 19); y += 36;
            for (int i = 0; i < p.kind.Length; i++)
            {
                string k = p.kind[i]; int all = 0, n = 0; for (int q = 0; q < FoodCore.Rares; q++) all += p.have[i, q]; float X = x, z = 48; var d = MD.Item(k); string say = "";
                if (to < 0) { Mx.Img("slot", X, y, z, z); Mx.Item(k, X + 4, y + 4, z - 8, all >= p.need[i] ? 1 : .5f); X += z + 6; }
                else for (int q = 0; q < FoodCore.Rares; q++) { int c = p.use[to, i, q]; if (c < 1) continue; if (p.food[i]) say += (say == "" ? "" : ", ") + (p.need[i] > 1 ? c + " " : "") + Gear.Rare[q].ToLowerInvariant(); for (int j = 0; j < c && n < 4; j++, n++) { Mx.Img("slot", X, y, z, z); if (q > 0) Mx.Img("slotrare", X, y, z, z, Gear.RareC[q]); Mx.Item(k, X + 4, y + 4, z - 8); X += z + 6; } }
                X += 6; Mx.Text(X, y, x + w - 92 - X, say == "" ? z : 28, d.n, 18, Mx.Ink, TextAnchor.MiddleLeft); if (say != "") Mx.Text(X, y + 25, x + w - 92 - X, 22, say, 15, Mx.InkSoft, TextAnchor.MiddleLeft); Mx.Text(x + w - 90, y, 90, z, all + " / " + p.need[i], 19, all >= p.need[i] ? Mx.InkGood : Mx.InkBad, TextAnchor.MiddleRight, Mx.Bold); y += 53;
            }
            bool can = to >= 0 && Bag.Me.m >= r.f; if (Mx.Btn(x, B - 88, w, 58, can ? "Cook it for " + r.f : to >= 0 ? "Needs " + (r.f - Bag.Me.m) + " more marks" : "Something is missing", true, can, 22, can ? "pot" : null)) { var n = MD.Item(FoodCore.Key(r.o, to, low)).n; if (Bag.Make(r)) Say(n + " is ready"); }
        }
    }
}
