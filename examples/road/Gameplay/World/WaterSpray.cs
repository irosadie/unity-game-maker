using Example.Gameplay.Police;
using Example.Gameplay.Road;
using Example.Gameplay.Traffic;
using Example.Gameplay.Vehicle;
using UnityEngine;

namespace Example.Gameplay.World
{
    /// <summary>
    /// Everything water throws into the air: wings of it where a wheel ploughs through a flood, spray behind wheels
    /// on a wet road, and raindrops bursting on the road and on the player's vehicle.
    /// </summary>
    public sealed class WaterSpray : MonoBehaviour
    {
        private const float FloodedFrom = 0.3f;
        private const float WetFrom = 0.2f;
        private const float SeenMeters = 70f;
        private const float AxleHalfWidth = 0.72f;
        private const float GroundSplashesPerSecond = 420f;
        private const float BodySplashesPerSecond = 90f;

        private static readonly Color Water = new(0.80f, 0.84f, 0.88f);
        private static readonly Color Muddy = new(0.70f, 0.62f, 0.51f);
        private static readonly Color Mud = new(0.45f, 0.34f, 0.22f);

        [SerializeField] private WeatherSystem weather;
        [SerializeField] private RoadTrack track;
        [SerializeField] private FloodWater floods;
        [SerializeField] private Transform viewer;
        [SerializeField] private VehicleController vehicle;
        [SerializeField] private VehicleBodies bodies;
        [SerializeField] private TrafficSystem traffic;
        [SerializeField] private PoliceCar police;
        [SerializeField] private Material wingMaterial;
        [SerializeField] private Material dropMaterial;
        [SerializeField] private Material mistMaterial;
        [SerializeField] private Material crownMaterial;

        private ParticleSystem _rightWings, _leftWings, _drops, _mist, _foam, _crowns;
        private WheelCollider[] _playerWheels;
        private RoadCursor _cursor, _viewCursor;

        /// <summary>Water and mud in the air right now.</summary>
        public int Airborne => _rightWings.particleCount + _leftWings.particleCount + _drops.particleCount + _mist.particleCount + _foam.particleCount;

        private void Awake()
        {
            _playerWheels = vehicle.GetComponentsInChildren<WheelCollider>();
            _cursor = new RoadCursor(track);
            _viewCursor = new RoadCursor(track);

            _rightWings = Create("Wings right", wingMaterial, ParticleSystemRenderMode.VerticalBillboard, 160, 0f, 0.9f, 1.15f);
            _leftWings = Create("Wings left", wingMaterial, ParticleSystemRenderMode.VerticalBillboard, 160, 0f, 0.9f, 1.15f);
            // The splash starts in the lower corner of its picture; that corner belongs at the wheel.
            Animate(_rightWings, 6).pivot = new Vector3(0.42f, 0.38f, 0f);
            var left = Animate(_leftWings, 6);
            left.pivot = new Vector3(-0.42f, 0.38f, 0f);
            left.flip = Vector3.right;
            _drops = Create("Drops", dropMaterial, ParticleSystemRenderMode.Stretch, 1500, 1f, 1f, 0.7f);
            _mist = Create("Mist", mistMaterial, ParticleSystemRenderMode.Billboard, 500, 0.03f, 0.45f, 1.7f);
            OnePictureEach(_mist, 2);
            _foam = Create("Foam", mistMaterial, ParticleSystemRenderMode.HorizontalBillboard, 250, 0f, 0.5f, 1.9f);
            OnePictureEach(_foam, 2);
            _crowns = Create("Crowns", crownMaterial, ParticleSystemRenderMode.VerticalBillboard, 600, 0f, 1f, 1f);
            Animate(_crowns, 4).pivot = new Vector3(0f, 0.43f, 0f);
        }

        private void LateUpdate()
        {
            var model = weather.Model;
            var seconds = Time.deltaTime;
            if (model == null || seconds <= 0f) return;

            _viewCursor.Update(viewer.position);
            var wet = model.Wetness > WetFrom ? model.Wetness : 0f;
            var flooded = floods.Level > FloodedFrom;
            if (wet > 0f || flooded)
            {
                PlayerSpray(wet, flooded, seconds);
                TrafficSpray(wet, flooded, seconds);
            }
            if (model.Rain > 0.05f) RainSplashes(model.Rain, seconds);
        }

        private void PlayerSpray(float wet, bool flooded, float seconds)
        {
            _cursor.Update(vehicle.Body.position);
            var body = vehicle.transform;
            var surface = vehicle.CurrentSurface;
            var dirt = surface ? Mathf.InverseLerp(0.5f, 0.9f, surface.Dust.a) : 0f;
            foreach (var wheel in _playerWheels)
            {
                if (!wheel.isGrounded) continue;
                wheel.GetWorldPose(out var position, out _);
                var contact = position - body.up * wheel.radius;
                var local = body.InverseTransformPoint(contact);
                var inWater = flooded && floods.Contains(_cursor.Distance + local.z, _cursor.Offset + local.x);
                Wheel(body, contact, Mathf.Sign(local.x), local.z < 0f, vehicle.Body.linearVelocity, wet, inWater, dirt, 1f, seconds);
            }
        }

