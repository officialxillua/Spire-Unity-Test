// The evolved abilities of the Warlock's first way, Voidcaster: two for each, twenty in all (the call of the fiend, xk2, has none yet). By Abel. What an evolved ability is: Evolved.cs. The pictures in her ink: EvolveInk.cs.
// The upgrades of the tree go on working: reach by mR, damage by Strike, duration by mL, and what an upgrade with a word of its own does (X) is said at each.
// Everything that lives on after the cast hangs on a Zone or on Fight.Later, as it does everywhere: when the fight is cleared, it is gone. Clips and sounds are those of the ability it came from.
using System;
using System.Collections.Generic;
using UnityEngine;
using Ev = System.Collections.Generic.List<System.Collections.Generic.KeyValuePair<float, System.Action>>;
using V3 = UnityEngine.Vector3;

namespace SpireTest
{
    public static class EvolveWarlock
    {
        // ---- the list: names, words, numbers ----
        public static void Fill()
        {
            Evolved.Add("xk0", 1, "Gathering souls", "For groups", "Two sweeps of your hand tear a piece of soul out of everyone in front of you. The pieces fly to you, and each one heals you.", "Reaches 7 m, in a wide fan. Heals for up to five enemies.", 1.70f, Gather);
            Evolved.Add("xk0", 2, "Soul lance", "For one enemy, risky", "No beam that holds on by itself: you draw breath, and one lance flies where you look. It hits hard and goes through everyone, but it can miss.", "Flies 16 m. The first one hit takes it whole and heals you, the others half.", .97f, Lance);
            Evolved.Add("xk1", 1, "Sleeping hex", "A trap", "The circle lies still and waits. When somebody steps into it, it drags everyone near into its middle and bursts.", "Waits 20 seconds. Two can lie at once.", .97f, Trap);
            Evolved.Add("xk1", 2, "Walking hex", "For groups, risky", "The circle opens under your own feet and goes where you go. Whoever is close to you is hurt.", "6 seconds, 3 m round you. It does not pull.", 1.02f, Walking);
            Evolved.Add("xT3", 1, "Inherited plague", "For one enemy", "The plague stays with one enemy and bites harder with every beat. If they fall, the next one near inherits it as strong as it was.", "6 seconds, and 3 more for every heir. The last bite is twice as hard as the first.", 1.01f, Heir);
            Evolved.Add("xT3", 2, "Ripe plague", "For groups", "A boil grows on one enemy for 3 seconds. Hurt them meanwhile: the more they took, the harder it bursts over everyone around.", "Bursts 4 m wide, and at once if its bearer falls.", 1.10f, Ripe);
            Evolved.Add("xT4", 1, "Out and back", "Safe", "You claw from behind, and a moment later the shadow takes you back to where you stood. What stays behind claws once more.", "Back after 1 second. Dodge, and you stay.", .94f, OutAndBack);
            Evolved.Add("xT4", 2, "Shadow to shadow", "For groups, risky", "One step is not enough: you go on from enemy to enemy, up to four of them, and claw each one. You end behind the last.", "You cannot be hurt on the way. A lone enemy is clawed twice.", .94f, Steps);
            Evolved.Add("xT5", 1, "Anchor cord", "Holds one enemy", "You tie the enemy to the ground instead of to yourself. They cannot get away from there, and the harder they pull, the more it hurts. You can leave.", "4 seconds, 3 m of cord. It heals you little. Bosses are hurt, not held.", 1.15f, Anchor);
            Evolved.Add("xT5", 2, "Drawstring", "For groups", "Cords tie up to four enemies to each other, draw them onto one spot and snap. A lone enemy is drawn to you.", "Ties whoever is within 7 m of your target.", 1.49f, Draw);
            Evolved.Add("xT6", 1, "Chewing jaws", "For one enemy", "The jaws come up under your target, not on a spot. They hold on and bite three times, and the last bite is the hardest.", "Each bite heals you. Bosses are bitten, not held.", 1, Chew);
            Evolved.Add("xT6", 2, "Running jaws", "For groups in a line", "The jaws do not wait for you to aim at a spot: they run away from you over the ground and snap at everyone on the way.", "Five bites, 11 m. Everyone is bitten once.", 1, Run);
            Evolved.Add("xT7", 1, "Swallowed scream", "For groups, risky", "You breathe in instead of out. Everyone within 8 m is dragged to your feet, dazed and slowed.", "Be ready for what comes next.", 1, Inward);
            Evolved.Add("xT7", 2, "Standing scream", "Safe", "The scream does not end: it stands round you and goes with you. Whoever comes close is thrown back, again and again.", "4 seconds, 3 m round you.", .73f, Standing);
            Evolved.Add("xT8", 1, "Glass shell", "Safe, for groups", "A shell takes the blows for you. When it breaks, its shards fly at everyone around you, and harder the more it took.", "Holds 10 damage for 6 seconds. If nobody breaks it, the shards are weaker.", .50f, Shell);
            Evolved.Add("xT8", 2, "Blood debt", "Risky", "Nothing hurts you now: it is written down. Afterwards you pay more than half of it, a little at a time. Every blow you land wipes some of it out.", "Writes for 4 seconds, up to 40 damage. The debt alone never kills you.", 1, Debt);
            Evolved.Add("xT9", 1, "Ring rift", "Safe, for groups", "The ground tears open in a ring round the place where you stand. Whoever wants to reach you has to cross it, and its arms hold them for a moment.", "4 seconds. Inside it is quiet.", 1, Moat);
            Evolved.Add("xT9", 2, "Wandering rift", "For one enemy, you steer", "One small, hungry tear that crawls where you look. Keep it under your enemy.", "4 seconds, 2 m wide. It is as fast as a runner.", 1.02f, Wander);
            Evolved.Add("x3", 1, "Claw fence", "Safe, for groups", "The claws break out in a row across your way and stay. Nobody gets through, and whoever touches them is torn.", "5 m wide, 3 seconds. Bosses are torn, not stopped.", .90f, Fence);
            Evolved.Add("x3", 2, "Stalking claw", "For one enemy", "No spot to aim at: one claw follows your target under the ground and breaks out beneath them three times. The last throws them up.", "Three blows in 2 seconds.", .97f, Stalk);
        }

