using System.Collections.Generic;
using Acuan.Core;

namespace Acuan.Meta
{
    public enum Slot { Fur, Board, Canopy, Hat, Trail }

    public sealed class CosmeticItem
    {
        public Slot slot;
        public string id, nameId, nameEn;
        /// <summary>Tepat satu dari tiga syarat yang terisi. Semuanya nol = milik sejak awal.</summary>
        public int fish, paws, kittens;
        public string Key => Cosmetics.Key(slot, id);
        public string Name => L.Pick(nameId, nameEn);
        public bool Free => fish == 0 && paws == 0 && kittens == 0;
    }

    public static class Cosmetics
    {
        public static readonly CosmeticItem[] All =
        {
            I(Slot.Fur, "oranye", "Oranye", "Orange"), I(Slot.Fur, "abu", "Abu Lembut", "Soft Grey", fish: 150),
            I(Slot.Fur, "hitam", "Hitam Malam", "Midnight Black", fish: 250), I(Slot.Fur, "putih", "Putih Salju", "Snow White", fish: 250),
            I(Slot.Fur, "belang_tiga", "Belang Tiga", "Calico", kittens: 10), I(Slot.Fur, "siam", "Siam", "Siamese", fish: 500),

            I(Slot.Board, "kelapa", "Papan Kelapa", "Coconut Board"), I(Slot.Board, "kayu", "Papan Kayu", "Wooden Board", fish: 120),
            I(Slot.Board, "ikan", "Papan Ikan", "Fish Board", fish: 220), I(Slot.Board, "semangka", "Papan Semangka", "Melon Board", fish: 320),
            I(Slot.Board, "awan", "Papan Awan", "Cloud Board", paws: 40),

            I(Slot.Canopy, "karamel", "Karamel", "Caramel"), I(Slot.Canopy, "stroberi", "Stroberi", "Berry", fish: 150),
            I(Slot.Canopy, "matcha", "Matcha", "Matcha", fish: 220), I(Slot.Canopy, "langit", "Langit", "Sky", fish: 300),
            I(Slot.Canopy, "senja", "Senja", "Sunset", paws: 25), I(Slot.Canopy, "batik", "Batik", "Batik", fish: 600),

            I(Slot.Hat, "none", "Tanpa Topi", "No Hat"), I(Slot.Hat, "topi_kurir", "Topi Kurir", "Courier Cap", paws: 6),
            I(Slot.Hat, "caping", "Caping", "Straw Hat", fish: 200), I(Slot.Hat, "mahkota_daun", "Mahkota Daun", "Leaf Crown", kittens: 5),
            I(Slot.Hat, "kacamata_pilot", "Kacamata Pilot", "Pilot Goggles", fish: 400),

            I(Slot.Trail, "buih", "Buih", "Sea Foam"), I(Slot.Trail, "kelopak", "Kelopak", "Petals", fish: 180),
            I(Slot.Trail, "bintang", "Bintang", "Stars", fish: 350), I(Slot.Trail, "pelangi", "Pelangi", "Rainbow", paws: 60)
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
