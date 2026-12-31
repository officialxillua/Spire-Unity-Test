// What the screen texts cost, part by part (Otto, 31 December, for "Measure the game"). Off, it does nothing but count the draws in one number.
// On (only while the measurement reads the marks): the time between Mx.Begin and Mx.End, and the time and the draws of every part of the HUD that MenusLay puts on the screen ("face", "round", "compass", "keys" ...).
using System.Collections.Generic;

namespace SpireTest
{
    public static class HudCost
    {
        public static bool On; /// every picture and every word the menu brushes draw adds one
        public static int Draws;
        public class Sum { public double ms; public long draws, times; } public static readonly Dictionary<string, Sum> All = new Dictionary<string, Sum>();
        static long t0, p0; static int d0, q0; static string part;
        static double Ms(long from) { return (System.Diagnostics.Stopwatch.GetTimestamp() - from) * 1000.0 / System.Diagnostics.Stopwatch.Frequency; }
        static void Add(string k, double ms, int draws) { Sum s; if (!All.TryGetValue(k, out s)) All[k] = s = new Sum(); s.ms += ms; s.draws += draws; s.times++; }
        public static void Clear() { All.Clear(); part = null; t0 = 0; }
        public static void Begin() { if (!On) return; t0 = System.Diagnostics.Stopwatch.GetTimestamp(); d0 = Draws; }
        public static void End() { if (!On || t0 == 0) return; Add("ALL (one whole drawing of the menus and the HUD)", Ms(t0), Draws - d0); t0 = 0; }
        public static void In(string id) { if (!On) return; part = id; p0 = System.Diagnostics.Stopwatch.GetTimestamp(); q0 = Draws; }
        public static void Out() { if (!On || part == null) return; Add(part, Ms(p0), Draws - q0); part = null; }
        // ---- Otto 6/08: the rare things the screen texts do, written down with the picture they happened in (a sheet read from disk, the letters' picture built anew, a garbage collection
        // that fell into the drawing ...). "Measure the game" prints them beside its longest pictures. It costs nothing while none of them happens; the last 64 are kept ----
        static readonly int[] noteAt = new int[64]; static readonly string[] noteText = new string[64]; static int notes;
        public static void Note(string s) { int i = notes++ & 63; noteAt[i] = UnityEngine.Time.frameCount; noteText[i] = s; }
        /// what was noted in the pictures from..to (Time.frameCount), in one line; "" if nothing
        public static string Notes(int from, int to) { string o = ""; int n = notes < 64 ? notes : 64; for (int k = 0; k < n; k++) { int i = (notes - n + k) & 63; if (noteAt[i] >= from && noteAt[i] <= to) o += (o == "" ? "" : "; ") + noteText[i]; } return o; }
        static bool hooked; static int gc0;
        /// once: Unity tells when it builds the picture of a font's letters anew (a new size or sign did not fit: every letter is drawn again, which takes milliseconds)
        public static void Hook() { if (hooked) return; hooked = true; UnityEngine.Font.textureRebuilt += f => { try { var t = f && f.material ? f.material.mainTexture : null; Note("the letters' picture of " + (f ? f.name : "?") + " was built anew" + (t ? " (" + t.width + " x " + t.height + ")" : "")); } catch (System.Exception) { } }; }
        public static void GcBegin() { gc0 = System.GC.CollectionCount(0); }
        public static void GcEnd() { if (System.GC.CollectionCount(0) != gc0) Note("a garbage collection ran INSIDE the drawing of the screen texts"); }
    }
}
