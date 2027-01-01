// Action combat: the second way to fight. Every ability has a combination of keys of its own, the camera says where everything goes, and nothing is locked on to by itself.
// Classic is what it always was: while On is false, every hook in the other files gives back what it was given.
// Kept on this computer: the style for each hero ("...combat"), his own bar ("...bar"), and changed combinations for each class ("spire.combos").
using System;
using System.Collections.Generic;
using UnityEngine;

namespace SpireTest
{
    public static class Combat
    {
        // ---- who may ----
        /// the classes whose combinations are laid out: all of them
        static readonly string[] Ready = { "dance", "archer", "blade", "shield", "wizard", "warlock", "necro", "healer", "brawl", "ironfist", "cleric", "druid" };
        public static bool Can(string cls) { return Array.IndexOf(Ready, cls) >= 0; }
        static string at = "?"; static bool on; static readonly string[] bar = new string[10]; static Hero P { get { return Fight.P; } }
        /// for tests, like In.Robot
        public static bool Test; public static bool? Force;
        static string Home(string cls) { return Who.P + "spire.unity." + cls + "."; }
        static void Read(Hero h) { string k = Home(h.c.id); if (at == k) return; at = k; on = !In.Robot && PlayerPrefs.GetInt(k + "combat", 0) == 1; var q = (In.Robot ? "" : PlayerPrefs.GetString(k + "bar", "")).Split(','); for (int i = 0; i < 10; i++) bar[i] = i < q.Length ? q[i] : ""; Boxes.Turned++; Boxes.Again(); }
        public static bool For(Hero h) { if (h == null || !Can(h.c.id)) return false; Read(h); return Force ?? on; }
        public static bool On { get { return For(P); } }
        public static void Turn(Hero h, bool v) { if (h == null || !Can(h.c.id)) return; Read(h); on = v; if (!In.Robot) { PlayerPrefs.SetInt(at + "combat", v ? 1 : 0); PlayerPrefs.Save(); } Fight.Lock = null; Boxes.Turned++; Boxes.Again(); }
        /// the right button is a key of the combinations and no longer aims: in a fight, with no window over it
        public static bool Takes { get { return On && !P.peace && !Hud.Open && !MapView.Open; } }
        public static string Tag(Hero h) { return h.c.id + (For(h) ? ".action" : ""); }

        // ---- the bar of this style: empty until somebody puts something there ----
        static int Find(Hero h, string m) { if (string.IsNullOrEmpty(m)) return -1; for (int i = 0; i < h.c.skills.Length && i < h.own.Length; i++) if (h.own[i] >= 0 && h.c.skills[i].move == m) return i; return -1; }
        public static int Slot(Hero h, int i) { if (!For(h)) return h.slots[i]; return Find(h, bar[i]); }
        public static bool Knows(Hero h, string m) { return Find(h, m) >= 0; }
        /// what the big tree in the editor has to carry along: every ability has keys here, not only ten
        public static List<string> With(Hero h, IEnumerable<string> l) { var o = new List<string>(l); if (For(h)) foreach (var m in Moves(h.c.id)) if (!o.Contains(m)) o.Add(m); return o; }
        public static string At(Hero h, int i) { Read(h); return bar[i]; }
        public static void Put(Hero h, int i, string m) { Read(h); int was = Array.IndexOf(bar, m); if (was >= 0) bar[was] = bar[i]; bar[i] = was == i ? "" : m; if (In.Robot) return; PlayerPrefs.SetString(at + "bar", string.Join(",", bar)); PlayerPrefs.Save(); }
        public static Texture2D Pic(Hero h, int k)
        {
#if UNITY_EDITOR
            if (k >= 0 && DevTree.Playing && For(h)) return DevTree.Pic(h.c.skills[k].move);
#endif
            return null;
        }

