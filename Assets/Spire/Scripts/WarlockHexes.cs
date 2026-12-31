// Hexer, the Warlock's third way: knots that hurt, weaken, spread, and are pulled all at once. See WarlockWays.cs. By Abel.
// Every knot is seen: as many small loops turn round an enemy's waist as it has knots.
using System;
using System.Collections.Generic;
using UnityEngine;

namespace SpireTest
{
    public static partial class WarlockWays
    {
        const int Full = 5; const float KnotFor = 10, KnotHurt = .9f, KnotWeak = .07f;
        class Tie { public Foe f; public int k; public float until, D = 1, next, pop; } static readonly List<Tie> ties = new List<Tie>();
        class Web { public readonly List<Foe> f = new List<Foe>(); public readonly List<float> hp = new List<float>(); public float until, share; } static Web web;
        class Coin { public Vector3 from, p; public Foe to, last; public float t, l; public int left; public Cast cx; public bool home; } static readonly List<Coin> coins = new List<Coin>();
        static readonly List<Foe> lenders = new List<Foe>(); static float loanUntil; static Buff loanB, weakB; static readonly HashSet<Orb> knownOrbs = new HashSet<Orb>();

        static Tie Of(Foe f) { foreach (var q in ties) if (q.f == f) return q; return null; }
        static int Count(Foe f) { var q = Of(f); return q != null ? q.k : 0; }
        static void Knot(Foe f, int n, float D = 1)
        {
            if (f == null || !f.Hittable || n <= 0 || !Awake()) return; var q = Of(f); if (q == null) ties.Add(q = new Tie { f = f, next = Fight.T + 1 }); q.k = Mathf.Min(Full, q.k + n); q.D = Mathf.Max(q.D, D); q.until = Fight.T + KnotFor; q.pop = Fight.T; Sfx.Play("tick", .25f);
        }
        static float Dm { get { return Fight.cx != null ? Fight.cx.D : 1; } }

