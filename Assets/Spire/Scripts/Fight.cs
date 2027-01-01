// The fight as a whole: who is in it, what flies, what lies on the ground, what happens later, waves and pay.
using System;
using System.Collections.Generic;
using UnityEngine;

namespace SpireTest
{
    // what a skill's chosen upgrades add up to
    public class Cast { public SkillD s; public MasterySet ms; /* Mastery.cs */ public float A = 1, R = 1, D = 1, T = 1, C = 1, L = 1, k = 1, g, b, slow, H, i, v, h, l, u, w; public int num; public bool x; public readonly HashSet<Foe> seen = new HashSet<Foe>(); public int paid; public Hue hue; public MasteryCore.Tally tally; public float mend = 1, healed; public int form; /* MASTERY: how it looks, whether it has counted, what its heals have grown by; EVOLVE: its design, 0 as made */ }
    public class Buff { public string key; public float until, D = 1, S = 1, G = 1, A = 1, H, E, F; }
    public class Shot { public Vector3 p; public float a, sp = 20, dmg, r = .45f, life = 1.2f, t, kb = 3, lift, aoe, s = 1, back, turn = 5, drain, up; public bool pierce, big, home, fair; /* fair: looks for nobody by itself (Combat.cs) */ public Color c = Color.white; public Foe tg; public readonly HashSet<Foe> hit = new HashSet<Foe>(); public Cast cx; public Action<Vector3> on; public bool returning, soft; public Hue hue; /* MASTERY */
        // for the skills that throw something of their own: no strip and no dots, drawn by look, tidied up by gone; onHit takes the place of the blow; fall: how fast it sinks
        public bool bare; public float tilt, fall; public Action<Shot> look, gone; public Action<Shot, Foe> onHit; }
    public class Zone { public Vector3 p; public float r, life, tick, t, q, pull; public int n; public Color c; public Action<Zone> fn, end; public Cast cx; public bool quiet; }
    public class Minion { public Rig rig; public Vector3 p; public float a, t, life, cool, swing, leap, postT, face, rush, big; public Vector3 post; public bool spade; }
    public class Lamp { public Vector3 p; public float t, life, heal, r; }

    public static class Fight
    {
        public static Hero P; public static readonly List<Foe> Foes = new List<Foe>(); public static readonly List<Shot> Shots = new List<Shot>(); public static readonly List<Zone> Zones = new List<Zone>(); public static readonly List<Orb> Orbs = new List<Orb>(); public static readonly List<Minion> Minions = new List<Minion>(); public static readonly List<Lamp> Lamps = new List<Lamp>();
        class Due { public float t; public Action f; public Cast cx; } static readonly List<Due> due = new List<Due>();
        public static float T, stop, trauma, clock; public static int Floor = 1, Wave; public static Cast cx; public static Foe Lock, Pet; public static bool Won; static float breather; public static float petT, petCool; public static bool Active;
        public static Color FloorCol { get { return DB.Floors[Floor - 1].Col; } }
        public static string BossName { get { return DB.Floors[Floor - 1].boss.Split(',')[0]; } }
        public static Foe Boss { get { foreach (var f in Foes) if (f.boss && f.Alive && (f.name == null || f.Hunting)) return f; return null; } }