        // ---- the combinations ----
        // First what is held: ^ Shift, s back, w forward, d to a side, nothing. Then the key: L and R the mouse, B both, or a letter. No two abilities of a class share one, whichever way they come from:
        // so any mix of the three ways can be played. What is wanted at once lies nearest: a lunge on Shift and the left button, a charge on W and F, a guard on S and Q, the great one on both buttons
        static readonly Dictionary<string, string> made = new Dictionary<string, string> {
            { "dance", "nk0^L dn1_2sL nT4dL nk1-R nk2^R dn1_4sR nT8wR dn1_1dR nT9-B dn1_9^B dn2_9sB dn1_6wB dn1_8-F nT6^F dn2_2sF nT3wF dn2_5dF dn2_0-Q nT7^Q nT5sQ dn2_6wQ dn2_8dQ dn2_4^E dn1_0sE dn2_3wE dn1_3dE dn1_7^C dn1_5sC dn2_1wC dn2_7dC" },
            { "archer", "ak1^L ak2sL ar1_3dL ak0-R aT7^R ar1_2sR aT5wR ar1_1dR aT9-B ar2_9^B ar1_9sB ar2_8wB ar1_0-F ar1_8^F aT3sF ar1_4wF ar1_6dF aT4-Q ar2_7^Q ar2_2sQ ar2_3wQ ar2_0dQ aT6^E ar2_5sE ar2_4wE ar2_6dE ar1_5^C aT8sC ar1_7wC ar2_1dC" },
            { "blade", "S1^L bl2_2sL bl2_0dL S0-R bT3^R bl1_6sR bT6wR bl2_3dR S2-B bT9^B bl1_9sB bl2_9wB bT8-F bl1_1^F bl1_3sF bl1_2wF bl2_8dF bl1_0-Q bT4^Q bT5sQ bl1_7wQ bl1_4dQ bT7^E bl1_5sE bl2_6wE bl2_1dE bl2_4^C bl1_8sC bl2_5wC bl2_7dC" },
            { "shield", "sk0^L sT3sL sh1_0dL sk2-R sT7^R sh1_5sR sh1_2wR sh1_1dR sT9-B sh1_9^B sh2_9sB sh1_7wB sT4-F sh2_6^F sh1_3sF sh2_1wF sh1_6dF sT5^Q sh1_4^E sk1sE sh1_8wE sh2_2dE sT6^C sh2_8sC sh2_7wC sT8dC sh2_0-G sh2_3^G sh2_5sG sh2_4wG" },
            { "wizard", "w3^L wT8sL wT4dL wk1-R wk2^R wz1_1sR wz2_1wR wz2_5dR wT9-B wz2_9^B wz1_8sB wz1_9wB wk0-F wz1_7^F wz2_0sF wT3wF wz1_3dF wT6-Q wT7^Q wz1_6sQ wT5wQ wz1_0dQ wz2_4^E wz2_3sE wz1_5wE wz2_6dE wz2_7^C wz1_2sC wz2_8wC wz1_4dC wz2_2-G" },
            { "warlock", "x3^L wl1_3sL wl2_0dL xk0-R xk1^R xT3sR wl1_1wR wl2_3dR xT9-B wl1_10^B wl1_9sB wl2_9wB wl1_5-F wl2_2^F xT7sF xT4wF wl2_1dF xT6-Q wl2_7^Q xT8sQ wl1_2wQ xT5dQ xk2^E wl1_7sE wl1_6wE wl1_0dE wl1_4^C wl1_8sC wl2_6wC wl2_5dC wl2_4-G wl2_8^G" },
            { "necro", "gT3^L gn2_0sL gn1_2dL gk2-R gT8^R gn2_2sR gT6wR gT7dR gT9-B gn1_9^B gn2_9sB gn1_7wB gk1-F gn1_8^F gn2_6sF gn1_1wF gn2_1dF gT4-Q gn2_7^Q gT5sQ gn2_5wQ gn2_4dQ gk0^E gn1_3sE gn1_6wE gn1_0dE gn1_5^C gn2_3sC gn1_4wC gn2_8dC" },
            { "healer", "h3^L hT6sL hT5dL hT3-R hn1_8^R hn2_0sR hn1_1wR hn1_4dR hn2_9-B hn1_9^B hn2_6sB hn1_7wB hT8-F hn2_1^F hn2_3sF hn2_2wF hn2_4dF hk0-Q hk1^Q hk2sQ hn2_7wQ hT4dQ hT7^E hn2_5sE hn1_3wE hn1_0dE hn1_5^C hn1_6sC hn2_8wC hn1_2dC hT9-G" },
            { "brawl", "dT4^L br2_1sL dk1dL dk0-R dk2^R br2_0sR dT8wR br2_4dR dT9-B br1_9^B br2_8sB br2_6wB dT6-F br1_3^F dT7sF br1_6wF br1_8dF br1_0-Q br1_7^Q dT5sQ br1_1wQ br2_5dQ br2_9^E br2_3sE dT3wE br2_2dE br1_4^C br2_7sC br1_2wC br1_5dC" },
            { "ironfist", "iT3^L if1_8sL if2_1dL ik0-R ik1^R iT6sR iT4wR if1_0dR iT9-B if1_9^B iT8sB if2_9wB ik2-F iT5^F if2_8sF if2_2wF if2_3dF if2_4-Q iT7^Q if1_5sQ if1_1wQ if1_3dQ if1_7^E if1_2sE if2_7wE if2_5dE if1_4^C if1_6sC if2_6wC if2_0dC" },
            { "cleric", "cl1_2^L cl2_1sL cl1_1dL cl0_2-R cl1_0^R cl1_8sR cl1_5wR cl1_3dR cl0_6-B cl0_9^B cl1_9sB cl2_8wB cl1_7-F cl0_5^F cl1_4sF cl2_6wF cl2_2dF cl0_0-Q cl0_1^Q cl0_3sQ cl0_7wQ cl2_4dQ cl1_6^E cl0_4sE cl2_3wE cl2_5dE cl0_8^C cl2_0sC cl2_7wC cl2_9dC" },
            { "druid", "dr0_1^L dr2_2sL dr2_0dL dr0_0-R dr0_4^R dr1_1sR dr2_1wR dr2_5dR dr0_9-B dr1_9^B dr2_9sB dr2_6wB dr0_6-F dr0_8^F dr0_3sF dr1_7wF dr2_8dF dr1_0-Q dr0_5^Q dr0_2sQ dr1_4wQ dr1_2dQ dr1_6^E dr0_7sE dr1_3wE dr2_3dE dr2_4^C dr1_5sC dr1_8wC dr2_7dC" } };
        static string cls = ""; static readonly Dictionary<string, string> of = new Dictionary<string, string>(), who = new Dictionary<string, string>(); static readonly List<string> order = new List<string>();
        static void Lay(string c, bool own = true)
        {
            of.Clear(); who.Clear(); order.Clear(); cls = c; string t; if (!made.TryGetValue(c, out t)) return; foreach (var q in t.Split(' ')) { string m = q.Substring(0, q.Length - 2); of[m] = q.Substring(q.Length - 2); order.Add(m); }
            if (own && !In.Robot) foreach (var q in PlayerPrefs.GetString("spire.combos2." + c, "").Split(' ')) if (q.Length > 2 && !(q.EndsWith("dF") && of.ContainsKey(q.Substring(0, q.Length - 2)) && of[q.Substring(0, q.Length - 2)] == "-F") /* F alone was the parry once */ && of.ContainsKey(q.Substring(0, q.Length - 2)) && Fine(q.Substring(q.Length - 2))) of[q.Substring(0, q.Length - 2)] = q.Substring(q.Length - 2);
            foreach (var m in order) { if (who.ContainsKey(of[m])) { if (own) { Lay(c, false); } return; } who[of[m]] = m; }
        }
        const string Keys_ = "LRBFQECG", Holds = "^swd-"; static bool Fine(string c) { return c.Length == 2 && Holds.IndexOf(c[0]) >= 0 && Keys_.IndexOf(c[1]) >= 0 && c != "-L" && c != "wL" && c != "-E" && c != "-C" && !(cls == "shield" && c[1] == 'Q' && c[0] != '^') /* the shield lies on Q */; }
        public static List<string> Moves(string c) { if (cls != c) Lay(c); return order; }
        public static string Combo(string c, string m) { if (cls != c) Lay(c); string q; return of.TryGetValue(m, out q) ? q : ""; }
        /// as key caps, from left to right
        public static string[] Caps(string q)
        {
            if (q.Length != 2) return new string[0]; string k = q[1] == 'L' ? "LMB" : q[1] == 'R' ? "RMB" : q[1] == 'K' ? "R" : q[1].ToString(); var l = new List<string>(); switch (q[0]) { case '^': l.Add("Shift"); break; case 's': l.Add("S"); break; case 'w': l.Add("W"); break; case 'd': l.Add("A/D"); break; }
            if (q[1] == 'B') { l.Add("LMB"); l.Add("RMB"); } else l.Add(k); return l.ToArray();
        }
        public static string Say(string q) { return string.Join(" + ", Caps(q)); }
        /// gives an ability this combination; who had it gets the old one. Gives back what there is to say
        public static string Give(string c, string m, string q)
        {
            if (cls != c) Lay(c); if (!of.ContainsKey(m)) return ""; if (!Fine(q)) return Say(q) + " is taken by the game itself. Try another one"; string was = of[m], other; if (was == q) return "It stays on " + Say(q); who.TryGetValue(q, out other); of[m] = q; who[q] = m; if (other != null) { of[other] = was; who[was] = other; } else who.Remove(was);
            if (!In.Robot) { var l = new List<string>(); foreach (var n in order) l.Add(n + of[n]); PlayerPrefs.SetString("spire.combos2." + c, string.Join(" ", l)); PlayerPrefs.Save(); } return other != null ? "They have changed places: " + Name(c, other) + " is on " + Say(was) + " now" : "On " + Say(q) + " now";
        }
        public static void Standard(string c) { PlayerPrefs.DeleteKey("spire.combos2." + c); PlayerPrefs.Save(); Lay(c); }
        static readonly Dictionary<string, SkillD> known = new Dictionary<string, SkillD>();
        /// the ability of a move, from whichever way
        public static SkillD Skill(string c, string m)
        {
            SkillD s; if (known.TryGetValue(m, out s)) return s; var d = Array.Find(DB.Classes, q => q.id == c); s = d == null ? null : Array.Find(d.skills, q => q.move == m); if (s == null) for (int i = 1; i < 3 && s == null; i++) { var w = Ways.Of(c, i); if (w != null) s = Array.Find(w.skills, q => q.move == m); } return known[m] = s;
        }
        public static string Name(string c, string m) { var s = Skill(c, m); return s != null ? s.name : m; }

