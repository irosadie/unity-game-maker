using System;
using UnityEngine;

namespace Acuan
{
    public enum EngineCue { Ignition, Shift, Miss, Horn, Bump }

    public sealed class EngineSound : MonoBehaviour
    {
        const int SampleRate = 24000;
        readonly AudioClip[] cues = new AudioClip[5];
        VehicleRig car;
        AudioSource engine;
        AudioSource ground;
        AudioSource effects;
        AudioClip indicator;
        bool signalTick;
        public float EngineLevel { get; set; } = 1;
        public float EffectsLevel { get; set; } = 1;

        public void Initialize(VehicleRig rig)
        {
            car = rig;
            engine = Source();
            ground = Source();
            effects = Source();
            engine.loop = ground.loop = true;
            engine.clip = Make("Putaran empat silinder", 1, (t, noise) =>
            {
                double phase = 2 * Math.PI * 72 * t;
                double pulse = .39 * Math.Sin(phase) + .2 * Math.Sin(phase * 2 + .16) + .09 * Math.Sin(phase * 3);
                return (pulse * (.9 + .1 * Math.Sin(phase * .5)) + noise * .048) * (.95 + .05 * Math.Sin(2 * Math.PI * 6 * t));
            });
            ground.clip = Make("Permukaan jalan", 1, (t, noise) => (noise * .23 + Math.Sin(2 * Math.PI * 86 * t) * .12));
            engine.volume = ground.volume = 0;
            engine.Play();
            ground.Play();
            cues[(int)EngineCue.Ignition] = Make("Starter", .38f, (t, n) => Envelope(t, .38) *
                (Math.Sin(2 * Math.PI * (56 * t + 45 * t * t)) * .4 + n * .14));
            cues[(int)EngineCue.Shift] = Make("Klik tuas", .075f, (t, n) => Envelope(t, .075) * (n * .38 + Math.Sin(2 * Math.PI * 480 * t) * .16));
            cues[(int)EngineCue.Miss] = Make("Tuas tertahan", .19f, (t, n) => Envelope(t, .19) * (.19 * n + .27 * Math.Sin(2 * Math.PI * 127 * t)));
            cues[(int)EngineCue.Horn] = Make("Klakson", .41f, (t, n) => Envelope(t, .43) *
                (.2 * Math.Sin(2 * Math.PI * 392 * t) + .18 * Math.Sin(2 * Math.PI * 493 * t)));
            cues[(int)EngineCue.Bump] = Make("Benturan", .24f, (t, n) => Envelope(t, .24) *
                (Math.Sin(2 * Math.PI * (85 * t - 100 * t * t)) * .45 + n * .14));
            indicator = Make("Sein", .039f, (t, n) => Envelope(t, .04) * (n * .21 + .27 * Math.Sin(2 * Math.PI * 750 * t)));
        }

        AudioSource Source()
        {
            AudioSource source = gameObject.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.spatialBlend = 0;
            return source;
        }

        static double Envelope(double t, double duration) => Math.Min(1, t * 240) * Math.Max(0, 1 - t / duration);

        static AudioClip Make(string name, float duration, Func<double, double, double> waveform)
        {
            int frames = Mathf.RoundToInt(duration * SampleRate);
            var samples = new float[frames];
            var random = new System.Random(71);
            double low = 0;
            for (int i = 0; i < frames; i++)
            {
                low += ((random.NextDouble() * 2 - 1) - low) * .21;
                samples[i] = (float)waveform(i / (double)SampleRate, low);
            }
            AudioClip clip = AudioClip.Create(name, frames, 1, SampleRate, false);
            clip.SetData(samples, 0);
            return clip;
        }

        public void Click(EngineCue cue)
        {
            if (effects) effects.PlayOneShot(cues[(int)cue], .48f * EffectsLevel);
        }

        void Update()
        {
            if (!car) return;
            float dt = Time.unscaledDeltaTime;
            bool playing = Time.timeScale > 0;
            float rpm = car.EngineRpm;
            engine.pitch = Mathf.Lerp(engine.pitch, Mathf.Clamp(rpm / 2160, .22f, 3f), dt * 13);
            engine.volume = Mathf.MoveTowards(engine.volume, playing && car.EngineRunning
                ? (.16f + car.Input.Throttle * .16f + car.Bite * .05f) * EngineLevel : 0, dt * 2.6f);
            ground.volume = Mathf.MoveTowards(ground.volume, !playing ? 0 : Mathf.InverseLerp(2, 100, car.SpeedKph) * EffectsLevel *
                (car.Surface == Surface.Asphalt ? .21f : .41f), dt);
            ground.pitch = .69f + Mathf.InverseLerp(0, 110, car.SpeedKph) * .8f;
            bool ticking = playing && car.Signal != 0 && Mathf.Repeat(Time.time * 1.55f, 1) < .54f;
            if (ticking != signalTick && playing && car.Signal != 0) effects.PlayOneShot(indicator, .33f * EffectsLevel);
            signalTick = ticking;
        }

        void OnDestroy()
        {
            if (engine) Destroy(engine.clip);
            if (ground) Destroy(ground.clip);
            if (indicator) Destroy(indicator);
            foreach (AudioClip clip in cues)
                if (clip) Destroy(clip);
        }
    }
}
