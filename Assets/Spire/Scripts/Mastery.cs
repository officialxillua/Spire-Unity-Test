// The mastery of the abilities in the game: what the hero has learned, what his choices do to a use, and what they leave on the enemies. All numbers: MasteryRules.cs. The panel on the skill page: MenusMastery.cs.
// Hero.CastOf asks Apply, Hero.Strike asks Deal and tells Landed, Hero.Begin tells Begun, Hero.TakeHit asks Soften. Nothing of it counts in a duel but the three old upgrades.
// Kept in the bag of each hero (BagS.ma): "S0:1234.5:qB.......", the ability, its experience and what was chosen at 10, 20 ... 90.
using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

namespace SpireTest
{
    /// what the choices of one ability give together
    public class MasterySet { public float D = 1, R = 1, L = 1, C = 1, A = 1, cut, exec, open, lord, lucky, bleed, burn, slow, weak, crack, guard, leech, shield, swift, tough, energy, rage, heal, frenzy; public char crown; public bool help; public string move; public float cd; }

    public static class Mastery
    {
        public class Entry { public string move; public float xp; public int level = 1, dry; public readonly char[] picks = new char[MasteryRules.Choices]; public MasterySet set; public string[] deck; public SkillD s; public MasteryRules.Can can; }
        static readonly Dictionary<string, Entry> all = new Dictionary<string, Entry>(); static BagS of; static bool dirty; static float keep;
        class Wound { public Foe f; public float per, until, next; public bool fire; } static readonly List<Wound> wounds = new List<Wound>(); class Soft_ { public Foe f; public float by, until; } static readonly List<Soft_> soft = new List<Soft_>();
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void Anew() { all.Clear(); of = null; dirty = false; wounds.Clear(); soft.Clear(); }

        /// is this the hero whose abilities learn? Not in tests, not the other one in a duel
        public static bool For(Hero h) { return h != null && Menus.On && !In.Robot && Game.I != null && h == Game.I.hero && Bag.Class == h.kin.id; }
        static void Read()
        {
            var b = Bag.Me; if (b == of) return; of = b; all.Clear(); dirty = false; if (b.ma == null) return;
            foreach (var l in b.ma) { var q = (l ?? "").Split(':'); float x; if (q.Length != 3 || q[0] == "" || !float.TryParse(q[1], NumberStyles.Float, CultureInfo.InvariantCulture, out x) || !(x >= 0)) continue; var e = new Entry { move = q[0], xp = Mathf.Min(x, MasteryRules.Full) }; e.level = MasteryRules.Level(e.xp); for (int i = 0; i < e.picks.Length; i++) e.picks[i] = i < q[2].Length && q[2][i] != '.' ? q[2][i] : '\0'; all[e.move] = e; }
        }
        /// Bag.Save asks for it, just before it writes
        public static void Pack(BagS b) { if (b != of || !dirty) return; dirty = false; var o = new List<string>(); foreach (var e in all.Values) if (e.xp > 0) o.Add(e.move + ":" + e.xp.ToString("0.#", CultureInfo.InvariantCulture) + ":" + new string(Array.ConvertAll(e.picks, c => c == '\0' ? '.' : c))); b.ma = o.ToArray(); }
        public static Entry Of(string move) { Read(); Entry e; if (!all.TryGetValue(move ?? "", out e)) all[move ?? ""] = e = new Entry { move = move ?? "" }; return e; }
        public static Entry Of(SkillD s)
        {
            var e = Of(s.move); if (e.deck != null && e.s == s) return e; e.s = s; var c = new MasteryRules.Can { cd = s.cd, help = MasteryRules.Helps(s.move), res = Fight.P == null ? "energy" : Fight.P.c.res == "mana" ? "mana" : Fight.P.c.res == "drunk" ? "drink" : "energy" };
            for (int i = 0; i < s.mods.Length && i < 3; i++) { var m = s.mods[i]; if (m.R != 1) c.reach = true; if (m.L != 1) c.last = true; } bool same = e.deck != null && e.can.Equals(c); e.can = c; if (!same) { e.deck = MasteryRules.Deal(s.move, c); e.set = null; } return e;
        }
        public static int Level(string move) { return Of(move).level; }
        /// the three upgrades every ability always had: one bit for each that has been reached
        public static int Bits(string move) { if (Grades.On) return Grades.Bits(Game.I != null ? Game.I.hero : null, move); /* GRADES: Owen's ranks are switched on instead (Grades.cs) */ int l = Level(move); return (l >= 25 ? 1 : 0) | (l >= 50 ? 2 : 0) | (l >= 75 ? 4 : 0); }
        /// is there a step that has been reached where nothing was chosen yet
        public static int Waiting(Entry e) { if (Grades.On) return 0; /* GRADES */ for (int i = 0; i < e.picks.Length; i++) if (e.level >= (i + 1) * 10 && e.picks[i] == '\0') return (i + 1) * 10; return 0; }

