// Duels and the free for all: the round arena with its stands, sparring partners who fight by the rules of a hero, rounds, stakes, and how it all went.
// A partner has a hero's body, blows and health. Levels, points and gear do not count in here: both sides are even.
using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using UnityEngine;

namespace SpireTest
{
    public class Duelist : Foe
    {
        public readonly ClassD c; public readonly bool fem; public readonly Look look; public float wit = 1, dead; public int won, lost; public readonly Way way; readonly Color col; readonly Trail trail = new Trail();
        // somebody real: his own game says how he stands and what a blow did to him
        public NetPeer peer; bool strokeOn; public float told;
        void Real(float dt)
        {
            t += dt; flash -= dt; told += dt; var s = peer.At(NetRoom.Now); if (s == null) return; var to = new Vector3(s.x, 0, s.z); pos = (to - pos).magnitude > 4 ? to : Vector3.Lerp(pos, to, 1 - Mathf.Exp(-30 * dt)); height = Mathf.Max(0, s.y); a = s.yaw; if (Duel.Phase == "fight" || Duel.Free) hp = s.hp; if (Duel.Free) { bool dn = (s.flags & 8) != 0; if (dn && st != "die") { st = "die"; t = 0; if (Fight.Lock == this) Fight.Lock = null; } else if (!dn && st == "die") { st = "move"; Fx.Shock(pos, 2.2f, col); } }
            float fl = Mathf.Clamp01(flash / .13f); rig.Flash(Color.white, fl * .6f); rig.Air = (s.flags & 1) != 0; rig.Busy = (s.flags & 2) != 0; if (strokeOn) { Vector3 e0, e1; rig.Edge(0, out e0, out e1); trail.Put(e0, e1); if (Fight.T > told2) strokeOn = false; } rig.Dashing((s.flags & 2) != 0, pos, peer.last.yaw); if ((s.flags & 24) != 0) rig.Halt(); rig.Steps = (s.flags & 3) == 0 && s.speed > .3f; rig.Ready = stroke == null && (s.flags & 27) == 0 && s.speed <= .3f && rig.Rests(s.pose); rig.Set(new Vector3(pos.x, height, pos.z), a, s.pose, 40, dt); if (stroke != null && st != "die") { float g = Fight.T - strokeAt; if (g < stroke.d * .97f && (s.flags & 16) == 0) { rig.Blow = stroke.id; rig.BlowT = g; rig.Up = height; } else stroke = null; } rig.After(dt, st != "die");
        }
        MoveD stroke; float strokeAt; float told2; public void Stroke(string n) { MoveD m; if (!DB.Moves.TryGetValue(n, out m)) return; stroke = m; strokeAt = Fight.T; foreach (var h in m.hits) { var H = h; Fight.Later(h.t, () => { bool big = H.flag.Contains("big"); Fx.Sweep(pos + Vector3.up * (1.05f + height), a, H.R, Mathf.Min(H.arc, 5.9f), .3f, col, big ? .32f : .2f); Sfx.Play("whoosh", .7f, big ? .85f : 1, pos); }); } if (m.hits.Length > 0) { strokeOn = true; told2 = Fight.T + m.hits[m.hits.Length - 1].t + .08f; } }
        MoveD mv; float mt; int mi; float[] from; Vector3 walk; float side_ = 1, hurtT, stunT, dashT, dashA, idle, block, inv, healAt, shot; int step, chain_; bool fwd; Vector3 throwAt; int hurtN; float hurtAt;
        public override bool Hunting { get { return true; } }
        public Duelist(ClassD c, bool fem, Look look, string name, Vector3 at)
        {
            this.c = c; this.fem = fem; this.look = look; this.name = name; type = "grunt"; d = new KindD { s = 1, r = .42f, hp = 100, sp = 5, stand = c.stance }; pos = at; r = d.r; hp = max = 100; st = "move"; cool = 1; paid = () => { }; col = Crimson.Of(c.id, 0);
            rig = new Rig("duelist", 1, 1, c.stance); { int n = MD.Wear(c.id).sets.Length; int k = Math.Abs(name.GetHashCode()) % n; rig.Outfit = Suit.Set(c.id, k); } if (!rig.WearHero(c.id, fem, look)) { Color k; ColorUtility.TryParseHtmlString(c.color, out k); rig.WearPlain(k, look.skin); } way = rig.way != null && rig.way.ok ? rig.way : null; Array.Copy(way != null ? way.ready : c.stance, rig.cur, 29); rig.WearArms(Geo.Body("arm_" + c.id)); if (c.id == "shield" || c.id == "warlock" || c.id == "archer") rig.freeLeft = true; rig.Armed(true); trail.c = col; trail.element = Crimson.ElementOf(c.id, 0); if (trail.element == 6 || trail.element == 8) trail.life = .20f; Fx.Trails.Add(trail); side_ = UnityEngine.Random.value < .5f ? -1 : 1;
        }
        public override void Remove() { Fx.Trails.Remove(trail); base.Remove(); }
        public void Fresh(Vector3 at, float yaw) { pos = at; a = yaw; hp = 100; st = "move"; mv = null; hurtT = stunT = dashT = block = height = dead = burnT = 0; slowUntil = markUntil = openUntil = 0; vel = walk = Vector3.zero; cool = UnityEngine.Random.Range(.5f, 1.1f); step = chain_ = hurtN = 0; healAt = 0; rig.Still(); Fx.Burst(at + Vector3.up, 24, col, 4, -3); Fx.Shock(at, 2.2f, col); }
        static float Turn(float a, float b) { return Mathf.DeltaAngle(a * Mathf.Rad2Deg, b * Mathf.Rad2Deg) * Mathf.Deg2Rad; }
        void Swing(string n) { mv = DB.Moves[n]; mt = 0; mi = 0; shot = 0; from = (float[])rig.cur.Clone(); if (mv.heavy > 0) { Fx.Flash(rig.Hand(.7f), .8f, Fx.Gold); Sfx.Play("warn", .8f, 1, pos); } }

