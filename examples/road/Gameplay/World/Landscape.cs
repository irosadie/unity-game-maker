using System.Collections.Generic;
using System.Linq;
using Example.Gameplay.Levels;
using Example.Gameplay.Road;
using UnityEngine;

namespace Example.Gameplay.World
{
    /// <summary>Builds everything around the road: land, rice fields, villages, gardens and power lines.</summary>
    [DefaultExecutionOrder(-80)]
    public sealed class Landscape : MonoBehaviour
    {
        private const float Margin = 170f;
        private const float VergeOuterMeters = 8.2f;
        private const float VergeInnerMeters = 5.3f;

        [SerializeField] private RoadTrack track;
        [Tooltip("The village gate stands this far before the school.")]
        [SerializeField] private float gateBeforeSchool = 95f;

        [Header("Ground")]
        [SerializeField] private Material ground;
        [SerializeField] private RoadSurface groundSurface;
        [SerializeField] private Material riceGreen;
        [SerializeField] private Material riceRipe;
        [SerializeField] private Material foliage;
        [SerializeField] private Material wire;

        [Header("Landmarks")]
        [SerializeField] private GameObject kitchen;
        [SerializeField] private GameObject school;
        [SerializeField] private GameObject mosque;
        [SerializeField] private GameObject gate;

        [Header("Repeated")]
        [SerializeField] private GameObject[] houses;
        [SerializeField] private GameObject[] fences;
        [SerializeField] private GameObject[] palms;
        [SerializeField] private GameObject[] gardenTrees;
        [SerializeField] private GameObject[] shadeTrees;
        [SerializeField] private GameObject[] bushes;
        [SerializeField] private GameObject powerPole;
        [SerializeField] private GameObject schoolSign;
        [SerializeField] private GameObject curveSign;
        [SerializeField] private GameObject marker;

        private readonly List<Vector3> _occupied = new(); // x, z and radius.
        private int seed;
        private Stretch[] villages;
        private Stretch[] gardens;
        private float mosqueDistance;
        private float houseDensity = 1f;
        private System.Random _random;
        private RoadField _field;
        private LandUse _use;
        private Terrain _terrain;

        /// <summary>Call before the scene wakes up.</summary>
        public void Use(LevelLayout level)
        {
            seed = level.ScenerySeed;
            villages = level.Villages.ToArray();
            gardens = level.Gardens.ToArray();
            mosqueDistance = level.Mosque;
            houseDensity = level.HouseDensity;
        }

        private void Awake()
        {
            _random = new System.Random(seed);
            _field = new RoadField(track, Margin);
            _use = new LandUse(_field, villages, gardens);
            _terrain = new Terrain(_field, _use);

            _terrain.Build(Group("Ground"), ground, groundSurface, track.Lift);
            new RiceFields(track, _field, _use, ground, riceGreen, riceRipe).Build(Group("Rice fields"), _random);
            PlaceLandmarks(Group("Landmarks"));
            BuildVillages(Group("Villages"));
            BuildPowerLine(Group("Power line"));
            PlantTrees(Group("Trees"));
            GrowVerges(Group("Verges"));
        }

        private Transform Group(string title)
        {
            var group = new GameObject(title).transform;
            group.SetParent(transform, false);
            return group;
        }

        // ---- Buildings ---------------------------------------------------------------------

        private void PlaceLandmarks(Transform parent)
        {
            PlaceBuilding(kitchen, 15f, -1f, 6.4f, 13f, parent);
            PlaceBuilding(school, track.FinishDistance, 1f, 6.2f, 18f, parent);
            if (mosqueDistance >= 0f) PlaceBuilding(mosque, mosqueDistance, 1f, 9.5f, 9f, parent);

            Place(gate, track.FlatPoseAt(track.FinishDistance - gateBeforeSchool), 0f, 0f, parent);
            Place(schoolSign, track.FlatPoseAt(track.FinishDistance - 75f), -5.4f, 0f, parent);
            foreach (var distance in track.Bends) Place(curveSign, track.FlatPoseAt(distance), -5.5f, 0f, parent);
            for (var distance = 100f; distance < track.FinishDistance - 20f; distance += 100f) Place(marker, track.FlatPoseAt(distance), 5.3f, 90f, parent);
        }

