// Where the things on the screen stand as they come, so that none lies over another. Plain sums only, nothing of Unity in here: the check outside of the game runs this very file.
// First come the parts with a fixed place (face, map, bars) and whatever a player has put somewhere himself. Then the others one by one: each has a place it likes and steps aside, up or down, from what is there already.
// All measures are those of the screen while one plays: the picture is 1080 high at a HUD size of 100%. By Iris.
using System;

namespace SpireTest
{
    public static class HudPlan
    {
        public const int Face = 0, Buffs = 1, Floor = 2, Compass = 3, Round = 4, Quest = 5, Health = 6, Pet = 7, Energy = 8, Breath = 9, One = 10, Two = 11, Move = 12, Parry = 13, Food = 14, PetSign = 15, Keys = 16, Fish = 17, Server = 18, Frame = 19,
            Boss = 20, Tests = 21, Note = 22, Say = 23, Reward = 24, Combo = 25, News = 26, PetPick = 27, Craft = 28, Prompt = 29, House = 30, Chat = 31, Box0 = 32, N = 42,
            /* drawn over figures in the world: these have a size, a strength and a switch, but no place */ WNames = 42, WWords = 43, WCrew = 44, WPops = 45, WBars = 46, WPets = 47, WLock = 48, WAim = 49, WRed = 50, All = 51;
        public static readonly string[] Ids = { "face", "buffs", "floor", "compass", "round", "quest", "health", "pet", "energy", "breath", "one", "two", "move", "parry", "food", "petsign", "keys", "fish", "server", "frame", "boss", "tests", "note", "say", "reward", "combo", "news", "petpick", "craft", "prompt", "house", "chat", "box0", "box1", "box2", "box3", "box4", "box5", "box6", "box7", "box8", "box9", "wnames", "wwords", "wcrew", "wpops", "wbars", "wpets", "wlock", "waim", "wred" };
        public const float Gap = 8, NewsRow = 62, ChatRow = 27, Narrow = 1400; public const int ChatMost = 9;

        // what goes in: is it there, and the rectangle in which its brushes draw it (D). Kept: a player has put it where X Y K say
        public static float W, H; public static readonly bool[] On = new bool[N], Kept = new bool[N]; public static readonly float[] DX = new float[N], DY = new float[N], DW = new float[N], DH = new float[N];
        /// how large somebody wants a part that he has not moved: 1 as it comes
        public static readonly float[] Big = new float[N], Lift = new float[N]; /* Lift: so much higher, because what stands below it has grown */ public static float Rise; public static readonly bool[] Also = new bool[N]; /* somebody wants it in peace too */
        /// in a duel the two names stand where the lord of a level stands otherwise
        public static bool Duel, Arranging, Fiends; /* Fiends: a Warlock, whose helpers stand over the bar of the pet */ public static int Boxes; public static int NewsWant; public static readonly float[] ChatTall = new float[ChatMost]; public static int ChatWant; public static float ChatFoot;
        // what comes out: the corner and the size (1: as it is drawn). Rows: how many lines there is room for
        public static readonly float[] X = new float[N], Y = new float[N], K = new float[N]; public static int NewsRows, ChatRows; static readonly bool[] put = new bool[N];

        /// the size of the HUD somebody has chosen, as far as the screen has room for it: below 1400 across the bar and the corners would touch. wide: the width of the screen at a size of 1
        public static float Size(float want, float wide) { return Math.Min(want, wide / Narrow); }

        public static void Clear(float w, float h) { W = w; H = h; Array.Clear(On, 0, N); Array.Clear(Kept, 0, N); Rise = 0; for (int i = 0; i < N; i++) { Big[i] = 1; Lift[i] = 0; Also[i] = false; } Duel = Arranging = Fiends = false; Boxes = 0; NewsWant = ChatWant = 0; ChatFoot = 0; }
        public static void Set(int i, float x, float y, float w, float h) { On[i] = true; DX[i] = x; DY[i] = y; DW[i] = w; DH[i] = h; }
        public static float Right(int i) { return X[i] + DW[i] * K[i]; } public static float Bottom(int i) { return Y[i] + DH[i] * K[i]; }