        public override void Stun(float s) { if (!Hittable || Duel.Hold) return; if (peer != null) { Duel.Tell(peer, "t|" + Mathf.RoundToInt(Mathf.Min(1.6f, s) * 100)); return; } stunT = Mathf.Max(stunT, Mathf.Min(1.1f, s * .7f)); mv = null; }
        public override void Break() { Stun(1); }
        public override void Slow(float by, float s) { if (peer != null) Duel.Tell(peer, "w|" + Mathf.RoundToInt(by * 100)); else base.Slow(by, s); }
        public override void Parried(bool near) { if (peer != null) { Duel.Tell(peer, "p|" + (near ? 1 : 0)); Duel.Mine.parried++; Duel.Cheer(.5f); return; } stunT = near ? 1.35f : .8f; openUntil = Fight.T + (near ? 1.3f : .8f); mv = null; Duel.Mine.parried++; Duel.Cheer(.5f); }
        public override bool Hurt(float dmg, float yaw, float kb, float lift, bool big)
        {
            if (!Alive || Duel.Hold || inv > 0 && dmg < 500) return false; var at = pos - new Vector3(Mathf.Sin(yaw), 0, Mathf.Cos(yaw)) * .3f + Vector3.up * (1.1f + height); bool faces = Mathf.Abs(Turn(a, yaw + Mathf.PI)) < 1.5f;
            if (peer != null) { if (dmg > 400) return false; dmg = Mathf.Max(1, Mathf.Round(dmg * Duel.Share * UnityEngine.Random.Range(.94f, 1.06f))); Duel.Tell(peer, "h|" + Mathf.RoundToInt(dmg) + "|" + Mathf.RoundToInt(yaw * 100) + "|" + Mathf.RoundToInt(kb * 10) + "|" + Mathf.RoundToInt(lift * 10) + "|" + (big ? 1 : 0)); flash = .13f; Duel.Mine.Land(dmg, big); Fx.Hit(at, yaw, big, Fight.P.col); Sfx.Hit(big, at, type, false); Pops.Say(pos + Vector3.up * (1.9f + height), ((int)dmg).ToString(), big ? Pops.Big : Pops.Plain); return true; }
            if (block > 0 && faces && !big && dmg < 500) { Sfx.Play("block", .9f, 1, pos); Fx.Toward(at, yaw + Mathf.PI, 12, Fx.Gold); Pops.Say(pos + Vector3.up * 2, "Blocked", Pops.Block); vel += new Vector3(Mathf.Sin(yaw), 0, Mathf.Cos(yaw)) * 2; return false; }
            if (stunT > 0) dmg *= 1.4f; if (openUntil > Fight.T) dmg *= 1.3f; if (markUntil > Fight.T) dmg *= markD; dmg = Mathf.Max(1, Mathf.Round(dmg * Duel.Share * UnityEngine.Random.Range(.94f, 1.06f))); hp -= dmg; flash = .13f; Duel.Mine.Land(dmg, big);
            Pops.Say(pos + Vector3.up * (1.9f + height), ((int)dmg).ToString(), big ? Pops.Big : Pops.Plain); Fx.Hit(at, yaw, big, Fight.P != null ? Fight.P.col : Fx.White); rig.Shove(yaw, big ? 1.25f : .6f); rig.Squint(.3f); Sfx.Hit(big, at, type, hp <= 0); if (big) Duel.Cheer(.35f);
            // the fifth blow in a row frees whoever takes them
            hurtN = Fight.T < hurtAt + 1.5f ? hurtN + 1 : 1; hurtAt = Fight.T; if (hurtN >= 6) { hurtN = 0; inv = 1; Pops.Say(pos + Vector3.up * 2.2f, "Breaks out", Pops.Bad); vel = new Vector3(Mathf.Sin(yaw), 0, Mathf.Cos(yaw)) * 9; mv = null; hurtT = 0; Fx.Shock(pos, 2, Fx.White); }
            else { var push = new Vector3(Mathf.Sin(yaw), 0, Mathf.Cos(yaw)) * kb; if (big || height > .1f) { vel = push * .9f; mv = null; hurtT = .5f; block = 0; if (lift >= 2 || height > .1f) { vel.y = height > .1f && lift < 4 ? Mathf.Max(lift, 3) : Mathf.Min(6.5f, Mathf.Max(lift, 3.4f)); st = "air"; t = 0; } } else { vel += push * .5f; if (mv != null && mv.heavy == 0 && mt < .12f) { mv = null; hurtT = .22f; } else if (mv == null) hurtT = Mathf.Max(hurtT, .2f); } }
            if (hp <= 0) { hp = 0; st = "die"; t = 0; mv = null; dead = 0; if (Fight.Lock == this) Fight.Lock = null; Duel.Fallen(this); } return true;
        }

        // whom it goes for: the hero, or in the free for all whoever stands nearest
        Duelist prey; float choose; Vector3 Goal(out bool down) { choose -= Time.deltaTime; if (Duel.Free && choose <= 0) { choose = UnityEngine.Random.Range(2f, 4f); prey = null; float b = Fight.P.down ? 1e9f : (Fight.P.pos - pos).magnitude; foreach (var f in Fight.Foes) { var q = f as Duelist; if (q != null && q != this && q.Alive && (q.pos - pos).magnitude < b) { b = (q.pos - pos).magnitude; prey = q; } } } if (prey != null && prey.Alive) { down = false; return prey.pos; } prey = null; down = Fight.P.down; return Fight.P.pos; }
        void Reach(float dmg, bool big, Vector3 to) { if (prey != null) { prey.Struck(this, dmg, big); return; } var P = Fight.P; if (P.height > 1.9f) return; float was = P.hp; int q = P.TakeHit(dmg * Duel.Share * 1.1f * Hero.Hard, pos, false, this, big); if (P.hp < was) { Duel.Theirs.Land(was - P.hp, big); Duel.Last = this; } if (q == 2) mv = null; }
        // blows between two partners
        void Struck(Duelist by, float dmg, bool big) { if (!Alive || inv > 0) return; float yaw = Mathf.Atan2(pos.x - by.pos.x, pos.z - by.pos.z); if (block > 0 && !big) { Sfx.Play("block", .5f, 1, pos); return; } dmg = Mathf.Max(1, Mathf.Round(dmg * Duel.Share * Hero.Hard)); hp -= dmg; flash = .13f; Fx.Hit(pos + Vector3.up * 1.1f, yaw, big, by.col); Sfx.Hit(big, pos, type, hp <= 0); vel += new Vector3(Mathf.Sin(yaw), 0, Mathf.Cos(yaw)) * (big ? 6 : 2); if (big) { mv = null; hurtT = .4f; } if (hp <= 0) { hp = 0; st = "die"; t = dead = 0; mv = null; by.won++; Duel.Fallen(this, by); } }

