// Unity's menu Spire > Measure the game: the measurement of Measure.cs without a click in the game (Otto, 31 December: Owen is away from his PC, and only Unity's own menus can be reached there).
// Not in Play: it leaves a note for the game (Temp/spire-measure, as the picture scripts do), starts Play, and the game does the rest: takes the first hero of level 50 into the city, measures, writes
// Logs/spire-measure.txt and leaves Play. In Play already: it measures from where the hero stands, if he stands out in the open.
using System.IO;
using UnityEditor;
using UnityEngine;

namespace SpireTest
{
    public static class SpireMeasure
    {
        [MenuItem("Spire/Measure the game", priority = 27)] static void Go() { Go(false); }
        // step 6/05: the same with everything that the short run leaves out because it is answered (clouds, simple room shadows, menu frames, people in pieces, their photographs, the probe)
        [MenuItem("Spire/Measure everything", priority = 27)] static void GoAll() { Go(true); }
        static void Go(bool all)
        {
            if (Application.isPlaying)
            {
                if (Measure.On) Debug.Log("Spire: it is measuring already. Esc in the game stops it."); else if (Measure.Can) Measure.Go(all); else Debug.Log("Spire: to measure from here the hero has to stand out in the open, in the city or on Floor One. Or leave Play and choose this again: then it starts by itself.");
                return;
            }
            // a scene with changes that are not saved would ask a question here, and nobody is there to answer: then Play starts with the scene as it is
            if (!UnityEngine.SceneManagement.SceneManager.GetActiveScene().isDirty) SpireSetup.Open(); else Debug.Log("Spire: the open scene has changes that are not saved, so it is played as it is.");
            Directory.CreateDirectory("Temp"); File.WriteAllText(Measure.Flag, all ? "all" : ""); EditorApplication.isPlaying = true;
        }
    }
}
