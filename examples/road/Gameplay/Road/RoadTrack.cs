using System;
using System.Collections.Generic;
using Example.Gameplay.Levels;
using UnityEngine;

namespace Example.Gameplay.Road
{
    [Serializable]
    public struct RoadSection
    {
        public RoadSurface surface;
        [Min(5f)] public float length;
        [Tooltip("Positive turns right.")]
        public float turnDegrees;
    }

    /// <summary>A rise and fall of the land the road crosses, given by where the road meets it.</summary>
    [Serializable]
    public struct Hill
    {
        public float start;
        [Min(20f)] public float length;
        public float height;
    }

    /// <summary>
    /// Builds a road from a list of sections. Positions on it are a distance along and an offset to the right.
    /// Hills lift the whole land, road and all: their height depends only on how far north a point is, so that
    /// everything that is built flat can be raised afterwards and still fits together.
    /// </summary>
    [DefaultExecutionOrder(-100)]
    public sealed class RoadTrack : MonoBehaviour
    {
        internal const float Step = 0.4f;

        private const float SharpDegrees = 40f;
        private const float SignBeforeMeters = 18f;

        // How hard a driver is comfortable being pushed sideways, and how hard they brake for a bend.
        private const float BendPull = 3.2f;
        private const float BendBraking = 2f;
        private const float BendSampleMeters = 8f;
        private const float StraightKmh = 200f;

        [SerializeField, Min(4f)] private float width = 8f;
        [Tooltip("Road left after the finish, so the player can overshoot.")]
        [SerializeField, Min(0f)] private float runOff = 30f;

        private readonly List<Pose> _path = new();
        private readonly List<float> _bends = new();
        private readonly List<Vector3> _hills = new(); // From z, to z, height.
        private IReadOnlyList<Hill> _layoutHills;
        private IReadOnlyList<RoadSection> _sections;
        private int _seed;

        public float Width => width;
        public float FinishDistance => Length - runOff;
        public float Length => (_path.Count - 1) * Step;

        /// <summary>Center of the lane for this direction. Indonesia drives on the left.</summary>
        public float LaneOffset(bool forward) => forward ? -width / 4f : width / 4f;

        /// <summary>Where a warning sign belongs before each sharp bend.</summary>
        public IReadOnlyList<float> Bends => _bends;

        /// <summary>Call before the scene wakes up.</summary>
        public void Use(LevelLayout level)
        {
            _sections = level.Road;
            _seed = level.RoadSeed;
            _layoutHills = level.Hills;
        }

        private void Awake()
        {
            if (_sections == null) throw new InvalidOperationException("RoadTrack needs a level layout before Awake.");
            BuildRoad(new System.Random(_seed));
        }

        public Pose PoseAt(float distance, float offset = 0f)
        {
            var flat = FlatPoseAt(distance, offset);
            if (_hills.Count == 0) return flat;
            var slope = SlopeAt(flat.position.z);
            var forward = flat.rotation * Vector3.forward;
            var tilted = Quaternion.LookRotation(forward + Vector3.up * (slope * forward.z), new Vector3(0f, 1f, -slope));
            return new Pose(Lift(flat.position), tilted);
        }

        /// <summary>The same place before the hills, for things that are built flat and lifted afterwards.</summary>
        public Pose FlatPoseAt(float distance, float offset = 0f)
        {
            var exact = Mathf.Clamp(distance / Step, 0f, _path.Count - 1);
            var index = Mathf.Min((int)exact, _path.Count - 2);
            Pose a = _path[index], b = _path[index + 1];
            var rotation = Quaternion.Slerp(a.rotation, b.rotation, exact - index);
            return new Pose(Vector3.Lerp(a.position, b.position, exact - index) + rotation * (Vector3.right * offset), rotation);
        }

        /// <summary>How high the hills raise the land at a point.</summary>
        public float HeightAt(Vector3 position)
        {
            var height = 0f;
            foreach (var hill in _hills)
            {
                if (position.z <= hill.x || position.z >= hill.y) continue;
                var wave = Mathf.Sin(Mathf.PI * (position.z - hill.x) / (hill.y - hill.x));
                height += hill.z * wave * wave;
            }
            return height;
        }

