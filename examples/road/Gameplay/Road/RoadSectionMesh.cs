using System;
using System.Collections.Generic;
using UnityEngine;

namespace Example.Gameplay.Road
{
    /// <summary>
    /// Builds the mesh of one road section, including its bumps. UVs are metres (across, along);
    /// vertex colour holds loose soil (r) and pothole depth (g) for the road shader.
    /// </summary>
    internal static class RoadSectionMesh
    {
        private const float ShoulderWidth = 1.2f;
        private const float ShoulderDrop = 0.15f;
        private const float BlendMeters = 4f;
        private const float MetersPerPothole = 5f;
        private const int FlatStride = 5;

        public static Mesh Build(ReadOnlySpan<Pose> path, float step, float width, float startDistance, RoadSurface surface, System.Random random)
        {
            var lanes = Mathf.RoundToInt(width / step) + 1;
            var rows = path.Length;
            var heights = CreateHeights(rows, lanes, step, surface, random);

            // A flat road needs far fewer vertices than a bumpy one.
            var stride = surface.Profile == RoadProfile.Flat ? FlatStride : 1;
            var rowIndices = Indices(rows, stride);
            var laneIndices = Indices(lanes, stride);
            var columns = laneIndices.Count + 2; // One extra on each side for the shoulder.

            var vertices = new Vector3[rowIndices.Count * columns];
            var uvs = new Vector2[vertices.Length];
            var colors = new Color[vertices.Length];
            for (var i = 0; i < rowIndices.Count; i++)
            for (var c = 0; c < columns; c++)
            {
                var r = rowIndices[i];
                var shoulder = c == 0 || c == columns - 1;
                var lane = laneIndices[Mathf.Clamp(c - 1, 0, laneIndices.Count - 1)];
                var x = lane * step - width / 2f;
                if (shoulder) x += c == 0 ? -ShoulderWidth : ShoulderWidth;
                var y = shoulder ? -ShoulderDrop : heights[r, lane];

                var index = i * columns + c;
                vertices[index] = path[r].position + path[r].right * x + Vector3.up * y;
                uvs[index] = new Vector2(x, startDistance + r * step);

                var toEnd = Mathf.Min(r, rows - 1 - r) * step;
                var soil = shoulder ? 1f : c == 1 || c == columns - 2 ? 0.5f : surface.LooseSoil;
                var depth = surface.Profile == RoadProfile.Potholes && !shoulder ? -heights[r, lane] / surface.BumpHeight : 0f;
                colors[index] = new Color(Mathf.Max(soil, 0.75f * (1f - toEnd / BlendMeters)), Mathf.Clamp01(depth * 1.3f), 0f, 0f);
            }

            var triangles = new List<int>(vertices.Length * 6);
            for (var r = 0; r < rowIndices.Count - 1; r++)
            for (var c = 0; c < columns - 1; c++)
            {
                var a = r * columns + c;
                triangles.Add(a);
                triangles.Add(a + columns);
                triangles.Add(a + 1);
                triangles.Add(a + 1);
                triangles.Add(a + columns);
                triangles.Add(a + columns + 1);
            }

            var mesh = new Mesh { name = surface.name, vertices = vertices, uv = uvs, colors = colors };
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        private static List<int> Indices(int count, int stride)
        {
            var result = new List<int>();
            for (var i = 0; i < count - 1; i += stride) result.Add(i);
            result.Add(count - 1);
            return result;
        }

        private static float[,] CreateHeights(int rows, int lanes, float step, RoadSurface surface, System.Random random)
        {
            var heights = new float[rows, lanes];
            if (surface.Profile == RoadProfile.Potholes)
                AddPotholes(heights, step, surface.BumpHeight, random);
            else if (surface.Profile != RoadProfile.Flat)
                AddNoise(heights, step, surface, (float)random.NextDouble() * 1000f);

            // Fade to zero at both ends so neighbouring sections meet without a step.
            for (var r = 0; r < rows; r++)
            {
                var blend = Mathf.Clamp01(Mathf.Min(r, rows - 1 - r) * step / BlendMeters);
                for (var l = 0; l < lanes; l++) heights[r, l] *= blend;
            }
            return heights;
        }

        private static void AddNoise(float[,] heights, float step, RoadSurface surface, float offset)
        {
            for (var r = 0; r < heights.GetLength(0); r++)
            for (var l = 0; l < heights.GetLength(1); l++)
            {
                float along = r * step, across = l * step;
                heights[r, l] = surface.BumpHeight * (surface.Profile == RoadProfile.Rubble
                    ? Mathf.PerlinNoise(along * 0.7f + offset, across * 0.7f) * 2f - 1f
                    : Mathf.Sin(along * (2f * Mathf.PI / 9f)) * 0.6f + Mathf.PerlinNoise(along * 0.25f + offset, across * 0.25f) - 0.5f);
            }
        }

        private static void AddPotholes(float[,] heights, float step, float depth, System.Random random)
        {
            int rows = heights.GetLength(0), lanes = heights.GetLength(1);
            var count = Mathf.RoundToInt(rows * step / MetersPerPothole);
            for (var i = 0; i < count; i++)
            {
                // Spread evenly along the road so there is always a way around.
                var centerRow = (i + (float)random.NextDouble()) * rows / count;
                var centerLane = (float)random.NextDouble() * (lanes - 1);
                var radius = Mathf.Lerp(0.8f, 1.4f, (float)random.NextDouble()) / step;

                for (var r = Mathf.Max(0, Mathf.FloorToInt(centerRow - radius)); r <= Mathf.Min(rows - 1, centerRow + radius); r++)
                for (var l = Mathf.Max(0, Mathf.FloorToInt(centerLane - radius)); l <= Mathf.Min(lanes - 1, centerLane + radius); l++)
                {
                    var distance = new Vector2(r - centerRow, l - centerLane).magnitude / radius;
                    if (distance < 1f) heights[r, l] = Mathf.Min(heights[r, l], -depth * (1f - distance * distance));
                }
            }
        }
    }
}
