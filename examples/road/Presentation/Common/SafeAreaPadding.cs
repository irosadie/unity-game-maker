using UnityEngine;
using UnityEngine.UIElements;

namespace Example.Presentation.Common
{
    /// <summary>Keeps a document clear of notches and home indicators on both Android and iOS.</summary>
    [RequireComponent(typeof(UIDocument))]
    public sealed class SafeAreaPadding : MonoBehaviour
    {
        private UIDocument _document;
        private Rect _applied;

        private void Awake() => _document = GetComponent<UIDocument>();

        private void Update()
        {
            var root = _document.rootVisualElement;
            if (root?.panel == null || Screen.safeArea == _applied) return;
            _applied = Screen.safeArea;

            var topLeft = RuntimePanelUtils.ScreenToPanel(root.panel, new Vector2(_applied.xMin, Screen.height - _applied.yMax));
            var bottomRight = RuntimePanelUtils.ScreenToPanel(root.panel, new Vector2(Screen.width - _applied.xMax, _applied.yMin));
            root.style.paddingLeft = topLeft.x;
            root.style.paddingTop = topLeft.y;
            root.style.paddingRight = bottomRight.x;
            root.style.paddingBottom = bottomRight.y;
        }
    }
}
