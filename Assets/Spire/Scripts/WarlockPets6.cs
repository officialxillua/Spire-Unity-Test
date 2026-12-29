// Cinder's own fire: how she fights by herself, and what she makes of each Fiendcaller ability. By Abel. Her body and moves are Jimmy's (WarlockBodies5.cs), the switch between her and Nettle is in WarlockPets5.cs.
// Each function in WarlockPets3.cs that knows Nettle asks here first (Burns); with Nettle out nothing of this runs. Whoever burns, burns by what the game has: Foe.Burn. People in a duel do not burn, her blows on them are as small as Nettle's.
// Of all pets she does the most from range and stands the least. Her fire is purple.
using System;
using System.Collections.Generic;
using UnityEngine;

namespace SpireTest
{
    public static partial class WarlockWays
    {
        const float CinderHp = 46; 
        // the Warlock's fire is always purple (Owen): a deep violet edge, a lilac flame, a heart nearly white. Bluer than the pink of the hexes
        public static readonly Color Lick = new Color(.74f, .36f, 1), Glow_ = new Color(.96f, .89f, 1), Rim = new Color(.33f, .10f, .86f), Soot = new Color(.11f, .04f, .20f);
        static bool Burns(Fiend w) { return w != null && !w.uncle && w.body is CinderBody; }
        static float HpOf(int k) { return k == Nettle_ && PetsOwn && CinderOn ? CinderHp : Pets[k].hp; }

