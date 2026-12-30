using System;
using System.Globalization;
using System.Linq;
using Unity.Profiling;

namespace __NS__.Gameplay
{
    /// <summary>What a frame costs, counted by the engine itself: draw calls, triangles, shadow casters and managed memory. The averages belong to the scene and not to the device, so they hold for a phone too.</summary>
    public sealed class RenderLoad : IDisposable
    {
        static readonly (string label, ProfilerCategory category, string counter)[] counters =
        {
            ("draws", ProfilerCategory.Render, "Draw Calls Count"), ("batches", ProfilerCategory.Render, "Batches Count"), ("setpass", ProfilerCategory.Render, "SetPass Calls Count"),
            ("triangles", ProfilerCategory.Render, "Triangles Count"), ("shadowcasters", ProfilerCategory.Render, "Shadow Casters Count"), ("memory/frame", ProfilerCategory.Memory, "GC Allocated In Frame"),
        };
        readonly ProfilerRecorder[] recorders = counters.Select(c => ProfilerRecorder.StartNew(c.category, c.counter)).ToArray(); readonly double[] sum = new double[counters.Length]; int frames;

        public void Add() { frames++; for (int i = 0; i < sum.Length; i++) sum[i] += recorders[i].LastValue; }
        /// <summary>Average per frame; NaN when this build does not count it.</summary>
        public float Average(string label) { int i = Array.FindIndex(counters, c => c.label == label); return recorders[i].Valid && frames > 0 ? (float)(sum[i] / frames) : float.NaN; }
        public string Line() => string.Join(" ", counters.Select(c => c.label + "=" + (float.IsNaN(Average(c.label)) ? "?" : Average(c.label).ToString("0", CultureInfo.InvariantCulture) + (c.category == ProfilerCategory.Memory ? "B" : ""))));
        public void Dispose() { foreach (var r in recorders) r.Dispose(); }
    }
}
