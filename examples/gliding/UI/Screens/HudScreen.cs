using System.Collections.Generic;
using Example.Core;
using Example.Meta;
using UnityEngine;
using UnityEngine.UI;

namespace Example.UI
{
    /// <summary>The view while gliding. Fades after 3 seconds without changes; only the pause button stays faintly visible.</summary>
    sealed class HudScreen : Screen_
    {
        const float IdleFade = 3f;
        readonly MissionDefinition mission;
        readonly IGlideReadout readout;

        CanvasGroup info, comboGroup, objectiveGroup, pauseGroup;
        Text fishText, comboText;
        RectTransform fishPill, fishIcon, comboChip, marker, guide, guideArrow, objective;
        Image progressFill;
        float trackX, trackW, idle, comboIdle = 99f, objectiveTime = 5f, shownProgress = -1f;
        int fish = -1, quarter;
        bool finished, guideOn;
        RouteProfile route;
        Image[] hearts; int lives = -1;
        CanvasGroup boostGroup; RectTransform boostButton; Image boostFill;
        readonly Queue<(string text, string icon, Color color)> toasts = new Queue<(string, string, Color)>();
        RectTransform toastNode; float toastTime;
        TutorialHints hints;

        public HudScreen(MissionDefinition m, IGlideReadout r) { mission = m; readout = r; }

        protected override void Build()
        {
            var infoNode = Kit.Node(Safe, "info", 0, 0, W, 200); info = infoNode.gameObject.AddComponent<CanvasGroup>(); info.blocksRaycasts = false;
            var pill = Kit.Pill(infoNode, "fish", Color.white, "0", M, 34, 236, 104, 0.18f);
            fishPill = pill.root; fishText = pill.text; fishIcon = (RectTransform)pill.root.Find("fish");

            // Trip line: Hero on the left, destination on the right.
            float left = M + 236 + 40, right = W - M - 120 - 40;
            var route = Kit.Node(infoNode, "track", left, 34, right - left, 104); route.gameObject.AddComponent<Canvas>();
            float w = right - left; trackX = 40f; trackW = w - 92f;
            Kit.Card(route, "rel", 0, 28, w, 48, 24, Theme.Paper, 0.16f);
            Kit.Box(route, "line", trackX, 45, trackW, 14, 7, Theme.Line);
            progressFill = Kit.Box(route, "content", trackX, 45, 14, 14, 7, Theme.Teal);
            progressFill.rectTransform.pivot = new Vector2(0, 0.5f); progressFill.rectTransform.anchoredPosition = new Vector2(trackX, -52);
            Kit.Icon(route, "pin", Theme.Rose, w - 32, 44, 84);
            marker = Kit.Node(route, "hero", trackX - 36, 16, 72, 72);
            Kit.Box(marker, "alas", 0, 0, 72, 72, 36, Theme.Teal); Kit.Icon(marker, "cat", Theme.Paper, 36, 35, 54);

            var pause = Kit.Round(Safe, "pause", W - M - 120, 26, 120, () => Ui.Flow.SetPaused(true));
            pauseGroup = pause.gameObject.AddComponent<CanvasGroup>();

            BuildObjective();

            // Six lives under the fish balance.
            hearts = new Image[readout.Tuning.lives];
            var row = Kit.Node(Safe, "lives", M, 156, hearts.Length * 62 + 24, 76);
            Kit.Card(row, "alas", 0, 0, hearts.Length * 62 + 24, 76, 38, Theme.Paper, 0.18f);
            for (int i = 0; i < hearts.Length; i++) hearts[i] = Kit.Icon(row, "heart", Theme.Rose, 43 + i * 62, 38, 56);

            var boost = Kit.Round(Safe, "arrow", W - M - 240, H - 300, 240, () => Ui.Flow.Boost(), Look.Paper);
            boostButton = (RectTransform)boost.transform;
            boostGroup = boost.gameObject.AddComponent<CanvasGroup>();
            Kit.Line(boostButton, "BOOST", 46, Theme.Ink, 0, 140, 240, 56, TextAnchor.MiddleCenter, true);
            Kit.Box(boostButton, "rel", 40, 196, 160, 18, 12, Theme.Line);
            boostFill = Kit.Box(boostButton, "content", 40, 196, 160, 18, 12, Theme.Rose);

            comboChip = Kit.Node(Safe, "combo", M, 250, 236, 84); comboGroup = comboChip.gameObject.AddComponent<CanvasGroup>(); comboGroup.blocksRaycasts = false; comboGroup.alpha = 0f;
            Kit.Card(comboChip, "card", 0, 0, 236, 84, 42, Theme.Teal, 0.18f);
            comboText = Kit.Line(comboChip, Str.Combo(88), 44, Theme.Paper, 20, 0, 196, 84, TextAnchor.MiddleCenter, true);

            BuildGuide();
            hints = new TutorialHints(Ui, Safe, mission, readout, W, H);

            GameEvents.ComboChanged += OnCombo; GameEvents.GuideChanged += OnGuide; GameEvents.KittenFound += OnKitten;
            GameEvents.MissionFinished += OnFinished;
            SetFish(readout.Fish);
        }

