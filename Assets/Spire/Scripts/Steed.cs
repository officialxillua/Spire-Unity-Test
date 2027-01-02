// One's own horse: it comes when called (J), one gets on and rides, Shift is a gallop, Space a jump, J gets off again. And the horses that stand before Longstride Mounts, and the animals that walk beside a hero.
using System;
using System.Collections.Generic;
using UnityEngine;

namespace SpireTest
{
    public static class Steed
    {
        const float Canter = 10.9f, Gallop = 14.1f, Up1 = 1.05f, Down1 = .86f; enum St { Come, Stay, On, Ride, Off, Flee }
        class Horse { public Quad q; public Vector3 p; public float a, sp, om, t, breath = 100, jump = -1, y, vy, side = 1, heading; public St st; public HorseS s; public bool tired, stop; } static Horse H; static Hero P { get { return Game.I ? Game.I.hero : null; } }
        /* TWO: Reins: on his own horse, in front. Behind: up behind somebody else (TwoUp.cs). Riding: either */ public static bool Reins { get { return H != null && (H.st == St.Ride || H.st == St.On || H.st == St.Off); } } public static bool Behind { get { return TwoUp.Behind; } } public static bool Riding { get { return Reins || Behind; } } public static float Speed { get { return Behind ? TwoUp.Speed : H != null ? H.sp : 0; } } public static float Breath { get { return H != null ? H.breath : 0; } } static float lift; public static float Lift { get { return lift; } } public static string Name { get { return H != null ? H.s.n : ""; } }
        static Color Hex(string s) { Color c; ColorUtility.TryParseHtmlString(s, out c); return c; } static readonly string[] Cloths = { "#8d7a5c", "#2a8f95", "#b03a45", "#3d5fa8", "#4d7f45", "#7a4f9e" }, Edges = { "#d8c8a2", "#ffe2a0", "#ffe2a0", "#f3ead6", "#f3ead6", "#ffe2a0" };
        static Quad Make(HorseS s, bool tack = true) { var own = SteedSpirit.Make(s); if (own != null) return own; if (!Quad.There("h0")) return null; var q = new Quad(HorseLook.Body(s.coat), null, HorseLook.Gaits(s.coat)); int c = Mathf.Clamp(s.cloth, 0, 5); q.Tack(tack, Hex(Cloths[c]), Hex(Edges[c])); return q; }
        static float way, led; static bool Place { get { return Game.Now == Mode.City && !Cave.On && !Inside.On && !Inside.Auto; } } static Vector3 Dir(float a) { return new Vector3(Mathf.Sin(a), 0, Mathf.Cos(a)); }
        public static bool Clear(Vector3 p) { var q = p; Game.I.Keep(ref q); q.y = p.y; return (q - p).sqrMagnitude < .0025f; }

