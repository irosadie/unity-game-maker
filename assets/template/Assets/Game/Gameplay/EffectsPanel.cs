#if DEVELOPMENT_BUILD || UNITY_EDITOR
using __NS__.Core;
using UnityEngine;
using UnityEngine.InputSystem;

namespace __NS__.Gameplay
{
    /// <summary>
    /// Debug panel, test builds only: live frame time, quality tier, and a switch for each technique. Opens with F1 or a four-finger tap.
    /// Clicks are read from the Input System because OnGUI gets no clicks when only that package is active.
    /// </summary>
    public sealed class EffectsPanel : MonoBehaviour
    {
        public static bool Open;
        static readonly QualityTier[] tiers = { QualityTier.Auto, QualityTier.Low, QualityTier.Medium, QualityTier.High, QualityTier.XHigh };
        GUIStyle text; Vector2? click; bool gesture;
        void Awake() => useGUILayout = false; // otherwise it makes garbage every frame, even while closed

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Install() { if (FindAnyObjectByType<EffectsPanel>() == null) DontDestroyOnLoad(new GameObject("EffectsPanel").AddComponent<EffectsPanel>().gameObject); }

        void Update()
        {
            int fingers = 0; if (Touchscreen.current != null) foreach (var t in Touchscreen.current.touches) if (t.press.isPressed) fingers++;
            bool four = fingers >= 4;
            if (Keyboard.current != null && Keyboard.current.f1Key.wasPressedThisFrame || four && !gesture) Open = !Open;
            gesture = four; var p = Pointer.current;
            if (Open && p != null && p.press.wasPressedThisFrame) { var at = p.position.ReadValue(); click = new Vector2(at.x, UnityEngine.Screen.height - at.y); }
        }

        void OnGUI()
        {
            var g = GraphicsDirector.Instance; if (!Open || g == null || Event.current.type != EventType.Repaint) return;
            float row = Mathf.Min(UnityEngine.Screen.height / 31f, UnityEngine.Screen.width / 14f), width = Mathf.Min(row * 13f, UnityEngine.Screen.width);
            text ??= new GUIStyle { alignment = TextAnchor.MiddleLeft, clipping = TextClipping.Clip }; text.fontSize = Mathf.RoundToInt(row * 0.55f);
            Fill(new Rect(0, 0, width, UnityEngine.Screen.height), new Color(0f, 0f, 0f, 0.78f));
            var f = g.Frames.Read(); float y = row * 0.3f;
            Label(new Rect(row * 0.4f, y, width, row), f.average > 0f ? $"{1000f / f.average:0} fps  {f.average:0.0} ms  slowest 1% {f.p99:0.0} ms" : "measuring", Color.white); y += row;
            Label(new Rect(row * 0.4f, y, width, row), $"Quality: {g.Choice}{(g.Choice == QualityTier.Auto ? " -> " + g.Active : "")}", Color.white); y += row;
            for (int i = 0; i < tiers.Length; i++)
                if (Button(new Rect(row * 0.3f + i * width / 5.15f, y, width / 5.4f, row * 0.9f), tiers[i].ToString(), g.Choice == tiers[i])) g.Choose(tiers[i]);
            y += row * 1.2f;
            foreach (var e in Effects.All) { if (Button(new Rect(row * 0.3f, y, width - row * 0.6f, row * 0.9f), $"{(int)e + 1,2}  {e}  {(Effects.IsOn(e) ? "on" : "OFF")}", Effects.IsOn(e))) Effects.Set(e, !Effects.IsOn(e)); y += row; }
            click = null;
        }

        bool Button(Rect r, string label, bool on)
        {
            Fill(r, on ? new Color(0.16f, 0.45f, 0.35f) : new Color(0.3f, 0.3f, 0.33f)); Label(new Rect(r.x + r.height * 0.25f, r.y, r.width - r.height * 0.25f, r.height), label, Color.white);
            return click.HasValue && r.Contains(click.Value);
        }
        void Label(Rect r, string s, Color c) { text.normal.textColor = c; text.Draw(r, s, false, false, false, false); }
        static void Fill(Rect r, Color c) => GUI.DrawTexture(r, Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0f, c, 0f, 0f);
    }
}
#endif
