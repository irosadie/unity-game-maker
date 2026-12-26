using System;
using UnityEngine;

namespace Acuan.Core
{
    /// <summary>
    /// Titik sambung antar modul. Setiap modul mendaftarkan implementasinya dengan
    /// [RuntimeInitializeOnLoadMethod(BeforeSceneLoad)]. Bila kosong, Gameplay memakai pengganti sederhana,
    /// jadi game selalu bisa dijalankan walau satu modul belum ada.
    /// </summary>
    public static class Modules
    {
        public static ICharacterFactory Characters;
        public static IWorldFactory World;
        public static IMetaService Meta;
        /// <summary>Dibuat sekali saat boot; menempelkan komponen suara, partikel, dan getar.</summary>
        public static Func<GameObject, IFeedback> CreateFeedback;
        /// <summary>Dibuat sekali saat boot; membangun seluruh layar.</summary>
        public static Func<GameObject, IGameFlow, IGameUi> CreateUi;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Clear() { Characters = null; World = null; Meta = null; CreateFeedback = null; CreateUi = null; }
    }

    // ---------- Characters ----------
    [Serializable]
    public struct CosmeticLoadout
    {
        public string fur, board, canopy, hat, trail;
        public static CosmeticLoadout Default => new CosmeticLoadout { fur = "oranye", board = "kelapa", canopy = "karamel", hat = "none", trail = "buih" };
    }

    public interface ICharacterFactory
    {
        /// <summary>Tokoh lengkap: kucing, papan, paralayang. Titik asal = tengah papan di permukaan, hadap +Z.</summary>
        ICharacterView CreatePlayer(Transform parent);
        /// <summary>Titik asal di telapak kaki, hadap +Z. Id lihat NpcIds. Sudah punya animasi diam.</summary>
        INpcView CreateNpc(string npcId, Transform parent);
        /// <summary>Anak kucing duduk melambai minta dijemput. Titik asal di dasar.</summary>
        GameObject CreateKitten(string kittenId, Transform parent);
    }

    public interface ICharacterView
    {
        Transform Root { get; }
        /// <summary>Transform kepala, dipakai kamera hasil dan lemari.</summary>
        Transform Head { get; }
        /// <summary>Ujung kiri dan kanan kanopi, dipakai jejak angin.</summary>
        Transform LeftTip { get; }
        Transform RightTip { get; }
        void Bind(IGlideReadout readout);
        void SetCosmetics(in CosmeticLoadout loadout);
        /// <summary>Anak kucing ikut berbaris di papan dan ikut miring.</summary>
        void AddPassenger(string kittenId);
        void ClearPassengers();
        /// <summary>Selebrasi menghadap titik ini lalu menyerahkan paket.</summary>
        void PlayFinish(Vector3 lookAt);
        /// <summary>Pose santai untuk dermaga dan lemari (duduk seperti roti, ekor bergoyang).</summary>
        void PlayIdle();
        /// <summary>Kembali ke pose meluncur untuk misi baru.</summary>
        void ResetPose();
    }

    public interface INpcView
    {
        Transform Root { get; }
        /// <summary>Melambai saat pemain mendekat.</summary>
        void Wave();
        /// <summary>Reaksi menerima paket (1,5 - 2,5 detik).</summary>
        void ReceivePackage();
    }

    // ---------- World ----------
    public interface IWorldFactory
    {
        /// <summary>Membangun dunia misi. Termasuk langit, kabut, cahaya, air, daratan, tumbuhan, landmark, dermaga tujuan.</summary>
        IWorldView BuildMission(RouteProfile route, Transform parent);
        /// <summary>Dermaga (beranda). Kucing utama duduk di titik asal menghadap kamera di arah -Z.</summary>
        IWorldView BuildHome(Transform parent);
        /// <summary>"fish", "package". Bahan dan mesh dipakai bersama.</summary>
        GameObject CreateProp(string propId, Transform parent);
    }

    public interface IWorldView
    {
        /// <summary>Titik berdiri penerima: (CenterX(Length) + 2.6, lantai dermaga, Length + 8). Tokoh berhenti di sekitar Length + 4. Di beranda: titik kucing utama.</summary>
        Vector3 RecipientPoint { get; }
        /// <summary>Titik duduk anak kucing di beranda; kosong untuk misi.</summary>
        Vector3[] KittenPoints { get; }
        /// <summary>Dipanggil tiap frame: mengatur potongan yang aktif dan benda jauh.</summary>
        void SetFocus(Vector3 player, Vector3 camera);
        void Dispose();
    }

    // ---------- Feedback ----------
    public interface IFeedback
    {
        /// <summary>Awal misi. Efek dipasang mengikuti pemain.</summary>
        void Bind(IGlideReadout readout, ICharacterView character, IRouteSurface route, Camera camera);
        void Unbind();
    }

    // ---------- UI ----------
    public interface IGameUi
    {
        void ShowHome();
        void ShowHud(MissionDefinition mission, IGlideReadout readout);
        void ShowResults(MissionResult result, RewardSummary reward);
        void ShowPause(bool visible);
        /// <summary>Nyawa habis.</summary>
        void ShowFailed(MissionDefinition mission);
    }

    /// <summary>Diimplementasikan Gameplay, dipanggil tombol UI.</summary>
    public interface IGameFlow
    {
        void StartMission(string missionId);
        void RestartMission();
        void GoHome();
        void SetPaused(bool paused);
        /// <summary>Menyalakan boost bila energinya cukup.</summary>
        void Boost();
        /// <summary>Kamera beranda mendekat ke Tokoh dan berputar, untuk layar lemari.</summary>
        void SetWardrobeView(bool active, float orbitDegrees);
        /// <summary>Mengenakan kostum pada Tokoh tanpa menyimpan.</summary>
        void PreviewCosmetics(in CosmeticLoadout loadout);
    }

    // ---------- Meta ----------
    public interface IMetaService
    {
        GlideModifiers Modifiers { get; }
        CosmeticLoadout Loadout { get; }
        bool FirstRun { get; }
        bool ReducedMotion { get; }
        bool HapticsOn { get; }
        /// <summary>Mode ketuk untuk mengunci tukikan, pengganti menahan jari.</summary>
        bool TapToHold { get; }
        /// <summary>0,5 - 2; 1 = normal.</summary>
        float SteerSensitivity { get; }
        /// <summary>0..1</summary>
        float MusicVolume { get; }
        float SfxVolume { get; }
        /// <summary>Anak kucing yang sudah ditemukan, untuk beranda.</summary>
        string[] KittensOwned { get; }
        /// <summary>Menghitung hadiah, menyimpan progres, dan mengembalikan rinciannya. Dipanggil tepat satu kali per misi selesai.</summary>
        RewardSummary CompleteMission(MissionResult result);
        void Track(string eventName, params (string key, object value)[] properties);
    }

    [Serializable]
    public struct RewardSummary
    {
        public int baseFish, collectedFish, comboBonus, total;
        /// <summary>Jejak kaki baru yang didapat kali ini.</summary>
        public int newPaws;
        public int paws;
        public bool worldUnlocked;
        public string nextMissionId;
        public string rewardId;
    }
}
