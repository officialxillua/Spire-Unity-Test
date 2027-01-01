// What one sees of the weapons one carries (Wield.cs): a row on the gear page, small pictures over the ability boxes, and the button of dev mode.
using UnityEngine;

namespace SpireTest
{
    public static partial class Menus
    {
        /// a question with yes and no is on the screen: then Y belongs to it
        public static bool Asking { get { return askHead != null; } }
        /// the line on the keys page
        public static string WeaponLine { get { return Wield.On ? "H, " + Wield.KeyWord + "|Weapon out, other main weapon" : "H|Weapon out, in peace"; } }

        // on paper, above "In your bag", when the weapon is the chosen place
        static void CarriedRow(float x, ref float y, float w)
        {
            var m = Wield.Me; if (m == null) return; WieldCore.Mains(m); Mx.Section(x, y, w, "You carry", true); Mx.Text(x, y, w, 32, m.ac.Length + " of " + WieldCore.Places, 17, Mx.InkSoft, TextAnchor.MiddleRight); y += 40; float g = 10, cw = (w - 2 * g) / 3;
            for (int i = 0; i < WieldCore.Places; i++)
            {
                float X = x + i * (cw + g); bool has = i < m.ac.Length, hand = has && i == m.at, on = has && m.ac[i] == WieldCore.Main(m, gmMain), o = has && Mx.Point(X, y, cw, 104); Mx.Card(X, y, cw, 104, on ? new Color(.86f, .66f, .32f, .55f) : new Color(.78f, .66f, .46f, o ? .62f : .30f)); if (on || o) Mx.CardRim(X, y, cw, 104, on ? Mx.InkGold : Mx.Of(Mx.InkGold, .8f)); if (!has) { Mx.Text(X, y, cw, 104, "Free", 17, Mx.InkSoft, TextAnchor.MiddleCenter); continue; }
                int c = hand ? m.w[7] : m.aw[i], k = m.ac[i] == m.m1 ? 1 : m.ac[i] == m.m2 ? 2 : 0; Mx.Text(X + 8, y + 4, cw - 16, 24, k == 0 ? "Spare" : k.ToString(), k == 0 ? 14 : 20, k == 0 ? Mx.InkSoft : Mx.InkGold, TextAnchor.MiddleLeft, Mx.Bold); if (c != 0) Mx.Piece(m.ac[i], c, X + cw / 2 - 30, y + 4, 60); Mx.Text(X + 4, y + 62, cw - 8, 22, Wield.Title(m.ac[i]), 15, Mx.Ink, TextAnchor.MiddleCenter, Mx.Bold); Mx.Text(X + 4, y + 81, cw - 8, 20, "Level " + Wield.LevelOf(m.ac[i]), 15, Mx.InkSoft, TextAnchor.MiddleCenter);
                if (!on && Mx.Hit(X, y, cw, 104)) Wield.Pick(gmMain, i);
            }
            y += 116;
        }

        // while one plays: what is carried, the one in the hand brighter. Only with two weapons or more
        static void CarriedHud()
        {
            var m = Wield.Me; if (m == null || m.ac.Length < 2 || Game.Now == Mode.Pick || Game.Now == Mode.Duel || P.down) return; float s = 46, x = Cx + 405 - m.ac.Length * (s + 8), y = H - 214;
            for (int i = 0; i < m.ac.Length; i++, x += s + 8) { bool on = i == m.at; int c = on ? m.w[7] : m.aw[i]; Mx.Img("slot", x, y, s, s, Mx.Of(Color.white, on ? 1 : .55f)); if (c != 0) Mx.Piece(m.ac[i], c, x + 3, y + 3, s - 6, on ? 1 : .55f); if (i == (m.at + 1) % m.ac.Length) Mx.KeyCap(x - 6, y + s - 18, Wield.KeyWord, 22); }
        }
    }

#if UNITY_EDITOR
    public static partial class Hud
    {
        static bool wieldSure;
        static void DevWield(float X, ref float y, float ww)
        {
            Title(X, ref y, "One hero, the weapon decides"); if (Tick_(X, y, ww, "On. Your own heroes stay untouched", Wield.Switch)) { bool to = !Wield.Switch; Game.Next = () => Wield.Turn(to); } y += 44;
            if (Wield.Failed) { Text(X, y, ww, 28, "It could not be made from your heroes: see the Console.", 16, GoldC, TextAnchor.MiddleLeft); y += 32; } if (!Wield.On) return;
            int q = Row(X, ref y, ww, new[] { "All plain weapons", "Next weapon", wieldSure ? "Sure? Press again" : "Make him anew" }, -1, 3);
            if (q == 0) { foreach (var c in WieldCore.Ids) { int code = WieldCore.Tag(c, Gear.Code(7, 1)); if (Wield.Me != null && WieldCore.At(Wield.Me, c) < 0 && System.Array.IndexOf(Wield.Me.e, code) < 0) Bag.Give(code); } }
            else if (q == 1) Game.Next = () => { Show(Panel.None); Wield.Next(); };
            else if (q == 2) { if (!wieldSure) wieldSure = true; else { wieldSure = false; Game.Next = () => { Game.I.Save(); WieldSave.Anew(); Wield.Again(); }; } }
        }
    }
#endif
}
