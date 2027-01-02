// Dev mode, brought over from the browser game: the key ` (or F1), or from the menu. Hero, Move, World, Test.
// Nothing here is part of the game itself: it is for trying things out. The first change to a hero keeps a copy of how he was.
using System;
using UnityEngine;

namespace SpireTest
{
    public static class Dev
    {
        public static string Page = "Hero"; public static bool Free, One, Place, NoText; public static int Fly; public static float FlySpeed = 14, Run = 1, Speed = 1, Wind = 1, WindFrom = .57f; public static int Sky = -9; static Vector3 was; static float alt;
        /// all of this lives in the Unity editor only: in a build that goes to players there is no key and no page for it
#if UNITY_EDITOR
        public const bool Allowed = true;
#else
        public const bool Allowed = false;
#endif
        public static bool Breath; // stamina that never runs out
        public static void Reset() { Breath = false; Page = "Hero"; Free = One = Place = NoText = false; Fly = 0; FlySpeed = 14; Run = Speed = Wind = 1; WindFrom = .57f; Sky = -9; }
        static string K(Hero P) { return "spire.dev.copy." + P.c.id; }
        // how he was before the first change
        public static void Touch(Hero P) { if (In.Robot || PlayerPrefs.HasKey(K(P))) return; Game.I.Save(); PlayerPrefs.SetString(K(P), Game.I.Pack()); DevCopy(P, true); PlayerPrefs.Save(); } // TREE
        public static void Restore(Hero P) { if (!PlayerPrefs.HasKey(K(P))) { Hud.Note("This hero has not been changed", 1.6f); return; } Game.I.Unpack(PlayerPrefs.GetString(K(P)));
            DevCopy(P, false); // TREE
             PlayerPrefs.DeleteKey(K(P)); PlayerPrefs.Save(); Hud.Note("Hero restored", 1.6f); }
        // TREE: the big tree goes into the copy too
        static void DevCopy(Hero P, bool keep)
        {
#if UNITY_EDITOR
            if (keep) PlayerPrefs.SetString(K(P) + ".tree", DevTree.Copy); else { DevTree.Before(); DevTree.Copy = PlayerPrefs.GetString(K(P) + ".tree", ""); PlayerPrefs.DeleteKey(K(P) + ".tree"); }
#endif
        }
        public static void Level(Hero P, int n) { Touch(P); P.level = Mathf.Clamp(n, 1, ZoneRules.Top); P.xp = 0; Game.I.Save(); }
        public static void All(Hero P, bool upgrades) { Touch(P); for (int i = 0; i < P.c.skills.Length; i++) { if (P.own[i] < 0) { P.own[i] = 0; int s = Array.IndexOf(P.slots, -1); if (s >= 0) P.slots[s] = i; } if (upgrades) P.own[i] = 7; } Game.I.Save();
#if UNITY_EDITOR
            // the big tree says what this hero has, so it is the tree that has to be filled
            if (DevTree.Tree != null) { int n = DevTree.Everything(upgrades); Hud.Note("All " + n + " skills" + (upgrades ? ", with every upgrade" : ""), 1.8f); }
#endif
        }
        // marks for trying things out. What this hero had before the first of them is kept, until he gets it back
        static string MK { get { return Who.P + "spire.dev.marks." + Game.I.hero.c.id; } } public static int MarksBefore { get { return PlayerPrefs.GetInt(MK, -1); } }
        public static void Marks(int n) { if (MarksBefore < 0) PlayerPrefs.SetInt(MK, Bag.Me.m); Bag.Me.m = (int)Math.Min(9999999L, Math.Max(0L, (long)Bag.Me.m + n)); Bag.Save(); PlayerPrefs.Save(); Sfx.Play("metal", .3f); }
        public static void MarksBack() { int n = MarksBefore; if (n < 0) return; Bag.Me.m = n; PlayerPrefs.DeleteKey(MK); Bag.Save(); PlayerPrefs.Save(); Sfx.Play("metal", .3f); }
        // animals for trying things out. All heroes of an account share them; those from before the first change are kept, until one takes them back
        [Serializable] class Zoo { public PetS[] pt = new PetS[0]; } static string PK { get { return Who.P + "spire.dev.pets"; } } public static bool PetsBefore { get { return PlayerPrefs.HasKey(PK); } }
        static void PetsKeep() { if (!PetsBefore) PlayerPrefs.SetString(PK, JsonUtility.ToJson(new Zoo { pt = Bag.Me.pt })); }
        public static void Pet(string k, bool grown) { if (Bag.Me.pt.Length >= 6) { Hud.Note("Six animals are the most. Let one go first", 2); return; } PetsKeep(); if (!Bag.AddPet(k)) return; var q = Bag.Me.pt[Bag.Me.pt.Length - 1]; q.a = grown ? 100 : 0; Bag.Save(); PlayerPrefs.Save(); Hud.Note(q.n + " walks with you", 1.6f); }
        public static void PetsDo(int what)
        {
            if (what < 2 && Bag.Me.pt.Length == 0) { Hud.Note("There is no animal", 1.6f); return; } if (what < 2) PetsKeep(); int i = Mathf.Max(0, Array.FindIndex(Bag.Me.pt, q => q.o > 0));
            if (what == 0) Bag.Me.pt[i].a = Bag.Me.pt[i].a >= 100 ? 0 : 100;
            else if (what == 1) { var l = new System.Collections.Generic.List<PetS>(Bag.Me.pt); l.RemoveAt(i); if (l.Count > 0) l[l.Count - 1].o = 1; Bag.Me.pt = l.ToArray(); }
            else { if (!PetsBefore) return; try { Bag.Me.pt = JsonUtility.FromJson<Zoo>(PlayerPrefs.GetString(PK)).pt ?? new PetS[0]; } catch (Exception) { return; } PlayerPrefs.DeleteKey(PK); }
            Bag.Save(); PlayerPrefs.Save();
        }
        public static bool PetGrown = true;
        public static void Before(Hero P) { was = P.pos; }
        public static void Tick(Hero P, float dt)
        {
            Swing.Blow = Wind * Weather.Wind; Swing.From = WindFrom; if (Game.God && !P.down) P.hp = 100; if (Breath) P.stamina = 100; if (Free) { P.energy = 100; P.stamina = P.stamina < 60 ? 100 : P.stamina; for (int i = 0; i < P.ready.Length; i++) P.ready[i] = 0; P.classReady = 0; } if (One) foreach (var f in Fight.Foes) if (f.hp > 1) f.hp = 1;
            if (Hud.Open && Fly > 0) { P.pos = was; P.height = alt; P.Hover(); return; }
            if (Fly > 0)
            {
                float f = (In.Held(Act.Fwd) ? 1 : 0) - (In.Held(Act.Back) ? 1 : 0), r = (In.Held(Act.Right) ? 1 : 0) - (In.Held(Act.Left) ? 1 : 0), u = (In.Held(Act.Dodge) || Combat.On && In.Held(Act.Jump) ? 1 : 0) - (In.Held(Act.Launch) ? 1 : 0), v = FlySpeed * (In.Held(Act.Sprint) ? 3 : 1); var d = new Vector3(Mathf.Sin(Cam.Yaw) * f + Mathf.Cos(Cam.Yaw) * r, 0, Mathf.Cos(Cam.Yaw) * f - Mathf.Sin(Cam.Yaw) * r); if (d.sqrMagnitude > 1) d.Normalize();
                P.pos = was + d * v * dt; if (Fly == 1) P.pos = P.Inside(P.pos); alt = Mathf.Max(0, alt + u * v * .8f * dt); P.height = alt; P.Hover(); if (d.sqrMagnitude > .01f) P.a = Mathf.Atan2(d.x, d.z);
            }
            else { alt = P.height; if (Run > 1.01f && !Hud.Open && !P.down) { var d = P.pos - was; d.y = 0; if (d.magnitude > 1e-4f && d.magnitude < 1.5f) P.pos = P.Inside(P.pos + d * (Run - 1)); } }
        }
        public static void Bring(string kind) { var P = Fight.P; if (Game.Now != Mode.Spire || !Fight.Active) { Hud.Note("Only inside the Spire", 1.6f); return; } var at = P.pos + new Vector3(Mathf.Sin(Cam.Yaw), 0, Mathf.Cos(Cam.Yaw)) * 6; Fight.Foes.Add(new Foe(kind, P.Inside(at), Fight.Floor)); }
        public static void Fell() { foreach (var f in Fight.Foes.ToArray()) if (f.Hittable) { f.hp = Mathf.Min(f.hp, 1); f.Hurt(5, Fight.P.a, 2, 2, true); } }
    }

