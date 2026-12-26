using System.Collections.Generic;
using UnityEngine;

namespace Example
{
    /// Centre lines of the drivable network. Shared by the scene builder, traffic, lane checks and route guidance.
    public static class RoadMap
    {
        public readonly struct Road
        {
            public readonly bool EastWest;
            public readonly float Center, From, To, HalfWidth;

            public Road(bool eastWest, float center, float from, float to, float halfWidth)
            {
                EastWest = eastWest;
                Center = center;
                From = from;
                To = to;
                HalfWidth = halfWidth;
            }
        }

        public const float EdgeX = 128, EdgeZ = 112, DirtStart = 28;
        public static readonly Road[] Roads =
        {
            new(false, 0, -EdgeZ, EdgeZ, 5.4f), new(true, 0, -EdgeX, EdgeX, 5.4f),
            new(false, -EdgeX, -EdgeZ, EdgeZ, 4.17f), new(false, EdgeX, -EdgeZ, EdgeZ, 3.7f),
            new(true, -EdgeZ, -EdgeX, EdgeX, 5.9f), new(true, EdgeZ, -EdgeX, DirtStart, 4), new(true, EdgeZ, DirtStart, EdgeX, 4.2f)
        };
        public static readonly Vector3[] Junctions =
        {
            Vector3.zero, new(0, 0, EdgeZ), new(0, 0, -EdgeZ), new(EdgeX, 0, 0), new(-EdgeX, 0, 0),
            new(EdgeX, 0, EdgeZ), new(EdgeX, 0, -EdgeZ), new(-EdgeX, 0, EdgeZ), new(-EdgeX, 0, -EdgeZ)
        };

        /// Metres to the right of the centre line as seen by a driver facing along the road.
        /// False near junctions, off the road, or when the car is not pointing along it.
        public static bool TryLane(Vector3 position, Vector3 heading, out float right)
        {
            right = 0;
            foreach (Vector3 junction in Junctions)
                if ((Flat(position) - Flat(junction)).sqrMagnitude < 15 * 15) return false;
            foreach (Road road in Roads)
            {
                float along = road.EastWest ? position.x : position.z;
                float across = (road.EastWest ? position.z : position.x) - road.Center;
                if (along < road.From || along > road.To || Mathf.Abs(across) > road.HalfWidth) continue;
                float facing = road.EastWest ? heading.x : heading.z;
                if (Mathf.Abs(facing) < .86f) return false;
                right = road.EastWest ? -across * Mathf.Sign(facing) : across * Mathf.Sign(facing);
                return true;
            }
            return false;
        }

        public static bool InsideMap(Vector3 position) =>
            Mathf.Abs(position.x) < 164 && Mathf.Abs(position.z) < 146 && position.y > -3;

        /// Nearest pose in the correct (left) lane, used to put a lost car back on the road.
        public static Pose NearestLane(Vector3 position, Vector3 heading)
        {
            float best = float.MaxValue;
            Pose pose = default;
            foreach (Road road in Roads)
            {
                float along = Mathf.Clamp(road.EastWest ? position.x : position.z, road.From + 18, road.To - 18);
                Vector3 center = road.EastWest ? new Vector3(along, 0, road.Center) : new Vector3(road.Center, 0, along);
                float distance = (center - position).sqrMagnitude;
                if (distance >= best) continue;
                best = distance;
                Vector3 axis = road.EastWest ? Vector3.right : Vector3.forward;
                if (Vector3.Dot(axis, heading) < 0) axis = -axis;
                Vector3 left = Vector3.Cross(axis, Vector3.up);
                pose = new Pose(center + left * (road.HalfWidth * .5f) + Vector3.up * .04f, Quaternion.LookRotation(axis));
            }
            return pose;
        }

        /// Replaces the corners of a polyline with arcs so cars follow a line they can really steer.
        public static List<Vector3> Rounded(IReadOnlyList<Vector3> corners, bool closed, float radius)
        {
            var points = new List<Vector3>();
            for (int i = 0; i < corners.Count; i++)
            {
                if (!closed && (i == 0 || i == corners.Count - 1))
                {
                    points.Add(corners[i]);
                    continue;
                }
                Vector3 corner = corners[i];
                Vector3 into = (corner - corners[(i + corners.Count - 1) % corners.Count]).normalized;
                Vector3 away = (corners[(i + 1) % corners.Count] - corner).normalized;
                float bend = Vector3.Angle(into, away) * Mathf.Deg2Rad;
                if (bend < .05f)
                {
                    points.Add(corner);
                    continue;
                }
                float cut = radius * Mathf.Tan(bend / 2);
                Vector3 from = corner - into * cut, to = corner + away * cut;
                for (int k = 0; k <= 8; k++)
                {
                    float t = k / 8f;
                    points.Add(Vector3.Lerp(Vector3.Lerp(from, corner, t), Vector3.Lerp(corner, to, t), t));
                }
            }
            return points;
        }

        static Vector2 Flat(Vector3 p) => new(p.x, p.z);
    }
}