        /// the key: it comes, one gets on, one gets off
        public static void Key()
        {
            var me = P; if (me == null || me.down) return; if (Behind || TwoUp.Comes) { TwoUp.Down(); return; } /* TWO */ if (Reins) { if (H.st == St.Ride) H.stop = true; return; } if (Afloat.On) { Menus.Say("Horses do not come out here"); return; } if (Cave.On) { Menus.Say("Not in here"); return; } if (!Place) { Menus.Say("Not in here"); return; } var b = Bag.Me; var mine = SteedSpirit.Mine; if (mine == null && b.mh.Length == 0) { Menus.Say("You have no horse yet. Longstride Mounts sells them"); return; } if (me.height > 0) return; Folk.Sitting = null;
            if (H != null && H.st != St.Flee) { float d = (H.p - me.pos).magnitude; if (d < 2.9f) { Mount(); return; } if (H.st == St.Stay && d < 60) { H.st = St.Come; H.t = 0; Sfx.Play("whoosh", .3f); return; } if (H.st == St.Come && H.t < 9) return; }
            Vector3 at; if (!Spot(me.pos, out at)) { Menus.Say("No room for a horse here"); return; } Drop(); var s = mine ?? b.mh[Mathf.Clamp(b.horse, 0, b.mh.Length - 1)]; var q = Make(s); if (q == null) return; H = new Horse { q = q, s = s, p = at, st = St.Come }; var to = me.pos - at; H.a = Mathf.Atan2(to.x, to.z); Menus.Say(s.n + " is coming"); Sfx.Play("whinny", .7f); Quests.Do("call", "horse");
        }
        static bool Spot(Vector3 p, out Vector3 best) { best = p; float bs = -1e9f; foreach (float d in new[] { 17f, 13, 9.5f, 6 }) for (int i = 0; i < 12; i++) { float a = Cam.Yaw + Mathf.PI + (i % 2 == 0 ? 1 : -1) * (i / 2 + i % 2) * Mathf.PI / 6; bool ok = true; for (float r = 1; r <= d && ok; r += .8f) if (!Clear(p + Dir(a) * r)) ok = false; float s = d * .4f - i * .25f; if (ok && s > bs) { bs = s; best = p + Dir(a) * d; } } if (bs > -1e8f) return true; for (int i = 0; i < 16; i++) { var q = p + Dir(i * Mathf.PI / 8) * 2.3f; if (Clear(q)) { best = q; return true; } } return false; }
        static void Mount() { var me = P; var d = me.pos - H.p; H.side = d.x * Mathf.Cos(H.a) - d.z * Mathf.Sin(H.a) >= 0 ? 1 : -1; H.st = St.On; H.t = 0; H.sp = 0; H.om = 0; H.stop = false; me.velocity = Vector3.zero; me.drawn = false; Fight.Lock = null; }
        /// off at once
        public static void Off() { TwoUp.Dropped(false); /* TWO */ if (H == null) return; if (Reins) { var me = P; var s = new Vector3(Mathf.Cos(H.a), 0, -Mathf.Sin(H.a)); if (me != null) { var q = H.p + s * .95f * H.side; if (!Clear(q)) q = H.p - s * .95f * H.side; me.pos = q; me.a = H.a; } H.st = St.Stay; H.sp = 0; H.t = 0; } }
        /// TWO: a blow threw him off: whoever sits on the same horse falls too
        public static void Thrown() { TwoUp.Dropped(true); Off(); }
        public static bool Room(out Quad q, out Vector3 p, out float a, out float y) { var o = H; bool on = Reins && o.q != null; q = on ? o.q : null; p = on ? o.p : Vector3.zero; a = on ? o.a : 0; y = on ? o.y : 0; return on && o.st == St.Ride && o.q.Two; }
        /// RACE: the ridden horse is set on the line before the start, rested. false: he does not sit on it
        public static bool Line(Vector3 p, float a) { var o = H; if (o == null || o.st != St.Ride) return false; o.p = p; o.a = o.heading = a; o.sp = o.om = o.y = o.vy = 0; o.jump = -1; o.breath = 100; o.tired = o.stop = false; if (P != null) P.pos = p; return true; }
        public static void Drop() { Off(); if (H != null) { H.q.Destroy(); H = null; } }