    public static partial class Hud
    {
        static float devY, devTo, devAll; static readonly string[] Pages = { "Hero", "Pets", "Money", "Outfit", "Move", "World", "Build", "Test", "Agents" };
        static void Slide(int id, float x, float y, float w, string s, ref float v, float lo, float hi, float step, Func<float, string> show)
        {
            Text(x, y, 170, 40, s, 19, Cream, TextAnchor.MiddleLeft); float X = x + 175, ww = w - 175 - 90, k = Mathf.InverseLerp(lo, hi, v); Box(X, y + 17, ww, 6, Ink2, 3); Box(X, y + 17, ww * k, 6, Lilac, 3); Dot(X + ww * k, y + 20, 10, drag == id || Over(X - 10, y, ww + 20, 40) ? Cream : GoldC); Text(X + ww + 14, y, 76, 40, show(v), 19, GoldC, TextAnchor.MiddleRight);
            if (click && Over(X - 12, y, ww + 24, 40)) { click = false; drag = id; } if (drag == id && held) { float n = Mathf.Lerp(lo, hi, Mathf.Clamp01((mouse.x - X) / ww)); v = Mathf.Round(n / step) * step; }
        }
        static bool Tick_(float x, float y, float w, string s, bool on) { Box(x, y + 6, 28, 28, Ink2, 6); Edge(x, y + 6, 28, 28, on ? GoldC : No, 2, 6); if (on) Box(x + 6, y + 12, 16, 16, GoldC, 3); Text(x + 42, y, w - 42, 40, s, 20, Cream, TextAnchor.MiddleLeft); return Hit(x, y, w, 40); }
        static void Title(float x, ref float y, string s) { y += 8; Text(x, y, 400, 32, s, 22, GoldC, TextAnchor.MiddleLeft, true); y += 38; }
        // buttons in a row that break into the next one
        static int Row(float x, ref float y, float w, string[] names, int on, int per) { int hit = -1; float bw = (w - (per - 1) * 8) / per; for (int i = 0; i < names.Length; i++) { if (Btn(x + i % per * (bw + 8), y + i / per * 48, bw, 40, names[i], i == on, true, 18)) hit = i; } y += (names.Length + per - 1) / per * 48 + 4; return hit; }
        static void DevMenu(Hero P)
        {
#if UNITY_EDITOR
            float x = 24, y0 = 24, w = 640, h = H - 48, X = x + 30, ww = w - 60, y = y0 + 84; Sheet(x, y0, w, h, "Dev mode", null); Text(x + w - 190, y0 + 24, 130, 30, "Key: `  or F1", 17, Dim, TextAnchor.MiddleRight); if (Btn(x + w - 52, y0 + 18, 38, 38, "x", false, true, 20)) Game.Next = () => Show(Panel.None);
            int p = Row(X, ref y, ww, Pages, Array.IndexOf(Pages, Dev.Page), Pages.Length); if (p >= 0) { Dev.Page = Pages[p]; devY = devTo = 0; } y += 2;
            // SCROLL: a page may be longer than the screen. The wheel moves it, or the bar at its right edge (Owen, 1 January)
            float top = y, low = y0 + h - 14, most = Mathf.Max(0, devAll - (low - top)); if (drag < 0 && Over(x, top, w, low - top)) devTo -= In.Wheel * 110; if (most > 0) { float bar = low - top, k = Mathf.Max(40, bar * bar / devAll), bx = x + w - 16; if (click && Over(bx - 6, top, 20, bar)) { click = false; drag = 299; } if (drag == 299 && held) devTo = (mouse.y - top - k / 2) / (bar - k) * most; devTo = Mathf.Clamp(devTo, 0, most); Box(bx, top, 6, bar, Ink2, 3); Box(bx, top + (bar - k) * Mathf.Clamp01(devY / most), 6, k, drag == 299 || Over(bx - 6, top, 20, bar) ? GoldC : Lilac, 3); } else devTo = 0;
            devY = Mathf.Abs(devTo - devY) < .5f ? devTo : Mathf.Lerp(devY, devTo, 1 - Mathf.Exp(-18 * Mathf.Min(Time.unscaledDeltaTime, .05f))); y -= devY; cutT = top; cutB = low; try {
            if (Dev.Page == "Hero")
            {
                Title(X, ref y, "Level"); float l = P.level; Slide(200, X, y, ww, "Level", ref l, 1, ZoneRules.Top, 1, v => v.ToString("0")); if ((int)l != P.level) Dev.Level(P, (int)l); y += 46; int q = Row(X, ref y, ww, new[] { "1", "10", "20", "50", "250" }, -1, 5); if (q >= 0) Dev.Level(P, new[] { 1, 10, 20, 50, 250 }[q]);
                q = Row(X, ref y, ww, new[] { "Learn every skill", "And every upgrade" }, -1, 2); if (q >= 0) Dev.All(P, q == 1); DevMasterAll(X, ref y, ww); /* MASTERY */ DevOneTree(X, ref y, ww); /* TREE: MenusTree.cs */
                if (!Grades.On) { q = Row(X, ref y, ww, new[] { "Skills +10 levels", "Skills to 100", "Skills back to 1" }, -1, 3); if (q >= 0) { Mastery.Dev(P.c.skills, q == 0 ? 10 : q == 1 ? 100 : -100); Hud.Note(q == 2 ? "Every skill is level 1 again" : "Skill levels raised", 1.6f); } } /* GRADES */
                Title(X, ref y, "Weapon"); /* WEAPON */ var N = new string[DB.Classes.Length]; for (int i = 0; i < N.Length; i++) N[i] = DB.Classes[i].name; q = Row(X, ref y, ww, N, Game.I.classI, 3); if (q >= 0 && q != Game.I.classI) { int to = q; Game.Next = () => Game.I.Become(to, P.female); } q = Row(X, ref y, ww, new[] { "Male", "Female" }, P.female ? 1 : 0, 2); if (q >= 0 && q == 1 != P.female) { bool fem = q == 1; Game.Next = () => Game.I.Become(Game.I.classI, fem); } if (Btn(X, y, ww, 38, "Copy look as text", false, true, 17)) { GUIUtility.systemCopyBuffer = PeopleStage.Now.Save(true); Note("Copied. PEOPLE.md says how to make an NPC of it", 2.4f); } y += 44;
                DevWield(X, ref y, ww); Title(X, ref y, "In a fight"); if (Tick_(X, y, ww, "Never hurt", Game.God)) Game.God = !Game.God; y += 42; if (Tick_(X, y, ww, "Endless energy, no waiting for skills", Dev.Free)) Dev.Free = !Dev.Free; y += 42; if (Tick_(X, y, ww, "Endless stamina", Dev.Breath)) Dev.Breath = !Dev.Breath; y += 42; if (Tick_(X, y, ww, "One blow is enough", Dev.One)) Dev.One = !Dev.One; y += 42; if (Tick_(X, y, ww, "Warlock: the book stays open", Reading.Open)) Reading.Open = !Reading.Open; y += 48; // WEAPON
                q = Row(X, ref y, ww, new[] { "Heal", "Restore my hero" }, -1, 2); if (q == 0) { P.hp = 100; P.energy = 100; P.stamina = 100; } if (q == 1) Game.Next = () => Dev.Restore(P); Text(X, y, ww, 60, "The first change keeps a copy of your hero.", 16, Dim, TextAnchor.UpperLeft, false, true);
            }
            else if (Dev.Page == "Pets")
            {
                MD.Load(); Title(X, ref y, "Add a pet"); if (Tick_(X, y, ww, "Fully grown", Dev.PetGrown)) Dev.PetGrown = !Dev.PetGrown; y += 48;
                var N = Array.ConvertAll(MD.F.pets, d => Dev.PetGrown ? d.grown : d.n); int q = Row(X, ref y, ww, N, -1, 3); if (q >= 0) Dev.Pet(MD.F.pets[q].k, Dev.PetGrown);
                Title(X, ref y, "Your pets, " + Bag.Me.pt.Length + " of 6"); for (int i = 0; i < Bag.Me.pt.Length && i < 12; i++) { var e = Bag.Me.pt[i]; var d = Array.Find(MD.F.pets, z => z.k == e.k); if (Btn(X, y, ww, 38, e.n + (d == null ? "" : ", " + (e.a >= 100 ? d.grown : d.n) + ", " + e.a + "% grown") + (e.o > 0 ? ".  With you" : ""), e.o > 0, true, 17)) { bool on = e.o > 0; foreach (var z in Bag.Me.pt) z.o = 0; e.o = on ? 0 : 1; Bag.Save(); } y += 44; }
                q = Row(X, ref y, ww, new[] { "Grown or young", "Let it go" }, -1, 2); if (q >= 0) Dev.PetsDo(q); if (Btn(X, y, ww, 44, "Back to the pets I had", false, Dev.PetsBefore, 18)) Dev.PetsDo(2); y += 56;
                Title(X, ref y, "Summons");
                if (P.c.id == WarlockWays.Cls)
                {
                    q = Row(X, ref y, ww, new[] { "Cinder", "Nettle", "Grudge", "Cairn", "Hush", "Gullet, 1 minute", "All, 1 minute", "Send them away" }, -1, 4);
                    if (q >= 0) { int s = q; Game.Next = () => { Show(Panel.None); if (s == 5) WarlockWays.DevGullet(); else if (s == 6) WarlockWays.DevAll(); else WarlockWays.DevCall(s == 7 ? -1 : s < 2 ? 1 : s, s != 1); }; }
                    if (Tick_(X, y, ww, "Every pet without its quest", ClassQuests.EveryPet)) ClassQuests.EveryPet = !ClassQuests.EveryPet; y += 50;
                }
                else if (P.c.id == "necro") { q = Row(X, ref y, ww, new[] { "3 skeletons", "3 diggers", "Send them away" }, -1, 3); if (q >= 0) { int s = q; Game.Next = () => { Show(Panel.None); if (s == 2) DevSummon.Rest(); else DevSummon.Bones(3, s == 1); }; } }
                else if (P.c.id == "healer") { if (Tick_(X, y, ww, "Little fox beside you", DevSummon.Fox)) DevSummon.Fox = !DevSummon.Fox; y += 46; if (Btn(X, y, ww, 40, "Call Lull, her white horse", false, true, 18)) Game.Next = () => { Show(Panel.None); if (SteedSpirit.Mine == null) { Note("Turn her on: Spire > Horse > Enchantress", 2.4f); return; } Steed.Drop(); Steed.Key(); }; y += 50; }
                else { Text(X, y, ww, 30, "This class has none of its own. Play one that has:", 17, Dim, TextAnchor.MiddleLeft); y += 36; var who = new[] { "warlock", "necro", "healer" }; q = Row(X, ref y, ww, Array.ConvertAll(who, w_ => Array.Find(DB.Classes, z => z.id == w_).name), -1, 3); if (q >= 0) { int to = Array.FindIndex(DB.Classes, z => z.id == who[q]); Game.Next = () => Game.I.Become(to, P.female); } }
                DevJerry(X, ref y, ww); // JERRY: call him, a level, his thoughts (JerryPage.cs)
                DevTwo(X, ref y, ww); // TWO: a stand-in on the same horse (TwoUp.cs)
                DevPvp(X, ref y, ww); // PVP: a player to fight alone (PvpStand.cs)
                DevGiant(X, ref y, ww); // GIANT: the next fish is a giant, and a stand-in who helps (Giants.cs)
                DevRace(X, ref y, ww); // RACE: a test track here, a stand-in who races (Race.cs)
                Text(X, y, ww, 90, "Click a pet to call it or to send it away. All your heroes share these pets. The ones you had before the first change are kept.", 17, Dim, TextAnchor.UpperLeft, false, true);
            }
            else if (Dev.Page == "Money")
            {
                Title(X, ref y, "Marks, the gold of the game"); Text(X, y, ww, 56, Bag.Me.m.ToString("#,0", System.Globalization.CultureInfo.InvariantCulture) + " marks", 38, Cream, TextAnchor.MiddleLeft, true); y += 66; int q = Row(X, ref y, ww, new[] { "+100", "+1,000", "+10,000", "+100,000" }, -1, 4); if (q >= 0) Dev.Marks(new[] { 100, 1000, 10000, 100000 }[q]); if (Btn(X, y, ww, 40, "+20 refinement stones", false, true, 18)) Bag.Put(Refine.Stone, 20, true); y += 48;
                q = Row(X, ref y, ww, new[] { "-1,000", "None at all" }, -1, 2); if (q == 0) Dev.Marks(-1000); if (q == 1) Dev.Marks(-Bag.Me.m); int had = Dev.MarksBefore; if (Btn(X, y, ww, 44, had < 0 ? "Back to what I had" : "Back to the " + had.ToString("#,0", System.Globalization.CultureInfo.InvariantCulture) + " I had", false, had >= 0, 18)) Dev.MarksBack(); y += 58;
                Text(X, y, ww, 90, "Only for the hero you play now. It is saved like marks you have earned, so take it back when you are done if you want to keep him honest.", 17, Dim, TextAnchor.UpperLeft, false, true);
                y += 96; Title(X, ref y, "Food in rarities"); q = Row(X, ref y, ww, new[] { "For a stew, one of each", "A stew of each" }, -1, 2); if (q >= 0) Food.Try(q == 1); DevMastery(X, ref y, ww); // FOOD; MASTERY (MasteryPage.cs)
            }
            else if (Dev.Page == "Outfit") DevOutfits(P, X, ref y, ww); // DevOutfit.cs
            else if (Dev.Page == "Move")
            {
                int q = Row(X, ref y, ww, new[] { "Behind the hero", "First person (F6)" }, FirstEye.On ? 1 : 0, 2); if (q >= 0) FirstEye.Set(q == 1);
                Title(X, ref y, "Flying"); q = Row(X, ref y, ww, new[] { "On foot", "Fly", "No clip" }, Dev.Fly, 3); if (q >= 0) { Dev.Fly = q; Note(q > 0 ? "Space goes up, C goes down, Shift is faster" : "On foot", 2); }
                Slide(210, X, y, ww, "Flying speed", ref Dev.FlySpeed, 4, 80, 2, v => v.ToString("0") + " m/s"); y += 44; Slide(211, X, y, ww, "Running speed", ref Dev.Run, 1, 6, .5f, v => v.ToString("0.0") + "x"); y += 52;
                Title(X, ref y, "Go to"); q = Row(X, ref y, ww, new[] { "The city", "Your hero" }, -1, 2); if (q == 0) Game.Next = () => Game.I.ToCity(); if (q == 1) Game.Next = Game.I.ToPick;
                Title(X, ref y, "Map of floor one"); q = Row(X, ref y, ww, new[] { "Fog of war", "No fog" }, MapView.NoFog ? 1 : 0, 2); if (q >= 0) MapView.NoFog = q == 1; q = Row(X, ref y, ww, new[] { "To the nearest old map", "Cover the map again" }, -1, 2); if (q == 0) Game.Next = () => { MapFinds.Go(); Show(Panel.None); }; if (q == 1) { MapFinds.Cover(); Note("The mist is back", 1.6f); }
                Title(X, ref y, "Levels of the Spire"); var N = new string[10]; for (int i = 0; i < 10; i++) N[i] = i + 1 + "  " + DB.Floors[i].n; q = Row(X, ref y, ww, N, Game.Now == Mode.Spire ? Fight.Floor - 1 : -1, 2); if (q >= 0) { int fl = q + 1; Game.Next = () => { Game.I.Enter(fl); Show(Panel.None); }; }
                q = Row(X, ref y, ww, new[] { "Straight to the lord of this level", "All ten levels open" }, Game.OpenAll ? 1 : -1, 2); if (q == 0) { if (Game.Now == Mode.Spire) Game.Next = () => { Fight.StartWave(4); Show(Panel.None); }; else Note("Go into a level first", 1.6f); } if (q == 1) Game.OpenAll = !Game.OpenAll;
            }
            else if (Dev.Page == "Build")
            {
                Title(X, ref y, "World builder"); Text(X, y, ww, 110, "Shape the ground, paint it, and put down trees, rocks, houses, props, creatures and water. Move what already stands on the island. Everything can be undone, and saved into the game.", 19, Cream, TextAnchor.UpperLeft, false, true); y += 116; if (Btn(X, y, ww, 56, "Open the world builder (F4)", false, true, 22)) Game.Next = Builder.Toggle; y += 72;
                Title(X, ref y, "Keys in there"); foreach (var s in new[] { "Right mouse button|look round", "W A S D, Q and E|fly, down and up, Shift is faster", "Wheel|turn a thing, or size the brush", "Shift and wheel|size of a thing", "Alt and wheel|lift a thing", "[ and ]|smaller and larger brush", "G|grid on and off", "F|look at what is chosen", "End|set it on the ground", "Delete|take away", "Ctrl Z, Ctrl Y|undo, redo", "Ctrl D, Ctrl S|copy, save" }) { var q = s.Split('|'); Text(X, y, 210, 30, q[0], 18, GoldC, TextAnchor.MiddleLeft); Text(X + 220, y, ww - 220, 30, q[1], 18, Cream, TextAnchor.MiddleLeft); y += 31; }
            }
            else if (Dev.Page == "Agents")
            {
                // Otto, 31 December: the measurement of one click (Measure.cs). At the top, so that it is on the screen at 1080 lines too
                if (Btn(X, y, ww, 46, Measure.On ? "Measuring ... Esc stops it" : "Measure the game", false, Measure.Can, 21)) Game.Next = () => { Show(Panel.None); Measure.Go(); }; y += 50; Text(X, y, ww, 26, Measure.On ? Measure.Says : Measure.Can ? "Eight places, about 8 minutes. Nothing is saved. Table: " + Measure.File : "Only out in the open, in the city or on Floor One", 16, Dim, TextAnchor.MiddleLeft); y += 30;
                Title(X, ref y, "Our agents in the city"); if (Tick_(X, y, ww, "Show the agents", CrewFolk.Wanted)) CrewFolk.Wanted = !CrewFolk.Wanted; y += 54;
                Title(X, ref y, "Bebo tests the quests"); Text(X, y, ww, 136, "She walks to everybody who gives a quest and to the place of every step, and looks whether one can get there and stand there. She does not fight or craft here: the rules and rewards are tested outside the game.", 19, Cream, TextAnchor.UpperLeft, false, true); y += 142;
                Text(X, y, ww, 30, BeboWalk.Now, 19, GoldC, TextAnchor.MiddleLeft); y += 32; Text(X, y, ww, 30, BeboWalk.Sum, 19, Cream, TextAnchor.MiddleLeft); y += 42; if (Tick_(X, y, ww, "Bebo is out testing", BeboWalk.Wanted)) BeboWalk.Wanted = !BeboWalk.Wanted; y += 42; if (Tick_(X, y, ww, "Come along with her", BeboWalk.Along)) { BeboWalk.Along = !BeboWalk.Along; if (BeboWalk.Along) { if (!BeboWalk.Wanted) BeboWalk.Wanted = true; Game.Next = () => { Show(Panel.None); BeboWalk.Go(); }; } } y += 52;
                int q = Row(X, ref y, ww, new[] { "Go to her once", "Next quest" }, -1, 2); if (q == 0) Game.Next = () => { Show(Panel.None); BeboWalk.Go(); }; if (q == 1) BeboWalk.Next(); Text(X, y + 6, ww, 60, "What she finds is written to Logs/bebo_walk.txt in the project.", 17, Dim, TextAnchor.UpperLeft, false, true);
                // KIT-SHADE: the same ticks as on the page World, where they lie below the edge of a screen of 1080 lines, and a test: see Inside.cs, Shade
                y += 62; Title(X, ref y, "Tests of the picture"); if (Tick_(X, y, ww, "Show place and frame rate", Dev.Place)) Dev.Place = !Dev.Place; y += 42; if (Tick_(X, y, ww, Mx.Nines == 0 ? "Menu frames in one piece: off" : Mx.Nines == 1 ? "Menu frames in one piece: where the same" : "Menu frames in one piece: all", Mx.Nines > 0)) Mx.Nines = (Mx.Nines + 1) % 3; y += 42; /* Otto 6/07 */ if (Tick_(X, y, ww, "Key hints as one picture", HudKeep.On)) HudKeep.On = !HudKeep.On; y += 42;
                if (Tick_(X, y, ww, !Inside.SimpleShade ? "Simple room shadows: off" : Rays.On ? "Simple room shadows: not with ray tracing" : Inside.On && !Inside.HasShell ? "Simple room shadows: not in this room" : "Simple room shadows: on", Inside.SimpleShade)) Inside.SimpleShade = !Inside.SimpleShade; y += 42; /* KIT-ONE: see PeopleFar.cs and Lean.cs. On as a rule, off to compare */ /* KIT-CORES: two in one row, so that all stays on a screen of 1080 lines */ if (Tick_(X + 240, y, ww - 240, !SpireTest.Lean.Cores ? "Hair, cloth: main thread" : SpireTest.Lean.Hero ? "Hair, cloth: other cores" : "The same, but not the hero", SpireTest.Lean.Cores)) { if (!SpireTest.Lean.Cores) SpireTest.Lean.Cores = SpireTest.Lean.Hero = true; else if (SpireTest.Lean.Hero) SpireTest.Lean.Hero = false; else SpireTest.Lean.Cores = false; } if (Tick_(X, y, 236, "People in one piece", PeopleFar.One && SpireTest.Lean.Trim)) PeopleFar.One = SpireTest.Lean.Trim = !PeopleFar.One; y += 40; Text(X, y, ww, 26, PeopleFar.Says(), 17, Cream, TextAnchor.MiddleLeft); /* KIT-QUEUE */
            }
            else if (Dev.Page == "World")
            {
                Title(X, ref y, "Memory held"); foreach (var l in Hold.Tell().Split('\n')) { Text(X, y, ww, 26, l, 17, Cream, TextAnchor.MiddleLeft); y += 26; } y += 8; /* Juno: what each list keeps, Hold.cs */
                Title(X, ref y, "Wood"); { int w_ = Row(X, ref y, ww, new[] { "Old lines", "Quicker way", "Colours together", "Chosen beside", "Beside, outdoors only" }, Isle.Fast, 3); if (w_ >= 0) Isle.Fast = w_; } if (Isle.I) { Text(X, y, ww, 26, Isle.I.ForestSays, 17, Cream, TextAnchor.MiddleLeft); y += 26; Text(X, y, ww, 26, Isle.I.MeadowSays, 17, Cream, TextAnchor.MiddleLeft); y += 34; } /* Juno: for measuring one against the other, IsleFast.cs */
                { float t_ = y; Title(X, ref y, "People who come"); if (Tick_(X + 250, t_ + 4, ww - 250, Hand.On ? "Lists used again, " + (Hand.Bytes >> 20) + " MB ready" : "Lists used again: off", Hand.On)) Hand.On = !Hand.On; /* KIT-POOL, beside the title: takes no line of its own */ } if (Tick_(X, y, ww, Calm.On ? "One at a time, cloth laid beside the game: on" : "One at a time, cloth laid beside the game: off (as before)", Calm.On)) Calm.On = !Calm.On; y += 42; Text(X, y, ww, 26, Calm.Says, 17, Cream, TextAnchor.MiddleLeft); y += 30; { int c_ = Row(X, ref y, ww, new[] { "Collector: Unity's piece", "1 ms", "2 ms", "5 ms" }, Calm.Piece == 0 ? 0 : Calm.Piece == 1 ? 1 : Calm.Piece == 2 ? 2 : 3, 4); if (c_ >= 0) Calm.Piece = new[] { 0, 1, 2, 5 }[c_]; } Text(X, y, ww, 26, Calm.CollectorSays, 17, Cream, TextAnchor.MiddleLeft); y += 34; /* Juno: Calm.cs */
                Title(X, ref y, "Speed of the game"); Slide(220, X, y, ww, "Speed", ref Dev.Speed, 0, 4, .1f, v => v < .05f ? "stopped" : v.ToString("0.0") + "x"); y += 46; var S = new[] { 0, .25f, .5f, 1, 2, 4 }; int on = Array.FindIndex(S, v => Mathf.Abs(v - Dev.Speed) < .01f), q = Row(X, ref y, ww, new[] { "Stop", "0.25x", "0.5x", "1x", "2x", "4x" }, on, 6); if (q >= 0) Dev.Speed = S[q];
                Title(X, ref y, "Sky and light"); var N = new string[12]; N[0] = "As it is"; N[1] = "The city"; for (int i = 0; i < 10; i++) N[i + 2] = DB.Floors[i].n; q = Row(X, ref y, ww, N, Dev.Sky == -9 ? 0 : Dev.Sky + 1, 3); if (q >= 0) { Dev.Sky = q == 0 ? -9 : q - 1; Game.I.Air(q == 0 ? Game.Now == Mode.Spire ? Fight.Floor : Game.Now == Mode.Pick ? -1 : 0 : q - 1); }
                Title(X, ref y, "Hour and weather of floor one"); { float hr = Weather.FixHour < 0 ? Weather.Hour : Weather.FixHour, was = hr; Slide(224, X, y, ww, "Hour", ref hr, 0, 24, .1f, v => Weather.FixHour < 0 ? Weather.Say + ", live" : Weather.Say); if (hr != was) Weather.FixHour = Mathf.Min(hr, 23.99f); y += 46; if (Btn(X, y, ww, 34, "Follow the real clock", Weather.FixHour < 0, true, 17)) Weather.FixHour = -1; y += 42; var wk = new string[7]; wk[0] = "By itself"; Array.Copy(Weather.Kinds, 0, wk, 1, 6); q = Row(X, ref y, ww, wk, Weather.FixKind + 1, 4); if (q >= 0) Weather.FixKind = q - 1; }
                Title(X, ref y, "Wind, in cloth and hair"); Slide(221, X, y, ww, "Strength", ref Dev.Wind, 0, 6, .1f, v => v.ToString("0.0")); y += 44; Slide(223, X, y, ww, "Body physics", ref Rig.Soft, 0, 2, .1f, v => v < .05f ? "off" : v.ToString("0.0")); y += 44; if (Btn(X, y, ww, 38, Rig.Plain ? "Figures: plain, put the armour on" : "Figures: in armour, take it off", false, true, 17)) { Rig.Plain = !Rig.Plain; Game.I.Redress(); } y += 46; Slide(222, X, y, ww, "Where it blows", ref Dev.WindFrom, 0, 6.28f, .05f, v => Mathf.Round(v * 57.3f) + "°"); y += 48; if (Btn(X, y, ww, 40, "One strong gust", false, true, 18)) P.rig.Gust(new Vector3(Mathf.Sin(Dev.WindFrom), .25f, Mathf.Cos(Dev.WindFrom)) * 9); y += 50;
                Title(X, ref y, "Picture"); if (Tick_(X, y, ww, "Show place and frame rate", Dev.Place)) Dev.Place = !Dev.Place; y += 42; if (Tick_(X, y, ww, "Hide the screen texts", Dev.NoText)) Dev.NoText = !Dev.NoText; y += 42; /* Otto, step 11: a test, see MenusKit.cs Nines */ if (Tick_(X, y, ww, Mx.Nines == 0 ? "Menu frames in one piece: off" : Mx.Nines == 1 ? "Menu frames in one piece: where the same" : "Menu frames in one piece: all", Mx.Nines > 0)) Mx.Nines = (Mx.Nines + 1) % 3; y += 42; /* Otto 6/07 */ if (Tick_(X, y, ww, "Key hints as one picture", HudKeep.On)) HudKeep.On = !HudKeep.On;
            }
            else
            {
                Title(X, ref y, "Bring a creature here"); int q = Row(X, ref y, ww, new[] { "Fighter", "Leaper", "Caster", "The lord" }, -1, 4); if (q >= 0) Dev.Bring(new[] { "grunt", "skirm", "caster", "boss" }[q]); q = Row(X, ref y, ww, new[] { "Knock out everything", "Next wave" }, -1, 2); if (q == 0) Dev.Fell(); if (q == 1 && Game.Now == Mode.Spire) Game.Next = () => Fight.StartWave(Mathf.Min(4, Fight.Wave + 1));
                Title(X, ref y, "Skills, without their price"); if (Tick_(X, y, ww, "Endless energy, no waiting for skills", Dev.Free)) Dev.Free = !Dev.Free; y += 48; var N = new string[Mathf.Min(10, P.c.skills.Length)]; /* TREE: he can have thirty */ for (int i = 0; i < N.Length; i++) N[i] = P.c.skills[i].name; q = Row(X, ref y, ww, N, -1, 2); if (q >= 0) { int s = q; Game.Next = () => { Show(Panel.None); if (P.peace) { Note("Only inside the Spire", 1.6f); return; } P.Begin(P.c.skills[s].move, P.CastOf(s)); }; }
                if (P.c.id == WarlockWays.Cls)
                {
                    if (Tick_(X, y, ww, "Every pet without its quest", ClassQuests.EveryPet)) ClassQuests.EveryPet = !ClassQuests.EveryPet; y += 44;
                    Title(X, ref y, "Pets that players get"); var ids = new[] { "wlpet_1", "wlpet_cinder", "wlpet_2", "wlpet_3", "wlpet_4", "wlpets_own" }; var say = new[] { "Nettle", "Cinder in Nettle's place", "Grudge", "Cairn", "Hush", "Each its own way" }; for (int i = 0; i < 6; i++) { int g = DevTree.InGame(ids[i]); if (g < 0) continue; if (Tick_(X + i % 2 * ww / 2, y + i / 2 * 40, ww / 2 - 8, say[i], g > 0)) DevTree.Switch(ids[i], g == 0); } y += 126;
                }
                DevParts(X, ref y, ww); // PART: break this part now, show what is hit (BossParts.cs)
                DevHearing(X, ref y, ww); // HEAR: the level 0 to 3, and somebody to look for (Hearing.cs)
                Title(X, ref y, "Photo"); if (Btn(X, y, ww, 40, "Take a photo for Discord (F2)", false, true, 18)) Game.Next = () => { Show(Panel.None); Photo.Take(null); }; y += 46;
            }
            devAll = y + devY - top + 70; } finally { cutT = -1e6f; cutB = 1e6f; } // SCROLL
#endif
        }
        static void DevLine(Hero P) { if (!Dev.Place) return; string s = "x " + P.pos.x.ToString("0.0") + "   z " + P.pos.z.ToString("0.0") + "   up " + P.height.ToString("0.0") + "   " + fps.ToString("0") + " fps" + (Dev.Speed != 1 ? "   speed " + Dev.Speed.ToString("0.0") + "x" : "") + (Dev.Fly > 0 ? "   flying" : ""); Box(W / 2 - 230, 60, 460, 34, Ink, 8); Text(W / 2 - 230, 60, 460, 34, s, 17, Cream, TextAnchor.MiddleCenter); }
    }
}