        // ---- small tools ----
        static readonly Color C = Fx.Hex; public static readonly Color Violet = new Color(.76f, .42f, 1); static Ev E;
        static void At(float t, Action f) { E.Add(new KeyValuePair<float, Action>(t, f)); }
        static void L(float t, Action f) { Fight.Later(t, f); }
        static V3 Dir(float a, float r) { return new V3(Mathf.Sin(a) * r, 0, Mathf.Cos(a) * r); } static float Yaw(V3 d) { return Mathf.Atan2(d.x, d.z); } static V3 Flat(V3 d) { d.y = 0; return d; } static float Far(V3 a, V3 b) { return Flat(a - b).magnitude; } static V3 Up(float y) { return new V3(0, y, 0); }
        static V3 Lay(V3 p) { p.y = Wild.Y(p.x, p.z); return p; }
        static void Boom(float v) { Sfx.Play("boom", v); Fight.Shake(v); }
        static V3 Chest(Foe f) { return f.Chest + Up(f.height); }
        /// too heavy to be dragged, or somebody whose own game says where he stands
        static bool Heavy(Foe f) { return WarlockWays.Heavy(f); }
        static void Drag(Foe f, V3 to, float by, float stop) { if (Heavy(f) || !f.Hittable) return; var d = Flat(to - f.pos); float m = d.magnitude; if (m > stop) f.pos += d / m * Mathf.Min(by, m - stop); }
        /// something that is looked after in every picture as long as it lives. fn gets the time since the last picture. Its light is drawn by whoever makes it
        static Zone Live(Hero p, V3 at, float r, float life, Action<Zone, float> fn, Action<Zone> end = null) { float was = 0; var z = p.Ground(at, r, life, 0, C, q => { float dt = q.t - was; was = q.t; fn(q, dt); }, end); z.quiet = true; return z; }
        static List<Foe> Within(V3 at, float r) { var l = new List<Foe>(); foreach (var f in Fight.Foes) if (f.Hittable && Far(f.pos, at) - f.r < r) l.Add(f); return l; }
        static Foe Nearest(V3 at, float r, Predicate<Foe> may) { Foe b = null; foreach (var f in Fight.Foes) { if (!f.Hittable || !may(f)) continue; float d = Far(f.pos, at) - f.r; if (d < r) { r = d; b = f; } } return b; }
        static float Mess { get { return UnityEngine.Random.value * 40; } }

