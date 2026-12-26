using System.Collections;
using System.Collections.Generic;
using Acuan.Core;
using UnityEngine;

namespace Acuan.Gameplay
{
    /// <summary>Alur permainan: beranda, misi, hasil. Satu-satunya yang memanggil GameEvents.Raise* untuk misi.</summary>
    [DefaultExecutionOrder(-50)]
    public sealed class GameDirector : MonoBehaviour, IGameFlow
    {
        public GlideTuning tuning;
        public ChaseCamera chaseCamera;

        /// <summary>Diisi alat perekam supaya game bermain sendiri.</summary>
        public static bool Autoplay;
        public static GameDirector Instance { get; private set; }

        PlayerController player;
        ICharacterView character;
        INpcView recipient;
        IWorldView world;
        IFeedback feedback;
        IGameUi ui;
        RouteProfile route;
        PickupField pickups;
        GuideSystem guide;
        RoutePilot autopilot;
        readonly InputSource input = new InputSource();
        Transform stage;
        MissionDefinition mission;
        MissionResult result;
        GlideTuning runTuning;
        bool landmarkSeen, waved, busy;
        float started, slowMotion;
        float fedFish;
        CourseField course;

        public GameScreen Screen { get; private set; } = GameScreen.Boot;
        public PlayerController Player => player;
        public RouteProfile Route => route;
        public MissionDefinition Mission => mission;

        IEnumerator Start()
        {
            Instance = this;
            Application.targetFrameRate = CaptureTool.Active ? -1 : 60;
            QualitySettings.vSyncCount = 0;
            QualitySettings.globalTextureMipmapLimit = 0; // tekstur penuh di ponsel
            QualitySettings.anisotropicFiltering = AnisotropicFiltering.ForceEnable;
            UnityEngine.Screen.sleepTimeout = SleepTimeout.NeverSleep;
            if (tuning == null) tuning = ScriptableObject.CreateInstance<GlideTuning>();
            Modules.Characters ??= new FallbackCharacters();
            Modules.World ??= new FallbackWorld();
            feedback = Modules.CreateFeedback?.Invoke(new GameObject("Feedback"));
            ui = Modules.CreateUi?.Invoke(new GameObject("UI"), this);
            GameEvents.KittenFound += OnKitten;
            GameEvents.SettingsChanged += OnSettings;
            yield return null;
            // Pertama kali dibuka: langsung meluncur, tanpa menu.
            if (Modules.Meta == null || Modules.Meta.FirstRun || Autoplay) StartMission(MissionCatalog.All[0].id);
            else GoHome();
        }

        void OnDestroy()
        {
            GameEvents.KittenFound -= OnKitten;
            GameEvents.SettingsChanged -= OnSettings;
            Time.timeScale = 1f;
            if (Instance == this) Instance = null;
        }

        void ClearStage()
        {
            StopAllCoroutines();
            Time.timeScale = 1f; slowMotion = 0f;
            feedback?.Unbind();
            world?.Dispose(); world = null;
            if (stage != null) Destroy(stage.gameObject);
            if (runTuning != null) Destroy(runTuning);
            stage = new GameObject("Stage").transform;
            player = null; route = null; pickups = null; guide = null; recipient = null; result = null;
        }

        void SetScreen(GameScreen s) { Screen = s; GameEvents.RaiseScreenChanged(s); }