        // ---- the keys, read once in every picture ----
        static int[] codes; static readonly string[] Letters = { "F", "Q", "E", "C", "G" };
        static char Pressed()
        {
            bool l = In.FireDown, r = In.RightDown; if (l && In.Right || r && In.Fire) return 'B'; if (l) return 'L'; if (r) return 'R'; if (codes == null) codes = Array.ConvertAll(Letters, s => In.KeyOf(s)); for (int i = 0; i < codes.Length; i++) if (In.Code(codes[i])) return Letters[i][0]; return ' ';
        }
        // a finger that lifts off a moment before the other one lands still counts
        const float Late = .10f, Pair = .06f; static readonly char[] held = new char[5]; static readonly float[] since = { -9, -9, -9, -9 };
        static void Feel() { float T = Time.unscaledTime; if (In.Held(Act.Sprint)) since[0] = T; bool s = In.Held(Act.Back), w = In.Held(Act.Fwd); if (s) { since[1] = T; since[2] = -9; } else if (w) { since[2] = T; since[1] = -9; } if (In.Held(Act.Left) != In.Held(Act.Right)) since[3] = T; }
        static int Held() { int n = 0; Feel(); for (int i = 0; i < 4; i++) if (Time.unscaledTime - since[i] <= Late) held[n++] = "^swd"[i]; held[n++] = '-'; return n; }
        /// is there something on both buttons that could come now? Then the right one waits a blink for the left
        static bool Both(Hero h, int n) { if (cls != h.c.id) Lay(h.c.id); for (int i = 0; i < n; i++) { string m; int s; if (who.TryGetValue(held[i] + "B", out m) && (s = Find(h, m)) >= 0) return h.ready[s] <= Fight.T; } return false; }
        static float pair;
        /// true when the key belonged to a combination: then nobody else gets it. What is held most closely counts first, and an ability that is not learned lets the next one have the key
        public static bool Keys(Hero h)
        {
            if (!For(h) || In.Robot) return false; if (!h.peace && In.Code(In.KeyOf("V"))) { h.Press("parry"); return true; }
            int n = Held(); char k = Pressed(); float T = Time.unscaledTime; if (pair > 0 && T > pair + .15f) pair = 0;
            if (pair > 0) { if (k == 'L' || k == 'B') { pair = 0; k = 'B'; } else if (T >= pair) { pair = 0; if (k == ' ') k = 'R'; } else if (k == ' ') return true; else pair = 0; } else if (k == 'R' && Both(h, n)) { pair = T + Pair; return true; }
            return k != ' ' && Try(h, k, n);
        }
        static bool Try(Hero h, char k, int n)
        {
            if (k == 'E' && (h.peace || Game.I.here != null)) return false; if (cls != h.c.id) Lay(h.c.id);
            for (int i = 0; i < n; i++)
            {
                string m; int s; if (!who.TryGetValue(held[i] + "" + k, out m) || (s = Find(h, m)) < 0) continue;
                // too little left for it: the left button strikes as it always does
                if (k == 'L') { var x = h.CastOf(s); if (h.energy < x.s.cost * x.C * (h.c.res == "drunk" ? .55f : 1) / h.Pool) continue; }
                // not ready yet: another way that is held as well may have the key, but never the plain one. The left button strikes as it always does, any other key says so and does nothing
                if (h.ready[s] > Fight.T) { bool more = false; string m2; int s2; for (int j = i + 1; j < n; j++) if (held[j] != '-' && who.TryGetValue(held[j] + "" + k, out m2) && (s2 = Find(h, m2)) >= 0 && h.ready[s2] <= Fight.T) more = true; if (more) continue; if (k == 'L' || k == 'B') return false; if (Fight.T > told) { told = Fight.T + .8f; Sfx.Play("tick", .35f, .7f); } return true; }
                h.Press("move", s); return true;
            }
            // both buttons without an ability on them are still two buttons
            return k == 'B' && In.RightDown && Try(h, 'R', n);
        }
        static float told; internal static bool Tried(Hero h, string hold, char k) { int n = 0; foreach (char c in hold + "-") held[n++] = c; return Try(h, k, n); }

