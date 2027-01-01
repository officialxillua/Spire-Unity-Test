// What is dangerous on the ground, and the trick of each boss.
using System.Collections.Generic;
using UnityEngine;

namespace SpireTest
{
    public class Hazard
    {
        public char k; public Vector3 p; public float R, d, dmg, t, l, v, a, q, pool; public int n; public bool done, fall, slow, big; public Color c;
        public static readonly List<Hazard> All = new List<Hazard>();
        static Vector3 In(Vector3 p) { if (Wild.On) { p.y = Wild.Y(p.x, p.z); return p; } p.y = 0; float r = p.magnitude; return r > 13 ? p * 13 / r : p; }
        static Hazard New(char k, Vector3 p, float dmg) { var h = new Hazard { k = k, p = In(p), dmg = dmg, c = Fight.FloorCol }; All.Add(h); return h; }
        public static void Circle(Vector3 p, float R, float d, float dmg, bool fall, float pool = 0) { var h = New('c', p, dmg); h.R = R; h.d = d; h.fall = fall; h.pool = pool; }
        public static void Pool(Vector3 p, float R, float l, float dmg, bool slow) { var h = New('p', p, dmg); h.R = R; h.l = l; h.slow = slow; }
        public static void Wave(Vector3 p, float v, float dmg, float wait) { var h = New('w', p, dmg); h.v = v; h.t = -wait; }
        public static void Beams(int n, float l, float w, float dmg) { var h = New('b', Vector3.zero, dmg); h.n = n; h.l = l; h.v = w; h.a = Random.value * 6.28f; }
        public static void Line(Vector3 p, float a, float d, float dmg) { var h = New('l', p, dmg); h.a = a; h.d = d; }
        public static void Egg(Vector3 p, float l) { New('e', p, 0).l = l; }

