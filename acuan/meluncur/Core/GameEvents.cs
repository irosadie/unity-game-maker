using System;
using UnityEngine;

namespace Acuan.Core
{
    /// <summary>
    /// Semua kejadian permainan (FeedbackBus di PRD). Hanya Gameplay yang memanggil Raise*;
    /// modul lain cukup berlangganan dan wajib berhenti berlangganan di OnDestroy.
    /// </summary>
    public static class GameEvents
    {
        public static event Action<MissionDefinition> MissionStarted;
        public static event Action<MissionResult> MissionFinished;
        /// <summary>posisi, kecepatan</summary>
        public static event Action<Vector3, float> Launched;
        public static event Action CanopyOpened;
        public static event Action DiveStarted;
        /// <summary>kecepatan saat mulai mengayun naik</summary>
        public static event Action<float> SwoopStarted;
        public static event Action<LandingEvent> Landed;
        /// <summary>posisi, urutan dalam rangkaian (0, 1, 2, ...) untuk tangga nada</summary>
        public static event Action<Vector3, int> FishCollected;
        /// <summary>id anak kucing, posisi, rahasia atau bukan</summary>
        public static event Action<string, Vector3, bool> KittenFound;
        public static event Action<int> ComboChanged;
        /// <summary>1 = kunang-kunang, 2 = penanda tepi layar, 0 = selesai. Vector = arah dunia menuju jalur.</summary>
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
        /// <summary>Dipanggil modul Meta setelah pengaturan atau kostum berubah.</summary>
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

    /// <summary>Hasil mentah satu misi, sebelum ekonomi menghitung hadiah.</summary>
    [Serializable]
    public sealed class MissionResult
    {
        public string missionId;
        public float duration;
        public int fishCollected, fishTotal;
        public int smoothLandings, okayLandings, splashes;
        public int maxCombo;
        public float airTime;
        /// <summary>Jarak pendaratan ke pusat sasaran dibagi radius. Negatif bila tidak pernah mendarat di sasaran.</summary>
        public float bullseye = -1f;
        public string[] kittensFound = Array.Empty<string>();
        public bool secretFound;
        public bool optionalDone;
        public int Paws => 1 + (optionalDone ? 1 : 0) + (secretFound ? 1 : 0);
    }

    public enum GameScreen { Boot, Home, Playing, Paused, Results }
}
