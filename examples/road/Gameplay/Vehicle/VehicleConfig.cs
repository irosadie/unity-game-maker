using UnityEngine;

namespace Example.Gameplay.Vehicle
{
    [CreateAssetMenu(menuName = "Example/Vehicle", fileName = "Vehicle")]
    public sealed class VehicleConfig : ScriptableObject
    {
        [SerializeField] private string displayName = "Little Truck";
        [SerializeField, Min(10f)] private float topSpeedKmh = 85f;
        [Tooltip("Engine torque per driven wheel, in Nm.")]
        [SerializeField, Min(0f)] private float motorTorque = 700f;
        [Tooltip("Brake torque per wheel at full pedal, in Nm.")]
        [SerializeField, Min(0f)] private float brakeTorque = 1000f;
        [SerializeField, Range(10f, 45f)] private float maxSteerAngle = 32f;
        [Tooltip("Higher values protect the parcels better.")]
        [SerializeField, Min(0.1f)] private float suspensionQuality = 1f;

        public string DisplayName => displayName;
        public float TopSpeedKmh => topSpeedKmh;
        public float MotorTorque => motorTorque;
        public float BrakeTorque => brakeTorque;
        public float MaxSteerAngle => maxSteerAngle;
        public float SuspensionQuality => suspensionQuality;
    }
}
