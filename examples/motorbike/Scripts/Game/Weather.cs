using UnityEngine;
using UnityEngine.Rendering;

namespace Example.Game
{
    public enum StormStage { None, Warning, Peak, Easing }
    /// <summary>Sky, light, fog, rain, wind, lightning, and puddles. A storm runs for ±75 seconds as in PRD chapter 11.</summary>
    public class Weather : MonoBehaviour
    {
        public Light sun; public Material vertexMat; public float Dark => night; public Camera cam; public Material sky, rain; public MapData map; public System.Action<float> Thunder; public System.Action<StormStage> Stage; public float rainAmount, wet, wind, fogBase, cloud, flash; public StormStage storm; public int slot = 1; public bool fog, calmFlash; public Light headlight;
        float t, gust, gustT, boltT; Mesh drops; Transform[] water; Material waterMat; Color sunC, skyC, eqC, gndC, fogC; float sunI, night, sunX, sunY; Transform rainT; Quaternion sunRot; float windSign = 1, beamK = 1;
        static readonly int Wet = Shader.PropertyToID("_ExampleWet"), Night = Shader.PropertyToID("_ExampleNight");
        struct Look { public Color sun, sky, eq, gnd, fog, tint; public float i, x, y, night; }
        static readonly Look[] L =
        {
            new Look{ sun=new Color(1,.84f,.64f), sky=new Color(.50f,.60f,.74f), eq=new Color(.56f,.55f,.52f), gnd=new Color(.22f,.22f,.17f), fog=new Color(.80f,.80f,.77f), tint=new Color(1.02f,.95f,.86f), i=1.75f, x=24, y=112 },
            new Look{ sun=new Color(1,.965f,.89f), sky=new Color(.52f,.63f,.78f), eq=new Color(.52f,.56f,.56f), gnd=new Color(.25f,.26f,.20f), fog=new Color(.72f,.80f,.86f), tint=new Color(1,1,1), i=2.15f, x=58, y=205 },
            new Look{ sun=new Color(1,.62f,.33f), sky=new Color(.50f,.48f,.60f), eq=new Color(.60f,.47f,.40f), gnd=new Color(.21f,.18f,.16f), fog=new Color(.90f,.70f,.54f), tint=new Color(1.1f,.76f,.58f), i=1.75f, x=14, y=262 },
            new Look{ sun=new Color(.52f,.64f,.92f), sky=new Color(.17f,.21f,.33f), eq=new Color(.14f,.165f,.24f), gnd=new Color(.065f,.07f,.085f), fog=new Color(.07f,.09f,.15f), tint=new Color(.075f,.10f,.19f), i=.42f, x=48, y=150, night=1 },
        };
        public void Setup()
        {
            sky = new Material(sky); rain = new Material(rain); RenderSettings.skybox = sky; RenderSettings.sun = sun; RenderSettings.ambientMode = AmbientMode.Trilight; RenderSettings.fog = true; RenderSettings.fogMode = FogMode.ExponentialSquared;
            const int N = 5200; var v = new Vector3[N * 4]; var u = new Vector4[N * 4]; var ti = new int[N * 6]; for (int i = 0; i < N; i++) { var p = new Vector3(Random.value, Random.value, Random.value); float sp = Random.value, th = Random.value; for (int k = 0; k < 4; k++) { v[i * 4 + k] = p; u[i * 4 + k] = new Vector4(k & 1, k >> 1, sp, th); } int o = i * 4, q = i * 6; ti[q] = o; ti[q + 1] = o + 1; ti[q + 2] = o + 2; ti[q + 3] = o + 1; ti[q + 4] = o + 3; ti[q + 5] = o + 2; }
            drops = new Mesh { indexFormat = IndexFormat.UInt32, vertices = v, triangles = ti }; drops.SetUVs(0, u); drops.bounds = new Bounds(Vector3.zero, Vector3.one * 1e5f); var g = new GameObject("Rain"); rainT = g.transform; rainT.SetParent(transform); g.AddComponent<MeshFilter>().sharedMesh = drops; var r = g.AddComponent<MeshRenderer>(); r.sharedMaterial = rain; r.shadowCastingMode = ShadowCastingMode.Off;
            waterMat = vertexMat; water = new Transform[map.floods.Count]; var disc = Disc(); for (int i = 0; i < water.Length; i++) { var w = new GameObject("Puddles"); w.transform.SetParent(transform); w.AddComponent<MeshFilter>().sharedMesh = disc; var mr = w.AddComponent<MeshRenderer>(); mr.sharedMaterial = waterMat; mr.shadowCastingMode = ShadowCastingMode.Off; water[i] = w.transform; }
        }
        static Mesh Disc() { const int n = 28; var v = new Vector3[n + 1]; var t = new int[n * 3]; var nr = new Vector3[n + 1]; nr[0] = Vector3.up; for (int i = 0; i < n; i++) { float a = i * Mathf.PI * 2 / n; v[i + 1] = new Vector3(Mathf.Sin(a), 0, Mathf.Cos(a)); nr[i + 1] = Vector3.up; t[i * 3] = 0; t[i * 3 + 1] = i + 1; t[i * 3 + 2] = (i + 1) % n + 1; } var c = new Color32[n + 1]; var u = new Vector4[n + 1]; for (int i = 0; i <= n; i++) { c[i] = new Color32(118, 98, 72, 255); u[i] = new Vector4(.1f, .95f, 0, 0); } var m = new Mesh { vertices = v, triangles = t, normals = nr, colors32 = c }; m.SetUVs(1, u); return m; }
        public void Follow(Vector3 p) { if (rainT) rainT.position = p; }
        public void Begin(int slotIndex, bool foggy) { slot = slotIndex; fog = foggy; storm = StormStage.None; rainAmount = wet = wind = cloud = flash = 0; if (foggy) cloud = .6f; Apply(1); DynamicGI.UpdateEnvironment(); }
        public void StartStorm() { if (storm != StormStage.None) return; storm = StormStage.Warning; t = 0; windSign = Random.value < .5f ? -1 : 1; Stage?.Invoke(storm); }
        public float FloodLevel(int i) => map.floods[i].depth * Mathf.InverseLerp(.45f, 1, wet);
        /// <summary>Water depth (meters) at this position.</summary>
        public float WaterAt(Vector3 p) { for (int i = 0; i < map.floods.Count; i++) { var f = map.floods[i]; if (new Vector2(p.x - f.pos.x, p.z - f.pos.z).sqrMagnitude < f.radius * f.radius) return Mathf.Max(0, f.pos.y + FloodLevel(i) - p.y); } return 0; }

