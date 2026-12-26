using UnityEngine;
using UnityEngine.Rendering;

namespace Acuan.Feedback
{
    public enum TrailStyle { Foam, Petals, Stars, Rainbow }

    static class Fx
    {
        public static TrailStyle Style(string id) => id switch { "kelopak" => TrailStyle.Petals, "bintang" => TrailStyle.Stars, "pelangi" => TrailStyle.Rainbow, _ => TrailStyle.Foam };

        public static Material Load(string name) => Resources.Load<Material>("Feedback/Materials/" + name);

        public static GameObject Renderer(string name, Transform host, Mesh mesh, Material material)
        {
            var go = new GameObject(name); go.transform.SetParent(host, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = material; Quiet(r);
            return go;
        }

        public static void Quiet(Renderer r)
        {
            r.shadowCastingMode = ShadowCastingMode.Off; r.receiveShadows = false;
            r.lightProbeUsage = LightProbeUsage.Off; r.reflectionProbeUsage = ReflectionProbeUsage.Off;
            r.motionVectorGenerationMode = MotionVectorGenerationMode.ForceNoMotion;
        }
    }
}
