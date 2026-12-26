using Example.Core;
using UnityEngine;

namespace Example.Feedback
{
    public enum Sfx { Tick, Combo, Takeoff, Canopy, Dive, Swoop, LandSmooth, LandOkay, LandGround, Splash, FurShake, Fish, Meow, Mrrp, Kitten, Complete, Package }

    /// <summary>Sound effects: a pool of one-shot sources, water and wind loops, and a small queue for delayed sounds.</summary>
    public sealed class SoundDirector
    {
        const int Voices = 12;
        static readonly (string name, int count)[] Files =
        {
            ("tick", 0), ("combo", 0), ("takeoff", 0), ("canopy", 0), ("dive", 0), ("swoop", 0), ("land_smooth", 3), ("land_okay", 0),
            ("land_ground", 0), ("splash", 2), ("fur_shake", 0), ("fish", 15), ("meow", 3), ("mrrp", 3), ("kitten", 0), ("complete", 0), ("package", 0)
        };

        struct Pending { public Sfx sfx; public float wait, volume, pitch; public bool on; }

        readonly AudioClip[][] bank = new AudioClip[Files.Length][];
        readonly AudioSource[] voices = new AudioSource[Voices];
        readonly float[] lastPlayed = new float[Files.Length];
        readonly int[] lastVariant = new int[Files.Length];
        readonly Pending[] pending = new Pending[8];
        readonly Loop water, wind;
        int next, landings;
        float clock, volume = 1f;

        /// <summary>0..1 from the settings; curved so the slider feels even to the ear.</summary>
        public float Volume { set => volume = Mathf.Pow(Mathf.Clamp01(value), 1.6f); }

        public SoundDirector(Transform host)
        {
            for (int i = 0; i < Files.Length; i++)
            {
                var (name, count) = Files[i];
                bank[i] = new AudioClip[Mathf.Max(1, count)];
                for (int k = 0; k < bank[i].Length; k++)
                    bank[i][k] = Resources.Load<AudioClip>("Feedback/Audio/" + name + (count == 0 ? "" : name == "fish" ? $"_{k:00}" : $"_{k}"));
                lastPlayed[i] = -10f;
            }
            var go = new GameObject("One-shot"); go.transform.SetParent(host, false);
            for (int i = 0; i < Voices; i++) voices[i] = Make(go);
            water = new Loop(host, "water_loop"); wind = new Loop(host, "wind_loop");
        }

        static AudioSource Make(GameObject go)
        {
            var s = go.AddComponent<AudioSource>();
            s.playOnAwake = false; s.spatialBlend = 0f; s.dopplerLevel = 0f; s.bypassReverbZones = true;
            return s;
        }

        sealed class Loop
        {
            readonly AudioSource source; readonly AudioLowPassFilter filter;
            float gain, pitch = 1f, cut = 800f;
            public Loop(Transform host, string clip)
            {
                var go = new GameObject(clip); go.transform.SetParent(host, false);
                source = Make(go); source.clip = Resources.Load<AudioClip>("Feedback/Audio/" + clip); source.loop = true; source.volume = 0f;
                filter = go.AddComponent<AudioLowPassFilter>(); filter.cutoffFrequency = cut;
            }
            public void Drive(float dt, float wantGain, float wantPitch, float wantCut, float rise, float fall, float master)
            {
                gain = Mathf.Lerp(gain, wantGain, 1f - Mathf.Exp(-dt / (wantGain > gain ? rise : fall)));
                pitch = Mathf.Lerp(pitch, wantPitch, 1f - Mathf.Exp(-dt / 0.18f));
                cut = Mathf.Lerp(cut, wantCut, 1f - Mathf.Exp(-dt / 0.15f));
                float v = gain * master;
                if (v < 0.002f) { if (source.isPlaying) source.Pause(); return; }
                if (!source.isPlaying) source.Play();
                source.volume = v; source.pitch = pitch; filter.cutoffFrequency = cut;
            }
        }

        public void ResetMission()
        {
            for (int i = 0; i < pending.Length; i++) pending[i].on = false;
            landings = 0;
        }

        public void Play(Sfx sfx, float gain = 1f, float pitch = 1f, int variant = -1, float minGap = 0.05f)
        {
            int id = (int)sfx;
            if (clock - lastPlayed[id] < minGap) return;
            var set = bank[id];
            if (variant < 0) variant = set.Length == 1 ? 0 : (lastVariant[id] + 1 + Random.Range(0, set.Length - 1)) % set.Length;
            var clip = set[Mathf.Min(variant, set.Length - 1)];
            if (clip == null || volume <= 0f) return;
            lastPlayed[id] = clock; lastVariant[id] = variant;
            // Take a free source; when all are busy, use the oldest.
            int pick = next;
            for (int i = 0; i < Voices; i++) { int k = (next + i) % Voices; if (!voices[k].isPlaying) { pick = k; break; } }
            next = (pick + 1) % Voices;
            var v = voices[pick];
            v.Stop(); v.clip = clip; v.volume = gain * volume; v.pitch = pitch; v.Play();
        }

