// What each pet makes of the Fiendcaller's abilities, and how each of them fights. By Abel. No ability does the same for two pets; the table is in the note of ready/abel/7.
// Whelp: quick biter, close. Nettle: thorns from range, many small ones that stick and pop. Hush: light from range, one slow ball that dulls. Cairn: the tank, real taunts, holds and pulls. Grudge: hits hard, one short taunt.
// One switch for all of it: "wlpets_own" in SpireData/abelpets.json (off for players), and a button on the skills page in the editor. Off: everything is as it was before (WarlockFiends.cs, WarlockPets.cs).
// A taunt is a true one: Foe.Taunt gives an enemy another goal (Foe.cs, marked "Abel"). Lords fall for it for two and a half seconds and then not for nine; people in a duel never; beasts of the wild have a head of their own and are only held up.
// Movements are those the bodies have: Do("taunt") and so on (WarlockBodies2.cs by Jimmy, WarlockBodies3.cs by Terry). Whelp and Nettle: Show("nip") and so on (WarlockBodies4.cs by Jimmy), at the moment of the bite or the shot itself.
using System;
using System.Collections.Generic;
using UnityEngine;

namespace SpireTest
{
    public static partial class WarlockWays
    {
        const int Whelp_ = 0, Nettle_ = 1, Grudge_ = 2, Cairn_ = 3, Hush_ = 4; const string OwnId = "wlpets_own";
#if UNITY_EDITOR
        static bool? ownNow; public static bool PetsOwn { get { if (ownNow == null) ownNow = PlayerPrefs.GetInt("spire.dev.petsown2", 1) == 1; return ownNow.Value; } }
        public static void PetsOwnTurn() { bool v = !PetsOwn; ownNow = v; PlayerPrefs.SetInt("spire.dev.petsown2", v ? 1 : 0); PlayerPrefs.Save(); foreach (var w in fiends) { w.still = 0; w.wind = -1; } Free(null); }
#else
        public static bool PetsOwn { get { return Chosen.Contains(OwnId); } }
#endif

        // ================ taunts ================
        class Held { public Foe f; public Fiend w; public float until; public Func<Vector3?> at; } static readonly List<Held> held = new List<Held>(); static readonly Dictionary<Foe, float> proud = new Dictionary<Foe, float>();
        static bool Alive(Fiend w) { return w != null && fiends.Contains(w) && w.hp > 0 && w.body.Ready; }
        /// this enemy goes for the pet and strikes it, not the hero. False: he does not fall for it. at: somewhere else than the pet itself
        static bool Taunt(Fiend w, Foe f, float s, Func<Vector3?> at = null)
        {
            float T = Fight.T; if (f == null || !f.Hittable || f.passive || f is Duelist || !Fair(f)) return false; if (f.boss) { float till; if (proud.TryGetValue(f, out till) && T < till) return false; s = Mathf.Min(s, 2.5f); proud[f] = T + s + 9; }
            Func<Vector3?> to = at ?? (() => Alive(w) ? w.p : (Vector3?)null); held.RemoveAll(q => q.f == f); held.Add(new Held { f = f, w = w, until = T + s, at = to }); if (!(f is Animal)) f.Taunt(to, s, d => Took(w, d)); f.cool = Mathf.Min(f.cool, .5f); return true;
        }
        static int TauntAll(Fiend w, Vector3 at, float r, float s, int most, Func<Vector3?> to = null) { var F = Around(at, r); int n = 0; foreach (var f in F) if (n < most && Taunt(w, f, s, to)) n++; return n; }
        static void Took(Fiend w, float d) { if (!Alive(w)) return; w.hp -= d * (Fight.T < w.brace ? .4f : w.kind == Cairn_ && w.fed > Fight.T ? .5f : 1); w.hurtAt = Fight.T; w.body.Hurt(); Fx.Bits(w.p + Vector3.up * .8f, 5, Fx.Hex, 2); if (w.kind == Grudge_) w.rage = Mathf.Min(3, w.rage + 1); }
        static void Free(Fiend w) { foreach (var q in held) if (w == null || q.w == w) q.f.lureUntil = 0; held.RemoveAll(q => w == null || q.w == w); if (w == null) proud.Clear(); }
        // a thread to whoever holds him and two short strokes over his head: one has to see whom an enemy means
        static void Holding(float T, float dt)
        {
            held.RemoveAll(q => !q.f.Hittable || T > q.until || q.at() == null); foreach (var q in held)
            {
                var a = q.at().Value; var o = q.f.pos + Vector3.up * (q.f.height + 2.05f * Mathf.Max(.5f, q.f.d.s)); var s = Dir(Cam.Yaw + 1.57f, 1); float left = Mathf.Clamp01((q.until - T) * 3); foreach (int k in new[] { -1, 1 }) Fx.Needle(o + s * (.05f * k), o + s * (.15f * k) + Vector3.up * .24f, .015f, .040f, Fx.Hex, .95f * left); Fx.Ring(q.f.pos + Vector3.up * .06f, q.f.r + .12f, q.f.r + .20f, Fx.Hex, .6f * left, .6f * left, true, Yaw(a - q.f.pos) - .7f, 1.4f);
                // a beast only hesitates, and drifts over to him
                if (q.f is Animal && q.f.st == "move" && (!Wild.On || q.f.Hunting)) { q.f.cool = Mathf.Max(q.f.cool, .3f); if (Rooted(q.f)) continue; var d = a - q.f.pos; d.y = 0; float m = d.magnitude; if (m > q.f.r + 1.1f) q.f.pos += d / m * 2.6f * dt; }
            }
            // what casters throw at a pet
            for (int i = Fight.Orbs.Count - 1; i >= 0; i--) { var b = Fight.Orbs[i]; if (b.back || b.from == null) continue; var q = held.Find(h => h.f == b.from); if (q == null || !Alive(q.w) || (b.p - q.w.p - Vector3.up).magnitude > (q.w.uncle ? 1.6f : .8f + .25f * Pets[q.w.kind].size)) continue; Took(q.w, b.dmg); Fx.Burst(b.p, 8, b.c, 3); Fight.Orbs.RemoveAt(i); }
        }
        static bool Proud(Foe f) { float t; return f.boss && proud.TryGetValue(f, out t) && Fight.T < t; }
        static bool IsHeld(Foe f) { foreach (var q in held) if (q.f == f) return true; return false; }

        // ================ small tools ================
        static List<Foe> Around(Vector3 at, float r) { var F = new List<Foe>(); foreach (var f in Fight.Foes) if (Fair(f) && Far(f.pos, at) - f.r < r) F.Add(f); F.Sort((a, b) => Far(a.pos, at).CompareTo(Far(b.pos, at))); return F; }
        // a movement of the body, and what belongs to its moment. He stands still meanwhile
        static void Act(Fiend w, string name, float quick, Action then)
        {
            if (!Alive(w) || w.leaping) return; float s = w.body.Do(name, quick); var m = w.body.Move(name); if (s < 0) { w.body.Snap(); s = .14f; } w.still = Fight.T + (m == null ? .3f : m.holds ? s : m.length / quick * .85f); w.wind = -1; w.cool = Mathf.Max(w.cool, w.still - Fight.T + .15f); var x = Fight.cx; L(s, () => { if (Alive(w)) Fight.In(x, then); });
        }
        static void Face(Fiend w, Vector3 to) { var d = to - w.p; d.y = 0; if (d.sqrMagnitude > .01f) w.a = Yaw(d); }
        static void Leap_(Fiend w, Foe f, Vector3 to, float s, float high, Action then) { if (!Alive(w)) return; w.still = 0; w.body.Stop(); var x = Fight.cx; Leap(w, f, to, s, high, () => { if (fiends.Contains(w)) Fight.In(x, then); }); }
        // damage of an ability that comes out of a pet: with its upgrades, without the jolts of a sword
        static void Hit_(Foe f, float d, Vector3 from) { if (f == null || !f.Hittable) return; Quiet(f, d * (f is Duelist ? .6f : 1), Yaw(f.pos - from), Fight.cx); }
        static void Drag(Foe f, Vector3 to, float s = .25f) { if (!f.Hittable || Rooted(f)) return; var a = f.pos; for (int i = 1; i <= 10; i++) { float k = i / 10f; L(s * k, () => { if (!f.Hittable) return; var q = Vector3.Lerp(a, to, k * k * (3 - 2 * k)); f.pos = new Vector3(q.x, f.pos.y, q.z); if (k > .99f) Fx.Dust(f.pos, 5, 3); }); } }

