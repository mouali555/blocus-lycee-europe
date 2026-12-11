using UnityEditor;
using UnityEngine;

namespace CoeurDePierre.EditorTools
{
    /// <summary>Règle automatiquement l'import des images et des sons du jeu.</summary>
    public class GameImportSettings : AssetPostprocessor
    {
        const string Root = "Assets/Game/Resources/";

        void OnPreprocessTexture()
        {
            if (!assetPath.StartsWith(Root)) return;
            var ti = (TextureImporter)assetImporter;
            ti.textureType = TextureImporterType.Sprite;   // garde les proportions d'origine
            ti.spriteImportMode = SpriteImportMode.Single;
            ti.mipmapEnabled = false;
            ti.alphaIsTransparency = true;
            bool big = assetPath.Contains("/Arena/") || assetPath.Contains("/Boards/") || assetPath.Contains("/Menu/");
            ti.maxTextureSize = big ? 2048 : 1024;
            ti.textureCompression = TextureImporterCompression.CompressedHQ;
        }

        void OnPreprocessAudio()
        {
            if (!assetPath.StartsWith(Root)) return;
            var ai = (AudioImporter)assetImporter;
            var s = ai.defaultSampleSettings;
            if (assetPath.Contains("/Music/"))
            {
                s.loadType = AudioClipLoadType.Streaming;
                s.compressionFormat = AudioCompressionFormat.Vorbis;
                s.quality = 0.7f;
            }
            else
            {
                s.loadType = AudioClipLoadType.DecompressOnLoad;
                s.compressionFormat = AudioCompressionFormat.ADPCM;
            }
            ai.defaultSampleSettings = s;
        }
    }
}
