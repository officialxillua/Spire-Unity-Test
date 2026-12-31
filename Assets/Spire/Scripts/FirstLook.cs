// Which quality suits this computer. Asked only as long as the player has never saved a setting; from then on his own choice counts (Otto, 30 December).
// Up to now everybody began on High, and only the shine of the materials was left out on a weak graphics card.
using UnityEngine;

namespace SpireTest
{
    public static class FirstLook
    {
        static int found = -1;
        /// 0 light, 1 middle, 2 high. Never the highest: that is for the player to choose
        public static int Grade { get { if (found < 0) { found = For(SystemInfo.graphicsDeviceName, SystemInfo.graphicsMemorySize, SystemInfo.graphicsShaderLevel, SystemInfo.processorCount, SystemInfo.systemMemorySize); Debug.Log("Spire: " + SystemInfo.graphicsDeviceName + ", " + SystemInfo.graphicsMemorySize + " MB, " + SystemInfo.processorCount + " threads: quality " + new[] { "Low", "Medium", "High" }[found] + " suits it"); } return found; } }
        /// name and memory (MB) of the graphics card, what its shaders can do, threads of the processor, memory of the computer (MB)
        public static int For(string card, int mb, int shader, int threads, int ram)
        {
            string n = " " + (card ?? "").ToLowerInvariant().Replace("(tm)", " ").Replace("(r)", " ").Replace("  ", " ") + " "; bool amd = n.Contains("radeon") || n.Contains("amd "), nv = n.Contains("nvidia") || n.Contains("geforce") || n.Contains("quadro"); int g;
            // graphics inside the processor share the memory of the computer: what they report says nothing about how fast they are
            if (n.Contains("basic render") || n.Contains("llvmpipe") || n.Contains("swiftshader")) g = 0;
            else if (n.Contains("custom gpu") || n.Contains("vangogh") || n.Contains("van gogh")) g = 1; // Steam Deck and its like
            else if (n.Contains("intel")) g = Arc(n) ? By(mb) : n.Contains("arc ") || n.Contains("iris xe") ? 1 : 0;
            else if (amd && !n.Contains(" rx ") && !n.Contains(" pro ") && !n.Contains("radeon vii")) g = Has(n, "680m", "760m", "780m", "880m", "890m", "8060s") ? 1 : 0;
            else if (nv && Has(n, " mx1", " mx2", " mx3", " mx4", " mx5", "geforce 9", "geforce 8", "geforce gt ")) g = 0;
            else g = By(mb);
            if (shader < 45) g = 0; if (g > 0 && (threads < 4 || ram < 6000)) g--; return g;
        }
        static int By(int mb) { return mb < 2500 ? 0 : mb < 5500 ? 1 : 2; }
        // the cards of Intel that have memory of their own: Arc A380, A770, B580 ...
        static bool Arc(string n) { int i = n.IndexOf("arc "); return i >= 0 && i + 7 < n.Length && (n[i + 4] == 'a' || n[i + 4] == 'b') && char.IsDigit(n[i + 5]) && char.IsDigit(n[i + 6]) && char.IsDigit(n[i + 7]) && !n.Contains("arc b390") && !n.Contains("arc b370"); }
        static bool Has(string n, params string[] any) { foreach (var a in any) if (n.Contains(a)) return true; return false; }
    }
}
