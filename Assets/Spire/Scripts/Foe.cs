// The enemies. Their blows, timings, tells and choices are those of the game (SpireData/foes.json).
using System.Collections.Generic;
using UnityEngine;

namespace SpireTest
{
    public class Foe
    {
        /* a boss's guard: twice the 100 it was (Dalton, 31 December) */ public const float Guard = 200; /* every enemy has twice the life it was given in the tables (Dalton, 1 January) */ public const float Life = 2; /* its level, 0: none to show */ public virtual int Lv { get { return Game.Now == Mode.Spire && !passive ? DB.FloorLevel(Fight.Floor) : 0; } } public KindD d; public string type; public Vector3 pos, vel; public float a, hp, max, r, t, cool, dur, po = Guard, slowUntil, slowBy, markUntil, markD = 1, openUntil, flash, clock, hover, tether;
        public string st = "spawn"; public BlowD atk, after; public Rig rig; public bool boss, rage, helper, shielded, gone, clone, passive; public float height, sink, sunk, tip; public int phase = 1;
        public float trickIn; public int trickN, phaseCalls; public bool guards; public float lastHp = -1;
        public float burnT, burnD, burnN, plagueUntil; public System.Action<float> onHurt;
        readonly Dictionary<string, float> ready = new Dictionary<string, float>(); Queue<string> chain; string lastPick = ""; float side, xPrev; int hitI, evI; Vector3 jumpFrom, jumpTo, move; bool warned, didRoar; int hurtSide;
        // out in the open: its name, how hard it hits for this hero, who pays, whether it is after him
        public string name; public float power = 1, reach = 1; public System.Action paid; public virtual bool Hunting { get { return false; } } protected Foe() { }
        public virtual void Remove() { gone = true; if (rig != null) rig.Destroy(); }
        protected Foe(string type, KindD shape, Vector3 at, string skin) { this.type = type; d = shape; pos = at; r = d.r; hp = max = d.hp; cool = 1; side = Random.value < .5f ? -1 : 1; rig = new Rig(type, d.s, 1, d.stand); if (!rig.WearBeast(skin)) rig.Wear(Geo.Body("body_gate_g")); }
        protected void Idle(float v, float dt) { Game.I.Keep(ref pos); rig.Flash(Color.white, 0); rig.Set(pos, a, v > .1f ? rig.Stride(d.stand, v / d.s, dt) : Breathe(), 12, dt); }
        public bool Alive { get { return st != "die" && !gone; } }
        public bool Hittable { get { return Alive && st != "spawn"; } }
        public Vector3 Chest { get { return pos + Vector3.up * 1.1f * d.s; } }

        public static bool NewLords = true;
        public Foe(string type, Vector3 at, int floor, float share = 1, bool clone = false)
        {
            this.type = type; this.clone = clone; d = DB.Kinds[type]; boss = type == "boss"; pos = at; r = d.r; hp = max = Mathf.Max(12, Mathf.Round(d.hp * DB.FloorHp[floor] * share * Life)); cool = Random.Range(.4f, 1.6f); side = Random.value < .5f ? -1 : 1; trickIn = boss ? 3.2f : Random.Range(3f, 6f);
            var to = Fight.P.pos - at; a = Mathf.Atan2(to.x, to.z);
            string k = boss || clone ? "b" : type == "grunt" ? "g" : type == "skirm" ? "s" : "c", theme = DB.Floors[floor - 1].theme;
            rig = new Rig(type, clone ? 1.5f : d.s, boss ? (floor > 1 ? 1.3f : 1.45f) : type == "grunt" ? 1.1f : 1, d.stand) { twin = d.twin > 0 };
            var body = Geo.Body("body_" + theme + "_" + k); if (!(NewLords && rig.WearBeast(k == "b" ? theme : theme + "_" + k)))
            {
                rig.Wear(body); if (d.twin > 0) foreach (var p in body) if (p.bone == 11) rig.Wear(new List<Part> { new Part { bone = 15, mesh = p.mesh } });
            }
            var c = DB.Floors[floor - 1].Col; Fx.Burst(at + Vector3.up, 24, c, 5, -3); Fx.Shock(at, 2.2f * d.s, c);
        }

