using System;
using System.Collections.Generic;
using System.Linq;
using Example.Core;
using Example.Gameplay;
using UnityEngine;
using UnityEngine.Rendering;

namespace Example.Scenery
{
    /// <summary>
    /// A small lighthouse cove that shows the six scenery techniques (scenery.md), all built from code.
    /// --without ground,tower,grass,water,shafts,glow   leaves some out, for before/after pictures from the same camera.
    /// </summary>
    public sealed class Cove : MonoBehaviour
    {
        public Camera cam;
        public Material rock, soil, wet, white, red, dark, glow, grass, water, shaft, beam;
        HashSet<string> without; GrassField field; Transform lamp;
        bool With(string name) => !without.Contains(name);

        void Start()
        {
            var args = Environment.GetCommandLineArgs(); int i = Array.IndexOf(args, "--without");
            without = new HashSet<string>(i >= 0 && i + 1 < args.Length ? args[i + 1].Split(',') : new string[0]);
            var unknown = without.Except(new[] { "ground", "tower", "grass", "water", "shafts", "glow" }).ToArray();
            if (unknown.Length > 0) Debug.LogError("CAPTURE ERROR no scenery part named " + string.Join(",", unknown)); // a typo must not look like proof

            float rough = With("ground") ? 1f : 0f;
            var island = Solid("Island", NoiseGround.Build(rough), rock, soil, wet);
            Tower(); Water(rough); if (With("grass")) Grass(rough); if (With("shafts")) Shafts(rough);
            Debug.Log($"SCENERY island={island.GetComponent<MeshFilter>().sharedMesh.triangles.Length / 3} triangles, grass={(field != null ? field.Count : 0)} of {(field != null ? field.Full : 0)} clumps, without={string.Join(",", without)}");
        }

        void OnDestroy() { if (GraphicsDirector.Instance != null) GraphicsDirector.Instance.Changed -= Thin; }
        void Thin() => field.Thin(GraphicsDirector.Instance.Tier.detailDensity);
        void Update() { if (lamp != null) lamp.localRotation = Quaternion.Euler(0f, Mathf.Sin(Time.time * 0.5f) * 25f, 0f); }

