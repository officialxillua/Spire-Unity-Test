// The painted cloth of the outfits (Resources/SpireWear/*.jpg): kept as it is painted, in the colours of the screen, for SpireWear.shader.
using UnityEditor;
using UnityEngine;

namespace SpireTest
{
    class SpireWearPaint : AssetPostprocessor
    {
        void OnPreprocessTexture()
        {
            if (!assetPath.Contains("Resources/SpireWear/")) return; var t = (TextureImporter)assetImporter; t.textureType = TextureImporterType.Default; t.sRGBTexture = false; t.alphaSource = TextureImporterAlphaSource.None; t.npotScale = TextureImporterNPOTScale.None; t.maxTextureSize = 4096; t.textureCompression = TextureImporterCompression.CompressedHQ; t.mipmapEnabled = true; t.anisoLevel = 4; t.wrapMode = TextureWrapMode.Clamp; t.filterMode = FilterMode.Trilinear;
        }
    }
}
