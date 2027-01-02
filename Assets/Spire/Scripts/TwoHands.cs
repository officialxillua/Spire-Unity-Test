// The left button strikes by itself (Owen, 1 January, 16:47: "they should be able to attack with just left click also"). Whoever wants can have it strike only while the right one is held, as it was for some hours. Only in the classic style: in the action style both buttons are keys of the combinations. Can be turned off under Settings, where the combat style is. By Jerry Jr.
using UnityEngine;

namespace SpireTest
{
    public static class TwoHands
    {
        static int on = -1; static int told; static float next;
        public static bool Needs { get { if (on < 0) on = PlayerPrefs.GetInt("spire.set.swings", 0); return on == 1; } set { on = value ? 1 : 0; PlayerPrefs.SetInt("spire.set.swings", on); PlayerPrefs.Save(); } }
        /// the crosshair shows only while the right button is held, whatever the left one does alone (Owen, 1 January, 13:44)
        public static bool Bare { get { return !In.Robot && !Combat.On; } }
        public static bool Rule { get { return Needs && !In.Robot && !Combat.On; } }
        /// pressed just now: also when the left one was down already and the right one comes to it
        public static bool Down(bool peace)
        {
            if (!Rule) return In.FireDown; if (In.Aim) return In.FireDown || In.RightDown && In.Fire;
            if (In.FireDown && !peace && told < 3 && Time.unscaledTime > next) { told++; next = Time.unscaledTime + 8; Hud.Note("Hold the right mouse button to attack", 1.8f); } return false;
        }
        /// the left button alone strikes nothing, but it pulls the weapon out (Owen, 1 January, 15:42). Only outside, where one fights; in the city there is H
        public static bool Pulls(Hero p) { return Rule && In.FireDown && !In.Aim && p.peace && !p.drawn && !p.down && Wild.On && !Steed.Riding && !Steed.Reins && !Steed.Behind && !Afloat.On && !Acts.On && Folk.Sitting == null && !Hud.Open; }
        public static bool Held { get { return In.Fire && (!Rule || In.Aim); } }
        /// how fast one walks with the right button held. It was half; now that every blow needs it, three quarters
        public static float Pace { get { return Bare ? .75f : .5f; } }
    }
}
