using System;

namespace Example.Domain.Delivery
{
    /// <summary>Immutable description of one delivery. Times are minutes since midnight.</summary>
    public sealed class DeliveryMission
    {
        /// <summary>The cargo must arrive within four hours of being packed.</summary>
        public const int SafeMinutesAfterCooking = 240;

        public DeliveryMission(string id, int parcelCount, int packedAt, int departAt, int targetAt,
            VehicleKind vehicle = VehicleKind.OpenPickup, string place = "Riverside", string depot = "Riverside Depot 1")
        {
            if (string.IsNullOrWhiteSpace(id)) throw new ArgumentException("Mission id is required.", nameof(id));
            if (parcelCount <= 0) throw new ArgumentOutOfRangeException(nameof(parcelCount));
            if (departAt < packedAt) throw new ArgumentException("Cannot depart before the cargo is packed.", nameof(departAt));
            if (targetAt <= departAt) throw new ArgumentException("Target must be after departure.", nameof(targetAt));
            if (targetAt > packedAt + SafeMinutesAfterCooking)
                throw new ArgumentException("Target must be within the cargo safety limit.", nameof(targetAt));

            Id = id;
            Place = string.IsNullOrWhiteSpace(place) ? "Riverside" : place;
            Depot = string.IsNullOrWhiteSpace(depot) ? "Riverside Depot 1" : depot;
            Vehicle = vehicle;
            ParcelCount = parcelCount;
            DepartAt = departAt;
            TargetAt = targetAt;
            SafeUntil = packedAt + SafeMinutesAfterCooking;
        }

        public string Id { get; }

        /// <summary>The name of the level's map, as the player sees it.</summary>
        public string Place { get; }

        public string Depot { get; }
        public VehicleKind Vehicle { get; }
        public int ParcelCount { get; }
        public int DepartAt { get; }
        public int TargetAt { get; }
        public int SafeUntil { get; }
    }
}
