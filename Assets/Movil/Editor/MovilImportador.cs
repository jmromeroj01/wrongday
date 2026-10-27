using UnityEditor;
using UnityEngine;

// Hace que cualquier imagen dentro de una carpeta "Movil" (por ejemplo Assets/Resources/Movil
// o Assets/Movil/Perfiles) se importe sola como Sprite, sin tener que tocar el Inspector.
public class MovilImportador : AssetPostprocessor
{
    void OnPreprocessTexture()
    {
        if (!assetPath.Contains("/Movil/"))
        {
            return;
        }

        TextureImporter ti = (TextureImporter)assetImporter;
        ti.textureType = TextureImporterType.Sprite;
        ti.spriteImportMode = SpriteImportMode.Single;
        ti.mipmapEnabled = false;
        ti.alphaIsTransparency = true;
        ti.filterMode = FilterMode.Bilinear;
        ti.maxTextureSize = 2048;
        ti.textureCompression = TextureImporterCompression.Uncompressed;
    }
}
