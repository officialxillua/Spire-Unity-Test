// Fiendcaller, the Warlock's second way: it is about his three pets (WarlockPets.cs) and their great uncle Gullet. See WarlockWays.cs. By Abel.
// A fiend is never in the way: nobody bumps into it, it is small, it does not chatter, and it lets go of what is too far from its master.
using System;
using System.Collections.Generic;
using UnityEngine;

namespace SpireTest
{
    public static partial class WarlockWays
    {
        class Fiend
        { public Vector3 spot, was; public float stuckAt, strollAt, gaze; public bool follows; /* where it stands of its own will, see FreePlace */
            public FiendBody body; public int kind = -1; public bool uncle, guest, leaping; public float dart, brag, guard, hurtAt = -9, rise; public Vector3 p, from; public float a, t, life, hp, max, cool, wind = -1, sore, fed, D = 1, look, leapAt, leapFor, high, y, still, skill, brace, slideT, pitted; public Vector3 slide, pit; public int bites, rage; public Foe tg; public Action land; public Cast cx;
        }
        static readonly List<Fiend> fiends = new List<Fiend>(); static Foe sic; static float sicUntil, hideUntil; static bool hideX; static float backAt; static Buff hideB;
        static int Pack_ { get { int n = 0; foreach (var f in fiends) if (!f.uncle) n++; return n; } }
        static Fiend Uncle { get { foreach (var f in fiends) if (f.uncle) return f; return null; } }

        static void Gone(Fiend w) { Fx.Burst(w.p + Vector3.up * .4f * (w.uncle ? 3 : 1), w.uncle ? 36 : 9, Fx.Hex, w.uncle ? 6 : 3, -2); if (called) w.body.Leave(); else w.body.Destroy(); fiends.Remove(w); }
        static void Leap(Fiend w, Foe f, Vector3 to, float s, float high, Action land) { w.leaping = true; w.from = w.p; w.p = w.from; w.tg = f; goalOf[w] = to; w.leapAt = Fight.T; w.leapFor = Mathf.Max(.12f, s); w.high = high; w.land = land; w.wind = -1; }
        static readonly Dictionary<Fiend, Vector3> goalOf = new Dictionary<Fiend, Vector3>();
        // in the open, animals and goblins who mean no harm are left alone, unless one points at them
        static bool Fair(Foe f) { return f.Hittable && (!Wild.On || f.Hunting || f == sic || f.hp < f.max); }

