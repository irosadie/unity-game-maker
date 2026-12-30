using UnityEngine;

namespace Example.Gameplay.Delivery
{
    /// <summary>One-shot sounds of a delivery.</summary>
    public sealed class DeliveryAudio : MonoBehaviour
    {
        private const float ChainSeconds = 1.2f;

        [SerializeField] private AudioSource source;
        [SerializeField] private AudioSource horn;
        [SerializeField] private AudioClip coin;
        [SerializeField] private AudioClip turbo;
        [SerializeField] private AudioClip[] parcelFalls;
        [SerializeField] private AudioClip success;
        [SerializeField] private AudioClip failure;
        [SerializeField] private AudioClip fuel;
        [SerializeField] private AudioClip warning;

        private float _lastCoin = float.MinValue;
        private int _chain;

        /// <summary>The horn fitted in the garage.</summary>
        public AudioClip Horn
        {
            set => horn.clip = value;
        }

        /// <summary>One honk, to hear a horn before buying a ride with it.</summary>
        public void PreviewHorn()
        {
            if (horn.clip) source.PlayOneShot(horn.clip, horn.volume);
        }

        public bool HornHeld
        {
            set
            {
                if (value == horn.isPlaying) return;
                if (value) horn.Play();
                else horn.Stop();
            }
        }

        /// <summary>Coins picked up in a row climb in pitch.</summary>
        public void PlayCoin()
        {
            _chain = Time.time - _lastCoin < ChainSeconds ? Mathf.Min(_chain + 1, 9) : 0;
            _lastCoin = Time.time;
            source.pitch = Mathf.Pow(2f, _chain / 12f);
            source.PlayOneShot(coin, 0.55f);
        }

        public void PlayTurboPickup() => Play(turbo, 0.7f);
        public void PlayFuel() => Play(fuel, 0.8f);
        public void PlayWarning() => Play(warning, 0.7f);
        public void PlayParcelFall() => Play(parcelFalls[Random.Range(0, parcelFalls.Length)], 0.8f);
        public void PlayResult(bool delivered) => Play(delivered ? success : failure, 0.8f);

        private void Play(AudioClip clip, float volume)
        {
            source.pitch = 1f;
            source.PlayOneShot(clip, volume);
        }
    }
}