        static bool Hexer(Hero p, string m)
        {
            switch (m)
            {
                // Knot
                case "wl2_0":
                    At(.22f, () =>
                    {
                        int n = p.N(1); float D = Dm; var s = Palm(p); p.Shoot(new Shot { p = s, a = p.a, sp = 25, home = true, turn = 7, tg = p.target, dmg = 10, kb = 1, c = Fx.Hex, s = .8f, life = .56f * p.mR, on = q => { var f = At_(q, 1.6f); if (f == null) return; Knot(f, n, D); Thread(() => Palm(p), () => f.Chest, .3f); } }); Sfx.Play("cast", .45f, 1.25f);
                    }); break;
                // Cat's cradle
                case "wl2_1":
                    {
                        Foe seen; var at = p.Aim(out seen, 14); At(.3f, () =>
                        {
                            var f0 = seen != null && seen.Hittable ? seen : Target(p, 14); if (f0 != null) at = f0.pos; float reach = 7 * p.mR; var G = new List<Foe>(); foreach (var f in Fight.Foes) if (f.Hittable && Far(f.pos, at) - f.r < reach) G.Add(f); if (G.Count == 0) { Back(p, "Nobody there to tie"); return; } var o = at; G.Sort((a, b) => Far(a.pos, o).CompareTo(Far(b.pos, o)));
                            web = new Web { until = Fight.T + 6 * p.mL, share = p.X ? .5f : 1 / 3f }; for (int i = 0; i < G.Count && i < 4; i++) { var f = G[i]; web.f.Add(f); web.hp.Add(f.hp); Knot(f, 1); Thread(() => Palm(p), () => f.Chest, .4f); } if (web.f.Count < 2) web = null; Sfx.Play("zap", .5f, .7f); Fx.Shock(at, 2.5f, Fx.Hex, .35f);
                        });
                    }
                    break;
                // Unravel
                case "wl2_2":
                    At(.28f, () =>
                    {
                        float heal = 0; int n = 0; bool keep = p.X; foreach (var q in ties.ToArray()) { if (!q.f.Hittable || Far(q.f.pos, p.pos) - q.f.r > 14) continue; int k = q.k; var f = q.f; n++; heal += 1.5f * k; q.k = keep ? 1 : 0; Thread(() => Palm(p), () => f.Chest, .32f); L(.06f + .03f * Mathf.Min(n, 6), () => { if (!f.Hittable) return; p.Strike(f, 9 * k, Yaw(p.pos - f.pos), k > 3 ? 4 : 1, k > 3 ? 2 : 0, k > 2); Fx.Burst(f.Chest, 6 + 5 * k, Fx.Hex, 3 + k); }); } ties.RemoveAll(q => q.k <= 0);
                        if (n == 0) { Back(p, "No knots to pull"); return; } p.Heal(Mathf.Min(20, heal)); Sfx.Play("whoosh"); if (n > 1) Boom(.4f);
                    }); break;
                // Two left feet
                case "wl2_3":
                    {
                        Foe seen; p.Aim(out seen, 14); At(.42f, () =>
                        {
                            var f0 = seen != null && seen.Hittable ? seen : Target(p, 14); if (f0 == null) { Back(p, "Nobody there to trip"); return; } var G = new List<Foe> { f0 }; if (p.X) foreach (var f in Fight.Foes) if (f != f0 && f.Hittable && Far(f.pos, f0.pos) - f.r < 3) G.Add(f);
                            foreach (var g in G) { var f = g; Trip(p, f, 16); Knot(f, 1); L(2, () => Trip(p, f, 11)); float s = R(0, 6); if (UmbraInk.On) UmbraInk.Feet(f, 2.3f); else Fx.Add(2.3f, k => { if (!f.Hittable) return; for (int i = 0; i < 2; i++) { var q = f.pos + Dir(s + i * Mathf.PI + Fight.T * 2.4f, f.r + .25f) + Vector3.up * (.1f + .12f * Mathf.Abs(Mathf.Sin(Fight.T * 5 + i * 1.6f))); Fx.Flat(q - Dir(s + Fight.T * 2.4f, .16f), q + Dir(s + Fight.T * 2.4f, .16f), .09f, Fx.Hex, .9f, .9f); } }); } Sfx.Play("cast", .6f, .8f);
                        });
                    }
                    break;
                // Gossip
                case "wl2_4":
                    At(.36f, () =>
                    {
                        // who has how many now: nobody hears a word twice
                        float reach = 5 * p.mR; var T = ties.FindAll(q => q.f.Hittable && Far(q.f.pos, p.pos) < 18); if (T.Count == 0) { Back(p, "Nobody has a knot to talk about"); return; } var heard = new Dictionary<Foe, int>(); float D = 1; foreach (var q in T) { D = Mathf.Max(D, q.D); foreach (var f in Fight.Foes) { if (f == q.f || !f.Hittable || Far(f.pos, q.f.pos) - f.r > reach) continue; int n; heard.TryGetValue(f, out n); heard[f] = n + q.k; Thread(() => q.f.Chest + Vector3.up * .5f, () => f.Chest + Vector3.up * .5f, .5f); } Fx.Shock(q.f.pos, reach, Fx.Hex, .4f); }
                        if (heard.Count == 0) { foreach (var q in T) p.Strike(q.f, 8, p.a, 0, 0, false); Hud.Note("Nobody near to hear it", 1.2f); } foreach (var q in heard) { p.Strike(q.Key, 13, Yaw(q.Key.pos - p.pos), 1, 0, false); Knot(q.Key, q.Value + (p.X ? 1 : 0), D); } Sfx.Play("roar", .4f, 1.5f);
                    }); break;
                // Straw doll
                case "wl2_5":
                    {
                        Foe f = null; int n = p.N(8), done = 0; At(.12f, () => { f = Target(p, 15); if (f == null) { Back(p, "The doll looks like nobody"); return; } var g = f; Fx.Add(.12f * n + .5f, k => { if (p.down || Fight.P != p) return; Doll(UmbraInk.On ? UmbraInk.Hand(p.rig, 1) + Vector3.up * .15f : Palm(p) + Vector3.up * .28f, done, g.Hittable ? 1 : 1 - k); }); });
                        Action pin = () => { if (f == null || !f.Hittable || p.down || p.hurt > 0 || Far(f.pos, p.pos) - f.r > 18) return; done++; var o = f.Chest + UnityEngine.Random.insideUnitSphere * .25f; var s = o + UnityEngine.Random.onUnitSphere * 1.4f; s.y = Mathf.Max(s.y, o.y + .3f); if (UmbraInk.On) UmbraInk.Pin(s, o); else Fx.Add(.16f, k => Fx.Strip(Vector3.Lerp(s, o, k), Vector3.Lerp(s, o, k) + (s - o) * .5f, .012f, .035f, Tooth, 1, 1, false)); Prick(p, f, 6.5f); if (done % 3 == 0) Knot(f, 1, Dm); if (done == n) { p.Strike(f, 8, p.a, 2, 0, true); Fx.Flash(f.Chest, 1, Fx.Hex); } };
                        for (int i = 0; i < n; i++) { if (i < 8) At(.24f + i * .12f, pin); else { int j = i - 7; At(1.08f, () => L(j * .12f, pin)); } }
                    }
                    break;
                // Evil eye
                case "wl2_6":
                    {
                        var at = p.Aim(); At(.14f, () => Warn(at, 3.3f * p.mR, .76f)); At(.9f, () =>
                        {
                            float l = 5 * p.mL, r = 3.3f * p.mR, D = Dm, T0 = Fight.T; Sfx.Play("hum", .6f, .7f, at); Fx.Shock(at, r, Fx.Hex, .4f); Fx.Add(l, k => Eye(at, r, Mathf.Clamp01((Fight.T - T0) * 4) * Mathf.Clamp01((1 - k) * l * 3)));
                            p.Ground(at, 3.3f, 5, .5f, Fx.Hex, z => p.Each(z.p, z.r, f => { Quiet(f, 5, Yaw(f.pos - z.p), Fight.cx); f.Slow(.35f, .8f); if (z.n % 3 == 1) Knot(f, 1, D); }));
                        });
                    }
                    break;
                // Borrowed strength
                case "wl2_7": At(.2f, () => { loanUntil = Fight.T + 8 * p.mL; foreach (var q in ties) { var f = q.f; if (Far(f.pos, p.pos) < 12) Thread(() => f.Chest, () => p.Chest, .5f); } Fx.Shock(p.pos, 2.4f, Fx.Hex, .4f); Fx.Pillar(p.pos, .6f, Fx.Hex, .4f); Sfx.Play("cast", .7f, .8f); Hud.Note("Borrowed strength", 1.2f); }); break;
                // Bad penny
                case "wl2_8": At(.18f, () => { var f = Target(p, 15); if (f == null) { Back(p, "Nobody there to take it"); return; } coins.Add(new Coin { from = Palm(p), p = Palm(p), to = f, left = p.N(6), l = Hop_(Palm(p), f.pos), cx = Fight.cx }); Sfx.Play("metal", .5f, 1.5f); }); break;
                // The last knot
                case "wl2_9":
                    At(.46f, () =>
                    {
                        var o = p.pos; float r = 8 * p.mR; bool keep = p.X; Rope(o, r, 2); Sfx.Play("whoosh", 1, .7f); p.Each(o, r, f => { Knot(f, 1); Thread(() => o + Vector3.up * .1f, () => f.Chest, .4f); }); L(1.65f, () => Sfx.Play("charge", .6f, 1.2f, o));
                        // whoever is out of the rope when it closes is out
                        L(2, () => { p.Each(o, r + .4f, f => { int k = Count(f); p.Strike(f, 38 + 10 * k, Yaw(o - f.pos), 3, 2, true); if (f.hp > 0) f.Stun(1.3f); if (!keep) ties.RemoveAll(q => q.f == f); Fx.Burst(f.Chest, 10 + 4 * k, Fx.Hex, 5); }); Fx.Shock(o, r * .8f, Fx.Hex, .5f); Boom(1); });
                    }); break;
                default: return false;
            }
            return true;
        }
        static float Hop_(Vector3 a, Vector3 b) { return Mathf.Clamp(Far(a, b) / 24, .16f, .5f); }
        // many small stabs of one cast: the upgrades count, the picture does not stop for each
        static void Prick(Hero p, Foe f, float dmg) { float s = Fight.stop, t = Fight.trauma; if (f.height > .1f || f is Animal) { Nip(f, dmg * Dm); return; } p.Strike(f, dmg, p.a, 0, 0, false); if (f.Alive) { Fight.stop = s; Fight.trauma = t; } }
        static void Trip(Hero p, Foe f, float dmg) { if (!f.Hittable) return; bool falls = !f.boss; p.Strike(f, dmg, f.a, falls ? 1.6f : 0, falls ? 2.2f : 0, falls); if (f.Hittable) f.Slow(.5f, 2.3f); Fx.Dust(f.pos, 7, 3); }

