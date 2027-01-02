// THERE ARE TWO MASTERIES, AND ONE OF THEM PLAYS. Grades: the ranks Novice to Grandmaster (Owen; this file, MasteryCore.cs, MasteryPage.cs, the evolved abilities). Mastery: the levels 1 to 100 with their choices (Dalton; Mastery.cs, MasteryRules.cs, MenusMastery.cs).
// Grades.On says which: the button is in the developer menu, page Hero. The other one rests: it counts nothing and changes nothing, and what was earned in it stays in its own save (Grades: a key of its own for each weapon; Mastery: in the bag, BagS.ma).
// The three upgrades of an ability come from whichever is on: with the ranks at Skilled, Expert and Master.
// Mastery of the abilities (Owen, 1 January): the more often an ability lands, the better the hero masters it: a little stronger, and its effects grow from modest to great. By Abel.
// The rules and the numbers are in MasteryCore.cs, what one reads of it in MasteryPage.cs.
// HOW IT HANGS ON THE GAME. Strength: Hero.CastOf, the one place where a cast is worked out, calls Put. Counting: Hero.Strike, Heal and Fight.In say when something came of a cast.
// Looks: Hue.Now is the row of factors for whatever makes light just now. Fight.In sets it from the cast, Fx.Add remembers it for what goes on by itself, and Fx and Flow multiply by it.
// Everybody else (enemies, the world, menus) is drawn under Hue.Usual, whose factors are all 1: nothing of theirs changes. Rings and lines on the ground that say how far something reaches are never touched.
// Grades.On false: nothing is counted, nothing is written, and every call gives back what it was given.
using System;
using System.Collections.Generic;
using UnityEngine;

namespace SpireTest
{
    /// how rich the light of a step is. S: how many sparks. W: how wide trails and beams are. Z: how large sparks, stars and the mark of a hit. L: how strong the light on things round it. A: how solid. T: how long a blade's trail hangs
    public class Hue
    {
        public readonly int step; public readonly float S, W, Z, L, A, T; Hue(int i, float s, float w, float z, float l, float a, float t) { step = i; S = s; W = w; Z = z; L = l; A = a; T = t; }
        static readonly Hue[] all = { new Hue(0, .35f, .55f, .70f, .45f, .72f, .70f), new Hue(1, .62f, .78f, .85f, .72f, .88f, .85f), new Hue(2, 1, 1, 1, 1, 1, 1), new Hue(3, 1.12f, 1.08f, 1.06f, 1.06f, 1, 1.1f), new Hue(4, 1.24f, 1.17f, 1.12f, 1.12f, 1, 1.22f), new Hue(5, 1.35f, 1.28f, 1.20f, 1.2f, 1, 1.35f) };
        /// the third step, Skilled: everything as it was before there was mastery
        public static readonly Hue Usual = all[2]; public static Hue Now = Usual;
        public static Hue At(int step) { return step < 0 ? Usual : all[Mathf.Min(step, 5)]; }
        public static Hue Of(Cast x) { return x != null && x.hue != null ? x.hue : Usual; }
        /// how many of n small things. As many as ever under Usual, and then no chance is asked either
        public static int N(int n) { float s = Now.S; if (s == 1 || n < 1) return n; float x = n * s; int k = (int)x; return UnityEngine.Random.value < x - k ? k + 1 : k; }
    }

    public static class Grades
    {
        /// who never touched the button: Dalton's levels, as they are in the game, but the ranks for whoever has earned some in them already
        static bool Given { get { return Array.Exists(WieldCore.Ids, c => PlayerPrefs.HasKey(K(c))); } } const string Key = "spire.mastery.on"; public const string Plain = "plain";
        static bool read, on; static Hero whose; static MasteryCore.Book book = new MasteryCore.Book(); static string at = ""; static bool dirty; static float keepAt; static readonly Dictionary<string, MasteryCore.Breath> breath = new Dictionary<string, MasteryCore.Breath>();
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void Begin_() { read = dirty = swing = false; whose = null; book = new MasteryCore.Book(); at = ""; breath.Clear(); pretend.Clear(); kinds = null; Hue.Now = Hue.Usual; moreAt = feetAt = 0; evenF = -1; Evolve = null; }
        public static bool On { get { if (!read) { read = true; on = PlayerPrefs.GetInt(Key, Given ? 1 : 0) == 1; } return on; } set { read = true; on = value; PlayerPrefs.SetInt(Key, value ? 1 : 0); PlayerPrefs.Save(); } }
        /// not while a test plays: tests stay the same
        static bool Live { get { return On && !In.Robot; } }

