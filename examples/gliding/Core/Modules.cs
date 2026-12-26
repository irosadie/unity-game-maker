using System;
using UnityEngine;

namespace Example.Core
{
    /// <summary>
    /// Connection point between modules. Each module registers its implementation with
    /// [RuntimeInitializeOnLoadMethod(BeforeSceneLoad)]. When empty, Gameplay uses a simple stand-in,
    /// so the game always runs even if one module does not exist yet.
    /// </summary>
    public static class Modules
    {
        public static ICharacterFactory Characters;
        public static IWorldFactory World;
        public static IMetaService Meta;
        /// <summary>Created once at boot; attaches the sound, particle and vibration components.</summary>
        public static Func<GameObject, IFeedback> CreateFeedback;
        /// <summary>Created once at boot; builds all screens.</summary>
        public static Func<GameObject, IGameFlow, IGameUi> CreateUi;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Clear() { Characters = null; World = null; Meta = null; CreateFeedback = null; CreateUi = null; }
    }

    // ---------- Characters ----------
    [Serializable]
    public struct CosmeticLoadout
    {
        public string fur, board, canopy, hat, trail;
        public static CosmeticLoadout Default => new CosmeticLoadout { fur = "orange", board = "coconut", canopy = "caramel", hat = "none", trail = "foam" };
    }

    public interface ICharacterFactory
    {
        /// <summary>The complete Hero: cat, board, paraglider. Origin = centre of the board on the surface, facing +Z.</summary>
        ICharacterView CreatePlayer(Transform parent);
        /// <summary>Origin at the soles of the feet, facing +Z. For ids see NpcIds. Already has an idle animation.</summary>
        INpcView CreateNpc(string npcId, Transform parent);
        /// <summary>A sitting kitten waving to be picked up. Origin at the base.</summary>
        GameObject CreateKitten(string kittenId, Transform parent);
    }

    public interface ICharacterView
    {
        Transform Root { get; }
        /// <summary>Head transform, used by the result camera and the wardrobe.</summary>
        Transform Head { get; }
        /// <summary>Left and right canopy tips, used by the wind trails.</summary>
        Transform LeftTip { get; }
        Transform RightTip { get; }
        void Bind(IGlideReadout readout);
        void SetCosmetics(in CosmeticLoadout loadout);
        /// <summary>Kittens line up on the board and lean along.</summary>
        void AddPassenger(string kittenId);
        void ClearPassengers();
        /// <summary>Celebrates facing this point, then hands over the package.</summary>
        void PlayFinish(Vector3 lookAt);
        /// <summary>Relaxed pose for the pier and the wardrobe (sits like a loaf, tail swaying).</summary>
        void PlayIdle();
        /// <summary>Back to the gliding pose for a new mission.</summary>
        void ResetPose();
    }

    public interface INpcView
    {
        Transform Root { get; }
        /// <summary>Waves when the player gets close.</summary>
        void Wave();
        /// <summary>Reaction to receiving the package (1.5 - 2.5 seconds).</summary>
        void ReceivePackage();
    }

    // ---------- World ----------
    public interface IWorldFactory
    {
        /// <summary>Builds the mission world. Includes sky, fog, light, water, land, plants, landmark and destination pier.</summary>
        IWorldView BuildMission(RouteProfile route, Transform parent);
        /// <summary>The pier (home). The main cat sits at the origin facing the camera in the -Z direction.</summary>
        IWorldView BuildHome(Transform parent);
        /// <summary>"fish", "package". Material and mesh are shared.</summary>
        GameObject CreateProp(string propId, Transform parent);
    }

    public interface IWorldView
    {
        /// <summary>Where the receiver stands: (CenterX(Length) + 2.6, pier floor, Length + 8). The Hero stops around Length + 4. At home: the main cat's point.</summary>
        Vector3 RecipientPoint { get; }
        /// <summary>Kitten seats at home; empty for missions.</summary>
        Vector3[] KittenPoints { get; }
        /// <summary>Called every frame: manages active chunks and distant objects.</summary>
        void SetFocus(Vector3 player, Vector3 camera);
        void Dispose();
    }

    // ---------- Feedback ----------
    public interface IFeedback
    {
        /// <summary>Mission start. Effects are attached to follow the player.</summary>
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
        /// <summary>Out of lives.</summary>
        void ShowFailed(MissionDefinition mission);
    }

    /// <summary>Implemented by Gameplay, called by UI buttons.</summary>
    public interface IGameFlow
    {
        void StartMission(string missionId);
        void RestartMission();
        void GoHome();
        void SetPaused(bool paused);
        /// <summary>Starts the boost when there is enough energy.</summary>
        void Boost();
        /// <summary>The home camera moves in on the Hero and circles, for the wardrobe screen.</summary>
        void SetWardrobeView(bool active, float orbitDegrees);
        /// <summary>Puts a costume on the Hero without saving it.</summary>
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
        /// <summary>Tap mode that latches the dive, instead of holding a finger.</summary>
        bool TapToHold { get; }
        /// <summary>0,5 - 2; 1 = normal.</summary>
        float SteerSensitivity { get; }
        /// <summary>0..1</summary>
        float MusicVolume { get; }
        float SfxVolume { get; }
        /// <summary>Kittens already found, for the home screen.</summary>
        string[] KittensOwned { get; }
        /// <summary>Calculates rewards, saves progress and returns the breakdown. Called exactly once per finished mission.</summary>
        RewardSummary CompleteMission(MissionResult result);
        void Track(string eventName, params (string key, object value)[] properties);
    }

    [Serializable]
    public struct RewardSummary
    {
        public int baseFish, collectedFish, comboBonus, total;
        /// <summary>New paw prints earned this time.</summary>
        public int newPaws;
        public int paws;
        public bool worldUnlocked;
        public string nextMissionId;
        public string rewardId;
    }
}
