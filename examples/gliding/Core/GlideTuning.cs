using UnityEngine;

namespace Example.Core
{
    /// <summary>All motion feel numbers (PRD section 7). Change them in the Inspector, not in code.</summary>
    [CreateAssetMenu(menuName = "Example/Glide Tuning", fileName = "GlideTuning")]
    public sealed class GlideTuning : ScriptableObject
    {
        [Header("General")]
        public float gravity = 14f;
        public float minSpeed = 5f;
        [Tooltip("Degrees per second at full steer.")]
        public float turnRate = 68f;
        [Tooltip("How fast it straightens towards the path when untouched, degrees per second.")]
        public float alignRate = 16f;
        public float steerResponse = 9f;
        public float maxBank = 40f;

        [Header("Surfing")]
        public float surfCruise = 17f;
        public float surfMax = 36f;
        [Tooltip("Gravity multiplier while pressing the board downhill.")]
        public float pressGravity = 2.2f;
        [Tooltip("Share of gravity that turns into speed on a wave slope.")]
        public float slopePull = 1f;
        [Tooltip("Water drag above cruise speed, per second.")]
        public float surfDrag = 0.06f;
        [Tooltip("Vertical push when released at a wave crest at 20 m/s; smaller when slow, bigger when fast.")]
        public float jumpBoost = 6.5f;
        [Tooltip("Jump timing tolerance around a wave crest, seconds.")]
        public float jumpWindow = 0.15f;
        [Tooltip("Releasing too early uphill is remembered this long, then jumps at the crest, seconds.")]
        public float jumpBuffer = 0.3f;

        [Header("Paragliding")]
        public float glideSpeed = 18f;
        public float glideSink = 1.2f;
        public float diveMaxSpeed = 44f;
        public float diveAngle = 48f;
        public float climbAngle = 42f;
        [Range(0.1f, 1f)] public float swoopEfficiency = 0.7f;
        public float pitchRate = 85f;
        [Tooltip("The paraglider only opens when the estimated air time exceeds this.")]
        public float canopyMinAirTime = 1.2f;
        [Tooltip("A wave jump does not open the paraglider unless the fall is deeper than this (metres)...")]
        public float canopyMinDrop = 7f;
        [Tooltip("...or the estimated air time exceeds this.")]
        public float canopyLongAirTime = 2.1f;
        public float canopyDeployTime = 0.35f;
        [Tooltip("Maximum height above the water before the updraft weakens.")]
        public float ceiling = 95f;

        [Header("Landing")]
        public float smoothAngle = 20f;
        public float splashAngle = 45f;
        public float smoothKeep = 0.95f;
        public float okayKeep = 0.8f;
        public float splashKeep = 0.6f;
        public float splashStun = 0.6f;

        [Header("Boost and obstacles")]
        public float boostSpeed = 48f;
        [Tooltip("Boost duration at full energy, seconds.")]
        public float boostSeconds = 4f;
        public float ringSeconds = 1.6f;
        public float boostMinEnergy = 0.25f;
        public float startEnergy = 0.5f;
        public float fishEnergy = 0.025f;
        public float landingEnergy = 0.12f;
        public float smashEnergy = 0.08f;
        public int lives = 6;
        [Tooltip("Speed left after touching a soft obstacle.")]
        public float softKeep = 0.55f;
        public float crashStun = 0.9f;
        [Tooltip("Vertical push of a jump ramp.")]
        public float rampLift = 15f;

        public GlideTuning WithModifiers(in GlideModifiers m)
        {
            var copy = Instantiate(this);
            copy.surfCruise *= 1f + m.cruiseBonus;
            copy.glideSink = Mathf.Max(0.3f, glideSink - m.sinkReduction);
            copy.swoopEfficiency = Mathf.Min(0.95f, swoopEfficiency + m.swoopBonus);
            return copy;
        }
    }

    /// <summary>Gear upgrade effects (PRD section 12). Zero means no upgrade.</summary>
    [System.Serializable]
    public struct GlideModifiers
    {
        public float cruiseBonus;    // 0..0.15
        public float sinkReduction;  // 0..0.3 m/s
        public float swoopBonus;     // 0..0.10
        public float magnetRadius;   // 2..5 m
    }
}
