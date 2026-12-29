using UnityEditor;
using UnityEngine;

namespace RedHoodSurvivor.Editor
{
    /// <summary>
    /// Configures consistent import settings for the Mixamo 65-bone RedHood_Mixamo FBX (Generic 1:1 rig),
    /// legacy RedHood_Rossi FBX, and character albedo/normal textures.
    /// </summary>
    public class RedHoodModelImporter : AssetPostprocessor
    {
        private const string BossModelsDir = "Assets/Resources/Models/Bosses/";
        private const string MobModelsDir = "Assets/Resources/Models/Mobs/";
        private const string MixamoFbxPath = "Assets/Resources/Models/RedHood_Mixamo.fbx";
        private const string MixamoAlbedoPrefix = "Assets/Resources/Models/RedHood_Mixamo_Albedo";
        private const string LegacyFbxPath = "Assets/Resources/Models/RedHood_Rossi.fbx";
        private const string CharTexPrefix = "Assets/Resources/Models/RedHood_CharTex";
        private const string CharNormPrefix = "Assets/Resources/Models/RedHood_CharNormal";
        private const string CapeNormPrefix = "Assets/Resources/Models/RedHood_CapeNormal";
        private const string FacePrefix = "Assets/Resources/Models/RedHood_FaceTex";
        private const string EyeIrisPrefix = "Assets/Resources/Models/RedHood_EyeIris";
        private const string HairPrefix = "Assets/Resources/Models/RedHood_HairTex";
        private const string CapePrefix = "Assets/Resources/Models/RedHood_CapeTex";
        private const string SkirtPrefix = "Assets/Resources/Models/RedHood_SkirtTex";

        void OnPreprocessModel()
        {
            if (assetPath == MixamoFbxPath)
            {
                var importer = (ModelImporter)assetImporter;
                importer.useFileScale = true;
                importer.globalScale = 1.0f;
                importer.importBlendShapes = true;
                importer.importAnimation = true;
                importer.importCameras = false;
                importer.importLights = false;
                importer.animationType = ModelImporterAnimationType.Generic;
                importer.avatarSetup = ModelImporterAvatarSetup.NoAvatar;
                importer.animationCompression = ModelImporterAnimationCompression.Off;
                importer.isReadable = false;
                importer.importNormals = ModelImporterNormals.Import;
                importer.meshCompression = ModelImporterMeshCompression.Off;
                importer.materialImportMode = ModelImporterMaterialImportMode.ImportStandard;
                return;
            }

            if (assetPath.StartsWith(MobModelsDir, System.StringComparison.OrdinalIgnoreCase) && assetPath.EndsWith(".fbx", System.StringComparison.OrdinalIgnoreCase))
            {
                var importer = (ModelImporter)assetImporter;
                importer.globalScale = 1.0f;
                importer.useFileScale = true;
                importer.importBlendShapes = false;
                importer.importAnimation = false;
                importer.importCameras = false;
                importer.importLights = false;
                importer.animationType = ModelImporterAnimationType.None;
                importer.avatarSetup = ModelImporterAvatarSetup.NoAvatar;
                importer.isReadable = false;
                importer.importNormals = ModelImporterNormals.Import;
                importer.meshCompression = ModelImporterMeshCompression.Off;
                importer.materialImportMode = ModelImporterMaterialImportMode.None;
                return;
            }

            if (assetPath.StartsWith(BossModelsDir, System.StringComparison.OrdinalIgnoreCase) && assetPath.EndsWith(".fbx", System.StringComparison.OrdinalIgnoreCase))
            {
                var importer = (ModelImporter)assetImporter;
                importer.globalScale = 1.0f;
                importer.useFileScale = true;
                importer.importBlendShapes = false;
                importer.importAnimation = false;
                importer.importCameras = false;
                importer.importLights = false;
                importer.animationType = ModelImporterAnimationType.Generic;
                importer.avatarSetup = ModelImporterAvatarSetup.NoAvatar;
                importer.isReadable = false;
                importer.importNormals = ModelImporterNormals.Import;
                importer.meshCompression = ModelImporterMeshCompression.Off;
                importer.materialImportMode = ModelImporterMaterialImportMode.ImportStandard;
                return;
            }

            if (assetPath == LegacyFbxPath)
            {
                var importer = (ModelImporter)assetImporter;
                importer.globalScale = 1.0f;
                importer.useFileScale = true;
                importer.importBlendShapes = true;
                importer.importAnimation = false;
                importer.importCameras = false;
                importer.importLights = false;
                importer.animationType = ModelImporterAnimationType.Generic;
                importer.isReadable = false;
                importer.importNormals = ModelImporterNormals.Import;
                importer.meshCompression = ModelImporterMeshCompression.Off;
                importer.materialImportMode = ModelImporterMaterialImportMode.ImportStandard;
            }
        }

