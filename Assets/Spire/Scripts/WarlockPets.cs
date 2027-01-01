// The Warlock's three pets, one at his side at a time, in whichever tree he is: Whelp (the first one, small and quick), Nettle (damage), Grudge (a bit of both; a demon with an axe, WarlockBodies3.cs, by Terry. He took the place of Scruff, whose body is still in WarlockBodies.cs). By Abel.
// Whelp is no pet of the Warlock any more (Owen, 29 December). His body, his moves and his place 0 in every list stay: he is kept for the pets that are to live in houses later (new FiendBody(0), moves in WarlockBodies4.cs).
// Keys 7, 8 and 9 call them. The key of the one that is out: a tap calls it to heel, another lets it go again; held for half a second it sends the pet away.
// It goes for what its master goes for (the enemy locked on, or the one he strikes), and only then for whoever is near. Worn out it rests a while and comes back by itself.
// In every tree they are a help and no more; the abilities of Fiendcaller are what makes them dangerous. Each has a switch of its own in SpireData/abelpets.json.
using System;
using System.Collections.Generic;
using UnityEngine;

namespace SpireTest
{
    public static partial class WarlockWays
    {
        /// how much longer every pet waits between its own plain attacks. 2 (Owen, 29 December): half as many as before. What the abilities make them do is as it was
        public const float Slower = 2;
        public class PetKind { public string id, name, role; public float hp, bite, every, wind, speed, size, share; public int hold; }
        /// share: how much of a blow meant for the hero it takes while it is near him. hold: how many enemies it keeps on itself
        public static readonly PetKind[] Pets =
        {
            new PetKind { id = "wlpet_0", name = "Whelp", role = "Damage", hp = 85, bite = 6, every = .80f, wind = .26f, speed = 7.2f, size = 1.1f },
            new PetKind { id = "wlpet_1", name = "Nettle", role = "Damage", hp = 60, bite = 7, every = .72f, wind = .24f, speed = 7.6f, size = 1.25f },
            new PetKind { id = "wlpet_2", name = "Grudge", role = "Both", hp = 140, bite = 10, every = 1.3f, wind = .56f, speed = 6, size = 1.75f, hold = 1, share = .12f },
            // Jimmy's two (WarlockPets2.cs, WarlockBodies2.cs)
            new PetKind { id = "wlpet_3", name = "Cairn", role = "Tank", hp = 230, bite = 8, every = 1.9f, wind = .55f, speed = 5.2f, size = 2, hold = 3, share = .22f },
            new PetKind { id = "wlpet_4", name = "Hush", role = "Damage", hp = 55, bite = 6, every = 1.1f, wind = .48f, speed = 7, size = 1.3f }
        };
        const float Rest = 12; static readonly float[] health = { 1, 1, 1, 1, 1 }, restTill = new float[5]; static int wish = -1; static bool wishRead; static string wishOf = ""; static float changeAt; static bool heel;
        static string WishKey { get { return Who.P + "spire.warlock.pet"; } }
        /// may this pet be called? Once its quest is done (PetQuests.cs); while "pets" in classquests.json is off, the switches in abelpets.json say so
        public static bool PetOk(int k)
        {
            if (k < 1 || k >= Pets.Length) return false; if (ClassQuests.PetsOn) return ClassQuests.PetDone(k);
#if UNITY_EDITOR
            return true;
#else
            return k > 0 && k < Pets.Length && Chosen.Contains(Pets[k].id);
#endif
        }
        static bool AnyPet { get { for (int k = 0; k < Pets.Length; k++) if (PetOk(k)) return true; return false; } }
        static Fiend Main { get { foreach (var f in fiends) if (!f.uncle && !f.guest) return f; return null; } }
        /// which one is out, -1 none; whether it has been called to heel; how well each of them is, 0 to 1; how long it still rests
        public static int PetOut { get { var w = Main; return w != null ? w.kind : -1; } } public static bool PetHeels { get { return heel; } } public static float PetHealth(int k) { var w = Main; return w != null && w.kind == k ? Mathf.Clamp01(w.hp / w.max) : health[k]; } public static float PetRests(int k) { return Mathf.Max(0, restTill[k] - Fight.T); }

