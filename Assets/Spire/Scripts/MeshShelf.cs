using UnityEngine;

namespace SpireTest
{
    // holds many meshes in one small file; the prefabs point into it
    [PreferBinarySerialization]
    public class MeshShelf : ScriptableObject { public string note = "Meshes of the Spire prefabs"; }
}
