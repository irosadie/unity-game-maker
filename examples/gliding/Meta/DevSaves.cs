#if UNITY_EDITOR || DEVELOPMENT_BUILD
using Example.Core;

namespace Example.Meta
{
    /// <summary>Sample saves for screenshots: --ui-save mid | rich | new | all (30 missions unlocked). Only in development builds.</summary>
    public static class DevSaves
    {
        public static void Apply(MetaService meta, string kind)
        {
            if (kind != "rich" && kind != "mid" && kind != "all") return;
            var d = meta.Data;
            d.sessions = 5;
            d.tutorialDone = true;
            if (kind == "all")
            {
                // Every mission is recorded as finished with two paw prints, enough to unlock all three worlds.
                for (int w = 1; w <= WorldIds.Count; w++)
                    for (int i = 1; i <= WorldIds.MissionsPerWorld; i++)
                    {
                        var r = d.Mission(MetaService.MissionId(w, i), true);
                        r.completions = 1; r.pawBits = 3; r.bestTime = 92f;
                    }
                d.settings.consent = Consent.Denied;
                return;
            }
            int done = kind == "rich" ? 14 : 4;
            for (int i = 0; i < done; i++)
            {
                var r = d.Mission(MetaService.MissionId(i / 10 + 1, i % 10 + 1), true);
                r.completions = 1; r.pawBits = kind == "rich" ? (i % 4 == 1 ? 3 : i % 5 == 3 ? 5 : 7) : (i % 2 == 0 ? 3 : 1);
                r.bestTime = 92f;
            }
            d.fish = kind == "rich" ? 1284 : 146;
            int kittens = kind == "rich" ? 11 : 2;
            for (int i = 0; i < kittens; i++) d.kittens.Add(KittenIds.All[i]);
            if (kind == "rich")
            {
                d.upgrades = new[] { 6, 3, 10, 1 };
                d.cosmetics.Add("Canopy/matcha"); d.cosmetics.Add("Board/fish"); d.cosmetics.Add("Hat/caping");
                d.loadout.canopy = "matcha"; d.loadout.hat = "caping";
                d.settings.consent = Consent.Denied;
            }
            else d.upgrades = new[] { 1, 0, 0, 0 };
        }
    }
}
#endif
