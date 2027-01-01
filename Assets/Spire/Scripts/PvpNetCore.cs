// Players fighting players, the game's side of the line without Unity (Anton, 31 December): what this game wishes (the switch, a mark, a blow) and what
// the server says stands. The server decides everything; this file only asks, listens and remembers. The words are listed in NetPvpServer.cs, the rules are PvpRule.
// What stands is said by the server again and again, so a word that is lost on the way heals by itself; the wish is said again every two seconds for the same reason.
// Pvp.cs lays it onto the game; the test runs it against the real server. For one thread, the game's own.
using System;
using System.Collections.Generic;
using System.Globalization;
using SpireRules;

namespace SpireTest
{
    /// another player, as the server says he stands for me
    public class PvpOther
    {
        public int id, level, flags, why, nr, ms; public double at; internal bool seen;
        public bool On { get { return (flags & 1) != 0; } } public bool Mine { get { return (flags & 2) != 0; } } public bool MarksMe { get { return (flags & 4) != 0; } } public bool Counts { get { return (flags & 8) != 0; } }
        /// I can hurt him now
        public bool Open { get { return PvpRule.Marks ? (flags & 6) != 0 && ((flags & 4) != 0 || (flags & 8) != 0) : (flags & 1) != 0 && why == 0; } }
        /// one look: he and I could fight (he can be marked, or a mark stands between us)
        public bool Red { get { return (flags & 6) != 0 || (flags & 1) != 0 && why == 0; } }
    }
    /// something that happened, for the game to show. kind: PvpRule.Ev..., and Hit, Effect, No below
    public struct PvpNote { public const int Hit = 10, Effect = 11, No = 12; public int kind, by, on, a, b, c, d, e, why; }

    public class PvpNet
    {
        readonly Action<string> send; public bool Has { get; private set; } public bool Heard_ { get; private set; }
        /// the switch as the player wants it, and the hero's level
        public bool Want; public int Level = 1;
        /// as the server says: 0 off, 1 on, 2 on and going off in OffIn seconds
        public int State, OffIn, Life = 100, Falls, Shield, Mark, MarkMs; public bool Safe;
        /// the server says players fight on the floor where this hero is. false: nothing of it is shown
        public bool Open;
        public readonly Dictionary<int, PvpOther> Others = new Dictionary<int, PvpOther>(); public readonly Queue<PvpNote> Notes = new Queue<PvpNote>();
        readonly List<int> gone = new List<int>(); readonly HashSet<int> alerted = new HashSet<int>(); double wishAt = -1e9, ackAt = -1e9, markAt = -1e9; int seq, seenFalls = -1, wantMark, lastBy; bool unmark;
        public long Sent; public PvpNet(Action<string> send) { this.send = send; }
        void Say(string s) { Sent += s.Length; send(s); }
        static int N(string s) { return int.Parse(s, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture); }
        static int I(float v, int lo, int hi) { if (float.IsNaN(v) || float.IsInfinity(v)) return 0; double r = Math.Round(v); return r < lo ? lo : r > hi ? hi : (int)r; }
        void Note(int kind, int by, int on, int a = 0, int b = 0, int c = 0, int d = 0, int e = 0, int why = 0) { if (Notes.Count < 200) Notes.Enqueue(new PvpNote { kind = kind, by = by, on = on, a = a, b = b, c = c, d = d, e = e, why = why }); }

        /// the line stands. knows: what the server's welcome said it knows. same: it is the place I had before the line broke
        public void Begin(string knows, bool same, int me) { Me = me; Cut = -1; Has = knows == PvpRule.Welcome; Heard_ = false; wishAt = -1e9; if (!same) { seenFalls = -1; alerted.Clear(); } Clear(); }
        /// the line broke, or it is no server's line: nothing of this exists
        public void Lost() { Has = Heard_ = false; Clear(); }
        void Clear() { State = OffIn = Shield = Mark = MarkMs = 0; Safe = Open = false; Others.Clear(); wantMark = 0; unmark = false; }

        /// once a picture
        public void Tick(double now)
        {
            if (!Has) return; bool differs = !Heard_ || Want != (State == 1);
            if (now - wishAt >= (differs ? 500 : 2000)) { wishAt = now; Say("V|w|" + (Want ? 1 : 0) + "|" + (Level < 1 ? 1 : Level > PvpRule.MostLevel ? PvpRule.MostLevel : Level)); }
            if (wantMark != 0 && now - markAt >= 700) { if (Mark == wantMark || now - markAt > 4000 && markAt > 0 && tries > 3) wantMark = 0; else { markAt = now; tries++; Say("V|m|" + wantMark); } }
            if (unmark && now - markAt >= 700) { if (Mark == 0 || tries > 4) unmark = false; else { markAt = now; tries++; Say("V|u|0"); } }
        }
        int tries;
        /// mark somebody: the server answers in how I stand (Mark), or says why not (a note No)
        public void MarkHim(int id) { if (!Has || Mark != 0) return; wantMark = id; unmark = false; tries = 0; markAt = -1e9; }
        public void Unmark() { if (!Has || Mark == 0) return; unmark = true; wantMark = 0; tries = 0; markAt = -1e9; }
        /// a blow of mine at somebody. What it took comes back as a note Hit with the same number
        public int Hit(int id, float dmg, float yaw, float kb, float lift, bool big)
        {
            if (!Has) return -1; seq = (seq + 1) % 1000000; Say("V|x|" + id + "|" + I(dmg, 1, 100000000) + "|" + I(Wrap(yaw) * 100, -700, 700) + "|" + I(kb * 10, -1000, 1000) + "|" + I(lift * 10, -1000, 1000) + "|" + (big ? 1 : 0) + "|" + seq); return seq;
        }
        static float Wrap(float a) { if (float.IsNaN(a) || float.IsInfinity(a)) return 0; a %= 6.2831853f; return a > 3.1415927f ? a - 6.2831853f : a < -3.1415927f ? a + 6.2831853f : a; }
        /// 1 stun (seconds), 2 slow (part, seconds), 3 pull (metres x, z)
        public void Effect(int id, int kind, float a, float b) { if (!Has) return; Say("V|e|" + id + "|" + kind + "|" + (kind == 1 ? I(a * 1000, 0, 60000) : kind == 2 ? I(a * 100, 0, 100) : I(a * 100, -60000, 60000)) + "|" + (kind == 1 ? 0 : kind == 2 ? I(b * 1000, 0, 60000) : I(b * 100, -60000, 60000))); }

