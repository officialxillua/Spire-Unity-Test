// Who is drawn when somebody is indoors: the rule, without Unity (Felix, 30 December). InsideSeen.cs asks the game the questions and gives the answers here.
// Every game says "indoors" with bit 128 of the flags of its place (houses, shops, the tavern, caves). Nothing else goes over the line: rooms stand in the
// world behind their doors, the same on every PC, so "is his spot in my room" is reckoned here.
namespace SpireTest
{
    public static class InsideRule
    {
        public const int Indoors = 128; // the bit in NetSnap.flags
        /// meIn: I am in a room or the tavern. meCave: I am in a cave. hisBit: he says he is indoors. inMine: his spot lies in the room I am in
        /// (for a house: only if he is in it as furnished by the same owner; for a cave: his spot lies in the cave I am in). byDoor: he stands just behind or before a door whose leaf is open
        public static bool Shows(bool meIn, bool meCave, bool hisBit, bool inMine, bool byDoor)
        {
            if (meCave) return hisBit && inMine;      // in a cave: who is in the same cave (its enemies are shared now); never in the great tower, which is each one's own
            if (meIn) return inMine || byDoor;        // indoors: who is in my room (an old game too: its spot says it), and who comes through the open door
            if (!hisBit) return true;                 // I am in the street, he does not say indoors: as ever (an old game indoors is seen as today)
            return byDoor;                            // he is indoors: only while he is in an open doorway
        }
    }
}
