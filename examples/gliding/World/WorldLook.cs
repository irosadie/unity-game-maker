using Example.Core;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Example.World
{
    /// <summary>Palette and mood of one world. All world shaders read their global values from here.</summary>
    public sealed class WorldLook
    {
        public string skyTop, skyMid, horizon, glow, light, shade, cloudLit, cloudShade;
        public float glowPower = 0.8f, sunSize = 0.9986f;
        /// <summary>Sun in the sky (azimuth from +Z, height) and the real light direction, kept separate so the player is not black against the light.</summary>
        public Vector2 sun, lightFrom;
        public float lightPower = 1.25f;
        public float fog = 0.0024f, fogMax = 0.96f, mistHeight = 9f, mist = 0.5f;
        /// <summary>High cloud cover, cumulus height, speed, strength.</summary>
        public Vector4 cloud;
        public string deep, shallow, crest, foam, hill;
        public float hillHeight = 0.35f, hillPower = 0.8f, glitter = 1f, ripple = 0.55f;
        public string mud, sand, grassA, grassB, forest, rock, moss, tintA = "FFFFFF", tintB = "FFFFFF";
        public string ridgeNear, ridgeMid, ridgeFar;
        public string ambientSky, ambientSide, ambientGround;
        public float bloom = 0.35f, contrast = 14f, saturation = 8f, exposure = 0f, temperature = 0f;

        public static Color Hex(string h) { ColorUtility.TryParseHtmlString("#" + h, out var c); return c; }
        static Color Lin(string h) => Hex(h).linear;
        public static Vector3 Direction(Vector2 azEl) => Quaternion.Euler(-azEl.y, azEl.x, 0f) * Vector3.forward;

        public static readonly WorldLook River = new WorldLook
        {
            skyTop = "4E92B8", skyMid = "9CCDD6", horizon = "D3E6E4", glow = "FFE9CB", light = "FFF0D6", shade = "3B5B70", cloudLit = "FFF6E8", cloudShade = "A6BECB",
            sun = new Vector2(24f, 17f), lightFrom = new Vector2(112f, 44f), glowPower = 1f, sunSize = 0.9989f, fog = 0.00155f, fogMax = 0.93f, mistHeight = 9f, mist = 0.36f,
            cloud = new Vector4(0.5f, 0.24f, 1f, 0.8f),
            deep = "255F61", shallow = "7E9668", crest = "7FBFA4", foam = "F7FBF4", hill = "3E5B40", hillHeight = 0.42f, hillPower = 0.85f, glitter = 0.8f,
            mud = "6E5638", sand = "A08A5C", grassA = "6A9440", grassB = "93B04C", forest = "45673A", rock = "7D7F72", moss = "6E8A42", tintA = "D6F0D4", tintB = "FFFBE0",
            ridgeNear = "4C7F86", ridgeMid = "74A5B0", ridgeFar = "9CC2CC", ambientSky = "A8C6CC", ambientSide = "93A898", ambientGround = "59623F", bloom = 0.4f, temperature = 2f
        };
        public static readonly WorldLook Clouds = new WorldLook
        {
            skyTop = "2F78BE", skyMid = "7DBAE2", horizon = "D2E9F4", glow = "FFF6DC", light = "FFF6E6", shade = "5C7492", cloudLit = "FFFFFF", cloudShade = "B4CBE2",
            sun = new Vector2(-32f, 34f), lightFrom = new Vector2(-104f, 48f), glowPower = 0.5f, sunSize = 0.9991f, fog = 0.0015f, fogMax = 0.93f, mistHeight = 12f, mist = 0.3f,
            cloud = new Vector4(0.34f, 0.24f, 1.4f, 0.95f),
            deep = "14718A", shallow = "8FCDB6", crest = "8EE0D2", foam = "FFFFFF", hill = "7C988E", hillHeight = 0.38f, hillPower = 0.55f, glitter = 1f,
            mud = "8D8468", sand = "B9AF90", grassA = "76984A", grassB = "9DB35A", forest = "55793F", rock = "BDB6A2", moss = "7E9E4A", tintA = "D4ECD6", tintB = "FFFBDC",
            ridgeNear = "6D94A4", ridgeMid = "7FA9C0", ridgeFar = "98C0D8", ambientSky = "B7D3EE", ambientSide = "B4C4CC", ambientGround = "7C8468", bloom = 0.3f, saturation = 6f
        };
        public static readonly WorldLook Sunset = new WorldLook
        {
            skyTop = "4C5C9E", skyMid = "D98AA0", horizon = "FFB48C", glow = "FFC878", light = "FFD9B0", shade = "68558C", cloudLit = "FFD9BC", cloudShade = "AE789E",
            sun = new Vector2(-9f, 8f), lightFrom = new Vector2(-98f, 30f), glowPower = 1f, sunSize = 0.9983f, fog = 0.0014f, fogMax = 0.9f, mistHeight = 10f, mist = 0.18f,
            cloud = new Vector4(0.52f, 0.2f, 0.8f, 0.95f),
            deep = "2B6089", shallow = "8AB8AC", crest = "7FC4BC", foam = "FFF4EC", hill = "80587A", hillHeight = 0.2f, hillPower = 0.5f, glitter = 1.5f,
            mud = "B98D5E", sand = "EBC68E", grassA = "7E984C", grassB = "A6AE56", forest = "62804A", rock = "AE806A", moss = "93934C", tintA = "FFE9C4", tintB = "FFFFD2",
            ridgeNear = "7C5C8C", ridgeMid = "9A6A98", ridgeFar = "B87A9C", ambientSky = "E2B0B4", ambientSide = "D79C8C", ambientGround = "8A6A55", bloom = 0.5f, temperature = 0f, saturation = 8f
        };
        public static readonly WorldLook Home = new WorldLook
        {
            skyTop = "6FAFD0", skyMid = "BFE0E0", horizon = "FFE6C2", glow = "FFE2A0", light = "FFE6B8", shade = "5C6B80", cloudLit = "FFF8E8", cloudShade = "D3BFC4",
            sun = new Vector2(7f, 9.5f), lightFrom = new Vector2(128f, 38f), glowPower = 1f, sunSize = 0.998f, fog = 0.0019f, fogMax = 0.92f, mistHeight = 7f, mist = 0.28f,
            cloud = new Vector4(0.5f, 0.26f, 0.7f, 0.95f),
            deep = "3C7F84", shallow = "A6C49A", crest = "9AD6BE", foam = "FFFDF2", hill = "6C8558", hillHeight = 0.36f, hillPower = 0.7f, glitter = 1.1f, ripple = 0.4f,
            mud = "9A7B4E", sand = "D8BE88", grassA = "88A048", grassB = "AFBB5A", forest = "5E7C3E", rock = "9D9482", moss = "88994C", tintA = "E6EFC4", tintB = "FFF8CC",
            ridgeNear = "6F9A8C", ridgeMid = "96B4A4", ridgeFar = "C0CBB0", ambientSky = "D4DDD0", ambientSide = "CDBFA0", ambientGround = "8A7A50", bloom = 0.45f, temperature = 6f, saturation = 5f
        };
        public static WorldLook Of(int world) => world switch { WorldIds.CloudLake => Clouds, WorldIds.SunsetBay => Sunset, _ => River };

        /// <summary>--clock SECONDS (development builds): photographs the world as if the game had been running for long; the current once broke only after a few minutes.</summary>
        static readonly float ClockStart = ReadClock();
        static float ReadClock()
        {
            var a = System.Environment.GetCommandLineArgs(); int i = System.Array.IndexOf(a, "--clock");
            return Debug.isDebugBuild && i >= 0 && i + 1 < a.Length ? float.Parse(a[i + 1], System.Globalization.CultureInfo.InvariantCulture) : 0f;
        }
        static readonly int NoiseId = Shader.PropertyToID("_SluNoise"), WindId = Shader.PropertyToID("_SluWind"), FogId = Shader.PropertyToID("_SluFog");
        static VolumeProfile profile; static Material skyCopy;

        /// <summary>Fills global values, fog, ambient light, and creates the sun and Volume under parent.</summary>
        public void Apply(Transform parent, WorldAssets assets)
        {
            void C(string n, string h) => Shader.SetGlobalVector(n, Lin(h));
            C("_SluSkyTop", skyTop); C("_SluSkyMid", skyMid); C("_SluHorizon", horizon); C("_SluCloudLit", cloudLit); C("_SluCloudShade", cloudShade);
            C("_SluRock", rock); C("_SluMoss", moss); C("_SluTintA", tintA); C("_SluTintB", tintB); C("_SluShade", shade);
            Color g = Lin(glow); g.a = glowPower; Shader.SetGlobalVector("_SluGlow", g);
            Shader.SetGlobalVector("_SluLight", Lin(light) * lightPower);
            Vector3 s = Direction(sun); Shader.SetGlobalVector("_SluSun", new Vector4(s.x, s.y, s.z, sunSize));
            Shader.SetGlobalVector("_SluCloud", cloud); Shader.SetGlobalFloat("_SluFogMax", fogMax);
            Shader.SetGlobalTexture(NoiseId, assets.noise);

            RenderSettings.skybox = assets.sky;
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = Hex(ambientSky); RenderSettings.ambientEquatorColor = Hex(ambientSide); RenderSettings.ambientGroundColor = Hex(ambientGround);
            RenderSettings.fog = true; RenderSettings.fogMode = FogMode.ExponentialSquared; RenderSettings.fogDensity = fog * 0.4f; RenderSettings.fogColor = Hex(horizon);

            var sunLight = new GameObject("Sun").AddComponent<Light>();
            sunLight.transform.SetParent(parent, false);
            sunLight.type = LightType.Directional; sunLight.color = Hex(light); sunLight.intensity = lightPower;
            sunLight.transform.rotation = Quaternion.LookRotation(-Direction(lightFrom));
            sunLight.shadows = LightShadows.Soft; sunLight.shadowStrength = 0.85f;
            RenderSettings.sun = sunLight;

            assets.EnsurePostProcessing();
            var volume = new GameObject("Volume").AddComponent<Volume>();
            volume.transform.SetParent(parent, false);
            volume.isGlobal = true; volume.priority = 1f;
            if (profile != null) { foreach (var c in profile.components) CoreUtils.Destroy(c); CoreUtils.Destroy(profile); }
            profile = ScriptableObject.CreateInstance<VolumeProfile>(); profile.hideFlags = HideFlags.DontSave;
            var b = profile.Add<Bloom>(true); b.threshold.value = 0.95f; b.intensity.value = bloom; b.scatter.value = 0.62f; b.maxIterations.value = 5; b.highQualityFiltering.value = false;
            var t = profile.Add<Tonemapping>(true); t.mode.value = TonemappingMode.ACES;
            var a = profile.Add<ColorAdjustments>(true); a.contrast.value = contrast + 8f; a.saturation.value = saturation + 14f; a.postExposure.value = exposure + 0.28f; a.colorFilter.value = Color.white; a.hueShift.value = 0f;
            var v = profile.Add<Vignette>(true); v.intensity.value = 0.2f; v.smoothness.value = 0.5f; v.color.value = Color.black; v.center.value = new Vector2(0.5f, 0.5f);
            var w = profile.Add<WhiteBalance>(true); w.temperature.value = temperature; w.tint.value = 0f;
            volume.sharedProfile = profile;
        }

        public void PaintWater(Material m)
        {
            m.SetColor("_Deep", Hex(deep)); m.SetColor("_Shallow", Hex(shallow)); m.SetColor("_Crest", Hex(crest)); m.SetColor("_Foam", Hex(foam));
            Color h = Hex(hill); h.a = hillPower; m.SetColor("_Hill", h); m.SetFloat("_HillHeight", hillHeight); m.SetFloat("_Glitter", glitter); m.SetFloat("_RippleStrength", ripple);
        }

        /// <summary>Every frame: wind time and mist base.</summary>
        public void Tick(float mistBase)
        {
            Shader.SetGlobalVector(WindId, new Vector4(0.8f, 0f, 0.55f, Time.time + ClockStart));
            Shader.SetGlobalVector(FogId, new Vector4(fog * 0.7f, mistHeight, mistBase, mist * 0.6f));
        }
    }
}