        public static Color PetCoat(int k) { if (k == 1 && CinderOn) return Lick; return Coat[Mathf.Clamp(k, 0, Coat.Length - 1)]; }
        /// this one comes, and the other goes. -1: whoever is out goes
        public static void Call(int k)
        {
            if (k > 0 && k < Pets.Length && !PetOk(k) && ClassQuests.PetsOn) { Hud.Note(Pets[k].name + " does not go with you yet", 1.6f); return; }
            if (k >= 0 && (!PetOk(k) || k == wish && Main != null) || Fight.T < changeAt) return; changeAt = Fight.T + 1; heel = false; wish = k; if (k >= 0 && PetRests(k) > 0) Hud.Note(Pets[k].name + " needs a rest, " + Mathf.CeilToInt(PetRests(k)) + " s", 1.4f); PlayerPrefs.SetInt(WishKey, wish + 1); var w = Main; called = true; if (w != null) { Mind(w); Gone(w); } Tend(); called = false;
        }
        /// come back to me, or go on
        public static void Heel(bool on) { var w = Main; if (w == null) return; heel = on; if (on) { w.tg = null; w.wind = -1; w.brag = 0; } Sfx.Play("whoosh", .4f, on ? 1.3f : 1.6f); Hud.Note(on ? Pets[w.kind].name + ", heel" : Pets[w.kind].name + ", go", 1); }
        static void Mind(Fiend w) { if (w != null && !w.guest && !w.uncle) health[w.kind] = Mathf.Clamp(w.hp / w.max, .05f, 1); }
        // where a pet can be: not on horseback, in a boat, in a house, or between two rounds
        static bool Room(Hero p) { return p != null && p.c.id == Cls && CanBe(p); }
        /// the same for every companion, the Enchantress's fox too (LittleFox.cs)
        public static bool CanBe(Hero p) { return p != null && !p.down && !Duel.Hold && Game.Now != Mode.Pick && !Steed.Riding && !Afloat.On && !SpireTest.Inside.On && !Inn.In && !Menus.Showing; }
        /// once a picture: whoever is wanted and can be here is here
        static void Tend()
        {
            var p = Fight.P; if (p == null || p.c.id != Cls) return; if (wishOf != Who.P) { wishOf = Who.P; wishRead = false; } if (!wishRead) { wishRead = true; wish = PlayerPrefs.GetInt(WishKey, 0) - 1; if (wish == 0) wish = 1; /* whoever had Whelp gets the next one */ } if (Duel.Hold) for (int i = 0; i < Pets.Length; i++) { health[i] = 1; restTill[i] = 0; } var w = Main;
            if (w != null && !PetOk(w.kind)) { Gone(w); w = null; } if (!Room(p)) { if (w != null) { Mind(w); Gone(w); } return; } if (w != null || !PetOk(wish) || PetRests(wish) > 0) return; Come(wish, p.pos - p.Fwd * 1.6f + new Vector3(p.Fwd.z, 0, -p.Fwd.x) * .9f, 0, 1);
        }
        // life 0: it stays. Otherwise a guest, who goes again
        static Fiend Come(int k, Vector3 at, float life, float D)
        {
            if (!Awake()) return null; var K = Pets[k]; at = On(me.Inside(at)); var w = new Fiend { kind = k, guest = life > 0, body = BodyOf(k), p = at, a = me.a, life = life > 0 ? life : 1e9f, max = HpOf(k), hp = HpOf(k) * (life > 0 ? 1 : health[k]), cool = .4f, D = D, dart = Fight.T + 2 }; fiends.Add(w); Fx.Dust(at, 7, 3); Fx.Burst(at + Vector3.up * .3f, 14, Fx.Hex, 4, 6); Sfx.Play("roar", .35f, k == 0 ? 1.6f : k == 1 ? 1.8f : 1.4f, at); return w;
        }
        static void Worn(Fiend w) { if (w.guest) return; health[w.kind] = .6f; restTill[w.kind] = Fight.T + Rest; Hud.Note(Pets[w.kind].name + " needs a rest", 1.4f); }
        static void PetsAnew() { for (int i = 0; i < Pets.Length; i++) { health[i] = 1; restTill[i] = 0; } wish = -1; wishRead = heel = false; changeAt = 0; choice = pressed = false; }

