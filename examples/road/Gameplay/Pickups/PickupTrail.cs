using System;
using System.Collections.Generic;
using Example.Gameplay.Road;
using Example.Gameplay.Vehicle;
using System.Linq;
using Example.Gameplay.Levels;
using UnityEngine;

namespace Example.Gameplay.Pickups
{
    public enum PickupKind
    {
        Coin,
        Turbo,
        Fuel
    }

    /// <summary>Coins, turbo bottles and fuel cans along the road, laid out in lines that lead the player around obstacles.</summary>
    [DefaultExecutionOrder(-70)]
    public sealed class PickupTrail : MonoBehaviour
    {
        private const float VisibleMeters = 130f;
        private const float ReachMeters = 1.75f;
        private const float HoverHeight = 0.95f;

        private struct Item
        {
            public PickupKind Kind;
            public Transform Transform;
            public float Distance;
        }

        [SerializeField] private RoadTrack track;
        [SerializeField] private VehicleController player;
        [SerializeField] private GameObject coin;
        [SerializeField] private GameObject turbo;
        [SerializeField] private GameObject fuel;
        [SerializeField, Min(1)] private int coinsPerGroup = 6;

        private readonly List<Item> _items = new(); // Sorted by distance.
        private RoadCursor _cursor;

        private float[] turboDistances;
        private float[] fuelDistances;
        private float metersPerGroup;
        private int seed;

        public event Action<PickupKind> Collected;

        /// <summary>Call before the scene wakes up.</summary>
        public void Use(LevelLayout level)
        {
            turboDistances = level.Turbos.ToArray();
            fuelDistances = level.Fuel.ToArray();
            metersPerGroup = level.MetersPerCoinGroup;
            seed = level.PickupSeed;
        }

        private void Awake()
        {
            _cursor = new RoadCursor(track);
            var random = new System.Random(seed);
            for (var start = 45f; start < track.FinishDistance - 40f; start += metersPerGroup)
            {
                // Mostly the left lane; sometimes a line that swings to the other side and back.
                var swing = random.NextDouble() < 0.4 ? 1.6f + 1.2f * (float)random.NextDouble() : 0f;
                var lane = -2f + ((float)random.NextDouble() - 0.5f) * 1.2f;
                for (var i = 0; i < coinsPerGroup; i++)
                {
                    var bend = Mathf.Sin(Mathf.PI * i / Mathf.Max(1, coinsPerGroup - 1)) * swing;
                    Add(PickupKind.Coin, coin, start + i * 3.2f, lane + bend);
                }
            }
            foreach (var distance in turboDistances) Add(PickupKind.Turbo, turbo, distance, track.LaneOffset(true));
            foreach (var distance in fuelDistances) Add(PickupKind.Fuel, fuel, distance, track.LaneOffset(true));
            _items.Sort((a, b) => a.Distance.CompareTo(b.Distance));
        }

        private void Add(PickupKind kind, GameObject prefab, float distance, float offset)
        {
            var pose = track.PoseAt(distance, offset);
            var item = Instantiate(prefab, pose.position + Vector3.up * HoverHeight, pose.rotation, transform);
            item.SetActive(false);
            _items.Add(new Item { Kind = kind, Transform = item.transform, Distance = distance });
        }

        private void Update()
        {
            var spin = Quaternion.Euler(0f, Time.time * 140f, 0f);
            foreach (var item in _items)
                if (item.Transform.gameObject.activeSelf) item.Transform.rotation = spin;
        }

        // Every physics step, so that a fast truck on a slow phone does not jump over anything.
        private void FixedUpdate()
        {
            _cursor.Update(player.Body.position);
            for (var i = _items.Count - 1; i >= 0; i--)
            {
                var item = _items[i];
                var ahead = item.Distance - _cursor.Distance;
                var visible = ahead > -8f && ahead < VisibleMeters;
                if (item.Transform.gameObject.activeSelf != visible) item.Transform.gameObject.SetActive(visible);
                if (!visible) continue;

                var local = player.transform.InverseTransformPoint(item.Transform.position);
                if (Mathf.Abs(local.x) > ReachMeters || Mathf.Abs(local.z) > 2.6f || Mathf.Abs(local.y) > 3f) continue;
                Destroy(item.Transform.gameObject);
                _items.RemoveAt(i);
                Collected?.Invoke(item.Kind);
            }
        }
    }
}