        static bool Fiendcaller(Hero p, string m)
        {
            if (OwnCast(p, m)) return true; // each pet does something of its own (WarlockPets3.cs)
            switch (m)
            {
                // Party piece
                case "wl1_0": At(.4f, () => { var x = Fight.cx; if (Main == null) { if (PetOk(wish)) { Back(p, Pets[wish].name + " needs a rest"); return; } int k = PetOk(2) ? 2 : PetOk(1) ? 1 : PetOk(3) ? 3 : PetOk(4) ? 4 : -1; if (k < 0) { Back(p, ClassQuests.PetsOn ? "You have no companion yet" : "You have no pet"); return; } changeAt = 0; Call(k); if (Main == null) { Back(p, "No pet can come now"); return; } } heel = false; Fx.Shock(p.pos, 1.6f, Fx.Hex, .3f); Trick(p, 1, x); if (p.X) L(1.1f, () => Trick(p, .5f, x)); }); break;
                // Sic them
                case "wl1_1":
                    At(.26f, () =>
                    {
                        float mark = 5 * p.mL; p.Shoot(new Shot { p = Palm(p), a = p.a, sp = 26, home = true, turn = 8, tg = p.target, dmg = 16, c = Fx.Hex, s = 1.2f, life = .7f, on = q =>
                        {
                            var f = At_(q, 1.6f); if (f == null) return; f.markUntil = Fight.T + mark; f.markD = 1.2f; sic = f; sicUntil = f.markUntil; heel = false; Mark(f, mark); int i = 0;
                            foreach (var w in fiends.ToArray()) { if (w.uncle || w.leaping || Far(w.p, f.pos) > 15) continue; var u = w; float D = Fight.cx != null ? Fight.cx.D : 1; Leap(u, f, f.pos, .26f + .06f * i++, 1.6f, () => { Nip(f, 14 * D * Fury(u)); u.body.Snap(); }); }
                        } }); Sfx.Play("cast", .6f);
                    }); break;
                // Bad breath
                case "wl1_2":
                    At(.36f, () =>
                    {
                        Sfx.Play("roar", .55f, 1.15f); Breath(p.pos, p.a, 5.5f * p.mR, 22); p.Fanned(5.5f, 1.5f, 26, 4, 1, true); int i = 0;
                        foreach (var w in fiends.ToArray()) { var f = At_(w.p, 3.2f * p.mR); if (f == null || !Fair(f) && Wild.On) continue; var u = w; L(.10f + .07f * i++, () => { if (!fiends.Contains(u) || !f.Hittable) return; u.a = Yaw(f.pos - u.p); u.body.Snap(); Breath(u.p - Vector3.up * .6f, u.a, 2.8f * p.mR, 5); p.Each(u.p + Dir(u.a, 1.2f), 1.5f * p.mR, e => p.Strike(e, 13, u.a, 1, 0, false)); }); }
                    }); break;
                // Swap skins
                case "wl1_3":
                    p.inv = Mathf.Max(p.inv, .4f); At(.12f, () =>
                    {
                        Fiend b = null; float bs = 1e9f; foreach (var w in fiends) { if (w.leaping) continue; var d = w.p - p.pos; float s = Mathf.Abs(Mathf.DeltaAngle(Yaw(d) * Mathf.Rad2Deg, Cam.Yaw * Mathf.Rad2Deg)) * .05f + Mathf.Abs(d.magnitude - 6) * .3f; if (d.magnitude < 24 && s < bs) { bs = s; b = w; } }
                        var o = p.pos; if (b != null) { var to = b.p; p.Hop(to); b.p = On(o); b.a = p.a; b.wind = -1; b.cool = .2f; } else p.Hop(p.pos + p.Fwd * 5); p.inv = Mathf.Max(p.inv, .4f);
                        foreach (var q in b != null ? new[] { o, p.pos } : new[] { p.pos }) { Fx.Shock(q, 2.7f * p.mR, Fx.Hex, .35f); Fx.Burst(q + Vector3.up, 14, Fx.Hex, 6); p.Around(q, 2.6f, 22, 6, 1.5f, true); } Sfx.Play("boom", .5f, 1.35f);
                    }); break;
                // Feeding time
                case "wl1_4":
                    At(.2f, () =>
                    {
                        if (fiends.Count == 0) { Back(p, "No pet to feed"); return; } if (p.X) p.Heal(12); else { if (p.hp <= 8) { Back(p, "You have too little health to share"); return; } p.hp -= 6; lastHp = p.hp; Pops.Say(p.pos + Vector3.up * 2.1f, "6", Pops.Bad); }
                        foreach (var w in fiends) { w.hp = w.max; w.fed = Fight.T + 8 * p.mL; var u = w; var s = Palm(p); Fx.Add(.34f, k => { var e = u.p + Vector3.up * .5f; var q = Vector3.Lerp(s, e, k) + Vector3.up * 4 * k * (1 - k); Fx.Dot(q, .12f, Fx.Hex, 1); Fx.Dot(q, .05f, Fx.White, 1); }); L(.34f, () => { if (!fiends.Contains(u)) return; u.body.Snap(); Fx.Burst(u.p + Vector3.up * .5f, 6, Fx.Hex, 2, -3); }); } Sfx.Play("gulp", .7f);
                    }); break;
                // Short leash
                case "wl1_5":
                    At(.28f, () =>
                    {
                        float reach = 9 * p.mR; var G = new List<Foe>(); foreach (var f in Fight.Foes) if (f.Hittable && Far(f.pos, p.pos) - f.r < reach && Mathf.Abs(Mathf.DeltaAngle(Yaw(f.pos - p.pos) * Mathf.Rad2Deg, p.a * Mathf.Rad2Deg)) < 44) G.Add(f); G.Sort((a, b) => Far(a.pos, p.pos).CompareTo(Far(b.pos, p.pos))); if (G.Count > 4) G.RemoveRange(4, G.Count - 4);
                        Sfx.Play("metal", .7f, .8f); float a0 = p.a, daze = p.X ? 2 : 1; if (G.Count == 0) { Chain(() => Palm(p), () => p.pos + Dir(a0, reach) + Vector3.up, .35f); return; } int n = G.Count, j = 0;
                        foreach (var g in G) { var f = g; float side = (j++ - (n - 1) / 2f) * .5f; Chain(() => Palm(p), () => f.Chest, .55f); p.Strike(f, 20, a0 + Mathf.PI, 0, 0, false); f.Stun(daze); if (Rooted(f)) continue; var s = f.pos; var e = p.pos + Dir(a0 + side, f.r + 1.5f); L(.07f, () => { for (int i = 1; i <= 10; i++) { int k = i; L(i * .022f, () => { if (f.Hittable) { float u = k / 10f; var q = Vector3.Lerp(s, e, u * u * (3 - 2 * u)); f.pos = new Vector3(q.x, f.pos.y, q.z); if (k == 10) Fx.Dust(f.pos, 5, 3); } }); } }); }
                    }); break;
                // All of them
                case "wl1_6":
                    {
                        var at = p.Aim(); At(.06f, () => Warn(at, 2.6f * p.mR, .36f)); At(.42f, () => { Fx.Shock(at, 3.2f * p.mR, Fx.Hex); Fx.Dust(at, 14, 6); Boom(.6f); p.Around(at, 2.6f, 30, 2, 4.6f, true); foreach (var g in fiends.FindAll(w => w.guest)) Gone(g); int here = PetOut, i = 0; for (int k = 1; k < 3; k++) if (k != here && PetOk(k)) Come(k, at + Dir(p.a + 1.2f + i++ * 2.1f, 1), 8 * p.mL, Dm); });
                    }
                    break;
                // Thick hide
                case "wl1_7": At(.2f, () => { hideUntil = Fight.T + 6 * p.mL; hideX = p.X; Fx.Shock(p.pos, 2, Fx.Hex, .35f); Sfx.Play("metal", .6f, .7f); Hud.Note("Thick hide", 1); }); break;
                // Come home
                case "wl1_8":
                    {
                        var at = p.Aim(); At(.3f, () =>
                        {
                            var f = Target(p, 18); var W = fiends.FindAll(w => !w.uncle && !w.leaping); if (W.Count == 0) { Back(p, "No pet to call home"); return; } W.Sort((a, b) => (a.guest ? 1 : 0) - (b.guest ? 1 : 0)); if (f != null) at = f.pos; Sfx.Play("roar", .5f, 1.5f); var x = Fight.cx; bool whole = p.X; int i = 0;
                            foreach (var w in W) { var u = w; int j = i++; L(j * .16f, () => { if (!fiends.Contains(u)) return; if (Far(u.p, at) > 24) u.p = On(p.pos); Leap(u, f, at, .32f, 2.4f, () => { var q = u.p; u.body.Snap(); if (whole) { u.hp = u.max; Fx.Burst(q + Vector3.up * .6f, 8, Fx.Hex, 2, -3); } Fight.In(x, () => { p.Around(q, 2.6f, j == 0 ? 46 : 26, 6, j == 0 ? 3 : 1, j == 0); Fx.Shock(q, 2.9f * p.mR, Fx.Hex, .35f); Sfx.Play("boom", .6f, 1.05f + .1f * j, q); }); }); }); }
                        });
                    }
                    break;
                // The pit
                case "wl1_9":
                    {
                        var at = p.Aim(); At(.1f, () => Warn(at, 3.2f * p.mR, .52f)); At(.62f, () =>
                        {
                            float r = 3.2f * p.mR, l = 5 * p.mL; float daze = p.X ? 1.2f : 0; float shut = 0; Boom(.6f); Fx.Dust(at, 16, 6); float T0 = Fight.T; Fx.Add(l + .25f, k => Mouth(at, r, Mathf.Clamp01((Fight.T - T0) * 5), Mathf.Max(Mathf.Clamp01(1 - (Fight.T - shut) * 4.5f), Mathf.Clamp01((Fight.T - T0 - l) * 9))));
                            p.Ground(at, 3.2f, 5, .6f, Fx.Hex, z => { shut = Fight.T; Sfx.Play("whoosh", .4f, .6f, at); p.Each(z.p, z.r, f => Quiet(f, 9, Yaw(z.p - f.pos), Fight.cx)); }, z => { p.Around(z.p, 3.2f, 46, 3, daze > 0 ? 0 : 3.4f, true, daze); Fx.Shock(z.p, z.r * 1.2f, Fx.Hex, .5f); Fx.Dust(z.p, 16, 7); Boom(.9f); }, 1.1f);
                        });
                    }
                    break;
                // Gullet
                case "wl1_10":
                    At(.12f, () => Warn(p.Front(2.6f), 1.8f, .78f)); At(.9f, () =>
                    {
                        var o = Uncle; if (o != null) Gone(o); var at = On(me.Inside(p.Front(2.6f))); float h = p.X ? 400 : 200; fiends.Add(new Fiend { uncle = true, body = new FiendBody(3), p = at, a = p.a, life = 32 * p.mL, hp = h, max = h, cool = 1, D = Fight.cx != null ? Fight.cx.D : 1, cx = Fight.cx }); Fx.Shock(at, 5, Fx.Hex, .6f); Fx.Dust(at, 24, 8); Fx.Pillar(at, 1.2f, Fx.Hex); Boom(1); Sfx.Play("roar", 1, .62f, at); p.Around(at, 3, 24, 8, 2.5f, true); Hud.Note("Gullet", 1.4f);
                    }); break;
                default: return false;
            }
            return true;
        }
        static float Fury(Fiend w) { return PetsOwn && !w.uncle ? OwnFury(w) : w.D * (w.fed > Fight.T ? 1.4f : 1); }