        // ---- the one clean place to ask ----
        /// how far is he with this ability: its step, 0 Novice to 5 Grandmaster. move: the name of its movement (SkillD.move), or Plain for his plain blows
        public static int Step(Hero h, string move) { if (!Live || h == null) return 2; int v; if (pretend.Count > 0 && pretend.TryGetValue(move, out v)) return v; var m = Book(h).Of(move); return m == null ? 0 : MasteryCore.StepOf(m.points); }
        /// the way to the next step, 0 to 1
        public static float Way(Hero h, string move) { if (pretend.Count > 0 && pretend.ContainsKey(move)) return Step(h, move) >= MasteryCore.Top ? 1 : 0; var m = h == null ? null : Book(h).Of(move); return m == null ? 0 : MasteryCore.Way(m.points); }
        public static string Name(int step) { return MasteryCore.Names[Mathf.Clamp(step, 0, MasteryCore.Top)]; }
        // EVOLVE 1: which design of an ability he has chosen, 0: as it was made. It stands in the save already, behind the points. Nothing sets it yet
        public static int Form(Hero h, string move) { if (!Live || h == null) return 0; var m = Book(h).Of(move); return Evolved.Played(h, move, m == null ? 0 : m.form); }
        /// Evolved.Choose: written down with the next save, which it asks for at once
        public static void Evolved_(Hero h, string move, int form) { if (!Live || h == null) return; Book(h).Make(move).form = form; dirty = true; }
        /// Blood debt: something came of this cast that State below does not see. Counts once, like a shield
        public static void Did(Hero h, Cast x) { if (!Live || h == null || x == null || x.s == null || x.hue == null) return; bool idle; float w = Near(h, out idle); Add(h, x, w, idle); }
        /// how far to this step from the very beginning, 0 to 1
        public static float Far(Hero h, string move, int step) { if (Step(h, move) >= step) return 1; var m = h == null ? null : Book(h).Of(move); return m == null ? 0 : Mathf.Clamp01((float)(m.points / MasteryCore.From[step])); }
        // EVOLVE 2: whoever makes the window for it hangs it in here. MasteryPage.cs calls it with the ability when its bar on the skill page is clicked; while it is null a click does nothing
        public static Action<string> Evolve;
        /// is it an ability that can be mastered: not the second jump, and no stat of the tree
        public static bool Can(string move) { return !string.IsNullOrEmpty(move) && move != DoubleJump.Move && !OneTree.IsStat(move); }
        public static bool Shown { get { return Live; } }
        /// the three upgrades every ability always had: one bit for each, at Skilled, Expert and Master (about 2, 8 and 25 hours; in Mastery the levels 25, 50 and 75 take as long)
        public const int FirstUp = 2; public static int Bits(Hero h, string move) { int s = h == null ? 0 : Step(h, move); return (s >= FirstUp ? 1 : 0) | (s > FirstUp ? 2 : 0) | (s > FirstUp + 1 ? 4 : 0); }

