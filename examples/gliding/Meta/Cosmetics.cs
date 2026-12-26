using System.Collections.Generic;
using Example.Core;

namespace Example.Meta
{
    public enum Slot { Fur, Board, Canopy, Hat, Trail }

    public sealed class CosmeticItem
    {
        public Slot slot;
        public string id, nameId, nameEn;
        /// <summary>Exactly one of the three conditions is set. All zero = owned from the start.</summary>
        public int fish, paws, kittens;
        public string Key => Cosmetics.Key(slot, id);
        public string Name => L.Pick(nameId, nameEn);
        public bool Free => fish == 0 && paws == 0 && kittens == 0;
    }

    public static class Cosmetics
    {
        public static readonly CosmeticItem[] All =
        {
            I(Slot.Fur, "orange", "Oranye", "Orange"), I(Slot.Fur, "grey", "Abu Lembut", "Soft Grey", fish: 150),
            I(Slot.Fur, "black", "Hitam Malam", "Midnight Black", fish: 250), I(Slot.Fur, "white", "Putih Salju", "Snow White", fish: 250),
            I(Slot.Fur, "calico", "Belang Tiga", "Calico", kittens: 10), I(Slot.Fur, "siam", "Siam", "Siamese", fish: 500),

            I(Slot.Board, "coconut", "Papan Kelapa", "Coconut Board"), I(Slot.Board, "wood", "Papan Kayu", "Wooden Board", fish: 120),
            I(Slot.Board, "fish", "Papan Ikan", "Fish Board", fish: 220), I(Slot.Board, "watermelon", "Papan Semangka", "Melon Board", fish: 320),
            I(Slot.Board, "cloud", "Papan Awan", "Cloud Board", paws: 40),

            I(Slot.Canopy, "caramel", "Karamel", "Caramel"), I(Slot.Canopy, "strawberry", "Stroberi", "Berry", fish: 150),
            I(Slot.Canopy, "matcha", "Matcha", "Matcha", fish: 220), I(Slot.Canopy, "sky", "Sky", "Sky", fish: 300),
            I(Slot.Canopy, "sunset", "Senja", "Sunset", paws: 25), I(Slot.Canopy, "batik", "Batik", "Batik", fish: 600),

            I(Slot.Hat, "none", "Tanpa Topi", "No Hat"), I(Slot.Hat, "courier_cap", "Topi Kurir", "Courier Cap", paws: 6),
            I(Slot.Hat, "caping", "Caping", "Straw Hat", fish: 200), I(Slot.Hat, "leaf_crown", "Mahkota Daun", "Leaf Crown", kittens: 5),
            I(Slot.Hat, "pilot_goggles", "Kacamata Pilot", "Pilot Goggles", fish: 400),

            I(Slot.Trail, "foam", "Foam", "Sea Foam"), I(Slot.Trail, "petal", "Kelopak", "Petals", fish: 180),
            I(Slot.Trail, "star", "Bintang", "Stars", fish: 350), I(Slot.Trail, "rainbow", "Pelangi", "Rainbow", paws: 60)
        };

        static CosmeticItem I(Slot slot, string id, string nameId, string nameEn, int fish = 0, int paws = 0, int kittens = 0) =>
            new CosmeticItem { slot = slot, id = id, nameId = nameId, nameEn = nameEn, fish = fish, paws = paws, kittens = kittens };

        public static string Key(Slot slot, string id) => slot + "/" + id;
        public static CosmeticItem Find(Slot slot, string id) { foreach (var i in All) if (i.slot == slot && i.id == id) return i; return null; }
        public static CosmeticItem Find(string key) { foreach (var i in All) if (i.Key == key) return i; return null; }
        public static IEnumerable<CosmeticItem> In(Slot slot) { foreach (var i in All) if (i.slot == slot) yield return i; }

        public static string Get(in CosmeticLoadout l, Slot slot) => slot switch
        { Slot.Fur => l.fur, Slot.Board => l.board, Slot.Canopy => l.canopy, Slot.Hat => l.hat, _ => l.trail };

        public static CosmeticLoadout With(CosmeticLoadout l, Slot slot, string id)
        {
            switch (slot)
            {
                case Slot.Fur: l.fur = id; break;
                case Slot.Board: l.board = id; break;
                case Slot.Canopy: l.canopy = id; break;
                case Slot.Hat: l.hat = id; break;
                default: l.trail = id; break;
            }
            return l;
        }
    }
}
