// Evolving an ability (Owen, 1 January): with enough mastery an ability can become one of two evolved versions, which work in another way at the core. By Abel.
// The ability as it was made stays, and can be chosen again at any time outside a fight. Key, place on the bar, price, waiting time, upgrades and mastery stay the same: it is the same ability (SkillD) with another Cast.form.
// HOW IT HANGS ON THE GAME. Grades.Put (from Hero.CastOf) writes the form into the cast. Skills.Events asks Evolved.Events first: a cast with a form gets its moments from here instead of from the old list. Form 0 never comes in here.
// A NEW PAIR: two lines of Add in a file like EvolveWarlock.cs, and its list called in Fill below. Nothing else has to know of it: window, save, developer row and tests go through this list.
using System;
using System.Collections.Generic;
using UnityEngine;
using Ev = System.Collections.Generic.List<System.Collections.Generic.KeyValuePair<float, System.Action>>;

namespace SpireTest
{
    public static class Evolved
    {
        /// the step of mastery from which an ability can be evolved: 3 is Expert, the fourth. THE one number
        public const int From = 3;
        /// one evolved version. sort: for whom, in a few words. fair: between players its blows count so much, so that against one enemy it is worth what the original is (reckoned in evolve/tests/sim)
        public class Form { public string move, name, sort, text, nums; public int n; public float fair = 1; public Action<Hero, Ev> run; }
        static Dictionary<string, Form[]> all; static Dictionary<string, Form[]> All { get { if (all == null) { all = new Dictionary<string, Form[]>(); EvolveWarlock.Fill(); } return all; } }
        public static void Add(string move, int n, string name, string sort, string text, string nums, float fair, Action<Hero, Ev> run) { Form[] a; if (!all.TryGetValue(move, out a)) all[move] = a = new Form[2]; a[n - 1] = new Form { move = move, n = n, name = name, sort = sort, text = text, nums = nums, fair = fair, run = run }; }
        public static bool Has(string move) { return move != null && All.ContainsKey(move); }
        public static IEnumerable<string> Moves { get { return All.Keys; } }
        /// n: 1 or 2. null: there is no such version
        public static Form Of(string move, int n) { Form[] a; return n < 1 || n > 2 || move == null || !All.TryGetValue(move, out a) ? null : a[n - 1]; }

        // ---- what is open ----
        const string Key = "spire.evolve.open"; static int open = -1;
        /// the developer row: every ability may evolve, whatever its step
        public static bool AllOpen { get { if (!Dev.Allowed) return false; if (open < 0) open = PlayerPrefs.GetInt(Key, 0); return open == 1; } set { open = value ? 1 : 0; PlayerPrefs.SetInt(Key, open); PlayerPrefs.Save(); } }
        public static bool Open(Hero h, string move) { return Has(move) && Grades.Can(move) && (AllOpen || Grades.Step(h, move) >= From); }
        /// the number in the save becomes the form that is played. A number nobody knows, or a step that is not reached: as it was made
        public static int Played(Hero h, string move, int saved) { if (Try >= 0) return Of(move, Try) != null ? Try : 0; return saved > 0 && Of(move, saved) != null && Open(h, move) ? saved : 0; }
        /// the developer row: this form of everything, only played, never saved. -1: as it was chosen
        public static int Try = -1;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void Begin_() { Try = open = -1; }
        /// "as it was made", once it has been chosen again. Not 0: of two saves the one that says something wins (MasteryCore.Book.Join), and 0 says nothing. Every version reads it as the ability as it was made
        public const int AsMade = 9;
        /// like the points of the tree: not in a fight. The dummy that only stands there is no fight
        public static bool Fighting { get { var h = Fight.P; return Duel.On || h != null && !h.peace && !h.down && Fight.Active && Fight.Foes.Exists(f => f.Alive && !f.passive && (!Wild.On || f.Hunting)); } }
        /// null: done. Otherwise why not
        public static string Choose(Hero h, string move, int n)
        {
            if (h == null || n != 0 && Of(move, n) == null) return "Not there"; if (Fighting) return "Not in a fight"; if (!Open(h, move)) return "Opens at " + Grades.Name(From); Try = -1; /* who chooses wants to play his choice */ if (Grades.Form(h, move) == n) return null;
            Grades.Evolved_(h, move, n == 0 ? AsMade : n); if (Game.I != null) Game.I.Save(); return null;
        }

        // ---- what a cast does ----
        /// Grades.Put: between players (even) the strength is that of the original
        public static void Put(Cast x, bool even) { if (!even) return; var f = Of(x.s.move, x.form); if (f != null) x.D *= f.fair; }
        /// Skills.Events: true when this cast is an evolved one; its moments are then in the list
        public static bool Events(Hero p, string m, Ev into) { var x = Fight.cx; if (x == null || x.form == 0 || x.s == null || x.s.move != m) return false; var f = Of(m, x.form); if (f == null) return false; f.run(p, into); return true; }

        // ---- Blood debt (EvolveWarlock.cs): asked where the hero is struck, and told where he strikes ----
        /// Hero.TakeHit: what is left of a blow
        public static float Taken(Hero h, float dmg) { return EvolveWarlock.Owing(h) && dmg > 0 ? EvolveWarlock.Written(h, dmg) : dmg; }
        /// Grades.Landed
        public static void Landed(Hero h) { if (EvolveWarlock.Owing(h)) EvolveWarlock.PaidOff(); }
        /// the colour of the specks of a shield: those of Glass shell are violet
        public static Color Shell(Hero h, Color was) { return EvolveWarlock.Glass(h) ? EvolveWarlock.Violet : was; }
    }
}