        // ---- the book: with the hero, or with the weapon, under the id of the class ----
        static string K(string cls) { return Who.P + "spire.unity." + cls + ".mastery"; }
        static MasteryCore.Book Book(Hero h) { if (h != whose) { whose = h; at = K(h.kin.id); dirty = false; book = MasteryCore.Book.Read(PlayerPrefs.GetString(at, "")); } return book; }
        /// with the rest of the hero (Game.Save, which has asked already whether anything may be written)
        public static void Save(Hero h, string key) { if (!dirty || h == null || h != whose || key != at) return; dirty = false; PlayerPrefs.SetString(key, book.Write()); }
        // another save comes in (the account, WieldSave.cs): a version that knows nothing of mastery sends none, and nobody loses what he has. Of two counts the larger stays. Who was deleted there stays deleted
        public static string[] Hold() { return Array.ConvertAll(WieldCore.Ids, c => PlayerPrefs.GetString(K(c), "")); }
        public static void Back(string[] was) { for (int i = 0; i < was.Length; i++) { string c = WieldCore.Ids[i], k = K(c); if (was[i] != "" && PlayerPrefs.HasKey(Who.P + "spire.unity." + c + ".level")) PlayerPrefs.SetString(k, MasteryCore.Book.Join(was[i], PlayerPrefs.GetString(k, ""))); } whose = null; dirty = false; }

        // ---- strength: what a step adds. Called by Hero.CastOf and nowhere else ----
        public static void Put(Hero h, Cast x)
        {
            if (!Live || !Can(x.s.move)) return; string m = x.s.move; int s = Step(h, m); x.hue = Hue.At(s); x.form = Form(h, m); // EVOLVE 3: here the cast knows its form. Another design could change x, or x.s, right here
            if (x.form > 0) Evolved.Put(x, Even); /* EVOLVE */ if (s == 0 || Even) return; switch (Kind(h.kin.id, m)) { case 'l': x.L *= MasteryCore.Grown(s); break; case 'w': x.T = Mathf.Max(Mathf.Min(x.T, .5f), x.T * MasteryCore.Sooner(s)); break; default: x.D *= MasteryCore.Grown(s); x.mend = MasteryCore.Grown(s); break; }
        }
        /// between players only the looks count: in the arena, and in the open as long as somebody stands there who can be fought
        static bool Even { get { if (evenF != Time.frameCount) { evenF = Time.frameCount; even = Duel.On; foreach (var f in Fight.Foes) if (f is PvpFoe) even = true; } return even; } } static int evenF = -1; static bool even;
        /// Strike: what his plain blows have grown by
        public static float Blow(Hero h, Cast x) { return x != null || !Live || Fight.Served || Even ? 1 : MasteryCore.Grown(Step(h, Plain)); }
        /// Heal: what heals more
        public static float Mends { get { var x = Fight.cx; return x == null ? 1 : x.mend; } }
        // what grows with an ability: h its strength (damage and healing), l how long it lasts, w how soon it is ready again. trees.json says it for the ranks; where it says "hit" of something that neither strikes nor heals, these lists know better
        static readonly string[] Lasts = { "ar2_7", "bl1_0", "bl1_4", "bl1_5", "bl2_4", "bl2_7", "br1_7", "br2_3", "cl1_6", "cl2_0", "dn2_4", "dr1_6", "dr2_4", "dr2_7", "gn1_3", "gn1_5", "gn2_7", "hT9", "hn1_2", "if1_7", "sh1_4", "sh2_0", "sh2_3", "sh2_4", "sh2_5", "wz2_4" }, Waits = { "bT5", "bl1_7", "dn2_6", "dn2_7", "dr0_2", "dr1_3", "dr2_2", "gn1_0", "hn1_6", "wl1_0", "wl2_3", "wl2_4", "wl2_8", "wz1_6" };
        static Dictionary<string, char> kinds; public static char Kind(string cls, string m)
        {
            char c; if (kinds == null) { kinds = new Dictionary<string, char>(); foreach (var id in WieldCore.Ids) { var t = OneTree.Of(id); if (t != null && t.columns != null) foreach (var q in t.columns) foreach (var n in q.skills) kinds[n.move] = n.rank == "last" ? 'l' : n.rank == "wait" ? 'w' : 'h'; } foreach (var n in Lasts) kinds[n] = 'l'; foreach (var n in Waits) kinds[n] = 'w'; } return kinds.TryGetValue(m, out c) ? c : 'h';
        }

