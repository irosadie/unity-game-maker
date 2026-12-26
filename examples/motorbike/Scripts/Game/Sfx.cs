using System;
using System.Collections.Generic;
using UnityEngine;

namespace Example.Game
{
    /// <summary>Every sound is synthesized at startup, so there are no audio files and no licensing concerns.</summary>
    public class Sfx : MonoBehaviour
    {
        const int Rate = 22050; readonly Dictionary<string, AudioClip> clips = new Dictionary<string, AudioClip>(); AudioSource eng, rain, wind, air, horn, amb; readonly AudioSource[] shots = new AudioSource[7]; int next; public float master = .8f; float thunderT = -1, chirpT;
        System.Random R = new System.Random(3); float N => (float)R.NextDouble() * 2 - 1;
        AudioClip Make(string n, float sec, Func<float, int, float> f) { int c = (int)(sec * Rate); var d = new float[c]; float peak = .001f; for (int i = 0; i < c; i++) { d[i] = f(i / (float)Rate, i); peak = Mathf.Max(peak, Mathf.Abs(d[i])); } for (int i = 0; i < c; i++) d[i] /= peak * 1.05f; var a = AudioClip.Create(n, c, 1, Rate, false); a.SetData(d, 0); clips[n] = a; return a; }
        static float Sin(float f, float t) => Mathf.Sin(t * f * Mathf.PI * 2); static float Env(float t, float a, float d) => Mathf.Min(1, t / a) * Mathf.Exp(-t / d);
        AudioSource Src(string n, bool loop) { var s = gameObject.AddComponent<AudioSource>(); s.clip = n == null ? null : clips[n]; s.loop = loop; s.playOnAwake = false; s.spatialBlend = 0; s.volume = 0; if (loop) s.Play(); return s; }