        public virtual void Stun(float s)
        {
            if (!Hittable || boss && Fight.Served) return; NetFoes.Did(this, 1, s, 0); /* NET-FOES */
            if (boss) { po -= 9; if (po <= 0 && st != "stun") Break(); }
            else { st = "stun"; t = 0; dur = s; Drop(); }
        }
        public virtual void Slow(float by, float s) { NetFoes.Did(this, 2, by, s); /* NET-FOES */ by *= boss ? .5f : 1; slowBy = slowUntil > Fight.T ? Mathf.Max(slowBy, by) : by; slowUntil = Fight.T + s; }
        public void Burn(float perSecond, float s = 3) { burnD = perSecond; burnT = s; burnN = .5f; }
        public void Settle(float c) { Free(c); }
        void Drop() { atk = null; after = null; chain = null; }
        float kept; /// PART: a part of it broke off: it staggers, and its guard stays as worn as it was
        public void PartOff(float s) { if (!Hittable || st == "stun") return; kept = Mathf.Max(1, po); st = "stun"; t = 0; dur = s; Drop(); } // PART
        public virtual void Break() { st = "stun"; t = 0; dur = 4; kept = 0; /* PART */ Drop(); po = 0; Pops.Say(pos + Vector3.up * 3, "Guard broken", Pops.Good); Sfx.Play("metal"); Sfx.Play("boom", 1, .85f, pos); Fight.Shake(1); Fx.Shock(pos, 6, Fx.Gold); }
        public virtual void Parried(bool near)
        {
            NetFoes.Did(this, 3, near ? 1 : 0, 0); /* NET-FOES */
            if (near) openUntil = Fight.T + (boss ? 1.9f : 2.1f);
            if (boss) { po -= near ? 44 : 34; if (po <= 0) Break(); else { st = "rec"; t = 0; dur = near ? 1.9f : 1.1f; Drop(); } }
            else { st = "stun"; t = 0; dur = near ? 2.1f : 1.3f; Drop(); }
        }

        // a blow of the hero lands
        public virtual bool Hurt(float dmg, float yaw, float kb, float lift, bool big)
        {
            if (!Alive || st == "spawn") return false;
            if (st == "stun") dmg *= 1.6f; if (openUntil > Fight.T) dmg *= 1.35f; if (markUntil > Fight.T) dmg *= markD;
            dmg = NetFoes.Hit(this, Mathf.Max(1, Mathf.Round(dmg * Random.Range(.94f, 1.06f))), yaw, kb, lift, big); /* NET-FOES */ BossParts.Hit(this, dmg, yaw); /* PART */ hp -= dmg; flash = .13f; if (onHurt != null && !NetFoes.Remote) onHurt(dmg);
            Pops.Say(pos + Vector3.up * ((boss ? 2.9f * reach : 1.9f) + height), ((int)dmg).ToString(), big ? Pops.Big : Pops.Plain);
            var at = pos - new Vector3(Mathf.Sin(yaw), 0, Mathf.Cos(yaw)) * r * .7f + Vector3.up * ((boss ? 1.9f : 1.1f) + height);
            rig.Shove(yaw, boss ? .35f : big ? 1.25f : .55f); if (NetFoes.Remote) NetFoes.Soft(at); else /* NET-FOES */ { Fx.Hit(at, yaw, big, Fight.P != null ? Fight.P.col : Fx.White); Sfx.Hit(big, at, boss ? "boss" : type, hp <= 0); }
            var push = new Vector3(Mathf.Sin(yaw), 0, Mathf.Cos(yaw)) * kb;
            if (boss) { if (st != "stun" && !Fight.Served) { po -= dmg * .33f / Mathf.Max(1, max / (2375f * Life)); if (po <= 0) Break(); } }
            else if (!big && height <= .1f && st != "air") vel += push * .55f;
            else
            {
                vel = new Vector3(push.x, vel.y, push.z); a = yaw + Mathf.PI;
                if (lift > 4 || height > .1f) { vel.y = height > .1f && lift < 4 ? Mathf.Max(lift, 3.2f) : lift; st = "air"; t = 0; }
                else if (lift >= 2 && big) { vel.y = 4.5f; st = "air"; t = 0; }
                else if (st != "stun" || big) { st = "hurt"; t = 0; hurtSide ^= 1; dur = .6f; }
                Drop();
            }
            if (hp <= 0 && !NetFoes.Holds(this) /* NET-FOES */) Die(); return true;
        }
        public virtual void NetDie() { if (Alive) Die(); } public void NetGo(string blow, float at) { Go(blow); t = at; } // NET-FOES: the server lets it die; the leader's blow begins here too
        // thrown back by the last blow; then he lies there a while before the ground takes him
        Vector3 fall; const float Lies = 2.6f;
        void Die()
        {
            st = "die"; t = 0; Drop(); hp = 0; if (!boss && Fight.P != null) { fall = pos - Fight.P.pos; fall.y = 0; fall = fall.normalized * 3.4f; } if (boss) Game.lordAt = pos; Fight.Stop(.05f); if (!helper) Fight.Paid(this); if (Fight.Lock == this) Fight.Lock = null; Fx.Burst(Chest, boss ? 60 : 20, Fight.FloorCol, 5, -4, 1); if (boss) { Sfx.Play("boom", 1, .85f, pos); Fight.Shake(1); }
        }

