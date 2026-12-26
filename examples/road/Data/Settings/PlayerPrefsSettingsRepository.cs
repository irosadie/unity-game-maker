using Example.Domain.Localization;
using Example.Domain.Settings;
using Example.Domain.Weather;
using UnityEngine;

namespace Example.Data.Settings
{
    public sealed class PlayerPrefsSettingsRepository : ISettingsRepository
    {
        private const string EasyDriving = "settings.easy_driving";
        private const string SoundOn = "settings.sound_on";
        private const string DashboardView = "settings.dashboard_view";
        private const string Steering = "settings.steering";
        private const string Weather = "settings.weather";
        private const string Level = "settings.level";
        private const string LanguageKey = "settings.language";

        public GameSettings Load() => new()
        {
            EasyDriving = PlayerPrefs.GetInt(EasyDriving, 1) == 1,
            Level = Mathf.Max(0, PlayerPrefs.GetInt(Level, 0)),
            SoundOn = PlayerPrefs.GetInt(SoundOn, 1) == 1,
            Language = (Language)Mathf.Clamp(PlayerPrefs.GetInt(LanguageKey, 0), 0, (int)Language.Indonesian),
            DashboardView = PlayerPrefs.GetInt(DashboardView, 0) == 1,
            Steering = (SteeringMode)Mathf.Clamp(PlayerPrefs.GetInt(Steering, 0), 0, (int)SteeringMode.Touch),
            Weather = (WeatherChoice)Mathf.Clamp(PlayerPrefs.GetInt(Weather, 0), 0, (int)WeatherChoice.Fog)
        };

        public void Save(GameSettings settings)
        {
            PlayerPrefs.SetInt(EasyDriving, settings.EasyDriving ? 1 : 0);
            PlayerPrefs.SetInt(SoundOn, settings.SoundOn ? 1 : 0);
            PlayerPrefs.SetInt(DashboardView, settings.DashboardView ? 1 : 0);
            PlayerPrefs.SetInt(Steering, (int)settings.Steering);
            PlayerPrefs.SetInt(Weather, (int)settings.Weather);
            PlayerPrefs.SetInt(Level, settings.Level);
            PlayerPrefs.SetInt(LanguageKey, (int)settings.Language);
            PlayerPrefs.Save();
        }
    }
}