        // ---------- IGameFlow ----------
        public void StartMission(string missionId)
        {
            var def = MissionCatalog.Get(missionId);
            if (def == null) { Debug.LogError($"Misi tidak ada: {missionId}"); return; }
            ClearStage();
            mission = def;
            route = new RouteProfile(def);
            var meta = Modules.Meta;
            var mods = meta?.Modifiers ?? default;
            runTuning = tuning.WithModifiers(mods);

            world = Modules.World.BuildMission(route, stage);

            player = new GameObject("Player").AddComponent<PlayerController>();
            player.transform.SetParent(stage, false);
            player.Begin(route, runTuning);
            player.ReadInput = ReadInput;
            autopilot = new RoutePilot(route) { Lane = z => 0.42f * Mathf.Sin(z * 0.012f) };

            character = Modules.Characters.CreatePlayer(player.transform);
            character.SetCosmetics(meta?.Loadout ?? CosmeticLoadout.Default);
            character.ResetPose();
            character.Bind(player);

            pickups = new GameObject("Pickups").AddComponent<PickupField>();
            pickups.transform.SetParent(stage, false);
            pickups.Magnet = Mathf.Max(2f, mods.magnetRadius);
            var fishPoints = FishPlanner.Plan(route, tuning);
            course = CoursePlanner.Plan(route, tuning, fishPoints);
            player.Motor.Course = course;
            var ramps = course.Items.FindAll(i => i.kind == CourseKind.Ramp);
            Debug.Log($"ACUAN RUTE {def.id}: {course.Items.Count} benda, {ramps.Count} papan, papan pertama z={(ramps.Count > 0 ? ramps[0].position.z : 0):0}, portal pertama z={course.Items.Find(i => i.kind == CourseKind.Ring).position.z:0}");
            autopilot.Course = course;
            var courseView = new GameObject("Course").AddComponent<CourseView>();
            courseView.transform.SetParent(stage, false);
            courseView.Build(course, player);
            fedFish = 0f;
            var rewards = RewardFish.Plan(route, tuning, course);
            RewardFish.Clear(fishPoints, rewards);
            pickups.Build(route, fishPoints, rewards, player);

            recipient = Modules.Characters.CreateNpc(def.recipient, stage);
            recipient.Root.position = world.RecipientPoint;
            FaceFlat(recipient.Root, player.State.position);

            result = new MissionResult { missionId = def.id, fishTotal = pickups.Total };
            guide = new GuideSystem(route);
            landmarkSeen = false; waved = false; busy = false; started = Time.time;
            HookMotor(player.Motor);
            player.ComboState.Changed += GameEvents.RaiseComboChanged;

            chaseCamera.Follow(player, route);
            feedback?.Bind(player, character, route, chaseCamera.Camera);
            ui?.ShowHud(def, player);
            input.Reset();
            meta?.Track("mission_start", ("mission", def.id));
            SetScreen(GameScreen.Playing);
            GameEvents.RaiseMissionStarted(def);
        }

        void HookMotor(GlideMotor m)
        {
            m.Launched += (p, v) => GameEvents.RaiseLaunched(p, v);
            m.Ramped += pickups.Claim;
            m.Ringed += pickups.Claim;
            m.CanopyOpened += GameEvents.RaiseCanopyOpened;
            m.DiveStarted += GameEvents.RaiseDiveStarted;
            m.SwoopStarted += v => GameEvents.RaiseSwoopStarted(v);
            m.Finished += () => StartCoroutine(FinishRoutine());
            m.Boosted += () => GameEvents.RaiseSwoopStarted(m.State.speed);
            m.Crashed += p => { player.ComboState.AddLanding(LandingKind.Splash); Impact(m, p, LandingKind.Splash); };
            m.Slowed += p => Impact(m, p, LandingKind.Okay);
            m.Failed += () => StartCoroutine(FailRoutine());
            m.Smashed += p => Impact(m, p, LandingKind.Okay);
            m.Landed += (kind, water, speed) =>
            {
                var s = m.State;
                if (kind == LandingKind.Smooth) result.smoothLandings++;
                else if (kind == LandingKind.Okay) result.okayLandings++;
                else result.splashes++;
                player.ComboState.AddLanding(kind);
                if (pickups.TargetRadius > 0f)
                {
                    float miss = Vector2.Distance(new Vector2(s.position.x, s.position.z), new Vector2(pickups.TargetPoint.x, pickups.TargetPoint.z)) / pickups.TargetRadius;
                    if (miss <= 1f && (result.bullseye < 0f || miss < result.bullseye)) result.bullseye = miss;
                }
                GameEvents.RaiseLanded(new LandingEvent { kind = kind, position = s.position, forward = s.Forward, speed = speed, onWater = water });
            };
        }

