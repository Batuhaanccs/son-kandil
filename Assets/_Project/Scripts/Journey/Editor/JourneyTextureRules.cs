using UnityEditor;
using UnityEngine;

namespace SonKandil.Journey.EditorTools
{
    /// <summary>Import rules for journey art: crisp texels everywhere, mip maps only on tiling surfaces.</summary>
    public sealed class JourneyTextureRules : AssetPostprocessor
    {
        private const string Folder = "Assets/_Project/Art/Journey/Textures/";

        private void OnPreprocessTexture()
        {
            if (!assetPath.StartsWith(Folder)) return;
            var importer = (TextureImporter)assetImporter;
            string name = System.IO.Path.GetFileNameWithoutExtension(assetPath);
            bool surface = name.StartsWith("t_");
            importer.textureType = name.StartsWith("ui_") ? TextureImporterType.Sprite : TextureImporterType.Default;
            if (name.StartsWith("ui_")) importer.spriteImportMode = SpriteImportMode.Single;
            importer.filterMode = FilterMode.Point;
            importer.mipmapEnabled = surface;
            importer.anisoLevel = surface ? 4 : 0;
            importer.wrapMode = surface ? TextureWrapMode.Repeat : TextureWrapMode.Clamp;
            importer.alphaIsTransparency = !surface && !name.EndsWith("_Emission");
            importer.npotScale = TextureImporterNPOTScale.None;
            importer.maxTextureSize = 2048;
            importer.textureCompression = surface ? TextureImporterCompression.CompressedHQ : TextureImporterCompression.Uncompressed;
        }
    }
}
