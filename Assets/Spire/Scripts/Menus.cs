// The new menus: one book with eight pages (hero, bag, skills, quests, map, collection, players, settings) and windows for the counters, the casino, the people and the climb.
// Everything sleeps behind Menus.On. Hud.Tick and Hud.Draw hand over to Menus.Tick(dt) and Menus.Draw() when it is set; nothing else of the game changes.
using System;
using System.Collections.Generic;
using UnityEngine;

namespace SpireTest
{
    public enum Win { None, Book, Shop, Bank, Clothes, Stable, House, Talk, Cards, Roulette, Cabinet, DayWheel, Main, Pause, Levels, Won, Fell, Pick, Emotes, Ask, Reward, Nest, Arrange, Duel }
    public enum Pg { Hero, Bag, Skills, Quests, Map, Book, People, Set }

    public static partial class Menus
    {
        public static bool On = true;           // the one switch. false: the game looks as it did
        // the choice of a hero belongs to the creator (Hud, PeopleStage); everything else is drawn here. Tests with a robot keep the old screen unless they ask for this one
        public static bool Force; public static bool Mine { get { return On && (!In.Robot || Force || Showing || NetPlay.Typing) && (Hud.Now != Panel.Pick || win == Win.Main || Stepped && Making != Step.Looks); } }
        public static bool Showing;             // a preview is on the screen: nothing is saved, nothing counts
        public static Win win; public static Pg page; public static int PageNo { get { return (int)win * 8 + (int)page; } }
        static float age, tabAge, sayT; static string say = ""; static readonly Queue<string> says = new Queue<string>(); static Vector2 lastMouse; static bool busy;
        static Hero P { get { return Game.I.hero; } } static string Id { get { return Game.I.hero.c.id; } } static float W { get { return Mx.W; } } static float H { get { return Mx.H; } } static float Cx { get { return Mx.W / 2; } }

        // ---- opening and closing ----
        // Panel.Pause of the old menus carries every window of ours, so that Hud.Open and Hud.Paused stay true to what is on the screen
        static void Carry(bool on) { busy = true; if (!Showing) Hud.Show(on ? Panel.Pause : Panel.None); busy = false; }
        public static void Open(Win w) { Suit.Try = null; bool same = win == w; win = w; if (!same) { age = 0; Clear(); } if (w != Win.Pick && w != Win.Levels && w != Win.Won && w != Win.Fell) Carry(w != Win.None); Post.Blur(w != Win.None && w != Win.Pick && w != Win.Emotes && w != Win.Nest && w != Win.Arrange && !Live && !Floating && !In.Robot); Sfx.Play(w == Win.None ? "tick" : "whoosh", .35f); }
        public static void Open(Pg p) { if (p == Pg.Map && Isle.I && !Showing) { Close(); MapView.Show(true, P.pos); return; } bool was = win == Win.Book; if (page != p || !was) { Clear(); tabAge = 0; } page = p; if (!was) Open(Win.Book); else { Post.Blur(!Live && !Floating && !In.Robot); Sfx.Play("tick", .5f); } }
        public static void Close() { if (MapView.Open) MapView.Show(false, Vector3.zero); if (Game.Now == Mode.Pick && !Showing) { win = Win.None; Open(Win.Main); return; } Open(Win.None); Bag.Save(); Quests.Save(); }
        static void Clear() { sel = -1; tab = top = 0; arm = 0; typing = null; Mx.Drop(); }
        static int sel = -1, tab, top; static float arm; static string typing; // what is chosen, which row of tabs, how far a list is scrolled, a second press that is asked for, the field one writes in

        // short news in the middle of the screen
        public static void Say(string s) { if (s == say && sayT > 0 || says.Contains(s)) return; if (sayT <= .3f) { say = s; sayT = 2.2f; } else says.Enqueue(s); }

        // hero pages leave the middle of the screen open; there the figure of the game itself is seen
        static bool Live { get { return win == Win.Book && page == Pg.Hero || win == Win.Clothes; } }
        // Called at the head of Cam.Tick: takes the camera while the figure is to be looked at. Says whether it did
        static float turn = .35f, turnV; static bool holding;
        public static bool Stand(Camera c)
        {
            if (!Mine || !Live || Game.I == null || P == null || !(Hud.Open || Showing)) { return false; }
            float h = 1.75f, a = P.a + turn, d = 4.1f; var to = new Vector3(Mathf.Sin(a), 0, Mathf.Cos(a)); c.fieldOfView = 34; var at = P.pos + Vector3.up * (h * .47f + P.height); c.transform.position = at + to * d + Vector3.up * .12f; c.transform.LookAt(at); return true;
        }

