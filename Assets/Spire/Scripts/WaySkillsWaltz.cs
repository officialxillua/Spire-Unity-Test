// The thirty skills of the Blade Dancer as her recordings lead them (Waltz.cs): only what they do to others. Times, damage, reach and upgrades are those of Skills and WaySkillsB; the moments lie where the sabres strike in the movement.
// How it looks is in Waltz and WaltzInk. Without the recordings the old skills are there as before.
using System;
using System.Collections.Generic;
using UnityEngine;
using Ev = System.Collections.Generic.List<System.Collections.Generic.KeyValuePair<float, System.Action>>;

namespace SpireTest
{
    public static partial class WaySkills
    {
        /// how far a skill may be stretched to reach its target
        public static float Stretch(string m) { switch (m) { case "dn1_1": case "dn1_3": return 4.2f; case "dn1_9": case "dn1_6": return 2.6f; case "nT8": return 2.4f; case "nk0": return 2; case "nT3": return 1.9f; case "nT9": return 1.6f; } return 1.45f; }
        /// so far ahead a skill looks for a target of its own
        static float Sees(string m) { switch (m) { case "nT3": return 12; case "nT8": case "nT6": case "dn1_1": return 8; case "nk0": case "dn1_3": case "dn1_6": return 9; case "dn1_9": return 7.5f; case "nT9": return 5.4f; } return 0; }
        static Vector3 HandAt(Hero p) { return p.rig.Hand(.1f); }
        public static Ev Led(Hero p, string m)
        {
            P = p; E = new Ev(); if (!Ok(p.target) && Sees(m) > 0) { var g = Target(Sees(m) * p.mR, 1.4f); if (Ok(g) && Dist(g.pos, p.pos) < Sees(m) * p.mR + 1) { p.target = g; Face(g); } } var tg = p.target; bool own = WaySkills.Has(m);
            switch (m)
            {
                // ---------------- Sabre waltz ----------------
                case "nk0": p.inv = Mathf.Max(p.inv, 1.05f); foreach (float t in new[] { .10f, .42f, .72f }) At(t, () => Sfx.Play("dodge", .5f)); break; // its blows are written in the move itself
                case "nk1": foreach (float t in new[] { .17f, .33f, .50f, .66f, .80f, 1.0f }) At(t, () => Sfx.Play("whoosh", .5f)); break;
                case "nk2": { float[] t = { .19f, .41f, .69f }; int n = p.N(2); for (int i = 0; i < n && i < 3; i++) { int j = i; At(t[i], () => { p.Shoot(new Shot { a = p.a + (j == 0 ? .06f : j == 1 ? -.06f : 0), sp = 20, r = .95f, dmg = 24, pierce = true, kb = 5, c = Crimson.Blood, s = 3.4f, life = .75f, big = j > 1, lift = j > 1 ? 2 : 0 }); Sfx.Play("whoosh"); }); } } break;
                case "nT3": At(.2f, () => { if (Ok(tg)) Crimson.Ribbon(() => HandAt(p), () => tg.Chest, .28f); else { var q = p.Front(6) + Up(1.1f); Crimson.Ribbon(() => HandAt(p), () => q, .28f); } }); At(.26f, () => Sfx.Play("dodge")); At(.43f, () => { p.Fanned(3, 2.4f, 30, 4, p.X ? 7 : 2, true); Boom(.4f); }); break;
                case "nT4": At(.24f, () => { int n = p.N(9); for (int i = 0; i < n; i++) p.Shoot(new Shot { a = p.a + (i - (n - 1) / 2f) * .12f, sp = 21, r = .5f, dmg = 9, kb = 3, c = Crimson.Blood, s = 1.1f, life = .34f * p.mR, pierce = p.X }); Sfx.Play("whoosh"); }); break;
                case "nT5": At(.1f, () => { var x = Fight.cx; var said = new Dictionary<Foe, float>(); p.evadeT = Fight.T + 1.6f * p.mL; p.evaded = f => { float q; if (!f.Hittable || said.TryGetValue(f, out q) && q > Fight.T) return; said[f] = Fight.T + .3f; Fight.In(x, () => p.Strike(f, 20, YawTo(f), 5, 1, true)); p.Gain(6); Crimson.Sweep(f.pos + Up(1), YawTo(f), 1.8f, 2.8f, .8f, .3f); }; }); break;
                case "nT6": { int n = p.N(3); Vector3 o = p.Front(2.5f); float a = p.a; for (int i = 0; i < n; i++) { int j = i; At(.26f + i * .16f, () => { var q = Ok(tg) ? tg.pos : o; WaltzInk.Striker(p.rig, q, a + j * 6.283f / n + .7f, j, .45f); L(.07f, () => p.Around(q, 1.5f, 17, 2, 0)); Sfx.Play("whoosh", .6f); }); } } break;
                case "nT7": At(.28f, () => { p.AddBuff("tempo", 7, 1, 1.12f, 1, 1.22f, 0, p.X ? 14 : 7); Hud.Note("Tempo", 1); Sfx.Play("cast", .6f); }); break;
                case "nT8": p.inv = Mathf.Max(p.inv, .55f); At(.08f, () => Sfx.Play("dodge")); At(.55f, () => { p.Around(p.pos, 3.2f, 48, 7, 3, true, p.X ? 1 : 0); Boom(.5f); Fx.Dust(p.pos, 8, 4); }); break;
                case "nT9": p.inv = Mathf.Max(p.inv, 2.1f); for (int i = 0; i < 11; i++) { int j = i; At(.24f + i * .13f, () => { var F = Those(p.pos, 5.4f * p.mR); if (F.Count > 0) p.Around(F[j % F.Count].pos, 1.6f, 9, .6f); Sfx.Play("whoosh", .5f); }); } At(1.85f, () => { Boom(1); p.Around(p.pos, 5.4f, 42, 11, 3.6f, true); if (p.X) p.Heal(18); }); break;

                // ---------------- Mirage ----------------
                case "dn1_0": At(.15f, () => { float l = 3 * p.mL; var o = p.pos; p.inv = Mathf.Max(p.inv, .3f); MakeDouble(o, p.a, l); Vanish(l, o); p.AddBuff("slip", 3, 1, 1.25f); Sfx.Play("dodge"); }); break;
                case "dn1_1": p.inv = Mathf.Max(p.inv, .30f); At(.06f, () => Sfx.Play("dodge")); foreach (float t in new[] { .22f, .50f }) { bool one = t < .3f; At(t, () => { behind = true; try { int n = 0; foreach (var f in Those(p.pos, 1.9f * p.mR)) if (p.Strike(f, one ? 18 : 9, YawTo(f), one ? 1 : 3, 0, one)) n++; if (n > 0 && one) Boom(.35f); } finally { behind = false; } Sfx.Play("whoosh"); }); } break;
                case "dn1_2": At(.05f, () => { p.inv = Mathf.Max(p.inv, .32f); MakeDouble(p.pos, p.a, 5 * p.mL); Sfx.Play("dodge"); }); break;
                case "dn1_3":
                    {
                        doubles.Sort((x, y) => Dist(x.p, p.pos).CompareTo(Dist(y.p, p.pos))); var d = Fool(); var o = p.pos; float a = p.a, left = 4, dm = .7f; if (d != null) { left = Mathf.Max(3, d.until - T); dm = d.dmg; p.a = YawTo(p.pos, d.p); p.Reach(Dist(d.p, p.pos)); doubles.Remove(d); EndDouble(d); } swapA = o; At(.03f, () => { p.inv = Mathf.Max(p.inv, .4f); Sfx.Play("dodge"); }); At(.18f, () => MakeDouble(o, a, left, dm));
                        At(.23f, () => { p.Around(p.pos, 2.4f, 24, 4, 1.2f, true); p.Around(o, 2.4f, 24, 4, 1.2f, true); Crimson.Sweep(o + Up(1.1f), a, 2.2f, 5, .4f, .32f); Sfx.Play("whoosh"); if (p.X) Vanish(1.2f, o); });
                    }
                    break;
                case "dn1_4": { int n = p.N(5); for (int w = 0; w < 2; w++) { int e = w; At(e == 0 ? .12f : .30f, () => { int k = e == 0 ? n / 2 : n - n / 2; for (int i = 0; i < k; i++) p.Shoot(new Shot { a = p.a + (i - (k - 1) / 2f) * .10f, sp = 34, home = true, turn = 5, tg = tg, dmg = 9, kb = 1, r = .5f, c = Crimson.Blood, life = .55f * p.mR, s = .62f }); unbroken = true; Sfx.Play("whoosh", .7f, 1.4f); L(.5f, () => unbroken = false); }); } } break;
                case "dn1_5": At(.18f, () => { var o = On(p.pos); float l = 5 * p.mL, r = 3.4f * p.mR, t = 0, n = 0, sd = R(0, 30); bool x = p.X; Sfx.Play("cast", .7f, .6f); For(l, dt => { t += dt; n -= dt; float A = Mathf.Min(1, t * 3) * Mathf.Clamp01((l - t) * 2); if (A > .02f) { Fx.Ring(o + Up(.06f), 0, r * Mathf.Clamp01(.4f + t * 4), Crimson.Dark, .55f * A, .30f * A, false); WaltzInk.Rim(o, r * Mathf.Clamp01(.3f + t * 4), A, t, sd, 5); } if (UnityEngine.Random.value < dt * 26 * A) Flow.Puff(5, o + Dir(R(0, 6.28f), r * Mathf.Sqrt(R(0, 1))) + Up(R(.15f, .5f)), Up(.45f), .25f, .3f, 3, Crimson.Dark, 8.5f, 1.4f, .30f); if (UnityEngine.Random.value < dt * 30 * A) Flow.Puff(6, o + Dir(R(0, 6.28f), r * Mathf.Sqrt(R(0, 1))) + Up(.1f), Up(1.4f), .05f, .2f, 2, Crimson.Blood); veiled = Dist(p.pos, o) < r; if (veiled) { goneT = Mathf.Max(goneT, T + .3f); goneAt = o; first = true; } if (n <= 0) { n = .4f; foreach (var f in Those(o, r)) { f.Slow(.4f, .6f); if (x) p.Strike(f, 3.5f, p.a, 0, 0, false); } } }, () => veiled = false); }); break;
                case "dn1_6":
                    {
                        p.inv = Mathf.Max(p.inv, .8f); int n = Mathf.Min(6, p.N(2) + doubles.Count); float a = p.a; var o = p.Front(1.8f); for (int i = 0; i < n - 1; i++) { int j = i; At(.20f + i * .10f, () => { var f = Ok(tg) ? tg : Target(9); var q = f != null ? f.pos : o; WaltzInk.Striker(p.rig, q, a + Mathf.PI + j * 6.283f / Mathf.Max(2, n), j, .34f); L(.08f, () => { behind = j == 0; try { p.Around(q, 1.6f, 18, 0, 0, false); } finally { behind = false; } }); Sfx.Play("whoosh", .7f); }); }
                        At(.62f, () => { p.Fanned(2.9f, 2.2f, 18, 7, 2, true); Sfx.Play("whoosh"); });
                    }
                    break;
                case "dn1_7": At(.32f, () => { quietT = T + 8 * p.mL; quietBy = p.X ? 9 : 6; p.AddBuff("quiet", 8, 1, 1.15f); Say("Quiet feet"); Sfx.Play("cast", .5f, .8f); For(8 * p.mL, dt => { if (p.speed > 1 && UnityEngine.Random.value < dt * 9) Flow.Puff(5, p.pos + Up(.12f), Up(.3f), .10f, .3f, 1, Crimson.Dark, 4, .7f, .35f); }); }); break;
                case "dn1_8":
                    At(.10f, () =>
                    {
                        if (doubles.Count == 0) { var f = tg ?? Target(10); float a = f != null ? YawTo(f) : p.a, d = (f != null ? Dist(f.pos, p.pos) : 3) + 3.5f; MakeDouble(p.pos + Dir(a, d), a + Mathf.PI, 3); } var D = new List<Vector3> { p.pos }; foreach (var d in doubles) D.Add(d.p); bool x = p.X; WaltzInk.Threads(D, .34f);
                        L(.34f, () => { Sfx.Play("metal", .8f, 1.5f); Boom(.5f); var hit = new HashSet<Foe>(); for (int i = 0; i < D.Count; i++) for (int j = i + 1; j < D.Count; j++) { var a = D[i]; var b = D[j]; float g = YawTo(a, b), l = Dist(a, b); WaltzInk.Snap(a, b); foreach (var f in Those((a + b) / 2, l / 2 + 1)) { var d = f.pos - a; float u = Vector3.Dot(d, Dir(g)); if (u > -.3f && u < l + .3f && Mathf.Abs(Vector3.Dot(d, Dir(g + 1.57f))) < .75f * p.mR + f.r && hit.Add(f)) { p.Strike(f, 36, g, 2, 1.5f, true); if (x) f.Stun(.9f); } } } });
                    }); break;
                case "dn1_9":
                    At(.20f, () => { p.inv = Mathf.Max(p.inv, 1.95f); Vanish(2.1f, p.pos); unbroken = true; nineO = p.pos; Sfx.Play("cast", .7f, .6f); }); for (int i = 0; i < 10; i++) { int j = i; At(.36f + i * .135f, () => { var F = Those(nineO, 7.5f * p.mR); if (F.Count == 0) return; var f = F[j % F.Count]; float g = f.a + (j % 3 - 1) * .9f; WaltzInk.Striker(p.rig, f.pos, g, j, .26f); behind = true; try { p.Strike(f, 11, g, .5f, 0, false); } finally { behind = false; } Sfx.Play("whoosh", .5f, 1.2f); }); }
                    At(1.78f, () => { var F = Those(nineO, 7.5f * p.mR); Boom(.9f); behind = true; try { foreach (var f in F) p.Strike(f, 27, f.a, 7, 3, true); } finally { behind = false; } unbroken = false; if (p.X) Vanish(3, p.pos); else goneT = T + .1f; }); break;

                // ---------------- Ribbon Singer ----------------
                case "dn2_0": At(.36f, () => { Verse(m); Sfx.Play("sing", .7f); p.Around(p.pos, 3.3f, 15, 3); p.Heal(4); }); break;
                case "dn2_1": At(.28f, () => { var f = tg ?? Target(12); if (f == null) { Say("Nobody to sing to"); return; } Verse(m); Sfx.Play("sing", .7f, 1.2f); Crimson.Ribbon(() => HandAt(p), () => f.Chest, .5f); L(.3f, () => { if (!Ok(f)) return; p.Strike(f, 9, p.a, 0, 0, false); Charm(f, 4.5f * p.mL); if (p.X) { var F = Those(f.pos, 7); foreach (var o in F) if (o != f) { Charm(o, 4.5f * p.mL); break; } } }); }); break;
                case "dn2_2": At(.16f, () => Sfx.Play("sing", .6f, .9f)); At(.44f, () => { int n = verses; verses = 0; song = ""; for (int i = 0; i <= n; i++) { int j = i; L(i * .07f, () => Sfx.Play("sing", .6f, 1 + j * .12f)); } Boom(.4f + .1f * n); p.Around(p.pos, 4.4f, 15 + 10.5f * n, 5, n > 2 ? 2.4f : 0, true); p.Heal(4 + 4 * n); if (p.X) p.Gain(6 * n); }); break;
                case "dn2_3": { var at = Spot(12); At(.32f, () => { var o = On(Ok(tg) ? tg.pos : at); float l = 5 * p.mL, r = 4 * p.mR, t = 0, sd = R(0, 30); bool x = p.X; Verse(m); Sfx.Play("sing", .6f, .7f); p.Ground(o, 4, 5, .5f, Rose, z => { foreach (var f in Those(z.p, z.r)) { p.Strike(f, 4.5f, p.a, 0, 0, false); f.Slow(.5f, .9f); } if (x && Dist(p.pos, z.p) < z.r) p.HealQuiet(1.8f); }).quiet = true; For(l, dt => { t += dt; float A = Mathf.Min(1, t * 3) * Mathf.Clamp01((l - t) * 3); Fx.Ring(o + Up(.05f), 0, r, Crimson.Dark, .10f * A, .42f * A, false); WaltzInk.Floor(o, r, A, t, sd); }); }); } break;
                case "dn2_4": At(.24f, () => { Verse(m); p.AddBuff("live", 6, 1, 1.15f, 1, 1.15f); p.Heal(5); Say("Step lively", .9f); Sfx.Play("sing", .8f, 1.4f); For(6 * p.mL, dt => { if (p.speed > 2 && UnityEngine.Random.value < dt * 10) Flow.Puff(6, p.pos + Up(.3f), Up(.8f), .2f, .8f, 2, Crimson.Blood); }); }); break;
                case "dn2_5": { List<Foe> F = null; At(.27f, () => { var f = tg ?? Target(13); if (f == null) { Say("Nobody to tie up"); return; } Verse(m); int n = p.N(3); F = Those(f.pos, 8); if (F.Count > n) F.RemoveRange(n, F.Count - n); Sfx.Play("whoosh"); foreach (var g in F) { var e = g; Crimson.Ribbon(() => HandAt(p), () => e.Chest, .45f); } }); At(.50f, () => { if (F != null) foreach (var g in F) if (Ok(g)) { var u = Of(g); u.tie = F; u.tieT = T + 7 * p.mL; u.tieK = .33f; Fx.Burst(g.Chest, 8, Rose, 3); } }); At(.70f, () => { if (F != null) foreach (var g in F.ToArray()) if (Ok(g)) p.Strike(g, 12, YawTo(g) + Mathf.PI, 1.5f, 0, false); Sfx.Play("whoosh"); }); } break;
                case "dn2_6": At(.18f, () => Sfx.Play("sing", .8f, .8f)); At(.46f, () => { float r = 6 * p.mR, a = p.a; Verse(m); foreach (var f in Those(p.pos, r)) if (Mathf.Abs(Mathf.DeltaAngle(YawTo(f) * 57.3f, a * 57.3f)) < 63 || Dist(f.pos, p.pos) < 2) { f.Stun(p.X ? 2.2f : 1.6f); Of(f).asleep = T + (p.X ? 2.2f : 1.6f); f.Slow(.35f, 4); Fx.Burst(f.Chest + Up(.4f), 8, Dream, 2, -2, 1); } }); break;
                case "dn2_7": At(.26f, () => { for (int i = 0; i < p.c.skills.Length; i++) if (p.c.skills[i].move != m && p.ready[i] > T) p.ready[i] = Mathf.Max(T, p.ready[i] - (p.X ? 7 : 4.5f)); p.Gain(18); Verse(m); Verse(m + "b"); Say("Encore", .9f); Sfx.Play("sing", 1, 1.2f); }); break;
                case "dn2_8": At(.32f, () => { float l = 3 * p.mL, r = 5 * p.mR, t = 0, n = 0; bool x = p.X; var F = Those(p.pos, r); Verse(m); Sfx.Play("sing", .9f); foreach (var f in F) f.Stun(Mathf.Min(1.4f, l)); For(l, dt => { t += dt; n -= dt; for (int j = 0; j < F.Count; j++) { var f = F[j]; if (!f.Hittable) continue; if (Soft(f) && Dist(f.pos, p.pos) < 9) { var d = f.pos - p.pos; d.y = 0; float a = Mathf.Atan2(d.x, d.z) + 2.1f * dt, D = Mathf.Lerp(d.magnitude, 2.7f + f.r, 3 * dt); f.pos = new Vector3(p.pos.x, f.pos.y, p.pos.z) + Dir(a, D); f.a = a + 1.57f; f.vel = Vector3.zero; } WaltzInk.Tie(p.Chest + Up(.05f), f.Chest, t, Mathf.Clamp01((l - t) * 6), 0, j * 2.3f); } if (n <= 0) { n = .45f; foreach (var f in F) if (Ok(f) && Dist(f.pos, p.pos) < r + 3) p.Strike(f, 4.5f, p.a, 0, 0, false); } }, () => { Boom(.6f); if (p.MoveName != m || p.move == null) Crimson.Shock(p.pos, r * .8f, .5f); foreach (var f in F) if (Ok(f) && Dist(f.pos, p.pos) < r + 3) { p.Strike(f, 16, YawTo(f), 10, 2, true); if (x) Charm(f, 3); } }); }); break;
                case "dn2_9": At(.36f, () => { int n = p.N(6); float b = 11 + 1.5f * verses; Verse(m); p.ward = Mathf.Max(p.ward, T + n * .65f); bool x = p.X; for (int i = 0; i < n; i++) { int j = i; L(i * .65f, () => { Sfx.Play("sing", .9f, new[] { 1, 1.26f, 1.5f, 1.26f, 1.5f, 2 }[j % 6]); if (p.MoveName != m || p.move == null || j > 5) Crimson.Shock(p.pos, 2.9f, .5f); p.Around(p.pos, 5.2f, b, 2); p.Heal(3, false); }); } L(n * .65f, () => { float r = 5.6f * p.mR; Boom(.8f); if (p.MoveName != m || p.move == null) { Crimson.Shock(p.pos, 3.8f, .5f); WaltzInk.Spiral(p.pos, 3.4f, 1); } p.Around(p.pos, 5.6f, 22, 3, 1.5f, true); foreach (var f in Those(p.pos, r)) Charm(f, x ? 5 : 3); }); }); break;
            }
            return E;
        }
    }
}