        // ================ what flies ================
        static readonly Color Thorn = new Color(1, .42f, .60f), Pale_ = new Color(.70f, .48f, 1);
        class Stuck { public Foe f; public int n; public float until; } static readonly List<Stuck> stuck = new List<Stuck>();
        // a thorn: quick, straight. The third in the same enemy makes them pop
        static void Spine(Fiend w, Foe f, float d, bool own)
        {
            if (f == null || !f.Hittable) return; var a = FireFrom(w); var hue = FireOf(w); float l = Mathf.Clamp(Far(a, f.pos) / 26, .06f, .5f); var x = Fight.cx; float up = R(-.1f, .25f); Fx.Add(l, k => { var e = f.Chest + Vector3.up * f.height; var q = Vector3.Lerp(a, e, k) + Vector3.up * up * 4 * k * (1 - k); var t = (e - a).normalized; Fx.Needle(q - t * .42f, q, .006f, .035f, hue, 1); Fx.Strip(q - t * .9f, q, .004f, .05f, Fx.Hex, 0, .5f); });
            L(l, () => { if (!f.Hittable || me == null) return; if (own) Nip(f, d); else Fight.In(x, () => Hit_(f, d, a)); var s = stuck.Find(o => o.f == f); if (s == null) stuck.Add(s = new Stuck { f = f }); s.n++; s.until = Fight.T + 5; if (s.n < 3) return; s.n = 0; Nip(f, f is Duelist ? 1.2f : 4); Fx.Flash(f.Chest, .4f, Thorn); Fx.Bits(f.Chest, 7, Thorn, 3); });
        }
        static void Spines(float T) { stuck.RemoveAll(s => !s.f.Hittable || T > s.until); foreach (var s in stuck) for (int i = 0; i < s.n; i++) { float g = i * 2.3f + s.f.r * 7; var o = s.f.Chest + Vector3.up * (s.f.height - .15f + .2f * i) + Dir(g, s.f.r * .6f); Fx.Needle(o, o + Dir(g, .26f) + Vector3.up * .08f, .022f, .003f, Thorn, 1); } }
        // a ball of pale light: slow, and whoever it meets grows dull
        static void Light_(Fiend w, Foe f, float d, bool own, float dull, int on = 0)
        {
            if (f == null || !f.Hittable) return; var a = w.body.Muzzle; var x = Fight.cx; Ball(a, f, () => { if (own) Nip(f, d); else Fight.In(x, () => Hit_(f, d, a)); if (!(f is Duelist)) f.Slow(dull, 2); if (on <= 0) return; var b = f.pos; foreach (var o in Around(b, 5)) if (o != f) { var u = o; Ball(f.Chest, u, () => { Nip(u, d * .6f); if (!(u is Duelist)) u.Slow(dull, 2); }); break; } });
        }
        static void Ball(Vector3 a, Foe f, Action then) { float l = Mathf.Clamp(Far(a, f.pos) / 13, .1f, 1); Fx.Add(l, k => { var e = f.Chest + Vector3.up * f.height; var q = Vector3.Lerp(a, e, k) + Vector3.up * .5f * k * (1 - k); Fx.Dot(q, .24f, Pale_, .8f); Fx.Dot(q, .10f, Fx.White, 1); for (int i = 0; i < 3; i++) { float g = Fight.T * 9 + i * 2.09f; Fx.Dot(q + new Vector3(Mathf.Cos(g), Mathf.Sin(g), Mathf.Sin(g * .7f)) * .2f, .05f, Fx.Hex, .9f); } }); L(l, () => { if (!f.Hittable || me == null) return; Fx.Flash(f.Chest, .5f, Pale_); then(); }); }

