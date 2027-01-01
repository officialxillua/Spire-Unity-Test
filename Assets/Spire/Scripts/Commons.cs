// What all characters of an account have together (Owen, 29 December): the houses with everything in them, the shops in them, the furniture in the store, and the animals from the nests. Marks, bags, armour, horses and quests stay with each character.
// It lies under one key of its own, Who.P + "spire.unity.home", and goes to the server with the rest (Cloud.cs). The bag of whoever is played carries a copy, so that an older version of the game still finds its houses.
// The first time everything that the characters have is brought together. Nothing gets lost: if two of them own the same house, the fuller one stays, the furniture of the other goes into the store, its goods and its till into the shop that stays, and its whole price is paid back. The same when an update takes a house away: the whole price, the till, the goods and the furniture come back (Owen: a full refund). How it was before lies under "spire.unity.home.before".
using System;
using System.Collections.Generic;
using UnityEngine;

namespace SpireTest
{
    public static class Commons
    {
        // who: the characters whose own things are in here already. ever: those who have been brought at least once
        [Serializable] public class CommonS { public int v = 1; public long t; public bool whelp; public string[] who = new string[0], ever = new string[0]; public HouseS[] hs = new HouseS[0]; public PetS[] pt = new PetS[0]; public int[] furn = new int[0]; }
        [Serializable] class BeforeS { public string[] cls = new string[0], bag = new string[0]; }
        static string Key { get { return Who.P + "spire.unity.home"; } }
        static CommonS now; static BagS whose; static string wrote = ""; /* a class without a hero (dev mode) sees all of it and changes nothing */ static bool may;
        /// the whelp of "Do not untie" has moved in: a Warlock of this account has done the quest. From then on he lives with all of them, for good
        public static bool Whelp { get { return now != null && now.whelp; } }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] public static void Forget() { now = null; whose = null; wrote = ""; may = false; }

        static CommonS Read() { var s = PlayerPrefs.GetString(Key, ""); if (s == "") return null; try { var c = JsonUtility.FromJson<CommonS>(s); if (c == null) return null; c.hs = c.hs ?? new HouseS[0]; c.pt = c.pt ?? new PetS[0]; c.furn = c.furn ?? new int[0]; c.who = c.who ?? new string[0]; c.ever = c.ever ?? new string[0]; return c; } catch (Exception) { return null; } }
        static bool Any(Array a) { return a != null && a.Length > 0; }

        /// a hero comes on the stage (Bag.Load): what all have together is his
        public static void Join(BagS b, string cls)
        {
            Forget(); if (In.Robot || Who.Between || Menus.Showing) return; bool has = Heroes.Has(cls); var c = Read(); if (c == null && !has) return; int back = 0; bool changed = false;
            if (c == null) { c = new CommonS(); if (PlayerPrefs.HasKey(Key + ".before")) c.ever = Array.ConvertAll(DB.Classes, q => q.id); /* it was lost: the copies in the bags count once, and nobody is paid again */ else Keep(); foreach (var q in Newest(b, cls)) Bring(c, q.Value, q.Key, ref back); changed = true; }
            else if (has && Array.IndexOf(c.who, cls) < 0) { Bring(c, b, cls, ref back, true); changed = true; }
            if (!c.whelp && cls != "warlock" && ClassQuests.Whelped) { c.whelp = true; changed = true; }
            var goods = new List<string>(); if (has && Gone(c, goods, ref back)) changed = true; int till = 0; var lost = has ? Lapsed(c, goods, ref till, ref changed) : ""; if (lost != "") changed = true; if (has) foreach (var h in c.hs) if (HomeFee.Set(h, Home.Now)) changed = true; var moved = Rebuilt(c); if (moved != "") changed = true; now = c; whose = b; may = has; b.hs = c.hs; b.pt = c.pt; b.furn = c.furn; if (back > 0) { b.m += back; Menus.Say(back + " marks came back for a house that is no longer yours"); }
            if (moved != "") Menus.Say(moved + (moved.Contains(" and ") ? " were" : " was") + " rebuilt. Your furniture waits in your store");
            if (lost != "") { b.m += till; Menus.Say(lost + (lost.Contains(" and ") ? " were" : " was") + " not paid for three months and " + (lost.Contains(" and ") ? "are" : "is") + " no longer yours. Your furniture waits in your store"); } if (has) foreach (var h in c.hs) { var w = HomeFee.Word(h, Home.Now); if (w != "") Menus.Say(w); }
            foreach (var g in goods) { string k; int n, m; Home.Good(g, out k, out n, out m); int got = Bag.Put(k, n); var it = MD.Item(k); if (got < n && it != null) b.m += (n - got) * Mathf.Max(1, it.v); }
            if (changed && has) Bag.Save();
        }
        /// whenever the bag of the hero on the stage is written (Bag.Save)
        public static void Save(BagS b, string cls)
        {
            if (now == null || !may || !ReferenceEquals(b, whose)) return; now.hs = b.hs; now.pt = b.pt; now.furn = b.furn; if (!now.whelp && cls == "warlock" && ClassQuests.Whelped) now.whelp = true;
            string s = JsonUtility.ToJson(now); if (s == wrote) return; now.t = DateTimeOffset.UtcNow.ToUnixTimeSeconds(); wrote = JsonUtility.ToJson(now); PlayerPrefs.SetString(Key, wrote);
        }
        /// a hero came over from the browser game with things of his own: they are brought in when he is played next
        public static void Out(string cls) { var c = Read(); if (c == null) return; int i = Array.IndexOf(c.who, cls); if (i < 0) return; c.who = Bag.Cut(c.who, i); PlayerPrefs.SetString(Key, JsonUtility.ToJson(c)); }

