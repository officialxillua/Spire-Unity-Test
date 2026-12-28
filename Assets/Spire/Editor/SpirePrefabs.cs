// Makes real prefabs out of the packed models: Assets/Spire/Resources/SpirePrefabs. The game takes whatever lies there before it builds anything itself,
// so a weapon, a creature, an arena or the city can be opened and changed by hand. Menu: Spire > Make the prefabs.
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace SpireTest
{
    public static class SpirePrefabs
    {
        const string Dir = "Assets/Spire/Resources/SpirePrefabs", MatDir = "Assets/Spire/Resources/SpireMats", ShelfDir = "Assets/Spire/Meshes";
        static MeshShelf shelf; static readonly Dictionary<Mesh, bool> put = new Dictionary<Mesh, bool>();
        static void Folder(string p) { if (!AssetDatabase.IsValidFolder(p)) { Folder(Path.GetDirectoryName(p).Replace('\\', '/')); AssetDatabase.CreateFolder(Path.GetDirectoryName(p).Replace('\\', '/'), Path.GetFileName(p)); } }
        static void Open(string name) { Folder(ShelfDir); string p = ShelfDir + "/" + name + ".asset"; AssetDatabase.DeleteAsset(p); shelf = ScriptableObject.CreateInstance<MeshShelf>(); AssetDatabase.CreateAsset(shelf, p); put.Clear(); }
        static Material Mat(string key, Material m) { Folder(MatDir); string p = MatDir + "/" + key + ".mat"; var a = AssetDatabase.LoadAssetAtPath<Material>(p); if (a) return a; a = new Material(m) { name = key }; AssetDatabase.CreateAsset(a, p); return a; }
        static void Save(GameObject g, string name)
        {
            foreach (var f in g.GetComponentsInChildren<MeshFilter>(true)) if (f.sharedMesh && !put.ContainsKey(f.sharedMesh)) { put[f.sharedMesh] = true; if (string.IsNullOrEmpty(f.sharedMesh.name)) f.sharedMesh.name = f.name; AssetDatabase.AddObjectToAsset(f.sharedMesh, shelf); }
            Folder(Dir); PrefabUtility.SaveAsPrefabAsset(g, Dir + "/" + name + ".prefab"); Object.DestroyImmediate(g);
        }
        [MenuItem("Spire/Make the prefabs", priority = 10)]
        public static void Make()
        {
            if (Application.isPlaying) return; AssetDatabase.DeleteAsset(Dir); AssetDatabase.DeleteAsset(MatDir); Geo.Reset(); DB.Load(); Looks.Init(); int n = 0; var fail = new List<string>();
            Material world = Mat("SpirePaint1", Mats.World), actor = Mat("SpirePaint2", Mats.Actor);
            System.Action<GameObject, Material> dress = (g, m) => { foreach (var r in g.GetComponentsInChildren<Renderer>(true)) r.sharedMaterial = m; };
            System.Action<string, System.Func<GameObject>, Material> one = (name, build, m) => { try { var g = build(); g.name = name; dress(g, m); Save(g, name); n++; } catch (System.Exception e) { fail.Add(name + ": " + e.Message); } };
            System.Func<string, GameObject> body = key => { var g = new GameObject(key); foreach (var p in Geo.Body(key)) { var q = Geo.Put(p.mesh, g.transform, Vector3.zero); q.name = p.bone + " " + (p.bone == 11 ? "right hand" : p.bone == 15 ? "left hand" : p.bone == 2 ? "head" : p.bone == 0 ? "hips" : p.bone == 1 ? "chest" : "part"); } return g; };
            try
            {
                Open("Weapons"); foreach (var k in Geo.Names("arm_")) one(k, () => body(k), actor); EditorUtility.DisplayProgressBar("Spire", "Creatures", .25f);
                Open("Creatures"); foreach (var k in Geo.Names("body_")) one(k, () => body(k), actor); EditorUtility.DisplayProgressBar("Spire", "Levels of the Spire", .45f);
                Open("Levels"); for (int f = 1; f <= 10; f++) { int j = f; one("Level " + f, () => Decor.Level(j, null), world); } one("Creator stage", () => Decor.Stage(null), world); one("Arena", () => { var g = new GameObject("Arena"); Geo.World("arena", g.transform); return g; }, world); EditorUtility.DisplayProgressBar("Spire", "The city", .65f);
                Open("City"); one("City", () => { var g = new GameObject("City"); Geo.World("town", g.transform); foreach (var k in Geo.Names("city_")) Geo.World(k, g.transform); Game.BuildTower(g.transform, new Vector3(0, -40, -520), 8); return g; }, world);
            }
            finally { EditorUtility.ClearProgressBar(); AssetDatabase.SaveAssets(); AssetDatabase.Refresh(); Geo.Reset(); }
            Directory.CreateDirectory("Self-test"); File.WriteAllText("Self-test/prefabs.txt", n + " prefabs\n" + string.Join("\n", fail)); Debug.Log("Spire: " + n + " prefabs made, " + fail.Count + " failed. They lie in " + Dir);
        }
    }
}