        // ---- choices ----
        /// null: done. Otherwise why not. Changing one costs marks
        public static string Choose(Entry e, int step, char k)
        {
            int i = MasteryRules.Choice(step); if (e.level < step) return "Needs skill level " + step; if (e.picks[i] == k) return null; if (e.deck == null || e.deck[i].IndexOf(k) < 0) return "Not one of the three"; if (Busy) return "Not in a fight";
            if (e.picks[i] != '\0') { int p = MasteryRules.Price(step); if (Bag.Me.m < p) return "Needs " + p + " marks"; Bag.Me.m -= p; } e.picks[i] = k; e.set = null; dirty = true; Bag.Save(); return null;
        }
        static bool Busy { get { return Duel.On || Near(); } }
        static MasterySet Made(Entry e)
        {
            if (e.set != null) return e.set; var o = e.set = new MasterySet { move = e.move, help = e.can.help, cd = e.can.cd, crown = e.level >= MasteryRules.Top ? MasteryRules.Crown(e.move, e.can.help) : '\0' };
            for (int i = 0; i < e.picks.Length; i++)
            {
                if (e.picks[i] == '\0' || e.level < (i + 1) * 10) continue; float v = MasteryRules.Of(e.picks[i], i, e.can).v; switch (e.picks[i])
                {
                    case 'q': o.A += v; break; case 'c': o.cut += v; break; case 'e': o.C *= 1 - v; break; case 'd': o.D += v; break; case 'x': o.exec += v; break; case 'o': o.open += v; break; case 'b': o.lord += v; break; case 'y': o.lucky += v; break; case 'r': o.R += v; break; case 'l': o.L += v; break;
                    case 'B': o.bleed += v; break; case 'F': o.burn += v; break; case 'S': o.slow += v; break; case 'W': o.weak += v; break; case 'A': o.crack += v; break; case 'G': o.guard += v; break;
                    case 'L': o.leech += v; break; case 'H': o.shield += v; break; case 'V': o.swift += v; break; case 'T': o.tough += v; break; case 'E': o.energy += v; break; case 'R': o.rage += v; break; case 'P': o.heal += v; break; case 'K': o.frenzy += v; break;
                }
            }
            return o;
        }
        /// what one use of it becomes
        public static void Apply(Cast x)
        {
            if (Grades.On /* GRADES */ || Duel.On || x.s == null || DoubleJump.Is(x.s)) return; var o = x.ms = Made(Of(x.s)); x.D *= o.D; x.R *= o.R; x.L *= o.L; x.C *= o.C; x.A *= o.A; if (!o.help) x.g += o.energy; float cut = o.cut;
            if (o.crown == 'g') { if (Of(x.s).can.last) { x.L *= 1.5f; x.T *= .8f; } else x.T *= .65f; } else if (o.crown == 'n') x.C = 0; if (x.s.cd > 0) { float least = Mathf.Min(x.T, .45f); x.T = Mathf.Max(least, x.T - cut / x.s.cd); }
        }
        /// the same numbers for a page: upgrades that were reached, and every choice
        public static Cast Shown(SkillD s) { var x = new Cast { s = s }; int bits = Bits(s.move); for (int i = 0; i < 3 && i < s.mods.Length; i++) if ((bits >> i & 1) == 1) { var m = s.mods[i]; x.C *= m.C; x.T *= m.T; } if (s.mods.Length > 3) { x.C *= s.mods[3].C; x.T *= s.mods[3].T; } Apply(x); return x; }