        static void Step(Horse o, float? want, float v, float dt)
        {
            float e = want.HasValue ? Mathf.DeltaAngle(o.a * Mathf.Rad2Deg, want.Value * Mathf.Rad2Deg) * Mathf.Deg2Rad : 0, mt = Mathf.Lerp(3.3f, 1.5f, Mathf.Clamp01(o.sp / 13)), w = Mathf.Clamp(e * 5, -mt, mt) * (o.y > 0 ? .15f : 1); o.om = Mathf.Lerp(o.om, w, 1 - Mathf.Exp(-(o.sp > 8 ? 5 : 7) * dt)); if (o.sp < .4f && Mathf.Abs(e) < .03f) o.om = 0; o.a += o.om * dt; float k = Mathf.InverseLerp(.7f, 2.1f, Mathf.Abs(e)); v *= Mathf.Lerp(1, .34f, k * k * (3 - 2 * k)); if (v > .1f && o.sp < 1 && Mathf.Abs(e) > 1.2f) v = Mathf.Min(v, 1.1f);
            if (o.y <= 0) o.sp = v > o.sp ? Mathf.Min(v, o.sp + Mathf.Lerp(7, 4.2f, Mathf.InverseLerp(6, 13, o.sp)) * dt) : Mathf.Max(v, o.sp - (v < .1f ? 12 : 8) * dt);
            float d = o.sp * dt; int n = Mathf.Max(1, Mathf.CeilToInt(d / .22f)); float hit = 0; var f = Dir(o.a); for (int i = 0; i < n; i++) { var p = o.p + f * (d / n); foreach (float l in new[] { .85f, 0, -.7f }) { var q = p + f * l; var z = q; Game.I.Keep(ref z); z.y = q.y; var m = z - q; if (m.sqrMagnitude > 1e-6f) { p += m * (l == 0 ? 1 : .8f); hit = Mathf.Max(hit, -Vector3.Dot(m, f) / Mathf.Max(1e-4f, d / n)); if (l > 0) o.a += Mathf.Clamp((m.x * f.z - m.z * f.x) * .9f, -.05f, .05f); } } o.p = p; } if (hit > .25f && o.sp > 1.2f) o.sp *= 1 - Mathf.Min(.5f, hit * .45f);
            var g = o.p; Game.I.Keep(ref g); float gy = g.y; o.p.y = Mathf.Abs(gy - o.p.y) > 3 ? gy : Mathf.Lerp(o.p.y, gy, 1 - Mathf.Exp(-(Isle.Outside(o.p) ? 30 : 14) * dt));
            if (o.jump >= 0) { float was = o.jump; o.jump += dt / 1.02f; if (was * 1.02f < .13f && o.jump * 1.02f >= .13f) { o.vy = 5.15f; o.y = .01f; } if (o.y > 0) { o.vy -= 14 * dt; o.y += o.vy * dt; if (o.y <= 0) { o.y = 0; Fx.Dust(o.p, 10, 2.6f, .55f); Sfx.Play("hoof", 1); } } if (o.jump >= 1) o.jump = -1; }
        }
        static float beat;
        static void Draw(Horse o, float dt) { /* up and down hill the horse stands along the ground */ float up = 0; if (Isle.I && Isle.Outside(o.p) && !Cave.On) { var fw = Dir(o.a) * .7f; up = -Mathf.Atan2(Wild.Y(o.p.x + fw.x, o.p.z + fw.z) - Wild.Y(o.p.x - fw.x, o.p.z - fw.z), 1.4f) * Mathf.Rad2Deg; up = Mathf.Clamp(up, -28, 28); } o.q.pitch = Mathf.Lerp(o.q.pitch, up, 1 - Mathf.Exp(-(o.y > 0 ? 4 : 11) * dt)); o.q.Tick(o.p + Vector3.up * o.y, o.a, o.sp, dt, o.jump); if (o.sp > 1 && o.y <= 0) { beat -= dt * (o.sp > 8 ? 5.4f : o.sp > 2.4f ? 4 : 3); if (beat <= 0) { beat = 1; Sfx.Play(Isle.I && Isle.Outside(o.p) ? "hoofg" : "hoof", Mathf.Clamp(.35f + o.sp * .03f, .3f, .8f), UnityEngine.Random.Range(.88f, 1.1f), o.p); if (o.sp > 9) Fx.Dust(o.p - Dir(o.a) * .6f, 3, 1.2f, .42f); } } }