        public static void TickAll(float dt)
        {
            var P = Fight.P; int n = All.Count;
            for (int i = 0; i < n; i++)
            {
                var h = All[i]; h.t += dt; var to = P.pos - h.p; to.y = 0; float D = to.magnitude; Vector3 g = h.p + Vector3.up * .07f;
                switch (h.k)
                {
                    case 'c':
                        if (h.t < h.d) { float k = h.t / h.d; Fx.Ring(g, 0, h.R, new Color(1, .3f, .15f), .12f, .3f, false); Fx.Ring(g, 0, h.R * k, new Color(1, .45f, .15f), .1f, .4f, false); Fx.Ring(g, h.R - .07f, h.R, h.c, .8f, .9f); if (h.fall) { var s = h.p + new Vector3(-2.6f, 11, 0) * (1 - k) + Vector3.up * .4f; Fx.Dot(s, .8f, h.c, .9f); Fx.Dot(s, .35f, Fx.White, 1); Fx.Strip(s, s + new Vector3(-1, 4, 0), .3f, .02f, h.c, .6f, 0); } }
                        else if (!h.done) { h.done = true; Fx.Shock(h.p, h.R * 1.25f, h.c); Fx.Dust(h.p, 8, 4); Fx.Burst(h.p, 16, h.c, 8); Fight.Shake(.35f); Sfx.Play(h.fall ? "fall" : "boom", .8f, 1, h.p); if (D < h.R + .25f && P.height < 1.3f) P.TakeHit(h.dmg, h.p, true, null, false); if (h.pool > 0) Pool(h.p, h.R * .85f, h.pool, 5, false); }
                        break;
                    case 'p': { float A = Mathf.Min(1, h.t * 2.5f) * Mathf.Clamp01((h.l - h.t) * 1.5f); Fx.Ring(g, 0, h.R, h.slow ? new Color(.9f, .88f, .98f) : new Color(.9f, .2f, .05f), .3f * A, .42f * A, false); Fx.Ring(g, h.R * .25f, h.R * .85f, h.c, .2f * A, .08f * A); if (h.slow) for (int j = 0; j < 6; j++) { float s = j * 1.047f + h.p.x; Fx.Flat(g, g + new Vector3(Mathf.Sin(s), 0, Mathf.Cos(s)) * h.R, .02f, Color.white, .8f * A, .6f * A, false); } else if (Random.value < dt * 9) Fx.Burst(h.p + Quaternion.Euler(0, Random.value * 360, 0) * Vector3.forward * Random.value * h.R, 1, h.c, 1, -4);
                        h.q -= dt; if (D < h.R && P.height < .35f && h.t > .35f) { if (h.slow) P.Slow(.5f, .25f); if (h.dmg > 0 && h.q <= 0 && !P.Dashing) { h.q = .8f; P.TakeHit(h.dmg, h.p, true, null, false); } } } break;
                    case 'w': if (h.t > 0) { float r = h.v * h.t, A = r > 13.5f ? Mathf.Max(0, 1 - (r - 13.5f) / 2) : 1; for (int j = 0; j < 3; j++) Fx.Ring(h.p + Vector3.up * (.1f + .22f * j), r - .55f, r + .12f, h.c, .05f * A, (.8f - .25f * j) * A); if (!h.done) { if (r > 15.5f) h.t = 99; else if (Mathf.Abs(D - r) < .42f) { if (P.height < .45f) { h.done = true; P.TakeHit(h.dmg, h.p, true, null, true); } } else if (r > D + .6f) h.done = true; } } break;
                    case 'b': { float w = Mathf.Clamp01(h.t / 1.1f), A = Mathf.Min(1, (h.l - h.t) * 2) * (h.t < 1.1f ? .35f : 1); if (h.t > 1.1f) h.a += h.v * dt * Mathf.Min(1, (h.t - 1.1f) * 1.2f); for (int j = 0; j < h.n; j++) { float s = h.a + j * Mathf.PI * 2 / h.n; var f = new Vector3(Mathf.Sin(s), 0, Mathf.Cos(s)); Fx.Flat(g + f * .8f, g + f * 14 * w, .4f, new Color(1, .3f, .12f), .4f * A, .3f * A, false); Fx.Strip(f * .8f + Vector3.up * .35f, f * 14 * w + Vector3.up * .35f, .16f, .16f, h.c, A, .8f * A); Fx.Strip(f * .8f + Vector3.up * .35f, f * 14 * w + Vector3.up * .35f, .05f, .05f, Fx.White, A, .9f * A);
                            if (h.t > 1.1f && P.height < .6f) { float u = Vector3.Dot(P.pos, f), v = P.pos.x * f.z - P.pos.z * f.x; if (u > .9f && Mathf.Abs(v) < .42f) P.TakeHit(h.dmg, Vector3.zero, true, null, false); } } } break;
                    case 'l': { var f = new Vector3(Mathf.Sin(h.a), 0, Mathf.Cos(h.a)); if (h.t < h.d) { Fx.Flat(g, g + f * 14, .6f, new Color(1, .3f, .2f), .22f, .16f, false); Fx.Flat(g, g + f * 14 * (h.t / h.d), .6f, h.c, .12f, .4f); } else { if (!h.done) { h.done = true; Sfx.Play("ice", .8f, 1, h.p); Fight.Shake(.3f); for (int j = 1; j < 9; j++) Fx.Burst(h.p + f * j * 1.6f, 5, h.c); float u = Vector3.Dot(to, f), v = to.x * f.z - to.z * f.x; if (u > 0 && u < 14 && Mathf.Abs(v) < .75f && P.height < 1.3f) P.TakeHit(h.dmg, P.pos - f, true, null, false); } float A = Mathf.Max(0, 1 - (h.t - h.d) / .3f); for (int j = 1; j < 10; j++) Fx.Strip(h.p + f * j * 1.45f, h.p + f * j * 1.45f + Vector3.up * 1.5f * A, .28f, .02f, h.c, .9f * A, .5f * A); } } break;
                    case 'e': { float s = .32f * Mathf.Min(1, h.t * 2) * (1 + .07f * Mathf.Sin(Fight.T * (4 + h.t * 2.5f))); Fx.Dot(h.p + Vector3.up * s, s * 1.7f, new Color(.93f, .9f, .98f), 1, false); Fx.Dot(h.p + Vector3.up * s, s, h.c, .35f + .4f * h.t / h.l); Fx.Ring(g, .95f, 1.02f, h.c, .5f, .5f); if (h.done) break; if (D < 1.05f && h.t > .4f) { h.done = true; Fx.Burst(h.p, 22, h.c); Pops.Say(h.p + Vector3.up * 1.2f, "Crushed", Pops.Good); Sfx.Play("mt_slime_h"); } else if (h.t > h.l) { h.done = true; if (Fight.Boss != null && Lords.Helpers() < 5) Lords.Helper("skirm", h.p, .4f); } } break;
                }
            }
            All.RemoveAll(h => h.k == 'c' || h.k == 'l' ? h.t > h.d + .3f : h.k == 'e' ? h.done : h.k == 'w' ? h.t > 4 : h.t > h.l);
        }
    }

