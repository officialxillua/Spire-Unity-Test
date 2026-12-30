// Only for the editor: the menu Spire > Floor one quests. It begins any chapter, tale or job of Floor One, takes the hero to the step he is at, and counts it as done. By Billy.
// What is earned and where the story stands is saved as always, so take a hero who does not matter. Players never have this menu.
#if UNITY_EDITOR
using UnityEngine;

namespace SpireTest
{
    static class FloorQuests
    {
        const string M = "Spire/Floor one quests/";
        static bool Ready { get { if (Application.isPlaying && Game.I != null && Game.I.hero != null && Game.Now == Mode.City) return true; Debug.Log("Floor one quests: press Play and enter the city first"); return false; } }
        static void Begin(string id) { Quests.Accept(id); Quests.Follow(id); var q = Quests.Get(id); Debug.Log("Floor one quests: " + q.name + ", from " + q.giver); }
        static void S(int i) { if (!Ready) return; if (i >= Quests.Chapters) { Debug.Log("Floor one quests: new quests are off, see \"As players see it\""); return; } var q = Quests.Me; q.s = i; q.story = new RunS(); Begin("s"); }
        static void T(int i) { if (!Ready || Off(MD.F.tales[i])) return; Quests.Drop("t" + i); Begin("t" + i); }
        // the day decides about the jobs: another day is taken until the game is started again
        static void J(int i, int v = -1) { if (!Ready || Off(MD.F.jobs[i])) return; Quests.Drop("d0"); var q = Quests.Me; while (Quests.Roll(q.day)[0] != i || v >= 0 && Quests.Version(q.day, i) != v) q.day++; for (int k = 0; k < 3; k++) q.jobs[k] = new RunS(); Begin("d0"); }
        static bool Off(QuestD d) { if (d.nw == 0 || !Quests.AsPlayer) return false; Debug.Log("Floor one quests: new quests are off, see \"As players see it\""); return true; }
        static bool Step(out Quest q, out int i) { i = 0; q = Quests.Followed; if (q == null || q.id[0] == 'c' || q.id[0] == 'l') { Debug.Log("Floor one quests: follow one of these quests first (N)"); return false; } if (q.on == 2) { Debug.Log("Floor one quests: decide on the quest page (N)"); return false; } for (; i < q.goals.Length; i++) if (q.have[i] < q.goals[i].n) return true; return false; }
        [UnityEditor.MenuItem(M + "Go to the step I am at", priority = 180)] static void GoThere() { Quest q; int i; if (!Ready || !Step(out q, out i)) return; var g = q.goals[i]; if (g.x == 0 && g.z == 0) { Debug.Log("Floor one quests: this step has no place: " + g.l); return; } var p = new Vector3(g.x + 1.5f, 0, g.z + 1.5f); Game.I.Keep(ref p); Game.I.hero.pos = p; Debug.Log("Floor one quests: " + g.l); }
        [UnityEditor.MenuItem(M + "Give me what the step needs", priority = 181)] static void Give() { Quest q; int i; if (!Ready || !Step(out q, out i) || q.goals[i].nd == null) return; foreach (var s in q.goals[i].nd) { int n; var k = MD.Key(s, out n); Bag.Put(k, n, true); } }
        [UnityEditor.MenuItem(M + "As players see it, or with the new quests again", priority = 184)] static void AsPlayer() { Quests.AsPlayer = !Quests.AsPlayer; Quests.Save(); Quests.Forget(); Debug.Log("Floor one quests: the new quests are " + (Quests.AsPlayer ? "off, as for players" : "on")); }
        [UnityEditor.MenuItem(M + "Night, or the clock again", priority = 182)] static void Dark() { Weather.FixHour = Weather.FixHour < 0 ? 0 : -1; }
        [UnityEditor.MenuItem(M + "Count the step I am at as done", priority = 183)] static void DoStep() { Quest q; int i; if (!Ready || !Step(out q, out i)) return; var g = q.goals[i]; Debug.Log("Floor one quests: " + g.l); Quests.AnyHour = true; try { Quests.Do(g.e, g.w != null && g.w.Length > 0 ? g.w[0] : "", g.n - q.have[i]); } finally { Quests.AnyHour = false; } }
        [UnityEditor.MenuItem(M + "Story, chapter/1  Lantern Square", priority = 200)] static void S0_() { S(0); }
        [UnityEditor.MenuItem(M + "Story, chapter/2  A place at the table", priority = 201)] static void S1_() { S(1); }
        [UnityEditor.MenuItem(M + "Story, chapter/3  Beyond the gate", priority = 202)] static void S2_() { S(2); }
        [UnityEditor.MenuItem(M + "Story, chapter/4  Small tusks", priority = 203)] static void S3_() { S(3); }
        [UnityEditor.MenuItem(M + "Story, chapter/5  White at dusk", priority = 204)] static void S4_() { S(4); }
        [UnityEditor.MenuItem(M + "Story, chapter/6  Something bitter", priority = 205)] static void S5_() { S(5); }
        [UnityEditor.MenuItem(M + "Story, chapter/7  The big one", priority = 206)] static void S6_() { S(6); }
        [UnityEditor.MenuItem(M + "Story, chapter/8  From hide to leather", priority = 207)] static void S7_() { S(7); }
        [UnityEditor.MenuItem(M + "Story, chapter/9  Made to fit", priority = 208)] static void S8_() { S(8); }
        [UnityEditor.MenuItem(M + "Story, chapter/10  Follow the lanterns", priority = 209)] static void S9_() { S(9); }
        [UnityEditor.MenuItem(M + "Story, chapter/11  Eyes between the trees", priority = 210)] static void S10_() { S(10); }
        [UnityEditor.MenuItem(M + "Story, chapter/12  Iron in the hills", priority = 211)] static void S11_() { S(11); }
        [UnityEditor.MenuItem(M + "Story, chapter/13  First heat", priority = 212)] static void S12_() { S(12); }
        [UnityEditor.MenuItem(M + "Story, chapter/14  Up the spire", priority = 213)] static void S13_() { S(13); }
        [UnityEditor.MenuItem(M + "Story, chapter/15  What sleeps in the thicket", priority = 214)] static void S14_() { S(14); }
        [UnityEditor.MenuItem(M + "Story, chapter/16  The old shrine", priority = 215)] static void S15_() { S(15); }
        [UnityEditor.MenuItem(M + "Story, chapter/17  The Gatekeeper", priority = 216)] static void S16_() { S(16); }
        [UnityEditor.MenuItem(M + "Story, chapter/18  Worth its weight", priority = 217)] static void S17_() { S(17); }
        [UnityEditor.MenuItem(M + "Story, chapter/19  Grandfather Moss", priority = 218)] static void S18_() { S(18); }
        [UnityEditor.MenuItem(M + "Story, chapter/20  The road south", priority = 219)] static void S19_() { S(19); }
        [UnityEditor.MenuItem(M + "Story, chapter/21  Three red fires", priority = 220)] static void S20_() { S(20); }
        [UnityEditor.MenuItem(M + "Story, new chapters/22  Fair warning", priority = 186)] static void S21_() { S(21); }
        [UnityEditor.MenuItem(M + "Story, new chapters/23  Ten faces, one mirror", priority = 187)] static void S22_() { S(22); }
        [UnityEditor.MenuItem(M + "Story, new chapters/24  What the teacher left out", priority = 188)] static void S23_() { S(23); }
        [UnityEditor.MenuItem(M + "Story, new chapters/25  Low, middle, high", priority = 189)] static void S24_() { S(24); }
        [UnityEditor.MenuItem(M + "Story, new chapters/26  A hammer in an open hand", priority = 190)] static void S25_() { S(25); }
        [UnityEditor.MenuItem(M + "Story, new chapters/27  Good rope", priority = 191)] static void S26_() { S(26); }
        [UnityEditor.MenuItem(M + "Story, new chapters/28  Twenty-five years late", priority = 192)] static void S27_() { S(27); }
        [UnityEditor.MenuItem(M + "Story, new chapters/29  An hour each", priority = 193)] static void S28_() { S(28); }
        [UnityEditor.MenuItem(M + "Tales 1 to 12/1  The lamp under the hill", priority = 240)] static void T0_() { T(0); }
        [UnityEditor.MenuItem(M + "Tales 1 to 12/2  The one with the torn ear", priority = 241)] static void T1_() { T(1); }
        [UnityEditor.MenuItem(M + "Tales 1 to 12/3  Iron that remembers", priority = 242)] static void T2_() { T(2); }
        [UnityEditor.MenuItem(M + "Tales 1 to 12/4  The map with a hole in it", priority = 243)] static void T3_() { T(3); }
        [UnityEditor.MenuItem(M + "Tales 1 to 12/5  A supper for eleven", priority = 244)] static void T4_() { T(4); }
        [UnityEditor.MenuItem(M + "Tales 1 to 12/6  Seven lessons", priority = 245)] static void T5_() { T(5); }
        [UnityEditor.MenuItem(M + "Tales 1 to 12/7  The grey mare will not stop", priority = 246)] static void T6_() { T(6); }
        [UnityEditor.MenuItem(M + "Tales 1 to 12/8  Three fires and a gate", priority = 247)] static void T7_() { T(7); }
        [UnityEditor.MenuItem(M + "Tales 1 to 12/9  The forgotten hat", priority = 248)] static void T8_() { T(8); }
        [UnityEditor.MenuItem(M + "Tales 1 to 12/10  Small and shaking", priority = 249)] static void T9_() { T(9); }
        [UnityEditor.MenuItem(M + "Tales 1 to 12/11  Ten grey shadows", priority = 250)] static void T10_() { T(10); }
        [UnityEditor.MenuItem(M + "Tales 1 to 12/12  Linnea is late", priority = 251)] static void T11_() { T(11); }
        [UnityEditor.MenuItem(M + "Tales 13 and on/13  Nobody's snare", priority = 252)] static void T12_() { T(12); }
        [UnityEditor.MenuItem(M + "Tales 13 and on/14  A cousin in a bad place", priority = 253)] static void T13_() { T(13); }
        [UnityEditor.MenuItem(M + "Tales 13 and on/15  Honey thief", priority = 254)] static void T14_() { T(14); }
        [UnityEditor.MenuItem(M + "Tales 13 and on/16  Not for the tannery", priority = 255)] static void T15_() { T(15); }
        [UnityEditor.MenuItem(M + "Tales 13 and on/17  Where it belongs", priority = 256)] static void T16_() { T(16); }
        [UnityEditor.MenuItem(M + "Tales 13 and on/18  What the nets bring up", priority = 257)] static void T17_() { T(17); }
        [UnityEditor.MenuItem(M + "Tales 13 and on/19  Forty casks before winter", priority = 258)] static void T18_() { T(18); }
        [UnityEditor.MenuItem(M + "Tales 13 and on/20  The lights that are not hers", priority = 259)] static void T19_() { T(19); }
        [UnityEditor.MenuItem(M + "Tales 13 and on/21  Somebody to sit with", priority = 260)] static void T20_() { T(20); }
        [UnityEditor.MenuItem(M + "Tales 13 and on/22  The soup war", priority = 261)] static void T21_() { T(21); }
        [UnityEditor.MenuItem(M + "Tales 13 and on/23  The village that is not there", priority = 262)] static void T22_() { T(22); }
        [UnityEditor.MenuItem(M + "Jobs of the day/1  Night watch on the road", priority = 300)] static void J0_() { J(0); }
        [UnityEditor.MenuItem(M + "Jobs of the day/2  A larder before the frost", priority = 301)] static void J1_() { J(1); }
        [UnityEditor.MenuItem(M + "Jobs of the day/3  The healers are out of everything", priority = 302)] static void J2_() { J(2); }
        [UnityEditor.MenuItem(M + "Jobs of the day/4  Tusks in the barley", priority = 303)] static void J3_() { J(3); }
        [UnityEditor.MenuItem(M + "Jobs of the day/5  The forge is hungry", priority = 304)] static void J4_() { J(4); }
        [UnityEditor.MenuItem(M + "Jobs of the day/6  Clean hands", priority = 305)] static void J5_() { J(5); }
        [UnityEditor.MenuItem(M + "Jobs of the day/7  The post rider", priority = 306)] static void J6_() { J(6); }
        [UnityEditor.MenuItem(M + "Jobs of the day/8  Red caps on the road", priority = 307)] static void J7_() { J(7); }
        [UnityEditor.MenuItem(M + "Jobs of the day/9  Steel school", priority = 308)] static void J8_() { J(8); }
        [UnityEditor.MenuItem(M + "Jobs of the day/10  Antlers and shadows", priority = 309)] static void J9_() { J(9); }
        [UnityEditor.MenuItem(M + "Jobs of the day/11  Everything must go", priority = 310)] static void J10_() { J(10); }
        [UnityEditor.MenuItem(M + "Jobs of the day/12  A quiet hour", priority = 311)] static void J11_() { J(11); }
        [UnityEditor.MenuItem(M + "Jobs of the day/13  Clear the woods", priority = 312)] static void J12_() { J(12); }
        [UnityEditor.MenuItem(M + "Jobs of the day/14  Which way is the city?", priority = 313)] static void J13_() { J(13); }
        [UnityEditor.MenuItem(M + "Jobs of the day/15  A shout from the wood", priority = 314)] static void J14_() { J(14); }
        [UnityEditor.MenuItem(M + "New tales/24  Ten stones, paid in full", priority = 194)] static void T23_() { T(23); }
        [UnityEditor.MenuItem(M + "New tales/25  Forty sheep and one", priority = 195)] static void T24_() { T(24); }
        [UnityEditor.MenuItem(M + "New tales/26  The second plate", priority = 196)] static void T25_() { T(25); }
        [UnityEditor.MenuItem(M + "New tales/27  A duel nobody wants", priority = 197)] static void T26_() { T(26); }
        [UnityEditor.MenuItem(M + "New tales/28  Five cups", priority = 198)] static void T27_() { T(27); }
        [UnityEditor.MenuItem(M + "New tales/29  The ribbon on the antler", priority = 199)] static void T28_() { T(28); }
        [UnityEditor.MenuItem(M + "New tales/30  The blunt order", priority = 200)] static void T29_() { T(29); }
        [UnityEditor.MenuItem(M + "New tales/31  The mill that grinds at night", priority = 201)] static void T30_() { T(30); }
        [UnityEditor.MenuItem(M + "New tales/32  The boat that comes home by itself", priority = 202)] static void T31_() { T(31); }
        [UnityEditor.MenuItem(M + "New tales/33  The eleventh (hidden)", priority = 203)] static void T32_() { T(32); }
        [UnityEditor.MenuItem(M + "New jobs/16  Somebody else's post, version 1", priority = 320)] static void J15_0_() { J(15, 0); }
        [UnityEditor.MenuItem(M + "New jobs/16  Somebody else's post, version 2", priority = 321)] static void J15_1_() { J(15, 1); }
        [UnityEditor.MenuItem(M + "New jobs/16  Somebody else's post, version 3", priority = 322)] static void J15_2_() { J(15, 2); }
        [UnityEditor.MenuItem(M + "New jobs/17  The lamp round, version 1", priority = 323)] static void J16_0_() { J(16, 0); }
        [UnityEditor.MenuItem(M + "New jobs/17  The lamp round, version 2", priority = 324)] static void J16_1_() { J(16, 1); }
        [UnityEditor.MenuItem(M + "New jobs/17  The lamp round, version 3", priority = 325)] static void J16_2_() { J(16, 2); }
        [UnityEditor.MenuItem(M + "New jobs/18  What the kitchen shouted, version 1", priority = 326)] static void J17_0_() { J(17, 0); }
        [UnityEditor.MenuItem(M + "New jobs/18  What the kitchen shouted, version 2", priority = 327)] static void J17_1_() { J(17, 1); }
        [UnityEditor.MenuItem(M + "New jobs/18  What the kitchen shouted, version 3", priority = 328)] static void J17_2_() { J(17, 2); }
        [UnityEditor.MenuItem(M + "New jobs/19  Not in the turnips, version 1", priority = 329)] static void J18_0_() { J(18, 0); }
        [UnityEditor.MenuItem(M + "New jobs/19  Not in the turnips, version 2", priority = 330)] static void J18_1_() { J(18, 1); }
        [UnityEditor.MenuItem(M + "New jobs/19  Not in the turnips, version 3", priority = 331)] static void J18_2_() { J(18, 2); }
        [UnityEditor.MenuItem(M + "New jobs/20  An hour at the gate, version 1", priority = 332)] static void J19_0_() { J(19, 0); }
        [UnityEditor.MenuItem(M + "New jobs/20  An hour at the gate, version 2", priority = 333)] static void J19_1_() { J(19, 1); }
        [UnityEditor.MenuItem(M + "New jobs/20  An hour at the gate, version 3", priority = 334)] static void J19_2_() { J(19, 2); }
        [UnityEditor.MenuItem(M + "New jobs/21  Walk somebody home, version 1", priority = 335)] static void J20_0_() { J(20, 0); }
        [UnityEditor.MenuItem(M + "New jobs/21  Walk somebody home, version 2", priority = 336)] static void J20_1_() { J(20, 1); }
        [UnityEditor.MenuItem(M + "New jobs/21  Walk somebody home, version 3", priority = 337)] static void J20_2_() { J(20, 2); }
    }
}
#endif
