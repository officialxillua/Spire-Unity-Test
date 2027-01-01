// The numbers and short lines of the HUD, made once and then kept: the same number needs no new string in every picture. Everything looks and rounds as it did. By Iris.
using System.Collections.Generic;
using UnityEngine;

namespace SpireTest
{
    public static class HudWords
    {
        const int Most = 3000; static readonly string[] small = new string[1001], tenths = new string[100], metres = new string[2001], minutes = new string[1440]; static readonly Dictionary<int, string> large = new Dictionary<int, string>(); static readonly Dictionary<long, string> pairs = new Dictionary<long, string>(), slashed = new Dictionary<long, string>();
        /// a whole number
        public static string Num(int n) { if (n >= 0 && n < small.Length) return small[n] ?? (small[n] = n.ToString()); string s; if (large.TryGetValue(n, out s)) return s; if (large.Count > Most) large.Clear(); return large[n] = n.ToString(); }
        /// what an ability still rests: "4.7" below ten seconds, "12" above. As before: left < 9.95 has one figure behind the point
        public static string Rest(float left) { if (left >= 9.95f || left < 0) return Num((int)left); int i = Mathf.Clamp((int)(left * 10 + .5f), 0, 99); return tenths[i] ?? (tenths[i] = (i / 10f).ToString("0.0")); }
        /// "123 m"
        public static string Metres(float d) { int n = Mathf.RoundToInt(d); if (n < 0 || n >= metres.Length) return n + " m"; return metres[n] ?? (metres[n] = n + " m"); }
        static string Two(Dictionary<long, string> d, int a, int b, string between) { long k = (long)a << 32 | (uint)b; string s; if (d.TryGetValue(k, out s)) return s; if (d.Count > Most) d.Clear(); return d[k] = a + between + b; }
        /// "3 / 5"
        public static string Of(int a, int b) { return Two(slashed, a, b, " / "); }
        /// "2:05"
        public static string Clock(int seconds) { long k = seconds; string s; if (pairs.TryGetValue(k, out s)) return s; if (pairs.Count > Most) pairs.Clear(); return pairs[k] = seconds / 60 + ":" + (seconds % 60).ToString("00"); }
        /// the time of day in the game, in steps of five minutes, as Weather.Say writes it
        public static string Hour(float hour) { int h = (int)hour, m = (int)(hour % 1 * 60) / 5 * 5, k = h * 60 + m; if (k < 0 || k >= minutes.Length) return h.ToString("00") + ":" + m.ToString("00"); return minutes[k] ?? (minutes[k] = h.ToString("00") + ":" + m.ToString("00")); }
        /// one line for each place where a number stands between words: made anew only when the number is another one
        public struct Line { int was; string line; public string Say(int n, string before, string after) { if (line == null || was != n) { was = n; line = before + n + after; } return line; } }
    }
}
