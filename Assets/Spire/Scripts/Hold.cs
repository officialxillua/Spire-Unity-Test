// What may stay in memory and what has to go (Juno, 31 December). The lists of the game kept every menu sheet, furniture picture, lord and outfit picture until the game was closed.
// A Hold keeps count for one such list: what was used last stays, the oldest goes once the limit is passed, and never anything that was used a moment ago
// or that its owner says is still in use (on the screen, worn by somebody). It only keeps count: the owner frees what Over() names and tells it with Gone().
// Nothing of Unity in here, so that it can be tried alone with random use (ready/juno/5/tools/try_hold.sh).
using System;
using System.Collections.Generic;

namespace SpireTest
{
    public class Hold
    {
        class One { public long size, at; }
        readonly Dictionary<string, One> all = new Dictionary<string, One>(); readonly List<string> go = new List<string>(), order = new List<string>();
        public readonly string Name; /// how much may stay, in bytes (or in pieces, if every size is 1)
        public long Limit; /// what was used within so many ticks of now is never named
        public long Fresh; /// what its owner still shows or wears is never named
        public Func<string, bool> Busy;
        public long Total { get; private set; } public int Count { get { return all.Count; } } public long Most { get; private set; } public int Let { get; private set; }
        public Hold(string name, long limit, long fresh, Func<string, bool> busy = null) { Name = name; Limit = limit; Fresh = fresh; Busy = busy; lock (Every) Every.Add(this); }
        /// used now. size: what it weighs (given again, it is weighed anew)
        public void Use(string key, long size, long now) { One o; if (!all.TryGetValue(key, out o)) all[key] = o = new One(); else Total -= o.size; o.size = Math.Max(0, size); o.at = now; Total += o.size; if (Total > Most) Most = Total; }
        public bool Has(string key) { return all.ContainsKey(key); }
        /// its owner has let go of it (or it went by itself)
        public void Gone(string key) { One o; if (all.TryGetValue(key, out o)) { Total -= o.size; all.Remove(key); } }
        public void Clear() { all.Clear(); Total = 0; }
        /// what has to go now, the one used longest ago first: as many as bring it under the limit, but none that is fresh or busy. The same list is used again at the next call
        public List<string> Over(long now)
        {
            go.Clear(); if (Total <= Limit) return go; order.Clear(); foreach (var q in all) if (now - q.Value.at > Fresh) order.Add(q.Key); order.Sort((a, b) => { int c = all[a].at.CompareTo(all[b].at); return c != 0 ? c : string.CompareOrdinal(a, b); });
            long left = Total; foreach (var k in order) { if (left <= Limit) break; if (Busy != null && Busy(k)) continue; go.Add(k); left -= all[k].size; } Let += go.Count; return go;
        }
        static string Mb(long b) { return (b / 1048576.0).ToString(b < 10485760 ? "0.0" : "0", System.Globalization.CultureInfo.InvariantCulture); }
        /// one line for the dev menu: "menu sheets 12, 81 of 128 MB (most 131, let go 7)". pieces: the sizes are counts, not bytes
        public string Says(bool pieces = false) { return Name + " " + Count + (pieces ? " of " + Limit : ", " + Mb(Total) + " of " + Mb(Limit) + " MB") + " (most " + (pieces ? Most.ToString() : Mb(Most)) + ", let go " + Let + ")"; }
        /// still in use now: as new as can be, weighed as before
        public void Touch(string key, long now) { One o; if (all.TryGetValue(key, out o)) o.at = now; }
        /// what has to look for old things once in every picture although nobody may be asking it for anything just now (the islands of the map after the map was shut). Mx.Trim calls Sweep
        public static readonly List<Action<long>> Sweeps = new List<Action<long>>(); public static void Sweep(long now) { for (int i = 0; i < Sweeps.Count; i++) try { Sweeps[i](now); } catch (Exception) { } }
        /// every Hold of the game, for the dev menu
        public static readonly List<Hold> Every = new List<Hold>();
        public static string Tell() { var s = new System.Text.StringBuilder(); lock (Every) foreach (var h in Every) { if (s.Length > 0) s.Append('\n'); s.Append(h.Says(h.Pieces)); } return s.ToString(); }
        public bool Pieces;
    }
}
