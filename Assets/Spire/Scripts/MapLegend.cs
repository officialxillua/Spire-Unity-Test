// The legend of the maps: one and the same for every floor, on the same paper as the name and the buttons and always in the same place. Only what is on a floor stands in it. By Jerry Jr, for Owen.
// The signs lie in Resources/SpireIsle/legend.bytes, eight in a row, in the order of Signs. The old legends that were painted into the pictures of the floors are gone.
using System;
using UnityEngine;

namespace SpireTest
{
    public static partial class MapView
    {
        static readonly string[] Signs = { "town", "road", "dungeon", "boss", "camp", "sight", "find", "plot", "shops", "boat", "current", "wreck", "river", "fall", "soldiers", "fort", "chain", "deep", "reef", "whirl", "up" };
        const string Usual = "town|Town,road|Road,dungeon|Dungeon,boss|World boss,find|Something to find", Seen__ = "town|Town,road|Road,dungeon|Dungeon,boss|World boss,sight|Sight,find|Something to find", Homes = "town|Town,road|Road,plot|Plot for sale,shops|Shops for sale,find|Something to find";
        static readonly int[] WithSights = { 10, 13, 17, 20, 21, 22, 31, 32, 33, 34, 35, 36, 37, 39, 40, 41, 42, 43, 44, 45, 46, 47, 48 };
        static string LegendOf(int floor)
        {
            switch (floor)
            {
                case 1: return "town|Town,road|Road,dungeon|Dungeon,camp|Goblin camp,foes|Monster zone,find|Something to find";
                case 2: return "soldiers|Soldiers' camp,town|Village,camp|Goblin camp,fort|Goblin fort,chain|Chain bridge,river|River,fall|Waterfall";
                case 3: return "town|Town,boat|Boat route,deep|Deep to shallow,reef|Reef,current|Current,whirl|Whirlpool,fall|Waterfall,up|The way up,find|Something to find";
                case 15: case 27: case 38: return Homes; case 49: return "town|Town,road|Road,plot|Plot for sale,shops|Shops for sale,sight|Sight,find|Something to find";
                case 50: return "town|Town,boat|Boat route,current|Current,dungeon|Dungeon,boss|World boss,wreck|Wreck,sight|Sight,find|Something to find";
            }
            return Array.IndexOf(WithSights, floor) >= 0 ? Seen__ : Usual;
        }
        static Texture2D signs; static int legendFor = -1; static string[] legend = new string[0];
        const float SignRow = 35;
        /// under the last button. floor: 0 is Floor One
        static Rect LegendRect(float u) { return new Rect(40 * u, (Drawn(0) ? 338 : 214) * u, 236 * u, (legend.Length * SignRow + 62) * u); }
        static void LegendDraw(int floor, float a, float u)
        {
            if (a < .02f) return; if (!signs) signs = Picture("legend"); if (legendFor != floor) { legendFor = floor; legend = LegendOf(floor + 1).Split(','); } var r = LegendRect(u); if (a < 1) r.x -= (1 - a) * (r.width + 60 * u); Strip(r, u); Words(new Vector2(r.center.x, r.y + 27 * u), "Legend", Mathf.RoundToInt(23 * u), new Color(.25f, .13f, .06f), head, 0);
            for (int i = 0; i < legend.Length; i++)
            {
                var q = legend[i].Split('|'); int k = Array.IndexOf(Signs, q[0]); float y = r.y + (50 + i * SignRow) * u, s = 32 * u; if (signs && k >= 0) GUI.DrawTextureWithTexCoords(new Rect(r.x + 14 * u, y + 1 * u, s, s), signs, new Rect(k % 8 / 8f, 1 - (k / 8 + 1) / 3f, 1 / 8f, 1 / 3f));
                if (q[0] == "foes") { var m = new Vector2(r.x + 30 * u, y + 17 * u); Disc(m, 14 * u, Ink_); Disc(m, 12 * u, CampRed); float A = Mx.A; Mx.A = 1; Mx.Sign("swords", m.x - 8 * u, m.y - 8 * u, 16 * u, Pale); Mx.A = A; } /* CampZones.cs */
                Plain(new Vector2(r.x + 56 * u, y + 17 * u), q[1], Mathf.RoundToInt(18 * u), new Color(.36f, .22f, .13f), TextAnchor.MiddleLeft);
            }
        }
    }
}
