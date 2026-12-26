using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Acuan.World
{
    /// <summary>Aset bersama dari Resources/World. Dimuat sekali dan tidak pernah dilepas selama game berjalan.</summary>
    public sealed class WorldAssets
    {
        static WorldAssets instance;
        public static WorldAssets Get => instance ??= new WorldAssets();

        public readonly Material sky = Mat("Sky"), water = Mat("Water"), terrain = Mat("Terrain"), backdrop = Mat("Backdrop"), flow = Mat("Flow"), cloudSea = Mat("CloudSea"), plants = Mat("Plants"), landmark = Mat("Landmark"), wood = Mat("Wood"),
            puff = Mat("Puff"), puffGlow = Mat("PuffGlow"), puffLeaf = Mat("PuffLeaf"), fish = Mat("Fish"), creature = Mat("Creature"), glow = Mat("Glow"), boat = Mat("Boat");
        public readonly Texture2D noise = Resources.Load<Texture2D>("World/Noise");
        readonly Dictionary<string, Mesh> meshes = new Dictionary<string, Mesh>();

        /// <summary>Mesh dan material foto-scan di Resources/World/Scan.</summary>
        public Mesh Scan(string n)
        {
            if (!meshes.TryGetValue("Scan/" + n, out var m)) meshes["Scan/" + n] = m = Resources.Load<Mesh>("World/Scan/" + n);
            return m;
        }
        public Material ScanMaterial(string n) => Mat("Scan/" + n);

        static Material Mat(string n) => Resources.Load<Material>("World/" + n);
        public Mesh Mesh(string n)
        {
            if (!meshes.TryGetValue(n, out var m)) meshes[n] = m = Resources.Load<Mesh>("World/Meshes/" + n);
            return m;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Clear() => instance = null;

        /// <summary>Renderer proyek kehilangan rujukan data pascaproses; dilengkapi di sini supaya bloom dan tonemapping menyala.</summary>
        public void EnsurePostProcessing()
        {
            if (!(GraphicsSettings.currentRenderPipeline is UniversalRenderPipelineAsset urp)) return;
            var config = Resources.Load<WorldConfig>("World/WorldConfig"); if (config == null) return;
            foreach (var d in urp.rendererDataList) if (d is UniversalRendererData u && u.postProcessData == null) { u.postProcessData = config.postProcess; u.SetDirty(); }
        }
    }
}