        public override void Tick(float dt)
        {
            if (peer != null) { Real(dt); return; } t += dt; idle += dt; flash -= dt; inv -= dt; float slow = slowUntil > Fight.T ? 1 - slowBy : 1; bool down; var goal = Goal(out down); var to = goal - pos; to.y = 0; float D = Mathf.Max(.01f, to.magnitude), A = Mathf.Atan2(to.x, to.z); var n = to / D; var P = Fight.P; bool far = c.far > 0; float[] pose = way != null ? way.Stand(idle) : c.stance; float rate = 12;
            if (burnT > 0 && Alive) { burnT -= dt; burnN -= dt; if (burnN <= 0) { burnN = .5f; Hurt(burnD * .5f * Hero.Hard, A + Mathf.PI, 0, 0, false); } }
            pos += new Vector3(vel.x, 0, vel.z) * dt; float fr = Mathf.Exp(-(height > 0 ? 1.5f : 7) * dt); vel.x *= fr; vel.z *= fr; if (height > 0 || vel.y > 0) { vel.y -= 20 * dt; height += vel.y * dt; if (height <= 0) { height = 0; vel.y = 0; if (st == "air") { st = "down"; t = 0; Fx.Dust(pos, 9, 4); } } }
            var G = DB.Kinds["grunt"]; bool cutting = false;
            if (st == "die") { dead += dt; pose = Rig.Along(G.down.k, Mathf.Min(t, .5f), null); rate = 14; }
            else if (st == "air") { pose = Rig.Along(G.air.k, t, null); rate = 20; }
            else if (st == "down") { pose = Rig.Along(G.down.k, t, null); rate = 20; inv = Mathf.Max(inv, .1f); if (t > 1) { st = "move"; cool = .3f; } }
            else if (stunT > 0) { stunT -= dt; pose = Rig.Along(G.stun.k, G.stun.len > 0 ? idle % G.stun.len : 0, null); rate = 12; if (UnityEngine.Random.value < dt * 12) Fx.Bits(pos + Vector3.up * 1.9f, 1, Fx.Gold, 1.5f, 2, .5f, .04f); }
            else if (hurtT > 0) { hurtT -= dt; pose = DB.Foes.hurt0; rate = 26; }
            else if (dashT > 0) { dashT -= dt; inv = Mathf.Max(inv, .05f); pos += new Vector3(Mathf.Sin(dashA), 0, Mathf.Cos(dashA)) * 14 * Mathf.Lerp(.55f, 1.15f, dashT / .3f) * dt; if (way != null) pose = way.Dash(1 - dashT / .3f, fwd); rate = 32; if (dashT <= 0) cool = Mathf.Min(cool, .2f); if (UnityEngine.Random.value < dt * 20) Fx.Shade(rig, col, .3f); }
            else if (mv != null) pose = Moving(dt * slow, D, A, n, goal, ref rate, ref cutting);
            else
            {
                a += Turn(a, A) * (1 - Mathf.Exp(-9 * dt)); cool -= dt * wit * slow; block -= dt; Vector3 go = Vector3.zero, across = new Vector3(n.z, 0, -n.x) * side_; float near = far ? 6 : 1.5f, best = far ? 9.5f : 2.5f;
                if (!Duel.Hold && !down)
                {
                    if (D > best) go = n; else if (D < near) go = -n * .7f; else go = across * .45f; if (UnityEngine.Random.value < dt * .6f) side_ = -side_; if (go == n && far) go = (n + across * .35f).normalized;
                    foreach (var o in Fight.Foes) if (o != this && o.Alive) { var q = pos - o.pos; q.y = 0; float m = q.magnitude; if (m < 1.2f && m > .01f) go += q / m * (1.2f - m); }
                    // it sees a blow coming: out of the way, or behind the shield
                    bool threat = prey == null && P.Striking && P.t < .22f && D < (P.c.far > 0 ? 12 : 3.6f); if (threat && block <= 0 && UnityEngine.Random.value < dt * 3.2f * wit) { if (c.block > 0 && UnityEngine.Random.value < .65f) block = UnityEngine.Random.Range(.4f, .9f); else Dash(UnityEngine.Random.value < .55f ? A + Mathf.PI * .5f * side_ : A + Mathf.PI); }
                    if (block <= 0 && D > best + 5 && !far && UnityEngine.Random.value < dt * .7f) Dash(A);
                    if (cool <= 0 && block <= 0 && D < (far ? 13.5f : 3.4f)) { bool heal = c.id == "healer" && hp < 55 && Fight.T > healAt; if (heal) { healAt = Fight.T + 10; hp = Mathf.Min(100, hp + 16); Pops.Say(pos + Vector3.up * 2.1f, "+16", Pops.Bad); Fx.Burst(pos + Vector3.up * .5f, 14, new Color(.7f, 1, .6f), 2, -3, .9f); Sfx.Play("heal", .5f, 1, pos); } if (chain_ == 0 && UnityEngine.Random.value < .24f) Swing(c.launch); else { Swing(c.chain[step++ % c.chain.Length]); if (chain_ == 0) chain_ = UnityEngine.Random.Range(1, 4); } }
                }
                float v = 5 * c.sp * (block > 0 ? .4f : 1) * slow * Mathf.Lerp(.85f, 1.05f, wit - .5f); walk = Vector3.Lerp(walk, go * v, 1 - Mathf.Exp(-10 * dt)); pos += walk * dt; float s = walk.magnitude;
                rig.Steps = s > .3f; rig.Side = true; if (s > .25f && way != null) { float back = Vector3.Dot(walk, new Vector3(Mathf.Sin(a), 0, Mathf.Cos(a))) < -.3f * s ? -1 : 1; rig.phase += s * dt * way.Cadence(s) * 1.10f / Mathf.Max(.7f, rig.legs) * back; pose = way.Run(rig.phase, s, false); if (s < 1.1f) pose = Rig.Mix(way.Stand(idle), pose, s / 1.1f); rate = Mathf.Lerp(16, 46, s / 5); } else if (s > .25f) { pose = rig.Stride(c.stance, s, dt, c.runA, c.runB); rate = 20; }
                if (block > 0) { pose = (float[])pose.Clone(); pose[14] = -1.35f; pose[15] = -.35f; pose[16] = .1f; pose[17] = -1.15f; pose[4] += .1f; }
            }
            Duel.Fit(ref pos); float fl = Mathf.Clamp01(flash / .13f); if (fl > 0) rig.Flash(Color.white, fl * .6f); else if (openUntil > Fight.T) rig.Flash(Fx.Teal, .25f); else if (slow < 1) rig.Flash(Fx.Ice, .2f); else rig.Flash(Color.white, 0);
            if (cutting && !far) { Vector3 e0, e1; rig.Edge(0, out e0, out e1); trail.heavy = mv != null && mv.heavy > 0; trail.Put(e0, e1); }
            rig.Air = height > .02f; rig.Busy = mv != null || dashT > 0 || hurtT > 0; if (hurtT > 0 || stunT > 0 || st != "move") rig.Halt(); rig.Set(new Vector3(pos.x, pos.y + height, pos.z), a, pose, rate, dt); if (mv != null && hurtT <= 0 && dashT <= 0 && stunT <= 0 && st == "move") { rig.Blow = mv.id; rig.BlowT = mt; rig.Up = height; } else rig.Ready = mv == null && hurtT <= 0 && dashT <= 0 && stunT <= 0 && block <= 0 && st == "move" && height <= .02f && !rig.Steps; rig.After(dt, st != "die");
        }
        void Dash(float yaw) { dashA = yaw; dashT = .3f; fwd = Mathf.Abs(Turn(a, yaw)) < 1.2f; rig.Dodge(fwd ? 0 : Turn(a, yaw)); if (fwd) a = yaw; Sfx.Play("dodge", .5f, 1, pos); Fx.Dust(pos); }
        float[] Moving(float dt, float D, float A, Vector3 n, Vector3 goal, ref float rate, ref bool cutting)
        {
            float t0 = mt; mt += dt * Mathf.Lerp(.78f, .96f, wit - .5f); rate = 34; if (mt < .14f) a += Turn(a, A) * (1 - Mathf.Exp(-12 * dt)); if (mv.mv.Length > 2 && mt > mv.mv[0] && mt < mv.mv[1] && D > 1.2f) pos += new Vector3(Mathf.Sin(a), 0, Mathf.Cos(a)) * mv.mv[2] * dt * .8f; if (mv.hits.Length > 0) { cutting = mt > mv.hits[0].t - .1f && mt < mv.hits[mv.hits.Length - 1].t + .075f; }
            while (mi < mv.hits.Length && mt >= mv.hits[mi].t) { var h = mv.hits[mi++]; bool big = h.flag.Contains("big"); Sfx.Play("whoosh", .7f, big ? .85f : 1, pos); Fx.Sweep(pos + Vector3.up * 1.05f, a, h.R, Mathf.Min(h.arc, 5.9f), mi % 2 > 0 ? .3f : -.3f, col, big ? .32f : .2f); if (D - .4f < h.R && Mathf.Abs(Turn(a, A)) < h.arc / 2 + .1f) { Reach(h.dmg, big, n); if (mv == null) return rig.cur; } }
            // what is thrown instead of struck
            if (mv.hits.Length == 0 && shot == 0 && mt > mv.d * .42f) { shot = 1; int k = mv.heavy > 0 ? 3 : 1; for (int i = 0; i < k; i++) Duel.Throw(this, prey, rig.Hand(.5f), A + (i - (k - 1) / 2f) * .24f, k > 1 ? 9 : 13, col); Sfx.Play(c.id == "archer" ? "whoosh" : "cast", .7f, 1, pos); }
            var p = Rig.Along(mv.k, mt, from); if (mv.spin.Length > 2) { p = (float[])p.Clone(); p[2] += -mv.spin[2] * Rig.Smooth(mv.spin[0], mv.spin[1], mt); if (mt >= mv.spin[1]) p[2] += mv.spin[2]; }
            if (mt >= (chain_ > 1 ? mv.c : mv.d * .85f)) { bool more = --chain_ > 0; mv = null; cool = more ? .03f : UnityEngine.Random.Range(.35f, far_ ? 1.0f : .9f) / Mathf.Max(.6f, wit); if (!more) chain_ = 0; } return p;
        }
        public void Dart(Duelist by, float dmg) { Struck(by, dmg, false); }
        bool far_ { get { return c.far > 0; } }
    }

