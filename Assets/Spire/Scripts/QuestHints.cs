// The line under the step one is at, in the list on the right: what to do now, and why it does not count yet. And what has just been done is ticked for a moment, also when the next part has already begun. By Sadie.
// This half looks round in the game, a few times in a second; the words are made in QuestHintsCore.cs, one rule for each kind of step. MenusHud.cs draws it (Tracker), HudPlaces.cs leaves room for it (QuestTall).
using System;
using System.Collections.Generic;
using UnityEngine;

namespace SpireTest
{
    public static class QuestHints
    {
        /// false: the list looks as it did before
        public static bool On = true; const float Every = .3f, Ticked = 3.2f; const int Size = 16;
        static readonly HintS s = new HintS(); static float next; static string id = "", text = "", clock = "", ticked = ""; static int part = -1, at = -1, on, rowAt = -1; static float tickT = -99; static GoalD[] goals; static int[] had = new int[0]; static QuestD of; static bool broken;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void Reset() { id = text = clock = ticked = ""; part = at = rowAt = -1; goals = null; of = null; next = 0; tickT = -99; talls = -1; broken = false; from.Clear(); On = true; QuestNext.Place = Giver.Place; }

        // ---- for the HUD ----
        static float talls = -1, tallW, tallZ; static string tallOf = ""; static readonly GUIContent word = new GUIContent();
        static float Tall(float w) { if (text == "" && clock == "") return 0; string t = Both; if (talls < 0 || tallW != w || tallZ != Mx.TextSize || !ReferenceEquals(t, tallOf)) { tallOf = t; tallW = w; tallZ = Mx.TextSize; talls = Mx.Tall(t, Size, w) + 8; } return talls; }
        static string both = ""; static string Both { get { return both; } }
        static bool Fresh { get { return ticked != "" && rowAt < 0 && Time.unscaledTime - tickT < Ticked; } }
        /// how much higher the list is because of this. Called with the brushes of the HUD
        public static float More(Quest q) { if (!On || broken || q == null) return 0; Look(q); return (Fresh ? 32 : 0) + (q.on == 1 && at >= 0 ? Tall(Wide) : 0) + QuestNext.Gap(q); }
        const float Wide = 334;
        /// above the steps: what was the last one of the part before
        public static float Before(Quest q, float x, float y) { if (!On || broken) return y; Look(q); if (!Fresh) return y; float a = Mathf.Clamp01((Ticked - (Time.unscaledTime - tickT)) * 2); Mx.Img("check", x - 32, y + 7, 16, 16, Mx.Of(Mx.Mint, a)); Mx.Text(x, y, Wide, 30, ticked, 18, Mx.Of(Mx.Mint, a), TextAnchor.MiddleLeft); return y + 32; }
        /// below step i, which was just drawn
        public static float Under(Quest q, int i, float x, float y)
        {
            if (!On || broken) return y; if (i == rowAt) { float u = Time.unscaledTime - tickT; if (u < 1.2f) Mx.Img("glow", x - 56, y - 50, 64, 64, Mx.Of(Mx.Mint, .8f * (1 - u / 1.2f))); } if (q.on != 1 || i != at || i >= q.goals.Length || text == "" && clock == "") return y; float h = Tall(Wide); Mx.Text(x, y - 3, Wide, h, Both, Size, Mx.Soft, TextAnchor.UpperLeft, null, true); return y + h;
        }
        /// does this step wait for another one
        public static bool Waits(Quest q, int i) { return On && !broken && !Quests.Due(q, i); }

