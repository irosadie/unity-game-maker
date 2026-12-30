using Example.Domain.Localization;
using System.Collections.Generic;
using System.Linq;

namespace Example.Domain.Progress
{
    public enum GarageSlot
    {
        Paint,
        Horn,
        Driver,
        Upgrade,
        Letter
    }

    /// <summary>Something coins can buy.</summary>
    public sealed class GarageItem
    {
        public GarageItem(string id, GarageSlot slot, int price)
        {
            Id = id;
            Slot = slot;
            Price = price;
        }

        /// <summary>Saved, so it must not change.</summary>
        public string Id { get; }
        public GarageSlot Slot { get; }
        public string Name => Loc.T($"item.{Id}.name");
        public string Description => Loc.T($"item.{Id}.text");

        /// <summary>Zero for what everybody starts with.</summary>
        public int Price { get; }
    }

    /// <summary>What is for sale.</summary>
    public static class GarageCatalog
    {
        public const string WhitePaint = "paint.white";
        public const string RedPaint = "paint.red";
        public const string BluePaint = "paint.blue";
        public const string GreenPaint = "paint.green";
        public const string YellowPaint = "paint.yellow";
        public const string StandardHorn = "horn.standard";
        public const string MusicalHorn = "horn.musical";
        public const string ShipHorn = "horn.ship";
        public const string SeniorDriver = "driver.senior";
        public const string JuniorDriver = "driver.junior";
        public const string BigTank = "upgrade.tank";
        public const string LongTurbo = "upgrade.turbo";
        public const string Bumper = "upgrade.bumper";
        public const string RainTyres = "upgrade.tyres";
        public const string Letter = "letter.emergency";

        public const int LetterUses = 3;
        public const int MostLetters = 9;

        public static IReadOnlyList<GarageItem> Items { get; } = new[]
        {
            new GarageItem(WhitePaint, GarageSlot.Paint, 0),
            new GarageItem(RedPaint, GarageSlot.Paint, 300),
            new GarageItem(BluePaint, GarageSlot.Paint, 300),
            new GarageItem(GreenPaint, GarageSlot.Paint, 300),
            new GarageItem(YellowPaint, GarageSlot.Paint, 300),
            new GarageItem(StandardHorn, GarageSlot.Horn, 0),
            new GarageItem(MusicalHorn, GarageSlot.Horn, 500),
            new GarageItem(ShipHorn, GarageSlot.Horn, 400),
            new GarageItem(SeniorDriver, GarageSlot.Driver, 0),
            new GarageItem(JuniorDriver, GarageSlot.Driver, 700),
            new GarageItem(BigTank, GarageSlot.Upgrade, 800),
            new GarageItem(LongTurbo, GarageSlot.Upgrade, 1200),
            new GarageItem(Bumper, GarageSlot.Upgrade, 1500),
            new GarageItem(RainTyres, GarageSlot.Upgrade, 1500),
            new GarageItem(Letter, GarageSlot.Letter, 400)
        };

        public static GarageItem Find(string id) => Items.FirstOrDefault(item => item.Id == id);

        /// <summary>What is in use when the player has not chosen: the free one.</summary>
        public static string Default(GarageSlot slot) => Items.FirstOrDefault(item => item.Slot == slot && item.Price == 0)?.Id;
    }
}