        public static void Clear()
        {
            foreach (var f in Foes) f.Remove(); foreach (var m in Minions) m.rig.Destroy(); Foes.Clear(); Shots.Clear(); Zones.Clear(); Orbs.Clear(); Minions.Clear(); Lamps.Clear(); due.Clear(); WaySkills.Clear(); Lords.Reset(); Fx.Clear(); Lock = null; stop = trauma = 0; petT = 0; cx = null; Active = false; Won = false; practice = false;
        }
        // a new Play: what the last one left behind no longer exists
        public static void Reset() { Foes.Clear(); Minions.Clear(); Pet = null; P = null; T = breather = 0; Floor = 1; Wave = 0; Clear(); }
        public static void Start(int floor) { Clear(); Floor = floor; Active = true; clock = 0; StartWave(1); }
        // the training dummy: a warrior who only stands there and never tires
        public static void Practice() { Active = true; Wave = 0; practice = true; Foes.Add(new Foe("grunt", new Vector3(0, 0, 2), 1) { passive = true, hp = 99999, max = 99999 }); }
        static bool practice;
        public static void StartWave(int n)
        {
            if (n > 1 && Menus.On && !SpireTest.In.Robot && !Foes.Exists(f => f.Alive)) Quests.Do("wave"); /* whoever tries a wave again after a fall has not cleared one */ foreach (var f in Foes) f.Remove(); Foes.Clear(); Orbs.Clear(); Hazard.All.Clear(); Wave = n; var L = DB.Wave(Floor, n); var F = DB.Floors[Floor - 1];
            for (int i = 0; i < L.Length; i++) { float a = (i - (L.Length - 1) / 2f) * .5f; bool boss = L[i] == "boss"; Foes.Add(new Foe(L[i], new Vector3(Mathf.Sin(a) * 7, 0, boss ? 7 : Mathf.Min(12, Mathf.Cos(a) * 7 + (L[i] == "caster" ? 4 : 0))), Floor)); }
            Hud.Note(n == 1 ? "Level " + Floor + ": " + F.n : n == 4 ? F.boss : n == 2 ? "Wave two" : "Wave three", 2.4f); if (n == 4) Later(2.4f, () => Hud.Note(F.tip, 4.5f));
        }
        public static void Paid(Foe f) { var hue = Hue.Now; Hue.Now = Hue.Usual; try { Paid_(f); } finally { Hue.Now = hue; } } // MASTERY: what the reward shows is not the ability's
        static void Paid_(Foe f) { if (f.paid != null) { f.paid(); return; } if (Menus.On && !SpireTest.In.Robot) { Quests.Do("kill", f.boss ? "lord" : f.type); if (f.boss) { Quests.Do("kill", "boss"); Quests.Do("kill", BossName); } } P.GainXp(Mathf.RoundToInt((f.boss ? 120 : f.type == "caster" ? 12 : 10) * (1 + .25f * (Floor - 1))), true /* TREE: also for the weapon */); }

        public static void Later(float t, Action f) { due.Add(new Due { t = T + t, f = f, cx = cx }); }
        public static void Stop(float s) { stop = Mathf.Max(stop, s); }
        public static void Shake(float s) { trauma = Mathf.Min(1, Mathf.Max(trauma, s)); }
        public static void In(Cast c, Action f) { var o = cx; var hue = Hue.Now; cx = c; if (c != null) Hue.Now = Hue.Of(c); float was = Grades.Before(c); try { f(); } finally { Grades.After(c, was); Hue.Now = hue; cx = o; } } // MASTERY: its light, and whether something came of it

        public static Foe Near(Vector3 at, float R, float yaw, float arc)
        {
            Foe b = null; float bs = 1e9f;
            foreach (var f in Foes) { if (!f.Hittable) continue; var d = f.pos - at; d.y = 0; float D = d.magnitude, o = Mathf.Abs(Mathf.DeltaAngle(Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg, yaw * Mathf.Rad2Deg)) * Mathf.Deg2Rad; if (D - f.r < R && o < arc && D + o * 2.4f < bs) { bs = D + o * 2.4f; b = f; } }
            return b;
        }

