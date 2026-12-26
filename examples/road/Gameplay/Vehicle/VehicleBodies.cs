using UnityEngine;

namespace Example.Gameplay.Vehicle
{
    /// <summary>The bodies that can sit on the chassis: the open pickup, or the closed box.</summary>
    public sealed class VehicleBodies : MonoBehaviour
    {
        [SerializeField] private GameObject[] openParts;
        [SerializeField] private GameObject[] boxParts;
        [SerializeField] private BoxCollider hull;
        [SerializeField] private Vector3 boxHullCenter = new(0f, 1.44f, 0f);
        [SerializeField] private Vector3 boxHullSize = new(1.8f, 1.73f, 4.2f);

        public bool Boxed { get; private set; }

        /// <summary>Call before the drive; the chassis, wheels and handling stay the same.</summary>
        public void Show(bool boxed)
        {
            Boxed = boxed;
            foreach (var part in openParts) part.SetActive(!boxed);
            foreach (var part in boxParts) part.SetActive(boxed);
            if (!boxed) return;
            hull.center = boxHullCenter;
            hull.size = boxHullSize;
        }
    }
}
