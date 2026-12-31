// The sixteen shops and tea rooms behind the wide doors under the arcades of the palace quarter. By Terry, for Owen (30 December). How a room is fitted to its house: ArcadeCore.cs.
using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using UnityEngine;

namespace SpireTest
{
    public static class Arcade
    {
        static Dictionary<int, ArcadeCore> all; static int said;
        static Dictionary<int, ArcadeCore> All { get { if (all == null) { var t = Resources.Load<TextAsset>("SpireRooms/arcade"); try { all = t ? ArcadeCore.Read(t.text) : new Dictionary<int, ArcadeCore>(); } catch (Exception e) { Debug.LogError("Spire: SpireRooms/arcade could not be read (" + e.Message + ")"); all = new Dictionary<int, ArcadeCore>(); } } return all; } }
        public static bool Has(int door) { return All.ContainsKey(door); }
        /// where one stands before a door. Under an arcade the street begins later, and at three doors a tree stands right before them
        public static Vector3 Before(int door, Vector3 at, Vector3 out_, float far) { ArcadeCore a; return All.TryGetValue(door, out a) ? at + out_ * a.reach + new Vector3(out_.z, 0, -out_.x) * a.along : at + out_ * far; }
        /// round the tree: one place more on the way out
        public static bool Bend(int door) { ArcadeCore a; return All.TryGetValue(door, out a) && Math.Abs(a.along) > .6f; }
        /// no two keepers in these streets with the same hair and cut (Alikes.cs says what looks the same): whoever has a word about it in arcade.txt gets other hair
        public static void Dress(int door, Look l) { ArcadeCore a; if (!All.TryGetValue(door, out a) || a.hair == "") return; var q = a.hair.Split(','); l.hair = l.tip = Looks.Hex(q[0]); l.style = int.Parse(q[1]); }
        /// what fits the shared room to this door, or null. Called while the room is asked for; the fitting itself happens beside the game
        public static ArcadeCore For(int door)
        {
            ArcadeCore a; if (!All.TryGetValue(door, out a)) return null; var t = Resources.Load<TextAsset>("SpireRooms/k" + a.file); if (!t) return null; using (var o = new MemoryStream()) { using (var g = new GZipStream(new MemoryStream(t.bytes), CompressionMode.Decompress)) g.CopyTo(o); a.Codes(o.ToArray()); } Resources.UnloadAsset(t); return a;
        }

        // ---- they do not trade yet: they talk ----
        static readonly string[][] Words = {
            new[] { "Have a look round! Everything on the shelves was thrown on the wheel in the back room.", "Pick it up if you like, but with both hands, please.", "The blue ones are fired twice. The second time I hold my breath." },
            new[] { "Lavender for sleep, orange for the morning, and beeswax for people who read in bed.", "These burn for nine hours. I sat beside one and counted.", "Smell this one. No, not so close!" },
            new[] { "Paper from the mill, ink from oak galls, and a quill from a very proud goose.", "If you write a letter, write it by hand. It arrives slower and stays longer.", "The books on the left are finished. The empty ones on the right are more exciting." },
            new[] { "Everything here may be tried. That is what it is for.", "That horse has been round the shop more often than I have.", "Grown people buy the spinning tops. They always say it is for a nephew." },
            new[] { "Sit down wherever you like! The kettle is never cold here.", "The cake of the day is the one in front of you.", "Mint tea after a fight, black tea before one.", "Stay as long as you want. Nobody ever finished a pot in a hurry.", "The regulars sit by the wall. They say the cushions know them." } };
        public static void Talk(int door, List<Spot> L, Func<float, float, Vector3> place)
        {
            ArcadeCore a; if (!All.TryGetValue(door, out a)) return; var w = Words[a.file == 71 ? 4 : Mathf.Clamp(a.set - 1, 0, 3)]; L.Add(new Spot { p = place(a.kx, a.kz), r = 1.75f, say = "Talk to " + a.who, go = () => Menus.Say(a.who + ": \"" + w[said++ % w.Length] + "\"") });
        }
    }
}