        // ================ how each of them fights by himself ================
        static float OwnFury(Fiend w) { float T = Fight.T; return w.D * (w.kind == Grudge_ ? 1.3f * (w.fed > T ? 1.6f : 1) * (1 + .5f * w.rage) : w.fed > T && w.kind == Cairn_ ? 1.2f : 1); }
        static float OwnQuick(Fiend w) { return w.fed > Fight.T ? w.kind == Whelp_ ? 1.6f : w.kind == Hush_ || w.kind == Nettle_ && !Burns(w) ? 1.15f : 1 : 1; }
        static void OwnNature(Fiend w, float T, float dt)
        {
            if (heel && !w.guest || T < w.still || w.wind >= 0 || T < w.skill) return;
            // Cairn: somebody who means the hero is turned round; a runaway is fetched; badly hurt he hides behind his stone
            if (w.kind == Cairn_)
            {
                if (w.hp < w.max * .4f && T > w.dart) { w.dart = T + 14; w.skill = T + 3.4f; w.brace = T + 3; Act(w, "brace", 1, () => { }); w.still = T + 3; return; }
                foreach (var q in held) if (q.w == w && q.f.Hittable && !Rooted(q.f) && Far(q.f.pos, w.p) > 5.5f && Far(q.f.pos, w.p) < 13) { var f = q.f; w.skill = T + 6; Face(w, f.pos); Act(w, "call", 1.1f, () => { Chain(() => w.body.Muzzle, () => f.Chest, .4f); Drag(f, w.p + Dir(w.a, f.r + 1.5f)); }); return; }
                int mine = 0; foreach (var q in held) if (q.w == w && q.until > T + 1) mine++; if (mine > 2) return; Foe b = null; foreach (var f in Around(me.pos, 9)) if (Far(f.pos, w.p) < 9 && !(IsHeld(f) && f.lureUntil > T + 1) && !Proud(f) && !(f is Duelist)) { b = f; break; } if (b == null) return; var u = b; w.skill = T + 3.2f; Face(w, b.pos); Act(w, "taunt", 1.5f, () => { Taunt(w, u, 6); var F = Around(w.p, 5.5f); int n = 0; foreach (var o in F) if (o != u && n < 2 && Taunt(w, o, 6)) n++; Sfx.Play("roar", .4f, .6f, w.p); });
            }
            // Grudge: one, and not for long
            else if (w.kind == Grudge_ && !w.guest) { foreach (var f in Around(w.p, 5)) if (!IsHeld(f) && !f.boss && !(f is Duelist) && Far(f.pos, me.pos) < 4) { var u = f; w.skill = T + 8; Face(w, f.pos); Act(w, "mark", 1.5f, () => Taunt(w, u, 3)); return; } }
            // Whelp nips a second one in passing
            else if (w.kind == Whelp_ && w.tg != null && T > w.dart) { foreach (var f in Around(w.p, 3.5f)) if (f != w.tg) { var u = f; w.dart = T + 5; Leap(w, u, u.pos, .16f, .6f, () => { w.body.Show("nip"); Nip(u, 6 * OwnFury(w) * (u is Duelist ? .3f : 1)); }); return; } }
        }
        // Nettle and Hush: never nearer than they must, and always with a free way to whoever they mean. True: this picture is done
        static bool Ranged(Fiend w, int i, int n, float T, float dt)
        {
            if (w.kind != Nettle_ && w.kind != Hush_) return false; bool on = w.tg != null; float big = .30f * Pets[w.kind].size, quick = OwnQuick(w), v = 0; bool free = !on && !w.guest, strolls = false; if (on) w.follows = true; var home = free ? FreePlace(w, big, T, out strolls) : me.pos + Dir(me.a + Place_(w, i, n) + (w.guest ? 1.4f * (i + 1) : 0), 1.7f + big); var goal = home; float stop = .35f; bool shoots = T < w.still;
            if (on)
            {
                var d = w.tg.pos - w.p; d.y = 0; float D = d.magnitude - w.tg.r, want = (w.kind == Nettle_ ? 6 : 8) + (w.tg.boss ? 1.5f : 0); if (D > want + 1) { goal = w.tg.pos; stop = want + w.tg.r; } else goal = w.p; if (!shoots) w.a += Mathf.DeltaAngle(w.a * Mathf.Rad2Deg, Yaw(d) * Mathf.Rad2Deg) * Mathf.Deg2Rad * (1 - Mathf.Exp(-12 * dt));
                // somebody comes too near: Nettle hops off to the side, Hush leans back and drifts away
                Foe near = null; foreach (var f in Around(w.p, 2.6f)) { near = f; break; } if (Burns(w)) { if (near != null && !shoots) shoots = CinderFlees(w, near, T); }
                else if (near != null && T > w.dart && !shoots)
                {
                    var away = w.p - near.pos; away.y = 0; float g = away.sqrMagnitude > .01f ? Yaw(away) : w.a + Mathf.PI; w.dart = T + (w.kind == Nettle_ ? 3 : 4.5f);
                    if (w.kind == Nettle_) { var to = On(me.Inside(w.p + Dir(g + .7f * (R(0, 1) < .5f ? -1 : 1), 4))); Leap(w, null, to, .28f, .8f, () => { }); return true; }
                    w.body.Do("drift"); w.slide = Dir(g, 5.5f); w.slideT = T + .7f;
                }
                if (T < w.slideT) { w.p += w.slide * dt; shoots = true; }
                else if (!shoots && w.cool <= 0 && D < want + 4)
                {
                    var f = w.tg; Face(w, f.pos); float k = OwnFury(w) * (f is Duelist ? .3f : 1);
                    if (Burns(w)) CinderShoots(w, f, T); else if (w.kind == Nettle_) { w.cool = 1.55f * Slower / quick; w.still = T + .35f; w.body.Show("thorns"); int m = w.fed > T ? 4 : 3; for (int j = 0; j < m; j++) L(.07f * j, () => { if (Alive(w)) Spine(w, f, 3.1f * k, true); }); Sfx.Play("arrow", .25f, 1.6f, w.p); }
                    else { float s = w.body.Do("shot", quick); w.cool = 2 * Slower / quick; w.still = T + .8f / quick; bool two = w.fed > T; L(Mathf.Max(.1f, s), () => { if (!Alive(w)) return; Light_(w, f, 11.5f * k, true, .2f, two ? 1 : 0); Sfx.Play("cast", .3f, 1.3f, w.p); }); }
                }
            }
            var h = goal - w.p; h.y = 0; float L_ = h.magnitude; if (!shoots && L_ > stop) { float sp = Pets[w.kind].speed; v = Mathf.Min(on ? sp : strolls ? 1.7f : L_ > 2 ? Mathf.Max(sp, me.speed) * Mathf.Min(2, 1 + (L_ - 2) * .22f) : Mathf.Max(3.2f, me.speed), (L_ - stop) / Mathf.Max(dt, .001f)); w.p += h / L_ * v * dt; w.a += Mathf.DeltaAngle(w.a * Mathf.Rad2Deg, Yaw(h) * Mathf.Rad2Deg) * Mathf.Deg2Rad * (1 - Mathf.Exp(-12 * dt)); }
            else if (free && !shoots) Gaze(w, dt);
            Spread(w, i, big, dt); Game.I.Keep(ref w.p); w.p = On(w.p); w.body.Set(w.p, w.a, v, 0, 0, 1, dt); if (w.life - w.t < 2 && Mathf.Repeat(T * 5, 1) < .5f) Fx.Dot(w.p + Vector3.up * .45f * Pets[w.kind].size, .3f, Fx.Hex, .35f); return true;
        }
        static void Spread(Fiend w, int i, float big, float dt) { foreach (var o in fiends) if (o != w && !o.leaping) { var d = w.p - o.p; d.y = 0; float m = d.magnitude, r = big + (o.uncle ? 1.1f : .32f * Pets[o.kind].size); if (m < r) w.p += (m > .01f ? d / m : Dir(i * 2.1f, 1)) * (r - m) * Mathf.Min(1, 8 * dt); } }
        // lasting things, once a beat
        static void OwnBeat(float T, float dt) { Holding(T, dt); Spines(T); if (veilUntil > 0 && T > veilUntil) veilUntil = 0; }
        static void OwnWipe() { lit.Clear(); foreach (var q in held) q.f.lureUntil = 0; held.Clear(); proud.Clear(); stuck.Clear(); veilUntil = 0; hideKind = -1; }

        // ================ Thick hide: how much goes into which pet ================
        static int hideKind = -1; static float veilUntil;
        static float HidePart { get { if (!PetsOwn || hideKind < 0) return .4f; switch (hideKind) { case Whelp_: return .25f; case Nettle_: return Burns(Main) ? .25f : .30f; case Cairn_: return .50f; case Hush_: return veilUntil > 0 ? Duel.On ? .5f : .92f : .20f; default: return .40f; } } }
        // the hero was struck while it holds
        static void HideStruck(float lost)
        {
            var w = Main; if (!PetsOwn || hideKind < 0 || w == null || w.kind != hideKind) return; if (hideKind == Hush_ && veilUntil > 0) { veilUntil = 0; Fx.Shock(me.pos, 2.4f, Pale_, .4f); Sfx.Play("whoosh", .6f, 1.5f); return; } if (hideKind == Grudge_) { w.rage = Mathf.Min(3, w.rage + 1); Fx.Flash(w.body.Muzzle, .4f, Fx.Hex); return; }
            if (hideKind != Nettle_ || Burns(w)) return; Foe b = null; float bd = 14; foreach (var f in Fight.Foes) if (f.Hittable && !f.passive) { float d = Far(f.pos, me.pos) - (f.st == "swing" ? 4 : 0); if (d < bd) { bd = d; b = f; } } for (int i = 0; b != null && i < 3; i++) { var u = b; L(.05f * i, () => { if (Alive(w)) Spine(w, u, 4, true); }); }
        }

