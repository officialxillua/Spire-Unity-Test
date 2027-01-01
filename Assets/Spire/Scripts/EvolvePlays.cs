// WHERE AN EVOLVED ABILITY GETS ITS PLAY. One line for each in Fill. As soon as it stands here, "Being made" is gone from its card and players can choose it; without it the name in EvolveNames.cs is only a name.
// The worked example with twenty finished ones is EvolveWarlock.cs: Sleeping hex (Trap) is a good one to read first. Its pictures: EvolvePic.cs and EvolveInk.cs.
//
//     Evolved.Make("S0-A", LongCrescent, "For enemies in a line", "Flies 11 m.");
//
//     static void LongCrescent(Hero p, Ev e) { e.Add(new KeyValuePair<float, Action>(.40f, () => p.Shoot(new Shot { a = p.a, sp = 20, pierce = true, dmg = 54, c = p.col }))); }
//
// id: from EvolveNames.cs. run: called once when the ability begins; it fills the list with moments, each a time in seconds of the movement and what happens then.
// After it, all may be left out: for whom it is, its numbers in words (both are shown on the card), fair (between players its damage counts so much; 1: as it is), plays (the name of another movement, DB.Moves, that the body plays instead: for a recording of its own).
// What is written in moves.json as blows of the movement (S0, S1, sk0, sk1, gk2, nk0, nk1, dk0, dk2, dT4, dT6, dT8, ik0) falls away for a version that has a run. Price, key, waiting time, upgrades and mastery stay those of the ability.
// To draw something else: Evolved.Id(hero) says which one he plays just now ("S0-A"), null if it is the ability as it was made. So a mark of the old recording can be left out, or another one drawn.
using System;
using System.Collections.Generic;
using UnityEngine;
using Ev = System.Collections.Generic.List<System.Collections.Generic.KeyValuePair<float, System.Action>>;

namespace SpireTest
{
    public static class EvolvePlays
    {
        public static void Fill()
        {
            // one line each, as above
        }
    }
}