        // ================ Soul siphon ================
        // Deep thirst, Withering and Cruel grip work by themselves (Hero.Strike)
        static void Gather(Hero p, Ev e)
        {
            E = e; for (int i = 0; i < 2; i++) { int j = i; At(j == 0 ? .24f : .74f, () => { float r = 7 * p.mR; int n = 0; EvolvePic.Reap(p.pos + Up(1), p.a, r, j == 0 ? .2f : -.2f); Sfx.Play("whoosh", .6f, .8f); foreach (var f in Within(p.pos, r)) { var d = Flat(f.pos - p.pos); if (Mathf.Abs(Mathf.DeltaAngle(Yaw(d) * Mathf.Rad2Deg, p.a * Mathf.Rad2Deg)) > 55 && d.magnitude > f.r + .6f) continue; var from = Chest(f); if (!p.Strike(f, 21, Yaw(d), -1.5f, 0, false)) continue; if (n++ >= 5) continue; float s = .35f + .05f * n; EvolvePic.Wisp(from, () => p.Chest, s); L(s, () => { if (!p.down) p.HealQuiet(5); }); } if (n > 0) Sfx.Play("heal", .25f); }); }
        }
        static void Lance(Hero p, Ev e)
        {
            E = e; At(.10f, () => EvolvePic.Breath(() => p.Chest + p.Fwd * .5f, 1.1f, .46f)); At(.58f, () =>
            {
                Foe f; var to = p.Aim(out f, 16); if (Far(to, p.pos) > .3f) p.a = Yaw(to - p.pos); bool first = true; Sfx.Play("cast", .8f, .7f); Fight.Shake(.25f);
                p.Shoot(new Shot { a = p.a, sp = 32, r = .5f, life = .5f * p.mR, pierce = true, fair = true, kb = 5, big = true, c = C, s = 2.6f, dmg = 76, onHit = (s, g) => { bool full = first; if (full) first = false; p.Strike(g, full ? 76 : 38, s.a, 5, 0, full); if (full) { var q = Chest(g); EvolvePic.Wisp(q, () => p.Chest, .4f); L(.4f, () => { if (!p.down) p.HealQuiet(20); }); } } });
            });
        }

        // ================ Hex circle ================
        // Wide hex: wider. Lasting hex: it waits longer, and draws longer before it bursts. Tar: slows
        static void Trap(Hero p, Ev e)
        {
            E = e; var at = p.Aim(); At(.9f, () =>
            {
                var mine = Fight.Zones.FindAll(q => q.cx != null && q.cx.s != null && q.cx.s.move == "xk1" && q.cx.form == 1 && q.t < q.life); if (mine.Count > 1) mine[0].life = mine[0].t; float r = 3.2f * p.mR, hold = .6f * p.mL; bool sprung = false; Zone me = null; Sfx.Play("cast", .5f, .8f);
                me = Live(p, at, 3.2f, 20, (z, dt) =>
                {
                    if (sprung || z.t < .5f) return; if (Nearest(z.p, z.r * .55f, f => true) == null) return; sprung = true; z.life = z.t; var c = z.p; EvolvePic.Breath(() => c + Up(.4f), r, hold); Sfx.Play("roar", .35f, .8f);
                    Live(p, c, 3.2f, .6f, (y, d) => { foreach (var f in Within(c, r)) Drag(f, c, 7 * d, .5f); }); L(hold, () => { EvolvePic.Burst(c, r); Boom(.6f); p.Around(c, 3.2f, 80, 4, 2.2f, true); });
                });
                EvolvePic.Seal(() => me.p, r, 20 * p.mL, () => sprung || me.t >= me.life, false);
            });
        }
        static void Walking(Hero p, Ev e)
        {
            E = e; At(.9f, () => { float next = 0; bool over = false; var me = Live(p, p.pos, 3, 6, (z, dt) => { z.p = p.pos; if (p.down) { z.life = z.t; return; } if (z.t < next) return; next += .45f; foreach (var f in Within(z.p, z.r)) p.Strike(f, 5.4f, Yaw(f.pos - z.p), 0, 0, false); }, z => over = true); EvolvePic.Seal(() => Lay(p.pos), me.r, me.life, () => over, true); Fx.Shock(p.pos, me.r, C); });
        }