        /// <summary>Tabrakan memakai efek, suara, dan guncangan yang sama dengan pendaratan.</summary>
        static void Impact(GlideMotor m, Vector3 p, LandingKind kind) =>
            GameEvents.RaiseLanded(new LandingEvent { kind = kind, position = p, forward = m.State.Forward, speed = m.State.speed, onWater = m.State.overWater });

        public void Boost()
        {
            if (Screen == GameScreen.Playing && player != null) player.Motor.TryBoost();
        }

        /// <summary>Untuk perekaman: pilot otomatis memajukan pemain ke z tanpa menggambar.</summary>
        public void FastForward(float z)
        {
            int guard = 0;
            while (player.Motor.State.position.z < z && player.Motor.State.mode != GlideMode.Finished && guard++ < 200000)
                player.Motor.Step(autopilot.Decide(player.Motor.State), GlideMotor.StepSize);
            player.Resync();
            chaseCamera.Follow(player, route);
        }

        public void RestartMission() { if (mission != null) StartMission(mission.id); }

        public void GoHome()
        {
            if (Screen == GameScreen.Playing || Screen == GameScreen.Paused) TrackQuit();
            ClearStage();
            mission = null;
            world = Modules.World.BuildHome(stage);
            character = Modules.Characters.CreatePlayer(stage);
            character.Root.position = world.RecipientPoint;
            character.Root.rotation = Quaternion.Euler(0f, 180f, 0f);
            character.SetCosmetics(Modules.Meta?.Loadout ?? CosmeticLoadout.Default);
            character.PlayIdle();
            var owned = Modules.Meta?.KittensOwned ?? System.Array.Empty<string>();
            for (int i = 0; i < owned.Length && i < world.KittenPoints.Length; i++)
            {
                var k = Modules.Characters.CreateKitten(owned[i], stage);
                k.transform.position = world.KittenPoints[i];
                k.transform.rotation = Quaternion.Euler(0f, 180f + (i * 47 % 70 - 35), 0f);
            }
            chaseCamera.Home(world.RecipientPoint);
            ui?.ShowHome();
            SetScreen(GameScreen.Home);
        }

        public void SetPaused(bool paused)
        {
            if (player == null || (Screen != GameScreen.Playing && Screen != GameScreen.Paused)) return;
            player.Paused = paused;
            Time.timeScale = paused ? 0f : 1f;
            input.Reset();
            ui?.ShowPause(paused);
            SetScreen(paused ? GameScreen.Paused : GameScreen.Playing);
        }

        public void SetWardrobeView(bool active, float orbitDegrees) => chaseCamera.SetWardrobe(active, orbitDegrees);
        public void PreviewCosmetics(in CosmeticLoadout loadout) => character?.SetCosmetics(loadout);

        // ---------- Loop ----------
        GlideInput ReadInput(float dt) => Autoplay ? autopilot.Decide(player.Motor.State) : input.Read(dt, Modules.Meta);

        void Update()
        {
            float dt = Time.deltaTime;
            if (player != null && Screen == GameScreen.Results && player.Motor.State.lives == 0) player.Tick(dt);
            if (player != null && Screen == GameScreen.Playing)
            {
                player.Tick(dt);
                var s = player.State;
                if (s.Airborne) result.airTime += dt;
                pickups.Tick(dt);
                // Ikan hadiah hanya mengisi turbo seperempat, supaya pemain tidak kebal terus-menerus.
                float charge = player.FishCount - player.BonusFish * 0.75f;
                if (charge > fedFish) { player.Motor.AddEnergy((charge - fedFish) * runTuning.fishEnergy); fedFish = charge; }
                var keys = UnityEngine.InputSystem.Keyboard.current;
                if (Autoplay ? s.energy > 0.6f : keys != null && (keys.leftShiftKey.wasPressedThisFrame || keys.wKey.wasPressedThisFrame || keys.upArrowKey.wasPressedThisFrame)) Boost();
                guide.Tick(s, dt);
                CheckLandmark(s);
                if (!waved && s.position.z > route.Length - 90f) { waved = true; recipient.Wave(); }
            }
            if (slowMotion > 0f)
            {
                slowMotion -= Time.unscaledDeltaTime;
                if (Screen == GameScreen.Playing) Time.timeScale = slowMotion > 0f ? 0.45f : 1f;
            }
        }

