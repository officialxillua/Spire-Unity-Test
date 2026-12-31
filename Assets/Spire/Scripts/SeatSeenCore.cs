// Seats for one each, the rule without Unity (Felix, 30 December). Nothing new goes over the line: a sitting player's place IS the seat's, and places are
// sent anyway. A seat is taken when another player is shown within reach of it. Who sits down where somebody already is, stands up again at once; if two
// sit down in the same moment (each PC sees the other only a moment later), the one with the lower number in the room keeps the seat.
using System;

namespace SpireTest
{
    public class SeatRule
    {
        public const float Reach = .45f, High = 1f; public const double Tie = .6; // how near a seat somebody counts as on it; for how long after sitting down a newcomer is "the same moment"
        double satAt = -1;
        /// is somebody at this spot on that seat?
        public static bool On(float dx, float dy, float dz) { return dx * dx + dz * dz < Reach * Reach && Math.Abs(dy) < High; }
        /// the hero sat down just now. thereAlready: another player is shown on that seat. false: he must stand up again (the other was first)
        public bool Sat(double now, bool thereAlready) { satAt = thereAlready ? -1 : now; return !thereAlready; }
        public void Up() { satAt = -1; }
        /// while he sits: another player (number his) is shown on the same seat. true: the hero must stand up
        public bool Yields(double now, int me, int his) { return satAt >= 0 && now - satAt < Tie && his < me; }
    }
}
