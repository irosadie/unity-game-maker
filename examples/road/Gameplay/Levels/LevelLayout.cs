using System.Collections.Generic;
using Example.Gameplay.Road;
using Example.Gameplay.World;
using UnityEngine;

namespace Example.Gameplay.Levels
{
    /// <summary>
    /// Everything that makes one level's map its own: the road, what stands along it and how busy it is.
    /// The scene builds itself from the layout it is given before it wakes up.
    /// </summary>
    [CreateAssetMenu(menuName = "Example/Level Layout", fileName = "Layout")]
    public sealed class LevelLayout : ScriptableObject
    {
        [Header("Road")]
        [SerializeField] private RoadSection[] road;
        [SerializeField] private int roadSeed = 1;
        [SerializeField] private Hill[] hills;

        [Header("Along the road, in meters from the warehouse")]
        [SerializeField] private float[] lights;
        [SerializeField] private float[] speedBumps;
        [SerializeField] private FloodPatch[] floods;
        [SerializeField] private float[] turbos;
        [SerializeField] private float[] fuel;

        [Header("Scenery")]
        [SerializeField] private int scenerySeed = 7;
        [SerializeField] private Stretch[] villages;
        [SerializeField] private Stretch[] gardens;
        [Tooltip("More than 1 builds houses closer together, as in a town.")]
        [SerializeField, Range(0.6f, 2f)] private float houseDensity = 1f;
        [Tooltip("Negative for none.")]
        [SerializeField] private float mosque = -1f;

        [Header("Traffic")]
        [SerializeField, Min(0)] private int oncoming = 4;
        [SerializeField, Min(0)] private int sameDirection = 2;
        [SerializeField] private int trafficSeed = 11;
        [Tooltip("A driver turns off without much warning about this often.")]
        [SerializeField, Min(5f)] private float turnEverySeconds = 30f;
        [SerializeField, Min(0)] private int maxTurns = 4;

        [Header("Coins")]
        [SerializeField] private int pickupSeed = 3;
        [SerializeField, Min(10f)] private float metersPerCoinGroup = 34f;

        public IReadOnlyList<RoadSection> Road => road;
        public int RoadSeed => roadSeed;
        public IReadOnlyList<Hill> Hills => hills;
        public IReadOnlyList<float> Lights => lights;
        public IReadOnlyList<float> SpeedBumps => speedBumps;
        public IReadOnlyList<FloodPatch> Floods => floods;
        public IReadOnlyList<float> Turbos => turbos;
        public IReadOnlyList<float> Fuel => fuel;
        public int ScenerySeed => scenerySeed;
        public IReadOnlyList<Stretch> Villages => villages;
        public IReadOnlyList<Stretch> Gardens => gardens;
        public float HouseDensity => houseDensity;
        public float Mosque => mosque;
        public int Oncoming => oncoming;
        public int SameDirection => sameDirection;
        public int TrafficSeed => trafficSeed;
        public float TurnEverySeconds => turnEverySeconds;
        public int MaxTurns => maxTurns;
        public int PickupSeed => pickupSeed;
        public float MetersPerCoinGroup => metersPerCoinGroup;

        /// <summary>Length of the road, run-off included.</summary>
        public float Length
        {
            get
            {
                var length = 0f;
                foreach (var section in road) length += section.length;
                return length;
            }
        }
    }
}
