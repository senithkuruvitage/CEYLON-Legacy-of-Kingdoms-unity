using UnityEditor;
using UnityEngine;
internal sealed class CeylonTuskerImport : AssetPostprocessor
{
    void OnPreprocessTexture(){if(!assetPath.Contains("/Wildlife/TuskerMaps/")&&!assetPath.Contains("/Wildlife/CalfMaps/"))return;var t=(TextureImporter)assetImporter;t.maxTextureSize=2048;if(assetPath.EndsWith("/Normal.png")){t.textureType=TextureImporterType.NormalMap;t.sRGBTexture=false;}else if(!assetPath.EndsWith("/BaseColor.png"))t.sRGBTexture=false;}
}
