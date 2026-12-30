using System.IO;
using System.Linq;
using Example.Core;
using Example.EditorTools;
using Example.Gameplay;
using Example.Techniques.EditorTools;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Example.Performance.EditorTools
{
    /// <summary>
    /// A long street that needs all four ways of drawing less: ground and walls in pieces (culling), 150 dense statues with Mesh LOD, lamp posts with a LODGroup, sparks from a pool, and lamps that exist only in the lightmap.
    /// Grey on purpose: it is a test bench, not a look. Needs LightBaker.cs from examples/techniques. Build: tools/unity.sh method Example.Performance.EditorTools.StreetBuilder.Build
    /// </summary>
    public static class StreetBuilder
    {
        const string Folder = "Assets/Game/Street/", Scene = "Assets/Game/Scenes/Street.unity"; const float Length = 300f, Piece = 20f, Fov = 60f, FogDensity = 0.012f;

        public static void Build()
        {
            Directory.CreateDirectory(Folder); Directory.CreateDirectory("Assets/Game/Scenes"); AssetDatabase.Refresh(); var fx = AssetDatabase.LoadAssetAtPath<EffectSettings>("Assets/Game/Settings/EffectSettings.asset");
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single); Lightmapping.lightingDataAsset = null;
            Material stone = Mat("Stone", new Color(0.55f, 0.53f, 0.5f)), brick = Mat("Brick", new Color(0.6f, 0.42f, 0.34f)), iron = Mat("Iron", new Color(0.16f, 0.17f, 0.19f)), glow = Mat("Glow", Color.black, new Color(2.4f, 1.3f, 0.5f));
            var sun = new GameObject("Moon").AddComponent<Light>(); sun.type = LightType.Directional; sun.color = new Color(0.6f, 0.7f, 1f); sun.intensity = 0.35f; sun.shadows = LightShadows.Soft; sun.transform.rotation = Quaternion.Euler(50f, -40f, 0f);

            for (float z = 0f; z < Length; z += Piece)
            {
                var ground = Shape(PrimitiveType.Quad, "Ground", stone, new Vector3(0f, 0f, z + Piece / 2f), new Vector3(16f, Piece, 1f)); ground.transform.rotation = Quaternion.Euler(90f, 0f, 0f); LightBaker.Static(ground);
                foreach (float x in new[] { -8f, 8f }) LightBaker.Static(Shape(PrimitiveType.Cube, "Wall", brick, new Vector3(x, 2.5f, z + Piece / 2f), new Vector3(0.6f, 5f, Piece)));
            }

            var statue = Statue(); int n = 0;
            for (float z = 2f; z < Length; z += 4f) foreach (float x in new[] { -5.5f, 5.5f })
            {
                var g = new GameObject("Statue", typeof(MeshFilter), typeof(MeshRenderer)); g.GetComponent<MeshFilter>().sharedMesh = statue; g.GetComponent<MeshRenderer>().sharedMaterial = stone; g.transform.SetPositionAndRotation(new Vector3(x, 1.1f, z), Quaternion.Euler(0f, n++ * 67f, 0f));
                GameObjectUtility.SetStaticEditorFlags(g, StaticEditorFlags.ContributeGI); g.GetComponent<MeshRenderer>().receiveGI = ReceiveGI.LightProbes; // dense and round: probes light it well and cost no lightmap. Not batching static, or it would always be drawn in full detail
            }

            var live = Enumerable.Range(0, (int)(Length / 15f)).Select(i => Lamp(new Vector3(i % 2 == 0 ? -3.4f : 3.4f, 0f, 7f + i * 15f), iron, glow)).ToArray();
            LightBaker.Probes(new Bounds(new Vector3(0f, 0f, Length / 2f), new Vector3(12f, 0f, Length)), 4f);

            var camera = new GameObject("Camera", typeof(Camera), typeof(AudioListener)) { tag = "MainCamera" }.GetComponent<Camera>(); camera.transform.position = new Vector3(0f, 2.2f, 0f); camera.fieldOfView = Fov; camera.nearClipPlane = 0.1f; camera.farClipPlane = DrawMath.FogEnd(FogDensity); camera.clearFlags = CameraClearFlags.SolidColor; camera.backgroundColor = new Color(0.05f, 0.07f, 0.11f); camera.gameObject.AddComponent<UniversalAdditionalCameraData>().renderPostProcessing = true;
            RenderSettings.ambientMode = AmbientMode.Flat; RenderSettings.ambientLight = new Color(0.07f, 0.08f, 0.12f); RenderSettings.fog = true; RenderSettings.fogMode = FogMode.ExponentialSquared; RenderSettings.fogDensity = FogDensity; RenderSettings.fogColor = camera.backgroundColor;
            var volume = new GameObject("Look").AddComponent<Volume>(); volume.isGlobal = true; volume.sharedProfile = ProjectSetup.Look(fx); ProjectSetup.AddGraphics(fx, volume, sun);

            var spark = Shape(PrimitiveType.Cube, "Spark", glow, Vector3.zero, Vector3.one * 0.12f); spark.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off; var prefab = PrefabUtility.SaveAsPrefabAsset(spark, Folder + "Spark.prefab"); Object.DestroyImmediate(spark);
            var street = new GameObject("Street").AddComponent<Street>(); street.cam = camera; street.spark = prefab; street.liveLamps = live; street.length = Length;

            float area = Length * 16f + Length / Piece * 2f * (2f * (Piece * 5f + Piece * 0.6f + 5f * 0.6f)); int maps = DrawMath.LightmapCount(DrawMath.LightmapTexels(area, 8f), 1024); Debug.Log($"GAME STREET expected: {area:0} m2 x 8 x 8 texels = {maps} lightmaps, {maps * DrawMath.Megabytes(1024, 1024, 3.56f):0.0} MB on a phone");
            EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene(), Scene); LightBaker.Bake(sun, 8f, 32); EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene(), Scene);
            Debug.Log($"GAME STREET baked: {LightmapSettings.lightmaps.Length} lightmaps, sizes {string.Join(" ", LightmapSettings.lightmaps.Select(l => l.lightmapColor.width + "x" + l.lightmapColor.height + " " + l.lightmapColor.format))}; statue {string.Join(" ", Enumerable.Range(0, statue.lodCount).Select(i => statue.GetLod(0, i).indexCount / 3))} triangles");
            EditorBuildSettings.scenes = EditorBuildSettings.scenes.Where(s => s.path != Scene).Append(new EditorBuildSettingsScene(Scene, true)).ToArray(); AssetDatabase.SaveAssets(); Debug.Log("GAME STREET OK");
        }

        /// <summary>A baked lamp plus the same lamp live and switched off, for the comparison. A game ships only the first.</summary>
        static Light Lamp(Vector3 at, Material iron, Material glow)
        {
            var root = new GameObject("LampPost"); root.transform.position = at;
            Renderer[] Level(int i)
            {
                var post = Shape(i == 0 ? PrimitiveType.Capsule : PrimitiveType.Cube, "Post" + i, iron, at + Vector3.up * 1.6f, i == 0 ? new Vector3(0.16f, 1.6f, 0.16f) : new Vector3(0.14f, 3.2f, 0.14f));
                var head = Shape(i == 0 ? PrimitiveType.Sphere : PrimitiveType.Cube, "Head" + i, glow, at + Vector3.up * 3.4f, Vector3.one * (i == 0 ? 0.5f : 0.4f)); head.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
                post.transform.SetParent(root.transform, true); head.transform.SetParent(root.transform, true); return root.GetComponentsInChildren<Renderer>().Where(r => r.name.EndsWith(i.ToString())).ToArray();
            }
            Detail.Levels(root, Fov, (25f, Level(0)), (float.PositiveInfinity, Level(1)));
            Light Bulb(string name, LightmapBakeType type) { var l = new GameObject(name).AddComponent<Light>(); l.transform.SetParent(root.transform, false); l.transform.localPosition = new Vector3(0f, 3.4f, 0f); l.type = LightType.Point; l.color = new Color(1f, 0.6f, 0.28f); l.intensity = 9f; l.range = 11f; l.shadows = LightShadows.None; l.lightmapBakeType = type; return l; }
            Bulb("BakedLamp", LightmapBakeType.Baked); var live = Bulb("LiveLamp", LightmapBakeType.Realtime); live.enabled = false; return live;
        }

        static GameObject Shape(PrimitiveType type, string name, Material m, Vector3 at, Vector3 size) { var g = GameObject.CreatePrimitive(type); g.name = name; Object.DestroyImmediate(g.GetComponent<Collider>()); g.transform.position = at; g.transform.localScale = size; g.GetComponent<Renderer>().sharedMaterial = m; return g; }
        static Material Mat(string name, Color c, Color glow = default)
        {
            string path = Folder + name + ".mat"; var m = AssetDatabase.LoadAssetAtPath<Material>(path); if (m == null) { m = new Material(Shader.Find("Game/Surface")); AssetDatabase.CreateAsset(m, path); } m.SetColor("_BaseColor", c); m.SetColor("_Emission", glow); m.SetFloat("_Roughness", 0.8f); EditorUtility.SetDirty(m); return m;
        }

        /// <summary>About 20,000 triangles, like a scanned stone figure. An imported model gets the same with generateMeshLods in its import settings.</summary>
        static Mesh Statue()
        {
            const int around = 128, up = 80; var v = new Vector3[(around + 1) * (up + 1)]; var t = new int[around * up * 6]; int k = 0;
            for (int y = 0; y <= up; y++) for (int x = 0; x <= around; x++)
            {
                float a = x * Mathf.PI * 2f / around, h = y / (float)up, body = Mathf.Sin(h * Mathf.PI) * (0.55f + 0.25f * Mathf.Sin(h * 9f)) + 0.03f * Mathf.Sin(a * 9f + h * 20f) * Mathf.Sin(h * Mathf.PI); v[y * (around + 1) + x] = new Vector3(Mathf.Cos(a) * body, h * 2.2f - 1.1f, Mathf.Sin(a) * body);
                if (x == around || y == up) continue; int q = y * (around + 1) + x; foreach (int i in new[] { q, q + around + 1, q + 1, q + 1, q + around + 1, q + around + 2 }) t[k++] = i;
            }
            var m = new Mesh { name = "Statue", vertices = v, triangles = t }; m.RecalculateNormals(); m.RecalculateBounds(); MeshLodUtility.GenerateMeshLods(m, -1);
            string path = Folder + "Statue.asset"; AssetDatabase.DeleteAsset(path); AssetDatabase.CreateAsset(m, path); return m;
        }
    }
}
