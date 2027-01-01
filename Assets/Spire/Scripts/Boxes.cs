// The ability boxes: which key belongs to each of them, and boxes somebody has added to the ten. Arranged under U (MenusLay.cs). By Jerry Jr, for Owen.
// The ten stay what they were (Hero.slots, saved with the hero and the account). An added box keeps the name of a move for each class, on this computer only.
// Places: 0 to 9 the ten, 10 the move of the class, 11 the parry, 12 food, 13 and on the added ones.
using System;
using System.Collections.Generic;
using UnityEngine;

namespace SpireTest
{
    public static class Boxes
    {
        public const int Move = 10, Parry = 11, Food = 12, First = 13, Most = 10; const string Where = "spire.boxes";
        static readonly List<int> more = new List<int>(); static int[] standard; static bool read; static string cls = ""; static readonly string[] on = new string[Most];
        /// how many boxes were added
        public static int N { get { Read(); return more.Count; } }

        public static int Code(int place) { Read(); return Raw(place); }
        static int Raw(int place) { return place < 10 ? In.Keys[(int)Act.S1 + place] : place == Move ? In.Keys[(int)Act.ClassMove] : place == Parry ? In.Keys[(int)Act.Parry] : place == Food ? MKeys.K[(int)MKey.Eat] : more[place - First]; }
        static void Lay(int place, int code)
        {
            if (place < 10) { In.Keys[(int)Act.S1 + place] = code; In.SlotKey[place] = In.KeyText(code); } else if (place == Move) In.Keys[(int)Act.ClassMove] = code; else if (place == Parry) In.Keys[(int)Act.Parry] = code; else if (place == Food) { MKeys.K[(int)MKey.Eat] = code; MKeys.Names[(int)MKey.Eat] = In.KeyText(code); } else more[place - First] = code;
        }
        public static string Name(int place) { int c = Code(place); string s; if (!keyText.TryGetValue(c, out s)) keyText[c] = s = In.KeyText(c); return s; } static readonly Dictionary<int, string> keyText = new Dictionary<int, string>(); // HUD-LAY: asked for in every picture; the name of a key never changes
        public static string Called(int place) { return place < 10 ? "Ability box " + (place + 1) : place == Move ? Wield.Word("Class move") : place == Parry ? "Parry" : place == Food ? "Food and drink" : "Added box " + (place - First + 1); } // WEAPON

        // ---- kept ----
        static void Read()
        {
            if (read) return; read = true; standard = new int[First]; for (int i = 0; i < First; i++) standard[i] = Raw(i); if (In.Robot) return; var t = PlayerPrefs.GetString(Where, ""); if (t == "") return; var q = t.Split(','); if (q.Length < First) return;
            var c = new List<int>(); foreach (var s in q) { int v = In.KeyOf(s); if (v == 0 || c.Contains(v) || c.Count >= First + Most) return; c.Add(v); } for (int i = First; i < c.Count; i++) more.Add(0); for (int i = 0; i < c.Count; i++) Lay(i, c[i]);
        }
        static void Keep() { if (In.Robot) return; var a = new List<string>(); for (int i = 0; i < First + more.Count; i++) a.Add(In.KeyWord(Raw(i))); PlayerPrefs.SetString(Where, string.Join(",", a)); PlayerPrefs.Save(); }
        /// the style of the fight has changed: another bar
        public static void Again() { cls = ""; }
        static void Mine(Hero h) { if (h == null) return; string id = Combat.Tag(h); if (id == cls) return; cls = id; var q = PlayerPrefs.GetString(Where + "." + cls, "").Split(','); for (int i = 0; i < Most; i++) on[i] = i < q.Length ? q[i] : ""; }

