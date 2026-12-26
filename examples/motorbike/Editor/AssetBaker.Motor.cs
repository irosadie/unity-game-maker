using System;
using Example.Game;
using UnityEditor;
using UnityEngine;

namespace Example.EditorTools
{
    public static partial class AssetBaker
    {
        static Material motorSurface, motorGlass;

        [MenuItem("Tools/EXAMPLE/Bake Rideable Motor Details")]
        public static void BakeRideableMotors()
        {
            ReadMaterialTable();
            cat = AssetDatabase.LoadAssetAtPath<Catalog>(Out + "Catalog.asset");
            vertexMat = cat.vertexMaterial;
            PrepareMotorMaterials();
            foreach (string bike in new[] { "underbone", "maxi" })
                Rig("v_" + bike + "_P", "r_" + bike, update: true);
            AssetDatabase.SaveAssets();
            Debug.Log("EXAMPLE player motorbike details: Underbone and Maxi done.");
        }

        static void PrepareMotorMaterials()
        {
            motorSurface = AssetDatabase.LoadAssetAtPath<Material>(Out + "Mat/motor_surface.mat");
            if (!motorSurface) motorSurface = Save(new Material(vertexMat), "motor_surface");
            motorSurface.EnableKeyword("_EXAMPLE_MOTORBIKE_DETAIL");
            EditorUtility.SetDirty(motorSurface);

            motorGlass = AssetDatabase.LoadAssetAtPath<Material>(Out + "Mat/motor_headlamp.mat");
            var lens = Shader.Find("Example/Headlamp Lens");
            if (!motorGlass) motorGlass = Save(new Material(lens), "motor_headlamp");
            else if (motorGlass.shader != lens)
            {
                var clean = new Material(lens);
                clean.name = motorGlass.name;
                EditorUtility.CopySerialized(clean, motorGlass);
                UnityEngine.Object.DestroyImmediate(clean);
            }
            EditorUtility.SetDirty(motorGlass);
        }

        // UV2.x selects the surface. UV2.yz holds dimensions in mesh space.
        static Vector4 MotorFinish(string asset, string part, string material, ref Color color, ref Vector4 finish)
        {
            bool underbone = asset.StartsWith("v_underbone", StringComparison.Ordinal);
            switch (material)
            {
                case "rubber" when part.StartsWith("wheel_", StringComparison.Ordinal):
                    bool front = part == "wheel_front";
                    float halfWidth = underbone ? (front ? .035f : .038f) : (front ? .05f : .059f);
                    float radius = underbone ? (front ? .283f : .288f) : (front ? .243f : .256f);
                    color = new Color(.20f, .205f, .215f);
                    return new Vector4(1, halfWidth, radius, 0);
                case "seat":
                    color = new Color(.145f, .15f, .16f);
                    finish.y = .26f;
                    return new Vector4(2, underbone ? .12f : .156f, 0, 0);
                case "chrome":
                    color *= .83f;
                    finish.x = .88f;
                    finish.y = .68f;
                    return new Vector4(3, 0, 0, 0);
                case "steel":
                case "engine":
                    finish.x = .72f;
                    finish.y = .47f;
                    return new Vector4(3, 0, 0, 0);
                case "brake_disc":
                    finish.x = .78f;
                    finish.y = .58f;
                    return new Vector4(4, underbone ? .101f : .116f, 0, 0);
                case "orange":
                case "red":
                    finish.y = .77f;
                    return new Vector4(5, 0, 0, 0);
                case "paint":
                    finish.y = .67f;
                    break;
            }
            return Vector4.zero;
        }

        static bool IsUnderboneReflector(Vector3 p) =>
            Mathf.Abs(p.x) < .054f && p.y > .270f && p.y < .378f && p.z > .002f && p.z < .040f;

        static void AddUnderboneReflector(Builder builder)
        {
            // Reflector dish behind the curved lens, following the opening of the original lamp.
            var rim = new[]
            {
                new Vector3(0, .278f, .014f), new Vector3(.044f, .282f, .013f),
                new Vector3(.075f, .299f, .009f), new Vector3(.084f, .324f, .008f),
                new Vector3(.074f, .347f, .008f), new Vector3(.049f, .359f, .003f),
                new Vector3(0, .365f, .002f), new Vector3(-.049f, .359f, .003f),
                new Vector3(-.074f, .347f, .008f), new Vector3(-.084f, .324f, .008f),
                new Vector3(-.075f, .299f, .009f), new Vector3(-.044f, .282f, .013f)
            };
            var center = new Vector3(0, .326f, -.017f);
            var middle = new Vector3[rim.Length];
            for (int i = 0; i < rim.Length; i++)
                middle[i] = Vector3.Lerp(center, rim[i], .52f) - Vector3.forward * .006f;

            var bucket = builder.b[motorSurface];
            for (int i = 0; i < rim.Length; i++)
            {
                int next = (i + 1) % rim.Length;
                float shine = i % 2 == 0 ? .84f : .76f;
                var silver = new Color(shine * .96f, shine, shine * 1.04f);
                Facet(center, middle[i], middle[next], silver);
                Facet(middle[i], rim[i], rim[next], silver);
                Facet(middle[i], rim[next], middle[next], silver);
            }

            void Facet(Vector3 a, Vector3 b, Vector3 c, Color32 silver)
            {
                var normal = Vector3.Cross(b - a, c - a).normalized;
                Vertex(a); Vertex(b); Vertex(c);
                void Vertex(Vector3 p)
                {
                    bucket.tris.Add(builder.v.Count);
                    builder.v.Add(p);
                    builder.n.Add(normal);
                    builder.uv.Add(Vector2.zero);
                    builder.c.Add(silver);
                    builder.m.Add(new Vector4(.37f, .56f, .26f, 0));
                    builder.detail.Add(Vector4.zero);
                }
            }
        }
    }
}