        // ================ the abilities, one after the other: what the hero does, and what his pet makes of it ================
        /// false: there is no pet, or none that can stand up just now. Then the ability is what it always was without one
        static bool OwnCast(Hero p, string m)
        {
            var w0 = Main; if (!PetsOwn || w0 == null || w0.hp <= 0 || w0.rise > 0) return false; int K = w0.kind; Func<Fiend> W = () => { var w = Main; return w != null && w.kind == K && Alive(w) && !w.leaping ? w : null; };
            switch (m)
            {
                case "wl1_0": At(.4f, () => { var x = Fight.cx; heel = false; Fx.Shock(p.pos, 1.6f, Fx.Hex, .3f); OwnTrick(p, 1); if (p.X) L(K == Whelp_ || K == Nettle_ ? 1.1f : 1.9f, () => OwnTrick(p, .5f)); }); return true;
                // Sic them: the mark is the same, what comes after it is not
                case "wl1_1":
                    At(.26f, () => { float mark = 5 * p.mL; p.Shoot(new Shot { p = Palm(p), a = p.a, sp = 26, home = true, turn = 8, tg = p.target, dmg = 16, c = Fx.Hex, s = 1.2f, life = .7f, on = q => { var f = At_(q, 1.6f); if (f == null) return; f.markUntil = Fight.T + mark; f.markD = 1.2f; sic = f; sicUntil = f.markUntil; heel = false; Mark(f, mark); var w = W(); if (Burns(w)) CinderSic(p, w, f, mark); else if (w != null) OwnSic(p, w, f); } }); Sfx.Play("cast", .6f); }); return true;
                case "wl1_2":
                    At(.36f, () => { Sfx.Play("roar", .55f, 1.15f); Breath(p.pos, p.a, 5.5f * p.mR, 22); p.Fanned(5.5f, 1.5f, 26, 4, 1, true); var w = W(); if (w != null) L(.1f, () => { if (Alive(w)) OwnBreath(p, w); }); }); return true;
                case "wl1_3":
                    p.inv = Mathf.Max(p.inv, .4f); At(.12f, () =>
                    {
                        var w = W(); if (w == null || Far(w.p, p.pos) > 24) { p.Hop(p.pos + p.Fwd * 5); p.inv = Mathf.Max(p.inv, .4f); Burst_(p, p.pos, 22); return; }
                        var o = On(p.pos); var to = w.p; p.Hop(to); w.p = o; w.a = p.a; w.wind = -1; w.still = 0; w.cool = .2f; w.slideT = 0; p.inv = Mathf.Max(p.inv, .4f); Burst_(p, p.pos, 22); Sfx.Play("boom", .5f, 1.35f); OwnSwap(p, w, o);
                    }); return true;
                case "wl1_4":
                    At(.2f, () =>
                    {
                        var w = W(); if (w == null) { Back(p, "No pet to feed"); return; } if (p.X) p.Heal(12); else { if (p.hp <= 8) { Back(p, "You have too little health to share"); return; } p.hp -= 6; lastHp = p.hp; Pops.Say(p.pos + Vector3.up * 2.1f, "6", Pops.Bad); }
                        w.hp = w.max; w.fed = Fight.T + 8 * p.mL; var s = Palm(p); Fx.Add(.34f, k => { var q = Vector3.Lerp(s, w.p + Vector3.up * .5f, k) + Vector3.up * 4 * k * (1 - k); Fx.Dot(q, .12f, Fx.Hex, 1); Fx.Dot(q, .05f, Fx.White, 1); }); L(.34f, () => { if (!Alive(w)) return; Fx.Burst(w.p + Vector3.up * .8f, 10, Fx.Hex, 2, -3); if (K == Grudge_) Act(w, "power", 1.4f, () => { }); else if (K == Cairn_ || K == Hush_) Act(w, "call", 1.4f, () => { }); else if (Burns(w)) Pop_(w.p, 1.2f); else w.body.Show("gobble"); }); Sfx.Play("gulp", .7f);
                    }); return true;
                case "wl1_5": At(.28f, () => OwnLeash(p, W(), K)); return true;
                case "wl1_6":
                    {
                        var at = p.Aim(); At(.06f, () => Warn(at, 2.6f * p.mR, .36f)); At(.42f, () =>
                        {
                            Fx.Shock(at, 3.2f * p.mR, Fx.Hex); Fx.Dust(at, 14, 6); Boom(.6f); p.Around(at, 2.6f, 30, 2, 4.6f, true); foreach (var g in fiends.FindAll(w => w.guest)) Gone(g); int i = 0; if (Burns(W())) Floor_(p, On(at), 3.2f, 3 / Mathf.Max(1, p.mL), 3.5f, 1, true); foreach (int k in Burns(Main) ? new[] { Hush_ } : Kin(K)) { int c = PetOk(k) ? k : K; Come(c, at + Dir(p.a + 1.2f + i++ * 2.6f, 1.2f), 8 * p.mL, Dm); }
                            var u = W(); if (u != null && K == Grudge_) Act(u, "taunt", 1.3f, () => TauntAll(u, u.p, 4, 2.5f, 1));
                        });
                    }
                    return true;
                case "wl1_7":
                    At(.2f, () =>
                    {
                        hideUntil = Fight.T + 6 * p.mL; hideX = p.X; hideKind = K; veilUntil = K == Hush_ ? hideUntil : 0; Fx.Shock(p.pos, 2, Fx.Hex, .35f); Sfx.Play("metal", .6f, .7f); Hud.Note(CalledWith("wl1_7", K) ?? "Thick hide", 1); var w = W(); if (w == null) return;
                        if (K == Whelp_) { p.AddBuff("whelp", 6 * p.mL, 1, 1.25f, 1, 1, 0, 0, 0, false); w.body.Show("glee"); } else if (Burns(w)) CinderHide(p, w, 6 * p.mL); else if (K == Nettle_) w.body.Show("bristle"); else if (K == Hush_) Act(w, "hush", 1.4f, () => { }); else if (K == Grudge_) { Act(w, "guard", 1.3f, () => { }); w.still = Fight.T + .8f; L(.8f, () => w.body.Stop()); } else { w.brace = hideUntil; Act(w, "brace", 1.2f, () => TauntAll(w, w.p, 3.5f, 3, 3)); w.still = Fight.T + 1.2f; L(1.2f, () => w.body.Stop()); }
                    }); return true;
                case "wl1_8": { var at = p.Aim(); At(.3f, () => { var w = W(); if (w == null) { Back(p, "No pet to call home"); return; } var f = Target(p, 18); if (f != null) at = f.pos; heel = false; Sfx.Play("roar", .5f, 1.5f); if (p.X) { w.hp = w.max; Fx.Burst(w.p + Vector3.up * .6f, 8, Fx.Hex, 2, -3); } OwnHome(p, w, f, On(at)); foreach (var g in fiends.FindAll(q => q.guest && !q.leaping)) { var u = g; Leap_(u, f, at, .36f, 2.2f, () => { u.body.Snap(); p.Around(u.p, 2.2f, 22, 5, 1); Fx.Shock(u.p, 2.4f * p.mR, Fx.Hex, .3f); }); } }); } return true;
                case "wl1_9":
                    {
                        var at = p.Aim(); At(.1f, () => Warn(at, 3.2f * p.mR, .52f)); At(.62f, () =>
                        {
                            float r = 3.2f * p.mR, l = 5 * p.mL, daze = p.X ? 1.2f : 0, shut = 0, T0 = Fight.T; Boom(.6f); Fx.Dust(at, 16, 6); Fx.Add(l + .25f, k => Mouth(at, r, Mathf.Clamp01((Fight.T - T0) * 5), Mathf.Max(Mathf.Clamp01(1 - (Fight.T - shut) * 4.5f), Mathf.Clamp01((Fight.T - T0 - l) * 9)))); OwnPit(p, W(), K, at, r, l);
                            p.Ground(at, 3.2f, 5, .6f, Fx.Hex, z => { shut = Fight.T; Sfx.Play("whoosh", .4f, .6f, at); float d = K == Nettle_ && !Burns(Main) ? 13 : 9; p.Each(z.p, z.r, f => { Quiet(f, d, Yaw(z.p - f.pos), Fight.cx); if (K == Hush_) f.Slow(.5f, .8f); }); }, z => { p.Around(z.p, 3.2f, 46, 3, daze > 0 ? 0 : 3.4f, true, daze); Fx.Shock(z.p, z.r * 1.2f, Fx.Hex, .5f); Fx.Dust(z.p, 16, 7); Boom(.9f); }, K == Hush_ ? 2.4f : 1.1f);
                        });
                    }
                    return true;
                default: return false; // Gullet comes as he always did; what he and the pet do together is in OwnUncle
            }
        }
        static void Burst_(Hero p, Vector3 q, float d) { Fx.Shock(q, 2.7f * p.mR, Fx.Hex, .35f); Fx.Burst(q + Vector3.up, 14, Fx.Hex, 6); p.Around(q, 2.6f, d, 6, 1.5f, true); }
        // All of them: who comes to whom
        static int[] Kin(int k) { return k == Nettle_ ? new[] { Hush_, Grudge_ } : k == Grudge_ ? new[] { Nettle_, Hush_ } : k == Cairn_ ? new[] { Grudge_ } : new[] { Hush_, Hush_ }; }

