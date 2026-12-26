using Example.Domain.Weather;
using Example.Gameplay.Road;
using Example.Gameplay.Vehicle;
using UnityEngine;

namespace Example.Gameplay.World
{
    /// <summary>
    /// Shows the <see cref="WeatherModel"/> in the world: sky, light, fog, rain, lightning and floods, and passes its
    /// effect on to the player's vehicle.
    /// </summary>
    public sealed class WeatherSystem : MonoBehaviour
    {
        private const float RainPerSecond = 1900f;
        private const float RainHeight = 11f;
        private const float RainAhead = 11f;
        private const float FloodedFrom = 0.3f;
        private const float WaterKmh = 18f; // Easy to drive through without a jolt.
        private const float WaterSightMeters = 60f;
        private const float WaterDeceleration = 1.5f;
        private const float MaxWaterDrag = 4f;
        private const float WindPush = 0.4f;

        [SerializeField] private Light sun;
        [SerializeField] private Transform viewer;
        [SerializeField] private RoadTrack track;
        [SerializeField] private VehicleController vehicle;
        [SerializeField] private VehicleEffects effects;
        [SerializeField] private FloodWater floods;
        [SerializeField] private Material rainMaterial;
        [SerializeField] private AudioClip rainLoop;
        [SerializeField] private AudioClip windLoop;
        [SerializeField] private AudioClip splash;
        [SerializeField] private AudioClip[] thunder;

        private static readonly int Wetness = Shader.PropertyToID("_Wetness");
        private static readonly int RainAmount = Shader.PropertyToID("_RainAmount");
        private static readonly int RainShelter = Shader.PropertyToID("_RainShelter");
        private static readonly int WindAmount = Shader.PropertyToID("_WindAmount");
        private static readonly int SkyHaze = Shader.PropertyToID("_SkyHaze");
        private static readonly int SkyCloud = Shader.PropertyToID("_SkyCloud");
        private static readonly int SkyGloom = Shader.PropertyToID("_SkyGloom");
        private static readonly int SkyFlash = Shader.PropertyToID("_SkyFlash");
        private static readonly int SkyMist = Shader.PropertyToID("_SkyMist");
        private static readonly int SkyHeat = Shader.PropertyToID("_SkyHeat");

        // The clear day as the scene was lit.
        private float _sunIntensity, _shadowStrength, _fogDensity, _reflection;
        private Color _sunColor, _fogColor, _ambientSky, _ambientEquator, _ambientGround;

        private ParticleSystem _rain;
        private AudioSource _rainSound, _windSound, _oneShots;
        private RoadCursor _cursor;
        private bool _inWater;
        private float _flash;
        private float _lightningIn = 4f;
        private float _thunderIn = -1f;

        public WeatherModel Model { get; private set; }

        /// <summary>Weather only moves on while the trip is running.</summary>
        public bool Running { get; set; }

        public float Pace => Model?.Pace ?? 1f;
        public float FuelUse => Model?.FuelUse ?? 1f;

        public void Show(WeatherModel model) => Model = model;

        /// <summary>Puts the sun where it stands on a trip that leaves at this time, in minutes since midnight.</summary>
        public void SetTimeOfDay(int departAt)
        {
            // Mid morning is how the scene was lit: early morning is lower and warmer, the afternoon comes from the other side.
            if (departAt < 8 * 60) Sun(30f, -55f, new Color(1f, 0.89f, 0.74f));
            else if (departAt >= 12 * 60) Sun(33f, 48f, new Color(1f, 0.83f, 0.60f));

            void Sun(float height, float heading, Color color)
            {
                sun.transform.rotation = Quaternion.Euler(height, heading, 0f);
                sun.color = _sunColor = color;
            }
        }

        /// <summary>No drops this close to the camera, for a view from inside a vehicle.</summary>
        public static float Shelter { set => Shader.SetGlobalFloat(RainShelter, value); }

        /// <summary>Meters to flood water in the lane, or infinity.</summary>
        public float MetersToWater(float distance, float offset) =>
            floods.Level < FloodedFrom ? float.PositiveInfinity : floods.MetersAhead(distance, offset);

        /// <summary>The speed that slows down in good time for the water ahead.</summary>
        public float WaterLimitKmh(float distance, float offset)
        {
            var meters = MetersToWater(distance, offset);
            if (meters > WaterSightMeters) return float.MaxValue;
            const float atWater = WaterKmh / 3.6f;
            return Mathf.Sqrt(atWater * atWater + 2f * WaterDeceleration * meters) * 3.6f;
        }

