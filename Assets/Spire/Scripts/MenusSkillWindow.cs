// The skills as a window that lies over the game: moved by its head, made larger and smaller, and every ability in it can be dragged onto an ability box of the screen. The Warlock's pets have a page in it. By Jerry Jr, for Owen.
// The page inside is the same as in the book (MenusHero.cs, OtherWays.cs, and in the editor DevTree.cs): it is drawn on a sheet of its own (Mx.Enter), so nothing had to be laid out twice.
using System;
using System.Collections.Generic;
using UnityEngine;

namespace SpireTest
{
    public static partial class Mx
    {
        // a sheet of its own size, laid somewhere on the screen. Shift() works inside of it, but it cannot lie in another one
        static float outS, outW, outH, outA; static Vector2 outM; static Matrix4x4 outX; static bool inside;
        public static void Enter(Vector2 at, float s, float w, float h) { if (inside) return; inside = true; outS = Scale; outW = W; outH = H; outA = A; outM = Mouse; outX = GUI.matrix; var p = new Vector2(Mathf.Round(at.x * Scale), Mathf.Round(at.y * Scale)); Mouse = (Mouse - p / Scale) / s; Scale *= s; W = w; H = h; GUI.matrix = Matrix4x4.TRS(new Vector3(p.x, p.y, 0), Quaternion.identity, new Vector3(Scale, Scale, 1)); }
        public static void Leave() { if (!inside) return; inside = false; Scale = outS; W = outW; H = outH; A = outA; Mouse = outM; GUI.matrix = outX; }
    }

    public static partial class Menus
    {
        // the sheet: as wide and high as a page of the book needs it. Of it one sees SeeX..., the head of the window over the page
        const float SheetW = 1780, SheetH = 1080, SeeX = 26, SeeY = 78, SeeW = SheetW - 52, SeeH = SheetH - 78; const string WinMem = "spire.skills.window";
        static bool winRead, winOn = true, winHeld; static Vector2 winAt = new Vector2(-1, -1), winGrab; static float winS = .70f; static bool petView;
        static bool SkillsOpen { get { return win == Win.Book && page == Pg.Skills; } }
        /// the skills are open as a window and not as a page of the book
        static bool Floating { get { if (!winRead) { winRead = true; var q = PlayerPrefs.GetString(WinMem, "").Split('|'); float a, b, c; var I = System.Globalization.CultureInfo.InvariantCulture; if (q.Length == 4 && float.TryParse(q[1], System.Globalization.NumberStyles.Float, I, out a) && float.TryParse(q[2], System.Globalization.NumberStyles.Float, I, out b) && float.TryParse(q[3], System.Globalization.NumberStyles.Float, I, out c)) { winOn = q[0] == "1"; winAt = new Vector2(a, b); winS = Mathf.Clamp(c, .5f, 1); } } return SkillsOpen && winOn && !Showing && !In.Robot; } }
        static void WinKeep() { PlayerPrefs.SetString(WinMem, string.Format(System.Globalization.CultureInfo.InvariantCulture, "{0}|{1:0}|{2:0}|{3:0.00}", winOn ? 1 : 0, winAt.x, winAt.y, winS)); PlayerPrefs.Save(); }
        static Vector2 WinOff { get { return winAt - new Vector2(SeeX, SeeY) * winS; } }
        static void WinEnter() { if (Floating) Mx.Enter(WinOff, winS, SheetW, SheetH); }
        // a place on the screen as the sheet sees it, for whoever looks at the mouse himself (DevTree.cs)
        static Vector2 OnSheet(Vector2 m) { return Floating ? (m - WinOff) / winS : m; }