        string[] Pick(float D)
        {
            float sum = 0; var L = d.pick; var W = new float[L.Length];
            for (int i = 0; i < L.Length; i++) { var e = L[i]; float until; ready.TryGetValue(e.m, out until); float w = D / reach < e.lo || D / reach > e.hi || e.ph > phase || until > clock ? 0 : e.w * (lastPick == e.m ? .3f : 1) * BossParts.Weight(this, e.m) /* PART */; sum += w; W[i] = sum; }
            if (sum <= 0) return null; float x = Random.value * sum; int k = 0; while (k < L.Length - 1 && x >= W[k]) k++;
            ready[L[k].m] = clock + L[k].cd * BossParts.Wait(this, L[k].m) /* PART */; lastPick = L[k].m; return L[k].m.Split('+');
        }
        void Go(string name) { atk = DB.Blows[name]; after = null; st = "wind"; t = 0; hitI = evI = 0; xPrev = 0; warned = false; }

        // Abel: a true taunt. While it lasts this enemy walks to, faces and strikes somebody else than the hero (WarlockPets3.cs)
        System.Func<Vector3?> lure; System.Action<float> lureHit; public float lureUntil; public void Taunt(System.Func<Vector3?> at, float s, System.Action<float> hit) { lure = at; lureHit = hit; lureUntil = Fight.T + s; }
        bool Lured { get { return lureUntil > Fight.T && lure != null && lure() != null; } } Vector3 Goal { get { return Lured ? lure().Value : Fight.P.pos; } }
        public virtual void Tick(float dt)
        {
            var P = Fight.P; Vector3 to = (Lured ? Goal : WaySkills.Goal(this, P.pos)) - pos; to.y = 0; float D = Mathf.Max(.01f, to.magnitude), A = Mathf.Atan2(to.x, to.z); if (Cave.Maze) { bool free; var g = Cave.Way(pos, Goal, out free); if (!free) { to = g - pos; to.y = 0; D = Mathf.Max(12, to.magnitude); if (to.sqrMagnitude > .01f) to = to.normalized * D; A = Mathf.Atan2(to.x, to.z); } } clock += dt; t += dt; flash -= dt; float slow = slowUntil > Fight.T ? 1 - slowBy : 1;
            if (burnT > 0) { burnT -= dt; burnN -= dt; if (burnN <= 0) { burnN = .5f; WarlockWays.Ember(this); Fight.Soft(() => Hurt(burnD * .5f * Hero.Hard, A + Mathf.PI, 0, 0, false)); if (!Alive) return; } }
            if (atk != null || st == "rec") t -= dt * (1 - slow);
            if (boss)
            {
                phase = hp < max * .5f ? 3 : hp < max * .75f ? 2 : 1;
                if (hp < max * .5f && !rage && Alive) { rage = true; po = Guard; Hud.Note((name ?? Fight.BossName) + " is enraged", 2); Sfx.Play("roar", 1, .9f, pos); Fight.Shake(1); Fx.Shock(pos, 7, Fx.Fire, .7f); st = "roar"; t = 0; Drop(); }
                if (st != "stun") po = Mathf.Min(Guard, po + 2.5f * dt);
            }
            float[] pose = d.stand; float rate = 16; bool leap = st == "wind" && atk != null && (atk.lp.Length > 0 || atk.sky > 0) || st == "swing" && atk != null && atk.sky > 0;
            pos += new Vector3(vel.x, 0, vel.z) * dt; float fr = Mathf.Exp(-(height > 0 ? 1.5f : 7) * dt); vel.x *= fr; vel.z *= fr;
            if (!leap && st != "spawn" && (height > 0 || vel.y > 0)) { vel.y -= 20 * dt; height += vel.y * dt; if (height <= 0) { height = 0; vel.y = 0; if (st == "air") { st = "down"; t = 0; Fx.Dust(pos, 9, 4); } } }

            switch (st)
            {
                case "spawn":
                    if (boss) { height = 9 * Mathf.Max(0, 1 - t * t * 4); if (height <= 0 && !warned) { warned = true; Fight.Shake(1); Sfx.Play("boom"); Fx.Dust(pos, 26, 9); Fx.Shock(pos, 5, Fight.FloorCol, .6f); } if (t > 2.1f && !didRoar) { didRoar = true; Sfx.Play("roar", 1, .9f, pos); Fx.Shock(pos, 6, Fight.FloorCol, .7f); Fight.Shake(.6f); } }
                    pose = Rig.Along(d.spawn.k, t, null); rate = 28; if (t > d.spawn.len) { height = 0; Free(cool); } break;
                case "roar": Face(A, 3, dt); pose = Rig.Along(DB.Foes.roar.k, t, null); rate = 26; if (t > DB.Foes.roar.len) Free(.25f); break;
                case "move": pose = NetFoes.Led(this) ? NetFoes.Step(this, dt) : /* NET-FOES */ Walk(to / D, D, A, dt * slow); break;
                case "hurt": pose = Rig.Along(d.hurt[hurtSide % d.hurt.Length].k, t, null); rate = 26; if (t > dur) Free(Mathf.Max(cool, .5f)); break;
                case "air": pose = Rig.Along(d.air.k, t, null); rate = 24; break;
                case "down": pose = Rig.Along(d.down.k, t, null); rate = 24; if (t > 1.15f) Free(.7f); break;
                case "stun": pose = Rig.Along(d.stun.k, d.stun.len > 0 ? t % d.stun.len : 0, null); rate = 12; if (Random.value < dt * 12) Fx.Burst(pos + Vector3.up * 1.9f * d.s, 1, Fx.Gold, 2, 2); if (t > dur) { Free(.5f); po = kept > 0 ? kept : Guard; kept = 0; /* PART */ } break;
                case "die": pose = Rig.Along(d.die.k, t, null); rate = 26; if (!boss) { pos += fall * dt; fall *= Mathf.Exp(-4.5f * dt); height = -Mathf.Max(0, t - d.die.len - Lies + .9f) * .55f * d.s; } if (t < d.die.len && Random.value < dt * (boss ? 90 : 14)) Fx.Burst(pos + Vector3.up * Random.Range(.1f, .8f) * d.s, 1, Fight.FloorCol, 1.5f, -5, 1); if (t > d.die.len + (boss ? .35f : Lies)) { gone = true; rig.Destroy(); return; } break;
                case "rec" when after == null: pose = Rig.Along(d.rc.k, t, null); rate = 20; if (t > dur) Free(boss ? .4f : Random.Range(.7f, 1.4f)); break;
                default: pose = Blow(P, to, D, A, dt); rate = st == "swing" ? 34 : st == "wind" ? 22 : 18; break;
            }
            float R = new Vector2(pos.x, pos.z).magnitude; if (Wild.On) Game.I.Keep(ref pos); else if (R > 13.9f) { pos.x *= 13.9f / R; pos.z *= 13.9f / R; }
            if (gone) return;
            float fl = Mathf.Clamp01(flash / .13f); if (fl > 0) rig.Flash(Color.white, fl * .7f); else if (openUntil > Fight.T) rig.Flash(Fx.Teal, .25f); else if (slow < 1) rig.Flash(Fx.Ice, .22f); else if (rage) rig.Flash(Fx.Fire, .12f + .06f * Mathf.Sin(clock * 9)); else rig.Flash(Color.white, 0);
            var jolt = flash > 0 ? Random.insideUnitSphere * .04f : Vector3.zero; sunk = Mathf.MoveTowards(sunk, sink, dt * 1.5f); sink = 0; rig.Set(new Vector3(pos.x + jolt.x, pos.y + height - sunk, pos.z + jolt.z), a, pose, rate, dt); if (tip > 0 && rig.root) { rig.root.rotation *= Quaternion.Euler(0, 0, 90 * tip); if (tip <= 1) rig.root.position += rig.root.up * -.9f * d.s * tip; }
        }
        void Free(float c) { st = "move"; t = 0; cool = c; Drop(); }
        void Face(float A, float k, float dt) { a += Mathf.DeltaAngle(a * Mathf.Rad2Deg, A * Mathf.Rad2Deg) * Mathf.Deg2Rad * (1 - Mathf.Exp(-k * dt)); }