        private void Awake()
        {
            _sunIntensity = sun.intensity;
            _sunColor = sun.color;
            _shadowStrength = sun.shadowStrength;
            _fogColor = RenderSettings.fogColor;
            _fogDensity = RenderSettings.fogDensity;
            _ambientSky = RenderSettings.ambientSkyColor;
            _ambientEquator = RenderSettings.ambientEquatorColor;
            _ambientGround = RenderSettings.ambientGroundColor;
            _reflection = RenderSettings.reflectionIntensity;
            _cursor = new RoadCursor(track);
            _rain = CreateRain();
            _rainSound = CreateSound(rainLoop, true);
            _windSound = CreateSound(windLoop, true);
            _oneShots = CreateSound(null, false);
        }

        // Shader values outlive the scene, so the next one starts dry.
        private void OnDestroy()
        {
            foreach (var id in new[] { Wetness, RainAmount, WindAmount, SkyCloud, SkyGloom, SkyFlash, SkyMist, SkyHeat })
                Shader.SetGlobalFloat(id, 0f);
            Shader.SetGlobalVector(SkyHaze, Vector4.zero);
            Shelter = 0f;
        }

        private void Update()
        {
            if (Model == null) return;
            if (Running) Model.Tick(Time.deltaTime);
            Storm(Time.deltaTime);
            Light();

            Shader.SetGlobalFloat(Wetness, Model.Wetness);
            Shader.SetGlobalFloat(RainAmount, Model.Rain);
            Shader.SetGlobalFloat(WindAmount, Model.Wind);
            floods.Level = Model.Flood;
            effects.Wetness = Model.Wetness;

            var emission = _rain.emission;
            emission.rateOverTime = Model.Rain * RainPerSecond;
            var velocity = _rain.velocityOverLifetime;
            velocity.x = Model.Wind * 5f;

            Loop(_rainSound, Model.Rain * 0.75f);
            Loop(_windSound, Model.Wind * 0.55f);
        }

        // The rain falls where the camera looks.
        private void LateUpdate()
        {
            var forward = Vector3.ProjectOnPlane(viewer.forward, Vector3.up).normalized;
            _rain.transform.position = viewer.position + forward * RainAhead + Vector3.up * RainHeight;
        }

        private void FixedUpdate()
        {
            if (Model == null) return;
            vehicle.Grip = Model.Grip;
            vehicle.Braking = Model.Braking;
            _cursor.Update(vehicle.Body.position);

            var speed = vehicle.SpeedKmh;
            var inWater = floods.Level > FloodedFrom && floods.Contains(_cursor.Distance, _cursor.Offset);
            if (inWater)
            {
                // Water holds back a fast vehicle far more than a slow one.
                var drag = Mathf.Clamp((speed - 12f) / 8f, 0f, MaxWaterDrag) * floods.Level;
                if (drag > 0f) vehicle.Body.AddForce(-vehicle.Body.linearVelocity.normalized * drag, ForceMode.Acceleration);
                if (!_inWater && speed > 8f) _oneShots.PlayOneShot(splash, Mathf.Clamp01(speed / 40f));
            }
            _inWater = inWater;

            if (Model.Wind > 0.5f && speed > 5f)
            {
                var gust = Mathf.PerlinNoise(Time.time * 0.45f, 0.3f) * 2f - 1f;
                vehicle.Body.AddForce(vehicle.transform.right * (gust * Model.Wind * WindPush), ForceMode.Acceleration);
            }
        }

        private void Storm(float seconds)
        {
            _flash = Mathf.MoveTowards(_flash, 0f, seconds * 3.5f);
            if (_thunderIn > 0f)
            {
                _thunderIn -= seconds;
                if (_thunderIn <= 0f) _oneShots.PlayOneShot(thunder[Random.Range(0, thunder.Length)], 0.9f);
            }
            if (Model.Kind != WeatherKind.Storm || Model.Rain < 0.8f) return;
            _lightningIn -= seconds;
            if (_lightningIn > 0f) return;
            _lightningIn = Random.Range(5f, 12f);
            _flash = 1f;
            _thunderIn = Random.Range(0.4f, 1.8f); // Sound arrives after the light.
        }