        // ---- counting: once for each cast, when something came of it ----
        static bool swing; /// a movement begins (Hero.Begin)
        public static void Begin(Hero h, Cast x) { if (!Live) return; if (x == null) { swing = true; return; } if (x.hue != null && x.hue.step > 2 && !Steed.Riding && !Steed.Behind) Feet(h.pos + Vector3.up * h.height, Accent(h.col, h.c.id), x.hue.step); }
        /// a blow of his has struck somebody (Hero.Strike)
        public static void Landed(Hero h, Cast x, Foe f)
        {
            if (!Live) return; Evolved.Landed(h); /* EVOLVE */ if (x == null) { if (!swing || Fight.Served) return; swing = false; Gain(h, Plain, MasteryCore.Plain * Worth(h, f), f.passive); return; } if (x.s == null || x.seen.Contains(f)) return; Add(h, x, Worth(h, f), f.passive);
        }
        /// he has really won back so much (Hero.Heal, HealQuiet)
        public static void Healed(Hero h, float n) { var x = Fight.cx; if (x == null || x.s == null || n <= 0 || !Live || x.tally != null && x.tally.Any) return; x.healed += n; if (x.healed >= 2) { bool idle; float w = Near(h, out idle); Add(h, x, idle ? MasteryCore.Called : w, false); } }
        // shields, buffs, helpers and what is done to enemies without hurting them: what stands there before a piece of an ability runs and after it (Fight.In). Only until the cast has counted. NaN: nothing to look for
        public static float Before(Cast c) { return c == null || c.s == null || !Live || c.hue == null || c.tally != null && c.tally.Any || Fight.P == null ? float.NaN : State(Fight.P); }
        public static void After(Cast c, float was) { if (float.IsNaN(was) || c.tally != null && c.tally.Any || Fight.P == null || State(Fight.P) < was + .05f) return; bool idle; float w = Near(Fight.P, out idle); Add(Fight.P, c, w, idle); }
        static float State(Hero p)
        {
            float T = Fight.T, n = p.shield + Left(p.ward) + Left(p.shieldT) + Left(p.counterT) + Left(p.evadeT) + Left(p.regenT) + Left(p.rebirthT) + Left(p.wick) + Left(p.awake) + Left(p.oath) + p.bark + p.faith + Mathf.Max(0, Fight.petT); if (p.c.res == "drunk") n += p.energy; foreach (var b in p.buffs) n += Left(b.until); for (int i = 0; i < p.ready.Length; i++) n -= Left(p.ready[i]);
            foreach (var m in Fight.Minions) n += Mathf.Max(0, m.life - m.t); foreach (var l in Fight.Lamps) n += Mathf.Max(0, l.life - l.t); foreach (var f in Fight.Foes) n += Left(f.slowUntil) + Left(f.markUntil) + Left(f.plagueUntil) + Left(f.lureUntil) + Mathf.Max(0, f.burnT) + (f.st == "stun" ? 1 : 0) + Mathf.Max(0, f.max - f.hp); return n + WaySkills.Standing() + (p.c.id == WarlockWays.Cls ? WarlockWays.Standing() : 0);
        }
        static float Left(float until) { return Mathf.Max(0, Mathf.Min(until, Fight.T + 1000) - Fight.T); }
        static void Add(Hero h, Cast x, float worth, bool idle) { var t = x.tally ?? (x.tally = new MasteryCore.Tally()); float d = t.Hit(worth); if (d > 0 && Can(x.s.move)) Gain(h, x.s.move, d, idle); }
        /// an ability that somebody else repeats for him (the little fox) is not his own doing
        public static Cast Echo(Cast x) { (x.tally = new MasteryCore.Tally()).Shut(); return x; }
        /// what it is worth to strike this one
        static float Worth(Hero h, Foe f) { if (f.passive) return MasteryCore.Dummy; if (f is PvpFoe) return 1; var d = f as Duelist; if (d != null) return d.peer != null ? 1 : MasteryCore.Spar; int lv = LevelOf(f); return lv <= 0 ? 1 : MasteryCore.Gap(h.level - lv); }
        static readonly Dictionary<string, int> levels = new Dictionary<string, int>();
        static int LevelOf(Foe f) { var a = f as Animal; if (a != null) return a.K.lv; int v; if (f.name != null) { if (!levels.TryGetValue(f.name, out v)) { var k = Wild.On ? Wild.Kind(f.name) : null; if (!Wild.On) return 0; levels[f.name] = v = k != null ? k.lv : 0; } return v; } return Game.Now == Mode.Spire ? 5 + 5 * Fight.Floor : 0; }
        // the best enemy who is in a fight with him. idle: there is none, only a dummy or nobody at all
        static float Near(Hero h, out bool idle) { float w = 0; foreach (var f in Fight.Foes) if (f.Hittable && !f.passive && (!Wild.On || f.Hunting) && (f.pos - h.pos).sqrMagnitude < 625) w = Mathf.Max(w, Worth(h, f)); idle = w <= 0; return idle ? MasteryCore.Idle : w; }
        static void Gain(Hero h, string id, float points, bool idle)
        {
            if (h == null || h != Fight.P) return; var b = Book(h); var m = b.Make(id); if (idle && m.points >= MasteryCore.Taught) return; MasteryCore.Breath q; string k = h.kin.id + id; if (!breath.TryGetValue(k, out q)) breath[k] = q = new MasteryCore.Breath(); int was = MasteryCore.StepOf(m.points); m.points += q.Take(points, Time.unscaledTime); dirty = true;
            int now = MasteryCore.StepOf(m.points); if (now > was && !pretend.ContainsKey(id)) Risen(h, id, now);
        }
        /// every picture (Fight.Tick): what was won is laid down now and then, under the same conditions as Game.Save has
        public static void Tick() { Hue.Now = Hue.Usual; if (!dirty || Time.unscaledTime < keepAt) return; keepAt = Time.unscaledTime + 20; if (whose == null || whose != Fight.P || In.Robot || Who.Between || !Heroes.Has(whose.kin.id) || at != K(whose.kin.id)) return; Save(whose, at); }

