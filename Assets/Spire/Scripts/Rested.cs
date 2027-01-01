// Rested: whoever logs out in a town, or in a house of his own, finds a faded purple stretch in his bar of experience when he comes back. As far as it reaches he gains double, and once he is past it, it is gone.
// The longer he was away the longer it is: up to 15% of the level after an hour in a town, up to 20% after an hour in his own house. As Owen asked, "like WoW". By Jerry Jr.
// Kept for each hero in "spire.unity.<class>.rest": how much experience the stretch still covers, where he was last seen, and when.
using System;
using System.Globalization;
using UnityEngine;

namespace SpireTest
{
    public static class Rested
    {
        /// players get it once this is true; in the Unity editor it is always on
        public static bool ForPlayers = false; public static bool On { get { return ForPlayers || Dev.Allowed; } }
        public const float Town = .15f, House = .20f; public const long Full = 3600;

        public class State { public int pool, place; public long at; }   // place 0: out in the land or in the Spire, 1: a town, 2: his own house
        static readonly CultureInfo Inv = CultureInfo.InvariantCulture;
        public static string Write(State s) { return string.Format(Inv, "{0}|{1}|{2}", s.pool, s.place, s.at); }
        public static State Read(string t)
        {
            var s = new State(); var q = (t ?? "").Split('|'); int b, p; long a; if (q.Length != 3 || !int.TryParse(q[0], NumberStyles.Integer, Inv, out b) || !int.TryParse(q[1], out p) || !long.TryParse(q[2], NumberStyles.Integer, Inv, out a)) return s;
            s.pool = Mathf.Max(0, b); s.place = p == 1 || p == 2 ? p : 0; s.at = a; return s;
        }
        /// how far the stretch may reach at most, in experience, for a level that takes so much
        public static int Most(int place, int need) { return place < 1 ? 0 : Mathf.RoundToInt((place == 2 ? House : Town) * need); }
        /// he is back. What the rest brought is added to what is left, up to the most of that place. true: there is more than before
        public static bool Wake(State s, long now, int need)
        {
            s.pool = Mathf.Min(s.pool, Most(2, need)); int most = Most(s.place, need), more = s.at > 0 && now > s.at ? Mathf.RoundToInt(most * Mathf.Clamp01((now - s.at) / (float)Full)) : 0; s.place = 0; s.at = now;
            int to = Mathf.Max(s.pool, Mathf.Min(most, s.pool + more)); bool up = to > s.pool; s.pool = to; return up;
        }
        /// a gain of n: double as far as the stretch reaches, plain after that. Leaves in pool what is left of it
        public static int Gain(int n, ref int pool) { if (n <= 0 || pool <= 0) return n; if (2 * n <= pool) { pool -= 2 * n; return 2 * n; } int half = (pool + 1) / 2; pool = 0; return n + half; }

