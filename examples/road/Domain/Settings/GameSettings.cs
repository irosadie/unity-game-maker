using Example.Domain.Localization;
using Example.Domain.Weather;

namespace Example.Domain.Settings
{
    /// <summary>How the player steers on a touch device.</summary>
    public enum SteeringMode
    {
        /// <summary>Two arrow buttons.</summary>
        Buttons,

        /// <summary>A round wheel turned with the thumb.</summary>
        Wheel,

        /// <summary>Tilting the device like a wheel.</summary>
        Tilt,

        /// <summary>Holding the left or right half of the screen.</summary>
        Touch
    }

    /// <summary>Player choices that survive a restart.</summary>
    public sealed class GameSettings
    {
        /// <summary>Automatic gas and help with steering.</summary>
        public bool EasyDriving { get; set; } = true;

        public bool SoundOn { get; set; } = true;

        public Language Language { get; set; } = Language.English;

        /// <summary>Look from the driver's seat instead of from behind the truck.</summary>
        public bool DashboardView { get; set; }

        /// <summary>The level to play, counted from zero.</summary>
        public int Level { get; set; }

        public SteeringMode Steering { get; set; } = SteeringMode.Buttons;

        public WeatherChoice Weather { get; set; } = WeatherChoice.Auto;
    }

    public interface ISettingsRepository
    {
        GameSettings Load();
        void Save(GameSettings settings);
    }
}