        // ================ Creeping plague ================
        // Stubborn plague: longer. Outbreak: everyone near inherits it; of a ripe one, everyone it bursts over carries a little on
        static void Heir(Hero p, Ev e) { E = e; At(.28f, () => { var f = p.Mark(); if (f != null) Carry(p, f, 0, Mathf.RoundToInt(12 * p.mL), 0, p.X); }); }
        // n: how many beats it has beaten already, left: how many are to come, heirs: how often it has been passed on
        static void Carry(Hero p, Foe f, int n, int left, int heirs, bool many)
        {
            if (f.plagueUntil > Fight.T) return; f.plagueUntil = Fight.T + left * .5f; L(.1f, () => Beat(p, f, n, left, heirs, many));
        }
        static void Beat(Hero p, Foe f, int n, int left, int heirs, bool many)
        {
            if (f.Hittable) { float k = 1 + Mathf.Min(n, 11) / 11f; EvolvePic.Ill(p, f); p.Strike(f, 3.65f * k, p.a, 0, 0, false); if (left > 1) { L(.5f, () => Beat(p, f, n + 1, left - 1, heirs, many)); return; } if (f.Hittable) return; }
            if (heirs >= 6) return; int got = 0; for (int i = 0; i < (many ? 4 : 1); i++) { var g = Nearest(f.pos, 6 * p.mR, o => o != f && o.plagueUntil <= Fight.T); if (g == null) break; var a = f.pos + Up(1); EvolvePic.Jump(a, g); Carry(p, g, n, Mathf.Min(left + 6, 18), heirs + 1, many && got == 0); got++; } if (got > 0) Sfx.Play("cast", .5f, .7f);
        }
        static void Ripe(Hero p, Ev e)
        {
            E = e; At(.28f, () =>
            {
                var f = p.Mark(); if (f == null || f.plagueUntil > Fight.T) return; float time = 3 * p.mL, had = f.hp; var x = Fight.cx; bool many = p.X; f.plagueUntil = Fight.T + time; int n = Mathf.RoundToInt(time / .5f); EvolvePic.Boil(f, time);
                for (int i = 0; i < n; i++) { int j = i; L(.1f + i * .5f, () => { if (!f.Hittable) return; EvolvePic.Ill(p, f); p.Strike(f, 2, p.a, 0, 0, false); }); }
                bool burst = false; Action go = () => { if (burst) return; burst = true; f.plagueUntil = 0; var c = Lay(f.pos); float took = Mathf.Max(0, had - Mathf.Max(0, f.hp)) / Mathf.Max(.01f, p.Might() * x.D); EvolvePic.Burst(c, 4 * p.mR); Boom(.5f); var near = many ? Within(c, 4 * p.mR) : null; p.Around(c, 4, 36 + Mathf.Min(36, Mathf.Max(0, took - 2 * n) * .35f), 6, 2.2f, true); if (near != null) foreach (var g in near) { var o = g; for (int i = 1; i < 4; i++) L(i * .5f, () => { if (o.Hittable) { EvolvePic.Ill(p, o); p.Strike(o, 4, p.a, 0, 0, false); } }); } };
                for (float t = .1f; t < time; t += .1f) L(t, () => { if (!f.Hittable) go(); }); L(time, go);
            });
        }

        // ================ Shadow step ================
        // Long shadow: further. Raking claws and Unseen work by themselves
        static void Claw(Hero p, float r, float dmg, bool big) { p.Fanned(r, 2.4f, dmg, big ? 5 : 2, big ? 2 : 0, big); Fx.Sweep(p.pos + Up(1), p.a, r * p.mR, 2.4f, .4f, C, .3f); }
        static void OutAndBack(Hero p, Ev e)
        {
            E = e; V3 home = p.pos; At(.06f, () => { home = p.pos; EvolvePic.Pool(home, 1.25f); var f = p.Mark(11 * p.mR, 1.6f); if (f != null) { p.Hop(f.pos - Dir(f.a, f.r + 1.1f)); p.a = Yaw(f.pos - p.pos); } else p.Hop(p.Front(5)); Fx.Burst(p.Chest, 16, C, 4); });
            At(.24f, () =>
            {
                Claw(p, 2.9f, 20, false); bool stay = false; for (float t = .05f; t < 1; t += .1f) L(t, () => { if (p.Dashing || p.hurt > 0) stay = true; });
                L(1, () => { if (p.down) return; var q = p.pos; float a = p.a; if (!stay && !Steed.Riding && !Steed.Behind && Far(home, p.pos) < 24) { p.Hop(home); p.inv = Mathf.Max(p.inv, .35f); } EvolvePic.Pool(q, .6f); Fx.Sweep(q + Up(1), a, 2.9f, 5, -.4f, C, .3f); p.Around(q, 2.9f, 16, 4, 2, true); });
            });
        }
        static void Steps(Hero p, Ev e)
        {
            E = e; At(.06f, () =>
            {
                var been = new List<Foe>(); int n = 0; Action step = null; step = () =>
                {
                    if (p.down || p.hurt > 0) return; Foe f = n == 0 ? p.Mark(11 * p.mR, 1.6f) : Nearest(p.pos, 7 * p.mR, o => !been.Contains(o)); bool again = false; if (f == null && n == 1 && been.Count == 1 && been[0].Hittable) { f = been[0]; again = true; } if (f == null) { if (n == 0) { p.Hop(p.Front(5)); Claw(p, 2.9f, 28, true); } return; }
                    been.Add(f); n++; p.inv = Mathf.Max(p.inv, .35f); EvolvePic.Pool(p.pos, .5f); float s = again ? Yaw(p.pos - f.pos) + Mathf.PI : f.a + Mathf.PI; p.Hop(f.pos + Dir(s, f.r + 1.1f)); p.a = Yaw(f.pos - p.pos); bool last = n > 3 || again; Fx.Sweep(p.pos + Up(1), p.a, 2.2f, 2, n % 2 > 0 ? .4f : -.4f, C, .24f); Sfx.Play("whoosh", .6f, 1 + .06f * n); p.Strike(f, again ? 8 : 28, p.a, 2, last ? 2 : 0, last); if (!last) L(.17f, step);
                }; step();
            });
        }