        // while somebody arranges, everything is shown at once. Then only those have to keep clear of each other that can also meet in the game: 1 in peace, 2 in a fight in the Spire, 4 in a fight outside
        public static int When(int i) { if (i < N && Also[i]) return 7; switch (i) { case Floor: case Boss: return 2; case Compass: case Round: return 5; case Keys: case Fish: case House: case Craft: return 1; case Prompt: return 5; case Health: case Energy: case Breath: case One: case Two: case Move: case Parry: case Food: case Combo: case Pet: case PetPick: return 6; } return i >= Box0 ? 6 : 7; }

        /// what is there for a moment only. While somebody arranges it is shown when he chooses it, or it would push the others about
        public static bool Seldom(int i) { return i == Reward || i == PetPick || i == Craft || i == Fish; }
        static bool Meets(int i, int j, float x, float y, float w, float h) { return x < Right(j) + Gap && x + w > X[j] - Gap && y < Bottom(j) + Gap && y + h > Y[j] - Gap && (!Arranging || (When(i) & When(j)) != 0); }
        // steps aside until nothing is in the way. False: there is no room that way
        static bool Step(int i, float x, ref float y, float w, float h, bool up)
        {
            for (int n = 0; n < N; n++) { bool free = true; for (int j = 0; j < N; j++) if (put[j] && j != i && Meets(i, j, x, y, w, h)) { y = up ? Y[j] - Gap - h : Bottom(j) + Gap; free = false; } if (free) break; }
            return y >= 4 && y + h <= H - 4;
        }
        static bool Free(int i, float x, float y, float w, float h) { for (int j = 0; j < N; j++) if (put[j] && j != i && Meets(i, j, x, y, w, h)) return false; return true; }
        static void At(int i, float x, float y, float k) { X[i] = x; Y[i] = y; K[i] = k; put[i] = true; }
        // a place with a fixed corner, for everybody who has not chosen his own
        static void Fix(int i, float x, float y, float k = 1) { if (!On[i] || Kept[i]) return; y -= Lift[i]; Grow(i, ref x, ref y, ref k, .5f); if (x + DW[i] * k > W) x = W - DW[i] * k; At(i, Math.Max(0, x), y, k); }
        // larger or smaller than it comes: the middle stays, and foot says how far the lower edge does; never over the edge of the screen
        static void Grow(int i, ref float x, ref float y, ref float k, float foot) { float b = Math.Min(Big[i], (W - 8) / (DW[i] * k)); if (Big[i] == 1) return; x -= DW[i] * k * (b - 1) / 2; y -= DH[i] * k * (b - 1) * foot; k *= b; x = Math.Max(4, Math.Min(x, W - 4 - DW[i] * k)); y = Math.Max(4, Math.Min(y, H - 4 - DH[i] * k)); }
        static void Aside(int i, float x, float y, float k, bool up)
        {
            if (!On[i] || Kept[i]) return; Grow(i, ref x, ref y, ref k, up ? 1 : 0); float w = DW[i] * k, h = DH[i] * k, a = y; if (!Step(i, x, ref a, w, h, up)) { a = y; if (!Step(i, x, ref a, w, h, !up)) a = Math.Max(4, Math.Min(y, H - h - 4)); } At(i, x, a, k);
        }

