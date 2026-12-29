// What the abilities of Fiendcaller are called: like what they do, the names go with the pet that is out (what they do is in WarlockPets3.cs, Cinder's in WarlockPets6.cs). By Jerry Jr, for Owen.
using System.Collections.Generic;

namespace SpireTest
{
    public static partial class WarlockWays
    {
        // Cinder, Nettle, Grudge, Cairn, Hush
        static readonly Dictionary<string, string[]> Called_ = new Dictionary<string, string[]>
        {
            { "wl1_0", new[] { "Three fireballs", "Thorn volley", "Axe drop", "Chest beat", "Hush now" } },
            { "wl1_1", new[] { "Burn mark", "Thorn chase", "Break it", "Come here", "Behind you" } },
            { "wl1_2", new[] { "Fire line", "Thorn breath", "Axe sweep", "Dust stamp", "Deep breath" } },
            { "wl1_3", new[] { "Swap and burn", "Swap and sprout", "Swap and split", "Swap and stamp", "Swap and linger" } },
            { "wl1_4", new[] { "Feed the fire", "Feed the thorns", "Feed the rage", "Feed the stone", "Feed the light" } },
            { "wl1_5", new[] { "Fire leash", "Thorn leash", "Axe leash", "Stone leash", "Pale leash" } },
            { "wl1_6", new[] { "Hush on embers", "Two guests", "Call the others", "Call for Grudge", "Three of her" } },
            { "wl1_7", new[] { "Ring of fire", "Bristle", "Hold a grudge", "Stone hide", "Veil" } },
            { "wl1_8", new[] { "Fire, come home", "Thorns, come home", "Two leaps home", "Fly apart", "At your side" } },
            { "wl1_9", new[] { "Pit of fire", "Pit of thorns", "The last bite", "Cairn's pit", "The deep pit" } },
            { "wl1_10", new[] { "Gullet, alight", "Gullet, spitting", "Gullet, starving", "Gullet, the wall", "Gullet, mended" } }
        };
        /// the name of this ability with pet k beside him; null: it keeps the one it has
        static string CalledWith(string move, int k) { string[] n; return k > 0 && k < Pets.Length && Called_.TryGetValue(move, out n) ? n[k == Nettle_ ? CinderOn ? 0 : 1 : k] : null; }
        /// is it one of those that go with the pet, and is there one out?
        public static bool GoesWithPet(string move) { return PetOut > 0 && PetsOwn && move != null && Called_.ContainsKey(move); }
    }
}