        // ---- in a fight ----
        static bool Near() { var P = Fight.P; if (P == null || !Fight.Active) return false; foreach (var f in Fight.Foes) if (f.Alive && !f.passive && (!Wild.On || f.Hunting) && (f.pos - P.pos).sqrMagnitude < 22 * 22) return true; return false; }
        static bool Great(Foe f) { return f.boss; }
        /// how much harder this blow is
        public static float Deal(Hero h, Cast x, Foe f)
        {
            var o = x.ms; float k = f.max > 0 ? f.hp / f.max : 1, m = 1; if (k < .3f) m += o.exec; if (k > .8f) m += o.open; if (Great(f)) m += o.lord; if (o.lucky > 0 && UnityEngine.Random.value < o.lucky) { m *= 2; Pops.Say(f.pos + Vector3.up * (2.4f + f.height), "Lucky", Pops.Good); }
            if (o.crown == 'x' && k < .2f) m *= Great(f) ? 1.4f : 20; if (o.crown == 's' && f.st == "stun") m *= 1.3f; return m;
        }
        /// it has hit. first: this one for the first time in this use
        public static void Landed(Hero h, Cast x, Foe f, float dmg, bool first)
        {
            var o = x.ms; int n = x.seen.Count; if (first && !o.help && !f.passive) Learn(x.s, MasteryRules.Gain(x.s.cd, n) * (f.Lv > 0 && f.Lv < h.level - MasteryRules.Far ? MasteryRules.Weak : 1));
            if (first && !o.help)
            {
                float by = Mathf.Min(.5f, o.slow); if (by > 0) f.Slow(by, 2); if (o.weak > 0) Weaken(f, o.weak); if (o.crack > 0) Crack(f, o.crack); if (o.bleed > 0) Hurt(f, dmg * o.bleed, 2, false); if (o.burn > 0) Hurt(f, dmg * o.burn, 3, true); if (n == 1) Gifts(h, x);
                if (o.crown == 'b' && n == 1) h.AddBuff("ma_feast", 4, 1, 1, 1, 1, .12f, 0, 0, false); if (o.crown == 'r' && n == 1 && UnityEngine.Random.value < .25f) { int i = Array.FindIndex(h.c.skills, s => s != null && s.move == x.s.move); if (i >= 0 && i < h.ready.Length) { h.ready[i] = 0; Pops.Say(h.pos + Vector3.up * 2.3f, "Again!", Pops.Good); } }
            }
            float wear = o.guard + (o.crown == 's' ? 1 : 0); if (wear > 0 && f.boss && f.st != "stun" && !Fight.Served && !NetFoes.Remote && f.Alive) { f.po -= dmg * .33f * wear / Mathf.Max(1, f.max / (2375f * Foe.Life)); if (f.po <= 0) f.Break(); }
            if (o.crown == 'f') { if (Fight.T > speedT) speed = 0; speed = Mathf.Min(10, speed + 1); speedT = Fight.T + 5; h.AddBuff("ma_momentum", 5, 1 + .03f * speed, 1, 1, 1, 0, 0, 0, false); }
            if (o.crown == 'e' && dmg > 1) { float d = dmg * .35f, a = h.a; Fight.Later(.45f, () => { if (f.Hittable) Fight.Soft(() => f.Hurt(d, a, 1, 0, false)); }); }
            if (o.crown == 'c' && dmg > 1) { Foe to = null; float best = 6 * 6; foreach (var q in Fight.Foes) { if (q == f || !q.Hittable) continue; float d = (q.pos - f.pos).sqrMagnitude; if (d < best) { best = d; to = q; } } if (to != null) { var t = to; float d = dmg * .5f; var way = to.pos - f.pos; float a = Mathf.Atan2(way.x, way.z); Fx.Strip(f.Chest, t.Chest, .09f, .02f, h.col, .9f, 0); Fight.Later(.10f, () => { if (t.Hittable) Fight.Soft(() => t.Hurt(d, a, 2, 0, false)); }); } }
        }
        static int speed; static float speedT;
        static void Gifts(Hero h, Cast x)
        {
            var o = x.ms; if (o.leech > 0) h.AddBuff("ma_leech", 2, 1, 1, 1, 1, o.leech, 0, 0, false); if (o.shield > 0) Shield(h, o.shield, 3); if (o.swift > 0) h.AddBuff("ma_swift", 2, 1, 1 + o.swift, 1, 1, 0, 0, 0, false); if (o.tough > 0) h.AddBuff("ma_tough", 3, 1, 1, 1 - Mathf.Min(.4f, o.tough), 1, 0, 0, 0, false);
            if (o.rage > 0) h.AddBuff("ma_rage", 3, 1 + o.rage, 1, 1, 1, 0, 0, 0, false); if (o.frenzy > 0) h.AddBuff("ma_frenzy", 3, 1, 1, 1, 1 + o.frenzy, 0, 0, 0, false); if (o.heal > 0) h.HealQuiet(o.heal);
        }
        static void Shield(Hero h, float n, float s) { h.shield = h.shieldT > Fight.T ? Mathf.Max(h.shield, n) : n; h.shieldT = Mathf.Max(h.shieldT, Fight.T + s); }
        /// it is being used
        public static void Begun(Hero h, Cast x)
        {
            var o = x.ms; if (o.crown == 'w') Shield(h, 25, 4); bool fight = Near(); var e = Of(x.s);
            if (o.help) { Gifts(h, x); if (o.energy > 0) h.Gain(o.energy); foreach (var f in Fight.Foes) if (f.Hittable && (f.pos - h.pos).sqrMagnitude < 36) { if (o.slow > 0) f.Slow(Mathf.Min(.5f, o.slow), 2); if (o.weak > 0) Weaken(f, o.weak); if (o.crack > 0) Crack(f, o.crack); } if (fight) Learn(x.s, MasteryRules.Gain(x.s.cd, 1)); }
            // one that should hit, but never did in six uses in the middle of a fight, does its work in another way: then its use counts
            else if (fight && e.xp <= 0 && ++e.dry > 6) Learn(x.s, MasteryRules.Gain(x.s.cd, 1));
        }
        static void Crack(Foe f, float by) { float d = 1 + by; if (f.markUntil > Fight.T && f.markD > d) return; f.markD = d; f.markUntil = Fight.T + 3; }
        static void Weaken(Foe f, float by) { by = Mathf.Min(.5f, by); foreach (var q in soft) if (q.f == f) { q.by = q.until > Fight.T ? Mathf.Max(q.by, by) : by; q.until = Fight.T + 3; return; } soft.Add(new Soft_ { f = f, by = by, until = Fight.T + 3 }); }
        public static float Soften(Foe f) { if (f == null || soft.Count == 0) return 1; foreach (var q in soft) if (q.f == f && q.until > Fight.T) return 1 - q.by; return 1; }
        static void Hurt(Foe f, float per, float s, bool fire) { foreach (var w in wounds) if (w.f == f && w.fire == fire) { w.per = w.until > Fight.T ? Mathf.Max(w.per, per) : per; w.until = Fight.T + s + .05f; return; } wounds.Add(new Wound { f = f, per = per, until = Fight.T + s + .05f, next = Fight.T + .5f, fire = fire }); }
        static readonly Color Blood = new Color(.85f, .10f, .14f);
        public static void Tick(Hero h, float dt)
        {
            if (h != Fight.P) return; float T = Fight.T; for (int i = soft.Count - 1; i >= 0; i--) if (soft[i].until < T || !soft[i].f.Alive) soft.RemoveAt(i);
            for (int i = wounds.Count - 1; i >= 0; i--) { var w = wounds[i]; if (w.until < T || !w.f.Alive || w.next > T + 2) { wounds.RemoveAt(i); continue; } if (T < w.next) continue; w.next = T + .5f; Fx.Burst(w.f.Chest, 4, w.fire ? Fx.Fire : Blood, 2, 4); if (w.f.Hittable) Fight.Soft(() => w.f.Hurt(w.per * .5f, w.f.a + Mathf.PI, 0, 0, false)); }
            if (dirty && (keep += dt) > 30) { keep = 0; if (For(h)) Bag.Save(); }
        }

