// What stands on the screen just now, and how large it is: told to HudPlan once in every picture, which says where each part goes (HudPlan.cs). And the parts that used to be drawn on their own somewhere else:
// the marks of food and brew, the level of the Spire, short news and notes, the lines at the foot (server, frame rate), the chat. They all keep the size of the HUD now and know of each other. By Iris.
using System;
using System.Collections.Generic;
using UnityEngine;

namespace SpireTest
{
    public static partial class Menus
    {
        // ---- the size, and a place for drawings from elsewhere ----
        /// how large the HUD is drawn: what is chosen in the settings, as far as the screen is wide enough
        public static float HudS { get { return HudPlan.Size(SpireTest.Set.Hud / 100, Screen.width / Mathf.Min(Screen.height / 1080f, Screen.width / 1500f)); } }
        /// the brushes at the size of the HUD, for whoever draws outside of Menus.Draw. The matrix is the caller's to give back
        public static void HudScale() { Mx.Begin(); float s = HudS; if (s != 1) Mx.Size(s); }
        public static bool PutIn(string id) { return Game.I != null && Game.I.hero != null && Put(id); }
        public static void PutOut() { Off(); }

        // ---- the parts that are not in the list of the arranger yet ----
        static readonly PartH[] HudMore = {
            new PartH("buffs", "Food and brews at work", false, () => new Rect(28, 146, 174, 54)), new PartH("floor", "Level of the Spire", false, () => new Rect(26, 146, 280, 72)), new PartH("petsign", "Sign of your pet", true, () => new Rect(Cx - 593, H - 96, 58, 66)), new PartH("petpick", "Choice of pets", false, () => new Rect(Cx - 266, H - 350, 532, 158)),
            new PartH("server", "Server", false, () => new Rect(34, H - 28, 560, 24)), new PartH("frame", "Frame rate", false, () => new Rect(W - 284, H - 28, 270, 24)), new PartH("tests", "Bebo is testing", false, () => new Rect(Cx - 310, 104, 620, 26)), new PartH("note", "Notes", false, () => new Rect(Cx - 370, H * .19f, 740, 66)), new PartH("say", "Short news", false, () => new Rect(Cx - 250, H * .19f, 500, 60)),
            new PartH("reward", "Quest done, level gained", false, () => new Rect(Cx - 430, H * .25f - 86, 860, 290)), new PartH("craft", "Gathering", false, () => new Rect(Cx - 180, H * .66f - 8, 360, 66)), new PartH("prompt", "What E does here", false, () => new Rect(Cx - 211, H * .72f - 3, 422, 72)), new PartH("house", "Your house", false, () => new Rect(40, H * .44f, 340, 182)), new PartH("chat", "Chat", false, () => new Rect(28, H - 309, 646, 135)) };
        // PartOf and the parts over figures: MenusArrange.cs

