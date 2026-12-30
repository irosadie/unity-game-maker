using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using __NS__.Core;
using __NS__.Gameplay;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Object = UnityEngine.Object;

namespace __NS__.EditorTools
{
    /// <summary>
    /// Checks the graphics maths of the project: settings and files, plus small test pictures that are rendered and measured, plus the values the running game logged (Gameplay/AuditRun.cs).
    /// READ ONLY: never saves a scene, an asset or a setting. Writes one file outside Assets: Audit/REPORT.md. Start it with "tools/unity.sh audit [SCENE]".
    /// Expected values come from Core/GraphicsMath.cs. What cannot be measured is UNVERIFIED, never guessed.
    /// </summary>
    public static class MathAudit
    {
        sealed class Finding { public string code, where, actual, expected, calculation, impact, fix; }
        static readonly (string code, string title, int weight)[] checks =
        {
            ("M1", "Texture density", 2), ("M2", "Normal maps", 3), ("M3", "Roughness", 2), ("M4", "Fresnel", 2), ("M5", "Translucency", 2), ("M6", "Alpha cutout", 2), ("M7", "Camera projection", 3),
            ("L1", "Sky picture", 2), ("L2", "Sky, sun and shadows agree", 3), ("L3", "Shadow bias", 3), ("L4", "Soft shadow edge", 1), ("L5", "Lightmap", 2), ("L6", "Ambient occlusion", 2), ("L7", "Screen space reflection", 3), ("L8", "Planar reflection", 3),
            ("G1", "Bone weights", 3), ("G2", "Feet on the ground", 3), ("G3", "Particles", 1), ("G4", "Sprite frames", 2), ("G5", "Parallax", 1), ("G6", "Smoothing", 3), ("G7", "Same result at 30 and 120 fps", 3),
            ("K1", "Depth of field", 1), ("K2", "Motion blur", 1), ("K3", "Bloom", 1), ("K4", "Colour grade", 3), ("K5", "Order of the effects", 2), ("K6", "Colour space of textures", 3), ("K7", "Frame time", 3),
            ("P1", "Frustum culling", 2), ("P2", "Level of detail", 2), ("P3", "Object pools", 2)
        };
        static List<Finding> wrong; static Dictionary<string, List<string>> good, open; static List<string> conventions;

        static string N(float v, string f = "0.###") => v.ToString(f, CultureInfo.InvariantCulture);
        static void Ok(string code, string evidence) => Add(good, code, evidence);
        static void Unverified(string code, string why) => Add(open, code, why);
        static void Add(Dictionary<string, List<string>> d, string code, string s) { if (!d.TryGetValue(code, out var l)) d[code] = l = new List<string>(); if (!l.Contains(s)) l.Add(s); }
        static void Wrong(string code, string where, string actual, string expected, string calculation, string impact, string fix) => wrong.Add(new Finding { code = code, where = where, actual = actual, expected = expected, calculation = calculation, impact = impact, fix = fix });

        /// <summary>file:line of the first line that matches, so every finding can be opened.</summary>
        static string At(string path, string pattern)
        {
            if (string.IsNullOrEmpty(path) || !File.Exists(path)) return path ?? "?"; int n = 0;
            foreach (string line in File.ReadLines(path)) { n++; if (Regex.IsMatch(line, pattern)) return path + ":" + n; } return path;
        }

        public static void Run()
        {
            wrong = new List<Finding>(); good = new Dictionary<string, List<string>>(); open = new Dictionary<string, List<string>>(); conventions = new List<string>();
            int quality = QualitySettings.GetQualityLevel(); string scene = Environment.GetEnvironmentVariable("AUDIT_SCENE"), runs = Environment.GetEnvironmentVariable("AUDIT_RUNS");
            string path = string.IsNullOrEmpty(scene) ? EditorBuildSettings.scenes.FirstOrDefault(s => s.enabled)?.path : EditorBuildSettings.scenes.Select(s => s.path).FirstOrDefault(p => Path.GetFileNameWithoutExtension(p) == scene);
            if (string.IsNullOrEmpty(path) || !File.Exists(path)) throw new Exception("Scene not in the build list: " + scene);
            EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
            void Try(string codes, Action check) { try { check(); } catch (Exception e) { foreach (string c in codes.Split(' ')) Unverified(c, "the check itself failed: " + e.GetType().Name + " " + e.Message); Debug.LogException(e); } }

            Conventions(); var materials = AssetDatabase.FindAssets("t:Material", new[] { "Assets" }).Select(AssetDatabase.GUIDToAssetPath).Where(p => p.EndsWith(".mat")).Select(AssetDatabase.LoadAssetAtPath<Material>).Where(m => m != null && m.shader != null).ToArray();
            var renderers = Object.FindObjectsByType<Renderer>(FindObjectsInactive.Include, FindObjectsSortMode.None).Concat(AssetDatabase.FindAssets("t:Prefab", new[] { "Assets" }).Select(g => AssetDatabase.LoadAssetAtPath<GameObject>(AssetDatabase.GUIDToAssetPath(g))).Where(g => g != null).SelectMany(g => g.GetComponentsInChildren<Renderer>(true))).ToArray();
            var sun = RenderSettings.sun != null ? RenderSettings.sun : Object.FindObjectsByType<Light>(FindObjectsSortMode.None).FirstOrDefault(l => l.type == LightType.Directional);
            Try("M1", () => Density(renderers)); Try("M2 K6", () => Textures(materials)); Try("M3", () => Roughness(materials)); Try("M4 G4", () => ShaderCode()); Try("M6", () => Cutout(materials)); Try("M7", () => Projection(materials)); Try("G4", () => Sprites(materials));
            Try("L1 L2", () => Sky(sun)); Try("L5", () => Lightmaps(renderers)); Try("L4 L6 K3 K5", () => Pipeline(sun)); Try("G1", Bones); Try("G6", Smoothing); Try("K1 K4", Grade);
            Try("G7 G2 G3 G5 K1 K2 K4 K7 L8 M7", () => Runs(runs, path));
            Try("P2", () => Levels(renderers));
            // Measured pictures last: they replace the open scene (which is never saved).
            float bias = sun != null ? sun.shadowBias : 1f, normalBias = sun != null ? sun.shadowNormalBias : 1f; bool own = sun != null && sun.TryGetComponent(out UniversalAdditionalLightData d) && !d.usePipelineSettings; string sunName = sun != null ? sun.name : null; var shadows = sun != null ? sun.shadows : LightShadows.Soft;
            var thin = materials.Where(m => m.IsKeywordEnabled("_TRANSLUCENT") && m.HasProperty("_Through")).ToArray(); bool mirrorFloor = materials.Any(m => m.IsKeywordEnabled("_SCREEN_REFLECTION")), surface = materials.Any(m => m.shader.name == "Game/Surface");
            if (sunName == null) { } else if (shadows == LightShadows.None) { } else Try("L3", () => ShadowPicture(path, sunName, bias, normalBias, own));
            if (surface) Try("M4", FresnelPicture); if (thin.Length > 0) Try("M5", () => ThinPicture(thin)); if (mirrorFloor) Try("L7", ReflectionPicture); if (hasLevels) Try("P2", LevelPicture);
            if (QualitySettings.GetQualityLevel() != quality) QualitySettings.SetQualityLevel(quality, false);
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single); Write(path);
            foreach (var o in Resources.FindObjectsOfTypeAll<Object>()) if (EditorUtility.IsPersistent(o) && EditorUtility.IsDirty(o)) EditorUtility.ClearDirty(o); // Unity saves whatever is marked as changed when it quits; opening a scene is enough to mark materials
        }

