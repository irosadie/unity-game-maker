using UnityEngine;

namespace __NS__.Core
{
    /// <summary>Every number that shapes the feel. Stored as an asset so it can be tuned without changing code.</summary>
    [CreateAssetMenu(menuName = "Game/Tuning")]
    public sealed class Tuning : ScriptableObject
    {
        public float cruise = 17f;
        [Tooltip("Speed while holding a finger down.")] public float fast = 36f;
        [Tooltip("How quickly the speed catches up with its target, per second.")] public float accelerate = 1.6f;
        public float turnRate = 68f;
        [Tooltip("Straightens to the route when untouched, degrees per second.")] public float alignRate = 32f;
        public float steerResponse = 9f;
        public float boostSpeed = 48f, boostSeconds = 4f, boostMinEnergy = 0.25f, startEnergy = 0.5f;
        public int lives = 6;
    }
}
