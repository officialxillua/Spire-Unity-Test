// Mastery of the abilities (Owen, 1 January): the rules, without a word of Unity, so that they can be tried alone (mastery/tests). By Abel. Who calls it: Grades.cs.
// The more often an ability does what it is for, the better its hero masters it. Each has a count of its own, in points: one cast that lands in a fight is about one.
// The reckoning: an ability that is on the bar and used lands about once in a minute of playing (twice or three times a minute in a fight, and half of the time is no fight). So 60 points are an hour of playing.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace SpireTest
{
    public static class MasteryCore
    {
        public static readonly string[] Names = { "Novice", "Practiced", "Skilled", "Expert", "Master", "Grandmaster" };
        /// points at which each step begins. At 60 an hour: 10 minutes, 2 hours, 8 hours, 25 hours, 60 hours
        public static readonly int[] From = { 0, 10, 120, 480, 1500, 3600 };
        public const int Steps = 6, Top = 5; public const float AnHour = 60;
        /// what one step adds: 4 % more, so a fifth at the top. Nobody is ever weaker than an ability was without mastery
        public const float Each = .04f;
        public static int StepOf(double points) { int s = 0; for (int i = 1; i < Steps; i++) if (points >= From[i]) s = i; return s; }
        /// how far on the way to the next step, 0 to 1. At the top: 1
        public static float Way(double points) { int s = StepOf(points); return s >= Top ? 1 : (float)Math.Max(0, Math.Min(1, (points - From[s]) / (From[s + 1] - From[s]))); }
        public static float Grown(int step) { return 1 + Each * Math.Max(0, Math.Min(Top, step)); }
        /// the same, for a wait that gets shorter
        public static float Sooner(int step) { return 1 - Each * Math.Max(0, Math.Min(Top, step)); }

        // ---- what a cast is worth ----
        public const float Dummy = .03f, Spar = .5f, Idle = .03f, Called = .5f, Plain = .04f;
        /// a dummy, or an ability used where nobody fights, teaches up to here and no further
        public const int Taught = 60;
        /// levels the enemy is below the hero: up to four it is a fight like any other
        public static float Gap(int below) { return below <= 4 ? 1 : below >= 12 ? .1f : new[] { .8f, .6f, .45f, .3f, .2f, .2f, .15f }[below - 5]; }

        /// one cast: it counts once, and a little more for each further enemy, for four of them at the most
        public class Tally
        {
            float best, more; public bool Any { get { return shut || best > 0; } } public float All { get { return best + more; } }
            /// what this one adds
            public float Hit(float worth) { if (shut || !(worth > 0)) return 0; float was = All; if (worth > best) { more += best * .15f; best = worth; } else more += worth * .15f; more = Math.Min(more, .6f * best); return Math.Max(0, All - was); }
            /// nothing more comes of it
            public void Shut() { shut = true; } bool shut;
        }

        /// the soft limit, one for each ability: 30 points count whole, and two more come back every minute. Who goes on faster than that gets less and less, and in the long run two a minute, 120 an hour
        public class Breath
        {
            public const float Free = 30, Back = 2 / 60f; float used; double at = double.NaN;
            public float Used { get { return used; } }
            public float Take(float points, double now) { if (!double.IsNaN(at) && now > at) used = (float)Math.Max(0, used - (now - at) * Back); at = now; float k = used <= Free ? 1 : Math.Max(.05f, 1 - (used - Free) / 20); float o = points * k; used += o; return o; }
        }

        // ---- what is kept ----
        /// one ability in the book. form: the design that was chosen for it, 0 as it was made. This version never sets it, but keeps whatever stands there
        public class Mark { public string id; public double points; public int form; public string rest = ""; /* what a later version wrote behind it */ }
        /// the abilities of one hero (or of one weapon): "1|bT4:1234:0|sk1:20:0", points in hundredths
        public class Book
        {
            public string head = "1"; public readonly List<Mark> all = new List<Mark>(); readonly Dictionary<string, Mark> by = new Dictionary<string, Mark>(StringComparer.Ordinal); readonly List<string> odd = new List<string>();
            public Mark Of(string id) { Mark m; return id != null && by.TryGetValue(id, out m) ? m : null; }
            public Mark Make(string id) { var m = Of(id); if (m == null) { m = new Mark { id = id }; all.Add(m); by[id] = m; } return m; }
            public bool Empty { get { return all.Count == 0 && odd.Count == 0; } }
            public static Book Read(string s)
            {
                var b = new Book(); if (string.IsNullOrEmpty(s)) return b; var q = s.Split('|'); int from = 1; if (q[0].IndexOf(':') >= 0) from = 0; else if (q[0] != "") b.head = q[0];
                for (int i = from; i < q.Length; i++)
                {
                    if (q[i] == "") continue; var p = q[i].Split(new[] { ':' }, 4); long n; int f = 0; if (p.Length < 2 || p[0] == "" || !long.TryParse(p[1], NumberStyles.None, CultureInfo.InvariantCulture, out n) || p.Length > 2 && !int.TryParse(p[2], NumberStyles.None, CultureInfo.InvariantCulture, out f)) { if (!b.odd.Contains(q[i])) b.odd.Add(q[i]); continue; }
                    bool had = b.Of(p[0]) != null; var m = b.Make(p[0]); double v = Math.Min(n, 100000000000L) / 100.0; m.points = had ? Math.Max(m.points, v) : v; if (!had || m.form == 0) m.form = f; if (p.Length > 3) m.rest = p[3];
                }
                return b;
            }
            public string Write()
            {
                var o = new StringBuilder(head); foreach (var m in all) if (m.points >= .005 || m.form != 0 || m.rest != "") { o.Append('|').Append(m.id).Append(':').Append(((long)Math.Round(m.points * 100)).ToString(CultureInfo.InvariantCulture)).Append(':').Append(m.form.ToString(CultureInfo.InvariantCulture)); if (m.rest != "") o.Append(':').Append(m.rest); }
                foreach (var s in odd) o.Append('|').Append(s); return o.ToString();
            }
            /// two saves of one hero become one: of each ability the larger count. The form is that of the newer save (b), unless it knows of none
            public static string Join(string a, string b)
            {
                if (string.IsNullOrEmpty(a)) return b ?? ""; if (string.IsNullOrEmpty(b)) return a; Book x = Read(b), y = Read(a); foreach (var m in y.all) { bool had = x.Of(m.id) != null; var n = x.Make(m.id); n.points = had ? Math.Max(n.points, m.points) : m.points; if (n.form == 0) n.form = m.form; if (n.rest == "") n.rest = m.rest; } foreach (var s in y.odd) if (!x.odd.Contains(s)) x.odd.Add(s); return x.Write();
            }
        }

        // ---- the step over the line to the others: three bits of the flags that nobody uses; older games and servers let them pass. One more than the step, so that 0 is a game that says nothing ----
        public const int NetBits = 256 | 512 | 2048;
        public static int ToNet(int step) { step = Math.Max(0, Math.Min(Top, step)) + 1; return (step & 1) * 256 | (step >> 1 & 1) * 512 | (step >> 2 & 1) * 2048; }
        /// -1: nothing was said
        public static int FromNet(int flags) { return Math.Min(Top, ((flags & 256) != 0 ? 1 : 0) + ((flags & 512) != 0 ? 2 : 0) + ((flags & 2048) != 0 ? 4 : 0) - 1); }
    }
}