        // ---- a few times in a second, and at once when something has gone on ----
        static void Look(Quest q)
        {
            bool again = Time.unscaledTime >= next || next - Time.unscaledTime > 1 || q.id != id || q.part != part || q.on != on || !ReferenceEquals(q.d, of) || q.goals.Length != had.Length; for (int i = 0; i < had.Length && !again; i++) again = q.have[i] != had[i]; if (!again) return; next = Time.unscaledTime + Every;
            try { Done(q); Now(q); } catch (Exception e) { broken = true; at = -1; text = clock = both = ""; Debug.LogException(e); }
        }
        // what has been done since the last look
        static void Done(Quest q)
        {
            bool same = q.id == id && ReferenceEquals(q.d, of); if (same && q.part == part && goals != null && q.goals.Length == had.Length) { for (int i = 0; i < had.Length; i++) if (had[i] < goals[i].n && q.have[i] >= goals[i].n) { rowAt = i; tickT = Time.unscaledTime; ticked = goals[i].l; } if (on == 1 && q.on == 2) { rowAt = -1; } }
            else if (same && q.part == part + 1 && goals != null) { string l = ""; for (int i = 0; i < had.Length && i < goals.Length; i++) if (had[i] < goals[i].n) l = goals[i].l; if (l != "") { ticked = l; tickT = Time.unscaledTime; } rowAt = -1; } else { ticked = ""; rowAt = -1; }
            id = q.id; part = q.part; on = q.on; of = q.d; goals = q.goals; if (had.Length != q.goals.Length) had = new int[q.goals.Length]; for (int i = 0; i < had.Length; i++) had[i] = i < q.have.Length ? q.have[i] : 0;
        }
        static Quest now; static readonly Func<int, bool> due = i => Quests.Due(now, i), stands = i => { var g = now.goals[i]; if (g.x == 0 && g.z == 0) return false; var H = Game.I.here; if (H != null && g.e == "talk" && Array.IndexOf(g.w, H.say.StartsWith("Speak to ") ? H.say.Substring(9) : "") >= 0) return true; if (Cave.On || Game.Now != Mode.City) return false; var p = QuestStar.At(g); float R = g.r > 0 ? g.r : 9; return (g.e == "visit" || g.e == "hold" || g.e == "bring" || g.e == "cq" || g.e == "shop" || g.e == "craft") && Far(p.x, p.y) < R; };
        static float Far(float x, float z) { var p = Game.I.hero.pos; x -= p.x; z -= p.z; return Mathf.Sqrt(x * x + z * z); }
        static void Now(Quest q)
        {
            now = q; at = -1; string t = "", c = ""; if (q.on == 1 && Game.I != null && Game.I.hero != null) { at = QuestHintsCore.Pick(q.goals, q.have, due, stands); if (at >= 0) { Fill(q, at); t = QuestHintsCore.Say(s); c = QuestHintsCore.Clock(s); } }
            if (t == text && c == clock) return; text = t; clock = c; both = c == "" ? t : t == "" ? c : t + "\n" + c; talls = -1;
        }