        // ---- once in every picture: what is there ----
        static int planAt = -1, questAt = -99; static float planW, planH, questTall, keysWide, keysText; static bool questPeace;
        static readonly string[] KeyLine = { "Tab", "book", "M", "map", "N", "quests", "K", "emotes", "U", "arrange", "Shift", "run", "X", "jump", "Esc", "pause" };
        static float KeysWide { get { if (keysText != Mx.TextSize) { keysText = Mx.TextSize; keysWide = -30; for (int i = 0; i < KeyLine.Length; i += 2) keysWide += Mx.CapW(KeyLine[i], 28) + 8 + Mx.Wide(KeyLine[i + 1], 17) + 30; } return keysWide; } }
        static Quest questNow; static string nowK = ""; static List<string> runsNow; static int runsAt = -99; static object runsOf; static string runsFor;
        // Quests.Running makes every quest of the game anew to see which ones run. The list is asked for six times in a second or so, and at once when another quest is followed, the one followed has ended or another hero plays;
        // the one that is followed is looked up in every picture, so its numbers are never old
        static void Runs()
        {
            int f = Time.frameCount; if (seenAt == f && runsNow != null) return; seenAt = f; var me = Quests.Me; bool again = runsNow == null || f - runsAt >= 10 || f < runsAt || !ReferenceEquals(me, runsOf) || me.k + me.off != runsFor; if (!again) { questNow = runsNow.Count == 0 || nowK == "" ? null : Quests.Get(nowK); again = runsNow.Count > 0 && nowK != "" && (questNow == null || questNow.on != 1 && questNow.on != 2); }
            if (!again) return; runsAt = f; runsOf = me; runsNow = Quests.Running; nowK = Quests.Pick(runsNow); /* the campaign, unless something else was chosen */ runsFor = me.k + me.off; questNow = nowK == "" ? null : Quests.Get(nowK); others.Clear(); foreach (var id in runsNow) { if (id == nowK) continue; if (others.Count > 2) break; var o = Quests.Get(id); if (o != null) others.Add(new KeyValuePair<string, string>(o.name, HudWords.Of(o.Done, o.goals.Length))); }
        }
        static int seenAt = -1; static readonly List<KeyValuePair<string, string>> others = new List<KeyValuePair<string, string>>(); // the names of the other quests that run, and how far they are
        static List<string> HudRuns { get { Runs(); return runsNow; } } static Quest HudQuest { get { Runs(); return QuestNext.Shown(runsNow.Count) ?? questNow; /* QHINT: nothing followed: whom to speak to next */ } }
        static float QuestTall()
        {
            if (Time.frameCount - questAt < 10 && Time.frameCount >= questAt && questPeace == P.peace) return questTall; questAt = Time.frameCount; questPeace = P.peace; var q = HudQuest; if (q == null) return questTall = 0; int others = P.peace ? Mathf.Min(3, HudRuns.Count - 1) : 0; return questTall = 48 + (q.on == 2 ? 30 : q.goals.Length * 32) + (Quests.Clock(q.id) >= 0 ? 30 : 0) + (P.peace ? 14 + 35 * others : 0) + QuestHints.More(q); // QHINT
        }
        static void Is(int k, float x, float y, float w, float h) { HudPlan.Set(k, x, y, w, h); }
        static void Is(int k, Rect r) { HudPlan.Set(k, r.x, r.y, r.width, r.height); }
        static void Reckon()
        {
            if (planAt == Time.frameCount && Mathf.Abs(planW - W) < .5f && Mathf.Abs(planH - H) < .5f) return; planAt = Time.frameCount; planW = W; planH = H; LayRead(); HudPlan.Clear(W, H); if (Game.I == null || Game.I.hero == null) return;
            Watch(); bool city = P.peace, arr = Arranging, all = arr || Floating, open = win == SpireTest.Win.None, duel = SpireTest.Duel.On, near = city || Wild.On || all; float bx = BarX; HudPlan.Arranging = arr; /* with the skill window open everything has to keep clear of everything, the line with the keys too */ HudPlan.Fiends = P.c.id == WarlockWays.Cls; HudPlan.Boxes = Boxes.N;
            // the corners
            Is(HudPlan.Face, 20, 14, 404, 126); int marks = Marks_(false); if (marks > 0) Is(HudPlan.Buffs, 28, 146, marks * 58, 54); if (!city && Game.Now == Mode.Spire) Is(HudPlan.Floor, 26, 146, 280, 72); if (near) { float w = 640 * WideOf(HudPlan.Compass); Is(HudPlan.Compass, Cx - w / 2, 8, w, 96); } if (near && !duel && !QuietLevel.On && SpireTest.Set.Round) Is(HudPlan.Round, W - 270, 10, 262, 242);
            if (duel) { if (SpireTest.Duel.Free) Is(HudPlan.Quest, W - 426, 44, 410, 76 + 34 * (1 + Fight.Foes.Count) + 26 * Mathf.Min(6, SpireTest.Duel.Feed.Count)); } else { float t = QuestTall(); if (t > 0) Is(HudPlan.Quest, W - 426, 270, 410, t); }
            // the bars
            if (!city || all || everAny)
            {
                BarIs(HudPlan.Health); BarIs(HudPlan.Energy); BarIs(HudPlan.Breath); SlotsIs(HudPlan.One); SlotsIs(HudPlan.Two); Is(HudPlan.Move, bx - 118, H - 110, 84, 82); Is(HudPlan.Parry, Cx + 429.5f, H - 110, 84, 82); if (Bag.Quick != null) Is(HudPlan.Food, Cx + 525.5f, H - 110, 84, 82);
                for (int i = 0; i < Boxes.N && HudPlan.Box0 + i < HudPlan.N; i++) { var r = BoxAt(i); Is(HudPlan.Box0 + i, r.x - 5, r.y, 79, 82); } if (P.comboN > 2) Is(HudPlan.Combo, W - 430, H * .60f - 62, 390, 130); if (Fight.Boss != null) { float q = Mathf.Min(900, W - 960); Is(HudPlan.Boss, Cx - q / 2 - 64, 8, q + 80, 128); }
            }
            if (duel && !SpireTest.Duel.Free && SpireTest.Duel.Other != null) { float w = Mathf.Min(520, W * .28f); HudPlan.Duel = true; Is(HudPlan.Boss, Cx - 62 - w, 14, 2 * w + 124, 102); }
            if (HudPlan.Fiends) { var pets = WarlockWays.Bars(); int n = pets.Count; restPet = n == 0 ? 0 : (int)(pets[0].part * 100) + pets[0].state * 1000 + n * 10000; if ((n > 0 || arr) && (!Angler.On || arr)) { int more = Mathf.Max(0, n - 1); Is(HudPlan.Pet, bx, H - 208 - 22 * more, PetW, PetH + 22 * more); } }
            if (open && (WarlockWays.SignShown || LittleFox.Out)) Is(HudPlan.PetSign, Cx - 593, H - 96, 58, 66); if (open && WarlockWays.PickShown > 0) { float w = WarlockWays.PickShown * 136 - 12; w = Mathf.Max(w, 400); Is(HudPlan.PetPick, Cx - w / 2, H - 350, w, 158); }
            if (city && SpireTest.Set.Hints && (open && !Angler.On || all)) { float t = Mx.TextSize; Mx.TextSize = t * WordsOf(HudPlan.Keys); float w = KeysWide; Mx.TextSize = t; Is(HudPlan.Keys, Cx - w / 2, H - 42, w, 32); } if (Angler.On && !all) Is(HudPlan.Fish, Cx - 310, H - 208, 620, 118);
            // what comes and goes in the middle
            if (BeboWalk.Out && open && Game.Now == Mode.City) Is(HudPlan.Tests, Cx - 310, 104, 620, 26); if (open && Hud.Said != "") { float w = Mathf.Min(W - 80, WideIn(HudPlan.Note, Hud.Said, 27) + 150); Is(HudPlan.Note, Cx - w / 2, H * .19f, w, 66); } if (open && sayT > 0 && say != "") { float w = Mathf.Min(W - 80, WideIn(HudPlan.Say, say, 25) + 130); Is(HudPlan.Say, Cx - w / 2, H * .19f, w, 60); }
            if (open && prize != null) Is(HudPlan.Reward, Cx - 430, H * .25f - 86, 860, prize.xp > 0 || prize.marks > 0 || prize.gifts != null && prize.gifts.Length > 0 ? 290 : 172); if (open && Crafts.On && Hands.Busy) Is(HudPlan.Craft, Cx - 180, H * .66f - 8, 360, 66);
            if (open && near && Game.I.here != null) { float w = WideIn(HudPlan.Prompt, Game.I.here.say, 25) + 150; Is(HudPlan.Prompt, Cx - w / 2, H * .72f - 3, w, 72); } if (open && near) { bool mine = HouseNow > 0; if (mine || Visits.On) Is(HudPlan.House, 40, H * .44f, 340, HouseNow == 2 ? 182 : 60); else if (RaceShown) Is(HudPlan.House, 40, H * .44f, 340, 182); /* RACE: out of doors its place is the race's (MenusRace.cs) */ }
            // at the sides and at the foot
            if (Bag.News.Count > 0) { float w = 0; foreach (var g in Bag.News) w = Mathf.Max(w, Mathf.Min(420, WideIn(HudPlan.News, g.s, 20) + (g.pic != null || g.code != 0 ? 96 : 52))); Is(HudPlan.News, W - 40 - w, H * .40f, w, Bag.News.Count * HudPlan.NewsRow - 8); HudPlan.NewsWant = Bag.News.Count; }
            if (SpireTest.Set.Fps) Is(HudPlan.Frame, W - 284, H - 28, 270, 24); NetPlay.Tell();
            PartOf("face"); for (int k = 0; k < HudPlan.N; k++)
            {
                var p = partAt[k]; if (p == null) { HudPlan.On[k] = false; continue; } if (wish[k] != null) { HudPlan.Big[k] = wish[k].Size; HudPlan.Also[k] = Bars(k) && Ever(k); } if (arr) { if (!Chosen(p) || !Here(p)) if (!Here(p) || Hidden(p) || !Fits(p) || p.cat == 8 && k != HudPlan.Frame || HudPlan.Seldom(k)) { HudPlan.On[k] = false; continue; } if (!HudPlan.On[k]) Is(k, p.at()); } else if (k != HudPlan.Chat && Gone(p)) HudPlan.On[k] = false;
            }
            if (arr) { if (HudPlan.NewsWant == 0) { HudPlan.NewsWant = 1; if (HudPlan.On[HudPlan.News]) Is(HudPlan.News, W - 340, H * .40f, 300, 54); } HudPlan.ChatWant = ChatRows; HudPlan.ChatFoot = 0; float row = HudPlan.ChatRow * Mathf.Max(1, WordsOf(HudPlan.Chat)); for (int i = 0; i < ChatRows; i++) HudPlan.ChatTall[i] = row; if (HudPlan.On[HudPlan.Chat]) Is(HudPlan.Chat, 28, H - 174 - row * ChatRows, ChatWide + 12, row * ChatRows); }
            Lifts();
            // what somebody has put somewhere himself stays there
            foreach (var o in lay) { var p = PartOf(o.Key); if (p == null || !HudPlan.On[p.k]) continue; float s, a; var c = Mid(p, out s, out a); var m = p.at().center; HudPlan.Kept[p.k] = true; HudPlan.X[p.k] = c.x + (HudPlan.DX[p.k] - m.x) * s; HudPlan.Y[p.k] = c.y + (HudPlan.DY[p.k] - m.y) * s; HudPlan.K[p.k] = s; }
            HudPlan.Run();
        }