        private void Light()
        {
            float cloud = Model.Cloud, mist = Model.Mist, heat = Model.Heat;
            var gloom = Mathf.Clamp01((Model.Rain - 0.6f) / 0.4f);
            // Two quick pulses, like real lightning.
            var flash = _flash * Mathf.Abs(Mathf.Cos(_flash * 7f));

            sun.intensity = _sunIntensity * (1f - 0.45f * cloud) * (1f - 0.22f * gloom) * (1f - 0.35f * mist) * (1f + 0.35f * heat) + flash * 2.4f;
            sun.color = Color.Lerp(Color.Lerp(_sunColor, new Color(0.74f, 0.80f, 0.90f), cloud), new Color(1f, 0.80f, 0.50f), heat);
            sun.shadowStrength = _shadowStrength * (1f - 0.7f * cloud);

            var shade = (1f + 0.08f * cloud) * (1f - 0.18f * gloom) + flash * 0.8f;
            var tint = Color.Lerp(Color.Lerp(Color.white, new Color(0.90f, 0.95f, 1.04f), cloud), new Color(1.16f, 1.01f, 0.80f), heat);
            RenderSettings.ambientSkyColor = _ambientSky * tint * shade;
            RenderSettings.ambientEquatorColor = _ambientEquator * tint * shade;
            RenderSettings.ambientGroundColor = _ambientGround * tint * shade;
            RenderSettings.reflectionIntensity = _reflection * (1f - 0.3f * cloud) * (1f - 0.25f * gloom);

            var haze = Color.Lerp(_fogColor, new Color(0.95f, 0.83f, 0.62f), heat);
            haze = Color.Lerp(haze, new Color(0.63f, 0.69f, 0.75f), cloud);
            haze = Color.Lerp(haze, new Color(0.45f, 0.51f, 0.58f), gloom);
            haze = Color.Lerp(haze, new Color(0.76f, 0.78f, 0.80f), mist * (1f - cloud * 0.6f));
            RenderSettings.fogColor = haze;
            var density = _fogDensity * (1f + heat);
            density = Mathf.Lerp(density, 0.0085f, cloud * cloud);
            density = Mathf.Lerp(density, 0.012f, gloom);
            RenderSettings.fogDensity = Mathf.Lerp(density, 0.019f, Mathf.Clamp01((mist - 0.35f) / 0.65f));

            var sky = haze.linear;
            sky.a = Mathf.Clamp01(Mathf.Max(cloud, mist, heat * 0.7f));
            Shader.SetGlobalVector(SkyHaze, sky);
            Shader.SetGlobalFloat(SkyHeat, heat);
            Shader.SetGlobalFloat(SkyCloud, cloud);
            Shader.SetGlobalFloat(SkyGloom, gloom);
            Shader.SetGlobalFloat(SkyFlash, flash);
            Shader.SetGlobalFloat(SkyMist, mist);
        }

        private static void Loop(AudioSource source, float volume)
        {
            source.volume = volume;
            if (volume > 0.01f && !source.isPlaying) source.Play();
            else if (volume <= 0.01f && source.isPlaying) source.Stop();
        }

        private AudioSource CreateSound(AudioClip clip, bool loop)
        {
            var source = gameObject.AddComponent<AudioSource>();
            source.clip = clip;
            source.loop = loop;
            source.playOnAwake = false;
            source.spatialBlend = 0f;
            return source;
        }

        private ParticleSystem CreateRain()
        {
            var rain = new GameObject("Rain");
            rain.transform.SetParent(transform, false);
            var system = rain.AddComponent<ParticleSystem>();
            system.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            var main = system.main;
            main.loop = true;
            main.startLifetime = 0.75f;
            main.startSpeed = 0f;
            main.startSize = new ParticleSystem.MinMaxCurve(0.018f, 0.03f);
            main.startColor = Color.white;
            main.maxParticles = 2200;
            main.simulationSpace = ParticleSystemSimulationSpace.World;

            var emission = system.emission;
            emission.rateOverTime = 0f;

            var shape = system.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(30f, 1f, 30f);

            var velocity = system.velocityOverLifetime;
            velocity.enabled = true;
            velocity.space = ParticleSystemSimulationSpace.World;
            velocity.x = 0f;
            velocity.y = -17f;
            velocity.z = 0f;

            var renderer = rain.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = rainMaterial;
            renderer.renderMode = ParticleSystemRenderMode.Stretch;
            renderer.lengthScale = 34f;
            renderer.velocityScale = 0f;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;

            system.Play();
            return system;
        }
    }
}