        // ---- what a pet does by itself, besides biting ----
        static void Nature(Fiend w, float T, float dt)
        {
            var K = Pets[w.kind]; if (T > w.hurtAt + 4) w.hp = Mathf.Min(w.max, w.hp + w.max * .04f * dt); if (PetsOwn) { OwnNature(w, T, dt); return; } int hold = T < w.brag ? 5 : heel && !w.guest ? 0 : K.hold; if (hold > 0) Lure(w, hold, T < w.brag ? 6 : 3.6f, dt);
            // Nettle darts at whoever is a little way off
            if (w.kind == 1 && w.wind < 0 && T > w.dart && w.tg != null && w.tg.Hittable) { float D = Far(w.tg.pos, w.p); if (D > 2.6f && D < 9) { w.dart = T + 6; var f = w.tg; Leap(w, f, f.pos, .24f, .9f, () => { w.body.Snap(); Nip(f, 10 * Fury(w) * (f is Duelist ? .3f : 1)); }); } }
        }
        // up to a few enemies near it forget the hero, come to it and hit it instead. Lords, and people, do not fall for that
        static void Lure(Fiend w, int most, float reach, float dt)
        {
            int held = 0; foreach (var f in Fight.Foes) { if (held >= most || !f.Hittable || f.passive || f.boss || f is Duelist || f.st != "move" || Wild.On && !f.Hunting || Far(f.pos, w.p) > reach + f.r) continue; held++; if (PetsOwn && IsHeld(f)) continue; f.cool = Mathf.Max(f.cool, .3f); if (Rooted(f)) continue; var d = w.p - f.pos; d.y = 0; float m = d.magnitude; if (m > f.r + 1.1f) f.pos += d / m * 2.6f * dt; }
            if (held > 0 && w.sore <= 0) { w.sore = 1.1f; w.hurtAt = Fight.T; w.hp -= 2.6f * held; w.body.Hurt(); }
        }
        // how much of a blow goes into the pet at his side (Thick hide asks for more, see Hide)
        static float Shield(Fiend w) { return w == null || !w.body.Ready || Far(w.p, me.pos) > 6 ? 0 : Fight.T < w.guard ? .30f : Pets[w.kind].share; }

        // ---- Fiendcaller's first ability: what each of them does best ----
        static void Trick(Hero p, float part, Cast x)
        {
            var w = Main; if (w == null || w.leaping || p.down || !w.body.Ready) return; if (PetsOwn && w.kind != 0) { Fight.In(x, () => OwnTrick(p, part)); return; } float T = Fight.T; if (w.kind > 2) { Trick2(p, w, part, x); return; }
            // Whelp jumps at one enemy and does not let go: four quick bites, the last one the hardest
            if (w.kind == 0) { var f = Target(p, 16) ?? At_(w.p, 9 * p.mR); if (f == null) return; Leap(w, f, f.pos, .20f, 1.1f, () => { for (int i = 0; i < 4; i++) { int j = i; L(.13f * j, () => { if (!fiends.Contains(w) || !f.Hittable) return; w.body.Show(j < 3 ? "nip" : "chomp", j < 3 ? 2 : 1); Fight.In(x, () => p.Strike(f, (j < 3 ? 11 : 20) * part, w.a, 2, 0, j == 3)); if (j == 3) Fx.Burst(f.pos + Vector3.up * .8f, 12, Fx.Hex, 5); }); } }); }
            else if (w.kind == 1) { var F = new List<Foe>(); foreach (var f in Fight.Foes) if (Fair(f) && Far(f.pos, w.p) - f.r < 9 * p.mR) F.Add(f); F.Sort((a, b) => (Far(a.pos, w.p) + (a == p.target ? -9 : 0)).CompareTo(Far(b.pos, w.p) + (b == p.target ? -9 : 0))); if (F.Count > 0) Dart(p, w, F, 0, part, x); }
            else { var f = Target(p, 16) ?? At_(w.p, 9 * p.mR); if (f == null) { w.guard = T + 4; w.body.Do("guard"); return; } Leap(w, f, f.pos, .42f, 1.7f, () => { w.guard = Fight.T + 4; w.body.Snap(); Fight.In(x, () => { p.Around(w.p, 2.5f, 28 * part, 5, 3, true); Fx.Shock(w.p, 2.8f * p.mR, Fx.Hex, .35f); }); Roar(w); }); }
        }
        // three cuts: from one to the next, or again and again through the same one
        static void Dart(Hero p, Fiend w, List<Foe> F, int i, float part, Cast x) { if (i >= 3 || !fiends.Contains(w)) return; Foe f = null; for (int j = 0; j < F.Count && f == null; j++) { var q = F[(i + j) % F.Count]; if (q.Hittable) f = q; } if (f == null) return; Leap(w, f, f.pos, .15f, .7f, () => { w.body.Snap(); Fight.In(x, () => { p.Strike(f, 18 * part, w.a, 2, 0, i == 2); Fx.Sweep(f.pos + Vector3.up * .8f, w.a, 1.6f, 2.6f, i % 2 > 0 ? .7f : -.7f, Fx.Hex, .25f); }); Dart(p, w, F, i + 1, part, x); }); }

