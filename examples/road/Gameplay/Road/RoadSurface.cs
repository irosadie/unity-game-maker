using UnityEngine;

namespace Example.Gameplay.Road
{
    public enum RoadProfile
    {
        Flat,
        Potholes,
        Rubble,
        Waves
    }

    /// <summary>How one kind of road looks, sounds and drives (PRD 5).</summary>
    [CreateAssetMenu(menuName = "Example/Road Surface", fileName = "RoadSurface")]
    public sealed class RoadSurface : ScriptableObject
    {
        [SerializeField] private string displayName;
        [SerializeField, Range(0.1f, 1f)] private float grip = 1f;
        [SerializeField] private RoadProfile profile;
        [Tooltip("Height of bumps or depth of potholes, in meters.")]
        [SerializeField, Range(0f, 0.3f)] private float bumpHeight;
        [Tooltip("Comfortable speed for traffic and for automatic gas.")]
        [SerializeField, Min(5f)] private float cruiseKmh = 38f;

        [Header("Look and sound")]
        [SerializeField] private Material material;
        [Tooltip("Soil lying on the road, drawn by the road shader.")]
        [SerializeField, Range(0f, 1f)] private float looseSoil;
        [Tooltip("Dust thrown up by the wheels. Alpha is the amount.")]
        [SerializeField] private Color dust = new(0.6f, 0.5f, 0.38f, 0f);
        [Tooltip("Loudness of the tyres on this surface.")]
        [SerializeField, Range(0f, 1f)] private float rumble = 0.2f;

        public string DisplayName => displayName;
        public float Grip => grip;
        public RoadProfile Profile => profile;
        public float BumpHeight => bumpHeight;
        public float CruiseKmh => cruiseKmh;
        public Material Material => material;
        public float LooseSoil => looseSoil;
        public Color Dust => dust;
        public float Rumble => rumble;
    }
}
