using System.IO;
using UnityEditor;
using UnityEngine;

namespace Example.Feedback.EditorTools
{
    /// <summary>Sound/texture import settings and material creation. Safe to rerun: tools/unity.sh method Example.Feedback.EditorTools.FeedbackAssets.Run</summary>
    public sealed class FeedbackAssets : AssetPostprocessor
    {
        const string Root = "Assets/Example/Feedback/Resources/Feedback/";

        void OnPreprocessAudio()
        {
            if (!assetPath.StartsWith(Root)) return;
            var a = (AudioImporter)assetImporter;
            bool music = assetPath.Contains("/Music/"), loop = assetPath.Contains("_loop"), brief = new FileInfo(assetPath).Length < 120000;
            a.forceToMono = false; a.loadInBackground = music;
            var s = a.defaultSampleSettings;
            s.preloadAudioData = !music;
            s.sampleRateSetting = AudioSampleRateSetting.PreserveSampleRate;
            // Short sounds (fish, tap, meow) must be instant: ADPCM. Music and long loops: Vorbis.
            if (music) { s.loadType = AudioClipLoadType.CompressedInMemory; s.compressionFormat = AudioCompressionFormat.Vorbis; s.quality = 0.80f; }
            else if (loop) { s.loadType = AudioClipLoadType.CompressedInMemory; s.compressionFormat = AudioCompressionFormat.Vorbis; s.quality = 0.5f; }
            else if (brief) { s.loadType = AudioClipLoadType.DecompressOnLoad; s.compressionFormat = AudioCompressionFormat.ADPCM; }
            else { s.loadType = AudioClipLoadType.DecompressOnLoad; s.compressionFormat = AudioCompressionFormat.Vorbis; s.quality = 0.6f; }
            a.defaultSampleSettings = s;
        }

        void OnPreprocessTexture()
        {
            if (!assetPath.StartsWith(Root)) return;
            var t = (TextureImporter)assetImporter;
            bool foam = assetPath.EndsWith("foam.png");
            t.textureType = TextureImporterType.Default; t.sRGBTexture = !foam; t.alphaIsTransparency = !foam;
            t.wrapMode = foam ? TextureWrapMode.Repeat : TextureWrapMode.Clamp;
            t.mipmapEnabled = true; t.filterMode = foam ? FilterMode.Trilinear : FilterMode.Bilinear; t.anisoLevel = foam ? 4 : 1;
            t.maxTextureSize = 512; t.textureCompression = TextureImporterCompression.CompressedHQ;
            foreach (var platform in new[] { "Android", "iPhone" })
                t.SetPlatformTextureSettings(new TextureImporterPlatformSettings { name = platform, overridden = true, maxTextureSize = 512, format = foam ? TextureImporterFormat.ASTC_5x5 : TextureImporterFormat.ASTC_4x4 });
        }

        [MenuItem("Example/Prepare Feedback Assets")]
        public static void Run()
        {
            AssetDatabase.ImportAsset(Root.TrimEnd('/'), ImportAssetOptions.ImportRecursive | ImportAssetOptions.ForceUpdate);
            var foam = AssetDatabase.LoadAssetAtPath<Texture2D>(Root + "Textures/foam.png");
            var atlas = AssetDatabase.LoadAssetAtPath<Texture2D>(Root + "Textures/atlas.png");
            Make("Alpha", "Particle", m => { m.SetTexture("_MainTex", atlas); m.SetFloat("_Add", 0); m.SetFloat("_Lit", 1); m.SetFloat("_Boost", 1.06f); m.SetFloat("_Lift", 0.7f); });
            Make("Add", "Particle", m => { m.SetTexture("_MainTex", atlas); m.SetFloat("_Add", 0.85f); m.SetFloat("_Lit", 0); m.SetFloat("_Boost", 1.15f); });
            Make("Wake", "Wake", m => m.SetTexture("_FoamTex", foam));
            Make("Decal", "Decal", m => m.SetTexture("_FoamTex", foam));
            Make("Sheet", "Sheet", m => m.SetTexture("_FoamTex", foam));
            Make("Lens", "Lens", m => m.SetTexture("_FoamTex", foam));
            Make("Trail", "Trail", m => m.SetTexture("_FoamTex", foam));
            Make("Rainbow", "Trail", m => { m.SetTexture("_FoamTex", foam); m.SetFloat("_Rainbow", 1); m.SetFloat("_Soft", 0.6f); });
            AssetDatabase.SaveAssets();
            foreach (var guid in AssetDatabase.FindAssets("t:AudioClip", new[] { Root + "Music" }))
            {
                var clip = AssetDatabase.LoadAssetAtPath<AudioClip>(AssetDatabase.GUIDToAssetPath(guid));
                Debug.Log($"EXAMPLE music {clip.name} {clip.samples} samples {clip.frequency} Hz");
            }
            Debug.Log("EXAMPLE FEEDBACK ASSETS OK");
        }

        static void Make(string name, string shader, System.Action<Material> fill)
        {
            string path = Root + "Materials/" + name + ".mat"; Directory.CreateDirectory(Path.GetDirectoryName(path));
            var s = AssetDatabase.LoadAssetAtPath<Shader>($"Assets/Example/Feedback/Shaders/Fx{shader}.shader");
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null) { m = new Material(s); AssetDatabase.CreateAsset(m, path); }
            m.shader = s; fill(m); EditorUtility.SetDirty(m);
        }
    }
}
