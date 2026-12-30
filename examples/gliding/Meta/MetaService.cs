using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using Example.Core;
using UnityEngine;

namespace Example.Meta
{
    public enum BuyResult { Ok, NotEnough, NotAllowed }
    public enum LockKind { Open, PreviousMission, WorldBadges, PreviousWorld, ComingSoon }

    /// <summary>Why a mission is locked, to be explained on the map.</summary>
    public struct LockInfo
    {
        public LockKind kind;
        /// <summary>The world whose badges are needed, or the number of the previous mission.</summary>
        public int world, mission, have, need;
        public bool Open => kind == LockKind.Open;
    }

    /// <summary>Details that do not fit in RewardSummary (the Core contract).</summary>
    public struct RewardExtras
    {
        public int dailyBonus, supporterBonus;
        public int badgeBits, newBadgeBits;
        public bool replay, dailyMission, canDouble;
        public int newBuddies;
    }

    /// <summary>
    /// Progress, economy, costumes and settings. Does not depend on the scene, so it can be tested directly.
    /// Every change is written to disk immediately.
    /// </summary>
    public sealed class MetaService : IMetaService
    {
        readonly SaveStore store;
        readonly Func<IReadOnlyList<MissionDefinition>> catalog;
        readonly Func<DateTime> now;
        readonly IAnalyticsSink sink;
        readonly ConditionalWeakTable<MissionResult, Paid> paid = new ConditionalWeakTable<MissionResult, Paid>();
        sealed class Paid { public RewardSummary summary; public RewardExtras extras; }
        CosmeticLoadout? trial;

        public SaveData Data { get; private set; }
        public IAdsService Ads = new NoAds();
        public IStoreService Store = new NoStore();
        public RewardExtras LastExtras { get; private set; }
        /// <summary>Called after the balance, progress or settings change.</summary>
        public event Action Changed;

        public static MetaService Instance => Modules.Meta as MetaService;

        public MetaService(SaveStore store, Func<IReadOnlyList<MissionDefinition>> catalog = null, Func<DateTime> now = null, IAnalyticsSink sink = null, bool simulatedPurchasesAllowed = false)
        {
            this.store = store;
            this.catalog = catalog ?? (() => MissionCatalog.All);
            this.now = now ?? (() => DateTime.Now);
            this.sink = sink;
            Data = store.Load();
            // A save from a development build must not carry fake purchases into a release.
            if (!simulatedPurchasesAllowed) Data.purchases.RemoveAll(p => p.simulated);
            L.Use(Data.settings.language);
        }

        public void BeginSession() { Data.sessions++; _ = Daily; Commit(); }

        void Commit(bool settings = false)
        {
            store.Save(Data);
            Changed?.Invoke();
            if (settings) GameEvents.RaiseSettingsChanged();
        }

        // ---------- IMetaService ----------
        public GlideModifiers Modifiers => Economy.Modifiers(Data.upgrades);
        public CosmeticLoadout Loadout => trial ?? Data.loadout;
        public bool FirstRun => !Data.missions.Any(m => m.completions > 0);
        public bool ReducedMotion => Data.settings.reducedMotion;
        public bool HapticsOn => Data.settings.haptics;
        public bool TapToHold => Data.settings.tapToHold;
        public float SteerSensitivity => Data.settings.steer;
        public float MusicVolume => Data.settings.music;
        public float SfxVolume => Data.settings.sfx;
        public string[] BuddiesOwned => Data.buddies.ToArray();

        public int Gem => Data.gems;

        // ---------- Missions ----------
        public MissionDefinition Def(string id) { foreach (var m in catalog()) if (m.id == id) return m; return null; }
        public static string MissionId(int world, int index) => $"w{world}_m{index:00}";
        public int BadgeBits(string id) => Data.Mission(id)?.badgeBits ?? 0;
        public bool Completed(string id) => (Data.Mission(id)?.completions ?? 0) > 0;

        public int WorldBadges(int world)
        {
            string prefix = "w" + world + "_"; int sum = 0;
            foreach (var m in Data.missions) if (m.id.StartsWith(prefix, StringComparison.Ordinal)) sum += m.BadgeCount;
            return sum;
        }

        public int TotalBadges { get { int sum = 0; foreach (var m in Data.missions) sum += m.BadgeCount; return sum; } }

        public bool WorldUnlocked(int world)
        {
            for (int w = 1; w < world; w++) if (WorldBadges(w) < WorldIds.BadgesToUnlock) return false;
            return true;
        }

