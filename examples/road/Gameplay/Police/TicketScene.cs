using System;
using System.Collections;
using Example.Domain.Delivery;
using Example.Gameplay.Characters;
using Example.Gameplay.Road;
using Example.Gameplay.Traffic;
using Example.Gameplay.Vehicle;
using Example.Gameplay.World;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Example.Gameplay.Police
{
    /// <summary>
    /// The short film of being written up: the truck pulls over by itself with the patrol car behind it,
    /// the officer gets out, walks up, has a word with the driver and writes the ticket. Played live on
    /// the road where it happens, with the truck, the load and the weather of that moment.
    /// </summary>
    public sealed class TicketScene : MonoBehaviour
    {
        private const float ShoulderOffset = -2.7f;
        private const float RollMeters = 24f; // From the first picture to where the truck stands.
        private const float RollKmh = 22f;
        private const float BehindMeters = 7.4f; // Patrol car behind the truck, middle to middle.
        private const float ArrivingBehind = 10.5f;
        private const float EdgeMeters = 16f;
        private const float CrossingMeters = 16f;
        private const float ClosedBehind = 45f;
        private const float ClosedAhead = 60f;
        private const float LongestRoll = 9f;

        // In the truck's frame: right, up, forward.
        private static readonly Vector3 AtWindow = new(1.36f, 0f, 1.02f);
        private static readonly Vector3 DriverEyes = new(0.36f, 1.55f, 0.72f);
        // The lamp stands on the camera's side of the driver.
        private static readonly Vector3 LampAtWindow = new(0.64f, 1.62f, 1.22f);
        private static readonly Vector3 LampInside = new(-0.15f, 1.60f, 1.30f);
        private const float WalkLine = 1.52f;
        private const float WalkFrom = -4.6f;
        private const float WalkSpeed = 1.18f;
        private const float ClipWalkSpeed = 0.96f; // What the captured walk covers at normal speed, at the officer's size.
        private const float StepMeters = 0.58f;
        private const float WritingYaw = -52f; // Half towards the window, half towards the camera.

        [SerializeField] private RoadTrack track;
        [SerializeField] private TrafficLights lights;
        [SerializeField] private VehicleController vehicle;
        [SerializeField] private VehicleEffects effects;
        [SerializeField] private DriverSeat driverSeat;
        [SerializeField] private PoliceCar police;
        [SerializeField] private TrafficSystem traffic;
        [SerializeField] private FollowCamera followCamera;
        [Tooltip("Blurred background and film colours. Its weight is 0 while driving.")]
        [SerializeField] private Volume look;

        [Tooltip("Lamp in the cab, so that the driver can be seen under the roof.")]
        [SerializeField] private Light cabLight;
        [Tooltip("Out of the picture while the film runs.")]
        [SerializeField] private GameObject pickups;

        [Header("Props")]
        [SerializeField] private Transform notebook;
        [SerializeField] private Transform pen;

        [Header("Sound")]
        [SerializeField] private AudioSource sounds;
        [SerializeField] private AudioSource music;
        [SerializeField] private AudioClip brakes;
        [SerializeField] private AudioClip doorOpen;
        [SerializeField] private AudioClip doorClose;
        [SerializeField] private AudioClip[] steps;
        [SerializeField] private AudioClip radio;
        [SerializeField] private AudioClip writing;

        private PullOver _pullOver;
        private Coroutine _film;
        private DepthOfField _depth;
        private Pose _road; // Where the truck stands, level with the road.
        private float _stopAt;
        private float _walked;
        private bool _standing;
        private float _musicVolume;
        private bool _excused;

        /// <summary>The ticket is being written: time to show it.</summary>
        public bool Arrived { get; private set; }

        /// <summary>Somebody starts to speak, or stops.</summary>
        public event Action<TicketLine> Said;

        private Actor Officer => police.Officer;
        private Actor Driver => driverSeat.Driver;

        private void Awake()
        {
            _musicVolume = music.volume;
            look.weight = 0f;
            cabLight.enabled = false;
            look.profile.TryGet(out _depth); // A copy: the asset stays as it is.
            ShowProps(false);
        }

        /// <param name="distance">Where on the road the truck was told to stop.</param>
        /// <param name="whole">With the conversation, or only the pulling over and the ticket.</param>
        /// <param name="excused">The driver has an emergency letter: a salute instead of a ticket.</param>
        public void Begin(float distance, bool whole, bool excused = false)
        {
            Clear();
            _excused = excused;
            var start = Mathf.Clamp(distance, EdgeMeters + ArrivingBehind, track.Length - EdgeMeters - RollMeters);
            // Not in the middle of a crossing.
            while (lights.NearCrossing(start + RollMeters, CrossingMeters) && start + RollMeters < track.Length - EdgeMeters) start += 4f;
            _stopAt = start + RollMeters;
            traffic.Close(start - ClosedBehind, _stopAt + ClosedAhead);

            var from = track.PoseAt(start, track.LaneOffset(true));
            vehicle.Teleport(new Pose(from.position + Vector3.up * 0.05f, from.rotation));
            vehicle.Body.linearVelocity = from.forward * (RollKmh / 3.6f);
            police.Park(start - ArrivingBehind, track.LaneOffset(true), RollKmh);
            _pullOver = new PullOver(vehicle, track, start, _stopAt, ShoulderOffset);
            vehicle.Autopilot = _pullOver;
            effects.SignalLeft = true;
            look.weight = 1f;
            cabLight.enabled = true;
            cabLight.transform.localPosition = LampAtWindow;
            pickups.SetActive(false);
            music.volume = _musicVolume;
            music.Play();
            _film = StartCoroutine(Film(whole));
        }

        /// <summary>Straight to the ticket, for a player who has seen enough.</summary>
        public void Skip()
        {
            if (Arrived || _film == null) return;
            StopAllCoroutines();
            Say(TicketLine.None);
            if (!_standing)
            {
                var there = track.PoseAt(_stopAt, ShoulderOffset);
                vehicle.Teleport(new Pose(there.position + Vector3.up * 0.05f, there.rotation));
                Stand();
            }
            police.Park(_stopAt - BehindMeters, ShoulderOffset, 0f);
            _film = StartCoroutine(Write(quick: true));
        }

        public void Clear()
        {
            StopAllCoroutines();
            _film = null;
            Arrived = _standing = false;
            _pullOver = null;
            vehicle.Autopilot = null;
            effects.SignalLeft = false;
            vehicle.EngineOff = false;
            driverSeat.WindowOpen = false;
            Driver.Relax();
            ShowProps(false);
            Officer.Relax();
            WeatherSystem.Shelter = 0f;
            look.weight = 0f;
            cabLight.enabled = false;
            pickups.SetActive(true);
            music.Stop();
            sounds.Stop();
            traffic.Reopen();
            followCamera.Shot = null;
        }

        private void FixedUpdate()
        {
            if (_pullOver == null) return;
            _pullOver.Tick();
            if (_standing) return;
            var merged = police.Distance > _stopAt - RollMeters * 0.72f;
            police.Tail(_pullOver.Distance, vehicle.SpeedKmh / 3.6f, Mathf.Lerp(ArrivingBehind, BehindMeters, Mathf.InverseLerp(_stopAt - RollMeters, _stopAt, _pullOver.Distance)),
                merged ? ShoulderOffset : track.LaneOffset(true), Time.fixedDeltaTime);
        }

        // ---- The film -----------------------------------------------------------------------

        private IEnumerator Film(bool whole)
        {
            yield return PullingOver();
            if (whole) yield return GettingOut();
            else _walked = 2.4f;
            yield return WalkingUp();
            if (whole)
            {
                yield return Greeting();
                yield return Excuse();
            }
            yield return Write(quick: false);
        }

        private IEnumerator PullingOver()
        {
            // Through a long lens from the edge of the road: the truck signals and comes closer, blue lights behind it.
            var ahead = OnRoad(_stopAt + 9f, 0.6f, 0.62f);
            yield return Take(2.6f, t => Look(ahead + Aside * (0.10f * t), Truck(0f, 1.05f, 0f) + police.transform.right * 0.4f, Mathf.Lerp(13f, 17f, t / 2.6f), 0.35f, wide: true));

            // From behind and above: both come to a stop.
            var braked = false;
            var since = 0f;
            for (var t = 0f; since < 0.9f && t < LongestRoll; t += Time.deltaTime)
            {
                if (!braked && vehicle.SpeedKmh < 12f)
                {
                    braked = true;
                    sounds.PlayOneShot(brakes, 0.5f);
                }
                if (_pullOver.Stopped) since += Time.deltaTime;
                if (since > 0f) police.Silence();
                var eye = OnRoad(_stopAt - 14.5f + 0.5f * t, 2.9f - 0.10f * t, 2.5f - 0.16f * t);
                var target = Vector3.Lerp(police.transform.position, vehicle.transform.position, 0.45f) + Vector3.up * 0.8f;
                Show(Look(eye, target, 40f, 0.3f, wide: true));
                yield return null;
            }
            Stand();
        }

        // Under the open door: boots on the road, then the man they belong to.
        private IEnumerator GettingOut()
        {
            sounds.PlayOneShot(radio, 0.5f);
            var officer = Officer.transform;
            Officer.Play("Sit", 0f);
            officer.SetParent(null, true);
            const float doorAt = 0.35f, riseAt = 0.75f, clipFrom = 0.45f;
            var opened = false;
            var rising = false;
            yield return Take(3.0f, t =>
            {
                var up = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(1.6f, 2.7f, t));
                var eye = Patrol(Mathf.Lerp(2.35f, 2.15f, up), Mathf.Lerp(0.34f, 0.95f, up), 3.1f - 0.12f * t);
                var target = Patrol(1.08f, Mathf.Lerp(0.42f, 1.32f, up), 0f);
                return Look(eye, target, 36f, 0.3f);
            }, t =>
            {
                if (!opened && t > doorAt)
                {
                    opened = true;
                    police.DoorOpen = true;
                    sounds.PlayOneShot(doorOpen, 0.8f);
                }
                if (!rising && t > riseAt)
                {
                    rising = true;
                    Officer.Play("StandUp", 0.2f, 1f, clipFrom);
                }
                // He turns on the seat, puts his feet on the step and lets himself down.
                var turned = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.45f, 0.95f, t));
                var outside = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.95f, 1.75f, t));
                var down = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(1.10f, 1.72f, t));
                officer.SetPositionAndRotation(Patrol(Mathf.Lerp(0.37f, 0.98f, outside), Mathf.Lerp(Mathf.Lerp(0.27f, 0.40f, turned), 0f, down), -0.05f),
                    police.transform.rotation * Quaternion.Euler(0f, 90f * turned, 0f));
                if (t - Time.deltaTime < 1.66f && t >= 1.66f) Step(1f);
                if (t - Time.deltaTime < 2.05f && t >= 2.05f) Step(0.8f);
            });
            // The door falls shut behind him as he sets off.
            police.DoorOpen = false;
            Officer.Play("Walk", 0f, WalkSpeed / ClipWalkSpeed);
            var shut = false;
            _walked = 0f;
            yield return Take(2.1f, t => Look(Patrol(0.15f - 0.05f * t, 0.95f, 4.9f), Officer.transform.position + Vector3.up * 1.16f, 34f, 0.35f), t =>
            {
                if (!shut && t > 0.55f)
                {
                    shut = true;
                    sounds.PlayOneShot(doorClose, 0.9f);
                }
                Pace(Time.deltaTime);
                officer.SetPositionAndRotation(Patrol(1.62f, 0f, 0.75f + _walked), police.transform.rotation);
            });
            _walked = 0f;
        }

        // Towards the camera along the side of the truck, then over his shoulder to the window.
        private IEnumerator WalkingUp()
        {
            Officer.Relax();
            Officer.transform.SetParent(null, true);
            Officer.Play("Walk", 0f, WalkSpeed / ClipWalkSpeed);
            driverSeat.WindowOpen = true;
            var length = AtWindow.z - WalkFrom;
            Walk(0f);
            var eyeZ = 2.7f;
            yield return Take((length * 0.52f - _walked) / WalkSpeed, t =>
            {
                var head = Head();
                return Look(Beside(1.95f, 1.40f, eyeZ - 0.16f * t), head + Vector3.down * 0.20f, 27f, 0.4f);
            }, _ => Walk(Time.deltaTime));

            yield return Take((length - _walked) / WalkSpeed, t =>
            {
                var at = Officer.transform.position;
                var along = _road.rotation * Vector3.forward;
                var aside = _road.rotation * Vector3.right;
                var eye = at - along * 1.75f + aside * 0.62f + Vector3.up * 1.68f;
                return Look(eye, at + along * 2.2f - aside * 0.35f + Vector3.up * 1.42f, 44f, 0.5f, focus: 1.9f);
            }, _ => Walk(Time.deltaTime));
            Officer.Play("Idle", 0.35f);
        }

        // Inside, from the passenger's seat: driver in front, officer in the window.
        private IEnumerator Greeting()
        {
            Driver.LookAt = Head();
            cabLight.transform.localPosition = LampInside;
            Say(TicketLine.Greeting);
            WeatherSystem.Shelter = 2.2f;
            yield return Take(4.4f, t =>
            {
                var drift = 0.05f * t;
                return Look(Truck(-0.44f + 0.4f * drift, 1.50f, 1.40f - 0.2f * drift), Truck(0.95f, 1.44f, 0.80f), 45f - drift * 6f, 0.25f, focus: 1.9f);
            }, t =>
            {
                Face();
                Salute(Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.15f, 0.6f, t)) * (1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(1.5f, 2.0f, t))));
                Officer.Speaking = t > 0.8f && t < 4.0f;
                Driver.LookAt = Head();
            });
            Salute(0f);
            Officer.Speaking = false;
            WeatherSystem.Shelter = 0f;
        }

        // The driver, seen past the officer.
        private IEnumerator Excuse()
        {
            cabLight.transform.localPosition = LampAtWindow;
            Say(TicketLine.Excuse);
            yield return Take(3.8f, t => Look(Beside(1.62f, 1.66f, 1.92f - 0.03f * t), Truck(DriverEyes.x, DriverEyes.y - 0.03f, DriverEyes.z), 27f, 0.3f, focus: 1.6f), t =>
            {
                Face();
                Driver.LookAt = Head();
                Driver.Speaking = t < 3.2f;
                Driver.Bow = Mathf.Sin(Mathf.InverseLerp(2.4f, 3.6f, t) * Mathf.PI) * 14f;
            });
            Driver.Speaking = false;
            Driver.Bow = 0f;
        }

        private IEnumerator Write(bool quick)
        {
            WeatherSystem.Shelter = 0f;
            driverSeat.WindowOpen = true;
            _walked = AtWindow.z - WalkFrom;
            Officer.Relax();
            Officer.transform.SetParent(null, true);
            police.DoorOpen = false;
            Officer.transform.position = Beside(AtWindow.x, 0f, AtWindow.z);
            Officer.Play(_excused ? "Idle" : "Writing", quick ? 0f : 0.35f);
            Officer.transform.rotation = _road.rotation * Quaternion.Euler(0f, WritingYaw, 0f);
            Say(quick ? TicketLine.None : TicketLine.Verdict);
            if (!_excused) sounds.PlayOneShot(writing, 0.5f);
            for (var t = 0f; ; t += Time.deltaTime)
            {
                if (_excused) Salute(Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.3f, 0.8f, t)) * (1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(2.6f, 3.1f, t))));
                else if (t > (quick ? 0.2f : 0.3f)) ShowProps(true);
                Officer.Speaking = !quick && t > 0.2f && t < 2.4f;
                Officer.LookAt = Officer.Speaking ? Truck(DriverEyes.x, DriverEyes.y, DriverEyes.z) : null;
                Driver.LookAt = Head();
                if (!Arrived && t > (quick ? 0.6f : 3.2f))
                {
                    Say(TicketLine.None);
                    Arrived = true;
                }
                var near = Mathf.SmoothStep(0f, 1f, t / 14f);
                // He stands left in the picture; the ticket comes up on the right.
                Show(Look(Beside(2.05f - 0.10f * near, 1.50f, 3.35f - 0.30f * near), Beside(0.72f, 1.27f, 1.0f), 33f, 0.35f, focus: 2.4f));
                yield return null;
            }
        }

        // ---- Staging ------------------------------------------------------------------------

        /// <summary>The truck stands: everything after this is measured from where it does.</summary>
        private void Stand()
        {
            _standing = true;
            _walked = 0f;
            var body = vehicle.transform;
            var level = track.PoseAt(_stopAt).position.y;
            var forward = Vector3.ProjectOnPlane(body.forward, Vector3.up);
            _road = new Pose(new Vector3(body.position.x, level, body.position.z), Quaternion.LookRotation(forward));
            vehicle.EngineOff = true;
            police.Silence();
        }

        private void Pace(float seconds)
        {
            var before = (int)(_walked / StepMeters);
            _walked = Mathf.Min(_walked + WalkSpeed * seconds, AtWindow.z - WalkFrom);
            if ((int)(_walked / StepMeters) != before) Step(0.7f);
        }

        private void Walk(float seconds)
        {
            Pace(seconds);
            var share = Mathf.InverseLerp(0.75f, 1f, _walked / (AtWindow.z - WalkFrom));
            Officer.transform.SetPositionAndRotation(Beside(Mathf.Lerp(WalkLine, AtWindow.x, share), 0f, WalkFrom + _walked), _road.rotation);
            Officer.LookAt = share > 0f ? Truck(DriverEyes.x, DriverEyes.y, DriverEyes.z) : null;
        }

        private Quaternion Facing => _road.rotation * Quaternion.Euler(0f, -98f, 0f);

        // Turns from the walk to the window.
        private void Face()
        {
            var body = Officer.transform;
            body.rotation = Quaternion.Slerp(body.rotation, Facing, 1f - Mathf.Exp(-9f * Time.deltaTime));
            Officer.LookAt = Truck(DriverEyes.x, DriverEyes.y, DriverEyes.z);
        }

        // Fingers to the brim of the cap, elbow out.
        private void Salute(float amount)
        {
            var body = Officer.transform;
            var brim = Officer.Head.position + body.rotation * new Vector3(0.115f, 0.135f, 0.075f);
            var hand = brim + body.rotation * new Vector3(0.10f, -0.075f, 0.02f);
            Officer.Hold(true, hand, body.rotation * new Vector3(1f, -0.55f, 0.15f), amount);
        }

        private void ShowProps(bool shown)
        {
            if (notebook.gameObject.activeSelf != shown) notebook.gameObject.SetActive(shown);
            if (pen.gameObject.activeSelf != shown) pen.gameObject.SetActive(shown);
        }

        private void Step(float volume) => sounds.PlayOneShot(steps[UnityEngine.Random.Range(0, steps.Length)], volume * 0.6f);

        private void Say(TicketLine line) => Said?.Invoke(line);

        // ---- Camera -------------------------------------------------------------------------

        private Vector3 Aside => -track.PoseAt(_stopAt).right;

        private Vector3 Head() => Officer.Head.position + Vector3.up * 0.08f;

        private Vector3 OnRoad(float distance, float offset, float height) => track.PoseAt(distance, offset).position + Vector3.up * height;

        private Vector3 Truck(float right, float up, float forward) => vehicle.transform.TransformPoint(new Vector3(right, up, forward));

        private Vector3 Patrol(float right, float up, float forward) => police.transform.TransformPoint(new Vector3(right, up, forward));

        private Vector3 Beside(float right, float up, float forward) => _road.position + _road.rotation * new Vector3(right, up, forward);

        private static CameraShot Look(Vector3 eye, Vector3 target, float fieldOfView, float shake, bool wide = false, float focus = 0f) =>
            new CameraShot(eye, target, fieldOfView, focus > 0f ? focus : Vector3.Distance(eye, target) * (wide ? 1.6f : 1f)).Handheld(Time.time, shake);

        private void Show(in CameraShot shot)
        {
            followCamera.Shot = shot;
            if (!_depth) return;
            _depth.gaussianStart.Override(shot.Focus * 1.12f + 0.15f);
            _depth.gaussianEnd.Override(shot.Focus * 2.4f + 2.5f);
        }

        private IEnumerator Take(float seconds, Func<float, CameraShot> view, Action<float> action = null)
        {
            for (var t = 0f; t < seconds; t += Time.deltaTime)
            {
                action?.Invoke(t);
                Show(view(t));
                yield return null;
            }
        }
    }
}
