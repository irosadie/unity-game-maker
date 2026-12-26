using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace Example.Presentation.Splash
{
    /// <summary>Plain opening screen: the logo and studio name appear, hold, then fade. Can be skipped with a tap.
    /// Its UXML only needs a VisualElement "splash" holding "logo" (an image) and the Label "wordmark".</summary>
    [RequireComponent(typeof(UIDocument))]
    public sealed class SplashView : MonoBehaviour
    {
        private const float Intro = 1.2f, Hold = 0.6f, Fade = 0.45f, MinSkip = 0.25f;
        private const float MaxStep = 1f / 20f;     // the first frame is often long; without this cap the animation would skip ahead
        private VisualElement _root, _logo;
        private Label _wordmark;
        private float _time, _fade;
        private bool _playing, _fading;

        public bool IsBlocking => _playing && !_fading;
        public event Action Finished;

        private void OnEnable() => Bind();

        public void Begin()
        {
            gameObject.SetActive(true);
            Bind();
            _time = _fade = 0f; _playing = true; _fading = false;
            if (_root != null) { _root.style.display = DisplayStyle.Flex; _root.style.opacity = 1f; }
            Show();
        }

        public void Skip() { if (_playing && !_fading && _time >= MinSkip) StartFade(); }

        public void HideImmediate()
        {
            _playing = _fading = false;
            if (_root != null) _root.style.display = DisplayStyle.None;
            gameObject.SetActive(false);
        }

        private void Update()
        {
            if (!_playing) return;
            float dt = Mathf.Min(Time.unscaledDeltaTime, MaxStep);
            if (!_fading) { _time += dt; Show(); if (_time >= Intro + Hold) StartFade(); return; }
            _fade += dt;
            if (_root != null) _root.style.opacity = 1f - Mathf.Clamp01(_fade / Fade);
            if (_fade >= Fade) { HideImmediate(); Finished?.Invoke(); }
        }

        private void Show()
        {
            float a = Mathf.SmoothStep(0f, 1f, _time / (Intro * 0.6f)), b = Mathf.SmoothStep(0f, 1f, (_time - Intro * 0.5f) / (Intro * 0.5f));
            if (_logo != null) { _logo.style.opacity = a; _logo.style.scale = new Scale(Vector3.one * Mathf.Lerp(0.9f, 1f, a)); }
            if (_wordmark != null) { _wordmark.style.opacity = b; _wordmark.style.translate = new Translate(0f, 28f * (1f - b)); }
        }

        private void StartFade()
        {
            _fading = true; _fade = 0f;
            if (_root != null) _root.pickingMode = PickingMode.Ignore;
        }

        private void Bind()
        {
            var doc = GetComponent<UIDocument>().rootVisualElement;
            var splash = doc?.Q("splash");
            if (splash == null || splash == _root) return;
            _root = splash; _logo = splash.Q("logo"); _wordmark = splash.Q<Label>("wordmark");
            _root.pickingMode = PickingMode.Position;
            _root.RegisterCallback<PointerDownEvent>(_ => Skip());
        }
    }
}