        public static void Run()
        {
            float c = W / 2; for (int i = 0; i < N; i++) put[i] = On[i] && Kept[i];
            // ---- fixed ----
            Fix(Face, DX[Face], DY[Face]); { float k = Math.Max(.55f, Math.Min(1, (c - 448) / Math.Max(1, DW[Compass] / 2))); Fix(Compass, c - DW[Compass] * k / 2, DY[Compass], k); } Fix(Round, DX[Round], DY[Round]); Fix(Quest, DX[Quest], DY[Quest]);
            for (int i = Health; i < PetSign; i++) Fix(i, DX[i], DY[i]); Fix(Frame, W - 14 - DW[Frame], H - 4 - DH[Frame]); Fix(Server, 34, H - 4 - DH[Server]); { float k = On[Keys] ? Math.Min(1, (W - 60) / DW[Keys]) : 1; Aside(Keys, c - DW[Keys] * k / 2, H - 42 - DH[Keys] * k, k, true); } Aside(Fish, DX[Fish], DY[Fish], 1, true);
            // the boxes somebody has added stand in one row. On a narrow screen it moves to the left as a whole, or it would shut the column on the right
            // Where they reach over the bar of the pet they stand higher for a Warlock, always and not only while helpers are there: boxes must not jump about
            float left = Math.Max(0, c + 413 - (W - 474)), first = c + 406 - 81 * Boxes - left, lift = Fiends && Boxes > 0 && first < c ? 74 : 0; int one = -1, two = -1; for (int i = Box0; i < N; i++) if (On[i] && !Kept[i]) { if (one < 0) one = i; two = i; }
            if (one >= 0) { float x = DX[two] - left, y0 = DY[one] - lift - Lift[one], y = y0; if (!Step(one, x, ref y, DX[one] - DX[two] + DW[one], DH[one], true)) y = y0; for (int i = one; i <= two; i++) Fix(i, DX[i] - left, y + Lift[i]); }
            Aside(PetSign, DX[PetSign], DY[PetSign], 1, true); Aside(Buffs, 28, 146, 1, false); Aside(Floor, 28, 146, 1, false);
            // ---- the middle, from the top down ----
            if (On[Boss] && !Kept[Boss])
            {
                if (Duel) { float k = Math.Min(1, (W - 896) / DW[Boss]); if (k < .75f) Aside(Boss, c - DW[Boss] / 2, 150, 1, false); else Aside(Boss, c - DW[Boss] * k / 2, DY[Boss], k, false); }
                else Aside(Boss, c - DW[Boss] / 2, DY[Boss], 1, false);
            }
            Aside(Tests, c - DW[Tests] / 2, 104, 1, false); for (int i = Note; i <= Say; i++) { float k = On[i] ? Math.Max(.7f, Math.Min(1, (W - 880) / DW[i])) : 1; Aside(i, c - DW[i] * k / 2, Math.Min(H * .19f, 194), k, false); } // a long note is a little smaller where the quest and the face leave less room
            if (On[Reward] && !Kept[Reward])
            {
                // the ribbon grows smaller when there is little room between the news above it and what stands over the bars
                float k = Math.Max(.6f, Math.Min(1, (W - 880) / 860)), y = H * .25f - 86 * k, x = c - DW[Reward] * k / 2, wide = DW[Reward] * k, low = H - 216; Step(Reward, x, ref y, wide, 80, false);
                for (int j = 0; j < N; j++) if (put[j] && Y[j] > y && x < Right(j) && x + wide > X[j]) low = Math.Min(low, Y[j] - Gap); low -= (On[Prompt] ? 80 : 0) + (On[Craft] ? 74 : 0); k = Math.Max(.45f, Math.Min(k, (low - y) / DH[Reward])); Aside(Reward, c - DW[Reward] * k / 2, y, k, false);
            }
            // ---- on the right, below the quest ----
            { float k = H < 900 ? .8f : 1; Aside(Combo, W - 40 - DW[Combo] * k, H * .60f - 62, k, false); }
            NewsRows = 0; if (On[News] && !Kept[News])
            {
                float b = Big[News], x = W - 40 - DW[News] * b; for (int n = Math.Max(1, NewsWant); n > 0 && NewsRows == 0; n--) { float h = n * NewsRow - 8, y = H * .40f; if (Step(News, x, ref y, DW[News] * b, h * b, false)) { DH[News] = h; NewsRows = n; At(News, x, y, b); } }
                if (NewsRows == 0) { NewsRows = 1; DH[News] = NewsRow - 8; Aside(News, W - 40 - DW[News], H * .40f, 1, true); }
            }
            else NewsRows = NewsWant;
            // ---- the middle, from the bars up ----
            Aside(PetPick, c - DW[PetPick] / 2, H - 350, 1, true); Aside(Craft, c - DW[Craft] / 2, H * .66f - 8, 1, true); Aside(Prompt, c - DW[Prompt] / 2, H * .72f - 3, 1, true);
            // ---- on the left ----
            Aside(House, 40, H * .44f, 1, false); ChatRows = 0; if (On[Chat] && !Kept[Chat])
            {
                // it stands as low as this hero's bars allow, in a fight or not: over the bars, over the pet and its helpers, over added boxes that reach so far
                float b = Big[Chat], x = DX[Chat], w = DW[Chat] * b, foot = H - 174; if (Fiends) foot = H - 282; if (Boxes > 0 && first < x + w + Gap) foot = H - 300 - lift; foot -= Rise; float h = 0, best = 0; for (int n = 1; n <= ChatWant; n++) { h += ChatTall[n - 1]; float t = (h + ChatFoot) * b; if (foot - t < 4 || !Free(Chat, x, foot - t, w, t)) break; ChatRows = n; best = h; }
                if (ChatRows > 0) { DH[Chat] = best + ChatFoot; At(Chat, x, foot - DH[Chat] * b, b); }
                else for (ChatRows = ChatWant; ; ChatRows--) { best = 0; for (int n = 0; n < ChatRows; n++) best += ChatTall[n]; DH[Chat] = best + ChatFoot; if (DH[Chat] < 1) { On[Chat] = false; break; } /* for a moment there is no room: the words wait, they are not lost */ float y = foot - DH[Chat] * b; if (Step(Chat, x, ref y, w, DH[Chat] * b, true)) { At(Chat, x, y, b); break; } if (ChatRows <= 0) { ChatRows = 0; Aside(Chat, x, foot - DH[Chat], 1, true); break; } }
            }
            else ChatRows = ChatWant;
        }

