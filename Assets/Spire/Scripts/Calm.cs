// Newcomers without a jerk (Juno, 31 December). Run 5: in the city square the slowest pictures come when people walk into reach: each is dressed in steps, and when his
// cloth first has to be laid the main thread waited for 70 settling steps at once. Three small rules, one switch (Calm.On) for measuring old against new:
//   - never two newcomers in one picture (Towns, the givers of quests, the people of a room each kept their own count; now they share one);
//   - nobody comes, and no step of dressing is done, in the picture after a long one; after twelve such pictures in a row one goes through, so that nobody waits for ever;
//   - the first laying of a cloth runs beside the game over as many pictures as it needs, and the cloth keeps its plain shape until it is through (PeopleWear.cs, FigureWear).
//     Whoever is nearer than 12 m to the eye is laid at once as before: nothing may change shape late right before the hero.
// Behind the loading picture none of this holds: there everything comes as fast as it can.
using System;
using UnityEngine;

namespace SpireTest
{
    public static class Calm
    {
        /// the switch. false: everything as it was
        public static bool On = true; /// for the dev menu
        public static int Came, Held, Laid;
        /// the judging itself, without Unity, so that it can be tried with random pictures (ready/juno/7/tools/try_calm.sh)
        public class Core
        {
            public const int Most = 12; public float usual = 1 / 60f; public int waited; int cameAt = -1, at = -1; bool long_;
            /// once for every picture, with the time the one before took
            public void See(int picture, float dt) { if (picture == at) return; at = picture; bool l = dt > usual * 1.3f + .001f; if (dt < .1f) usual += (Math.Min(dt, usual * 1.5f) - usual) * .05f; if (l && waited >= Most) { l = false; waited = 0; } else if (l) waited++; else waited = 0; long_ = l; }
            public bool Busy { get { return long_; } }
            public bool Newcomer(int picture) { if (long_ || cameAt == picture) return false; cameAt = picture; return true; }
        }
        static readonly Core core = new Core();
        static void See() { core.See(Time.frameCount, Time.unscaledDeltaTime); }
        /// the picture before was long: no step of dressing now
        public static bool Busy { get { if (!On || Loading.On) return false; See(); if (core.Busy) Held++; return core.Busy; } }
        /// may somebody new come in this picture? Ask last, when everything else allows it: a yes is used up
        public static bool Newcomer() { if (!On || Loading.On) return true; See(); if (!core.Newcomer(Time.frameCount)) return false; Came++; return true; }
        /// may this cloth be laid beside the game? at: where its wearer stands
        public static bool Beside(Vector3 at) { return On && !Loading.On && (at - Cam.Eye).sqrMagnitude > 12 * 12; }
        // ---- dressing by the clock (run 7): all the people who are being dressed share about 2 ms of a picture. Rig.Next asks Left() before a step; a body is made in parts until Until()
        public static float Budget = .002f; static int spentAt = -1; static long began, spent_; public static int Steps;
        static void Fresh() { int f = Time.frameCount; if (f != spentAt) { spentAt = f; began = 0; spent_ = 0; } }
        /// is there time left for a step of dressing in this picture? (always behind the loading picture, and always when the switch is off)
        public static bool Left() { if (!On || Loading.On) return true; Fresh(); return spent_ < (long)(Budget * System.Diagnostics.Stopwatch.Frequency); }
        /// a step begins: when the clock reads this, the budget of the picture is used up
        public static long Until() { Fresh(); began = System.Diagnostics.Stopwatch.GetTimestamp(); if (!On || Loading.On) return long.MaxValue; return began + Math.Max(1, (long)(Budget * System.Diagnostics.Stopwatch.Frequency) - spent_); }
        /// the step is through
        public static void Done() { if (began != 0) { spent_ += System.Diagnostics.Stopwatch.GetTimestamp() - began; began = 0; Steps++; } }
        public static string Says { get { return On ? "newcomers: " + Came + " came, " + Held + " steps held back after a long picture, " + Laid + " cloths laid beside the game; " + Back + " came back as they were, " + Gone + " thrown away" : "newcomers: as before"; } }
        public static int Back, Gone;
        // ---- the collector's pieces (run 7: Unity gives it 3 ms a picture while it collects, and ends every round with one long piece of 11 to 12 ms). Piece: 0 leaves Unity's own, else so many ms.
        // For measuring only: a smaller piece spreads the same work over more pictures, and if the game throws away faster than the pieces can follow, Unity finishes the round in one go
        public static int Piece = 0; static int pieceIs = 0; static ulong pieceWas;
        public static void Collector() { if (Piece == pieceIs) return; if (pieceIs == 0) pieceWas = UnityEngine.Scripting.GarbageCollector.incrementalTimeSliceNanoseconds; pieceIs = Piece; UnityEngine.Scripting.GarbageCollector.incrementalTimeSliceNanoseconds = Piece <= 0 ? pieceWas : (ulong)Piece * 1000000UL; }
        public static string CollectorSays { get { return "collector: pieces of " + (UnityEngine.Scripting.GarbageCollector.incrementalTimeSliceNanoseconds / 1000000.0).ToString("0.0") + " ms, " + (UnityEngine.Scripting.GarbageCollector.isIncremental ? "in pieces" : "all at once") + "; rounds so far " + GC.CollectionCount(0); } }
    }
    /// People who walk out of reach are not thrown away at once: the last few are kept, hidden, and whoever of them comes back is simply shown again (Juno, Towns.cs).
    /// Run 5: the garbage of the city (23 to 164 KB a picture, jumping) is not made by lines that run in every picture but by people: every stroller who is made anew
    /// gets several MB of new lists (the corners of his outfit alone), and all of it is garbage when he walks out again. This only keeps count; it knows nothing of Unity.
    public class Spare<K, T> where T : class
    {
        readonly System.Collections.Generic.List<K> order = new System.Collections.Generic.List<K>(); readonly System.Collections.Generic.Dictionary<K, T> all = new System.Collections.Generic.Dictionary<K, T>();
        public int Count { get { return order.Count; } }
        /// keeps one; gives back the one that has to go for it (the one kept longest), or null
        public T Keep(K key, T what, int most) { T gone = null, old; if (all.TryGetValue(key, out old)) { order.Remove(key); gone = old; } all[key] = what; order.Add(key); if (gone == null && order.Count > Math.Max(0, most)) { var k = order[0]; order.RemoveAt(0); gone = all[k]; all.Remove(k); } return gone; }
        /// he is back: taken out, or null if he was not kept
        public T Take(K key) { T t; if (!all.TryGetValue(key, out t)) return null; all.Remove(key); order.Remove(key); return t; }
        /// all of them, for throwing away
        public System.Collections.Generic.List<T> Empty() { var l = new System.Collections.Generic.List<T>(all.Values); all.Clear(); order.Clear(); return l; }
    }
}
