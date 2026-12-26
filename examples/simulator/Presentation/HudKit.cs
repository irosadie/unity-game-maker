using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Example
{
    /// Shared look of the interface: palette, type, Blender-rendered sprites and basic controls.
    /// Rects are given as fractions of the parent, measured from the top-left corner.
    public static class HudKit
    {
        public static readonly Color Ink = new(.070f, .080f, .090f, .93f);
        public static readonly Color Slate = new(.150f, .168f, .186f, .96f);
        public static readonly Color Raised = new(.235f, .258f, .282f, 1);
        public static readonly Color Paper = new(.957f, .961f, .953f);
        public static readonly Color Muted = new(.690f, .722f, .745f);
        public static readonly Color Accent = new(1, .784f, .239f);
        public static readonly Color Good = new(.40f, .86f, .56f);
        public static readonly Color Bad = new(1, .40f, .32f);
        static readonly Dictionary<string, Sprite> sprites = new();
        static Font regular, bold;
        static Sprite round, ring, fade;

        public static void Load()
        {
            regular = Resources.Load<Font>("Typography/BarlowSemiCondensed-Regular") ?? Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            bold = Resources.Load<Font>("Typography/BarlowSemiCondensed-SemiBold") ?? regular;
            if (!round) round = Rounded(false);
            if (!ring) ring = Rounded(true);
            if (!fade) fade = Fade();
        }

        public static Sprite Picture(string path)
        {
            if (!sprites.TryGetValue(path, out Sprite sprite) || !sprite) sprites[path] = sprite = Resources.Load<Sprite>(path);
            return sprite;
        }

        public static RectTransform Slot(Transform parent, string name, float x, float y, float w, float h)
        {
            var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            Position(rect, x, y, w, h);
            return rect;
        }

        public static void Position(RectTransform rect, float x, float y, float w, float h)
        {
            rect.anchorMin = new Vector2(x, 1 - y - h);
            rect.anchorMax = new Vector2(x + w, 1 - y);
            rect.offsetMin = rect.offsetMax = Vector2.zero;
        }

        public static Image Plate(Transform parent, float x, float y, float w, float h, Color tint, string name = "Panel")
        {
            var image = Slot(parent, name, x, y, w, h).gameObject.AddComponent<Image>();
            image.sprite = round;
            image.type = Image.Type.Sliced;
            image.color = tint;
            image.raycastTarget = false;
            return image;
        }

        public static Image Flat(Transform parent, float x, float y, float w, float h, Color tint, bool faded = false)
        {
            var image = Slot(parent, "Background", x, y, w, h).gameObject.AddComponent<Image>();
            if (faded) image.sprite = fade;
            image.color = tint;
            image.raycastTarget = false;
            return image;
        }

        /// A pulsing outline that hugs another control.
        public static Image Ring(Transform parent)
        {
            var image = Slot(parent, "Highlight", 0, 0, 1, 1).gameObject.AddComponent<Image>();
            image.sprite = ring;
            image.type = Image.Type.Sliced;
            image.color = Accent;
            image.raycastTarget = false;
            return image;
        }

        public static Image Art(Transform parent, string path, float x, float y, float w, float h, bool keepAspect = true)
        {
            var image = Slot(parent, path, x, y, w, h).gameObject.AddComponent<Image>();
            image.sprite = Picture(path);
            image.preserveAspect = keepAspect;
            image.raycastTarget = false;
            return image;
        }

        public static Text Label(Transform parent, string text, int size, Color tint, float x, float y, float w, float h,
            bool strong = false, TextAnchor align = TextAnchor.MiddleLeft, bool shadow = false)
        {
            Text label = Slot(parent, text.Length > 0 ? text : "Label", x, y, w, h).gameObject.AddComponent<Text>();
            label.text = text;
            label.font = strong ? bold : regular;
            label.fontSize = size;
            label.color = tint;
            label.alignment = align;
            label.raycastTarget = false;
            label.resizeTextForBestFit = true;
            label.resizeTextMinSize = Mathf.RoundToInt(size * .7f);
            label.resizeTextMaxSize = size;
            if (!shadow) return label;
            var drop = label.gameObject.AddComponent<Shadow>();
            drop.effectColor = new Color(0, 0, 0, .8f);
            drop.effectDistance = new Vector2(1.5f, -1.5f);
            return label;
        }

        public static Button Press(GameObject target, Graphic graphic, Action click, bool navigable)
        {
            graphic.raycastTarget = true;
            var button = target.AddComponent<Button>();
            button.targetGraphic = graphic;
            ColorBlock colors = button.colors;
            colors.highlightedColor = new Color(.94f, .94f, .94f);
            colors.selectedColor = Color.white;
            colors.pressedColor = new Color(.72f, .72f, .72f);
            colors.fadeDuration = .07f;
            button.colors = colors;
            button.navigation = new Navigation { mode = navigable ? Navigation.Mode.Automatic : Navigation.Mode.None };
            button.onClick.AddListener(() => click());
            return button;
        }

        public static Text TextButton(Transform parent, string title, float x, float y, float w, float h, Action click,
            bool primary = false, int size = 24, bool navigable = true)
        {
            Image box = Plate(parent, x, y, w, h, primary ? Accent : Raised, title);
            Press(box.gameObject, box, click, navigable);
            return Label(box.transform, title, size, primary ? new Color(.09f, .09f, .09f) : Paper, .04f, .04f, .92f, .90f, true, TextAnchor.MiddleCenter);
        }

        /// One rounded bar; the selected option is a filled pill.
        public static void Choices(Transform parent, string[] options, int selected, Action<int> choose, float x, float y, float w, float h, int size = 23)
        {
            Transform bar = Plate(parent, x, y, w, h, Slate).transform;
            for (int i = 0; i < options.Length; i++)
            {
                int value = i;
                bool chosen = i == selected;
                Image pill = Plate(bar, (float)i / options.Length, 0, 1f / options.Length, 1, chosen ? Accent : Color.clear, options[i]);
                Button button = Press(pill.gameObject, pill, () => choose(value), true);
                Text label = Label(pill.transform, options[i], size, chosen ? new Color(.09f, .09f, .09f) : Paper, .03f, 0, .94f, 1, true, TextAnchor.MiddleCenter);
                if (!chosen) button.targetGraphic = label;
            }
        }

        public static void Cycling(Transform parent, string title, float x, float y, float w, float h, Action<int> choose, int size = 24)
        {
            Transform bar = Plate(parent, x, y, w, h, Slate).transform;
            Label(bar, title, size, Paper, .12f, 0, .76f, 1, true, TextAnchor.MiddleCenter);
            for (int side = 0; side < 2; side++)
            {
                int step = side == 0 ? -1 : 1;
                Image box = Plate(bar, side == 0 ? 0 : .89f, 0, .11f, 1, Raised, side == 0 ? "Previous" : "Next");
                Press(box.gameObject, box, () => choose(step), true);
                Art(box.transform, side == 0 ? "Icons/left" : "Icons/right", .2f, .2f, .6f, .6f);
            }
        }

        public static void Level(Transform parent, string title, string icon, float value, Action<float> change, float x, float y, float w, float h)
        {
            Transform row = Slot(parent, title, x, y, w, h);
            Art(row, icon, 0, .15f, .065f, .7f).color = Muted;
            Label(row, title, 22, Paper, .085f, 0, .25f, 1);
            var slider = Slot(row, title + " · volume", .35f, 0, .65f, 1).gameObject.AddComponent<Slider>();
            Image track = Plate(slider.transform, 0, .38f, 1, .24f, Raised);
            track.raycastTarget = true;
            RectTransform fillArea = Slot(slider.transform, "Fill", 0, .38f, 1, .24f);
            slider.fillRect = Plate(fillArea, 0, 0, 1, 1, Accent).rectTransform;
            RectTransform handleArea = Slot(slider.transform, "Slide", 0, 0, 1, 1);
            Image handle = Plate(handleArea, 0, .08f, 0, .84f, Paper);
            handle.raycastTarget = true;
            handle.rectTransform.sizeDelta = new Vector2(30, 0);
            slider.handleRect = handle.rectTransform;
            slider.targetGraphic = handle;
            slider.SetValueWithoutNotify(value);
            slider.onValueChanged.AddListener(v => change(v));
        }

        public static HudGesture Gesture(RectTransform rect)
        {
            Image image = rect.GetComponent<Image>();
            if (!image)
            {
                image = rect.gameObject.AddComponent<Image>();
                image.color = Color.clear;
            }
            image.raycastTarget = true;
            return rect.gameObject.AddComponent<HudGesture>();
        }

        public static void Clear(Transform parent)
        {
            foreach (Transform child in parent)
            {
                child.gameObject.SetActive(false);
                UnityEngine.Object.Destroy(child.gameObject);
            }
        }

        static Sprite Rounded(bool hollow)
        {
            const int size = 64;
            const int radius = 16;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false) { name = hollow ? "Corner line" : "Panel corner", wrapMode = TextureWrapMode.Clamp };
            var pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float xx = Mathf.Abs(x + .5f - size / 2f) - size / 2f + radius;
                float yy = Mathf.Abs(y + .5f - size / 2f) - size / 2f + radius;
                float distance = new Vector2(Mathf.Max(0, xx), Mathf.Max(0, yy)).magnitude + Mathf.Min(0, Mathf.Max(xx, yy)) - radius;
                float alpha = Mathf.Clamp01(.35f - distance);
                if (hollow) alpha *= Mathf.Clamp01(distance + 4.5f);
                pixels[y * size + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(255 * alpha));
            }
            texture.SetPixels32(pixels);
            texture.Apply(false, true);
            return Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(.5f, .5f), 100, 0, SpriteMeshType.FullRect, Vector4.one * (radius + 2));
        }

        static Sprite Fade()
        {
            var texture = new Texture2D(128, 1, TextureFormat.RGBA32, false) { name = "Gradient", wrapMode = TextureWrapMode.Clamp };
            for (int x = 0; x < 128; x++)
                texture.SetPixel(x, 0, new Color(1, 1, 1, 1 - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.66f, 1, x / 127f))));
            texture.Apply(false, true);
            return Sprite.Create(texture, new Rect(0, 0, 128, 1), new Vector2(.5f, .5f));
        }
    }

    /// Dashboard-style key with an icon and an indicator light.
    public sealed class IconKey
    {
        readonly Image body, icon;
        bool lit;
        public RectTransform Rect => body.rectTransform;

        public IconKey(Transform parent, string name, string picture, float x, float y, float w, float h, Action click, string caption = null)
        {
            body = HudKit.Art(parent, "Hud/Button", x, y, w, h, false);
            body.name = name;
            body.type = Image.Type.Sliced;
            body.pixelsPerUnitMultiplier = 2.4f;
            HudKit.Press(body.gameObject, body, click, false);
            icon = HudKit.Art(body.transform, "Icons/" + picture, .20f, caption == null ? .17f : .10f, .60f, caption == null ? .62f : .55f);
            if (caption != null) HudKit.Label(body.transform, caption, 16, HudKit.Muted, .04f, .66f, .92f, .22f, true, TextAnchor.MiddleCenter);
        }

        public void Set(bool on, Color tint)
        {
            icon.color = on ? tint : HudKit.Paper;
            if (lit == on) return;
            lit = on;
            body.sprite = HudKit.Picture(on ? "Hud/ButtonOn" : "Hud/Button");
        }
    }
}
