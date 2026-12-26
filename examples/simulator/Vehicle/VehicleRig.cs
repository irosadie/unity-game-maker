using System;
using System.Collections.Generic;
using UnityEngine;

namespace Example
{
    [RequireComponent(typeof(Rigidbody))]
    public sealed class VehicleRig : MonoBehaviour, IVehicle
    {
        /// Half of the body length and width of the bundled hatchback, bumpers included.
        public const float HalfLength = 1.73f;
        public const float HalfWidth = .85f;
        public const float SteeringWheelTurn = 540;
        static readonly int BaseMap = Shader.PropertyToID("_BaseMap");
        public VehicleSpec spec;
        public WheelCollider[] wheels;
        public Transform[] wheelVisuals;
        public Transform cabinEye;
        public Transform cabinSteering;
        public Transform manualLever;
        public Transform automaticLever;
        public Transform handbrakeLever;
        public Transform[] pedals;
        public Transform rpmNeedle;
        public Transform speedNeedle;
        public GameObject[] manualParts;
        public GameObject[] automaticParts;
        public MeshRenderer[] mirrorGlass;
        public Transform[] mirrorAnchors;
        public TextMesh gearDisplay;
        public TextMesh speedDisplay;
        public TextMesh warningDisplay;
        public MeshRenderer headlampGlow;
        public Transform[] wipers;
        public Light[] headlights;
        public MeshRenderer[] turnLamps;
        public MeshRenderer[] brakeLamps;
        readonly Surface[] surfaces = new Surface[4];
        readonly Collider[] previousGround = new Collider[4];
        readonly Vector3[] wheelCenters = new Vector3[4];
        readonly Dictionary<Transform, Quaternion> rest = new();
        Rigidbody body;
        Powertrain powertrain;
        float steer;
        float shownRpm, handbrakeTravel, turnedInto;
        Vector2 leverTravel;
        bool brakeLights;
        int dashboardSpeed = -1;
        string dashboardGear;
        public bool HeadlightsOn { get; set; }
        public bool WipersOn { get; set; }
        bool leftLit;
        bool rightLit;
        public Rigidbody Body => body;
        public DriverInput Input { get; set; }
        public Assistance Assistance { get; set; } = Assistance.Learning;
        public Transmission Transmission => powertrain.Transmission;
        public Selector Selection => powertrain.Selection;
        public int AutomaticGear => powertrain.AutomaticGear;
        public bool EngineRunning => powertrain.Running;
        public float EngineRpm => powertrain.Rpm;
        public float SpeedKph => Vector3.ProjectOnPlane(body.linearVelocity, transform.up).magnitude * 3.6f;
        public float ForwardSpeed => Vector3.Dot(transform.forward, body.linearVelocity);
        public bool Handbrake { get; private set; }
        public float Bite => Transmission == Transmission.Manual ? powertrain.Bite : 0;
        public float RoadWheelAngle => steer;
        public Surface Surface => surfaces[0];
        public bool SeatbeltWarning { get; set; }
        /// True when at least two wheels are on the grass or the pavement.
        public bool OffRoad
        {
            get
            {
                int count = 0;
                foreach (Surface surface in surfaces) count += surface is Surface.Grass or Surface.Sidewalk ? 1 : 0;
                return count >= 2;
            }
        }
        public int Signal { get; private set; }
        public event Action<StallCause> Stalled;
        public event Action<float> Impact;

        void Awake() => Initialize();

        public void Initialize()
        {
            if (powertrain != null) return;
            body = GetComponent<Rigidbody>();
            body.mass = spec.mass;
            body.centerOfMass = spec.centerOfMass;
            for (int i = 0; i < wheels.Length; i++) wheelCenters[i] = wheels[i].transform.localPosition;
            wheels[0].ConfigureVehicleSubsteps(5, 5, 3);
            powertrain = new Powertrain(spec);
            powertrain.Stalled += cause => Stalled?.Invoke(cause);
            powertrain.Reset(Transmission.Manual, false);
            Handbrake = true;
        }

