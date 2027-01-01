// Players fighting players in the open land: the rules alone and all their numbers (Anton, 31 December). Nothing of Unity and nothing of the line in here,
// so that the server (NetPvpServer.cs) and the game (Pvp.cs, PvpNetCore.cs) reckon with the very same file, and so that it can be tested by itself.
// The server program compiles this file too (C# 7.3): copy it into the folder server together with NetPvpServer.cs.
// To take MARKING out and leave the switch alone, set Marks to false: nothing else has to change.
using System;
using System.Collections.Generic;

namespace SpireRules
{
    public static class PvpRule
    {
        /// true: nobody is hurt without being marked first (Owen, 31 December). false: two who both have the switch on can hurt each other as they stand
        public const bool Marks = true;
        /// what the server puts at the end of its welcome, so that a game knows it may say V words at all
        public const string Welcome = "pvp1";
        // ---- WHERE: the one rule (Owen, 31 December: "Dont have pvp on the first floor and no pvp inside cities") ----
        /// the floors of the world on which players can fight each other at all. Floor One, the whole island of today, is not one of them
        public static bool Fights(int floor) { return floor >= 2; }
        /// the cities of the later floors, where nobody fights: per floor x, z and radius in cm, three numbers a city. A new floor fills in its own
        public static readonly Dictionary<int, int[]> Cities = new Dictionary<int, int[]>();
        /// the floor every player is on today. The server never takes a floor from a game's word
        public const int FloorToday = 1;
        public const int Levels = 3, MostLevel = 250;
        // times in ms
        public const int OffAfter = 300000;      // the switch goes off this long after it was turned off, counted anew from every fight with a player
        public const int MarkWarn = 3000;        // the first blow counts this long after the marked one's game said it has shown the alert
        public const int AckWait = 2000;         // ... and if that game never says so, this long after the alert went out, plus MarkWarn
        public const int MarkIdle = 60000;       // a mark ends after this long without a blow between the two
        public const int FarFor = 5000;          // ... or when the two were further apart than MarkFar for this long
        public const int PauseUsed = 120000;     // the same one cannot mark the same one again for this long after a mark with blows
        public const int PauseUnused = 45000;    // ... after a mark without a blow
        public const int PauseFall = 300000;     // ... after the marked one fell
        public const int Shield = 20000;         // after a fall nobody can mark him for this long once he is up again (it ends when he marks or strikes)
        public const int FightHolds = 8000;      // this long after a blow, saying "I am indoors" or "I am on a level" does not protect yet
        public const int LeapWait = 3000;        // whoever came by a leap cannot mark or strike for this long
        public const int LevelEvery = 45000;     // a level can rise by one in this time, and never fall
        public const int Fresh = 2500;           // an attacker whose place is older than this is not believed
        public const int Dodge = 450;            // a roll avoids blows for this long from its beginning
        // distances in cm
        public const int MarkReach = 4500, MarkFar = 9000, LeapSpeed = 4500 /* a second */;
        public const int MostMarks = 3;
        // life is 0..100 for every hero
        public const double MostShare = 24;      // one blow never takes more
        public const double HarmRate = 9, HarmMost = 28;   // what one attacker can take from players: so much a second, with so much saved up
        public const double HitRate = 9, HitMost = 16;     // blows a second
        public const double HealRate = 2.5, HealMost = 25; // in a fight with a player, life comes back at most so fast
        public const double Gear = 1.8;          // how much gear, points and draughts may add to a blow before the server cuts it
        public const double PerLevel = .06;      // Hero.DamagePerLevel and Hero.ArmourPerLevel

        // why not: said by the server, shown by the game
        public const int Ok = 0, YouOff = 1, TheyOff = 2, LevelsApart = 3, YouSafe = 4, TheySafe = 5, Far = 6, Shielded = 7, Paused = 8, Crowded = 9, OneMark = 10, TooOften = 11, JustCame = 12, NotThere = 13, Closed = 14;
        /// the one line of the book where nobody fights
        public const string NotHere = "Fighting other players begins on Floor Two.";
        public static string Say(int why)
        {
            switch (why)
            {
                case YouOff: return "Your switch is off"; case TheyOff: return "Does not fight players"; case LevelsApart: return "More than 3 levels apart"; case YouSafe: return "You are on safe ground"; case TheySafe: return "On safe ground"; case Far: return "Too far away";
                case Shielded: return "Just got up"; case Paused: return "Not again so soon"; case Crowded: return "Three have marked them already"; case OneMark: return "You hold a mark already"; case TooOften: return "Too many marks, wait a little"; case JustCame: return "One moment"; case NotThere: return "Not here"; case Closed: return NotHere;
            }
            return "";
        }
        // why a blow did not count
        public const int NoMark = 1, Warned = 2, TooFar = 3, Safe = 4, TooFast = 5, Dodged = 6, Down = 7, Off = 8;
        // why a mark ended
        public const int EndFall = 1, EndIdle = 2, EndFar = 3, EndBack = 4, EndGone = 5, EndSafe = 6, EndOff = 7;
        // what happened (the one event place of the server and of the game)
        public const int EvMark = 1, EvAlert = 2, EvEnd = 3, EvFall = 4;