        void Later(Sfx sfx, float seconds, float gain, float pitch = 1f)
        {
            for (int i = 0; i < pending.Length; i++)
                if (!pending[i].on) { pending[i] = new Pending { sfx = sfx, wait = seconds, volume = gain, pitch = pitch, on = true }; return; }
        }

        static float Vary(float amount) => 1f + Random.Range(-amount, amount);

        public void Launched(float speed)
        {
            float k = Mathf.InverseLerp(8f, 26f, speed);
            Play(Sfx.Takeoff, Mathf.Lerp(0.45f, 0.95f, k), Vary(0.05f));
            if (k > 0.35f && Random.value < 0.35f) Later(Sfx.Mrrp, 0.16f, 0.42f, Vary(0.05f));
        }

        public void Canopy() => Play(Sfx.Canopy, 0.80f, Vary(0.03f), -1, 0.3f);
        public void Dive() => Play(Sfx.Dive, 0.85f, Vary(0.04f), -1, 0.35f);
        public void Swoop(float speed) => Play(Sfx.Swoop, Mathf.Lerp(0.55f, 1f, Mathf.InverseLerp(17f, 32f, speed)), 1f, -1, 0.5f);

        public void Landed(in LandingEvent e)
        {
            if (!e.onWater) { Play(Sfx.LandGround, 0.9f, Vary(0.05f)); if (e.kind == LandingKind.Splash) Play(Sfx.Mrrp, 0.7f, Vary(0.04f)); return; }
            switch (e.kind)
            {
                case LandingKind.Smooth: Play(Sfx.LandSmooth, 0.85f, 1f, landings++ % 3); break;
                case LandingKind.Okay: Play(Sfx.LandOkay, 0.75f, Vary(0.04f)); break;
                default:
                    Play(Sfx.Splash, 0.86f, Vary(0.05f));
                    Later(Sfx.Mrrp, 0.34f, 0.95f, Vary(0.05f));
                    Later(Sfx.FurShake, 0.85f, 0.8f);
                    break;
            }
        }

        /// <summary>One step of the pentatonic scale per fish. After the highest note, it goes back and forth in the top octave.</summary>
        public void Fish(int streak)
        {
            int top = bank[(int)Sfx.Fish].Length, i = streak;
            if (i >= top) { int w = (streak - top + 1) % 10; i = top - 1 - (w < 5 ? w : 10 - w); }
            Play(Sfx.Fish, 0.62f - 0.012f * i, 1f, i, 0f);
        }

        public void Kitten() => Play(Sfx.Kitten, 0.95f);
        public void Combo(int combo) { if (combo > 1) Play(Sfx.Combo, Mathf.Lerp(0.55f, 0.9f, combo / 10f), 1f, -1, 0.25f); }
        public void Finished()
        {
            Play(Sfx.Complete, 0.9f);
            Later(Sfx.Package, 0.95f, 0.85f);       // at the same time as INpcView.ReceivePackage
            Later(Sfx.Meow, 2.1f, 0.75f);
        }

        /// <param name="real">Real seconds, keep running while paused.</param>
        /// <param name="scaled">Game seconds, for delayed sounds.</param>
        public void Tick(float real, float scaled, bool live, bool paused, bool home, in GlideState s)
        {
            clock += real;
            for (int i = 0; i < pending.Length; i++)
            {
                if (!pending[i].on || (pending[i].wait -= scaled) > 0f) continue;
                pending[i].on = false; Play(pending[i].sfx, pending[i].volume, pending[i].pitch);
            }

            float speed = Mathf.InverseLerp(5f, 27f, s.speed);
            float waterGain = 0f, waterPitch = 0.9f, waterCut = 900f, windGain = 0f, windPitch = 0.9f, windCut = 900f;
            if (live && !paused)
            {
                if (s.Airborne)
                {
                    float low = Mathf.InverseLerp(7f, 0.5f, s.altitude);
                    waterGain = 0.20f * low; waterCut = 700f; waterPitch = 0.85f;
                    float fast = Mathf.InverseLerp(12f, 32f, s.speed), dive = s.mode == GlideMode.Dive ? 1f : 0f;
                    windGain = Mathf.Lerp(0.24f, 0.72f, fast) + 0.10f * dive;
                    windPitch = Mathf.Lerp(0.85f, 1.35f, fast) + 0.08f * dive;
                    windCut = Mathf.Lerp(1300f, 7500f, fast);
                }
                else
                {
                    float carve = Mathf.Abs(s.steer) * speed;
                    if (s.overWater) waterGain = Mathf.Lerp(0.07f, 0.62f, Mathf.Pow(speed, 0.8f)) + 0.16f * carve;
                    waterPitch = Mathf.Lerp(0.82f, 1.22f, speed) + 0.06f * carve;
                    waterCut = Mathf.Lerp(1100f, 12500f, speed * speed * 0.6f + speed * 0.4f) + 2500f * carve;
                    windGain = 0.16f * speed; windCut = 1500f;
                }
            }
            else if (home) { waterGain = 0.09f; waterPitch = 0.72f; waterCut = 850f; }
            water.Drive(real, waterGain, waterPitch, waterCut, 0.10f, s.Airborne ? 0.16f : 0.35f, volume);
            wind.Drive(real, windGain, windPitch, windCut, 0.28f, 0.22f, volume);
        }
    }
}
