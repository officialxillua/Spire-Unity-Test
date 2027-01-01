// One budget for all the small words that only show something to those near: pet, beast (PetsSeen.cs), fox (LittleFox.cs), horse (SteedSeen.cs)
// and whatever comes later (Felix, 30 December). The server takes 40 private words a second from a player and counts every one over against him;
// a Warlock with a nest animal and a horse in a crowd of twelve said up to 100. Here they all go through one gate: at most 32 a second,
// never more than 34 at once, and the words of a duel, which go straight out as ever, are taken off the same count (Duel.Tell says Spent). Each word says how something stands, so of two that wait for the same player
// about the same thing only the newer one counts. News (called, gone, a move, a jump) goes first, then whoever has waited longest.
// Knows nothing of Unity. For one thread, the game's own.
using System;
using System.Collections.Generic;

namespace SpireTest
{
    public static class SeenWords
    {
        public const double Rate = 32, Most = 34, LetterRate = 3000, LettersMost = 5000;
        class Slot { public int id; public string kind, word; public bool news; public double since; }
        static readonly Dictionary<string, Slot> waits = new Dictionary<string, Slot>(); static readonly List<Slot> order = new List<Slot>(); static NetRoom of; static double have = Most, letters = LettersMost, at = -1; public static long Said, Dropped; public static int Waiting { get { return waits.Count; } }
        /// in the place of room.Tell(id, word) for words that only show something. news: it must not wait behind the others
        public static void Tell(NetRoom room, int id, string word, bool news = false)
        {
            if (room == null || word == null) return; if (room != of) { of = room; waits.Clear(); have = Most; letters = LettersMost; at = -1; } int k = word.IndexOf('|'); string kind = k > 0 ? word.Substring(0, k) : word, key = id + "/" + kind; bool gone = word.EndsWith("|-1");
            Slot s; if (waits.TryGetValue(key, out s)) { s.word = word; s.news |= news || gone; Dropped++; } else { if (waits.Count > 400) { Dropped++; return; } waits[key] = new Slot { id = id, kind = kind, word = word, news = news || gone, since = NetRoom.Now }; } Pump(room);
        }
        /// a private word that went straight out (a duel's blow): it counts against the same budget, so that all together stay under the server's limit
        public static void Spent(int n = 1) { have = Math.Max(-12, have - n); }
        /// once a picture (and with every Tell): what waits goes out as far as the budget allows
        public static void Pump(NetRoom room)
        {
            double now = NetRoom.Now; if (at < 0) at = now; double dt = Math.Max(0, Math.Min(1000, now - at)) / 1000; at = now; have = Math.Min(Most, have + dt * Rate); letters = Math.Min(LettersMost, letters + dt * LetterRate);
            if (room == null || room != of || waits.Count == 0) return; if (room.State != NetState.On) { waits.Clear(); return; } if (have < 1) return;
            order.Clear(); order.AddRange(waits.Values); order.Sort((a, b) => a.news != b.news ? (a.news ? -1 : 1) : a.since.CompareTo(b.since));
            foreach (var s in order) { if (have < 1 || letters < s.word.Length + 12) break; if (room.Peers.ContainsKey(s.id)) { have -= 1; letters -= s.word.Length + 12; room.Tell(s.id, s.word); Said++; } waits.Remove(s.id + "/" + s.kind); }
        }
    }
}