        // ---- below the face: what one has eaten and drunk, one beside the other, and the level of the Spire ----
        static readonly string[] Eaten = { "ember", "salve" };
        // says how many there are, and draws them if asked to
        static int Marks_(bool draw)
        {
            int n = 0; foreach (var k in Eaten) { float l = Bag.Left(k); if (l <= 0) continue; if (draw) { float x = 30 + n * 58; Mx.Img("slot", x, 148, 50, 50); Mx.Item(k, x + 4, 152, 42); Minutes(x, l); } n++; }
            if (Crafts.On && !SpireTest.Duel.On && Crafts.Brew != null) { if (draw) { float x = 30 + n * 58; Mx.Img("slot", x, 148, 50, 50); Ware_(Crafts.Brew.k, x + 4, 152, 42); Minutes(x, Crafts.Left); } n++; } return n;
        }
        static readonly string[] minutes = new string[100]; static HudWords.Line levelLine; static void Minutes(float x, float left) { int m = Mathf.Clamp(Mathf.CeilToInt(left / 60), 0, 99); Mx.Ring(x, 174, 46, 22, minutes[m] ?? (minutes[m] = m + "m"), 14, Mx.Cream, TextAnchor.MiddleRight); }
        static void Under(bool city)
        {
            if (HudPlan.On[HudPlan.Buffs] && Put("buffs")) { Marks_(true); Off(); }
            if (city || Game.Now != Mode.Spire || !Put("floor")) return; const float x = 26, by = 148; Mx.Veil(x + 6, by + 2, 270, 66, .8f); Mx.Head(x + 6, by + 4, 270, DB.Floors[Fight.Floor - 1].n, 25, Mx.Cream); Mx.Text(x + 8, by + 38, 200, 26, levelLine.Say(Fight.Floor, "Level ", ""), 17, Mx.Soft); for (int i = 1; i < 5; i++) { float z = i == 4 ? 24 : 18, px = x + 88 + i * 28; Mx.Img("pip", px - z / 2, by + 51 - z / 2, z, z, i < Fight.Wave ? Mx.Mint : i == Fight.Wave ? Mx.Gold : new Color(1, 1, 1, .22f)); Mx.Img("piprim", px - z / 2, by + 51 - z / 2, z, z, new Color(.05f, .1f, .18f, .8f)); } Off();
        }

