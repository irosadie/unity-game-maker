using UnityEngine;

namespace Acuan.Core
{
    /// <summary>Bentuk jalur. Sumbu Z selalu menuju tujuan, sehingga semua bisa dihitung dari (x, z).</summary>
    public interface IRouteSurface
    {
        float Length { get; }
        /// <summary>Panjang zona tenang di ujung, tempat pemain dipandu ke penerima.</summary>
        float FinishZone { get; }
        float CenterX(float z);
        /// <summary>Arah jalur, derajat. 0 = +Z.</summary>
        float TangentYaw(float z);
        float HalfWidth(float z);
        /// <summary>Tinggi air termasuk ombak besar.</summary>
        float WaterHeight(float z);
        float TerrainHeight(float x, float z);
        /// <summary>Permukaan yang dipijak: yang lebih tinggi antara air dan tanah.</summary>
        float SurfaceHeight(float x, float z);
        bool IsWater(float x, float z);
        /// <summary>Dorongan angin naik dalam m/dtk.</summary>
        float Updraft(Vector3 position);
    }
}
