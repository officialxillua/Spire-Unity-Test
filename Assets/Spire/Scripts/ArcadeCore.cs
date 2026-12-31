// The shops under the arcades of the palace quarter share three rooms (SpireRooms/r70 a shop, r71 a tea room, r72 a shop with its door at one end). By Terry, for Owen (30 December).
// Here a room is fitted to its house: as wide and deep as the house allows, the windows where they are outside, in the colours of the house, with one of four sets of goods, and mirrored where it says so.
// SpireRooms/k<file>.bytes says for every corner how it moves: bits 0-1 sideways, 2-3 into the house, 4-6 which colour, 7-9 which goods, 10 only where the house is deep, 11 stretched only near the wall. SpireRooms/arcade.txt has a line for each door. No Unity in here, so that it can be tested alone.
using System;
using System.Collections.Generic;
using System.Globalization;

namespace SpireTest
{
    public class ArcadeCore
    {
        public int id, file, set; public bool mirror; public float X, Z, a, b, /* where one stands before the door: along the front, and out of it */ along, reach, /* where the keeper stands */ kx, kz; public string who = "", /* other hair for the keeper than chance gives: its colour and its cut. Empty: as it comes */ hair = ""; byte[][] col = new byte[6][];
        // the room as it was built
        float X0, Z0, a0, b0; byte[][] was = new byte[6][]; ushort[][] code;

        static float F(string s) { return float.Parse(s, CultureInfo.InvariantCulture); }
        static byte[] Hex(string s) { int v = int.Parse(s, NumberStyles.HexNumber); return new[] { (byte)(v >> 16), (byte)(v >> 8), (byte)v }; }
        /// all doors of arcade.txt. Lines that begin with "base" say how the rooms were built
        public static Dictionary<int, ArcadeCore> Read(string text)
        {
            var bases = new Dictionary<int, string[]>(); var r = new Dictionary<int, ArcadeCore>();
            foreach (var l in text.Split('\n'))
            {
                var q = l.Trim().Split('|'); if (q.Length < 7 || q[0].StartsWith("#")) continue; if (q[0] == "base") { bases[int.Parse(q[1])] = q; continue; }
                var s = new ArcadeCore { id = int.Parse(q[0]), file = int.Parse(q[1]), mirror = q[2] == "1", X = F(q[3]), Z = F(q[4]), a = F(q[5]), b = F(q[6]), set = int.Parse(q[7]), along = F(q[9].Split(',')[0]), reach = F(q[9].Split(',')[1]), kx = F(q[10]), kz = F(q[11]), who = q[12], hair = q.Length > 13 ? q[13] : "" };
                var c = q[8].Split(','); var o = bases[s.file]; var w = o[6].Split(','); s.X0 = F(o[2]); s.Z0 = F(o[3]); s.a0 = F(o[4]); s.b0 = F(o[5]); for (int i = 0; i < 6; i++) { s.col[i] = Hex(c[i]); s.was[i] = Hex(w[i]); } r[s.id] = s;
            }
            return r;
        }
        /// the codes: three numbers (corners of the room, of what holds the eye, boxes), then the codes themselves
        public void Codes(byte[] k) { code = new ushort[3][]; int at = 12; for (int i = 0; i < 3; i++) { code[i] = new ushort[BitConverter.ToInt32(k, i * 4)]; Buffer.BlockCopy(k, at, code[i], 0, code[i].Length * 2); at += code[i].Length * 2; } }

        static float Along(float x, float[] f, float[] t) { for (int i = 1; i < f.Length; i++) if (x <= f[i]) return t[i - 1] + (x - f[i - 1]) * (t[i] - t[i - 1]) / (f[i] - f[i - 1]); return x + t[t.Length - 1] - f[f.Length - 1]; }
        /// sideways: 0 stays, 1 with the windows, 2 stretched, 3 goes along with the wall
        public float Side(float x, int c)
        {
            float s = x < 0 ? -1 : 1, u = Math.Abs(x); switch (c & 3) { case 1: u = Along(u, new[] { 0, 1.15f, a0 - .1f, b0 + .1f, X0 }, new[] { 0, 1.15f, a - .1f, b + .1f, X }); break; case 2: { float k = (c & 2048) > 0 ? 3 : 1.15f; u = Along(u, new[] { 0, k, X0 }, new[] { 0, k, X }); break; } case 3: u += X - X0; break; } return s * u;
        }
        public float Deep(float z, int c) { switch (c >> 2 & 3) { case 2: return Along(z, new[] { 0, 2.9f, Z0 }, new[] { 0, 2.9f, Z }); case 3: return z + Z - Z0; } return z; }
        bool Gone(int c) { int g = c >> 7 & 7; return g > 0 && g != set || (c & 1024) > 0 && Z < 4.5f; }

        /// the corners as they go to the card, 28 bytes each: place 12, direction 4, colour 4, light 4, glow 4. part 0: the room, 1: what holds the eye
        public void Fit(byte[] v, int n, ref int[] tri, int part)
        {
            var K = code[part]; if (K.Length != n) throw new Exception("arcade: " + file + " and its codes do not belong together"); int k = 0;
            for (int i = 0; i < tri.Length; i += 3) { if (Gone(K[tri[i]])) continue; int p = tri[i], q = tri[i + 1], r = tri[i + 2]; tri[k] = p; tri[k + 1] = mirror ? r : q; tri[k + 2] = mirror ? q : r; k += 3; } Array.Resize(ref tri, k);
            for (int i = 0; i < n; i++)
            {
                int o = i * 28, c = K[i]; float x = Side(BitConverter.ToSingle(v, o), c); Put(v, o, mirror ? -x : x); Put(v, o + 8, Deep(BitConverter.ToSingle(v, o + 8), c)); if (mirror) v[o + 12] = (byte)-(sbyte)v[o + 12];
                int s = c >> 4 & 7; if (s == 0) continue; for (int j = 0; j < 3; j++) { int e = o + 16 + j; v[e] = (byte)Math.Min(255, (v[e] * col[s - 1][j] + was[s - 1][j] / 2) / Math.Max(1, (int)was[s - 1][j])); }
            }
        }
        static void Put(byte[] v, int o, float f) { int q = BitConverter.SingleToInt32Bits(f); v[o] = (byte)q; v[o + 1] = (byte)(q >> 8); v[o + 2] = (byte)(q >> 16); v[o + 3] = (byte)(q >> 24); }
        /// what stands in the way: x, z, angle, width, depth
        public float[] Boxes(float[] B)
        {
            var K = code[2]; if (B.Length != K.Length * 5) throw new Exception("arcade: the boxes of " + file + " and their codes do not belong together"); var L = new List<float>();
            for (int i = 0; i < K.Length; i++) { if (Gone(K[i])) continue; float x = Side(B[i * 5], K[i]); L.Add(mirror ? -x : x); L.Add(Deep(B[i * 5 + 1], K[i])); L.Add(mirror ? -B[i * 5 + 2] : B[i * 5 + 2]); L.Add(B[i * 5 + 3]); L.Add(B[i * 5 + 4]); } return L.ToArray();
        }
    }
}
