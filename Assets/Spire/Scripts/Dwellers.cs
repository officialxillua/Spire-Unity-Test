// Who lives behind which door. Homes and shops with the same front share a room file, but not their people (Owen, 31 December: never the same people twice): looks, names, words and the main colours go by the number of the door.
// SpireRooms/dwellers.txt: door|name|x z of the talk|colours, old=new, with commas|what is said, with ~ between. The people themselves stand in people.txt under the number of the door. By Ines.
using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

namespace SpireTest
{
    public static class Dwellers
    {
        class One { public string who; public float x, z; public int[] tint; public string[] say; } static Dictionary<int, One> all; static int said;
        static Dictionary<int, One> All { get { if (all == null) { all = new Dictionary<int, One>(); var t = Resources.Load<TextAsset>("SpireRooms/dwellers"); if (t) try { Read(t.text, all); } catch (Exception e) { Debug.LogError("Spire: SpireRooms/dwellers could not be read (" + e.Message + ")"); all.Clear(); } } return all; } }
        static void Read(string text, Dictionary<int, One> to)
        {
            foreach (var l in text.Split('\n')) { var q = l.Trim().Split('|'); if (q.Length < 5 || q[0].StartsWith("#")) continue; var p = q[2].Split(' '); var c = new List<int>(); foreach (var s in q[3].Split(',')) if (s.Length == 13) { c.Add(int.Parse(s.Substring(0, 6), NumberStyles.HexNumber)); c.Add(int.Parse(s.Substring(7), NumberStyles.HexNumber)); } to[int.Parse(q[0])] = new One { who = q[1], x = float.Parse(p[0], CultureInfo.InvariantCulture), z = float.Parse(p[1], CultureInfo.InvariantCulture), tint = c.ToArray(), say = q[4].Split('~') }; }
        }
        public static bool Has(int door) { return All.ContainsKey(door); }
        /// the colours of this door's room, or null. Asked for before the room is read; Tint itself runs beside the game
        public static int[] Colours(int door) { One o; return All.TryGetValue(door, out o) && o.tint.Length > 0 ? o.tint : null; }
        /// every corner in one of the old colours, lighter or darker, takes the new one, just as much lighter or darker. 28 bytes to a corner, colour from 16 on (Inside.Unpack)
        public static void Tint(int[] t, byte[] v, int n)
        {
            for (int i = 0, o = 16; i < n; i++, o += 28) for (int k = 0; k + 1 < t.Length; k += 2)
            {
                int a = t[k] >> 16, b = t[k] >> 8 & 255, c = t[k] & 255; float f = (v[o] + v[o + 1] + v[o + 2]) / (float)(a + b + c); if (f < .7f || f > 1.25f || Math.Abs(v[o] - a * f) > 3 || Math.Abs(v[o + 1] - b * f) > 3 || Math.Abs(v[o + 2] - c * f) > 3) continue;
                v[o] = (byte)Math.Min(255, (t[k + 1] >> 16) * f); v[o + 1] = (byte)Math.Min(255, (t[k + 1] >> 8 & 255) * f); v[o + 2] = (byte)Math.Min(255, (t[k + 1] & 255) * f); break;
            }
        }
        public static void Talk(int door, List<Spot> L, Func<float, float, Vector3> place) { One o; if (All.TryGetValue(door, out o)) L.Add(new Spot { p = place(o.x, o.z), r = 1.35f, say = "Talk to " + o.who, go = () => Menus.Say(o.who + ": \"" + o.say[said++ % o.say.Length] + "\"") }); }
    }
}