        // ---- something in the hand ----
        static string carry = ""; static bool carrying; static Vector2 carryFrom; static Action carryElse; static readonly List<KeyValuePair<int, Rect>> dropOn = new List<KeyValuePair<int, Rect>>();
        /// called where an ability is drawn, before its click is looked at: from there it can be dragged away. instead: what a plain click there does, once the button is let go
        static void Grab(float x, float y, float w, float h, string move, Action instead = null) { if (!Floating || !Mx.Click || Mx.Dim || Mx.Keys || !Mx.Over(x, y, w, h)) { return; } carry = move; carryFrom = MKeys.Mouse; carrying = false; carryElse = instead; }
        static Texture2D MovePic(string m)
        {
            if (m.StartsWith("pet:")) return null;
#if UNITY_EDITOR
            return DevTree.Pic(m);
#else
            int k = Array.FindIndex(P.c.skills, s => s.move == m); return k < 0 ? null : WarlockWays.PetPic(m) ?? (P.path == 0 ? Mx.Skill(Game.I.classI, k) : null);
#endif
        }
        static int PetNo(string m) { int k; return m.Length > 4 && m[0] == 'p' && m[3] == ':' /* HUD-LAY: most are none, and that is seen at once */ && m.StartsWith("pet:", StringComparison.Ordinal) && int.TryParse(m.Substring(4), out k) && k >= 0 && k < WarlockWays.Pets.Length ? k : -1; }
        static void Drop(int box, string m)
        {
            string key = Boxes.Name(box < 10 ? box : Boxes.First + box - 10); int pet = PetNo(m); if (pet >= 0) { if (box < 10) { Say("A pet needs an added box. U, then Add an ability box"); return; } Boxes.Fill(P, box - 10, m); Say(WarlockWays.Pets[pet].name + " is on " + key); Sfx.Play("tick"); return; }
            int k = Array.FindIndex(P.c.skills, s => s.move == m); bool mine = k >= 0 && k < P.own.Length && P.own[k] >= 0; string n = k >= 0 ? P.c.skills[k].name : m;
#if UNITY_EDITOR
            if (DevTree.Playing || OtherTree || k < 0)
            {
                if (DevTree.Skill(m) == null) { Say("Not made yet"); return; } if (DevTree.One && (DevTree.Tree == null || DevTree.Tree.Rank(m) < 1)) { Say("Learn it first"); return; } n = DevTree.Skill(m).name;
                if (box < 10 && Combat.For(P)) Combat.Put(P, box, m); else if (box < 10) DevTree.Put(box, m); else { if (!DevTree.Playing) for (int i = 0; i < 10; i++) if (DevTree.On(i) != "") { DevTree.Put(i, DevTree.On(i)); break; } Boxes.Fill(P, box - 10, m); } Say(n + " is on " + key); Sfx.Play("tick"); return;
            }
#endif
            if (!mine) { Say("Learn it first"); return; } if (DoubleJump.Is(P.c.skills[k])) { Say("Needs no key: jump again in the air"); return; } if (box < 10 && Combat.For(P)) Combat.Put(P, box, m); else if (box < 10) { P.Bind(box, k); Game.I.Save(); } else Boxes.Fill(P, box - 10, m); Say(n + " is on " + key); Sfx.Play("tick");
        }
        // the picture under the mouse, drawn last of all
        static void CarryDraw()
        {
            if (!Floating || !carrying) return; var m = Mx.Mouse; Mx.A = .95f; int pet = PetNo(carry); var t = MovePic(carry); if (pet >= 0) { Mx.Img("disc", m.x - 36, m.y - 36, 72, 72); Mx.Sign("paw", m.x - 18, m.y - 18, 36, Mx.Gold); } else if (t != null) Mx.Pic(t, m.x - 34, m.y - 34, 68, 68, Color.white, 10); else { int w = Array.FindIndex(P.c.skills, s => s.move == carry); if (w >= 0) SkillPic(P, Game.I.classI, w, m.x - 34, m.y - 34, 68, 68, Color.white, 10); } Mx.CardRim(m.x - 37, m.y - 37, 74, 74, Mx.Gold); Mx.A = 1;
        }