        float[] Walk(Vector3 n, float D, float A, float dt)
        {
            Face(A, boss ? 5 : 7, dt); cool -= dt * (Fight.Floor > 4 ? 1 + .045f * (Fight.Floor - 1) : 1);
            float pref = type == "caster" ? 8 : boss ? 3.6f * reach : type == "skirm" ? 3.6f : 2.7f; if (passive) { hp = max; pref = 99; D = 99; } Vector3 go = Vector3.zero, across = new Vector3(n.z, 0, -n.x) * side;
            if (D > pref + .5f) go = n; else if (D < pref - 1.1f && !boss) go = -n; else if (!boss) go = across * .55f; else if (cool > .3f) go = across * .32f;
            if (Random.value < dt * .4f) side = -side; if (Fight.P.down) go = Vector3.zero;
            // they do not stand inside one another
            foreach (var o in Fight.Foes) if (o != this && o.Alive) { var q = pos - o.pos; q.y = 0; float m = q.magnitude, w = r + o.r + .35f; if (m < w && m > .01f) go += q / m * (w - m) * 1.5f; }
            move = Vector3.Lerp(move, go * d.sp * (rage ? 1.35f : 1) * .9f, 1 - Mathf.Exp(-(boss ? 5 : 9) * dt)); pos += move * dt; float v = move.magnitude;
            if (cool <= 0 && !Fight.P.down && !passive)
            {
                int busy = 0; foreach (var o in Fight.Foes) if (o.atk != null) busy++;
                if (boss || busy < (Fight.Wave > 2 ? 2 : 1.5f)) { var L = Pick(D); if (L != null) { chain = new Queue<string>(L); Go(chain.Dequeue()); } else cool = .1f; }
            }
            return v > .3f ? rig.Stride(d.stand, v / d.s, dt) : Breathe();
        }
        float[] Breathe() { var o = (float[])d.stand.Clone(); float b = Mathf.Sin(clock * (boss ? 1.7f : 2.4f)); o[4] += .025f * b; o[7] -= .015f * b; o[12] -= .02f * b; o[16] += .02f * b; o[0] -= .008f * (1 + b); return o; }

