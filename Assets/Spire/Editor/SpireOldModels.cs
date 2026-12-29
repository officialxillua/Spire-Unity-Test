// The old characters, their hair and their outfits are not used any more: the people of SpirePeople and SpireWear have taken their place. This takes the old files out of the project, once,
// and lays them into "Before new characters/Old models" beside the Assets folder, from where they can be thrown away. It only runs when everything has compiled.
using System;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace SpireTest
{
    [InitializeOnLoad]
    static class SpireOldModels
    {
        const string Res = "Assets/Spire/Resources/", To = "Before new characters/Old models/";
        static SpireOldModels() { EditorApplication.delayCall += Go; }
        static void Go()
        {
            if (Application.isPlaying || Application.isBatchMode || EditorApplication.isCompiling || !File.Exists(Res + "SpireWear/list.txt")) return; int n = 0; long size = 0;
            try
            {
                foreach (var dir in new[] { "SpireGeo", "SpireSuits" })
                {
                    if (!Directory.Exists(Res + dir)) continue; foreach (var f in Directory.GetFiles(Res + dir))
                    {
                        string name = Path.GetFileName(f); if (name.EndsWith(".meta") || dir == "SpireGeo" && !name.StartsWith("pack_hero") && !name.StartsWith("pack_hair")) continue; Directory.CreateDirectory(To + dir); string to = To + dir + "/" + name; long l = new FileInfo(f).Length; if (!File.Exists(to)) File.Copy(f, to); if (new FileInfo(to).Length < l) continue;
                        if (AssetDatabase.DeleteAsset(Res + dir + "/" + name)) { n++; size += l; }
                    }
                }
                if (n > 0) { if (Directory.Exists(Res + "SpireSuits") && Directory.GetFiles(Res + "SpireSuits").Length == 0) AssetDatabase.DeleteAsset(Res + "SpireSuits"); Directory.CreateDirectory("Self-test"); File.WriteAllText("Self-test/old models.txt", DateTime.Now + ": " + n + " old files, " + (size >> 20) + " MB, moved to " + To); Debug.Log("Spire: the old characters are out of the project (" + n + " files)."); }
            }
            catch (Exception e) { Directory.CreateDirectory("Self-test"); File.WriteAllText("Self-test/old models.txt", DateTime.Now + ": " + e); Debug.LogException(e); }
        }
    }
}
