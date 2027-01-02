// The hero: moving, dodging, parrying, basic chains, energy and stamina, levels.
using System;
using System.Collections.Generic;
using UnityEngine;

namespace SpireTest
{
    public class Hero
    {
        // what a level gives by itself. It was .06 for both while there was no gear yet (Dalton, 1 January: too much)
        public const float DamagePerLevel = .03f, ArmourPerLevel = .035f;
        public ClassD c; public bool female; public Rig rig; public Vector3 pos, velocity, push; public float a, height, vy, hp = 100, energy = 100, stamina = 100, speed; public bool down; public bool peace = true, drawn; public static bool Stroll;
        public int level = 1, xp; public readonly int[] own = new int[40]; public readonly int[] slots = new int[10]; public readonly float[] ready = new float[40]; public float classReady;
        // the way that is walked: 0 the first tree, 1 and 2 the others. Every way keeps its own points and its own keys
        public ClassD kin; public int path; readonly int[][] owns = new int[3][], keys = new int[3][]; public float turn, rebornHp = 40;
        /// the colour and the element of his way (Crimson.cs)
        public string MoveName { get { return moveName; } }
        public void Tint() { col = Crimson.Of(c.id, path); element = Crimson.ElementOf(c.id, path); foreach (var q in cut) { q.c = col; q.element = element; q.life = element == 6 || element == 8 ? .20f : .34f; } }
        static int[] Eleven(int[] a) { var b = new int[11]; Array.Copy(a, b, 11); return b; }
        public bool Walk(int i)
        {
            if (road != null || i == path || !Ways.Ready(kin.id, i)) return false; // TREE: with the big tree there is no way to choose
            owns[path] = Eleven(own); keys[path] = (int[])slots.Clone(); path = i; c = Ways.Class(kin, i); Tint(); for (int k = 0; k < own.Length; k++) own[k] = owns[i] != null && k < 11 ? owns[i][k] : owns[i] == null && k < 3 ? 0 : -1; for (int k = 0; k < 10; k++) slots[k] = keys[i] != null ? keys[i][k] : k < 3 ? k : -1;
            move = null; cast = null; events = new List<KeyValuePair<float, Action>>(); buffered = null; bufT = 0; Array.Clear(ready, 0, ready.Length); buffs.Clear(); ward = shield = shieldT = counterT = evadeT = regenT = rebirthT = awake = 0; WaySkills.Clear(); return true;
        }
        // ---- TREE: with the big tree own, slots and c.skills are what he has learned there (DevTree.cs). The old numbers stay as they were read and are only written again, for older versions of the game ----
        string road; int oldPath; int[][] oldOwn, oldKeys; public bool Treed { get { return road != null; } } public int OldPath { get { return road != null ? oldPath : path; } }
        /// the old numbers of a way. False: he has never played it
        public bool Old(int w, out int[] o, out int[] k) { if (road != null) { o = oldOwn[w]; k = oldKeys[w]; } else { o = w == path ? Eleven(own) : owns[w]; k = w == path ? (int[])slots.Clone() : keys[w]; } return o != null; }
        public bool Walked { get { int[] o, k; return Old(1, out o, out k) || Old(2, out o, out k); } }
        /// called once, by DevTree.Take
        public void Carry() { if (road != null) return; var o = new int[3][]; var k = new int[3][]; for (int w = 0; w < 3; w++) Old(w, out o[w], out k[w]); string r = Road(); int p = path; if (path > 0) Walk(0); oldOwn = o; oldKeys = k; oldPath = p; road = r; }
        // the other two ways in one line for the save, and back: way|points|keys|points|keys
        public string Road() { if (road != null) return road; /* TREE */ var b = new System.Text.StringBuilder(path.ToString()); for (int i = 1; i < 3; i++) { var o = i == path ? Eleven(own) : owns[i]; var k = i == path ? slots : keys[i]; b.Append('|').Append(o == null ? "" : string.Join(",", Array.ConvertAll(o, v => v.ToString()))).Append('|').Append(k == null ? "" : string.Join(",", Array.ConvertAll(k, v => v.ToString()))); } return b.ToString(); }
        public int[] First(bool points) { if (road != null) return points ? oldOwn[0] : oldKeys[0]; /* TREE */ return path == 0 ? points ? own : slots : (points ? owns[0] : keys[0]) ?? (points ? new[] { 0, 0, 0, -1, -1, -1, -1, -1, -1, -1, -1 } : new[] { 0, 1, 2, -1, -1, -1, -1, -1, -1, -1 }); }
        public void Road(string s)
        {
            var q = (s ?? "").Split('|'); if (q.Length != 5) return; for (int i = 1; i < 3; i++) { int n = Ways.Ready(kin.id, i) ? Ways.Class(kin, i).skills.Length : 0; var o = q[i * 2 - 1].Split(','); var k = q[i * 2].Split(','); if (o.Length != 11 || k.Length != 10 || n == 0) continue; var O = new int[11]; var K = new int[10]; for (int j = 0; j < 11; j++) { int v; O[j] = j < n && int.TryParse(o[j], out v) ? Mathf.Clamp(v, j < 3 ? 0 : -1, 7) : -1; } for (int j = 0; j < 10; j++) { int v; K[j] = int.TryParse(k[j], out v) && v >= 0 && v < n && O[v] >= 0 && Array.IndexOf(K, v, 0, j) < 0 ? v : -1; } owns[i] = O; keys[i] = K; }
            int w; if (int.TryParse(q[0], out w) && w > 0 && w < 3) Walk(w);
        }
        // own[i]: -1 not learned, otherwise the upgrades taken, one bit each
        public MoveD move; public float t; Cast cast; List<KeyValuePair<float, Action>> events = new List<KeyValuePair<float, Action>>(); int hitI; string moveName = ""; float[] from; public Foe target; bool startedAir;
        public float dash, dashA, inv, parry, guard, parryWait, hurt, slowUntil, slowBy, rest, chainT; public int chain, airN; public bool winded, blocking, perfect, warding; /* the shield, up until Q is pressed again or an ability is used: the action style */ public float blockT, hint;
        public float ward, shield, shieldT, counterT, evadeT, regenT, rebirthT, wick, awake, oath; public Action<Foe> counter, evaded; public int faith, bark; public float barkT; public readonly List<Buff> buffs = new List<Buff>();
        string buffered; int bufferedSkill; float bufT, pull; float idle; public float combo, comboT; public int comboN, bestCombo;
        public Way way; public Color col; public int element; readonly Trail[] cut = { new Trail(), new Trail() }; float shade; bool forward, ranJump, leapt; /* the second leap (DoubleJump.cs) */ public bool Leapt { get { return leapt; } } float[] Stance { get { return way != null ? way.ready : c.stance; } }
        public Vector3 Fwd { get { return new Vector3(Mathf.Sin(a), 0, Mathf.Cos(a)); } }
        public bool Dashing { get { return dash > 0; } } public bool Striking { get { return move != null; } } public bool InSkill { get { return move != null && cast != null; } }
        // for Dev mode: held in the air, and kept where one can walk
        public void Hover() { vy = 0; if (move == null) speed = 0; }
        public Vector3 Inside(Vector3 p) { if (Game.Now == Mode.City) { Game.I.Keep(ref p); return p; } float y = p.y; if (Game.Now == Mode.Duel) { Duel.Fit(ref p); p.y = y; return p; } p.y = 0; if (p.magnitude > 15.5f) p = p.normalized * 15.5f; p.y = y; return p; }
        // up again, with everything ready: the next round of a duel
        /// until then he does not blink white though nothing can hurt him: a scene, or the loading screen that has just gone
        public static float Calmly = -1; public void Fresh(Vector3 at, float yaw) { pos = at; a = yaw; hp = 100; energy = c.res == "drunk" ? 40 : 100; stamina = 100; down = winded = blocking = warding = false; hurt = dash = inv = guard = parry = parryWait = height = vy = speed = 0; velocity = push = Vector3.zero; move = null; cast = null; buffered = null; bufT = chainT = 0; chain = comboN = 0; buffs.Clear(); ward = shield = shieldT = counterT = evadeT = regenT = rebirthT = awake = slowUntil = 0; bark = faith = 0; Array.Clear(ready, 0, ready.Length); classReady = 0; peace = false; rig.Armed(true); rig.Still(); }
        /// what the upgrades make of the skill in use, also between its blows (GraceInk.cs)
        public float CastR { get { return cast != null ? cast.R : 1; } } public float CastL { get { return cast != null ? cast.L : 1; } } public int CastN { get { return cast != null ? cast.num : 0; } } public bool CastX { get { return cast != null && cast.x; } }
        public Vector3 Front(float d) { return pos + Fwd * d; }
        public Vector3 Chest { get { return pos + Vector3.up * (1.1f + height + TwoUp.High /* TWO: nought on foot */); } }
        /// what is written of own: as many places as every saved hero has. Behind them lies only what is tried out
        public string OwnText { get { var o = First(true); var a = new string[11]; for (int i = 0; i < 11; i++) a[i] = o[i].ToString(); return string.Join(",", a); } }
        public int Points { get { if (road != null) return DevTree.Left; /* TREE */ int n = Mathf.Min(level, ZoneRules.TreeTop) - 1; for (int i = 0; i < own.Length && i < c.skills.Length; i++) if (own[i] >= 0) { if (i > 2) n -= 2; /* upgrades cost no points any more: Mastery.cs */ } return n; } }

