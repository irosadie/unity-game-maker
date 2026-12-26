using System;
using System.Collections.Generic;
using System.Linq;
using Example.Gameplay.Levels;
using UnityEngine;

namespace Example.Gameplay.Road
{
    [Serializable]
    public struct FloodPatch
    {
        public float start;
        [Min(3f)] public float length;
        [Tooltip("Meters right of the road center where the water begins and ends.")]
        public float from;
        public float to;
    }

    /// <summary>Stretches of road that go under shallow water when it rains hard enough.</summary>
    public sealed class FloodWater : MonoBehaviour
    {
        private const float Depth = 0.045f; // Above the road; bumps poke out, potholes fill up.
        private const float Step = 1f;
        private const float EdgeMeters = 1.4f;
        private const float ShowFrom = 0.02f;

        [SerializeField] private RoadTrack track;
        [SerializeField] private Material water;

        private static readonly int Puddles = Shader.PropertyToID("_Puddles");
        private readonly List<GameObject> _meshes = new();
        private float _level;
        private FloodPatch[] patches = Array.Empty<FloodPatch>();

        /// <summary>Call before the scene wakes up.</summary>
        public void Use(LevelLayout level) => patches = level.Floods.ToArray();

        /// <summary>How high the water stands, 0 (dry) to 1.</summary>
        public float Level
        {
            get => _level;
            set
            {
                _level = value;
                Shader.SetGlobalFloat(Puddles, value);
                foreach (var mesh in _meshes)
                    if (mesh.activeSelf != value > ShowFrom) mesh.SetActive(value > ShowFrom);
            }
        }

        public bool Contains(float distance, float offset)
        {
            foreach (var patch in patches)
                if (distance > patch.start && distance < patch.start + patch.length && offset > patch.from && offset < patch.to) return true;
            return false;
        }

        /// <summary>Meters to the next water in the lane at this offset: 0 inside it, infinity if there is none ahead.</summary>
        public float MetersAhead(float distance, float offset)
        {
            var nearest = float.PositiveInfinity;
            foreach (var patch in patches)
                if (offset > patch.from && offset < patch.to && distance < patch.start + patch.length)
                    nearest = Mathf.Min(nearest, Mathf.Max(0f, patch.start - distance));
            return nearest;
        }

        private void Start()
        {
            foreach (var patch in patches) _meshes.Add(Build(patch));
            Level = _level;
        }

        private void OnDestroy() => Shader.SetGlobalFloat(Puddles, 0f);

        // A ribbon along the road; vertex alpha fades towards its edges, where the shader makes a ragged shore.
        private GameObject Build(FloodPatch patch)
        {
            var rows = Mathf.CeilToInt(patch.length / Step) + 1;
            var columns = Mathf.CeilToInt((patch.to - patch.from) / Step) + 1;
            var vertices = new Vector3[rows * columns];
            var colors = new Color[vertices.Length];
            var triangles = new int[(rows - 1) * (columns - 1) * 6];
            for (var r = 0; r < rows; r++)
            for (var c = 0; c < columns; c++)
            {
                var along = patch.length * r / (rows - 1);
                var across = Mathf.Lerp(patch.from, patch.to, (float)c / (columns - 1));
                var pose = track.PoseAt(patch.start + along, across);
                var index = r * columns + c;
                vertices[index] = pose.position + Vector3.up * Depth;
                var edge = Mathf.Min(along / (EdgeMeters * 2f), (patch.length - along) / (EdgeMeters * 2f),
                    (across - patch.from) / EdgeMeters, (patch.to - across) / EdgeMeters);
                colors[index] = new Color(1f, 1f, 1f, Mathf.Clamp01(edge));
            }

            var t = 0;
            for (var r = 0; r < rows - 1; r++)
            for (var c = 0; c < columns - 1; c++)
            {
                var a = r * columns + c;
                triangles[t++] = a;
                triangles[t++] = a + columns;
                triangles[t++] = a + 1;
                triangles[t++] = a + 1;
                triangles[t++] = a + columns;
                triangles[t++] = a + columns + 1;
            }

            var mesh = new Mesh { name = "Flood", vertices = vertices, colors = colors, triangles = triangles };
            mesh.RecalculateBounds();
            var patchObject = new GameObject("Flood", typeof(MeshFilter), typeof(MeshRenderer));
            patchObject.transform.SetParent(transform, true);
            patchObject.GetComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = patchObject.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = water;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            patchObject.SetActive(false);
            return patchObject;
        }
    }
}