        // ---- one after the other: once an ability has done what it does, the next one may cut its end short. Never before its last blow, so nothing is won by it but time ----
        public static float Free(MoveD m, List<KeyValuePair<float, Action>> events, float free) { float last = 0; if (m.hits.Length > 0) last = m.hits[m.hits.Length - 1].t; foreach (var e in events) if (e.Key < free) last = Mathf.Max(last, e.Key); return Mathf.Min(free, Mathf.Max(.30f, last + .07f)); }

        // ---- where everything goes: the middle of the picture ----
        /// who stands under the crosshair, and the very place it points at. more: how far beside him still counts
        public static Foe Under(Hero h, out Vector3 to, float more = 0, float far = 30)
        {
            var o = Cam.Eye; var d = Cam.Look; Foe foe = null; float best = 1e9f; to = Vector3.zero;
            foreach (var f in Fight.Foes) { if (!f.Hittable) continue; float s = f.d != null ? f.d.s : 1; var foot = f.pos + Vector3.up * f.height; float u = Vector3.Dot(foot + Vector3.up * 1.0f * s - o, d); if (u < 1 || u >= best || (f.pos - h.pos).magnitude > far) continue; var p = o + d * u; var q = p - foot; if (new Vector2(q.x, q.z).magnitude > f.r + more || q.y < -.15f - more || q.y > 2.05f * s + more) continue; best = u; foe = f; to = p; }
            if (foe != null) return foe; float g = d.y < -.02f ? Mathf.Min(far, (h.pos.y + .1f - o.y) / d.y) : far; to = o + d * g; return null;
        }
        /// the way a blow or a shot leaves: along the look for one who strikes, to the place under the crosshair for one who shoots (the camera stands a little beside him)
        public static float Yaw(Hero h, Vector3 to) { var w = to - h.pos; w.y = 0; return h.c.far == 0 || w.magnitude < 2.5f ? Cam.Yaw : Mathf.Atan2(w.x, w.z); }
        public static bool Helps(Hero h) { return Set.Assist && h.c.far > 0 && For(h); }
        /// a shot as it leaves the hand: straight to where one looks now. With the help on, and only while the crosshair lies on somebody, it bends a little after him; it never looks for another one
        public static void Loose(Hero h, Shot s, bool mine)
        {
            s.fair = true; if (!mine) return; Vector3 to; bool help = Helps(h); var f = Under(h, out to, help ? .25f : 0); float y = Yaw(h, to); s.a += Mathf.DeltaAngle(h.a * Mathf.Rad2Deg, y * Mathf.Rad2Deg) * Mathf.Deg2Rad; h.a = y; s.home = help && s.home && f != null; s.tg = s.home ? f : null; if (s.home) { s.turn = Duel.On ? .3f : .6f; return; }
            // up to those who are in the air, and into the sky when one looks there
            float rise = f != null && f.height > .4f ? (to.y - (h.pos.y + 1.2f + h.height)) / Mathf.Max(2, new Vector2(to.x - h.pos.x, to.z - h.pos.z).magnitude) : Cam.Look.y > .06f ? Cam.Look.y / Mathf.Max(.3f, Mathf.Sqrt(1 - Cam.Look.y * Cam.Look.y)) : 0; if (rise > 0) s.fall = -Mathf.Min(rise, 1.2f) * s.sp;
        }

