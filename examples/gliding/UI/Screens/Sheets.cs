using System;
using Example.Core;
using Example.Meta;
using UnityEngine;

namespace Example.UI
{
    /// <summary>A sheet of paper from the bottom of the screen, above another screen that is dimmed.</summary>
    abstract class SheetScreen : Screen_
    {
        protected RectTransform Card;
        protected float Pad = 48f, Inner;
        protected override int Order => 40;

        protected override void Backdrop()
        {
            Fill(Theme.Scrim);
            if (CanBack) Kit.Wrap(Kit.Node(Root, "outside", 0, 0, Ui.CanvasSize.x, Ui.CanvasSize.y), Ui.CloseSheet).Face = null;
        }

        /// <summary>A card h tall that sticks to the bottom and extends to the bottom edge of the screen.</summary>
        protected void Open(float h)
        {
            float w = PanelW;
            Inner = w - Pad * 2f;
            const float Extra = 160f; // covers the bottom safe area and the animation bounce
            Card = Kit.Node(Safe, "sheet", (W - w) * 0.5f, H - h, w, h);
            Kit.Card(Card, "alas", 0, 0, w, h + Extra, 64, Theme.Paper, 0.3f);
            Card.gameObject.AddComponent<Touch>();
            Kit.AirMail(Card, 64, 0, w - 128, 18);
        }

        public override void Enter()
        {
            base.Enter();
            if (Card != null) Tween.Slide(Card, Card.anchoredPosition + Vector2.down * Card.sizeDelta.y * 0.6f, 0.32f);
        }
    }

    /// <summary>Mission card on the map: type, story, receiver, three badges and a button.</summary>
    sealed class MissionSheet : SheetScreen
    {
        readonly MissionDefinition m; readonly LockInfo locked; readonly int world, index;
        public MissionSheet(int world, int index, MissionDefinition m, LockInfo locked) { this.world = world; this.index = index; this.m = m; this.locked = locked; }

        protected override void Build()
        {
            if (m == null) { Unavailable(); return; }
            Open(1100f);
            float w = Card.sizeDelta.x;
            Kit.StampOf(Card, "n_" + m.recipient, world == 1 ? Theme.Hex("CFE3C4") : world == 2 ? Theme.Hex("CFE2EE") : Theme.Hex("F6D9B5"), Pad + 6, 70, 236, 270, 4f);
            float tx = Pad + 286f, tw = w - tx - Pad;
            Kit.Icon(Card, Str.TypeIcon(m.type), Theme.Teal, tx + 24, 88, 52);
            Kit.Line(Card, Str.MissionType(m.type), 38, Theme.Teal, tx + 62, 60, tw - 190, 56, TextAnchor.MiddleLeft);
            Kit.Round(Card, "close", w - Pad - 100, 44, 100, Ui.CloseSheet, Look.Quiet, false);
            Kit.Line(Card, Str.Title(m), 70, Theme.Ink, tx, 142, tw, 86, TextAnchor.MiddleLeft, true);
            var brief = Kit.Label(Card, Str.Brief(m), 42, Theme.InkSoft, tx, 236, tw, 124, TextAnchor.UpperLeft);
            while (brief.fontSize > 34 && brief.preferredHeight > 124f) brief.fontSize -= 2;

            int bits = Meta.BadgeBits(m.id);
            float y = 392f;
            Goal(0, Str.BadgeArrive); Goal(1, Str.Goal(m.optionalGoal)); Goal(2, Str.BadgeSecret);
            void Goal(int i, string text)
            {
                bool on = (bits & (1 << i)) != 0;
                Kit.Box(Card, "baris", Pad, y, Inner, 112, 36, Theme.PaperDeep);
                Kit.Icon(Card, on ? "badge" : "badge_empty", on ? Theme.Rose : Theme.InkFaint, Pad + 64, y + 56, 72);
                Kit.Line(Card, text, 42, Theme.Ink, Pad + 124, y, Inner - 124 - 110, 112, TextAnchor.MiddleLeft);
                if (on) Kit.Icon(Card, "check", Theme.Teal, w - Pad - 58, y + 56, 56);
                y += 126f;
            }

            y += 14f;
            if (!locked.Open)
            {
                Kit.Box(Card, "locked", Pad, y + 10, Inner, 190, 44, Theme.TealSoft);
                Kit.Icon(Card, "lock", Theme.Teal, Pad + 78, y + 105, 82);
                Kit.Label(Card, Str.Lock(locked), 44, Theme.Ink, Pad + 150, y + 10, Inner - 190, 190, TextAnchor.MiddleLeft);
                return;
            }
            Kit.Line(Card, Str.Reward, 42, Theme.InkSoft, Pad + 8, y, 260, 72, TextAnchor.MiddleLeft);
            int reward = Economy.Reward(m.baseReward > 0 ? m.baseReward : Economy.DefaultBase(world), Meta.Completed(m.id), 0, 0).total;
            var value = Kit.Line(Card, "+" + L.Num(reward), 52, Theme.Ink, w - Pad - 200, y, 190, 72, TextAnchor.MiddleRight, true);
            Kit.Icon(Card, "gems", Color.white, w - Pad - 10 - value.preferredWidth - 50, y + 36, 66);
            Kit.TextButton(Card, Str.Play, Pad, y + 88, Inner, 170, Look.Primary, () => Ui.StartMission(m.id), "play", 72);
        }

