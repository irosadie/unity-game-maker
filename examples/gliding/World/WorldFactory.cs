using System;
using Example.Core;
using UnityEngine;
using UnityEngine.Rendering;

namespace Example.World
{
    public sealed class WorldFactory : IWorldFactory
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Register() => Modules.World = new WorldFactory();

        public IWorldView BuildMission(RouteProfile route, Transform parent) => new MissionView(route, parent);
        public IWorldView BuildHome(Transform parent) => new HomeView(parent);

        /// <summary>"fish", "package". Shared mesh and material, no need to release.</summary>
        public GameObject CreateProp(string id, Transform parent)
        {
            var a = WorldAssets.Get; var go = new GameObject(id); go.transform.SetParent(parent, false); go.AddComponent<MeshFilter>().sharedMesh = a.Mesh(id); var r = go.AddComponent<MeshRenderer>(); r.sharedMaterial = id == "fish" ? a.fish : a.wood;
            r.shadowCastingMode = id == "package" ? ShadowCastingMode.On : ShadowCastingMode.Off; r.lightProbeUsage = LightProbeUsage.Off; r.reflectionProbeUsage = ReflectionProbeUsage.Off; return go;
        }
    }

    /// <summary>Performance number logger for inspection. Only active with the --world-stats argument in development builds.</summary>
    public sealed class WorldStats : MonoBehaviour
    {
        static readonly string[] Names = { "Triangles Count", "Draw Calls Count", "Batches Count", "SetPass Calls Count" };
        readonly Unity.Profiling.ProfilerRecorder[] rec = new Unity.Profiling.ProfilerRecorder[4]; int frame; long maxTri, maxDraw, last; public float Position, Detail; public int Plants;
        public static WorldStats Create(Transform root) => Debug.isDebugBuild && Array.IndexOf(Environment.GetCommandLineArgs(), "--world-stats") >= 0 ? root.gameObject.AddComponent<WorldStats>() : null;
        /// <summary>--world-cam side,height,z,yaw,pitch : a still camera relative to the path for checking the look.</summary>
        float[] fixedCam;
        public bool Place(Example.Core.RouteProfile r)
        {
            if (fixedCam == null) return false; float z = fixedCam[2], x = r.CenterX(z) + fixedCam[0]; Camera.main.transform.SetPositionAndRotation(new Vector3(x, r.WaterHeight(z) + fixedCam[1], z), Quaternion.Euler(fixedCam[4], fixedCam[3], 0f)); Camera.main.fieldOfView = 62f; return true;
        }
        void Awake() { var a = Environment.GetCommandLineArgs(); int i = Array.IndexOf(a, "--world-cam"); if (i >= 0) fixedCam = Array.ConvertAll(a[i + 1].Split(','), s => float.Parse(s, System.Globalization.CultureInfo.InvariantCulture)); }
        void OnEnable() { for (int i = 0; i < 4; i++) rec[i] = Unity.Profiling.ProfilerRecorder.StartNew(Unity.Profiling.ProfilerCategory.Render, Names[i]); }
        void OnDisable() { for (int i = 0; i < 4; i++) rec[i].Dispose(); Debug.Log($"CAPTURE STATS peak triangles={maxTri} draws={maxDraw}"); }
        /// <summary>Triangles per name of the objects currently visible (including those that only cast shadows).</summary>
        void LogDetail()
        {
            var sum = new System.Collections.Generic.SortedDictionary<string, long>(); foreach (var r in FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None)) if (r.isVisible) { var m = r.GetComponent<MeshFilter>().sharedMesh; if (m == null) continue; sum.TryGetValue(r.name, out long n); sum[r.name] = n + m.GetIndexCount(0) / 3; }
            var t = new System.Text.StringBuilder("CAPTURE DETAIL "); foreach (var k in sum) if (k.Value > 800) t.Append(k.Key).Append('=').Append(k.Value).Append(' '); Debug.Log(t);
        }
        void LateUpdate()
        {
            if (++frame < 5) return; long now = rec[0].LastValue; bool twice = last > 0 && now > last * 1.7f || rec[3].LastValue > 48; if (now > 0 && !twice) last = now; if (twice) return; /* the counter sometimes covers two frames at once */ maxTri = Math.Max(maxTri, rec[0].LastValue); maxDraw = Math.Max(maxDraw, rec[1].LastValue);
            if (frame % 240 == 0) LogDetail();
            if (frame % 60 == 0) Debug.Log($"CAPTURE STATS z={Position:0} triangles={rec[0].LastValue} draws={rec[1].LastValue} batches={rec[2].LastValue} setpass={rec[3].LastValue} plants={Plants} detail={Detail:0.00}");
        }
    }
}
