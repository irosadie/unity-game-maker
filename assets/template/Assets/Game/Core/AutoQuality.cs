using UnityEngine;

namespace __NS__.Core
{
    /// <summary>
    /// Picks the tier for "Auto". Starts from a careful guess, then follows measured frame times: goes down quickly, goes up slowly,
    /// and never returns to a tier that was too heavy in this session, so it cannot swing back and forth.
    /// </summary>
    public sealed class AutoQuality
    {
        public const float WindowSeconds = 2f, RestSeconds = 3f;
        public const int SlowWindows = 3, EasyWindows = 8;
        readonly float targetMs;
        QualityTier ceiling = QualityTier.XHigh;
        float time, rest = RestSeconds, sum, busySum; int frames, busyFrames, slow, easy;

        public QualityTier Tier { get; private set; }
        public AutoQuality(QualityTier start, int targetFps) { Tier = start; targetMs = 1000f / targetFps; }

        /// <summary>Phones report a little less memory than on the box: 4 GB reads as about 3,700.</summary>
        public static QualityTier Guess(bool mobile, int memoryMb, int graphicsMb)
        {
            if (mobile) return memoryMb < 4500 ? QualityTier.Low : memoryMb < 7000 ? QualityTier.Medium : QualityTier.High;
            return graphicsMb < 1500 ? QualityTier.Low : graphicsMb < 3500 ? QualityTier.Medium : graphicsMb < 7500 ? QualityTier.High : QualityTier.XHigh;
        }

        /// <param name="frameMs">Real time between frames.</param>
        /// <param name="busyMs">Time the CPU or GPU really worked, whichever is longer; 0 when the device cannot tell. Without it the tier never goes up, because a capped 60 fps hides the headroom.</param>
        /// <param name="mayRaise">False during play: a richer picture may cause a hitch, so it waits for a menu or loading screen.</param>
        /// <returns>True when the tier changed.</returns>
        public bool Tick(float frameMs, float busyMs, bool mayRaise)
        {
            if (frameMs > 250f || frameMs <= 0f) return false; // loading or a pause, says nothing about the graphics
            if (rest > 0f) { rest -= frameMs / 1000f; return false; }
            time += frameMs / 1000f; sum += frameMs; frames++;
            if (busyMs > 0f) { busySum += busyMs; busyFrames++; }
            if (time >= WindowSeconds)
            {
                float average = sum / frames, busy = busyFrames * 2 > frames ? busySum / busyFrames : 0f;
                slow = average > targetMs * 1.15f ? slow + 1 : 0;
                easy = slow == 0 && busy > 0f && busy < targetMs * 0.55f ? easy + 1 : 0;
                time = sum = busySum = 0f; frames = busyFrames = 0;
            }
            if (slow >= SlowWindows && Tier > QualityTier.Low) { ceiling = Tier - 1; return Move(ceiling); }
            if (easy >= EasyWindows && mayRaise && Tier < ceiling) return Move(Tier + 1);
            return false;
        }

        bool Move(QualityTier to) { Tier = to; slow = easy = 0; time = sum = busySum = 0f; frames = busyFrames = 0; rest = RestSeconds; return true; }
    }

    /// <summary>Frame times over a period. Averages hide stutter, so the slowest 1 % is reported too.</summary>
    public sealed class FrameStats
    {
        readonly float[] ring; int count, next;
        public FrameStats(int capacity) => ring = new float[capacity];
        public int Count => count;
        public void Add(float ms) { ring[next] = ms; next = (next + 1) % ring.Length; if (count < ring.Length) count++; }
        public void Clear() => count = next = 0;
        public (float average, float p99, float worst) Read()
        {
            if (count == 0) return default;
            var s = new float[count]; System.Array.Copy(ring, s, count); System.Array.Sort(s);
            float sum = 0f; foreach (float v in s) sum += v;
            return (sum / count, s[Mathf.Min(count - 1, Mathf.CeilToInt(count * 0.99f) - 1)], s[count - 1]);
        }
    }
}
