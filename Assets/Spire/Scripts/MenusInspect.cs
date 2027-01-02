// The card of a creature one looks at (Inspect.cs): what it is, how strong, how it behaves, what it fights with and what it leaves behind. Only what the game knows anyway; nothing of it changes the fight. By Jerry Jr.
using UnityEngine;

namespace SpireTest
{
    public static partial class Menus
    {
        static Rect inspectAt;
        /// is the pointer on the card? A click there does not look at somebody else
        public static bool OnCard(Vector2 p) { return Inspect.Open != null && inspectAt.Contains(InOn(p)); } public static bool OnCross(Vector2 p) { return Inspect.Open != null && new Rect(inspectAt.xMax - 62, inspectAt.y + 14, 42, 42).Contains(InOn(p)); } static Vector2 InOn(Vector2 p) { return new Vector2(p.x / Mathf.Max(1, Screen.width) * W, (1 - p.y / Mathf.Max(1, Screen.height)) * H); }
        static WildK InKind(Foe f) { var a = f as Animal; if (a != null) return a.K; var c = f as CampFoe; if (c != null) return c.K.k; return string.IsNullOrEmpty(f.name) ? null : Wild.Kind(f.name); }
        static string InName(Foe f) { if (!string.IsNullOrEmpty(f.name)) return f.name; var k = InKind(f); if (k != null) return k.n; if (f.boss && Fight.Floor > 0 && Fight.Floor <= DB.Floors.Length) return DB.Floors[Fight.Floor - 1].boss; switch (f.type) { case "grunt": return "Spire grunt"; case "skirm": return "Spire skirmisher"; case "boss": return "Lord of the Spire"; } return "Spire brute"; }
        static string InMood(Foe f, WildK k)
        {
            if (f.Hunting) return "It is after you"; if (k == null) return f.boss ? "Guards this level" : "Attacks on sight"; if (k.ear > 0) return "Blind. It hunts by sound"; if (k.ag > 0) return "Attacks when you come near"; if (k.sh > 0) return k.at == null || k.at.Length == 0 ? "Shy. It runs away from you" : "Shy, but it can defend itself"; return "Peaceful until you hurt it";
        }
        static string InOften(float p) { return p >= .95f ? "always" : p >= .6f ? "often" : p >= .25f ? "sometimes" : "rarely"; }
        static void InspectDraw()
        {
            var q0 = Inspect.Over; if (q0 != null && !q0.Is(Inspect.Open))
            {
                var k = q0.f != null ? InKind(q0.f) : null; string s = q0.f != null ? InName(q0.f) + (k != null ? ", level " + k.lv : "") : q0.name; Vector2 p = In.Pointer; float x = p.x / Mathf.Max(1, Screen.width) * W + 34, y = (1 - p.y / Mathf.Max(1, Screen.height)) * H + 22, w = Mathf.Max(Mx.Wide(s, 19, Mx.Bold), Mx.Wide("Click to inspect", 15)) + 32;
                x = Mathf.Min(x, W - w - 12); y = Mathf.Min(y, H - 78); Mx.Card(x, y, w, 62, new Color(.05f, .11f, .19f, .90f)); Mx.CardRim(x, y, w, 62, InBlue); Mx.Text(x + 16, y + 6, w - 20, 28, s, 19, Mx.Cream, TextAnchor.MiddleLeft, Mx.Bold); Mx.Text(x + 16, y + 32, w - 20, 22, "Click to inspect", 15, Mx.Soft, TextAnchor.MiddleLeft);
            }
            if (Inspect.Open == null) return; if (Inspect.Open.f == null) { InspectMan(Inspect.Open); return; } var f = Inspect.Open.f; var K = InKind(f); int loot = K != null && K.ld != null ? Mathf.Min(5, K.ld.Length) : 0; string fights = ""; if (K != null && K.at != null) foreach (var a in K.at) if (a != null && !string.IsNullOrEmpty(a.n) && InMove(a.n) != "" && fights.IndexOf(InMove(a.n), System.StringComparison.Ordinal) < 0) fights += (fights == "" ? "" : ", ") + InMove(a.n);
            bool tame = K != null && (K.n == "Fawn" || K.n == "Striped piglet"); float ww = 400, X = W - ww - 44, Y = 250, pad = 24, iw = ww - 2 * pad, fh = fights == "" ? 0 : Mx.Tall(fights, 17, iw) + 46, h = 190 + (f.boss ? 34 : 0) + fh + (loot > 0 ? 44 + loot * 46 : 0) + (tame ? 34 : 0) + (K != null && K.m1 > 0 ? 32 : 0); if (Y + h > H - 90) Y = Mathf.Max(20, H - 90 - h);
            inspectAt = new Rect(X, Y, ww, h); Mx.Plate(X, Y, ww, h, .95f); Mx.CardRim(X + 3, Y + 3, ww - 6, h - 6, InBlue); float x0 = X + pad, y0 = Y + 18; int lv = K != null ? K.lv : P.level, gap = lv - P.level;
            Mx.Text(x0, y0, iw - 40, 34, InName(f), 25, Mx.Cream, TextAnchor.MiddleLeft, Mx.Bold); if (Mx.Mini(X + ww - 62, Y + 14, 42, "cross")) { Inspect.Shut(); return; } y0 += 34;
            Mx.Text(x0, y0, iw, 26, K == null ? "Level " + Fight.Floor + " of the Spire" : "Level " + lv + (gap >= 3 ? ", much stronger than you" : gap > 0 ? ", stronger than you" : gap <= -4 ? ", easy for you" : ""), 18, gap >= 3 ? Mx.Rose : gap > 0 ? Mx.Gold : Mx.Mint, TextAnchor.MiddleLeft, Mx.Bold); y0 += 36;
            Mx.Bar(x0, y0, iw, 16, f.hp / Mathf.Max(1, f.max), Mx.Rose); y0 += 20; Mx.Text(x0, y0, iw, 24, Mathf.CeilToInt(Mathf.Max(0, f.hp)) + " of " + Mathf.CeilToInt(f.max) + " health", 16, Mx.Soft, TextAnchor.MiddleLeft); y0 += 28;
            if (f.boss) { Mx.Text(x0, y0, iw, 26, "Guard: " + Mathf.RoundToInt(Mathf.Clamp01(f.po / Foe.Guard) * 100) + "%. At 0 it staggers", 16, Mx.Gold, TextAnchor.MiddleLeft); y0 += 34; }
            Mx.Text(x0, y0, iw, 26, InMood(f, K), 18, Mx.Cream, TextAnchor.MiddleLeft); y0 += 34; if (tame) { Mx.Text(x0, y0, iw, 26, "Can be tamed with food it likes", 17, Mx.Mint, TextAnchor.MiddleLeft); y0 += 34; }
            if (fh > 0) { Mx.Section(x0, y0, iw, "Attacks", false, 18); Mx.Text(x0, y0 + 34, iw, fh - 40, fights, 17, Mx.Soft, TextAnchor.UpperLeft, null, true); y0 += fh; }
            if (loot > 0) { Mx.Section(x0, y0, iw, "Leaves behind", false, 18); y0 += 40; for (int i = 0; i < loot; i++) { var q = K.ld[i].Split(' '); var it = MD.Item(q[0]); float p; if (it == null || q.Length < 2 || !float.TryParse(q[1], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out p)) continue; Mx.Item(q[0], x0, y0 + 2, 38); Mx.Text(x0 + 50, y0, iw - 150, 42, it.n, 17, Mx.Cream, TextAnchor.MiddleLeft); Mx.Text(x0, y0, iw, 42, InOften(p), 16, Mx.Soft, TextAnchor.MiddleRight); y0 += 46; } }
            if (K != null && K.m1 > 0) Mx.Text(x0, y0, iw, 26, K.m0 == K.m1 ? K.m1 + " marks" : K.m0 + " to " + K.m1 + " marks", 16, Mx.Gold, TextAnchor.MiddleLeft);
        }
        // somebody of the people, or another player
        static void InspectMan(Seen s)
        {
            float ww = 400, pad = 24, iw = ww - 2 * pad, X = W - ww - 44, Y = 250, sh = s.says == "" ? 0 : Mx.Tall("\"" + s.says + "\"", 18, iw) + 18; var hp = s.peer != null && s.peer.last != null ? s.peer.last : null; float h = 104 + sh + (hp != null ? 56 : 0) + (s.wears != "" ? 34 : 0) + (s.does != "" ? 34 : 0);
            inspectAt = new Rect(X, Y, ww, h); Mx.Plate(X, Y, ww, h, .95f); Mx.CardRim(X + 3, Y + 3, ww - 6, h - 6, InBlue); float x0 = X + pad, y0 = Y + 18; Mx.Text(x0, y0, iw - 40, 34, s.name, 25, Mx.Cream, TextAnchor.MiddleLeft, Mx.Bold); if (Mx.Mini(X + ww - 62, Y + 14, 42, "cross")) { Inspect.Shut(); return; } y0 += 34;
            Mx.Text(x0, y0, iw, 26, s.what, 18, Mx.Gold, TextAnchor.MiddleLeft, Mx.Bold); y0 += 40; if (hp != null) { Mx.Bar(x0, y0, iw, 16, hp.hp / 100f, Mx.Rose); y0 += 20; Mx.Text(x0, y0, iw, 24, Mathf.RoundToInt(Mathf.Clamp(hp.hp, 0, 100)) + "% health", 16, Mx.Soft, TextAnchor.MiddleLeft); y0 += 36; }
            if (s.wears != "") { Mx.Text(x0, y0, iw, 26, "Wears: " + s.wears, 17, Mx.Cream, TextAnchor.MiddleLeft); y0 += 34; } if (sh > 0) { Mx.Text(x0, y0, iw, sh, "\"" + s.says + "\"", 18, Mx.Cream, TextAnchor.UpperLeft, null, true); y0 += sh; } if (s.does != "") Mx.Text(x0, y0, iw, 26, s.does, 16, Mx.Mint, TextAnchor.MiddleLeft);
        }
        static readonly Color InBlue = new Color(.30f, .72f, 1);
        // the names of the blows are short words of the files; here as one says them
        static string InMove(string n)
        {
            switch (n) { case "gore": return "Gore"; case "charge": return "Charge"; case "slam": return "Slam"; case "hoof": return "Kick"; case "bite": return "Bite"; case "snap": return "Snap"; case "dive": return "Dive"; case "pounce": return "Pounce"; case "pass": return "Running bite"; case "rake": return "Claws"; case "swat": return "Paw strike"; case "swipe": return "Swipe"; case "clap": return "Crush"; case "whirl": case "spin": return "Spin"; case "maul": return "Maul"; case "sweep": return "Sweep"; case "heave": return "Heave"; case "leap": return "Leap"; case "storm": return "Stampede"; case "three": return "Three blows"; case "shove": return "Shove"; case "flur": return "Flurry"; case "turn": return "Turning blow"; case "uppr": return "Uppercut"; } return "";
        }
    }
}
