using UnityEngine;

namespace Example.Gameplay.Vehicle
{
    /// <summary>Engine and tyre sound that follow speed, load and road surface.</summary>
    [RequireComponent(typeof(VehicleController))]
    public sealed class VehicleAudio : MonoBehaviour
    {
        private static readonly float[] GearTopKmh = { 16f, 32f, 52f, 110f };

        [SerializeField] private AudioSource engine;
        [SerializeField] private AudioSource tyres;
        [SerializeField] private AudioSource turbo;

        private VehicleController _vehicle;
        private float _rpm;

        private void Awake() => _vehicle = GetComponent<VehicleController>();

        private void Update()
        {
            var speed = _vehicle.SpeedKmh;
            var gear = 0;
            while (gear < GearTopKmh.Length - 1 && speed > GearTopKmh[gear]) gear++;
            var bottom = gear == 0 ? 0f : GearTopKmh[gear - 1] * 0.62f;
            var rpm = Mathf.Lerp(0.12f, 1f, Mathf.InverseLerp(bottom, GearTopKmh[gear], speed));
            _rpm = Mathf.Lerp(_rpm, rpm + _vehicle.ThrottleAmount * 0.10f, 1f - Mathf.Exp(-7f * Time.deltaTime));

            engine.pitch = Mathf.Lerp(0.62f, 1.75f, _rpm);
            var volume = _vehicle.EngineOff ? 0f : Mathf.Lerp(0.30f, 0.55f, _vehicle.ThrottleAmount * 0.6f + _rpm * 0.4f);
            engine.volume = Mathf.MoveTowards(engine.volume, volume, 1.5f * Time.deltaTime);

            var surface = _vehicle.CurrentSurface;
            var rolling = Mathf.InverseLerp(3f, 70f, speed);
            tyres.volume = Mathf.Lerp(tyres.volume, (surface ? surface.Rumble : 0f) * rolling, 1f - Mathf.Exp(-6f * Time.deltaTime));
            tyres.pitch = Mathf.Lerp(0.7f, 1.35f, rolling);
            turbo.volume = Mathf.MoveTowards(turbo.volume, _vehicle.TurboActive ? 0.6f : 0f, 2f * Time.deltaTime);
        }
    }
}