    public static class Duel
    {
        public class Tally { public float dmg; public int hits, big, parried, run, best; float at; public void Land(float d, bool b) { dmg += d; hits++; if (b) big++; run = Fight.T < at + 1.6f ? run + 1 : 1; at = Fight.T; best = Mathf.Max(best, run); } }
        class Dart { public Vector3 p; public float a, t, dmg; public Duelist by, at; public Color c; } static readonly List<Dart> darts = new List<Dart>();
        public const float R = 26, Share = .42f; static readonly float[] Posts = { -6.2f, 10.74f, .95f, -12.4f, 0, 1.15f, -6.2f, -10.74f, .95f, 6.2f, -10.74f, 1.15f, 12.4f, 0, .95f, 6.2f, 10.74f, 1.15f, 20, 0, 1.6f, -20, 0, 1.6f };
        public static bool On, Free; public static Tally Mine = new Tally(), Theirs = new Tally(); public static string Phase = ""; public static float T, Clock, UpIn; public static int[] Won = new int[2]; public static Duelist Other; public static Duelist Last; public static int Stake, Kills, Falls, Gained; public static float Wit = 1; public static string Class = ""; public static readonly List<KeyValuePair<float, string>> Feed = new List<KeyValuePair<float, string>>(); static int said; static float wild; static GameObject place; static readonly Transform[] rows = new Transform[8]; static float calm;
        // nobody moves while the count runs, or when it is over
        public static bool Hold { get { return On && (Phase == "count" || Phase == "end"); } }
        static readonly string[] Names = { "Aldric", "Maren", "Sable", "Corvin", "Ysolde", "Bram", "Tamsin", "Oren", "Petra", "Linus", "Wilna", "Joss" };
        public static void Reset() { Rival = null; asked = -1; On = Free = false; place = null; Other = Last = null; darts.Clear(); Feed.Clear(); Phase = ""; }