        // ================ Life tether ================
        // Strong cord: longer. Greedy: more. Two cords: one more enemy is tied
        static void Anchor(Hero p, Ev e)
        {
            E = e; At(.26f, () =>
            {
                var F = new List<Foe>(); var f0 = p.Mark(12); if (f0 == null) return; F.Add(f0); if (p.X) { var g = Nearest(f0.pos, 7, o => o != f0); if (g != null) F.Add(g); } Sfx.Play("cast", .6f, .8f);
                foreach (var q in F) { var f = q; var at = Lay(f.pos); float next = .4f, max = 3; bool over = false; var me = Live(p, at, max, 4, (z, dt) => { if (!f.Hittable) { z.life = z.t; return; } float d = Far(f.pos, at); if (d > max && !Heavy(f)) { var n = Flat(f.pos - at) / d; f.pos -= n * (d - max); f.vel -= n * Mathf.Max(0, V3.Dot(f.vel, n)); } if (z.t < next) return; next += .4f; float pull = Mathf.Clamp01(d / max); p.Strike(f, 5 + 5 * pull, Yaw(at - f.pos), 0, 0, false); p.HealQuiet(.6f); }, z => over = true); EvolvePic.Cord(() => at + Up(.08f), () => Chest(f), me.life, () => over); EvolvePic.Pool(at, me.life); }
            });
        }
        static void Draw(Hero p, Ev e)
        {
            E = e; At(.26f, () =>
            {
                var f0 = p.Mark(12); if (f0 == null) return; var F = new List<Foe> { f0 }; while (F.Count < (p.X ? 5 : 4)) { var g = Nearest(f0.pos, 7 * p.mR, o => !F.Contains(o)); if (g == null) break; F.Add(g); } bool alone = F.Count == 1; V3 c = V3.zero; foreach (var f in F) c += f.pos; c = Lay(c / F.Count); float time = 1.6f * p.mL, next = .4f; bool over = false; Sfx.Play("cast", .6f, .8f);
                Func<V3> mid = () => alone ? p.pos + p.Fwd * .6f : c; var me = Live(p, c, 1, 1.6f, (z, dt) => { foreach (var f in F) Drag(f, mid(), 5 * dt, alone ? 1.2f : .55f); if (z.t < next) return; next += .4f; foreach (var f in F) if (f.Hittable) p.Strike(f, 6.5f, Yaw(mid() - f.pos), 0, 0, false); }, z => over = true);
                foreach (var q in F) { var f = q; EvolvePic.Cord(() => alone ? p.Chest : mid() + Up(1), () => Chest(f), me.life, () => over || !f.Hittable); }
                L(time + .02f, () => { int n = 0; foreach (var f in F) if (f.Hittable) { p.Strike(f, 24, Yaw(f.pos - mid()), 2, 3, true); if (!alone && f.Hittable) f.Stun(.8f); n++; } if (n > 0) { Fx.Shock(mid(), 2.2f, C); Boom(.5f); p.HealQuiet(Mathf.Min(16, 8 + 3 * (n - 1))); } });
            });
        }