        // ---- somebody arranges: what lies over what, and tidying up ----
        static bool Laps(float x, float y, float w, float h, float x2, float y2, float w2, float h2, float by) { return Math.Min(x + w, x2 + w2) - Math.Max(x, x2) > by && Math.Min(y + h, y2 + h2) - Math.Max(y, y2) > by; }
        /// does it lie over another part, or under one
        public static bool Clash(int i) { if (!On[i]) return false; for (int j = 0; j < N; j++) if (j != i && On[j] && Laps(X[i], Y[i], DW[i] * K[i], DH[i] * K[i], X[j], Y[j], DW[j] * K[j], DH[j] * K[j], 1.5f)) return true; return false; }
        // who stays, if two lie over each other: the first of these
        static readonly int[] First = { Health, Energy, Breath, One, Two, Move, Parry, Food, Box0, Box0 + 1, Box0 + 2, Box0 + 3, Box0 + 4, Box0 + 5, Box0 + 6, Box0 + 7, Box0 + 8, Box0 + 9, Pet, PetSign, Face, Round, Compass, Quest, Boss, Buffs, Floor, Prompt, Server, Frame, Keys, Combo, News, Chat, House, Note, Say, Fish, Craft, PetPick, Reward, Tests };
        public static readonly bool[] Moved = new bool[N]; static readonly float[] cx = new float[2 * N + 5], cy = new float[2 * N + 5];
        /// moves apart what lies over something else, each as little as possible, and makes it smaller only where there is no room at all. X, Y, K hold the new places. Gives back how many were moved
        public static int Tidy()
        {
            int n = 0; Array.Clear(Moved, 0, N); Array.Clear(put, 0, N); for (int i = 0; i < N; i++) put[i] = On[i] && !Clash(i); /* what lies free is left alone */ foreach (int i in First)
            {
                if (!On[i] || put[i]) continue; bool over = false; for (int j = 0; j < N && !over; j++) over = put[j] && Laps(X[i], Y[i], DW[i] * K[i], DH[i] * K[i], X[j], Y[j], DW[j] * K[j], DH[j] * K[j], 1.5f); if (!over) { put[i] = true; continue; }
                for (float k = K[i]; k >= .5f || k == K[i]; k *= .9f)
                {
                    // it touches the edge of another part or of the screen, or keeps its row or its column: one of these places is the nearest free one
                    float w = DW[i] * k, h = DH[i] * k, ox = X[i] + DW[i] * (K[i] - k) / 2, oy = Y[i] + DH[i] * (K[i] - k) / 2, best = 1e18f, bx = 0, by = 0; int a = 0; cx[a] = ox; cy[a++] = oy; cx[a] = 6; cy[a++] = 6; cx[a] = W - 6 - w; cy[a++] = H - 6 - h; for (int j = 0; j < N; j++) if (put[j]) { cx[a] = X[j] - Gap - w; cy[a++] = Y[j] - Gap - h; cx[a] = Right(j) + Gap; cy[a++] = Bottom(j) + Gap; }
                    for (int p = 0; p < a; p++) for (int q = 0; q < a; q++) { float x = cx[p], y = cy[q], d = (x - ox) * (x - ox) + (y - oy) * (y - oy); if (d >= best || x < 0 || y < 0 || x + w > W || y + h > H) continue; bool free = true; for (int j = 0; j < N && free; j++) if (put[j]) free = !Laps(x, y, w, h, X[j], Y[j], DW[j] * K[j], DH[j] * K[j], .5f); if (free) { best = d; bx = x; by = y; } }
                    if (best < 1e17f) { X[i] = bx; Y[i] = by; K[i] = k; Moved[i] = true; n++; break; }
                }
                put[i] = true;
            }
            return n;
        }
    }
}