        // ---- the ground ----
        static void Ground()
        {
            if (place) return; place = new GameObject("Dueling ground"); var t = Resources.Load<TextAsset>("SpireData/duel"); if (t) { byte[] raw; using (var o = new MemoryStream()) { using (var g = new GZipStream(new MemoryStream(t.bytes), CompressionMode.Decompress)) g.CopyTo(o); raw = o.ToArray(); } var a = new GameObject("Arena"); a.transform.SetParent(place.transform, false); a.AddComponent<MeshFilter>().sharedMesh = Geo.From(raw, "duel"); a.AddComponent<MeshRenderer>().sharedMaterial = Mats.World; Resources.UnloadAsset(t); }
            // the people in the stands: eight pieces that jump each in its own time
            var Rn = new System.Random(6); string[] cloth = { "#b8505a", "#3f7f95", "#d9a441", "#6a8f55", "#7a5f9c", "#c9805a", "#4d5f8a", "#e2d6bd" }, skin = { "#f2cba8", "#dba67f", "#b67a55", "#8a5a3e" }, hair = { "#3a2a2a", "#6b4630", "#c99a55", "#a9522f", "#2b2f45", "#d8d2c8" }; var C = new Wild.Clay[8]; for (int i = 0; i < 8; i++) C[i] = new Wild.Clay(); Func<float> r01 = () => (float)Rn.NextDouble();
            foreach (var q in new[] { new Vector3(30.2f, 1.75f, 92), new Vector3(33.9f, 3.9f, 104), new Vector3(37.4f, 6.2f, 116) }) for (int i = 0; i < (int)q.z; i++)
                {
                    float g = (i + .5f + (r01() - .5f) * .3f) / q.z * Mathf.PI * 2; float e = Mathf.Repeat(g - Mathf.PI / 8, Mathf.PI / 4); if (Mathf.Min(e, Mathf.PI / 4 - e) * q.x < 1.5f || r01() < .14f) continue; float rr = q.x + (r01() - .5f) * .5f, s = .92f + r01() * .16f; var M = Matrix4x4.TRS(new Vector3(Mathf.Sin(g) * rr, q.y, Mathf.Cos(g) * rr), Quaternion.Euler(0, g * Mathf.Rad2Deg + 180 + (r01() - .5f) * 24, 0), Vector3.one * s); var c = C[Rn.Next(8)]; string co = cloth[Rn.Next(8)], sk = skin[Rn.Next(4)], ha = hair[Rn.Next(6)], lo = cloth[Rn.Next(8)]; bool up = r01() < .3f;
                    c.Turn(new[] { .16f, 0, .19f, .35f, .15f, .78f }, 7, M, "#4a3f52", lo); c.Turn(new[] { .16f, .74f, .20f, .95f, .235f, 1.24f, .16f, 1.38f, .06f, 1.43f }, 8, M, co, co); c.Ball(M.MultiplyPoint3x4(new Vector3(0, 1.56f, .01f)), new Vector3(.108f, .13f, .115f) * s, sk, sk, 0, 1, 8); var B = M * Matrix4x4.TRS(new Vector3(0, 1.6f, -.025f), Quaternion.Euler(-14, 0, 0), new Vector3(.128f, .135f, .13f)); c.Turn(new[] { .98f, -.35f, 1.02f, .1f, .8f, .62f, .4f, .92f, .001f, 1 }, 8, B, ha, ha); if (r01() < .5f) c.Turn(new[] { .7f, -1.6f, .95f, -.9f, .9f, -.2f }, 7, B * Matrix4x4.Translate(new Vector3(0, 0, -.25f)), ha, ha);
                    foreach (int k in new[] { -1, 1 }) { var arm = M * Matrix4x4.TRS(new Vector3(.24f * k, 1.29f, 0), up ? Quaternion.Euler(-18, 0, -k * (16 + 20 * r01())) : Quaternion.Euler(150, 0, -k * 14), Vector3.one); c.Turn(new[] { .062f, 0, .055f, .3f, .042f, .5f }, 6, arm, co, co); c.Ball(arm.MultiplyPoint3x4(new Vector3(0, .55f, 0)), Vector3.one * .055f, sk, sk, 0, 1, 6); if (up && k > 0 && r01() < .35f) { var F = arm * Matrix4x4.Translate(new Vector3(0, .55f, 0)); string fl = r01() < .5f ? "#c9523a" : "#2f6fa8"; c.Turn(new[] { .012f, 0, .012f, .8f }, 5, F, "#7a5138"); c.Turn(new[] { .001f, .45f, .16f, .5f, .16f, .78f, .001f, .8f }, 4, F * Matrix4x4.TRS(new Vector3(.17f, 0, 0), Quaternion.identity, new Vector3(1, 1, .1f)), fl); } }
                }
            for (int i = 0; i < 8; i++) { if (C[i].P.Count == 0) continue; var g = new GameObject("Crowd " + i); g.transform.SetParent(place.transform, false); var m = C[i].Made("crowd"); g.AddComponent<MeshFilter>().sharedMesh = m; g.AddComponent<MeshRenderer>().sharedMaterial = Mats.World; rows[i] = g.transform; }
        }
        public static void Fit(ref Vector3 p) { p.y = 0; for (int i = 0; i < Posts.Length; i += 3) { float dx = p.x - Posts[i], dz = p.z - Posts[i + 1], w = Posts[i + 2] + .4f, m = Mathf.Sqrt(dx * dx + dz * dz); if (m < w && m > .001f) { p.x = Posts[i] + dx / m * w; p.z = Posts[i + 1] + dz / m * w; } } float r = Mathf.Sqrt(p.x * p.x + p.z * p.z); if (r > R) { p.x *= R / r; p.z *= R / r; } }
        /// how far back the camera may go before a pillar or the wall
        public static float See(Vector3 at, Vector3 back) { for (int i = 1; i <= 14; i++) { var q = at + back * (i / 14f); if (new Vector2(q.x, q.z).magnitude > 27.6f && q.y < 2.4f) return (i - 1) / 14f; for (int j = 0; j < 18; j += 6) { float dx = q.x - Posts[j], dz = q.z - Posts[j + 1]; if (dx * dx + dz * dz < 1.35f * 1.35f) return (i - 1) / 14f; } } return 1; }
        public static void Cheer(float k) { if (k > wild + .25f) Sfx.Play("crowd", Mathf.Clamp01(.35f + k * .6f), UnityEngine.Random.Range(.92f, 1.06f)); wild = Mathf.Max(wild, k); }