        // ================ Maw ================
        // Wide jaws: who stands beside is bitten too. Crushing bite: harder. Lockjaw: stuns with the last bite
        static void Chew(Hero p, Ev e)
        {
            E = e; Foe f = null; var at = p.Aim(); At(.10f, () => { f = p.Mark(14); EvolvePic.Under(() => f != null && f.Hittable ? f.pos : at, 1.5f * p.mR, .5f); });
            At(.62f, () =>
            {
                bool had = f != null && f.Hittable; var c = had ? f.pos : at; if (had && !Heavy(f)) Live(p, c, 1.5f, 1.2f / Mathf.Max(.1f, p.mL), (z, dt) => { if (f.Hittable) Drag(f, c, 9 * dt, .1f); else z.life = z.t; });
                for (int i = 0; i < 3; i++) { int j = i; L(i * .55f, () => { var q = had && Heavy(f) ? f.pos : c; if (j > 0 && !(had && f.Hittable)) return; EvolvePic.Bite(q, 1.5f * p.mR, p.a + j * 1.1f, .02f, () => p.Chest); Boom(j > 1 ? .7f : .35f); if (p.Around(q, 1.5f, j > 1 ? 24 : 13, 0, j > 1 ? 2.2f : 0, j > 1, j > 1 && p.X ? 1.2f : 0) > 0) p.HealQuiet(3.4f); }); }
            });
        }
        static void Run(Hero p, Ev e)
        {
            E = e; At(.62f, () => { float a = p.a; var o = p.pos; var hit = new HashSet<Foe>(); bool stun = p.X, fed = false; for (int i = 0; i < 5; i++) { int j = i; var q = Lay(o + Dir(a, (1.9f + 2.1f * j) * p.mR)); EvolvePic.Under(() => q, 1.5f * p.mR, .05f + .15f * j); L(.15f * j, () => { EvolvePic.Bite(q, 1.5f * p.mR, a + Mathf.PI / 2, .02f, () => p.Chest); Sfx.Play("boom", .4f, 1 + .05f * j); Fight.Shake(.3f); foreach (var f in Within(q, 1.7f * p.mR)) if (hit.Add(f)) { p.Strike(f, 50, a, 1, 2.2f, true); if (stun && f.hp > 0) f.Stun(1.2f); if (!fed) { fed = true; p.Heal(10); } } }); } });
        }

        // ================ Dread howl ================
        // Louder: further. Terror and Feed on fear work by themselves
        static void Inward(Hero p, Ev e)
        {
            E = e; At(.12f, () => EvolvePic.Breath(() => p.Chest, 8 * p.mR, .4f)); At(.36f, () =>
            {
                Sfx.Play("roar", .8f, .8f); Fight.Shake(.4f); var F = Within(p.pos, 8 * p.mR); foreach (var f in F) { float d = Far(f.pos, p.pos) - f.r - 1.1f; p.Strike(f, 15, Yaw(p.pos - f.pos), .1f, 0, false); f.Slow(.45f, 3); } Live(p, p.pos, 8, .45f, (z, dt) => { foreach (var f in F) Drag(f, p.pos, 20 * dt, f.r + 1.2f); });
                L(.45f, () => { foreach (var f in F) if (f.Hittable && Far(f.pos, p.pos) < 4) f.Stun(.9f); });
            });
        }
        static void Standing(Hero p, Ev e)
        {
            E = e; At(.36f, () =>
            {
                Sfx.Play("roar", .8f); var next = new Dictionary<Foe, float>(); bool over = false; var me = Live(p, p.pos, 3, 4, (z, dt) => { z.p = p.pos; if (p.down) { z.life = z.t; return; } foreach (var f in Within(z.p, z.r)) { float t; if (next.TryGetValue(f, out t) && z.t < t) continue; next[f] = z.t + 1.2f; EvolvePic.Push(p.pos + Up(1.2f), Yaw(f.pos - p.pos)); p.Strike(f, 5.2f, Yaw(f.pos - p.pos), 13, 0, true); f.Slow(.35f, 1); } }, z => over = true); EvolvePic.Scream(() => p.pos, me.r, me.life, () => over); Fx.Shock(p.pos, me.r, C);
            });
        }

