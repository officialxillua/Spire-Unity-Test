// What people say in a talk: the lines of the quest that is going on, one after the other, the answer to a choice, and how somebody greets since then. The lines stand in menus.json (say, r and res of a quest). By Billy.
// The talk itself is in MenusTown.cs. Without such lines everybody says his one sentence, as before.
using System.Collections.Generic;
using UnityEngine;

namespace SpireTest
{
    public static partial class Menus
    {
        static List<string> spoken = new List<string>(); static int spokenAt; static float spokenT;
        static void SpeakTo(string who) { Quests.Reply = null; spoken = Quests.Lines(who); spokenAt = 0; spokenT = 0; }
        static void SpeakOf(string quest, string who) { spoken = Quests.Lines(quest, who); spokenAt = 0; spokenT = age; }
        // what the keeper of a counter says about the quest that brings one there, in place of the usual
        static string aside; static void Overhear(ShopD s) { var L = Quests.Lines(string.IsNullOrEmpty(s.keeper) ? s.n : s.keeper); aside = L.Count > 0 ? L[0] : null; }
        /// the line for now
        static string Spoken(GiverD v, int work)
        {
            if (Quests.Reply != null) { spoken = new List<string> { Quests.Reply }; Quests.Reply = null; spokenAt = 0; spokenT = age; }
            if (spokenAt < spoken.Count) return spoken[spokenAt]; return (Quests.Greeting(v.n) ?? v.say) + (work == 0 ? " I have nothing for you now." : "");
        }
        /// on to the next line. False: that was the last one
        static bool SayNext() { if (spokenAt + 1 >= spoken.Count) return false; spokenAt++; spokenT = age; Sfx.Play("tick", .5f); return true; }
        /// while there is more to say: only going on or leaving, and the page of the quest waits
        static bool MoreToSay(float x, float y)
        {
            if (spokenAt + 1 >= spoken.Count) return false; fresh = ""; if (Mx.Btn(x, y, 220, 54, "Go on", true, true, 22)) SayNext(); else if (Mx.Btn(x + 236, y, 220, 54, "Goodbye", false, true, 21)) Close(); else Foot("E", "go on", "Esc", "leave"); return true;
        }
    }
}
