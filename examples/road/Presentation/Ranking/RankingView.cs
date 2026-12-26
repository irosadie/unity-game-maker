using Example.Domain.Localization;
using System;
using UnityEngine.UIElements;

namespace Example.Presentation.Ranking
{
    /// <summary>Connects the ranking panel of Menu.uxml to its view model.</summary>
    public static class RankingView
    {
        /// <param name="typing">Told when the name field gets or loses the keyboard.</param>
        public static void Bind(VisualElement panel, RankingViewModel viewModel, Action<bool> typing)
        {
            panel.dataSource = viewModel;

            var name = panel.Q<TextField>("player-name");
            name.maxLength = Domain.Progress.PlayerProgress.NameLength;
            name.SetValueWithoutNotify(viewModel.Name);
            name.RegisterCallback<FocusInEvent>(_ => typing(true));
            name.RegisterCallback<FocusOutEvent>(_ =>
            {
                typing(false);
                viewModel.Rename(name.value);
                name.SetValueWithoutNotify(viewModel.Name);
            });

            panel.Q<Button>("sign-in").clicked += () => _ = viewModel.SignIn();
            panel.Q<Button>("sign-out").clicked += () => _ = viewModel.SignOut();
            panel.Q<Button>("delete-account").clicked += () => _ = viewModel.DeleteAccount();
            var local = panel.Q<Button>("ranking-local");
            var online = panel.Q<Button>("ranking-online");
            local.clicked += () => viewModel.ShowOnline(false);
            online.clicked += () => viewModel.ShowOnline(true);

            var levels = panel.Q("ranking-levels");
            levels.Clear();
            for (var i = 0; i < viewModel.LevelCount; i++)
            {
                var level = i;
                var choice = new Button(() => viewModel.Show(level)) { name = $"ranking-{i + 1}", text = (i + 1).ToString(), focusable = false };
                choice.AddToClassList("button");
                choice.AddToClassList("choice");
                choice.AddToClassList("choice--level");
                levels.Add(choice);
            }

            var rows = panel.Q("ranking-rows");
            viewModel.Changed += Fill;
            Fill();

            void Fill()
            {
                for (var i = 0; i < levels.childCount; i++) levels[i].EnableInClassList("choice--selected", viewModel.Level == i);
                local.EnableInClassList("choice--selected", !viewModel.ShowingOnline);
                online.EnableInClassList("choice--selected", viewModel.ShowingOnline);
                rows.Clear();
                foreach (var row in viewModel.Rows)
                {
                    var line = new VisualElement();
                    line.AddToClassList("card");
                    line.EnableInClassList("card--selected", row.IsMe);
                    line.Add(Text(row.Place.ToString(), "rank__place"));
                    line.Add(Text(row.Name, "rank__name"));
                    line.Add(Text(Loc.T("ranking.stars", row.Stars), "card__text"));
                    line.Add(Text(row.Time, "rank__time"));
                    rows.Add(line);
                }
            }
        }

        private static Label Text(string text, string style)
        {
            // Names on the shared board come from other players: plain text, never markup.
            var label = new Label(text) { enableRichText = false };
            label.AddToClassList(style);
            return label;
        }
    }
}