        public void Setup()
        {
            // single-cylinder engine: 22 Hz combustion with exhaust resonance
            float lp = 0, l2 = 0; Make("eng", 1, (t, i) => { float ph = t * 22 % 1; float v = Mathf.Exp(-ph * 7) * Mathf.Sin(ph * 26) * .9f + Mathf.Exp(-ph * 16) * N * .35f + .22f * Sin(44, t) + .16f * Sin(88, t + ph * .002f) + .06f * Sin(396, t) * (1 - ph); lp += (v - lp) * .35f; return lp; });
            lp = 0; float hp = 0; Make("rain", 2, (t, i) => { float n = N; lp += (n - lp) * .55f; hp += (lp - hp) * .06f; return (lp - hp) * (.75f + .25f * Mathf.PerlinNoise(t * 9, 0)) + (R.NextDouble() < .004 ? N * 1.6f : 0); }); Seam("rain");
            lp = l2 = 0; Make("wind", 4, (t, i) => { lp += (N - lp) * .035f; l2 += (lp - l2) * .2f; return l2 * (.6f + .4f * Sin(.5f, t)); }); Seam("wind");
            lp = l2 = 0; Make("thunder", 3.4f, (t, i) => { lp += (N - lp) * (.02f + .3f * Mathf.Exp(-t * 7)); l2 += (lp - l2) * .5f; return l2 * Mathf.Min(1, t * 30) * (Mathf.Exp(-t * 1.1f) + .5f * Mathf.Exp(-Mathf.Pow((t - .7f) * 4, 2))); });
            Make("horn", .5f, (t, i) => { float s = 0; for (int k = 1; k < 9; k++) s += Sin(415 * k, t) / k + .8f * Sin(523 * k, t) / k; return s; }); Make("tick", .05f, (t, i) => Sin(1500, t) * Env(t, .002f, .012f)); Make("tap", .09f, (t, i) => (Sin(620, t) + .4f * Sin(1240, t)) * Env(t, .002f, .022f));
            Make("offer", .62f, (t, i) => { float a = t < .16f ? 0 : t < .32f ? 1 : 2, u = t % .16f; if (t > .32f) u = t - .32f; float f = a == 0 ? 659 : a == 1 ? 784 : 1047; return (Sin(f, t) + .3f * Sin(f * 2, t)) * Env(u, .004f, .09f); }); Make("coin", .55f, (t, i) => { float f = t < .08f ? 988 : 1319; return (Sin(f, t) + .25f * Sin(f * 3, t)) * Env(t < .08f ? t : t - .08f, .003f, .14f); });
            Make("good", .7f, (t, i) => { int k = Mathf.Min(3, (int)(t / .1f)); float u = t - k * .1f; float f = new[] { 523f, 659, 784, 1047 }[k]; return (Sin(f, t) + .35f * Sin(f * 2, t)) * Env(u, .004f, k == 3 ? .16f : .1f); }); Make("bad", .5f, (t, i) => { float f = t < .17f ? 330 : 247; return (Sin(f, t) + .5f * Sin(f * 2, t) + .3f * Sin(f * 3, t)) * Env(t < .17f ? t : t - .17f, .004f, .13f); });
            lp = 0; Make("bump", .22f, (t, i) => { lp += (N - lp) * .2f; return (Sin(74 - t * 90, t) * 1.2f + lp) * Env(t, .002f, .05f); }); lp = 0; Make("crash", 1.1f, (t, i) => { lp += (N - lp) * .5f; return lp * Env(t, .001f, .16f) + (Sin(1730, t) + Sin(2417, t) + Sin(3110, t)) * .12f * Env(t, .001f, .3f) + Sin(60, t) * Env(t, .001f, .1f); });
            lp = 0; Make("skid", .6f, (t, i) => { lp += (N - lp) * .6f; return (Sin(980 + 60 * Sin(31, t), t) * .5f + lp * .4f) * Mathf.Min(1, t * 20) * Mathf.Min(1, (.6f - t) * 8); }); Make("pop", .5f, (t, i) => N * Env(t, .001f, .03f) + N * .3f * Env(t, .05f, .2f)); Make("starter", .8f, (t, i) => (Sin(90, t) + .6f * Sin(181, t) + N * .2f) * (.55f + .45f * Sin(11, t)) * Mathf.Min(1, (.8f - t) * 9));
            Make("chirp", .35f, (t, i) => Sin(3100 + 700 * Sin(17, t), t) * Env(t % .12f, .01f, .04f)); Make("night", 2, (t, i) => Sin(4180, t) * Mathf.Pow(Mathf.Max(0, Sin(9, t)), 2) * (Sin(1, t) > 0 ? 1 : .1f) + .4f * Sin(3650, t) * Mathf.Max(0, Sin(14, t)) * (Sin(1.5f, t) > .2f ? 1 : 0));
            eng = Src("eng", true); rain = Src("rain", true); wind = Src("wind", true); amb = Src("night", true); horn = Src("horn", true); for (int i = 0; i < shots.Length; i++) shots[i] = Src(null, false);
        }
        void Seam(string n) { var a = clips[n]; var d = new float[a.samples]; a.GetData(d, 0); int f = 2000; for (int i = 0; i < f; i++) { float k = i / (float)f; d[i] = d[i] * k + d[d.Length - f + i] * (1 - k); } var b = AudioClip.Create(n, d.Length - f, 1, Rate, false); var e = new float[d.Length - f]; Array.Copy(d, e, e.Length); b.SetData(e, 0); clips[n] = b; }
        public void Play(string n, float v = 1, float pitch = 1) { if (!clips.TryGetValue(n, out var c)) return; var s = shots[next++ % shots.Length]; s.clip = c; s.volume = v * master; s.pitch = pitch; s.Play(); }
        public void Thunder(float delay) => thunderT = delay;
        public void Tick(float dt, Bike b, Weather w, bool drone, bool running, bool hornOn)
        {
            float m = master, v = b.BackingUp ? 0 : b.speed; bool on = running && !b.stalled && b.save.fuel > 0; float gear = v < 5 ? v / 5 : v < 10 ? (v - 3.2f) / 7 : v < 16 ? (v - 6) / 10.5f : (v - 9) / 14; float p = .85f + gear * 1.35f + b.throttle * .22f; eng.pitch = Mathf.Lerp(eng.pitch, p, dt * 9); eng.volume = Mathf.Lerp(eng.volume, on ? m * (.13f + .17f * b.throttle + .05f * gear) * (drone ? .75f : 1.15f) : 0, dt * 8);
            rain.volume = m * w.rainAmount * .5f; wind.volume = m * Mathf.Clamp01((running ? Mathf.InverseLerp(5, 26, v) * (drone ? .2f : .55f) : 0) + Mathf.Abs(w.wind) * .4f); wind.pitch = .9f + Mathf.Abs(w.wind) * .25f; amb.volume = m * (w.slot == 3 && w.rainAmount < .1f ? .07f : 0); horn.volume = Mathf.MoveTowards(horn.volume, hornOn && running ? m * .34f : 0, dt * 9);
            if (thunderT > 0) { thunderT -= dt; if (thunderT <= 0) Play("thunder", .9f, UnityEngine.Random.Range(.8f, 1.1f)); } if (w.slot != 3 && w.cloud < .3f) { chirpT -= dt; if (chirpT <= 0) { chirpT = UnityEngine.Random.Range(1.6f, 6); Play("chirp", .07f, UnityEngine.Random.Range(.8f, 1.25f)); } }
        }
        public void Silence() { foreach (var s in new[] { eng, horn, wind, rain, amb }) if (s) s.volume = 0; }
    }
}