        /// <summary>Missions within a world unlock in order; the next world unlocks with 15 badges.</summary>
        public LockInfo LockOf(int world, int index)
        {
            for (int w = 1; w < world; w++)
            {
                int have = WorldBadges(w);
                if (have < WorldIds.BadgesToUnlock) return new LockInfo { kind = w == world - 1 ? LockKind.WorldBadges : LockKind.PreviousWorld, world = w, have = have, need = WorldIds.BadgesToUnlock };
            }
            if (Def(MissionId(world, index)) == null) return new LockInfo { kind = LockKind.ComingSoon };
            for (int i = index - 1; i >= 1; i--)
            {
                string prev = MissionId(world, i);
                if (Def(prev) == null) continue;
                if (!Completed(prev)) return new LockInfo { kind = LockKind.PreviousMission, world = world, mission = i };
                break;
            }
            return default;
        }

        public LockInfo LockOf(MissionDefinition m) => LockOf(m.world, m.index);

        /// <summary>Suggested mission: an unfinished one, then one with missing badges, then the last one.</summary>
        public MissionDefinition Suggested(string except = null)
        {
            MissionDefinition incomplete = null, last = null;
            foreach (var m in catalog())
            {
                if (!LockOf(m).Open) continue;
                last = m;
                if (m.id == except) continue;
                if (!Completed(m.id)) return m;
                if (incomplete == null && BadgeBits(m.id) != 7) incomplete = m;
            }
            return incomplete ?? last;
        }

        public RewardSummary CompleteMission(MissionResult result)
        {
            if (paid.TryGetValue(result, out var before)) { LastExtras = before.extras; return before.summary; }

            var def = Def(result.missionId);
            int world = def?.world ?? 1;
            var record = Data.Mission(result.missionId, true);
            var x = new RewardExtras { replay = record.completions > 0 };
            var r = Economy.Reward(def != null && def.baseReward > 0 ? def.baseReward : Economy.DefaultBase(world), x.replay, result.gemCollected, result.maxCombo);

            bool nextWorldWasOpen = WorldUnlocked(world + 1);
            int bits = Economy.BadgeBits(result);
            x.newBadgeBits = bits & ~record.badgeBits;
            record.badgeBits |= bits;
            x.badgeBits = record.badgeBits;
            r.newBadges = Count(x.newBadgeBits);
            r.badges = record.BadgeCount;
            record.completions++;
            if (record.bestTime <= 0f || result.duration < record.bestTime) record.bestTime = result.duration;
            record.bestCombo = Mathf.Max(record.bestCombo, result.maxCombo);

            foreach (string k in result.buddiesFound ?? Array.Empty<string>())
                if (!string.IsNullOrEmpty(k) && !Data.buddies.Contains(k)) { Data.buddies.Add(k); x.newBuddies++; }

            r.worldUnlocked = !nextWorldWasOpen && world < WorldIds.Count && WorldUnlocked(world + 1);
            r.nextMissionId = NextAfter(def)?.id;

            var letter = Daily;
            x.dailyMission = letter.missionId == result.missionId;
            if (x.dailyMission && !letter.done && DailyLetter.WishDone(letter.wish, result))
            {
                x.dailyBonus = Economy.DailyBonus;
                Data.daily.lastDone = letter.day;
            }
            r.total += x.dailyBonus;
            if (Supporter) { x.supporterBonus = r.total; r.total *= 2; }

            AddGem(r.total);
            r.rewardId = "r" + ++Data.rewardCounter;
            Data.doubleId = Supporter ? "" : r.rewardId;
            Data.doubleAmount = Supporter ? 0 : r.total;
            trial = null;
            x.canDouble = CanOfferAd && Data.doubleId == r.rewardId;
            LastExtras = x;
            paid.Add(result, new Paid { summary = r, extras = x });
            Commit();

            Track("mission_complete", ("mission", result.missionId), ("duration", result.duration), ("badges", r.badges), ("new_badges", r.newBadges),
                ("air_share", result.duration > 0f ? result.airTime / result.duration : 0f), ("gems", result.gemCollected), ("gems_total", result.gemTotal), ("max_combo", result.maxCombo));
            Track("landing", ("mission", result.missionId), ("smooth", result.smoothLandings), ("okay", result.okayLandings), ("splash", result.splashes));
            return r;
        }

        MissionDefinition NextAfter(MissionDefinition def)
        {
            if (def != null)
            {
                bool found = false;
                foreach (var m in catalog())
                {
                    if (found) { if (LockOf(m).Open) return m; break; }
                    found = m.id == def.id;
                }
            }
            var s = Suggested(def?.id);
            return s != null && def != null && s.id == def.id ? null : s;
        }

        static int Count(int bits) => (bits & 1) + ((bits >> 1) & 1) + ((bits >> 2) & 1);
        void AddGem(int n) { Data.gems += n; Data.gemEver += n; }

