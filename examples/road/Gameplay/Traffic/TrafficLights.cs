using Example.Domain.Delivery;
using System.Linq;
using Example.Gameplay.Levels;
using Example.Gameplay.Road;
using UnityEngine;

namespace Example.Gameplay.Traffic
{
    /// <summary>Pedestrian crossings with traffic lights. Builds them along the road and runs their colours.</summary>
    [DefaultExecutionOrder(-90)]
    public sealed class TrafficLights : MonoBehaviour
    {
        // The other direction stops on the far side of the crossing.
        private const float CrossingMeters = 5f;
        private const float PoleOffset = 4.6f;
        private const float PoleBeyondMeters = 4.6f;

        [SerializeField] private RoadTrack track;
        [SerializeField] private GameObject pole;
        [SerializeField] private GameObject crossing;

        [Header("Lamps")]
        [SerializeField] private Material red;
        [SerializeField] private Material yellow;
        [SerializeField] private Material green;
        [SerializeField] private Material redOff;
        [SerializeField] private Material yellowOff;
        [SerializeField] private Material greenOff;

        private sealed class Light
        {
            public readonly LightCycle Cycle = new();
            public float Distance;
            public Renderer[] Red;
            public Renderer[] Yellow;
            public Renderer[] Green;
            public LightColor Shown;
            public bool Awaited;
        }

        private Light[] _lights;
        private float[] distances;

        /// <summary>Call before the scene wakes up.</summary>
        public void Use(LevelLayout level) => distances = level.Lights.ToArray();

        public int Count => _lights.Length;

        /// <summary>How likely a light is to turn red for the player coming up to it.</summary>
        public float RedChance { get; set; } = 0.5f;

        private void Awake()
        {
            _lights = new Light[distances.Length];
            for (var i = 0; i < distances.Length; i++)
            {
                var distance = distances[i];
                var road = track.PoseAt(distance);
                Instantiate(crossing, road.position + Vector3.up * 0.02f, road.rotation, transform);

                var ours = Place(distance + PoleBeyondMeters, -PoleOffset, false);
                var theirs = Place(distance + CrossingMeters - PoleBeyondMeters, PoleOffset, true);
                _lights[i] = new Light
                {
                    Distance = distance,
                    Red = Lamps("LampRed"),
                    Yellow = Lamps("LampYellow"),
                    Green = Lamps("LampGreen")
                };
                Show(_lights[i], LightColor.Green);

                Renderer[] Lamps(string lamp) => new[] { Find(ours, lamp), Find(theirs, lamp) };
            }
        }

        private void FixedUpdate()
        {
            foreach (var light in _lights)
            {
                light.Cycle.Tick(Time.fixedDeltaTime, light.Awaited);
                if (light.Cycle.Color != light.Shown) Show(light, light.Cycle.Color);
            }
        }

        /// <summary>Where the driver's direction has to stop.</summary>
        public float StopLine(int index) => _lights[index].Distance;

        public LightColor Color(int index) => _lights[index].Cycle.Color;

        public void Trigger(int index) => _lights[index].Cycle.Trigger(RedChance >= 1f || Random.value < RedChance);

        /// <summary>Whether the player is still slowing down for this light, which keeps it red a little longer.</summary>
        public void Await(int index, bool awaited) => _lights[index].Awaited = awaited;

        /// <summary>The nearest stop line ahead of a vehicle's front that is not showing green.</summary>
        public bool TryGetStop(float front, bool forward, out float meters, out LightColor color)
        {
            meters = float.MaxValue;
            color = LightColor.Green;
            foreach (var light in _lights)
            {
                if (light.Cycle.Color == LightColor.Green) continue;
                var ahead = forward ? light.Distance - front : front - (light.Distance + CrossingMeters);
                if (ahead < -0.5f || ahead >= meters) continue;
                meters = ahead;
                color = light.Cycle.Color;
            }
            return color != LightColor.Green;
        }

        public bool NearCrossing(float distance, float meters)
        {
            foreach (var light in _lights)
                if (Mathf.Abs(light.Distance - distance) < meters) return true;
            return false;
        }

        private Transform Place(float distance, float offset, bool turned)
        {
            var pose = track.PoseAt(distance, offset);
            var rotation = turned ? pose.rotation * Quaternion.Euler(0f, 180f, 0f) : pose.rotation;
            return Instantiate(pole, pose.position, rotation, transform).transform;
        }

        private static Renderer Find(Transform root, string name)
        {
            foreach (var renderer in root.GetComponentsInChildren<Renderer>())
                if (renderer.name == name) return renderer;
            throw new MissingReferenceException($"The traffic light has no part named {name}.");
        }

        private void Show(Light light, LightColor color)
        {
            light.Shown = color;
            foreach (var lamp in light.Red) lamp.sharedMaterial = color == LightColor.Red ? red : redOff;
            foreach (var lamp in light.Yellow) lamp.sharedMaterial = color == LightColor.Yellow ? yellow : yellowOff;
            foreach (var lamp in light.Green) lamp.sharedMaterial = color == LightColor.Green ? green : greenOff;
        }
    }
}
