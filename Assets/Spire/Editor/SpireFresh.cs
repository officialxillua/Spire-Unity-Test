// Every Play starts from nothing. The project was set to enter Play without loading the scripts anew. That is quicker, but whatever the game keeps in static fields
// then outlives the game before it (shapes that were thrown away long ago, a place one is no longer in), and the second Play broke in the great tower.
using UnityEditor;

namespace SpireTest
{
    [InitializeOnLoad]
    static class SpireFresh
    {
        static SpireFresh() { if ((EditorSettings.enterPlayModeOptions & EnterPlayModeOptions.DisableDomainReload) != 0) EditorSettings.enterPlayModeOptions &= ~EnterPlayModeOptions.DisableDomainReload; if (!PlayerSettings.enableFrameTimingStats) PlayerSettings.enableFrameTimingStats = true; /* the keeper of the frame rate has to know which is slower, the processor or the graphics card */ }
    }
}