        public void Tick(float dt)
        {
            t += dt; float tr = 0, tc = fog ? .6f : 0, tw = 0; if (storm == StormStage.Warning) { tc = .8f; tw = .45f; tr = t > 7 ? .2f : 0; if (t > 10) { storm = StormStage.Peak; t = 0; Stage?.Invoke(storm); } } else if (storm == StormStage.Peak) { tc = 1; tr = 1; tw = 1; if (t > 45) { storm = StormStage.Easing; t = 0; Stage?.Invoke(storm); } } else if (storm == StormStage.Easing) { tc = Mathf.Lerp(.85f, .4f, t / 20); tr = Mathf.Lerp(.55f, 0, t / 18); if (t > 20) { storm = StormStage.None; Stage?.Invoke(storm); } }
            cloud = Mathf.MoveTowards(cloud, tc, dt * .1f); rainAmount = Mathf.MoveTowards(rainAmount, tr, dt * .16f); wet = Mathf.MoveTowards(wet, rainAmount > .1f ? 1 : 0, dt * (rainAmount > .1f ? .05f * (1 + rainAmount) : .014f));
            gustT -= dt; if (gustT <= 0) { gustT = tw > .8f ? Random.Range(3.5f, 6.5f) : 9; gust = tw > .8f ? Random.Range(1.3f, 2.1f) : 0; } gust = Mathf.MoveTowards(gust, 0, dt * .9f); wind = windSign * (tw * .35f + (gust > .2f ? gust : 0));
            if (storm == StormStage.Peak) { boltT -= dt; if (boltT <= 0) { boltT = Random.Range(6f, 12f); flash = calmFlash ? .25f : 1; Thunder?.Invoke(Random.Range(.3f, 1.6f)); } } flash = Mathf.MoveTowards(flash, 0, dt * 3.4f); Apply(dt);
        }
        void Apply(float dt)
        {
            var a = L[slot]; float c = cloud, dark = Mathf.Lerp(1, a.night > 0 ? .7f : .5f, c), f = flash * flash; night = Mathf.Max(a.night, c * .35f); sun.color = Color.Lerp(a.sun, new Color(.75f, .82f, .9f), c * .8f); sun.intensity = a.i * Mathf.Lerp(1, .2f, c) + f * 1.6f; sun.transform.rotation = Quaternion.Euler(a.x, a.y, 0); sun.shadowStrength = Mathf.Lerp(.86f, .35f, c);
            Color ov = a.night > 0 ? a.sky : new Color(.40f, .44f, .49f); RenderSettings.ambientSkyColor = Color.Lerp(a.sky, ov, c) * Mathf.Lerp(1, .85f, c) + Color.white * f * .5f; RenderSettings.ambientEquatorColor = Color.Lerp(a.eq, ov * .85f, c); RenderSettings.ambientGroundColor = a.gnd * dark;
            fogC = Color.Lerp(a.fog, a.night > 0 ? new Color(.055f, .07f, .1f) : new Color(.50f, .545f, .585f), c) + Color.white * f * .25f; RenderSettings.fogColor = fogC; RenderSettings.fogDensity = fog ? .0145f : Mathf.Lerp(.0021f, .0092f, Mathf.Max(rainAmount, c * .35f)); 
            sky.SetFloat("_Mix", Mathf.Clamp01(c * 1.15f)); sky.SetColor("_TintA", a.tint * 1.05f); sky.SetColor("_TintB", (a.night > 0 ? a.tint : Color.Lerp(a.tint, new Color(.52f, .56f, .62f), .75f)) * .95f); sky.SetColor("_Horizon", fogC); sky.SetFloat("_Flash", f * .7f); sky.SetFloat("_Rot", slot * .13f);
            Shader.SetGlobalFloat(Wet, wet); Shader.SetGlobalFloat(Night, night); rain.SetFloat("_Amount", rainAmount); rain.SetVector("_Wind", new Vector4(wind * 4 + 1, 0, wind * 2)); rain.SetColor("_Color", new Color(.78f, .84f, .9f, a.night > 0 ? .2f : .34f)); if (rainT) { rainT.gameObject.SetActive(rainAmount > .01f); }
            if (water != null) for (int i = 0; i < water.Length; i++) { float lv = FloodLevel(i); bool on = lv > .03f; if (water[i].gameObject.activeSelf != on) water[i].gameObject.SetActive(on); if (on) { water[i].position = map.floods[i].pos + Vector3.up * lv; float r = map.floods[i].radius * Mathf.Lerp(.5f, 1.25f, lv / .5f); water[i].localScale = new Vector3(r, 1, r); } } if (headlight) { headlight.enabled = night > .25f; var ht = headlight.transform; float near = Physics.SphereCast(ht.position, .5f, ht.forward, out var hh, 14, Bike.SolidMask) ? hh.distance : 14; beamK = Mathf.Lerp(beamK, Mathf.Clamp(near * near / 110, .015f, 1), Mathf.Clamp01(dt * 9)); headlight.intensity = 260 * night * beamK; }
        }
    }
}
