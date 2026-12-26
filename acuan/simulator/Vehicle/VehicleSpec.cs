using UnityEngine;

namespace Acuan
{
    [CreateAssetMenu(menuName = "Acuan/Spesifikasi Mobil")]
    public sealed class VehicleSpec : ScriptableObject
    {
        [Min(300)] public float mass = 1000f;
        public Vector3 centerOfMass = new(0, .52f, .23f);
        [Min(1)] public float wheelbase = 2.45f;
        [Min(.5f)] public float track = 1.39f;
        [Min(.1f)] public float wheelRadius = .29f;
        [Min(.1f)] public float finalDrive = 4.1f;
        public Vector4 firstFourRatios = new(3.50f, 1.90f, 1.30f, .97f);
        [Min(.1f)] public float fifthRatio = .78f;
        [Min(.1f)] public float reverseRatio = 3.40f;
        [Min(.01f)] public float engineInertia = .18f;
        [Min(1)] public float clutchCapacity = 185;
        public AnimationCurve engineTorque = new(
            new Keyframe(500, 48), new Keyframe(800, 75), new Keyframe(2000, 95),
            new Keyframe(3000, 106), new Keyframe(4200, 113), new Keyframe(6000, 103.5f),
            new Keyframe(6450, 75));
        [Range(20, 45)] public float maxSteeringDegrees = 34;
        public float frontBrakeTorque = 1400;
        public float rearBrakeTorque = 780;
        public float parkingBrakeTorque = 2200;

        public float Ratio(Selector selection)
        {
            int gear = (int)selection;
            if (gear >= 1 && gear <= 4) return firstFourRatios[gear - 1];
            if (selection == Selector.Fifth) return fifthRatio;
            return selection == Selector.Reverse ? -reverseRatio : 0;
        }
    }
}
