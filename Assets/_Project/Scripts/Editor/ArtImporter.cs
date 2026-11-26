using UnityEditor;

namespace CozyGame.EditorTools
{
    /// <summary>
    /// Import settings for the painted art in Resources/Art: keep the exact pixel size (no
    /// power-of-two rescale, so picture coordinates stay valid), mipmaps for smooth scaling,
    /// high-quality compression and transparent edges.
    /// </summary>
    public sealed class ArtImporter : AssetPostprocessor
    {
        /// <summary>Bump when these settings change, so Unity reimports the pictures.</summary>
        public override uint GetVersion() => 3;

        void OnPreprocessTexture()
        {
            if (!assetPath.Replace('\\', '/').Contains("/Resources/Art/")) return;
            var t = (TextureImporter)assetImporter;
            t.textureType = TextureImporterType.Default;
            t.npotScale = TextureImporterNPOTScale.None;
            t.mipmapEnabled = true;
            t.alphaIsTransparency = true;
            t.alphaSource = TextureImporterAlphaSource.FromInput;
            t.wrapMode = UnityEngine.TextureWrapMode.Clamp;
            t.filterMode = UnityEngine.FilterMode.Trilinear;
            t.maxTextureSize = 4096;
            t.textureCompression = TextureImporterCompression.CompressedHQ;
            // Character and cat sheets are read on the CPU (recolored per look); keep them exact.
            bool sheet = assetPath.Contains("/Art/People/") || assetPath.Contains("/Art/Cat/");
            t.isReadable = sheet;
            if (sheet)
            {
                t.textureCompression = TextureImporterCompression.Uncompressed;
                t.mipmapEnabled = !assetPath.EndsWith("Mask.png");
                t.sRGBTexture = !assetPath.EndsWith("Mask.png");
                if (assetPath.EndsWith("Mask.png")) t.filterMode = UnityEngine.FilterMode.Point;
            }
        }
    }
}
