using System;
using UnityEngine;

namespace Example.Core
{
    /// <summary>
    /// All game events (FeedbackBus in the PRD). Only Gameplay calls Raise*;
    /// other modules just subscribe and must unsubscribe in OnDestroy.
    /// </summary>
    public static class GameEvents
    {
        public static event Action<MissionDefinition> MissionStarted;
        public static event Action<MissionResult> MissionFinished;
        /// <summary>position, velocity</summary>
        public static event Action<Vector3, float> Launched;
        public static event Action CanopyOpened;
        public static event Action DiveStarted;
        /// <summary>speed when the upswing starts</summary>
        public static event Action<float> SwoopStarted;
        public static event Action<LandingEvent> Landed;
        /// <summary>position, index in the string (0, 1, 2, ...) for the scale</summary>
        public static event Action<Vector3, int> FishCollected;
        /// <summary>kitten id, position, secret or not</summary>
        public static event Action<string, Vector3, bool> KittenFound;
        public static event Action<int> ComboChanged;
        /// <summary>1 = fireflies, 2 = screen edge marker, 0 = done. Vector = world direction towards the path.</summary>
        public static event Action<int, Vector3> GuideChanged;
        public static event Action<Vector3> LandmarkSeen;
        public static event Action<GameScreen> ScreenChanged;
        public static event Action SettingsChanged;

        public static void RaiseMissionStarted(MissionDefinition m) => MissionStarted?.Invoke(m);
        public static void RaiseMissionFinished(MissionResult r) => MissionFinished?.Invoke(r);
        public static void RaiseLaunched(Vector3 p, float speed) => Launched?.Invoke(p, speed);
        public static void RaiseCanopyOpened() => CanopyOpened?.Invoke();
        public static void RaiseDiveStarted() => DiveStarted?.Invoke();
        public static void RaiseSwoopStarted(float speed) => SwoopStarted?.Invoke(speed);
        public static void RaiseLanded(in LandingEvent e) => Landed?.Invoke(e);
        public static void RaiseFishCollected(Vector3 p, int streak) => FishCollected?.Invoke(p, streak);
        public static void RaiseKittenFound(string id, Vector3 p, bool secret) => KittenFound?.Invoke(id, p, secret);
        public static void RaiseComboChanged(int combo) => ComboChanged?.Invoke(combo);
        public static void RaiseGuideChanged(int level, Vector3 dir) => GuideChanged?.Invoke(level, dir);
        public static void RaiseLandmarkSeen(Vector3 p) => LandmarkSeen?.Invoke(p);
        public static void RaiseScreenChanged(GameScreen s) => ScreenChanged?.Invoke(s);
        /// <summary>Called by the Meta module after settings or costume change.</summary>
        public static void RaiseSettingsChanged() => SettingsChanged?.Invoke();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Clear()
        {
            MissionStarted = null; MissionFinished = null; Launched = null; CanopyOpened = null; DiveStarted = null;
            SwoopStarted = null; Landed = null; FishCollected = null; KittenFound = null; ComboChanged = null;
            GuideChanged = null; LandmarkSeen = null; ScreenChanged = null; SettingsChanged = null;
        }
    }

    public struct LandingEvent
    {
        public LandingKind kind;
        public Vector3 position;
        public Vector3 forward;
        public float speed;
        public bool onWater;
    }

    /// <summary>Raw result of one mission, before the economy calculates rewards.</summary>
    [Serializable]
    public sealed class MissionResult
    {
        public string missionId;
        public float duration;
        public int fishCollected, fishTotal;
        public int smoothLandings, okayLandings, splashes;
        public int maxCombo;
        public float airTime;
        /// <summary>Landing distance to the target centre divided by the radius. Negative when never landed on the target.</summary>
        public float bullseye = -1f;
        public string[] kittensFound = Array.Empty<string>();
        public bool secretFound;
        public bool optionalDone;
        public int Paws => 1 + (optionalDone ? 1 : 0) + (secretFound ? 1 : 0);
    }

    public enum GameScreen { Boot, Home, Playing, Paused, Results }
}