        // ---- learning ----
        static void Learn(SkillD s, float n)
        {
            if (n <= 0 || Duel.On) return; var e = Of(s); if (e.level >= MasteryRules.Top) return; e.xp = Mathf.Min(MasteryRules.Full, e.xp + n); dirty = true; int was = e.level; e.level = MasteryRules.Level(e.xp); if (e.level == was) return; e.set = null; Bag.Save(); int step = 0; foreach (int q in MasteryRules.Steps) if (q > was && q <= e.level) step = q; if (step == 0) return;
            Sfx.Play("level", .5f); Hud.Note(s.name + (step == 100 ? " is mastered! Level 100" : MasteryRules.Fixed(step) >= 0 ? ", skill level " + step + ": a new upgrade" : ", skill level " + step + ": choose a bonus"), 3);
        }
        /// for the dev menu: every ability of this hero this many levels up, or down to 1
        public static void Dev(IEnumerable<SkillD> S, int levels) { Read(); foreach (var s in S) { if (s == null || DoubleJump.Is(s) || OneTree.IsStat(s.move)) continue; var e = Of(s); e.level = levels < -99 ? 1 : Mathf.Clamp(e.level + levels, 1, MasteryRules.Top); e.xp = e.level >= MasteryRules.Top ? MasteryRules.Full : MasteryRules.From(e.level) + (e.level > 1 ? .5f : 0); if (levels < -99) for (int i = 0; i < e.picks.Length; i++) e.picks[i] = '\0'; e.set = null; } dirty = true; Bag.Save(); }
    }
}
