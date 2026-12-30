// The quests that belong to one class only. Two for each class: "c0" opens the two other columns of the skill tree (level 15), "c1" earns the mount of the class (level 18). By Billy.
// The words and steps are in Resources/SpireMenus/classquests.json, and so are the two switches, both off for now: "columns" goes on with the one big tree, "mounts" once the twelve mounts can be ridden.
// Quests.cs asks here which quest the class has. Steps with rules of their own (a chase, a puzzle, a lamp that somebody lights again) are played in ClassPlay.cs.
// Ask ColumnsOpen(class) for the tree and MountEarned(class) for the mount. Both are read from the saved quests of that class, so nothing else has to be saved.
using System;
using UnityEngine;

namespace SpireTest
{
    public static class ClassQuests
    {
        [Serializable] public class AskD { public string h, t, right, wrong; public bool yes; }
        // how a step is played, or what a wrong answer brings. part and goal say which step (or which answer) of the quest
        [Serializable] public class PlayD { public int part, goal, order; public string how, press, say, no; public string[] lines, moves; public float[] pts; public float r, t; public AskD[] asks; }
        [Serializable] public class EntryD { public string cls, kind, mount; public int lv; public QuestD q; public PlayD[] play; }
        [Serializable] class FileD { public bool columns, mounts, pets; public EntryD[] quests; }
        [Serializable] class SavedD { public RunS[] own; }
        public const int Two = 2; static FileD file; static readonly string[] Kinds = { "columns", "mount", "pet_cinder", "pet_hush", "pet_cairn", "pet_grudge" };
        /// how many places this class has: the Warlock has four more, for his pets. The first two are the same for everybody
        public static int Many { get { return Bag.Class == "warlock" ? Kinds.Length : Two; } }
        static FileD F { get { if (file == null) { var t = Resources.Load<TextAsset>("SpireMenus/classquests"); try { file = t ? JsonUtility.FromJson<FileD>(t.text) : null; } catch (Exception e) { Debug.LogException(e); } if (file == null) file = new FileD(); if (file.quests == null) file.quests = new EntryD[0]; } return file; } }
        /// only for trying them in the editor: the switches and the levels do not count
        public static bool Try;
        /// what the hero of now has done of the two. Quests.cs puts it here whenever it reads a save
        public static RunS[] Mine;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void Begin() { file = null; Mine = null; Try = false; }

        /// false: nothing of all this runs
        public static bool Any { get { return Try || F.columns || F.mounts || PetsOn && Bag.Class == "warlock"; } }
        static bool On(int i) { return i > 1 ? Try || PetsOn : Try || (i == 0 ? F.columns : F.mounts); }
        public static EntryD Entry(string cls, int i) { return i < 0 || i >= Kinds.Length ? null : Array.Find(F.quests, e => e.cls == cls && e.kind == Kinds[i]); }
        /// the quest of this class, or null while its switch is off
        public static QuestD Of(int i) { if (i < 0 || i >= Many || !On(i)) return null; var e = Entry(Bag.Class, i); return e == null || e.q == null || e.q.p == null || e.q.p.Length == 0 ? null : e.q; }
        /// may it be offered now
        public static bool May(int i) { var e = Entry(Bag.Class, i); return Of(i) != null && (Try || Bag.HeroLevel >= e.lv); }

