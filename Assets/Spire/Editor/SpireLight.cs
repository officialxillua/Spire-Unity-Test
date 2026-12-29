// The pictures of outfits and weapons, light enough to be downloaded and to be on many people at once: 2048 across, well compressed (BC7).
// Menu Spire > Lighten the outfits. New pictures are taken in by themselves. What came of it: Self-test/light.txt.
using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace SpireTest
{
    public class SpireLight : AssetPostprocessor
    {
        const string Dir = "Assets/Spire/Resources/SpireWear/"; public const int Size = 2048;
        static bool Set(TextureImporter t)
        {
            var p = t.GetPlatformTextureSettings("Standalone"); if (p.overridden && p.maxTextureSize == Size && p.format == TextureImporterFormat.BC7) return false;
            p.overridden = true; p.maxTextureSize = Size; p.format = TextureImporterFormat.BC7; p.compressionQuality = 100; t.SetPlatformTextureSettings(p); return true;
        }
        void OnPreprocessTexture() { var q = assetPath.Replace('\\', '/'); if (q.StartsWith(Dir) && q.EndsWith(".jpg")) Set((TextureImporter)assetImporter); }
        [MenuItem("Spire/Lighten the outfits", priority = 28)]
        public static void All()
        {
            Directory.CreateDirectory("Self-test"); File.WriteAllText("Self-test/light.txt", "asked " + DateTime.Now.ToString("HH:mm:ss") + "\n"); int n = 0;
            try { AssetDatabase.StartAssetEditing(); foreach (var f in Directory.GetFiles(Dir, "*.jpg")) { var t = AssetImporter.GetAtPath(f.Replace('\\', '/')) as TextureImporter; if (t != null && Set(t)) { t.SaveAndReimport(); n++; } } }
            catch (Exception e) { File.AppendAllText("Self-test/light.txt", "ERROR " + e + "\n"); }
            finally { AssetDatabase.StopAssetEditing(); }
            var a = AssetDatabase.LoadAssetAtPath<Texture2D>(Dir + "wear_steel.jpg"); File.AppendAllText("Self-test/light.txt", "changed " + n + ", steel " + (a ? a.width + " " + a.format : "?") + " " + DateTime.Now.ToString("HH:mm:ss") + "\n");
        }
    }
}
