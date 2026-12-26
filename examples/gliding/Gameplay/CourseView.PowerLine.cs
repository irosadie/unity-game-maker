using System.Collections.Generic;
using Example.Core;
using UnityEngine;

namespace Example.Gameplay
{
    /// <summary>
    /// Power lines crossing the river with orange marker balls. There are deliberately no pylons:
    /// the cable comes from far outside the river banks. The balls stand still; their position and size match the collision.
    /// </summary>
    public sealed partial class CourseView
    {
        const float BallRadius = 1.5f;
        /// <summary>Cable length to each side, and its rise at the end. Far enough that the ends are never seen.</summary>
        const float Reach = 220f, Rise = 90f;
        static readonly Color Orange = new Color(0.98f, 0.24f, 0.015f), Seam = new Color(0.16f, 0.04f, 0.01f),
            Wire = new Color(0.1f, 0.11f, 0.13f), White = new Color(0.82f, 0.84f, 0.86f);

        Mesh markerBall, cables;
        Material gloss;

        void PreparePowerLine()
        {
            gloss = new Material(material);
            gloss.SetFloat("_Gloss", 0.65f); gloss.SetFloat("_Emission", 0.12f); gloss.SetFloat("_Cull", 0f);
            markerBall = MarkerBallMesh();
            // All cables have the same shape, relative to their ball.
            var v = new List<Vector3>(); var c = new List<Color>(); var t = new List<int>();
            Span(v, c, t, 0f, 0f, 0.12f);
            Span(v, c, t, 10f, 4f, 0.06f);
            cables = Make(v, c, t);
        }

        void BuildPowerLine(Transform root)
        {
            Part(root, "Cable", cables, material);
            Part(root, "Ball", markerBall, gloss);
        }

        /// <summary>A sagging crosswise wire; its lowest point is at x = 0 at height low.</summary>
        static void Span(List<Vector3> v, List<Color> c, List<int> t, float low, float depth, float radius)
        {
            const int steps = 30;
            foreach (float side in new[] { -1f, 1f })
            {
                var from = new Vector3(0f, low, depth);
                for (int k = 1; k <= steps; k++)
                {
                    // Segments are denser near the ball, where the camera sees them up close.
                    float u = Mathf.Pow(k / (float)steps, 1.6f);
                    var to = new Vector3(side * Reach * u, low + Rise * u * u, depth);
                    Rod(v, c, t, from, to, radius, Wire);
                    from = to;
                }
            }
        }

        static void Part(Transform parent, string name, Mesh mesh, Material look)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            go.AddComponent<MeshRenderer>().sharedMaterial = look;
        }

        /// <summary>A ball of two halves: seam, water holes, and clamps where the cable passes through (x axis).</summary>
        static Mesh MarkerBallMesh()
        {
            var v = new List<Vector3>(); var c = new List<Color>(); var t = new List<int>();
            // The seam plane contains the cable and is tilted so it can be seen from behind.
            var seam = new Vector3(0f, 0.94f, 0.34f).normalized;
            // Built with the poles along the seam normal and then rotated, so the seam lies exactly on one row of vertices.
            Ball(v, c, t, Vector3.zero, Vector3.one * BallRadius,
                n => Mathf.Abs(n.y) < 0.02f ? 0.975f : 1f, n => Mathf.Abs(n.y) < 0.02f ? Seam : Orange, 96, 96);
            var tip = Quaternion.FromToRotation(Vector3.up, seam);
            for (int i = 0; i < v.Count; i++) v[i] = tip * v[i];
            foreach (var hole in new[] { new Vector3(-0.3f, 0.45f, -0.84f), new Vector3(0.42f, -0.2f, -0.88f), new Vector3(0.12f, -0.62f, -0.77f), new Vector3(-0.55f, -0.4f, -0.73f) })
                Ball(v, c, t, hole.normalized * (BallRadius - 0.02f), Vector3.one * 0.055f, _ => 1f, _ => Seam, 5, 8);
            foreach (float side in new[] { -1f, 1f })
            {
                var at = new Vector3(side * (BallRadius + 0.06f), 0f, 0f);
                Box(v, c, t, at, new Vector3(0.34f, 0.6f, 0.6f), Orange * 0.85f, Quaternion.identity);
                Rod(v, c, t, at + Vector3.right * (side * 0.15f), at + Vector3.right * (side * 0.55f), 0.19f, Wire);
                foreach (float y in new[] { -0.2f, 0.2f })
                    foreach (float z in new[] { -0.2f, 0.2f })
                        Ball(v, c, t, at + new Vector3(side * 0.18f, y, z), Vector3.one * 0.075f, _ => 1f, _ => White, 4, 8);
            }
            return Make(v, c, t);
        }

        /// <summary>Open-ended cylinder from a to b.</summary>
        static void Rod(List<Vector3> v, List<Color> c, List<int> t, Vector3 a, Vector3 b, float radius, Color color)
        {
            const int sides = 8;
            var turn = Quaternion.FromToRotation(Vector3.up, b - a);
            int start = v.Count;
            for (int k = 0; k <= sides; k++)
            {
                float angle = k * Mathf.PI * 2f / sides;
                var out_ = turn * new Vector3(Mathf.Cos(angle) * radius, 0f, Mathf.Sin(angle) * radius);
                v.Add(a + out_); v.Add(b + out_); c.Add(color); c.Add(color);
            }
            for (int k = 0; k < sides; k++)
            {
                int q = start + k * 2;
                t.Add(q); t.Add(q + 1); t.Add(q + 2); t.Add(q + 2); t.Add(q + 1); t.Add(q + 3);
            }
        }

        void DisposePowerLines()
        {
            Destroy(cables); Destroy(markerBall); Destroy(gloss);
        }
    }
}
