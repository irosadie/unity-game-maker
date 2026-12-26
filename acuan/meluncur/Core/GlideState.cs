using UnityEngine;

namespace Acuan.Core
{
    public enum GlideMode { Surf, Launch, Glide, Dive, Swoop, Finished }
    public enum LandingKind { Smooth, Okay, Splash }

    public struct GlideInput
    {
        /// <summary>-1 kiri, +1 kanan.</summary>
        public float steer;
        public bool dive;
    }

    public struct GlideState
    {
        public Vector3 position;
        /// <summary>Arah hadap, derajat. 0 = +Z (arah tujuan), positif = kanan.</summary>
        public float yaw;
        /// <summary>Sudut lintasan, derajat. Positif = naik.</summary>
        public float pitch;
        public float speed;
        /// <summary>Kemiringan visual, derajat. Positif = miring ke kanan.</summary>
        public float bank;
        public float steer;
        public bool diving;
        public GlideMode mode;
        public float modeTime;
        public float airTime;
        /// <summary>0 = terlipat, 1 = mengembang penuh.</summary>
        public float canopy;
        public float stun;
        /// <summary>Sisa detik boost.</summary>
        public float boost;
        /// <summary>0..1, pengisi tombol boost.</summary>
        public float energy;
        public int lives;
        /// <summary>Tinggi di atas permukaan (air atau tanah).</summary>
        public float altitude;
        /// <summary>Kemiringan permukaan searah gerak, derajat.</summary>
        public float surfaceSlope;
        public bool overWater;

        public readonly bool Airborne => mode == GlideMode.Launch || mode == GlideMode.Glide || mode == GlideMode.Dive || mode == GlideMode.Swoop;
        public readonly Vector3 Forward => Quaternion.Euler(0f, yaw, 0f) * Vector3.forward;
        public readonly Vector3 Velocity => Quaternion.Euler(-pitch, yaw, 0f) * Vector3.forward * speed;
    }

    /// <summary>Dibaca modul tampilan (karakter, efek, UI) setiap frame.</summary>
    public interface IGlideReadout
    {
        /// <summary>Sudah diinterpolasi untuk dirender.</summary>
        GlideState State { get; }
        GlideTuning Tuning { get; }
        /// <summary>0..1 sepanjang jalur.</summary>
        float Progress { get; }
        int Combo { get; }
        int Fish { get; }
        bool Paused { get; }
    }
}
