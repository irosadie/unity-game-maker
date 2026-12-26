using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.UIElements;

namespace __NS__.Gameplay
{
    /// <summary>
    /// Mencari tulisan yang saling menimpa di layar, untuk UI Toolkit maupun uGUI (Text dan TextMeshPro). Dipanggil perekam
    /// pada setiap foto. Tulisan yang tertutup panel buram di atasnya tidak dihitung, karena pemain tidak melihatnya.
    /// </summary>
    public static class TextOverlap
    {
        struct Piece { public string text; public Rect area; public List<(object owner, Rect area)> backs; public HashSet<object> parents; }
        const float Allowed = 3f; // titik layar; huruf yang sekadar bersentuhan belum mengganggu

        public static List<string> Find()
        {
            Canvas.ForceUpdateCanvases(); var pieces = new List<Piece>();
            // Urutan gambar: canvas lalu dokumen UI Toolkit, masing-masing dari yang paling belakang.
            var canvases = new List<Canvas>(Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None)); canvases.RemoveAll(c => !c.isRootCanvas || !c.isActiveAndEnabled);
            canvases.Sort((a, b) => a.sortingOrder.CompareTo(b.sortingOrder));
            foreach (var c in canvases) foreach (var g in c.GetComponentsInChildren<Graphic>()) AddCanvasText(pieces, g, c);
            var documents = new List<UIDocument>(Object.FindObjectsByType<UIDocument>(FindObjectsSortMode.None)); documents.RemoveAll(d => d.rootVisualElement == null || d.rootVisualElement.panel == null);
            documents.Sort((a, b) => a.sortingOrder.CompareTo(b.sortingOrder));
            foreach (var d in documents) Walk(pieces, d.rootVisualElement, d.rootVisualElement.panel.visualTree.worldBound, new List<VisualElement>());

            var found = new List<string>();
            for (int i = 0; i < pieces.Count; i++) for (int k = i + 1; k < pieces.Count; k++)
            {
                Piece under = pieces[i], over = pieces[k]; float w = Mathf.Min(under.area.xMax, over.area.xMax) - Mathf.Max(under.area.xMin, over.area.xMin), h = Mathf.Min(under.area.yMax, over.area.yMax) - Mathf.Max(under.area.yMin, over.area.yMin);
                if (w <= Allowed || h <= Allowed || Hidden(under, over)) continue;
                found.Add($"\"{Short(under.text)}\" x \"{Short(over.text)}\" ({w:0} x {h:0})");
            }
            return found;
        }

        static string Short(string s) { s = s.Replace("\n", " "); return s.Length > 28 ? s.Substring(0, 28) + "..." : s; }

        static bool Hidden(in Piece under, in Piece over)
        {
            var cut = Rect.MinMaxRect(Mathf.Max(under.area.xMin, over.area.xMin), Mathf.Max(under.area.yMin, over.area.yMin), Mathf.Min(under.area.xMax, over.area.xMax), Mathf.Min(under.area.yMax, over.area.yMax));
            foreach (var (owner, area) in over.backs) if (!under.parents.Contains(owner) && area.xMin <= cut.xMin + 1f && area.xMax >= cut.xMax - 1f && area.yMin <= cut.yMin + 1f && area.yMax >= cut.yMax - 1f) return true;
            return false;
        }

        // ---------- UI Toolkit ----------
        static void Walk(List<Piece> pieces, VisualElement e, Rect screen, List<VisualElement> chain)
        {
            var style = e.resolvedStyle; if (style.display == DisplayStyle.None || style.opacity < 0.05f) return;
            chain.Add(e);
            if (e is TextElement t && !string.IsNullOrWhiteSpace(t.text) && style.visibility == Visibility.Visible && style.color.a > 0.05f && t.contentRect.width > 0f)
            {
                // Ukur hurufnya, bukan kotaknya: label sering selebar induknya padahal tulisannya pendek.
                var box = t.contentRect; var size = t.MeasureTextSize(t.text, box.width, VisualElement.MeasureMode.AtMost, 0f, VisualElement.MeasureMode.Undefined);
                size = new Vector2(Mathf.Min(size.x, box.width), size.y); int align = (int)style.unityTextAlign;
                float x = box.x + (box.width - size.x) * (align % 3) / 2f, y = box.y + (box.height - size.y) * (align / 3) / 2f;
                Add(pieces, t.text, t.LocalToWorld(new Rect(x, y, size.x, size.y)), screen, chain);
            }
            for (int i = 0; i < e.hierarchy.childCount; i++) Walk(pieces, e.hierarchy[i], screen, chain);
            chain.RemoveAt(chain.Count - 1);
        }

