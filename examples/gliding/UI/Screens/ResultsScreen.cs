using System.Collections.Generic;
using Example.Core;
using Example.Meta;
using UnityEngine;
using UnityEngine.UI;

namespace Example.UI
{
    /// <summary>
    /// Mission result in the lower half; the upper half belongs to the celebration of the Hero and the receiver.
    /// Buttons are active from the start, and a tap anywhere finishes the counting animation.
    /// </summary>
    sealed class ResultsScreen : Screen_
    {
        readonly MissionResult result; readonly RewardSummary reward;
        RectTransform card; Text total; UiButton doubleButton; Image[] badges;
        int shown; bool doubled;

        public ResultsScreen(MissionResult r, RewardSummary s) { result = r; reward = s; }

        protected override void Build()
        {
            var x = Meta.LastExtras;
            var def = Meta.Def(result.missionId);
            var next = Meta.Def(reward.nextMissionId);
            bool canDouble = x.canDouble && !doubled && Meta.Data.doubleId == reward.rewardId;

            Kit.Wrap(Kit.Node(Safe, "skip", 0, 0, W, H), Skip).Face = null;

            // Short and wide screens (tablets): badges and gems side by side.
            bool wide = H < 2000f && W > 1250f;
            float cw = wide ? Mathf.Min(W - M * 2f, 1240f) : CW, pad = 44f, inner = cw - pad * 2f;
            string note = reward.worldUnlocked ? Str.WorldOpen((def?.world ?? 1) + 1) : LockedNote(def, next);
            var rows = new List<(string, int)> { (Str.RowBase, reward.baseGem), (Str.RowGem, reward.collectedGem) };
            if (reward.comboBonus > 0) rows.Add((Str.RowCombo, reward.comboBonus));
            if (x.dailyBonus > 0) rows.Add((Str.RowDaily, x.dailyBonus));
            if (x.supporterBonus > 0) rows.Add((Str.RowSupporter, x.supporterBonus));

            const float RowH = 50f;
            float badgeH = 214f, gemH = Mathf.Max(150f, rows.Count * RowH + 24f);
            float h = 34f + 92f + (note.Length > 0 ? 56f : 0f) + (wide ? Mathf.Max(badgeH, gemH) + 20f : badgeH + gemH + 24f) + (canDouble ? 152f : 0f) + 168f + 24f + 150f + 40f;
            card = Kit.Card(Safe, "result", (W - cw) * 0.5f, H - h - 24f, cw, h, 60f, Theme.Paper, 0.3f);
            Kit.AirMail(card, 60, 0, cw - 120, 16);

            float y = 34f;
            bool allBuddies = def == null || def.type != "buddies" || result.buddiesFound.Length - (result.secretFound ? 1 : 0) >= def.buddies.Length;
            Kit.Line(card, def == null ? "" : def.type == "buddies" && !allBuddies ? Str.BuddiesPartial : Str.Done(def.type), 76, Theme.Ink, pad, y, inner, 92, TextAnchor.MiddleCenter, true); y += 92f;
            if (note.Length > 0) { Kit.Line(card, note, 38, Theme.Teal, pad, y, inner, 52); y += 56f; }

            float badgeW = wide ? inner * 0.42f : inner, gemX = wide ? pad + inner * 0.44f : pad, gemW = wide ? inner * 0.56f : inner;
            Badges(x, pad, y, badgeW);
            float fy = wide ? y + 4f : y + badgeH;
            var box = Kit.Box(card, "details", gemX, fy, gemW, gemH, 36, Theme.PaperDeep).transform;
            Kit.Icon(box, "gems", Color.white, 78, gemH * 0.5f, 92);
            total = Kit.Line(box, "+" + L.Num(reward.total), 76, Theme.Ink, 134, 0, wide ? 160 : 230, gemH, TextAnchor.MiddleLeft, true);
            float rx = wide ? 310f : 380f, ry = (gemH - rows.Count * RowH) * 0.5f;
            foreach (var (label, value) in rows)
            {
                Kit.Line(box, label, 34, Theme.InkSoft, rx, ry, gemW - rx - 110, RowH, TextAnchor.MiddleLeft);
                Kit.Line(box, L.Num(value), 38, Theme.Ink, gemW - 124, ry, 96, RowH, TextAnchor.MiddleRight);
                ry += RowH;
            }
            y += wide ? Mathf.Max(badgeH, gemH) + 20f : badgeH + gemH + 24f;

            if (canDouble)
            {
                doubleButton = Kit.TextButton(card, Str.DoubleIt(reward.total), pad, y, inner, 130, Look.Quiet, Double, "film", 40);
                y += 152f;
            }

            // Not the next mission, and already finished before: an invitation to complete the badges.
            bool progress = next != null && (!Meta.Completed(next.id) || MissionCatalog.Next(result.missionId) == next);
            if (next != null) Kit.TextButton(card, progress ? Str.NextMission : Str.FindBadges, pad, y, inner, 164, Look.Primary, () => Ui.Leave(() => Ui.StartMission(next.id)), "play", 66);
            else Kit.TextButton(card, Str.PlayAgain, pad, y, inner, 164, Look.Primary, () => Ui.Leave(Ui.Flow.RestartMission), "replay", 66);
            y += 164f + 28f;
            float half = (inner - 24f) * 0.5f;
            if (next != null) Kit.TextButton(card, Str.PlayAgain, pad, y, half, 146, Look.Quiet, () => Ui.Leave(Ui.Flow.RestartMission), "replay", 46);
            Kit.TextButton(card, Str.Dock, next != null ? pad + half + 24f : pad, y, next != null ? half : inner, 146, Look.Quiet, () => Ui.Leave(Ui.Flow.GoHome), "home", 46);
        }