        public Hero(ClassD c, bool female, Vector3 at, float yaw)
        {
            this.c = kin = c; this.female = female; pos = at; a = yaw; for (int i = 0; i < own.Length; i++) own[i] = i < 3 ? 0 : -1; for (int i = 0; i < 10; i++) slots[i] = i < 3 ? i : -1; if (c.res == "drunk") energy = 40;
            rig = new Rig("hero", 1, 1, c.stance); Color k; ColorUtility.TryParseHtmlString(c.color, out k); Fx.Trails.Clear(); foreach (var q in cut) Fx.Trails.Add(q); Tint();
            rig.Who = () => PeopleStage.Of(c.id, female); rig.Outfit = Suit.Mine(c.id); rig.Gown = Masks.Gown(c.id, rig.Outfit); if (!rig.WearHero(c.id, female, Looks.Of(c.id, female))) rig.WearPlain(k, new Color(.85f, .65f, .52f)); way = rig.way != null && rig.way.ok ? rig.way : null; if (way != null) for (int i = 0; i < 29; i++) rig.cur[i] = way.ready[i]; rig.WearArms(Geo.Body("arm_" + c.id)); Sheath.On(rig); if (c.id == "shield" || c.id == "warlock" || c.id == "archer") rig.freeLeft = true;
        }

        // ---- upgrades, buffs, gains ----
        public Cast CastOf(int i)
        {
            var x = new Cast { s = c.skills[i] };
            bool mine_ = Mastery.For(this); int bits = mine_ ? own[i] & 8 | Mastery.Bits(x.s.move) : own[i]; for (int b = 0; b < x.s.mods.Length; b++) if ((bits >> b & 1) == 1) { var m = x.s.mods[b]; x.R *= m.R; x.D *= m.D; x.T *= m.T; x.C *= m.C; x.L *= m.L; x.k *= m.k; x.num += (int)m.num; x.x |= m.x > 0; x.g += m.g; x.b += m.b; x.slow += m.s; x.H += m.H; x.i += m.i; x.v += m.v; x.h += m.h; x.l += m.l; x.u += m.u; x.w = Mathf.Max(x.w, m.w); } if (mine_) Mastery.Apply(x);
            Grades.Put(this, x); return x; // MASTERY: the one place where mastery makes an ability stronger. EVOLVE 3: and where its chosen design could come in (x.form)
        }
        /// MASTERY: the cast of the movement he is in, null for a plain blow
        public Cast Using { get { return move != null ? cast : null; } }
        public float mR { get { return Fight.cx != null ? Fight.cx.R : 1; } }
        public float mL { get { return Fight.cx != null ? Fight.cx.L : 1; } }
        public bool X { get { return Fight.cx != null && Fight.cx.x; } }
        public int N(int n) { return n + (Fight.cx != null ? Fight.cx.num : 0); }
        public void AddBuff(string key, float s, float D = 1, float S = 1, float G = 1, float A = 1, float H = 0, float E = 0, float F = 0, bool lasting = true) { buffs.RemoveAll(b => b.key == key); buffs.Add(new Buff { key = key, until = Fight.T + s * (lasting ? mL : 1), D = D, S = S, G = G, A = A, H = H, E = E, F = F }); }
        float Mul(Func<Buff, float> f) { float m = 1; foreach (var b in buffs) m *= f(b); return m; }
        float Sum(Func<Buff, float> f) { float m = 0; foreach (var b in buffs) m += f(b); return m; }
        public void Heal(float n, bool say = true) { if (down || n <= 0) return; n *= OneTree.Mends(); if (Duel.On && !Duel.Free) n *= .6f; n *= Grades.Mends; { float had = hp; hp = Mathf.Min(100, hp + n); Grades.Healed(this, hp - had); } /* MASTERY */ if (say) { Pops.Say(pos + Vector3.up * 2.1f, "+" + Mathf.Round(n), Pops.Good); Fx.Burst(pos + Vector3.up * .4f, 10, Crimson.On || GraceInk.On ? col : new Color(.7f, 1, .6f), 2, -3, .9f); Sfx.Play("heal", .5f); } }
        public void HealQuiet(float n) { if (!down) { float had = hp; hp = Mathf.Min(100, hp + n * OneTree.Mends() * Grades.Mends); Grades.Healed(this, hp - had); } } // MASTERY
        public void Gain(float n) { energy = Mathf.Clamp(energy + (c.res == "drunk" ? n * .25f /* so that he is as drunk as soon as before */ : n / Pool), 0, 100); }
        public void Slow(float by, float s) { slowBy = by; slowUntil = Fight.T + s; }
        public float Prayer() { float g = .25f + .25f * faith; faith = 0; return g; }
        public void AddFaith(int n) { faith = Mathf.Min(5, faith + n); }
        public void AddBark(int n) { bark = Mathf.Clamp(bark + n, 0, 5); barkT = 14; }
        public int ShedBark() { int n = bark; bark = 0; return n; }
        /// fought: from something beaten with the weapon in his hand, which makes the weapon better too (TREE: DevTree.cs). Not for quests, fish and the like
        public void GainXp(int n, bool fought = false) { if (level < ZoneRules.Top) n = Rested.More(n); if (fought) DevTree.Fought(this, n); if (level >= ZoneRules.Top) return; xp += n; bool up = false; while (level < ZoneRules.Top && xp >= DB.XpFor(level)) { xp -= DB.XpFor(level); level++; up = true; } if (up) { hp = 100; if (Menus.On && !In.Robot) Menus.Rise(level); Hud.Note("Level " + level + ". Four points for your strength" /* TREE: the points of the tree come from the weapon */, 2.6f); Sfx.Play("level"); Fx.Shock(pos, 3.4f, Fx.Gold, .7f); Fx.Pillar(pos, .9f, Fx.Gold); } }
        public bool Learn(int i, int mod) { if (road != null) return false; /* TREE */ if (mod < 0) { if (own[i] >= 0 || level < c.skills[i].lv || Points < 2) return false; own[i] = 0; int s = Array.IndexOf(slots, -1); if (s >= 0 && !DoubleJump.Is(c.skills[i])) slots[s] = i; } else { if (own[i] < 0 || (own[i] >> mod & 1) == 1 || Points < 1) return false; own[i] |= 1 << mod; } Sfx.Play("level", .5f); return true; }
        public void Bind(int key, int skill) { if (road != null) { if (skill >= 0 && skill < c.skills.Length) DevTree.Put(key, c.skills[skill].move); return; } /* TREE */ if (skill >= 0 && (own[skill] < 0 || DoubleJump.Is(c.skills[skill]))) return; int o = Array.IndexOf(slots, skill); if (o >= 0) slots[o] = slots[key]; slots[key] = skill; }

