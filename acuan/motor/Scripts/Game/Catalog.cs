using System;
using System.Collections.Generic;
using UnityEngine;

namespace Acuan.Game
{
    /// <summary>Daftar prefab hasil AssetBaker, dicari dengan id pendek seperti "v_bebek".</summary>
    public class Catalog : ScriptableObject
    {
        [Serializable] public struct Entry { public string id; public GameObject prefab; }
        public List<Entry> entries = new List<Entry>();
        public Material vertexMaterial, roadMaterial, gangMaterial, walkMaterial, rainMaterial, skyMaterial;
        public Texture2D[] jackets;
        public SitPose sitPose;
        Dictionary<string, GameObject> map;

        public GameObject Get(string id)
        {
            if (map == null) { map = new Dictionary<string, GameObject>(); foreach (var e in entries) map[e.id] = e.prefab; }
            return map.TryGetValue(id, out var p) ? p : null;
        }
    }

    /// <summary>Rotasi tulang saat duduk, direkam dari animasi "sit" milik rider dan dipakai semua karakter.</summary>
    [Serializable] public class SitPose { public string[] bones; public Quaternion[] rotations; public Vector3 pelvis; }
}
