using System;
using Example.Gameplay.Input;
using Example.Gameplay.Road;
using UnityEngine;

namespace Example.Gameplay.Vehicle
{
    /// <summary>Drives the wheel colliders from player input and the road surface under each wheel.</summary>
    [RequireComponent(typeof(Rigidbody))]
    public sealed class VehicleController : MonoBehaviour
    {
        // On-screen buttons are on/off, so pedals and steering ramp up instead of jumping.
        private const float ThrottleRate = 2f;
        private const float BrakeRate = 1.6f;
        private const float SteerRate = 5f;
        private const float SteerReturnRate = 8f;

        private const float ReverseSpeedKmh = 12f;
        private const float MovingKmh = 3f;
        private const float CoastBrakeTorque = 25f;
        private const float HillHoldTorque = 500f;
        private const float HoldSpeedKmh = 2f;
        // Keys are all or nothing, so full lock only turns the wheels as far as the tyres can follow at this speed.
        private const float CorneringMps2 = 8.5f;
        private const float SlipperyGrip = 0.65f; // Below this the steering stops getting gentler.
        // Tyres alone answer late and feel stiff, so the body is turned along with the wheels, as driving games do.
        // It works both ways: a body turning faster than the wheels ask is held back, so the truck does not spin.
        private const float TurnAssist = 8f;
        private const float TurboTorque = 1.7f;
        private const float TurboTopSpeed = 1.2f;
        private const float HaltBrake = 0.3f; // Stops without throwing the parcels.
        private const float MinGrip = 0.4f; // Slippery, but a child can still hold it.

        [Serializable]
        private sealed class Wheel
        {
            public WheelCollider collider;
            public Transform visual;
            public bool steers;
            public bool drives;

            [NonSerialized] public Collider ground;
            [NonSerialized] public RoadSurface surface;
            [NonSerialized] public float grip;
        }

        [SerializeField] private VehicleConfig config;
        [SerializeField] private Wheel[] wheels;
        [SerializeField] private Vector3 centerOfMass = new(0f, 0.45f, 0f);

        /// <summary>The body hit something from the side or head on: the closing speed in km/h.</summary>
        public event Action<float> Crashed;

        private IDrivingInput _input;
        private float _steer;
        private float _throttle;
        private float _brake;
        private bool _stoppingPress;
        private float _wheelbase;
        private float _roadGrip = 1f;

        public VehicleConfig Config => config;
        public Rigidbody Body { get; private set; }

        /// <summary>When false the vehicle brakes to a stop and ignores the player.</summary>
        public bool ControlsEnabled { get; set; } = true;

        /// <summary>No gas, gentle brake: out of fuel, or held by the police. Steering still works.</summary>
        public bool Halted { get; set; }

        public bool EngineOff { get; set; }

        /// <summary>Holding the brake at standstill stays put instead of backing up, as at a red light.</summary>
        public bool ReverseLocked { get; set; }

        /// <summary>The hardest the brake can be pressed, 0 to 1.</summary>
        public float BrakeLimit { get; set; } = 1f;

        /// <summary>Extra power and top speed while on.</summary>
        public bool TurboActive { get; set; }

        /// <summary>Tyre grip compared with a dry road, on top of what the surface gives.</summary>
        public float Grip { get; set; } = 1f;

        /// <summary>How much of what the weather takes from the grip the tyres win back, 0 to 1.</summary>
        public float WetGripAid { get; set; }

        /// <summary>Braking power compared with a dry road.</summary>
        public float Braking { get; set; } = 1f;

        public bool IsBraking => _brake > 0.02f && (ControlsEnabled || Autopilot != null);
        public float ThrottleAmount => _throttle;

        /// <summary>Where the steering wheel is held, -1 to 1.</summary>
        public float SteerAmount => _steer;

        /// <summary>Speed the wheels lose to sliding, 0 when they roll cleanly.</summary>
        public float Slip { get; private set; }

        public float SpeedKmh => Body.linearVelocity.magnitude * 3.6f;