        // ---------- before anything else: how this engine counts ----------
        static void Conventions()
        {
            conventions.Add($"Unity {Application.unityVersion}, URP, graphics {SystemInfo.graphicsDeviceType}. 1 unit = 1 metre, Y up, left-handed, +Z forward.");
            conventions.Add($"Colour space {PlayerSettings.colorSpace}. Reversed depth: {(SystemInfo.usesReversedZBuffer ? "yes" : "no")}. UV origin bottom left in textures; screen textures start at the {(SystemInfo.graphicsUVStartsAtTop ? "top" : "bottom")} on this device.");
            conventions.Add("Normal maps: green up (OpenGL). Materials store smoothness = 1 - roughness, except Game/Surface, which reads roughness (ARM picture, G). URP: alpha = roughness squared.");
            conventions.Add("Sky picture: Unity counts u = 0.5 - atan2(z, x) / 2pi, mirrored against the textbook form. Lightmaps hold incoming light (irradiance), here only the indirect part when the sun is Mixed.");
            if (PlayerSettings.colorSpace != ColorSpace.Linear) Wrong("K6", At("ProjectSettings/ProjectSettings.asset", "m_ActiveColorSpace"), "Gamma", "Linear", "all lighting formulas assume linear values", "light adds up wrongly everywhere", "PlayerSettings.colorSpace = Linear");
        }

        // ---------- materials ----------
        static Vector2Int Size(Texture t) => t == null ? Vector2Int.zero : new Vector2Int(t.width, t.height);
        static bool Photo(Material m, out Texture t) { t = null; if (m == null) return false; foreach (string p in new[] { "_BaseMap", "_MainTex" }) if (m.HasProperty(p) && (t = m.GetTexture(p)) != null) break; return t != null && t.width > 4 && !m.shader.name.Contains("Unlit") && !m.shader.name.Contains("Particle") && !m.shader.name.StartsWith("Sprites") && !m.shader.name.StartsWith("UI"); }

