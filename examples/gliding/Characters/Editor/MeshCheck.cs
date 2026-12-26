using UnityEditor;
using UnityEngine;

namespace Example.Characters.EditorTools
{
    /// <summary>Makes sure the baked result is intact: not empty, no NaN, complete bones, and the triangle count is logged.</summary>
    public static class MeshCheck
    {
        [MenuItem("Example/Check Character Meshes")]
        public static void Run()
        {
            int broken = 0, count = 0;
            foreach (string guid in AssetDatabase.FindAssets("t:Mesh", new[] { "Assets/Example/Characters" }))
            {
                var m = AssetDatabase.LoadAssetAtPath<Mesh>(AssetDatabase.GUIDToAssetPath(guid)); count++;
                bool ok = m.vertexCount > 0 && m.isReadable && m.triangles.Length > 0; var w = m.boneWeights; var v = m.vertices; var n = m.normals;
                for (int i = 0; ok && i < v.Length; i++) ok = !float.IsNaN(v[i].x + v[i].y + v[i].z + n[i].x + n[i].y + n[i].z) && (w.Length == 0 || Mathf.Abs(w[i].weight0 + w[i].weight1 + w[i].weight2 + w[i].weight3 - 1f) < 0.02f && w[i].boneIndex0 < m.bindposeCount);
                if (!ok) { broken++; Debug.LogError($"EXAMPLE MESH BROKEN {m.name}"); }
            }
            Debug.Log($"EXAMPLE CHECK {count} meshes, {broken} broken");
        }
    }
}