        static void Add(List<Piece> pieces, string text, Rect area, Rect screen, List<VisualElement> chain)
        {
            float scale = Screen.width / Mathf.Max(1f, screen.width);
            Rect Pixels(Rect r) => new Rect((r.x - screen.x) * scale, (r.y - screen.y) * scale, r.width * scale, r.height * scale);
            var backs = new List<(object, Rect)>(); var parents = new HashSet<object>();
            foreach (var v in chain) { parents.Add(v); if (v.resolvedStyle.backgroundColor.a > 0.85f) backs.Add((v, Pixels(v.worldBound))); }
            pieces.Add(new Piece { text = text, area = Pixels(area), backs = backs, parents = parents });
        }

        // ---------- uGUI ----------
        static void AddCanvasText(List<Piece> pieces, Graphic g, Canvas canvas)
        {
            if (!g.isActiveAndEnabled || g.color.a < 0.05f || g.canvasRenderer.GetInheritedAlpha() < 0.05f) return;
            string text; Rect local; var type = g.GetType();
            if (g is Text plain)
            {
                text = plain.text; var maker = plain.cachedTextGeneratorForLayout; maker.Populate(text, plain.GetGenerationSettings(plain.rectTransform.rect.size));
                float unit = plain.pixelsPerUnit; if (maker.vertexCount == 0) return;
                float x0 = float.MaxValue, y0 = float.MaxValue, x1 = float.MinValue, y1 = float.MinValue;
                foreach (var v in maker.verts) { x0 = Mathf.Min(x0, v.position.x); x1 = Mathf.Max(x1, v.position.x); y0 = Mathf.Min(y0, v.position.y); y1 = Mathf.Max(y1, v.position.y); }
                local = Rect.MinMaxRect(x0 / unit, y0 / unit, x1 / unit, y1 / unit);
            }
            else if (type.GetProperty("textBounds") is { } bounds && type.GetProperty("text") is { } words) // TextMeshPro, tanpa perlu merujuk paketnya
            { text = (string)words.GetValue(g); var b = (Bounds)bounds.GetValue(g); local = new Rect(b.min, b.size); }
            else return;
            if (string.IsNullOrWhiteSpace(text)) return;

            var camera = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
            Rect OnScreen(RectTransform t, Rect r)
            {
                Vector2 a = RectTransformUtility.WorldToScreenPoint(camera, t.TransformPoint(r.min)), b = RectTransformUtility.WorldToScreenPoint(camera, t.TransformPoint(r.max));
                return Rect.MinMaxRect(Mathf.Min(a.x, b.x), Screen.height - Mathf.Max(a.y, b.y), Mathf.Max(a.x, b.x), Screen.height - Mathf.Min(a.y, b.y));
            }
            var backs = new List<(object, Rect)>(); var parents = new HashSet<object>();
            for (var t = g.transform; t != null; t = t.parent)
            {
                parents.Add(t); if (t is RectTransform rt && t != g.transform && t.TryGetComponent<UnityEngine.UI.Image>(out var image) && image.isActiveAndEnabled && image.color.a > 0.85f) backs.Add((t, OnScreen(rt, rt.rect)));
                if (t == canvas.transform) break;
            }
            pieces.Add(new Piece { text = text, area = OnScreen(g.rectTransform, local), backs = backs, parents = parents });
        }
    }
}