        // houses that this version of the game no longer has
        static bool Gone(CommonS c, List<string> goods, ref int back)
        {
            if (Home.Far.Length == 0) return false; /* the list of the towns could not be read: then nothing is judged */ bool any = false; for (int i = c.hs.Length - 1; i >= 0; i--)
            {
                var h = c.hs[i]; var l = Home.LotOf(h.d); if (l == null) { /* the house has grown into a larger one: it stays his, for what he paid, and his furniture goes into the store (Rebuilt) */ var g = Array.Find(Home.Lots, q => q.from > 0 && q.from == h.d); if (g != null && !Array.Exists(c.hs, q => q.d == g.room)) { if (h.paid <= 0) h.paid = g.Old; h.d = g.room; h.v = 0; l = g; any = true; } } if (l != null) { if (h.paid <= 0) { h.paid = l.Old; any = true; } continue; }
                foreach (var s in h.L ?? new string[0]) { var p = Home.Read(s); if (p != null) c.furn = Bag.Add(c.furn, 1000 + p.k); } if (h.goods != null) goods.AddRange(h.goods); int paid = h.paid > 0 ? h.paid : Home.Lots[0].Old; back += paid + h.till; /* and the months paid ahead, a fifth of the price each */ if (h.pu > Home.Now) back += (int)(Math.Min(h.pu - Home.Now, HomeFee.Ahead * HomeFee.Month) * .2 * paid / HomeFee.Month); c.hs = Bag.Cut(c.hs, i); any = true;
            }
            return any;
        }
        // houses that were not paid for three months (HomeFee.cs): no refund. What stood in them, the goods and the till stay with the player. How the house was lies under ".lost", should a clock have been wrong
        static string Lapsed(CommonS c, List<string> goods, ref int till, ref bool changed)
        {
            string s = ""; for (int i = c.hs.Length - 1; i >= 0; i--)
            {
                var h = c.hs[i]; var l = Home.LotOf(h.d); if (l == null || !HomeFee.Lost(h, Home.Now, ref changed)) continue; PlayerPrefs.SetString(Key + ".lost", PlayerPrefs.GetString(Key + ".lost", "") + JsonUtility.ToJson(h) + "\n");
                foreach (var q in h.L ?? new string[0]) { var p = Home.Read(q); if (p != null) c.furn = Bag.Add(c.furn, 1000 + p.k); } if (h.goods != null) goods.AddRange(h.goods); till += h.till; c.hs = Bag.Cut(c.hs, i); s = s == "" ? l.n : s + " and " + l.n;
            }
            return s;
        }
        // a house whose room was built anew: what stood in the old one goes into the store, once. The shop in it keeps its goods, its till and its sign; the kept plans were made for other walls and go. Says which house it was
        static string Rebuilt(CommonS c)
        {
            string s = ""; foreach (var h in c.hs)
            {
                var l = Home.LotOf(h.d); if (l == null || h.v >= l.ed) continue; h.v = l.ed; var o = new List<string>(); bool any = Any(h.L);
                foreach (var q in h.L ?? new string[0]) { var p = Home.Read(q); if (p != null) c.furn = Bag.Add(c.furn, 1000 + p.k); else o.Add(q); } h.L = o.ToArray(); h.plans = new string[3]; if (any) s = s == "" ? l.n : s + " and " + l.n;
            }
            return s;
        }
        // as it was, once
        static void Keep() { string k = Key + ".before"; var o = new BeforeS(); foreach (var q in DB.Classes) { var s = PlayerPrefs.GetString(Who.P + "spire.unity." + q.id + ".bag", ""); if (s == "") continue; o.cls = Bag.Add(o.cls, q.id); o.bag = Bag.Add(o.bag, s); } PlayerPrefs.SetString(k, JsonUtility.ToJson(o)); }

