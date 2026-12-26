using Example.Domain.Localization;
using UnityEngine.UIElements;

namespace Example.Presentation.Common
{
    public static class LocalizedTree
    {
        /// <summary>Fills in every text written as "@key" in a layout.</summary>
        public static void Localize(this VisualElement root) => root.Query<TextElement>().ForEach(element =>
        {
            if (element.text is { Length: > 1 } text && text[0] == '@') element.text = Loc.T(text.Substring(1));
        });
    }
}
