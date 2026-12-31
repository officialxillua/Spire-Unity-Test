// The fine houses of the palace quarter share one room (SpireRooms/r80): the same floors, stairs and windows behind six doors, in the colours of each house, and the other way round where the round tower stands on the left. By Terry, for Owen (31 December).
// SpireRooms/k80.bytes says for every corner which of the six colours it takes, SpireRooms/fine.txt has a line for each door. No Unity in here, so that it can be tested alone.
using System;
using System.Collections.Generic;
using System.Globalization;

namespace SpireTest
{
    public class FineCore
    {
        public int id, file; public bool turned; readonly byte[][] col = new byte[6][], was = new byte[6][]; byte[] code;
        static byte[] Hex(string s) { int v = int.Parse(s, NumberStyles.HexNumber); return new[] { (byte)(v >> 16), (byte)(v >> 8), (byte)v }; }
        /// all doors of fine.txt. Lines that begin with "base" say in which colours a room was built
        public static Dictionary<int, FineCore> Read(string text)
        {
            var bases = new Dictionary<int, string[]>(); var r = new Dictionary<int, FineCore>();
            foreach (var l in text.Split('\n'))
            {
                var q = l.Trim().Split('|'); if (q.Length < 3 || q[0].StartsWith("#")) continue; if (q[0] == "base") { bases[int.Parse(q[1])] = q[2].Split(','); continue; }
                var s = new FineCore { id = int.Parse(q[0]), file = int.Parse(q[1]), turned = q[2] == "1" }; var c = q[3].Split(','); var o = bases[s.file]; for (int i = 0; i < 6; i++) { s.col[i] = Hex(c[i]); s.was[i] = Hex(o[i]); } r[s.id] = s;
            }
            return r;
        }
        /// how many corners, then a number for each: 0 stays, 1 to 6 its colour
        public void Codes(byte[] k) { code = new byte[BitConverter.ToInt32(k, 0)]; Buffer.BlockCopy(k, 4, code, 0, code.Length); }
        /// the corners as they go to the card, 28 bytes each: place 12, direction 4, colour 4, light 4, glow 4. eye: the part that is not drawn and has no colours
        public void Fit(byte[] v, int n, int[] tri, bool eye)
        {
            if (!eye && (code == null || code.Length != n)) throw new Exception("fine: " + file + " and its colours do not belong together");
            if (turned) for (int i = 0; i < tri.Length; i += 3) { int t = tri[i + 1]; tri[i + 1] = tri[i + 2]; tri[i + 2] = t; }
            for (int i = 0; i < n; i++)
            {
                int o = i * 28; if (turned) { v[o + 3] ^= 128; /* the sign of x */ v[o + 12] = (byte)-Math.Max(-127, (int)(sbyte)v[o + 12]); }
                int s = eye ? 0 : code[i]; if (s == 0) continue; for (int j = 0; j < 3; j++) { int e = o + 16 + j; v[e] = (byte)Math.Min(255, (v[e] * col[s - 1][j] + was[s - 1][j] / 2) / Math.Max(1, (int)was[s - 1][j])); }
            }
        }
        // ---- the plan the other way round. what: how a row of numbers is built, a letter for each: x a place, d a way or a turn (both change their sign), . stays
        public float[] Turn(float[] a, string what) { if (!turned || a == null) return a; var b = (float[])a.Clone(); for (int i = 0; i < b.Length; i++) if (what[i % what.Length] != '.') b[i] = 0 - b[i]; return b; }
        /// left and right end of a space change places as well
        public float[] Span(float[] a, int step) { if (!turned || a == null) return a; var b = (float[])a.Clone(); for (int i = 0; i + 1 < b.Length; i += step) { b[i] = 0 - a[i + 1]; b[i + 1] = 0 - a[i]; } return b; }
        /// walls from x, z to x, z with the room on the left: they begin where they ended
        public float[] Walls(float[] a) { if (!turned || a == null) return a; var b = (float[])a.Clone(); for (int i = 0; i + 3 < b.Length; i += 4) { b[i] = 0 - a[i + 2]; b[i + 1] = a[i + 3]; b[i + 2] = 0 - a[i]; b[i + 3] = a[i + 1]; } return b; }
    }
}
