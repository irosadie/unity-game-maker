using System;
using Example.Gameplay.Characters;
using UnityEngine;

namespace Example.Gameplay.Vehicle
{
    /// <summary>The player's driver: sits behind the wheel with both hands on it, and winds the window down when asked.</summary>
    public sealed class DriverSeat : MonoBehaviour
    {
        private const float WindowDrop = 0.62f;

        [Serializable]
        private struct Choice
        {
            public string id;
            public Actor actor;
        }

        [Tooltip("The one at the wheel.")]
        [SerializeField] private Actor driver;
        [Tooltip("Everybody who can be at the wheel.")]
        [SerializeField] private Choice[] choices;
        [SerializeField] private Vector3 wheelCenter = new(0.36f, 1.18f, 1.24f);
        [SerializeField, Min(0.05f)] private float wheelRadius = 0.19f;
        [SerializeField] private float wheelTilt = 35f;
        [Tooltip("The glass of the driver's door, one for each body.")]
        [SerializeField] private Transform[] windows;

        private float _window;

        public Actor Driver => driver;

        /// <summary>Whether the glass is down, for talking to somebody outside.</summary>
        public bool WindowOpen { get; set; }

        private void Start() => driver.Play("Sit", 0f);

        /// <summary>Puts somebody else at the wheel.</summary>
        public void Use(string id)
        {
            var chosen = Array.Find(choices, choice => choice.id == id).actor;
            if (chosen && chosen != driver) Use(chosen);
        }

        public void Use(Actor actor)
        {
            driver.gameObject.SetActive(false);
            driver = actor;
            driver.gameObject.SetActive(true);
            driver.Play("Sit", 0f);
        }

        /// <summary>Puts both hands of whoever drives on the wheel.</summary>
        public void TakeWheel()
        {
            foreach (var right in new[] { false, true })
            {
                var side = right ? 1f : -1f;
                // At a quarter to three, a little lower: palms on the rim, fingers around it.
                var around = Quaternion.Euler(-wheelTilt, 0f, 0f);
                var rim = wheelCenter + around * (Quaternion.Euler(0f, side * 105f, 0f) * Vector3.forward * wheelRadius);
                var fingers = around * new Vector3(-side * 0.45f, -0.15f, 1f).normalized;
                var palm = around * new Vector3(-side * 0.75f, -0.65f, 0f).normalized;
                var wrist = rim - fingers * 0.085f - palm * 0.03f;
                driver.Hold(right, transform.TransformPoint(wrist), transform.TransformDirection(new Vector3(side * 0.6f, -1f, -0.3f)), 1f,
                    Actor.Hand(transform.TransformDirection(fingers), transform.TransformDirection(palm)), 0.9f);
            }
        }

        private void Update()
        {
            TakeWheel();
            var window = Mathf.MoveTowards(_window, WindowOpen ? 1f : 0f, Time.deltaTime / 1.1f);
            if (Mathf.Approximately(window, _window)) return;
            _window = window;
            foreach (var pane in windows)
            {
                pane.localPosition = Vector3.down * (WindowDrop * Mathf.SmoothStep(0f, 1f, _window));
                pane.gameObject.SetActive(_window < 1f);
            }
        }
    }
}