        /// <summary>How far in degrees full lock turns the front wheels now: less when fast or slippery.</summary>
        public float SteerLimit
        {
            get
            {
                var speed = Mathf.Max(1f, Mathf.Abs(Vector3.Dot(Body.linearVelocity, transform.forward)));
                var sideways = CorneringMps2 * Mathf.Clamp(_roadGrip, SlipperyGrip, 1f);
                return Mathf.Min(config.MaxSteerAngle, Mathf.Atan(_wheelbase * sideways / (speed * speed)) * Mathf.Rad2Deg);
            }
        }

        /// <summary>The steer input that takes the truck through a point in its own space, for those who drive by point.</summary>
        public float SteerTowards(Vector3 point)
        {
            if (point.z <= 0f) return Mathf.Sign(point.x); // Behind: turn around.
            var bend = 2f * point.x / Mathf.Max(1f, point.x * point.x + point.z * point.z); // Of the arc through the point.
            return Mathf.Clamp(Mathf.Atan(_wheelbase * bend) * Mathf.Rad2Deg / SteerLimit, -1f, 1f);
        }

        /// <summary>Surface under the first wheel on the ground, or null in the air.</summary>
        public RoadSurface CurrentSurface { get; private set; }

        private void Awake()
        {
            Body = GetComponent<Rigidbody>();
            Body.centerOfMass = centerOfMass;
            // Shared by the whole vehicle: more physics substeps at low speed prevents wheel jitter.
            wheels[0].collider.ConfigureVehicleSubsteps(5f, 12, 15);
            float front = float.MinValue, rear = float.MaxValue;
            foreach (var wheel in wheels)
            {
                var along = transform.InverseTransformPoint(wheel.collider.transform.position).z;
                front = Mathf.Max(front, along);
                rear = Mathf.Min(rear, along);
            }
            _wheelbase = front - rear;
        }

        public void SetInput(IDrivingInput input) => _input = input;

        /// <summary>Drives instead of the player while set, whether or not the controls are enabled.</summary>
        public IDrivingInput Autopilot { get; set; }

        public void Teleport(Pose pose)
        {
            Body.position = pose.position;
            Body.rotation = pose.rotation;
            Body.linearVelocity = Vector3.zero;
            Body.angularVelocity = Vector3.zero;
        }

        private void OnCollisionEnter(Collision collision)
        {
            if (collision.contactCount == 0) return;
            var normal = collision.GetContact(0).normal;
            if (Mathf.Abs(normal.y) > 0.6f) return; // The road under it, not an obstacle.
            Crashed?.Invoke(Mathf.Abs(Vector3.Dot(collision.relativeVelocity, normal)) * 3.6f);
        }

