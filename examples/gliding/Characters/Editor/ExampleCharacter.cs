using System.Collections.Generic;
using Example.Core.Art;
using UnityEditor;
using UnityEngine;
using static Example.Characters.EditorTools.Sculpt;

namespace Example.Characters.EditorTools
{
    /// <summary>
    /// The shortest example of building a character from formulas, with no external asset: a round creature 0.9 m tall.
    /// The order is always the same: bones, body (formula blobs), small parts (spheres, tubes), then save.
    /// Run: tools/unity.sh method Example.Characters.EditorTools.ExampleCharacter.Bake
    /// </summary>
    public static class ExampleCharacter
    {
        // Fixed colours have numbers; the same number can get another colour for another costume.
        const int Eye = FurBit.Swatch, Glint = Eye + 1, Beak = Eye + 2, Leaf = Eye + 3, Trunk = Eye + 4;

        static readonly Vector3 Shoulder = new Vector3(0.26f, 0.46f, 0f), Hand = new Vector3(0.40f, 0.27f, 0.05f);

        // Distance formula: negative inside, positive outside. Smooth melts two shapes together without a seam.
        static float Body(Vector3 p)
        {
            float d = Sdf.Smooth(Sdf.Ellipsoid(p, new Vector3(0f, 0.32f, 0f), new Vector3(0.31f, 0.30f, 0.28f)),
                                 Sdf.Ellipsoid(p, new Vector3(0f, 0.60f, 0.01f), new Vector3(0.25f, 0.23f, 0.23f)), 0.10f);
            Vector3 m = Sdf.MirrorX(p);     // one formula for left and right
            d = Sdf.Smooth(d, Arm(m), 0.04f);
            return Mathf.Max(Sdf.Smooth(d, Sdf.Ellipsoid(m, new Vector3(0.13f, 0.045f, 0.10f), new Vector3(0.095f, 0.05f, 0.14f)), 0.035f), -p.y);
        }
        static float Arm(Vector3 m) => Sdf.Capsule(m, Shoulder, Hand, 0.055f, 0.065f);

        static Palette Colours()
        {
            var w = new Palette { fur = new Color(0.27f, 0.55f, 0.72f), white = new Color(1f, 0.96f, 0.88f), blush = new Color(1f, 0.55f, 0.5f), layers = FurBit.White | FurBit.Blush };
            w.swatch = new[] { new Color(0.10f, 0.09f, 0.12f), Color.white, new Color(0.98f, 0.66f, 0.22f), new Color(0.45f, 0.75f, 0.32f), new Color(0.40f, 0.30f, 0.20f) };
            return w;
        }

        [MenuItem("Example/Bake Example Character")]
        public static void Bake()
        {
            var material = new Material(Shader.Find("Example/Toon")) { name = "ExampleCharacter" };
            System.IO.Directory.CreateDirectory(ResourceDir); AssetDatabase.Refresh(); AssetDatabase.CreateAsset(material, ResourceDir + "/ExampleCharacter.mat");

            var s = new Sculpt("example_character");
            int root = s.AddBone("root", -1, Vector3.zero), body = s.AddBone("body", root, new Vector3(0f, 0.05f, 0f)), head = s.AddBone("head", body, new Vector3(0f, 0.48f, 0f));
            int left = s.AddBone("armL", body, new Vector3(-Shoulder.x, Shoulder.y, Shoulder.z)), right = s.AddBone("armR", body, Shoulder);

            // Bone weights come from the formula too: a vertex follows the nearest part, blending over 3 cm at the joints.
            s.Blob(Body, 0.018f, 1400, 0,
                Blend(0.03f, (body, p => Sdf.Ellipsoid(p, new Vector3(0f, 0.28f, 0f), new Vector3(0.29f, 0.28f, 0.27f))), (head, p => Sdf.Sphere(p, new Vector3(0f, 0.64f, 0f), 0.22f)),
                    (right, p => Arm(p)), (left, p => Arm(new Vector3(-p.x, p.y, p.z)))),
                Bit(FurBit.White, p => p.z < 0.05f ? -0.03f : -Sdf.Smooth(Sdf.Ellipsoid(p, new Vector3(0f, 0.30f, 0.25f), new Vector3(0.20f, 0.23f, 0.18f)), Sdf.Ellipsoid(p, new Vector3(0f, 0.60f, 0.22f), new Vector3(0.17f, 0.13f, 0.14f)), 0.05f)),
                Bit(FurBit.Blush, p => 0.038f - (Sdf.MirrorX(p) - new Vector3(0.135f, 0.555f, 0.20f)).magnitude),
                Set(Beak - Eye, p => 0.075f - p.y));

            foreach (float side in new[] { -1f, 1f })
            {
                // Hit = shoot from the front onto the surface, so the eyes always stick even when the head shape changes.
                Vector3 di = Hit(Body, new Vector3(0.095f * side, 0.645f, 1f), Vector3.back); Quaternion facing = Quaternion.LookRotation(Gradient(Body, di, 0.006f), Vector3.up);
                s.Ball(di, new Vector3(0.034f, 0.044f, 0.016f), facing, 10, Eye, Rigid(head));
                s.Ball(di + facing * new Vector3(-0.010f, 0.016f, 0.013f), new Vector3(0.011f, 0.013f, 0.006f), facing, 8, Glint, Rigid(head));
            }
            s.Ball(Hit(Body, new Vector3(0f, 0.585f, 1f), Vector3.back), new Vector3(0.050f, 0.026f, 0.048f), Quaternion.identity, 10, Beak, Rigid(head));

            var log = new List<Vector3>(); for (int k = 0; k <= 6; k++) { float u = k / 6f; log.Add(new Vector3(0.03f * u * u, 0.81f + 0.10f * u, 0f)); }
            s.Tube(log, u => Vector2.one * Mathf.Lerp(0.013f, 0.007f, u), 6, Trunk, Rigid(head));
            s.Ball(new Vector3(0.10f, 0.925f, 0f), new Vector3(0.080f, 0.012f, 0.042f), Quaternion.Euler(0f, 0f, 18f), 10, Leaf, Rigid(head));

            // Null palette = colours are filled at runtime through MeshPainter, for characters that can change costume.
            s.SaveRig(Colours(), material, new Bounds(new Vector3(0f, 0.45f, 0f), Vector3.one * 1.4f));
            AssetDatabase.SaveAssets();
        }
    }
}