        // ---- the classes, in the server's order ----
        public static readonly string[] Classes = { "blade", "shield", "archer", "wizard", "warlock", "necro", "dance", "healer", "brawl", "ironfist", "cleric", "druid" };
        // what the basic chain of a class deals a second to a creature at level 1 without gear (classes.json, moves.json and Skills.cs, 31 December)
        static readonly double[] Chain = { 54, 53, 61, 44, 62, 48, 60, 40, 54, 65, 55, 45 };
        // ClassD.def_: how much of a blow a class takes
        static readonly double[] Def = { .84, .70, .88, 1.25, 1.15, 1.02, 1.06, 1.10, .92, .76, .80, .95 };
        // abilities between the blows of the chain add about a quarter
        public const double Skills = 1.25;
        /// how long two equals take when one of them hits without a pause and the other takes a blow in full (def_ 1)
        public const double Seconds = 15;
        public static int ClassOf(string cls) { int i = Array.IndexOf(Classes, cls); return i < 0 ? 0 : i; }
        /// the one number per class in front of the damage between players
        public static double Tame(int cls) { return 100 / (Seconds * Skills * Chain[cls]); }
        public static double Takes(int cls) { return Def[cls]; }
        /// how long a fight between two of this class at the same level takes, in seconds, if every blow of the chain lands
        public static double Mirror(int cls) { return 100 / (Chain[cls] * Skills * Tame(cls) * Def[cls]); }
        static int In(int v, int lo, int hi) { return v < lo ? lo : v > hi ? hi : v; }
        static double Might(int level) { return 1 + PerLevel * (In(level, 1, MostLevel) - 1); }
        /// the hardest single blow somebody of this level can claim; more is cut down to this
        public static double CapHit(int level) { return 80 * Might(level) * Gear; }
        /// what a blow takes from the life (0..100) of the one hit. dmg: what the attacker's game says the blow is worth against a creature
        public static double Share(double dmg, int clsBy, int levelBy, int clsOn, int levelOn)
        {
            if (!(dmg > 0)) return 0; dmg = Math.Min(dmg, CapHit(levelBy)); double s = dmg * Tame(clsBy) * Def[clsOn] / Might(levelOn); return s > MostShare ? MostShare : s;
        }
        public static bool Near(int a, int b) { int d = a - b; return d <= Levels && d >= -Levels; }
        /// how far a blow of this class can reach, in cm
        public static int Reach(int cls) { return cls == 2 || cls == 3 || cls == 4 || cls == 7 ? 3000 : 1800; }
        /// stuns and pulls: the first in full, then half, then a quarter, then nothing, until 15 s have passed without one
        public const int LessenFor = 15000;
        public static double Lessen(int nth) { return nth <= 0 ? 1 : nth == 1 ? .5 : nth == 2 ? .25 : 0; }

        // ---- safe ground. place, flags, x and z as every game says them (NetSnap): cm ----
        public const int Indoors = 128, Elsewhere = 1024;
        /// the city, the palace and the ground before the gate, where the fallen are carried and friends meet (Isle.Outside, Palace.In, Wild.Fell)
        public static bool Town(int x, int z)
        {
            if (z > 14000 && z < 25100 && x > -6100 && x < 6100) return true;       // the palace with its court and steps
            if (z <= -5700) return z >= -11200 && x >= -2400 && x <= 2400;           // before the gate
            long a = (long)x * x + (long)z * z, b = (long)x * x + (long)(z - 9200) * (z - 9200); return a <= 6400L * 6400 || b <= 6400L * 6400;
        }
        /// said by the game itself and not to be checked by the server: a level of the Spire, the arena, a house, a tavern, a cave, the practice ground
        public static bool Said(int place, int flags) { return place != 0 || (flags & (Indoors | Elsewhere)) != 0; }
        /// a city of this floor. Floor One: its city, palace and gate (only of use where the editor lets Floor One fight, to try things out)
        public static bool Town(int floor, int x, int z)
        {
            if (floor <= 1) return Town(x, z); int[] c; if (!Cities.TryGetValue(floor, out c)) return false;
            for (int i = 0; i + 2 < c.Length; i += 3) { long dx = x - c[i], dz = z - c[i + 1]; if (dx * dx + dz * dz <= (long)c[i + 2] * c[i + 2]) return true; }
            return false;
        }
        public static bool SafeGround(int floor, int place, int flags, int x, int z) { return Said(place, flags) || Town(floor, x, z); }
    }
}
