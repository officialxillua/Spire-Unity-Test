// Who plays in the Troupe (Troupe.cs is the machine): for every class its recordings, which recording belongs to which move of the game, and what it does differently from the others.
// A line of the table: move, recording, then seconds:picture for every moment at which the move does something in the game. Between two of them the recording runs evenly, so that the blow is seen where it lands.
// k: how fast the whole move goes (the hits of the plain attacks are made heavier by as much, Known). f, e: from which picture on one may walk away, and where it ends, if that is not what the recording says.
using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

namespace SpireTest
{
    public partial class Troupe
    {
        public class Row { public Spec s; public string id, clip; public float[] t, f; public float k = 1; public int free = -1, end = -1; /* pictures in a second of the move's own clock, after its last moment */ public float After { get { return s.after / (k * s.clock); } } }
        public class Spec
        {
            public string cls, file; public float after = 66, clock = 1, wake = 2, steer = 2.6f, legs = 1 /* how fast the legs go at a run, against the recording: LEGS */; public string[] four, swap = new string[0], chain, ends; /* the dodge is a step aside; the weapon rests on the shoulder when nobody is fought; both hands hold it; a hand may let go of it by itself; it is long enough to touch the ground */ public bool side, rest, two, lets, long_; public Vector3 tip, butt, edge; public readonly Dictionary<string, Row> rows = new Dictionary<string, Row>();
            internal Dictionary<string, Clip> MV, MVm; internal Vector3[] J0, J0m; internal float leg0, leg0m; bool tried; public bool Men { get { return MVm != null; } }
            public bool Ready { get { if (!tried) { tried = true; try { MV = Load(file, out J0, out leg0); if (Resources.Load<TextAsset>("SpirePeople/" + file + "_m") != null) MVm = Load(file + "_m", out J0m, out leg0m); foreach (var r in rows.Values) { Clip c; if (!MV.TryGetValue(r.clip, out c)) Debug.LogWarning("Spire: no recording " + r.clip + " for " + r.id); } } catch (Exception e) { MV = null; Debug.LogError("Spire: the movement of " + cls + " could not be read. " + e.Message); } } return MV != null && !Off && On_; } }
            /// does a hand that lies there hold the weapon: on the grip it does, next to it less and less
            public float Holds(ref Vector3 l) { float d = new Vector2(l.x, l.y).magnitude; if (d < .10f) l.x = l.y = 0; return 1 - Ease((d - .045f) / .05f); }
            public Spec Moves(params string[] L)
            {
                foreach (var l in L) foreach (var q in l.Split('|')) { var w = q.Split(' '); var r = new Row { s = this, id = w[0], clip = "s_" + w[1] }; var T = new List<float>(); var F = new List<float>(); for (int i = 2; i < w.Length; i++) { int c = w[i].IndexOf(':'); if (c > 0) { T.Add(N(w[i].Substring(0, c))); F.Add(N(w[i].Substring(c + 1))); } else if (w[i][0] == 'k') r.k = N(w[i].Substring(1)); else if (w[i][0] == 'f') r.free = (int)N(w[i].Substring(1)); else if (w[i][0] == 'e') r.end = (int)N(w[i].Substring(1)); } if (T[0] > 0) { T.Insert(0, 0); F.Insert(0, 0); } r.t = T.ToArray(); r.f = F.ToArray(); rows[r.id] = r; all[r.id] = r; } return this;
            }
        }
        static float N(string s) { return float.Parse(s, CultureInfo.InvariantCulture); }
        static readonly Dictionary<string, Row> all = new Dictionary<string, Row>(); static readonly Dictionary<string, Spec> cast = Cast_();
        static Row Rows_(string move) { Row r; return move != null && all.TryGetValue(move, out r) ? r : null; }
        public static Spec Of(string cls) { Spec s; return cls != null && cast.TryGetValue(cls, out s) ? s : null; }
        public static IEnumerable<Spec> Everybody { get { return cast.Values; } }
        /// how fast the clock of a move goes here
        public static float Pace(string move) { var r = Rows_(move); return r != null ? r.k : 1; }
        /// when one may walk out of a move, and when it is over, in its own seconds
        public static float Walk(string move, Clip c) { var r = Rows_(move); return Seconds(move, r != null && r.free >= 0 ? r.free : c.free); }
        public static float Over(string move, Clip c, float d) { var r = Rows_(move); return r != null && r.end >= 0 ? Seconds(move, r.end) : Mathf.Max(d, Seconds(move, c.end)); }
        /// the heavy end of a row of so many attacks, or nothing
        public static string Ends(string cls, int row) { var s = Of(cls); if (s == null || s.ends == null || !s.Ready) return null; var m = s.ends[Mathf.Clamp(row, 1, s.ends.Length) - 1]; return DB.Moves.ContainsKey(m) ? m : null; }