        // ---- a step is reached: a quiet line, and once a little light round the hero ----
        public static string Called(Hero h, string id) { if (id == Plain) return "Plain blows"; foreach (var s in h.c.skills) if (s.move == id) return s.name; return id; }
        static void Risen(Hero h, string id, int step)
        {
            Hud.Note(Called(h, id) + ": " + Name(step), 2.4f); Sfx.Play("level", .2f); var hue = Hue.Now; Hue.Now = Hue.Usual; var a = Accent(h.col, h.c.id); Func<Vector3> on = () => h.pos + Vector3.up * h.height;
            Fx.Add(1.3f, k => { float q = Mathf.Sin(Mathf.Clamp01(k) * Mathf.PI), y = k * (2 - k); var p = on(); Fx.Ring(p + Vector3.up * .07f, .55f + .35f * y, .61f + .35f * y, a, .15f * q, .55f * q); for (int i = 0; i < 2 + step; i++) { float g = k * 5 + i * 6.2832f / (2 + step); Fx.Dot(p + new Vector3(Mathf.Sin(g) * .6f * (1 - .4f * y), .2f + 1.9f * y, Mathf.Cos(g) * .6f * (1 - .4f * y)), .07f, a, .9f * q); } }); Hue.Now = hue;
        }

        // ---- what the last three steps have and the others have not: a second colour, a second ring, a glow that stays ----
        static float moreAt, feetAt;
        /// the second colour of a hero. The Warlock stays purple
        public static Color Accent(Color c, string cls) { switch (cls) { case "warlock": return new Color(.76f, .42f, 1); case "dance": return Crimson.Hot; case "healer": return new Color(1, .82f, .87f); } float h, s, v; Color.RGBToHSV(c, out h, out s, out v); if (s < .22f) return Fx.Gold; return Color.HSVToRGB(Mathf.Repeat(h + .09f, 1), s * .72f, 1); }
        static Color Mine { get { var P = Fight.P; return P == null ? Fx.Gold : Accent(P.col, P.c.id); } }
        /// something of his bursts on the ground with this reach. What is added stays well inside it, comes softly, and not twice within half a second
        public static void More(Vector3 at, float r) { int s = Hue.Now.step; if (s < 3 || !Free(ref moreAt)) return; var a = Mine; float R = r * .74f; Ring2(at, R, a, s); if (s > 3) Flow.Ring(Fx.ElementOf(a), at, R * .3f, R * 1.1f, R * .9f, (int)(R * R * 7 + 18), a); if (s > 4) Stays(at, R, a); }
        /// a cut in the air: a thin second one within it
        public static void More(Vector3 at, float yaw, float r, float arc, float tilt) { int s = Hue.Now.step; if (s < 3 || !Free(ref moreAt)) return; var a = Mine; float sd = UnityEngine.Random.value * 40; Fx.Add(.34f + .05f * s, k => Fx.Arc(at, yaw, r * .78f, arc * .86f, tilt, a, .85f * (1 - k) * Mathf.Min(1, k * 9), Mathf.Min(1, k * 4 + .2f), sd, .09f)); if (s > 4) { var g = new Vector3(Mathf.Sin(yaw), 0, Mathf.Cos(yaw)) * r * .55f; Fx.Add(.9f, k => Fx.Dot(at + g, .8f, a, .14f * Mathf.Min(1, k * 6) * (1 - k))); } }
        static bool Free(ref float t) { if (Time.unscaledTime < t && Time.unscaledTime > t - 1) return false; t = Time.unscaledTime + .5f; return true; }
        static void Ring2(Vector3 at, float R, Color a, int s) { at.y += .05f; Fx.Add(.55f + .08f * s, k => { float e = 1 - (1 - k) * (1 - k), q = Mathf.Min(1, k * 7) * (1 - k); Fx.Ring(at, R * e * .90f, R * e, a, 0, .75f * q); if (s > 4) Fx.Ring(at, R * e * .62f, R * e * .68f, a, 0, .5f * q); }); }
        static void Stays(Vector3 at, float R, Color a) { at.y += .04f; Fx.Add(1.7f, k => Fx.Ring(at, 0, R, a, .13f * Mathf.Min(1, k * 5) * (1 - k) * (1 - k), 0)); }
        /// under the feet of whoever begins an ability he masters: small, so that nobody takes it for its reach
        static void Feet(Vector3 at, Color a, int s) { if (!Free(ref feetAt)) return; Fx.Add(.5f + .07f * s, k => { float q = Mathf.Min(1, k * 7) * (1 - k); var p = at + Vector3.up * .07f; Fx.Ring(p, .60f, .66f, a, .1f * q, .6f * q); if (s > 3) for (int i = 0; i < 3; i++) Fx.Ring(p, .76f, .81f, a, .5f * q, .5f * q, true, i * 2.0944f + k * 2, 1.1f); if (s > 4) Fx.Ring(p, 0, .6f, a, .16f * q, .02f * q); }); }
        /// what lies on the ground for a while: inside its true edge a second colour turns the other way
        public static void Lying(Zone z, Vector3 g, float A) { int s = Hue.Now.step; if (s < 3) return; var a = Mine; for (int i = 0; i < 3; i++) Fx.Ring(g, z.r * .52f, z.r * .555f, a, .32f * A, .32f * A, true, -Fight.T * .5f + i * 2.0944f, .55f + .1f * s); if (s > 4) Fx.Ring(g, 0, z.r * .5f, a, .07f * A, .01f * A); }
        /// what the hero does just now: of an ability its step, of a plain blow that of his plain blows, otherwise as ever
        public static Hue Of(Hero h) { if (!Live || !h.Striking) return Hue.Usual; var x = h.Using; return x != null ? Hue.Of(x) : Hue.At(Step(h, Plain)); }

