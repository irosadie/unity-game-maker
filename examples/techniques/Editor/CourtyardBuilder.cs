using System.IO;
using System.Linq;
using Example.Core;
using Example.EditorTools;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Example.Techniques.EditorTools
{
    /// <summary>Builds the temple courtyard after rain. Run make_assets.py and "setup" first, then: tools/unity.sh method Example.Techniques.EditorTools.CourtyardBuilder.Build</summary>
    public static class CourtyardBuilder
    {
        const string Art = "Assets/Game/Courtyard/", Scene = "Assets/Game/Scenes/Courtyard.unity";
        const float Cutoff = 0.45f; // one number for the picture, its shadow and its mipmaps
        static Material floor, wall, wood, post, leaves, lattice, cloth, flat;

        public static void Build()
        {
            Import(); var fx = AssetDatabase.LoadAssetAtPath<EffectSettings>("Assets/Game/Settings/EffectSettings.asset");
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single); Lightmapping.lightingDataAsset = null;
            var sun = new GameObject("Sun").AddComponent<Light>(); sun.type = LightType.Directional; sun.shadows = LightShadows.Soft; sun.shadowBias = 0.6f; sun.shadowNormalBias = 0.4f; sun.gameObject.AddComponent<UniversalAdditionalLightData>().usePipelineSettings = false; // without this the light's own bias is ignored
            SkyFromHdri.Apply(Art + "Sky.hdr", sun, 0f, 0.7f, 2.6f); float heading = Mathf.Atan2(-sun.transform.forward.x, -sun.transform.forward.z) * Mathf.Rad2Deg;
            SkyFromHdri.Apply(Art + "Sky.hdr", sun, heading - 38f, 0.7f, 2.6f); // the sun stands behind the scene on the right, so leaves and cloth are lit from behind

            floor = Mat("Floor", 2f, 1f); floor.EnableKeyword("_WET"); floor.EnableKeyword("_SCREEN_REFLECTION"); floor.SetFloat("_Wet", 1); floor.SetFloat("_ScreenReflection", 1); floor.SetFloat("_PuddleSize", 2.6f); floor.renderQueue = 3000;
            wall = Mat("Wall", 2f, 1f); wood = Mat("Wood", 1.8f, 0.9f); post = new Material(wood); post.SetFloat("_Turn", 1); post = Save(post, "WoodUpright");
            leaves = Cut("Leaves", Cutoff, new Color(0.75f, 0.95f, 0.3f)); lattice = Cut("Lattice", Cutoff, Color.black);
            cloth = Mat("Cloth", 0f, 0.95f); cloth.SetColor("_BaseColor", new Color(0.75f, 0.12f, 0.06f)); cloth.EnableKeyword("_TRANSLUCENT"); cloth.SetFloat("_Translucent", 1); cloth.SetColor("_Through", new Color(1f, 0.55f, 0.3f)); cloth.SetFloat("_Cull", 0); cloth.SetColor("_Emission", new Color(1.7f, 0.33f, 0.07f));
            flat = Mat("Walker", 0f, 0.6f); flat.SetColor("_BaseColor", new Color(0.8f, 0.55f, 0.3f));

            // --- buildings, baked ---
            Slab(new Vector3(-3f, 0f, 1f), new Vector2(18f, 18f)); Slab(new Vector3(10.5f, 0f, -4f), new Vector2(9f, 8f)); Slab(new Vector3(10.5f, 0f, 8f), new Vector2(9f, 4f));
            var field = Mat("Field", 0f, 1f); field.SetColor("_BaseColor", new Color(0.1f, 0.12f, 0.07f)); foreach (var g in new[] { Box("Field", field, new Vector3(0f, -1.4f, 40f), new Vector3(220f, 0.2f, 130f)), Box("FieldNear", field, new Vector3(0f, -0.35f, 33f), new Vector3(200f, 0.3f, 46f)) }) LightBaker.Static(g, 0.02f); // huge and plain: baking it finely took four times as long
            Box("PondFloor", wall, new Vector3(10.5f, -1.2f, 3f), new Vector3(9f, 0.2f, 6f));
            foreach (var (p, s) in new[] { (new Vector3(10.5f, 0.12f, 0.15f), new Vector3(9f, 0.5f, 0.3f)), (new Vector3(10.5f, 0.12f, 5.85f), new Vector3(9f, 0.5f, 0.3f)), (new Vector3(6.15f, 0.12f, 3f), new Vector3(0.3f, 0.5f, 6f)) }) Box("Rim", wall, p, s);
            var back = Box("MuralWall", wall, new Vector3(-5f, 2f, 7f), new Vector3(9f, 4f, 0.5f)); var side = Box("SideWall", wall, new Vector3(-9.3f, 2f, 3f), new Vector3(0.5f, 4f, 8.5f));
            foreach (float x in new[] { 1.6f, 5.2f }) { Box("Pillar", post, new Vector3(x, 2f, 6.8f), new Vector3(0.45f, 4f, 0.45f)); Box("Base", wall, new Vector3(x, 0.25f, 6.8f), new Vector3(0.9f, 0.5f, 0.9f)); }
            Box("Beam", wood, new Vector3(3.4f, 4.1f, 6.8f), new Vector3(5.6f, 0.35f, 0.6f)); Box("BeamLow", wood, new Vector3(3.4f, 3.3f, 6.8f), new Vector3(4.2f, 0.22f, 0.3f));
            for (int i = 0; i < 3; i++) Box("Step", wall, new Vector3(-6f, 0.12f + i * 0.24f, 5.6f + i * 0.4f), new Vector3(3f, 0.24f, 0.9f));
            Card("Fence", lattice, new Vector3(8f, 0.95f, 8.6f), new Vector2(1.9f, 1.9f), 0f); Card("Fence", lattice, new Vector3(9.9f, 0.95f, 8.6f), new Vector2(1.9f, 1.9f), 0f); Card("Fence", lattice, new Vector3(11.8f, 0.95f, 8.6f), new Vector2(1.9f, 1.9f), 0f);
            LightBaker.Probes(new Bounds(new Vector3(0f, 0f, 1f), new Vector3(18f, 0f, 12f)), 2f);

            // --- moving and thin things, live light ---
            Tree(new Vector3(6.6f, 0f, -0.9f), 3);
            var lanterns = new[] { new Vector3(2.5f, 2.6f, 6.6f), new Vector3(4.3f, 2.6f, 6.6f), new Vector3(-1.6f, 1.6f, 3.2f) }.Select(Lantern).ToArray();
            foreach (var p in new[] { new Vector3(-2.2f, 0f, 6f), new Vector3(-8.2f, 0f, 1.5f) }) Torch(p);
            var pond = GameObject.CreatePrimitive(PrimitiveType.Plane); pond.name = "Pond"; Object.DestroyImmediate(pond.GetComponent<Collider>()); pond.layer = 4; pond.transform.position = new Vector3(10.6f, -0.05f, 3f); pond.transform.localScale = new Vector3(0.87f, 1f, 0.54f);
            pond.GetComponent<Renderer>().sharedMaterial = Save(new Material(Shader.Find("Example/Pond")), "Pond"); pond.AddComponent<PlanarReflection>();
            var walker = GameObject.CreatePrimitive(PrimitiveType.Capsule); walker.name = "Walker"; Object.DestroyImmediate(walker.GetComponent<Collider>()); walker.transform.localScale = Vector3.one * 0.9f; walker.GetComponent<Renderer>().sharedMaterial = flat;

            var camera = new GameObject("Camera", typeof(Camera), typeof(AudioListener)) { tag = "MainCamera" }.GetComponent<Camera>(); camera.fieldOfView = 55f; camera.nearClipPlane = 0.1f; camera.farClipPlane = 400f; camera.clearFlags = CameraClearFlags.Skybox;
            camera.transform.SetPositionAndRotation(new Vector3(0.6f, 2.3f, -7.5f), Quaternion.Euler(6f, 3f, 0f)); camera.gameObject.AddComponent<UniversalAdditionalCameraData>().renderPostProcessing = true;
            Backdrop();
            var mural = new GameObject("MuralProjector").AddComponent<MuralProjector>(); mural.transform.position = camera.transform.position; mural.transform.rotation = Quaternion.LookRotation(new Vector3(-7f, 2.2f, 6.9f) - mural.transform.position); mural.fieldOfView = 11f; mural.picture = Tex("Mural.png");
            var painted = new Material(wall); painted = Save(painted, "MuralWall"); back.GetComponent<Renderer>().sharedMaterial = side.GetComponent<Renderer>().sharedMaterial = painted; mural.walls = new[] { back.GetComponent<Renderer>(), side.GetComponent<Renderer>() }; mural.Apply();

            var look = Look(fx); var volume = new GameObject("Look").AddComponent<Volume>(); volume.isGlobal = true; volume.sharedProfile = look; ProjectSetup.AddGraphics(fx, volume, sun);
            var yard = new GameObject("Courtyard").AddComponent<Courtyard>(); yard.cam = camera; yard.walker = walker.transform; yard.lantern = lanterns[2]; yard.particles = new[] { Particles("Fireflies", new Color(1.8f, 2.2f, 0.5f), 0.05f, 0.35f), Particles("Dust", new Color(0.8f, 0.65f, 0.45f), 0.02f, 0.12f) };
            var probe = new GameObject("ReflectionProbe").AddComponent<ReflectionProbe>(); probe.transform.position = new Vector3(0f, 1.6f, 0f); probe.size = new Vector3(40f, 14f, 40f); probe.boxProjection = false; probe.resolution = 256; probe.mode = ReflectionProbeMode.Baked; probe.hdr = true;
            RenderSettings.fog = true; RenderSettings.fogMode = FogMode.ExponentialSquared; RenderSettings.fogDensity = 0.006f; RenderSettings.fogColor = new Color(0.62f, 0.5f, 0.46f);

            Directory.CreateDirectory("Assets/Game/Scenes"); EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene(), Scene); LightBaker.Bake(sun); EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene(), Scene);
            EditorBuildSettings.scenes = EditorBuildSettings.scenes.Where(s => s.path != Scene).Append(new EditorBuildSettingsScene(Scene, true)).ToArray(); AssetDatabase.SaveAssets(); Debug.Log("GAME COURTYARD OK");
        }

        static VolumeProfile Look(EffectSettings fx)
        {
            const string at = Art + "Look.asset"; ProjectSetup.Look(fx); AssetDatabase.DeleteAsset(at); AssetDatabase.CopyAsset("Assets/Game/Settings/Look.asset", at); var p = AssetDatabase.LoadAssetAtPath<VolumeProfile>(at);
            if (p.TryGet(out ColorAdjustments c)) { c.contrast.Override(9f); c.saturation.Override(4f); c.postExposure.Override(0.25f); }
            if (p.TryGet(out SplitToning s)) { s.shadows.Override(new Color(0.42f, 0.48f, 0.6f)); s.highlights.Override(new Color(0.6f, 0.52f, 0.42f)); } // warm light, bluish shadows
            if (p.TryGet(out Bloom b)) { b.threshold.Override(1.25f); b.intensity.Override(0.5f); } // above 1: only lanterns and fire glow, not the sky or wet stone
            foreach (var x in p.components) EditorUtility.SetDirty(x); return p;
        }

        // ---------- parts ----------
        static GameObject Box(string name, Material m, Vector3 at, Vector3 size)
        {
            var g = GameObject.CreatePrimitive(PrimitiveType.Cube); g.name = name; Object.DestroyImmediate(g.GetComponent<Collider>()); g.transform.position = at; g.transform.localScale = size; g.GetComponent<Renderer>().sharedMaterial = m; LightBaker.Static(g); return g;
        }
        /// <summary>Flat, not a box: where boxes touch, their hidden sides darken the baked light and leave a line on the floor.</summary>
        static void Slab(Vector3 at, Vector2 size) { var g = Card("Floor", floor, at, size, 0f); g.transform.rotation = Quaternion.Euler(90f, 0f, 0f); LightBaker.Static(g); }
        static GameObject Card(string name, Material m, Vector3 at, Vector2 size, float turn)
        {
            var g = GameObject.CreatePrimitive(PrimitiveType.Quad); g.name = name; Object.DestroyImmediate(g.GetComponent<Collider>()); g.transform.SetPositionAndRotation(at, Quaternion.Euler(0f, turn, 0f)); g.transform.localScale = new Vector3(size.x, size.y, 1f); g.GetComponent<Renderer>().sharedMaterial = m; return g;
        }
        static void Tree(Vector3 at, int seed)
        {
            var r = new System.Random(seed); float R(float a, float b) => a + (float)r.NextDouble() * (b - a); var root = new GameObject("Tree").transform; root.position = at;
            var trunk = GameObject.CreatePrimitive(PrimitiveType.Cylinder); Object.DestroyImmediate(trunk.GetComponent<Collider>()); trunk.transform.SetParent(root, false); trunk.transform.localPosition = new Vector3(0f, 1.3f, 0f); trunk.transform.localScale = new Vector3(0.28f, 1.35f, 0.28f); trunk.GetComponent<Renderer>().sharedMaterial = wood;
            for (int i = 0; i < 70; i++)
            {
                Vector3 d = new Vector3(R(-1f, 1f), R(-0.6f, 1f), R(-1f, 1f)).normalized * R(0.5f, 1.5f); var g = Card("Leaves", leaves, at + new Vector3(0f, 3.4f, 0f) + d, Vector2.one * R(0.8f, 1.3f), 0f);
                g.transform.rotation = Quaternion.Euler(R(-50f, 50f), R(0f, 360f), R(0f, 360f)); g.transform.SetParent(root, true);
            }
        }
        static Transform Lantern(Vector3 at)
        {
            var root = new GameObject("Lantern").transform; root.position = at; var body = GameObject.CreatePrimitive(PrimitiveType.Sphere); Object.DestroyImmediate(body.GetComponent<Collider>()); body.transform.SetParent(root, false); body.transform.localScale = new Vector3(0.5f, 0.6f, 0.5f); body.GetComponent<Renderer>().sharedMaterial = cloth; body.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
            foreach (float y in new[] { -0.3f, 0.3f }) { var cap = GameObject.CreatePrimitive(PrimitiveType.Cylinder); Object.DestroyImmediate(cap.GetComponent<Collider>()); cap.transform.SetParent(root, false); cap.transform.localPosition = new Vector3(0f, y, 0f); cap.transform.localScale = new Vector3(0.26f, 0.04f, 0.26f); cap.GetComponent<Renderer>().sharedMaterial = wood; }
            if (at.y < 2f) Box("Post", post, new Vector3(at.x, (at.y - 0.3f) / 2f, at.z), new Vector3(0.12f, at.y - 0.3f, 0.12f));
            var l = new GameObject("Light").AddComponent<Light>(); l.transform.SetParent(root, false); l.type = LightType.Point; l.color = new Color(1f, 0.55f, 0.25f); l.intensity = 3f; l.range = 4f; l.shadows = LightShadows.None; l.lightmapBakeType = LightmapBakeType.Realtime; return root;
        }
        static void Torch(Vector3 at)
        {
            Box("TorchPost", post, at + Vector3.up * 0.7f, new Vector3(0.14f, 1.4f, 0.14f)); var card = Card("Flame", null, at + Vector3.up * 1.4f, new Vector2(0.7f, 1f), 0f);
            var m = new Material(Shader.Find("Example/Flipbook")); m.SetTexture("_Sheet", Tex("Flame.png")); m.SetFloat("_Start", at.x * 3f + 40f); card.GetComponent<Renderer>().sharedMaterial = Save(m, "Flame" + Mathf.RoundToInt(at.x * 10f)); card.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
            var l = new GameObject("TorchLight").AddComponent<Light>(); l.transform.position = at + Vector3.up * 1.9f; l.type = LightType.Point; l.color = new Color(1f, 0.5f, 0.2f); l.intensity = 5f; l.range = 6f; l.lightmapBakeType = LightmapBakeType.Realtime;
        }
        static void Backdrop()
        {
            var p = new GameObject("Backdrop").AddComponent<ParallaxLayers>(); p.layers = new[] { ("Mountains", 160f, 500f), ("Hills", 100f, 333f), ("Trees", 34f, 130f) }.Select(l =>
            {
                var g = Card(l.Item1, null, new Vector3(0f, l.Item3 / 24f - 2.5f, l.Item2), new Vector2(l.Item3, l.Item3 / 12f), 0f); var m = new Material(Shader.Find("Universal Render Pipeline/Unlit")); m.SetTexture("_BaseMap", Tex(l.Item1 + ".png"));
                m.SetFloat("_AlphaClip", 1); m.SetFloat("_Cutoff", 0.5f); m.SetFloat("_AlphaToMask", 1); m.EnableKeyword("_ALPHATEST_ON"); m.renderQueue = (int)RenderQueue.AlphaTest; // cutout, not transparent: the sky is drawn after the opaque queue and would paint over it
                g.GetComponent<Renderer>().sharedMaterial = Save(m, l.Item1); g.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off; return new ParallaxLayers.Layer { card = g.transform, distance = l.Item2 };
            }).ToArray();
        }
        static ParticleSystem Particles(string name, Color glow, float size, float speed)
        {
            var p = new GameObject(name).AddComponent<ParticleSystem>(); p.transform.position = new Vector3(0f, 1.6f, 1f); var m = p.main; m.startLifetime = 6f; m.startSpeed = 0f; m.startSize = new ParticleSystem.MinMaxCurve(size * 0.6f, size * 1.4f); m.maxParticles = 200; m.prewarm = true; m.simulationSpace = ParticleSystemSimulationSpace.World;
            p.useAutoRandomSeed = false; p.randomSeed = 7; var s = p.shape; s.shapeType = ParticleSystemShapeType.Box; s.scale = new Vector3(16f, 2.6f, 11f); var n = p.noise; n.enabled = true; n.strength = speed; n.frequency = 0.4f;
            var f = p.colorOverLifetime; f.enabled = true; var g = new Gradient(); g.SetKeys(new[] { new GradientColorKey(Color.white, 0f) }, new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.3f), new GradientAlphaKey(0.3f, 0.5f), new GradientAlphaKey(1f, 0.7f), new GradientAlphaKey(0f, 1f) }); f.color = g;
            var mat = new Material(Shader.Find("Universal Render Pipeline/Particles/Unlit")); mat.SetFloat("_Surface", 1); mat.SetFloat("_Blend", 2); mat.SetInt("_SrcBlend", (int)BlendMode.SrcAlpha); mat.SetInt("_DstBlend", (int)BlendMode.One); mat.SetFloat("_ZWrite", 0); mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT"); mat.SetColor("_BaseColor", glow); mat.SetTexture("_BaseMap", AssetDatabase.GetBuiltinExtraResource<Texture2D>("Default-Particle.psd")); mat.renderQueue = 3100; p.GetComponent<Renderer>().sharedMaterial = Save(mat, name); return p;
        }

        // ---------- materials and imports ----------
        static Texture2D Tex(string f) { var t = AssetDatabase.LoadAssetAtPath<Texture2D>(Art + f); if (t == null) throw new FileNotFoundException("Run make_assets.py first: " + f); return t; }
        static Material Save(Material m, string name) { string p = Art + name + ".mat"; var old = AssetDatabase.LoadAssetAtPath<Material>(p); if (old != null) { old.shader = m.shader; old.CopyPropertiesFromMaterial(m); old.renderQueue = m.renderQueue; EditorUtility.SetDirty(old); return old; } AssetDatabase.CreateAsset(m, p); return m; }
        static Material Mat(string name, float metres, float rough)
        {
            var m = new Material(Shader.Find("Game/Surface")); m.SetFloat("_Roughness", rough); if (metres > 0f) { m.EnableKeyword("_WORLD_UV"); m.SetFloat("_WorldUv", 1); m.SetFloat("_MetersPerTile", metres); m.SetTexture("_BaseMap", Tex(name + "Color.jpg")); m.SetTexture("_NormalMap", Tex(name + "Normal.jpg")); m.SetTexture("_ArmMap", Tex(name + "Arm.jpg")); }
            return Save(m, name);
        }
        static Material Cut(string name, float cutoff, Color through)
        {
            var m = new Material(Shader.Find("Game/Surface")); m.SetTexture("_BaseMap", Tex(name + ".png")); m.SetFloat("_AlphaTest", 1); m.EnableKeyword("_ALPHATEST_ON"); m.SetFloat("_Cutoff", cutoff); m.SetFloat("_Cull", 0); m.SetFloat("_Roughness", 0.75f); m.renderQueue = (int)RenderQueue.AlphaTest;
            if (through != Color.black) { m.EnableKeyword("_TRANSLUCENT"); m.SetFloat("_Translucent", 1); m.SetColor("_Through", through); } return Save(m, name);
        }
        static void Import()
        {
            AssetDatabase.Refresh();
            foreach (string path in Directory.GetFiles(Art).Where(f => f.EndsWith(".jpg") || f.EndsWith(".png")))
            {
                string n = Path.GetFileNameWithoutExtension(path); var i = (TextureImporter)AssetImporter.GetAtPath(path); bool normal = n.EndsWith("Normal"), data = normal || n.EndsWith("Arm"), cut = n == "Leaves" || n == "Lattice";
                i.textureType = normal ? TextureImporterType.NormalMap : TextureImporterType.Default; i.sRGBTexture = !data; i.anisoLevel = 8; i.maxTextureSize = path.EndsWith(".jpg") ? 1024 : 2048; // 1024 px over 2 m is the 512 px per metre the audit asks for i.alphaIsTransparency = !data && path.EndsWith(".png"); if (cut) { i.mipMapsPreserveCoverage = true; i.alphaTestReferenceValue = Cutoff; }
                i.wrapMode = path.EndsWith(".jpg") ? TextureWrapMode.Repeat : TextureWrapMode.Clamp; i.SaveAndReimport();
            }
        }
    }
}
