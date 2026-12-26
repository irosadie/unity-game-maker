using UnityEngine;

namespace Example.Presentation.DrivingControls
{
    /// <summary>Turns the way the device is held into a steering value, like rolling a steering wheel.</summary>
    public static class TiltSteering
    {
        private const float DeadDegrees = 3f;
        private const float FullLockDegrees = 25f;

        /// <param name="gravity">Accelerometer reading in screen axes: X right, Y up.</param>
        public static float FromGravity(Vector3 gravity)
        {
            // Measured against the other two axes, so it works upright as well as held nearly flat.
            var roll = Mathf.Atan2(gravity.x, new Vector2(gravity.y, gravity.z).magnitude) * Mathf.Rad2Deg;
            return Mathf.Sign(roll) * Mathf.Clamp01((Mathf.Abs(roll) - DeadDegrees) / (FullLockDegrees - DeadDegrees));
        }
    }
}