        /// one word of the server that begins with V. Never throws
        public void Heard(string m, double now)
        {
            try { Word(m, now); } catch (FormatException) { } catch (IndexOutOfRangeException) { } catch (OverflowException) { }
        }
        void Word(string m, double now)
        {
            if (!Has || m.Length < 5 || m[3] != '|') return; var q = m.Split('|');
            switch (m[2])
            {
                case 's':
                    {
                        if (q.Length < 10) return; int st = N(q[2]), falls = N(q[5]), mark = N(q[7]); OffIn = N(q[3]); { int l = N(q[4]); if (Heard_ && l < Life) Cut = Cut < 0 || l < Cut ? l : Cut; Life = l; } Shield = N(q[6]); MarkMs = N(q[8]); Safe = q[9] == "1"; Open = q.Length > 10 && q[10] == "1"; State = st < 0 || st > 2 ? 0 : st; Heard_ = true;
                        if (seenFalls < 0) seenFalls = falls; else if (falls > seenFalls) { seenFalls = falls; Note(PvpRule.EvFall, lastBy, 0); } Falls = falls; Mark = mark; if (mark != 0 && mark == wantMark) wantMark = 0; break;
                    }
                case 'o':
                    {
                        foreach (var o in Others.Values) o.seen = false;
                        for (int i = 2; i < q.Length && i < 130; i++)
                        {
                            var v = q[i].Split(','); if (v.Length < 6) continue; int id = N(v[0]); PvpOther o; if (!Others.TryGetValue(id, out o)) { if (Others.Count > 200) continue; Others[id] = o = new PvpOther { id = id }; }
                            o.level = N(v[1]); o.flags = N(v[2]); o.why = N(v[3]); o.nr = N(v[4]); o.ms = N(v[5]); o.at = now; o.seen = true;
                            if (o.MarksMe && o.nr > 0) { if (alerted.Add(o.nr)) { if (alerted.Count > 500) alerted.Clear(); Note(PvpRule.EvAlert, id, 0, o.level, o.ms, o.nr); ackAt = -1e9; } if ((o.flags & 16) != 0 && now - ackAt >= 400) { ackAt = now; Say("V|a|" + o.nr); } }
                        }
                        gone.Clear(); foreach (var o in Others.Values) if (!o.seen) gone.Add(o.id); foreach (int id in gone) Others.Remove(id); break;
                    }
                case 'x': { if (q.Length < 12) return; int by = N(q[2]), on = N(q[3]), why = N(q[11]); if (why == 0) lastBy = by; Note(PvpNote.Hit, by, on, N(q[4]), N(q[5]), N(q[6]), N(q[7]), N(q[8]) * 1000000 + N(q[9]) % 1000000, why); if (why == 0) { int life = N(q[10]); if (on == Me) Cut = Cut < 0 || life < Cut ? life : Cut; else { lifeOf = on; lifeIs = life; } } break; }
                case 'e': if (q.Length < 6) return; Note(PvpNote.Effect, N(q[2]), 0, N(q[3]), N(q[4]), N(q[5])); break;
                case 'm': { if (q.Length < 6) return; int nr = N(q[2]), why = N(q[5]); if (nr == 0) { if (N(q[4]) == wantMark) wantMark = 0; Note(PvpNote.No, N(q[3]), N(q[4]), 0, 0, 0, 0, 0, why - 100); } else Note(PvpRule.EvEnd, N(q[3]), N(q[4]), nr, 0, 0, 0, 0, why); break; }
                case 'k': if (q.Length < 4) return; { int w = N(q[2]), by = N(q[3]); lastBy = by; Note(PvpRule.EvFall, by, w, 1); } break;
            }
        }
        /// after a blow that counted: whose life the server gave, and how much (for the bar over him)
        public int lifeOf, lifeIs;
        /// my number in the room; and, when the server has just taken life from me, what is left (-1: nothing new). The game lowers the hero's life to it and sets it back to -1.
        /// Life only ever comes DOWN from the server: what the hero heals he says himself, and the server follows as fast as the rules allow
        public int Me, Cut = -1;
    }
}
