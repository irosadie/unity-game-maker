namespace Example.Domain.Delivery
{
    public enum LightColor
    {
        Green,
        Yellow,
        Red
    }

    /// <summary>
    /// A traffic light that decides once, when the driver comes near: it turns red for them or it stays green.
    /// The last moment of red waits for a driver who is still braking towards it, so that stopping is always rewarded.
    /// </summary>
    public sealed class LightCycle
    {
        public const float YellowSeconds = 2f;
        public const float RedSeconds = 7f;
        public const float LongestRedSeconds = 16f;
        public const float HeldSeconds = 1.5f; // What is left of red for a driver still on the way.

        private float _elapsed;
        private float _red;
        private bool _triggered;
        private bool _decided;

        public LightColor Color =>
            !_triggered || _elapsed >= YellowSeconds + RedSeconds || _red >= LongestRedSeconds ? LightColor.Green :
            _elapsed < YellowSeconds ? LightColor.Yellow : LightColor.Red;

        /// <param name="stops">Whether this driver meets it red. Only the first answer counts.</param>
        public void Trigger(bool stops = true)
        {
            if (_decided) return;
            _decided = true;
            _triggered = stops;
        }

        /// <param name="awaited">The driver is still slowing down for this light.</param>
        public void Tick(float seconds, bool awaited = false)
        {
            if (!_triggered || Color == LightColor.Green) return;
            if (Color == LightColor.Red) _red += seconds;
            _elapsed += seconds;
            if (awaited) _elapsed = System.Math.Min(_elapsed, YellowSeconds + RedSeconds - HeldSeconds);
        }
    }
}