        // one track of time through a blow: 0-1 drawing back, 1-2 the blow, 2-3 standing easy again
        float[] Blow(Hero P, Vector3 to, float D, float A, float dt)
        {
            var B = atk ?? after; float w = B.w * (rage ? .85f : 1), rc = B.rc * (rage && B.tired == 0 ? .85f : 1);
            float x = st == "wind" ? t / w : st == "swing" ? 1 + t / B.a : 2 + t / rc;
            if (st == "wind" && x < (B.nt > 0 || B.lp.Length > 0 ? .6f : B.line > 0 ? .7f : .84f)) Face(A, boss ? 4 : 6, dt); if (B.tk > 0 && st == "swing") Face(A, B.tk, dt);
            for (int i = 0; i + 2 < B.st.Length; i += 3) { float g = (Rig.Smooth(B.st[i], B.st[i + 1], x) - Rig.Smooth(B.st[i], B.st[i + 1], xPrev)) * B.st[i + 2] * reach; if (g != 0 && !(g > 0 && B.line == 0 && D < r + .75f)) pos += new Vector3(Mathf.Sin(a), 0, Mathf.Cos(a)) * g; }
            if (B.lp.Length > 2)
            {
                float u = B.lp[0], v = B.lp[1]; if (x >= u && x < v) { if (xPrev < u) { jumpFrom = pos; jumpTo = Goal; } float q = (x - u) / (v - u); height = B.lp[2] * 4 * q * (1 - q); var way = jumpTo - jumpFrom; way.y = 0; float m = way.magnitude; if (B.lw == 0 || m > 3) pos = jumpFrom + way * (Mathf.Max(0, m - .7f) / Mathf.Max(m, .01f)) * (q * q * (3 - 2 * q)); }
                else if (height > 0 && x >= v) height = 0;
            }
            if (B.sky > 0)
            {
                if (xPrev < .25f && x >= .25f) { jumpFrom = pos; }
                height = x < .2f ? 0 : x < .42f ? 17 * Mathf.Sin((x - .2f) / .22f * Mathf.PI / 2) : x < .86f ? 17 : x < 1.02f ? 17 * (1 - Mathf.Pow((x - .86f) / .16f, 1.6f)) : 0;
                if (x > .3f && x < .72f) { jumpTo = Goal; } if (x > .3f && x < 1.05f) { pos = Vector3.Lerp(jumpFrom, jumpTo, Rig.Smooth(.3f, .72f, x)); float q = Mathf.Clamp01((x - .3f) / .7f); Fx.Ring(new Vector3(pos.x, pos.y + .07f, pos.z), 0, B.R * q, Fx.Fire, .15f, .5f, false); Fx.Ring(new Vector3(pos.x, pos.y + .08f, pos.z), B.R - .08f, B.R, Fx.Gold, .8f, .8f); }
            }
            if (B.line > 0 && st == "wind") { var f = new Vector3(Mathf.Sin(a), 0, Mathf.Cos(a)); var s = pos + Vector3.up * .07f; Fx.Flat(s, s + f * B.line * Mathf.Clamp01(x), .7f, Fx.Fire, .15f, .4f, false); }
            if (B.un > 0 && B.arc > 6 && st == "wind" && B.sky == 0) Fx.Ring(pos + Vector3.up * .07f, B.R * reach * Mathf.Clamp01(x) - .15f, B.R * reach * Mathf.Clamp01(x), Fx.Gold, 0, .5f);
            while (evI < B.ev.Length && x >= B.ev[evI].t) { Happen(B.ev[evI], P); evI++; }
            xPrev = x;
            if (st == "wind")
            {
                if (!warned && t > w - .28f) { warned = true; Fx.Flash(rig.Hand(boss ? 1.1f : .7f), boss ? 1.6f : .8f, B.un > 0 ? Fx.Gold : new Color(1, .35f, .3f)); Sfx.Play(B.un > 0 ? "warnun" : "warn", .9f, 1, pos); }
                if (t >= w) { t -= w; st = "swing"; hitI = 0; if (B.orb == 0) { Sfx.Play("whoosh", 1, boss ? .8f : 1, pos); if (B.sky == 0 && B.lp.Length == 0) Fx.Sweep(pos + Vector3.up * 1.1f * d.s, a, B.R * Mathf.Min(reach, 1.2f) * .9f, Mathf.Min(B.arc, 5.5f), .2f, B.un > 0 ? Fx.Gold : Fx.Fire, .25f); } }
            }
            else if (st == "swing")
            {
                bool end = false; System.Func<bool> hit = () => { if (Lured) { if (D - .8f < B.R * reach) { hitI = 99; lureHit(B.dmg * Mathf.Min(2, power) * (rage ? 1.15f : 1)); } return false; } if (D - .35f < B.R * reach && P.height < (B.lw > 0 ? .6f : boss ? 3.5f : 1.6f) && Mathf.Abs(Mathf.DeltaAngle(a * Mathf.Rad2Deg, A * Mathf.Rad2Deg)) * Mathf.Deg2Rad < B.arc / 2 + .12f) { hitI = 99; return P.TakeHit(B.dmg * power * (rage ? 1.15f : 1), pos, B.un > 0, this, B.big > 0) == 2; } return false; };
                if (B.line > 0) { if (hitI < 99 && hit()) end = true; }
                else for (int i = 0; i < B.h.Length && !end; i++) if (t >= B.h[i] * B.a && t - dt < B.h[i] * B.a + 1e-5f) { hitI = 0; if (hit()) end = true; }
                if (!end && st == "swing" && t >= B.a)
                {
                    if (chain != null && chain.Count > 0 && D < DB.Blows[chain.Peek()].R + DB.Blows[chain.Peek()].rx + 2.6f) { var n = chain.Dequeue(); Go(n); }
                    else { after = B; atk = null; st = "rec"; t = 0; }
                }
            }
            else if (st == "rec") { if (type == "skirm" && t > rc * .45f && t - dt <= rc * .45f && D < 2.6f) vel = new Vector3(-Mathf.Sin(a) * 7, vel.y, -Mathf.Cos(a) * 7); if (t > rc) Free(boss ? Random.Range(.35f, .9f) * (rage ? .85f : 1) : Random.Range(.7f, 2)); }
            return Rig.Along(B.k, x, null);
        }

