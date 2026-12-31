// What nobody can see is not drawn (Otto, steps 08 and 09).
// 08: While one stands in a room with the door shut, the street outside is switched off already: the houses of the city, the island, the trees, the grass and the crops (Inside.Street, InnDoor.Street; they say so with Isle.Off = 7).
// The people of the street were forgotten there. Towns.Tick leaves them alone while the eye is under a roof, so they stood still out there and were drawn all the same, behind the walls: body, outline, shadow.
// 09: Unity makes a copy of the half finished picture in every picture, for water that shows what lies beneath it. Only the lake, the streams and the sea read it (SpireLake, SpireStream, SpireSea).
// Where none of them can be drawn (nine of the ten levels of the Spire, practice, the arena of the duels, the creator, a room with its door shut) the copy is left out.
// This looks at the end of every picture, after the rooms have decided whether the street shows, and tells whoever has something out there. It decides nothing itself: it follows the rooms.
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace SpireTest
{
    [DefaultExecutionOrder(900)] public class Unseen : MonoBehaviour
    {
        /// false: everything is drawn as before step 08, for comparing
        public static bool On = true;
        /// the street cannot be seen in this picture: the eye is in a room and its door is shut
        public static bool Street { get; private set; }
        /// water that reads the copy of the picture can be drawn in this picture
        public static bool Water { get; private set; }
        static Unseen me; static Camera cam; static UniversalAdditionalCameraData data; static int copy = -1;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)] static void Boot() { if (me) return; var g = new GameObject("Unseen"); DontDestroyOnLoad(g); me = g.AddComponent<Unseen>(); }
        // after Inside.LateUpdate and Inn.Tick (both set Isle.Off), before anything is drawn
        void LateUpdate()
        {
            using var mark_ = Mark_.Seen.Auto(); /* Otto 5/03: a mark for the profiler, nothing else */
            Street = On && Game.I && Game.Now == Mode.City && !Cave.On && Inside.Roofed && (Isle.Off & 7) == 7; Towns.Street(!Street);
            // the lake and the streams belong to the island, and are switched off with the street; a sea lies in one level of the Spire
            bool water = !Street && Isle.I && Isle.I.gameObject.activeInHierarchy; if (!Street) foreach (var w in SeaWaves.All) if (w && w.gameObject.activeInHierarchy) water = true; Water = water; Copy(water || !On);
        }
        // the camera of the game alone; UsePipelineSettings is what it had (SampleScene), so nothing is lost when this is switched off
        static void Copy(bool need)
        {
            var c = Cam.C; if (!c) return; if (c != cam || !data) { cam = c; data = c.GetUniversalAdditionalCameraData(); copy = -1; }
            int k = need ? 1 : 0; if (k == copy || !data) return; copy = k; data.requiresColorOption = need ? CameraOverrideOption.UsePipelineSettings : CameraOverrideOption.Off;
        }
        void OnDestroy() { if (me == this) { Street = false; Towns.Street(true); Copy(true); } }
    }
}