        // all bags, the one written last first: a bag is written only when its hero is played, so the others may hold an older state of the same houses
        static List<KeyValuePair<string, BagS>> Newest(BagS b, string cls)
        {
            if (Wield.On) return new List<KeyValuePair<string, BagS>> { new KeyValuePair<string, BagS>(cls, b) }; // WEAPON: one hero, one bag
            var o = new List<KeyValuePair<string, BagS>>(); foreach (var q in DB.Classes) if (Heroes.Has(q.id)) { var x = q.id == cls ? b : Bag.Other(q.id); int i = o.Count; while (i > 0 && Later(x, o[i - 1].Value)) i--; o.Insert(i, new KeyValuePair<string, BagS>(q.id, x)); }
            return o;
        }
        static bool Later(BagS a, BagS b) { int va, vb; long ta, tb; Age(a, out va, out ta); Age(b, out vb, out tb); return va > vb || va == vb && ta > tb; }
        static void Age(BagS b, out int v, out long t) { v = 0; t = 0; if (b != null) foreach (var h in b.hs ?? new HouseS[0]) if (h != null) { v = Math.Max(v, h.v); t = Math.Max(t, h.t); } }

        // the first time everything adds up. When the same hero comes over once more, what is here already does not count again
        static void Bring(CommonS c, BagS b, string cls, ref int back, bool later = false)
        {
            bool first = Array.IndexOf(c.ever, cls) < 0; if (first) c.ever = Bag.Add(c.ever, cls); if (Array.IndexOf(c.who, cls) < 0) c.who = Bag.Add(c.who, cls); if (b == null) return;
            // the same house with the same time on it, or with the very same pieces in the very same places, is no second house, but the copy that an older version left in this bag: then nothing in it counts twice (Bebo's test 6)
            if (first && Array.Exists(b.hs ?? new HouseS[0], h => h != null && h.t > 0 && Array.Exists(c.hs, q => q.d == h.d && (q.t == h.t || Any(h.L) && q.L != null && string.Join("|", q.L) == string.Join("|", h.L))))) first = false;
            // what was paid is noted only by versions in which all share their houses: there nobody can own the same one twice, so this is a copy too, also when the house is a shop whose time has moved on (Bebo's test 7)
            if (first && Array.Exists(b.hs ?? new HouseS[0], h => h != null && h.paid > 0 && Array.Exists(c.hs, q => q.d == h.d))) first = false;
            if (later && first && Array.Exists(b.hs ?? new HouseS[0], h => h != null && HomeFee.Lapsed(h, Home.Now))) first = false; /* only a bag that shared its houses knows until when they were paid */
            if (b.home >= 0 && b.home < 3) { if (!Any(b.hs)) b.hs = new[] { new HouseS { d = Home.Lots[b.home].room } }; b.home = -1; }
            foreach (var h in b.hs ?? new HouseS[0])
            {
                if (h == null || later && HomeFee.Lapsed(h, Home.Now)) continue; /* the copy of a house that was lost since: its things came back then */ if (Home.LotOf(h.d) == null) { if (first) c.hs = Bag.Add(c.hs, h); continue; } h.L = h.L ?? new string[0]; h.goods = h.goods ?? new string[0]; if (h.paid <= 0) h.paid = Home.LotOf(h.d).Old; /* a save without it is older than the new prices. h.t cannot tell: a shop moves it on with every customer */ int i = Array.FindIndex(c.hs, q => q.d == h.d); if (i < 0) { c.hs = Bag.Add(c.hs, h); continue; }
                if (!first || JsonUtility.ToJson(c.hs[i]) == JsonUtility.ToJson(h)) continue; var stay = c.hs[i]; var go = h; if (h.L.Length > stay.L.Length) { go = stay; stay = c.hs[i] = h; }
                foreach (var s in go.L) { var p = Home.Read(s); if (p != null) c.furn = Bag.Add(c.furn, 1000 + p.k); } foreach (var g in go.goods) stay.goods = Bag.Add(stay.goods, g); stay.till += go.till; stay.shop |= go.shop; if (string.IsNullOrEmpty(stay.sign)) stay.sign = go.sign; back += go.paid > 0 ? go.paid : Home.LotOf(h.d).Old; /* what was paid, in full */
            }
            foreach (var p in b.pt ?? new PetS[0]) { if (p == null) continue; int i = first ? -1 : Array.FindIndex(c.pt, q => q.k == p.k && q.n == p.n); if (i >= 0) { c.pt[i].a = Math.Max(c.pt[i].a, p.a); continue; } if (p.o > 0 && Array.Exists(c.pt, q => q.o > 0)) p.o = 0; c.pt = Bag.Add(c.pt, p); }
            var f = new List<int>(c.furn); if (first) f.AddRange(b.furn ?? new int[0]); else { var have = new List<int>(c.furn); /* a piece that stands in a house now may still lie in the store of an older copy */ foreach (var h in c.hs) foreach (var s in h.L ?? new string[0]) { var p = Home.Read(s); if (p != null) have.Add(1000 + p.k); } foreach (int k in b.furn ?? new int[0]) if (!have.Remove(k)) f.Add(k); } c.furn = f.ToArray();
        }
    }
}