    public static class Lords
    {
        static float cold; static bool guardCalled; static float saidShield;
        public static void Reset() { cold = 0; guardCalled = false; saidShield = 0; Hazard.All.Clear(); }
        public static float Cold { get { return cold; } }
        public static int Helpers() { int n = 0; foreach (var f in Fight.Foes) if (f.helper && f.Alive) n++; return n; }
        public static void Helper(string type, Vector3 at, float share, bool clone = false) { at.y = 0; if (at.magnitude > 12) at *= 12 / at.magnitude; Fight.Foes.Add(new Foe(type, at, Fight.Floor, share, clone) { helper = true, cool = 1.2f }); }
        static Vector3 Dir(float a, float r) { return new Vector3(Mathf.Sin(a) * r, 0, Mathf.Cos(a) * r); }
        static Vector3 Near(float d) { return Fight.P.pos + Dir(Random.value * 6.28f, d); }
        static void Later(float t, System.Action f) { Fight.Later(t, () => { if (Fight.Boss != null) f(); }); }

        public static void Tick(Foe f, float dt)
        {
            int F = Fight.Floor; if (F < 2 || !f.Hittable) return; var P = Fight.P;
            if (!f.boss)
            {
                if (f.type == "caster" && F > 2 && !f.helper && (f.trickIn -= dt) <= 0) { f.trickIn = Random.Range(6.5f, 10f); Hazard.Circle(P.pos, 1.25f, 1.15f, 10 + F * .4f, F == 5); }
                return;
            }
            if (F == 2) { bool up = Helpers() > 0; if (up && f.lastHp >= 0 && f.hp < f.lastHp) { f.hp += (f.lastHp - f.hp) * .75f; if (Fight.T > saidShield) { saidShield = Fight.T + 1.2f; Pops.Say(f.pos + Vector3.up * 3.4f, "Shielded", Pops.Block); } } f.shielded = up; f.lastHp = f.hp; if (up) { Fx.Ring(f.pos + Vector3.up * .08f, 1.5f, 1.62f, Fight.FloorCol, .7f, .9f); Fx.Dot(f.pos + Vector3.up * 1.9f, 2.3f, Fight.FloorCol, .3f); } }
            if (F == 3) { int n = Helpers(); if (n > 0) { f.hp = Mathf.Min(f.max, f.hp + f.max * .0045f * n * dt); foreach (var h in Fight.Foes) if (h.helper && h.Alive && Random.value < dt * 7) Fx.Burst(Vector3.Lerp(h.pos, f.pos, Random.value) + Vector3.up, 1, new Color(.5f, 1, .4f), .5f, -1); } }
            if (F == 6) { bool still = P.speed < .6f && !P.Dashing && P.height <= 0; cold = Mathf.Clamp(cold + (still ? .42f : -1.1f) * dt, 0, 1.01f); if (cold > .05f) Fx.Ring(P.pos + Vector3.up * .08f, .55f, .7f, Fx.Ice, .8f, 1, true, 0, 6.28f * Mathf.Min(1, cold)); if (cold >= 1) { cold = 0; P.Slow(.55f, 2); P.TakeHit(13, f.pos, true, null, false); Pops.Say(P.pos + Vector3.up * 2.2f, "Frozen", Pops.Bad); } }
            if (f.st == "stun" || P.down || !BossParts.Trick(f) /* PART */) return;
            f.trickIn -= dt; if (f.trickIn > 0) return; f.trickIn = DB.Floors[F - 1].every * (f.rage ? .78f : 1) * Random.Range(.92f, 1.1f); Trick(F, f, P); f.trickN++;
        }

