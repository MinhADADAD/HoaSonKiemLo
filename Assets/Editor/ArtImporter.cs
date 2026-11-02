using UnityEditor;
using UnityEngine;
// Hand-painted art: crisp, no mipmaps for UI, clamp wrap, generous max size.
public class ArtImporter:AssetPostprocessor
{
    void OnPreprocessTexture()
    {
        if(!assetPath.Contains("/Resources/Art/"))return;
        var t=(TextureImporter)assetImporter;
        t.textureType=TextureImporterType.Default;
        t.alphaIsTransparency=true;
        t.wrapMode=TextureWrapMode.Clamp;
        t.filterMode=FilterMode.Bilinear;
        t.npotScale=TextureImporterNPOTScale.None;
        t.maxTextureSize=2048;
        bool bg=assetPath.Contains("/Art/Bg/");
        t.mipmapEnabled=false;
        t.textureCompression=bg?TextureImporterCompression.CompressedHQ:TextureImporterCompression.Uncompressed;
        t.isReadable=false;
    }
}