        void BuildObjective()
        {
            string bonus = Str.Goal(mission.optionalGoal);
            float w = Mathf.Min(CW, 940f), h = bonus.Length > 0 ? 210f : 136f;
            objective = Kit.Node(Safe, "goal", (W - w) * 0.5f, 360, w, h);
            objectiveGroup = objective.gameObject.AddComponent<CanvasGroup>(); objectiveGroup.blocksRaycasts = false;
            var card = Kit.Card(objective, "paper", 0, 0, w, h, 44, Theme.Paper, 0.18f);
            Kit.Icon(card, "n_" + mission.recipient, Color.white, 82, 68, 104);
            var t = Kit.Label(card, Str.Brief(mission), 40, Theme.Ink, 152, 14, w - 184, 108, TextAnchor.MiddleLeft);
            while (t.fontSize > 32 && t.preferredHeight > 108f) t.fontSize -= 2;
            if (bonus.Length == 0) return;
            Kit.Box(card, "line", 40, 132, w - 80, 4, 2, Theme.Line);
            Kit.Icon(card, "paw", Theme.Rose, 82, 172, 48);
            Kit.Line(card, Str.Bonus(bonus), 36, Theme.InkSoft, 152, 142, w - 184, 58, TextAnchor.MiddleLeft);
        }

        void BuildGuide()
        {
            guide = Kit.Node(Safe, "arrow", 0, 0, 150, 150); guide.gameObject.AddComponent<Canvas>();
            Kit.Card(guide, "alas", 0, 0, 150, 150, 75, Theme.Teal, 0.25f);
            guideArrow = Kit.Icon(guide, "arrow", Theme.Paper, 75, 75, 92).rectTransform;
            var label = Kit.Card(guide, "text", -25, 162, 200, 68, 34, Theme.Paper, 0.18f);
            Kit.Line(label, Str.ThisWay, 36, Theme.Ink, 10, 0, 180, 66);
            guide.gameObject.SetActive(false);
        }

        public override void Enter()
        {
            base.Enter();
            Tween.Slide(objective, objective.anchoredPosition + Vector2.up * 80f, 0.4f, 0.15f);
        }

        protected override void OnClose()
        {
            GameEvents.ComboChanged -= OnCombo; GameEvents.GuideChanged -= OnGuide; GameEvents.KittenFound -= OnKitten; GameEvents.MissionFinished -= OnFinished;
            hints.Close();
        }

        void Wake() { idle = 0f; }

        void SetFish(int n)
        {
            if (n == fish) return;
            bool up = fish >= 0 && n > fish;
            fish = n; fishText.text = L.Num(n);
            if (up) { Tween.Kill(fishIcon); Tween.Pop(fishIcon, 0f, 1.35f, 0.25f); }
            Wake();
        }

        void OnCombo(int n)
        {
            if (n < 2) { comboIdle = 99f; return; }
            comboText.text = Str.Combo(n); comboIdle = 0f; comboGroup.alpha = 1f;
            Tween.Kill(comboChip); Tween.Pop(comboChip, 0f, 0.8f, 0.3f); Wake();
        }

        void OnKitten(string id, Vector3 _, bool secret)
        {
            string name = KittenBook.Name(id);
            toasts.Enqueue((secret ? Str.SecretFound(name) : Str.KittenJoined(name), "cat", Theme.Hex(KittenBook.Color(id))));
        }

        void OnFinished(MissionResult _)
        {
            finished = true; guide.gameObject.SetActive(false); hints.Stop();
            Tween.Fade(Group, 0f, 0.35f); Group.blocksRaycasts = false;
        }

        void OnGuide(int level, Vector3 _)
        {
            guideOn = level >= 2 && !finished;
            guide.gameObject.SetActive(guideOn);
            if (guideOn) { objectiveTime = Mathf.Min(objectiveTime, 0f); Tween.Pop(guide); route ??= new RouteProfile(mission); }
        }

