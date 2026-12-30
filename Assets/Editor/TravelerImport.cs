using System;
using System.IO;
using UnityEditor;
using UnityEngine;

// These FBX files are the same rest cages as the turntable, with the surface
// images split out so the player only carries the platform's GPU textures.
internal sealed class TravelerImport : AssetPostprocessor {
    // Reimport pre-wardrobe models so existing checkouts get the weave coordinates too.
    public override uint GetVersion()=>1;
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
    // Keep the weave in the garment's rest frame. Skinned vertices move
    // in the shader and UV0 shares the original, tightly packed body atlas.
    void OnPostprocessModel(GameObject root){
        if(!Traveler || !(assetPath.EndsWith("/Top.fbx",StringComparison.Ordinal) ||
                          assetPath.EndsWith("/Bottom.fbx",StringComparison.Ordinal)))return;
        var mesh=root.GetComponentInChildren<SkinnedMeshRenderer>(true).sharedMesh;
        var cloth=new System.Collections.Generic.List<Vector3>(mesh.vertexCount);
        foreach(var v in mesh.vertices)cloth.Add(new Vector3(v.x,v.z,-v.y));
        mesh.SetUVs(2,cloth);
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