        // ---- with friends ----
        /// for the flags of his moment: how far he is with the blow he strikes. 0: nothing to say
        public static int Said(Hero h) { return !Live || !h.Striking ? 0 : MasteryCore.ToNet(Of(h).step); }
        /// somebody else begins a blow. step: what his game said, -1 nothing
        public static Hue Seen(string cls, Vector3 at, int flags) { int s = On ? MasteryCore.FromNet(flags) : -1; if (s > 2) Feet(at, Accent(Fx.Of(cls), cls), s); return Hue.At(s); }

        // ---- the developer menu: steps that are only played. What is counted and saved goes on underneath and is never changed by it ----
        static readonly Dictionary<string, int> pretend = new Dictionary<string, int>(); public static bool Pretending { get { return pretend.Count > 0; } }
        static IEnumerable<string> Bar(Hero h) { for (int i = 0; i < 10 + Boxes.N; i++) { int k = Boxes.Skill(h, i); if (k >= 0 && k < h.c.skills.Length && Can(h.c.skills[k].move)) yield return h.c.skills[k].move; } yield return Plain; }
        public static void Play(Hero h, int step) { foreach (var m in new List<string>(Bar(h))) pretend[m] = step; }
        public static void PlayMore(Hero h) { int top = 0; foreach (var m in new List<string>(Bar(h))) { int s = Mathf.Min(MasteryCore.Top, Step(h, m) + 1); pretend[m] = s; top = Mathf.Max(top, s); } Risen(h, Plain, top); }
        public static void Mine_() { pretend.Clear(); }
        /// the two buttons of the developer menu that do change the save (Owen, 1 January): every ability of every weapon to the last step, or all of it back to the beginning, evolved versions too
        public static int All(Hero h, bool master)
        {
            if (!Live || h == null || Who.Between || h != Fight.P) return 0; pretend.Clear(); Book(h); int n = 0; foreach (var c in WieldCore.Ids)
            {
                bool mine = c == h.kin.id; if (!mine && !Wield.On && !Heroes.Has(c)) continue; if (!master) { if (mine) { whose = h; at = K(c); book = new MasteryCore.Book(); } PlayerPrefs.DeleteKey(K(c)); n++; continue; }
                var b = mine ? book : MasteryCore.Book.Read(PlayerPrefs.GetString(K(c), "")); var l = new List<string>(Combat.Moves(c)) { Plain }; if (mine) foreach (var s in h.c.skills) if (!l.Contains(s.move)) l.Add(s.move);
                foreach (var m in l) if (m == Plain || Can(m)) { var k = b.Make(m); k.points = Math.Max(k.points, MasteryCore.From[MasteryCore.Top]); n++; } PlayerPrefs.SetString(K(c), b.Write());
            }
            dirty = false; PlayerPrefs.Save(); return n;
        }
    }