        string LockedNote(MissionDefinition def, MissionDefinition next)
        {
            if (def == null || def.world >= WorldIds.Count || Meta.WorldUnlocked(def.world + 1)) return "";
            // Only relevant after this world's last mission is unlocked and finished.
            if (next != null && !Meta.Completed(next.id)) return "";
            return Str.NeedBadges(WorldIds.BadgesToUnlock - Meta.WorldBadges(def.world), def.world + 1);
        }

        void Badges(in RewardExtras x, float left, float top, float w)
        {
            badges = new Image[3];
            float step = Mathf.Min(w / 3f, 330f), start = left + w * 0.5f - step;
            for (int i = 0; i < 3; i++)
            {
                float cx = start + step * i; bool on = (x.badgeBits & (1 << i)) != 0;
                Kit.Icon(card, "badge_empty", Theme.Line, cx, top + 72, 128);
                if (on) { badges[i] = Kit.Icon(card, "badge", Theme.Rose, cx, top + 72, 134); }
                Kit.Line(card, Str.BadgeLabel(i), 36, on ? Theme.Ink : Theme.InkSoft, cx - step * 0.5f + 8, top + 146, step - 16, 48);
            }
        }

        public override void Enter()
        {
            base.Enter();
            Tween.Slide(card, card.anchoredPosition + Vector2.down * 700f, 0.4f);
            // New ones appear later and bounce; old ones are already in place.
            int bits = Meta.LastExtras.newBadgeBits;
            for (int i = 0, n = 0; i < 3; i++) if (badges[i] != null && (bits & (1 << i)) != 0) Tween.Pop(badges[i].transform, 0.35f + 0.2f * n++, 0f, 0.42f);
            Count(0, reward.total, 0.4f);
        }

        public override void Resume() { shown = reward.total; if (doubled) ShowDoubled(0); }

        void Count(int from, int to, float delay)
        {
            shown = -1;
            Tween.Run(total, 0.8f, k => { int v = Mathf.RoundToInt(Mathf.Lerp(from, to, k)); if (v == shown) return; shown = v; total.text = "+" + L.Num(v); }, Tweens.Out, delay);
        }

        void Skip()
        {
            Tween.Finish(card); Tween.Finish(total);
            foreach (var p in badges) if (p != null) Tween.Finish(p.transform);
        }

        void Double() => Meta.DoubleReward(reward.rewardId, extra =>
        {
            Ui.CloseSheet();
            if (extra <= 0 || Root == null) return;
            doubled = true; ShowDoubled(extra);
        });

        void ShowDoubled(int extra)
        {
            if (doubleButton != null)
            {
                var rt = (RectTransform)doubleButton.transform; var label = doubleButton.Face.GetComponentInChildren<Text>();
                doubleButton.Clicked = null; label.text = Str.Doubled; label.color = Theme.InkSoft; Kit.Fit(label);
                Tween.Pop(rt, 0f, 0.95f);
            }
            Count(reward.total, reward.total * 2, 0f);
        }

        internal float CardShare => card.sizeDelta.y / Ui.CanvasSize.y;
    }
}
