using UnityEngine;

namespace Example.Core
{
    /// <summary>Path shape. The Z axis always points to the destination, so everything can be computed from (x, z).</summary>
    public interface IRouteSurface
    {
        float Length { get; }
        /// <summary>Length of the calm zone at the end, where the player is guided to the receiver.</summary>
        float FinishZone { get; }
        float CenterX(float z);
        /// <summary>Path direction, degrees. 0 = +Z.</summary>
        float TangentYaw(float z);
        float HalfWidth(float z);
        /// <summary>Water height including big waves.</summary>
        float WaterHeight(float z);
        float TerrainHeight(float x, float z);
        /// <summary>The surface to stand on: the higher of water and ground.</summary>
        float SurfaceHeight(float x, float z);
        bool IsWater(float x, float z);
        /// <summary>Updraft push in m/s.</summary>
        float Updraft(Vector3 position);
    }
}