        private void TrafficSpray(float wet, bool flooded, float seconds)
        {
            foreach (var other in traffic.Vehicles)
            {
                if (!other.gameObject.activeSelf || !Seen(other.transform)) continue;
                var velocity = other.transform.forward * (other.SpeedKmh / 3.6f);
                foreach (var wheel in other.Wheels)
                    Axle(other.transform, wheel, other.WheelRadius, velocity, wet, seconds,
                        local => flooded && floods.Contains(
                            other.Distance + (other.Forward ? local.z : -local.z), other.Offset + (other.Forward ? local.x : -local.x)));
            }
            if (!police.Present || !Seen(police.transform)) return;
            var chasing = police.transform.forward * police.Speed;
            foreach (var wheel in police.Wheels)
                Axle(police.transform, wheel, police.WheelRadius, chasing, wet, seconds,
                    local => flooded && floods.Contains(police.Distance + local.z, police.Offset + local.x));
        }

        private bool Seen(Transform other) => (other.position - viewer.position).sqrMagnitude < SeenMeters * SeenMeters;

        // Traffic models may have one object per wheel or one per axle.
        private void Axle(Transform body, Transform wheel, float radius, Vector3 velocity, float wet, float seconds, System.Func<Vector3, bool> inWater)
        {
            var local = body.InverseTransformPoint(wheel.position);
            var single = Mathf.Abs(local.x) > 0.3f;
            for (var side = -1f; side <= 1f; side += 2f)
            {
                if (single && Mathf.Sign(local.x) != side) continue;
                var at = new Vector3(single ? local.x : side * AxleHalfWidth, local.y - radius, local.z);
                // Others are further off: fewer particles do.
                Wheel(body, body.TransformPoint(at), side, local.z < 0f, velocity, wet, inWater(at), 0f, 0.6f, seconds);
            }
        }

        private void Wheel(Transform body, Vector3 contact, float side, bool rear, Vector3 velocity, float wet, bool inWater,
            float dirt, float amount, float seconds)
        {
            var speed = velocity.magnitude;
            if (speed < 1f) return;
            var force = Mathf.InverseLerp(1f, 9f, speed);
            var forward = body.forward * Mathf.Sign(Vector3.Dot(velocity, body.forward));
            var right = body.right * side;

            if (inWater)
            {
                // Even crawling through, a child should see the water part.
                force = Mathf.Max(0.6f, force);
                var wings = Vector3.Dot(right, viewer.right) > 0f ? _rightWings : _leftWings;
                for (var i = Count(18f * amount, seconds); i > 0; i--)
                {
                    var at = contact + right * Random.Range(0.08f, 0.25f) + forward * Random.Range(0f, 0.5f);
                    Emit(wings, at, velocity * Random.Range(0.45f, 0.75f) + right * (0.6f * force), Random.Range(2.3f, 3.6f) * (0.55f + 0.65f * force), Random.Range(0.6f, 0.85f), Color.Lerp(Muddy, Water, Random.Range(0f, 0.35f)), 0.95f, Random.Range(-9f, 9f));
                }
                for (var i = Count(70f * force * amount, seconds); i > 0; i--)
                {
                    var fly = right * Random.Range(1f, 3f + 0.3f * speed) + Vector3.up * Random.Range(1.4f, 3.4f + 0.25f * speed) + velocity * Random.Range(0.35f, 0.9f);
                    Emit(_drops, contact + right * Random.Range(0f, 0.3f), fly, Random.Range(0.012f, 0.035f), Random.Range(0.35f, 0.75f), Color.Lerp(Muddy, Water, Random.value), 0.8f, 0f);
                }
                for (var i = Count(9f * force * amount, seconds); i > 0; i--)
                    Emit(_mist, contact + right * Random.Range(0.2f, 0.7f) + Vector3.up * 0.3f, velocity * 0.4f + right * Random.Range(0.5f, 1.6f) + Vector3.up * Random.Range(0.3f, 1f), Random.Range(0.7f, 1.2f), Random.Range(0.6f, 1.1f), Color.Lerp(Muddy, Water, 0.6f), 0.28f, Random.Range(0f, 360f));
                if (rear)
                    for (var i = Count(14f * amount, seconds); i > 0; i--)
                        Emit(_foam, contact + Vector3.up * 0.09f, right * Random.Range(0.3f, 1f), Random.Range(0.8f, 1.3f), Random.Range(0.9f, 1.7f), Color.Lerp(Muddy, Water, 0.5f), 0.45f, Random.Range(0f, 360f));
                return;
            }

            if (wet <= 0f) return;
            var color = Color.Lerp(Water, Mud, dirt);
            for (var i = Count(60f * force * wet * amount, seconds); i > 0; i--)
            {
                var fly = velocity * 0.75f - forward * Random.Range(0f, 1.8f) + right * Random.Range(-0.1f, 0.9f) + Vector3.up * Random.Range(0.5f, 1.8f);
                Emit(_drops, contact - forward * 0.15f, fly, Random.Range(0.008f, 0.02f), Random.Range(0.22f, 0.45f), color, 0.7f, 0f);
            }
            if (!rear) return;
            for (var i = Count(48f * force * wet * amount, seconds); i > 0; i--)
            {
                var at = contact - forward * Random.Range(0.25f, 0.6f) + Vector3.up * Random.Range(0.12f, 0.3f);
                var fly = velocity * 0.55f + right * Random.Range(-0.2f, 0.6f) + Vector3.up * Random.Range(0.2f, 0.8f);
                Emit(_mist, at, fly, Random.Range(0.6f, 1.1f), Random.Range(0.5f, 1.1f), color, Mathf.Lerp(0.11f, 0.3f, dirt), Random.Range(0f, 360f));
            }
        }