        // ---------- Upgrades ----------
        public int Level(Upgrade u) => Data.upgrades[(int)u];
        public int NextCost(Upgrade u) => Economy.UpgradeCost(Level(u) + 1);

        /// <summary>fromLevel guards against double taps: a purchase is only valid from the level the player is looking at.</summary>
        public BuyResult BuyUpgrade(Upgrade u, int fromLevel)
        {
            int level = Level(u);
            if (level != fromLevel || level >= Economy.MaxLevel) return BuyResult.NotAllowed;
            int cost = Economy.UpgradeCost(level + 1);
            if (Data.gems < cost) return BuyResult.NotEnough;
            Data.gems -= cost;
            Data.upgrades[(int)u] = level + 1;
            Commit();
            Track("upgrade_buy", ("item", u.ToString()), ("level", level + 1), ("price", cost));
            return BuyResult.Ok;
        }

        // ---------- Costume ----------
        public bool Owns(CosmeticItem i) => i.Free || Data.cosmetics.Contains(i.Key) ||
            (i.badges > 0 && TotalBadges >= i.badges) || (i.buddies > 0 && Data.buddies.Count >= i.buddies);

        public bool Wearing(CosmeticItem i) => Cosmetics.Get(Data.loadout, i.slot) == i.id;

        public BuyResult BuyCosmetic(CosmeticItem i)
        {
            if (Owns(i) || i.gems <= 0) return BuyResult.NotAllowed;
            if (Data.gems < i.gems) return BuyResult.NotEnough;
            Data.gems -= i.gems;
            Data.cosmetics.Add(i.Key);
            Data.loadout = Cosmetics.With(Data.loadout, i.slot, i.id);
            trial = null;
            Commit(true);
            Track("cosmetic_equip", ("item", i.Key), ("price", i.gems));
            return BuyResult.Ok;
        }

        public bool Equip(CosmeticItem i)
        {
            if (!Owns(i)) return false;
            Data.loadout = Cosmetics.With(Data.loadout, i.slot, i.id);
            trial = null;
            Commit(true);
            Track("cosmetic_equip", ("item", i.Key), ("price", 0));
            return true;
        }

        // ---------- Daily Letter ----------
        public struct Letter { public int day; public string missionId; public GoalDefinition wish; public bool done; }

        /// <summary>Today's mission is locked in when first seen so it does not change when a new mission unlocks.</summary>
        public Letter Daily
        {
            get
            {
                // Turning the phone clock back does not reopen old letters.
                int today = Math.Max(DailyLetter.DayKey(now()), Data.daily.lastDone);
                if (Data.daily.day != today || Def(Data.daily.missionId) == null)
                {
                    var open = new List<string>();
                    foreach (var m in catalog()) if (LockOf(m).Open) open.Add(m.id);
                    Data.daily.day = today;
                    Data.daily.missionId = DailyLetter.Pick(today, open);
                }
                return new Letter { day = today, missionId = Data.daily.missionId, wish = DailyLetter.Wish(today), done = Data.daily.lastDone >= today };
            }
        }

        // ---------- Rewarded ads ----------
        public bool Supporter { get { foreach (var p in Data.purchases) if (Products.Find(p.productId)?.supporter == true) return true; return false; } }

        void RollAdDay() { int today = DailyLetter.DayKey(now()); if (today > Data.adDay) { Data.adDay = today; Data.adCount = 0; } }
        public int AdsLeftToday { get { RollAdDay(); return Math.Max(0, Economy.AdsPerDay - Data.adCount); } }
        /// <summary>Never in the first session, at most 6 per day.</summary>
        public bool CanOfferAd => Ads.Available && Data.sessions > 1 && AdsLeftToday > 0;

        bool SpendAd(string token)
        {
            if (string.IsNullOrEmpty(token) || Data.adTokens.Contains(token) || AdsLeftToday <= 0 || Data.sessions <= 1) return false;
            Data.adTokens.Add(token);
            if (Data.adTokens.Count > 40) Data.adTokens.RemoveAt(0);
            Data.adCount++;
            return true;
        }

        /// <summary>Doubles the last mission's reward. Returns the extra gems, 0 when cancelled or already done.</summary>
        public void DoubleReward(string rewardId, Action<int> done)
        {
            if (!CanOfferAd || Data.doubleId != rewardId || string.IsNullOrEmpty(rewardId)) { done(0); return; }
            Ads.ShowRewarded("double_gems", (outcome, token) =>
            {
                int extra = outcome == AdOutcome.Completed ? ClaimDouble(rewardId, token) : 0;
                Track("ad_reward", ("placement", "double_gems"), ("result", outcome.ToString()), ("gems", extra));
                done(extra);
            });
        }

