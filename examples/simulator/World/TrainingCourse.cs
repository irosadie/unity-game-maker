using System;
using UnityEngine;

namespace Example
{
    public enum Activity { Introduction, Basics, Parking, FreeDrive }
    public enum ParkingMode { Guided, Independent, Demonstration }

    public enum ParkingApproach { Straight, ReverseIn, ParallelLeft }

    [Serializable]
    public sealed class ParkingBay
    {
        public string title;
        public string instruction;
        public Transform target;
        public Transform start;
        public Vector2 size = new(2.65f, 5.25f);
        public bool reverse;
        public ParkingApproach approach;

        public bool Contains(Vector3 point, float margin)
        {
            Vector3 local = target.InverseTransformPoint(point);
            return Mathf.Abs(local.x) <= size.x * .5f - margin &&
                   Mathf.Abs(local.z) <= size.y * .5f - margin && Mathf.Abs(local.y) < 1.7f;
        }

        public bool Aligned(Vector3 facing)
        {
            Vector3 local = target.InverseTransformDirection(facing);
            float angle = Mathf.Abs(Mathf.Atan2(local.x, local.z) * Mathf.Rad2Deg);
            return reverse ? angle >= 175 : angle <= 5;
        }
    }

    public sealed class TrainingCourse : MonoBehaviour
    {
        public Transform intro;
        public Transform basics;
        public Transform basicsGate;
        public Transform[] freeStarts;
        public ParkingBay[] parking;
        public TrafficJunction junction;
        public TrafficAgent[] traffic;
        public GameObject[] pedestrians;
        public Transform physicsDry;
        public Transform physicsDirt;
        public Transform physicsHill;
        public static readonly string[] ZoneNames = { "City", "Village", "Main road", "Dirt road" };

        public static Pose At(Transform point) => new(point.position, point.rotation);

        public void SetStreetActive(bool enabled)
        {
            junction.gameObject.SetActive(enabled);
            foreach (TrafficAgent agent in traffic) agent.gameObject.SetActive(enabled);
            foreach (GameObject person in pedestrians) person.SetActive(enabled);
        }

        public int Zone(Vector3 p)
        {
            if (p.z < -98) return 2;
            if (p.z > 103 && p.x > RoadMap.DirtStart) return 3;
            if (p.x > 89 || p.z > 77) return 1;
            return 0;
        }

        public static int SpeedLimit(int zone) => zone == 0 ? 50 : zone == 2 ? 80 : 30;
    }
}
