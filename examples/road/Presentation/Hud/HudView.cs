using Example.Presentation.Common;
using UnityEngine;
using UnityEngine.UIElements;

namespace Example.Presentation.Hud
{
    /// <summary>Connects Hud.uxml to its view model. Contains no game rules.</summary>
    [RequireComponent(typeof(UIDocument))]
    public sealed class HudView : MonoBehaviour
    {
        public bool Visible
        {
            set => GetComponent<UIDocument>().rootVisualElement.style.display = value ? DisplayStyle.Flex : DisplayStyle.None;
        }

        public void Bind(HudViewModel viewModel)
        {
            var root = GetComponent<UIDocument>().rootVisualElement;
            root.Localize();
            root.dataSource = viewModel;
            root.Q<MiniMap>().Map = viewModel.Map;
            var hud = root.Q("hud");
            void Arrange(bool dashboard) => hud.EnableInClassList("hud--dashboard", dashboard);
            viewModel.DashboardChanged += Arrange;
            Arrange(viewModel.Dashboard);
            // Keys have their own meaning here; a focused button would act on Enter a second time.
            root.Query<Button>().ForEach(button => button.focusable = false);
            root.Q<Button>("retry").clicked += viewModel.Retry;
            root.Q<Button>("next-level").clicked += viewModel.NextLevel;
            root.Q<Button>("film-skip").clicked += viewModel.SkipFilm;
            root.Q<Button>("ticket-continue").clicked += viewModel.DismissTicket;
        }
    }
}
