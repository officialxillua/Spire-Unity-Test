// Doors for everybody, the part without Unity (Felix, 30 December; Owen: "doors sync with players so you can see them open doors and walk in and if you
// try to walk in behind them it just reverse the closing animation and reopens it for you"). Here: the word, who is passing through which door just now,
// and the sum by which a leaf moves, so that all of it can be tried without the game. DoorSeen.cs lays it onto the doors of the game.
//   door|which|way|nr     which: the number of the door as every game has it (9000 the tavern), way 1 in, 0 out, nr goes up with each passage.
// A door has ONE number that says how far it is open (0 shut, 1 open); it only ever moves on from where it is, towards open while somebody passes or
// wants through, towards shut when nobody is in the way. So turning it back in mid swing is the same motion the other way round: no jump, no new start.
using System;
using System.Collections.Generic;
using System.Globalization;

namespace SpireTest
{
    public struct DoorWord
    {
        public const int Tavern = 9000; public int which, way, nr;
        public string Write() { return "door|" + which + "|" + (way != 0 ? 1 : 0) + "|" + nr; }
        public static bool Is(string m) { return m != null && m.StartsWith("door|"); }
        public static bool Read(string m, out DoorWord w)
        {
            w = new DoorWord(); if (!Is(m) || m.Length > 40) return false; var q = m.Split('|'); if (q.Length != 4) return false; int a, b, c; if (!int.TryParse(q[1], NumberStyles.None, CultureInfo.InvariantCulture, out a) || !int.TryParse(q[2], NumberStyles.None, CultureInfo.InvariantCulture, out b) || !int.TryParse(q[3], NumberStyles.None, CultureInfo.InvariantCulture, out c)) return false;
            if (a > 9000 || b > 1 || c > 999) return false; w.which = a; w.way = b; w.nr = c; return true;
        }
    }

    /// who passes through which door. Times in seconds, the watcher's own clock
    public class DoorPasses
    {
        public const float Longest = 7, Unseen = 2.6f, Through = 1.9f; // a passage is over after this long at most; if the one who passes is not seen; once he is this far beyond the door
        class Pass { public int who, door, nr; public bool inTo; public double at; }
        readonly List<Pass> all = new List<Pass>();
        /// somebody said he goes through a door. false: he said so already
        public bool Went(int who, int door, bool inTo, int nr, double now) { foreach (var p in all) if (p.who == who) { if (p.door == door && p.nr == nr && p.inTo == inTo) return false; all.Remove(p); break; } if (all.Count < 64) all.Add(new Pass { who = who, door = door, nr = nr, inTo = inTo, at = now }); return true; }
        public void Gone(int who) { all.RemoveAll(p => p.who == who); } public void Clear() { all.Clear(); } public int Count { get { return all.Count; } }
        /// once a picture. where: how far before the door somebody stands just now (metres along the way out; under nought he is inside), null if he is not seen
        public void Tick(double now, Func<int, int, float?> where)
        {
            for (int i = all.Count - 1; i >= 0; i--) { var p = all[i]; double t = now - p.at; float? s = where(p.who, p.door); bool over = t > Longest || s == null && t > Unseen || s != null && t > .3 && (p.inTo ? s.Value < -Through : s.Value > Through); if (over) all.RemoveAt(i); }
        }
        /// is somebody on his way through this door?
        public bool Busy(int door) { foreach (var p in all) if (p.door == door) return true; return false; }
        /// which way the one goes who came first (for a door that is shut: it opens before him)
        public bool Inward(int door) { foreach (var p in all) if (p.door == door) return p.inTo; return true; }
        /// is this player on his way through a door, and which?
        public bool Passing(int who, out int door, out bool inTo) { foreach (var p in all) if (p.who == who) { door = p.door; inTo = p.inTo; return true; } door = -1; inTo = false; return false; }
        public void Doors(List<int> into) { into.Clear(); foreach (var p in all) if (!into.Contains(p.door)) into.Add(p.door); }
    }

    /// A door that has no leaf on this PC (the game hangs leaves on one door at a time): somebody else goes through it all the same. It gets its own
    /// sounds, once, and he is not drawn in the painted wood. Times in seconds
    public class DoorGhosts
    {
        public const float Wait = .35f, Wood = .5f; // so long after he began the door may still get real leaves (then the real door sounds); so far before the door he is not drawn
        class G { public double since; public bool sounded; } readonly Dictionary<int, G> on = new Dictionary<int, G>(); readonly List<int> gone = new List<int>();
        /// once a picture. busy: the doors somebody is passing through; leaves: does this door have real leaves here just now. open, shut: play that door's sound
        public void Tick(double now, List<int> busy, Func<int, bool> leaves, Action<int> open, Action<int> shut)
        {
            foreach (int d in busy) { G g; if (!on.TryGetValue(d, out g)) { if (on.Count > 30) continue; on[d] = g = new G { since = now }; } if (leaves(d)) { g.sounded = false; g.since = now + 1e6; /* the real door speaks for itself, now and when it shuts */ continue; } if (!g.sounded && now - g.since >= Wait) { g.sounded = true; open(d); } }
            gone.Clear(); foreach (var e in on) if (!busy.Contains(e.Key)) gone.Add(e.Key); foreach (int d in gone) { if (on[d].sounded && !leaves(d)) shut(d); on.Remove(d); }
        }
        public void Clear() { on.Clear(); }
        /// along: metres before the door (under nought: behind it); aside: from its middle; half: half its width. In the wood: not drawn
        public static bool InWood(float along, float aside, float half) { return along < Wood && along > -1.2f && Math.Abs(aside) < half + .45f; }
    }

    /// the leaf: how far open after one more picture, and the angle that goes with it. The same sums as Inside.cs and InnDoor.cs use
    public static class DoorSwing
    {
        public const float In = .8f, Out = .65f; // seconds from shut to open, into the room and into the street
        /// want: somebody passes or wants through. clear: nobody stands where the leaf falls shut. A leaf that is not clear waits where it is
        public static float Step(float open, bool want, bool clear, bool inward, float dt) { if (!want && !clear) return open; float to = want ? 1 : 0, d = dt / (inward ? In : Out); return open < to ? Math.Min(to, open + d) : Math.Max(to, open - d); }
        public static float Angle(float open, float full) { float x = open < 0 ? 0 : open > 1 ? 1 : open; return x * x * (3 - 2 * x) * full; }
        /// what the game's doors ask once a picture, after their own reckoning: others on their way through hold it open; once they are through
        /// and it was held for them, it may fall shut. mine: the hero himself passes or his own door still waits to shut (then his own rules stand)
        public static void Sway(bool busy, bool busyInward, bool mine, ref bool held, float open, ref float want, ref bool inward)
        {
            if (busy) { want = 1; if (open < .03f && !mine) inward = busyInward; held = true; } else if (held) { held = false; if (!mine) want = 0; }
        }
        /// may somebody who walks up to a door that swings go straight through? Only while it is still open enough to turn back
        public static bool Follow(float open, float along, float aside, float half, float heading) { return open > .08f && along > .25f && along < 2.4f && Math.Abs(aside) < half + .35f && heading > .55f; }
    }
}