        // ---- on the screen ----
        static float glow; static readonly List<int> list = new List<int>();
        /// the point in the middle: small and pale, red while it lies on somebody an ability can reach
        public static void Cross(float W, float H, Hero h)
        {
            Vector3 to; var f = Under(h, out to, Helps(h) ? .25f : 0); bool near = f != null && (f.pos - h.pos).magnitude - f.r <= Reach(h); glow = Mathf.MoveTowards(glow, near ? 1 : 0, Time.unscaledDeltaTime * 10); float s = Mathf.Lerp(5, 6, glow);
            Mx.Img("pip", W / 2 - s / 2 - 1, H / 2 - s / 2 - 1, s + 2, s + 2, new Color(0, 0, 0, .28f)); Mx.Img("pip", W / 2 - s / 2, H / 2 - s / 2, s, s, Color.Lerp(new Color(1, 1, 1, .55f), new Color(1, .24f, .20f, .95f), glow));
        }
        /// how far the furthest of what is learned goes
        public static float Reach(Hero h) { if (h.c.far > 0) return h.c.id == "archer" ? 26 : h.c.rng; float r = h.c.rng; foreach (var m in Moves(h.c.id)) if (Find(h, m) >= 0) r = Mathf.Max(r, h.c.id == "dance" ? WaySkills.Far(m) : h.c.rng); return r; }
        /// what is learned, and how it is done
        public static void List(float x, float y, Hero h)
        {
            if (!Set.Combos) return; list.Clear(); foreach (var m in Moves(h.c.id)) { int s = Find(h, m); if (s >= 0) list.Add(s); } int n = Mathf.Min(list.Count, 12); if (n == 0) return; float w = 292, rh = 32; Mx.Box(x - 10, y - 8, w + 20, n * rh + 16, new Color(.03f, .08f, .15f, .42f), 12);
            for (int i = 0; i < n; i++) { var s = h.c.skills[list[i]]; float left = h.ready[list[i]] - Fight.T; float X = x + w; var K = Caps(Combo(h.c.id, s.move)); for (int j = K.Length - 1; j >= 0; j--) { X -= Mx.CapW(K[j], 24); Mx.KeyCap(X, y + i * rh + 3, K[j], 24); X -= 4; } Mx.Text(x, y + i * rh, X - x - 4, rh - 2, left > 0 ? s.name + "  " + (left < 9.95f ? left.ToString("0.0") : ((int)left).ToString()) : s.name, 17, left > 0 ? Mx.Faint : Mx.Cream, TextAnchor.MiddleLeft); }
        }