        // ---- beginning and end ----
        static Look Dressed(ClassD c, bool fem) { var L = Looks.Fresh(c.id, fem).Copy(); L.skin = Looks.Hex(Looks.Skins[UnityEngine.Random.Range(0, 7)]); L.hair = L.tip = Looks.Hex(Looks.Hairs[UnityEngine.Random.Range(0, 9)]); L.eye = Looks.Hex(Looks.Eyes[UnityEngine.Random.Range(0, 6)]); L.eyes = UnityEngine.Random.Range(0, 4); L.brows = UnityEngine.Random.Range(0, 4); L.height = UnityEngine.Random.Range(-.5f, .5f); return L; }
        static Duelist Partner(string cls, Vector3 at, List<string> taken = null) { var c = Array.Find(DB.Classes, q => q.id == cls) ?? DB.Classes[UnityEngine.Random.Range(0, DB.Classes.Length)]; bool f = UnityEngine.Random.value < .5f; string n; do n = Names[UnityEngine.Random.Range(0, Names.Length)]; while (taken != null && taken.Contains(n)); if (taken != null) taken.Add(n); return new Duelist(c, f, Dressed(c, f), n, at) { wit = Wit }; }
        static void Enter(bool free)
        {
            On = true; Free = free; Ground(); place.SetActive(true); Mine = new Tally(); Theirs = new Tally(); darts.Clear(); Feed.Clear(); Clock = 0; Kills = Falls = Gained = 0; Won[0] = Won[1] = 0; Last = null; wild = 0; Fight.Active = true; Fight.Floor = 1; Fight.Wave = 0; Cheer(.6f);
        }
        /// JERRY: somebody in particular to spar with (JerryPage.cs)
        public static Func<Vector3, Duelist> Guest;
        /// cls: whom to fight, "" for anybody. wit: .6 gentle, 1 even, 1.45 a master. stake: marks each side puts down
        public static void Spar(string cls, float wit, int stake) { Class = cls; Wit = wit; stake = Mathf.Min(stake, Bag.Me.m); Rival = null; Game.I.ToDuel(); Stake = stake; if (stake > 0) { Bag.Me.m -= stake; Bag.Save(); } Enter(false); Other = Guest != null ? Guest(new Vector3(0, 0, 15.5f)) : Partner(cls, new Vector3(0, 0, 15.5f)); Fight.Foes.Add(Other); Round(); }
        public static void Brawl() { Rival = null; Stake = 0; Wit = 1; Game.I.ToDuel(); Enter(true); Partners(); company = 1; Phase = "fight"; Drop(); Hud.Note("Free for all", 1.8f); Say("Four fighters are waiting"); }
        public static int Side = 1; static void Round() { if (Rival == null) Side = 1; Phase = "count"; T = 3.4f; said = 9; Fight.P.Fresh(new Vector3(0, 0, -15.5f * Side), Side > 0 ? 0 : Mathf.PI); Cam.Yaw = Side > 0 ? 0 : Mathf.PI; Cam.Pitch = .16f; Other.Fresh(new Vector3(0, 0, 15.5f * Side), Side > 0 ? Mathf.PI : 0); Fight.Shots.Clear(); Fight.Zones.Clear(); darts.Clear(); Fight.Lock = null; }
        // a clear place by the wall, as far from everybody as there is
        static void Drop() { float b = 0, bd = -1; for (int i = 0; i < 12; i++) { float g = UnityEngine.Random.value * 6.283f, d = 99; var q = new Vector3(Mathf.Sin(g), 0, Mathf.Cos(g)) * 21; foreach (var f in Fight.Foes) if (f.Alive) d = Mathf.Min(d, (f.pos - q).magnitude); if (d > bd) { bd = d; b = g; } } var P = Fight.P; P.Fresh(new Vector3(Mathf.Sin(b), 0, Mathf.Cos(b)) * 21, b + Mathf.PI); P.inv = 2; Cam.Yaw = b + Mathf.PI; Fx.Shock(P.pos, 2.4f, Fx.Teal); }
        public static void Again() { if (Free) { Brawl(); return; } if (Rival != null) { AgainMe = true; Tell(Rival, "r"); Both(); return; } int s = Mathf.Min(Stake, Bag.Me.m); Stake = s; if (s > 0) { Bag.Me.m -= s; Bag.Save(); } Mine = new Tally(); Theirs = new Tally(); Won[0] = Won[1] = 0; Gained = 0; Clock = 0; Menus.Open(Win.None); Round(); }
        /// whoever walks out in the middle leaves the stake behind
        public static void Leave() { if (!On) return; if (Rival != null) Tell(Rival, "x"); Rival = null; On = false; Phase = ""; Other = null; Stake = 0; darts.Clear(); if (place) place.SetActive(false); }
        // ---- somebody real ----
        public static NetPeer Rival; static MoveD saidMove; public static bool AgainMe, AgainHim; static int asked = -1, askedStake; static float askedAt;
        public static void Tell(NetPeer p, string s) { var r = NetPlay.Live; if (r != null) { r.Tell(p.id, s); SeenWords.Spent(); /* NET-WORDS: a duel goes first, but counts */ } }
        public static void Ask(NetPeer p, int stake) { if (stake > Bag.Me.m) { Menus.Say("You do not have that much"); return; } asked = p.id; askedStake = stake; askedAt = Time.unscaledTime; Tell(p, "q|" + stake); Menus.Say("You asked " + p.name + " for a duel"); }
        static bool Open_ { get { return Game.Now == Mode.City && !On; } }
        public static void Told(NetPeer p, string m)
        {
            var q = m.Split('|'); int v; Func<int, int, int, int> n = (i, lo, hi) => i < q.Length && int.TryParse(q[i], out v) ? Mathf.Clamp(v, lo, hi) : 0; bool his = On && Rival != null && Rival.id == p.id; Duelist f = null; if (On) foreach (var o in Fight.Foes) { var d = o as Duelist; if (d != null && d.peer == p) f = d; }
            switch (q[0])
            {
                case "q": { int s = n(1, 0, 500); if (!Open_ || s > Bag.Me.m) { Tell(p, "n"); return; } Menus.Question(p.name + " wants to duel", s > 0 ? "Best of three, for " + s + " marks each" : "Best of three, for the honour", () => { if (!Open_) return; Tell(p, "y|" + s); Begin(p, s, -1); }, () => Tell(p, "n")); break; }
                case "y": if (asked == p.id && Open_ && Time.unscaledTime - askedAt < 60) { asked = -1; Begin(p, askedStake, 1); } else Tell(p, "x"); break;
                case "n": if (asked == p.id) { asked = -1; Menus.Say(p.name + " said not now"); } break;
                case "x": if (his) Gone(p); break;
                case "k": if (his && Phase == "fight") { Other.hp = 0; Other.st = "die"; Won[0]++; Cheer(1); Fx.Shock(Other.pos, 4, Fx.Gold, .6f); Sfx.Play("boom", .7f, 1, Other.pos); Over(); } break;
                case "r": if (his) { AgainHim = true; Both(); } break;
                case "m": if (f != null && q.Length > 1) f.Stroke(q[1]); break;
                case "f": if (Free && f != null) { f.lost++; Cheer(1); Fx.Shock(f.pos, 4, Fx.Gold, .6f); if (n(1, 0, 1) == 1) { Kills++; Fight.P.Heal(25); Hud.Note("Defeated " + f.name, 1.4f); Say(Menus.Name + " defeats " + f.name); } else Say(f.name + " falls"); } break;
                case "h": if (f != null && (Free || Phase == "fight") && !Fight.P.down) { var P = Fight.P; float yaw = n(2, -700, 700) / 100f, was = P.hp; bool big = n(5, 0, 1) == 1; int r = P.TakeHit(n(1, 1, 60), P.pos - new Vector3(Mathf.Sin(yaw), 0, Mathf.Cos(yaw)) * 2, false, f, big); if (P.hp < was) { Theirs.Land(was - P.hp, big); Last = f; if (big && n(4, 0, 90) >= 20 && !P.down) P.Jump(Mathf.Min(6.5f, n(4, 0, 90) / 8f)); } } break;
                case "p": if (f != null && !Fight.P.down) { var P = Fight.P; P.move = null; P.hurt = Mathf.Max(P.hurt, n(1, 0, 1) == 1 ? 1.15f : .65f); Pops.Say(P.pos + Vector3.up * 2, "Parried", Pops.Bad); Sfx.Play("parry"); Fx.Shock(f.pos, 2.4f, Fx.Teal, .3f); } break;
                case "t": if (f != null && !Fight.P.down && Fight.P.inv <= 0) { Fight.P.hurt = Mathf.Max(Fight.P.hurt, Mathf.Min(.85f, n(1, 0, 200) / 100f * .55f)); Fight.P.move = null; } break;
                case "w": if (f != null) Fight.P.Slow(n(1, 0, 60) / 100f, 2); break;
            }
        }
        static Duelist Real(NetPeer p, Vector3 at) { var c = Array.Find(DB.Classes, q => q.id == p.cls) ?? DB.Classes[0]; return new Duelist(c, p.fem, NetPlay.Unpack(p.look, c.id, p.fem), p.name, at) { peer = p }; }
        static void Begin(NetPeer p, int stake, int side) { Game.Next = () => { Menus.Open(Win.None); Wit = 1; stake = Mathf.Min(stake, Bag.Me.m); Game.I.ToDuel(); Side = side; Stake = stake; if (stake > 0) { Bag.Me.m -= stake; Bag.Save(); } Enter(false); Rival = p; saidMove = null; Other = Real(p, new Vector3(0, 0, 15.5f * side)); Fight.Foes.Add(Other); Round(); }; }
        static void Both() { if (!AgainMe || !AgainHim) return; AgainMe = AgainHim = false; int s = Mathf.Min(Stake, Bag.Me.m); if (s > 0) { Bag.Me.m -= s; Bag.Save(); } Mine = new Tally(); Theirs = new Tally(); Won[0] = Won[1] = 0; Gained = 0; Clock = 0; Menus.Open(Win.None); Round(); }
        /// he went away: whoever stays has won, if the fight had begun
        public static void Gone(NetPeer p) { if (!On || Free || Rival == null || Rival.id != p.id) return; Menus.Say(p.name + " left"); if (Phase != "end") { Won[0] = 2; Rival = null; End(); } else Rival = null; }
        // in the free for all: whoever is really there. Partners stay only while nobody else is
        static float company; static void Company(float dt)
        {
            company -= dt; if (company > 0) return; company = .4f; var r = NetPlay.Live; int real = 0; if (r != null) foreach (var p in r.Peers.Values) if (p.last != null && p.last.place == 12) { real++; bool have = false; foreach (var f in Fight.Foes) if (((Duelist)f).peer == p) have = true; if (!have && real < 8) { Fight.Foes.Add(Real(p, new Vector3(p.last.x, 0, p.last.z))); Say(p.name + " joins"); } }
            for (int i = Fight.Foes.Count - 1; i >= 0; i--) { var f = (Duelist)Fight.Foes[i]; if (f.peer != null && (r == null || !r.Peers.ContainsKey(f.peer.id) || f.peer.last.place != 12)) { Say(f.name + " leaves"); f.Remove(); Fight.Foes.RemoveAt(i); } else if (f.peer == null && real > 0) { f.Remove(); Fight.Foes.RemoveAt(i); } } if (real == 0 && Fight.Foes.Count == 0) Partners();
            if (Fight.P.move != saidMove) { saidMove = Fight.P.move; if (saidMove != null) foreach (var f in Fight.Foes) if (((Duelist)f).peer != null) Tell(((Duelist)f).peer, "m|" + saidMove.id); }
        }
        static void Partners() { var taken = new List<string>(); for (int i = 0; i < 4; i++) { float g = (i + .5f) * Mathf.PI / 2; var q = Partner("", new Vector3(Mathf.Sin(g) * 17, 0, Mathf.Cos(g) * 17), taken); q.wit = UnityEngine.Random.Range(.65f, 1.05f); q.Fresh(q.pos, g + Mathf.PI); Fight.Foes.Add(q); } }
        static void Say(string s) { Feed.Add(new KeyValuePair<float, string>(Fight.T, s)); if (Feed.Count > 5) Feed.RemoveAt(0); }