        // ---- hitting ----
        // what points, gear and draughts add. Tests play without them, so that they stay the same
        /// a test that wants to see what gear is worth
        public static bool Geared; static float Worth(string stat) { return Menus.On && (!In.Robot || Geared) ? Bag.Bonus(stat) : 1; }
        // necklace, ring and earrings: so much more for every hit, and so much quicker. Not in duels, where gear does not count
        static float Flat { get { return Menus.On && !Duel.On && (!In.Robot || Geared) ? Bag.Bonus("flat") : 0; } }
        // what every blow of this hero is worth just now
        /// every class carries twice the stamina, mana, energy or drink: all of it is kept from 0 to 100, so what is spent and won back counts half. And every class strikes half as hard (Dalton, 31 December)
        /* 1: all damage again, as it was before 31 December (Dalton, 1 January); the enemies have twice the life instead (Foe.Life) */ public const float Hard = 1; public float Pool { get { return c.id == "dance" ? 1 : 2; } } /* the Blade Dancer pays half for everything already (DB.Thrift), which comes to the same */
        public float Might() { float m = Hard * Mul(b => b.D) * (Duel.On ? 1 : (1 + DamagePerLevel * (level - 1)) * Worth("damage")); if (c.res == "drunk") m *= .85f * (.5f + energy / 100); if (awake > Fight.T) m *= 1.4f; return m; }
        public bool Strike(Foe f, float dmg, float yaw, float kb, float lift, bool big)
        {
            if (!f.Hittable) return false; if (!Fight.Served && Fight.Lasts(big)) { bool hit = false; Fight.Soft(() => hit = Strike(f, dmg, yaw, kb, lift, big)); return hit; } var x = Fight.cx; dmg = WaySkills.Deal(f, dmg * Might(), x == null); dmg *= OneTree.Fair(this, f) * Grades.Blow(this, x) /* MASTERY */; if (x != null) { dmg *= x.D; if (x.ms != null) dmg *= Mastery.Deal(this, x, f); kb *= x.k; if (big) lift += x.l; } if (dmg > 0) dmg += Flat * Hard; if (Fight.Served) dmg *= Fight.Part;
            BossParts.Own(); /* PART */ if (!f.Hurt(dmg, yaw, kb, lift, big)) return false; Grades.Landed(this, x, f); /* MASTERY */ comboN++; comboT = 2.4f; bestCombo = Mathf.Max(bestCombo, comboN); Fight.Stop(big ? .11f : .045f); Fight.Shake(big ? .42f : .14f); Cam.Kick(yaw, big); if (big) Post.Jolt(.55f);
            if (c.res == "mana" && x == null) Gain(3.5f); float H = Sum(b => b.H) + (x != null ? x.H : 0); if (H > 0) HealQuiet(Mathf.Min(12, dmg * H / Hard / Grades.Mends /* MASTERY */)) /* what the blows give back stays as it was */;
            if (x != null) { if (x.slow > 0) f.Slow(x.slow, 2.5f); bool first_ = x.seen.Add(f); if (first_) { if (x.g > 0 && x.paid++ < 5) Gain(x.g); if (x.b > 0) f.Burn(x.b); if (x.u > 0) f.Stun(x.u); } if (x.ms != null) Mastery.Landed(this, x, f, dmg, first_); } WaySkills.Dealt(f, dmg, x == null, big); return true;
        }
        static float Yaw(Vector3 d) { return Mathf.Atan2(d.x, d.z); }
        public int Around(Vector3 at, float R, float dmg, float kb = 3, float lift = 0, bool big = false, float stun = 0) { int n = 0; foreach (var f in Fight.Foes.ToArray()) { if (!f.Hittable) continue; var d = f.pos - at; d.y = 0; float D = d.magnitude; if (D - f.r < R * mR) { BossParts.Area(); /* PART */ Strike(f, dmg, D < .2f ? a : Yaw(d), kb, lift, big); if (stun > 0 && f.hp > 0) f.Stun(stun); n++; } } return n; }
        public int Along(Vector3 at, float yaw, float L, float W, float dmg, float kb = 3, float lift = 0, bool big = false, float stun = 0) { int n = 0; var fw = new Vector3(Mathf.Sin(yaw), 0, Mathf.Cos(yaw)); foreach (var f in Fight.Foes.ToArray()) { if (!f.Hittable) continue; var d = f.pos - at; float u = d.x * fw.x + d.z * fw.z, v = Mathf.Abs(d.x * fw.z - d.z * fw.x); if (u > -.4f && u < L * mR + f.r && v < W + f.r) { Strike(f, dmg, yaw, kb, lift, big); if (stun > 0 && f.hp > 0) f.Stun(stun); n++; } } return n; }
        public int Fanned(float R, float arc, float dmg, float kb = 4, float lift = 0, bool big = false, float stun = 0)
        {
            int n = 0; foreach (var f in Fight.Foes.ToArray()) { if (!f.Hittable) continue; var d = f.pos - pos; d.y = 0; float D = d.magnitude; if (D - f.r < R * mR && Mathf.Abs(f.height - height) < (f.boss ? 3.1f : 2.1f) && (Mathf.Abs(Mathf.DeltaAngle(Yaw(d) * Mathf.Rad2Deg, a * Mathf.Rad2Deg)) * Mathf.Deg2Rad < arc / 2 || D < f.r + .5f)) { if (!Strike(f, dmg, D < .2f ? a : Yaw(d), kb, lift, big)) continue; n++; if (stun > 0 && f.hp > 0 && f.height < .1f) f.Stun(stun); if (height > .3f) { vy = 2.8f; if (!f.boss) f.pos = Vector3.Lerp(f.pos, new Vector3(Front(1.5f).x, f.pos.y, Front(1.5f).z), .4f); } } } return n;
        }
        public void Shoot(Shot s) { if (Combat.For(this)) Combat.Loose(this, s, s.p == Vector3.zero); else if (s.p == Vector3.zero && In.Aim && s.tg == null && Fight.Lock == null) s.home = false; if (s.p == Vector3.zero) s.p = Front(.7f) + Vector3.up * (1.2f + height + TwoUp.High /* TWO */); s.cx = Fight.cx; s.hue = Hue.Now; /* MASTERY */ s.life *= 1; Crimson.Dress(this, s); UmbraInk.Dress(this, s); GraceInk.Dress(this, s); TroupeInk.Dress(this, s); Fight.Shots.Add(s); }
        public Zone Ground(Vector3 at, float r, float life, float tick, Color col, Action<Zone> fn, Action<Zone> end = null, float pull = 0) { at.y = Wild.Y(at.x, at.z); var z = new Zone { p = at, r = r * mR, life = life * mL, tick = tick, c = col, fn = fn, end = end, pull = pull, cx = Fight.cx, quiet = c.id == "healer" && InSkill && Fight.cx == cast && GraceInk.Lies }; Fight.Zones.Add(z); return z; }
        public void Each(Vector3 at, float r, Action<Foe> fn) { foreach (var f in Fight.Foes.ToArray()) if (f.Hittable) { var d = f.pos - at; d.y = 0; if (d.magnitude - f.r < r) fn(f); } }
        // where one is looking: the enemy under the crosshair, or the ground there
        public Vector3 Aim(out Foe foe, float max = 15)
        {
            foe = null; if (Fight.Lock != null && Fight.Lock.Hittable) { foe = Fight.Lock; return foe.pos; } if (Combat.For(this)) { Vector3 to; foe = Combat.Under(this, out to, 0, 26); if (foe != null) return foe.pos; } var o = Cam.Eye; var d = Cam.Look; float best = 1e9f;
            if (!Combat.For(this)) foreach (var f in Fight.Foes) { if (!f.Hittable) continue; var q = f.Chest + Vector3.up * f.height - o; float u = Vector3.Dot(q, d); if (u < 1 || (f.pos - pos).magnitude > 26) continue; var m = q - d * u; if (new Vector2(m.x, m.z).magnitude < f.r * .9f + .3f + u * .02f && Mathf.Abs(m.y) < 1.1f * f.d.s + .3f && u < best) { best = u; foe = f; } }
            if (foe != null) return foe.pos; float s = d.y < -.02f ? Mathf.Min(30, (pos.y + .1f - o.y) / d.y) : 30; var g = o + d * s; g.y = pos.y; var w = g - pos; if (w.magnitude > max) g = pos + w.normalized * max; g.y = Wild.Y(g.x, g.z); return g;
        }
        public Vector3 Aim() { Foe f; return Aim(out f); }
        public Foe Mark(float R = 14, float arc = 1.2f) { Foe f; Aim(out f); return f ?? (In.Aim || Combat.For(this) ? null : Fight.Near(pos, R, a, arc)); }

        // ---- beginning a move ----
        public void Begin(string name, Cast x = null, bool toTarget = true)
        {
            if (name == DoubleJump.Move) return; if (move != null) Rehead(); name = Evolved.Body(name, x); move = Evolved.Bare(DB.Moves[name], x); /* EVOLVE */ moveName = name; t = 0; hitI = 0; cast = x; from = (float[])rig.cur.Clone(); guard = 0; startedAir = height > .3f; var d = MoveDir(); float yaw = d.magnitude > .2f && c.far == 0 ? Yaw(d) : Cam.Yaw; if (startedAir && c.far == 0) yaw = d.magnitude > .2f ? Yaw(d) : a;
            // the skills of the Blade Dancer go where the camera looks, or to the enemy that is held; an enemy who stands in that line is what she goes for
            bool plays = rig.troupe != null && Troupe.Skill(name) != null, aims = (c.id == "dance" && rig.waltz != null && Waltz.Skill(name) != null || plays && c.far == 0) && !startedAir; if (aims) yaw = Cam.Yaw;
            target = null; if (Combat.For(this)) { if (toTarget) { Vector3 to; target = Combat.Under(this, out to, 0, 14); yaw = Combat.Yaw(this, to); } }
            else if (toTarget && aims) { target = Fight.Lock != null && Fight.Lock.Hittable ? Fight.Lock : Fight.Near(pos, plays ? Mathf.Max(c.rng, 3.4f) : WaySkills.Far(name) * mR, Cam.Yaw, plays ? .45f : .30f); if (target != null) yaw = Yaw(target.pos - pos); }
            else if (toTarget) { target = Fight.Lock != null && Fight.Lock.Hittable ? Fight.Lock : null; if (target == null && (In.Aim || c.far > 0)) { Foe f; var g = Aim(out f); target = f; if (f == null && In.Aim) yaw = Yaw(g - pos); } /* with the right button one aims oneself: only who stands under the crosshair, or whom Q holds, never the nearest one */ if (target == null && !In.Aim) target = Fight.Near(pos, c.rng, yaw, c.far > 0 ? 1 : 1.25f) ?? Fight.Near(pos, 3, a, 4); if (target != null) yaw = Yaw(target.pos - pos); }
            steer = Vector3.zero; through = false; a = yaw; if (move.inv > 0) inv = Mathf.Max(inv, move.inv + (x != null ? x.i : 0)); Cast o = Fight.cx; Fight.cx = x; var hue_ = Hue.Now; Hue.Now = Hue.Of(x); Grades.Begin(this, x); float was_ = Grades.Before(x); /* MASTERY */ if (WaySkills.Has(name)) WayMoves.Add(); led = c.id == "dance" && rig.waltz != null ? Waltz.Skill(name) : null; ledK = 1; if (led != null && led.tr && led.tg.Length > 0 && target != null && target.Hittable) Reach((target.pos - pos).magnitude - target.r + .35f); drifts = c.id == "warlock" && rig.umbra != null && !startedAir && Umbra.Skill(name) != null || c.id == "healer" && rig.grace != null && !startedAir && Grace.Skill(name) != null || plays && !startedAir; events = Evolved.Moments(this, x, name) ?? /* EVOLVE */ (led != null ? WaySkills.Led(this, name) : WaySkills.Has(name) ? WaySkills.Events(this, name) : Skills.Events(this, name)); if (led != null && led.tr && target != null && target.Hittable && name != "dn1_3") Reach((target.pos - pos).magnitude - target.r + .35f); Grades.After(x, was_); Hue.Now = hue_; /* MASTERY */ Fight.cx = o;
            if (x != null) { if (x.v > 0) AddBuff("quick", x.v, 1, 1.3f, 1, 1, 0, 0, 0, false); if (x.h > 0) Heal(x.h); if (x.i > 0) inv = Mathf.Max(inv, x.i); if (x.w > 0) AddBuff("thick", x.w, 1, 1, .5f, 1, 0, 0, 0, false); }
            if (x != null && x.ms != null) Mastery.Begun(this, x); if (x != null) warding = false; if (x == null || move.hits.Length > 0) Sfx.Play("whoosh", .7f);
        }
        // a skill of the Blade Dancer that a recording leads (Waltz.cs): it says how she travels, stretched so that it ends at the target
        Waltz.Clip led; float ledK = 1; public void Reach(float d) { if (led != null && led.tg.Length > 0 && led.tg[0].y > .5f) ledK = Mathf.Clamp(d / led.tg[0].y, .35f, WaySkills.Stretch(moveName)); }
        // how fast the keys carry her through a skill. Who is named here dances: the keys take the place of the recorded way. The other skills are passes: the keys bend them
        static float Dances(string m) { switch (m) { case "dn2_0": return 4.4f; case "dn2_1": return 4.2f; case "dn2_2": return 4.6f; case "dn2_3": return 4; case "dn2_4": return 4.8f; case "dn2_5": return 4.2f; case "dn2_6": return 3.6f; case "dn2_7": return 4.6f; case "dn2_8": return 4.4f; case "dn2_9": return 4.6f; case "nk1": return 4.4f; case "nT5": return 3.4f; case "nC3": return 4.2f; case "dn1_5": return 3.8f; case "nT7": return 4.2f; case "nT4": case "nT6": return 3.4f; case "nk2": case "dn1_7": return 3.6f; } return 0; }
        Vector3 steer; bool through;
        Vector3 Steered(Vector3 step, Vector3 d, float dt)
        {
            float own = Dances(moveName), s = (own > 0 ? own : 2.8f) * c.sp / 1.12f * (slowUntil > Fight.T ? 1 - slowBy : 1), k = Mathf.Clamp01((t - .07f) / .13f); steer = Vector3.Lerp(steer, d * s * k, 1 - Mathf.Exp(-13 * dt)); step = step * (1 - Mathf.Clamp01(steer.magnitude / s) * (own > 0 ? 1 : .25f)) + steer;
            // the camera leads her on; an enemy she goes for leads her until she is through
            float to = Cam.Yaw, most = own > 0 ? 4.5f : 2.6f; bool held = target != null && target == Fight.Lock; if (target != null && target.Hittable && (held || own <= 0)) { var e = target.pos - pos; e.y = 0; if (e.magnitude > target.r + 1 && !through) to = Yaw(e); else { to = a; if (own <= 0) through = true; } } a += Mathf.Clamp(Mathf.DeltaAngle(a * Mathf.Rad2Deg, to * Mathf.Rad2Deg) * Mathf.Deg2Rad, -most * dt, most * dt); return step;
        }
        float WalkOn { get { if (drifts && rig.troupe != null) { var u = Troupe.Skill(moveName, Row); if (u != null) return Mathf.Max(MoveFree, Troupe.Walk(moveName, u)); } if (drifts && c.id == "healer") { var u = Grace.Skill(moveName, Row); if (u != null) return Mathf.Max(MoveFree, Grace.Seconds(moveName, u.free)); } else if (drifts) { var u = Umbra.Skill(moveName, Row); if (u != null) return Mathf.Max(MoveFree, Umbra.Seconds(moveName, u.free)); } return led != null ? led.free / 60f : MoveFree; } }
        float MoveEnd { get { if (drifts && rig.troupe != null) { var u = Troupe.Skill(moveName, Row); if (u != null) return Troupe.Over(moveName, u, move.d); } if (drifts && c.id == "healer") { var u = Grace.Skill(moveName, Row); if (u != null) return Mathf.Max(move.d, Grace.Seconds(moveName, u.end)); } else if (drifts) { var u = Umbra.Skill(moveName, Row); if (u != null) return Mathf.Max(move.d, Umbra.Seconds(moveName, u.end)); } return led != null ? led.end / 60f : move.d; } }
        float MoveFree { get { if (led == null) return move.c; switch (moveName) { case "dn1_0": case "dn1_2": return .55f; case "dn1_1": case "dn1_3": case "dn1_4": case "dn1_6": case "dn1_8": return .76f; case "dn1_5": case "dn1_7": return .62f; case "dn2_1": return .66f; case "dn2_5": return .78f; case "nC1": return .62f; case "nC2": return .52f; case "nC3": return 1.2f; } return move.c; } }
        // where the recording has turned her, there she looks when it is over
        void Rehead() { if (led != null) a += Waltz.Turned(moveName, t); led = null; }
        float StamCost { get { return c.dash; } }
        void Lack() { if (Fight.T > hint) { hint = Fight.T + 1.2f; Hud.Note(c.res == "mana" ? "Not enough mana" : c.res == "drunk" ? "Too sober. Swig with Z" : "Not enough energy", .9f); } }
        bool Spend(float n) { n /= Pool; if (c.res != "drunk") n /= Worth("energy"); if (energy < n) { Lack(); return false; } energy -= n; rest = 1.1f; return true; }