        void Unavailable()
        {
            Open(420f);
            float w = Card.sizeDelta.x;
            Kit.Round(Card, "close", w - Pad - 100, 44, 100, Ui.CloseSheet, Look.Quiet, false);
            Kit.Line(Card, Str.MissionNo(index), 70, Theme.Ink, Pad, 56, Inner - 160, 86, TextAnchor.MiddleLeft, true);
            Kit.Icon(Card, "lock", Theme.Teal, Pad + 48, 256, 92);
            Kit.Label(Card, Str.Lock(locked), 44, Theme.Ink, Pad + 130, 176, Inner - 130, 160, TextAnchor.MiddleLeft);
        }
    }

    sealed class DailySheet : SheetScreen
    {
        protected override void Build()
        {
            var letter = Meta.Daily; var m = Meta.Def(letter.missionId);
            Open(960f);
            float w = Card.sizeDelta.x;
            Kit.Line(Card, Str.DailyTitle, 76, Theme.Ink, Pad, 52, Inner - 150, 96, TextAnchor.MiddleLeft, true);
            Kit.Round(Card, "close", w - Pad - 100, 48, 100, Ui.CloseSheet, Look.Quiet, false);
            if (m == null) return;
            Kit.StampOf(Card, "n_" + m.recipient, Theme.Hex("F6D9B5"), Pad + 6, 186, 216, 246, -4f);
            float tx = Pad + 270f;
            Kit.Line(Card, Str.For(m.recipient), 40, Theme.InkSoft, tx, 200, w - tx - Pad, 56, TextAnchor.MiddleLeft);
            Kit.Line(Card, Str.Title(m), 66, Theme.Ink, tx, 258, w - tx - Pad, 80, TextAnchor.MiddleLeft, true);
            Kit.Line(Card, Str.World(m.world) + " · " + Str.MissionNo(m.index), 40, Theme.InkSoft, tx, 342, w - tx - Pad, 56, TextAnchor.MiddleLeft);

            Kit.Box(Card, "request", Pad, 484, Inner, 214, 44, Theme.PaperDeep);
            Kit.Line(Card, Str.DailyWish, 36, Theme.InkSoft, Pad + 40, 500, Inner - 80, 54, TextAnchor.MiddleLeft);
            Kit.Line(Card, Str.Goal(letter.wish), 48, Theme.Ink, Pad + 40, 552, Inner - 80, 66, TextAnchor.MiddleLeft, true);
            Kit.Icon(Card, letter.done ? "check" : "gems", letter.done ? Theme.Teal : Color.white, Pad + 66, 654, 56);
            Kit.Line(Card, letter.done ? Str.DailyDone : Str.DailyBonus, 40, Theme.Ink, Pad + 110, 624, Inner - 150, 58, TextAnchor.MiddleLeft);
            Kit.TextButton(Card, letter.done ? Str.PlayAgain : Str.DailyOpen, Pad, 736, Inner, 168, letter.done ? Look.Quiet : Look.Primary, () => Ui.StartMission(m.id), letter.done ? "replay" : "play", 64);
        }
    }