        static void SkillWindow()
        {
            float a = Mx.A; Playing_(); dropOn.Clear(); float hs = HudS; // HUD-LAY
            // the boxes one can drop something on, in measures of the whole screen
            if (hs != 1) Mx.Size(hs); foreach (var q in KeyBoxes()) if (q.Key < 10 || q.Key >= Boxes.First) { var r = q.Value; dropOn.Add(new KeyValuePair<int, Rect>(q.Key < 10 ? q.Key : q.Key - Boxes.First + 10, new Rect(r.x * hs, r.y * hs, r.width * hs, r.height * hs))); } if (hs != 1) Mx.Size(1 / hs);
            float w = SeeW * winS, h = SeeH * winS; if (winAt.x < 0 && winAt.y < 0) winAt = new Vector2((W - w) / 2, Mathf.Max(12, (H - 170 - h) / 2)); winAt.x = Mathf.Clamp(winAt.x, 160 - w, W - 160); winAt.y = Mathf.Clamp(winAt.y, 4, H - 60);
            // what is in the hand
            if (carry != "")
            {
                if (!carrying && MKeys.Held && (MKeys.Mouse - carryFrom).sqrMagnitude > 100 * Mx.Scale * Mx.Scale) { carrying = true; carryElse = null; Sfx.Play("tick", .4f); }
                bool over = Mx.Over(winAt.x, winAt.y, w, h); int at = -1; if (carrying && !over) foreach (var q in dropOn) if (Mx.Over(q.Value.x, q.Value.y, q.Value.width, q.Value.height)) at = q.Key;
                if (carrying) foreach (var q in dropOn) { var r = q.Value; Mx.Box(r.x, r.y, r.width, r.height, Mx.Of(Mx.Gold, q.Key == at ? .35f : .08f), 8); Mx.Edge(r.x, r.y, r.width, r.height, Mx.Of(Mx.Gold, q.Key == at ? 1 : .5f), q.Key == at ? 3 : 1.5f, 8); }
                if (!MKeys.Held) { string m = carry; bool was = carrying; var e = carryElse; carry = ""; carrying = false; carryElse = null; if (was) { if (at >= 0) Drop(at, m); } else if (e != null) e(); }
            }
            // moving the window
            if (winHeld) { if (MKeys.Held) winAt = Mx.Mouse - winGrab; else { winHeld = false; WinKeep(); } }
            var free = Mx.Mouse; Mx.A = a; WinEnter();
            Mx.Nine("shadow", SeeX - 40, SeeY - 34, SeeW + 80, SeeH + 78, 96, 60, Mx.Of(Color.white, .9f)); Mx.Box(SeeX, SeeY, SeeW, SeeH, new Color(.045f, .10f, .165f, .985f), 26); Mx.CardRim(SeeX, SeeY, SeeW, SeeH, Mx.Of(Mx.Gold, .55f)); Mx.Box(SeeX + 4, SeeY + 4, SeeW - 8, 54, new Color(.09f, .19f, .28f, 1), 20);
            float x = SeeX + 22, y = SeeY + 8, r_ = SeeX + SeeW - 16; Mx.Sign("skills", x, y + 6, 34, Mx.Lit(Mx.Accent)); Mx.Head(x + 48, y + 3, 200, "Skills", 30, Mx.Cream); bool pets = P.c.id == WarlockWays.Cls; if (!pets) petView = false;
            if (pets) { if (Mx.Btn(x + 210, y + 2, 170, 42, "Abilities", !petView, true, 20)) petView = false; if (Mx.Btn(x + 390, y + 2, 130, 42, "Pets", petView, true, 20)) petView = true; }
            Mx.Text(x + (pets ? 540 : 210), y + 2, 720, 42, "Drag an ability onto a box of your screen. Drag this bar to move the window", 18, Mx.Soft, TextAnchor.MiddleLeft);
            if (Mx.Mini(r_ - 44, y + 1, 42, "cross")) { Mx.Leave(); Close(); return; } if (Mx.Btn(r_ - 200, y + 2, 142, 42, "Full page", false, true, 18)) { winOn = false; WinKeep(); Mx.Leave(); return; }
            float to = winS; if (Mx.Btn(r_ - 264, y + 2, 54, 42, "+", false, winS < .99f, 24)) to += .05f; if (Mx.Btn(r_ - 326, y + 2, 54, 42, "-", false, winS > .51f, 24)) to -= .05f;
            if (Mx.Click && Mx.Over(SeeX, SeeY, SeeW, 58)) { Mx.TakeClick(); winHeld = true; winGrab = free - winAt; }
            Frame(148, SheetH - 72); if (petView) PetsPage(); else { EvolveUnder(false); SkillPage(); EvolveOver(false); } /* EVOLVE */ Mx.Leave(); if (Mx.Click) Mx.TakeClick(); if (to != winS) { winS = Mathf.Clamp(Mathf.Round(to * 20) / 20, .5f, 1); WinKeep(); } CarryDraw();
        }
        // from the page of the book back to the window
        static void WindowButton() { if (Mx.Btn(R - 190, T - 44, 190, 38, "As a window", false, true, 17)) { winOn = true; WinKeep(); } }

