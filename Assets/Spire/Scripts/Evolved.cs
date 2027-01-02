// Evolving an ability (Owen, 1 January): with enough mastery an ability can become one of two evolved versions, which work in another way at the core. By Abel.
// The ability as it was made stays, and can be chosen again at any time outside a fight. Key, place on the bar, price, waiting time, upgrades and mastery stay the same: it is the same ability (SkillD) with another Cast.form.
// HOW IT HANGS ON THE GAME. Grades.Put (from Hero.CastOf) writes the form into the cast. Skills.Events asks Evolved.Events first: a cast with a form gets its moments from here instead of from the old list. Form 0 never comes in here.
// THE NAMES of all of them stand in EvolveNames.cs, one line each. A version that only has its name is "Being made": one can read it in the window, nobody can choose it, and no save ever says it.
// TO MAKE ONE: one line in EvolvePlays.cs gives it its play. From then on it can be chosen. Nothing else has to know of it: window, save, developer row and tests go through this list.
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
        /// one evolved version. id: the movement of the ability, then -A or -B (n is 1 or 2). run: its moments; null: it is still being made. plays: the body plays this movement instead (EvolvePlays.cs). sort: for whom, in a few words. fair: between players its blows count so much, so that against one enemy it is worth what the original is (reckoned in evolve/tests/sim)
        public class Form { public string cls, way, move, name, sort = "", text, nums = "", plays; public string id { get { return move + (n == 1 ? "-A" : "-B"); } } public bool Made { get { return run != null; } } public int n; public float fair = 1; public Action<Hero, Ev> run; }
        static Dictionary<string, Form[]> all; static Dictionary<string, Form[]> All { get { if (all == null) { all = new Dictionary<string, Form[]>(); EvolveNames.Fill(); EvolveWarlock.Fill(); EvolvePlays.Fill(); } return all; } }
        public static void Add(string move, int n, string name, string sort, string text, string nums, float fair, Action<Hero, Ev> run) { Form[] a; if (!all.TryGetValue(move, out a)) all[move] = a = new Form[2]; a[n - 1] = new Form { move = move, n = n, name = name, sort = sort, text = text, nums = nums, fair = fair, run = run }; }
        /// a name without a play (EvolveNames.cs)
        public static void Name(string cls, string way, string move, int n, string name, string text) { Add(move, n, name, "", text, "", 1, null); var f = all[move][n - 1]; f.cls = cls; f.way = way; }
        /// EvolvePlays.cs: this version has its play now, and can be chosen. id: as in EvolveNames.cs. The blows that are written in the movement itself (moves.json) fall away: what strikes comes from run
        public static Form Make(string id, Action<Hero, Ev> run, string sort = "", string nums = "", float fair = 1, string plays = null) { int i = id.LastIndexOf('-'); var f = i < 1 ? null : Of(id.Substring(0, i), id.EndsWith("-A") ? 1 : id.EndsWith("-B") ? 2 : 0); if (f == null) { Debug.LogError("Spire: there is no evolved ability " + id + " (EvolveNames.cs)"); return null; } f.run = run; f.sort = sort; f.nums = nums; f.fair = fair; f.plays = plays; return f; }
        public static IEnumerable<Form> Everyone { get { foreach (var a in All.Values) foreach (var f in a) if (f != null) yield return f; } }
        /// has one of the two its play already
        public static bool AnyMade(string move) { for (int n = 1; n < 3; n++) { var f = Of(move, n); if (f != null && f.Made) return true; } return false; }
        /// for whoever draws: the id of the version he plays just now, such as "S0-A", or null
        public static string Id(Hero h) { var x = h != null ? h.Using : null; var f = x == null || x.form == 0 || x.s == null ? null : Of(x.s.move, x.form); return f != null ? f.id : null; }
        public static bool Has(string move) { return move != null && All.ContainsKey(move); }
        public static IEnumerable<string> Moves { get { return All.Keys; } }
        /// n: 1 or 2. null: there is no such version
        public static Form Of(string move, int n) { Form[] a; return n < 1 || n > 2 || move == null || !All.TryGetValue(move, out a) ? null : a[n - 1]; }

        // ---- what is open ----
        const string Key = "spire.evolve.open"; static int open = -1;
        /// the developer row: every ability may evolve, whatever its step
        public static bool AllOpen { get { if (!Dev.Allowed) return false; if (open < 0) open = PlayerPrefs.GetInt(Key, 0); return open == 1; } set { open = value ? 1 : 0; PlayerPrefs.SetInt(Key, open); PlayerPrefs.Save(); } }
        public static bool Open(Hero h, string move) { return Has(move) && Grades.Can(move) && (AllOpen || Grades.Step(h, move) >= From); }
        static bool Plays(string move, int n) { var f = Of(move, n); return f != null && f.Made; }
