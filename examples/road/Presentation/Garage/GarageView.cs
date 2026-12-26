using System;
using Example.Domain.Progress;
using UnityEngine.UIElements;

namespace Example.Presentation.Garage
{
    /// <summary>Connects the garage panel of Menu.uxml to its view model.</summary>
    public static class GarageView
    {
        public static void Bind(VisualElement panel, GarageViewModel viewModel)
        {
            panel.dataSource = viewModel;
            foreach (GarageSlot slot in Enum.GetValues(typeof(GarageSlot)))
                panel.Q<Button>($"garage-{slot.ToString().ToLowerInvariant()}").clicked += () => viewModel.Show(slot);

            var shelf = panel.Q<ScrollView>("garage-shelf");
            viewModel.Changed += Fill;
            Fill();

            void Fill()
            {
                foreach (GarageSlot slot in Enum.GetValues(typeof(GarageSlot)))
                    panel.Q<Button>($"garage-{slot.ToString().ToLowerInvariant()}").EnableInClassList("choice--selected", viewModel.Tab == slot);

                shelf.Clear();
                foreach (var row in viewModel.Rows)
                {
                    var card = new VisualElement();
                    card.AddToClassList("card");
                    card.EnableInClassList("card--selected", row.Selected);

                    var words = new VisualElement();
                    words.AddToClassList("card__words");
                    words.Add(Text(row.Name, "card__name"));
                    words.Add(Text(row.Description, "card__text"));
                    card.Add(words);

                    var id = row.Id;
                    var button = new Button(() => viewModel.Pick(id)) { name = $"buy-{id}", text = row.Action, focusable = false };
                    button.AddToClassList("button");
                    button.AddToClassList("card__button");
                    button.SetEnabled(row.Available);
                    card.Add(button);
                    shelf.Add(card);
                }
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