        /// the weapon comes out of its place, ready to fight
        void PullOut() { bool bare = !drawn; peace = false; Wild.Stir(); if (bare) { rig.Armed(true); pull = .32f; Sfx.Play("draw", .8f); } } // HANDS
        bool Do(string k, int skill)
        {
            if (Afloat.On) return true; if (Steed.Behind) { string no = !TwoUp.Ready ? "" : k == "dodge" ? "No dodging up here. " + MKeys.Names[(int)MKey.Book] + " gets you off" : k == "jump" ? "The one in front jumps" : Saddle_(k, skill); if (no != null) { if (no != "" && Fight.T > hint) { hint = Fight.T + 1.2f; Hud.Note(no, 1.3f); } return true; } } /* TWO */ if (Wild.On && peace && !down && !Steed.Reins /* TWO */ && Folk.Sitting == null && k != "dodge" && k != "jump") PullOut();
            // the weapon has to be in the hand first; the blow waits for it
            if (pull > 0 && k != "dodge" && k != "jump" && !down) { bufT = Mathf.Max(bufT, .12f); return false; }
            if (down || hurt > 0 || peace && k != "dodge" && k != "jump") return !peace || k != "dodge"; bool busy = move != null && t < MoveFree;
            switch (k)
            {
                case "dodge": if (Steed.Riding) { jumpAsked = true; return true; } if (dash > 0 || move != null && (moveName == "S2" || moveName == "SL")) return false; if (stamina < StamCost / Pool) { if (Fight.T > hint) { hint = Fight.T + 1.2f; Hud.Note("Out of stamina", .8f); } return false; } if (!peace) { stamina -= StamCost / Pool; rest = .7f; } { var d = MoveDir(); forward = d.magnitude > .2f; dashA = forward ? Yaw(d) : a + Mathf.PI; if (Aside) { /* the Two Hander steps aside and keeps his eyes where they were (Troupe.cs) */ float x = forward ? Mathf.Sin(dashA - a) : 0; sideR = Mathf.Abs(x) > .3f ? x > 0 : !sideR; dashA = a + (sideR ? 1 : -1) * Mathf.PI / 2; forward = false; shade = 1; sideT = 0; } else { if (forward) a = dashA; shade = 0; } } dash = Aside ? SideTime : .3f; rig.Dodge(Aside ? sideR ? Mathf.PI / 2 : -Mathf.PI / 2 : forward ? 0 : Mathf.PI); if (Menus.On && !In.Robot && Fight.Active && (Game.Now == Mode.Spire || Wild.On)) Quests.Do("dodge"); inv = Mathf.Max(inv, .3f); move = null; guard = 0; perfect = false; Sfx.Play("dodge", .8f); if (rig.troupe == null) Fx.Dust(pos); return true;
                case "jump": if (Steed.Riding) { jumpAsked = true; return true; } if (busy || dash > 0) return false; if (height > 0) return Again(); if (!peace && c.res == "stamina" && !Spend(5 * DB.Thrift(c.id))) return true; move = null; vy = 7.2f * Body.Leap /* BODY */; height = .02f; airN = 0; leapt = false; ranJump = speed > 3; rig.Press(.85f); if (rig.troupe == null) Fx.Dust(pos, 5); return true;
                case "parry": if (parryWait > 0 || dash > 0 || height > .3f || busy && move.heavy > 0 && hitI > 0) return false; move = null; parry = c.block > 0 ? .3f : .24f; guard = c.block > 0 ? .5f : .62f; parryWait = c.block > 0 ? .65f : .85f; { var f = Fight.Near(pos, 6, a, 4); if (f != null) a = Yaw(f.pos - pos); } return true;
                case "class": if (busy || dash > 0 || classReady > Fight.T) return false; if (Skills.ClassMove(this)) classReady = Fight.T + c.zCd; return true;
            }
            if (busy && (k == "skill" || k == "move") && Combat.For(this) && t >= Combat.Free(move, events, MoveFree)) busy = false;
            // a plain blow that has only just begun gives way: nothing has been struck yet
            if (busy && k == "move" && cast == null && t < .16f && hitI == 0 && Combat.For(this)) busy = false;
            if (busy || dash > 0 || guard > .1f) return false;
            if (k == "hit")
            {
                if (stamina < 4 / Pool) { if (Fight.T > hint) { hint = Fight.T + 1.2f; Hud.Note("Out of stamina", .8f); } return true; }
                if (height > .3f) { airN++; stamina -= 4 * DB.Thrift(c.id) / Pool; rest = Mathf.Max(rest, .55f); if (airN > 4) { Begin("SL"); vy = 5; } else { Begin(c.air[airN % c.air.Length]); vy = Mathf.Max(vy, 1.6f); } return true; }
                int i = chainT > 0 ? chain % c.chain.Length : 0; if (Steed.Behind) i = TwoRules.Chain(c.chain, i); /* TWO */ Begin(c.chain[i]); stamina = Mathf.Max(0, stamina - (move.heavy > 0 ? 8 : 5) * c.lc / Pool / Worth("stamina")); rest = Mathf.Max(rest, .55f); chain = i + 1; chainT = move.d + .35f; return true;
            }
            if (k == "launch") { if (height > .3f) { Begin("SL"); vy = 5; return true; } if (c.res != "drunk" && !Spend((c.res == "mana" ? 10 : 12) * DB.Thrift(c.id))) return true; if (c.id == "dance" && chainT > 0 && chain > 0 && !Steed.Behind /* TWO */) { Begin("nC" + Mathf.Min(3, chain)); chain = 0; return true; } if (c.id == "warlock" && rig.umbra != null && chainT > 0 && chain > 0 && DB.Moves.ContainsKey("xC3")) { Begin("xC" + Mathf.Min(3, chain)); chain = 0; return true; } if (c.id == "healer" && rig.grace != null && chainT > 0 && chain > 0 && DB.Moves.ContainsKey("hC3")) { Begin("hC" + Mathf.Min(3, chain)); chain = 0; return true; } if (rig.troupe != null && chainT > 0 && chain > 0 && Troupe.Ends(c.id, chain) != null && !Steed.Behind) { Begin(Troupe.Ends(c.id, chain)); chain = 0; return true; } Begin(c.launch); return true; }
            if (k == "skill" || k == "move")
            {
                int s = k == "move" ? skill < c.skills.Length && own[skill] >= 0 ? skill : -1 : Boxes.Skill(this, skill); if (s < 0) { Hud.Note("Nothing on that key yet. L opens your skills" /* TREE */, 1.4f); return true; } if (DoubleJump.Is(c.skills[s])) { Hud.Note("Needs no key: jump again in the air", 1.4f); return true; } if (ready[s] > Fight.T) return true; if (height > .3f) return false; var x = CastOf(s); float cost = x.s.cost * x.C * (c.res == "drunk" ? .55f : 1); if (!Spend(cost)) return true; ready[s] = Fight.T + x.s.cd * x.T; Begin(x.s.move, x); if (moveName == "S2") { vy = 9; height = .01f; } return true;
            }
            return true;
        }
        // jump, pressed once more in the air: only who has learned it, once in a flight, and not while the first leap still pushes off. Just over the ground the press waits for the landing, as before
        bool Again() { if (leapt || !DoubleJump.Knows(this) || SpireTest.Inside.On || vy > DoubleJump.From || height + vy * .06f <= 0) return false; if (!peace && c.res == "stamina" && !Spend(5 * DB.Thrift(c.id))) return true; move = null; leapt = true; vy = DoubleJump.Up; ranJump = speed > 3; DoubleJump.Ring(pos + Vector3.up * height); return true; }
        internal void Press(string k, int skill = 0) { buffered = k; bufferedSkill = skill; bufT = .32f; }

