using UnityEngine;

namespace Example.Gameplay.Vehicle
{
    /// <summary>
    /// Chase camera. Follows heading but not pitch or roll, so bumps do not shake the view, and
    /// widens with speed. Before the start it circles the vehicle.
    /// </summary>
    [RequireComponent(typeof(Camera))]
    public sealed class FollowCamera : MonoBehaviour
    {
        // Behind a box body the camera has to sit further back and higher to see the road.
        private const float TallFurther = 1.25f;
        private const float TallHigher = 1.1f;
        private const float ShotNearPlane = 0.05f; // Film cameras stand close to people.
        private const float PursuitDistance = 14.5f;
        private const float PursuitHeight = 4.5f; // Passes under the arms of the traffic lights.
        private const float CabFieldOfView = 52f;
        private const float CabWidening = 0.35f; // Speed is felt from the seat too, only less.

        // The driver's eyes, and the slight look down past the wheel to the road.
        private static readonly Vector3 DriverEye = new(0.36f, 1.55f, 0.72f);
        private static readonly Quaternion CabLook = Quaternion.LookRotation(new Vector3(-0.06f, -0.41f, 2f));

        [SerializeField] private VehicleController vehicle;
        [SerializeField] private float distance = 6.4f;
        [SerializeField] private float height = 2.9f;
        [SerializeField] private float lookAhead = 7f;
        [SerializeField, Min(0.01f)] private float turnSmoothing = 0.22f;
        [SerializeField, Min(0.01f)] private float heightSmoothing = 0.2f;
        [SerializeField, Range(30f, 90f)] private float fieldOfView = 52f;
        [Tooltip("Added at top speed.")]
        [SerializeField, Range(0f, 30f)] private float speedWidening = 13f;

        private Camera _camera;
        private float _nearPlane;
        private float _yaw;
        private float _yawVelocity;
        private float _groundHeight;
        private float _heightVelocity;
        private float _widening;
        private float _showcase = 1f;
        private float _pursuit;

        /// <summary>Circle the vehicle instead of chasing it.</summary>
        public bool Showcase { get; set; }

        /// <summary>Pull back and up, to show who is following.</summary>
        public bool Pursuit { get; set; }

        /// <summary>Whether the vehicle has a tall body.</summary>
        public bool Tall { get; set; }

        /// <summary>Look from the driver's seat instead of from behind.</summary>
        public bool DashboardView { get; set; }

        /// <summary>Whether the camera is in the driver's seat now; scenes and the start screen look from outside.</summary>
        public bool Inside => DashboardView && Shot == null && !Showcase && _showcase <= 0f;

        /// <summary>Replaces the chase view, for a scene.</summary>
        public CameraShot? Shot { get; set; }

        private void Start()
        {
            _camera = GetComponent<Camera>();
            _nearPlane = _camera.nearClipPlane;
            _yaw = vehicle.transform.eulerAngles.y;
            _groundHeight = vehicle.transform.position.y;
            _showcase = Showcase ? 1f : 0f;
        }

        private void LateUpdate()
        {
            if (Shot is { } shot)
            {
                _camera.fieldOfView = shot.FieldOfView;
                _camera.nearClipPlane = ShotNearPlane;
                transform.SetPositionAndRotation(shot.Eye, shot.Rotation);
                return;
            }

            _camera.nearClipPlane = _nearPlane;
            var target = vehicle.transform;
            _yaw = Mathf.SmoothDampAngle(_yaw, target.eulerAngles.y, ref _yawVelocity, turnSmoothing);
            _groundHeight = Mathf.SmoothDamp(_groundHeight, target.position.y, ref _heightVelocity, heightSmoothing);

            var speed = Mathf.Clamp01(vehicle.SpeedKmh / vehicle.Config.TopSpeedKmh) + (vehicle.TurboActive ? 0.45f : 0f);
            _widening = Mathf.Lerp(_widening, speed, 1f - Mathf.Exp(-3f * Time.deltaTime));
            _camera.fieldOfView = fieldOfView + speedWidening * _widening;
            if (Inside)
            {
                _camera.nearClipPlane = ShotNearPlane;
                _camera.fieldOfView = CabFieldOfView + speedWidening * CabWidening * _widening;
                transform.SetPositionAndRotation(target.TransformPoint(DriverEye), target.rotation * CabLook);
                return;
            }

            var forward = Quaternion.Euler(0f, _yaw, 0f) * Vector3.forward;
            var anchor = new Vector3(target.position.x, _groundHeight, target.position.z);
            _pursuit = Mathf.MoveTowards(_pursuit, Pursuit ? 1f : 0f, Time.deltaTime / 1.2f);
            var wide = Mathf.SmoothStep(0f, 1f, _pursuit);
            var back = Tall ? distance * TallFurther : distance;
            var up = Tall ? height + TallHigher : height;
            var chasePosition = anchor - forward * Mathf.Lerp(back, PursuitDistance, wide) + Vector3.up * Mathf.Lerp(up, PursuitHeight, wide);
            var chaseRotation = Quaternion.LookRotation(anchor + forward * lookAhead + Vector3.up * 0.9f - chasePosition);

            _showcase = Mathf.MoveTowards(_showcase, Showcase ? 1f : 0f, Time.deltaTime / 1.6f);
            if (_showcase > 0f)
            {
                var orbit = Quaternion.Euler(0f, _yaw - 128f + Mathf.Sin(Time.timeSinceLevelLoad * 0.22f) * 22f, 0f) * Vector3.back;
                var showPosition = anchor + orbit * (Tall ? 8.4f : 6.6f) + Vector3.up * (Tall ? 2.1f : 1.7f);
                var showRotation = Quaternion.LookRotation(anchor + Vector3.up * (Tall ? 1.4f : 1.05f) - showPosition);
                var blend = Mathf.SmoothStep(0f, 1f, _showcase);
                chasePosition = Vector3.Lerp(chasePosition, showPosition, blend);
                chaseRotation = Quaternion.Slerp(chaseRotation, showRotation, blend);
            }
            transform.SetPositionAndRotation(chasePosition, chaseRotation);
        }
    }
}