#if UNITY_EDITOR
        static bool unmade; static readonly Dictionary<string, int> held = new Dictionary<string, int>();
        /// the developer row, in the editor only: what is still being made can be chosen too. The ability then plays as it was made, and the choice is never saved
        public static bool Unmade { get { return unmade; } set { unmade = value; if (!value) held.Clear(); } }
        static int Held(string move) { int n; return unmade && held.TryGetValue(move, out n) ? n : 0; } static void Hold(string move, int n) { held.Remove(move); if (n > 0) held[move] = n; }
#else
        public static bool Unmade { get { return false; } } static int Held(string move) { return 0; } static void Hold(string move, int n) { }
#endif
        /// can this one be chosen, as far as it is made
        public static bool Ready(string move, int n) { return n == 0 || Of(move, n) != null && (Plays(move, n) || Unmade); }
        /// the number in the save becomes the form that is played. A number nobody knows, one that is not made, or a step that is not reached: as it was made
        public static int Played(Hero h, string move, int saved) { if (Try >= 0) return Plays(move, Try) ? Try : 0; if (Held(move) > 0) return Held(move); return saved > 0 && Plays(move, saved) && Open(h, move) ? saved : 0; }
        /// the developer row: this form of everything, only played, never saved. -1: as it was chosen
        public static int Try = -1;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void Begin_() { Try = open = -1; 
#if UNITY_EDITOR
            Unmade = false;
#endif
        }
        /// "as it was made", once it has been chosen again. Not 0: of two saves the one that says something wins (MasteryCore.Book.Join), and 0 says nothing. Every version reads it as the ability as it was made
        public const int AsMade = 9;
        /// like the points of the tree: not in a fight. The dummy that only stands there is no fight
        public static bool Fighting { get { var h = Fight.P; return Duel.On || h != null && !h.peace && !h.down && Fight.Active && Fight.Foes.Exists(f => f.Alive && !f.passive && (!Wild.On || f.Hunting)); } }
        /// null: done. Otherwise why not
        public static string Choose(Hero h, string move, int n)
        {
            if (h == null || n != 0 && Of(move, n) == null) return "Not there"; if (Fighting) return "Not in a fight"; if (!Open(h, move)) return "Opens at " + Grades.Name(From); if (!Ready(move, n)) return "Being made"; Try = -1; /* who chooses wants to play his choice */ if (n > 0 && !Plays(move, n)) { Hold(move, n); return null; } Hold(move, 0); if (Grades.Form(h, move) == n) return null;
            Grades.Evolved_(h, move, n == 0 ? AsMade : n); if (Game.I != null) Game.I.Save(); return null;
        }

        // ---- what a cast does ----
        /// Grades.Put: between players (even) the strength is that of the original
        public static void Put(Cast x, bool even) { var f = Of(x.s.move, x.form); if (f == null || !f.Made) { x.form = 0; return; } if (even) x.D *= f.fair; }
        /// Hero.Begin: the movement the body plays for this cast
        public static string Body(string name, Cast x) { if (x == null || x.form == 0 || x.s == null || x.s.move != name) return name; var f = Of(name, x.form); return f != null && f.plays != null && DB.Moves.ContainsKey(f.plays) ? f.plays : name; }
        /// Hero.Begin: and that movement without its own blows, if it has any
        public static MoveD Bare(MoveD m, Cast x) { if (x == null || x.form == 0 || x.s == null || m.hits.Length == 0) return m; var f = Of(x.s.move, x.form); return f == null || !f.Made || m.id != x.s.move && m.id != f.plays ? m : new MoveD { id = m.id, d = m.d, c = m.c, inv = m.inv, mv = m.mv, spin = m.spin, col = m.col, heavy = m.heavy, hits = new HitD[0], k = m.k }; }
        /// Hero.Begin: the moments of an evolved cast, whichever weapon; null: as they always were
        public static Ev Moments(Hero p, Cast x, string name) { if (x == null || x.form == 0) return null; var l = new Ev(); return Events(p, name, l) ? l : null; }
        /// Skills.Events: true when this cast is an evolved one; its moments are then in the list
        public static bool Events(Hero p, string m, Ev into) { var x = Fight.cx; if (x == null || x.form == 0 || x.s == null) return false; var f = Of(x.s.move, x.form); if (f == null || !f.Made || x.s.move != m && f.plays != m) return false; f.run(p, into); return true; }

        // ---- Blood debt (EvolveWarlock.cs): asked where the hero is struck, and told where he strikes ----
        /// Hero.TakeHit: what is left of a blow
        public static float Taken(Hero h, float dmg) { return EvolveWarlock.Owing(h) && dmg > 0 ? EvolveWarlock.Written(h, dmg) : dmg; }
        /// Grades.Landed
        public static void Landed(Hero h) { if (EvolveWarlock.Owing(h)) EvolveWarlock.PaidOff(); }
        /// the colour of the specks of a shield: those of Glass shell are violet
        public static Color Shell(Hero h, Color was) { return EvolveWarlock.Glass(h) ? EvolveWarlock.Violet : was; }
    }
}
