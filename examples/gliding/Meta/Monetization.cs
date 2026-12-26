using System;
using System.Collections.Generic;

namespace Example.Meta
{
    public enum AdOutcome { Completed, Cancelled, Failed }

    /// <summary>Rewarded ads. The daily limit and the first-session ban are enforced by MetaService, not the SDK.</summary>
    public interface IAdsService
    {
        /// <summary>False = the ad button is hidden.</summary>
        bool Available { get; }
        /// <summary>a unique token per view; the reward for the same token is only given once.</summary>
        void ShowRewarded(string placement, Action<AdOutcome, string> done);
    }

    public enum PurchaseStatus { Purchased, Cancelled, Failed }

    public struct PurchaseReceipt { public string productId, transactionId; public bool simulated; }

    public interface IStoreService
    {
        /// <summary>False = the purchase button is hidden.</summary>
        bool Available { get; }
        /// <summary>Price from the store, already in the player's currency.</summary>
        string Price(string productId);
        void Purchase(string productId, Action<PurchaseStatus, PurchaseReceipt> done);
        void Restore(Action<IReadOnlyList<PurchaseReceipt>> done);
    }

    public sealed class StoreProduct
    {
        public string id, nameId, nameEn;
        /// <summary>Costume keys "Slot/id". The full contents are visible before buying.</summary>
        public string[] items;
        /// <summary>Double rewards always active, and no ads.</summary>
        public bool supporter;
        public string Name => L.Pick(nameId, nameEn);
    }

    public static class Products
    {
        public static readonly StoreProduct[] All =
        {
            new StoreProduct { id = "example.support_us", nameId = "Dukung Kami", nameEn = "Support Us", supporter = true, items = new[] { "Fur/siam", "Canopy/batik", "Hat/pilot_goggles" } },
            new StoreProduct { id = "example.garden_pack", nameId = "Paket Kebun", nameEn = "Garden Pack", items = new[] { "Board/watermelon", "Canopy/matcha", "Hat/leaf_crown", "Trail/petal" } },
            new StoreProduct { id = "example.sky_pack", nameId = "Paket Langit", nameEn = "Sky Pack", items = new[] { "Fur/white", "Board/cloud", "Canopy/sky", "Trail/star" } }
        };
        public static StoreProduct Find(string id) { foreach (var p in All) if (p.id == id) return p; return null; }
    }

    /// <summary>Used in release builds until a real SDK is installed: all ad and store buttons are hidden.</summary>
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
    /// <summary>SIMULATION, only in the Editor and development builds. Not compiled into release.</summary>
    public sealed class DevSimulatedAds : IAdsService
    {
        /// <summary>The UI shows an "ad simulation" sheet; without a UI it counts as watched immediately.</summary>
        public static Action<string, Action<AdOutcome>> Presenter;
        public bool Available => true;
        public void ShowRewarded(string placement, Action<AdOutcome, string> done)
        {
            string token = "SIM-" + Guid.NewGuid().ToString("N");
            if (Presenter == null) done(AdOutcome.Completed, token);
            else Presenter(placement, outcome => done(outcome, token));
        }
    }

    /// <summary>Store SIMULATION, only in the Editor and development builds. No money changes hands.</summary>
    public sealed class DevSimulatedStore : IStoreService
    {
        public static Action<string, Action<PurchaseStatus>> Presenter;
        readonly Dictionary<string, PurchaseReceipt> bought = new Dictionary<string, PurchaseReceipt>();
        public bool Available => true;
        public string Price(string id) => id == "example.support_us" ? "Rp49.000" : id == "example.garden_pack" ? "Rp19.000" : "Rp29.000";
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
