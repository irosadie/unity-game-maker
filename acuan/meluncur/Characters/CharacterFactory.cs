using Acuan.Core;
using UnityEngine;

namespace Acuan.Characters
{
    /// <summary>Mendaftarkan modul dan memuat bentuk yang sudah dipanggang dari Resources/Characters.</summary>
    public sealed class CharacterFactory : ICharacterFactory
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Register() => Modules.Characters = new CharacterFactory();

        public ICharacterView CreatePlayer(Transform parent) => Child("Tokoh", parent).AddComponent<TokohView>();

        public INpcView CreateNpc(string npcId, Transform parent)
        {
            if (npcId == null || Resources.Load<GameObject>("Characters/npc_" + npcId) == null) npcId = NpcIds.Otter;
            var npc = Child(npcId, parent).AddComponent<NpcView>(); npc.Build(npcId); return npc;
        }

        public GameObject CreateKitten(string kittenId, Transform parent)
        {
            var go = Child("Kucing " + kittenId, parent); go.AddComponent<KittenView>().Build(kittenId); return go;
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

        /// <summary>Bila tidak sedang bermain (studio foto di Editor), Destroy biasa tidak boleh dipakai.</summary>
        internal static void Discard(Object o) { if (o == null) return; if (Application.isPlaying) Object.Destroy(o); else Object.DestroyImmediate(o); }
    }

    /// <summary>Satu karakter bertulang: prefab + salinan mesh berwarna sendiri. Salinan dilepas lewat Dispose.</summary>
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
        /// <summary>Posisi tulang dalam ruang pose ikat, dijumlah dari induk-induknya (hanya untuk tulang tanpa induk yang diputar).</summary>
        public Vector3 BindPosition(int i) => skin.sharedMesh.bindposes[i].inverse.GetColumn(3);
        public void Dispose() => CharacterFactory.Discard(own);
    }
}
