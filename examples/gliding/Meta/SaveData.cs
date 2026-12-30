using System;
using System.Collections.Generic;
using Example.Core;

namespace Example.Meta
{
    /// <summary>The player's whole save. Add new fields with a safe default; changing a field's meaning = bump Version and write a migration.</summary>
    [Serializable]
    public sealed class SaveData
    {
        public const int CurrentVersion = 2;

        public int version = CurrentVersion;
        public int gems;
        public int gemEver;
        public List<MissionRecord> missions = new List<MissionRecord>();
        public List<string> buddies = new List<string>();
        /// <summary>The order follows <see cref="Upgrade"/>.</summary>
        public int[] upgrades = new int[Economy.UpgradeCount];
        /// <summary>"slot/id". Free items and badge rewards are not stored because they can be derived.</summary>
        public List<string> cosmetics = new List<string>();
        public CosmeticLoadout loadout = CosmeticLoadout.Default;
        public SettingsData settings = new SettingsData();
        public DailyData daily = new DailyData();
        public int sessions;
        public bool tutorialDone;
        public int adDay, adCount;
        /// <summary>A double reward that can still be claimed (only the last mission).</summary>
        public string doubleId = "";
        public int doubleAmount;
        public int rewardCounter;
        /// <summary>Ad tokens already redeemed, so one view is never paid twice.</summary>
        public List<string> adTokens = new List<string>();
        public List<PurchaseRecord> purchases = new List<PurchaseRecord>();

        public MissionRecord Mission(string id, bool create = false)
        {
            foreach (var m in missions) if (m.id == id) return m;
            if (!create) return null;
            var fresh = new MissionRecord { id = id };
            missions.Add(fresh);
            return fresh;
        }

        /// <summary>Cleans up missing or out-of-range data, for example from an old version.</summary>
        public void Repair()
        {
            missions ??= new List<MissionRecord>(); buddies ??= new List<string>(); cosmetics ??= new List<string>();
            adTokens ??= new List<string>(); purchases ??= new List<PurchaseRecord>();
            settings ??= new SettingsData(); daily ??= new DailyData();
            missions.RemoveAll(m => m == null || string.IsNullOrEmpty(m.id));
            if (upgrades == null || upgrades.Length != Economy.UpgradeCount) { var old = upgrades; upgrades = new int[Economy.UpgradeCount]; if (old != null) Array.Copy(old, upgrades, Math.Min(old.Length, upgrades.Length)); }
            for (int i = 0; i < upgrades.Length; i++) upgrades[i] = Math.Max(0, Math.Min(Economy.MaxLevel, upgrades[i]));
            gems = Math.Max(0, gems);
            var d = CosmeticLoadout.Default;
            if (string.IsNullOrEmpty(loadout.fur)) loadout.fur = d.fur;
            if (string.IsNullOrEmpty(loadout.board)) loadout.board = d.board;
            if (string.IsNullOrEmpty(loadout.canopy)) loadout.canopy = d.canopy;
            if (string.IsNullOrEmpty(loadout.hat)) loadout.hat = d.hat;
            if (string.IsNullOrEmpty(loadout.trail)) loadout.trail = d.trail;
        }
    }

    [Serializable]
    public sealed class MissionRecord
    {
        public string id;
        /// <summary>Bit 1 = reached the destination, 2 = challenge, 4 = secret. Merged from all attempts.</summary>
        public int badgeBits;
        /// <summary>Only used by version 1 saves (number of badges, without details).</summary>
        public int badges;
        public int completions, attempts;
        public float bestTime;
        public int bestCombo;
        public int BadgeCount => (badgeBits & 1) + ((badgeBits >> 1) & 1) + ((badgeBits >> 2) & 1);
    }

    [Serializable]
    public sealed class SettingsData
    {
        public float sfx = 0.9f, music = 0.7f;
        public bool haptics = true, reducedMotion, tapToHold;
        public float steer = 1f;
        /// <summary>"id", "en", or empty = follow the phone language.</summary>
        public string language = "";
        public Consent consent = Consent.Unasked;
    }

    public enum Consent { Unasked, Granted, Denied }

    [Serializable]
    public sealed class DailyData
    {
        /// <summary>yyyymmdd in the local date.</summary>
        public int day;
        public string missionId = "";
        public int lastDone;
    }

    [Serializable]
    public sealed class PurchaseRecord
    {
        public string productId, transactionId;
        public bool simulated;
    }
}