        GameObject Solid(string name, Mesh mesh, params Material[] materials)
        {
            var g = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer)); g.transform.SetParent(transform, false);
            g.GetComponent<MeshFilter>().sharedMesh = mesh; g.GetComponent<MeshRenderer>().sharedMaterials = materials; return g;
        }

        void Tower()
        {
            var at = new Vector3(NoiseGround.Flat.x, 1.9f, NoiseGround.Flat.y);
            if (!With("tower")) // the blockout: the size and the place, nothing else
            {
                var box = GameObject.CreatePrimitive(PrimitiveType.Cube); box.transform.SetParent(transform, false);
                box.transform.localScale = new Vector3(3f, 10.5f, 3f); box.transform.position = at + Vector3.up * 5.25f; box.GetComponent<Renderer>().sharedMaterial = white; return;
            }
            // side view (radius, height) and the material of each piece: 0 white, 1 red, 2 dark, 3 glass that glows
            var profile = new[] { new Vector2(2f, 0f), new Vector2(1.86f, 0.5f), new Vector2(1.72f, 2.2f), new Vector2(1.56f, 3.9f), new Vector2(1.4f, 5.6f), new Vector2(1.24f, 7.4f), new Vector2(1.75f, 7.45f), new Vector2(1.75f, 7.75f), new Vector2(0.95f, 7.75f), new Vector2(0.95f, 9f), new Vector2(1.25f, 9.05f), new Vector2(0.18f, 10.2f), new Vector2(0.08f, 10.9f) };
            var part = new[] { 2, 0, 1, 0, 1, 2, 2, 2, 3, 2, 1, 2 };
            var lit = glow; if (!With("glow")) { lit = new Material(glow); lit.SetColor("_Emission", Color.black); }
            Solid("Tower", Lathe.Build(profile, part, 10, 4), white, red, dark, lit).transform.position = at;
            foreach (float y in new[] { 1.4f, 3.1f, 4.8f, 6.5f }) Window(at, y, 1.86f - (y - 0.5f) * 0.09f, dark);
        }

        /// <summary>Set into the side that faces the camera.</summary>
        void Window(Vector3 foot, float height, float radius, Material m)
        {
            var w = GameObject.CreatePrimitive(PrimitiveType.Cube); w.transform.SetParent(transform, false);
            w.transform.localScale = new Vector3(0.3f, 0.5f, 0.2f); w.transform.position = foot + new Vector3(0f, height, -radius * Mathf.Cos(Mathf.PI / 10f)); w.GetComponent<Renderer>().sharedMaterial = m;
        }

        void Water(float rough)
        {
            const float size = 160f, step = 1f; int n = Mathf.RoundToInt(size / step), w = n + 1;
            var v = new Vector3[w * w]; var c = new Color32[w * w]; var t = new int[n * n * 6]; int k = 0;
            for (int j = 0; j < w; j++) for (int i = 0; i < w; i++)
            {
                float x = i * step - size / 2f, z = j * step - size / 2f; v[j * w + i] = new Vector3(x, NoiseGround.Sea, z);
                float depth = Mathf.Abs(x) < NoiseGround.Size / 2f && Mathf.Abs(z) < NoiseGround.Size / 2f ? NoiseGround.Sea - NoiseGround.Height(x, z, rough) : 3f;
                c[j * w + i] = new Color32((byte)(Mathf.Clamp01(depth / 3f) * 255f), 0, 0, 255);
                if (i == n || j == n) continue; int q = j * w + i;
                t[k++] = q; t[k++] = q + w; t[k++] = q + 1; t[k++] = q + 1; t[k++] = q + w; t[k++] = q + w + 1;
            }
            var mesh = new Mesh { name = "Sea", vertices = v, colors32 = c, triangles = t }; mesh.RecalculateBounds(); // 161 x 161 points
            var m = water; if (!With("water")) { m = new Material(water); m.SetFloat("_Plain", 1f); }
            Solid("Sea", mesh, m).GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
        }

        void Grass(float rough)
        {
            field = new GameObject("Grass").AddComponent<GrassField>(); field.transform.SetParent(transform, false); field.material = grass;
            field.Plant(new Rect(-14f, -10f, 28f, 20f), (x, z) =>
            {
                float h = NoiseGround.Height(x, z, rough), dx = NoiseGround.Height(x + 0.3f, z, rough) - h, dz = NoiseGround.Height(x, z + 0.3f, rough) - h;
                if (h < 1.3f || Mathf.Sqrt(dx * dx + dz * dz) > 0.22f) return null; // not under water, not on the cliff
                if (Vector2.Distance(new Vector2(x, z), NoiseGround.Flat) < 2.2f) return null; // not inside the tower
                return new Vector3(x, h - 0.03f, z);
            }, 7);
            if (GraphicsDirector.Instance != null) { GraphicsDirector.Instance.Changed += Thin; Thin(); }
        }

        void Shafts(float rough)
        {
            var toSun = -RenderSettings.sun.transform.forward; var rnd = new System.Random(5); float R(float a, float b) => a + (float)rnd.NextDouble() * (b - a);
            var sunbeams = new List<LightShafts.Beam>();
            for (int i = 0; i < 9; i++)
            {
                float x = -7f + i * 1.9f + R(-0.6f, 0.6f), z = R(-3f, 6f);
                sunbeams.Add(new LightShafts.Beam { from = new Vector3(x, 1f, z), axis = toSun, length = R(17f, 24f), startWidth = R(0.7f, 1.8f), endWidth = R(1.6f, 3.4f), phase = i * 0.37f });
            }
            LightShafts.Build("Sunbeams", sunbeams, shaft, transform);
            var two = new[] { -1f, 1f }.Select((side, i) => new LightShafts.Beam { from = Vector3.zero, axis = new Vector3(side, -0.02f, 0f), length = 24f, startWidth = 0.7f, endWidth = 4f, phase = i }).ToArray();
            lamp = LightShafts.Build("LampBeam", two, beam, transform).transform; lamp.position = new Vector3(NoiseGround.Flat.x, 1.9f + 8.4f, NoiseGround.Flat.y);

            float fov = cam.fieldOfView, aspect = cam.aspect, covered = 0f;
            foreach (var b in sunbeams.Concat(two)) covered += SceneryMath.Coverage(b.length, (b.startWidth + b.endWidth) / 2f, Vector3.Distance(cam.transform.position, b.from + b.axis.normalized * (b.length / 2f)), fov, aspect);
            Debug.Log($"SCENERY beams={sunbeams.Count + two.Length} cover={covered * 100f:0} % of the screen (at most)");
        }
    }
}
