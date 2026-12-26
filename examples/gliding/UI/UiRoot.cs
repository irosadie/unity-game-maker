using System;
using Example.Core;
using Example.Meta;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace Example.UI
{
    enum Page { None, Home, Hud, Results, Failed, Map, Wardrobe, Tools, Settings, Album }

    /// <summary>Owner of the canvas and navigation. Gameplay only knows IGameUi; the back button calls IGameFlow.</summary>
    sealed class UiRoot : MonoBehaviour, IGameUi
    {
        public static readonly Tweens Tween = new Tweens();
        public static UiRoot Instance { get; private set; }

        public IGameFlow Flow { get; private set; }
        public MetaService Meta { get; private set; }

        Canvas canvas;
        CanvasScaler scaler;
        Screen_ page, sheet;
        PauseScreen pause;
        Page current = Page.None, under = Page.None;
        Func<Screen_> reopenSheet;
        int language;
        Vector2Int size;
        Rect safe;
        float toastTime;
        RectTransform toast;

        // Data of the screen currently shown, for rebuilding when the size or language changes.
        MissionDefinition mission; IGlideReadout readout; MissionResult result; RewardSummary reward;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Install() => Modules.CreateUi = (go, flow) => { var ui = go.AddComponent<UiRoot>(); ui.Begin(flow); return ui; };

        /// <summary>Safe area in canvas units.</summary>
        public Rect SafeArea { get; private set; }
        public Vector2 CanvasSize { get; private set; }

        void Begin(IGameFlow flow)
        {
            Instance = this; Flow = flow;
            Meta = MetaService.Instance ?? new MetaService(new SaveStore(Application.temporaryCachePath + "/without-meta"));
            canvas = gameObject.AddComponent<Canvas>(); canvas.renderMode = RenderMode.ScreenSpaceOverlay; canvas.sortingOrder = 10;
            scaler = gameObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; scaler.referenceResolution = new Vector2(1080, 2340);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight; scaler.matchWidthOrHeight = 0.5f;
            gameObject.AddComponent<GraphicRaycaster>();
            if (EventSystem.current == null && FindAnyObjectByType<EventSystem>() == null)
            {
                var es = new GameObject("EventSystem"); es.transform.SetParent(transform.parent, false);
                es.AddComponent<EventSystem>().pixelDragThreshold = Mathf.Max(10, Mathf.RoundToInt(Screen.dpi * 0.07f));
                es.AddComponent<InputSystemUIInputModule>().AssignDefaultActions();
            }
            Measure();
            GameEvents.SettingsChanged += OnSettings;
            OnSettings();
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            DevSimulatedAds.Presenter = (_, done) => OpenSheet(() => new SimSheet(Str.SimAd, ok => done(ok ? AdOutcome.Completed : AdOutcome.Cancelled)));
            DevSimulatedStore.Presenter = (_, done) => OpenSheet(() => new SimSheet(Str.SimStore, ok => done(ok ? PurchaseStatus.Purchased : PurchaseStatus.Cancelled)));
            gameObject.AddComponent<UiTour>().Begin(this);
#endif
        }

        void OnDestroy()
        {
            GameEvents.SettingsChanged -= OnSettings;
            page?.Close(); pause?.Close(); sheet?.Close();
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            DevSimulatedAds.Presenter = null; DevSimulatedStore.Presenter = null;
#endif
            if (Instance == this) Instance = null;
        }

        void OnSettings() => Tween.Reduced = Meta.ReducedMotion;

        bool Measure()
        {
            var now = new Vector2Int(Screen.width, Screen.height); var area = Screen.safeArea;
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            // Test the notch and home indicator on a Mac: --ui-safe TOP,BOTTOM in pixels.
            if (MetaBootstrap.Arg("--ui-safe") is string cut) { var c = cut.Split(','); area.yMin += int.Parse(c[1]); area.yMax -= int.Parse(c[0]); }
#endif
            if (now == size && area == safe && language == L.Revision) return false;
            size = now; safe = area; language = L.Revision;
            float scale = Mathf.Pow(2f, 0.5f * (Mathf.Log(now.x / 1080f, 2f) + Mathf.Log(now.y / 2340f, 2f)));
            CanvasSize = new Vector2(now.x, now.y) / scale;
            SafeArea = new Rect(area.x / scale, (now.y - area.yMax) / scale, area.width / scale, area.height / scale);
            return true;
        }

        // ---------- IGameUi ----------
        public void ShowHome() { ClosePause(); Open(Page.Home); }
        public void ShowHud(MissionDefinition m, IGlideReadout r) { mission = m; readout = r; ClosePause(); Open(Page.Hud); }
        public void ShowResults(MissionResult r, RewardSummary s) { result = r; reward = s; ClosePause(); Open(Page.Results); }
        public void ShowFailed(MissionDefinition m) { mission = m; ClosePause(); Open(Page.Failed); }
        public void ShowPause(bool visible) { if (visible) { ClosePause(); pause = Mount(new PauseScreen(mission)); } else ClosePause(); }
        void ClosePause() { pause?.Close(); pause = null; }

        // ---------- navigation ----------
        public void Open(Page p)
        {
            CloseSheet();
            if (p == Page.Settings || p == Page.Map || p == Page.Album || p == Page.Tools || p == Page.Wardrobe) { if (current != p) under = current == Page.Settings ? under : current; }
            current = p;
            page?.Close();
            page = p == Page.None ? null : Mount(Make(p));
        }

        Screen_ Make(Page p) => p switch
        {
            Page.Hud => new HudScreen(mission, readout), Page.Results => new ResultsScreen(result, reward), Page.Failed => new FailScreen(mission), Page.Map => new MapScreen(),
            Page.Wardrobe => new WardrobeScreen(), Page.Tools => new ToolsScreen(), Page.Settings => new SettingsScreen(),
            Page.Album => new AlbumScreen(), _ => new HomeScreen()
        };

        T Mount<T>(T s, bool animate = true) where T : Screen_
        {
            s.Create(this, transform);
            if (animate) s.Enter();
            return s;
        }

        /// <summary>Settings opened from pause: the HUD and pause stay behind them.</summary>
        public void OpenSettings() { if (pause != null) OpenSheet(() => new SettingsScreen { Overlay = true }); else Open(Page.Settings); }

        public void OpenSheet(Func<Screen_> make)
        {
            sheet?.Close();
            reopenSheet = make; sheet = Mount(make());
        }

        public void CloseSheet() { sheet?.Close(); sheet = null; reopenSheet = null; }

        public void Back()
        {
            if (sheet != null) { if (sheet.CanBack) CloseSheet(); return; }
            if (pause != null) { Flow.SetPaused(false); return; }
            switch (current)
            {
                case Page.Hud: Flow.SetPaused(true); break;
                case Page.Results: Leave(() => Flow.GoHome()); break;
                case Page.Failed: Flow.GoHome(); break;
                case Page.Home: if (Application.platform == RuntimePlatform.Android) Application.Quit(); break;
                default: Open(under == Page.Results ? Page.Results : Page.Home); break;
            }
        }

        /// <summary>Leaving the result screen. Privacy consent is asked once here, after the first mission.</summary>
        public void Leave(Action next)
        {
            if (!Meta.NeedsConsent) { next(); return; }
            OpenSheet(() => new ConsentSheet(next));
        }

        public void StartMission(string id) => Flow.StartMission(id);

        public void Toast(string text, string icon = null)
        {
            if (toast != null) Destroy(toast.gameObject);
            float w = Mathf.Min(960f, SafeArea.width - 96f);
            toast = Kit.Node(transform, "message", SafeArea.x + (SafeArea.width - w) * 0.5f, SafeArea.y + 210f, w, 130f);
            var c = toast.gameObject.AddComponent<Canvas>(); c.overrideSorting = true; c.sortingOrder = 60;
            var group = toast.gameObject.AddComponent<CanvasGroup>(); group.blocksRaycasts = false;
            var card = Kit.Card(toast, "card", 0, 0, w, 130f, 65f, Theme.Ink, 0.25f);
            float left = icon != null ? 120f : 48f;
            if (icon != null) Kit.Icon(card, icon, icon == "fish" ? Color.white : Theme.Paper, 72f, 65f, 68f);
            var t = Kit.Label(card, text, 40, Theme.Paper, left, 0, w - left - 48f, 130f, icon != null ? TextAnchor.MiddleLeft : TextAnchor.MiddleCenter);
            Shrink(t, 120f);
            Tween.Slide(toast, toast.anchoredPosition + Vector2.up * 60f, 0.25f);
            toastTime = 2.6f;
        }

        static void Shrink(Text t, float h) { while (t.fontSize > 30 && t.preferredHeight > h) t.fontSize -= 2; }

        /// <summary>Unscaled time; while recording the step is fixed so frames can be reproduced.</summary>
        public static float Delta => Time.captureFramerate > 0 ? 1f / Time.captureFramerate : Mathf.Min(Time.unscaledDeltaTime, 0.05f);

        void Update()
        {
            float dt = Delta;
            if (Measure()) Rebuild();
            Tween.Tick(dt);
            page?.Tick(dt); pause?.Tick(dt); sheet?.Tick(dt);
            if (toast != null && (toastTime -= dt) <= 0f) { Destroy(toast.gameObject); toast = null; }
            var keys = Keyboard.current;
            if (keys != null && keys.escapeKey.wasPressedThisFrame) Back();
        }

        void Rebuild()
        {
            bool paused = pause != null; var again = reopenSheet;
            page?.Close(); ClosePause(); sheet?.Close(); sheet = null;
            if (current != Page.None) { page = Mount(Make(current), false); page.Resume(); }
            if (paused) pause = Mount(new PauseScreen(mission), false);
            if (again != null) sheet = Mount(again(), false);
        }

        internal Screen_ Current => sheet ?? (Screen_)pause ?? page;
        internal T PageAs<T>() where T : Screen_ => page as T;
    }

    /// <summary>Base of every screen. The layout is computed once on creation; a screen size change = rebuild.</summary>
    abstract class Screen_
    {
        protected const float M = 48f;
        protected UiRoot Ui;
        protected MetaService Meta => Ui.Meta;
        protected static Tweens Tween => UiRoot.Tween;
        public RectTransform Root { get; private set; }
        /// <summary>Safe area, origin top left.</summary>
        protected RectTransform Safe;
        protected CanvasGroup Group;
        /// <summary>Safe area size.</summary>
        protected float W, H;
        /// <summary>The centred content column, at most 1080 wide (tablets leave margins).</summary>
        protected float X, CW, PanelW;
        protected virtual int Order => 20;
        public virtual bool CanBack => true;

        public void Create(UiRoot ui, Transform parent)
        {
            Ui = ui;
            Root = Kit.Stretch(parent, GetType().Name);
            var c = Root.gameObject.AddComponent<Canvas>(); c.overrideSorting = true; c.sortingOrder = Order;
            Root.gameObject.AddComponent<GraphicRaycaster>();
            Group = Root.gameObject.AddComponent<CanvasGroup>();
            var s = ui.SafeArea; W = s.width; H = s.height;
            // Sheets and panels stick to the edges on phones, and become a column on tablets.
            PanelW = W < 1300f ? W : 1180f;
            CW = Mathf.Min(W - M * 2f, 1080f); X = (W - CW) * 0.5f;
            Backdrop();
            Safe = Kit.Node(Root, "safe", s.x, s.y, W, H);
            Build();
        }

        protected virtual void Backdrop() { }
        protected abstract void Build();
        public virtual void Enter() { Group.alpha = 0f; Tween.Fade(Group, 1f, 0.16f); }
        /// <summary>Rebuilt without animation.</summary>
        public virtual void Resume() { }
        public virtual void Tick(float dt) { }
        protected virtual void OnClose() { }

        public void Close()
        {
            if (Root == null) return;
            OnClose();
            Root.gameObject.SetActive(false);
            UnityEngine.Object.Destroy(Root.gameObject);
            Root = null;
        }

        protected Image Fill(Color c, bool block = true)
        {
            var img = Kit.Stretch(Root, "background").gameObject.AddComponent<Image>();
            img.color = c; img.raycastTarget = block;
            return img;
        }

        /// <summary>Full-screen header: back, title, balance.</summary>
        protected Text Header(string title, bool balance, Action back = null)
        {
            Kit.Round(Safe, "back", M, 28, 120, back ?? Ui.Back);
            float right = balance ? 300f : 0f;
            Kit.Line(Safe, title, 72, Theme.Ink, M + 156f, 24, W - M * 2f - 156f - right - 16f, 128, TextAnchor.MiddleLeft, true);
            if (!balance) return null;
            return Kit.PillFit(Safe, "fish", Color.white, Example.Meta.L.Num(Meta.Fish), W - M, 34, 108, true).text;
        }
    }
}