        internal int ClaimDouble(string rewardId, string token)
        {
            if (Data.doubleId != rewardId || !SpendAd(token)) return 0;
            int extra = Data.doubleAmount;
            Data.doubleId = ""; Data.doubleAmount = 0;
            AddGem(extra);
            Commit();
            return extra;
        }

        /// <summary>Tries a costume for one mission. Not saved.</summary>
        public void TryCosmetic(CosmeticItem i, Action<bool> done)
        {
            if (!CanOfferAd || Owns(i)) { done(false); return; }
            Ads.ShowRewarded("try_cosmetic", (outcome, token) =>
            {
                bool ok = outcome == AdOutcome.Completed && SpendAd(token);
                if (ok) { trial = Cosmetics.With(Loadout, i.slot, i.id); Commit(true); }
                Track("ad_reward", ("placement", "try_cosmetic"), ("result", outcome.ToString()), ("item", i.Key));
                done(ok);
            });
        }

        public bool Trying(CosmeticItem i) => trial.HasValue && Cosmetics.Get(trial.Value, i.slot) == i.id && !Wearing(i);

        // ---------- Purchases ----------
        public bool Purchased(StoreProduct p) { foreach (var r in Data.purchases) if (r.productId == p.id) return true; return false; }

        public void Purchase(StoreProduct p, Action<PurchaseStatus> done)
        {
            if (!Store.Available || Purchased(p)) { done(PurchaseStatus.Failed); return; }
            Store.Purchase(p.id, (status, receipt) =>
            {
                if (status == PurchaseStatus.Purchased) Grant(receipt);
                Track("iap_purchase", ("product", p.id), ("result", status.ToString()));
                done(status);
            });
        }

        public void RestorePurchases(Action<int> done) => Store.Restore(list =>
        {
            int n = 0;
            foreach (var r in list) if (Grant(r)) n++;
            done(n);
        });

        /// <summary>Safe to call many times for the same receipt.</summary>
        internal bool Grant(PurchaseReceipt receipt)
        {
            var product = Products.Find(receipt.productId);
            if (product == null || string.IsNullOrEmpty(receipt.transactionId) || Purchased(product)) return false;
            Data.purchases.Add(new PurchaseRecord { productId = receipt.productId, transactionId = receipt.transactionId, simulated = receipt.simulated });
            foreach (string key in product.items) if (!Data.cosmetics.Contains(key)) Data.cosmetics.Add(key);
            Commit();
            return true;
        }

        // ---------- Settings ----------
        /// <summary>Changes a setting. save=false is used while a slider is still being dragged.</summary>
        public void Set(Action<SettingsData> edit, bool save = true)
        {
            var s = Data.settings;
            edit(s);
            s.sfx = Mathf.Clamp01(s.sfx); s.music = Mathf.Clamp01(s.music); s.steer = Mathf.Clamp(s.steer, 0.5f, 2f);
            if (save) Commit(true); else GameEvents.RaiseSettingsChanged();
        }

        public void SetLanguage(string code) { L.Use(code); Set(s => s.language = code); }

        public bool NeedsConsent => Data.settings.consent == Consent.Unasked && !FirstRun;
        public void SetConsent(bool granted)
        {
            Set(s => s.consent = granted ? Consent.Granted : Consent.Denied);
            if (!granted) sink?.Clear();
        }

        public void FinishTutorial() { if (Data.tutorialDone) return; Data.tutorialDone = true; Commit(); }

        /// <summary>Right to erase data: progress, settings and the analytics queue. Purchases are restored through the store.</summary>
        public void EraseEverything()
        {
            sink?.Clear();
            store.DeleteAll();
            Data = new SaveData { sessions = 1, purchases = Data.purchases };
            foreach (var p in Data.purchases) foreach (string key in Products.Find(p.productId)?.items ?? Array.Empty<string>()) Data.cosmetics.Add(key);
            trial = null;
            L.Use("");
            Commit(true);
        }

        // ---------- Analytics ----------
        public void Track(string eventName, params (string key, object value)[] properties)
        {
            if (eventName == "mission_start" && properties.Length > 0 && properties[0].value is string id)
            {
                var record = Data.Mission(id, true);
                record.attempts++;
                store.Save(Data);
                properties = properties.Concat(new (string, object)[] { ("attempt", record.attempts), ("levels", string.Join("-", Data.upgrades)) }).ToArray();
            }
            // Nothing is recorded before the player chooses "allow".
            if (sink == null || Data.settings.consent != Consent.Granted) return;
            sink.Write(EventJson.Build(eventName, now().ToUniversalTime(), Data.sessions, properties));
        }

        public void FlushAnalytics() => sink?.Flush();
    }
}