        // ---- every frame ----
        public static void Tick(float dt)
        { SpireTest.Set.Read();
            Mx.Feed(MKeys.Click, MKeys.Held, MKeys.Wheel); Hud.Keep(dt); age += dt; tabAge += dt; arm = Mathf.Max(0, arm - dt); if ((sayT -= dt) <= 0 && says.Count > 0) { say = says.Dequeue(); sayT = 2.2f; }
            for (int i = Bag.News.Count - 1; i >= 0; i--) { Bag.News[i].t += dt; if (Bag.News[i].t > 5) Bag.News.RemoveAt(i); }
            var m = MKeys.Mouse; if ((m - lastMouse).sqrMagnitude > 9) Mx.MouseMoved(); lastMouse = m; if (Game.I == null || P == null) return; Mx.Accent = P.col.a > 0 ? P.col : new Color(.3f, .56f, .9f);
            Bag.Tick(dt); if (Game.Now == Mode.City) Quests.Tick(dt, P.pos, true); else Quests.Tick(dt, P.pos, false); Play(dt); Follow();
            if (MapView.Open) { if (MKeys.Down(MKey.Back) || MKeys.Down(MKey.Map)) { MapView.Show(false, Vector3.zero); Hud.Show(Panel.None); } else if (!Hud.Open) Hud.Show(Panel.Pause); return; }
            if (Hud.Now == Panel.Test) { if (In.Down(Act.Pause) || In.Down(Act.Test)) Hud.Show(Panel.None); return; }
            if (typing != null) { if (MKeys.Down(MKey.Back) || MKeys.Down(MKey.Ok)) typing = null; return; }
            if (win != Win.None && win != Win.Nest && win != Win.Arrange) { if (MKeys.Down(MKey.Up)) Mx.Go(0, -1); if (MKeys.Down(MKey.Down)) Mx.Go(0, 1); if (MKeys.Down(MKey.Left)) Mx.Go(-1, 0); if (MKeys.Down(MKey.Right)) Mx.Go(1, 0); if (MKeys.Down(MKey.Ok) && Mx.Keys) Mx.Feed(true, false, 0); }
            if (Live && !Mx.Dragging) { if (holding && MKeys.Held) turnV = -In.Look.x * 3; else holding = false; turn += turnV * dt; turnV *= Mathf.Exp(-6 * dt); }
            if (In.Down(Act.Photo)) Photo.Take(null); if (In.Down(Act.Test) && (win == Win.None || win == Win.Pause)) { win = Win.None; Hud.Show(Panel.Test); return; }
            Figure_(); if (Asked()) return; if (win == Win.Pick && !Showing) { if (MKeys.Down(MKey.Back)) StepBack(); return; }
            if (win == Win.Arrange) { if (Keying()) return; if (MKeys.Down(MKey.Back) || MKeys.Down(MKey.Arrange) || MKeys.Down(MKey.Menu)) { hudHeld = ""; Close(); return; } if (MKeys.Down(MKey.Up)) Nudge(new Vector2(0, -3)); if (MKeys.Down(MKey.Down)) Nudge(new Vector2(0, 3)); if (MKeys.Down(MKey.Left)) Nudge(new Vector2(-3, 0)); if (MKeys.Down(MKey.Right)) Nudge(new Vector2(3, 0)); return; }
            if (MKeys.Down(MKey.Arrange) && (win == Win.None && !P.down || win == Win.Pause)) { if (Angler.On) Angler.Stop(); Open(Win.Arrange); return; }
            bool free = win == Win.None && !P.down; if (MKeys.Down(MKey.Back) || MKeys.Down(MKey.Menu)) { bool tabKey = !MKeys.Down(MKey.Back); if (win == Win.None) { if (tabKey) Open(page == Pg.Map ? Pg.Hero : page); else Open(Win.Pause); } else if (CanClose()) Close(); return; }
            if (free && MKeys.Down(MKey.Book)) { Acts.Stop(); Steed.Key(); return; }
            if (free || win == Win.Book || win == Win.Emotes) { var all = new[] { MKey.Hero, MKey.Bag, MKey.Skills, MKey.Quests, MKey.Map, MKey.Book, MKey.People, MKey.Set }; for (int i = 0; i < 8; i++) if (MKeys.Down(all[i])) { if (win == Win.Book && (int)page == i) Close(); else Open((Pg)i); return; } }
            if (win == Win.Book) { if (MKeys.Down(MKey.Prev)) Open((Pg)(((int)page + 7) % 8)); else if (MKeys.Down(MKey.Next)) Open((Pg)(((int)page + 1) % 8)); if (page == Pg.Skills && sel >= 0) for (int i = 0; i < 10; i++) if (In.Down(Act.S1 + i)) { P.Bind(i, sel); Game.I.Save(); Sfx.Play("tick"); } if (win == Win.Book && page == Pg.Skills && sel >= 0) for (int i = 0; i < Boxes.N; i++) if (Boxes.Down(i)) { Boxes.Fill(P, i, sel); Sfx.Play("tick"); } }
            if (win == Win.Pick) { if (MKeys.Down(MKey.Prev)) Hud.Tab = (Hud.Tab + 4) % 5; else if (MKeys.Down(MKey.Next)) Hud.Tab = (Hud.Tab + 1) % 5; }
            if (win == Win.Talk && MKeys.Down(MKey.Use) && age > .3f) { if (SayNext()) return; if (fresh != "") { Quests.Accept(fresh); Say("Written down in your journal"); fresh = ""; } else Close(); return; }
            if (MKeys.Down(MKey.Emote) && (free && Game.Now == Mode.City || win == Win.Emotes)) { if (win == Win.Emotes) Close(); else Open(Win.Emotes); }
            // as in the browser game: B is the bag as well while nobody fights, P stops a fight and looks at oneself in peace, H takes the weapon out or puts it away, Ctrl lets the mouse go, the full stop or Caps strolls
            if (free && HouseKey()) return; // in a house of one's own, or one for sale (MenusHouse.cs)
            if ((free || win == Win.Book) && P.peace && MKeys.Down(MKey.BagToo) && !Boxes.Uses(MKeys.K[(int)MKey.BagToo]) && !(win == Win.Book && page == Pg.Skills && sel >= 0)) { if (win == Win.Book && page == Pg.Bag) Close(); else Open(Pg.Bag); return; }
            if (MKeys.Down(MKey.Self)) { if (win == Win.Pause || win == Win.Book && page == Pg.Hero) { Close(); return; } if (free) { if (P.peace) Open(Pg.Hero); else Open(Win.Pause); return; } }
            if (free && !Steed.Riding && !P.Striking && !P.Dashing && MKeys.Down(MKey.Weapon)) { if (P.peace) { P.drawn = !P.drawn; if (P.drawn) Wild.Fought = Fight.T; Sfx.Play(P.drawn ? "metal" : "whoosh", .4f); } else if (Wild.On) { P.drawn = false; P.peace = true; Wild.Fought = -99; Fight.Lock = null; Sfx.Play("whoosh", .4f); } }
            if (free && MKeys.Down(MKey.Pointer) && !In.Robot) { In.Loose = !In.Loose; Cursor.lockState = In.Loose ? CursorLockMode.None : CursorLockMode.Locked; Cursor.visible = In.Loose; }
            if (free && (MKeys.Down(MKey.Walk) || MKeys.Down(MKey.Walk2))) { Hero.Stroll = !Hero.Stroll; Say(Hero.Stroll ? "Walking" : "Running"); }
            if (free && (MKeys.Down(MKey.Chat) || MKeys.Down(MKey.Talk)) && Game.Now == Mode.City && NetPlay.Live == null) { Open(Pg.People); tab = 3; } if (free && MKeys.Down(MKey.Eat)) { var k = Bag.Quick; if (k != null) Bag.Use(k); else Say("Nothing to eat or drink in your bag"); }
            if (MKeys.Down(MKey.Mute) && free) { Set.Mute = !Set.Mute; Set.Apply(); Say(Set.Mute ? "Sound off" : "Sound on"); }
        }
        static bool CanClose() { if (win == Win.Pick || win == Win.Won || win == Win.Fell || win == Win.Main || win == Win.Duel && SpireTest.Duel.On) return false; if (Playing) { Say("Finish the hand first"); return false; } return true; }
        // the old panels tell where the game stands: the climb, the creator, a fall. Ours are shown in their place
        static void Follow()
        {
            if (busy || Showing) return; switch (Hud.Now) { case Panel.None: if (win != Win.None) { win = Win.None; Post.Blur(false); } break; case Panel.Pick: if (win != Win.Main && win != Win.Pick) { win = Win.Pick; age = 0; Clear(); } break; case Panel.Levels: if (win != Win.Levels) { win = Win.Levels; age = 0; Clear(); sel = Game.I.Best - 1; } break; case Panel.Won: if (win != Win.Won) { win = Win.Won; age = 0; } break; case Panel.Fell: if (win != Win.Fell) { win = Win.Fell; age = 0; } break; case Panel.Talents: Open(Pg.Skills); break; case Panel.Pause: if (win == Win.None && !MapView.Open) { win = Win.Pause; age = 0; } break; }
        }