        /// <summary>Fronts face the road. side: -1 left, 1 right.</summary>
        private void PlaceBuilding(GameObject prefab, float distance, float side, float setback, float radius, Transform parent, float yaw = 0f)
        {
            var pose = track.FlatPoseAt(distance);
            Place(prefab, pose, side * setback, side * 90f + yaw, parent);
            var center = pose.position + pose.right * (side * (setback + radius * 0.7f));
            _occupied.Add(new Vector3(center.x, center.z, radius));
        }

        private GameObject Place(GameObject prefab, Pose road, float offset, float yaw, Transform parent) =>
            Instantiate(prefab, track.Lift(road.position + road.right * offset), road.rotation * Quaternion.Euler(0f, yaw, 0f), parent);

        private void BuildVillages(Transform parent)
        {
            var next = 0;
            foreach (var village in villages)
            foreach (var side in new[] { -1f, 1f })
                for (var distance = village.from + Range(2f, 8f); distance < Mathf.Min(village.to, track.Length - 6f); distance += Range(14.5f, 19f) / houseDensity)
                {
                    var setback = Range(10.5f, 14.5f);
                    var center = track.FlatPoseAt(distance, side * (setback + 5f)).position;
                    if (IsOccupied(center, 6.5f) || _field.Distance(center.x, center.z) < setback + 3f) continue;
                    PlaceBuilding(houses[next++ % houses.Length], distance, side, setback, 7.5f, parent, Range(-4f, 4f));
                    if (_random.NextDouble() < 0.75) BuildFence(distance, side, setback - 2.2f, parent);
                }
        }

        private void BuildFence(float distance, float side, float setback, Transform parent)
        {
            var fence = fences[_random.Next(fences.Length)];
            // Leaves an opening in the middle for the front path.
            foreach (var shift in new[] { -5.4f, -2.7f, 2.7f, 5.4f })
                Place(fence, track.FlatPoseAt(distance + shift), side * setback, 90f, parent);
        }

        private void BuildPowerLine(Transform parent)
        {
            const float spacing = 34f;
            const float offset = -6.6f;
            var arms = new[] { new Vector3(-0.92f, 8.6f, 0f), new Vector3(0f, 9.1f, 0f), new Vector3(0.92f, 8.6f, 0f) };
            Pose? previous = null;
            for (var distance = 34f; distance < track.FinishDistance; distance += spacing)
            {
                var pose = track.FlatPoseAt(distance, offset);
                Instantiate(powerPole, track.Lift(pose.position), pose.rotation, parent);
                if (previous is { } from)
                {
                    var wires = new MeshBuffer();
                    foreach (var arm in arms) AddWire(wires, from.position + from.rotation * arm, pose.position + pose.rotation * arm);
                    wires.Create("Wires", parent, wire, shadows: false, lift: track.Lift);
                }
                previous = pose;
            }
        }

        private static void AddWire(MeshBuffer buffer, Vector3 a, Vector3 b)
        {
            const int pieces = 10;
            const float sag = 0.9f;
            var color = new Color(0.02f, 0.02f, 0.02f, 0f);
            var last = -1;
            for (var i = 0; i <= pieces; i++)
            {
                var t = i / (float)pieces;
                var p = Vector3.Lerp(a, b, t) + Vector3.down * (sag * 4f * t * (1f - t));
                var v = buffer.Vertex(p, Vector3.up, color);
                buffer.Vertex(p + Vector3.up * 0.028f, Vector3.up, color);
                if (last >= 0) buffer.Quad(last, last + 1, v + 1, v);
                last = v;
            }
        }

        // ---- Plants ------------------------------------------------------------------------

        private void PlantTrees(Transform parent)
        {
            // Shade trees close to the road, so their shadows fall across it.
            for (var distance = 60f; distance < track.FinishDistance - 45f; distance += Range(24f, 46f))
            {
                var side = _random.Next(2) == 0 ? -1f : 1f;
                var p = track.FlatPoseAt(distance, side * Range(8.6f, 11f)).position;
                var inGarden = _use.Garden(p.x, p.z) > 0.5f;
                Plant(inGarden || _random.NextDouble() < 0.55 ? shadeTrees : palms, p, 2.2f, parent, 8f);
            }

            // Then scattered over the map: gardens dense, villages mixed, rice fields almost none.
            var area = _field.Area;
            const float cell = 7.5f;
            for (var z = area.yMin; z < area.yMax; z += cell)
            for (var x = area.xMin; x < area.xMax; x += cell)
            {
                var p = new Vector3(x + Range(0f, cell), 0f, z + Range(0f, cell));
                var distance = _field.Distance(p.x, p.z);
                if (distance < 11f) continue;
                if (distance >= RoadField.Far - 1f)
                {
                    // A belt of trees closes the view behind the fields.
                    if (_random.NextDouble() < 0.13) Plant(_random.NextDouble() < 0.35 ? palms : shadeTrees, p, 0f, parent, 0f);
                    continue;
                }

                float garden = _use.Garden(p.x, p.z), village = _use.Village(p.x, p.z);
                var roll = _random.NextDouble();
                if (roll < garden * 0.42f) Plant(Pick(palms, gardenTrees, shadeTrees), p, 1.5f, parent, 3.2f);
                else if (roll < village * 0.36f) Plant(Pick(palms, gardenTrees, gardenTrees), p, 2.2f, parent, 3.5f);
                else if (roll < 0.012f) Plant(palms, p, 1f, parent, 2f);
                else if (roll > 1f - Mathf.Max(garden * 0.5f, village * 0.3f)) Plant(bushes, p, 0.8f, parent, 0.8f);
            }
        }

