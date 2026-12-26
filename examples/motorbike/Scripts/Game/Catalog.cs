using System;
using System.Collections.Generic;
using UnityEngine;

namespace Example.Game
{
    /// <summary>List of prefabs baked by AssetBaker, looked up by a short id such as "v_underbone".</summary>
    public class Catalog : ScriptableObject
    {
        [Serializable] public struct Entry { public string id; public GameObject prefab; }
        public List<Entry> entries = new List<Entry>();
        public Material vertexMaterial, roadMaterial, alleyMaterial, walkMaterial, rainMaterial, skyMaterial;
        public Texture2D[] jackets;
        public SitPose sitPose;
        Dictionary<string, GameObject> map;

        public GameObject Get(string id)
        {
            if (map == null) { map = new Dictionary<string, GameObject>(); foreach (var e in entries) map[e.id] = e.prefab; }
            return map.TryGetValue(id, out var p) ? p : null;
        }
    }

    /// <summary>Bone rotations while seated, recorded from the rider's "sit" animation and used by every character.</summary>
    [Serializable] public class SitPose { public string[] bones; public Quaternion[] rotations; public Vector3 pelvis; }
}