        // ---- the picture ----
        public static void Draw()
        {
            if (Game.I == null || Game.I.hero == null) return; var e = Event.current; if (e.type == EventType.KeyDown && typing != null) { Type(e); return; }
            if (MapView.Open) { MapView.Draw(P.pos, P.a); if (e.type != EventType.Repaint) return; Mx.Begin(); Tabs(28, true); Mx.End(); return; }
            if (e.type != EventType.Repaint) return; Mx.Begin(); Mx.TextSize = Set.Text;
            bool full = win != Win.None && win != Win.Emotes; if (!full && Hud.Now != Panel.Test && !Dev.NoText) Playing_(); Hud.Extra(full); if (!full) QuietLevel.Draw();
            float a = Mathf.Clamp01(age * 6); Mx.A = a; switch (win)
            {
                case Win.Book: Book(); break; case Win.Shop: Shop(); break; case Win.Bank: Bank(); break; case Win.Clothes: Clothes(); break; case Win.Stable: Stable(); break; case Win.House: House(); break; case Win.Talk: Talk(); break; case Win.Cards: Cards(); break; case Win.Roulette: Roulette(); break; case Win.Cabinet: Cabinet(); break; case Win.DayWheel: DayWheel(); break;
                case Win.Main: MainMenu(); break; case Win.Pause: PauseMenu(); break; case Win.Levels: Levels(); break; case Win.Won: Won(); break; case Win.Fell: Fell(); break; case Win.Pick: if (Showing) Pick(); else Roster(); break; case Win.Emotes: Emotes(); break; case Win.Reward: Reward(); break; case Win.Nest: SpireTest.Nest.Gui(); break; case Win.Arrange: Arrange_(); break; case Win.Duel: Duel_(); break;
            }
            Mx.A = 1; Mx.Dim = false; if (win != Win.Reward && prize != null && win == Win.None) Reward(); Ask(); News(); Mx.End();
        }
        // a field one can write in: letters come from the event, so it works with both input systems
        static string field = ""; static int most = 18; static void Type(Event e) { if (e.control && e.keyCode == KeyCode.V) { foreach (char c in GUIUtility.systemCopyBuffer ?? "") if (c >= ' ' && c != 127 && field.Length < most) field += c; e.Use(); return; } if (e.control) return; if (e.keyCode == KeyCode.Backspace) { if (field.Length > 0) field = field.Substring(0, field.Length - 1); } else if (e.character >= ' ' && field.Length < most && e.character != 127) field += e.character; e.Use(); }
        static void Field(string id, float x, float y, float w, ref string s, int max, string hint, bool paper = false, bool hide = false) { bool on = typing == id, o = Mx.Point(x, y, w, 46); if (on) s = field; Mx.Card(x, y, w, 46, paper ? new Color(1, .97f, .89f, .9f) : new Color(.05f, .11f, .18f, .9f)); Mx.CardRim(x, y, w, 46, on ? Mx.Gold : Mx.Of(paper ? Mx.InkGold : Mx.Faint, o ? .9f : .5f)); bool none = s == ""; Mx.Text(x + 16, y, w - 32, 46, none && !on ? hint : (hide ? new string('*', s.Length) : s) + (on && Mx.Pulse(8) > .5f ? "|" : ""), 21, none && !on ? paper ? Mx.InkSoft : Mx.Faint : paper ? Mx.Ink : Mx.Cream, TextAnchor.MiddleLeft); if (Mx.Hit(x, y, w, 46)) { typing = id; field = s; most = max; } else if (on && Mx.Click && !Mx.Over(x, y, w, 46)) typing = null; }