        // ---- every tick ----
        static void Knots(float dt)
        {
            float T = Fight.T; Shared(T); Coins(T, dt); ties.RemoveAll(q => !q.f.Alive || q.k <= 0 || T > q.until);
            for (int i = 0; i < ties.Count; i++) { var q = ties[i]; if (T >= q.next) { q.next = T + 1; Nip(q.f, KnotHurt * q.k * q.D); if (i >= ties.Count || ties[i] != q) break; } if (q.f.Hittable) Loops(q, T); }
            Weak(T); if (T < loanUntil) { int n = 0; lenders.Clear(); foreach (var q in ties) if (q.f.Hittable && Far(q.f.pos, me.pos) < 12) { n += q.k; lenders.Add(q.f); } n = Mathf.Min(10, n); Hold(ref loanB, "loan", 1 + .04f * n, 1); if (WarlockLook.New("wl2_7")) WarlockLook.Loan(me, n, lenders); else for (int i = 0; i < n; i++) { float g = T * 2.6f + i * 6.283f / n; Fx.Dot(me.pos + Dir(g, .7f) + Vector3.up * (1 + .3f * Mathf.Sin(g * 3)), .09f, Fx.Hex, 1); } }
        }
        // A knot takes 7% from the force of a blow, and a quarter more while their strength is borrowed. There is no place in the game that asks an enemy how strong its blow is,
        // so the hero is asked instead: while somebody is about to strike him, he is as hard as that one's knots make him. If two strike at once, the one with the fewer knots counts
        static float Force(Foe f, float T) { int k = Count(f); return (1 - KnotWeak * k) * (k > 0 && T < loanUntil ? .75f : 1); }
        static void Weak(float T)
        {
            float g = 0, all = 0; bool any = false, striking = false; foreach (var f in Fight.Foes) { if (!f.Hittable || f.passive || Wild.On && !f.Hunting) continue; float q = Force(f, T); any = true; all = Mathf.Max(all, q); if (f.st == "swing" && Far(f.pos, me.pos) < 9 * Mathf.Max(1, f.reach)) { striking = true; g = Mathf.Max(g, q); } } if (!striking) g = all; if (any && g < .999f && ties.Count > 0) Hold(ref weakB, "knots", 1, g); else if (weakB != null) { weakB.G = 1; }
            // what they throw: weaker once, when it leaves the hand
            foreach (var o in Fight.Orbs) if (o.from != null && knownOrbs.Add(o)) o.dmg *= Force(o.from, T) / Mathf.Max(.1f, weakB != null && me.buffs.Contains(weakB) ? weakB.G : 1); if (knownOrbs.Count > 60) knownOrbs.Clear();
        }
        // Cat's cradle: what one has lost since the last tick, the others lose in part. What comes through the threads does not go back through them
        static void Shared(float T)
        {
            if (web == null) return; for (int i = web.f.Count - 1; i >= 0; i--) if (web.f[i].gone) { web.f.RemoveAt(i); web.hp.RemoveAt(i); } int n = web.f.Count; if (T > web.until || n < 2) { web = null; return; } var W = web; float sum = 0; var lost = new float[n]; for (int i = 0; i < n; i++) { lost[i] = Mathf.Max(0, W.hp[i] - W.f[i].hp); if (W.f[i].passive) lost[i] = 0; sum += lost[i]; }
            if (sum >= 3) for (int i = 0; i < n; i++) { var f = W.f[i]; float d = Mathf.Min(60, (sum - lost[i]) * W.share); if (d < 1 || !f.Hittable) continue; if (f is Duelist) d /= Duel.Share; float s = Fight.stop, t = Fight.trauma; if (f.height <= .1f) { f.Hurt(d, Yaw(f.pos - me.pos), 0, 0, false); if (f.Alive) { Fight.stop = s; Fight.trauma = t; } } }
            if (sum >= 3 || sum <= 0) for (int i = 0; i < n; i++) W.hp[i] = W.f[i].hp; W.f.RemoveAll(f => !f.Alive); if (W.f.Count != n) { W.hp.Clear(); foreach (var f in W.f) W.hp.Add(f.hp); }
            float A = Mathf.Clamp01((W.until - T) * 2); for (int i = 0; i < W.f.Count; i++) for (int j = i + 1; j < W.f.Count; j++) { if (UmbraInk.On) { UmbraInk.String(W.f[i].Chest, W.f[j].Chest, A, i * 4 + j); continue; } Vector3 a = W.f[i].Chest, b = W.f[j].Chest, c = (a + b) / 2 - Vector3.up * .25f; Fx.Strip(a, c, .035f, .035f, Fx.Hex, .9f * A, .9f * A); Fx.Strip(c, b, .035f, .035f, Fx.Hex, .9f * A, .9f * A); Fx.Dot(c, .11f, Fx.Hex, A); }
        }
        static void Coins(float T, float dt)
        {
            for (int i = coins.Count - 1; i >= 0; i--)
            {
                var c = coins[i]; c.t += dt; var goal = c.home ? me.Chest : c.to.Chest; float k = Mathf.Clamp01(c.t / c.l); c.p = Vector3.Lerp(c.from, goal, k) + Vector3.up * 3.2f * k * (1 - k); if (UmbraInk.On) UmbraInk.Coin(c.p, c.from, goal, k); else { var side = Dir(T * 21, .13f); Fx.Strip(c.p - side, c.p + side, .13f, .13f, new Color(1, .74f, .42f), 1, 1, false); Fx.Dot(c.p, .26f, Fx.Hex, .7f); } if (k < 1) continue;
                if (c.home) { coins.RemoveAt(i); Fx.Flash(c.p, .5f, Fx.Hex); Sfx.Play("pick", .5f); continue; }
                var f = c.to; bool hit = f.Hittable; if (hit) { c.left--; Fight.In(c.cx, () => { Prick(me, f, 10); Knot(f, 1, Dm); }); Sfx.Play("metal", .3f, 1.5f, f.pos); Fx.Flash(f.Chest, .5f, Fx.Hex); } c.from = c.p; c.last = f; c.t = 0;
                // on to somebody else; if there is nobody else, over the hero's hand back to the same one
                Foe b = null; float bd = 9; if (c.left > 0) foreach (var o in Fight.Foes) if (o != f && Fair(o)) { float d = Far(o.pos, f.pos) - o.r + 1.5f * Count(o); if (d < bd) { bd = d; b = o; } } if (b == null && c.left > 0 && f.Hittable && Far(f.pos, me.pos) < 18) { b = f; c.l = .34f; c.from = c.p + Vector3.up * .1f; } else if (b != null) c.l = Hop_(c.from, b.pos); if (b == null) { c.home = true; c.l = Hop_(c.from, me.pos); } else c.to = b;
            }
        }

