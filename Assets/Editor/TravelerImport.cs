using System;
using System.IO;
using UnityEditor;
using UnityEngine;

// These FBX files are the same rest cages as the turntable, with the surface
// images split out so the player only carries the platform's GPU textures.
internal sealed class TravelerImport : AssetPostprocessor {
    bool Traveler => assetPath.StartsWith("Assets/Resources/Travelers/",StringComparison.Ordinal);
    void OnPreprocessModel(){
        if(!Traveler)return;
        var f=(ModelImporter)assetImporter;
        f.animationType=ModelImporterAnimationType.Generic;
        f.avatarSetup=ModelImporterAvatarSetup.NoAvatar;
        f.importAnimation=false;
        f.importBlendShapes=true;
        f.importBlendShapeNormals=ModelImporterNormals.Import;
        f.importNormals=ModelImporterNormals.Import;
        f.importTangents=ModelImporterTangents.None;
        f.importLights=f.importCameras=false;
        f.materialImportMode=ModelImporterMaterialImportMode.None;
        f.meshCompression=ModelImporterMeshCompression.Off;
        f.isReadable=false;
        f.optimizeGameObjects=false;
        f.weldVertices=false;
    }
    void OnPreprocessTexture(){
        if(!Traveler)return;
        var tex=(TextureImporter)assetImporter;
        string map=Path.GetFileNameWithoutExtension(assetPath);
        tex.textureType=TextureImporterType.Default;
        tex.sRGBTexture=true;
        tex.alphaIsTransparency=false;
        tex.alphaSource=map=="Wing"||map=="Hair"?TextureImporterAlphaSource.FromInput:TextureImporterAlphaSource.None;
        tex.wrapMode=TextureWrapMode.Clamp;
        tex.filterMode=FilterMode.Trilinear;
        tex.anisoLevel=4;
        tex.mipmapEnabled=true;
        // Keep the full fabric atlas for piping, cuffs and the removable
        // surfaces. All three renderers still share a single GPU texture.
        tex.maxTextureSize=map=="Body"?4096:2048;
        tex.mipMapBias=-.18f;
        tex.textureCompression=TextureImporterCompression.CompressedHQ;
    }
}