        static Dictionary<string, Spec> Cast_()
        {
            var d = new Dictionary<string, Spec>();
            d["blade"] = new Spec { cls = "blade", file = "steel", side = true, rest = true, two = true, long_ = true, wake = 1.6f, steer = 2.2f, legs = .85f /* Owen, 1 January: her run was too quick */, tip = new Vector3(0, .02f, 1.62f), butt = new Vector3(0, 0, -.30f), edge = new Vector3(0, .055f, 1.62f), chain = new[] { "B1", "B2", "B3", "B4" }, ends = new[] { "LC1", "LC2", "LC3" } }.Moves(
                "B1 g1 .27:22 k.85|B2 g2 .27:23 k.85|B3 g3 .44:35 k.9|B4 g4 .33:29 k.9|LA gla .23:21 k.85|LC1 c1 .44:34|LC2 c2 .62:46|LC3 c3 .90:67|A1 ga .13:11|A2 ga .13:11",
                "S0 b0 .30:23 .44:33 k.9|S1 b1 .20:16 .27:24 .35:32 k.85|S2 b2 .80:56|bT3 bT3 .30:22|bT4 bT4 .36:30|bT5 bT5 .12:12 1.25:62 f60 e64|bT5b bT5 0:70 .16:87|bT6 bT6 .24:18 .87:74|bT7 bT7 .34:36 k.85|bT8 bT8 .42:31 .66:45|bT9 bT9 .50:28 .75:44",
                "bl1_0 bl1_0 .10:14 f30 e50|bl1_1 bl1_1 .62:54 k.9|bl1_2 bl1_2 .12:12 .58:37|bl1_3 bl1_3 .50:30 .68:40|bl1_4 bl1_4 .12:8 2.2:64 f24 e66|bl1_4b bl1_4 0:76 .14:95|bl1_5 bl1_5 .44:34 k.9|bl1_6 bl1_6 .52:34|bl1_6b bl1_6 0:8 .24:34|bl1_7 bl1_7 .22:16 .42:45 k.7|bl1_8 bl1_8 .42:25|bl1_9 bl1_9 .68:34 .92:42 f90 e110",
                "bl2_0 bl2_0 .18:20|bl2_1 bl2_1 .32:30|bl2_2 bl2_2 .04:9 .30:34|bl2_3 bl2_3 .26:28|bl2_4 bl2_4 .44:30|bl2_5 bl2_5 .10:14 .40:42 .64:58|bl2_6 bl2_6 .36:36|bl2_7 bl2_7 .48:30|bl2_8 bl2_8 .38:25|bl2_9 bl2_9 .74:57");
            // a caster's clock goes slower than the world's (Hero.Moving)
            d["wizard"] = new Spec { cls = "wizard", file = "spark", after = 62, clock = .82f, steer = 3.0f, two = false, long_ = true, tip = new Vector3(0, 0, .90f), butt = new Vector3(0, 0, -.80f), edge = new Vector3(0, 0, .90f), four = new[] { "s_g1", "s_g2", "s_g3", "s_g4" }, swap = new[] { "w1", "w2" }, ends = new[] { "WC1", "WC2", "WC3" } }.Moves(
                "w1 g1 .22:12|w2 g2 .20:11|wA ga .16:9|wLA gla .28:17|w3 c2 .45:27|WC1 c1 .36:20|WC2 c2 .46:27|WC3 c3 .47:28 .73:44",
                "wk0 wk0 .32:18|wk1 wk1 .28:17|wk2 wk2 .55:33|wT3 wT3 .32:18|wT4 wT4 .24:14 .40:24 .56:34|wT5 wT5 .40:24|wT6 wT6 .36:20|wT7 wT7 .36:20|wT8 wT8 .08:4|wT9 wT9 .55:33",
                "wz1_0 wz1_0 .28:17|wz1_1 wz1_1 .30:18|wz1_2 wz1_2 .46:26|wz1_3 wz1_3 .46:27|wz1_4 wz1_4 .42:25|wz1_5 wz1_5 .12:7 .64:41|wz1_6 wz1_6 .32:19|wz1_7 wz1_7 .44:22|wz1_8 wz1_8 .44:25|wz1_9 wz1_9 .16:10 .60:36",
                "wz2_0 wz2_0 .28:15|wz2_1 wz2_1 .24:13|wz2_2 wz2_2 .40:24|wz2_3 wz2_3 .12:6|wz2_4 wz2_4 .46:28|wz2_5 wz2_5 .44:26|wz2_6 wz2_6 .28:17|wz2_7 wz2_7 .34:18|wz2_8 wz2_8 .38:22|wz2_9 wz2_9 .56:34");
            // light on his feet, and never quite upright
            d["brawl"] = new Spec { cls = "brawl", file = "reel", steer = 3.2f, tip = new Vector3(0, 0, .245f), butt = new Vector3(0, 0, -.32f), edge = new Vector3(0, 0, .245f), ends = new[] { "DC1", "DC2", "DC3" } }.Moves(
                "d1 d1 .21:12|d2 d2 .21:12|d3 d3 .23:14|d4 d4 .39:23|dLA dla .21:12|dA da .13:8|DC1 c1 .34:19|DC2 c2 .47:28|DC3 c3 .72:43|dz dz .18:11 1.14:68",
                "dk0 dk0 .44:27 1.21:73|dk1 dk1 .33:20 .83:50|dk2 dk2 .22:13 .86:52|dT3 dT3 .38:23|dT4 dT4 .24:14 .40:24 .56:34|dT5 dT5 .34:20|dT6 dT6 .68:41|dT7 dT7 .32:18|dT8 dT8 .14:8.4 1.24:74.4 1.48:89|dT9 dT9 1:60",
                "br1_0 br1_0 .38:22 .54:32|br1_1 br1_1 .28:17|br1_2 br1_2 .28:17|br1_3 br1_3 .14:7 .36:21|br1_4 br1_4 .14:6 .50:30|br1_5 br1_5 .38:22|br1_6 br1_6 .10:6 .16:8 .84:49|br1_7 br1_7 .16:8 .48:28|br1_8 br1_8 .36:21|br1_9 br1_9 .20:12 .52:31",
                "br2_0 br2_0 .36:22|br2_1 br2_1 .40:24|br2_2 br2_2 .30:18|br2_3 br2_3 .28:17|br2_4 br2_4 .38:23|br2_5 br2_5 .42:25|br2_6 br2_6 .55:33|br2_7 br2_7 .36:22 1.86:112|br2_8 br2_8 .18:11 1.20:72|br2_9 br2_9 .46:28");
            // heavy and unhurried: the scythe does the work
            d["necro"] = new Spec { cls = "necro", file = "grave", steer = 2.6f, two = true, lets = true, long_ = true, tip = new Vector3(0, -.93f, .52f), butt = new Vector3(0, 0, -.60f), edge = new Vector3(0, -.93f, .52f), chain = new[] { "g1", "g2", "g3", "g4" }, ends = new[] { "NC1", "NC2", "NC3" } }.Moves(
                "g1 g1 .30:18|g2 g2 .30:18|g3 g3 .475:28 .49:29|g4 g4 .33:20|gLA gla .25:14|gA1 ga .15:9|gA2 ga .15:9|NC1 c1 .40:24|NC2 c2 .68:41|NC3 c3 .88:54",
                "gk0 gk0 .44:26|gk1 gk1 .36:22|gk2 gk2 .34:20 .50:30|gT3 gT3 .44:26|gT4 gT4 .32:19|gT5 gT5 .24:13|gT6 gT6 .30:22 1.15:70 f74|gT7 gT7 .28:17|gT8 gT8 .10:6 .74:44|gT9 gT9 .55:33",
                "gn1_0 gn1_0 .46:28|gn1_1 gn1_1 .28:17|gn1_2 gn1_2 .16:10 .34:20|gn1_3 gn1_3 .34:20|gn1_4 gn1_4 .42:25|gn1_5 gn1_5 .34:20|gn1_6 gn1_6 .46:28|gn1_7 gn1_7 .44:26|gn1_8 gn1_8 .44:26|gn1_9 gn1_9 .20:12 .56:34",
                "gn2_0 gn2_0 .30:18|gn2_1 gn2_1 .28:17|gn2_2 gn2_2 .18:11 .36:22|gn2_3 gn2_3 .30:18|gn2_4 gn2_4 .38:23|gn2_5 gn2_5 .44:26|gn2_6 gn2_6 .40:24|gn2_7 gn2_7 .28:17 .60:36|gn2_8 gn2_8 .46:28|gn2_9 gn2_9 .32:19 .56:34");
            return d;
        }