        // ---- every tick ----
        static void Fiends(float dt)
        {
            float T = Fight.T; if (PetsOwn) OwnBeat(T, dt); if (sic != null && (!sic.Hittable || T > sicUntil)) sic = null; if (goalOf.Count > fiends.Count + 8) goalOf.Clear();
            Hide(T); int n = Pack_, i = 0; for (int q = fiends.Count - 1; q >= 0; q--) { if (q >= fiends.Count) continue; var w = fiends[q]; w.t += dt; w.cool -= dt * (w.uncle ? UncleQuick * (w.fed > T ? 1.4f : 1) : PetsOwn ? OwnQuick(w) : w.fed > T ? 1.4f : 1); w.sore -= dt; if (Waits(w, T, dt)) continue; if (w.t > w.life || w.hp <= 0) { if (w.hp <= 0 && !w.uncle) Worn(w); Gone(w); continue; } if (w.leaping) { Fly(w, T, dt); continue; } Struck(w); if (w.uncle) Eat(w, T, dt); else Bite(w, i++, n, T, dt); }
        }
        // blows meant for the hero that go into thick hides, and what comes back for them
        static void Hide(float T)
        {
            float lost = lastHp - me.hp; if (T >= hideUntil) { var o = Main; float a = Shield(o); if (a <= 0) return; Hold(ref hideB, "hide", 1, 1 - a); if (lost > .5f && !me.peace) { o.hp -= lost * a / (1 - a); o.hurtAt = T; o.body.Hurt(); } return; }
            bool any = fiends.Count > 0; float part = HidePart; Hold(ref hideB, "hide", 1, any ? 1 - part : .8f); if (lost > .5f && any) { HideStruck(lost); float s = Mathf.Min(lost * part / (1 - part), PetsOwn && part > .8f ? 12 : 60) / fiends.Count; foreach (var w in fiends) { w.hp -= s; w.hurtAt = T; w.body.Hurt(); } }
            if (hideX && lost > .5f && T > backAt) { backAt = T + .4f; Foe b = null; float bd = 4; foreach (var f in Fight.Foes) if (f.Hittable) { float d = Far(f.pos, me.pos) - f.r - (f.st == "swing" ? 2 : 0); if (d < bd) { bd = d; b = f; } } if (b != null) { Fx.Flash(b.Chest, .8f, Fx.Hex); Nip(b, 14); } }
            if (!WarlockLook.New("wl1_7")) for (int k = 0; k < 5; k++) { float g = T * 1.6f + k * 1.257f; var o = me.pos + Dir(g, .75f) + Vector3.up * (1 + .15f * Mathf.Sin(g * 2)); Fx.Strip(o - Vector3.up * .14f, o + Vector3.up * .14f, .10f, .02f, Fx.Hex, .7f, .5f); }
        }
        /// for the light of Thick hide (WarlockLook.cs): does it hold, how long still, and where the pet is that takes its part
        public static bool HideOn { get { return Fight.T < hideUntil; } } public static float HideLeft { get { return Mathf.Max(0, hideUntil - Fight.T); } } public static Vector3? PetAt { get { var w = Main; return w != null ? w.body.Place + Vector3.up * .5f : (Vector3?)null; } }
        // an enemy's blow also meets the fiends that stand in it
        static void Struck(Fiend w)
        {
            if (w.sore > 0) return; foreach (var f in Fight.Foes) { if (PetsOwn && IsHeld(f) && !(f is Animal)) continue; if (f.st != "swing" || f.atk == null || f.atk.orb > 0) continue; var d = w.p - f.pos; d.y = 0; float D = d.magnitude; if (D - (w.uncle ? .9f : .3f * Pets[w.kind].size) > f.atk.R * f.reach || D > .3f && Mathf.Abs(Mathf.DeltaAngle(Yaw(d) * Mathf.Rad2Deg, f.a * Mathf.Rad2Deg)) * Mathf.Deg2Rad > f.atk.arc / 2 + .15f) continue; w.hp -= f.atk.dmg * Mathf.Min(2, f.power) * (T_brace(w) ? .4f : PetsOwn && (w.kind == 1 || w.kind == 4) ? .5f : 1); w.sore = .6f; w.hurtAt = Fight.T; w.body.Hurt(); Fx.Bits(w.p + Vector3.up * .5f, 5, Fx.Hex, 2); return; }
        }
        static bool T_brace(Fiend w) { return Fight.T < w.brace; }
        static void Fly(Fiend w, float T, float dt)
        {
            float k = Mathf.Clamp01((T - w.leapAt) / w.leapFor); Vector3 to; if (w.tg != null && w.tg.Hittable) goalOf[w] = to = w.tg.pos; else if (!goalOf.TryGetValue(w, out to)) to = w.p; var q = Vector3.Lerp(w.from, to, k); var d = to - w.from; if (d.sqrMagnitude > .01f) w.a = Yaw(d); w.p = On(q); w.y = w.high * 4 * k * (1 - k); w.body.Set(w.p + Vector3.up * w.y, w.a, 0, k > .3f ? 1 : .3f, k * 200 - 60, 1, dt); Fx.Strip(w.p + Vector3.up * (w.y + .4f), w.p + Vector3.up * (w.y + .4f) - Dir(w.a, .9f), .14f, .02f, Fx.Hex, .7f, 0);
            if (k < 1) return; w.leaping = false; w.y = 0; w.cool = .4f; if (w.tg != null) w.p = On(me.Inside(w.p - Dir(w.a, w.tg.r + .55f + Arm_(w)))); goalOf.Remove(w); var l = w.land; w.land = null; if (l != null) l();
        }
        static void Bite(Fiend w, int i, int n, float T, float dt)
        {
            var K = Pets[w.kind]; Nature(w, T, dt); if (w.leaping) return; float quick = PetsOwn ? OwnQuick(w) : w.fed > T ? 1.4f : 1, big = .30f * K.size; w.look -= dt; if (w.look <= 0 && w.wind < 0 || w.tg != null && !w.tg.Hittable) { w.look = .3f; w.tg = Choose(w); }
            // never lost behind a wall or a hill: far from its master it is simply there again
            float away = Far(w.p, me.pos); if (away > 20) { Fx.Burst(w.p + Vector3.up * .4f, 8, Fx.Hex, 3); w.p = On(me.Inside(me.pos - me.Fwd * 1.8f)); w.tg = null; Fx.Burst(w.p + Vector3.up * .4f, 8, Fx.Hex, 3); }
            if (PetsOwn && Ranged(w, i, n, T, dt)) return; if (PetsOwn && T < w.still) { Spread(w, i, big, dt); Game.I.Keep(ref w.p); w.p = On(w.p); w.body.Set(w.p, w.a, 0, 0, 0, 1, dt); return; }
            bool on = w.tg != null; bool pit = PetsOwn && T < w.pitted, free = !on && !pit && !w.guest, strolls = false; if (on) w.follows = true; var goal = on ? w.tg.pos : pit ? w.pit : free ? FreePlace(w, big, T, out strolls) : me.pos + Dir(me.a + Place_(w, i, n), 1.5f + big); var h = goal - w.p; h.y = 0; float D = h.magnitude, stop = on ? w.tg.r + .25f + big + Arm_(w) : .35f, v = 0;
            if (w.wind >= 0)
            {
                w.wind += dt * quick; if (on && D > .05f) w.a = Yaw(h); if (w.wind >= K.wind) { w.wind = -1; w.cool = K.every * Slower + K.wind * (Slower - 1); w.body.Show(w.kind == 1 ? "snap" : "nip"); if (on && D < w.tg.r + 1.05f + big + Arm_(w)) { Nip(w.tg, K.bite * Fury(w) * (w.tg is Duelist ? .3f : 1)); w.rage = 0; if (!(w.tg is Duelist)) Fx.Flash(w.tg.Chest, .2f + .1f * K.size, Fx.Hex); } }
            }
            // a target that walks is bitten as well: it is enough to be nearly there
            else if (on && w.cool <= 0 && D < stop + .4f) w.wind = 0;
            else if (D > stop) { v = Mathf.Min(on ? K.speed * quick : strolls ? 1.7f : D > 2 ? Mathf.Max(K.speed * quick, me.speed) * Mathf.Min(2, 1 + (D - 2) * .22f) : Mathf.Max(3.2f, me.speed), (D - stop) / Mathf.Max(dt, .001f)); w.p += h / D * v * dt; w.a += Mathf.DeltaAngle(w.a * Mathf.Rad2Deg, Yaw(h) * Mathf.Rad2Deg) * Mathf.Deg2Rad * (1 - Mathf.Exp(-12 * dt)); }
            else if (free) Gaze(w, dt);
            foreach (var o in fiends) if (o != w && !o.leaping) { var d = w.p - o.p; d.y = 0; float m = d.magnitude, r = big + (o.uncle ? 1.1f : .32f * Pets[o.kind].size); if (m < r) w.p += (m > .01f ? d / m : Dir(i * 2.1f, 1)) * (r - m) * Mathf.Min(1, 8 * dt); }
            Game.I.Keep(ref w.p); w.p = On(w.p); w.body.Set(w.p - Vector3.up * Mathf.Max(0, .5f - w.t * 2.6f) * K.size, w.a, v, w.wind >= 0 ? Mathf.Clamp01(w.wind / (K.wind * .75f)) : 0, 0, 1, dt); if (w.life - w.t < 2 && Mathf.Repeat(T * 5, 1) < .5f) Fx.Dot(w.p + Vector3.up * .45f * K.size, .3f * K.size, Fx.Hex, .35f); if (w.fed > T && R(0, 1) < dt * 5) Fx.Bits(w.p + Vector3.up * .5f, 1, Fx.Hex, .8f, -2);
        }
        static Foe Choose(Fiend w)
        {
            if (heel && !w.guest) return null; if (sic != null && sic.Hittable && Far(sic.pos, me.pos) < 18) return sic; foreach (var q in new[] { Fight.Lock, me.target }) if (q != null && Fair(q) && Far(q.pos, me.pos) < 18) return q; Foe b = null; float bd = 12; foreach (var f in Fight.Foes) { if (!Fair(f) || Far(f.pos, me.pos) > 14) continue; float d = Far(f.pos, w.p) - f.r - (f == w.tg ? 4 : 0); if (d < bd) { bd = d; b = f; } } return b;
        }