        // ---- the book: a head with eight medals, a page, and the keys at the foot ----
        static readonly string[] TabName = { "Hero", "Bag", "Skills", "Quests", "Map", "Collection", "Players", "Settings" }, TabSign = { "hero", "bag", "skills", "quest", "map", "book", "people", "gear" };
        static void Backdrop(bool open) { if (open) { Side(0, 610, false); Side(W - 700, 700, true); Mx.Box(0, 0, W, 116, new Color(.05f, .11f, .19f, .84f)); Mx.Box(0, H - 54, W, 54, new Color(.05f, .11f, .19f, .84f)); } else { Mx.Wash(.90f); Mx.Img("clouds", 0, H - W * .1875f + 30, W, W * .1875f, new Color(.62f, .78f, 1, .16f)); } }
        static void Side(float x, float w, bool right) { Mx.Pic(Hud.Fader, right ? x : x + w, 0, right ? w : -w, H, new Color(.05f, .11f, .19f, .92f)); }
        static void Head(string s, string sub, string sign) { float x = 52; Mx.Img("disc", x, 16, 84, 84); Mx.Sign(sign, x + 20, 36, 44, Mx.Lit(Mx.Accent)); Mx.Head(x + 102, 20, 300, s, 36, Mx.Cream); Mx.Text(x + 104, 68, 300, 26, sub, 18, Mx.Soft); }
        static void Tabs(float y, bool map = false)
        {
            float gap = 112, x0 = Cx - 3.5f * gap; if (map) { Mx.Nine("shadow", x0 - 90, -30, 7 * gap + 180, 170, 96, 48, Color.white); }
            for (int i = 0; i < 8; i++)
            {
                bool on = map ? i == 4 : (int)page == i; float x = x0 + i * gap; bool o = Mx.Point(x - 44, 8, 88, 100); float e = Mx.Ease(x, 1, o), q = Mx.Ease(x, 2, on), r = 26 + 6 * q + 3 * e, cy = 44; if (on) Mx.Img("glow", x - 74, cy - 74, 148, 148, Mx.Of(Mx.Lit(Mx.Accent), .55f)); Mx.Img("disc", x - r, cy - r, r * 2, r * 2); if (q > 0) Mx.Img("discfill", x - r * .84f, cy - r * .84f, r * 1.68f, r * 1.68f, Mx.Of(Mx.Warm(Mx.Accent), q)); Mx.Sign(TabSign[i], x - r * .52f, cy - r * .52f, r * 1.04f, Color.Lerp(Mx.Soft, Color.white, Mathf.Max(e, q))); Mx.Text(x - 54, 80, 108, 26, TabName[i], 17, on ? Mx.Gold : Color.Lerp(Mx.Soft, Mx.Cream, e), TextAnchor.MiddleCenter, on ? Mx.Bold : null);
                int n = i == 0 ? Bag.Free : i == 2 ? P.Points : i == 3 ? Decide : 0; if (n > 0) { Mx.Img("pip", x + 14, 8, 30, 30, new Color(.86f, .32f, .25f)); Mx.Num(x + 14, 8, 30, 29, n > 99 ? "99" : n.ToString(), 14, Color.white); }
                if (Mx.Hit(x - 44, 8, 88, 100)) { if (map) MapView.Show(false, Vector3.zero); int j = i; if (map) { Hud.Show(Panel.None); win = Win.None; } Open((Pg)j); }
            }
        }
        static int Decide { get { int n = 0; foreach (var id in Quests.Running) if (Quests.Get(id).on == 2) n++; return n; } }
        static void Purse(float y = 34) { var s = Bag.Me.m.ToString("N0", System.Globalization.CultureInfo.InvariantCulture); float w = Mx.Wide(s, 24, Mx.Bold) + 74, x = W - 130 - w; Mx.Nine("btn", x, y, w, 48, 80, 17, new Color(.10f, .20f, .30f), 50, 21); Mx.Nine("btnrim", x, y, w, 48, 80, 17, Mx.Of(Color.white, .8f), 50, 21); Mx.Coin(x + w / 2, y, 48, s, 24, Mx.Gold, TextAnchor.MiddleCenter); if (Mx.Mini(W - 112, y - 2, 52, "cross")) Close(); }
        static void Book()
        {
            if (Floating) { SkillWindow(); return; } if (SkillsOpen) petView = false;
            Backdrop(Live); float k = Mathf.Clamp01(tabAge * 5); k = 1 - (1 - k) * (1 - k); bool slim = W < 1740; Head(slim ? "" : TabName[(int)page], slim ? "" : Name + ", level " + P.level + " " + P.c.name, TabSign[(int)page]); Tabs(0); Purse(); Mx.Img("rule", Cx - 512, 104, 1024, 40, Mx.Of(Mx.Gold, .85f)); Mx.A *= k; Frame(140 + (1 - k) * 18, H - 72);
            switch (page) { case Pg.Hero: HeroPage(); break; case Pg.Bag: BagPage(); break; case Pg.Skills: SkillPage(); WindowButton(); break; case Pg.Quests: QuestPage(); break; case Pg.Map: MapPage(); break; case Pg.Book: Collection(); break; case Pg.People: People(); break; case Pg.Set: Settings(); break; }
        }
        // the room a page has: L R left and right, T B top and bottom
        static float L, R, T, B; static void Frame(float t, float b) { float w = Mathf.Min(W - 104, 1780); L = Cx - w / 2; R = Cx + w / 2; T = t; B = b; }
        static void Foot(params string[] s) { if (Set.Hints) Mx.Hints(Cx, H - 46, s); }
        public static string Name { get { var n = Bag.Me.name; return string.IsNullOrEmpty(n) ? P.c.name : n; } }
        // a window over the counter or the table: name, a line below it, and the purse
        static void Counter(string s, string sub, string sign) { Backdrop(Live); Mx.Img("disc", 52, 16, 84, 84); Mx.Sign(sign, 72, 36, 44, Mx.Lit(Mx.Accent)); Mx.Head(156, 18, W - 620, s, 38, Mx.Cream); Mx.Text(158, 68, W - 620, 26, sub, 19, Mx.Soft); Purse(); Mx.Img("tail", 156, 104, 620, 24, Mx.Of(Mx.Gold, .8f)); Frame(140 + (1 - Mathf.Clamp01(age * 5)) * 18, H - 72); }
        // when a list is longer than its window: wheel and bar. Says from which row on to draw
        static int Scroll(float x, float y, float w, float h, int rows, int all) { int far = Mathf.Max(0, all - rows); float q = Mx.Wheel(x, y, w, h); if (q != 0) top -= (int)Mathf.Sign(q); top = Mathf.Clamp(top, 0, far); Mx.Bar_(x + w - 6, y, h, top, rows, all); return top; }
        static bool Again(string what) { if (arm > 0) { arm = 0; return true; } arm = 3; return false; } static string Sure(string s) { return arm > 0 ? "Press again" : s; }