        void OnPreprocessAnimation()
        {
            if (assetPath != MixamoFbxPath) return;

            var importer = (ModelImporter)assetImporter;
            var defaults = importer.defaultClipAnimations;
            if (defaults == null || defaults.Length == 0) return;

            var clips = new ModelImporterClipAnimation[defaults.Length];
            for (int i = 0; i < defaults.Length; i++)
            {
                var c = defaults[i];
                string src = (c.takeName ?? c.name ?? "").ToLowerInvariant();
                if (src.Contains("idle"))
                {
                    c.name = "Idle";
                }
                else if (src.Contains("run"))
                {
                    c.name = "Running";
                }
                c.loopTime = true;
                c.loopPose = false;
                clips[i] = c;
            }
            importer.clipAnimations = clips;
        }

        void OnPreprocessTexture()
        {
            bool isNormal = assetPath.StartsWith(CharNormPrefix) || assetPath.StartsWith(CapeNormPrefix);
            if (isNormal)
            {
                var nImporter = (TextureImporter)assetImporter;
                nImporter.textureType = TextureImporterType.NormalMap;
                nImporter.mipmapEnabled = true;
                nImporter.maxTextureSize = 2048;
                nImporter.wrapMode = TextureWrapMode.Clamp;
                return;
            }

            if (assetPath.StartsWith(MobModelsDir, System.StringComparison.OrdinalIgnoreCase) && assetPath.EndsWith("_Albedo.png", System.StringComparison.OrdinalIgnoreCase))
            {
                var mImporter = (TextureImporter)assetImporter;
                mImporter.textureType = TextureImporterType.Default;
                mImporter.sRGBTexture = true;
                mImporter.mipmapEnabled = true;
                mImporter.maxTextureSize = 1024;
                mImporter.textureCompression = TextureImporterCompression.Compressed;
                mImporter.wrapMode = TextureWrapMode.Clamp;
                return;
            }

            bool is2K = assetPath.StartsWith(MixamoAlbedoPrefix)
                     || assetPath.StartsWith(CharTexPrefix)
                     || assetPath.StartsWith(CapePrefix)
                     || (assetPath.StartsWith(BossModelsDir) && assetPath.EndsWith("_Albedo.png", System.StringComparison.OrdinalIgnoreCase));
            bool isEye = assetPath.StartsWith(EyeIrisPrefix);
            bool isCharTex = is2K || assetPath.StartsWith(FacePrefix) || assetPath.StartsWith(HairPrefix) || assetPath.StartsWith(SkirtPrefix) || isEye;
            if (!isCharTex) return;

            var importer = (TextureImporter)assetImporter;
            importer.textureType = TextureImporterType.Default;
            importer.sRGBTexture = true;
            importer.mipmapEnabled = true;
            importer.maxTextureSize = is2K ? 2048 : (isEye ? 512 : 1024);
            importer.wrapMode = TextureWrapMode.Clamp;
        }
    }
}