        public void ResetAt(Pose pose, Transmission transmission, bool running)
        {
            Initialize();
            body.position = pose.position;
            body.rotation = pose.rotation;
            transform.SetPositionAndRotation(pose.position, pose.rotation);
            body.linearVelocity = Vector3.zero;
            body.angularVelocity = Vector3.zero;
            powertrain.Reset(transmission, running);
            Input = default;
            Handbrake = true;
            Signal = 0;
            steer = turnedInto = 0;
            foreach (WheelCollider wheel in wheels)
            {
                wheel.motorTorque = 0;
                wheel.brakeTorque = spec.parkingBrakeTorque;
                wheel.steerAngle = 0;
            }
            Physics.SyncTransforms();
            body.WakeUp();
        }

        public ShiftResult Shift(Selector selection) => powertrain.Shift(selection, Input, ForwardSpeed, Assistance);
        public bool ToggleIgnition() => powertrain.ToggleIgnition(Input, Assistance);
        public void ToggleHandbrake() => Handbrake = !Handbrake;
        public void ToggleSignal(int direction)
        {
            Signal = Signal == direction ? 0 : direction;
            turnedInto = 0;
        }

        /// The stalk clicks back once the steering returns from a turn in the signalled direction.
        void CancelSignal()
        {
            if (Signal == 0) return;
            float into = steer * Signal;
            turnedInto = Mathf.Max(turnedInto, into);
            if (turnedInto < 9 || into > 3) return;
            Signal = 0;
            turnedInto = 0;
        }

        public Vector3 WheelPosition(int index) => transform.TransformPoint(wheelCenters[index]);

        void FixedUpdate() => StepPhysics(Time.fixedDeltaTime);

        public void StepPhysics(float dt)
        {
            float forward = ForwardSpeed;
            float cap = Mathf.Lerp(spec.maxSteeringDegrees, 10, Mathf.InverseLerp(12, 96, SpeedKph));
            steer = Mathf.MoveTowards(steer, Input.Steer * cap, 160 * dt);
            ApplySteering();
            CancelSignal();
            float wheelRpm = (wheels[0].rpm + wheels[1].rpm) * .5f;
            float roadRpm = forward / (Mathf.PI * 2 * spec.wheelRadius) * 60;
            // Limit noisy contact feedback near zero without masking wheelspin at speed.
            float mixedRpm = Mathf.Lerp(roadRpm, Mathf.Clamp(wheelRpm, roadRpm - 48, roadRpm + 48), .18f);
            float drive = powertrain.Step(Input, mixedRpm, forward, Handbrake, Assistance, dt);
            float staticBrake = 0;
            Vector3 contactNormal = Vector3.zero;
            for (int i = 0; i < wheels.Length; i++)
            {
                WheelCollider wheel = wheels[i];
                bool grounded = wheel.GetGroundHit(out WheelHit hit);
                if (grounded && previousGround[i] != hit.collider)
                {
                    previousGround[i] = hit.collider;
                    surfaces[i] = hit.collider.TryGetComponent(out RoadSurface road) ? road.surface : Surface.Asphalt;
                    SetGrip(wheel, RoadSurface.Grip(surfaces[i]));
                }

                bool parkingWheel = Selection == Selector.Park || i >= 2 && Handbrake;
                if (parkingWheel && grounded)
                {
                    contactNormal += hit.normal * hit.force;
                    staticBrake += hit.force * .83f * RoadSurface.Grip(surfaces[i]);
                }
                float brake = Input.Brake * (i < 2 ? spec.frontBrakeTorque : spec.rearBrakeTorque);
                if (grounded && Mathf.Abs(forward) > 2 && Mathf.Abs(hit.forwardSlip) > .34f)
                    brake *= Mathf.Clamp(.39f / Mathf.Abs(hit.forwardSlip), .32f, 1);
                if (parkingWheel)
                    brake = Mathf.Max(brake, spec.parkingBrakeTorque);

                float rolling = grounded ? RoadSurface.RollingResistance(surfaces[i]) * Mathf.Max(0, hit.force) *
                    spec.wheelRadius * Mathf.Clamp(forward * 2, -1, 1) : 0;
                wheel.brakeTorque = brake;
                wheel.motorTorque = (i < 2 ? drive * .5f : 0) - rolling;
            }

            if (staticBrake > 0 && body.linearVelocity.sqrMagnitude < .018f)
            {
                // Static brake friction holds the sprung mass without tyre creep on an incline.
                Vector3 normal = contactNormal.normalized;
                Vector3 gravity = Vector3.ProjectOnPlane(Physics.gravity, normal);
                Vector3 velocityOnRoad = Vector3.ProjectOnPlane(body.linearVelocity, normal);
                body.AddForce(Vector3.ClampMagnitude(-(gravity + velocityOnRoad * 9) * spec.mass, staticBrake));
            }

            ApplyAntiRoll(0, 1, 5200);
            ApplyAntiRoll(2, 3, 3700);
            Vector3 velocity = body.linearVelocity;
            body.AddForce(-velocity * (velocity.magnitude * .414f));
        }