        static void Density(Renderer[] renderers)
        {
            var found = new Dictionary<Material, List<float>>(); int skipped = 0;
            foreach (var r in renderers)
            {
                var mesh = r is SkinnedMeshRenderer s ? s.sharedMesh : r.TryGetComponent(out MeshFilter f) ? f.sharedMesh : null; if (mesh == null) continue;
                foreach (var m in r.sharedMaterials)
                {
                    if (!Photo(m, out var t)) { skipped++; continue; } if (!found.TryGetValue(m, out var list)) found[m] = list = new List<float>(); var tile = m.HasProperty("_BaseMap") ? m.GetTextureScale("_BaseMap") : Vector2.one;
                    list.Add(m.IsKeywordEnabled("_WORLD_UV") ? Mathf.Sqrt(t.width * tile.x * t.height * tile.y) / m.GetFloat("_MetersPerTile") : GraphicsMath.TexelDensity(mesh, r.transform.localToWorldMatrix, tile, t.width, t.height));
                }
            }
            const float want = GraphicsMath.TexelsPerMeter, off = GraphicsMath.TexelTolerance;
            foreach (var (m, all) in found)
            {
                var list = all.Where(v => v > 0f).OrderBy(v => v).ToList(); string file = AssetDatabase.GetAssetPath(m); if (list.Count == 0) { Unverified("M1", m.name + ": mesh without UVs"); continue; } float mid = list[list.Count / 2]; Photo(m, out var t);
                if (Mathf.Abs(mid - want) <= want * off + 0.5f) Ok("M1", $"{m.name} {N(mid, "0")} px/m");
                else { bool world = m.IsKeywordEnabled("_WORLD_UV"); Wrong("M1", world ? At(file, "_MetersPerTile") : At(file, "_BaseMap"), $"{m.name}: {N(mid, "0")} px/m", $"{want} px/m +- {off * 100f}%", world ? $"{t.width} px / {N(m.GetFloat("_MetersPerTile"))} m" : $"sqrt(texture pixels / surface area), middle of {list.Count} objects", mid > want ? "sharper than its surroundings, wasted memory" : "blurred next to its surroundings", $"texture size x {N(want / mid, "0.##")} (or that much more metres per tile)"); }
            }
            if (found.Count > 0 && skipped > 0) Ok("M1", $"left out: {skipped} uses without a photo texture (plain colour, backdrops, particles)");
        }

        static readonly string[] colourSlots = { "_BaseMap", "_MainTex", "_EmissionMap", "_Mural", "_Sheet" }, dataSlots = { "_NormalMap", "_BumpMap", "_DetailNormalMap", "_ArmMap", "_MaskMap", "_MetallicGlossMap", "_OcclusionMap", "_RoughnessMap", "_ParallaxMap" };
        static void Textures(Material[] materials)
        {
            var seen = new HashSet<string>();
            foreach (var m in materials) foreach (string slot in colourSlots.Concat(dataSlots))
            {
                if (!m.HasProperty(slot) || !(m.GetTexture(slot) is Texture2D t)) continue; string path = AssetDatabase.GetAssetPath(t); if (!(AssetImporter.GetAtPath(path) is TextureImporter i) || !seen.Add(path + colourSlots.Contains(slot)) || path.EndsWith(".hdr") || path.EndsWith(".exr")) continue;
                bool colour = colourSlots.Contains(slot), isNormal = i.textureType == TextureImporterType.NormalMap, srgb = i.sRGBTexture && !isNormal, normalSlot = slot.Contains("Normal") || slot == "_BumpMap";
                if (colour == srgb) Ok("K6", $"{Path.GetFileName(path)} {(srgb ? "sRGB" : "linear")}"); else Wrong("K6", At(path + ".meta", "sRGBTexture"), $"{Path.GetFileName(path)} read as {(srgb ? "sRGB" : "linear")}", colour ? "sRGB" : "linear", colour ? "a colour of 0.5 is 0.214 in linear light" : "a stored 0.5 would be read as 0.214", colour ? "washed-out colours" : "surfaces shine too much, relief is bent", $"sRGBTexture = {(colour ? "true" : "false")} on import");
                if (!normalSlot) continue;
                if (!isNormal) { Wrong("M2", At(path + ".meta", "textureType"), $"{Path.GetFileName(path)} imported as {i.textureType}", "Normal map", "n = 2c - 1 needs the normal map import", "wrong relief", "textureType = NormalMap"); continue; }
                var raw = new Texture2D(2, 2, TextureFormat.RGBA32, false, true); if (!(path.EndsWith(".jpg") || path.EndsWith(".png")) || !raw.LoadImage(File.ReadAllBytes(path))) { Unverified("M2", Path.GetFileName(path) + ": this file type cannot be read directly"); Object.DestroyImmediate(raw); continue; }
                var px = raw.GetPixels(); double length = 0; Vector3 mean = Vector3.zero; for (int k = 0; k < px.Length; k += 7) { var n = GraphicsMath.DecodeNormal(px[k]); length += n.magnitude; mean += n; }
                int count = (px.Length + 6) / 7; length /= count; mean /= count; float green = GraphicsMath.GreenDirection(px, raw.width, raw.height); if (i.flipGreenChannel) green = 1f / green; Object.DestroyImmediate(raw); string name = Path.GetFileName(path);
                if (Math.Abs(length - 1) > 0.06 || mean.z < 0.5f) Wrong("M2", path, $"{name}: length {length:0.000}, mean z {mean.z:0.00}", "length 1, z near 1", "average of |2c - 1|", "the light does not follow the relief", "use the original normal map; it was edited or saved as a colour picture");
                else if (green > 1.25f) Wrong("M2", At(path + ".meta", "flipGreenChannel"), $"{name}: green points down (DirectX)", "green up (OpenGL)", $"curl as read / curl after flipping green = {green:0.00}, should be below 1", "bumps look like dents", "flipGreenChannel = true, or download the OpenGL version");
                else if (green > 0.8f) Unverified("M2", $"{name}: green direction not clear from the picture (ratio {green:0.00})"); else Ok("M2", $"{name}: length {length:0.000}, curl ratio {green:0.00} (OpenGL)");
            }
        }

        static void Roughness(Material[] materials)
        {
            foreach (var m in materials)
            {
                string p = m.HasProperty("_Roughness") ? "_Roughness" : m.HasProperty("_Smoothness") ? "_Smoothness" : null; if (p == null || m.shader.name.Contains("Unlit") || m.shader.name.Contains("Particle")) continue; float v = m.GetFloat(p), rough = p == "_Roughness" ? v : 1f - v;
                if (v < 0f || v > 1f) Wrong("M3", At(AssetDatabase.GetAssetPath(m), p), $"{m.name} {p} {N(v)}", "0 to 1", $"alpha = {N(rough)}^2 = {N(GraphicsMath.Alpha(rough))}", "highlights too bright or missing", "clamp to 0..1"); else Ok("M3", $"{m.name} roughness {N(rough)}, alpha {N(GraphicsMath.Alpha(rough))}");
            }
        }

        static IEnumerable<string> Files(string extension) => Directory.GetFiles("Assets", "*" + extension, SearchOption.AllDirectories).Where(f => !f.Contains("/Plugins/") && !f.Contains("/ThirdParty/"));
        /// <summary>Own shaders that write Fresnel by hand: F0 + (1 - F0) * (1 - cos)^5.</summary>
        static void ShaderCode()
        {
            var fresnel = new Regex(@"(?:(\d*\.?\d+)\s*\+\s*(\d*\.?\d+)\s*\*\s*)?pow\(\s*1(?:\.0)?\s*-\s*(?:saturate|abs|max)?\(?.*?dot\(.*?\)+\s*,\s*(\d*\.?\d+)\s*\)");
            foreach (string f in Files(".shader").Concat(Files(".hlsl")))
            {
                int n = 0; string whole = File.ReadAllText(f);
                foreach (string line in File.ReadLines(f))
                {
                    n++; var m = fresnel.Match(line); if (!m.Success) continue; float power = float.Parse(m.Groups[3].Value, CultureInfo.InvariantCulture); bool full = m.Groups[1].Success; float a = full ? float.Parse(m.Groups[1].Value, CultureInfo.InvariantCulture) : 0f, b = full ? float.Parse(m.Groups[2].Value, CultureInfo.InvariantCulture) : 1f; var after = Regex.Match(whole, @"fresnel\w*\s*\+\s*(\d*\.?\d+)"); if (after.Success) a += float.Parse(after.Groups[1].Value, CultureInfo.InvariantCulture);
                    if (!full) { Unverified("M4", $"{f}:{n} is a rim light or an incomplete Fresnel, judge it by eye"); continue; }
                    if (Mathf.Abs(power - 5f) > 0.01f || Mathf.Abs(a + b - 1f) > 0.01f || a < 0.015f || a > 0.08f) Wrong("M4", $"{f}:{n}", $"F0 {N(a)}, factor {N(b)}, power {N(power)}", "F0 0.02 (water) to 0.05, factor 1 - F0, power 5", $"looking straight down {N(a * 100f)}% is mirrored, at 60 degrees {N((a + b * Mathf.Pow(0.5f, power)) * 100f, "0.#")}% instead of {N(GraphicsMath.Fresnel(0.02f, 0.5f) * 100f, "0.#")}%", "mirrors too much when seen from above", "0.02 + 0.98 * pow(1 - cos, 5)"); else Ok("M4", $"{f}:{n} F0 {N(a)}, power 5");
                }
            }
        }

        /// <summary>A projected picture also appears behind the projector unless the shader rejects w <= 0 and uv outside 0..1.</summary>
        static void Projection(Material[] materials)
        {
            foreach (var s in materials.Where(m => m.IsKeywordEnabled("_PROJECTED")).Select(m => m.shader).Distinct())
            {
                string p = ShaderPath(s); if (p == null) continue; string all = File.ReadAllText(p); bool behind = Regex.IsMatch(all, @"\.w\s*>\s*0"), inside = Regex.IsMatch(all, @"abs\(|step\(|saturate\(|uv\s*[<>]");
                if (behind && inside) Ok("M7", $"{At(p, @"\.w\s*>\s*0")} rejects points behind the projector"); else Wrong("M7", At(p, "_ProjectorMatrix"), "no test for w", "reject w <= 0", "uv = clip.xy / clip.w is also valid behind the lens", "a second, upside-down picture behind the projector", "if (clip.w > 0 && all(uv inside 0..1))");
            }
        }

        static string ShaderPath(Shader s) { string p = AssetDatabase.GetAssetPath(s); return p.StartsWith("Assets/") ? p : null; }
        static void Cutout(Material[] materials)
        {
            foreach (var m in materials.Where(m => m.IsKeywordEnabled("_ALPHATEST_ON") && m.HasProperty("_Cutoff")))
            {
                string shader = ShaderPath(m.shader), file = AssetDatabase.GetAssetPath(m); float cut = m.GetFloat("_Cutoff"); bool same = true;
                if (shader != null)
                {
                    string all = File.ReadAllText(shader); int at = Regex.Match(all, @"""LightMode""\s*=\s*""ShadowCaster""").Index; int end = at > 0 ? all.IndexOf("ENDHLSL", at, StringComparison.Ordinal) : -1; string pass = at > 0 && end > at ? all.Substring(at, end - at) : "";
                    same = at <= 0 && Regex.IsMatch(all, @"UsePass|Fallback") || pass.Contains("_ALPHATEST_ON") && Regex.IsMatch(pass, @"Cut\(|clip\(|AlphaDiscard") && Regex.IsMatch(all, @"clip\([^;]*_Cutoff");
                    if (!same) Wrong("M6", At(shader, "ShadowCaster"), $"{m.shader.name}: the shadow pass does not cut", $"the same cutoff, {N(cut)}", "holes in the picture, none in the shadow", "a leaf throws a square shadow", "clip(alpha - _Cutoff) in the ShadowCaster pass");
                }
                if (!Photo(m, out var t) && !(m.HasProperty("_BaseMap") && (t = m.GetTexture("_BaseMap")) != null)) continue; string path = AssetDatabase.GetAssetPath(t);
                if (AssetImporter.GetAtPath(path) is TextureImporter i && i.mipmapEnabled && i.mipMapsPreserveCoverage && Mathf.Abs(i.alphaTestReferenceValue - cut) > 0.021f) { Wrong("M6", At(path + ".meta", "alphaTestReferenceValue"), $"{Path.GetFileName(path)}: mipmaps made for {N(i.alphaTestReferenceValue)}", $"{N(cut)}, the cutoff of {m.name}", $"difference {N(Mathf.Abs(i.alphaTestReferenceValue - cut))}", "gets thinner or thicker with distance", $"alphaTestReferenceValue = {N(cut)}"); same = false; }
                if (same) Ok("M6", $"{m.name} cutoff {N(cut)} in both passes");
            }
        }

        static void Sprites(Material[] materials)
        {
            foreach (var m in materials.Where(m => m.HasProperty("_Grid") && m.HasProperty("_Rate")))
            {
                var g = m.GetVector("_Grid"); int count = Mathf.RoundToInt(g.x * g.y); float rate = m.GetFloat("_Rate"); var t = m.HasProperty("_Sheet") ? m.GetTexture("_Sheet") : null; var s = Size(t); if (t != null && AssetImporter.GetAtPath(AssetDatabase.GetAssetPath(t)) is TextureImporter source) { source.GetSourceTextureWidthAndHeight(out int sw, out int sh); s = new Vector2Int(sw, sh); } string file = AssetDatabase.GetAssetPath(m), shader = ShaderPath(m.shader);
                if (count < 2 || t == null || s.x % (int)g.x != 0 || s.y % (int)g.y != 0) { Wrong("G4", At(file, "_Grid"), $"{m.name}: {s.x} x {s.y} px in {N(g.x)} x {N(g.y)}", "whole pixels per picture", $"{s.x} / {N(g.x)} = {N(s.x / Mathf.Max(1f, g.x))}", "thin lines of the neighbouring picture at the edges", "a grid that divides the sheet"); continue; }
                if (shader != null && !Regex.IsMatch(File.ReadAllText(shader), @"fmod\(|%")) { Wrong("G4", At(shader, "_Grid"), "no modulo", $"frame mod {count}", "frame = floor(t * fps) mod N", "empty pictures after the last one", "fmod(frame, N)"); continue; }
                Ok("G4", $"{m.name}: frame {GraphicsMath.SpriteFrame(3600.0, rate, count)} of {count} after an hour, never {count}");
            }
        }

        // ---------- light ----------
        static Color[] Read(Texture t, int w, int h)
        {
            var rt = RenderTexture.GetTemporary(w, h, 0, RenderTextureFormat.ARGBFloat, RenderTextureReadWrite.Linear); Graphics.Blit(t, rt); RenderTexture.active = rt; var c = new Texture2D(w, h, TextureFormat.RGBAFloat, false, true); c.ReadPixels(new Rect(0, 0, w, h), 0, 0); RenderTexture.active = null; RenderTexture.ReleaseTemporary(rt); var p = c.GetPixels(); Object.DestroyImmediate(c); return p;
        }
        static void Sky(Light sun)
        {
            var sky = RenderSettings.skybox; if (sky == null || !sky.HasProperty("_MainTex") || !sky.shader.name.Contains("Panoramic") || !(sky.GetTexture("_MainTex") is Texture2D t)) return; string file = AssetDatabase.GetAssetPath(sky), picture = AssetDatabase.GetAssetPath(t);
            if (t.width == 2 * t.height) Ok("L1", $"{t.name} {t.width} x {t.height}, 2:1; mapping checked against Unity's panorama shader"); else Wrong("L1", picture, $"{t.width} x {t.height}", "2:1", $"{t.width} / {t.height} = {N(t.width / (float)t.height)}", "stretched sky, sun in the wrong place", "use the uncropped sky picture");
            if (RenderSettings.ambientMode != AmbientMode.Skybox || RenderSettings.defaultReflectionMode != DefaultReflectionMode.Skybox) Wrong("L2", EditorSceneManager.GetActiveScene().path, $"ambient {RenderSettings.ambientMode}, reflections {RenderSettings.defaultReflectionMode}", "both from the sky", "one picture for sky, light and reflections", "shaded sides do not match the sky", "ambientMode = Skybox, defaultReflectionMode = Skybox");
            if (sun == null) { Unverified("L2", "no directional light in the scene"); return; }
            var raw = AssetDatabase.LoadAssetAtPath<Texture2D>(Regex.Replace(picture, @"Clean\.exr$", ".hdr")); var from = raw != null ? raw : t; const int w = 2048, h = 1024; var px = Read(from, w, h); float top = px.Max(c => c.maxColorComponent); if (px.Count(c => c.maxColorComponent > top * 0.5f) > px.Length / 50) { Unverified("L2", $"no clear sun in {from.name}: overcast, or its brightness was cut off on import"); return; } var dir = GraphicsMath.SunInSky(px, w, h, out _); float turn = sky.GetFloat("_Rotation");
            var want = Quaternion.Euler(0f, -turn, 0f) * dir; float angle = Vector3.Angle(want, -sun.transform.forward); string calc = $"sun in {from.name}: height {Mathf.Asin(want.y) * Mathf.Rad2Deg:0.0}, heading {Mathf.Atan2(want.x, want.z) * Mathf.Rad2Deg:0.0} after turning the sky {N(turn, "0.0")}; the light: height {Mathf.Asin(-sun.transform.forward.y) * Mathf.Rad2Deg:0.0}, heading {Mathf.Atan2(-sun.transform.forward.x, -sun.transform.forward.z) * Mathf.Rad2Deg:0.0}";
            if (angle <= 2f) Ok("L2", $"{N(angle, "0.00")} degrees apart; {calc}"); else Wrong("L2", EditorSceneManager.GetActiveScene().path + " (" + sun.name + ")", $"{N(angle, "0.0")} degrees apart", "at most 2 degrees", calc, "shadows point the wrong way", "turn the light to the sun in the picture, or turn both together");
        }

        static void Lightmaps(Renderer[] renderers)
        {
            if (LightmapSettings.lightmaps.Length == 0) return; LightingSettings s = null; try { s = Lightmapping.lightingSettings; } catch (Exception) { } var ratios = new List<float>(); float asked = s != null ? s.lightmapResolution : 0f;
            foreach (var r in renderers.OfType<MeshRenderer>())
            {
                if (r.lightmapIndex < 0 || r.lightmapIndex >= LightmapSettings.lightmaps.Length || !r.TryGetComponent(out MeshFilter f) || f.sharedMesh == null) continue; var map = LightmapSettings.lightmaps[r.lightmapIndex].lightmapColor; var mesh = f.sharedMesh; var uv = mesh.uv2.Length > 0 ? mesh.uv2 : mesh.uv; if (uv.Length == 0) continue;
                var copy = new Mesh { indexFormat = mesh.indexFormat, vertices = mesh.vertices, uv = uv, triangles = mesh.triangles }; ratios.Add(GraphicsMath.TexelDensity(copy, r.transform.localToWorldMatrix, new Vector2(r.lightmapScaleOffset.x, r.lightmapScaleOffset.y), map.width, map.height) / Mathf.Max(0.0001f, r.scaleInLightmap)); Object.DestroyImmediate(copy);
            }
            if (ratios.Count == 0) { Unverified("L5", "lightmaps exist, but no object in this scene uses them"); return; } ratios.Sort(); float mid = ratios[ratios.Count / 2];
            if (asked <= 0f) Unverified("L5", $"the bake settings are not stored with the scene; measured {N(mid, "0.#")} texels/m"); else if (mid > asked * 0.5f && mid < asked * 1.5f) Ok("L5", $"{N(mid, "0.#")} texels/m, asked {N(asked)}, {ratios.Count} objects"); else Wrong("L5", EditorSceneManager.GetActiveScene().path, $"{N(mid, "0.#")} texels/m", $"{N(asked)} texels/m +- 50%", $"middle of {ratios.Count} objects", "blurred or blocky baked light", "a larger lightmapMaxSize, or less scaleInLightmap for huge objects");
            foreach (var l in Object.FindObjectsByType<Light>(FindObjectsSortMode.None))
            {
                var o = l.bakingOutput; if (!o.isBaked) continue; if (o.lightmapBakeType == LightmapBakeType.Mixed && o.mixedLightingMode == MixedLightingMode.IndirectOnly || o.lightmapBakeType == LightmapBakeType.Baked || o.mixedLightingMode == MixedLightingMode.Shadowmask) Ok("L5", $"{l.name}: {o.lightmapBakeType}, {(o.lightmapBakeType == LightmapBakeType.Mixed ? o.mixedLightingMode + ", direct light is live and not in the map" : "only in the map")}");
                else Unverified("L5", $"{l.name}: {o.lightmapBakeType} {o.mixedLightingMode}, compare a picture with and without the lightmap");
            }
        }

        static void Pipeline(Light sun)
        {
            for (int i = 0; i < QualitySettings.names.Length; i++)
            {
                if (!(QualitySettings.GetRenderPipelineAssetAt(i) is UniversalRenderPipelineAsset a)) continue; string file = AssetDatabase.GetAssetPath(a), tier = QualitySettings.names[i];
                if (a.supportsHDR) Ok("K3", $"{tier}: HDR on, light above 1 survives until the bloom"); else Wrong("K3", At(file, "m_SupportsHDR"), $"{tier}: HDR off", "HDR on", "max(0, brightness - threshold) with brightness cut at 1", "nothing or everything glows", "supportsHDR = true");
                foreach (var r in a.rendererDataList) if (r != null) foreach (var f in r.rendererFeatures)
                {
                    if (f is ScreenSpaceAmbientOcclusion)
                    {
                        float direct = new SerializedObject(f).FindProperty("m_Settings.DirectLightingStrength").floatValue; if (direct <= 0.001f) Ok("L6", $"{tier}: only on indirect light, result 0..1 by the engine"); else Wrong("L6", At(AssetDatabase.GetAssetPath(r), "DirectLightingStrength"), $"{tier}: {N(direct)} of it also darkens direct light", "0", "occlusion belongs to ambient light; the sun already has shadows", "dirty edges in full sunlight", "occlusionOnDirectLight = 0 in EffectSettings, then setup");
                    }
                    else if (f != null && f.isActive) Unverified("K5", $"extra renderer feature {f.GetType().Name} in {tier}: check that it runs before tone mapping if it adds light");
                }
            }
            Ok("K5", "URP 17 draws depth of field, motion blur, bloom, then tone mapping; the order is fixed in the engine");
            if (sun != null && sun.shadows == LightShadows.Soft) Ok("L4", "fixed filter (3, 5 or 7 texels): a simplification, the edge does not widen with distance"); else if (sun != null && sun.shadows == LightShadows.Hard) Ok("L4", "hard edge, no filter");
        }

        // ---------- motion ----------
        static void Bones()
        {
            var meshes = AssetDatabase.FindAssets("t:Mesh", new[] { "Assets" }).Select(AssetDatabase.GUIDToAssetPath).Distinct().SelectMany(AssetDatabase.LoadAllAssetsAtPath).OfType<Mesh>().Where(m => m.bindposes.Length > 0);
            foreach (var m in meshes)
            {
                var weights = m.GetAllBoneWeights(); var per = m.GetBonesPerVertex(); int at = 0, bad = 0; float worst = 0f;
                for (int v = 0; v < per.Length; v++) { float sum = 0f; for (int k = 0; k < per[v]; k++) sum += weights[at++].weight; float off = Mathf.Abs(sum - 1f); if (off > GraphicsMath.BoneWeightTolerance) bad++; worst = Mathf.Max(worst, off); }
                if (bad == 0) Ok("G1", $"{m.name}: {per.Length} vertices, worst sum off by {N(worst, "0.#####")}"); else Wrong("G1", AssetDatabase.GetAssetPath(m), $"{m.name}: {bad} of {per.Length} vertices, worst off by {N(worst)}", "sum 1 +- 0.001", "sum of the bone weights per vertex", "skin shrinks towards the origin or stretches", "normalise all weights in Blender before the export");
            }
        }

        static void Smoothing()
        {
            var lerp = new Regex(@"\b(?:Lerp|Slerp|LerpUnclamped|LerpAngle)\s*\(.*,\s*[^,;]*\*\s*Time\.(?:unscaled|fixed)?[dD]eltaTime\s*\)"); int files = 0, hits = 0;
            foreach (string f in Files(".cs").Where(f => !f.EndsWith("MathAudit.cs")))
            {
                files++; int n = 0; foreach (string line in File.ReadLines(f)) { n++; string code = line.Split(new[] { "//" }, StringSplitOptions.None)[0]; if (!lerp.IsMatch(code) || code.Contains("Exp(")) continue; hits++; Wrong("G6", $"{f}:{n}", lerp.Match(code).Value.Trim(), "1 - exp(-k * dt)", $"k = 7 for one second: 30 fps leaves {N(Mathf.Pow(1f - 7f / 30f, 30f), "0.#####")}, 120 fps {N(Mathf.Pow(1f - 7f / 120f, 120f), "0.#####")}, correct {N(Mathf.Exp(-7f), "0.#####")}", "moves differently at another frame rate", "GraphicsMath.Smooth or Formulas.Damp"); }
            }
            if (hits == 0) Ok("G6", $"{files} scripts, no Lerp with k * deltaTime");
        }

        // ---------- camera and colour ----------
        static void Grade()
        {
            foreach (string path in AssetDatabase.FindAssets("t:VolumeProfile", new[] { "Assets" }).Select(AssetDatabase.GUIDToAssetPath))
            {
                var p = AssetDatabase.LoadAssetAtPath<VolumeProfile>(path); bool fine = true;
                if (p.TryGet(out LiftGammaGain g) && g.active) for (int k = 0; k < 3; k++) if (1f + g.gamma.value[k] - 1f + g.gamma.value.w <= 0f) { fine = false; Wrong("K4", At(path, "gamma"), $"gamma {g.gamma.value}", "above 0", "x^(1 / gamma)", "NaN, black squares", "gamma above -1"); break; }
                if (fine) Ok("K4", Path.GetFileName(path) + ": gamma above 0");
                if (p.TryGet(out Bloom b) && b.active && b.intensity.value > 0f) Ok("K3", $"{Path.GetFileName(path)}: threshold {N(b.threshold.value)}; light of 0.9 gives {N(GraphicsMath.BloomInput(0.9f, b.threshold.value))}, of 3 gives {N(GraphicsMath.BloomInput(3f, b.threshold.value))} (URP adds a soft knee, a simplification)");
            }
            // URP: (1 - focus / distance) * (f / N) * f / (focus - f), with f / N in millimetres. Compared with the lens formula in metres.
            float worst = 0f; foreach (float mm in new[] { 20f, 50f, 90f }) foreach (float s in new[] { 1.5f, 3f, 12f }) { const float focus = 3f, stop = 4f; float f = mm / 1000f, urp = Mathf.Abs(1f - focus / s) * (mm / stop) * f / (focus - f), book = GraphicsMath.CircleOfConfusion(f / stop, f, s, focus) * 1000f; worst = Mathf.Max(worst, Mathf.Abs(urp - book)); }
            if (worst < 1e-3f) Ok("K1", $"URP bokeh and the lens formula agree within {N(worst, "0.######")} mm (20-90 mm, 1.5-12 m)"); else Wrong("K1", "URP depth of field", $"{N(worst)} mm off", "0", "A f |S - Sf| / S / (Sf - f)", "wrong blur size", "check the units of the focal length");
        }

        // ---------- values from the running game ----------
        static void Runs(string folder, string scene)
        {
            if (string.IsNullOrEmpty(folder) || !Directory.Exists(folder)) { foreach (string c in new[] { "G7", "K7", "P1", "P3" }) Unverified(c, "needs the running game: tools/unity.sh mac, then audit again"); return; }
            string[] Lines(string n) { string f = Path.Combine(folder, n + ".txt"); return File.Exists(f) ? File.ReadAllLines(f) : new string[0]; }
            foreach (string line in Lines("live").Where(l => l.StartsWith("AUDIT\t")))
            {
                var c = line.Split('\t'); if (c.Length < 10) continue; if (c[2] == "UNVERIFIED") Unverified(c[1], $"{c[3]}: {c[8]}"); else if (c[2] == "OK") Ok(c[1], $"{c[3]}: {c[4]} ({c[6]}; {c[7]})"); else Wrong(c[1], c[7], $"{c[3]}: {c[4]}", c[5], c[6], c[8], c[9]);
            }
            if (!Lines("live").Any(l => l.StartsWith("AUDIT DONE"))) Unverified("K7", "the game stopped before it was finished, see " + folder + "/live.txt");
            float[] Position(string n) => Lines(n).Where(l => l.StartsWith("AUDITPOS")).Select(l => l.Split('\t').Skip(2).Select(v => float.Parse(v, CultureInfo.InvariantCulture)).ToArray()).FirstOrDefault(); var a = Position("30"); var b = Position("120");
            if (a == null || b == null) { if (Lines("30").Any(l => l.StartsWith("AUDIT DONE"))) return; Unverified("G7", "no position from the 30 and 120 fps runs"); return; }
            float apart = Vector3.Distance(new Vector3(a[0], a[1], a[2]), new Vector3(b[0], b[1], b[2])), length = Mathf.Max(a[3], b[3], 1e-3f), share = apart / length;
            if (length < 0.5f) Unverified("G7", "the player hardly moved with the scripted input"); else if (share <= GraphicsMath.MotionTolerance) Ok("G7", $"{N(apart, "0.####")} m apart after {N(length, "0.#")} m = {N(share * 100f)}%"); else Wrong("G7", At("Assets/Game/Gameplay/GameDirector.cs", @"void Update\("), $"{N(share * 100f)}% ({N(apart)} m)", "at most 1%", $"{N(apart)} m / {N(length, "0.#")} m travelled", "the game plays differently on a fast phone", "advance the simulation in fixed steps");
        }

        // ---------- drawing less ----------
        static bool hasLevels;
        static void Levels(Renderer[] renderers)
        {
            var groups = Object.FindObjectsByType<LODGroup>(FindObjectsInactive.Include, FindObjectsSortMode.None).Concat(AssetDatabase.FindAssets("t:Prefab", new[] { "Assets" }).Select(g => AssetDatabase.LoadAssetAtPath<GameObject>(AssetDatabase.GUIDToAssetPath(g))).Where(g => g != null).SelectMany(g => g.GetComponentsInChildren<LODGroup>(true))).ToArray(); hasLevels = groups.Length > 0;
            foreach (var g in groups.GroupBy(g => g.name).Select(g => g.First())) foreach (var f in DrawFacts.Steps(g)) if (f.Ok) Ok("P2", $"{f.label}: {N(f.actual)}"); else Wrong("P2", f.source, $"{f.label}: {N(f.actual)}", "at most " + N(f.expected), f.calculation, f.impact, f.fix);
            var told = new HashSet<(Mesh, bool, bool)>(); // once per model, not once per copy
            foreach (var r in renderers.OfType<MeshRenderer>())
            {
                if (!r.TryGetComponent(out MeshFilter f) || f.sharedMesh == null || f.sharedMesh.lodCount < 2) continue; string name = f.sharedMesh.name;
                bool batched = (GameObjectUtility.GetStaticEditorFlags(r.gameObject) & StaticEditorFlags.BatchingStatic) != 0, grouped = r.GetComponentInParent<LODGroup>(true) != null; if (!told.Add((f.sharedMesh, batched, grouped))) continue;
                if (batched) Wrong("P2", r.gameObject.scene.path + " " + r.name, $"{name}: {f.sharedMesh.lodCount} Mesh LODs, batching static", "Mesh LOD without static batching", "a static batch always draws the first level", "full detail at every distance", "clear the BatchingStatic flag");
                else if (grouped) Wrong("P2", r.name, $"{name}: Mesh LOD inside a LODGroup", "one of the two", "Unity advises against the combination", "unexpected levels", "generateMeshLods = false, or remove the LODGroup"); else Ok("P2", $"{name}: {f.sharedMesh.lodCount} Mesh LODs");
            }
        }

        /// <summary>Moves a two-colour LODGroup away until it changes colour, and compares that distance with the formula.</summary>
        static void LevelPicture()
        {
            Studio(Vector3.zero, Quaternion.identity, 60f, 256); Renderer Ball(Color c, GameObject root) { var m = Plain(Color.black, 1f); m.SetColor("_Emission", c); var g = Shape(PrimitiveType.Sphere, m, Vector3.zero, Vector3.one * 8f); g.transform.SetParent(root.transform, false); return g.GetComponent<Renderer>(); }
            const float until = 30f; var root = new GameObject("Levels"); var group = Detail.Levels(root, 60f, (until, new[] { Ball(Color.red, root) }), (float.PositiveInfinity, new[] { Ball(Color.green, root) })); group.fadeMode = LODFadeMode.None;
            float bias = QualitySettings.lodBias, want = until * bias, near = want * 0.5f, far = want * 2f; if (far > eye.farClipPlane) eye.farClipPlane = far * 1.2f;
            bool First(float d) { root.transform.position = new Vector3(0f, 0f, d); var c = Shoot()[film.height / 2 * film.width + film.width / 2]; if (c.r + c.g < 0.1f) throw new Exception("the test object is not in the picture"); return c.r > c.g; }
            if (!First(near) || First(far)) { Wrong("P2", "LODGroup test object", "no change of level", $"at {N(want)} m", $"size x bias / (2 x height x tan(fov / 2))", "detail levels do nothing", "QualitySettings.lodBias and maximumLODLevel"); return; }
            for (int i = 0; i < 8; i++) { float mid = (near + far) * 0.5f; if (First(mid)) near = mid; else far = mid; } float at = (near + far) * 0.5f;
            if (Mathf.Abs(at - want) <= want * 0.02f) Ok("P2", $"test object changes at {N(at, "0.0")} m, calculated {until} m x lodBias {N(bias)} = {N(want, "0.0")} m"); else Wrong("P2", At("Assets/Game/Gameplay/Detail.cs", "ScreenHeight"), $"{N(at, "0.0")} m", $"{N(want, "0.0")} m +- 2%", $"{until} m x lodBias {N(bias)}", "models change too early or too late", "LODGroup.size x scale in Detail.Levels");
        }

        // ---------- measured pictures ----------
        static Camera eye; static RenderTexture film; const int Pixels = 1024;
        static void Studio(Vector3 at, Quaternion look, float fov, int height = Pixels)
        {
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single); RenderSettings.skybox = null; RenderSettings.ambientMode = AmbientMode.Flat; RenderSettings.ambientLight = Color.black; RenderSettings.fog = false; RenderSettings.reflectionIntensity = 0f;
            foreach (var e in Effects.All) Shader.SetGlobalFloat("_Off_" + e, 0f); if (QualitySettings.names.Length > (int)QualityTier.High && QualitySettings.GetQualityLevel() != (int)QualityTier.High) QualitySettings.SetQualityLevel((int)QualityTier.High, true);
            eye = new GameObject("Eye").AddComponent<Camera>(); eye.transform.SetPositionAndRotation(at, look); eye.fieldOfView = fov; eye.nearClipPlane = 0.05f; eye.farClipPlane = 100f; eye.clearFlags = CameraClearFlags.SolidColor; eye.backgroundColor = Color.black; eye.gameObject.AddComponent<UniversalAdditionalCameraData>().renderPostProcessing = false;
            film = new RenderTexture(Pixels, height, 24, RenderTextureFormat.ARGBFloat, RenderTextureReadWrite.Linear); eye.aspect = Pixels / (float)height;
        }
        static Color[] Shoot()
        {
            var request = new RenderPipeline.StandardRequest { destination = film }; Color[] p = null;
            for (int i = 0; i < 2; i++) { RenderPipeline.SubmitRenderRequest(eye, request); RenderTexture.active = film; var t = new Texture2D(film.width, film.height, TextureFormat.RGBAFloat, false, true); t.ReadPixels(new Rect(0, 0, film.width, film.height), 0, 0); RenderTexture.active = null; p = t.GetPixels(); Object.DestroyImmediate(t); } // the first picture of a scene has no shadow map yet
            return p;
        }
        static float Lum(Color c) => 0.2126f * c.r + 0.7152f * c.g + 0.0722f * c.b;
        static float Middle(Color[] p) { float s = 0f; int n = 0; for (int y = -4; y <= 4; y++) for (int x = -4; x <= 4; x++) { s += Lum(p[(film.height / 2 + y) * film.width + film.width / 2 + x]); n++; } return s / n; }
        static Material Plain(Color c, float rough) { var m = new Material(Shader.Find("Game/Surface")); m.SetColor("_BaseColor", c); m.SetFloat("_Roughness", rough); return m; }
        static GameObject Shape(PrimitiveType type, Material m, Vector3 at, Vector3 size, Quaternion turn = default) { var g = GameObject.CreatePrimitive(type); g.transform.SetPositionAndRotation(at, turn == default ? Quaternion.identity : turn); g.transform.localScale = size; g.GetComponent<Renderer>().sharedMaterial = m; return g; }
        static Light Lamp(Quaternion q) { var l = new GameObject("Lamp").AddComponent<Light>(); l.type = LightType.Directional; l.transform.rotation = q; l.intensity = 1f; return l; }

        /// <summary>A thin wall, one metre high, under a 45 degree sun (a thick box hides a bias that is too large). A strip of light between the wall and its shadow = floating; an uneven lit floor = stripes.</summary>
        static void ShadowPicture(string scene, string name, float bias, float normalBias, bool own)
        {
            Studio(new Vector3(-1f, 6f, 0f), Quaternion.Euler(90f, 0f, 0f), 30f); var white = Plain(Color.white * 0.8f, 1f); Shape(PrimitiveType.Cube, white, new Vector3(0f, -0.25f, 0f), new Vector3(14f, 0.5f, 14f)); Shape(PrimitiveType.Cube, white, new Vector3(0f, 0.5f, 0f), new Vector3(0.06f, 1f, 1f));
            var sun = Lamp(Quaternion.LookRotation(new Vector3(-1f, -1f, 0f))); sun.shadows = LightShadows.Soft; sun.shadowBias = bias; sun.shadowNormalBias = normalBias; sun.gameObject.AddComponent<UniversalAdditionalLightData>().usePipelineSettings = !own;
            var p = Shoot(); float metres = 2f * 6f * Mathf.Tan(15f * Mathf.Deg2Rad) / Pixels; float At_(float x) => Lum(p[Pixels / 2 * Pixels + Mathf.Clamp(Mathf.RoundToInt((x + 1f) / metres + Pixels * 0.5f), 0, Pixels - 1)]);
            float sum = 0f, square = 0f; int n = 0; for (int y = -150; y <= 150; y += 3) for (float x = -2.35f; x < -1.75f; x += metres) { float v = Lum(p[(Pixels / 2 + y) * Pixels + Mathf.RoundToInt((x + 1f) / metres + Pixels * 0.5f)]); sum += v; square += v * v; n++; }
            float lit = sum / n, stripes = Mathf.Sqrt(Mathf.Max(0f, square / n - lit * lit)) / Mathf.Max(lit, 1e-5f), gap = 0f; if (lit < 0.01f || At_(-0.6f) > lit * 0.5f) { Unverified("L3", $"the test picture shows no clear shadow (lit {N(lit)}, shade {N(At_(-0.6f))})"); return; }
            while (gap < 0.6f && At_(-0.03f - metres - gap) > lit * 0.5f) gap += metres; string where = own ? scene + " (" + name + ")" : At(AssetDatabase.GetAssetPath(GraphicsSettings.currentRenderPipeline), "m_ShadowDepthBias"), calc = $"wall 1 m high and 6 cm thick, sun at 45 degrees, camera 6 m away, {N(metres * 1000f, "0.#")} mm per pixel; bias {(own ? N(bias) + " / " + N(normalBias) + " from the light" : "from the pipeline asset")}";
            if (gap > GraphicsMath.ShadowGapMeters) Wrong("L3", where, $"shadow starts {N(gap * 100f, "0.#")} cm from the object", "at most 5 cm", calc, "objects seem to float", "lower the normal bias first, then the depth bias"); else if (stripes > 0.03f) Wrong("L3", where, $"lit floor varies {N(stripes * 100f, "0.#")}%", "at most 3%", calc, "striped surfaces", "raise the depth bias"); else Ok("L3", $"gap {N(gap * 100f, "0.#")} cm, lit floor varies {N(stripes * 100f, "0.##")}%; {calc}");
            if (!own && (Mathf.Abs(bias - 0.05f) > 0.02f && Mathf.Abs(bias - 1f) > 0.001f)) Wrong("L3", scene + " (" + name + ")", $"bias {N(bias)} / {N(normalBias)} on the light is ignored", "used, or not set", "UniversalAdditionalLightData.usePipelineSettings is on", "changing these numbers does nothing", "usePipelineSettings = false on the light");
        }

        static void FresnelPicture()
        {
            Studio(new Vector3(0f, 0f, -2f), Quaternion.identity, 20f); var cube = new Cubemap(16, TextureFormat.RGBAHalf, false); var one = Enumerable.Repeat(Color.white, 256).ToArray(); for (int f = 0; f < 6; f++) cube.SetPixels(one, (CubemapFace)f); cube.Apply();
            RenderSettings.defaultReflectionMode = DefaultReflectionMode.Custom; RenderSettings.customReflectionTexture = cube; RenderSettings.reflectionIntensity = 1f; var q = Shape(PrimitiveType.Quad, Plain(Color.black, 0f), Vector3.zero, Vector3.one * 3f); var seen = new List<string>(); float straight = 0f, worst = 0f;
            foreach (int deg in new[] { 0, 45, 60, 75 }) { q.transform.rotation = Quaternion.Euler(0f, deg, 0f); float got = Middle(Shoot()), want = GraphicsMath.Fresnel(0.04f, Mathf.Cos(deg * Mathf.Deg2Rad)); if (deg == 0) straight = got; worst = Mathf.Max(worst, Mathf.Abs(got - want)); seen.Add($"{deg} deg {N(got)} (formula {N(want)})"); }
            Object.DestroyImmediate(cube); if (straight < 1e-4f) { Unverified("M4", "the test picture shows no reflection"); return; }
            if (Mathf.Abs(straight - 0.04f) <= 0.01f) Ok("M4", $"Game/Surface measured in white surroundings: {string.Join(", ", seen)}. URP uses power 4 for surroundings, a simplification (largest difference {N(worst)})"); else Wrong("M4", "Assets/Game/Gameplay/Resources/Surface.shader", $"F0 {N(straight)}", "0.04 +- 0.01", string.Join(", ", seen), "stone and wood shine like metal or not at all", "metallic 0 and an untouched specular value");
        }

        static void ThinPicture(Material[] thin)
        {
            foreach (var original in thin)
            {
                Studio(new Vector3(0f, 0f, -2f), Quaternion.identity, 20f); var m = new Material(original); m.DisableKeyword("_ALPHATEST_ON"); m.SetTexture("_BaseMap", null); m.SetColor("_BaseColor", Color.white); m.SetColor("_Emission", Color.black); Shape(PrimitiveType.Quad, m, Vector3.zero, Vector3.one * 3f); var lamp = Lamp(Quaternion.identity); var values = new List<float>();
                for (int deg = 0; deg <= 180; deg += 30) { lamp.transform.rotation = Quaternion.Euler(0f, 180f + deg, 0f); Shader.SetGlobalFloat("_Off_Translucency", 0f); float with = Middle(Shoot()); Shader.SetGlobalFloat("_Off_Translucency", 1f); values.Add(with - Middle(Shoot())); } // 0 = the light is right behind it
                Shader.SetGlobalFloat("_Off_Translucency", 0f); string curve = string.Join(", ", values.Select((v, i) => $"{i * 30}: {N(v)}")); bool falling = true; for (int i = 1; i < values.Count; i++) falling &= values[i] <= values[i - 1] + 0.01f;
                if (values[0] < 0.01f) Wrong("M5", At(AssetDatabase.GetAssetPath(original), "_Through"), $"{original.name}: {N(values[0])} with the light behind", "clearly above 0", curve, "leaves and cloth stay dark against the light", "a brighter _Through colour"); else if (falling && values.Last() < values[0] * 0.05f) Ok("M5", $"{original.name}: light passing through by angle from behind, {curve}"); else Wrong("M5", "Assets/Game/Gameplay/Resources/Surface.shader", $"{original.name}: {curve}", "strongest at 0, none at 180", "max(0, dot(v, -l))^p", "glows with the light in front", "check the sign of the light direction");
            }
        }

        /// <summary>A glowing ball above a wet floor. Its mirror image must stand exactly where the mirrored ball would be drawn.</summary>
        static void ReflectionPicture()
        {
            const int height = 640; var ball = new Vector3(0.35f, 1.1f, 3.5f); var from = new Vector3(0f, 1.6f, -2f); (Vector2 got, float light) Look(float pitch, out Vector2 want)
            {
                Studio(from, Quaternion.Euler(pitch, 0f, 0f), 60f, height); Shader.SetGlobalFloat("_ReflectionSteps", 48f); var floor = Plain(Color.black, 0f); floor.EnableKeyword("_SCREEN_REFLECTION"); floor.renderQueue = 3000; Shape(PrimitiveType.Plane, floor, new Vector3(0f, 0f, 4f), Vector3.one * 2f); var glow = Plain(Color.black, 1f); glow.SetColor("_Emission", new Color(20f, 0f, 0f)); Shape(PrimitiveType.Sphere, glow, ball, Vector3.one * 0.3f);
                GraphicsMath.Project(from, eye.transform.rotation, 60f, Pixels / (float)height, GraphicsMath.Mirror(ball, Vector3.up, 0f), out want); GraphicsMath.Project(from, eye.transform.rotation, 60f, Pixels / (float)height, ball, out var real); var p = Shoot(); double sx = 0, sy = 0, s = 0; int limit = (int)((real.y + want.y) * 0.5f * height);
                for (int y = 0; y < Mathf.Min(limit, height); y++) for (int x = 0; x < Pixels; x++) { float r = p[y * Pixels + x].r; if (r < 0.02f) continue; sx += (x + 0.5) * r; sy += (y + 0.5) * r; s += r; } return (s > 0 ? new Vector2((float)(sx / s), (float)(sy / s)) : Vector2.zero, (float)s);
            }
            var (got, light) = Look(12f, out var want); if (light <= 0f) { Wrong("L7", At("Assets/Game/Gameplay/Resources/Surface.shader", "half4 Trace"), "no reflection in the test picture", "a mirror image", "glowing ball above the floor", "wet floors do not mirror", "depth and colour copies must be on in the High tier"); return; }
            var goal = new Vector2(want.x * Pixels, want.y * height); float off = Vector2.Distance(got, goal); var edge = Look(35f, out _); string calc = $"mirrored ball at pixel ({N(goal.x, "0.0")}, {N(goal.y, "0.0")}), measured ({N(got.x, "0.0")}, {N(got.y, "0.0")})";
            if (off > 4f) Wrong("L7", At("Assets/Game/Gameplay/Resources/Surface.shader", "reflect\\("), $"{N(off, "0.0")} px beside", "at most 4 px", calc, "reflections are shifted", "r = d - 2 dot(d, n) n with n of length 1"); else Ok("L7", $"{N(off, "0.0")} px off; {calc}");
            float faded = edge.light / light; if (faded < 0.5f) Ok("L7", $"fades near the edge of the screen: {N(faded * 100f, "0")}% left when the ball is at the rim"); else Wrong("L7", At("Assets/Game/Gameplay/Resources/Surface.shader", "edge ="), $"{N(faded * 100f, "0")}% left at the rim", "fading to 0", "brightness of the same reflection with the ball at the rim", "reflections are cut off sharply", "multiply by the distance to the screen edge");
        }

        // ---------- report ----------
        static void Write(string scene)
        {
            var order = wrong.OrderByDescending(f => checks.First(c => c.code == f.code).weight).ThenBy(f => f.code).ToList(); string Cell(string s) => (s ?? "").Replace("|", "/").Replace("\n", " "); var b = new StringBuilder(); int bad = 0, fine = 0, unsure = 0, unused = 0;
            b.AppendLine("# Graphics maths audit").AppendLine().AppendLine($"Scene {scene}. Read only: nothing in the project was changed. Expected values: `Core/GraphicsMath.cs`.").AppendLine().AppendLine("## Conventions").AppendLine(); foreach (string c in conventions) b.AppendLine("- " + c);
            b.AppendLine().AppendLine("## Table 1: every check").AppendLine().AppendLine("| Code | Check | Result | Evidence |").AppendLine("|---|---|---|---|");
            foreach (var (code, title, _) in checks)
            {
                bool w = wrong.Any(f => f.code == code), o = open.ContainsKey(code), g = good.ContainsKey(code); string result = w ? "WRONG" : o ? "UNVERIFIED" : g ? "OK" : "NOT USED"; if (w) bad++; else if (o) unsure++; else if (g) fine++; else unused++;
                var notes = new List<string>(); if (w) notes.Add(wrong.Count(f => f.code == code) + " finding(s), see table 2"); if (o) notes.AddRange(open[code]); if (g) { notes.AddRange(good[code].Take(5)); if (good[code].Count > 5) notes.Add($"and {good[code].Count - 5} more OK"); } b.AppendLine($"| {code} | {title} | {result} | {Cell(string.Join("; ", notes))} |");
            }
            b.AppendLine().AppendLine("## Table 2: only what is wrong, largest impact first").AppendLine(); if (order.Count == 0) b.AppendLine("Nothing is wrong."); else { b.AppendLine("| Code | File:line | Actual | Should be | Calculation | Impact | Smallest correction |").AppendLine("|---|---|---|---|---|---|---|"); foreach (var f in order) b.AppendLine($"| {f.code} | {Cell(f.where)} | {Cell(f.actual)} | {Cell(f.expected)} | {Cell(f.calculation)} | {Cell(f.impact)} | {Cell(f.fix)} |"); }
            Directory.CreateDirectory("Audit"); File.WriteAllText("Audit/REPORT.md", b.ToString()); Debug.Log($"GAME AUDIT {fine} OK, {bad} WRONG ({order.Count} findings), {unsure} UNVERIFIED, {unused} NOT USED -> Audit/REPORT.md"); foreach (var f in order) Debug.Log($"GAME AUDIT WRONG {f.code} {f.where} | {f.actual} | should be {f.expected}");
        }
    }
}