    // ---- what the ways keep to themselves: what of it stands just now. Only for Grades.State ----
    public static partial class WaySkills
    {
        static float Left_(float t) { return Mathf.Max(0, t - Fight.T); }
        internal static float Standing()
        {
            float n = Left_(raiseT) + Left_(fastT) + Left_(eyeT) + Left_(cockT) + Left_(zealT) + Left_(bankT) + Left_(summerT) + Left_(wordT) + Left_(nightT) + Left_(goneT) + Left_(slipT) + Left_(quietT) + Left_(carrierT) + Left_(missT) + Left_(swayT) + Left_(pitchT); foreach (var q in poles) n += Left_(q.until);
            foreach (var e in minds) { var m = e.Value; n += Left_(m.caught) + Left_(m.wet) + Left_(m.lureT) + Left_(m.weakT) + Left_(m.seam) + Left_(m.asleep) + Left_(m.charmT) + Left_(m.tieT) + Left_(m.stopT) + m.feather + m.rot + m.yawn + m.crack + m.scr; } return n;
        }
    }
    public static partial class WarlockWays
    {
        internal static float Standing() { float n = Left_(hideUntil) + Left_(loanUntil); foreach (var f in fiends) n += 1 + Left_(f.fed) + f.hp * .05f; foreach (var t in ties) n += t.k + .2f * Left_(t.until); return n; }
        static float Left_(float t) { return Mathf.Max(0, t - Fight.T); }
    }
}