        /// may this class learn from its second and third column. For the tree: OneTree.Done = ClassQuests.ColumnsOpen
        /// While the switch is off everybody may, so that nobody waits for a quest that nobody gives
        public static bool ColumnsOpen(string cls) { return !On(0) || Entry(cls, 0) == null || Finished(cls, 0); }
        /// has this class earned its mount
        public static bool MountEarned(string cls) { return Finished(cls, 1); }
        /// the Warlock of this account has done "Do not untie". Commons.cs keeps it from then on
        public static bool Whelped { get { return Finished("warlock", 0); } }
        /// the whelp lives in the houses of the account, whoever is played (NestPet.cs)
        public static bool WhelpHome { get { return Commons.Whelp || Bag.Class == "warlock" && Whelped; } }
        // ---- the pets of the Warlock ----
        /// does he learn his pets in quests? For players "pets" in classquests.json; in the editor always
        public static bool PetsOn { get {
#if UNITY_EDITOR
            return true;
#else
            return F.pets;
#endif
        } }
        /// Dev mode, page Test: every pet without its quest
        public static bool EveryPet { get {
#if UNITY_EDITOR
            return PlayerPrefs.GetString("spire.dev.everypet", "") == "1"; } set { PlayerPrefs.SetString("spire.dev.everypet", value ? "1" : ""); PlayerPrefs.Save();
#else
            return false;
#endif
        } }
        // which pet (WarlockWays.Pets) stands in which place: Cinder 1, Hush 4, Cairn 3, Grudge 2
        static readonly int[] PetAt = { 0, 0, 1, 4, 3, 2 }; static readonly string[] PetNames = { "Cinder", "Hush", "Cairn", "Grudge" }; public static int PetOf(int i) { return i < 2 || i >= PetAt.Length ? -1 : PetAt[i]; } static int PlaceOf(int pet) { for (int i = 2; i < PetAt.Length; i++) if (PetAt[i] == pet) return i; return -1; }
        /// has he learned this pet
        public static bool PetDone(int pet) { if (EveryPet) return true; int i = PlaceOf(pet); return i > 0 && Bag.Class == "warlock" && Finished("warlock", i); }
        /// for the page of the pets: where one learns it
        public static string PetSay(int pet) { var e = Entry("warlock", PlaceOf(pet)); return e == null ? "Not in the game yet" : "Learned in a quest at level " + e.lv + ", from " + e.q.g; }

        public static string MountOf(string cls) { var e = Entry(cls, 1); return e == null ? "" : e.mount; }
        static bool Finished(string cls, int i)
        {
            RunS[] a = null; if (cls == Bag.Class) { if (Quests.Me != null) a = Mine; } else { var s = PlayerPrefs.GetString(Who.P + "spire.unity." + cls + ".quests", ""); if (s != "") try { var d = JsonUtility.FromJson<SavedD>(s); a = d != null ? d.own : null; } catch (Exception) { } }
            return a != null && i < a.Length && a[i] != null && a[i].on == 3;
        }