        bool jumpAsked; public float Bow;
        Vector3 MoveDir()
        { var led = SpireTest.Inside.Lead(pos); if (led != null) return led.Value; { var go = TwoUp.Lead(pos); if (go != null) return go.Value; } if (Steed.Behind) return Vector3.zero; // TWO: he goes to the horse; up there he does not steer
            float f = (In.Held(Act.Fwd) ? 1 : 0) - (In.Held(Act.Back) ? 1 : 0), r = (In.Held(Act.Right) ? 1 : 0) - (In.Held(Act.Left) ? 1 : 0); if (Hud.Open || Duel.Hold) f = r = 0; var d = new Vector3(Mathf.Sin(Cam.Yaw), 0, Mathf.Cos(Cam.Yaw)) * f + new Vector3(Mathf.Cos(Cam.Yaw), 0, -Mathf.Sin(Cam.Yaw)) * r; return d.magnitude > 1 ? d.normalized : d;
        }

        // ---- being hit: 0 nothing, 1 taken, 2 parried ----
        public int TakeHit(float dmg, Vector3 at, bool cannotParry, Foe f, bool big)
        {
            if (down || !Fight.Active) return 0; if (Jerry.Takes(f, dmg, big || cannotParry)) return 0; /* JERRY: an animal that he holds strikes him */ if (Wild.On) { if (Steed.Riding) Steed.Thrown(); /* TWO: and whoever sits on the same horse */ peace = false; Wild.Stir(); } var d = at - pos; d.y = 0; float yaw = Yaw(d);
            if (dash > 0 && inv > 0) { if (!perfect) { perfect = true; if (Menus.On && !In.Robot) Quests.Do("perfect"); Gain(c.res == "drunk" ? 30 : 15); Pops.Say(pos + Vector3.up * 2, "Perfect dodge", Pops.Good); Fight.Stop(.12f); } return 0; }
            if (evadeT > Fight.T) { if (evaded != null && f != null) evaded(f); Pops.Say(pos + Vector3.up * 2, "Untouched", Pops.Good); return 0; }
            if (inv > 0) return 0; if (WaySkills.Miss(f, dmg, big, at)) return 0;
            if (counterT > Fight.T && !cannotParry) { counterT = 0; Pops.Say(pos + Vector3.up * 2, "Turned aside", Pops.Good); Sfx.Play("parry"); if (f != null) f.Stun(1); a = yaw; if (counter != null) counter(f); return 2; }
            if (parry > 0 && !cannotParry)
            {
                bool near = f != null && d.magnitude < f.r + 4; parry = guard = parryWait = 0; if (Menus.On && !In.Robot) Quests.Do("parry"); inv = .45f; Gain(30); Fight.Stop(.14f); Fight.Shake(.45f); Sfx.Play("parry"); Pops.Say(pos + Vector3.up * 2, "Parry", Pops.Good); var X = pos + new Vector3(Mathf.Sin(yaw), 0, Mathf.Cos(yaw)) * .8f + Vector3.up * 1.3f; Fx.Flash(X, 2, Fx.Teal); Fx.Toward(X, yaw, 30, Fx.Teal, 13, .45f); Fx.Shock(pos, 3, Fx.Teal, .3f); if (f != null) f.Parried(near); return 2;
            }
            if (Game.God) dmg = 0; dmg = Mathf.Max(Game.God ? 0 : 1, Mathf.Round(dmg * (Duel.On ? 1 : DB.FloorBlow(level) * Worth("taken") / (1 + ArmourPerLevel * (level - 1))) * c.def_ * Mastery.Soften(f) * Mul(b => b.G) * (ward > Fight.T ? .5f : 1) * (bark > 0 ? 1 - .05f * bark : 1) * OneTree.Guard(this))); { float d0 = dmg; dmg = WaySkills.Taken(f, dmg, ref big); dmg = Evolved.Taken(this, dmg); /* EVOLVE */ if (d0 > 0 && dmg <= 0) return 1; dmg = Mathf.Round(dmg); }
            float back = Sum(b => b.F); if (back > 0 && f != null && f.Hittable) f.Hurt(dmg * back * Hard, yaw, 2, 0, false);
            if (blocking && !cannotParry && Mathf.Abs(Mathf.DeltaAngle(yaw * Mathf.Rad2Deg, a * Mathf.Rad2Deg)) < 86)
            {
                if (Menus.On && !In.Robot) Quests.Do("block"); Sfx.Play(blockT < .2f ? "pblock" : "block", .9f); Fx.Toward(pos + Vector3.up * 1.2f, yaw, 14, Fx.Gold); if (blockT < .2f) { AddFaith(2); inv = .3f; Gain(10); Pops.Say(pos + Vector3.up * 2, "Perfect block", Pops.Good); if (f != null) { if (f.boss) { f.po -= 16; if (f.po <= 0) f.Break(); } else f.Stun(.65f); } return 1; }
                float cost = Mathf.Max(3, Mathf.Round(dmg * 1.15f)); AddFaith(1); inv = .22f; push = -new Vector3(Mathf.Sin(yaw), 0, Mathf.Cos(yaw)) * (big ? 6 : 3); Pops.Say(pos + Vector3.up * 2, "Blocked", Pops.Block); energy = Mathf.Max(0, energy - cost / Pool); rest = 1.1f; if (energy <= 0) { blocking = warding = false; hurt = .8f; move = null; Pops.Say(pos + Vector3.up * 2.3f, "Guard broken", Pops.Bad); } return 1;
            }
            if (shield > 0 && shieldT > Fight.T) { float q = Mathf.Min(shield, dmg); shield -= q; dmg -= q; Pops.Say(pos + Vector3.up * 2.1f, "-" + q + (c.id == "necro" ? " bones" : " shield"), Pops.Block); if (dmg < 1) { inv = .4f; return 1; } }
            hp -= Duel.On ? dmg : dmg / Worth("health"); inv = .7f; if (Menus.On) Quests.Wounded(Game.Now == Mode.Spire && Fight.Floor > 4 ? "high" : ""); if (big) { hurt = .5f; move = null; guard = 0; a = yaw; from = null; } push = -new Vector3(Mathf.Sin(yaw), 0, Mathf.Cos(yaw)) * (big ? 11 : 3); Fight.Shake(big ? .8f : .35f); Fight.Stop(big ? .09f : .04f); Hud.Red = 1; rig.Shove(yaw + Mathf.PI, big ? 1.3f : .7f); rig.Squint(.35f); Post.Jolt(big ? .9f : .4f); comboN = 0; Sfx.Play(big ? "hurtbig" : "hurt"); if (height > .1f) vy = -3; Pops.Say(pos + Vector3.up * 1.9f, ((int)dmg).ToString(), Pops.Bad); Fx.Burst(pos + Vector3.up * 1.2f, 12, Fx.Fire, 6);
            if (hp <= 0) { if (rebirthT > Fight.T) { rebirthT = 0; hp = rebornHp; rebornHp = 40; inv = 1.4f; hurt = 0; Hud.Note("Risen", 1.4f); Around(pos, 4, 10, 14, 2, true); Fx.Pillar(pos, 1.5f, Fx.Gold); return 1; } hp = 0; down = true; move = null; height = 0; Game.I.HeroFell(); }
            return 1;
        }