        public override void Tick(float dt)
        {
            if (finished || readout == null || readout.Paused) return;
            SetFish(readout.Fish);

            float p = Mathf.Clamp01(readout.Progress);
            if (Mathf.Abs(p - shownProgress) * trackW > 1f)
            {
                shownProgress = p;
                marker.anchoredPosition = new Vector2(trackX + trackW * p, marker.anchoredPosition.y);
                progressFill.rectTransform.sizeDelta = new Vector2(Mathf.Max(14f, trackW * p), 14f);
                int q = Mathf.FloorToInt(p * 4f); if (q != quarter) { quarter = q; Wake(); }
            }

            idle += dt; comboIdle += dt; objectiveTime -= dt;
            info.alpha = Mathf.MoveTowards(info.alpha, idle > IdleFade && objectiveTime <= 0f ? 0f : 1f, dt * (idle > IdleFade ? 1.8f : 8f));
            pauseGroup.alpha = Mathf.Lerp(0.62f, 1f, info.alpha);
            comboGroup.alpha = Mathf.MoveTowards(comboGroup.alpha, comboIdle > IdleFade ? 0f : 1f, dt * 2.5f);
            if (objectiveTime <= 0f && objectiveGroup.alpha > 0f) objectiveGroup.alpha = Mathf.MoveTowards(objectiveGroup.alpha, 0f, dt * 3f);

            TickToast(dt);
            var state = readout.State;
            if (state.lives != lives)
            {
                lives = state.lives;
                for (int i = 0; i < hearts.Length; i++) hearts[i].color = i < lives ? Theme.Rose : Theme.Line;
                if (lives < hearts.Length) { Tween.Kill(hearts[lives].rectTransform); Tween.Pop(hearts[lives].rectTransform, 0f, 1.8f, 0.35f); }
            }
            boostFill.rectTransform.sizeDelta = new Vector2(Mathf.Max(24f, 160f * (state.boost > 0f ? Mathf.Clamp01(state.boost / readout.Tuning.boostSeconds) : state.energy)), 18f);
            boostGroup.alpha = state.boost > 0f || state.energy >= readout.Tuning.boostMinEnergy ? 1f : 0.45f;
            if (guideOn) PlaceGuide();
            hints.Tick(dt);
        }

        void TickToast(float dt)
        {
            if (toastNode != null)
            {
                if ((toastTime -= dt) <= 0f) { Object.Destroy(toastNode.gameObject); toastNode = null; }
                return;
            }
            if (toasts.Count == 0) return;
            objectiveTime = Mathf.Min(objectiveTime, 0f); objectiveGroup.alpha = 0f;
            var (text, icon, color) = toasts.Dequeue();
            float w = Mathf.Min(CW, 860f);
            toastNode = Kit.Card(Safe, "news", (W - w) * 0.5f, 360, w, 140, 70, Theme.Paper);
            Kit.Box(toastNode, "alas", 18, 18, 104, 104, 52, Theme.Teal); Kit.Icon(toastNode, icon, color, 70, 69, 82);
            Kit.Line(toastNode, text, 44, Theme.Ink, 146, 0, w - 186, 138, TextAnchor.MiddleLeft, true);
            Tween.Pop(toastNode, 0f, 0.7f); toastTime = 2.6f;
        }

        /// <summary>A marker at the screen edge, computed from the camera direction to the path point ahead.</summary>
        void PlaceGuide()
        {
            var cam = Camera.main; if (cam == null) return;
            var s = readout.State; float z = s.position.z + 40f;
            Vector3 dir = new Vector3(route.CenterX(z), s.position.y, z) - s.position, look = cam.transform.forward; dir.y = 0f; look.y = 0f;
            float angle = Vector3.SignedAngle(look, dir, Vector3.up);
            float rad = angle * Mathf.Deg2Rad, dx = Mathf.Sin(rad), dy = Mathf.Cos(rad);
            float hx = W * 0.5f - M - 75f, hy = H * 0.5f - 420f;
            float k = Mathf.Min(hx / Mathf.Max(0.001f, Mathf.Abs(dx)), hy / Mathf.Max(0.001f, Mathf.Abs(dy)));
            guide.anchoredPosition = new Vector2(W * 0.5f + dx * k, -H * 0.5f + dy * k);
            guideArrow.localRotation = Quaternion.Euler(0, 0, -angle);
        }

        internal void Demo(string what)
        {
            if (what == "guide") OnGuide(2, default);
            else if (what == "kitten") OnKitten(mission.secret != null ? mission.secret.id : "marmalade", default, true);
            else if (what == "combo") OnCombo(4);
            else hints.Demo(what);
        }
    }
}
