using UnityEngine;

namespace Example.Gameplay.Road
{
    /// <summary>Tells a wheel which surface the collider it touches is made of.</summary>
    public sealed class RoadSurfaceArea : MonoBehaviour
    {
        [SerializeField] private RoadSurface surface;

        public RoadSurface Surface
        {
            get => surface;
            set => surface = value;
        }
    }
}
