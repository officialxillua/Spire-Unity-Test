// Jerry Jr, a hero of his own who goes along with whoever calls him (Owen, 31 December). Everything here knows nothing of Unity, so that it can be tried alone:
// the data he is made of (SpireData/decisions.json), what he does when (JerryMind), how hard he hits and when he holds back (JerryRules), his levels (JerryBook),
// his diary (JerryOuting, JerryDiary), what he says (JerryTongue), the words to the others (JerryWord, JerryAt) and who has him when two call (JerryClaims).
// Jerry.cs lays it on the game.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace SpireTest
{
    // ================ decisions.json ================
    /// one ability as he uses it. move: whose movement it borrows. kind: taunt, ward, heal, charge, smite, throw, banner, judge. cost: points it takes to learn
    [Serializable] public class JerrySkill { public string id = "", name = "", move = "", kind = ""; public int cost = 1, most = 3; public float cd = 10, dmg, r = 4, s = 4, part = .5f; }
    [Serializable] public class JerryLine { public string when = "", say = ""; }
    [Serializable] public class JerryHabits
    {
        // walking: beside, behind, when he starts after his friend, from where he runs, from where he comes round anew
        public float side = 1.7f, back = 1.3f, loose = 1.2f, run = 5, lost = 34;
        // fighting: how far from his friend he looks for enemies, how far when he waits, how far when told to fight; whoever has less life than low is low; below tired he steps back himself
        public float guard = 14, guardWait = 6, guardFight = 18, low = .45f, tired = .22f;
        // how often he sees a blow coming and lifts the shield, how often he parries it, what part of a blocked one still hurts, how long he keeps the shield up, pause between two rows of blows
        public float block = .5f, parry = .12f, blocked = .3f, blockFor = .9f, pause = .55f;
        // his blows against those of a player; more life for bosses while he is there; below this part of a boss's life he leaves the last blow to a friend
        public float share = .6f, bossLife = 1.12f, bossLast = .03f;
        // beaten: how long he lies, how long when somebody helps, with how much life he gets up, how much comes back a second in peace
        public float rest = 20, helped = 1.2f, up = .5f, mend = .05f;
        // leisure: after so many seconds of nothing, how far he goes to a fire or to water; half a helper at the line of a giant
        public float idle = 12, leisure = 14, line = .42f;
        // talking: at least and at most so many seconds between two lines, and no line twice within so many
        public float talkLeast = 50, talkMost = 160, again = 3600;
    }
    [Serializable] public class JerryWays
    {
        public string name = "Jerry Jr"; public string[] learn = new string[0], prefer = new string[0]; public JerryHabits habits = new JerryHabits(); public JerrySkill[] skills = new JerrySkill[0]; public JerryLine[] lines = new JerryLine[0];
        public JerrySkill Skill(string id) { foreach (var s in skills) if (s != null && s.id == id) return s; return null; }
        /// what is wrong with the file, in words; empty: nothing. A wrong number is put right, a wrong name is left out
        public List<string> Mend()
        {
            var bad = new List<string>(); if (string.IsNullOrEmpty(name) || name.Length > 18) { bad.Add("name"); name = "Jerry Jr"; } learn = learn ?? new string[0]; prefer = prefer ?? new string[0]; skills = skills ?? new JerrySkill[0]; lines = lines ?? new JerryLine[0]; var h = habits = habits ?? new JerryHabits();
            var S = new List<JerrySkill>(); foreach (var s in skills) { if (s == null || string.IsNullOrEmpty(s.id) || Array.IndexOf(Kinds, s.kind) < 0 || Array.IndexOf(JerryAt.Moves, s.move) < 1) { bad.Add("skill " + (s == null ? "" : s.id)); continue; } s.cost = Math.Max(1, s.cost); s.cd = In(s.cd, 2, 120); s.dmg = In(s.dmg, 0, 80); s.r = In(s.r, 1, 14); s.s = In(s.s, 0, 12); s.part = In(s.part, 0, 1); s.most = Math.Max(1, Math.Min(8, s.most)); S.Add(s); } skills = S.ToArray();
            foreach (var id in learn) if (Skill(id) == null) bad.Add("learn " + id); foreach (var id in prefer) if (Skill(id) == null) bad.Add("prefer " + id);
            h.side = In(h.side, .8f, 4); h.back = In(h.back, 0, 4); h.loose = In(h.loose, .4f, 4); h.run = In(h.run, 2, 15); h.lost = In(h.lost, 20, 80); h.guard = In(h.guard, 4, 24); h.guardWait = In(h.guardWait, 2, 24); h.guardFight = In(h.guardFight, 4, 28); h.low = In(h.low, 0, 1); h.tired = In(h.tired, 0, .6f);
            h.block = In(h.block, 0, .85f); h.parry = In(h.parry, 0, .4f); h.blocked = In(h.blocked, .1f, 1); h.blockFor = In(h.blockFor, .3f, 2); h.pause = In(h.pause, .2f, 3); h.share = In(h.share, .1f, .8f); h.bossLife = In(h.bossLife, 1, 1.5f); h.bossLast = In(h.bossLast, .01f, .3f);
            h.rest = In(h.rest, 5, 60); h.helped = In(h.helped, .5f, 10); h.up = In(h.up, .2f, 1); h.mend = In(h.mend, 0, .2f); h.idle = In(h.idle, 3, 120); h.leisure = In(h.leisure, 3, 20); h.line = In(h.line, 0, .5f); h.talkLeast = In(h.talkLeast, 10, 3600); h.talkMost = In(h.talkMost, h.talkLeast, 7200); h.again = In(h.again, 0, 86400); return bad;
        }
        public static readonly string[] Kinds = { "taunt", "ward", "heal", "charge", "smite", "throw", "banner", "judge" };
        static float In(float v, float lo, float hi) { return float.IsNaN(v) || v < lo ? lo : v > hi ? hi : v; }
    }

    // ================ numbers ================
    public static class JerryRules
    {
        public const int MostLevel = 50; public const float PerLevel = .06f, Hard = .5f, Armour = .7f, Spread = 1.06f;
        /// the same as DB.XpFor
        public static int XpFor(int level) { return (int)Math.Round((120 + 110 * Math.Pow(Math.Max(1, level) - 1, 1.1)) / 10) * 10; }
        /// what he counts as: the lowest of the friends who are near (0: not known)
        public static int Counts(IList<JerryFriend> friends, int n) { int low = MostLevel; bool any = false; for (int i = 0; i < n; i++) if (friends[i].level > 0) { any = true; if (friends[i].level < low) low = friends[i].level; } return any ? low : 1; }
        /// a blow as the game's enemies take it. gear: what the gear of his friend does for a blow (1 none): he is never geared better than the one he is with
        public static float Might(int level, float gear, float share) { return Hard * (1 + PerLevel * (Clamp(level, 1, MostLevel) - 1)) * Math.Max(1, gear) * share; }
        /// what a blow takes of his 100. floor: how hard the place hits; gear: what the gear of his friend keeps off (1 none, smaller is better)
        public static float Takes(float dmg, float floor, int level, float gear) { return Math.Max(1, dmg * Math.Max(.1f, floor) * Math.Max(.2f, Math.Min(1, gear)) / (1 + PerLevel * (Clamp(level, 1, MostLevel) - 1)) * Armour); }
        /// how much of this blow he lands. The last blow on a boss is a friend's, as long as one stands; and what no friend has struck he does not finish either, or one could stand still and let him earn.
        /// more: by how much the game may still raise it (an enemy that is stunned, open, marked)
        public static float Blow(float dmg, float hp, float max, bool boss, bool touched, bool friendStands, float last, float more)
        {
            if (!friendStands || !boss && touched) return dmg; float left = boss ? hp - Math.Max(1, max * last) : hp - 1; if (left < 1) return 0; return Math.Min(dmg, left / (Spread * Math.Max(1, more)));
        }
        /// experience for a beaten enemy he took part in
        public static int Worth(bool boss, int wild, int floor) { return wild > 0 ? Math.Max(1, wild / 2) : (int)Math.Round((boss ? 120 : 10) * (1 + .25f * (Math.Max(1, floor) - 1))); }
        static int Clamp(int v, int lo, int hi) { return v < lo ? lo : v > hi ? hi : v; }
    }

    // ================ levels and points ================
    /// what is kept of him on this PC (persistentDataPath/jerry.json)
    [Serializable] public class JerryBook
    {
        public int level = 1, xp; public string[] learnt = new string[0]; public int fights, falls, outings;
        public bool Has(string id) { return Array.IndexOf(learnt, id) >= 0; }
        public int Points(JerryWays w) { int n = level - 1; foreach (var id in learnt) { var s = w.Skill(id); n -= s != null ? s.cost : 1; } return Math.Max(0, n); }
        /// levels gained
        public int Gain(int n) { int up = 0; if (n <= 0) return 0; if (level >= JerryRules.MostLevel) return 0; xp += n; while (level < JerryRules.MostLevel && xp >= JerryRules.XpFor(level)) { xp -= JerryRules.XpFor(level); level++; up++; } if (level >= JerryRules.MostLevel) xp = 0; return up; }
        /// spends points, but only on what decisions.json names, in that order. Without a decision they wait. Gives back what is new
        public List<JerrySkill> Study(JerryWays w)
        {
            var got = new List<JerrySkill>(); foreach (var id in w.learn) { if (Has(id)) continue; var s = w.Skill(id); if (s == null) continue; if (Points(w) < s.cost) break; var l = new string[learnt.Length + 1]; Array.Copy(learnt, l, learnt.Length); l[learnt.Length] = id; learnt = l; got.Add(s); } return got;
        }
        /// does a decision wait to be made? (points, and nothing named that he does not have)
        public bool Waits(JerryWays w) { if (Points(w) < 1) return false; foreach (var id in w.learn) if (!Has(id) && w.Skill(id) != null) return false; return true; }
        public void Mend() { level = Math.Max(1, Math.Min(JerryRules.MostLevel, level)); xp = Math.Max(0, xp); var l = new List<string>(); if (learnt != null) foreach (var s in learnt) if (!string.IsNullOrEmpty(s) && !l.Contains(s)) l.Add(s); learnt = l.ToArray(); }
    }

    // ================ what he sees, and what he does ================
    public enum JerryOrder { Follow, Wait, Fight, Hold }
    public enum JerryDoes { Stand, Walk, Strike, Skill, Block, Down, Look, Fire, Fish }
    public class JerryFriend { public int id, level; public float x, z, a, speed, hp = 1; public bool down, caller; }
    /// at: whom it goes for, a place in the list of friends; Me, or Nobody. wind: seconds until its blow falls, below nought: none. leave: he may not hurt it any further
    public class JerryFoe { public const int Me = -1, Nobody = -2; public object tag; public float x, z, r, hp, max, wind; public bool boss, hunting, touched, proud, leave, strong; public int at; }
    public class JerrySees
    {
        public double now; public float x, z, a; public readonly JerryFriend[] friends = new JerryFriend[12]; public readonly JerryFoe[] foes = new JerryFoe[32]; public int nFriends, nFoes; public JerryOrder order; public float postX, postZ; public bool fire, water, rides, swinging, safe; public float fireX, fireZ, waterX, waterZ;
        public JerrySees() { for (int i = 0; i < friends.Length; i++) friends[i] = new JerryFriend(); for (int i = 0; i < foes.Length; i++) foes[i] = new JerryFoe(); }
        public JerryFriend Caller { get { for (int i = 0; i < nFriends; i++) if (friends[i].caller) return friends[i]; return null; } }
    }
    public class JerryPlan { public JerryDoes does; public int foe = -1, skill = -1; public float x, z, face, speed; public bool turns; public string thought = ""; }

    public class JerryMind
    {
        public readonly JerryWays W; public readonly JerryBook B; readonly Random rnd; public readonly JerryPlan Plan = new JerryPlan(); public float Hp = 1; public bool Down { get { return down > 0; } } public float DownLeft { get { return down; } }
        float down, blockFor, pause, hurtAgo = 99, still, side = 1, lastX, lastZ; bool moving, parries; int row; object target, windOf; double sideAt; readonly Dictionary<string, double> ready = new Dictionary<string, double>();
        public const float Reach = 1.9f, Foot = 5.3f, Fast = 9.2f, StrideWalk = 1.7f;
        public JerryMind(JerryWays w, JerryBook b, Random rnd) { W = w; B = b; this.rnd = rnd; }
        static float Dist(float ax, float az, float bx, float bz) { float x = ax - bx, z = az - bz; return (float)Math.Sqrt(x * x + z * z); }
        static float Yaw(float x, float z) { return (float)Math.Atan2(x, z); }
        public bool Blocking { get { return blockFor > 0 && down <= 0; } }
        public object Target { get { return target; } }

        // ---- being hit ----
        /// 0 taken, 1 blocked, 2 parried, -1 not at all (he lies). part: of his whole life (a blow that takes 20 of 100 is .2)
        public int Struck(float part, bool heavy, bool acts)
        {
            if (down > 0) return -1; hurtAgo = 0; if (blockFor > 0 && !acts) { if (parries && !heavy) { parries = false; blockFor = 0; return 2; } Hp -= part * (heavy ? Math.Min(1, W.habits.blocked * 2) : W.habits.blocked); if (Hp > 0) return 1; } else Hp -= part;
            if (Hp <= 0) Fall(); return 0;
        }
        public void Fall() { Hp = 0; down = W.habits.rest; blockFor = 0; target = null; row = 0; B.falls++; }
        /// somebody gives him a hand
        public void Help() { if (down > W.habits.helped) down = W.habits.helped; }
        public void Heal(float part) { if (down <= 0) Hp = Math.Min(1, Hp + part); }
        public void Anew() { Hp = 1; down = 0; blockFor = 0; target = null; ready.Clear(); hurtAgo = 99; still = 0; }

        // ---- abilities ----
        public double Ready(string id) { double t; return ready.TryGetValue(id, out t) ? t : 0; }
        /// he has used it: it rests
        public void Used(JerrySkill s, double now) { ready[s.id] = now + s.cd; pause = W.habits.pause; row = 0; }
        /// a blow was struck. True: there is another one in this row
        public bool Blew() { row++; if (row >= 3) { row = 0; pause = W.habits.pause * (.8f + .6f * (float)rnd.NextDouble()); return false; } return true; }
        public int Row { get { return row; } }
        // the order in which he thinks of them: as decisions.json prefers, then as he learnt them
        int Rank(int n) { int k = 0; foreach (var id in W.prefer) if (B.Has(id)) { if (k++ == n) return Index(id); } foreach (var id in B.learnt) if (Array.IndexOf(W.prefer, id) < 0) { if (k++ == n) return Index(id); } return -2; }
        int Index(string id) { for (int i = 0; i < W.skills.Length; i++) if (W.skills[i].id == id) return i; return -1; }

        // ---- once every tenth of a second ----
        public JerryPlan Think(JerrySees s, float dt)
        {
            var H = W.habits; var P = Plan; P.foe = P.skill = -1; P.turns = false; P.speed = 0; P.x = s.x; P.z = s.z; hurtAgo += dt; pause = Math.Max(0, pause - dt); blockFor = Math.Max(0, blockFor - dt); var me = s.Caller;
            if (down > 0) { down -= dt; P.does = JerryDoes.Down; P.thought = "I lie. I get up in a moment"; if (down > 0) return P; down = 0; Hp = H.up; hurtAgo = 0; }
            if (me == null) { P.does = JerryDoes.Stand; P.thought = "nobody is here"; return P; }
            // whom he looks after: whoever is lowest of those an enemy goes for, otherwise the one who called him
            bool wait = s.order == JerryOrder.Wait; float ax = wait ? s.postX : me.x, az = wait ? s.postZ : me.z, reach = wait ? H.guardWait : s.order == JerryOrder.Fight ? H.guardFight : H.guard; int best = -1, mine = 0, theirs = 0, close = 0; float bs = -1e9f; bool low = false, any = false; JerryFoe coming = null, nearest = null; float nd = 1e9f;
            for (int i = 0; i < s.nFoes; i++)
            {
                var f = s.foes[i]; float da = Dist(f.x, f.z, ax, az) - f.r, d = Dist(f.x, f.z, s.x, s.z) - f.r; if (f.hunting) { if (d < nd) { nd = d; nearest = f; } if (f.at == JerryFoe.Me) mine++; else if (f.at >= 0 && da < reach) theirs++; if (d < 3) close++; if (f.wind >= 0 && f.at == JerryFoe.Me && d < 4.5f && (coming == null || f.wind < coming.wind)) coming = f; }
                bool bad = f.hunting || f.touched; if (!bad && s.order != JerryOrder.Fight || da > reach || s.order == JerryOrder.Hold) continue; any = true; bool hisLow = f.at >= 0 && f.at < s.nFriends && !s.friends[f.at].down && s.friends[f.at].hp < H.low; low |= hisLow;
                float v = -d + (hisLow ? 40 : 0) + (f.at >= 0 ? 10 : 0) + (f.boss ? 4 : 0) + (f.tag == target ? 6 : 0) + (f.touched ? 4 : 0) + (f.hunting ? 8 : 0) - (f.leave ? 14 : 0); if (v > bs) { bs = v; best = i; }
            }
            // the shield: he sees a blow coming or he does not, once for each blow
            if (coming == null) windOf = null; else if (coming.wind < .55f && windOf != coming.tag) { windOf = coming.tag; double x = rnd.NextDouble(); if (x < H.block && !s.swinging) { blockFor = H.blockFor; parries = rnd.NextDouble() < H.parry / Math.Max(.01, H.block); } }
            if (!any && nearest == null && hurtAgo > 5) { Hp = Math.Min(1, Hp + H.mend * dt); }
            if (s.rides) { target = null; return Follow(s, me, dt, true); }
            if (s.order == JerryOrder.Hold && nearest != null && nd < 16) return Holds(s, me, nearest);
            if (best < 0) { target = null; row = 0; if (blockFor > 0 && coming != null) return Shield(s, coming, "a blow is coming"); return wait ? Post(s) : Follow(s, me, dt, false); }
            still = 0; var t = s.foes[best]; target = t.tag; P.foe = best; float D = Dist(t.x, t.z, s.x, s.z) - t.r; P.face = Yaw(t.x - s.x, t.z - s.z); P.turns = true;
            if (Hp < H.tired && s.nFriends > 0 && nd < 5 && AnyStands(s)) { float bx = s.x - nearest.x, bz = s.z - nearest.z, m = Math.Max(.01f, (float)Math.Sqrt(bx * bx + bz * bz)); P.does = JerryDoes.Walk; P.x = s.x + bx / m * 4; P.z = s.z + bz / m * 4; P.speed = Foot * .8f; P.face = Yaw(-bx, -bz); P.thought = "I need a breath"; var h = Choose(s, t, D, mine, theirs, close, low, me, true); if (h >= 0) { P.does = JerryDoes.Skill; P.skill = h; } return P; }
            if (blockFor > 0) return Shield(s, coming ?? t, "behind the shield");
            if (!s.swinging && pause < H.pause * .5f) { int k = Choose(s, t, D, mine, theirs, close, low, me, false); if (k >= 0) { P.does = JerryDoes.Skill; P.skill = k; P.thought = W.skills[k].name; return P; } }
            // between the enemy and whoever it goes for, never on top of a friend
            var who = t.at >= 0 && t.at < s.nFriends ? s.friends[t.at] : me; float gx = t.at == JerryFoe.Me ? s.x - t.x : who.x - t.x, gz = t.at == JerryFoe.Me ? s.z - t.z : who.z - t.z, g = Math.Max(.01f, (float)Math.Sqrt(gx * gx + gz * gz)); gx /= g; gz /= g; float stand = t.r + 1.25f; P.x = t.x + gx * stand; P.z = t.z + gz * stand;
            for (int i = 0; i < s.nFriends; i++) { var f = s.friends[i]; if (f.down || Dist(P.x, P.z, f.x, f.z) > 1.1f) continue; float c = (float)Math.Cos(.95f * side), q = (float)Math.Sin(.95f * side), nx = gx * c - gz * q, nz = gx * q + gz * c; P.x = t.x + nx * stand; P.z = t.z + nz * stand; break; }
            float to = Dist(P.x, P.z, s.x, s.z); bool inReach = D < Reach;
            if (t.leave) { P.does = to > .5f ? JerryDoes.Walk : JerryDoes.Stand; P.speed = Foot; P.thought = t.boss ? "the last blow is yours" : "I hold it. It is yours"; if (to <= .5f && t.at == JerryFoe.Me && t.wind >= 0) blockFor = Math.Max(blockFor, .3f); return P; }
            if (inReach && pause <= 0 && !s.swinging) { P.does = JerryDoes.Strike; P.thought = low ? "off my friend" : t.boss ? "at the big one" : "at it"; return P; }
            P.does = to > (inReach ? .9f : .35f) && !s.swinging ? JerryDoes.Walk : JerryDoes.Stand; P.speed = D > 5 ? Foot * 1.35f : Foot; P.thought = low ? "to whoever is low" : "between them and you"; return P;
        }
        static bool AnyStands(JerrySees s) { for (int i = 0; i < s.nFriends; i++) if (!s.friends[i].down) return true; return false; }
        JerryPlan Shield(JerrySees s, JerryFoe f, string why) { Plan.does = JerryDoes.Block; Plan.face = Yaw(f.x - s.x, f.z - s.z); Plan.turns = true; Plan.thought = why; return Plan; }

        /// the first ability in his order that makes sense just now; -1 none. only: nothing but what helps himself
        int Choose(JerrySees s, JerryFoe t, float D, int mine, int theirs, int close, bool low, JerryFriend me, bool only)
        {
            for (int n = 0; ; n++)
            {
                int i = Rank(n); if (i == -2) return -1; if (i < 0) continue; var k = W.skills[i]; if (Ready(k.id) > s.now) continue; bool good = false; float dm = Dist(s.x, s.z, me.x, me.z);
                switch (k.kind)
                {
                    case "taunt": { if (only) break; int c = 0; bool help = false; for (int j = 0; j < s.nFoes; j++) { var f = s.foes[j]; if (!f.hunting || f.proud || f.at < 0 || Dist(f.x, f.z, s.x, s.z) - f.r > k.r) continue; c++; help |= f.at < s.nFriends && s.friends[f.at].hp < W.habits.low || f.boss; } good = c >= 2 || help; break; }
                    case "ward": good = Hp < .55f && mine > 0 || close >= 3 && mine >= 2 || t.boss && t.wind >= 0 && t.at == JerryFoe.Me && Hp < .8f; break;
                    case "heal": good = me.hp < .6f && !me.down && dm < k.r || Hp < .45f; break;
                    case "banner": good = !only && dm < k.r && (t.boss && D < 5 || close >= 3) && !t.leave; break;
                    case "charge": good = !only && !t.leave && D > 3 && D < 9 && (t.at >= 0 || low); break;
                    case "throw": good = !only && !t.leave && D > 2.5f && D < 11; break;
                    case "smite": good = !only && !t.leave && D < 10 && (low || t.strong || t.boss); break;
                    case "judge": good = !only && !t.leave && D < 2.2f && (close >= 2 || t.strong || t.boss); break;
                }
                if (good) return i;
            }
        }

        // ---- nobody to fight ----
        JerryPlan Post(JerrySees s) { var P = Plan; float d = Dist(s.x, s.z, s.postX, s.postZ); moving = d > (moving ? .3f : 1); P.does = moving ? JerryDoes.Walk : JerryDoes.Stand; P.x = s.postX; P.z = s.postZ; P.speed = d > W.habits.run ? Foot : StrideWalk * 1.4f; P.thought = "I wait here"; return P; }
        JerryPlan Holds(JerrySees s, JerryFriend me, JerryFoe f)
        {
            // behind his friend as seen from the nearest enemy, and further away from it than that
            var P = Plan; float x = me.x - f.x, z = me.z - f.z, m = Math.Max(.01f, (float)Math.Sqrt(x * x + z * z)); P.x = me.x + x / m * 4; P.z = me.z + z / m * 4; float d = Dist(s.x, s.z, P.x, P.z); P.does = d > .8f ? JerryDoes.Walk : blockFor > 0 ? JerryDoes.Block : JerryDoes.Stand; P.speed = Foot * 1.35f; P.face = Yaw(f.x - s.x, f.z - s.z); P.turns = d <= .8f; P.thought = "I hold back"; target = null; return P;
        }
        JerryPlan Follow(JerrySees s, JerryFriend me, float dt, bool rides)
        {
            var H = W.habits; var P = Plan; float wide = rides ? H.side + 1.7f : H.side, back = rides ? H.back + .9f : H.back, sx = (float)Math.Cos(me.a), sz = -(float)Math.Sin(me.a), fx = (float)Math.Sin(me.a), fz = (float)Math.Cos(me.a);
            // the side he is on already, unless he has just changed it
            float on = (s.x - me.x) * sx + (s.z - me.z) * sz; if (s.now > sideAt && Math.Abs(on) > .5f && Math.Sign(on) != Math.Sign(side)) { side = Math.Sign(on); sideAt = s.now + 2.5; }
            float gx = me.x + sx * wide * side - fx * back, gz = me.z + sz * wide * side - fz * back, d = Dist(s.x, s.z, gx, gz), dm = Dist(s.x, s.z, me.x, me.z); bool walks = me.speed > .4f; still = walks || Dist(me.x, me.z, lastX, lastZ) > .5f ? 0 : still + dt; if (walks || still == 0) { lastX = me.x; lastZ = me.z; }
            // in his way: a step to the side, whatever else
            float ahead = (s.x - me.x) * fx + (s.z - me.z) * fz; if (walks && ahead > 0 && ahead < 2 && Math.Abs(on) < .8f) { P.does = JerryDoes.Walk; float q = on >= 0 ? 1 : -1; P.x = s.x + sx * q * 1.6f; P.z = s.z + sz * q * 1.6f; P.speed = Foot; P.thought = "out of your way"; moving = true; return P; }
            // leisure, once his friend has stood for a while
            if (!rides && s.safe && still > H.idle && dm < H.leisure)
            {
                if (s.water) { float w = Dist(s.x, s.z, s.waterX, s.waterZ); P.does = w > .6f ? JerryDoes.Walk : JerryDoes.Fish; P.x = s.waterX; P.z = s.waterZ; P.speed = StrideWalk; P.thought = "fish do not talk"; return P; }
                if (s.fire) { float w = Dist(s.x, s.z, s.fireX, s.fireZ); P.does = w > .5f ? JerryDoes.Walk : JerryDoes.Fire; P.x = s.fireX; P.z = s.fireZ; P.speed = StrideWalk; P.thought = "a fire is a fire"; return P; }
                if (d < 4) { P.does = JerryDoes.Look; P.thought = "I look around"; moving = false; return P; }
            }
            // near enough and his friend stands: he stays where he is, so that he does not dance round him
            bool stay = !walks && dm > 1.1f && dm < wide + back + H.loose; moving = !stay && d > (moving ? .35f : H.loose); if (!moving) { P.does = JerryDoes.Stand; P.thought = "with you"; return P; }
            P.does = JerryDoes.Walk; P.x = gx; P.z = gz; float keep = me.speed + (d - .3f) * 1.3f, most = rides ? 15 : Math.Max(Fast, me.speed * 1.2f); P.speed = Math.Max(StrideWalk, Math.Min(most, d > H.run ? Math.Max(keep, Foot) : keep)); P.thought = "after you"; return P;
        }
    }

    // ================ the way his friend went ================
    /// crumbs every step of the way: where he cannot go straight (doors, stairs, corners) he goes after them
    public class JerryTrail
    {
        const int N = 64; public const float Every = .8f; readonly float[] X = new float[N], Y = new float[N], Z = new float[N]; int n, at; public int Count { get { return Math.Min(n, N); } }
        public void Clear() { n = at = 0; }
        /// true: it was a leap (a gate, a cave), and the old way is worth nothing
        public bool Put(float x, float y, float z) { if (n == 0) { Add(x, y, z); return false; } int i = (n - 1) % N; float dx = x - X[i], dz = z - Z[i], dy = y - Y[i], d = dx * dx + dz * dz; if (d > 64) { Clear(); Add(x, y, z); return true; } if (d > Every * Every || Math.Abs(dy) > .5f) Add(x, y, z); return false; }
        void Add(float x, float y, float z) { X[n % N] = x; Y[n % N] = y; Z[n % N] = z; n++; if (at < n - N) at = n - N; }
        /// begin at the crumb nearest to him
        public void Join(float x, float y, float z) { float b = 1e18f; for (int i = Math.Max(0, n - N); i < n; i++) { float dx = X[i % N] - x, dy = (Y[i % N] - y) * 2, dz = Z[i % N] - z, d = dx * dx + dy * dy + dz * dz; if (d <= b) { b = d; at = i; } } }
        /// where to go next; false: he has come to the end of it
        public bool Next(float x, float z, out float tx, out float ty, out float tz) { tx = x; ty = 0; tz = z; while (at < n) { int i = at % N; float dx = X[i] - x, dz = Z[i] - z; if (dx * dx + dz * dz > .30f * .30f) { tx = X[i]; ty = Y[i]; tz = Z[i]; return true; } at++; } return false; }
    }

    // ================ what he says ================
    public class JerryTongue
    {
        readonly JerryWays W; readonly Random rnd; readonly double[] last; double next; public int Said; public JerryTongue(JerryWays w, Random r) { W = w; rnd = r; last = new double[w.lines.Length]; for (int i = 0; i < last.Length; i++) last[i] = -1e9; }
        /// a line for this moment, or -1. news: something happened (he was called, he fell): it need not wait for the long pause, only for a short one
        public int Pick(string when, double now, bool news)
        {
            if (now < next && !(news && now > next - W.habits.talkLeast + 4)) return -1; int n = 0, got = -1; for (int i = 0; i < W.lines.Length; i++) { var l = W.lines[i]; if (l == null || l.when != when || string.IsNullOrEmpty(l.say) || now - last[i] < W.habits.again) continue; n++; if (rnd.Next(n) == 0) got = i; }
            if (got < 0) return -1; last[got] = now; next = now + W.habits.talkLeast + rnd.NextDouble() * (W.habits.talkMost - W.habits.talkLeast); Said++; return got;
        }
    }

    // ================ the diary ================
    /// one time out with somebody: what is written of it when it ends
    public class JerryOuting
    {
        public readonly List<string> With = new List<string>(), Places = new List<string>(), Learnt = new List<string>(); readonly List<string> beaten = new List<string>(), fell = new List<string>(), by = new List<string>(); readonly List<int> beatenN = new List<int>(), fellN = new List<int>(); string hard = ""; float hardest; public int Ups, Kills;
        static string Clean(string s, int most) { var b = new StringBuilder(); foreach (char c in s ?? "") if (!char.IsControl(c) && c != '|') { b.Append(c); if (b.Length >= most) break; } return b.ToString().Trim(); }
        static void One(List<string> l, string s, int most) { s = Clean(s, 32); if (s != "" && !l.Contains(s) && l.Count < most) l.Add(s); }
        public void Met(string hero) { One(With, hero, 8); } public void At(string place) { One(Places, place, 6); } public void Learns(string skill) { One(Learnt, skill, 6); }
        public void Beat(string what, int n = 1) { Kills += n; what = Clean(what, 32); if (what == "") return; int i = beaten.IndexOf(what); if (i >= 0) beatenN[i] += n; else if (beaten.Count < 40) { beaten.Add(what); beatenN.Add(n); } }
        /// who fell (his own name: "I"), and what did it ("" unknown)
        public void Fell(string who, string why) { who = Clean(who, 24); why = Clean(why, 32); if (who == "") return; int i = -1; for (int k = 0; k < fell.Count; k++) if (fell[k] == who && by[k] == why) i = k; if (i >= 0) fellN[i]++; else if (fell.Count < 8) { fell.Add(who); by.Add(why); fellN.Add(1); } }
        /// a blow he took, as part of his life: the hardest is remembered
        public void Took(string from, float part) { from = Clean(from, 32); if (from != "" && part > hardest) { hardest = part; hard = from; } }
        static string And(List<string> l) { if (l.Count == 0) return ""; if (l.Count == 1) return l[0]; var b = new StringBuilder(); for (int i = 0; i < l.Count; i++) b.Append(i == 0 ? "" : i == l.Count - 1 ? " and " : ", ").Append(l[i]); return b.ToString(); }
        static readonly string[] Months = { "January", "February", "March", "April", "May", "June", "July", "August", "September", "October", "November", "December" };
        public string Write(DateTime d, JerryBook b, JerryWays w)
        {
            var s = new StringBuilder(); s.Append(d.Day).Append(' ').Append(Months[d.Month - 1]).Append(' ').Append(d.Year).Append(". With ").Append(With.Count == 0 ? "nobody" : And(With)).Append('.'); if (Places.Count > 0) s.Append(' ').Append(And(Places)).Append('.');
            if (beaten.Count == 0) s.Append(" Nothing to fight. I did not mind."); else { s.Append(" Beaten: "); var ord = new List<int>(); for (int i = 0; i < beaten.Count; i++) ord.Add(i); ord.Sort((x, y) => beatenN[y] != beatenN[x] ? beatenN[y] - beatenN[x] : x - y); int shown = Math.Min(6, ord.Count); for (int i = 0; i < shown; i++) s.Append(i > 0 ? ", " : "").Append(beatenN[ord[i]]).Append(" x ").Append(beaten[ord[i]]); if (ord.Count > shown) s.Append(" and ").Append(ord.Count - shown).Append(" other kinds"); s.Append('.'); }
            for (int i = 0; i < fell.Count; i++) s.Append(' ').Append(fell[i]).Append(" fell").Append(fellN[i] == 2 ? " twice" : fellN[i] > 2 ? " " + fellN[i] + " times" : "").Append(by[i] != "" ? ", " + by[i] + " did it." : "."); if (fell.Count == 0 && beaten.Count > 0) s.Append(" Nobody fell.");
            if (hard != "") s.Append(" Hardest: ").Append(hard).Append('.'); if (Learnt.Count > 0) s.Append(" Learnt: ").Append(And(Learnt)).Append('.'); int p = b.Points(w); s.Append(" Level ").Append(b.level).Append(", ").Append(p).Append(p == 1 ? " point" : " points").Append(p > 0 ? " waiting." : "."); return s.ToString();
        }
    }
    public static class JerryDiary
    {
        public const int Most = 200; public const string File = "jerry-diary.txt";
        /// the lines of the file with one more at the end, never more than 200
        public static List<string> Add(IList<string> old, string line) { var l = new List<string>(); if (old != null) foreach (var s in old) if (!string.IsNullOrWhiteSpace(s)) l.Add(s); l.Add(line.Replace('\n', ' ').Replace('\r', ' ')); if (l.Count > Most) l.RemoveRange(0, l.Count - Most); return l; }
    }

    // ================ the words to the others ================
    /// who has him, said to everybody in the room: jerry|born|level|name of the hero he is with ; "jerry|-1" he has gone home
    public struct JerryWord
    {
        public const string Kind = "jerry"; public long born; public int level; public string with;
        public string Write() { return born < 0 ? Kind + "|-1" : Kind + "|" + born.ToString(CultureInfo.InvariantCulture) + "|" + level + "|" + Name(with); }
        public static string Name(string s) { var b = new StringBuilder(); foreach (char c in s ?? "") if (!char.IsControl(c) && c != '|' && c != '<' && c != '>' && b.Length < 18) b.Append(c); return b.ToString(); }
        public static bool Is(string m) { return m != null && m.StartsWith(Kind + "|", StringComparison.Ordinal); }
        public static bool Read(string m, out JerryWord w) { w = new JerryWord { born = -1, with = "" }; if (!Is(m) || m.Length > 80) return false; if (m == Kind + "|-1") return true; var q = m.Split('|'); if (q.Length != 4) return false; long b; int l; if (!long.TryParse(q[1], NumberStyles.None, CultureInfo.InvariantCulture, out b) || !int.TryParse(q[2], NumberStyles.None, CultureInfo.InvariantCulture, out l)) return false; w.born = b; w.level = Math.Max(1, Math.Min(JerryRules.MostLevel, l)); w.with = Name(q[3]); return true; }
    }
    /// how he stands, said to those near: jerryat|x|z|y|turn|speed|life|flags|move|nr   places in cm, turn in hundredths, life of 100. nr goes up by one with every move that begins
    public struct JerryAt
    {
        public const string Kind = "jerryat"; public const int Armed = 1, Blocks = 2, Lies = 4, Sits = 8, Fishes = 16, Rides = 32, Hauls = 64;
        /// the movements he has: the place in this list goes over the line, so new ones only at the end. 0: none
        public static readonly string[] Moves = { "", "s1", "s2", "s3", "sk0", "sk1", "sk2", "sT3", "sT4", "sT5", "sT6", "sT7", "sT8", "sT9" };
        public int x, z, y, turn, speed, life, flags, move, nr;
        public string Write() { return Kind + "|" + x + "|" + z + "|" + y + "|" + turn + "|" + speed + "|" + life + "|" + flags + "|" + move + "|" + nr; }
        public static bool Is(string m) { return m != null && m.StartsWith(Kind + "|", StringComparison.Ordinal); } static int In(int v, int lo, int hi) { return v < lo ? lo : v > hi ? hi : v; }
        public static bool Read(string m, out JerryAt w)
        {
            w = new JerryAt(); if (!Is(m) || m.Length > 110) return false; var q = m.Split('|'); if (q.Length != 10) return false; var v = new int[9]; for (int i = 0; i < 9; i++) if (!int.TryParse(q[i + 1], NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out v[i])) return false;
            w.x = In(v[0], -200000, 200000); w.z = In(v[1], -200000, 200000); w.y = In(v[2], -5000, 200000); w.turn = In(v[3], -700, 700); w.speed = In(v[4], 0, 4000); w.life = In(v[5], 0, 100); w.flags = v[6] & 127; w.move = In(v[7], 0, Moves.Length - 1); w.nr = In(v[8], 0, 999); return true;
        }
    }
    /// there is one of him in a room. Every game keeps what the others say; when two have called him at the same moment, the one who called first keeps him, on every PC alike
    public class JerryClaims
    {
        public const double Silent = 16; class One { public long born; public double heard; public int level; public string with; } readonly Dictionary<int, One> all = new Dictionary<int, One>(); readonly List<int> gone = new List<int>();
        public void Hear(int id, JerryWord w, double now) { if (w.born < 0) { all.Remove(id); return; } One o; if (!all.TryGetValue(id, out o)) { if (all.Count > 200) return; all[id] = o = new One(); } o.born = w.born; o.level = w.level; o.with = w.with; o.heard = now; }
        public void Left(int id) { all.Remove(id); } public void Clear() { all.Clear(); }
        /// who of the others has him; 0 nobody
        public int Has(double now, out string with, out int level) { with = ""; level = 1; int id = 0; long b = 0; gone.Clear(); foreach (var e in all) { if (now - e.Value.heard > Silent) { gone.Add(e.Key); continue; } if (id == 0 || First(e.Value.born, e.Key, b, id)) { id = e.Key; b = e.Value.born; with = e.Value.with; level = e.Value.level; } } foreach (int g in gone) all.Remove(g); return id; }
        static bool First(long a, int ia, long b, int ib) { return a != b ? a < b : ia < ib; }
        /// I have called him too: do I keep him?
        public bool Keeps(long born, int me, double now) { string w; int l; int id = Has(now, out w, out l); return id == 0 || First(born, me, all[id].born, id); }
    }

    // ================ orders in the chat ================
    public static class JerryOrders
    {
        /// "Jerry, wait here" or "/jerry fight": 0 follow, 1 wait, 2 fight, 3 hold back, 4 go home, -1 nothing of the kind. Only what begins with his name counts
        public static int Read(string s, string name)
        {
            if (string.IsNullOrEmpty(s)) return -1; s = s.Trim().ToLowerInvariant(); if (s.Length > 60) return -1; if (s[0] == '/') s = s.Substring(1); string n = (name ?? "").ToLowerInvariant(), first = n.Split(' ')[0]; string rest; if (n != "" && Begins(s, n)) rest = s.Substring(n.Length); else if (first != "" && Begins(s, first)) rest = s.Substring(first.Length); else return -1; rest = rest.Trim(' ', ',', '!', '.', ':', '?');
            foreach (var w in rest.Split(' ', ',', '!', '.')) switch (w) { case "follow": case "come": return 0; case "wait": case "stay": return 1; case "fight": case "attack": return 2; case "hold": case "back": case "run": case "retreat": return 3; case "home": case "bye": return 4; } return -1;
        }
        static bool Begins(string s, string n) { return s.StartsWith(n, StringComparison.Ordinal) && (s.Length == n.Length || !char.IsLetterOrDigit(s[n.Length])); }
    }
}