        // ---- someone falls ----
        public static void Fallen(Duelist f, Duelist by = null)
        {
            Cheer(1); Fx.Shock(f.pos, 4, Fx.Gold, .6f); Sfx.Play("boom", .7f, 1, f.pos); if (Free) { f.lost++; if (by == null) { Kills++; Fight.P.Heal(25); Hud.Note("Defeated " + f.name, 1.4f); Say(Menus.Name + " defeats " + f.name); } else Say(by.name + " defeats " + f.name); return; } if (Phase == "fight") { Won[0]++; Over(); }
        }
        public static bool Fell() { if (!On) return false; Cheer(1); if (Rival != null) Tell(Rival, "k"); if (Free) { foreach (var f in Fight.Foes) { var q = f as Duelist; if (q != null && q.peer != null) Tell(q.peer, "f|" + (Last == q ? 1 : 0)); } Falls++; UpIn = 3; if (Last != null) { Last.won++; Hud.Note(Last.name + " defeats you", 1.8f); Say(Last.name + " defeats " + Menus.Name); } else Hud.Note("You fall", 1.8f); Last = null; return true; } if (Phase == "fight") { Won[1]++; Over(); } return true; }
        static void Over() { bool a = Fight.P.down, b = !Other.Alive; Phase = "over"; T = 2.6f; Hud.Note(a && b ? "Both are down" : a ? "You are down" : "Knockout", 2); Fight.Stop(.12f); Fight.Shake(.7f); }
        static void End()
        {
            Phase = "end"; bool w = Won[0] > Won[1]; AgainMe = AgainHim = false; if (w) { Gained = Mathf.RoundToInt(Stake * (1 + (Rival != null ? 1 : Wit < .8f ? .5f : Wit > 1.2f ? 1.5f : 1))); if (Gained > 0) { Bag.Me.m += Gained; Bag.Save(); } if (Menus.On && !In.Robot) Quests.Do("win"); Sfx.Play("level"); Cheer(1.2f); } Menus.Open(Win.Duel);
        }