        // ================ Blood mirror ================
        // Thick glass: longer. Warding blood works by itself. Perfect mirror: more of what it took comes back; the debt is wiped out twice as fast
        static float shellT; static Hero shellOf; public static bool Glass(Hero h) { return h != null && h == shellOf && shellT > Fight.T && h.shield > 0; }
        static void Shell(Hero p, Ev e)
        {
            E = e; At(.2f, () =>
            {
                const float Holds = 10; bool whole = p.X; p.shield = Holds; p.shieldT = Fight.T + 6 * p.mL; shellT = p.shieldT; shellOf = p; bool over = false; Sfx.Play("ice", .5f, .8f); EvolvePic.Shell(() => p.pos, () => Mathf.Clamp01(p.shield / Holds), 6 * p.mL, () => over);
                Live(p, p.pos, 1, 6, (z, dt) => { if (p.down) { over = true; z.life = z.t; } else if (p.shield <= 0) z.life = z.t; }, z =>
                {
                    bool broke = p.shield <= 0; if (over) return; over = true; shellOf = null; float took = Holds - Mathf.Max(0, p.shield); p.shield = 0; L(0, () => { EvolvePic.Shards(p.pos + Up(1), 4 * p.mR); Sfx.Play("ice", .8f); Fight.Shake(broke ? .5f : .2f); p.Around(p.pos, 4, (broke ? 12 : 5) + took * (whole ? 1.1f : .6f), 9, 2, true); });
                });
            });
        }
        static float debt, writeT; static Hero debtOf; static Zone book; static bool quick; const float Most = 40, Pays = .6f;
        public static bool Owing(Hero h) { return h != null && h == debtOf && Fight.Zones.Contains(book); }
        /// a blow is written down. What does not fit into the book any more hurts as ever
        public static float Written(Hero h, float dmg) { if (Fight.T >= writeT) return dmg; float n = Mathf.Min(dmg, Most - debt); if (n <= 0) return dmg; debt += n; Pops.Say(h.pos + Up(2.1f), "Written down", Pops.Block); EvolvePic.Push(h.Chest, h.a); if (n >= dmg) h.inv = Mathf.Max(h.inv, .4f); /* as behind a shield */ return dmg - n; }
        public static void PaidOff() { debt = Mathf.Max(0, debt - (quick ? 3 : 1.5f)); }
        static void Debt(Hero p, Ev e)
        {
            E = e; At(.2f, () =>
            {
                debt = 0; debtOf = p; quick = p.X; float time = 4 * p.mL, due = -1; writeT = Fight.T + time; bool over = false; Sfx.Play("cast", .6f, .7f); Hud.Note("Blood debt", 1); Grades.Did(p, Fight.cx); EvolvePic.Debt(() => p.pos, () => debt / Most, time + 4, () => over);
                var me = Live(p, p.pos, 1, 4, (z, dt) => { if (p.down || debtOf != p) { z.life = z.t; return; } if (z.t < time) return; if (due < 0) due = debt * Pays / 4; /* so much a second: all of it in four */ if (debt <= .01f) { z.life = z.t; return; } float n = Mathf.Min(due * dt, debt * Pays); debt -= n / Pays; p.hp = Mathf.Max(Mathf.Min(p.hp, 1), p.hp - n); }, z => { over = true; debt = 0; if (debtOf == p) debtOf = null; }); me.life = time + 4.2f; book = me;
            });
        }

