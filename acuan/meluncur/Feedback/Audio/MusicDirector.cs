using System.Collections;
using Acuan.Core;
using UnityEngine;

namespace Acuan.Feedback
{
    /// <summary>
    /// Musik adaptif. Tiga stem (dasar, ritme, melodi) dimulai pada titik waktu DSP yang sama; panjangnya
    /// kelipatan bulat (8, 4, 16 birama) sehingga selalu sejajar. Lapisan bertambah oleh kecepatan dan kombo.
    /// </summary>
    public sealed class MusicDirector
    {
        const int Stems = 3;
        const float Open = 20000f;

        sealed class Deck
        {
            public readonly AudioSource[] sources = new AudioSource[Stems];
            public readonly AudioLowPassFilter[] filters = new AudioLowPassFilter[Stems];
            public string set; public float fade; public bool ready; public Coroutine loading;
        }

        readonly MonoBehaviour runner;
        readonly Deck[] decks = new Deck[2];
        readonly float[] level = new float[Stems];
        Deck current;
        float cut = Open, bloom, duckAmount = 1f, duckTime, duck = 1f, pause = 1f, volume = 1f;

        public float Volume { set => volume = Mathf.Pow(Mathf.Clamp01(value), 1.6f); }

        public MusicDirector(Transform host, MonoBehaviour runner)
        {
            this.runner = runner;
            for (int d = 0; d < decks.Length; d++)
            {
                decks[d] = new Deck();
                for (int i = 0; i < Stems; i++)
                {
                    var go = new GameObject($"Musik {d}.{i}"); go.transform.SetParent(host, false);
                    var s = decks[d].sources[i] = go.AddComponent<AudioSource>();
                    s.playOnAwake = false; s.loop = true; s.spatialBlend = 0f; s.volume = 0f; s.priority = 0;
                    decks[d].filters[i] = go.AddComponent<AudioLowPassFilter>(); decks[d].filters[i].cutoffFrequency = Open;
                }
            }
        }

        public void PlayWorld(int world) => Switch("w" + Mathf.Clamp(world, 1, 3));
        public void PlayHome() => Switch("home");

        void Switch(string set)
        {
            if (current != null && current.set == set) return;      // mengulang misi: musik tetap mengalir
            var deck = current == decks[0] ? decks[1] : decks[0];
            Clear(deck);
            deck.set = set; deck.fade = 0f; current = deck;
            deck.loading = runner.StartCoroutine(Load(deck, set));
        }

        IEnumerator Load(Deck deck, string set)
        {
            bool home = set == "home";
            var names = new[] { home ? "home" : set + "_base", home ? null : set + "_rhythm", home ? null : set + "_melody" };
            for (int i = 0; i < Stems; i++)
            {
                if (names[i] == null) continue;
                var request = Resources.LoadAsync<AudioClip>("Feedback/Music/" + names[i]);
                yield return request;
                var clip = (AudioClip)request.asset;
                if (clip == null) continue;
                deck.sources[i].clip = clip; clip.LoadAudioData();
            }
            for (int i = 0; i < Stems; i++)
                while (deck.sources[i].clip != null && deck.sources[i].clip.loadState == AudioDataLoadState.Loading) yield return null;
            double start = AudioSettings.dspTime + 0.12;
            foreach (var s in deck.sources) if (s.clip != null) s.PlayScheduled(start);
            deck.ready = true; deck.loading = null;
        }

        void Clear(Deck deck)
        {
            if (deck.loading != null) { runner.StopCoroutine(deck.loading); deck.loading = null; }
            foreach (var s in deck.sources)
            {
                s.Stop();
                var clip = s.clip; s.clip = null;
                if (clip != null) Resources.UnloadAsset(clip);
            }
            deck.set = null; deck.ready = false; deck.fade = 0f;
        }

        public void Dispose() { foreach (var d in decks) Clear(d); }

        /// <summary>Mengecilkan musik sebentar supaya melodi atau meong penting terdengar.</summary>
        public void Duck(float to, float seconds) { duckAmount = to; duckTime = seconds; }
        /// <summary>Musik mekar saat mengayun naik.</summary>
        public void Bloom(float speed) => bloom = Mathf.Max(bloom, Mathf.Lerp(0.5f, 1f, Mathf.InverseLerp(16f, 30f, speed)));

        static float Toward(float a, float b, float dt, float up, float down) => Mathf.Lerp(a, b, 1f - Mathf.Exp(-dt / (b > a ? up : down)));

        public void Tick(float dt, bool live, bool paused, GameScreen screen, in GlideState s, int combo, float progress)
        {
            float speed = Mathf.InverseLerp(9f, 27f, s.speed), chain = Mathf.Clamp01(combo / 7f);
            bool playing = live && screen == GameScreen.Playing && s.mode != GlideMode.Finished;
            bool diving = playing && s.mode == GlideMode.Dive;
            float calm = Mathf.InverseLerp(0.86f, 0.95f, progress);          // zona tenang: musik menipis
            float rhythm = 0f, melody = 0.25f;
            if (playing)
            {
                rhythm = Mathf.Clamp01(0.10f + speed * 0.75f + chain * 0.55f) * (s.mode == GlideMode.Glide ? 0.7f : 1f) * (1f - 0.85f * calm);
                melody = Mathf.Clamp01(0.12f + chain * 0.85f + speed * 0.35f + (s.Airborne ? 0.28f : 0f) + bloom * 0.7f);
                melody = Mathf.Lerp(melody, 0.6f, calm);
            }
            level[0] = Toward(level[0], 1f, dt, 0.8f, 0.8f);
            level[1] = Toward(level[1], rhythm, dt, 0.9f, 2.0f);
            level[2] = Toward(level[2], melody, dt, bloom > 0.4f ? 0.25f : 1.1f, 2.6f);

            // Menukik: suara menutup dalam ~0,3 detik. Mengayun: membuka cepat lalu mengembang sedikit di atas normal.
            float want = paused ? 850f : diving ? Mathf.Lerp(1500f, 480f, Mathf.Clamp01(s.modeTime / 1.1f)) : Open;
            cut = Mathf.Exp(Mathf.Lerp(Mathf.Log(cut), Mathf.Log(want), 1f - Mathf.Exp(-dt / (want < cut ? 0.16f : 0.13f))));
            bloom = Mathf.MoveTowards(bloom, 0f, dt / 3.2f);
            pause = Toward(pause, paused ? 0.45f : 1f, dt, 0.25f, 0.2f);
            duckTime -= dt; duck = Toward(duck, duckTime > 0f ? duckAmount : 1f, dt, 1.1f, 0.12f);
            float master = volume * pause * duck * (diving ? 0.86f : 1f + 0.22f * bloom) * 0.82f;

            foreach (var d in decks)
            {
                if (d.set == null) continue;
                d.fade = Mathf.MoveTowards(d.fade, d == current ? (d.ready ? 1f : 0f) : 0f, dt / (d == current ? 1.0f : 1.3f));
                if (d != current && d.fade <= 0f) { Clear(d); continue; }
                float f = Mathf.Sin(d.fade * Mathf.PI * 0.5f);
                bool home = d.set == "home";
                for (int i = 0; i < Stems; i++)
                {
                    if (d.sources[i].clip == null) continue;
                    d.sources[i].volume = Mathf.Min(1f, master * f * (home ? 1f : level[i]));
                    d.filters[i].cutoffFrequency = cut;
                    d.filters[i].enabled = cut < 15000f;
                }
            }
        }
    }
}