        // ---- notes and short news, one below the other. Called with the brushes at the size of the menus ----
        static float NoteWide(string s) { return Mathf.Min(W - 80, Mx.Wide(s, 27, Mx.Bold) + 150); } static float SayWide(string s) { return Mathf.Min(W - 80, Mx.Wide(s, 25, Mx.Bold) + 130); }
        static void Large(float s) { if (s != 1) Mx.Size(s); }
        /// the note of the game and the frame rate: from Hud.Extra
        public static void Lines()
        {
            LayRead();             float s = HudS; Large(s); string n = Hud.Said; if (n != "" && Put("note")) { float w = NoteWide(n), y = H * .19f; Mx.A = Hud.SaidA; Mx.Nine("plaque", Cx - w / 2, y, w, 66, 60, 31, Color.white, 50, 27); Mx.Text(Cx - w / 2 + 40, y - 1, w - 80, 66, n, 27, Mx.Cream, TextAnchor.MiddleCenter, Mx.Bold); Off(); }
            if (SpireTest.Set.Fps && Put("frame")) { Mx.Text(W - 284, H - 28, 270, 24, Rate(), 15, Tint(HudPlan.Frame, new Color(1, 1, 1, .65f)), TextAnchor.MiddleRight); Off(); } Large(1 / s);
        }
        static int rateWas = -1; static string rateLine = "", rate = ""; static string Rate() { int f = Hud.Rate; string l = FrameLine.Says; if (f != rateWas || !ReferenceEquals(l, rateLine)) { rateWas = f; rateLine = l; rate = f + " fps" + (l != "" ? "    " + l : ""); } return rate; }
        static float GotWide(Got g) { return Mathf.Min(420, Mx.Wide(g.s, 20, Mx.Bold) + (g.pic != null || g.code != 0 ? 96 : 52)); }
        static void News()
        {
            float hs = HudS; Large(hs); if ((win == SpireTest.Win.None || win == SpireTest.Win.Talk || win == SpireTest.Win.Emotes || win == SpireTest.Win.Arrange) && Bag.News.Count > 0 && Put("news"))
            {
                // where there is no room for all, the newest are seen
                bool talk_ = win == SpireTest.Win.Talk; float y = talk_ ? 24 : H * .40f, x = W - 40; /* in a conversation: top left, where nothing else is */ var back = Mx.A; int n = Bag.News.Count, from = Mathf.Max(0, n - HudPlan.NewsRows); for (int i = from; i < n; i++)
                {
                    var g = Bag.News[i]; float a = Mathf.Clamp01((5 - g.t) * 2), k = 1 - Mathf.Clamp01(g.t * 5); bool pic = g.pic != null || g.code != 0; float w = GotWide(g), X = talk_ ? 40 - k * 60 : x - w + k * 60, Y = y + (i - from) * HudPlan.NewsRow; Mx.A = back * a * (1 - k); Mx.Card(X, Y, w, 54, new Color(.07f, .15f, .24f, .88f)); Mx.Box(X, Y + 10, 4, 34, Gear.RareC[g.rare], 2);
                    if (g.pic != null) Mx.Item(g.pic, X + 12, Y + 3, 48); else if (g.code != 0) Mx.Piece(Bag.Class, g.code, X + 12, Y + 3, 48); Mx.Text(X + (pic ? 70 : 24), Y, w - (pic ? 82 : 36), 54, g.s, 20, g.rare > 0 ? Gear.RareC[g.rare] : Mx.Cream, TextAnchor.MiddleLeft, Mx.Bold);
                }
                Mx.A = back; Off();
            }
            if (sayT > 0 && say != "" && win == SpireTest.Win.None && Put("say")) { SayPlaque(H * .19f); Off(); } Large(1 / hs); if (sayT > 0 && say != "" && win != SpireTest.Win.None) SayPlaque(win == SpireTest.Win.Talk ? 22 : H - 148); Mx.A = 1;
        }
        static void SayPlaque(float y) { float w = SayWide(say); Mx.A = Mathf.Clamp01(sayT * 3) * Mathf.Clamp01((2.2f - sayT) * 6); Mx.Nine("plaque", Cx - w / 2, y, w, 60, 60, 28, Color.white, 50, 24); Mx.Text(Cx - w / 2 + 30, y - 1, w - 60, 60, say, 25, Mx.Cream, TextAnchor.MiddleCenter, Mx.Bold); }
        // the ribbon of a quest that is done stands below the notes. True: Ribbon_ has to be called at the end
        static bool Ribbon() { if (win != SpireTest.Win.None) return false; Large(HudS); if (Put("reward")) return true; Large(1 / HudS); return false; }
        static void Ribbon_() { Off(); Large(1 / HudS); }
        /// the line of Bebo's tests, below the compass
        public static void TestsLine(string s) { var m = GUI.matrix; HudScale(); if (PutIn("tests")) { Mx.Text(Cx - 310, 104, 620, 26, s, 17, new Color(1, .90f, .62f, .95f), TextAnchor.MiddleCenter, Mx.Bold); Off(); } Mx.A = 1; GUI.color = Color.white; GUI.matrix = m; }
    }

