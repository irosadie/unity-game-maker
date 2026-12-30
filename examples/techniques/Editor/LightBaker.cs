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
            WakePipeline(); Lightmapping.lightingSettings = s; double t0 = EditorApplication.timeSinceStartup;
            bool ok = Lightmapping.Bake(); Debug.Log($"BAKE {(ok ? "ok" : "FAILED")} maps={LightmapSettings.lightmaps.Length} probes={(LightmapSettings.lightProbes != null ? LightmapSettings.lightProbes.count : 0)} seconds={EditorApplication.timeSinceStartup - t0:0}");
        }

        /// <summary>
        /// URP tells the lightmapper how light fades with distance (inverse square), but only once the pipeline exists. In batch mode nothing has been drawn yet, and baked lamps came out several times too bright.
        /// Drawing one tiny picture creates the pipeline.
        /// </summary>
        static void WakePipeline()
        {
            bool before = RenderPipelineManager.currentPipeline != null; var cam = new GameObject("Wake").AddComponent<Camera>(); var rt = new RenderTexture(16, 16, 16); var request = new RenderPipeline.StandardRequest { destination = rt };
            RenderPipeline.SubmitRenderRequest(cam, request); Object.DestroyImmediate(cam.gameObject); Object.DestroyImmediate(rt); if (RenderPipelineManager.currentPipeline == null) throw new System.InvalidOperationException("No render pipeline, baked lamps would have the wrong brightness");
            if (!before) Debug.Log("BAKE pipeline was not running yet, started it");
        }

        /// <summary>Marks buildings as static for baking, not for static batching: the SRP batcher already makes their draw calls cheap, and a static batch would always draw a Mesh LOD in full detail. A mesh made in code needs its own lightmap layout.</summary>
        public static void Static(GameObject go, float scale = 1f)
        {
            GameObjectUtility.SetStaticEditorFlags(go, StaticEditorFlags.ContributeGI | StaticEditorFlags.ReflectionProbeStatic);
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
