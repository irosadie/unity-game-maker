using UnityEngine;

namespace Example.Core
{
    public enum GlideMode { Surf, Launch, Glide, Dive, Swoop, Finished }
    public enum LandingKind { Smooth, Okay, Splash }

    public struct GlideInput
    {
        /// <summary>-1 left, +1 right.</summary>
        public float steer;
        public bool dive;
    }

    public struct GlideState
    {
        public Vector3 position;
        /// <summary>Heading, degrees. 0 = +Z (towards the destination), positive = right.</summary>
        public float yaw;
        /// <summary>Path angle, degrees. Positive = up.</summary>
        public float pitch;
        public float speed;
        /// <summary>Visual bank, degrees. Positive = leaning right.</summary>
        public float bank;
        public float steer;
        public bool diving;
        public GlideMode mode;
        public float modeTime;
        public float airTime;
        /// <summary>0 = folded, 1 = fully inflated.</summary>
        public float canopy;
        public float stun;
        /// <summary>Boost seconds left.</summary>
        public float boost;
        /// <summary>0..1, fill of the boost button.</summary>
        public float energy;
        public int lives;
        /// <summary>Height above the surface (water or ground).</summary>
        public float altitude;
        /// <summary>Surface slope along the direction of motion, degrees.</summary>
        public float surfaceSlope;
        public bool overWater;

        public readonly bool Airborne => mode == GlideMode.Launch || mode == GlideMode.Glide || mode == GlideMode.Dive || mode == GlideMode.Swoop;
        public readonly Vector3 Forward => Quaternion.Euler(0f, yaw, 0f) * Vector3.forward;
        public readonly Vector3 Velocity => Quaternion.Euler(-pitch, yaw, 0f) * Vector3.forward * speed;
    }

    /// <summary>Read by the presentation modules (character, effects, UI) every frame.</summary>
    public interface IGlideReadout
    {
        /// <summary>Already interpolated for rendering.</summary>
        GlideState State { get; }
        GlideTuning Tuning { get; }
        /// <summary>0..1 along the path.</summary>
        float Progress { get; }
        int Combo { get; }
        int Fish { get; }
        bool Paused { get; }
    }
}
