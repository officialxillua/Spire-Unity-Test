// Who is drawn when somebody is indoors (Felix, 30 December; steps 1 and 2 of the proposal). From the street nobody is drawn inside the walls, except
// in a doorway whose leaf stands open, so that one sees him walk in and be gone when the door has shut. Indoors only those in the same room are drawn
// (and their pets and fox), and whoever comes through the open door. A house of one's own is private: nobody else is shown in it. Caves hide friends.
// The rule is InsideRule (InsideSeenCore.cs); the open doors are DoorSeen's. Asked by NetPlay.Others, PetsSeen and LittleFox (marked NET-IN).
using UnityEngine;

namespace SpireTest
{
    public static class InsideSeen
    {
        /// the bit for one's own place (NetPlay.Stand)
        public static int Bit { get { return Inside.On || Inn.In || Cave.On ? InsideRule.Indoors : 0; } }
        /// is this player to be drawn, standing at this spot?
        public static bool Shows(NetPeer p, Vector3 at)
        {
            if (p == null || p.last == null) return false; if (DoorSeen.InWood(p.id, at)) return false; /* at a door that has no leaves here he is gone half a metre before the painted wood, and appears there */ bool room = Inside.On, inn = !room && Inn.In, cave = Cave.On, his = (p.last.flags & InsideRule.Indoors) != 0; if (!room && !inn && !cave && !his) return true;
            bool mine = cave ? Cave.Number < 100 && Cave.Holds(at) : room ? Inside.I.Holds(at, Visits.With(p.id)) : inn && Inn.Holds(at); return InsideRule.Shows(room || inn, cave, his, mine, !cave && DoorSeen.OpenAt(at, 3.4f));
        }
        public static bool Shows(NetPeer p) { return p != null && p.last != null && Shows(p, new Vector3(p.last.x, p.last.y, p.last.z)); }
    }
}
