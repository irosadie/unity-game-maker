using System;

namespace Example.Domain.Delivery
{
    /// <summary>Immutable description of one delivery. Times are minutes since midnight.</summary>
    public sealed class DeliveryMission
    {
        /// <summary>Food must be eaten within four hours of being cooked.</summary>
        public const int SafeMinutesAfterCooking = 240;

        public DeliveryMission(string id, int trayCount, int cookedAt, int departAt, int targetAt,
            VehicleKind vehicle = VehicleKind.OpenPickup, string place = "Sukamaju", string school = "Sukamaju Elementary School 1")
        {
            if (string.IsNullOrWhiteSpace(id)) throw new ArgumentException("Mission id is required.", nameof(id));
            if (trayCount <= 0) throw new ArgumentOutOfRangeException(nameof(trayCount));
            if (departAt < cookedAt) throw new ArgumentException("Cannot depart before the food is cooked.", nameof(departAt));
            if (targetAt <= departAt) throw new ArgumentException("Target must be after departure.", nameof(targetAt));
            if (targetAt > cookedAt + SafeMinutesAfterCooking)
                throw new ArgumentException("Target must be within the food safety limit.", nameof(targetAt));

            Id = id;
            Place = string.IsNullOrWhiteSpace(place) ? "Sukamaju" : place;
            School = string.IsNullOrWhiteSpace(school) ? "Sukamaju Elementary School 1" : school;
            Vehicle = vehicle;
            TrayCount = trayCount;
            DepartAt = departAt;
            TargetAt = targetAt;
            SafeUntil = cookedAt + SafeMinutesAfterCooking;
        }

        public string Id { get; }

        /// <summary>The name of the level's map, as the player sees it.</summary>
        public string Place { get; }

        public string School { get; }
        public VehicleKind Vehicle { get; }
        public int TrayCount { get; }
        public int DepartAt { get; }
        public int TargetAt { get; }
        public int SafeUntil { get; }
    }
}
