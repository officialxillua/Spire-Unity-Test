// The movements of the second and third ways: recordings cut into pieces (SpireData/waymotions.txt), handed to the same machinery that moves the first trees (Blows).
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

namespace SpireTest
{
    public static class WayMoves
    {
        static List<KeyValuePair<string, Blows.Move>> all;
        static float N(string s) { return float.Parse(s, CultureInfo.InvariantCulture); }
        static float[] Row(string s) { var a = s.Split(new[] { ' ' }, System.StringSplitOptions.RemoveEmptyEntries); var o = new float[a.Length]; for (int i = 0; i < o.Length; i++) o[i] = N(a[i]); return o; }
        // every class learns the movements of its ways; done again when the recordings were read anew
        public static void Add()
        {
            Umbra.Known(); Grace.Known(); Troupe.Known(); var first = Blows.Of("blade"); if (first == null || first.moves.ContainsKey("bl1_0")) return; if (all == null) Read(); foreach (var q in all) { var c = Blows.Of(q.Key); if (c == null) continue; q.Value.parts = null; q.Value.H = (float[])strikes[q.Value.id].Clone(); c.moves[q.Value.id] = q.Value; }
        }
        static readonly Dictionary<string, float[]> strikes = new Dictionary<string, float[]>();
        static void Read()
        {
            all = new List<KeyValuePair<string, Blows.Move>>(); var t = Resources.Load<TextAsset>("SpireData/waymotions"); if (!t) { Debug.LogWarning("Spire: SpireData/waymotions is missing"); return; }
            foreach (var line in t.text.Split('\n'))
            {
                if (line.Length < 5 || line[0] == '#') continue; var q = line.Trim('\r').Split('|'); var a = q[0].Split(new[] { ' ' }, System.StringSplitOptions.RemoveEmptyEntries); var m = new Blows.Move { id = a[1], how = a[2] == "-" ? "" : a[2], d = N(a[3]), c = N(a[4]), H = Row(q[1]), manner = new Blows.Manner(), mv = Row(q[4]) }; strikes[m.id] = m.H;
                var P = q[2].Split(';'); m.s = new Blows.Piece[P.Length]; for (int i = 0; i < P.Length; i++) { var p = P[i].Split(new[] { ' ' }, System.StringSplitOptions.RemoveEmptyEntries); var h = new float[p.Length - 3]; for (int k = 0; k < h.Length; k++) h[k] = N(p[k + 3]); m.s[i] = new Blows.Piece { clip = p[0], from = N(p[1]), to = N(p[2]), hits = h }; }
                foreach (var kv in q[3].Split(new[] { ' ' }, System.StringSplitOptions.RemoveEmptyEntries)) { int e = kv.IndexOf('='); float v = N(kv.Substring(e + 1)); switch (kv.Substring(0, e)) { case "bow": m.manner.bow = v; break; case "sd": m.manner.sd = v; break; case "lo": m.manner.lo = v; break; case "bn": m.manner.bn = v; break; case "tw": m.manner.tw = v; break; case "ws": m.manner.ws = v; break; case "st": m.manner.st = v; break; } }
                m.up = m.how.Contains("^"); m.jump = m.how.Contains("j"); m.mirror = m.how.Contains("m"); m.lean = m.how.Contains("l"); m.guard = m.how.Contains("g"); m.free = m.how.Contains("f"); m.thrown = m.how.Contains("t"); foreach (char c in m.how) if (c == 'd') m.low++;
                all.Add(new KeyValuePair<string, Blows.Move>(a[0], m));
            }
        }
    }
}