    /// <summary>Privacy consent. Both choices have the same size and colour so they do not steer the player.</summary>
    sealed class ConsentSheet : SheetScreen
    {
        readonly Action next;
        public ConsentSheet(Action next) => this.next = next;
        public override bool CanBack => false;

        protected override void Build()
        {
            Open(930f);
            float w = Card.sizeDelta.x;
            Kit.Icon(Card, "shield", Theme.Teal, w * 0.5f, 140, 130);
            var t = Kit.Label(Card, Str.ConsentTitle, 60, Theme.Ink, Pad, 220, Inner, 150, TextAnchor.MiddleCenter, true);
            var b = Kit.Label(Card, Str.ConsentBody, 42, Theme.InkSoft, Pad, 384, Inner, 230, TextAnchor.UpperCenter);
            while (b.fontSize > 34 && b.preferredHeight > 230f) b.fontSize -= 2;
            Kit.Line(Card, Str.ConsentNote, 38, Theme.InkSoft, Pad, 626, Inner, 56);
            float half = (Inner - 24f) * 0.5f;
            Kit.TextButton(Card, Str.ConsentNo, Pad, 712, half, 160, Look.Teal, () => Choose(false), null, 56);
            Kit.TextButton(Card, Str.ConsentYes, Pad + half + 24f, 712, half, 160, Look.Teal, () => Choose(true), null, 56);
        }

        void Choose(bool yes) { Meta.SetConsent(yes); var go = next; Ui.CloseSheet(); go?.Invoke(); }
    }

    sealed class ConfirmSheet : SheetScreen
    {
        readonly string title, body, yes; readonly Action confirmed;
        public ConfirmSheet(string title, string body, string yes, Action confirmed) { this.title = title; this.body = body; this.yes = yes; this.confirmed = confirmed; }

        protected override void Build()
        {
            Open(650f);
            Kit.Line(Card, title, 66, Theme.Ink, Pad, 60, Inner, 90, TextAnchor.MiddleCenter, true);
            Kit.Label(Card, body, 42, Theme.InkSoft, Pad, 170, Inner, 190, TextAnchor.MiddleCenter);
            float half = (Inner - 24f) * 0.5f;
            Kit.TextButton(Card, yes, Pad, 420, half, 160, Look.Quiet, () => { Ui.CloseSheet(); confirmed(); }, "trash", 48);
            Kit.TextButton(Card, Str.Cancel, Pad + half + 24f, 420, half, 160, Look.Teal, Ui.CloseSheet, null, 52);
        }
    }

    /// <summary>Ad and store simulation sheets; only ever opened by the simulated services in development builds.</summary>
    sealed class SimSheet : SheetScreen
    {
        readonly string title; readonly Action<bool> done;
        public SimSheet(string title, Action<bool> done) { this.title = title; this.done = done; }
        public override bool CanBack => false;

        protected override void Build()
        {
            Open(640f);
            Kit.Icon(Card, "tools", Theme.Teal, Pad + 50, 116, 80);
            Kit.Line(Card, title, 66, Theme.Ink, Pad + 116, 66, Inner - 116, 100, TextAnchor.MiddleLeft, true);
            Kit.Label(Card, Str.SimInfo, 42, Theme.InkSoft, Pad, 186, Inner, 170, TextAnchor.MiddleLeft);
            float half = (Inner - 24f) * 0.5f;
            Kit.TextButton(Card, Str.SimCancel, Pad, 410, half, 160, Look.Quiet, () => Choose(false), null, 44);
            Kit.TextButton(Card, Str.SimOk, Pad + half + 24f, 410, half, 160, Look.Teal, () => Choose(true), null, 44);
        }

        void Choose(bool ok) { Ui.CloseSheet(); done(ok); }
    }
}