        /// every step of the hero, before he moves himself. True while he is on horseback; then the pose is that of a rider
        public static bool Ride(Hero me, Vector3 d, bool sprint, bool jump, float dt, out float[] pose, out float rate)
        {
            pose = null; rate = 16; if (!Reins) return false; var o = H; var s = new Vector3(Mathf.Cos(o.a), 0, -Mathf.Sin(o.a)); if (!Place) { Off(); return false; } o.t += dt; me.velocity = Vector3.zero; me.speed = 0; me.height = 0; me.vy = 0; float u = 1;
            if (o.st == St.On) { u = Mathf.Clamp01(o.t / Up1); if (u >= 1) { o.st = St.Ride; o.t = 0; } } else if (o.st == St.Off) { u = 1 - Mathf.Clamp01(o.t / Down1); if (u <= 0) { Off(); return false; } }
            if (o.st == St.Ride)
            {
                bool want = d.magnitude > .1f && !o.stop && !TwoUp.Boards /* TWO: it stands while the other one climbs up */ && !Race.Hold /* RACE: on the line, until Go */; float v = want ? Canter : 0; if (Hero.Stroll) v *= .32f; if (want && sprint && !o.tired) { v = Gallop; o.breath = Mathf.Max(0, o.breath - (o.sp > 11.5f ? 6 : 2) * dt * (Dev.Breath ? 0 : 1)); if (o.breath <= 0) { o.tired = true; Menus.Say(o.s.n + " is out of breath"); } } else o.breath = Mathf.Min(100, o.breath + (o.sp < 3 ? 16 : 7) * dt); if (o.tired && o.breath > 35) o.tired = false; if (want) o.heading = Mathf.Atan2(d.x, d.z); if (jump && o.jump < 0 && !Race.Hold /* RACE */) { o.jump = 0; o.breath = Mathf.Max(0, o.breath - 4); }
                if (TwoUp.Carries) v *= TwoRules.Slower; /* TWO */ v *= SpireTest.Body.Ride; /* BODY */ Step(o, want ? o.heading : (float?)null, v, dt); way += o.sp * dt; if (way > 20) { way -= 20; Quests.Do("ride", "horse", 20); } if (o.stop && o.sp < 1.6f && o.y <= 0) { o.stop = false; o.st = St.Off; o.t = 0; o.sp = 0; if (!Clear(o.p + s * .9f * o.side)) o.side = -o.side; }
            }
            else Step(o, null, 0, dt); Draw(o, dt);
            // hips on the saddle, legs round the barrel, hands at the reins; the faster, the lower and further forward
            float fast = Mathf.InverseLerp(10.4f, 13.6f, o.sp), trot = Mathf.InverseLerp(2, 4, o.sp) * (1 - Mathf.InverseLerp(5.5f, 7.5f, o.sp)), can = Mathf.InverseLerp(6, 8, o.sp) * (1 - fast), j = o.jump >= 0 ? Mathf.Sin(Mathf.Clamp01(o.jump) * Mathf.PI) : 0, two = Mathf.Max(fast, j), T = Time.time, beatS = Mathf.Sin(T * (o.sp > 6 ? 16 : 12)), tr = Mathf.Clamp(o.om * Mathf.InverseLerp(1, 9, o.sp), -1.6f, 1.6f), tilt = o.q.Tilt; var p = new float[29];
            p[1] = tilt * .72f + .03f + fast * .34f + j * .30f + can * .05f * beatS; p[3] = -tr * .10f; p[4] = .05f + fast * .44f + j * .38f + trot * .08f + can * (.06f + .06f * beatS); p[5] = tr * .10f; p[6] = -tr * .05f; p[7] = -.05f - fast * .62f - j * .50f - can * .05f * beatS - tilt * .3f; p[8] = tr * .28f + (o.sp < .3f ? .3f * Mathf.Sin(T * .4f) : 0); p[10] = -.62f - .5f * two; p[12] = -.16f; p[13] = -1.05f + .3f * two; p[14] = -.62f - .5f * two; p[16] = .16f; p[17] = -1.05f + .3f * two; p[18] = -1.05f; p[20] = -.55f; p[21] = 1.25f; p[22] = -1.05f; p[24] = .55f; p[25] = 1.25f; p[26] = 1.45f;
            var seat = o.q.Saddle; float rise = .098f + trot * .035f * Mathf.Max(0, beatS) + fast * .09f + j * .10f; float a0 = o.a, leg = (.45f * Mathf.Cos(p[18]) + .45f * Mathf.Cos(p[18] + p[21])) * Mathf.Cos(p[20]); var foot = seat - o.p; Vector3 at = new Vector3(seat.x, o.p.y, seat.z) - Dir(o.a) * (fast * .085f); float hip = seat.y - o.p.y + rise; Hold(p, tilt, rise, fast * .085f);
            if (u < 1)
            {
                // foot in the stirrup, up, the other leg over, down into the saddle
                float k1 = E(.20f, .62f, u), k2 = E(.42f, .84f, u), turn = E(.16f, .70f, u); at = Vector3.Lerp(o.p + s * .80f * o.side, at, k2); hip = Mathf.Lerp(.98f, hip, k1) + .10f * Mathf.Sin(Mathf.PI * k2); a0 = o.a - o.side * Mathf.PI / 2 * (1 - turn); float n = E(.10f, .26f, u), far = E(.62f, .92f, u), swing = Mathf.Sin(Mathf.PI * E(.34f, .90f, u)); int L = o.side > 0 ? 22 : 18, R = o.side > 0 ? 18 : 22; float z = o.side > 0 ? 1 : -1; var q = new float[29]; q[1] = .05f; q[4] = .10f + .3f * swing; q[7] = -.2f * swing; q[10] = -1.4f; q[14] = -1.4f; q[13] = q[17] = -.7f; q[26] = 1.45f; for (int i = 0; i < 29; i++) p[i] = Mathf.Lerp(q[i], p[i], E(.78f, 1, u)); p[L] = Mathf.Lerp(0, -1.05f, n); p[L + 2] = Mathf.Lerp(0, .55f * z, k2); p[L + 3] = Mathf.Lerp(.06f, Mathf.Lerp(1.6f, 1.25f, k2), n); p[R] = Mathf.Lerp(0, .62f, E(.22f, .48f, u)) - 1.67f * far; p[R + 2] = -z * (.06f + 1.2f * swing) * (1 - far) - z * .55f * far; p[R + 3] = .06f + 1.19f * far + .3f * swing; rate = 24;
            }
            leg = Mathf.Max((.45f * Mathf.Cos(p[18]) + .45f * Mathf.Cos(p[18] + p[21])) * Mathf.Cos(p[20]), (.45f * Mathf.Cos(p[22]) + .45f * Mathf.Cos(p[22] + p[25])) * Mathf.Cos(p[24])); if (o.y > 0) { at.y += o.y; hip -= o.y; /* the height of the jump goes into the place, not through the spring of the hips */ } p[0] = hip - (leg + .05f); me.pos = o.p; me.a = a0; Seat = at; Hang = true; pose = p; rate = u < 1 ? 26 : o.sp > 5 ? 30 : 18; return true;
        }
        /// feet in the stirrups and hands at the end of the reins, wherever the rider's hips are just now. rise: hips over the saddle, back: behind it
        static void Hold(float[] p, float tilt, float rise, float back)
        {
            float c = Mathf.Cos(tilt), s = Mathf.Sin(tilt), f = .206f * c - .511f * s + back, d = .511f * c + .206f * s + rise + .019f, knee = 2 * Mathf.Acos(Mathf.Clamp(Mathf.Sqrt(.0955f + f * f + d * d) / .9f, .35f, .985f)), w = Mathf.Asin(Mathf.Min(.9f, .309f / (.45f + .45f * Mathf.Cos(knee))));
            p[18] = p[22] = -Mathf.Atan2(f, d) - Mathf.Atan2(.45f * Mathf.Sin(knee), (.45f + .45f * Mathf.Cos(knee)) * Mathf.Cos(w)) - p[1]; p[21] = p[25] = knee; p[20] = -w; p[24] = w;
            // the arm: from the shoulder to a point before the pommel, seen from the chest that leans
            float C = p[1] + p[4], y = rise + .05f + .1f * Mathf.Cos(p[1]) + .306f * Mathf.Cos(C) + .037f * Mathf.Sin(C), z = -back + .1f * Mathf.Sin(p[1]) + .306f * Mathf.Sin(C) - .037f * Mathf.Cos(C); f = .27f * c + .15f * s - z; d = .15f * c - .27f * s - y; float tz = f * Mathf.Cos(C) - d * Mathf.Sin(C), ty = d * Mathf.Cos(C) + f * Mathf.Sin(C); const float tx = -.09f, U = .24f, L = .32f, o = .20f;
            float D = Mathf.Clamp(Mathf.Sqrt(tx * tx + ty * ty + tz * tz), .14f, .55f), e = Mathf.Acos(Mathf.Clamp((D * D - U * U - L * L) / (2 * U * L), -1, 1)), a = U + L * Mathf.Cos(e), b = L * Mathf.Sin(e), x = a * Mathf.Sin(o), v = a * Mathf.Cos(o), r = Mathf.Sqrt(v * v + b * b), to = Mathf.Acos(Mathf.Clamp(-ty / r, -1, 1)), turn = Mathf.Atan2(tx, tz) - Mathf.Atan2(x, r * Mathf.Sin(to));
            p[10] = p[14] = Mathf.Atan2(b, v) - to; p[11] = -turn; p[15] = turn; p[12] = -o; p[16] = o; p[13] = p[17] = -e;
        }
        static float E(float a, float b, float x) { x = Mathf.Clamp01((x - a) / (b - a)); return x * x * (3 - 2 * x); }
        /// where the figure hangs while it rides
        public static Vector3 Seat; public static bool Hang;

