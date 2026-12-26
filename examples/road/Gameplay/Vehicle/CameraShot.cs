using UnityEngine;

namespace Example.Gameplay.Vehicle
{
    /// <summary>What a film camera shows: where it stands, how long the lens is and what is sharp.</summary>
    public readonly struct CameraShot
    {
        public CameraShot(Vector3 eye, Vector3 target, float fieldOfView, float focus)
        {
            Eye = eye;
            Rotation = Quaternion.LookRotation(target - eye);
            FieldOfView = fieldOfView;
            Focus = focus;
        }

        private CameraShot(Vector3 eye, Quaternion rotation, float fieldOfView, float focus)
        {
            Eye = eye;
            Rotation = rotation;
            FieldOfView = fieldOfView;
            Focus = focus;
        }

        public Vector3 Eye { get; }
        public Quaternion Rotation { get; }
        public float FieldOfView { get; }

        /// <summary>Meters to the subject; what lies well behind it is blurred.</summary>
        public float Focus { get; }

        /// <summary>The small movements of somebody holding the camera.</summary>
        public CameraShot Handheld(float time, float degrees)
        {
            var sway = new Vector3(Mathf.PerlinNoise(time * 0.7f, 1.3f) - 0.5f, Mathf.PerlinNoise(time * 0.6f, 7.9f) - 0.5f, (Mathf.PerlinNoise(time * 0.4f, 4.1f) - 0.5f) * 0.4f);
            return new CameraShot(Eye, Rotation * Quaternion.Euler(sway * (2f * degrees)), FieldOfView, Focus);
        }
    }
}