        // ---- the news at the edge, and one line in the middle ----
        static void News()
        {
            float y = H * .40f, x = W - 40; if ((win == Win.None || win == Win.Talk || win == Win.Emotes || win == Win.Arrange) && Bag.News.Count > 0 && Put("news")) { var back = Mx.A; for (int i = 0; i < Bag.News.Count; i++)
                {
                    var g = Bag.News[i]; float a = Mathf.Clamp01((5 - g.t) * 2), k = 1 - Mathf.Clamp01(g.t * 5); bool pic = g.pic != null || g.code != 0; float w = Mathf.Min(420, Mx.Wide(g.s, 20, Mx.Bold) + (pic ? 96 : 52)), X = x - w + k * 60, Y = y + i * 62; Mx.A = back * a * (1 - k); Mx.Card(X, Y, w, 54, new Color(.07f, .15f, .24f, .88f)); Mx.Box(X, Y + 10, 4, 34, Gear.RareC[g.rare], 2); if (g.pic != null) Mx.Item(g.pic, X + 12, Y + 3, 48); else if (g.code != 0) Mx.Piece(Bag.Class, g.code, X + 12, Y + 3, 48); Mx.Text(X + (pic ? 70 : 24), Y, w - (pic ? 82 : 36), 54, g.s, 20, g.rare > 0 ? Gear.RareC[g.rare] : Mx.Cream, TextAnchor.MiddleLeft, Mx.Bold); Mx.A = 1;
                } Off(); }
            if (sayT > 0 && say != "") { float a = Mathf.Clamp01(sayT * 3) * Mathf.Clamp01((2.2f - sayT) * 6), w = Mx.Wide(say, 25, Mx.Bold) + 130, Y = win == Win.None ? H * .19f : H - 148; Mx.A = a; Mx.Nine("plaque", Cx - w / 2, Y, w, 60, 60, 28, Color.white, 50, 24); Mx.Text(Cx - w / 2 + 30, Y - 1, w - 60, 60, say, 25, Mx.Cream, TextAnchor.MiddleCenter, Mx.Bold); Mx.A = 1; }
        }
    }
}
