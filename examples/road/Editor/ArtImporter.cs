using UnityEditor;
using UnityEngine;

namespace Example.Editor
{
    /// <summary>Import settings by file name, so files exported from ArtSource are right the first time.</summary>
    internal sealed class ArtImporter : AssetPostprocessor
    {
        private const string ArtRoot = "Assets/_Project/Art/";
        private const string PeopleRoot = ArtRoot + "Characters/";
        private const string AudioRoot = "Assets/_Project/Audio/";
        private const string IconRoot = "Assets/_Project/UI/Icons/";

        private void OnPreprocessTexture()
        {
            var importer = (TextureImporter)assetImporter;
            if (assetPath.StartsWith(IconRoot))
            {
                importer.alphaIsTransparency = true;
                importer.npotScale = TextureImporterNPOTScale.None;
                return;
            }
            if (!assetPath.StartsWith(ArtRoot)) return;

            if (assetPath.EndsWith("/SkyReflection.hdr"))
            {
                importer.textureShape = TextureImporterShape.TextureCube;
                importer.generateCubemap = TextureImporterGenerateCubemap.Cylindrical;
                var cube = new TextureImporterSettings();
                importer.ReadTextureSettings(cube);
                cube.cubemapConvolution = TextureImporterCubemapConvolution.Specular;
                importer.SetTextureSettings(cube);
                importer.filterMode = FilterMode.Trilinear;
                importer.maxTextureSize = 256;
                return;
            }

            var normal = assetPath.Contains("_Normal");
            var mask = assetPath.Contains("_Mask");
            var tiling = assetPath.StartsWith(ArtRoot + "Textures/");
            importer.textureType = normal ? TextureImporterType.NormalMap : TextureImporterType.Default;
            importer.sRGBTexture = !normal && !mask;
            importer.anisoLevel = tiling ? 8 : 4;

            var size = tiling && mask ? 1024 : 2048;
            var format = normal ? TextureImporterFormat.ASTC_5x5 : TextureImporterFormat.ASTC_6x6;
            if (assetPath.EndsWith("/Sky.jpg"))
            {
                importer.mipmapEnabled = false;
                importer.wrapModeV = TextureWrapMode.Clamp;
                size = 4096;
                format = TextureImporterFormat.ASTC_5x5;
            }
            else if (assetPath.Contains("/Foliage_") || assetPath.Contains("/Rice") || assetPath.EndsWith("_Hair_Base.png") || assetPath.EndsWith("_Vest_Base.png"))
            {
                // Keeps leaves and hair from thinning out in the distance.
                importer.mipMapsPreserveCoverage = true;
                importer.alphaTestReferenceValue = 0.4f;
                importer.alphaIsTransparency = true;
                importer.wrapModeV = TextureWrapMode.Clamp;
                format = TextureImporterFormat.ASTC_5x5;
            }
            else if (assetPath.EndsWith("/Puff.png") || assetPath.EndsWith("/ContactShadow.png"))
            {
                importer.alphaIsTransparency = true;
                importer.wrapMode = TextureWrapMode.Clamp;
            }

            importer.maxTextureSize = size;
            foreach (var platform in new[] { "Android", "iPhone" })
                importer.SetPlatformTextureSettings(new TextureImporterPlatformSettings
                {
                    name = platform,
                    overridden = true,
                    maxTextureSize = tiling && size == 2048 ? 1024 : size,
                    format = format
                });
        }

        private void OnPreprocessModel()
        {
            if (!assetPath.StartsWith(ArtRoot)) return;
            var importer = (ModelImporter)assetImporter;
            var people = assetPath.StartsWith(PeopleRoot);
            var motion = assetPath.StartsWith(PeopleRoot + "Motion/");
            importer.importAnimation = motion;
            importer.animationType = people ? ModelImporterAnimationType.Generic : ModelImporterAnimationType.None;
            if (people)
            {
                // Bones are found by name, so every person can play every clip.
                importer.avatarSetup = ModelImporterAvatarSetup.NoAvatar;
                importer.isReadable = !motion; // CharacterBuilder cuts the vest out of the body.
                importer.animationCompression = ModelImporterAnimationCompression.Off;
            }
            if (motion) importer.materialImportMode = ModelImporterMaterialImportMode.None;
            importer.importCameras = false;
            importer.importLights = false;
            importer.importBlendShapes = false;
            importer.importNormals = ModelImporterNormals.Import;
            importer.importTangents = ModelImporterTangents.CalculateMikk;
            importer.meshCompression = ModelImporterMeshCompression.Low;
        }

        private void OnPreprocessAudio()
        {
            if (!assetPath.StartsWith(AudioRoot)) return;
            var importer = (AudioImporter)assetImporter;
            var settings = importer.defaultSampleSettings;
            var ambience = assetPath.Contains("Village") || assetPath.Contains("Tension");
            settings.loadType = ambience ? AudioClipLoadType.CompressedInMemory : AudioClipLoadType.DecompressOnLoad;
            settings.compressionFormat = ambience ? AudioCompressionFormat.Vorbis : AudioCompressionFormat.ADPCM;
            settings.quality = 0.6f;
            importer.defaultSampleSettings = settings;
        }
    }
}
