using System.Collections.Generic;
using System.Linq;
using Acuan.Gameplay.Levels;
using UnityEngine;

namespace Acuan.Gameplay.Road
{
    /// <summary>Speed bumps ("polisi tidur") laid across the road.</summary>
    [DefaultExecutionOrder(-90)]
    public sealed class SpeedBumps : MonoBehaviour
    {
        private const int Profile = 9;
        private const int Stripes = 12;

        [SerializeField] private RoadTrack track;
        [SerializeField] private RoadSurface surface;
        [SerializeField] private Material material;
        [Tooltip("Warning sign placed before each bump.")]
        [SerializeField] private GameObject sign;
        [SerializeField, Range(0.02f, 0.15f)] private float height = 0.06f;
        [SerializeField, Range(0.3f, 2f)] private float length = 0.9f;

        private float[] distances;

        public IReadOnlyList<float> Distances => distances;

        /// <summary>Call before the scene wakes up.</summary>
        public void Use(LevelLayout level) => distances = level.SpeedBumps.ToArray();

        private void Awake()
        {
            var mesh = Build();
            foreach (var distance in distances)
            {
                var pose = track.PoseAt(distance);
                var bump = new GameObject("SpeedBump", typeof(MeshFilter), typeof(MeshRenderer), typeof(MeshCollider), typeof(RoadSurfaceArea));
                bump.transform.SetParent(transform);
                bump.transform.SetPositionAndRotation(pose.position, pose.rotation);
                bump.GetComponent<MeshFilter>().sharedMesh = mesh;
                bump.GetComponent<MeshRenderer>().sharedMaterial = material;
                bump.GetComponent<MeshCollider>().sharedMesh = mesh;
                bump.GetComponent<RoadSurfaceArea>().Surface = surface;

                if (!sign) continue;
                var post = track.PoseAt(distance - 28f, -track.Width / 2f - 1.6f);
                Instantiate(sign, post.position, post.rotation, transform);
            }
        }

        private Mesh Build()
        {
            var width = track.Width - 0.5f;
            var vertices = new List<Vector3>();
            var colors = new List<Color>();
            var triangles = new List<int>();
            for (var s = 0; s < Stripes; s++)
            {
                var color = s % 2 == 0 ? new Color(0.72f, 0.47f, 0.03f, 0f) : new Color(0.03f, 0.03f, 0.03f, 0f);
                for (var side = 0; side < 2; side++)
                for (var p = 0; p < Profile; p++)
                {
                    var t = p / (Profile - 1f);
                    vertices.Add(new Vector3((s + side) * width / Stripes - width / 2f, Mathf.Sin(t * Mathf.PI) * height - 0.004f, (t - 0.5f) * length));
                    colors.Add(color);
                }

                var first = s * Profile * 2;
                for (var p = 0; p < Profile - 1; p++)
                {
                    int a = first + p, b = a + Profile;
                    triangles.AddRange(new[] { a, a + 1, b, b, a + 1, b + 1 });
                }
            }

            var mesh = new Mesh { name = "SpeedBump" };
            mesh.SetVertices(vertices);
            mesh.SetColors(colors);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateNormals();
            return mesh;
        }
    }
}
