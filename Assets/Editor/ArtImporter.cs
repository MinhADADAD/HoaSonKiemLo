using UnityEditor;
using UnityEngine;
// Hand-painted art: crisp, no mipmaps for UI, clamp wrap, generous max size.
public class ArtImporter:AssetPostprocessor
{
    void OnPreprocessTexture()
    {
        // bản pixel (Resources/ArtPixel): điểm ảnh sắc cạnh, không nén, không thu nhỏ
        if(assetPath.Contains("/Resources/ArtPixel/"))
        {
            var p=(TextureImporter)assetImporter;
            p.textureType=TextureImporterType.Default;p.alphaIsTransparency=true;p.wrapMode=TextureWrapMode.Clamp;
            p.filterMode=FilterMode.Point;p.npotScale=TextureImporterNPOTScale.None;p.maxTextureSize=4096;
            p.mipmapEnabled=false;p.textureCompression=TextureImporterCompression.Uncompressed;p.isReadable=false;
            return;
        }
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
