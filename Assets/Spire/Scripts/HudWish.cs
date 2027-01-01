// What a player wants of each part of the screen besides its place: is it shown and when, how large, how clear, its background, its words, its colour, upright or lying, how many in a row. Plain sums, nothing of Unity: the check outside of the game runs this very file.
// Kept as one line: "k3;health:w1z1.2;chat:b0". A letter and a number for each thing that is not as it comes. What is wrong or unknown in it is left out, and never does any harm. By Iris.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace SpireTest
{
    public class HudWish
    {
        public const int Always = 0, InFight = 1, OnChange = 2, Never = 3, Ever = 4; /* Ever: also in peace, for what comes in a fight only */
        /// when it shows; size and strength (for parts that have not been put somewhere: a part with a place of its own keeps them there); how strong its background is (2: a dark plate behind it); the size of its words; width and height
        public int When; public float Size = 1, Clear = 1, Back = 1, Words = 1, Wide = 1, Tall = 1;
        /// a colour as one number, -1: as it comes. Up: upright. Row: so many boxes in a row, 0: as it comes
        public int Tint = -1; public bool Up; public int Row;
        public bool Plain { get { return When == 0 && Size == 1 && Clear == 1 && Back == 1 && Words == 1 && Wide == 1 && Tall == 1 && Tint < 0 && !Up && Row == 0; } }
        public HudWish Copy() { return (HudWish)MemberwiseClone(); }

        static readonly CultureInfo Inv = CultureInfo.InvariantCulture;
        static void Add(StringBuilder b, char c, float v, float usual) { if (Math.Abs(v - usual) > .004f) b.Append(c).Append(v.ToString("0.##", Inv)); }
        void Write(StringBuilder b) { Add(b, 'w', When, 0); Add(b, 'z', Size, 1); Add(b, 'v', Clear, 1); Add(b, 'b', Back, 1); Add(b, 't', Words, 1); Add(b, 'x', Wide, 1); Add(b, 'y', Tall, 1); if (Tint >= 0) b.Append('c').Append(Tint.ToString(Inv)); if (Up) b.Append("u1"); if (Row > 0) b.Append('r').Append(Row.ToString(Inv)); }
        /// off: the categories that are switched off, one bit for each
        public static string Write(HudWish[] all, Func<int, string> name, int off)
        {
            var b = new StringBuilder(); if (off != 0) b.Append('k').Append(off.ToString(Inv)).Append(';'); for (int i = 0; i < all.Length; i++) { if (all[i] == null || all[i].Plain) continue; string n = name(i); if (n == null) continue; int was = b.Length; b.Append(n).Append(':'); int head = b.Length; all[i].Write(b); if (b.Length == head) b.Length = was; else b.Append(';'); } return b.ToString();
        }
        /// false: something in the text was not understood. What could be read is there all the same
        public static bool Read(string t, HudWish[] into, Func<string, int> number, int cats, out int off)
        {
            Array.Clear(into, 0, into.Length); off = 0; bool well = true; if (string.IsNullOrEmpty(t)) return true; if (t.Length > 8000) return false;
            foreach (var q in t.Split(';'))
            {
                if (q == "") continue; int c = q.IndexOf(':'); if (c < 0) { int o; if (q[0] == 'k' && int.TryParse(q.Substring(1), NumberStyles.None, Inv, out o)) off = o & ((1 << cats) - 1); else well = false; continue; }
                int i = number(q.Substring(0, c)); if (i < 0 || i >= into.Length) { well = false; continue; } var w = new HudWish(); int at = c + 1; while (at < q.Length)
                {
                    char k = q[at++]; int from = at; while (at < q.Length && (q[at] >= '0' && q[at] <= '9' || q[at] == '.')) at++; float v; if (!float.TryParse(q.Substring(from, at - from), NumberStyles.AllowDecimalPoint, Inv, out v) || float.IsNaN(v) || float.IsInfinity(v)) { well = false; if (at == from) break; continue; }
                    switch (k) { case 'w': w.When = (int)In(v, 0, 4); break; case 'z': w.Size = In(v, .5f, 2); break; case 'v': w.Clear = In(v, 0, 1); break; case 'b': w.Back = In(v, 0, 2); break; case 't': w.Words = In(v, .7f, 1.6f); break; case 'x': w.Wide = In(v, .5f, 2); break; case 'y': w.Tall = In(v, .5f, 2); break; case 'c': w.Tint = (int)In(v, 0, 0xFFFFFF); break; case 'u': w.Up = v > 0; break; case 'r': w.Row = (int)In(v, 0, 10); break; default: well = false; break; }
                }
                if (!w.Plain) into[i] = w;
            }
            return well;
        }
        static float In(float v, float lo, float hi) { return v < lo ? lo : v > hi ? hi : v; }
    }
}
