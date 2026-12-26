using UnityEngine;

namespace Example
{
    public sealed class RoadSurface : MonoBehaviour
    {
        public Surface surface;

        public static float Grip(Surface surface) => surface switch
        {
            Surface.Concrete or Surface.Sidewalk => .94f,
            Surface.Dirt => .64f,
            Surface.Gravel => .59f,
            Surface.Grass => .55f,
            Surface.Mud => .43f,
            _ => 1
        };

        public static float RollingResistance(Surface surface) => surface switch
        {
            Surface.Dirt => .022f,
            Surface.Gravel => .028f,
            Surface.Grass => .042f,
            Surface.Mud => .049f,
            _ => .012f
        };
    }
}
