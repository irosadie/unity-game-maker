using System;
using Acuan.Core;
using UnityEngine;
using UnityEngine.Rendering;

namespace Acuan.World
{
    public sealed class WorldFactory : IWorldFactory
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Register() => Modules.World = new WorldFactory();

        public IWorldView BuildMission(RouteProfile route, Transform parent) => new MissionView(route, parent);
        public IWorldView BuildHome(Transform parent) => new HomeView(parent);

        /// <summary>"fish", "package". Mesh dan bahan bersama, tidak perlu dilepas.</summary>
        public GameObject CreateProp(string id, Transform parent)
        {
            var a = WorldAssets.Get; var go = new GameObject(id); go.transform.SetParent(parent, false); go.AddComponent<MeshFilter>().sharedMesh = a.Mesh(id); var r = go.AddComponent<MeshRenderer>(); r.sharedMaterial = id == "fish" ? a.fish : a.wood;
            r.shadowCastingMode = id == "package" ? ShadowCastingMode.On : ShadowCastingMode.Off; r.lightProbeUsage = LightProbeUsage.Off; r.reflectionProbeUsage = ReflectionProbeUsage.Off; return go;
        }
    }

    /// <summary>Pencatat angka kinerja untuk pemeriksaan. Aktif hanya dengan argumen --world-stats di build pengembangan.</summary>
    public sealed class WorldStats : MonoBehaviour
    {
        static readonly string[] Names = { "Triangles Count", "Draw Calls Count", "Batches Count", "SetPass Calls Count" };
        readonly Unity.Profiling.ProfilerRecorder[] rec = new Unity.Profiling.ProfilerRecorder[4]; int frame; long maxTri, maxDraw, last; public float Position, Detail; public int Plants;
        public static WorldStats Create(Transform root) => Debug.isDebugBuild && Array.IndexOf(Environment.GetCommandLineArgs(), "--world-stats") >= 0 ? root.gameObject.AddComponent<WorldStats>() : null;
        /// <summary>--world-cam samping,tinggi,z,arah,tunduk : kamera diam relatif terhadap jalur untuk memeriksa tampilan.</summary>
        float[] fixedCam;
        public bool Place(Acuan.Core.RouteProfile r)
        {
            if (fixedCam == null) return false; float z = fixedCam[2], x = r.CenterX(z) + fixedCam[0]; Camera.main.transform.SetPositionAndRotation(new Vector3(x, r.WaterHeight(z) + fixedCam[1], z), Quaternion.Euler(fixedCam[4], fixedCam[3], 0f)); Camera.main.fieldOfView = 62f; return true;
        }
        void Awake() { var a = Environment.GetCommandLineArgs(); int i = Array.IndexOf(a, "--world-cam"); if (i >= 0) fixedCam = Array.ConvertAll(a[i + 1].Split(','), s => float.Parse(s, System.Globalization.CultureInfo.InvariantCulture)); }
        void OnEnable() { for (int i = 0; i < 4; i++) rec[i] = Unity.Profiling.ProfilerRecorder.StartNew(Unity.Profiling.ProfilerCategory.Render, Names[i]); }
        void OnDisable() { for (int i = 0; i < 4; i++) rec[i].Dispose(); Debug.Log($"CAPTURE STATS puncak segitiga={maxTri} draw={maxDraw}"); }
        /// <summary>Segitiga per nama benda yang sedang terlihat (termasuk yang hanya membuat bayangan).</summary>
        void Rincian()
        {
            var sum = new System.Collections.Generic.SortedDictionary<string, long>(); foreach (var r in FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None)) if (r.isVisible) { var m = r.GetComponent<MeshFilter>().sharedMesh; if (m == null) continue; sum.TryGetValue(r.name, out long n); sum[r.name] = n + m.GetIndexCount(0) / 3; }
            var t = new System.Text.StringBuilder("CAPTURE RINCI "); foreach (var k in sum) if (k.Value > 800) t.Append(k.Key).Append('=').Append(k.Value).Append(' '); Debug.Log(t);
        }
        void LateUpdate()
        {
            if (++frame < 5) return; long now = rec[0].LastValue; bool twice = last > 0 && now > last * 1.7f || rec[3].LastValue > 48; if (now > 0 && !twice) last = now; if (twice) return; /* penghitung kadang memuat dua frame sekaligus */ maxTri = Math.Max(maxTri, rec[0].LastValue); maxDraw = Math.Max(maxDraw, rec[1].LastValue);
            if (frame % 240 == 0) Rincian();
            if (frame % 60 == 0) Debug.Log($"CAPTURE STATS z={Position:0} segitiga={rec[0].LastValue} draw={rec[1].LastValue} batch={rec[2].LastValue} setpass={rec[3].LastValue} tumbuhan={Plants} rincian={Detail:0.00}");
        }
    }
}
