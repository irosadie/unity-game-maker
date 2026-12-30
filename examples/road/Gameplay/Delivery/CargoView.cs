using Example.Domain.Delivery;
using UnityEngine;

namespace Example.Gameplay.Delivery
{
    /// <summary>
    /// Shows the load as stacks that slide and rattle with the vehicle and throws parcels off as they
    /// are lost. Purely visual: the real count lives in <see cref="CargoCondition"/>.
    /// </summary>
    public sealed class CargoView : MonoBehaviour
    {
        // How far the top of a one meter stack slides for each G.
        private const float SlidePerG = 0.16f;
        private const float MaxSlide = 0.14f;
        private const float RattleMeters = 0.05f;
        private const float Smoothing = 8f;
        private const float FallSeconds = 7f;

        [SerializeField] private Rigidbody vehicle;
        [Tooltip("Bottom to top. The last parcel falls first.")]
        [SerializeField] private Transform[] parcels;

        private CargoCondition _cargo;
        private Collider[] _vehicleColliders;
        private Vector3[] _rest;
        private Vector3 _lastVelocity;
        private Vector3 _localG;
        private float _rattle;
        private int _visible;

        private void Awake()
        {
            _vehicleColliders = vehicle.GetComponentsInChildren<Collider>();
            _rest = new Vector3[parcels.Length];
            for (var i = 0; i < parcels.Length; i++) _rest[i] = parcels[i].localPosition;
        }

        public void Begin(CargoCondition cargo)
        {
            _cargo = cargo;
            _visible = parcels.Length;
            _lastVelocity = vehicle.linearVelocity;
        }

        private void FixedUpdate()
        {
            if (_cargo == null) return;

            var velocity = vehicle.linearVelocity;
            var g = transform.InverseTransformDirection((velocity - _lastVelocity) / (Time.fixedDeltaTime * 9.81f));
            _lastVelocity = velocity;
            _localG = Vector3.Lerp(_localG, g, Smoothing * Time.fixedDeltaTime);
            _rattle = Mathf.Max(Mathf.Lerp(_rattle, 0f, Smoothing * Time.fixedDeltaTime), Mathf.Min(1f, Mathf.Abs(g.y)));

            var shouldShow = Mathf.CeilToInt(_cargo.IntactRatio * parcels.Length);
            while (_visible > shouldShow) ThrowOff(parcels[--_visible]);
        }

        private void LateUpdate()
        {
            // The load slides against the acceleration, the top of a stack more than the bottom.
            var slide = Vector3.ClampMagnitude(new Vector3(-_localG.x, 0f, -_localG.z) * SlidePerG, MaxSlide);
            for (var i = 0; i < _visible; i++)
            {
                var height = _rest[i].y;
                var jump = _rattle * RattleMeters * height * (0.5f + 0.5f * Mathf.Sin(Time.time * 47f + i * 2.4f));
                parcels[i].localPosition = _rest[i] + slide * height + Vector3.up * jump;
            }
        }

        private void ThrowOff(Transform parcel)
        {
            parcel.SetParent(null, true);
            var hull = parcel.gameObject.AddComponent<BoxCollider>();
            foreach (var part in _vehicleColliders) Physics.IgnoreCollision(hull, part);
            var body = parcel.gameObject.AddComponent<Rigidbody>();
            body.mass = 0.5f;
            var side = Random.value < 0.5f ? -1f : 1f;
            body.linearVelocity = vehicle.linearVelocity * 0.7f + vehicle.transform.right * (side * Random.Range(1.5f, 3f)) + Vector3.up * Random.Range(2f, 3.5f);
            body.angularVelocity = Random.insideUnitSphere * 12f;
            Destroy(parcel.gameObject, FallSeconds);
        }
    }
}
