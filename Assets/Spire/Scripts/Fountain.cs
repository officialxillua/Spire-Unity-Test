// The water of the great fountain in the middle of the town, as the first Spire had it: sheets that fall from both bowls, four jets from the golden fish, eight from the rim,
// rings that run out over the basin and lights round the crystal. The pools are clear down to a tiled floor with wishes on it. Its look follows Water.cs, like all water.
// The stone, the fish and the crystal belong to the town model and stay as they are; only its old, still water and its old coins are taken out.
using UnityEngine;

namespace SpireTest
{
    public static class Fountain
    {
        const int Corners = 175858;
        // first corner and number of corners of every old piece in the model "town"
        static readonly int[] Old = { 24674, 294, 29520, 222, 30264, 174, 43832, 54, 43886, 54, 43940, 54, 43994, 54, 44048, 54, 44102, 54, 44156, 54, 44210, 54, 44264, 54, 44318, 54, 44372, 54, 44426, 54, 44480, 54, 44534, 54, 44588, 54, 44642, 54, 44696, 54, 44750, 54, 44804, 54, 44858, 54, 44912, 54, 44966, 54, 45020, 54, 45074, 54, 45128, 54, 45182, 54, 45236, 54, 45290, 54, 45344, 54, 45398, 54, 45452, 54, 45506, 54, 45560, 54, 45614, 54, 45668, 54, 45722, 54, 45776, 54, 45830, 54, 45884, 54, 45938, 54, 45992, 54, 46046, 54, 46100, 54, 46154, 54, 46208, 54, 46262, 54, 46316, 54, 46370, 54, 46424, 54, 46478, 54, 46532, 54, 46586, 54, 46640, 54, 46694, 54, 46748, 54, 46802, 54, 46856, 54, 46910, 54, 46964, 54, 47018, 54, 47072, 54, 47126, 54, 47180, 54, 47234, 54 };

        public static void City(Transform city)
        {
            if (!city) return; MeshFilter town = null; foreach (var f in city.GetComponentsInChildren<MeshFilter>(true)) if (f.name == "town") { town = f; break; } if (town && town.transform.Find("Fountain water")) return;
            if (!town || !town.sharedMesh || !town.sharedMesh.isReadable || town.sharedMesh.vertexCount != Corners) { Debug.LogWarning("Spire: the town model has changed since the fountain was measured, so its old water stays. Scripts/Fountain.cs needs a new count."); return; }
            if (Water.Pools("fountain", town.transform, "Fountain water")) town.sharedMesh = Water.Without(town.sharedMesh, Old);
        }
    }
}