        // ---- the words that changed when the whelps went and the pets came. otherways.json still has the old ones ----
        static readonly Dictionary<string, string[]> Words = new Dictionary<string, string[]>
        {
            { "wl1_0", new[] { "Party piece", "Your pet does what it does best. Nettle darts through three enemies. Grudge leaps on one with his axe, roars, and takes more for you for 4 seconds.", "Encore", "It does it once more, at half strength.", "Big stage", "Reaches 30% further.", "Milk teeth", "30% more damage." } },
            { "wl1_1", new[] { "Sic them", "Point at an enemy. Your bolt marks it for 5 seconds, your pet leaps at it, and everything hurts it 20% more.", null, null, null, null, null, null } },
            { "wl1_2", new[] { "Bad breath", "Breathe out what a warlock keeps inside. Your pet does the same if an enemy is near it.", null, null, null, null, null, null } },
            { "wl1_3", new[] { "Swap skins", "Change places with your pet. The air bursts where you were and where you are. With no pet about you simply slip forward.", null, null, null, null, null, null } },
            { "wl1_4", new[] { "Feeding time", "Give your pet 6 of your own health. It is whole again, and for 8 seconds it runs and bites 40% better.", null, null, null, null, null, null } },
            { "wl1_6", new[] { "All of them", "Your other pets come out where you aim, throw everybody there into the air and stay for 8 seconds.", "One more round", "They stay 50% longer.", null, null, "Hungry lot", null } },
            { "wl1_7", new[] { "Thick hide", "For 6 seconds your pets take 40% of every blow meant for you. With none about, their shadows still take 20%.", null, null, null, null, null, null } },
            { "wl1_8", new[] { "Come home", "Call your pets back through your enemy. Each leaps at it and lands with a burst, the first one hardest.", null, null, null, null, "Nine lives", "They are whole again afterwards." } },
            { "wl1_9", new[] { "The pit", null, null, null, null, null, "Not to its taste", "Whoever is there at the last bite is dazed." } }
        };
        static void Reword(SkillD s) { string[] w; if (!Words.TryGetValue(s.move, out w)) return; if (w[0] != null) s.name = w[0]; if (w[1] != null) s.desc = w[1]; for (int i = 0; i < 3 && i < s.mods.Length; i++) { if (w[2 + i * 2] != null) s.mods[i].n = w[2 + i * 2]; if (w[3 + i * 2] != null) s.mods[i].t = w[3 + i * 2]; } }

