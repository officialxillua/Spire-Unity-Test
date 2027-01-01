// Hearing, the rules alone: how far and how clearly somebody sees a sound, what teaches it, and who hears the hero. Nothing of Unity in here, so that it can be tested by itself. By Milo.
using System;

namespace SpireTest
{
    public enum Noise { Step, Breath, Growl, Voice, Blow, Hoof, Chest }

    public static class HearingCore
    {
        // ---- all numbers ----
        /// points from which one is a beginner, in the middle, a master (life levels 1, 5 and 10). Below the first one sees nothing yet, but learns
        public static readonly int[] From = { 10, 400, 2025 };
        /// metres at which a sound as loud as a growl is still seen, by level 0 to 3; and how much of that is left through a wall or a hill
        public static readonly float[] Reach = { 0, 12, 22, 38 }, Wall = { 0, .7f, .8f, 1 };
        /// how far each noise carries against a growl: step, breath, growl, voice, blow, hoof, chest
        public static readonly float[] Carry = { .6f, .5f, 1, 1, .9f, .75f, .5f };
        /// the ear without any skill, in metres: what is heard within this teaches
        public const float Ear = 14;
        /// how blurred the ring and the shape are, by level
        public static readonly float[] BlurRing = { .3f, .26f, .15f, .09f }, BlurShape = { 1, 1, .30f, .05f };
        /// the last part of the way over which a sound fades out; the part of the way within which its shape is seen
        public const float Fade = .4f, ShapeWithin = .75f;
        /// other players: a run is heard this far, a walk and a sneak less. No skill goes beyond it
        public const float OthersRun = 9;
        /// how much shows of what one could see anyway: in the dark, behind something; below Least nothing is drawn
        public const float Behind = .85f, Least = .07f;
        /// sounds that are followed at once, and shown at once
        public const int Follow = 24, Most = 8, Bodies = 4;
        /// points: a creature, a thief, a chest. The same one teaches again after so many seconds
        public const int Creature = 8, Thief = 15, Chest = 12; public const float Again = 900;
        /// found: heard so often while unseen, so many metres gone towards it, and near enough to see it (dug in: near enough to step on it)
        public const int Times = 2; public const float Came = 3, Sight = 8, Buried = 2.6f, Far = 10;
        /// how loud the hero is: sneaking, walking, running, in a fight; 1 is a run
        public const float Sneak = .1f, Walk = .35f, Run = 1, Fight = 1.5f, Ride = 1.3f; public const float StillBelow = .3f, SneakAt = 1.3f, WalkAt = 2.6f, RunAt = 6;
        /// creatures with eyes: a fight is noticed from this much further; and through a wall this part of the way, for a run
        public const float FightFurther = 1.25f, ThroughWall = .4f;
        /// those who hunt by sound: they lose the hero after so many quiet seconds; whoever touches them is felt
        public const float GiveUp = 5, Touch = .7f;

        // ---- the levels ----
        public static int Level(int points) { int l = 0; while (l < From.Length && points >= From[l]) l++; return l; }

        // ---- what one sees ----
        static float Clamp(float x) { return x < 0 ? 0 : x > 1 ? 1 : x; } static float Smooth(float x) { x = Clamp(x); return x * x * (3 - 2 * x); }
        /// how far this noise is seen
        public static float Range(int level, Noise n, bool wall) { level = Math.Max(0, Math.Min(3, level)); return Reach[level] * Carry[(int)n] * (wall ? Wall[level] : 1); }
        /// the steps of another player: never further than one would hear them
        public static float OthersRange(int level, float speed, bool wall) { return Math.Min(Range(level, Noise.Step, wall), OthersRun * Math.Min(1, Loud(speed, false, false, false))); }
        /// 1 near, 0 at the end of the way
        public static float Clear(float d, float range) { return range <= 0 || d >= range ? 0 : Smooth((range - d) / (range * Fade)); }
        /// how much of it is needed at all: dark 0 to 1, or something in between
        public static float Need(float dark, bool behind) { return Math.Max(Smooth((dark - .25f) / .5f), behind ? Behind : 0); }

        // ---- learning ----
        /// one could not see where it came from
        public static bool Unseen(float dark, bool behind, float d) { return behind || dark > .6f && d > Far; }
        public static bool Found(int heard, bool cameItself, float went, float d, bool free, bool buried) { return heard >= Times && !cameItself && went >= Came && (buried ? d <= Buried : free && d <= Sight); }

        // ---- who hears the hero ----
        public static float Loud(float speed, bool falls, bool fights, bool rides)
        {
            if (fights) return Fight; if (rides && speed > StillBelow) return Ride; if (falls) return Run; if (speed < StillBelow) return 0; if (speed <= SneakAt) return Sneak;
            if (speed <= WalkAt) return Sneak + (Walk - Sneak) * (speed - SneakAt) / (WalkAt - SneakAt); return speed >= RunAt ? Run : Walk + (Run - Walk) * (speed - WalkAt) / (RunAt - WalkAt);
        }
        /// for eyes: how much further than usual a creature notices him
        public static float Further(float loud) { return loud >= Fight ? FightFurther : 1; }
        /// for those with eyes, through a wall: metres
        public static float Through(float sees, float loud) { return sees * ThroughWall * loud; }
        /// for those who hunt by sound: ear is what they hear of a run, in metres
        public static bool Hears(float ear, float loud, float d, float size) { return d < ear * loud || d < size + Touch; }
    }
}
