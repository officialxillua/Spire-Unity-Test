// The fine houses of the palace quarter: which door has a shared room, and the room fitted to it (FineCore.cs). By Terry, for Owen (31 December). They are bought like every house of the city: Home.Lots.
using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using UnityEngine;

namespace SpireTest
{
    public static class Fine
    {
        static Dictionary<int, FineCore> all;
        static Dictionary<int, FineCore> All { get { if (all == null) { var t = Resources.Load<TextAsset>("SpireRooms/fine"); try { all = t ? FineCore.Read(t.text) : new Dictionary<int, FineCore>(); } catch (Exception e) { Debug.LogError("Spire: SpireRooms/fine could not be read (" + e.Message + ")"); all = new Dictionary<int, FineCore>(); } } return all; } }
        /// what fits the shared room to this door, or null. Called while the room is asked for; the fitting itself happens beside the game
        public static FineCore For(int door)
        {
            FineCore a; if (!All.TryGetValue(door, out a)) return null; var t = Resources.Load<TextAsset>("SpireRooms/k" + a.file); if (!t) return null; using (var o = new MemoryStream()) { using (var g = new GZipStream(new MemoryStream(t.bytes), CompressionMode.Decompress)) g.CopyTo(o); a.Codes(o.ToArray()); } Resources.UnloadAsset(t); return a;
        }
        /// the plan of the house, turned round with it
        public static void Plan(FineCore f, RoomD d)
        {
            if (!f.turned) return; const string box = "x.d.."; d.R = f.Span(d.R, 4); d.IR = f.Span(d.IR, 4); d.z0 = f.Span(d.z0, 5); d.z1 = f.Span(d.z1, 5); d.B = f.Turn(d.B, box); d.B1 = f.Turn(d.B1, box); d.sb = f.Turn(d.sb, box); d.st = f.Turn(d.st, "x.d..."); d.hearth = f.Turn(d.hearth, "x...d"); d.lamps = f.Turn(d.lamps, "x...."); d.sit = f.Turn(d.sit, "x..d."); d.pet = f.Turn(d.pet, "x.");
            foreach (var l in d.lv) { l.R = f.Span(l.R, 4); l.z = f.Span(l.z, 5); l.B = f.Turn(l.B, box); l.f = f.Turn(l.f, box); l.s = f.Turn(l.s, "x.d...d."); l.h = f.Turn(l.h, ".d."); l.w = f.Walls(l.w); }
        }
    }
}