        // ---- how things stand ----
        static void Fill(Quest q, int i)
        {
            var g = q.goals[i]; var P = Game.I.hero; var h = Game.I.here; var W = g.w ?? none; s.g = g; s.have = q.have[i]; s.mine = Wield.Level; s.best_ = q.id == QuestNext.Id ? QuestNext.Best : 0; s.spire = Game.Now != Mode.City; s.cave = Cave.On; s.indoors = Inside.On; s.lute = Inn.In; s.room = Inside.On && Inside.I ? Inside.I.Name : ""; s.peace = QuietLevel.On; s.riding = Steed.Riding; s.here = h == null || h.say == null ? "" : h.say; s.aboard = Afloat.Aboard; s.angling = Angler.On;
            // a step without a place of its own, close to somebody: where that one is
            var to = g; if (g.x == 0 && g.z == 0 && !string.IsNullOrEmpty(g.near)) { var o = Array.Find(q.goals, k => k.w != null && Array.IndexOf(k.w, g.near) >= 0 && (k.x != 0 || k.z != 0)); if (o != null) to = o; } if (to.x == 0 && to.z == 0) s.far = -1; else { var p = QuestStar.At(to); s.far = Far(p.x, p.y); }
            var v = P.velocity; v.y = 0; s.walks = v.magnitude > .9f; s.night = Quests.Night; s.wait = Weather.FixHour >= 0 ? "" : ClassQuests.Wait(g).Trim(); s.bed = Quests.New && Weather.FixHour < 0;
            s.use = In.Name(Act.Use); s.parry = Combat.For(P) ? "V" : Boxes.Name(Boxes.Parry); s.dodge = In.Name(Act.Dodge); s.horse = MKeys.Names[(int)MKey.Book]; s.emote = MKeys.Names[(int)MKey.Emote]; s.eat = MKeys.Names[(int)MKey.Eat]; s.weapon = MKeys.Names[(int)MKey.Weapon]; s.bag = MKeys.Names[(int)MKey.Bag]; s.walk = MKeys.Names[(int)MKey.Walk];
            s.time = q.time; s.clock = Quests.Clock(q.id); s.gate = q.gate; s.noHurt = q.noHurt > 0; s.wounded = Quests.Wound; s.saddle = q.saddle; s.beside = string.IsNullOrEmpty(g.near) || Quests.Beside == null || Quests.Beside(g.near); s.floor = Fight.Floor; s.wave = Fight.Wave; s.best = Game.I.Best; s.mount = Bag.Me.mh.Length > 0 || SteedSpirit.Mine != null;
            s.how = ""; s.every = 0; s.held = s.close = false; if (q.id[0] == 'c') { var d = ClassPlay.Hint(q, i); if (d != null) { s.how = d.how; s.every = d.t; s.held = d.how == "load" && ClassPlay.Carries; s.close = d.press != null && s.here == d.press || d.how == "blows" && s.far < 5.5f; } }
            s.lacks = s.source = ""; s.marks = 0; s.own = s.full = false; s.shop = s.keeper = ""; s.shops = none;
            // whoever can be fought here
            s.right = s.fights = false; s.wrong = ""; foreach (var f in Fight.Foes) { if (!f.Alive) continue; var d = f.pos - P.pos; d.y = 0; float m = d.magnitude; if (f.Hunting && m < 25) s.fights = true; if (g.e != "kill" || m > 32) continue; var an = f as Animal; string n = an != null ? an.K.n : f.name; if (string.IsNullOrEmpty(n)) continue; if (Array.IndexOf(W, n) >= 0) s.right = true; else if (f.Hunting && m < 14 && s.wrong == "") s.wrong = n; }
            s.door = s.there = s.inside = false; if (s.cave || g.e == "cave" || g.e == "read" || g.e == "ring" || g.e == "tea" || g.e == "tune" || g.e == "kill") { foreach (var m in Cave.Mouths) { float x = m.x - g.x, z = m.z - g.z; if (x * x + z * z > 900) continue; if (Cave.On && (m.k == Cave.Key || m.i > 99 && Cave.Key.StartsWith("tower"))) s.there = true; if (!Cave.On && s.here != "" && s.here == m.t) s.door = true; } if (g.e == "kill" && g.at != "Spire gate" && W.Length > 0) s.inside = Wild.Kind(W[0]) == null; }
            switch (g.e)
            {
                case "shop": Counter(g, k => Array.IndexOf(W, k.k) >= 0 || Array.IndexOf(W, k.n) >= 0); break;
                case "sell": break;
                case "craft": case "craft5": Made(g, W); break;
                case "gather": if (W.Length > 0) { s.own = Bag.Count(W[0]) > 0; s.full = Bag.Full && Bag.Count(W[0]) % Bag.Stack == 0; } break;
                case "bring": case "cq": Needs(g.nd); break;
                case "kill": s.level = 0; if (g.at == "Spire gate") for (int k = 0; k < DB.Floors.Length; k++) if (Array.IndexOf(W, DB.Floors[k].boss.Split(',')[0]) >= 0) s.level = k + 1; break;
                case "eat": s.well = P.hp >= 100 && Bag.Count("ember") + Bag.Count("salve") == 0; s.food = Bag.Quick != null || Bag.Count("ember") + Bag.Count("salve") > 0; break;
                case "feed": case "stroll": case "catch": Pets(); break;
                case "fish": Fish(W); break;
            }
        }
        static readonly string[] none = new string[0];
        // the counter that is meant: the nearest to the star of all that count
        static void Counter(GoalD g, Predicate<ShopD> counts) { if (shopsOf != g) { shopsOf = g; var A = Array.FindAll(MD.F.shops, counts); shopList = Array.ConvertAll(A, k => k.n); shopBest = Array.Find(A, k => k.n == g.at) ?? (A.Length > 0 ? A[0] : null); } s.shops = shopList; if (shopBest != null) { s.shop = shopBest.n; s.keeper = shopBest.keeper ?? ""; } }
        static GoalD shopsOf; static string[] shopList = none; static ShopD shopBest;
        static void Made(GoalD g, string[] W)
        {
            bool gear = g.e == "craft5" || Array.IndexOf(W, "gear") >= 0; if (gear) { s.full = Bag.Full; Counter(g, k => k.gear.Length > 0 && (g.e != "craft5" || k.k != "outfit")); return; } Counter(g, k => Array.Exists(MD.F.recipes, r => Array.IndexOf(W, r.o) >= 0 && Array.IndexOf(r.k, k.k) >= 0));
            // of several ways the one that lacks least
            RecipeD best = null; int least = 9999; foreach (var r in MD.F.recipes) { if (Array.IndexOf(W, r.o) < 0) continue; if (Bag.Count(r.o) > 0) s.own = true; int m = 0; foreach (var k in r.i) { int n; var key = MD.Key(k, out n); m += Mathf.Max(0, n - Bag.Count(key)); } if (m < least) { least = m; best = r; } } if (best == null) return; Needs(best.i); s.marks = Mathf.Max(0, best.f - Bag.Me.m);
        }
        static void Needs(string[] nd) { if (nd == null) return; foreach (var k in nd) { int n; var key = MD.Key(k, out n); int m = n - Bag.Count(key); if (m <= 0) continue; if (s.lacks == "") s.source = From(key); s.lacks += (s.lacks == "" ? "" : ", ") + m + " " + MD.Item(key).n.ToLower(); } }
        // where a thing comes from: a plant or a stone, a counter of the city, one's own hands, or a beast. Looked up once for each thing
        static readonly Dictionary<string, string> from = new Dictionary<string, string>();
        static string From(string k)
        {
            string t; if (from.TryGetValue(k, out t)) return t; string n = MD.Item(k).n; var shop = Array.Find(MD.F.shops, q => q.town == 0 && Array.IndexOf(q.s, k) >= 0); var r = Array.Find(MD.F.recipes, q => q.o == k); var fish = Array.Find(MD.F.fish, q => q.k == k);
            if (k == "moonwort" || k == "iron" || k == "wood") t = n + " lies outside the walls."; else if (fish != null) t = "Fish it in " + fish.water + "."; else if (r != null) { var m = Array.Find(MD.F.shops, q => q.town == 0 && Array.IndexOf(r.k, q.k) >= 0); t = m != null ? "It is made at " + m.n + "." : ""; } else if (shop != null) t = shop.n + " sells " + n.ToLower() + "."; else { if (Wild.Dens.Count == 0) return ""; /* not known before one has been out there */ string who = ""; int m = 0; foreach (var d in Wild.Dens) { if (m > 1) break; if (d.extra || d.hidden || d.k == null || d.k.ld == null || who.Contains(d.k.n) || !Array.Exists(d.k.ld, l => l.StartsWith(k + " ", StringComparison.Ordinal))) continue; who += (m++ > 0 ? " or " : "") + d.k.n; } t = who != "" ? n + " comes from: " + who + "." : ""; }
            return from[k] = t;
        }
        static void Pets() { s.pet = Bag.Me.pt.Length > 0; s.petOut = s.petFood = false; foreach (var p in Bag.Me.pt) { if (p.o > 0) s.petOut = true; var d = Array.Find(MD.F.pets, k => k.k == p.k); if (d != null) foreach (var f in d.eats) if (Bag.Count(f) > 0) s.petFood = true; } }
        static void Fish(string[] W)
        {
            s.bait = Bag.Me.fi.Length == 0 || Angler.Bait != ""; s.fish = s.when = s.water = ""; if (W.Length == 0 || W.Length > 2) return; string w = null; foreach (var k in W) { var f = Array.Find(MD.F.fish, q => q.k == k); if (f == null) continue; s.fish += (s.fish == "" ? "" : " or ") + f.n; string x = f.when == "By day" ? "day" : f.when == "At night" ? "night" : ""; w = w == null || w == x ? x : ""; } s.when = w ?? "";
            if (s.when != "" && s.night != (s.when == "night") && s.wait == "" && Weather.FixHour < 0) s.wait = ClassQuests.Wait(new GoalD { c = s.when, at = "", nd = none }).Trim();
        }
    }

    public partial class ClassPlay { /// how a step of a class quest is played, and whether the stone is on the shoulder (QuestHints)
        public static ClassQuests.PlayD Hint(Quest q, int i) { return Of(q, i); } public static bool Carries { get { return load != ""; } } }
}