        /// what the page adds to a class quest: what it is for, and the answer to a wrong choice
        public static void Dress(Quest q) { int i = q.id[1] - '0'; q.brings = i > 1 ? PetNames[i - 2] + ", who goes with you from now on" : i == 0 ? "Opens your two other skill columns" + (Bag.Class == "warlock" ? ", and a whelp who lives in your house, for all your characters" : "") : "A mount to ride: " + MountOf(Bag.Class); if (q.on == 2) { var s = ClassPlay.Answer(q); if (s != null) q.text = s; } }
        /// how long it is until a step can be done that wants the night or the day. For every quest
        public static string Wait(GoalD o)
        {
            bool night = o.c == "night"; if (!night && o.c != "day" || Quests.Night == night || Weather.FixHour >= 0) return ""; float to = night ? 19.41f : 4.59f, h = (to - Weather.Hour + 24) % 24; int m = Mathf.Max(1, Mathf.CeilToInt(h * 3.75f)); return (o.nd != null && o.nd.Length > 0 || o.at != "" ? " " : "") + (night ? "Dark in about " : "Light in about ") + m + (m == 1 ? " minute." : " minutes.");
        }

#if UNITY_EDITOR
        const string M = "Spire/Class quests/";
        static bool Ready { get { if (Application.isPlaying && Game.I != null && Game.I.hero != null) return true; Debug.Log("Class quests: press Play and enter the city first"); return false; } }
        [UnityEditor.MenuItem(M + "Try them now, at any level", priority = 80)] static void TryThem() { Try = !Try; Debug.Log("Class quests: " + (Try ? "on for this play. Look for the gold mark over " + Givers() : "as the file says")); }
        [UnityEditor.MenuItem(M + "Begin the level 15 quest of this class", priority = 81)] static void Begin0() { Start_(0); }
        [UnityEditor.MenuItem(M + "Begin the mount quest of this class", priority = 82)] static void Begin1() { Start_(1); }
        [UnityEditor.MenuItem(M + "Begin the pet quest of this level (Warlock)", priority = 83)] static void BeginPet() { if (!Ready || !Warlock_) return; int k = 2; while (k < 5 && Entry("warlock", k + 1) != null && Entry("warlock", k + 1).lv <= Bag.HeroLevel) k++; Start_(k); }
        [UnityEditor.MenuItem(M + "Pets/Cinder, level 9", priority = 84)] static void BeginP2() { if (Ready && Warlock_) Start_(2); } [UnityEditor.MenuItem(M + "Pets/Hush, level 16", priority = 85)] static void BeginP3() { if (Ready && Warlock_) Start_(3); }
        [UnityEditor.MenuItem(M + "Pets/Cairn, level 28", priority = 86)] static void BeginP4() { if (Ready && Warlock_) Start_(4); } [UnityEditor.MenuItem(M + "Pets/Grudge, level 40", priority = 87)] static void BeginP5() { if (Ready && Warlock_) Start_(5); }
        static bool Warlock_ { get { if (Bag.Class == "warlock") return true; Debug.Log("Class quests: only the Warlock has these"); return false; } }
        static void Start_(int i) { if (!Ready) return; Try = true; var id = "c" + i; if (Quests.Get(id) == null) { Debug.Log("Class quests: the lines in Quests.cs are missing"); return; } Quests.Drop(id); Quests.Accept(id); Debug.Log("Class quests: " + Quests.Get(id).name); }
        [UnityEditor.MenuItem(M + "Go to the step I am at", priority = 93)] static void GoThere() { GoalD g; int i; if (!Ready || !Step(out g, out i)) return; if (g.x == 0 && g.z == 0) { Debug.Log("Class quests: this step has no place"); return; } var p = new Vector3(g.x + 1.5f, 0, g.z + 1.5f); Game.I.Keep(ref p); Game.I.hero.pos = p; }
        [UnityEditor.MenuItem(M + "Give me what the step needs", priority = 94)] static void Give() { GoalD g; int i; if (!Ready || !Step(out g, out i) || g.nd == null) return; foreach (var s in g.nd) { int n; var k = MD.Key(s, out n); Bag.Put(k, n, true); } }
        [UnityEditor.MenuItem(M + "Night, or the clock again", priority = 95)] static void Dark() { Weather.FixHour = Weather.FixHour < 0 ? 0 : -1; }
        [UnityEditor.MenuItem(M + "Count the step I am at as done", priority = 96)] static void DoStep() { GoalD g; int i; if (!Ready || !Step(out g, out i)) return; Debug.Log("Class quests: " + g.l); ClassPlay.Free = true; try { Quests.Do(g.e, g.w != null && g.w.Length > 0 ? g.w[0] : "", g.n); } finally { ClassPlay.Free = false; } }
        static bool Step(out GoalD g, out int i) { g = null; i = 0; var q = Quests.Followed; if (q == null || q.on != 1) { Debug.Log("Class quests: follow a running quest first, or decide on the quest page"); return false; } for (; i < q.goals.Length; i++) if (q.have[i] < q.goals[i].n) { g = q.goals[i]; return true; } return false; }
        static string Givers() { var a = Entry(Bag.Class, 0); var b = Entry(Bag.Class, 1); return (a != null ? a.q.g : "?") + " and " + (b != null ? b.q.g : "?"); }
#endif
    }
}