        // Party piece
        static void OwnTrick(Hero p, float part)
        {
            if (Burns(Main)) { if (Alive(Main) && !Main.leaping && !p.down) CinderTrick(p, Main, part); return; }
            var w = Main; if (!Alive(w) || w.leaping || p.down) return; var f = Target(p, 16) ?? At_(w.p, 9 * p.mR);
            switch (w.kind)
            {
                case Whelp_: if (f != null) Trick(p, part, Fight.cx); break;
                case Nettle_: { var F = Around(w.p, 9 * p.mR); if (F.Count == 0) return; F.Sort((a, b) => (a == p.target ? -1 : 0) - (b == p.target ? -1 : 0)); Face(w, F[0].pos); w.body.Show("volley"); w.still = Fight.T + .6f; Sfx.Play("arrow", .5f, 1.3f, w.p); for (int i = 0; i < 9; i++) { int j = i; L(.045f * i, () => { if (Alive(w)) Spine(w, F[j % F.Count], (j / F.Count < 6 ? 6.5f : 3) * part, false); }); } } break;
                case Grudge_: if (f == null) { Act(w, "guard", 1, () => { }); w.brace = Fight.T + 3; return; } Leap_(w, f, f.pos, .42f, 1.7f, () => { w.body.Snap(); p.Around(w.p, 2.5f, 34 * part, 5, 3, true); Fx.Shock(w.p, 2.8f * p.mR, Fx.Hex, .35f); if (part < 1) return; var g = f; L(.7f, () => Act(w, "taunt", 1.3f, () => { Taunt(w, g, 2.5f); Sfx.Play("roar", .7f, .75f, w.p); })); }); break;
                case Cairn_: Act(w, "taunt", 1.15f, () => { float r = 6 * p.mR; if (part >= 1) TauntAll(w, w.p, r, 5, 6); foreach (var o in Around(w.p, r)) Hit_(o, 10 * part, w.p); Fx.Shock(w.p, r, Fx.Hex, .5f); Sfx.Play("roar", .8f, .6f, w.p); Boom(.4f); }); break;
                default: { var at = f != null ? f.pos : w.p; if (f != null) Face(w, at); Act(w, "hush", 1.2f, () => { float r = 3.4f * p.mR; Fx.Shock(at, r, Pale_, .6f); foreach (var o in Around(at, r)) { Hit_(o, 13 * part, at); if (o is Duelist) continue; o.Slow(.4f, 3); if (!o.boss && (o.st == "wind" || o.type == "caster")) o.Stun(.8f); } }); } break;
            }
        }
        // Sic them
        static void OwnSic(Hero p, Fiend w, Foe f)
        {
            float D = Dm; switch (w.kind)
            {
                // hangs on, wherever it runs
                case Whelp_: Leap_(w, f, f.pos, .26f, 1.6f, () => { w.body.Show("hang"); Hit_(f, 8, w.p); for (int i = 1; i < 6; i++) L(.42f * i, () => { if (!Alive(w) || !f.Hittable || w.leaping) return; w.p = On(f.pos - Dir(w.a, f.r + .3f)); w.body.Show("hang"); Hit_(f, 4, w.p); Fx.Flash(f.Chest, .25f, Fx.Hex); }); }); break;
                case Nettle_: Face(w, f.pos); w.still = Fight.T + .4f; for (int i = 0; i < 6; i++) L(.3f * i, () => { if (Alive(w) && f.Hittable) { w.body.Show("spit"); Spine(w, f, 4, false); } }); break;
                case Grudge_: Leap_(w, f, f.pos, .34f, .5f, () => { w.body.Snap(); p.Strike(f, 30 * (f is Duelist ? .5f : 1), w.a, 10, 3, true); Fx.Shock(w.p, 2, Fx.Hex, .3f); Boom(.35f); }); break;
                case Cairn_: Face(w, f.pos); Act(w, "call", 1.2f, () => { Chain(() => w.body.Muzzle, () => f.Chest, .5f); Hit_(f, 8, w.p); Taunt(w, f, 5); if (Far(f.pos, w.p) > 3) Drag(f, w.p + Dir(w.a, f.r + 1.5f), .35f); }); break;
                default: w.body.Do("vanish"); w.still = Fight.T + .9f; L(.3f, () => { if (!Alive(w)) return; w.p = On(me.Inside(f.pos - Dir(f.a, f.r + 2.6f))); Face(w, f.pos); w.body.Do("appear"); L(.25f, () => { if (!Alive(w) || !f.Hittable) return; w.body.Do("shot", 1.6f); L(.3f, () => { if (Alive(w)) Light_(w, f, 24 * D, true, .5f); }); }); }); break;
            }
        }
        // Bad breath
        static void OwnBreath(Hero p, Fiend w)
        {
            var f = w.tg != null && w.tg.Hittable ? w.tg : At_(w.p, 9 * p.mR); if (w.kind != Cairn_ && f == null) return; if (f != null) Face(w, f.pos); if (Burns(w)) { CinderBreath(p, w, f); return; } switch (w.kind)
            {
                case Whelp_: if (Far(f.pos, w.p) - f.r > 3.2f * p.mR) return; w.body.Show("breathe"); Breath(w.p - Vector3.up * .6f, w.a, 2.8f * p.mR, 5); p.Each(w.p + Dir(w.a, 1.2f), 1.5f * p.mR, e => Hit_(e, 13, w.p)); break;
                // the breath travels on her thorns, through everybody in a line
                case Nettle_: { float l = 9 * p.mR, a = w.a; var o = w.p; w.body.Show("line"); w.still = Fight.T + .4f; Fx.Add(.35f, k => { var q = o + Vector3.up * .6f + Dir(a, l * k); Fx.Dot(q, .35f, Fx.Hex, .5f * (1 - k)); Fx.Needle(q - Dir(a, 1.2f), q, .01f, .07f, Thorn, 1); }); foreach (var e in Fight.Foes.ToArray()) { if (!Fair(e)) continue; var d = e.pos - o; float u = Vector3.Dot(d, Dir(a, 1)), v = Mathf.Abs(Vector3.Dot(d, Dir(a + 1.571f, 1))); if (u > -.3f && u < l && v < e.r + .6f) Hit_(e, 14, o); } } break;
                case Grudge_: Act(w, "sweep", 1.4f, () => { Fx.Sweep(w.p + Vector3.up, w.a, 3.2f * p.mR, 4.4f, .15f, Fx.Hex, .3f); foreach (var e in Around(w.p, 2.6f * p.mR)) Hit_(e, 22, w.p); }); break;
                // dust that hangs round him
                case Cairn_: Act(w, "stomp", 1.3f, () => { var o = w.p; Fx.Dust(o, 18, 6); p.Ground(o, 3.5f, 3, .5f, Plum, z => { Fx.Dust(z.p, 5, 3); p.Each(z.p, z.r, e => { if (!Fair(e)) return; Hit_(e, 4, z.p); if (!(e is Duelist)) e.Slow(.25f, .7f); }); }); }); break;
                // she breathes in: everybody before her is drawn together
                default: { Act(w, "call", 1.4f, () => { var at = f.pos; Fx.Shock(at, 3 * p.mR, Pale_, .5f); foreach (var e in Around(at, 3.4f * p.mR)) { Hit_(e, 11, w.p); if (e != f) Drag(e, Vector3.Lerp(e.pos, at, Mathf.Clamp01(1 - (f.r + e.r + .4f) / Mathf.Max(.1f, Far(e.pos, at)))), .3f); } }); } break;
            }
        }
        // Swap skins: what the pet does where the hero stood. o: that place
        static void OwnSwap(Hero p, Fiend w, Vector3 o)
        {
            if (Burns(w)) { CinderSwap(p, w, o); return; }
            switch (w.kind)
            {
                case Whelp_: { Burst_(p, o, 22); p.AddBuff("quick", 2, 1, 1.3f, 1, 1, 0, 0, 0, false); var f = At_(o, 4); if (f != null) L(.15f, () => Leap_(w, f, f.pos, .15f, .6f, () => { w.body.Show("chomp"); Hit_(f, 10, w.p); })); } break;
                case Nettle_: w.body.Show("bristle"); p.Ground(o, 2.3f, 3, .5f, Thorn, z => { for (int i = 0; i < 6; i++) { float g = i * 1.047f + z.n; var b = z.p + Dir(g, z.r * .7f); Fx.Add(.5f, k => Fx.Strip(b, b + Vector3.up * .6f * Mathf.Sin(k * Mathf.PI), .05f, .004f, Thorn, 1, 1, false)); } p.Each(z.p, z.r, f => { if (Fair(f)) Hit_(f, 6, z.p); }); }); break;
                case Grudge_: Act(w, "cleave", 1.7f, () => { p.Around(w.p, 3, 34, 7, 2.6f, true); Boom(.5f); }); break;
                case Cairn_: Act(w, "stomp", 1.6f, () => { p.Around(w.p, 2.8f, 14, 2, 0, false, .8f); Fx.Shock(w.p, 3 * p.mR, Fx.Hex, .4f); Boom(.4f); TauntAll(w, w.p, 3.4f * p.mR, 4, 4); }); break;
                // they strike at a picture of him for two seconds, and that bursts
                default: { p.inv = Mathf.Max(p.inv, 1); w.body.Do("vanish"); w.still = Fight.T + .6f; L(.35f, () => { if (Alive(w)) w.body.Do("appear"); }); float till = Fight.T + 2; TauntAll(w, o, 6, 2, 5, () => Fight.T < till ? o : (Vector3?)null); if (p.rig != null) Fx.Add(2, k => { var c = o + Vector3.up; float q = .8f + .2f * Mathf.Sin(Fight.T * 20); Fx.Strip(o, o + Vector3.up * 1.75f, .34f, .16f, Pale_, .5f * q, .35f * q); Fx.Dot(c + Vector3.up * .72f, .22f, Pale_, .6f * q); Fx.Ring(o + Vector3.up * .06f, .6f, .7f, Pale_, .6f, .6f); }); L(2, () => Burst_(p, o, 26)); } break;
            }
        }
        // Short leash: where the caught ones end up, and what waits for them there
        static void OwnLeash(Hero p, Fiend w, int K)
        {
            float reach = 9 * p.mR, a0 = p.a, daze = p.X ? 2 : 1; var G = new List<Foe>(); foreach (var f in Fight.Foes) if (f.Hittable && Far(f.pos, p.pos) - f.r < reach && Mathf.Abs(Mathf.DeltaAngle(Yaw(f.pos - p.pos) * Mathf.Rad2Deg, a0 * Mathf.Rad2Deg)) < 44) G.Add(f); G.Sort((a, b) => Far(a.pos, p.pos).CompareTo(Far(b.pos, p.pos))); if (G.Count > 4) G.RemoveRange(4, G.Count - 4);
            Sfx.Play("metal", .7f, .8f); if (G.Count == 0) { Chain(() => Palm(p), () => p.pos + Dir(a0, reach) + Vector3.up, .35f); return; } bool his = w != null && (K == Grudge_ || K == Cairn_); if (his) Face(w, G[0].pos); int n = G.Count, j = 0; Vector3 heap = p.pos + Dir(a0, 4);
            foreach (var g in G)
            {
                var f = g; float side = (j++ - (n - 1) / 2f) * .5f; Chain(() => his && Alive(w) ? w.body.Muzzle : Palm(p), () => f.Chest, .55f); p.Strike(f, 20, a0 + Mathf.PI, 0, 0, false); if (K != Cairn_) f.Stun(K == Hush_ ? daze + .5f : daze);
                var e = his ? w.p + Dir(w.a + side, f.r + 1.5f) : K == Hush_ && w != null ? heap + Dir(side * 4, .5f + f.r) : p.pos + Dir(a0 + side, f.r + 1.5f); L(.07f, () => Drag(f, e, .22f)); if (w == null) continue;
                if (K == Whelp_) { int q = j; L(.3f + .16f * q, () => { if (Alive(w) && f.Hittable) Leap_(w, f, f.pos, .13f, .5f, () => { w.body.Show("nip"); Hit_(f, 9, w.p); }); }); }
                else if (Burns(w)) { } else if (K == Nettle_) { L(.3f, () => { if (f.Hittable) f.Burn(5); }); L(.12f, () => { if (Alive(w)) Spine(w, f, 3, false); }); }
                else if (K == Hush_ && !(f is Duelist)) f.Slow(.4f, daze + 3); else if (K == Cairn_) L(.3f, () => { if (Alive(w) && f.Hittable) { if (!Taunt(w, f, 2 + 2 * daze)) f.Stun(daze); } });
            }
            if (w == null) return; if (Burns(w)) CinderLeash(p, w, G); else if (K == Grudge_) L(.12f, () => Act(w, "sweep", 1.7f, () => { Fx.Sweep(w.p + Vector3.up, w.a, 3.2f, 4.4f, .15f, Fx.Hex, .3f); foreach (var e in Around(w.p, 2.8f)) Hit_(e, 26, w.p); Boom(.3f); })); else if (K == Cairn_) Act(w, "call", 1.4f, () => { }); else if (K == Hush_) Act(w, "hush", 1.3f, () => Fx.Shock(heap, 2.4f, Pale_, .5f));
        }
        // Come home
        static void OwnHome(Hero p, Fiend w, Foe f, Vector3 at)
        {
            if (Burns(w)) { CinderHome(p, w, at); return; }
            switch (w.kind)
            {
                case Whelp_: Leap_(w, f, at, .32f, 2.4f, () => { w.body.Show("slam"); p.Around(w.p, 2.6f, 46, 6, 3, true); Fx.Shock(w.p, 2.9f * p.mR, Fx.Hex, .35f); Sfx.Play("boom", .6f, 1.05f, w.p); }); break;
                // she stays; every thorn comes back to her, through whoever stands between
                case Nettle_: { var o = w.p; var d = at - o; d.y = 0; float l = d.magnitude + 2 * p.mR, a = Yaw(d); w.a = a; w.still = Fight.T + .7f; w.body.Show("recall"); for (int i = 0; i < 7; i++) { float s = (i - 3) * .28f; Fx.Add(.34f, k => { var q = o + Dir(a, l * (1 - k)) + Dir(a + 1.571f, s * (1 - k * .6f)) + Vector3.up * .8f; Fx.Needle(q + Dir(a, .9f), q, .006f, .05f, Thorn, 1); }); } L(.16f, () => { stuck.Clear(); foreach (var e in Fight.Foes.ToArray()) { if (!Fair(e)) continue; var h = e.pos - o; float u = Vector3.Dot(h, Dir(a, 1)), v = Mathf.Abs(Vector3.Dot(h, Dir(a + 1.571f, 1))); if (u > -.3f && u < l + e.r && v < e.r + 1.3f * p.mR) p.Strike(e, 40, a + Mathf.PI, 5, 1, true); } }); L(.34f, () => { if (Alive(w)) w.body.Snap(); }); } break;
                // down on the enemy, and then before his master
                case Grudge_: Leap_(w, f, at, .38f, 1.9f, () => { w.body.Snap(); p.Around(w.p, 2.6f, 30, 6, 2, true); L(.45f, () => Leap_(w, null, On(me.Inside(p.pos + p.Fwd * 1.6f)), .36f, 1.7f, () => { w.body.Snap(); p.Around(w.p, 2.8f, 26, 9, 2, true); Fx.Shock(w.p, 3 * p.mR, Fx.Hex, .4f); Boom(.4f); })); }); break;
                // flies apart, and the pieces go through everybody on the way to his master's side
                case Cairn_: { var o = w.p; Act(w, "burst", 1, () => { p.Around(o, 2.6f, 24, 6, 2, true); Boom(.5f); }); w.still = Fight.T + 1.5f; L(.45f, () => { if (!Alive(w)) return; var e = On(me.Inside(p.pos + p.Fwd * 1.5f)); var d = e - o; float l = d.magnitude, a = Yaw(d); for (int i = 1; i <= 10; i++) { float k = i / 10f; L(.045f * i, () => { if (Alive(w)) w.p = On(Vector3.Lerp(o, e, k)); }); } if (l > 1) p.Along(o, a, l / p.mR, 1.3f, 22, 4, 1, true); L(.8f, () => { if (Alive(w)) TauntAll(w, w.p, 4, 3, 3); }); }); } break;
                // she is simply there, and what she took on the way she gives to him
                default: { var o = w.p; w.body.Do("vanish"); w.still = Fight.T + .8f; L(.3f, () => { if (!Alive(w)) return; w.p = On(me.Inside(p.pos + Dir(p.a + 1.9f, 1.3f))); w.body.Do("appear"); int n = 0; var F = Around(at, 2.8f * p.mR); foreach (var e in F) { n++; Hit_(e, 34, o); var u = e; Thread(() => u.Chest, () => p.Chest, .5f); } Fx.Shock(at, 3 * p.mR, Pale_, .5f); if (n > 0) p.Heal(Mathf.Min(16, 6 + 3 * n)); }); } break;
            }
        }
        // The pit: what the pet does with it while it is open
        static void OwnPit(Hero p, Fiend w, int K, Vector3 at, float r, float l)
        {
            if (Burns(w)) { CinderPit(p, w, On(at), r, l); return; }
            if (w == null) return; at = On(at); switch (K)
            {
                // runs round it and drives them in
                case Whelp_: for (int i = 0; i < (int)(l / 1.0f); i++) L(.3f + i, () => { if (!Alive(w) || w.leaping) return; foreach (var f in Around(at, r + 3)) if (Far(f.pos, at) > r * .8f && !Rooted(f)) { var u = f; Leap_(w, u, u.pos, .2f, .7f, () => { w.body.Show("nip"); Hit_(u, 6, w.p); Drag(u, Vector3.Lerp(u.pos, at, .6f), .2f); }); return; } }); break;
                case Nettle_: w.body.Show("bristle"); Fx.Add(l, k => { for (int i = 0; i < 18; i++) { float g = i * .349f; var b = at + Dir(g, r * 1.02f); Fx.Strip(b, b + Dir(g, -.18f) + Vector3.up * .5f, .045f, .004f, Thorn, 1, 1, false); } }); break;
                // his leap comes with the last bite
                case Grudge_: L(Mathf.Max(.1f, l - .42f), () => { if (Alive(w) && !w.leaping) Leap_(w, null, at, .42f, 2.2f, () => { w.body.Snap(); p.Around(at, 2.6f, 38, 4, 2, true); Boom(.6f); }); }); break;
                // stands behind it and calls: who wants him has to go through
                case Cairn_: { var d = at - p.pos; d.y = 0; var e = On(me.Inside(at + (d.sqrMagnitude > .01f ? d.normalized : p.Fwd) * .3f)); Leap_(w, null, e, .4f, 1.2f, () => Act(w, "taunt", 1.2f, () => { TauntAll(w, at, 8, l - .8f, 6); Sfx.Play("roar", .7f, .6f, w.p); })); w.pitted = Fight.T + l; w.pit = e; } break;
                default: Face(w, at); Act(w, "hush", 1.2f, () => Fx.Shock(at, r, Pale_, .6f)); break;
            }
        }
        // Gullet and the pet that is out. Whelp sits on him and eggs him on; Nettle spits out of his mouth; Grudge brings him what is nearly done; Cairn and he hold together; Hush mends him
        static float UncleQuick { get { return PetsOwn && PetOut == Whelp_ ? 1.5f : 1; } } static float UncleEats { get { return PetsOwn && PetOut == Grudge_ ? .22f : .12f; } }
        static void OwnUncle(Fiend u, float T, float dt)
        {
            var w = Main; if (!PetsOwn || !Alive(w)) return; if (w.kind == Hush_) { u.hp = Mathf.Min(u.max, u.hp + u.max * .025f * dt); foreach (var f in Fight.Foes) if (f.Hittable && !(f is Duelist) && Far(f.pos, u.p) < 3.5f) f.Slow(.3f, .4f); return; }
            if (Burns(w)) { CinderUncle(u, T); return; } if (T < u.skill) return; if (w.kind == Cairn_) { u.skill = T + 6; TauntAll(u, u.p, 6, 5, 4); } else if (w.kind == Nettle_ && u.wind < 0) { u.skill = T + 3; var F = Around(u.p, 9); for (int i = 0; i < 6 && F.Count > 0; i++) { int j = i; L(.05f * i, () => { if (fiends.Contains(u)) Spine(u, F[j % F.Count], 5, true); }); } }
        }