        public Vector3 Lift(Vector3 position) => new(position.x, position.y + HeightAt(position), position.z);

        private float SlopeAt(float z) => (HeightAt(new Vector3(0f, 0f, z + 1f)) - HeightAt(new Vector3(0f, 0f, z - 1f))) / 2f;

        /// <summary>The speed from which the bends within reach can still be taken comfortably.</summary>
        public float SafeKmh(float distance, float lookMeters = 60f)
        {
            var safe = StraightKmh;
            for (var ahead = 0f; ahead <= lookMeters; ahead += BendSampleMeters / 2f)
            {
                var turned = Vector3.Angle(FlatPoseAt(distance + ahead).rotation * Vector3.forward, FlatPoseAt(distance + ahead + BendSampleMeters).rotation * Vector3.forward);
                if (turned < 1f) continue;
                var inBend = BendPull * BendSampleMeters / (turned * Mathf.Deg2Rad); // Speed squared.
                safe = Mathf.Min(safe, Mathf.Sqrt(inBend + 2f * BendBraking * Mathf.Max(0f, ahead - 4f)) * 3.6f);
            }
            return safe;
        }

        public RoadSurface SurfaceAt(float distance)
        {
            foreach (var section in _sections)
            {
                if (distance < section.length) return section.surface;
                distance -= section.length;
            }
            return _sections[^1].surface;
        }

        internal int PointCount => _path.Count;
        internal Pose Point(int index) => _path[index];

        private void BuildRoad(System.Random random)
        {
            var pose = new Pose(transform.position, transform.rotation);
            _path.Add(pose);
            var built = new List<(RoadSurface surface, int first, int steps)>();
            var previousTurn = 0f;
            foreach (var section in _sections)
            {
                var first = _path.Count - 1;
                // A bend that only continues the one before it already has its sign.
                if (Mathf.Abs(section.turnDegrees) >= SharpDegrees && Mathf.Abs(previousTurn) < SharpDegrees)
                    _bends.Add(Mathf.Max(5f, first * Step - SignBeforeMeters));
                previousTurn = section.turnDegrees;
                var steps = Mathf.RoundToInt(section.length / Step);
                var turn = Quaternion.Euler(0f, section.turnDegrees / steps, 0f);
                for (var i = 0; i < steps; i++)
                {
                    pose.rotation *= turn;
                    pose.position += pose.forward * Step;
                    _path.Add(pose);
                }
                built.Add((section.surface, first, steps));
            }

            RaiseHills();
            foreach (var (surface, first, steps) in built)
                CreateSection(surface, _path.GetRange(first, steps + 1).ToArray(), first * Step, random);
        }

        // A hill is given by the stretch of road on it; the land rises between where that begins and ends.
        private void RaiseHills()
        {
            _hills.Clear();
            if (_layoutHills == null) return;
            foreach (var hill in _layoutHills)
            {
                var from = FlatPoseAt(hill.start).position.z;
                var to = FlatPoseAt(hill.start + hill.length).position.z;
                if (to - from > 1f) _hills.Add(new Vector3(from, to, hill.height));
            }
        }

        private void CreateSection(RoadSurface surface, Pose[] path, float startDistance, System.Random random)
        {
            var mesh = RoadSectionMesh.Build(path, Step, width, startDistance, surface, random);
            if (_hills.Count > 0)
            {
                var vertices = mesh.vertices;
                for (var i = 0; i < vertices.Length; i++) vertices[i] = Lift(vertices[i]);
                mesh.vertices = vertices;
                mesh.RecalculateNormals();
                mesh.RecalculateBounds();
            }
            var section = new GameObject(surface.name, typeof(MeshFilter), typeof(MeshRenderer), typeof(MeshCollider), typeof(RoadSurfaceArea));
            section.transform.SetParent(transform, true);
            section.GetComponent<MeshFilter>().sharedMesh = mesh;
            section.GetComponent<MeshRenderer>().sharedMaterial = surface.Material;
            section.GetComponent<MeshCollider>().sharedMesh = mesh;
            section.GetComponent<RoadSurfaceArea>().Surface = surface;
        }
    }
}
