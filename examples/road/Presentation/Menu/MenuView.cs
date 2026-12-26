using Example.Domain.Localization;
using Example.Presentation.Common;
using System;
using Example.Domain.Settings;
using Example.Domain.Weather;
using Example.Presentation.Garage;
using Example.Presentation.Goals;
using Example.Presentation.News;
using Example.Presentation.Ranking;
using UnityEngine;
using UnityEngine.UIElements;

namespace Example.Presentation.Menu
{
    /// <summary>Connects Menu.uxml to its view model.</summary>
    [RequireComponent(typeof(UIDocument))]
    public sealed class MenuView : MonoBehaviour
    {
        public void Bind(MenuViewModel viewModel, GarageViewModel garage, GoalsViewModel goals, RankingViewModel ranking,
            NewsViewModel news)
        {
            var root = GetComponent<UIDocument>().rootVisualElement;
            root.Localize();
            root.dataSource = viewModel;
            // Keys have their own meaning here; a focused button would act on Enter a second time.
            root.Query<Button>().ForEach(button => button.focusable = false);
            root.Q<Button>("start-easy").clicked += viewModel.StartEasy;
            root.Q<Button>("start-simulator").clicked += viewModel.StartSimulator;
            root.Q<Button>("pause").clicked += viewModel.Pause;
            root.Q<Button>("camera").clicked += viewModel.ToggleView;
            root.Q<Button>("resume").clicked += viewModel.Resume;
            root.Q<Button>("restart").clicked += viewModel.Restart;
            root.Q<Button>("mode").clicked += viewModel.ToggleMode;
            root.Q<Button>("sound").clicked += viewModel.ToggleSound;
            root.Q<Button>("start-settings").clicked += viewModel.OpenSettings;
            root.Q<Button>("pause-settings").clicked += viewModel.OpenSettings;
            root.Q<Button>("settings-close").clicked += viewModel.CloseSettings;

            root.Q<Button>("open-garage").clicked += () => viewModel.OpenPanel(MenuPanel.Garage);
            root.Q<Button>("open-goals").clicked += () => viewModel.OpenPanel(MenuPanel.Goals);
            root.Q<Button>("open-ranking").clicked += () => viewModel.OpenPanel(MenuPanel.Ranking);
            root.Q<Button>("open-news").clicked += () => viewModel.OpenPanel(MenuPanel.News);
            foreach (var close in new[] { "garage-close", "goals-close", "ranking-close", "news-close" })
                root.Q<Button>(close).clicked += viewModel.ClosePanel;

            // Each panel has its own view model below the shade that the menu shows and hides.
            GarageView.Bind(root.Q("garage-panel"), garage);
            GoalsView.Bind(root.Q("goals-panel"), goals);
            RankingView.Bind(root.Q("ranking-panel"), ranking, typing => viewModel.Typing = typing);
            root.Q<Button>("open-goals").dataSource = goals;
            NewsView.Bind(root.Q("news-panel"), news);
            root.Q<Button>("open-news").dataSource = news;

            var levels = root.Q("levels");
            levels.Clear();
            for (var i = 0; i < viewModel.LevelCount; i++)
            {
                var level = i;
                var choice = new Button { name = $"level-{i + 1}", text = viewModel.LevelLabel(i), focusable = false };
                choice.AddToClassList("button");
                choice.AddToClassList("choice");
                choice.AddToClassList("choice--level");
                levels.Add(choice);
                choice.clicked += () => viewModel.SelectLevel(level);
                choice.EnableInClassList("choice--selected", viewModel.Level == level);
                choice.SetEnabled(viewModel.IsUnlocked(level));
            }

            foreach (SteeringMode steering in Enum.GetValues(typeof(SteeringMode)))
            {
                var choice = root.Q<Button>($"steering-{steering.ToString().ToLowerInvariant()}");
                choice.clicked += () => viewModel.SelectSteering(steering);
                viewModel.SettingsChanged += Highlight;
                void Highlight() => choice.EnableInClassList("choice--selected", viewModel.Steering == steering);
                Highlight();
            }

            foreach (Language language in Enum.GetValues(typeof(Language)))
            {
                var choice = root.Q<Button>($"language-{language.ToString().ToLowerInvariant()}");
                choice.clicked += () => viewModel.SelectLanguage(language);
                choice.EnableInClassList("choice--selected", Loc.Language == language);
            }

            foreach (WeatherChoice weather in Enum.GetValues(typeof(WeatherChoice)))
            {
                var choice = root.Q<Button>($"weather-{weather.ToString().ToLowerInvariant()}");
                choice.clicked += () => viewModel.SelectWeather(weather);
                viewModel.SettingsChanged += Highlight;
                void Highlight() => choice.EnableInClassList("choice--selected", viewModel.Weather == weather);
                Highlight();
            }
        }
    }
}