        // ================ Rift ================
        // Long tear: wider, and the wandering one crawls faster. Unhealing: longer. Hungry rift works by itself
        static void Moat(Hero p, Ev e)
        {
            E = e; At(.46f, () =>
            {
                var c = Lay(p.pos); float r = 3.9f * p.mR, half = .8f, next = .4f; var held = new Dictionary<Foe, float>(); bool over = false; Boom(.7f); foreach (var f in Within(c, r + half)) p.Strike(f, 26, Yaw(f.pos - c), 3, 0, true); foreach (var q in Within(c, r)) { var f = q; var n = Flat(f.pos - c); n = n.magnitude > .05f ? n.normalized : p.Fwd; var to = c + n * r; Live(p, c, 1, .3f / Mathf.Max(.1f, p.mL), (z, dt) => Drag(f, to, 14 * dt, .1f)); }
                var me = Live(p, c, 3.9f, 4, (z, dt) => { bool beat = z.t >= next; if (beat) next += .4f; foreach (var f in Within(c, r + half)) { float d = Far(f.pos, c); if (d < r - half - f.r) continue; float t; if (!held.TryGetValue(f, out t)) held[f] = t = z.t + 1.8f; if (z.t < t) Drag(f, c + Flat(f.pos - c) / Mathf.Max(.05f, d) * r, 7 * dt, .15f); if (beat) { p.Strike(f, 7, Yaw(f.pos - c), 0, 0, false); f.Slow(.4f, .8f); } } }, z => over = true); EvolvePic.Moat(c, r - half, r + half, me.life, () => over);
            });
        }
        static void Wander(Hero p, Ev e)
        {
            E = e; At(.46f, () =>
            {
                float r = 1.9f, next = .4f, look = 0; var to = Lay(p.Front(2.5f)); bool over = false; Boom(.5f); var me = Live(p, to, 1.9f / Mathf.Max(.1f, p.mR), 4, (z, dt) => { if (p.down) { z.life = z.t; return; } if (z.t >= look) { look = z.t + .08f; to = p.Aim(); } var d = Flat(to - z.p); float m = d.magnitude; if (m > .05f) z.p = Lay(z.p + d / m * Mathf.Min(m, 6.5f * p.mR * dt)); foreach (var f in Within(z.p, r)) Drag(f, z.p, 1.2f * dt, .3f); if (z.t < next) return; next += .4f; foreach (var f in Within(z.p, r)) p.Strike(f, 7.4f, Yaw(z.p - f.pos), 0, 0, false); }, z => over = true);
                foreach (var f in Within(me.p, r)) p.Strike(f, 24, p.a, 1, 0, true); EvolvePic.Tear(() => me.p, r, me.life, () => over);
            });
        }

        // ================ Rising claws ================
        // Long claws: a longer fence, and a claw that takes those beside. Razor claws and Poisoned work by themselves
        static void Fence(Hero p, Ev e)
        {
            E = e; var at = p.Aim(); At(.42f, () =>
            {
                var c = Lay(at); var d = Flat(c - p.pos); d = d.magnitude > .2f ? d.normalized : p.Fwd; var s = new V3(d.z, 0, -d.x); float half = 2.5f * p.mR, next = .55f; var from = p.pos; bool over = false; Func<Foe, float, bool> on = (f, w) => { var q = Flat(f.pos - c); return Mathf.Abs(V3.Dot(q, s)) < half + f.r && Mathf.Abs(V3.Dot(q, d)) < w + f.r; };
                EvolvePic.Fence(c, s, half, 3 * p.mL, () => over); L(.1f, () => { Boom(.5f); foreach (var f in Fight.Foes.ToArray()) if (f.Hittable && on(f, 1.2f)) p.Strike(f, 19, Yaw(d), 5, 3, true); });
                var side = new Dictionary<Foe, float>(); Live(p, c, 1, 3, (z, dt) => { bool beat = z.t >= next; if (beat) next += .55f; foreach (var f in Fight.Foes.ToArray()) { if (!f.Hittable) continue; float v = V3.Dot(Flat(f.pos - c), d), was; if (!side.TryGetValue(f, out was)) side[f] = was = v < 0 ? -1 : 1; if (!on(f, .5f)) { if (Mathf.Abs(V3.Dot(Flat(f.pos - c), s)) > half + f.r) side[f] = v < 0 ? -1 : 1; continue; } if (!Heavy(f)) f.pos += d * (was * (.5f + f.r) - v); if (beat) p.Strike(f, 3.2f, Yaw(d * was), 0, 0, false); } }, z => over = true);
            });
        }
        static void Stalk(Hero p, Ev e)
        {
            E = e; At(.18f, () => { var f = p.Mark(15); var at = p.Aim(); if (f == null) { L(.24f, () => One(p, at, true)); return; } for (int i = 0; i < 3; i++) { int j = i; L(j * .7f, () => { if (f.Hittable) EvolvePic.Under(() => f.pos, 1.1f * p.mR, .24f); }); L(.24f + j * .7f, () => { if (f.Hittable) One(p, f.pos, j > 1); }); } });
        }
        static void One(Hero p, V3 at, bool last) { EvolvePic.Claws(at, (last ? 1.3f : .9f) * p.mR, last ? 8 : 5, p.a); Boom(last ? .5f : .25f); p.Around(at, 1.1f, last ? 15 : 9, 1, last ? 5 : 0, last); }
    }

    public static partial class WarlockWays { internal static bool Heavy(Foe f) { return Rooted(f) || f is PvpFoe; } }
}