        // ---- every frame ----
        public void Tick(float dt)
        {
            float T = Fight.T; inv -= dt; parry -= dt; guard -= dt; parryWait -= dt; chainT -= dt; bufT -= dt; pull -= dt; idle += dt; if (comboT > 0 && (comboT -= dt) <= 0) comboN = 0; buffs.RemoveAll(b => b.until < T); Mastery.Tick(this, dt); if (barkT > 0 && (barkT -= dt) <= 0) bark = 0; if (chainT <= 0) chain = 0;
            if (down) { rig.Flash(Color.white, 0); rig.Set(pos, a, DB.Kinds["grunt"].down.k.Length > 0 ? DB.Kinds["grunt"].down.k[0].p : c.stance, 10, dt); rig.After(dt, false); return; }
            if (hurt > 0) hurt -= dt;
            if (!Hud.Open && !Duel.Hold)
            {
                bool took = !Angler.On && !WarlockWays.Choosing && Combat.Keys(this), bold = Combat.For(this); if (Angler.On) { } else { if (In.Down(Act.Dodge)) Press("dodge"); if (In.Down(Act.Jump)) Press("jump"); if (!bold && In.Down(Act.Parry)) Press("parry"); if (!took && In.Down(Act.Launch)) Press("launch"); if (In.Down(Act.ClassMove)) Press("class"); if (took) { } else if (TwoHands.Pulls(this)) PullOut(); else if (TwoHands.Down(peace)) Press("hit"); /* HANDS: TwoHands.cs */ else if (TwoHands.Held && bufT <= 0 && move != null && t > MoveFree - .05f) Press("hit");
                }
                if (!Angler.On && !WarlockWays.Choosing) for (int i = 0; i < 10; i++) if (In.Down(Act.S1 + i)) Press("skill", i);
                if (!Angler.On && !WarlockWays.Choosing) for (int i = 0; i < Boxes.N; i++) if (Boxes.Down(i) && !Boxes.Pet(this, i)) Press("skill", 10 + i);
                if (MKeys.Down(MKey.Next1) && Fight.Lock != null)
                {
                    // on to the next one clockwise
                    float now = Yaw(Fight.Lock.pos - pos), best = 99; Foe to = null; foreach (var f in Fight.Foes) if (f != Fight.Lock && f.Hittable && (f.pos - pos).magnitude < 22) { float g = Mathf.Repeat(Yaw(f.pos - pos) - now, Mathf.PI * 2); if (g < best) { best = g; to = f; } } if (to != null) { Fight.Lock = to; Sfx.Play("tick", .5f); }
                }
                if (bold && !took && c.block > 0 && !peace && In.Down(Act.LockOn)) { warding = !warding; Sfx.Play("tick", .5f); } if (bold) Fight.Lock = null; else if (In.Down(Act.LockOn)) Fight.Lock = Fight.Lock != null ? null : Fight.Near(pos, 18, Cam.Yaw, 1.6f) ?? Fight.Near(pos, 18, Cam.Yaw, 4);
            }
            if (Fight.Lock != null && !Fight.Lock.Hittable) Fight.Lock = null;
            if (bufT > 0 && buffered != null && Do(buffered, bufferedSkill)) { buffered = null; bufT = 0; }
            // stamina and the second bar
            var d = MoveDir(); bool sprint = In.Held(Act.Sprint) && d.magnitude > .3f && !In.Aim && !winded && move == null && dash <= 0; rest -= dt;
            if (sprint && speed > 4 && !peace) { stamina -= 11 * dt * DB.Thrift(c.id) / Pool / Worth("stamina"); rest = Mathf.Max(rest, .5f); if (stamina <= 0) { stamina = 0; winded = true; } } else if (rest <= 0) stamina = Mathf.Min(100, stamina + 24 / Pool * dt); if (winded && stamina > 30 / Pool) winded = false;
            float E = Sum(b => b.E); if (c.res == "mana") energy = Mathf.Min(100, energy + (5 + E) / Pool * dt); else if (c.res == "drunk") energy = Mathf.Max(0, energy - 1.1f / Pool * dt); else energy = Mathf.Min(100, energy + ((rest <= 0 ? 15 : 5) + E) / Pool * dt); if (peace) { energy = c.res == "drunk" ? Mathf.Max(energy, 40) : 100; stamina = 100; if (Wild.On) HealQuiet(3 * dt); else hp = 100; }
            if (regenT > T) HealQuiet(2.5f * dt);
            if (Crimson.On) foreach (var q in buffs) if (q.key == "tempo") Crimson.Haze(this);
            if (shieldT > T && shield > 0) for (int i = 0; i < 6; i++) { float g = T * 2.4f + i * 1.047f; Fx.Dot(pos + new Vector3(Mathf.Sin(g) * .95f, 1 + .2f * Mathf.Sin(g * 2), Mathf.Cos(g) * .95f), .16f, Evolved.Shell(this, Fx.Bone) /* EVOLVE */, .95f, false); } if (ward > T) { if (Crimson.On) for (int i = 0; i < 2; i++) Fx.Arc(pos + Vector3.up * (.55f + .75f * i), T * (i == 0 ? 2.6f : -2.6f), .95f, 2.4f, i == 0 ? .2f : -.2f, col, .8f, 1, 5 + i * 7, .07f); else Fx.Dot(Chest, 1.35f, Fx.Gold, .22f); } if (evadeT > T) { if (Crimson.On) Crimson.Guard(this); else Fx.Dot(Chest, 1.3f, Fx.Ice, .3f); } if (counterT > T) Fx.Ring(pos + Vector3.up * .08f, 1.15f, 1.25f, Fx.Teal, .8f, .9f);
            for (int i = 0; i < bark; i++) { float g = T * 1.1f + i * 1.257f; Fx.Dot(pos + new Vector3(Mathf.Sin(g) * .8f, .9f, Mathf.Cos(g) * .8f), .13f, Fx.Leaf, .9f); } for (int i = 0; i < faith && c.id == "shield"; i++) { float g = a + Mathf.PI + (i - 2) * .32f; Fx.Dot(pos + new Vector3(Mathf.Sin(g) * .5f, 1.75f + .1f * Mathf.Cos(i - 2), Mathf.Cos(g) * .5f), .11f, Fx.Gold, 1); }

            if (Afloat.Step(this, d, In.Held(Act.Sprint), dt)) { jumpAsked = false; move = null; dash = 0; return; }
            if (Cave.Going) d = Vector3.zero;
            if (Steed.Behind && Pillion(dt)) { jumpAsked = false; return; } // TWO: up behind somebody
            { float[] rp; float rr; if (Steed.Ride(this, d, In.Held(Act.Sprint), jumpAsked, dt, out rp, out rr)) { jumpAsked = false; rig.Armed(false); rig.Air = false; rig.Busy = true; rig.Set(Steed.Seat, a, rp, rr, dt); rig.After(dt); return; } jumpAsked = false; }
            { float[] ap; float ar; Vector3 off; if (Acts.Body(this, d, dt, out ap, out ar, out off)) { velocity = Vector3.zero; speed = 0; Game.I.Keep(ref pos); rig.Armed(false); rig.Air = false; rig.Busy = true; rig.Set(pos + off, a, ap, ar, dt); rig.After(dt); Angler.Draw(dt); return; } }
            float[] pose; float rate = 14, v = 5 * c.sp * Mul(b => b.S) * (slowUntil > T ? 1 - slowBy : 1) * (awake > T ? 1.15f : 1) * (peace ? 1.15f * Worth("walk") : 1); Vector3 step = Vector3.zero; bool locked = Fight.Lock != null; blocking = false;
            if (hurt > 0) { pose = DB.Foes.hurt0; rate = 26; }
            else if (dash > 0) { dash -= dt; step = new Vector3(Mathf.Sin(dashA), 0, Mathf.Cos(dashA)) * 14.5f * Mathf.Lerp(.55f, 1.15f, dash / .3f); if (Aside) { float u0 = rig.troupe.SideWay(sideT), u1 = rig.troupe.SideWay(sideT += dt); step = new Vector3(Mathf.Sin(dashA), 0, Mathf.Cos(dashA)) * (dt > 1e-5f ? SideFar * (u1 - u0) / dt : 0); } if (way != null) pose = way.Dash(1 - Mathf.Min(1, dash / .3f), forward); else { pose = (float[])c.stance.Clone(); pose[0] = -.16f; pose[4] = .75f; pose[7] = -.45f; pose[18] = -1.15f; pose[21] = 1.5f; pose[22] = .5f; pose[25] = .9f; pose[10] = .5f; pose[14] = .5f; } rate = 32; shade -= dt; if (shade <= 0 && rig.troupe == null) { shade = .055f; Fx.Shade(rig, col, .32f); Fx.Dust(pos, 2, 1.5f); } if (dash <= 0) speed = v; }
            else if (move != null) { Hue.Now = Grades.Of(this); pose = Moving(dt, d, ref step); Hue.Now = Hue.Usual; /* MASTERY */ rate = 36; }
            else if (guard > 0) { pose = (float[])Stance.Clone(); pose[10] = -1.25f; pose[11] = .55f; pose[13] = -1.1f; pose[14] = -1.2f; pose[15] = -.4f; pose[17] = -1.1f; pose[26] = 1.7f; pose[28] = 1.2f; pose[4] = .12f; pose[0] = -.05f; rate = 34; speed = 0; }
            else
            {
                bool block = c.block > 0 && (In.Aim || Combat.Takes && warding) && !peace && !Hud.Open && energy > 0; if (block) { blockT += dt; blocking = true; v = 2.3f; } else blockT = 0; if (In.Aim && !block) v *= TwoHands.Pace /* HANDS */; if (sprint) v *= 1.58f * Body.Run /* BODY */; else if (Stroll && peace) v *= .42f; bool strafe = (locked && !sprint || In.Aim || block) && !peace || FirstEye.On && !Hud.Open;
                Vector3 coast; if (rig.troupe != null && height <= 0 && rig.troupe.Coast(d.magnitude > .1f, strafe, a, velocity.magnitude, out coast)) velocity = coast; else if (rig.grace != null && height <= 0 && rig.grace.Coast(d.magnitude > .1f, strafe, a, velocity.magnitude, out coast)) velocity = coast; else if (rig.umbra != null && height <= 0 && rig.umbra.Coast(d.magnitude > .1f, strafe, a, velocity.magnitude, out coast)) velocity = coast; else if (rig.waltz != null && height <= 0 && rig.waltz.Coast(d.magnitude > .1f, strafe, a, velocity.magnitude, out coast)) velocity = coast; else velocity = Vector3.Lerp(velocity, d * v, 1 - Mathf.Exp(-13 * dt)); step = velocity; speed = velocity.magnitude; float want = strafe ? locked ? Yaw(Fight.Lock.pos - pos) : Cam.Yaw : speed > .4f ? Yaw(velocity) : a; a += Mathf.DeltaAngle(a * Mathf.Rad2Deg, want * Mathf.Rad2Deg) * Mathf.Deg2Rad * (1 - Mathf.Exp(-(strafe ? 15 : 13) * dt));
                var stand = Stance; bool bare = peace && !drawn && (Game.Now != Mode.Pick || Hud.Tab > 0); if (peace && way == null) stand = Relaxed(); rig.Armed(!bare);
                if (height > 0 && way != null) { pose = way.Jump(.5f - vy / 14.4f, ranJump, bare); rate = vy > 4 ? 30 : 25; }
                else if (height > 0) { float u = Mathf.Clamp01(.5f - vy / 14.4f); var J = DB.Foes; pose = u < .36f ? Rig.Mix(J.jump0, J.jump1, u / .36f) : u < .66f ? Rig.Mix(J.jump1, J.jump2, (u - .36f) / .3f) : Rig.Mix(J.jump2, J.jump3, (u - .66f) / .34f); rate = 18; }
                else if (way != null && speed > .2f) { float back = strafe && Vector3.Dot(velocity, Fwd) < -.3f * speed ? -1 : 1; rig.phase += speed * dt * way.Cadence(speed) * 1.10f / Mathf.Max(.7f, rig.legs) * back; pose = way.Run(rig.phase, speed, bare); if (speed < 1.1f) pose = Rig.Mix(bare ? way.Ease(idle) : way.Stand(idle), pose, speed / 1.1f); rate = Mathf.Lerp(16, 46, speed / 5); }
                else if (way != null) { pose = bare ? way.Ease(idle) : Game.Now == Mode.Pick ? Game.I.Posing(way, idle) : way.Stand(idle); rate = 9; }
                else if (speed > .35f) { pose = rig.Stride(stand, speed, dt, peace ? null : c.runA, peace ? null : c.runB); rate = 20; }
                else { pose = (float[])stand.Clone(); float b = Mathf.Sin(idle * 2.1f); pose[4] += .025f * b; pose[7] -= .015f * b; pose[12] -= .02f * b; pose[16] += .02f * b; pose[0] -= .006f * (1 + b); }
                if (block) { pose[14] = -1.35f; pose[15] = -.35f; pose[16] = .1f; pose[17] = -1.15f; pose[4] += .1f; }
            }
            if (Bow > 0) { Bow -= dt; float k = Mathf.Sin(Mathf.Clamp01(1 - Bow / .55f) * Mathf.PI); pose = (float[])pose.Clone(); pose[4] += .75f * k; pose[7] -= .3f * k; pose[10] = Mathf.Lerp(pose[10], -1.0f, k); pose[13] = Mathf.Lerp(pose[13], -.25f, k); pose[18] -= .55f * k; pose[21] += .95f * k; pose[22] += .1f * k; pose[25] += .75f * k; pose[0] -= .16f * k; rate = 30; if (d.magnitude > .3f) Bow = 0; }
            // on a chair: until one walks off
            if (Folk.Sitting != null) { if (d.magnitude > .3f || !peace || height > 0) { var up = Folk.Sitting; Folk.Sitting = null; pos = up.p + new Vector3(Mathf.Sin(up.a), 0, Mathf.Cos(up.a)) * .45f; } else { var on = Folk.Sitting; pos = on.p; step = push = velocity = Vector3.zero; speed = 0; a += Mathf.DeltaAngle(a * Mathf.Rad2Deg, on.a * Mathf.Rad2Deg) * Mathf.Deg2Rad * (1 - Mathf.Exp(-12 * dt)); pose = Folk.Sit(on.h, T, 1); rate = 11; rig.Armed(false); } }
            pos += (step + push) * dt; push *= Mathf.Exp(-7 * dt);
            if (height > 0 || vy > 0) { vy -= 20 * dt; height += vy * dt; if (height <= 0) { rig.Press(-1.1f); height = 0; vy = 0; airN = 0; if (moveName == "SL" && move != null) { move = null; Slam(); } else if (startedAir && move != null && t < move.c) { } if (rig.troupe == null) Fx.Dust(pos, leapt ? 9 : 4, leapt ? 3 : 2); if (leapt) { leapt = false; velocity *= .6f; } } }
            if (Folk.Sitting == null) Game.I.Keep(ref pos);
            foreach (var f in Fight.Foes) if (f.Hittable && dash <= 0 && height < 1 && !(led != null && move != null && led.tr) && !WaySkills.Carries(f)) { var q = pos - f.pos; q.y = 0; float m = q.magnitude, w = f.r + .35f; if (m < w && m > .01f) pos += q / m * (w - m) * .5f; }
            float fl = inv > 0 && Time.unscaledTime > Calmly /* he is only kept safe, nobody struck him */ && hurt <= 0 && dash <= 0 && move == null && Mathf.Sin(T * 50) > .4f ? .35f : 0; rig.Flash(parry > 0 ? Fx.Teal : Color.white, parry > 0 ? .3f : fl); rig.Air = height > .02f; rig.Busy = move != null || dash > 0 || hurt > 0; { bool calm = !rig.Busy && guard <= 0 && !blocking && Bow <= 0 && Folk.Sitting == null; rig.Free = calm && peace && !drawn && (Game.Now != Mode.Pick || Hud.Tab > 0); rig.Steps = calm && (speed > .3f || height > .02f); rig.Side = !peace && (In.Aim || blocking || Fight.Lock != null && !sprint); rig.Up = height; rig.UpV = vy; } if (hurt > 0 || guard > 0 || blocking || down || Folk.Sitting != null || Bow > 0 || height > .3f && dash <= 0) rig.Halt(); Side(dt); WaySkills.Veil(this); Hue.Now = Grades.Of(this); /* MASTERY */ rig.Set(new Vector3(pos.x, pos.y + height, pos.z), a + turn, pose, rate, dt); if (move != null && hurt <= 0 && dash <= 0) { rig.Blow = moveName; rig.BlowT = t; } else rig.Ready = !rig.Busy && guard <= 0 && !blocking && Bow <= 0 && Folk.Sitting == null && speed <= .3f && height <= .02f && !(peace && !drawn) && Game.Now != Mode.Pick; rig.After(dt); if (move != null && !Plays) Forward(rig.Ahead); Edge(); Hue.Now = Hue.Usual; /* MASTERY */ Sfx.Feet(this);
        }
        // ---- TWO: up behind somebody else (TwoUp.cs says where that is; the rules are in TwoCore.cs) ----
        // what does not go from there: a word why, or null
        string Saddle_(string k, int skill)
        {
            string m = null; if (k == "class") return TwoRules.Class(c.id) ? TwoRules.Why("dash") : null; else if (k == "launch") m = c.launch; else if (k == "skill") { int s = Boxes.Skill(this, skill); if (s < 0) return null; m = c.skills[s].move; } if (m == null) return null; string w = TwoRules.Needs(m); return w == null ? null : TwoRules.Why(w);
        }
        // he sits, looks where he likes and strikes from the hips up. No step of a blow is taken: his place is the horse's
        bool Pillion(float dt)
        {
            float[] p; float yaw, rate; bool sits; if (!TwoUp.Step(this, dt, out p, out yaw, out rate, out sits)) return false; float T = Fight.T; velocity = push = Vector3.zero; speed = height = vy = dash = 0; startedAir = leapt = false; blocking = false; var at = pos; if (!sits) { move = null; guard = 0; }
            bool bare = !sits || peace && !drawn; float[] arms = null; if (hurt > 0) arms = null;
            else if (move != null) { var step = Vector3.zero; Hue.Now = Grades.Of(this); arms = Moving(dt, Vector3.zero, ref step); Hue.Now = Hue.Usual; /* MASTERY */ rate = 36; pos = at; }
            else if (sits)
            {
                bool locked = Fight.Lock != null; float want = locked ? Yaw(Fight.Lock.pos - pos) : Cam.Yaw; a += Mathf.DeltaAngle(a * Mathf.Rad2Deg, want * Mathf.Rad2Deg) * Mathf.Deg2Rad * (1 - Mathf.Exp(-9 * dt)); bool block = c.block > 0 && In.Aim && !peace && !Hud.Open && energy > 0; if (block) { blockT += dt; blocking = true; } else blockT = 0;
                if (guard > 0) { TwoUp.Arms(p, Stance); p[10] = -1.25f; p[11] = .55f; p[13] = -1.1f; p[14] = -1.2f; p[15] = -.4f; p[17] = -1.1f; p[26] = 1.7f; p[28] = 1.2f; rate = 34; } else if (!bare) { TwoUp.Arms(p, Stance); if (block) { p[14] = -1.35f; p[15] = -.35f; p[16] = .1f; p[17] = -1.15f; } else { p[13] -= .45f; p[17] -= .45f; /* older games know the plain stance and would let him stand up in it */ } rate = 16; }
            }
            Side(dt); float turned = 0; if (arms != null) { TwoUp.Arms(p, arms); if (Blows.Find(c.id, moveName) == null && Waltz.Skill(moveName) == null) turned = arms[2] + arms[5]; } if (sits) TwoUp.Look(p, a + turn, turned);
            rig.Flash(parry > 0 ? Fx.Teal : Color.white, parry > 0 ? .3f : 0); rig.Armed(!bare); rig.Air = false; rig.Busy = true; rig.Saddle = true; WaySkills.Veil(this); Hue.Now = Grades.Of(this); /* MASTERY */ rig.Set(Steed.Seat, yaw, p, rate, dt); if (move != null && hurt <= 0) { rig.Blow = moveName; rig.BlowT = t; } rig.After(dt); if (move != null) Edge(); Hue.Now = Hue.Usual; /* MASTERY */ return true;
        }
        // some blows carry the body forward by themselves: the hero goes with them, but not into the enemy
        MoveD gone; float went; void Forward(float s) { if (gone != move || t < .03f) { gone = move; went = 0; } if (s <= 0 || c.far > 0 || height > .02f || went > 1.4f || target != null && target.Hittable && (target.pos - pos).magnitude < target.r + 1.0f) return; s = Mathf.Min(s, .12f); went += s; pos += Fwd * s; Game.I.Keep(ref pos); }
        // an archer shoots side on: as long as the string is drawn the body stands across the line of the arrow
        void Side(float dt)
        {
            float to = 0; if (c.id == "archer" && move != null && hurt <= 0 && dash <= 0 && t < move.c) { var b = Blows.Find(c.id, moveName); if (b != null && b.parts != null) { int i = 0; while (i < b.parts.Length - 1 && t >= b.parts[i].t1) i++; string n = b.parts[i].c.name; to = n.Contains("Draw_and") ? 1.15f : n.Contains("Archery") ? 1.5f : 0; } } turn += (to - turn) * (1 - Mathf.Exp(-18 * dt)); if (Mathf.Abs(turn) < .002f) turn = 0;
        }
        // the Warlock drifts and the Enchantress walks through what she casts (Umbra.cs, Grace.cs): the keys carry her, and she turns to where the camera looks, or to the enemy that is held
        bool drifts; public int Row { get { return chain - 1; } }
        /// one of the Troupe's recordings leads the move in use, or the dodge is a step aside (Troupe.cs)
        bool Plays { get { return move != null && rig.troupe != null && Troupe.Skill(moveName) != null; } } bool Aside { get { return rig.troupe != null && rig.troupe.S_.side; } } bool sideR; float sideT; const float SideTime = .44f, SideFar = 2.3f;
        Vector3 Drift(Vector3 d, float dt)
        {
            bool leaps = moveName == "xT4" || moveName == "wl1_3" || moveName == "hn2_5"; float s = (rig.troupe != null ? rig.troupe.S_.steer : leaps ? 0 : moveName.Length < 4 && moveName != "xk0" && moveName != "xk1" && moveName != "xk2" && moveName != "xT5" ? 3.2f : 2.7f) * c.sp * (slowUntil > Fight.T ? 1 - slowBy : 1), k = Mathf.Clamp01((t - .04f) / .12f); steer = Vector3.Lerp(steer, d * s * k, 1 - Mathf.Exp(-11 * dt));
            var foe = Fight.Lock != null && Fight.Lock.Hittable ? Fight.Lock : target != null && target.Hittable && Mathf.Abs(Mathf.DeltaAngle(Yaw(target.pos - pos) * Mathf.Rad2Deg, Cam.Yaw * Mathf.Rad2Deg)) < 40 ? target : null; float to = foe != null ? Yaw(foe.pos - pos) : Cam.Yaw; a += Mathf.Clamp(Mathf.DeltaAngle(a * Mathf.Rad2Deg, to * Mathf.Rad2Deg) * Mathf.Deg2Rad, -5 * dt, 5 * dt); return steer;
        }
        // while a blow is on its way the weapon leaves light
        void Edge()
        {
            if (move == null || led != null || Plays || move.hits.Length == 0 || c.far > 0 && c.id != "necro" || moveName == "SL" || Fight.stop > 0) return; float t0 = move.hits[0].t - .10f, t1 = move.hits[move.hits.Length - 1].t + .075f; if (t < t0 || t > t1) return; Vector3 a0, a1; rig.Edge(0, out a0, out a1); cut[0].heavy = cut[1].heavy = move.heavy > 0; cut[0].Put(a0, a1); if (c.id == "dance" || c.id == "ironfist") { rig.Edge(1, out a0, out a1); cut[1].Put(a0, a1); }
        }
        static float[] relaxed; static float[] Relaxed() { if (relaxed == null) { relaxed = new float[29]; relaxed[10] = .05f; relaxed[12] = -.14f; relaxed[13] = -.2f; relaxed[14] = .05f; relaxed[16] = .14f; relaxed[17] = -.22f; relaxed[20] = -.05f; relaxed[24] = .05f; relaxed[26] = 1.45f; } return relaxed; }

