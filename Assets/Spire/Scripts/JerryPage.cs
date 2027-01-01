// Jerry Jr on the screen: his page in the book (Players, Party), the orders (key V, then a number; or the chat: "Jerry, wait here"), the switch for his words in the settings, and the developer menu.
using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace SpireTest
{
    public partial class Jerry
    {
        // ---- orders ----
        static readonly string[] Orders = { "Follow me", "Wait here", "Fight", "Hold back", "Go home" }, OrderSign = { "walk", "down", "swords", "shield", "tower" }, OrderNow = { "goes with you", "waits where you told him to", "looks for a fight with you", "holds back" };
        static bool choosing; static float chooseTill; static int chosenIn = -1, key; static string keyName = "";
        /// JERRY: while the orders are open the numbers belong to them and not to the abilities (WarlockPets.cs, Choosing); also in the picture in which they close
        public static bool Choosing { get { return choosing || chosenIn == Time.frameCount; } }
        static void Shut() { if (choosing) chosenIn = Time.frameCount; choosing = false; }
        // V, unless one of the boxes of abilities or the marking of players has it
        static int Key { get { if (key == 0 || Boxes.Uses(key) || key == Pvp.Key) { foreach (var w in new[] { "V", "F6", "F7", "F11" }) { int c = In.KeyOf(w); if (c != 0 && !Boxes.Uses(c) && c != Pvp.Key) { key = c; keyName = w; break; } } } return key; } }
        static void OrderKeys()
        {
            if (!Called || ph == Ph.Leaves || Hud.Open || In.Chat || NetPlay.Typing || P.down || WarlockWays.PickShown > 0) { choosing = false; return; } if (In.Code(Key)) { if (choosing) Shut(); else { choosing = true; chooseTill = Time.unscaledTime + 6; Sfx.Play("tick"); } return; } if (!choosing) return; for (int i = 0; i < Orders.Length; i++) if (In.Digit(i)) { Shut(); Command(i); return; } if (Time.unscaledTime > chooseTill) Shut();
        }
        /// 0 follow, 1 wait, 2 fight, 3 hold back, 4 go home
        public static void Command(int i)
        {
            if (!Called || ph == Ph.Leaves || i < 0 || i >= Orders.Length) return; if (i == 4) { GoHome(); return; } order = (JerryOrder)i; if (i == 1) { post = pos; Line("wait", true); } else if (i == 3) Line("hold", true); if (i != 2 && i != 0) Let(null); onTrail = false; think = 0; Hud.Note(W.name + " " + OrderNow[i], 1.4f); Sfx.Play("tick", .4f, .8f);
        }
        /// JERRY: something was written in the chat. True: it was for him alone ("/jerry wait") and nobody else has to read it
        public static bool Heard(string s) { Load(); int i = JerryOrders.Read(s, W.name); if (i < 0) return false; if (Called) Command(i); else if (i == 0) Call(); return s[0] == '/'; }
        // a wheel of five: each with its number, round the middle of the lower half
        static readonly string[] Digits = { "1", "2", "3", "4", "5" };
        public static void DrawOrders()
        {
            if (ph == Ph.Here && mind != null && mind.Down && mind.DownLeft > W.habits.helped && P != null && !P.down && Game.I.here == null && Flat(P.pos, pos) < 2.2f) { Menus.HudScale(); float w = 320, x = Mx.W / 2 - w / 2, y = Mx.H * .66f; Mx.Veil(x, y, w, 44, .7f); Mx.KeyCap(x + 40, y + 7, In.Name(Act.Use), 30); Mx.Text(x + 84, y, w - 84, 44, "Help him up", 22, Mx.Cream, TextAnchor.MiddleLeft, Mx.Bold); }
            if (!choosing) return; Menus.HudScale(); float cx = Mx.W / 2, cy = Mx.H * .60f, R = 118, s = 64; for (int i = 0; i < Orders.Length; i++) { float g = i * Mathf.PI * 2 / Orders.Length, X = cx + Mathf.Sin(g) * R - s / 2, Y = cy - Mathf.Cos(g) * R - s / 2; bool on = i < 4 && (int)order == i; if (on) Mx.Img("glow", X - 16, Y - 16, s + 32, s + 32, Mx.Of(Mx.Gold, .8f)); Mx.Img("disc", X, Y, s, s, Color.white); Mx.Sign(OrderSign[i], X + 16, Y + 14, s - 32, on ? Mx.Gold : Mx.Cream); Mx.KeyCap(X - 4, Y - 6, Digits[i], 22); Mx.Ring(X - 60, Y + s - 4, s + 120, 26, Orders[i], 17, Mx.Cream, TextAnchor.MiddleCenter); } Mx.Ring(cx - 90, cy - 14, 180, 28, W.name, 19, Mx.Gold, TextAnchor.MiddleCenter);
        }

        // ---- the page ----
        static List<string> pageLines; static string pageHead = "", pageLevel = "", pageSkills = ""; static int pageSum = -1;
        // the last ten lines of the diary: read once, when the page is opened or something was written
        static List<string> Lines { get { if (pageLines != null) return pageLines; pageLines = new List<string>(); try { if (File.Exists(DiaryFile)) { var l = File.ReadAllLines(DiaryFile); for (int i = Mathf.Max(0, l.Length - 10); i < l.Length; i++) pageLines.Add(l[i]); } } catch (Exception) { } return pageLines; } }
        public static void Page(float x, float y, float w, float h)
        {
            Load(); string with; int lv, who = Claims.Has(Now, out with, out lv), sum = B.level * 100000 + B.xp + (int)ph * 7 + (int)order * 31 + who * 17 + B.learnt.Length * 1000003; if (sum != pageSum)
            {
                pageSum = sum; int p = B.Points(W); pageHead = Called ? ph == Ph.Outside ? "He waits outside" : "He " + OrderNow[(int)order] : who != 0 ? "He is with " + with + " just now" : "A fighter with mace and shield who goes along. He takes no loot, no marks and no experience from you"; pageLevel = "Level " + B.level + ", " + B.xp + " of " + JerryRules.XpFor(B.level) + (p > 0 ? ". " + p + (p == 1 ? " point" : " points") + " he has not spent yet" : "");
                var n = new List<string>(); foreach (var id in B.learnt) { var k = W.Skill(id); if (k != null) n.Add(k.name); } pageSkills = n.Count == 0 ? "Sword, shield and patience" : string.Join(", ", n);
            }
            Mx.Head(x + 6, y, w * .5f, W.name, 32, Mx.Cream); Mx.Text(x + 6, y + 46, w - 12, 28, pageHead, 19, Mx.Soft, TextAnchor.MiddleLeft); float bw = 220, Y = y; if (!Called) { string no = WhyNot(); if (Mx.Btn(x + w - bw, Y, bw, 50, "Call " + W.name, true, no == null, 20, "shield")) { Menus.Close(); Game.Next = () => Call(); return; } if (no != null && who == 0) Mx.Text(x + w - 420, Y + 50, 420, 24, no, 16, Mx.Faint, TextAnchor.MiddleRight); } else if (Mx.Btn(x + w - bw, Y, bw, 50, "Send " + W.name + " home", false, ph != Ph.Leaves, 18)) { Menus.Close(); Game.Next = GoHome; return; }
            Y += 84; if (Called) { for (int i = 0; i < 4; i++) { float q = (w - 36) / 4; if (Mx.Btn(x + i * (q + 12), Y, q, 44, Orders[i], (int)order == i, ph != Ph.Leaves, 18, OrderSign[i])) Command(i); } Y += 50; Mx.Text(x + 6, Y, w, 24, "While you play: " + KeyShown + ", then a number. Or in the chat: \"Jerry, wait here\"", 16, Mx.Faint, TextAnchor.MiddleLeft); Y += 32; }
            Mx.Text(x + 6, Y, w * .6f, 28, pageLevel, 19, Mx.Gold, TextAnchor.MiddleLeft, Mx.Bold); if (Mx.Btn(x + w - bw, Y - 2, bw, 42, "Spar with him", false, Game.Now == Mode.City && P.peace && !P.down && !Cave.On && !Inside.On && JerryBody.Ready, 18, "swords")) { Menus.Close(); Game.Next = Spar; return; } Y += 32; Mx.Bar(x + 8, Y, w - bw - 40, 9, B.xp / (float)JerryRules.XpFor(B.level), Mx.Gold); Y += 16; Mx.Text(x + 6, Y, w - 12, 28, pageSkills, 18, Mx.Cream, TextAnchor.MiddleLeft); Y += 40;
            Mx.Section(x + 6, Y, w - 12, "From his diary"); Y += 38; var L = Lines; if (L.Count == 0) { Mx.Text(x + 6, Y, w - 12, 30, "Nothing yet. He writes when he is home again.", 18, Mx.Soft, TextAnchor.MiddleLeft, Mx.Slant); return; }
            // the newest stands last; where there is no room for all, the oldest are left out
            float room_ = y + h - Y; int from = L.Count; float used = 0; while (from > 0) { float t = Mx.Tall(L[from - 1], 17, w - 24, Mx.Slant) + 8; if (used + t > room_) break; used += t; from--; } for (int i = from; i < L.Count; i++) { float t = Mx.Tall(L[i], 17, w - 24, Mx.Slant); Mx.Text(x + 8, Y, w - 24, t, L[i], 17, Mx.Cream, TextAnchor.UpperLeft, Mx.Slant, true); Y += t + 8; }
        }
        static string KeyShown { get { int k = Key; return k == 0 ? "" : keyName; } }
        /// for the settings: his words on or off
        public static bool Talks { get { return !Quiet; } set { Quiet = !value; } }

        // ---- sparring: a partner of the arena who looks like him and fights like any other (Duel.cs). Levels do not count in there, and nothing is at stake ----
        static void Spar() { Duel.Guest = at => { var d = new Duelist(Array.Find(DB.Classes, c => c.id == JerryBody.Cls), false, Looks.Fresh(JerryBody.Cls, false), Name, at) { wit = 1 }; JerryBody.Dress(d.rig); return d; }; try { Duel.Spar(JerryBody.Cls, 1, 0); } finally { Duel.Guest = null; } }

        // ---- developer menu ----
        static bool Show_; public static bool Thinks { get { return Show_; } set { Show_ = value; } } public static string Thought { get { return !Called ? "He is at home" : ph != Ph.Here ? pageHead : mind.Plan.thought + "   life " + Mathf.RoundToInt(mind.Hp * 100) + ", counts as level " + (int)level_ + ", holds " + held.Count; } }
        /// a level as a present; its point is spent as always, or waits
        public static void DevLevel() { Load(); B.Gain(JerryRules.XpFor(B.level) - B.xp); Study(); Save(); }
    }

    public static partial class Menus
    {
        /// JERRY: the page Party of the players (MenusPages.cs)
        static bool JerryParty(float x, float y, float w, float h) { Jerry.Page(x, y, w, h); return true; }
        /// JERRY: in the settings, below the sounds
        static void JerryTalks(float x, ref float y, float w) { bool on = Jerry.Talks; if (Toggle(x, ref y, w, "Jerry Jr talks", "A dry line now and then. Turn it off and he goes along without a word", ref on)) Jerry.Talks = on; }
    }

    public static partial class Hud
    {
        /// developer menu, page Pets
        static void DevJerry(float X, ref float y, float ww)
        {
#if UNITY_EDITOR
            int q = Row(X, ref y, ww, new[] { Jerry.Called ? "Send Jerry Jr home" : "Call Jerry Jr", "Give him a level", Jerry.Thinks ? "His thoughts: shown" : "His thoughts: not shown" }, Jerry.Called ? 0 : -1, 3); if (q == 0) { bool on = Jerry.Called; Game.Next = () => { Show(Panel.None); if (on) Jerry.GoHome(); else Jerry.Call(); }; } else if (q == 1) Jerry.DevLevel(); else if (q == 2) Jerry.Thinks = !Jerry.Thinks; if (Jerry.Thinks) { Text(X, y, ww, 26, Jerry.Thought, 16, Dim, TextAnchor.MiddleLeft); y += 30; }
#endif
        }
    }
}
