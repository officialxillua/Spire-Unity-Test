// The button of the house on the screen (Owen, 29 December: no circle on the floor for it): "Decorate" in a house of one's own, "Buy" in one that is for sale. The key B does the same; everywhere else B stays the bag.
using UnityEngine;

namespace SpireTest
{
    public static partial class Menus
    {
        static int houseAt = -1, houseIs; static int HouseNow { get { if (houseAt != Time.frameCount) { houseAt = Time.frameCount; houseIs = HouseNow_; } return houseIs; } } /* HUD-LAY: looked up once in every picture */ static int HouseNow_ { get { return Nest.On || Folk.Sitting != null || Game.I == null || Game.I.hero == null || Game.I.hero.down ? 0 : Inside.House; } }
        static void HouseAct(int k) { if (k == 2) Nest.Start(); else if (k == 1) Inside.I.Deal(); }
        static bool HouseKey() { if (!MKeys.Down(MKey.BagToo) || Boxes.Uses(MKeys.K[(int)MKey.BagToo])) return false; int k = HouseNow; if (k != 1 && k != 2) return false; HouseAct(k); return true; }
        // below it, in a house of one's own: what it costs a month (HomeFee.cs)
        static void FeeButton(float x, float y)
        {
            var h = Home.Mine(Inside.HouseLot.room); if (h == null || h.pu <= 0) return; long now = Home.Now; bool late = h.pu > 0 && now >= h.pu; string s = late ? "Not paid: pay for the house" : "Paid until " + HomeFee.Day(h.pu); float w = Mx.Wide(s, 19, Mx.Bold) + 76; bool o = In.Loose && Mx.Over(x, y, w, 50); Mx.Nine("plaque", x, y, w, 50, 60, 31, o ? new Color(1, .95f, .82f) : Color.white, 50, 27); Mx.Text(x + 38, y - 1, w - 70, 50, s, 19, late ? Mx.Rose : Mx.Cream, TextAnchor.MiddleLeft, Mx.Bold); if (o && Mx.Click) { Mx.TakeClick(); int r = Inside.HouseLot.room; Game.Next = () => HomeFee.Ask(r); }
        }
        // on the left, half way up, where nothing else of the screen lies
        static void HouseButton()
        {
            if (win != SpireTest.Win.None) return; Visits.Label(40, H * .44f); /* NET-VISIT */ int k = HouseNow; if (k != 1 && k != 2) return; string s = k == 2 ? "Decorate" : "Buy for " + Home.N(Inside.HouseLot.price) + " marks"; float w = Mx.Wide(s, 23, Mx.Bold) + 122, x = 40, y = H * .44f; bool key = !Boxes.Uses(MKeys.K[(int)MKey.BagToo]);
            bool o = In.Loose && Mx.Over(x, y, w, 60); Mx.Nine("plaque", x, y, w, 60, 60, 31, o ? new Color(1, .95f, .82f) : Color.white, 50, 27); if (key) Mx.KeyCap(x + 34, y + 12, "B", 36); Mx.Text(x + (key ? 82 : 40), y - 1, w - 110, 60, s, 23, Mx.Cream, TextAnchor.MiddleLeft, Mx.Bold); if (o && Mx.Click) { Mx.TakeClick(); int q = k; Game.Next = () => HouseAct(q); } if (k == 2) { FeeButton(x, y + 72); Visits.Button(x, y + 132); /* NET-VISIT: Solo, Friends only, Public */ }
        }
    }
}
