// Seats for one each (Felix, 30 December): shops, tavern, casino, houses one visits. A seat another player sits on is not offered; who sits down
// on one all the same (the tavern's offer does not say which chair) stands up again; two in the same moment: the lower number keeps it.
// From the places already sent (a sitting player stands exactly on his seat), so nothing new goes over the line and old games are counted too.
// Asked by Game.cs (one marked line NET-SEAT) when it picks what to offer.
using UnityEngine;

namespace SpireTest
{
    public static class SeatSeen
    {
        static readonly SeatRule rule = new SeatRule(); static Folk.Seat mine;
        static int Sitter(Vector3 seat) { var r = NetPlay.Live; var n = NetPlay.I; if (r == null || !n) return 0; int best = 0; foreach (var p in r.Peers.Values) { var at = n.Where(p.id); if (at.HasValue && SeatRule.On(at.Value.x - seat.x, at.Value.y - seat.y, at.Value.z - seat.z) && (best == 0 || p.id < best)) best = p.id; } return best; }
        /// an offer to sit down where somebody else sits is not made
        public static bool Taken(Spot s) { return s != null && s.say == "Sit down" && Sitter(s.p) != 0; }

        [DefaultExecutionOrder(221)]
        class Keeper : MonoBehaviour
        {
            [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)] static void Boot() { mine = null; rule.Up(); if (Application.isBatchMode) return; var g = new GameObject("Seats for one each"); DontDestroyOnLoad(g); g.AddComponent<Keeper>(); }
            void LateUpdate()
            {
                var s = Folk.Sitting; if (s == null) { if (mine != null) { mine = null; rule.Up(); } return; } var r = NetPlay.Live; var H = Game.I ? Game.I.hero : null; if (r == null || H == null) { mine = s; return; }
                int his = Sitter(s.p); bool up = false; if (s != mine) { mine = s; up = !rule.Sat(Time.unscaledTimeAsDouble, his != 0); } else if (his != 0) up = rule.Yields(Time.unscaledTimeAsDouble, r.Me, his);
                if (up) { Folk.Sitting = null; mine = null; rule.Up(); H.pos = s.p + new Vector3(Mathf.Sin(s.a), 0, Mathf.Cos(s.a)) * .75f; Menus.Say("Somebody sits there"); }
            }
        }
    }
}
