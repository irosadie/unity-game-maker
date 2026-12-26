using UnityEngine.UIElements;

namespace Example.Presentation.News
{
    /// <summary>Connects the news panel of Menu.uxml to its view model.</summary>
    public static class NewsView
    {
        public static void Bind(VisualElement panel, NewsViewModel viewModel)
        {
            panel.dataSource = viewModel;
            panel.Q<Button>("news-notify").clicked += viewModel.AskForNotifications;

            var rows = panel.Q("news-rows");
            viewModel.Changed += Fill;
            Fill();

            void Fill()
            {
                rows.Clear();
                foreach (var item in viewModel.Items)
                {
                    var card = new VisualElement();
                    card.AddToClassList("card");
                    card.AddToClassList("card--stacked");
                    // Written in the panel by a person; shown as plain text, never as markup.
                    card.Add(Text(item.Title, "card__name"));
                    card.Add(Text(item.Body, "card__text"));
                    rows.Add(card);
                }
            }
        }

        private static Label Text(string text, string style)
        {
            var label = new Label(text) { enableRichText = false };
            label.AddToClassList(style);
            return label;
        }
    }
}
