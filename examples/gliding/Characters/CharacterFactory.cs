using Example.Core;
using UnityEngine;

namespace Example.Characters
{
    /// <summary>Registers the module and loads the baked shapes from Resources/Characters.</summary>
    public sealed class CharacterFactory : ICharacterFactory
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Register() => Modules.Characters = new CharacterFactory();

        public ICharacterView CreatePlayer(Transform parent) => Child("Hero", parent).AddComponent<HeroView>();

        public INpcView CreateNpc(string npcId, Transform parent)
        {
            if (npcId == null || Resources.Load<GameObject>("Characters/npc_" + npcId) == null) npcId = NpcIds.Otter;
            var npc = Child(npcId, parent).AddComponent<NpcView>(); npc.Build(npcId); return npc;
        }

        public GameObject CreateKitten(string kittenId, Transform parent)
        {
            var go = Child("Cat " + kittenId, parent); go.AddComponent<KittenView>().Build(kittenId); return go;
        }

        internal static GameObject Child(string name, Transform parent)
        {
            var go = new GameObject(name); go.transform.SetParent(parent, false); return go;
        }

        internal static T Load<T>(string name) where T : Object => Resources.Load<T>("Characters/" + name);

        internal static MeshFilter Prop(string name, Transform parent, Mesh mesh, string material)
        {
            var go = Child(name, parent); var filter = go.AddComponent<MeshFilter>(); filter.sharedMesh = mesh;
            go.AddComponent<MeshRenderer>().sharedMaterial = Load<Material>(material); return filter;
        }

        /// <summary>When not playing (photo studio in the Editor), plain Destroy must not be used.</summary>
        internal static void Discard(Object o) { if (o == null) return; if (Application.isPlaying) Object.Destroy(o); else Object.DestroyImmediate(o); }
    }

    /// <summary>One rigged character: prefab + its own coloured mesh copy. The copy is released through Dispose.</summary>
    internal sealed class Rig
    {
        public readonly Transform root;
        public readonly SkinnedMeshRenderer skin;
        readonly Transform[] bones;
        readonly Vector3[] restPosition;
        readonly Quaternion[] restRotation;
        Mesh own;

        public Rig(string prefab, Transform parent, Palette palette = null)
        {
            var go = Object.Instantiate(CharacterFactory.Load<GameObject>(prefab), parent, false);
            go.name = prefab; root = go.transform; skin = go.GetComponent<SkinnedMeshRenderer>(); bones = skin.bones;
            restPosition = new Vector3[bones.Length]; restRotation = new Quaternion[bones.Length];
            for (int i = 0; i < bones.Length; i++) { restPosition[i] = bones[i].localPosition; restRotation[i] = bones[i].localRotation; }
            if (palette != null) Paint(palette);
        }

        public void Paint(Palette palette, Mesh source = null)
        {
            if (own == null || source != null) { var from = source != null ? source : skin.sharedMesh; CharacterFactory.Discard(own); own = Object.Instantiate(from); own.name = from.name; skin.sharedMesh = own; }
            MeshPainter.Paint(own, palette);
        }

        public int Index(string bone) { for (int i = 0; i < bones.Length; i++) if (bones[i].name == bone) return i; return 0; }
        public Transform this[int i] => bones[i];
        public Transform Bone(string name) => bones[Index(name)];
        public Vector3 RestPosition(int i) => restPosition[i];
        public Quaternion RestRotation(int i) => restRotation[i];
        /// <summary>Bone position in bind pose space, summed from its parents (only for bones without a rotated parent).</summary>
        public Vector3 BindPosition(int i) => skin.sharedMesh.bindposes[i].inverse.GetColumn(3);
        public void Dispose() => CharacterFactory.Discard(own);
    }
}
