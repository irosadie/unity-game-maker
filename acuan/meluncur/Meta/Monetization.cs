using System;
using System.Collections.Generic;

namespace Acuan.Meta
{
    public enum AdOutcome { Completed, Cancelled, Failed }

    /// <summary>Iklan berhadiah. Batas harian dan larangan sesi pertama dijaga MetaService, bukan SDK.</summary>
    public interface IAdsService
    {
        /// <summary>False = tombol iklan disembunyikan.</summary>
        bool Available { get; }
        /// <summary>token unik per tontonan; hadiah untuk token yang sama hanya diberikan sekali.</summary>
        void ShowRewarded(string placement, Action<AdOutcome, string> done);
    }

    public enum PurchaseStatus { Purchased, Cancelled, Failed }

    public struct PurchaseReceipt { public string productId, transactionId; public bool simulated; }

    public interface IStoreService
    {
        /// <summary>False = tombol pembelian disembunyikan.</summary>
        bool Available { get; }
        /// <summary>Harga dari toko, sudah dalam mata uang pemain.</summary>
        string Price(string productId);
        void Purchase(string productId, Action<PurchaseStatus, PurchaseReceipt> done);
        void Restore(Action<IReadOnlyList<PurchaseReceipt>> done);
    }

    public sealed class StoreProduct
    {
        public string id, nameId, nameEn;
        /// <summary>Kunci kostum "Slot/id". Semua isi terlihat sebelum membeli.</summary>
        public string[] items;
        /// <summary>Hadiah ganda selalu aktif dan bebas iklan.</summary>
        public bool supporter;
        public string Name => L.Pick(nameId, nameEn);
    }

    public static class Products
    {
        public static readonly StoreProduct[] All =
        {
            new StoreProduct { id = "acuan.dukung_tokoh", nameId = "Dukung Tokoh", nameEn = "Support Tokoh", supporter = true, items = new[] { "Fur/siam", "Canopy/batik", "Hat/kacamata_pilot" } },
            new StoreProduct { id = "acuan.paket_kebun", nameId = "Paket Kebun", nameEn = "Garden Pack", items = new[] { "Board/semangka", "Canopy/matcha", "Hat/mahkota_daun", "Trail/kelopak" } },
            new StoreProduct { id = "acuan.paket_langit", nameId = "Paket Langit", nameEn = "Sky Pack", items = new[] { "Fur/putih", "Board/awan", "Canopy/langit", "Trail/bintang" } }
        };
        public static StoreProduct Find(string id) { foreach (var p in All) if (p.id == id) return p; return null; }
    }

    /// <summary>Dipakai di build rilis sampai SDK asli dipasang: semua tombol iklan dan toko tersembunyi.</summary>
    public sealed class NoAds : IAdsService
    {
        public bool Available => false;
        public void ShowRewarded(string placement, Action<AdOutcome, string> done) => done(AdOutcome.Failed, "");
    }

    public sealed class NoStore : IStoreService
    {
        static readonly PurchaseReceipt[] None = new PurchaseReceipt[0];
        public bool Available => false;
        public string Price(string productId) => "";
        public void Purchase(string productId, Action<PurchaseStatus, PurchaseReceipt> done) => done(PurchaseStatus.Failed, default);
        public void Restore(Action<IReadOnlyList<PurchaseReceipt>> done) => done(None);
    }

#if UNITY_EDITOR || DEVELOPMENT_BUILD
    /// <summary>SIMULASI, hanya ada di Editor dan build pengembangan. Tidak ikut dikompilasi ke rilis.</summary>
    public sealed class DevSimulatedAds : IAdsService
    {
        /// <summary>UI menampilkan lembar "simulasi iklan"; tanpa UI langsung dianggap selesai ditonton.</summary>
        public static Action<string, Action<AdOutcome>> Presenter;
        public bool Available => true;
        public void ShowRewarded(string placement, Action<AdOutcome, string> done)
        {
            string token = "SIM-" + Guid.NewGuid().ToString("N");
            if (Presenter == null) done(AdOutcome.Completed, token);
            else Presenter(placement, outcome => done(outcome, token));
        }
    }

    /// <summary>SIMULASI toko, hanya ada di Editor dan build pengembangan. Tidak ada uang yang berpindah.</summary>
    public sealed class DevSimulatedStore : IStoreService
    {
        public static Action<string, Action<PurchaseStatus>> Presenter;
        readonly Dictionary<string, PurchaseReceipt> bought = new Dictionary<string, PurchaseReceipt>();
        public bool Available => true;
        public string Price(string id) => id == "acuan.dukung_tokoh" ? "Rp49.000" : id == "acuan.paket_kebun" ? "Rp19.000" : "Rp29.000";
        public void Purchase(string id, Action<PurchaseStatus, PurchaseReceipt> done)
        {
            void Finish(PurchaseStatus s)
            {
                if (s != PurchaseStatus.Purchased) { done(s, default); return; }
                if (!bought.TryGetValue(id, out var r)) bought[id] = r = new PurchaseReceipt { productId = id, transactionId = "SIM-" + Guid.NewGuid().ToString("N"), simulated = true };
                done(s, r);
            }
            if (Presenter == null) Finish(PurchaseStatus.Purchased); else Presenter(id, Finish);
        }
        public void Restore(Action<IReadOnlyList<PurchaseReceipt>> done) => done(new List<PurchaseReceipt>(bought.Values));
    }
#endif
}