        public static void Tick(float real)
        {
            Grades.Tick(); /* MASTERY */ float dt = real; if (stop > 0) { stop -= real; dt *= .08f; } T += dt; trauma = Mathf.Max(0, trauma - real * 1.7f);
            for (int i = 0; i < due.Count; i++) if (due[i].t <= T) { var d = due[i]; due.RemoveAt(i--); In(d.cx, d.f); }
            Mark_.FightHero.Begin(); P.Tick(dt); Mark_.FightHero.End(); // Otto 6/01: marks for the profiler, nothing else
            if (Active)
            {
                clock += dt; Mark_.FightFoes.Begin(); for (int i = 0; i < Foes.Count; i++) { Lords.Tick(Foes[i], dt); Foes[i].Tick(dt); } Mark_.FightFoes.End(); Foes.RemoveAll(f => f.gone); Hazard.TickAll(dt); TickOrbs(dt);
                if (!P.down && !Won && !practice && !Wild.On && !Duel.On) { bool any = false; foreach (var f in Foes) if (f.Alive) { if (f.helper && Boss == null && Wave == 4) f.Hurt(9999, 0, 0, 0, true); else any = true; } if (!any) { breather += dt; if (breather > 1.6f) { breather = 0; if (Wave < 4) { P.Heal(30); StartWave(Wave + 1); } else { Won = true; Hazard.All.Clear(); P.GainXp(100 + 40 * Floor); Game.I.FloorWon(); } } } else breather = 0; }
            }
            Mark_.FightRest.Begin(); TickShots(dt); TickZones(dt); TickMinions(dt); WaySkills.Tick(dt); Fx.Tick(dt); Pops.Tick(real); Mark_.FightRest.End();
        }