        // ================ fire ================
        // sets on fire, or keeps the fire that is there. The beat of a fire that burns already goes on, or many small ones would never hurt
        static void Scorch(Foe f, float perSecond, float s) { if (f == null || !f.Hittable || f.passive && f.hp < 9000 || f is Duelist) return; bool was_ = f.burnT > 0; float n = f.burnN; f.Burn(was_ ? Mathf.Max(f.burnD, perSecond) : perSecond, was_ ? Mathf.Max(f.burnT, s) : s); if (was_) f.burnN = n; Lit(f); }
        // who burns by her or by the Warlock (nobody else sets fires in the Warlock's game): a small flame on it, and a small mark each time the fire bites instead of the big one of a blow (asked by Foe.cs)
        static readonly Dictionary<Foe, float> lit = new Dictionary<Foe, float>(); public static void Ember(Foe f) { var P = Fight.P; if (P == null || P.c.id != "warlock") return; WarlockLook.Small(Lick); Lit(f); }
        static void Lit(Foe f) { float t; if (lit.TryGetValue(f, out t) && t > Fight.T) return; if (lit.Count > 40) lit.Clear(); lit[f] = Fight.T + 30; float q = R(0, 9); Fx.Add(30, k => { if (!f.Hittable || f.burnT <= 0) return; float a = Mathf.Min(1, f.burnT * 3); var c = f.Chest + Vector3.up * f.height; Tongue(c + Dir(q, f.r * .7f), .55f, .10f, q, a); Tongue(c + Dir(q + 2.6f, f.r * .8f) - Vector3.up * .35f, .42f, .08f, q + 2, a); }); }
        static float Up_ { get { return Fight.cx != null ? Fight.cx.D : 1; } }
        // one tongue of fire standing on a place
        static void Tongue(Vector3 b, float h, float w, float seed, float a)
        {
            // narrow at the foot, a belly, a long tip that whips about: purple needs the shape to be read as fire
            float t = Fight.T * 9 + seed * 5, q = h * (.95f + .35f * Mathf.Sin(t * 1.3f)), x = Mathf.Sin(t), y = Mathf.Cos(t * .8f); var m = b + new Vector3(.04f * x, .30f * q, .03f * y); var n = b + new Vector3(-.11f * x * h, .68f * q, .09f * y * h); var e = b + new Vector3(.20f * Mathf.Sin(t + 1.2f) * h, 1.15f * q, -.10f * y * h);
            Fx.Dot(m, w * 3.4f, Lick, .30f * a); Fx.Strip(b, m, w * .7f, w * 1.45f, Rim, .55f * a, .75f * a, false); Fx.Strip(m, n, w * 1.45f, w * .85f, Rim, .75f * a, .65f * a, false); Fx.Strip(n, e, w * .85f, .004f, Rim, .65f * a, .1f * a, false);
            Fx.Strip(b, m, w * .45f, w * .95f, Lick, .9f * a, .95f * a, false); Fx.Strip(m, Vector3.Lerp(n, e, .35f), w * .95f, .01f, Lick, .95f * a, .7f * a, false); Fx.Strip(b, m, w * .30f, w * .58f, Glow_, a, a, false); Fx.Strip(m, Vector3.Lerp(m, n, .8f), w * .58f, .006f, Glow_, a, .6f * a, false);
        }
        static Vector3 Ground_(Vector3 p, float h = .05f) { return new Vector3(p.x, (Wild.On ? Wild.Y(p.x, p.z) : p.y) + h, p.z); }
        // burning floor: what it does is said by the zone, this is only seen. ring: only its rim burns
        static void Blaze(Func<Vector3> at, float r, float l, bool ring = false)
        {
            int n = Mathf.Clamp((int)(r * (ring ? 5.5f : 4.5f)), 5, 12); if (Flow.Amount < .6f) n = n / 2 + 1; float s0 = R(0, 9); Fx.Add(l, k => { float a = Mathf.Min(1, k * l * 5) * Mathf.Clamp01((1 - k) * l * 2.5f); var c = at(); var g = Ground_(c); if (!ring) Fx.Ring(g, 0, r, Soot, .55f * a, .30f * a, false); Fx.Ring(g + Vector3.up * .01f, r - .16f, r, Lick, .15f * a, .85f * a, false); Fx.Ring(g + Vector3.up * .01f, r, r + .13f, Rim, .75f * a, 0, false); for (int i = 0; i < n; i++) { float t = s0 + i * 2.399f, d = ring ? r - .05f : r * Mathf.Sqrt((i + .5f) / n) * .92f; if (ring) t = s0 + i * 6.283f / n + Fight.T * .5f; Tongue(Ground_(c + Dir(t, d), 0), .80f + .30f * Mathf.Sin(i * 3.1f), .13f, i + s0, a); } });
        }
        // a strip of burning floor from a to b, running forward
        static void Trail_(Vector3 a, Vector3 b, float w, float run, float l)
        {
            a = Ground_(a); b = Ground_(b); int n = Mathf.Clamp((int)((b - a).magnitude * 1.6f), 4, 18); if (Flow.Amount < .6f) n = n / 2 + 1; Fx.Add(l, k => { float t = k * l, h = Mathf.Clamp01(t / run), o = Mathf.Clamp01((l - t) * 2.5f); var e = Vector3.Lerp(a, b, h); if ((e - a).sqrMagnitude < .01f) return; Fx.Flat(a, e, w + .10f, Rim, .30f * o, .45f * o, false); Fx.Flat(a + Vector3.up * .01f, e + Vector3.up * .01f, w, Soot, .65f * o, .65f * o, false); Fx.Flat(a + Vector3.up * .02f, e + Vector3.up * .02f, w * .45f, Lick, .55f * o, .80f * o, false); for (int i = 0; i < n; i++) { float u = (i + .5f) / n; if (u > h) break; float fresh = Mathf.Clamp01(1 - (h - u) * 2.2f); Tongue(Vector3.Lerp(a, b, u) + Dir(i * 2.4f, w * .5f), .45f + .65f * fresh * (h < 1 ? 1 : 0) + .1f * Mathf.Sin(i * 2), .13f, i, o); } if (h < 1) Fx.Dot(e + Vector3.up * .4f, .5f, Lick, .6f); });
        }
        // a ball of fire. then: what it does where it lands
        static void Fireball(Fiend w, Foe f, float size, Action then)
        {
            if (f == null || !f.Hittable) return; var a = w.body.Muzzle; float l = Mathf.Clamp(Far(a, f.pos) / 19, .08f, .7f), up = R(.05f, .30f), s = size; var last = f.Chest; var x = Fight.cx; Fx.Add(l, k => { if (f.Hittable) last = f.Chest + Vector3.up * f.height; var q = Vector3.Lerp(a, last, k) + Vector3.up * up * 4 * k * (1 - k); var t = (last - a).normalized; Fx.Strip(q - t * 1.25f * s, q, .02f, .17f * s, Rim, 0, .75f, false); Fx.Strip(q - t * .80f * s, q, .01f, .12f * s, Lick, 0, .95f, false); Fx.Dot(q, .24f * s, Rim, .55f); Fx.Dot(q, .16f * s, Lick, 1, false); Fx.Dot(q, .09f * s, Glow_, 1, false); });
            L(l, () => { if (me == null) return; Fx.Flash(last, .34f * s, Lick); var o = last; Fx.Add(.24f, k => { for (int i = 0; i < 5; i++) { float g = i * 1.257f + s; Fx.Strip(o, o + new Vector3(Mathf.Cos(g), Mathf.Sin(g) + .5f, Mathf.Sin(g * 2)) * (.62f * s * k), .06f * (1 - k), .004f, i % 2 > 0 ? Rim : Lick, 1 - k, 0, false); } }); if (f.Hittable) Fight.In(x, then); });
        }
        static void Pop_(Vector3 at, float r) { var g = Ground_(at); Fx.Shock(g, r, Lick, .35f); Fx.Add(.35f, k => { Fx.Ring(g + Vector3.up * .02f, r * k, r * k + .16f, Rim, .8f * (1 - k), 0, false); for (int i = 0; i < 8; i++) { float a = i * .785f; Tongue(g + Dir(a, r * .8f * k), .9f * (1 - k), .10f, i, 1 - k); } }); }
        // everybody in a line from a: hit once
        static List<Foe> InLine(Vector3 a, float yaw, float l, float wide) { var F = new List<Foe>(); foreach (var e in Fight.Foes) { if (!Fair(e)) continue; var d = e.pos - a; float u = Vector3.Dot(d, Dir(yaw, 1)), v = Mathf.Abs(Vector3.Dot(d, Dir(yaw + 1.571f, 1))); if (u > -.3f && u < l + e.r && v < e.r + wide) F.Add(e); } return F; }

