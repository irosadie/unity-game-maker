using Example.Domain.Delivery;
using UnityEngine;

namespace Example.Data.Missions
{
    /// <summary>Designer-editable mission. Converted to a domain object before use.</summary>
    [CreateAssetMenu(menuName = "Example/Mission", fileName = "Mission")]
    public sealed class MissionDefinition : ScriptableObject
    {
        [Tooltip("Used in save files. Never change it after release.")]
        [SerializeField] private string id = "map01_mission01";
        [SerializeField, Min(1)] private int trayCount = 60;
        [SerializeField] private VehicleKind vehicle;
        [Tooltip("The name of the map, as the player sees it.")]
        [SerializeField] private string place = "Sukamaju";
        [SerializeField] private string school = "Sukamaju Elementary School 1";

        [Header("Minutes since midnight (06:00 = 360)")]
        [SerializeField] private int cookedAt = 360;
        [SerializeField] private int departAt = 420;
        [SerializeField] private int targetAt = 510;

        public DeliveryMission ToDomain() => new(id, trayCount, cookedAt, departAt, targetAt, vehicle, place, school);
    }
}