        // ---- light ----
        static void Thread(Func<Vector3> a, Func<Vector3> b, float l) { if (UmbraInk.On) { UmbraInk.Thread(a, b, l); return; } float s = R(0, 9); Fx.Add(l, k => { Vector3 p = a(), q = b(); var o = p; for (int i = 1; i <= 6; i++) { float u = i / 6f; var c = Vector3.Lerp(p, q, u) + Vector3.up * Mathf.Sin(u * Mathf.PI) * .35f * Mathf.Sin(s + k * 9) * (1 - k); Fx.Strip(o, c, .03f, .03f, Fx.Hex, 1 - k, 1 - k); o = c; } }); }
        static void Loops(Tie q, float T)
        {
            if (UmbraInk.On) { UmbraInk.Knots(q.f, q.k, q.until, q.pop); return; }
            float pop = Mathf.Clamp01(1 - (T - q.pop) * 4), late = q.until - T < 2 ? .45f + .55f * Mathf.Abs(Mathf.Sin(T * 7)) : 1, r = q.f.r + .28f + .25f * pop; var o = q.f.pos + Vector3.up * (q.f.height + .95f * q.f.d.s); for (int i = 0; i < q.k; i++) { float g = T * 1.5f + i * 6.283f / q.k; var c = o + Dir(g, r); var s = Dir(g + 1.57f, .10f + .06f * pop); Fx.Strip(c - s, c + s + Vector3.up * .09f, .035f, .035f, Fx.Hex, late, late); Fx.Strip(c + s, c - s + Vector3.up * .09f, .035f, .035f, Fx.Hex, late, late); Fx.Dot(c + Vector3.up * .045f, .085f, Fx.Hex, .9f * late); }
        }
        static void Doll(Vector3 at, int pins, float a)
        {
            if (UmbraInk.On) { UmbraInk.Doll(at, pins, a); return; }
            var straw = new Color(.93f, .76f, .42f); var s = Dir(Cam.Yaw + 1.57f, 1); at += Vector3.up * .03f * Mathf.Sin(Fight.T * 30) * (pins > 0 ? 1 : 0); Fx.Strip(at - Vector3.up * .14f, at + Vector3.up * .06f, .07f, .055f, straw, a, a, false); Fx.Dot(at + Vector3.up * .14f, .085f, straw, a, false); Fx.Strip(at - s * .15f, at + s * .15f, .03f, .03f, straw, a, a, false); foreach (int k in new[] { -1, 1 }) { Fx.Strip(at - Vector3.up * .12f, at - Vector3.up * .26f + s * .06f * k, .032f, .03f, straw, a, a, false); Fx.Dot(at + Vector3.up * .15f + s * .03f * k - Dir(Cam.Yaw, .08f), .016f, Plum, a, false); }
            for (int i = 0; i < pins; i++) { float g = i * 2.4f; var q = at + s * .05f * Mathf.Sin(g * 3) + Vector3.up * (.10f * Mathf.Cos(g * 2)); var d = s * Mathf.Sin(g) + Vector3.up * Mathf.Cos(g); Fx.Strip(q, q + d * .15f, .006f, .009f, Fx.Hex, a, a); }
        }
        static void Eye(Vector3 at, float r, float open)
        {
            var o = at + Vector3.up * 3.6f; var s = Dir(Cam.Yaw + 1.57f, 1); var look = Vector3.zero; var f = At_(at, r); if (f != null) { look = f.Chest - o; look = look.normalized * .16f; } bool blink = Mathf.Repeat(Fight.T, 2.3f) < .09f; if (UmbraInk.On) { UmbraInk.Eyeball(at, r, open, look, blink); return; } float h = blink ? .04f : .42f * open;
            Vector3 a = Vector3.zero, b = Vector3.zero; for (int i = 0; i <= 12; i++) { float x = i / 6f - 1, y = (1 - x * x) * h; var c = o + s * x * .95f; Vector3 u = c + Vector3.up * y, v = c - Vector3.up * y; if (i > 0) { Fx.Strip(a, u, .055f, .055f, Fx.Hex, open, open); Fx.Strip(b, v, .055f, .055f, Fx.Hex, open, open); } if (i % 3 == 0 && i > 0 && i < 12) Fx.Strip(u, u + Vector3.up * .28f + s * x * .16f, .04f, .01f, Fx.Hex, open, 0); a = u; b = v; }
            if (!blink) { Fx.Dot(o, .34f * open, Tooth, .85f * open, false); Fx.Dot(o + look, .21f * open, Fx.Hex, open); Fx.Dot(o + look * 1.2f, .09f * open, Plum, open, false); } Fx.Strip(o, at, .15f, r * .85f, Fx.Hex, .20f * open, .03f * open);
        }
        static void Rope(Vector3 at, float r, float l)
        {
            if (UmbraInk.On) { UmbraInk.Rope(at, r, l); return; }
            var g = at + Vector3.up * .09f; Fx.Add(l, k => { float t = k * l, close = Mathf.Clamp01((t - (l - .3f)) / .3f), q = r * Mathf.Min(1, t * 5) * (1 - .55f * close * close), h = 1.1f * close; int n = 40; for (int i = 0; i < n; i++) { float a = i * 6.283f / n + t * .35f, b = a + 6.283f / n; float wa = q + .07f * (i % 2 > 0 ? 1 : -1), wb = q - .07f * (i % 2 > 0 ? 1 : -1); Fx.Strip(g + Dir(a, wa) + Vector3.up * h, g + Dir(b, wb) + Vector3.up * h, .075f, .075f, i % 2 > 0 ? Fx.Hex : Tooth, .95f, .95f, i % 2 > 0); } Fx.Ring(g, 0, q, Fx.Hex, .02f, .10f + .25f * k); });
        }
    }
}
