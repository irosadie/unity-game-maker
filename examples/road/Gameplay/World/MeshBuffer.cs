using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Example.Gameplay.World
{
    /// <summary>Collects vertices and turns them into a scene object.</summary>
    internal sealed class MeshBuffer
    {
        private readonly List<Vector3> _positions = new();
        private readonly List<Vector3> _normals = new();
        private readonly List<Color> _colors = new();
        private readonly List<Vector2> _uvs = new();
        private readonly List<int> _indices = new();

        public bool IsEmpty => _indices.Count == 0;

        public int Vertex(Vector3 position, Vector3 normal, Color color, Vector2 uv = default)
        {
            _positions.Add(position);
            _normals.Add(normal);
            _colors.Add(color);
            _uvs.Add(uv);
            return _positions.Count - 1;
        }

        /// <summary>Corners in clockwise order as seen from the front.</summary>
        public void Quad(int a, int b, int c, int d)
        {
            _indices.Add(a);
            _indices.Add(b);
            _indices.Add(c);
            _indices.Add(a);
            _indices.Add(c);
            _indices.Add(d);
        }

        /// <summary>Upright textured card. The top sways in the wind, the bottom stays put.</summary>
        public void Card(Vector3 center, Vector3 right, float height, Rect uv, Color bottom, Color top, float sway)
        {
            bottom.a = 0f;
            top.a = sway;
            var up = Vector3.up * height;
            Quad(Vertex(center - right, Vector3.up, bottom, new Vector2(uv.xMin, uv.yMin)),
                Vertex(center - right + up, Vector3.up, top, new Vector2(uv.xMin, uv.yMax)),
                Vertex(center + right + up, Vector3.up, top, new Vector2(uv.xMax, uv.yMax)),
                Vertex(center + right, Vector3.up, bottom, new Vector2(uv.xMax, uv.yMin)));
        }

        /// <param name="lift">Raises every vertex onto the hills, for meshes that were laid out flat.</param>
        public GameObject Create(string name, Transform parent, Material material, bool shadows, bool recalculateNormals = false, System.Func<Vector3, Vector3> lift = null)
        {
            if (lift != null)
                for (var i = 0; i < _positions.Count; i++) _positions[i] = lift(_positions[i]);
            var mesh = new Mesh { name = name, indexFormat = _positions.Count > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16 };
            mesh.SetVertices(_positions);
            mesh.SetColors(_colors);
            mesh.SetUVs(0, _uvs);
            mesh.SetTriangles(_indices, 0);
            if (recalculateNormals) mesh.RecalculateNormals();
            else mesh.SetNormals(_normals);

            var result = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
            result.transform.SetParent(parent, false);
            result.GetComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = result.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = shadows ? ShadowCastingMode.On : ShadowCastingMode.Off;
            return result;
        }

        /// <summary>Hides an object once it is further away than this.</summary>
        public static void CullBeyond(GameObject target, float meters)
        {
            var renderer = target.GetComponent<Renderer>();
            var group = target.AddComponent<LODGroup>();
            group.SetLODs(new[] { new LOD(0.01f, new[] { renderer }) });
            group.RecalculateBounds();
            // LODGroup works with screen height; this converts from meters for a 60 degree view.
            var height = Mathf.Clamp01(group.size / (2f * meters * Mathf.Tan(30f * Mathf.Deg2Rad)));
            group.SetLODs(new[] { new LOD(Mathf.Max(0.01f, height), new[] { renderer }) });
        }
    }
}