        // ================ by herself ================
        /// true: she threw, ran or stepped back, the rest of Ranged has nothing to add but the walking
        static void CinderShoots(Fiend w, Foe f, float T)
        {
            float k = OwnFury(w) * (f is Duelist ? .48f : 1); Face(w, f.pos); w.bites++; bool fed = w.fed > T;
            // many before her: a line of fire
            if (!fed && w.bites % 4 == 0 && InLine(w.p, w.a, 9, .8f).Count > 1) { w.cool = 2.0f * Slower; w.still = T + .8f; float s = w.body.Do("wave", 1.25f); L(s, () => { if (Alive(w)) FireLine(w, w.a, 9, e => { Nip(e, 5.5f * OwnFury(w) * (e is Duelist ? .3f : 1)); Scorch(e, 2, 2); }); }); return; }
            if (fed || w.bites % 3 == 0) { w.cool = (fed ? 1.2f : 1.75f) * Slower; w.still = T + .75f; w.body.Do("triple", 1.2f); for (int i = 0; i < 3; i++) L(CinderBody.Three[i] / 1.2f, () => { if (Alive(w)) Fireball(w, f, .85f, () => { Nip(f, (fed ? 5.4f : 4.3f) * k); Scorch(f, 2, 2); }); }); return; }
            w.cool = 1.3f * Slower; w.still = T + .42f; L(w.body.Do("throw", 1.15f), () => { if (Alive(w)) Fireball(w, f, 1, () => { Nip(f, 7.4f * k); Scorch(f, 2, 2); }); });
        }
        static void FireLine(Fiend w, float yaw, float l, Action<Foe> hit) { var a = w.p; var x = Fight.cx; Trail_(a + Dir(yaw, .7f), a + Dir(yaw, l), .55f, .30f, .95f); foreach (var e in InLine(a, yaw, l, .75f)) { var u = e; L(Mathf.Clamp(Far(u.pos, a) / l, 0, 1) * .30f, () => { if (u.Hittable) Fight.In(x, () => hit(u)); }); } }
        /// somebody is too near. First a step back over her own fire; is that not ready, she strikes the ground
        static bool CinderFlees(Fiend w, Foe near, float T)
        {
            if (T > w.dart) { var away = w.p - near.pos; away.y = 0; float g = away.sqrMagnitude > .01f ? Yaw(away) : w.a + Mathf.PI; w.dart = T + 4; w.wind = -1; w.a = g + Mathf.PI; w.body.Do("stepback"); w.slide = Dir(g, 6.5f); w.slideT = T + .5f; var o = w.p; Blaze(() => o, 1.1f, 1.2f); foreach (var f in Around(o, 1.5f)) Scorch(f, 2, 2); return true; }
            if (T > w.skill) { w.skill = T + 7; float k = OwnFury(w); Act(w, "burst", 1.35f, () => { foreach (var f in Around(w.p, 2.6f)) { Nip(f, 7 * k * (f is Duelist ? .3f : 1)); Scorch(f, 2, 2); if (!Rooted(f)) f.vel += (f.pos - w.p).normalized * 5; } }); return true; } return false;
        }