        // ---- Gullet: between his nephews' master and the enemy, mouth first ----
        static void Eat(Fiend w, float T, float dt)
        {
            Foe b = sic; if (b == null || Far(b.pos, me.pos) > 9) { b = null; float bd = 10; foreach (var f in Fight.Foes) if (Fair(f)) { float d = Far(f.pos, me.pos) - f.r; if (d < bd) { bd = d; b = f; } } } w.tg = b;
            float near = b != null ? Far(b.pos, me.pos) : 9; var goal = me.pos + (b != null ? Dir(Yaw(b.pos - me.pos), Mathf.Clamp(near - b.r - 1.3f, 1.3f, 4.5f)) : Dir(me.a + .5f, 2.4f)); var h = goal - w.p; h.y = 0; float D = h.magnitude, v = 0; if (D > 16) { w.p = On(me.Inside(goal)); D = 0; Fx.Shock(w.p, 2, Fx.Hex, .3f); }
            float face = b != null ? Yaw(b.pos - w.p) : me.a; if (w.wind < 0 && D > .5f) { v = Mathf.Min(4.8f * (w.fed > T ? 1.4f : 1), D * 3); w.p += h / D * v * dt; } w.a += Mathf.DeltaAngle(w.a * Mathf.Rad2Deg, face * Mathf.Rad2Deg) * Mathf.Deg2Rad * (1 - Mathf.Exp(-7 * dt));
            if (w.wind >= 0)
            {
                w.wind += dt; if (w.wind >= .5f)
                {
                    w.wind = -1; w.cool = 1.7f; w.body.Snap(); w.bites++; bool hard = w.bites % 3 == 0; var q = w.p + Dir(w.a, 1.5f); Sfx.Play("whoosh", .7f, .6f, w.p); foreach (var f in Fight.Foes.ToArray()) { if (!f.Hittable || Far(f.pos, q) - f.r > 1.7f) continue; float dm = 18 * Fury(w); if (!f.boss && !(f is Duelist) && f.hp < f.max * UncleEats) { dm *= 3; Fx.Burst(f.Chest, 20, Fx.Hex, 3, -4); Sfx.Play("gulp", .8f); } if (hard) { var u = f; Fight.In(plain, () => me.Strike(u, dm, w.a, 4, 2.4f, true)); } else Nip(f, dm); }
                }
            }
            else if (w.cool <= 0 && b != null && Far(b.pos, w.p) - b.r < 2.6f) { w.wind = 0; Sfx.Play("warn", .25f, 1, w.p); }
            // he holds them on himself: up to three who are near him forget the hero
            OwnUncle(w, T, dt); Lure(w, 3, 5.5f, dt);
            // lords do not forget anybody: of their blows he takes a third, as long as he stands close by
            bool lord = false; foreach (var f in Fight.Foes) if (f.Hittable && (f.boss || f is Duelist) && Far(f.pos, w.p) < 5) lord = true; if (lord && Far(w.p, me.pos) < 5) { Hold(ref uncleB, "uncle", 1, .7f); float lost = lastHp - me.hp; if (lost > .5f) { w.hp -= lost * .43f; w.body.Hurt(); } }
            Game.I.Keep(ref w.p); w.p = On(w.p); w.body.Set(w.p - Vector3.up * Mathf.Max(0, 1.6f - w.t * 5), w.a, v, w.wind >= 0 ? Mathf.Clamp01(w.wind / .35f) : .12f + .06f * Mathf.Sin(T * 2), 0, 1, dt); float c = w.hp / w.max; Fx.Ring(w.p + Vector3.up * .06f, 1.25f, 1.33f, Fx.Hex, .7f, .7f, true, w.a - Mathf.PI * c, Mathf.PI * 2 * c);
        }
        static Buff uncleB;

