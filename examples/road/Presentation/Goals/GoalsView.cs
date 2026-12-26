using Example.Domain.Localization;
using System.Collections.Generic;
using UnityEngine.UIElements;

namespace Example.Presentation.Goals
{
    /// <summary>Connects the quests and achievements panel of Menu.uxml to its view model.</summary>
    public static class GoalsView
    {
        public static void Bind(VisualElement panel, GoalsViewModel viewModel)
        {
            panel.dataSource = viewModel;
            var quests = panel.Q("quests");
            var achievements = panel.Q<ScrollView>("achievements");
            viewModel.Changed += Fill;
            Fill();

            void Fill()
            {
                List(quests, viewModel.Quests);
                List(achievements.contentContainer, viewModel.Achievements);
            }
        }

        private static void List(VisualElement holder, IReadOnlyList<GoalRow> rows)
        {
            holder.Clear();
            foreach (var row in rows)
            {
                var card = new VisualElement();
                card.AddToClassList("card");
                card.EnableInClassList("card--selected", row.Done);

                var words = new VisualElement();
                words.AddToClassList("card__words");
                words.Add(Text(row.Name, "card__name"));
                if (row.Description.Length > 0) words.Add(Text(row.Description, "card__text"));
                card.Add(words);

                var side = new VisualElement();
                side.AddToClassList("card__side");
                side.Add(Text(row.Progress, "card__progress"));
                side.Add(Text(Loc.T("goals.reward", row.Reward), "card__reward"));
                card.Add(side);
                holder.Add(card);
            }
        }

        private static Label Text(string text, string style)
        {
            var label = new Label(text);
            label.AddToClassList(style);
            return label;
        }
    }
}