        void ApplySteering()
        {
            float angle = Mathf.Abs(steer);
            if (angle < .02f)
            {
                wheels[0].steerAngle = wheels[1].steerAngle = 0;
                return;
            }

            float radius = spec.wheelbase / Mathf.Tan(angle * Mathf.Deg2Rad);
            float inner = Mathf.Atan(spec.wheelbase / (radius - spec.track / 2)) * Mathf.Rad2Deg;
            float outer = Mathf.Atan(spec.wheelbase / (radius + spec.track / 2)) * Mathf.Rad2Deg;
            wheels[0].steerAngle = steer > 0 ? outer : -inner;
            wheels[1].steerAngle = steer > 0 ? inner : -outer;
        }

        static void SetGrip(WheelCollider wheel, float grip)
        {
            WheelFrictionCurve forward = wheel.forwardFriction;
            forward.stiffness = 1.003f * grip;
            wheel.forwardFriction = forward;
            WheelFrictionCurve side = wheel.sidewaysFriction;
            side.stiffness = 1.24f * grip;
            wheel.sidewaysFriction = side;
        }

        void ApplyAntiRoll(int left, int right, float strength)
        {
            WheelCollider a = wheels[left];
            WheelCollider b = wheels[right];
            bool aGround = a.GetGroundHit(out WheelHit aHit);
            bool bGround = b.GetGroundHit(out WheelHit bHit);
            if (!aGround || !bGround) return;
            float travelA = (-a.transform.InverseTransformPoint(aHit.point).y - a.radius) / a.suspensionDistance;
            float travelB = (-b.transform.InverseTransformPoint(bHit.point).y - b.radius) / b.suspensionDistance;
            float force = (Mathf.Clamp01(travelA) - Mathf.Clamp01(travelB)) * strength;
            body.AddForceAtPosition(-a.transform.up * force, a.transform.position);
            body.AddForceAtPosition(b.transform.up * force, b.transform.position);
        }

        void LateUpdate()
        {
            for (int i = 0; i < wheelVisuals.Length; i++)
            {
                wheels[i].GetWorldPose(out Vector3 position, out Quaternion rotation);
                wheelVisuals[i].SetPositionAndRotation(position, rotation);
            }
            AnimateCabin(Time.deltaTime);
            foreach (Light headlight in headlights) headlight.enabled = HeadlightsOn;
            if (headlampGlow) headlampGlow.enabled = HeadlightsOn;
            float sweep = WipersOn ? Mathf.SmoothStep(0, 1, Mathf.PingPong(Time.time * 1.7f, 1)) * 92 : 0;
            foreach (Transform wiper in wipers) wiper.localRotation = Rest(wiper) * Quaternion.Euler(0, sweep, 0);
            bool braking = Input.Brake > .12f;
            if (braking != brakeLights)
            {
                brakeLights = braking;
                foreach (MeshRenderer lamp in brakeLamps) lamp.enabled = braking;
            }
            bool flash = Mathf.Repeat(Time.time * 1.55f, 1) < .54f;
            UpdateLamps(Signal < 0 && flash, Signal > 0 && flash);
        }

