#if UNITY_EDITOR
using UnityEditor;

// Resources/Sprites 以下のPNGを、ゲーム用 (無圧縮・ミップなし・透過あり) で取り込む
public class SpriteImportSettings : AssetPostprocessor
{
    void OnPreprocessTexture()
    {
        if (!assetPath.Replace('\\', '/').Contains("/Resources/Sprites/")) return;
        var ti = (TextureImporter)assetImporter;
        ti.textureType = TextureImporterType.Default;
        ti.alphaIsTransparency = true;
        ti.mipmapEnabled = false;
        ti.textureCompression = TextureImporterCompression.Uncompressed;
        ti.npotScale = TextureImporterNPOTScale.None;
        ti.wrapMode = UnityEngine.TextureWrapMode.Clamp;
        ti.filterMode = UnityEngine.FilterMode.Bilinear;
        ti.maxTextureSize = 2048;
        ti.isReadable = false;
    }
}
#endif
