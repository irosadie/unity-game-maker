using UnityEngine;

namespace Example.Gameplay.Vehicle
{
    /// <summary>Dust behind the wheels, brake lights and turbo flames.</summary>
    [RequireComponent(typeof(VehicleController))]
    public sealed class VehicleEffects : MonoBehaviour
    {
        private const float BlinkSeconds = 0.35f;

        [SerializeField] private ParticleSystem[] dust;
        [SerializeField] private ParticleSystem[] turbo;
        [SerializeField] private GameObject brakeLights;
        [SerializeField] private GameObject leftSignal;
        [SerializeField, Min(0f)] private float maxDustPerSecond = 46f;

        private VehicleController _vehicle;

        /// <summary>How wet the road is, 0 to 1: wet ground throws no dust.</summary>
        public float Wetness { get; set; }

        /// <summary>Blinks to the left, for pulling over.</summary>
        public bool SignalLeft { get; set; }

        private void Awake() => _vehicle = GetComponent<VehicleController>();

        private void Update()
        {
            var surface = _vehicle.CurrentSurface;
            var speed = Mathf.InverseLerp(6f, 55f, _vehicle.SpeedKmh);
            var dusty = surface ? surface.Dust.a * Mathf.Clamp01(1f - Wetness * 3f) : 0f;
            foreach (var system in dust)
            {
                var emission = system.emission;
                emission.rateOverTime = dusty * speed * maxDustPerSecond;
                if (!surface) continue;
                var main = system.main;
                var color = surface.Dust;
                color.a = 0.85f;
                main.startColor = color;
            }

            foreach (var system in turbo)
            {
                var emission = system.emission;
                emission.enabled = _vehicle.TurboActive;
            }
            if (brakeLights.activeSelf != _vehicle.IsBraking) brakeLights.SetActive(_vehicle.IsBraking);
            var lit = SignalLeft && Mathf.Repeat(Time.time, BlinkSeconds * 2f) < BlinkSeconds;
            if (leftSignal.activeSelf != lit) leftSignal.SetActive(lit);
        }
    }
}