        // ---- what the game's own data do not have: the ends of a row of attacks, a fourth blow; and who strikes more slowly strikes harder by as much ----
        static readonly HashSet<string> known = new HashSet<string>();
        static MoveD Like(string id, MoveD o, float d, float c, params HitD[] h) { return new MoveD { id = id, d = d, c = c, inv = 0, mv = o.mv, spin = new float[0], col = o.col, heavy = 1, hits = h, k = o.k }; }
        static HitD Hit(float t, float R, float arc, float dmg, float kb, float lift, string flag) { return new HitD { t = t, R = R, arc = arc, dmg = dmg, kb = kb, lift = lift, flag = flag }; }
        public static void Known()
        {
            if (!On_) return; foreach (var s in cast.Values)
            {
                if (known.Contains(s.cls)) continue; known.Add(s.cls); DB.Load(); var b = Blows.Of(s.cls); if (b == null || DB.Moves == null) { known.Remove(s.cls); continue; }
                Action<string, string, MoveD> add = (id, like, m) => { if (!DB.Moves.ContainsKey(id)) DB.Moves[id] = m; if (!b.moves.ContainsKey(id) && b.moves.ContainsKey(like)) b.moves[id] = b.moves[like]; };
                if (s.cls == "blade" && DB.Moves.ContainsKey("B3") && !DB.Moves.ContainsKey("B4"))
                {
                    MoveD a = DB.Moves["B1"], e = DB.Moves["B3"], l = DB.Moves["LA"];
                    add("B4", "B2", Like("B4", a, .86f, .62f, Hit(.33f, 3.6f, 1.1f, 34, 9, 0, "big"))); DB.Moves["B4"].mv = new[] { .16f, .33f, 10f };
                    add("LC1", "B2", Like("LC1", e, 1.0f, .72f, Hit(.44f, 3.2f, 6.2832f, 34, 7, 2, "big"))); DB.Moves["LC1"].mv = new float[0];
                    add("LC2", "B3", Like("LC2", e, 1.25f, .92f, Hit(.62f, 3.6f, 2.4f, 48, 10, 4, "big"))); DB.Moves["LC2"].mv = new[] { .30f, .60f, 7f };
                    add("LC3", "B3", Like("LC3", e, 1.6f, 1.2f, Hit(.90f, 4.0f, 3.2f, 70, 13, 5, "big"))); DB.Moves["LC3"].mv = new float[0];
                    foreach (var id in new[] { "B1", "B2", "B3", "B4", "LA" }) { var m = DB.Moves[id]; float k = Pace(id), slower = id == "B1" || id == "B2" ? .05f : 0; m.c += slower; m.d += slower; foreach (var h in m.hits) h.dmg *= (1 / k) * (m.c / (m.c - slower)); }
                }
                if (s.cls == "wizard" && DB.Moves.ContainsKey("w3") && !DB.Moves.ContainsKey("WC3")) { var o = DB.Moves["w3"]; add("WC1", "w3", Like("WC1", o, .80f, .56f)); add("WC2", "w3", Like("WC2", o, 1.0f, .70f)); add("WC3", "w3", Like("WC3", o, 1.35f, 1.0f)); }
                if (s.cls == "brawl" && DB.Moves.ContainsKey("d4") && !DB.Moves.ContainsKey("DC3"))
                {
                    var o = DB.Moves["d4"]; add("DC1", "d4", Like("DC1", o, .78f, .56f, Hit(.34f, 2.7f, 2.4f, 32, 8, 2, "big"))); DB.Moves["DC1"].mv = new[] { .16f, .34f, 7f }; add("DC2", "d4", Like("DC2", o, 1.0f, .72f, Hit(.47f, 2.8f, 6.2832f, 44, 9, 3.4f, "big"))); DB.Moves["DC2"].mv = new float[0]; add("DC3", "d4", Like("DC3", o, 1.35f, 1.02f, Hit(.72f, 3.0f, 2.8f, 62, 12, 5, "big"))); DB.Moves["DC3"].mv = new[] { .2f, .6f, 4f };
                }
                if (s.cls == "necro" && DB.Moves.ContainsKey("g3") && !DB.Moves.ContainsKey("g4"))
                {
                    MoveD a = DB.Moves["g1"], o = DB.Moves["g3"]; add("g4", "g2", Like("g4", a, .80f, .56f, Hit(.33f, 3.5f, 2.4f, 27, 5, 0, ""))); add("NC1", "g3", Like("NC1", o, .95f, .68f, Hit(.40f, 3.6f, 6.2832f, 34, 7, 2, "big"))); DB.Moves["NC1"].mv = new float[0];
                    add("NC2", "g3", Like("NC2", o, 1.25f, .92f, Hit(.68f, 3.9f, 1.8f, 46, 9, 3, "big"))); DB.Moves["NC2"].mv = new[] { .40f, .66f, 6f }; add("NC3", "g3", Like("NC3", o, 1.5f, 1.15f, Hit(.88f, 4.0f, 2.6f, 42, 10, 3, "big"))); DB.Moves["NC3"].mv = new float[0];
                }
                var c = Array.Find(DB.Classes, q => q.id == s.cls); if (c != null && s.chain != null) { bool ok = true; foreach (var id in s.chain) ok &= DB.Moves.ContainsKey(id); if (ok) c.chain = s.chain; }
            }
        }
    }
}
