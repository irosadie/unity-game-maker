using System.IO;
using Example.Core;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace Example.Techniques.EditorTools
{
    /// <summary>One HDRI file gives the sky, the surrounding light, the reflections and the direction and colour of the sun, so they always agree.</summary>
    public static class SkyFromHdri
    {
        /// <param name="limit">Brightest allowed sky pixel. The real sun is thousands of times brighter: it would set off the bloom and leave sparks in every reflection. The Light replaces it.</param>
        /// <param name="material">Name of the sky material. Every scene that turns the same picture differently needs its own, or it turns the sky of the other scene too and the sun there no longer fits.</param>
        /// <param name="turn">Degrees to turn the sky, to put the sun where the scene needs it.</param>
        public static Material Apply(string path, Light sun, float turn, float exposure, float sunStrength, float limit = 1.6f, string material = null)
        {
            var t = Import(path, true, false); var px = t.GetPixels(); Vector3 to = GraphicsMath.SunInSky(px, t.width, t.height, out Color color);
            string clean = Path.ChangeExtension(path, null) + "Clean.exr"; for (int i = 0; i < px.Length; i++) { float m = px[i].maxColorComponent; if (m > limit) px[i] *= limit / m; px[i].a = 1f; }
            var copy = new Texture2D(t.width, t.height, TextureFormat.RGBAHalf, false, true); copy.SetPixels(px); File.WriteAllBytes(clean, copy.EncodeToEXR(Texture2D.EXRFlags.CompressZIP)); Object.DestroyImmediate(copy);
            Import(path, false, false); AssetDatabase.ImportAsset(clean); t = Import(clean, false, true);
            string at = material != null ? Path.GetDirectoryName(path) + "/" + material + ".mat" : Path.ChangeExtension(path, ".mat"); var sky = AssetDatabase.LoadAssetAtPath<Material>(at); if (sky == null) { sky = new Material(Shader.Find("Skybox/Panoramic")); AssetDatabase.CreateAsset(sky, at); }
            sky.SetTexture("_MainTex", t); sky.SetFloat("_Rotation", turn); sky.SetFloat("_Exposure", exposure); sky.SetFloat("_Mapping", 1f); sky.SetFloat("_ImageType", 0f);
            to = Quaternion.Euler(0f, -turn, 0f) * to; // the skybox shader turns the view, so the picture turns the other way
            sun.transform.rotation = Quaternion.LookRotation(-to); sun.color = color; sun.intensity = sunStrength;
            RenderSettings.skybox = sky; RenderSettings.sun = sun; RenderSettings.ambientMode = AmbientMode.Skybox; RenderSettings.defaultReflectionMode = DefaultReflectionMode.Skybox; RenderSettings.defaultReflectionResolution = 256;
            Debug.Log($"SKY sun at height {Mathf.Asin(to.y) * Mathf.Rad2Deg:0} degrees, heading {Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg:0}, colour {color}");
            return sky;
        }

        /// <summary>The format is written out for every platform. With "automatic" the Android import cuts the brightness at 1: the sun disappears and is then found straight overhead.</summary>
        static Texture2D Import(string path, bool readable, bool compressed)
        {
            var i = (TextureImporter)AssetImporter.GetAtPath(path); i.isReadable = readable; i.mipmapEnabled = false; i.sRGBTexture = false; i.wrapModeU = TextureWrapMode.Repeat; i.wrapModeV = TextureWrapMode.Clamp; i.maxTextureSize = 4096;
            i.textureCompression = compressed ? TextureImporterCompression.CompressedHQ : TextureImporterCompression.Uncompressed;
            foreach (string platform in new[] { "Standalone", "Android", "iPhone" })
            {
                var s = i.GetPlatformTextureSettings(platform); s.overridden = true; bool phone = platform != "Standalone"; s.maxTextureSize = compressed && phone ? 2048 : 4096;
                s.format = !compressed ? TextureImporterFormat.RGBAHalf : phone ? TextureImporterFormat.ASTC_HDR_6x6 : TextureImporterFormat.BC6H; i.SetPlatformTextureSettings(s);
            }
            i.SaveAndReimport(); return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }
    }
}