        private void FixedUpdate()
        {
            ReadPedals();

            var forwardKmh = Vector3.Dot(Body.linearVelocity, transform.forward) * 3.6f;
            var topSpeed = config.TopSpeedKmh * (TurboActive ? TurboTopSpeed : 1f);
            var speedRatio = Mathf.Clamp01(Mathf.Abs(forwardKmh) / topSpeed);
            // A press that began on the move only stops the vehicle; backing up takes a new press.
            if (_brake <= 0f) _stoppingPress = false;
            else if (forwardKmh > MovingKmh) _stoppingPress = true;
            var reversing = ControlsEnabled && Autopilot == null && !Halted && !ReverseLocked && !_stoppingPress && _brake > 0f && _throttle <= 0f && forwardKmh < 1f;

            float torque;
            if (reversing) torque = forwardKmh > -ReverseSpeedKmh ? -_brake * config.MotorTorque * 0.5f : 0f;
            else torque = Mathf.Max(_throttle, TurboActive ? 1f : 0f) * config.MotorTorque * (TurboActive ? TurboTorque : 1f) * (1f - speedRatio * speedRatio);

            var brake = reversing ? 0f : _brake * config.BrakeTorque * Mathf.Lerp(Braking, 1f, WetGripAid);
            // Stopped on a slope with the feet off the pedals, the truck stays where it is.
            if (_throttle <= 0f && !reversing) brake += SpeedKmh < HoldSpeedKmh && !TurboActive ? HillHoldTorque : CoastBrakeTorque;
            var angle = _steer * SteerLimit;

            CurrentSurface = null;
            var roadGrip = float.MaxValue;
            Slip = 0f;
            foreach (var wheel in wheels)
            {
                if (wheel.steers) wheel.collider.steerAngle = angle;
                if (wheel.drives) wheel.collider.motorTorque = torque;
                wheel.collider.brakeTorque = brake;
                UpdateSurface(wheel);
                if (wheel.collider.isGrounded) roadGrip = Mathf.Min(roadGrip, wheel.grip);
            }
            if (roadGrip == float.MaxValue) return; // In the air there is nothing to turn against.
            _roadGrip = roadGrip;
            var wanted = forwardKmh / 3.6f / _wheelbase * Mathf.Tan(angle * Mathf.Deg2Rad);
            var turning = Vector3.Dot(Body.angularVelocity, transform.up);
            Body.AddTorque(transform.up * ((wanted - turning) * TurnAssist * Mathf.Min(1f, roadGrip)), ForceMode.Acceleration);
        }

        private void Update()
        {
            foreach (var wheel in wheels)
            {
                wheel.collider.GetWorldPose(out var position, out var rotation);
                wheel.visual.SetPositionAndRotation(position, rotation);
            }
        }

        private void ReadPedals()
        {
            var active = Autopilot != null || ControlsEnabled && _input != null;
            var input = Autopilot ?? _input;
            var halted = Halted && Autopilot == null;
            var steer = active ? input.Steer : 0f;
            var throttle = active && !halted ? input.Throttle : 0f;
            var brake = !active ? 1f : halted ? HaltBrake : Mathf.Min(Autopilot == null ? BrakeLimit : 1f, input.Brake);

            var returning = Mathf.Abs(steer) < Mathf.Abs(_steer) || steer * _steer < 0f;
            _steer = Mathf.MoveTowards(_steer, steer, (returning ? SteerReturnRate : SteerRate) * Time.fixedDeltaTime);
            // Releasing a pedal is immediate; only pressing it ramps.
            _throttle = Mathf.Min(throttle, _throttle + ThrottleRate * Time.fixedDeltaTime);
            _brake = Mathf.Min(brake, _brake + BrakeRate * Time.fixedDeltaTime);
        }

        private void UpdateSurface(Wheel wheel)
        {
            if (!wheel.collider.GetGroundHit(out var hit)) return;
            Slip = Mathf.Max(Slip, Mathf.Abs(hit.sidewaysSlip), Mathf.Abs(hit.forwardSlip) * 0.5f);
            if (hit.collider != wheel.ground)
            {
                wheel.ground = hit.collider;
                wheel.surface = hit.collider.TryGetComponent<RoadSurfaceArea>(out var area) ? area.Surface : null;
            }
            var grip = Mathf.Max(MinGrip, (wheel.surface ? wheel.surface.Grip : 1f) * Mathf.Lerp(Grip, 1f, WetGripAid));
            if (Mathf.Abs(grip - wheel.grip) > 0.01f)
            {
                wheel.grip = grip;
                // A wet road lets go sideways a little sooner than it does in a straight line.
                SetGrip(wheel.collider, grip, grip * Mathf.Lerp(0.9f, 1f, Mathf.Lerp(Grip, 1f, WetGripAid)));
            }
            if (!CurrentSurface) CurrentSurface = wheel.surface;
        }

        private static void SetGrip(WheelCollider wheel, float along, float across)
        {
            var forward = wheel.forwardFriction;
            forward.stiffness = along;
            wheel.forwardFriction = forward;
            var sideways = wheel.sidewaysFriction;
            sideways.stiffness = across;
            wheel.sidewaysFriction = sideways;
        }
    }
}
