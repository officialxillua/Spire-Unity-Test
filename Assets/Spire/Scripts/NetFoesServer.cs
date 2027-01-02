// The server's part of the shared enemies, here only for the test run in the editor. Its home is the folder server (NetFoesServer.cs); change it there and copy it.
#if UNITY_EDITOR
// Shared enemies, the server's part (Felix, 30 December). It knows nothing of the game's data: per den (a number the games agree on) it keeps
// the one life, who leads it (runs its mind), who has it awake, and until when it is dead. Plain C#, no packages, .NET Framework 4.8 and .NET 8.
// Everything here is called with the Relay's gate held (Take, Beat, Gone), so nothing is locked again.
// Words: see design.md. All begin with F| and hold whole numbers only.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace SpireServer
{
    class Foes
    {
        public const int MostDens = 4096, MostAwake = 240, Far = 6000 /* cm: beyond it less often */, Reach = 8000 /* cm: a hit from further away is not one */, Silent = 2000, Quick = 15000;
        class Den
        {
            public int id, max, lv, res, hp, leader, x, z, flags; public bool known; public long deadUntil, diedAt, stateAt, hitAt, leadAt, freshBeat = -9; public string state;
            public readonly Dictionary<int, int> near = new Dictionary<int, int>(); // who has it awake, and how much life each took
        }
        class Who { public int level = 1; public readonly Bucket words = new Bucket(60, 120), hits = new Bucket(12, 24); public readonly HashSet<int> dens = new HashSet<int>(); }
        readonly Dictionary<int, Den> dens = new Dictionary<int, Den>(); readonly Dictionary<int, Who> who = new Dictionary<int, Who>(); readonly Random luck = new Random(); int mark; bool marked;
        readonly Dictionary<int, StringBuilder> outs = new Dictionary<int, StringBuilder>(); readonly List<int> tmp = new List<int>(); long beatN;
        public long Hits, Kills, Refused; public int Dens { get { return dens.Count; } } public int Sharing { get { return who.Count; } }

        static bool Num(string s, int lo, int hi, out int v) { return int.TryParse(s, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out v) && v >= lo && v <= hi; }
        static int In(int v, int lo, int hi) { return v < lo ? lo : v > hi ? hi : v; }
        static void Say(Player p, string s) { if (p != null && p.line != null) p.line.Say(s); }
        static Player Of(Room r, int id) { Player p; return r.all.TryGetValue(id, out p) && p.line != null ? p : null; }
        void Near(Room r, Den d, string s, int but = 0) { foreach (var id in d.near.Keys) if (id != but) Say(Of(r, id), s); }
        void All(Room r, string s) { foreach (var id in who.Keys) Say(Of(r, id), s); }
        static string Lead(Den d) { return "F|l|" + d.id + "|" + d.leader + "|" + d.hp + "|" + d.max; }
        public static int Cap(int level) { return 400 + 150 * In(level, 1, 250); }

        /// one word of a player, without the F| in front. Never throws; what it does not understand costs points
        public void Take(Room r, Player p, string rest)
        {
            try { if (!Word(r, p, rest)) { p.bad += 5; Refused++; } }
            catch (FormatException) { p.bad += 5; } catch (IndexOutOfRangeException) { p.bad += 5; } catch (ArgumentException) { p.bad += 5; } catch (OverflowException) { p.bad += 5; }
        }
        bool Word(Room r, Player p, string rest)
        {
            if (rest.Length < 3 || rest[1] != '|' || rest.Length > 2000) return false; var q = rest.Split('|'); long now = Relay.Now; Who w; who.TryGetValue(p.id, out w); int den, a, b; Den d;
            if (rest[0] == 'h')
            {
                int n, m, lv; if (q.Length != 4 || !Num(q[1], 0, MostDens, out n) || !Num(q[2], int.MinValue, int.MaxValue, out m) || !Num(q[3], 1, 99, out lv)) return false;
                if (w != null) Drop(r, p.id); if (who.Count == 0) marked = false; /* the first one who shares says what the world looks like */ if (!marked) { marked = true; mark = m; }
                if (mark != m || who.Count >= 64) { Say(p, "F|h|0|" + now); return true; } who[p.id] = new Who { level = lv }; Say(p, "F|h|1|" + now);
                var s = new StringBuilder("F|z"); foreach (var e in dens.Values) if (e.deadUntil > now) { s.Append('|').Append(e.id).Append(',').Append(e.deadUntil - now); if (s.Length > 1800) { Say(p, s.ToString()); s.Length = 3; } } if (s.Length > 3) Say(p, s.ToString()); return true;
            }
            if (w == null) return true; /* said before the hello, or after a no: not shared, costs nothing */ if (!w.words.Take()) { p.bad++; return true; }
            if (rest[0] == 's') return States(r, p, q, now);
            if (q.Length < 2 || !Num(q[1], 0, MostDens - 1, out den)) return false; dens.TryGetValue(den, out d);
            switch (rest[0])
            {
                case 'c':
                    {
                        int max, lv, res, x, z, hp = 0; if (q.Length < 7 || q.Length > 8 || !Num(q[2], 1, 2000000, out max) || !Num(q[3], 0, 999, out lv) || !Num(q[4], 1, int.MaxValue, out res) || !Num(q[5], -200000, 200000, out x) || !Num(q[6], -200000, 200000, out z) || q.Length == 8 && !Num(q[7], 0, 2000000, out hp)) return false;
                        if (d == null) { if (dens.Count >= MostDens) return true; dens[den] = d = new Den { id = den }; }
                        if (d.deadUntil > now) { if (now - d.diedAt < Quick) { Say(p, "F|n|" + den + "|" + (d.deadUntil - now)); return true; } d.deadUntil = 0; All(r, "F|z|" + den + ",0"); /* a quest wants it sooner: back for all */ }
                        if (d.near.Count == 0) { d.max = max; d.lv = lv; d.res = In(res, 5, 86400); d.hp = hp > 0 ? Math.Min(hp, max) : max; d.x = x; d.z = z; d.state = null; d.flags = 0; d.known = true; d.leader = p.id; d.leadAt = d.stateAt = now; d.hitAt = 0; }
                        else if (max != d.max) p.bad += 2; /* his game has other numbers: the first one's count */
                        if (!d.near.ContainsKey(p.id)) { if (w.dens.Count >= MostAwake) return true; d.near[p.id] = 0; w.dens.Add(den); }
                        Say(p, Lead(d)); if (d.state != null && d.leader != p.id) Say(p, "F|s|" + d.state); return true;
                    }
                case 'r': if (q.Length != 2) return false; if (d != null && w.dens.Remove(den)) Leave(r, d, p.id); return true;
                case 'x':
                    {
                        int dmg, yaw, kb, lift, big, seq; if (q.Length != 8 || !Num(q[2], 1, 100000000, out dmg) || !Num(q[3], -700, 700, out yaw) || !Num(q[4], -1000, 1000, out kb) || !Num(q[5], -1000, 1000, out lift) || !Num(q[6], 0, 1, out big) || !Num(q[7], 0, 999999, out seq)) return false;
                        bool ok = d != null && d.deadUntil <= now && d.near.ContainsKey(p.id) && p.place == 0 && w.hits.Take();
                        if (ok && d.state != null) { long dx = p.x - d.x, dz = p.z - d.z; if (dx * dx + dz * dz > (long)Reach * Reach) ok = false; }
                        if (ok && dmg > Cap(w.level)) { ok = false; p.bad += 5; Refused++; }
                        if (!ok) { Say(p, "F|x|" + den + "|" + p.id + "|0|" + (d != null && d.deadUntil <= now ? d.hp : 0) + "|0|0|0|0|" + seq); return true; } // so that his game knows it did not count
                        d.hp -= dmg; d.near[p.id] = (int)Math.Min(int.MaxValue, (long)d.near[p.id] + dmg); d.hitAt = now; Hits++;
                        if (d.leader != p.id && (d.flags & 1) == 0 && now - d.leadAt > 400) { d.leader = p.id; d.leadAt = d.stateAt = now; Near(r, d, Lead(d)); } // a calm one turns to whoever hits it
                        Near(r, d, "F|x|" + den + "|" + p.id + "|" + dmg + "|" + Math.Max(0, d.hp) + "|" + yaw + "|" + kb + "|" + lift + "|" + big + "|" + seq);
                        if (d.hp <= 0) Kill(r, d, p.id, now); return true;
                    }
                case 'e': if (q.Length != 5 || !Num(q[2], 1, 3, out int kind) || !Num(q[3], 0, 60000, out a) || !Num(q[4], 0, 60000, out b)) return false; if (d != null && d.deadUntil <= now && d.near.ContainsKey(p.id) && d.leader != p.id) Say(Of(r, d.leader), "F|e|" + den + "|" + kind + "|" + a + "|" + b); return true;
                case 'a': if (q.Length != 2) return false; if (d != null && d.deadUntil <= now && d.near.ContainsKey(p.id) && d.leader != p.id && (d.flags & 1) == 0 && now - d.leadAt > 1000) { d.leader = p.id; d.leadAt = d.stateAt = now; Near(r, d, Lead(d)); } return true;
                case 'g': if (q.Length != 2) return false; if (d != null && d.leader == p.id) Pass(r, d, p.id, true, now); return true;
            }
            return false;
        }

        // F|s|time|den,x,z,turn,state,blow,nr,t,flags,speed,height|...
        bool States(Room r, Player p, string[] q, long now)
        {
            int tm; if (q.Length < 3 || q.Length > 60 || !Num(q[1], 0, int.MaxValue, out tm)) return false;
            for (int i = 2; i < q.Length; i++)
            {
                var v = Words.Ints(q[i], 11); if (v == null || v[0] < 0 || v[0] >= MostDens) return false; Den d; if (!dens.TryGetValue(v[0], out d) || d.leader != p.id || d.deadUntil > now) continue; /* the lead went on a moment ago: not his fault */
                v[1] = In(v[1], -200000, 200000); v[2] = In(v[2], -200000, 200000); v[3] = In(v[3], -700, 700); v[4] = In(v[4], 0, 15); v[5] = In(v[5], 0, 255); v[6] = In(v[6], 0, 99); v[7] = In(v[7], 0, 60000); v[8] = In(v[8], 0, 255); v[9] = In(v[9], 0, 4000); v[10] = In(v[10], 0, 5000);
                d.x = v[1]; d.z = v[2]; d.flags = v[8]; d.state = string.Join(",", v) + "," + tm; d.stateAt = now; d.freshBeat = beatN;
            }
            return true;
        }

        void Kill(Room r, Den d, int by, long now)
        {
            long ms = (long)(d.res * 1000.0 * (.85 + .35 * luck.NextDouble())); d.deadUntil = now + ms; d.diedAt = now; d.hp = 0; Kills++;
            var s = new StringBuilder("F|k|").Append(d.id).Append('|').Append(ms).Append('|').Append(by).Append('|'); bool first = true; foreach (var e in d.near) if (e.Value > 0) { if (!first) s.Append(','); first = false; s.Append(e.Key); }
            Near(r, d, s.ToString()); foreach (var id in d.near.Keys) { Who w; if (who.TryGetValue(id, out w)) w.dens.Remove(d.id); } string z = "F|z|" + d.id + "," + ms; foreach (var id in who.Keys) if (!d.near.ContainsKey(id)) Say(Of(r, id), z);
            d.near.Clear(); d.leader = 0; d.state = null; d.flags = 0;
        }
        // somebody has it awake no longer
        void Leave(Room r, Den d, int id)
        {
            d.near.Remove(id); if (d.near.Count == 0) { d.leader = 0; d.state = null; if (d.deadUntil <= Relay.Now) dens.Remove(d.id); /* nobody sees it: it is as new for the next one */ return; }
            if (d.leader == id) Pass(r, d, id, false, Relay.Now);
        }
        // the lead goes on: who took most life first, else who stands nearest. stay: the old one keeps it if nobody else can
        void Pass(Room r, Den d, int from, bool stay, long now)
        {
            int best = 0, most = -1; long bd = long.MaxValue; foreach (var e in d.near) { if (e.Key == from) continue; var o = Of(r, e.Key); if (o == null) continue; long dx = o.x - d.x, dz = o.z - d.z, D = dx * dx + dz * dz; if (e.Value > most || e.Value == most && D < bd) { most = e.Value; bd = D; best = e.Key; } }
            if (best == 0) { if (stay) { d.stateAt = now; return; } best = 0; } if (best == d.leader) return; d.leader = best; d.leadAt = d.stateAt = now; if (best != 0) Near(r, d, Lead(d));
        }
        /// somebody left, or lost the line: what he had awake is his no longer
        public void Gone(Room r, int id) { if (who.ContainsKey(id)) Drop(r, id); }
        void Drop(Room r, int id) { Who w; if (!who.TryGetValue(id, out w)) return; who.Remove(id); foreach (var n in w.dens) { Den d; if (dens.TryGetValue(n, out d)) Leave(r, d, id); } }

        /// twenty times a second: the leaders' states to those who have the den awake; twice a second: leads that fell silent, calm ones heal, the dead come back
        public void Beat(Room r)
        {
            beatN++; long now = Relay.Now; if (who.Count == 0) { if (dens.Count > 0 && beatN % 200 == 0) { tmp.Clear(); foreach (var d in dens.Values) if (d.deadUntil <= now) tmp.Add(d.id); foreach (var n in tmp) dens.Remove(n); } return; }
            if (beatN % 10 == 0)
            {
                tmp.Clear(); foreach (var id in who.Keys) if (Of(r, id) == null) tmp.Add(id); foreach (var id in tmp) Drop(r, id);
                tmp.Clear(); foreach (var d in dens.Values)
                {
                    if (d.deadUntil > 0 && d.deadUntil <= now) { d.deadUntil = 0; if (d.near.Count == 0) tmp.Add(d.id); continue; } if (d.near.Count == 0) { if (d.deadUntil == 0) tmp.Add(d.id); continue; } if (d.deadUntil > now) continue;
                    if (d.leader == 0 || Of(r, d.leader) == null || now - d.stateAt > Silent) Pass(r, d, d.leader, Of(r, d.leader) != null, now);
                    if (d.hp < d.max && (d.flags & 1) == 0 && now - d.hitAt > 3000) { d.hp = Math.Min(d.max, d.hp + Math.Max(1, d.max / 20)); Near(r, d, Lead(d)); }
                }
                foreach (var n in tmp) dens.Remove(n);
            }
            foreach (var d in dens.Values)
            {
                if (d.state == null || d.freshBeat < beatN - 4) continue; bool fresh = d.freshBeat >= beatN - 1, turn = (beatN + d.id) % 4 == 0;
                foreach (var id in d.near.Keys)
                {
                    if (id == d.leader) continue; var o = Of(r, id); if (o == null) continue; long dx = o.x - d.x, dz = o.z - d.z; bool far = dx * dx + dz * dz > (long)Far * Far; if (far ? !turn : !fresh) continue;
                    StringBuilder b; if (!outs.TryGetValue(id, out b)) outs[id] = b = new StringBuilder(); if (b.Length == 0) b.Append("F|s"); b.Append('|').Append(d.state);
                }
            }
            foreach (var e in outs) if (e.Value.Length > 0) { var o = Of(r, e.Key); if (o != null) { o.line.Say(e.Value.ToString(), true); Out += e.Value.Length; } e.Value.Length = 0; }
            if (outs.Count > 80) outs.Clear();
        }
        public long Out;
    }
}
#endif