        // ---- the pets ----
        static readonly string[] PetWhat = { "Damage. Small and quick, and it keeps biting whatever is near you.", "Damage. Bites fast and darts at whoever keeps away.", "A bit of both. A tall demon with an axe: slow, hard blows. Holds one enemy and takes an eighth of what is meant for you.", "Tank. A broken giant. Holds up to three enemies on himself and takes a fifth of what is meant for you. Beaten, he falls to pieces and gathers himself again.", "Damage. A phantom that strikes with light." };
        static void PetsPage()
        {
            Mx.Plate(L, T, R - L, B - T); int n = WarlockWays.Pets.Length - 1; float X = L + 40, ww = R - L - 80, g = 18, w = (ww - (n - 1) * g) / n, y = T + 96, h = B - y - 40; Mx.Head(X, T + 22, 700, "Your pets", 30, Mx.Cream); Mx.Text(X, T + 60, ww, 28, "R opens the choice while you play, then the number calls one. A pet can also be dragged onto a box you have added.", 18, Mx.Soft, TextAnchor.MiddleLeft); int o = WarlockWays.PetOut;
            for (int k = 1; k <= n; k++)
            {
                var K = WarlockWays.Pets[k]; float x = X + (k - 1) * (w + g), cx = x + w / 2, r = WarlockWays.PetRests(k); bool ok = WarlockWays.PetOk(k), here = o == k; Mx.Card(x, y, w, h, here ? new Color(.14f, .30f, .40f, .96f) : new Color(.08f, .17f, .25f, .96f)); if (here) Mx.CardRim(x, y, w, h, Mx.Gold); Mx.KeyCap(x + 16, y + 16, "R", 28); Mx.KeyCap(x + 22 + Mx.CapW("R"), y + 16, k.ToString(), 28);
                if (ok) Mx.Img("glow", cx - 100, y + 30, 200, 200, Mx.Of(WarlockWays.PetCoat(k), .55f)); Mx.Img("disc", cx - 60, y + 70, 120, 120); Mx.Sign("paw", cx - 32, y + 98, 64, ok ? Mx.Lit(WarlockWays.PetCoat(k)) : Mx.Faint); if (ok) Grab(cx - 66, y + 64, 132, 132, "pet:" + k);
                Mx.Head(x, y + 206, w, K.name, 27, here ? Mx.Gold : ok ? Mx.Cream : Mx.Faint, TextAnchor.UpperCenter); Mx.Text(x + 20, y + 250, w - 40, h - 400, k == 1 && K.name == "Cinder" ? "Damage. A fire caster who keeps her distance and throws purple flames." : PetWhat[Mathf.Min(k, PetWhat.Length - 1)], 19, Mx.Soft, TextAnchor.UpperCenter, null, true);
                if (!ok && ClassQuests.PetsOn) Mx.Text(x + 14, y + h - 176, w - 28, 66, ClassQuests.PetSay(k), 18, Mx.Soft, TextAnchor.MiddleCenter, Mx.Bold, true); else Mx.Text(x, y + h - 136, w, 26, !ok ? "Not in the game yet" : r > 0 ? "Rests for " + Mathf.CeilToInt(r) + " s" : "Health " + Mathf.RoundToInt(WarlockWays.PetHealth(k) * 100) + "%", 18, r > 0 ? Mx.Rose : Mx.Cream, TextAnchor.MiddleCenter, Mx.Bold); Mx.Bar(x + 30, y + h - 102, w - 60, 9, !ok ? 0 : WarlockWays.PetHealth(k), Mx.Mint); if (Mx.Btn(x + 30, y + h - 74, w - 60, 48, here ? "Send home" : "Call", !here, ok, 20)) WarlockWays.Call(here ? -1 : k);
            }
        }
    }
}