        // ---- every frame ----
        public static void Tick(float dt)
        {
            if (!On) return; var P = Fight.P; T -= dt; if (Phase == "fight") Clock += dt; wild = Mathf.MoveTowards(wild, 0, dt * .28f); calm += dt; for (int i = 0; i < 8; i++) if (rows[i]) { float k = Mathf.Clamp01(wild * 1.2f - i % 3 * .12f), h = Mathf.Abs(Mathf.Sin(calm * (5.2f + i * .37f) + i * 1.9f)) * .32f * k + Mathf.Sin(calm * (1.1f + i * .13f) + i) * .015f; rows[i].localPosition = new Vector3(0, h, 0); } if (UnityEngine.Random.value < dt * .05f) Cheer(.4f);
            Darts(dt);
            if (Free)
            {
                Company(dt); foreach (var f in Fight.Foes) { var q = f as Duelist; if (q != null && q.peer == null && q.st == "die" && q.dead > 2.6f) { float g = UnityEngine.Random.value * 6.283f; q.Fresh(new Vector3(Mathf.Sin(g), 0, Mathf.Cos(g)) * 18, g + Mathf.PI); } }
                if (P.down) { UpIn -= dt; if (UpIn <= 0) Drop(); } return;
            }
            if (Rival != null) { if (Fight.P.move != saidMove) { saidMove = Fight.P.move; if (saidMove != null) Tell(Rival, "m|" + saidMove.id); } if (Other != null && NetRoom.Now - Rival.heard > 9000 && Phase != "end") { Gone(Rival); return; } }
            if (Phase == "count") { int n = Mathf.CeilToInt(T - .4f); if (n != said) { said = n; if (n > 0) { Hud.Note(n.ToString(), .9f); Sfx.Play("tick", .8f); } else { Phase = "fight"; Hud.Note("Fight", .9f); Sfx.Play("metal", .8f); Cheer(.7f); } } }
            else if (Phase == "over") { P.inv = .2f; if (T <= 0) { if (Won[0] >= 2 || Won[1] >= 2) End(); else Round(); } }
        }
        public static void Throw(Duelist by, Duelist at, Vector3 p, float a, float dmg, Color c) { darts.Add(new Dart { p = p, a = a, dmg = dmg, by = by, at = at, c = c }); }
        static void Darts(float dt)
        {
            for (int i = darts.Count - 1; i >= 0; i--)
            {
                var s = darts[i]; s.t += dt; var P = Fight.P; var goal = s.at != null ? s.at.pos : P.pos; float w = Mathf.DeltaAngle(s.a * Mathf.Rad2Deg, Mathf.Atan2(goal.x - s.p.x, goal.z - s.p.z) * Mathf.Rad2Deg) * Mathf.Deg2Rad; if (s.t < .35f) s.a += Mathf.Clamp(w, -1.3f * dt, 1.3f * dt); var f = new Vector3(Mathf.Sin(s.a), 0, Mathf.Cos(s.a)); s.p += f * 17 * dt; s.p.y = Mathf.Lerp(s.p.y, 1.15f, 5 * dt); Fx.Strip(s.p, s.p - f * .9f, .1f, .02f, s.c, .95f, 0); Fx.Dot(s.p, .3f, s.c, .8f); Fx.Dot(s.p, .12f, Fx.White, 1); bool end = s.t > 1.5f || new Vector2(s.p.x, s.p.z).magnitude > 27.5f; for (int j = 0; j < 18 && !end; j += 3) { float dx = s.p.x - Posts[j], dz = s.p.z - Posts[j + 1]; end = dx * dx + dz * dz < Posts[j + 2] * Posts[j + 2]; }
                if (!end && s.at != null) { if (s.at.Alive && (s.at.Chest - s.p).magnitude < .8f) { s.at.Dart(s.by, s.dmg); end = true; } }
                else if (!end && !P.down && (P.Chest - s.p).magnitude < .75f) { float was = P.hp; int q = P.TakeHit(s.dmg * Share * 1.1f * Hero.Hard, s.p - f * .1f, false, null, false); if (q == 2) { P.Shoot(new Shot { p = s.p, a = Mathf.Atan2(s.by.pos.x - s.p.x, s.by.pos.z - s.p.z), sp = 22, dmg = s.dmg * 2, tg = s.by, home = true, turn = 9, c = Fx.Teal }); end = true; } else if (q == 1) end = true; if (P.hp < was) { Theirs.Land(was - P.hp, false); Last = s.by; } }
                if (end) { Fx.Burst(s.p, 6, s.c, 3); darts.RemoveAt(i); }
            }
        }
    }
}
