// The logo as the icon of the game: the whole picture for large sizes, a closer cut for small ones, where the letters could not be read.
using UnityEditor;
using UnityEditor.Build;
using UnityEngine;

namespace SpireTest
{
    [InitializeOnLoad]
    public static class SpireIcon
    {
        const string Big = "Assets/Spire/Art/spire_icon.png", Small = "Assets/Spire/Art/spire_icon_small.png";
        static SpireIcon() { EditorApplication.delayCall += () => { if (!Application.isPlaying && PlayerSettings.GetIcons(NamedBuildTarget.Standalone, IconKind.Any).Length == 0 || PlayerSettings.productName != "Spire") Set(); else { var q = PlayerSettings.GetIcons(NamedBuildTarget.Standalone, IconKind.Any); if (!Application.isPlaying && q.Length > 0 && q[0] == null) Set(); } }; }
        static Texture2D Pic(string p)
        {
            var i = AssetImporter.GetAtPath(p) as TextureImporter; if (i == null) return null; if (!i.alphaIsTransparency || i.mipmapEnabled || i.npotScale != TextureImporterNPOTScale.None) { i.textureType = TextureImporterType.Default; i.alphaIsTransparency = true; i.mipmapEnabled = false; i.npotScale = TextureImporterNPOTScale.None; i.textureCompression = TextureImporterCompression.Uncompressed; i.maxTextureSize = 1024; i.SaveAndReimport(); } return AssetDatabase.LoadAssetAtPath<Texture2D>(p);
        }
        [MenuItem("Spire/Set the game icon", priority = 11)]
        public static void Set()
        {
            Texture2D b = Pic(Big), s = Pic(Small); if (!b || !s) return; PlayerSettings.productName = "Spire"; var size = PlayerSettings.GetIconSizes(NamedBuildTarget.Standalone, IconKind.Any); var t = new Texture2D[size.Length]; for (int i = 0; i < t.Length; i++) t[i] = size[i] > 64 ? b : s; PlayerSettings.SetIcons(NamedBuildTarget.Standalone, t, IconKind.Any); PlayerSettings.SetIcons(NamedBuildTarget.Unknown, new[] { b }, IconKind.Any); AssetDatabase.SaveAssets(); Debug.Log("Spire: the logo is the icon of the game now.");
        }
    }
}
