using Acuan.Core;
using UnityEngine;

namespace Acuan.Gameplay
{
    /// <summary>Kotak abu-abu Tahap 1. Dipakai hanya bila modul Characters belum terpasang.</summary>
    sealed class FallbackCharacters : ICharacterFactory
    {
        public ICharacterView CreatePlayer(Transform parent) => Make("Tokoh (pengganti)", parent).AddComponent<FallbackCharacter>();
        public INpcView CreateNpc(string id, Transform parent) { var go = Make(id, parent); Shape(PrimitiveType.Capsule, go.transform, Vector3.up, Vector3.one); return go.AddComponent<FallbackNpc>(); }
        public GameObject CreateKitten(string id, Transform parent) { var go = Make(id, parent); Shape(PrimitiveType.Sphere, go.transform, Vector3.up * 0.4f, Vector3.one * 0.8f); return go; }
        internal static GameObject Make(string name, Transform parent) { var go = new GameObject(name); go.transform.SetParent(parent, false); return go; }
        internal static Transform Shape(PrimitiveType type, Transform parent, Vector3 pos, Vector3 scale)
        {
            var go = GameObject.CreatePrimitive(type); Object.Destroy(go.GetComponent<Collider>());
            go.transform.SetParent(parent, false); go.transform.localPosition = pos; go.transform.localScale = scale;
            go.GetComponent<MeshRenderer>().sharedMaterial = Resources.Load<Material>("AcuanToon"); return go.transform;
        }
    }

    sealed class FallbackNpc : MonoBehaviour, INpcView
    {
        public Transform Root => transform;
        public void Wave() { }
        public void ReceivePackage() { }
    }

    sealed class FallbackCharacter : MonoBehaviour, ICharacterView
    {
        IGlideReadout readout; Transform body, canopy;
        public Transform Root => transform;
        public Transform Head => body;
        public Transform LeftTip { get; private set; }
        public Transform RightTip { get; private set; }
        void Awake()
        {
            body = FallbackCharacters.Make("Tubuh", transform).transform;
            FallbackCharacters.Shape(PrimitiveType.Cube, body, new Vector3(0, .1f, 0), new Vector3(.8f, .12f, 2.2f));
            FallbackCharacters.Shape(PrimitiveType.Capsule, body, new Vector3(0, 1, 0), new Vector3(.8f, .7f, .8f));
            FallbackCharacters.Shape(PrimitiveType.Cube, body, new Vector3(-.25f, 1.8f, 0), Vector3.one * .25f);
            FallbackCharacters.Shape(PrimitiveType.Cube, body, new Vector3(.25f, 1.8f, 0), Vector3.one * .25f);
            canopy = FallbackCharacters.Shape(PrimitiveType.Cube, body, new Vector3(0, 4.6f, 0), new Vector3(6, .2f, 1.6f));
            LeftTip = FallbackCharacters.Make("L", canopy).transform; LeftTip.localPosition = Vector3.left * .5f;
            RightTip = FallbackCharacters.Make("R", canopy).transform; RightTip.localPosition = Vector3.right * .5f;
        }
        public void Bind(IGlideReadout r) => readout = r;
        public void SetCosmetics(in CosmeticLoadout l) { }
        public void AddPassenger(string id) { }
        public void ClearPassengers() { }
        public void PlayFinish(Vector3 p) { }
        public void PlayIdle() { }
        public void ResetPose() { }
        void LateUpdate()
        {
            if (readout == null) return;
            var s = readout.State;
            body.localRotation = Quaternion.Euler(-s.pitch, 0, -s.bank);
            canopy.gameObject.SetActive(s.canopy > .05f); canopy.localScale = new Vector3(6 * s.canopy, .2f, 1.6f);
        }
    }

    sealed class FallbackWorld : IWorldFactory
    {
        public IWorldView BuildMission(RouteProfile route, Transform parent) => new View(route, parent);
        public IWorldView BuildHome(Transform parent) => new View(null, parent);
        public GameObject CreateProp(string id, Transform parent)
        {
            var go = FallbackCharacters.Make(id, parent);
            FallbackCharacters.Shape(PrimitiveType.Sphere, go.transform, Vector3.zero, Vector3.one * .6f);
            return go;
        }

        sealed class View : IWorldView
        {
            public Vector3 RecipientPoint { get; }
            public Vector3[] KittenPoints { get; } = System.Array.Empty<Vector3>();
            public View(RouteProfile r, Transform parent)
            {
                if (r == null) return;
                RecipientPoint = new Vector3(r.CenterX(r.Length) + 2.6f, r.WaterHeight(r.Length), r.Length + 8f);
                int nz = Mathf.CeilToInt((r.Length + 200f) / 4f), nx = 61;
                var v = new Vector3[nz * nx]; var c = new Color[v.Length]; var t = new int[(nz - 1) * (nx - 1) * 6];
                for (int i = 0; i < nz; i++) for (int j = 0; j < nx; j++)
                {
                    float z = i * 4f, x = r.CenterX(z) + (j - nx / 2) * 5f;
                    v[i * nx + j] = new Vector3(x, r.SurfaceHeight(x, z), z);
                }
                int k = 0;
                for (int i = 0; i < nz - 1; i++) for (int j = 0; j < nx - 1; j++)
                { int a = i * nx + j; t[k++] = a; t[k++] = a + nx; t[k++] = a + 1; t[k++] = a + 1; t[k++] = a + nx; t[k++] = a + nx + 1; }
                var m = new Mesh { indexFormat = UnityEngine.Rendering.IndexFormat.UInt32, vertices = v, triangles = t }; m.RecalculateNormals();
                var go = FallbackCharacters.Make("Permukaan", parent);
                go.AddComponent<MeshFilter>().sharedMesh = m;
                for (int i = 0; i < c.Length; i++) c[i] = r.IsWater(v[i].x, v[i].z) ? new Color(.35f, .6f, .7f) : new Color(.45f, .55f, .35f);
                m.colors = c;
                go.AddComponent<MeshRenderer>().sharedMaterial = Resources.Load<Material>("AcuanToon");
                var sun = new GameObject("Matahari").AddComponent<Light>(); sun.transform.SetParent(parent, false);
                sun.type = LightType.Directional; sun.transform.rotation = Quaternion.Euler(42, 150, 0); sun.shadows = LightShadows.Soft;
            }
            public void SetFocus(Vector3 p, Vector3 c) { }
            public void Dispose() { }
        }
    }
}