        // ---- every frame: the horse on its own, the ones for sale, the animals beside one ----
        class Stock { public Quad q; public Vector3 p; public float a; } static readonly List<Stock> yard = new List<Stock>(); class Friend { public Quad q; public string kind; public Vector3 p; public float a, sp, idle; public bool go; } static Friend pet; static bool made;
        public static void Tick(float dt)
        {
            var me = P; if (me == null) return; if (Game.Now != Mode.City) { if (H != null) Drop(); Away(); return; } lift = Mathf.Lerp(lift, Riding ? .85f : 0, 1 - Mathf.Exp(-4 * dt)); bool street = !Inside.On; if (H != null)
            {
                H.q.Show(street || Reins); if (!Reins)
                {
                    var o = H; o.t += dt; var to = me.pos - o.p; to.y = 0; float d = to.magnitude; if (o.st == St.Come) { float A = Mathf.Atan2(to.x, to.z); var side = new Vector3(Mathf.Cos(A), 0, -Mathf.Sin(A)); var goal = me.pos - side * .98f - o.p; goal.y = 0; float e = goal.magnitude; if (o.t < .4f) Step(o, A, 0, dt); else if (d < 1.45f || e < .45f || o.t > 12) { Step(o, null, 0, dt); if (o.sp < .2f) { o.st = St.Stay; o.t = 0; } } else Step(o, Mathf.Atan2(goal.x, goal.z), Mathf.Clamp(Mathf.Sqrt(10 * Mathf.Max(0, e - .3f)), 1.2f, o.t > 4 ? Canter : 8.4f), dt); }
                    else { Step(o, null, 0, dt); if (o.t > 14 && d > 6 && o.q != null) o.q.Set("graze"); if (d > 90) { Drop(); return; } }
                    if (H != null && street) { Draw(H, dt); foreach (float l in new[] { .62f, 0, -.62f }) { var v = me.pos - H.p - Dir(H.a) * l; v.y = 0; float m = v.magnitude; if (m < .72f && m > .01f && me.height < 1.2f && Folk.Sitting == null) me.pos += v / m * (.72f - m); } }
                }
            }
            if (H != null) SteedSpirit.Draw(H.q, H.s, H.sp, H.y, dt); Yard(dt, me, street); Pet(dt, me, street); TwoUp.Offer(me); /* TWO */
        }
        static void Away() { foreach (var y in yard) y.q.Destroy(); yard.Clear(); made = false; if (pet != null) { pet.q.Destroy(); pet = null; } }
        static void Yard(float dt, Hero me, bool street)
        {
            var door = Inside.DoorOf("Longstride Mounts"); if (door == null || !Quad.There("h0")) return; var c = door.Value; bool near = street && (me.pos - c).magnitude < 55; if (!near) { foreach (var y in yard) y.q.Show(false); return; }
            if (!made) { made = true; var o = Inside.WayOut("Longstride Mounts"); var s = new Vector3(o.z, 0, -o.x); for (int i = 0; i < 2; i++) { var p = c + o * 1.1f + s * (i == 0 ? 3.1f : -3.3f) + o * .3f; p.y = 0; Game.I.Keep(ref p); float a = Mathf.Atan2(o.x, o.z) + (i == 0 ? -1.15f : 1.25f); int coat = (DateTime.Now.DayOfYear * 3 + i * 2) % 7; yard.Add(new Stock { q = Make(new HorseS { coat = coat, cloth = 1 + (coat + i) % 5 }, i == 0), p = p, a = a }); } }
            foreach (var y in yard) { y.q.Show(true); var v = me.pos - y.p; v.y = 0; y.q.Tick(y.p, y.a, 0, dt); var f = Dir(y.a); foreach (float l in new[] { .62f, 0, -.62f }) { var z = me.pos - y.p - f * l; z.y = 0; float m = z.magnitude; if (m < .72f && m > .01f && !Riding) me.pos += z / m * (.72f - m); } }
        }
        static readonly Dictionary<string, string> Body = new Dictionary<string, string> { { "fawn", "q4" }, { "wolf", "q9" }, { "fox", "q8" }, { "bear", "q11" }, { "pig", "q0" } };
        /// the animal at his side, for those who play with him (PetsSeen.cs)
        public static bool PetNow(out string kind, out Vector3 p, out float a, out float size) { var o = pet; bool on = o != null && o.q.root.gameObject.activeSelf; kind = on ? o.kind : ""; p = on ? o.p : Vector3.zero; a = on ? o.a : 0; size = on ? o.q.size : 1; return on; }
        static void Pet(float dt, Hero me, bool street)
        {
            PetS s = null; foreach (var q in Bag.Me.pt) if (q.o > 0) s = q; string kind = s == null ? null : s.k == "fawn" && s.a >= 60 ? "q3" : s.k == "pig" && s.a >= 60 ? "q1" : Body.ContainsKey(s.k) ? Body[s.k] : null; if (kind == null || !Quad.There(kind)) { if (pet != null) { pet.q.Destroy(); pet = null; } return; }
            if (pet == null || pet.kind != kind) { if (pet != null) pet.q.Destroy(); pet = new Friend { kind = kind, q = new Quad(kind), p = me.pos - me.Fwd * 1.5f, a = me.a }; } float g = Mathf.Clamp01(s.a / 100f), k = kind == "q4" ? Mathf.Lerp(.8f, 1.15f, g / .6f) : kind == "q0" ? Mathf.Lerp(.95f, 1.4f, g / .6f) : kind == "q1" ? Mathf.Lerp(.70f, .95f, (g - .6f) / .4f) : kind == "q3" ? .86f : kind == "q9" ? Mathf.Lerp(.44f, .94f, g) : kind == "q8" ? Mathf.Lerp(.6f, 1.08f, g) : Mathf.Lerp(.34f, .78f, g); pet.q.size = SizeOf(kind) * k; pet.q.Show(street); if (!street) { pet.p = me.pos; return; }
            var o = pet; var w = me.pos - Dir(me.a + .55f) * 1.55f; var d = w - o.p; d.y = 0; float m = d.magnitude; if (m > 26) { o.p = w; m = 0; } o.go = o.go ? m > .35f : m > 1.15f; float v = o.go ? Mathf.Clamp(m * 2.6f, .7f, 13) : 0; o.sp = Mathf.Lerp(o.sp, v, 1 - Mathf.Exp(-7 * dt)); if (o.go) { float a = Mathf.Atan2(d.x, d.z); o.a += Mathf.DeltaAngle(o.a * Mathf.Rad2Deg, a * Mathf.Rad2Deg) * Mathf.Deg2Rad * (1 - Mathf.Exp(-8 * dt)); o.p += Dir(o.a) * Mathf.Min(m, o.sp * dt); o.idle = 0; led += Mathf.Min(m, o.sp * dt); if (led > 10) { led -= 10; Quests.Do("stroll", "", 10); } } else { o.idle += dt; if (o.idle < 3) { var l = me.pos - o.p; o.a += Mathf.DeltaAngle(o.a * Mathf.Rad2Deg, Mathf.Atan2(l.x, l.z) * Mathf.Rad2Deg) * Mathf.Deg2Rad * (1 - Mathf.Exp(-3 * dt)); } else if (o.idle > 5) o.q.Set(Mathf.Repeat(o.idle * .11f, 1) < .45f ? "graze" : "idle"); }
            var y = o.p; Game.I.Keep(ref y); o.p = new Vector3(y.x, Mathf.Lerp(o.p.y, y.y, 1 - Mathf.Exp(-12 * dt)), y.z); o.q.Tick(o.p, o.a, o.sp > .2f ? o.sp : 0, dt);
        }
        static readonly Dictionary<string, float> sizes = new Dictionary<string, float>(); static float SizeOf(string k) { float v; if (!sizes.TryGetValue(k, out v)) sizes[k] = v = Quad.SizeOf(k); return v; }
        // NET-STEED: for those who play with him (SteedSeen.cs). state 0 it comes or stands, 1 ridden, 2 he gets on, 3 he gets off
        public static bool Seen(out int state, out HorseS s, out Vector3 p, out float a, out float jump, out bool grazes) { var o = H; bool on = o != null && o.st != St.Flee && o.q != null; state = !on ? -1 : o.st == St.Ride ? 1 : o.st == St.On ? 2 : o.st == St.Off ? 3 : 0; s = on ? o.s : null; p = on ? o.p : Vector3.zero; a = on ? o.a : 0; jump = on ? o.jump : -1; grazes = on && o.st == St.Stay && o.t > 14; return on; }
        public static Quad MakeFor(int coat, int cloth, bool own) { return Make(own ? SteedSpirit.Lull : new HorseS { coat = coat, cloth = cloth }); } // NET-STEED
        public static void Reset() { H = null; yard.Clear(); made = false; pet = null; lift = 0; }
    }
}
