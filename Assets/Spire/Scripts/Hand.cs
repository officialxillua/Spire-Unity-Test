// KIT-POOL: the long lists of an outfit and a helmet are handed on from who leaves to who comes (Kit, 31 December). Every newcomer took some MB of new lists, and all of it was
// garbage when he left; garbage is what calls the collector, and the collector is one of the jerks in run 7. Only plain lists of numbers go through here, on the main thread alone:
// what the other cores work with (NativeArray) and the meshes are made and thrown away as before, for they are no garbage.
using System;
using System.Collections.Generic;

namespace SpireTest
{
    public static class Hand
    {
        /// the switch. false: every list is made anew and left to the collector, exactly as before
        public static bool On = true; /// how much it keeps at most, in bytes. What has lain longest goes first
        public static int Most = 16 << 20; /// for the dev menu
        public static int Again, Anew, Bytes;
        static readonly List<Array> free = new List<Array>(); static readonly List<int> sizes = new List<int>(); // in the order they came back, and how many bytes each is
        static class Size<T> { public static readonly int B = System.Runtime.InteropServices.Marshal.SizeOf(typeof(T)); }
        /// a list of nothing but zeros, at least n long: whoever takes one goes by his own n, never by its length. just: exactly n long
        public static T[] Take<T>(int n, bool just = false) where T : struct
        {
            if (!On) { if (free.Count > 0) Empty(); return new T[n]; }
            int best = -1, len = int.MaxValue; for (int i = 0; i < free.Count; i++) { var a = free[i] as T[]; if (a == null) continue; int l = a.Length; if (l >= n && l < len && (just ? l == n : l <= n + n / 2)) { best = i; len = l; if (l == n) break; } }
            if (best < 0) { Anew++; return new T[n]; } var o = (T[])free[best]; Drop(best); Again++; return o;
        }
        /// it is not needed any more. The one who gives it loses it: nobody can go on writing into what is somebody else's by then
        public static void Back<T>(ref T[] a) where T : struct
        {
            var b = a; if (!On || b == null || b.Length == 0) return; a = null; int s = b.Length * Size<T>.B; if (s > Most) return; for (int i = 0; i < free.Count; i++) if (ReferenceEquals(free[i], b)) return;
            Array.Clear(b, 0, b.Length); free.Add(b); sizes.Add(s); Bytes += s; while (Bytes > Most) Drop(0);
        }
        static void Drop(int i) { Bytes -= sizes[i]; free.RemoveAt(i); sizes.RemoveAt(i); }
        public static void Empty() { free.Clear(); sizes.Clear(); Bytes = 0; }
        public static string Says { get { return On ? "lists of outfits: " + Again + " used again, " + Anew + " made anew, " + (Bytes / 1048576f).ToString("0.0") + " MB lying ready" : "lists of outfits: made anew each time (as before)"; } }
    }
}
