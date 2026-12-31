// About a fifth fewer nameless people in the city and the villages (Owen, 31 December). Whoever has a name, trades or gives a quest stays, and so do the pairs at the fires.
using System;

namespace SpireTest
{
    public static class Fewer
    {
        /// false: everybody is there again (read once, when the people are made)
        public static bool On = true;
        // 7 of the 33 citizens (27 and 28 stand together and talk), and every fifth walker of the villages
        static readonly int[] City = { 4, 9, 12, 14, 18, 27, 28 }, Land = { 10, 15, 26, 32, 39, 46, 71, 76 };
        public static bool Out(string n)
        {
            int k; if (!On || n == null) return false;
            if (n.StartsWith("Citizen ")) return int.TryParse(n.Substring(8), out k) && Array.IndexOf(City, k) >= 0;
            return n.StartsWith("walker ") && int.TryParse(n.Substring(7), out k) && Array.IndexOf(Land, k) >= 0;
        }
    }
}