        // ================ the words, for the pet that is out ================
        static readonly string[,] Says =
        {
            { "wl1_0", "Whelp jumps at one enemy and bites it four times.", "Nettle shoots nine thorns at everybody near her. Three in one enemy pop.", "Grudge leaps on one enemy with his axe, and it goes for him for 2.5 seconds.", "Cairn beats his chest. Up to six enemies go for him for 5 seconds.", "Hush lays silence on your enemy and those around it. They are slowed, and casters break off." },
            { "wl1_1", "Whelp hangs on to it and bites six times.", "Nettle sends six thorns after it, one by one.", "Grudge throws himself at it, one hard blow that sends it flying.", "Cairn drags it to him, and it goes for him for 5 seconds.", "Hush appears behind it: one heavy ball of light that slows it by half." },
            { "wl1_2", "Whelp breathes too, if an enemy is right before him.", "Nettle's thorns carry it 9 m through everybody in a line.", "Grudge sweeps it round him with his axe.", "Cairn stamps up dust that hangs for 3 seconds, hurts and slows.", "Hush breathes in instead, and draws them together." },
            { "wl1_3", "Both places burst, Whelp bites once more, and you run faster for 2 seconds.", "Your place bursts, and hers for you grows thorns for 3 seconds.", "Where you stood, Grudge splits the ground.", "Where you stood, Cairn stamps: they are dazed and go for him for 4 seconds.", "Where you stood, a picture of you stays. They strike at it for 2 seconds, then it bursts." },
            { "wl1_4", "For 8 seconds Whelp bites 60% faster.", "For 8 seconds Nettle shoots four thorns instead of three, a little faster.", "For 8 seconds Grudge hits 60% harder.", "For 8 seconds blows do Cairn only half the harm.", "For 8 seconds Hush's light jumps on to a second enemy." },
            { "wl1_5", "They land at your feet, and Whelp bites one after the other.", "They land at your feet full of thorns, and burn for 3 seconds.", "They land before Grudge, who sweeps his axe through them.", "They land before Cairn. They are not dazed, they go for him.", "They land in one heap 4 m before you, dazed longer and slowed." },
            { "wl1_6", "Two more whelps come for 8 seconds, each with teeth of its own.", "Hush and Grudge come for 8 seconds.", "Nettle and Hush come for 8 seconds, and Grudge calls one enemy to him.", "Grudge comes for 8 seconds: two who can stand in the way.", "Two shades of Hush come for 8 seconds and shoot from three sides." },
            { "wl1_7", "Whelp takes 25% of every blow meant for you, and you run 25% faster.", "Nettle takes 30%, and whoever strikes you gets three thorns.", "Grudge takes 40%, and every blow makes his next one half as hard again, three times at most.", "Cairn takes half, braces himself, and calls three enemies to him.", "Hush swallows nearly all of the first blow, and 20% of every other one." },
            { "wl1_8", "Whelp leaps at your enemy and lands with a burst.", "Nettle stays, but her thorns come back to her through everybody in between.", "Grudge leaps on your enemy, and then before you: two blows.", "Cairn flies apart, and the pieces go through your enemies to your side. Those near you go for him.", "Hush is beside you at once. She takes from everybody round your enemy and gives it to you as health." },
            { "wl1_9", "Whelp runs round it and drives them in.", "Nettle lines it with thorns, and every snap hurts more.", "Grudge leaps in with the last bite.", "Cairn stands in it and calls everybody within 8 m.", "Hush makes it pull twice as hard and slows them by half." },
            { "wl1_10", "Whelp eggs him on: he bites half as fast again.", "Nettle hides in his mouth and spits six thorns every 3 seconds.", "Grudge softens them for him: he swallows them at a fifth of their health already.", "With Cairn he really calls enemies to himself, four at a time.", "Hush mends him, and slows everybody near him." }
        };
        static readonly Dictionary<string, string> Before_ = new Dictionary<string, string>
        {
            { "wl1_0", "Your pet does what it does best." }, { "wl1_1", "Your bolt marks an enemy for 5 seconds: everything hurts it 20% more." }, { "wl1_2", "Breathe out what a warlock keeps inside." }, { "wl1_3", "Change places with your pet." }, { "wl1_4", "Give your pet 6 of your own health. It is whole again." }, { "wl1_5", "Chains catch up to four enemies in front of you." },
            { "wl1_6", "The ground where you aim throws everybody up." }, { "wl1_7", "For 6 seconds your pet stands in for you." }, { "wl1_8", "Call your pet back." }, { "wl1_9", "The ground where you aim opens a mouth, snaps for 5 seconds and then bites hard." }, { "wl1_10", "Call Gullet, who is mostly mouth, for 32 seconds. He walks ahead, holds enemies and eats what he can reach." }
        };
        static readonly Dictionary<string, string> Alone = new Dictionary<string, string>
        {
            { "wl1_0", "With no pet out it calls one first." }, { "wl1_1", "With no pet out there is only the mark." }, { "wl1_2", "With no pet out only you breathe." }, { "wl1_3", "With no pet out you slip forward, and the air bursts there." }, { "wl1_4", "With no pet out it cannot be used, and costs nothing." }, { "wl1_5", "With no pet out they land at your feet, dazed." }, { "wl1_6", "With no pet out up to three come for 8 seconds." }, { "wl1_7", "With no pet out their shadows still take 20%." }, { "wl1_8", "With no pet out it cannot be used, and costs nothing." }, { "wl1_9", "With no pet out it pulls gently, and that is all." }, { "wl1_10", "With no pet out he comes alone." }
        };
        static int saidFor = -9;
        /// the text on the skills page is the one of the pet that is out. Asked once a picture, does something only when that has changed
        static void OwnWords()
        {
            int k = !PetsOwn ? -2 : PetOut >= 0 ? PetOut : wish >= 0 && PetRests(wish) > 0 ? wish : -1; SkillD[] S; bool cin = k == Nettle_ && CinderOn; int key = CinderOn && k >= 0 ? k + 50 : k; if (key == saidFor || !made.TryGetValue(1, out S) || S == null) return; saidFor = key; var W = Ways.Of(Cls, 1); foreach (var s in S)
            {
                { var o = W != null ? Array.Find(W.skills, q => q.move == s.move) : null; if (o != null) s.name = o.name; string[] w; if (Words.TryGetValue(s.move, out w) && w[0] != null) s.name = w[0]; if (k > 0) s.name = CalledWith(s.move, k) ?? s.name; }
                if (k == -2) { if (W != null) { var o = Array.Find(W.skills, q => q.move == s.move); if (o != null) s.desc = o.desc; } Reword(s); Whole(s, W); continue; } string a; if (!Before_.TryGetValue(s.move, out a)) continue; string b = null; if (k < 0) Alone.TryGetValue(s.move, out b); else if (cin) CinderSays.TryGetValue(s.move, out b); else for (int i = 0; i < Says.GetLength(0); i++) if (Says[i, 0] == s.move) b = Says[i, k + 1]; if (CinderOn && b != null) b = b.Replace("Nettle", "Cinder"); s.desc = a + " " + b;
                if (s.mods.Length < 3) continue; if (s.move == "wl1_9") s.mods[2].t = "Whoever is there at the last bite is dazed."; if (s.move == "wl1_4") s.mods[1].t = "You gain 12 health instead of giving any."; if (s.move == "wl1_5") s.mods[2].t = k == Cairn_ ? "They go for him 2 seconds longer." : "They are dazed twice as long."; if (s.move == "wl1_6") s.mods[2].t = "The throw and those who come do 25% more damage.";
            }
        }
        static void Whole(SkillD s, Ways.WayW W) { if (W == null) return; var o = Array.Find(W.skills, q => q.move == s.move); if (o == null) return; for (int i = 0; i < 3 && i < s.mods.Length; i++) { s.mods[i].t = o.mods[i].t; s.mods[i].n = o.mods[i].n; } Reword(s); }
    }
}
