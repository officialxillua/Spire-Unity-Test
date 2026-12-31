// Visits to houses, the part without Unity (Felix, 30 December; Owen: "a button to make your house public, friends only, or solo").
// Every house starts Solo. The OWNER's game decides: it tells a player "you may come in at my house number so-and-so" only if he may (everybody, or a
// proven friend), and it gives the list of what stands in the house only to somebody it lets in, when he asks at the door. Words (private 'D' words):
//   hv|o|room|1 or 0     I have this house, and you may (or may no longer) visit it
//   hv|e|room|nr         let me in (nr: a number of the asker's, to tell the answers apart)
//   hv|n|room            no
//   hf<part>|room|nr|parts|wall|floor|stairs|piece;piece;...     the house, in up to 16 words of at most 560 letters (through SeenWords; each part its own kind)
//   hv|k|room            out, please (the owner puts a visitor out, or closed the house)
//   hin|room|owner       I am inside this house, as it is furnished by the player with this number ("hin|-1": no longer). Who says the same is shown.
// A piece is said as the save writes it: name x z y turn colour area wall. Whatever comes in is taken as wrong until it is checked.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace SpireTest
{
    public class HouseList { public int room, wall, floor, stairs; public readonly List<string> pieces = new List<string>(); public int dropped; }

    public static class HouseWords
    {
        public const int Solo = 0, FriendsOnly = 1, Public = 2, MostPieces = 120, MostParts = 16, Long = 560;
        public static readonly string[] Names = { "Solo", "Friends only", "Public" };
        /// may this player come in? Asked on the owner's PC
        public static bool Allowed(int vis, bool friend) { return vis == Public || vis == FriendsOnly && friend; }
        static bool Num(string s, float lo, float hi) { float v; return s.Length <= 12 && float.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out v) && !float.IsNaN(v) && v >= lo && v <= hi; }
        static bool Int(string s, int lo, int hi) { int v; return s.Length <= 4 && int.TryParse(s, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out v) && v >= lo && v <= hi; }
        /// could this be a piece of furniture standing in a house? Letters, eight fields, numbers within what any house holds
        public static bool GoodPiece(string s)
        {
            if (s == null || s.Length < 15 || s.Length > 80) return false; foreach (char c in s) if (!(c >= 'a' && c <= 'z' || c >= 'A' && c <= 'Z' || c >= '0' && c <= '9' || c == '_' || c == ' ' || c == '.' || c == '-' || c == '\'')) return false;
            var q = s.Split(' '); return q.Length == 8 && q[0].Length >= 2 && q[0].Length <= 40 && Num(q[1], -40, 40) && Num(q[2], -40, 40) && Num(q[3], -1, 14) && Num(q[4], -720, 720) && Int(q[5], 0, 7) && Int(q[6], 0, 7) && Int(q[7], -1, 3);
        }
        /// the house as words for one visitor
        public static List<string> Split(int room, int nr, int wall, int floor, int stairs, IList<string> pieces)
        {
            var parts = new List<StringBuilder> { new StringBuilder() }; int n = 0; foreach (var p in pieces) { if (n >= MostPieces) break; if (!GoodPiece(p)) continue; var b = parts[parts.Count - 1]; if (b.Length + p.Length + 1 > Long - 60) { if (parts.Count >= MostParts) break; parts.Add(b = new StringBuilder()); } if (b.Length > 0) b.Append(';'); b.Append(p); n++; }
            var o = new List<string>(); for (int i = 0; i < parts.Count; i++) o.Add("hf" + i + "|" + room + "|" + nr + "|" + parts.Count + "|" + wall + "|" + floor + "|" + stairs + "|" + parts[i]); return o;
        }
        /// does a piece stand inside the part of the house it is said to stand in? x0..x1, z0..z1: that part's floor; top: how high it is.
        /// Half a metre to spare, since things on walls and in corners are written a little beyond the floor's edge
        public static bool Within(float x, float z, float y, float x0, float x1, float z0, float z1, float top)
        {
            const float m = .6f; if (float.IsNaN(x) || float.IsNaN(z) || float.IsNaN(y)) return false; float a = Math.Min(x0, x1), b = Math.Max(x0, x1), c = Math.Min(z0, z1), d = Math.Max(z0, z1); return x >= a - m && x <= b + m && z >= c - m && z <= d + m && y >= -.1f && y <= top + .5f;
        }
        public static bool IsList(string m) { return m != null && m.Length > 4 && m[0] == 'h' && m[1] == 'f' && m[2] >= '0' && m[2] <= '9'; }
    }

    /// puts the words of one house together again; null until it is whole. One asker, one house at a time
    public class HouseTaker
    {
        int room = -1, nr, from, parts; double began; string[] got; HouseList list;
        /// the asker waits for the house of this owner with this number of his own
        public void Expect(int owner, int room, int nr, double now) { from = owner; this.room = room; this.nr = nr; parts = 0; got = null; began = now; list = null; }
        public bool Waiting(double now) { return room >= 0 && now - began < 10; } public void Stop() { room = -1; }
        public HouseList Take(int who, string m, double now)
        {
            if (room < 0 || who != from || now - began > 10 || !HouseWords.IsList(m) || m.Length > HouseWords.Long + 20) return null; var q = m.Split(new[] { '|' }, 8); if (q.Length != 8) return null; int part, r, n, ps, w, f, st;
            if (!int.TryParse(q[0].Substring(2), NumberStyles.None, CultureInfo.InvariantCulture, out part) || !int.TryParse(q[1], NumberStyles.None, CultureInfo.InvariantCulture, out r) || !int.TryParse(q[2], NumberStyles.None, CultureInfo.InvariantCulture, out n) || !int.TryParse(q[3], NumberStyles.None, CultureInfo.InvariantCulture, out ps) || !int.TryParse(q[4], NumberStyles.None, CultureInfo.InvariantCulture, out w) || !int.TryParse(q[5], NumberStyles.None, CultureInfo.InvariantCulture, out f) || !int.TryParse(q[6], NumberStyles.None, CultureInfo.InvariantCulture, out st)) return null;
            if (r != room || n != nr || ps < 1 || ps > HouseWords.MostParts || part >= ps || w > 99 || f > 99 || st > 99) return null; if (got == null) { parts = ps; got = new string[ps]; list = new HouseList { room = room, wall = w, floor = f, stairs = st }; } else if (ps != parts) return null; if (got[part] != null) return null; got[part] = q[7];
            foreach (var g in got) if (g == null) return null;
            foreach (var g in got) foreach (var p in g.Split(';')) { if (p.Length == 0) continue; if (list.pieces.Count >= HouseWords.MostPieces || !HouseWords.GoodPiece(p)) { list.dropped++; continue; } list.pieces.Add(p); } var o = list; room = -1; return o;
        }
    }

    /// who has told this game "you may visit my house", and who is inside which house just now
    public class HouseDoors
    {
        readonly Dictionary<long, bool> open = new Dictionary<long, bool>(); class In { public int room, owner; public double at; } readonly Dictionary<int, In> inside = new Dictionary<int, In>();
        static long K(int owner, int room) { return (long)owner << 20 | (uint)room; }
        /// "hv|o|room|1": true if understood
        public bool Heard(int owner, string m) { var q = m.Split('|'); int r; if (q.Length != 4 || q[1] != "o" || !int.TryParse(q[2], NumberStyles.None, CultureInfo.InvariantCulture, out r) || r > 99999 || q[3] != "0" && q[3] != "1") return false; if (q[3] == "1") { if (open.Count < 200) open[K(owner, r)] = true; } else open.Remove(K(owner, r)); return true; }
        public bool May(int owner, int room) { return open.ContainsKey(K(owner, room)); }
        public void Owners(int room, List<int> into) { into.Clear(); foreach (var k in open.Keys) if ((int)(k & 0xfffff) == room) into.Add((int)(k >> 20)); into.Sort(); }
        /// "hin|room|owner" or "hin|-1"
        public bool HeardIn(int who, string m, double now) { var q = m.Split('|'); int r, o; if (q.Length == 2 && q[1] == "-1") { inside.Remove(who); return true; } if (q.Length != 3 || !int.TryParse(q[1], NumberStyles.None, CultureInfo.InvariantCulture, out r) || !int.TryParse(q[2], NumberStyles.None, CultureInfo.InvariantCulture, out o) || r > 99999) return false; if (inside.Count < 100 || inside.ContainsKey(who)) inside[who] = new In { room = r, owner = o, at = now }; return true; }
        /// is he in the same house as I, furnished by the same owner? (somebody in "his own" empty copy of the house is not)
        public bool With(int who, int room, int owner, double now) { In i; return owner != 0 && inside.TryGetValue(who, out i) && i.room == room && i.owner == owner && now - i.at < 4.5; }
        public void Gone(int who) { inside.Remove(who); var dead = new List<long>(); foreach (var k in open.Keys) if ((int)(k >> 20) == who) dead.Add(k); foreach (var k in dead) open.Remove(k); }
        public void Clear() { open.Clear(); inside.Clear(); }
    }
}