        float[] Moving(float dt, Vector3 d, ref Vector3 step)
        {
            var m = move; bool slowCast = (c.res == "mana") && !(c.id == "necro" && !(moveName.StartsWith("gk") || moveName.StartsWith("gT"))) && !moveName.EndsWith("z"); float pace = Mul(b => b.A) * (slowCast ? .82f : 1); if (!Duel.On) pace *= Worth("speed"); if (cast != null) pace *= cast.A; if (Plays) pace *= Troupe.Pace(moveName); float t0 = t; t += dt * pace;
            if (m.mv.Length > 2 && t > m.mv[0] && t < m.mv[1]) { bool stop = target != null && target.Hittable && m.mv[2] > 0 && m.mv[2] < 13 && (target.pos - pos).magnitude < target.r + .9f; if (!stop && led == null) step = Fwd * m.mv[2] * pace; }
            if (led != null && dt > 1e-5f) { var way = led.Way(t * 60); bool past_ = led.tg.Length == 0 || way.y > led.tg[0].y; /* stretched only as far as the enemy, not behind him */ way = (way - led.Way(t0 * 60)) * (led.tr && !past_ ? ledK : 1); if (moveName == "nk1" && steer.magnitude < .5f && target != null && target.Hittable && t < .42f) { float gap = (target.pos - pos).magnitude - target.r - 1.4f; if (gap > 0) way.y += Mathf.Min(gap, 9 * dt); } float s_ = Mathf.Sin(a), c_ = Mathf.Cos(a); step = Steered(new Vector3(way.x * c_ + way.y * s_, 0, way.y * c_ - way.x * s_) / dt, d, dt); }
            if (drifts && dt > 1e-5f) step = rig.troupe != null ? step + Drift(d, dt) : Drift(d, dt);
            var x = cast; while (hitI < m.hits.Length && t >= m.hits[hitI].t) { var h = m.hits[hitI++]; Fight.In(x, () => { if (x == null) WaySkills.Swing(); bool big = h.flag.Contains("big"); var col = this.col; if (led == null && !Plays) Fx.Sweep(pos + Vector3.up * (1.05f + height + TwoUp.High /* TWO */), a, h.R * mR, Mathf.Min(h.arc, 5.9f), (hitI + chain) % 2 > 0 ? .30f : -.30f, col, big ? .32f : .2f); if (c.id == "brawl" && moveName == "dk0") Fx.Toward(Front(.6f) + Vector3.up * 1.5f, a, 16, Fx.Fire, 11, .5f); int n = Fanned(h.R, h.arc, h.dmg, h.kb, h.lift, big, h.flag.Contains("stun") ? .9f : 0); if (big) { rig.Press(-.35f); Fx.Dust(Front(1), 5, 4); } if (h.flag.Contains("wave") && led == null && !Plays) Fx.Shock(pos, 4.4f, col); if (n > 0 && c.id == "shield" && x == null) HealQuiet(.5f); if (n > 0 && c.id == "druid" && big) AddBark(1); }); if (move != m) return rig.cur; }
            for (int i = 0; i < events.Count; i++) if (events[i].Key > t0 && events[i].Key <= t || t0 == 0 && events[i].Key <= 0) { var e = events[i].Value; Fight.In(x, () => e()); if (move != m) return rig.cur; }
            var p = Rig.Along(m.k, t, from); if (m.spin.Length > 2) { p = (float[])p.Clone(); p[2] += -m.spin[2] * Rig.Smooth(m.spin[0], m.spin[1], t); if (t >= m.spin[1]) p[2] += m.spin[2]; }
            if (moveName != "SL" && (t >= MoveEnd || t >= WalkOn && d.magnitude > .2f && height <= 0 && bufT <= 0)) { bool danced = led != null || drifts; Rehead(); move = null; velocity = danced ? steer : Vector3.zero; speed = velocity.magnitude; if (m.spin.Length > 2) { } } else if (moveName == "SL" && height <= 0 && t > .1f) { move = null; Slam(); }
            return p;
        }
        void Slam() { Around(pos, 3.4f, 30, 8, 3, true); Fx.Shock(pos, 4.2f, Crimson.On ? col : Fx.Gold); Fx.Dust(pos, 16, 6); Fight.Shake(.7f); Sfx.Play("boom"); }
        public void Jump(float v) { vy = v; height = Mathf.Max(height, .02f); }
        public void Hop(Vector3 to) { var o = pos; to.y = 0; pos = to; Game.I.Keep(ref pos); var e = pos; if (UmbraInk.On) { Fx.Burst(o + Vector3.up, 20, Fx.Hex, 4); Fx.Burst(e + Vector3.up, 14, Fx.Hex, 4); Sfx.Play("dodge"); return; } if (GraceInk.On) { GraceInk.Leap(o, e); Sfx.Play("dodge"); return; } if (TroupeInk.On) { TroupeInk.Hopped(o, e); Sfx.Play("dodge"); return; } var hue = Crimson.On ? col : Fx.White; Fx.Burst(o + Vector3.up, 20, hue, 4); if (Crimson.On) Crimson.Ribbon(() => o + Vector3.up, () => e + Vector3.up, .4f); else Fx.Add(.3f, k => Fx.Strip(o + Vector3.up, e + Vector3.up, .4f * (1 - k), .4f * (1 - k), hue, .1f, .7f * (1 - k))); Sfx.Play("dodge"); }
    }
}