        void LateUpdate()
        {
            chaseCamera.Tick(Time.unscaledDeltaTime > 0.1f ? 0.1f : Time.deltaTime, Modules.Meta != null && Modules.Meta.ReducedMotion);
            if (world != null)
            {
                Vector3 cam = chaseCamera.transform.position;
                world.SetFocus(player != null ? player.State.position : cam, cam);
            }
        }

        void CheckLandmark(in GlideState s)
        {
            if (landmarkSeen || mission.landmark == null || !mission.landmark.Exists) return;
            float ahead = mission.landmark.z - s.position.z;
            if (ahead > 260f || ahead < 0f || !s.Airborne) return;
            landmarkSeen = true;
            GameEvents.RaiseLandmarkSeen(route.SpotPosition(mission.landmark));
        }

        IEnumerator FinishRoutine()
        {
            if (busy) yield break;
            busy = true;
            slowMotion = 0.5f;
            var m = mission;
            result.duration = Time.time - started;
            result.fishCollected = player.FishCount;
            result.maxCombo = player.ComboState.Max;
            result.kittensFound = pickups.Found.ToArray();
            result.secretFound = pickups.SecretFound;
            result.optionalDone = OptionalDone(m, result);
            GameEvents.RaiseMissionFinished(result);

            Vector3 npc = recipient.Root.position;
            chaseCamera.Finish(player.State.position + player.State.Forward * 3f, npc);
            FaceFlat(recipient.Root, player.State.position + player.State.Forward * 3f);
            character.PlayFinish(npc);
            // Hadiah disimpan sekarang, bukan setelah animasi, supaya menutup game tidak menghilangkannya.
            var reward = Modules.Meta?.CompleteMission(result) ?? new RewardSummary { baseFish = m.baseReward, collectedFish = result.fishCollected, total = m.baseReward + result.fishCollected, paws = result.Paws, newPaws = result.Paws, nextMissionId = MissionCatalog.Next(m.id)?.id };
            yield return new WaitForSeconds(0.9f);
            recipient.ReceivePackage();
            yield return new WaitForSeconds(1.3f);
            SetScreen(GameScreen.Results);
            ui?.ShowResults(result, reward);
        }

        IEnumerator FailRoutine()
        {
            if (busy) yield break;
            busy = true;
            slowMotion = 0.6f;
            Modules.Meta?.Track("mission_fail", ("mission", mission.id), ("progress", player.Progress));
            yield return new WaitForSeconds(1.4f);
            SetScreen(GameScreen.Results);
            ui?.ShowFailed(mission);
        }

        public static bool OptionalDone(MissionDefinition m, MissionResult r)
        {
            if (m.optionalGoal == null) return false;
            float n = m.optionalGoal.count;
            switch (m.optionalGoal.type)
            {
                case "smooth_landing": return r.smoothLandings >= n;
                case "fish": return r.fishCollected >= n;
                case "combo": return r.maxCombo >= n;
                case "air_time": return r.airTime >= n;
                case "bullseye": return r.bullseye >= 0f && r.bullseye <= n;
                case "all_kittens": return r.kittensFound.Length - (r.secretFound ? 1 : 0) >= m.kittens.Length;
                default: return false;
            }
        }

        void TrackQuit() => Modules.Meta?.Track("mission_quit", ("mission", mission?.id), ("progress", player != null ? player.Progress : 0f));
        void OnKitten(string id, Vector3 p, bool secret) => character?.AddPassenger(id);
        void OnSettings() { if (character != null && Modules.Meta != null) character.SetCosmetics(Modules.Meta.Loadout); }
        void OnApplicationPause(bool paused) { if (paused && Screen == GameScreen.Playing) SetPaused(true); }

        static void FaceFlat(Transform t, Vector3 point)
        {
            Vector3 d = point - t.position; d.y = 0f;
            if (d.sqrMagnitude > 0.01f) t.rotation = Quaternion.LookRotation(d);
        }
    }
}