    public static partial class Hud
    {
        /// the note that is on the screen just now, "" when there is none, and how clear it is
        public static string Said { get { return noteT > 0 ? note ?? "" : ""; } } public static float SaidA { get { return Mathf.Clamp01(noteT * 2.5f) * Mathf.Clamp01((noteL - noteT) * 5 + .15f); } } public static int Rate { get { return Mathf.RoundToInt(fps); } }
    }

    public static partial class WarlockWays
    {
        /// is his small sign on the screen, and among how many pets he chooses just now (0: the choice is shut)
        public static bool SignShown { get { var p = Fight.P; return p != null && p.c.id == Cls && !In.Robot && AnyPet && (!p.peace || p.drawn || PetOut >= 0 || choice); } }
        public static int PickShown { get { if (!choice) return 0; int n = 0; for (int k = 0; k < Pets.Length; k++) if (PetOk(k)) n++; return n; } }
    }

    // ---- the chat and the line of the server ----
    public partial class NetPlay
    {
        float rowSum; readonly int[] rowAt = new int[HudPlan.ChatMost]; // which of the rows are shown
        readonly GUIContent said_ = new GUIContent(); string lineWas = "", typedWas, typedShown = ""; int lineKey = -1;
        float Tall(Row r) { if (r.tall > 0) return r.tall; st.font = body; st.fontSize = Menus.ChatSize(19); st.wordWrap = true; said_.text = r.s; r.tall = Mathf.Max(HudPlan.ChatRow, st.CalcHeight(said_, Menus.ChatWide)); st.wordWrap = false; return r.tall; }
        static float Clear_(Row r, float T) { return I.typing ? 1 : Mathf.Clamp01(11 - (T - r.at)); }
        bool There { get { return st != null && Game.Now != Mode.Pick && !Hud.Open && (!Menus.Covers || typing) /* nothing of it lies over a conversation or a window (Owen) */ && (room != null || rows.Count > 0); } }
        /// tells the plan how much is said just now
        public static void Tell()
        {
            if (!I || !I.There) return; float T = Time.unscaledTime; { float sum = Menus.ChatWide + Menus.ChatSize(1000); if (sum != I.rowSum) { I.rowSum = sum; foreach (var r in I.rows) r.tall = 0; } } /* other words or another width: measured anew */ int n = 0; bool shut = Menus.ChatShut; float all = 0; for (int i = I.rows.Count - 1; i >= 0 && n < (I.typing ? HudPlan.ChatMost : Menus.ChatRows); i--) { if (Clear_(I.rows[i], T) <= 0) break; if (shut && !I.rows[i].all) continue; I.rowAt[n] = i; all += HudPlan.ChatTall[n++] = I.Tall(I.rows[i]); }
            HudPlan.ChatWant = n; HudPlan.ChatFoot = I.typing ? 48 : 0; if (n > 0 || I.typing) { float h = all + HudPlan.ChatFoot; HudPlan.Set(HudPlan.Chat, 28, HudPlan.H - 174 - h, Menus.ChatWide + 12, h); } if (I.room != null) HudPlan.Set(HudPlan.Server, 34, HudPlan.H - 28, Mathf.Min(HudPlan.W - 34 - 284 - 16, Mx.Wide(I.Line_(), 16) * Menus.ServerWords + 6), 24);
        }
        // made anew only when something in it changes
        string Line_()
        {
            bool on = room.State == NetState.On; int here = 1; foreach (var p in room.Peers) if (p.Value.last == null || p.Value.last.place == 0) here++; int key = on ? (over ? 1 : 0) + (Game.Now == Mode.City ? 2 : 0) + here * 4 + room.Peers.Count * 4096 : (room.State == NetState.Ended ? -2 : -3) - 4 * (room.Note ?? "").GetHashCode(); if (key == lineKey && lineWas != "") return lineWas; lineKey = key;
            return lineWas = on ? (over ? "" : "Spire server online.   ") + (room.Peers.Count + 1) + " playing" + (Game.Now == Mode.City ? ", " + here + " in the city" : "") + "   T or Enter to talk" : room.State == NetState.Ended ? room.Note : "Looking for the others" + (room.Note != "" ? ".  " + (room.Note.Length > 110 ? room.Note.Substring(0, 110) : room.Note) : "");
        }
        // what one writes: when it grows longer than the box, its end is seen
        string Typed() { if (typedWas == text) return typedShown; typedWas = text; string h = naming ? "What should the others call you?  " : "Say:  "; int cut = 0; st.font = body; st.fontSize = 20; st.wordWrap = false; for (; cut < text.Length; cut++) { said_.text = h + text.Substring(cut); if (st.CalcSize(said_).x < Menus.ChatWide - 38) break; } return typedShown = h + text.Substring(cut); }
        void Words(float T)
        {
            Menus.HudScale(); if (HudReady() && HudPlan.On[HudPlan.Chat] && Menus.PutIn("chat"))
            {
                // the newest at the foot, over the box one writes in. Everything counts from the upper edge
                float y = HudPlan.DY[HudPlan.Chat]; int n = Mathf.Min(HudPlan.ChatRows, rows.Count); for (int i = 0; i < n; i++) y += HudPlan.ChatTall[i]; float foot = y; for (int i = 0; i < n; i++) { var r = rows[rowAt[i]]; float h = HudPlan.ChatTall[i], A = Clear_(r, T); y -= h; st.wordWrap = true; Put(34, y, Menus.ChatWide, h, r.s, Menus.ChatSize(19), r.plain ? new Color(.70f, .92f, .88f, A * .95f) : Menus.Tint(HudPlan.Chat, new Color(1, .98f, .92f, A)), TextAnchor.MiddleLeft, false); st.wordWrap = false; }
                if (typing) { Box(28, foot + 6, Menus.ChatWide + 6, 40, .82f); Put(42, foot + 6, Menus.ChatWide - 24, 40, Typed() + (T % 1 < .5f ? "|" : ""), 20, Color.white, TextAnchor.MiddleLeft, false); } Menus.PutOut();
            }
            if (room != null && HudPlan.On[HudPlan.Server] && Menus.PutIn("server")) { bool on = room.State == NetState.On; Mx.Text(34, HudPlan.H - 28, HudPlan.DW[HudPlan.Server], 24, Line_(), 16, on ? Menus.Tint(HudPlan.Server, new Color(.62f, .95f, .86f, .85f)) : new Color(1, .86f, .62f, .75f), TextAnchor.MiddleLeft); Menus.PutOut(); } Mx.A = 1; GUI.color = Color.white;
        }
        // the plan of this picture is there from here on, whoever draws first
        static bool HudReady() { return Menus.PlanNow(); }
    }
    public static partial class Menus { /* the chat is switched off or faded away: then only what the server says to everybody, and the box while one writes */ public static bool ChatShut { get { LayRead(); var p = PartOf("chat"); return Gone(p) || ClearOf(p) < .02f; } }
        /// what somebody wants of the chat: how wide a line is, how many show while nobody writes, how large the letters
        public static float ChatWide { get { return 634 * WideOf(HudPlan.Chat); } } public static int ChatRows { get { return Mathf.Clamp(Mathf.RoundToInt(5 * TallOf(HudPlan.Chat)), 2, HudPlan.ChatMost); } } public static int ChatSize(int s) { return Mathf.RoundToInt(s * WordsOf(HudPlan.Chat)); } public static float ServerWords { get { return WordsOf(HudPlan.Server); } } public static bool PlanNow() { if (Game.I == null || Game.I.hero == null) return false; Reckon(); return true; } }
}
