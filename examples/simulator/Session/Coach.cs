using System.Collections.Generic;
using UnityEngine;

namespace Example
{
    public enum CoachPriority { Tip, Correction, Danger }

    public sealed class Coach : MonoBehaviour
    {
        readonly Dictionary<string, float> lastSpoken = new();
        AudioSource voice;
        float until;
        CoachPriority current;
        public string Message { get; private set; }
        public CoachPriority Priority => current;
        public bool Muted { get; set; }
        public float Volume { get; set; } = 1;
        public string VisibleText => Time.unscaledTime < until ? Message : string.Empty;

        public void Initialize()
        {
            voice = gameObject.AddComponent<AudioSource>();
            voice.spatialBlend = 0;
            voice.playOnAwake = false;
            voice.volume = .79f;
            ResetMessages();
        }

        public void ResetMessages()
        {
            lastSpoken.Clear();
            until = 0;
            if (voice) voice.Stop();
        }

        public void Say(string key, string text, CoachPriority priority, bool force = false)
        {
            float now = Time.unscaledTime;
            if (!force && (lastSpoken.TryGetValue(key, out float previous) && now - previous < 20 ||
                          now < until - 1.8f && priority < current)) return;
            lastSpoken[key] = now;
            current = priority;
            Message = text;
            AudioClip clip = Muted ? null : Resources.Load<AudioClip>("Coach/" + key);
            until = now + Mathf.Max(Mathf.Clamp(2 + text.Length * .028f, 3, 8), clip ? clip.length : 0);
            voice.Stop();
            voice.volume = .85f * Volume;
            if (clip) voice.PlayOneShot(clip);
        }

        public void Silence() => voice.Stop();
    }
}