        // ---- keys and a small sign for each, left of the class move ----
        // one key for all of them (Owen, 29 December): R opens the choice, a number calls that pet and closes it again. The number of the one who is out: heel, or go. R held: it goes home
#if ENABLE_INPUT_SYSTEM
        static bool PetKey(bool held) { var b = UnityEngine.InputSystem.Keyboard.current; return b != null && (held ? b.rKey.isPressed : b.rKey.wasPressedThisFrame); }
#else
        static bool PetKey(bool held) { return held ? Input.GetKey(KeyCode.R) : Input.GetKeyDown(KeyCode.R); }
#endif
        const float ChoiceStays = 6; static bool choice, pressed; static float downAt, choiceTill; static int chosenIn = -1;
        /// while the choice is open the numbers belong to the pets and not to the abilities; also in the very frame in which it closes
        public static bool Choosing { get { return choice || chosenIn == Time.frameCount || Jerry.Choosing /* JERRY: his orders use the numbers in the same way */; } }
        static void Shut() { if (choice) chosenIn = Time.frameCount; choice = false; }
        static void PetHand()
        {
            var p = Fight.P; if (p == null || p.c.id != Cls || !AnyPet || In.Robot) { choice = pressed = false; return; } if (Hud.Open || In.Chat || NetPlay.Typing || !Room(p)) { choice = pressed = false; }
            else
            {
                TryMoves(); if (PetKey(false)) { pressed = true; downAt = Time.unscaledTime; }
                if (pressed && Time.unscaledTime > downAt + .5f) { pressed = false; Shut(); if (PetOut >= 0) Call(-1); }
                else if (pressed && !PetKey(true)) { pressed = false; if (choice) Shut(); else { choice = true; choiceTill = Time.unscaledTime + ChoiceStays; Sfx.Play("tick"); } }
                if (choice) { for (int k = 0; k < Pets.Length; k++) if (PetOk(k) && In.Digit(k - 1)) { Shut(); if (PetOut == k) Heel(!heel); else Call(k); break; } if (choice && Time.unscaledTime > choiceTill) Shut(); }
            }
            Tend(); OwnWords();
        }
        static readonly Color[] Coat = { new Color(.55f, .52f, .85f), new Color(.95f, .32f, .50f), new Color(1, .35f, .30f), new Color(.58f, .83f, .42f), new Color(.56f, .72f, .98f) };
        // closed: one small sign with the pet who is out. Open: all of them in a row over the abilities, each with its number
        static void PetSigns()
        {
            var p = Fight.P; if (p == null || p.c.id != Cls || !AnyPet || In.Robot || !Menus.Mine || Hud.Open || MapView.Open || Menus.win != Win.None || Cam.Watch != null || Game.NoHud || Dev.NoText || p.peace && !p.drawn && PetOut < 0 && !choice) return; Menus.HudScale(); int o = PetOut; if (Menus.PutIn("petsign")) // HUD-LAY
            {
                float s = 48, X = Mx.W / 2 - 530 - s - 10, y = Mx.H - 88; if (o >= 0) Mx.Img("glow", X - 16, y - 16, s + 32, s + 32, Mx.Of(PetCoat(o), heel ? .35f : .8f)); Mx.Img("disc", X, y, s, s, o >= 0 ? Color.white : new Color(.7f, .75f, .82f, .9f));
                Mx.Sign(o >= 0 && heel ? "down" : "paw", X + 10, y + 10, s - 20, o >= 0 ? Mx.Lit(PetCoat(o)) : Mx.Soft); if (o >= 0) Mx.Bar(X + 2, y + s + 5, s - 4, 5, PetHealth(o), Mx.Mint); Mx.KeyCap(X - 5, y - 8, "R", 20); Menus.PutOut(); // HUD-LAY
            }
            if (choice && Menus.PutIn("petpick")) // HUD-LAY
            {
                int n = 0; for (int k = 0; k < Pets.Length; k++) if (PetOk(k)) n++; float w = 124, h = 128, g = 12, x = Mx.W / 2 - (n * w + (n - 1) * g) / 2, y = Mx.H - 350;
                for (int k = 0; k < Pets.Length; k++)
                {
                    if (!PetOk(k)) continue; bool here = o == k; float r = PetRests(k), s = 58, X = x + (w - s) / 2; Mx.Card(x, y, w, h, here ? new Color(.16f, .34f, .46f, .95f) : new Color(.09f, .19f, .28f, .92f)); if (here) Mx.Img("glow", X - 16, y, s + 32, s + 32, Mx.Of(PetCoat(k), .8f)); Mx.Img("disc", X, y + 16, s, s);
                    Mx.Sign("paw", X + 13, y + 29, s - 26, r > 0 ? new Color(.45f, .48f, .55f, .8f) : Mx.Lit(PetCoat(k))); if (r > 0) Mx.Ring(X, y + 15, s, s, Mathf.CeilToInt(r).ToString(), 22, Color.white, TextAnchor.MiddleCenter);
                    Mx.Text(x, y + 80, w, 26, here ? (heel ? "Go" : "Heel") : Pets[k].name, 17, here ? Mx.Mint : r > 0 ? Mx.Soft : Mx.Cream, TextAnchor.MiddleCenter, Mx.Bold); Mx.Bar(x + 16, y + 110, w - 32, 6, r > 0 ? 1 - r / Rest : PetHealth(k), r > 0 ? Mx.Faint : Mx.Mint); Mx.KeyCap(x + 6, y + 6, k.ToString(), 24); x += w + g;
                }
                Mx.Ring(Mx.W / 2 - 300, y + h + 6, 600, 24, o >= 0 ? "Press a number. Hold R to send " + Pets[o].name + " home" : "Press a number", 16, Mx.Cream, TextAnchor.MiddleCenter); Menus.PutOut(); // HUD-LAY
            }
            Mx.Click = false; Mx.A = 1; GUI.color = Color.white; GUI.matrix = Matrix4x4.identity;
        }
    }
}