        // ---- the page in the settings: which ability is waiting for its keys ----
        public static string Waits = ""; public static string Said = "";
        /// while one waits: the next combination that is pressed is his
        public static void Listen(string c) { if (Waits == "") return; if (In.Code(In.KeyOf("Escape"))) { Waits = ""; Said = ""; return; } char k = Pressed(); if (k == ' ') return; Held(); Said = Give(c, Waits, held[0] + "" + k); Waits = ""; }
    }

    public static partial class Menus
    {
        static bool combos; static float armed; static readonly string[] none = new string[0], one = new string[1];
        // the keys of an ability, learned or not: its combination in the action style, else the key it lies on
        static string[] KeysOfMove(string m)
        {
            string c = P.c.id; if (m == DoubleJump.Move) return new[] { In.Name(Act.Jump), In.Name(Act.Jump) }; if (Combat.For(P)) { var k = Combat.Caps(Combat.Combo(c, m)); if (k.Length > 0) return k; }
            else
            {
#if UNITY_EDITOR
                if (DevTree.One && DevTree.Tree != null) { int t = Array.IndexOf(DevTree.Tree.keys, m); if (t >= 0) { one[0] = In.SlotKey[t]; return one; } }
                else
#endif
                { int s = Array.FindIndex(P.c.skills, q => q.move == m), t = s < 0 ? -1 : Array.IndexOf(P.slots, s); if (t >= 0) { one[0] = In.SlotKey[t]; return one; } }
            }
            for (int i = 0; i < Boxes.N; i++) if (Boxes.On(P, i) == m) { one[0] = Boxes.Name(Boxes.First + i); return one; } return none;
        }
        // drawn in a row, their middle at x
        static void KeyRow(string m, float x, float y, float h) { var K = KeysOfMove(m); if (K.Length == 0) return; float w = (K.Length - 1) * 3; foreach (var k in K) w += Mx.CapW(k, h); x -= w / 2; foreach (var k in K) { Mx.KeyCap(x, y, k, h); x += Mx.CapW(k, h) + 3; } }
        // one row for every ability of the class, in three columns
        static void ComboPage(float x, float y, float w)
        {
            string c = P.c.id; var M = Combat.Moves(c); if (Combat.Waits != "" && Time.unscaledTime > armed) Combat.Listen(c); Mx.Text(x, y - 78, w, 40, Combat.Waits != "" ? "Now press the keys for " + Combat.Name(c, Combat.Waits) + "   (Esc: never mind)" : Combat.Said != "" ? Combat.Said : "Click an ability, then press its new keys", 19, Combat.Waits != "" ? Mx.Gold : Mx.Soft, TextAnchor.MiddleRight);
            int rows = (M.Count + 2) / 3; float g = 16, cw = (w - 2 * g) / 3, rh = Mathf.Min(58, (B - y - 96) / rows); for (int i = 0; i < M.Count; i++)
            {
                float X = x + i / rows * (cw + g), Y = y + i % rows * rh; string m = M[i]; bool wait = Combat.Waits == m, o = Mx.Point(X, Y, cw, rh - 8); float e = Mx.Ease(X, Y, o || wait); Mx.Card(X, Y, cw, rh - 8, wait ? Mx.Warm(Mx.Accent) : new Color(.11f, .23f, .34f, .5f + .4f * e)); if (e > 0) Mx.CardRim(X, Y, cw, rh - 8, Mx.Of(Mx.Gold, wait ? 1 : .5f * e));
                bool own = Combat.Knows(P, m); Mx.Text(X + 14, Y, cw - 160, rh - 9, Combat.Name(c, m), 18, own ? Mx.Cream : Mx.Faint, TextAnchor.MiddleLeft, own ? Mx.Bold : null); float R_ = X + cw - 12; var K = wait ? new[] { "..." } : Combat.Caps(Combat.Combo(c, m)); for (int j = K.Length - 1; j >= 0; j--) { R_ -= Mx.CapW(K[j], 27); Mx.KeyCap(R_, Y + (rh - 8) / 2 - 14, K[j], 27); R_ -= 5; }
                if (Mx.Hit(X, Y, cw, rh - 8) && Combat.Waits == "") { Combat.Waits = m; Combat.Said = ""; armed = Time.unscaledTime + .15f; }
            }
            if (Mx.Btn(x, B - 78, 200, 50, "Back", true)) { combos = false; Combat.Waits = Combat.Said = ""; } if (Mx.Btn(x + 216, B - 78, 300, 50, Sure("Standard combos"), false, true, 19)) if (Again("")) { Combat.Standard(c); Combat.Said = "All as they were"; }
        }
        static bool CombatPage(float x, float y, float ww)
        {
            bool ch = false, can = Combat.Can(P.c.id); if (!can) combos = false; if (combos) { ComboPage(x, y, ww); return false; }
            if (!can) Later(x, ref y, ww, "Combat style", "Action combat is ready for the Blade Dancer and the Hunter. " + P.c.name + " comes later");
            else { int q = Combat.For(P) ? 1 : 0; if (Pick_(x, ref y, ww, "Combat style", q == 1 ? "Every skill has its own keys, and goes where you look" : "Skills on the number keys, with lock-on", ref q, new[] { "Classic", "Action" })) Combat.Turn(P, q == 1); }
            if (!can || !Combat.For(P)) { bool need = TwoHands.Needs; if (Toggle(x, ref y, ww, "Hold the right button to attack", "The left button strikes only while the right one is held", ref need)) TwoHands.Needs = need; }
            if (can && Combat.For(P))
            {
                if (P.c.far > 0) ch |= Toggle(x, ref y, ww, "Aim assist", "While your crosshair is on an enemy, shots bend a little towards it", ref Set.Assist); else Later(x, ref y, ww, "Aim assist", Wield.Word("Only for classes that shoot")); // WEAPON
                ch |= Toggle(x, ref y, ww, "Combo list", "Your skills and their keys, beside the fight", ref Set.Combos); if (Mx.Btn(x, y + 14, 320, 50, "Change the combos", true)) { combos = true; Combat.Said = ""; } y += 86;
                Mx.Text(x, y, ww, 60, "Dash: Alt. Jump: Space. Parry: V. C or middle button: launch. Z: " + Wield.Word("class") + " move. Nothing locks on: Q belongs to a skill. The number keys work too, once you put a skill on the bar.", 17, Mx.Soft, TextAnchor.UpperLeft, null, true); // WEAPON
            }
            return ch;
        }
    }
}