        Quaternion Rest(Transform part)
        {
            if (!rest.TryGetValue(part, out Quaternion value)) rest[part] = value = part.localRotation;
            return value;
        }

        void Pose(Transform part, Quaternion motion)
        {
            if (part) part.localRotation = Rest(part) * motion;
        }

        void AnimateCabin(float dt)
        {
            Pose(cabinSteering, Quaternion.Euler(0, 0, -steer / spec.maxSteeringDegrees * SteeringWheelTurn));
            bool manual = Transmission == Transmission.Manual;
            if (manualParts.Length > 0 && manualParts[0].activeSelf != manual)
            {
                foreach (GameObject part in manualParts) part.SetActive(manual);
                foreach (GameObject part in automaticParts) part.SetActive(!manual);
            }

            int gear = (int)Selection;
            float ease = 1 - Mathf.Exp(-dt * 16);
            Vector2 lever = manual
                ? gear == 0 ? Vector2.zero : new Vector2(gear > 0 && gear % 2 == 1 ? 13 : -13, gear is 1 or 2 ? 13 : gear is 3 or 4 ? 0 : -13)
                : new Vector2(Selection switch { Selector.Park => 15, Selector.Reverse => 7.5f, Selector.Drive => -7.5f, Selector.Low => -15, _ => 0 }, 0);
            leverTravel = Vector2.Lerp(leverTravel, lever, ease);
            Pose(manual ? manualLever : automaticLever, Quaternion.Euler(leverTravel.x, 0, leverTravel.y));
            handbrakeTravel = Mathf.Lerp(handbrakeTravel, Handbrake ? -21 : 0, ease);
            Pose(handbrakeLever, Quaternion.Euler(handbrakeTravel, 0, 0));
            for (int i = 0; i < pedals.Length; i++)
            {
                float value = i == 0 ? Input.Clutch : i == 1 ? Input.Brake : Input.Throttle;
                Pose(pedals[i], Quaternion.Euler(-13 * value, 0, 0));
            }

            shownRpm = Mathf.Lerp(shownRpm, EngineRpm, 1 - Mathf.Exp(-dt * 12));
            Pose(rpmNeedle, Needle(shownRpm / 8000));
            Pose(speedNeedle, Needle(SpeedKph / 180));

            int speed = Mathf.RoundToInt(SpeedKph);
            if (speedDisplay && dashboardSpeed != speed)
            {
                dashboardSpeed = speed;
                speedDisplay.text = speed.ToString();
            }
            string label = DriveHud.GearName(Selection);
            if (gearDisplay && dashboardGear != label) gearDisplay.text = dashboardGear = label;
            if (warningDisplay)
            {
                string warning = !EngineRunning ? "ENGINE OFF" : SeatbeltWarning ? "SEATBELT" : Handbrake ? "HANDBRAKE" : "km/j";
                if (warningDisplay.text != warning) warningDisplay.text = warning;
                warningDisplay.color = warning == "km/j" ? new Color(.6f, .66f, .7f) : new Color(1, .36f, .24f);
            }
        }

        static Quaternion Needle(float value) => Quaternion.Euler(0, 0, 135 - 270 * Mathf.Clamp01(value));

        public void ShowMirror(int index, Texture feed)
        {
            if (index < mirrorGlass.Length) mirrorGlass[index].material.SetTexture(BaseMap, feed);
        }

        void UpdateLamps(bool left, bool right)
        {
            if (turnLamps.Length < 4) return;
            if (left != leftLit) turnLamps[0].enabled = turnLamps[2].enabled = leftLit = left;
            if (right != rightLit) turnLamps[1].enabled = turnLamps[3].enabled = rightLit = right;
        }

        void OnCollisionEnter(Collision collision)
        {
            if (!collision.collider.TryGetComponent<RoadSurface>(out _)) Impact?.Invoke(collision.relativeVelocity.magnitude);
        }
    }
}
