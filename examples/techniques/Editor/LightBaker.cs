using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace Example.Techniques.EditorTools
{
    /// <summary>
    /// Stores bounced light of static objects in lightmaps. The sun stays live ("Mixed", indirect only), so moving characters and buildings share the same sharp shadows, and characters get the bounced light from light probes.
    /// The baker may run in batch mode; it needs the scene to be saved first.
    /// </summary>
    public static class LightBaker
    {
        public static void Bake(Light sun, float texelsPerMeter = 12f, int samples = 128)
        {
            sun.lightmapBakeType = LightmapBakeType.Mixed;
            var s = new LightingSettings { name = "Baked", bakedGI = true, realtimeGI = false, mixedBakeMode = MixedLightingMode.IndirectOnly, lightmapper = LightingSettings.Lightmapper.ProgressiveCPU, lightmapResolution = texelsPerMeter, lightmapPadding = 4, lightmapMaxSize = 1024, directSampleCount = 16, indirectSampleCount = samples, environmentSampleCount = samples, maxBounces = 3, ao = true, aoMaxDistance = 0.8f, directionalityMode = LightmapsMode.NonDirectional };
            Lightmapping.lightingSettings = s; double t0 = EditorApplication.timeSinceStartup;
            bool ok = Lightmapping.Bake(); Debug.Log($"BAKE {(ok ? "ok" : "FAILED")} maps={LightmapSettings.lightmaps.Length} probes={(LightmapSettings.lightProbes != null ? LightmapSettings.lightProbes.count : 0)} seconds={EditorApplication.timeSinceStartup - t0:0}");
        }

        /// <summary>Marks buildings as static for baking. A mesh made in code needs its own lightmap layout.</summary>
        public static void Static(GameObject go, float scale = 1f)
        {
            GameObjectUtility.SetStaticEditorFlags(go, StaticEditorFlags.ContributeGI | StaticEditorFlags.BatchingStatic | StaticEditorFlags.ReflectionProbeStatic);
            foreach (var r in go.GetComponentsInChildren<MeshRenderer>()) { r.receiveGI = ReceiveGI.Lightmaps; r.scaleInLightmap = scale; }
        }

        public static void Probes(Bounds area, float step)
        {
            var g = new GameObject("LightProbes").AddComponent<LightProbeGroup>(); var list = new System.Collections.Generic.List<Vector3>();
            for (float x = area.min.x; x <= area.max.x; x += step) for (float z = area.min.z; z <= area.max.z; z += step) foreach (float y in new[] { 0.3f, 1.6f, 4f }) list.Add(new Vector3(x, y, z));
            g.probePositions = list.ToArray();
        }
    }
}