        private void RainSplashes(float rain, float seconds)
        {
            for (var i = Count(GroundSplashesPerSecond * rain, seconds); i > 0; i--)
            {
                // Thickest close by, where they can be made out.
                var near = Random.value;
                var pose = track.PoseAt(_viewCursor.Distance + 2f + near * near * 26f, Random.Range(-4.6f, 4.6f));
                Emit(_crowns, pose.position + Vector3.up * 0.02f, Vector3.zero, Random.Range(0.13f, 0.25f), Random.Range(0.16f, 0.26f), Water, Random.Range(0.45f, 0.8f), 0f);
            }

            // Cab roof and either the lids of the load or the roof of the box, carried with the vehicle.
            var body = vehicle.transform;
            var boxed = bodies.Boxed;
            for (var i = Count(BodySplashesPerSecond * rain, seconds); i > 0; i--)
            {
                var roof = Random.value < 0.4f;
                var at = roof
                    ? new Vector3(Random.Range(-0.66f, 0.66f), 1.93f, Random.Range(0.55f, 1.5f))
                    : boxed
                        ? new Vector3(Random.Range(-0.85f, 0.85f), 2.31f, Random.Range(-2.0f, -0.12f))
                        : new Vector3(Random.Range(-0.6f, 0.6f), 1.2f, Random.Range(-1.55f, 0.05f));
                Emit(_crowns, body.TransformPoint(at), vehicle.Body.linearVelocity, Random.Range(0.1f, 0.2f), Random.Range(0.14f, 0.24f), Water, 0.85f, 0f);
            }
        }

        private static int Count(float perSecond, float seconds) => Mathf.FloorToInt(perSecond * seconds + Random.value);

        private static void Emit(ParticleSystem system, Vector3 position, Vector3 velocity, float size, float lifetime, Color color, float alpha, float rotation)
        {
            color.a = alpha;
            system.Emit(new ParticleSystem.EmitParams
            {
                position = position,
                velocity = velocity,
                startSize = size,
                startLifetime = lifetime,
                startColor = color,
                rotation = rotation
            }, 1);
        }

        /// <summary>Plays the whole sheet of cells once over a particle's life.</summary>
        private static ParticleSystemRenderer Animate(ParticleSystem system, int across)
        {
            var pictures = system.textureSheetAnimation;
            pictures.enabled = true;
            pictures.numTilesX = pictures.numTilesY = across;
            pictures.frameOverTime = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 0f, 1f, 0.999f));
            // The sheet fades by itself.
            var colors = system.colorOverLifetime;
            colors.enabled = false;
            return system.GetComponent<ParticleSystemRenderer>();
        }

        private static void OnePictureEach(ParticleSystem system, int across)
        {
            var pictures = system.textureSheetAnimation;
            pictures.enabled = true;
            pictures.numTilesX = pictures.numTilesY = across;
            pictures.frameOverTime = 0f;
            pictures.startFrame = new ParticleSystem.MinMaxCurve(0f, 0.999f);
        }

        private ParticleSystem Create(string name, Material material, ParticleSystemRenderMode mode, int max, float gravity, float startScale, float endScale)
        {
            var child = new GameObject(name);
            child.transform.SetParent(transform, false);
            var system = child.AddComponent<ParticleSystem>();
            system.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            var main = system.main;
            main.loop = true;
            main.maxParticles = max;
            main.gravityModifier = gravity;
            main.simulationSpace = ParticleSystemSimulationSpace.World;

            var emission = system.emission;
            emission.enabled = false;
            var shape = system.shape;
            shape.enabled = false;

            var size = system.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, startScale, 1f, endScale));

            var fade = new Gradient();
            fade.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(0.3f, 0f), new GradientAlphaKey(1f, 0.2f), new GradientAlphaKey(0f, 1f) });
            var colors = system.colorOverLifetime;
            colors.enabled = true;
            colors.color = fade;

            var renderer = child.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = material;
            renderer.renderMode = mode;
            renderer.maxParticleSize = 2f;
            if (mode == ParticleSystemRenderMode.Stretch)
            {
                renderer.lengthScale = 1.3f;
                renderer.velocityScale = 0.025f;
            }
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;

            system.Play();
            return system;
        }
    }
}