        // ---- another key for a box ----
        static int Holds(int code) { for (int i = 0; i < First + more.Count; i++) if (Raw(i) == code) return i; return -1; }
        public static bool Uses(int code) { Read(); return Holds(code) >= 0; }
        static readonly string[] Acts = { "walking", "walking", "walking", "walking", "sprinting", "dodging", "jumping", "", "the launch", "", "use and talk", "locking on", "your skills", "pause", "dev mode", "", "", "", "", "", "", "", "", "", "", "photos", "the map" };
        static readonly string[] Menu = { "your hero", "your bag", "your skills", "your quests", "the map", "your horse", "people", "settings", "the book", "emotes", "chat", "", "use and talk", "yes", "no", "the menus", "the menus", "the menus", "the menus", "chat", "pause", "the menus", "the menus", "sound", "walking slowly", "your weapon", "the next enemy", "the mouse pointer", "", "your stats", "walking slowly", "chat", "arranging the screen" };
        // whom a key belongs to that no box may have; "" when it is free
        static string Taken(int code)
        {
            for (int i = 0; i < Acts.Length; i++) if (Acts[i] != "" && In.Keys[i] == code && (i != (int)Act.Test || Dev.Allowed)) return Acts[i]; for (int i = 0; i < Menu.Length; i++) if (Menu[i] != "" && MKeys.K[i] == code) return Menu[i];
            string w = In.KeyWord(code); return w == "R" ? "calling pets" : code == Pvp.Key ? "marking a player" /* PVP */ : Dev.Allowed && (w == "F4" || w == "F8" || w == "Backquote" || w == "BackQuote") ? "dev mode" : "";
        }
        /// PVP: whom a key belongs to, a box or anything else; "" when it is free (Pvp.cs asks before it takes a key)
        public static string Whose(int code) { Read(); int b = Holds(code); return b >= 0 ? Called(b).ToLowerInvariant() : Taken(code); }
        /// gives a box this key. If another box has it, the two change places. Gives back what there is to say
        public static string Give(int place, int code)
        {
            Read(); int was = Raw(place); if (was == code) return Called(place) + " stays on " + In.KeyText(code); string t = Taken(code); if (t != "") return In.KeyText(code) + " is for " + t + ". Try another key";
            int other = Holds(code); if (other >= 0) Lay(other, was); Lay(place, code); Keep(); return Called(place) + " is on " + In.KeyText(code) + (other >= 0 ? ", " + Called(other).ToLower() + " on " + In.KeyText(was) : "");
        }
        public static void Standard() { Read(); var held = more.ToArray(); for (int i = 0; i < First; i++) Lay(i, standard[i]); for (int i = 0; i < held.Length; i++) more[i] = -1 - i; for (int i = 0; i < held.Length; i++) more[i] = Array.IndexOf(standard, held[i]) < 0 ? held[i] : Free(); Keep(); }
        static int Free() { foreach (var w in new[] { "Minus", "Equals", "G", "V", "B", "F5", "F6", "F7", "F11", "F12", "LeftBracket", "RightBracket", "T", "Z", "F", "1", "2", "3", "4", "5", "6", "7", "8", "9", "0" }) { int c = In.KeyOf(w.Length == 1 && char.IsDigit(w[0]) ? In.DigitWord + w : w); if (c != 0 && Holds(c) < 0 && Taken(c) == "") return c; } return 0; }

        // ---- more boxes ----
        public static bool Add() { Read(); if (more.Count >= Most) return false; int c = Free(); if (c == 0) return false; more.Add(c); on[more.Count - 1] = ""; Keep(); return true; }
        /// the ones after it move up, for every class
        public static void Remove(int i)
        {
            Read(); if (i < 0 || i >= more.Count) return; more.RemoveAt(i); foreach (var c in DB.Classes) foreach (var way in new[] { "", ".action" }) { string k = Where + "." + c.id + way; var q = new List<string>(PlayerPrefs.GetString(k, "").Split(',')); if (i < q.Count) { q.RemoveAt(i); PlayerPrefs.SetString(k, string.Join(",", q)); } } cls = ""; Turned++; Keep();
        }
        /// what lies in an added box: the move of an ability, "pet:2" for a pet, "" for nothing
        public static string On(Hero h, int i) { Mine(h); string m = i >= 0 && i < N ? on[i] ?? "" : ""; return m == "pet:0" ? "" : m; /* Whelp is gone */ }
        /// which ability of this hero lies in an added box; -1: none, or one he has not learned
        public static int In_(Hero h, int i) { string m = On(h, i); if (m == "") return -1; int k = -1; var a = h.c.skills; for (int j = 0; j < a.Length; j++) if (a[j].move == m) { k = j; break; } /* HUD-LAY: without a new object in every picture */ return k >= 0 && k < h.own.Length && h.own[k] >= 0 ? k : -1; }
        /// goes up with every change, for whoever keeps a list of what lies in the boxes
        public static int Turned; public static IEnumerable<string> Moves(Hero h) { for (int i = 0; i < N; i++) { string m = On(h, i); if (m != "" && !m.StartsWith("pet:")) yield return m; } }
        public static void Fill(Hero h, int i, string what) { if (i < 0 || i >= N) return; Mine(h); on[i] = what; Turned++; PlayerPrefs.SetString(Where + "." + cls, string.Join(",", on)); PlayerPrefs.Save(); }
        public static void Fill(Hero h, int i, int skill) { if (skill >= 0 && skill < h.c.skills.Length && h.own[skill] >= 0 && !DoubleJump.Is(h.c.skills[skill])) Fill(h, i, h.c.skills[skill].move); }
        /// its picture. While somebody tries abilities out in the editor they lie in other places than their pictures
        public static Texture2D Pic(Hero h, int i)
        {
            int k = In_(h, i); if (k < 0) return null;
#if UNITY_EDITOR
            if (DevTree.Playing) return DevTree.Pic(h.c.skills[k].move);
#endif
            return h.path > 0 ? null : Mx.Skill(Game.I.classI, k); // the second and third way: whoever draws it takes SkillPic (OtherWays.cs)
        }
        /// a pet lies in this box: it comes, or heels, or goes on. False when there is none
        public static bool Pet(Hero h, int i) { string m = On(h, i); int k; if (!m.StartsWith("pet:") || !int.TryParse(m.Substring(4), out k)) return false; if (h.c.id != WarlockWays.Cls || !WarlockWays.CanBe(h)) return true; if (WarlockWays.PetOut == k) WarlockWays.Heel(!WarlockWays.PetHeels); else WarlockWays.Call(k); return true; }
        /// what lies on a key as Hero.Press hands it over: 0 to 9 the ten, 10 and on the added ones
        public static int Skill(Hero h, int key) { return key < 10 ? Combat.Slot(h, key) : key - 10 < N ? In_(h, key - 10) : -1; }
        public static bool Down(int i) { return i < N && In.Code(more[i]); }
    }
}