        // ---- the one who is played now ----
        static State me; static string who = "";
        /// how much experience the stretch still covers
        public static int Pool { get { return On && me != null ? me.pool : 0; } }
        public static int More(int n) { if (Pool <= 0) return n; int got = Gain(n, ref me.pool); if (me.pool <= 0) Menus.Say("You are no longer rested"); return got; }
        public static readonly Color Plain = new Color(1, .56f, .16f), Slept = new Color(.68f, .40f, 1, .55f);
        static string Key { get { return Who.P + "spire.unity." + Wield.One(Game.I.hero.c.id) + ".rest"; } } // WEAPON
        static bool May { get { return On && !In.Robot && !Who.Between && !Menus.Showing && Game.I != null && Game.I.hero != null && Game.Now != Mode.Pick && !Heroes.Free && Heroes.Has(Game.I.hero.c.id); } }
        static long Now { get { return DateTimeOffset.UtcNow.ToUnixTimeSeconds(); } }
        // the towns of Floor One: middle and reach, from the doors of their houses
        static readonly float[] Towns_ = { 0, -555, 75, 245, -1330, 90, -300, 62, 75, 340, 110, 70, -535, -340, 80, 528, -412, 85, -305, -1285, 65, -10, -1208, 60 };
        static int Place()
        {
            if (Game.Now != Mode.City) return 0; if (Inside.On) return Home.Mine(Inside.Place) != null ? 2 : 1; if (Cave.On || Afloat.On) return 0; if (Inn.In) return 1; var p = Game.I.hero.pos; if (!Isle.Outside(p)) return 1;
            for (int i = 0; i < Towns_.Length; i += 3) { float x = p.x - Towns_[i], z = p.z - Towns_[i + 1], r = Towns_[i + 2]; if (x * x + z * z < r * r) return 1; } return 0;
        }
        static void Keep() { if (me == null || !May || who != Key) return; me.place = Place(); me.at = Now; PlayerPrefs.SetString(who, Write(me)); }
        static void Step()
        {
            if (!May) { if (Game.I == null || Game.I.hero == null || Game.Now == Mode.Pick || !On) { me = null; who = ""; } return; } if (who == Key) return;
            who = Key; me = Read(PlayerPrefs.GetString(who, "")); int place = me.place; var h = Game.I.hero; if (h.level >= ZoneRules.Top) me.pool = 0; else if (Wake(me, Now, DB.XpFor(h.level))) Tell(place); Keep();
        }
        static void Tell(int place) { Menus.Say((place == 2 ? "You slept in your own bed" : "You had a good rest in town") + ": double experience for the purple part of your bar"); }

        class Clock : MonoBehaviour
        {
            static Clock I; float next;
            [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)] static void Boot() { me = null; who = ""; if (Application.isBatchMode || I) return; var g = new GameObject("Rested"); DontDestroyOnLoad(g); I = g.AddComponent<Clock>(); }
            void Update() { Step(); if (Time.unscaledTime > next) { next = Time.unscaledTime + 5; Keep(); } }
            void OnApplicationQuit() { Keep(); PlayerPrefs.Save(); }
        }
#if UNITY_EDITOR
        // to try it without waiting for an hour
        static void Try(int place, long away) { if (!Application.isPlaying || !May || me == null) { Debug.Log("Rested: press Play and enter the city with a hero below the highest level first"); return; } me.pool = 0; me.place = place; me.at = Now - away; if (Game.I.hero.level < ZoneRules.Top && Wake(me, Now, DB.XpFor(Game.I.hero.level))) Tell(place); }
        [UnityEditor.MenuItem("Spire/Rested/As after an hour in a town")] static void Try1() { Try(1, 3600); }
        [UnityEditor.MenuItem("Spire/Rested/As after an hour in my own house")] static void Try2() { Try(2, 3600); }
        [UnityEditor.MenuItem("Spire/Rested/As after 20 minutes in a town")] static void Try3() { Try(1, 1200); }
        [UnityEditor.MenuItem("Spire/Rested/Tired again")] static void Try0() { if (me != null) me.pool = 0; }
        [UnityEditor.MenuItem("Spire/Rested/Gain 10 experience")] static void Try4() { if (May) Game.I.hero.GainXp(10); }
#endif
    }

    public static partial class Menus
    {
        // the bar of experience of the one who is played: orange as far as he is, and faded purple as far as his rest reaches
        static void XpBar(float x, float y, float w, float h, bool paper = false)
        {
            if (P.level >= ZoneRules.Top) { Mx.Bar(x, y, w, h, 1, Rested.Plain, paper); return; } float need = DB.XpFor(P.level), v = Mathf.Clamp01(P.xp / need); int r = Rested.Pool; if (r <= 0) { Mx.Bar(x, y, w, h, v, Rested.Plain, paper); return; }
            float to = Mathf.Clamp01((P.xp + r) / need); Mx.Bar(x, y, w, h, to, Rested.Slept, paper); if (v > 0) Mx.Nine("barfill", x, y, Mathf.Max(h, w * v), h, 24, h / 2, Rested.Plain);
        }
    }
}