        // ================ the abilities ================
        static void CinderTrick(Hero p, Fiend w, float part)
        {
            var F = Around(w.p, 11 * p.mR); if (F.Count == 0) return; F.Sort((a, b) => (a == p.target ? -1 : 0) - (b == p.target ? -1 : 0)); Face(w, F[0].pos); w.still = Fight.T + .95f; w.cool = Mathf.Max(w.cool, 1); w.body.Do("triple"); var x = Fight.cx;
            for (int i = 0; i < 3; i++) { int j = i; L(CinderBody.Three[i], () => { if (!Alive(w)) return; Foe f = F[j % F.Count]; if (!f.Hittable) f = At_(f.pos, 6); if (f == null) return; Fight.In(x, () => Fireball(w, f, 1.7f, () => { var at = f.pos; float r = 1.9f * p.mR; Pop_(at, r); Sfx.Play("fire", .5f, 1.1f, at); foreach (var e in Around(at, r)) { Hit_(e, (e == f ? F.Count > 1 ? 15 : 24 : 2) * part, at); Scorch(e, 2 * part, 3); } })); }); }
        }
        // points at it: a flame sits on its head and it burns as long as the mark lasts, then the flame bursts
        static void CinderSic(Hero p, Fiend w, Foe f, float mark)
        {
            Face(w, f.pos); float D = Up_; Act(w, "call", 1.4f, () => { if (!f.Hittable) return; Scorch(f, 6 * D, mark); float s0 = R(0, 9), t0 = Fight.T; Fx.Add(mark, k => { if (!f.Hittable) return; var o = f.pos + Vector3.up * (f.height + 2.0f * Mathf.Max(.5f, f.d.s)); float b = Mathf.Min(1, k * mark * 4); Tongue(o, .55f, .13f, s0, b); Tongue(o + Dir(Fight.T * 3, .12f), .34f, .08f, s0 + 3, b); Fx.Ring(Ground_(f.pos), f.r + .15f, f.r + .28f, Rim, .7f * b, 0, false); }); });
            L(mark + .3f, () => { if (!Alive(w)) return; if (!f.Hittable) return; Pop_(f.pos, 2.2f); foreach (var e in Around(f.pos, 2.2f)) Hit_(e, 9, f.pos); });
        }
        static void CinderBreath(Hero p, Fiend w, Foe f) { Act(w, "wave", 1.35f, () => { float l = 10 * p.mR; Sfx.Play("fire", .6f, .9f, w.p); FireLine(w, w.a, l, e => { Hit_(e, 10.5f, w.p); Scorch(e, 1.6f, 3); }); }); }
        static void CinderSwap(Hero p, Fiend w, Vector3 o) { Act(w, "burst", 1.6f, () => { Burst_(p, o, 20); Floor_(p, o, 2.4f, 3, 2.2f, 1.5f); }); }
        // burning floor that hurts: as long and as wide as the upgrades say
        static void Floor_(Hero p, Vector3 at, float r, float l, float d, float burn, bool shared = false) { Blaze(() => at, r * p.mR, l * p.mL); var z = p.Ground(at, r, l, .5f, Lick, q => { float h = shared ? d / Mathf.Max(1, Around(q.p, q.r).Count) : d; p.Each(q.p, q.r, f => { if (!Fair(f)) return; Hit_(f, h, q.p); Scorch(f, burn, 1.5f); }); }); z.quiet = true; }
        /// they land at your feet, and a wave of fire goes over them there
        static void CinderLeash(Hero p, Fiend w, List<Foe> G)
        {
            foreach (var g in G) { var f = g; var s = Palm(p); Fx.Add(.4f, k => { var e = f.Chest; for (int i = 0; i < 4; i++) { float u = Mathf.Clamp01(k * 1.6f - i * .12f); if (u > 0 && u < 1) Fx.Dot(Vector3.Lerp(Palm(p), e, u), .11f, i % 2 > 0 ? Rim : Lick, 1, false); } }); L(.2f, () => Scorch(f, 2, 1.5f)); }
            L(.2f, () => { if (!Alive(w)) return; var at = p.pos + Dir(p.a, 1.8f); Face(w, at); Act(w, "wave", 1.5f, () => { float a = Yaw(at - w.p), l = Far(at, w.p) + 2.5f; Sfx.Play("fire", .6f, 1, w.p); FireLine(w, a, l, e => { }); foreach (var e in Around(at, 2.6f)) { Hit_(e, 8, w.p); Scorch(e, 2.2f, 3); } }); });
        }
        // a ring of fire that goes with you. Whoever comes in burns
        static void CinderHide(Hero p, Fiend w, float l)
        {
            Act(w, "shield", 1.4f, () => { }); w.still = Fight.T + .8f; L(.8f, () => { if (fiends.Contains(w)) w.body.Stop(); }); Blaze(() => p.pos, 2.1f, l, true); float till = Fight.T + l; Action beat = null; beat = () => { if (Fight.P != p || p.down || Fight.T > till) return; foreach (var f in Around(p.pos, 2.1f)) Scorch(f, 4, 1.2f); L(.4f, beat); }; L(.3f, beat);
        }
        // calls the fire home: whoever burns stops burning and bursts instead, and she comes to your side
        static void CinderHome(Hero p, Fiend w, Vector3 at)
        {
            Face(w, at); var x = Fight.cx; Act(w, "call", 1.3f, () =>
            {
                float r = 4 * p.mR; Sfx.Play("fire", .7f, .8f, at); foreach (var e in Around(at, r)) { bool hot = e.burnT > 0; if (hot) e.burnT = 0; Hit_(e, hot ? 23 : 17, at); var o = e.Chest; if (hot) Pop_(e.pos, 1.3f); Fx.Add(.45f, k => { var q = Vector3.Lerp(o, w.body.Muzzle, k * k) + Vector3.up * 1.4f * k * (1 - k); Fx.Dot(q, .20f * (1 - .5f * k), Rim, .7f); Fx.Dot(q, .13f * (1 - .5f * k), Lick, 1, false); }); }
                L(.35f, () => { if (Alive(w)) { var o = w.p; Blaze(() => o, .9f, .8f); Leap_(w, null, On(me.Inside(p.pos + Dir(p.a + 2.4f, 1.6f))), .34f, .9f, () => { }); } });
            });
        }
        // the pit is full of fire, and whoever was in it goes on burning
        static void CinderPit(Hero p, Fiend w, Vector3 at, float r, float l) { Face(w, at); Act(w, "call", 1.4f, () => { }); Blaze(() => at, r * .84f, l); for (int i = 0; i < (int)(l / .5f); i++) L(.5f * i, () => { foreach (var f in Around(at, r)) Scorch(f, 4, 3); }); }
        // Gullet has her fire in his mouth
        static void CinderUncle(Fiend u, float T)
        {
            if (T < u.skill || u.tg == null || !u.tg.Hittable || Far(u.tg.pos, u.p) > 7) return; u.skill = T + 3.2f; float a = Yaw(u.tg.pos - u.p), D = u.D; var o = u.p + Vector3.up * 1.5f; Sfx.Play("fire", .7f, .7f, u.p); Fx.Add(.55f, k => { for (int i = 0; i < 9; i++) { float g = a + (i - 4) * .13f, q = 5.5f * Mathf.Min(1, k * 2.2f) * (.6f + .4f * Mathf.Abs(Mathf.Sin(i * 2.3f))); var e = o + Dir(g, q) - Vector3.up * .9f * k; Fx.Strip(o + Dir(g, q * .3f), e, .05f, .26f * (1 - k), i % 3 == 0 ? Rim : Lick, .1f, .8f * (1 - k), false); } });
            foreach (var e in Fight.Foes.ToArray()) { if (!Fair(e) || Far(e.pos, u.p) - e.r > 5.5f || Mathf.Abs(Mathf.DeltaAngle(Yaw(e.pos - u.p) * Mathf.Rad2Deg, a * Mathf.Rad2Deg)) > 36) continue; Nip(e, 17 * D * (e is Duelist ? .3f : 1)); Scorch(e, 4, 3); }
        }

        // ================ the words ================
        static readonly Dictionary<string, string> CinderSays = new Dictionary<string, string>
        {
            { "wl1_0", "Cinder throws three big balls of fire. Each bursts and sets everybody near it alight." }, { "wl1_1", "Cinder points at it: it burns as long as the mark lasts, and then the fire bursts." }, { "wl1_2", "Cinder sends a line of fire along the ground, 10 m through everybody." }, { "wl1_3", "Where you stood, Cinder strikes the ground: a burst, and the floor burns for 3 seconds." },
            { "wl1_4", "For 8 seconds Cinder always throws three balls instead of one." }, { "wl1_5", "They land at your feet, and Cinder sends a wave of fire over them." }, { "wl1_6", "Hush comes for 8 seconds, and the floor burns there for 3." }, { "wl1_7", "Cinder takes 25% of every blow meant for you, and a ring of fire goes with you: whoever comes in burns." },
            { "wl1_8", "Cinder calls her fire home. Whoever burns stops burning and bursts instead, and she is beside you." }, { "wl1_9", "Cinder fills it with fire. Whoever was in it burns on for 3 seconds." }, { "wl1_10", "Cinder gives him her fire: every 3 seconds he breathes it over those before him." }
        };
    }
}