        void Happen(EvD e, Hero P)
        {
            var f = new Vector3(Mathf.Sin(a), 0, Mathf.Cos(a));
            switch (e.k)
            {
                case "dst": Fx.Dust(pos, (int)Mathf.Max(4, e.a), 5); break;
                case "quk": case "crk": Sfx.Play("boom", .9f, 1, pos); Fight.Shake(.6f); Fx.Shock(pos + f * (atk != null && atk.arc > 6 ? 0 : 2.6f), Mathf.Max(2, e.a), Fx.Gold); Fx.Dust(pos + f * 2, 12, 6); break;
                case "thud": Sfx.Play("big", .6f); break; case "wsh": Sfx.Play("whoosh", 1, 1, pos); break; case "chg": Fx.Burst(rig.Hand(.8f), 10, Fight.FloorCol, 1.5f, -2); break;
                case "orb": { var G = Goal; float g = Mathf.Atan2(G.x - pos.x, G.z - pos.z) + e.a; Fight.Orbs.Add(new Orb { p = rig.Hand(.8f), v = new Vector3(Mathf.Sin(g), 0, Mathf.Cos(g)) * 9, dmg = (atk != null ? atk.dmg : 10) * power, from = this, c = Fight.FloorCol }); Sfx.Play("hex", .8f, 1, pos); } break;
                case "rune": Hazard.Circle(Goal, 1.45f, Mathf.Max(.5f, e.a), 11, false); break;
                case "rift": { var G = Goal; float A = Mathf.Atan2(G.x - pos.x, G.z - pos.z); int n = phase > 2 ? 5 : 3; for (int i = 0; i < n; i++) Hazard.Line(pos, A + (i - (n - 1) / 2f) * .55f, .75f, 9); } break;
                case "wave": Hazard.Wave(pos, 6.4f, 10, .12f); break; case "paw": Fx.Dust(pos, 5); break;
            }
        }
    }
    public class Orb { public Vector3 p, v; public float t, dmg; public Foe from; public Color c; public bool back; }
}