        private GameObject[] Pick(params GameObject[][] sets) => sets[_random.Next(sets.Length)];

        private void Plant(GameObject[] kinds, Vector3 position, float clearance, Transform parent, float keepOut)
        {
            if (IsOccupied(position, clearance) || _field.Distance(position.x, position.z) < 7.8f) return;
            position.y = _terrain.Height(position.x, position.z) - 0.05f;
            var tree = Instantiate(kinds[_random.Next(kinds.Length)], track.Lift(position), Quaternion.Euler(0f, Range(0f, 360f), 0f), parent);
            tree.transform.localScale = Vector3.one * Range(0.82f, 1.2f);
            if (keepOut > 0f) _occupied.Add(new Vector3(position.x, position.z, keepOut * 0.5f));
        }

        private void GrowVerges(Transform parent)
        {
            const float chunk = 26f;
            for (var start = 0f; start < track.Length; start += chunk)
            {
                var buffer = new MeshBuffer();
                for (var i = 0; i < 950; i++)
                {
                    var side = _random.Next(2) == 0 ? -1f : 1f;
                    var offset = Mathf.Lerp(VergeInnerMeters, VergeOuterMeters, Mathf.Pow((float)_random.NextDouble(), 0.75f));
                    var p = track.FlatPoseAt(start + Range(0f, chunk), side * offset).position;
                    var village = _use.Village(p.x, p.z);
                    var bare = Mathf.PerlinNoise(p.x * 0.12f + 90f, p.z * 0.12f + 40f);
                    if (_random.NextDouble() < village * 0.75f || _random.NextDouble() < bare - 0.35f || IsOccupied(p, 0f)) continue;
                    AddTuft(buffer, p, offset);
                }
                if (buffer.IsEmpty) continue;
                MeshBuffer.CullBeyond(buffer.Create("Verge", parent, foliage, shadows: false, lift: track.Lift), 105f);
            }
        }

        private void AddTuft(MeshBuffer buffer, Vector3 position, float offset)
        {
            // Atlas: row 1 has four grasses, row 2 has fern, flowers, broad leaves and a shrub.
            var special = _random.NextDouble() < 0.035;
            var uv = new Rect(_random.Next(special ? 3 : 4) * 0.25f + 0.004f, special ? 0.504f : 0.254f, 0.242f, 0.242f);
            var tall = Mathf.InverseLerp(VergeInnerMeters, VergeOuterMeters - 0.6f, offset);
            var height = (special ? 0.65f : Mathf.Lerp(0.13f, 0.46f, tall)) * Range(0.75f, 1.25f);
            var tone = Range(0.78f, 1.08f);
            var top = new Color(tone, tone, tone * 0.9f);
            position.y = _terrain.Height(position.x, position.z) - 0.02f;
            var yaw = Range(0f, 180f);
            for (var k = 0; k < 2; k++)
                buffer.Card(position, Quaternion.Euler(0f, yaw + k * 85f, 0f) * Vector3.right * (height * 0.62f), height, uv, top * 0.68f, top, 0.18f);
        }

        // ---- Helpers -----------------------------------------------------------------------

        private float Range(float min, float max) => Mathf.Lerp(min, max, (float)_random.NextDouble());

        private bool IsOccupied(Vector3 position, float clearance)
        {
            foreach (var o in _occupied)
            {
                float dx = o.x - position.x, dz = o.y - position.z, reach = o.z + clearance;
                if (dx * dx + dz * dz < reach * reach) return true;
            }
            return false;
        }
    }
}