        static void Trick(int F, Foe f, Hero P)
        {
            bool g = f.rage; float A = Mathf.Atan2(P.pos.x - f.pos.x, P.pos.z - f.pos.z);
            switch (F)
            {
                case 2: if (f.phaseCalls < 4 && Helpers() == 0) { f.phaseCalls++; Hud.Note("The dead rise", 1.4f); Sfx.Play("roar", 1, .9f, f.pos); for (int i = 0; i < (g ? 3 : 2); i++) Helper(i % 2 > 0 ? "grunt" : "skirm", f.pos + Dir(f.a + 2 + i * 2.1f, 2.6f), .42f); } else for (int i = 0; i < 3; i++) { int j = i; Later(i * .35f, () => Hazard.Circle(Near(j > 0 ? Random.Range(.5f, 2.6f) : 0), 1.35f, 1, 15, false)); } break;
                case 3: if (f.trickN % 3 == 2 && Helpers() < 2) { Hud.Note("Saplings take root", 1.4f); foreach (int s in new[] { -1, 1 }) Helper("skirm", Dir(f.a + s * 1.9f, 5), .38f); } else for (int i = 0; i < (g ? 6 : 4); i++) Later(i * .42f, () => Hazard.Circle(P.pos + P.velocity * .25f, 1.3f, .85f, 15, false)); break;
                case 4: Sfx.Play("roar", 1, .9f, f.pos); for (int i = 0; i < (g ? 3 : 2); i++) Hazard.Wave(f.pos, 6.4f, 17, .5f + i * 1.15f); break;
                case 5: for (int i = 0; i < (g ? 9 : 6); i++) { int j = i; Later(i * .22f, () => Hazard.Circle(Near(j % 3 > 0 ? Random.Range(1f, 5.5f) : Random.Range(0f, .8f)), 1.55f, 1.25f, 18, true, 4.5f)); } break;
                case 6: { int n = g ? 7 : 5; for (int i = 0; i < n; i++) Hazard.Line(f.pos, A + (i - (n - 1) / 2f) * .33f, 1.05f, 18); if (g) Later(1.3f, () => { float B = Mathf.Atan2(P.pos.x - f.pos.x, P.pos.z - f.pos.z); for (int i = -1; i < 2; i++) Hazard.Line(f.pos, B + i * .17f, .9f, 18); }); } break;
                case 7: if (f.trickN % 2 > 0) { for (int i = 0; i < (g ? 4 : 3); i++) Hazard.Egg(Dir(Random.value * 6.28f, Random.Range(4f, 11f)), 7.5f); Hud.Note("Eggs. Crush them", 1.4f); } else for (int i = 0; i < 4; i++) Hazard.Pool(Near(i > 0 ? Random.Range(2.5f, 6f) : 0), 2.1f, 9, 0, true); break;
                case 8: Hud.Note("The hands turn", 1.2f); Hazard.Beams(g ? 4 : 3, 9, (Random.value < .5f ? -1 : 1) * (g ? .8f : .62f), 16); break;
                case 9:
                    if (f.st == "move" || f.st == "rec") { Hazard.Circle(f.pos, 2.3f, .9f, 18, false); Fx.Burst(f.pos + Vector3.up * 1.4f, 40, Fight.FloorCol, 7, -1); var q = P.pos - Dir(P.a, 2.7f); q.y = 0; if (q.magnitude > 12.5f) q *= 12.5f / q.magnitude; f.pos = q; f.a = Mathf.Atan2(P.pos.x - q.x, P.pos.z - q.z); f.Settle(.45f); Fx.Shock(q, 3, Fight.FloorCol); Hazard.Circle(q, 1.9f, 1, 16, false); }
                    if (f.trickN % 3 == 1 && Helpers() < 2) for (int i = 0; i < 2; i++) Helper("grunt", Dir(Random.value * 6.28f, 7), .45f, true); break;
                case 10:
                    { float k = f.hp / f.max; int n = f.trickN % 2; if (k > .66f) Trick(n > 0 ? 6 : 5, f, P); else if (k > .33f) Trick(n > 0 ? 8 : 5, f, P); else { Trick(4, f, P); Later(1.6f, () => Trick(5, f, P)); }
                        if (k < .6f && !guardCalled) { guardCalled = true; Hud.Note("The Crown calls its guard", 1.6f); foreach (int s in new[] { -1, 1 }) Helper("grunt", Dir(f.a + s * 1.8f, 5), .5f); } } break;
            }
        }
    }
}