        static void TickOrbs(float dt)
        {
            for (int i = Orbs.Count - 1; i >= 0; i--)
            {
                var o = Orbs[i]; o.t += dt; o.p += o.v * dt; if (Cave.Stone(o.p)) o.t = 99; if (!o.back) o.p.y = Mathf.Lerp(o.p.y, Wild.Y(o.p.x, o.p.z) + 1.1f, 3 * dt); Fx.Dot(o.p, .38f, o.c, .9f); Fx.Dot(o.p, .16f, Fx.White, 1); if (UnityEngine.Random.value < dt * 30) Fx.Burst(o.p, 1, o.c, .6f, 0, .4f);
                bool end = o.t > 3.2f || (Wild.On ? (o.p - P.pos).magnitude > 40 : new Vector2(o.p.x, o.p.z).magnitude > (Duel.On ? 27.5f : 16));
                if (o.back) { foreach (var f in Foes) if (f.Hittable && (f.Chest - o.p).magnitude < f.r + .7f) { f.Hurt(o.dmg * 2.2f * Hero.Hard, Mathf.Atan2(o.v.x, o.v.z), 6, 1, true); end = true; break; } }
                else if ((P.pos + Vector3.up * (1 + P.height) - o.p).magnitude < .75f)
                {
                    int r = P.TakeHit(o.dmg, o.p - o.v * .1f, false, null, false);
                    if (r == 2) { o.back = true; o.t = 0; o.v = o.from != null && o.from.Alive ? (o.from.Chest - o.p).normalized * 17 : -o.v * 1.8f; o.c = Fx.Teal; } else if (r == 1) end = true;
                }
                if (end) { Fx.Burst(o.p, 8, o.c, 3); Orbs.RemoveAt(i); }
            }
        }
        static void TickShots(float dt)
        {
            for (int i = Shots.Count - 1; i >= 0; i--)
            {
                if (i >= Shots.Count) continue; var s = Shots[i]; s.t += dt; Vector3 f = new Vector3(Mathf.Sin(s.a), 0, Mathf.Cos(s.a));
                if (s.back > 0 && !s.returning && s.t > s.back) { s.returning = true; s.hit.Clear(); }
                if (s.returning) { var h = P.pos + Vector3.up * 1.1f - s.p; if (h.magnitude < .9f) { Drop(i, s); continue; } s.a = Mathf.Atan2(h.x, h.z); f = h.normalized; }
                else if (s.home) { if (s.tg == null || !s.tg.Hittable) s.tg = s.fair ? null : Near(s.p, 9, s.a, .8f); if (s.tg != null) { var h = s.tg.pos - s.p; float w = Mathf.DeltaAngle(s.a * Mathf.Rad2Deg, Mathf.Atan2(h.x, h.z) * Mathf.Rad2Deg) * Mathf.Deg2Rad; s.a += Mathf.Clamp(w, -s.turn * dt, s.turn * dt); f = new Vector3(Mathf.Sin(s.a), 0, Mathf.Cos(s.a)); s.p.y = Mathf.Lerp(s.p.y, s.tg.Chest.y + s.tg.height, 8 * dt); } }
                var q = s.p; s.p += f * s.sp * dt; if (Wild.On && !s.home) s.p.y += Wild.Y(s.p.x, s.p.z) - Wild.Y(q.x, q.z); if (s.fall != 0) s.p.y -= s.fall * dt; Hue.Now = s.hue ?? Hue.Usual; /* MASTERY */ if (!s.bare) { Fx.Strip(s.p, s.p - f * Mathf.Min(1.6f, .35f + s.sp * .03f) * s.s, .1f * s.s, .02f, s.c, .95f, 0); Fx.Dot(s.p, .24f * s.s, s.c, .8f); Fx.Dot(s.p, .1f * s.s, Fx.White, 1); } if (s.look != null) In(s.cx, () => s.look(s)); Hue.Now = Hue.Usual; /* MASTERY */
                bool end = s.t > s.life;
                foreach (var e in Foes.ToArray())
                {
                    if (!e.Hittable || s.hit.Contains(e)) continue; Vector3 a = q, b = s.p, c = e.pos; a.y = b.y = c.y = 0; var ab = b - a; float u = ab.sqrMagnitude > 0 ? Mathf.Clamp01(Vector3.Dot(c - a, ab) / ab.sqrMagnitude) : 0;
                    if ((a + ab * u - c).magnitude > s.r + e.r || Mathf.Abs(s.p.y - e.pos.y - e.height - 1.1f * e.d.s) > 2f) continue;
                    s.hit.Add(e); Action<Action> way = go => { if (s.soft) Soft(go); else go(); }; way(() => In(s.cx, () => { if (s.onHit != null) { s.onHit(s, e); if (s.on != null) s.on(s.p); return; } if (s.aoe > 0) P.Around(s.p, s.aoe, s.dmg, s.kb, s.lift, true); else P.Strike(e, s.dmg, s.a, s.kb, s.lift, s.big); if (s.drain > 0) P.Heal(s.drain, false); if (s.on != null) s.on(s.p); }));
                    if (s.aoe > 0) { if (s.look == null || !TroupeInk.On) { Hue.Now = s.hue ?? Hue.Usual; /* MASTERY */ Fx.Shock(s.p, s.aoe * 1.2f, s.c); Fx.Burst(s.p, 26, s.c, 9); Hue.Now = Hue.Usual; } Sfx.Play("boom", .7f); Shake(.4f); end = true; break; }
                    if (!s.pierce) { end = true; break; }
                }
                if (end && s.back <= 0 || s.t > s.life + 4) { if (s.t <= s.life && !s.bare) Fx.Burst(s.p, 5, s.c, 3); Drop(i, s); }
            }
        }
        static void Drop(int i, Shot s) { if (i < Shots.Count && Shots[i] == s) Shots.RemoveAt(i); else Shots.Remove(s); if (s.gone != null) In(s.cx, () => s.gone(s)); }
        static void TickZones(float dt)
        {
            for (int i = 0; i < Zones.Count; i++)
            {
                var z = Zones[i]; z.t += dt; z.q -= dt; var g = z.p + Vector3.up * .06f; float A = Mathf.Min(1, z.t * 4) * Mathf.Clamp01((z.life - z.t) * 3);
                Hue.Now = Hue.Of(z.cx); /* MASTERY */ if (!z.quiet) { Grades.Lying(z, g, A); Fx.Ring(g, 0, z.r, z.c, .05f * A, .28f * A); Fx.Ring(g, z.r - .1f, z.r, z.c, .7f * A, .9f * A); for (int j = 0; j < 4; j++) Fx.Ring(g, z.r * .72f, z.r * .78f, z.c, .5f * A * Hue.Now.A, .5f * A * Hue.Now.A, true, T * .7f + j * 1.57f, .7f); if (UnityEngine.Random.value < dt * z.r * 6) Fx.Burst(z.p + Quaternion.Euler(0, UnityEngine.Random.value * 360, 0) * Vector3.forward * z.r * Mathf.Sqrt(UnityEngine.Random.value), 1, z.c, .8f, -3, .8f); } Hue.Now = Hue.Usual; /* MASTERY */
                if (z.pull > 0) foreach (var f in Foes) if (f.Hittable && !f.boss) { var h = z.p - f.pos; h.y = 0; float m = h.magnitude; if (m < z.r + f.r && m > .3f) f.pos += h / m * z.pull * dt; }
                if (z.fn != null && z.q <= 0 && z.t < z.life) { z.q = z.tick; z.n++; if (z.life > 1e8f && z.quiet) In(z.cx, () => z.fn(z)); /* the hearts of the fox and the Warlock are no ground */ else Soft(() => In(z.cx, () => z.fn(z))); }
                if (z.t >= z.life) { Zones.RemoveAt(i--); if (z.end != null) In(z.cx, () => z.end(z)); }
            }
            for (int i = Lamps.Count - 1; i >= 0; i--)
            {
                var o = Lamps[i]; o.t += dt; var h = o.p + Vector3.up * 1.9f; Fx.Strip(o.p, h, .05f, .05f, new Color(.45f, .35f, .25f), 1, 1, false); Fx.Dot(h, .8f + .08f * Mathf.Sin(T * 5 + i), Fx.Gold, .55f); Fx.Dot(h, .28f, Fx.White, 1); Fx.Ring(o.p + Vector3.up * .06f, o.r - .07f, o.r, Fx.Gold, .5f, .6f); Fx.Ring(o.p + Vector3.up * .05f, 0, o.r, Fx.Gold, .16f, .02f);
                if ((P.pos - o.p).magnitude < o.r) P.HealQuiet(o.heal * (P.wick > T ? 2 : 1) * dt); if (o.t > o.life) Lamps.RemoveAt(i);
            }
        }
        /// a blow of what the Necromancer has called up: a quarter of what it was, and it wears down nobody's guard (Dalton, 31 December)
        public const float Few = .25f; public static bool Served; public static float Part = 1; /* the hands of Open graves keep all of their damage (part 1) and only leave the guard alone */ public static void Serve(Foe f, float dmg, float a, float kb, float lift, float part = Few) { bool was = Served; float had = Part; Served = true; Part = part; try { P.Strike(f, dmg, a, kb, lift, false); } finally { Served = was; Part = had; } }
        /// damage that lingers (ground, burning, rot, everything that stays and goes on hurting) hurts as before and leaves the guard alone (Dalton, 31 December)
        public static void Soft(Action f) { bool was = Served; float had = Part; Served = true; Part = 1; try { f(); } finally { Served = was; Part = had; } }
        /// the skills whose small blows are what is left standing; their one great blow still breaks. In the second list even the great ones linger
        static readonly HashSet<string> Stay = new HashSet<string> { "bT4", "sT5", "xT3", "xT5", "xT9", "cl0_5", "cl0_7", "bl2_6", "sh1_8", "sh2_9", "ar1_9", "ar2_2", "wz2_9", "gn2_3", "dn2_8", "hn2_8", "dr1_8" }, Whole = new HashSet<string> { "hT4", "cl0_9" };
        public static bool Lasts(bool big) { return cx != null && cx.s != null && (!big && Stay.Contains(cx.s.move) || Whole.Contains(cx.s.move)); }
        static void TickMinions(float dt)
        {
            for (int i = Minions.Count - 1; i >= 0; i--)
            {
                var m = Minions[i]; m.t += dt; m.cool -= dt; m.swing -= dt; if (m.t > m.life) { Fx.Burst(m.p + Vector3.up, 16, Fx.Soul, 4, -3); m.rig.Destroy(); Minions.RemoveAt(i); continue; }
                Foe b = null; float bd = 99; foreach (var f in Foes) if (f.Hittable) { float d = (f.pos - m.p).magnitude - f.r; if (d < bd) { bd = d; b = f; } }
                bool post = m.postT > T, rush = m.rush > T; float big = m.big > T ? 1.25f : 1; m.leap -= dt; if (post && bd > 2.2f) b = null; var goal = post ? m.post : b != null ? b.pos : P.pos - new Vector3(Mathf.Sin(P.a + i * 2 - 2), 0, Mathf.Cos(P.a + i * 2 - 2)) * -1.6f; var h = goal - m.p; h.y = 0; float D = h.magnitude, v = 0; if (m.leap <= 0) { if (post && b == null && D < .5f) m.a = m.face; else if (D > .1f) m.a = post && b != null ? Mathf.Atan2(b.pos.x - m.p.x, b.pos.z - m.p.z) : Mathf.Atan2(h.x, h.z); if (D > (post ? .15f : b != null ? b.r + 1.3f : .4f)) { v = post ? 6.5f : rush ? 6.2f : 4.3f; m.p += h / D * Mathf.Min(v * dt, D); } m.p.y = Wild.On ? Wild.Y(m.p.x, m.p.z) : 0; }
                if (b != null && bd < 1.6f && m.cool <= 0 && m.leap <= 0) { m.cool = rush ? .62f : 1.1f; m.swing = .5f; var e = b; float hits = (m.spade ? 8 : 9) * (big > 1 ? 1.5f : 1); Later(.24f, () => { if (e.Hittable) Serve(e, hits, m.a, 2, 0); }); }
                var K = DB.Blows["cut"]; m.rig.Set(m.p + Vector3.up * Mathf.Min(0, m.t * 2.4f - 1.6f), m.a, m.swing > 0 ? Rig.Along(K.k, (1 - m.swing / .5f) * 2.4f, null) : v > 0 ? m.rig.Stride(DB.Kinds["grunt"].stand, v, dt) : DB.Kinds["grunt"].stand, 20, dt); if (m.rig.root) m.rig.root.localScale = Vector3.one * Mathf.MoveTowards(m.rig.root.localScale.x, big, dt * 2); if (m.spade) WaySkills.Spade(m);
            }
            if (petT > 0)
            {
                petT -= dt; petCool -= dt; var p = P.pos + new Vector3(Mathf.Cos(T * 1.6f) * 1.1f, 2.1f + Mathf.Sin(T * 3) * .12f, Mathf.Sin(T * 1.6f) * 1.1f); if (!WarlockLook.Draws("xk2", P, null)) { Fx.Dot(p, .55f, Fx.Hex, .8f); Fx.Dot(p, .25f, Fx.White, .9f); foreach (int s in new[] { -1, 1 }) Fx.Strip(p, p + new Vector3(s * .6f, .3f + .1f * Mathf.Sin(T * 12), 0), .16f, .02f, Fx.Hex, .8f, .1f); }
                if (petCool <= 0) { var f = Near(p, 14, 0, 4); if (f != null) { petCool = 1.3f; P.Shoot(new Shot { p = p, a = Mathf.Atan2(f.pos.x - p.x, f.pos.z - p.z), sp = 16, home = true, turn = 8, dmg = 13, c = Fx.Hex, tg = f, life = 1.6f, soft = true }); Sfx.Play("cast", .4f); } }
            }
        }
    }
}