        // ---- light ----
        static void Warn(Vector3 at, float r, float l) { var g = at + Vector3.up * .07f; Fx.Add(l, k => { Fx.Ring(g, r - .1f, r, Fx.Hex, .9f, .9f); Fx.Ring(g, 0, r * k, Fx.Hex, .06f, .4f); }); }
        static void Mark(Foe f, float l) { if (UmbraInk.On) { UmbraInk.Mark(f, l); return; } float seed = R(0, 6); Fx.Add(l, k => { if (!f.Hittable) return; var o = f.pos + Vector3.up * (f.height + .08f); float r = f.r + .45f; for (int i = 0; i < 4; i++) { float g = seed + Fight.T * 1.8f + i * 1.571f; Fx.Ring(o, r, r + .10f, Fx.Hex, .9f, .9f, true, g, .8f); Fx.Flat(o + Dir(g, r + .35f), o + Dir(g, r), .06f, Fx.Hex, .2f, 1); } }); }
        static void Breath(Vector3 at, float yaw, float reach, int n)
        {
            if (n > 20 && UmbraInk.On) { UmbraInk.Breath(at, yaw, reach); return; } // his own; that of the pets stays
            float seed = R(0, 9); var o = at + Vector3.up * 1.3f; Fx.Toward(o + Dir(yaw, .4f), yaw, n, Fx.Hex, reach * 2.2f, .45f);
            Fx.Add(.5f, k => { float a = 1 - k; for (int i = 0; i < 9; i++) { float g = yaw + (i - 4) * .165f, r = reach * Mathf.Min(1, k * 2.4f) * (.62f + .38f * Mathf.PerlinNoise(i * 2.3f, seed)); var q = o + Dir(g, r) - Vector3.up * .45f * k; Fx.Dot(q, .30f + reach * .11f * k, i % 2 > 0 ? Plum : Fx.Hex, (i % 2 > 0 ? .5f : .34f) * a, i % 2 == 0); } });
        }
        static void Chain(Func<Vector3> a, Func<Vector3> b, float l)
        {
            if (UmbraInk.On) { UmbraInk.Chain(a, b, l); return; }
            Fx.Add(l, k => { float o = Mathf.Min(1, k * 6), z = 1 - Mathf.Max(0, k - .7f) * 3.3f; Vector3 s = a(), e = Vector3.Lerp(s, b(), o), d = e - s; int n = Mathf.Clamp((int)(d.magnitude / .34f), 1, 30); for (int i = 0; i < n; i++) { var q = s + d * ((i + .15f) / n); Fx.Strip(q, q + d * (.7f / n), i % 2 > 0 ? .055f : .028f, i % 2 > 0 ? .055f : .028f, i % 2 > 0 ? Fx.Hex : Tooth, z, z, i % 2 > 0); } Fx.Dot(e, .22f, Fx.Hex, .8f * z); });
        }
        // a mouth in the ground: out 0 to 1 how far it has opened, bite 0 to 1 how far it is shut
        static void Mouth(Vector3 at, float r, float open, float bite)
        {
            if (UmbraInk.On) { UmbraInk.Mouth(at, r, open, bite); return; }
            var g = at + Vector3.up * .05f; r *= open; Fx.Ring(g, 0, r * .86f, Plum, .92f, .55f, false); Fx.Ring(g + Vector3.up * .02f, r * .82f, r, Fx.Hex, .8f, .25f); int n = 14; for (int i = 0; i < n; i++) { float a = i * 6.283f / n + .1f; var b = g + Dir(a, r * .92f); float h = (i % 2 > 0 ? .85f : .55f) * open; var tip = b - Dir(a, Mathf.Lerp(.12f, r * .78f, bite)) + Vector3.up * h * (1 - .45f * bite); Fx.Strip(b, tip, .17f, .015f, Tooth, 1, 1, false); Fx.Strip(b, tip, .20f, .02f, Fx.Hex, .35f, 0); }
        }
    }
}
