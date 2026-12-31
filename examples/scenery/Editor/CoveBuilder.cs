using System.IO;
using System.Linq;
using Example.Core;
using Example.EditorTools;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Example.Scenery.EditorTools
{
    /// <summary>Makes the Cove scene and its materials. tools/unity.sh method Example.Scenery.EditorTools.CoveBuilder.Build</summary>
    public static class CoveBuilder
    {
        const string Folder = "Assets/Game/Cove/", Scene = "Assets/Game/Scenes/Cove.unity";

        public static void Build()
        {
            Directory.CreateDirectory(Folder); Directory.CreateDirectory("Assets/Game/Scenes"); AssetDatabase.Refresh();
            var fx = AssetDatabase.LoadAssetAtPath<EffectSettings>("Assets/Game/Settings/EffectSettings.asset");
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // Light first: low warm sun from the left, sky colour in the shadows, fog the colour of the horizon.
            var sky = new Color(0.66f, 0.47f, 0.46f);
            var sun = new GameObject("Sun").AddComponent<Light>(); sun.type = LightType.Directional; sun.color = new Color(1f, 0.74f, 0.5f); sun.intensity = 1.5f; sun.shadows = LightShadows.Soft; sun.transform.rotation = Quaternion.Euler(18f, 90f, 0f);
            RenderSettings.sun = sun;
            RenderSettings.ambientMode = AmbientMode.Trilight; RenderSettings.ambientSkyColor = new Color(0.42f, 0.45f, 0.62f); RenderSettings.ambientEquatorColor = new Color(0.55f, 0.42f, 0.40f); RenderSettings.ambientGroundColor = new Color(0.16f, 0.13f, 0.12f);
            RenderSettings.fog = true; RenderSettings.fogMode = FogMode.ExponentialSquared; RenderSettings.fogDensity = 0.008f; RenderSettings.fogColor = sky;

            var cam = new GameObject("Camera", typeof(Camera), typeof(AudioListener)) { tag = "MainCamera" }.GetComponent<Camera>();
            cam.transform.position = new Vector3(0f, 6f, -31f); cam.transform.rotation = Quaternion.LookRotation(new Vector3(0f, 5f, 0f) - cam.transform.position);
            cam.fieldOfView = 36f; cam.nearClipPlane = 0.3f; cam.farClipPlane = DrawMath.FogEnd(RenderSettings.fogDensity); cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = sky;
            cam.gameObject.AddComponent<UniversalAdditionalCameraData>().renderPostProcessing = true;
            var volume = new GameObject("Look").AddComponent<Volume>(); volume.isGlobal = true; volume.sharedProfile = ProjectSetup.Look(fx); ProjectSetup.AddGraphics(fx, volume, sun);

            var cove = new GameObject("Cove").AddComponent<Cove>(); cove.cam = cam;
            cove.rock = Surface("Rock", new Color(0.40f, 0.33f, 0.27f), 0.9f); cove.soil = Surface("Soil", new Color(0.17f, 0.17f, 0.08f), 0.95f); cove.wet = Surface("WetRock", new Color(0.14f, 0.12f, 0.11f), 0.6f);
            cove.white = Surface("White", new Color(0.82f, 0.79f, 0.73f), 0.8f); cove.red = Surface("Red", new Color(0.55f, 0.10f, 0.08f), 0.7f); cove.dark = Surface("Dark", new Color(0.09f, 0.08f, 0.09f), 0.5f);
            cove.glow = Surface("Lamp", new Color(0.9f, 0.7f, 0.4f), 0.4f, new Color(5f, 2.8f, 0.9f));
            cove.grass = Material("Grass", "Example/Scenery/GrassWind"); cove.grass.enableInstancing = true;
            cove.water = Material("Water", "Example/Scenery/Water");
            cove.shaft = Material("Sunbeam", "Example/Scenery/LightShaft"); cove.shaft.SetFloat("_Strength", 0.3f);
            cove.beam = Material("LampBeam", "Example/Scenery/LightShaft"); cove.beam.SetFloat("_Strength", 0.55f); cove.beam.SetFloat("_Forward", 0f); cove.beam.SetFloat("_FadeStart", 0.02f); cove.beam.SetFloat("_FadeEnd", 0.85f);
            foreach (var m in new[] { cove.grass, cove.water, cove.shaft, cove.beam }) EditorUtility.SetDirty(m);

            EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene(), Scene);
            EditorBuildSettings.scenes = EditorBuildSettings.scenes.Where(s => s.path != Scene).Append(new EditorBuildSettingsScene(Scene, true)).ToArray();
            AssetDatabase.SaveAssets(); Debug.Log("GAME COVE OK");
        }

        static Material Material(string name, string shader)
        {
            string path = Folder + name + ".mat"; var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null) { m = new Material(Shader.Find(shader)); AssetDatabase.CreateAsset(m, path); }
            return m;
        }

        static Material Surface(string name, Color colour, float roughness, Color glow = default)
        {
            var m = Material(name, "Game/Surface"); m.SetColor("_BaseColor", colour); m.SetFloat("_Roughness", roughness); m.SetColor("_Emission", glow); EditorUtility.SetDirty(m); return m;
        }
    }
}
