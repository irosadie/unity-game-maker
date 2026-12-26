using System;

namespace Example.Domain.Weather
{
    public enum WeatherKind
    {
        Clear,
        Hot,
        Rain,
        Storm,
        Fog
    }

    /// <summary>What the player picked: one weather, or let it change by itself.</summary>
    public enum WeatherChoice
    {
        Auto,
        Clear,
        Hot,
        Rain,
        Storm,
        Fog
    }

    /// <summary>
    /// The weather right now and what it does to driving. Everything moves gradually: a road takes a while to get
    /// wet and longer to dry. Knows nothing about Unity.
    /// </summary>
    public sealed class WeatherModel
    {
        // The first change comes early enough to be seen on a short trip.
        private const float FirstChangeSeconds = 22f;
        private const float MinSpellSeconds = 30f;
        private const float MaxSpellSeconds = 45f;

        private const float RainPerSecond = 1f / 6f;
        private const float SkyPerSecond = 1f / 8f;
        private const float WettingPerSecond = 1f / 9f;
        private const float DryingPerSecond = 1f / 30f;
        private const float FloodingPerSecond = 1f / 10f;
        private const float DrainingPerSecond = 1f / 35f;

        private readonly Random _random;
        private float _changeIn;

        public WeatherModel(WeatherChoice choice, Random random)
        {
            _random = random ?? throw new ArgumentNullException(nameof(random));
            Select(choice);
        }

        /// <summary>A different kind of weather has started.</summary>
        public event Action Changed;

        public WeatherChoice Choice { get; private set; }
        public WeatherKind Kind { get; private set; }

        /// <summary>How hard it rains, 0 to 1.</summary>
        public float Rain { get; private set; }

        public float Cloud { get; private set; }
        public float Mist { get; private set; }
        public float Heat { get; private set; }
        public float Wind { get; private set; }

        /// <summary>How wet the ground is, 0 to 1.</summary>
        public float Wetness { get; private set; }

        /// <summary>How much water stands in the low places of the road, 0 to 1.</summary>
        public float Flood { get; private set; }

        /// <summary>Share of the normal speed that careful drivers keep in this weather.</summary>
        public float Pace { get; private set; } = 1f;

        /// <summary>Tyre grip compared with a dry road.</summary>
        public float Grip => 1f - 0.33f * Wetness - 0.3f * Math.Max(0f, Rain - 0.6f) - 0.03f * Heat;

        /// <summary>Braking power compared with a dry road.</summary>
        public float Braking => 1f - 0.3f * Wetness;

        /// <summary>The air conditioner costs fuel on a hot day.</summary>
        public float FuelUse => 1f + 0.15f * Heat;

        /// <summary>Takes the choice over at once, so it can be seen on the settings screen.</summary>
        public void Select(WeatherChoice choice)
        {
            Choice = choice;
            _changeIn = FirstChangeSeconds;
            var kind = choice == WeatherChoice.Auto ? StartingKind() : (WeatherKind)((int)choice - 1);
            var changed = kind != Kind;
            Kind = kind;

            var target = Look.Of(kind);
            Rain = target.Rain;
            Cloud = target.Cloud;
            Mist = target.Mist;
            Heat = target.Heat;
            Wind = target.Wind;
            Pace = target.Pace;
            Wetness = target.Wetness;
            Flood = target.Flood;
            if (changed) Changed?.Invoke();
        }

        public void Tick(float seconds)
        {
            if (seconds <= 0f) return;
            if (Choice == WeatherChoice.Auto)
            {
                _changeIn -= seconds;
                if (_changeIn <= 0f)
                {
                    _changeIn = MinSpellSeconds + (float)_random.NextDouble() * (MaxSpellSeconds - MinSpellSeconds);
                    Kind = Next(Kind);
                    Changed?.Invoke();
                }
            }

            var target = Look.Of(Kind);
            Rain = Towards(Rain, target.Rain, RainPerSecond * seconds);
            Cloud = Towards(Cloud, target.Cloud, SkyPerSecond * seconds);
            Mist = Towards(Mist, target.Mist, SkyPerSecond * seconds);
            Heat = Towards(Heat, target.Heat, SkyPerSecond * seconds);
            Wind = Towards(Wind, target.Wind, RainPerSecond * seconds);
            Pace = Towards(Pace, target.Pace, SkyPerSecond * 0.5f * seconds);
            Wetness = Towards(Wetness, target.Wetness, (target.Wetness > Wetness ? WettingPerSecond : DryingPerSecond) * seconds);
            Flood = Towards(Flood, target.Flood, (target.Flood > Flood ? FloodingPerSecond : DrainingPerSecond) * seconds);
        }

        private WeatherKind StartingKind()
        {
            var roll = _random.NextDouble();
            return roll < 0.5 ? WeatherKind.Clear : roll < 0.75 ? WeatherKind.Fog : WeatherKind.Hot;
        }

        // Weather builds up and clears in a believable order: no storm out of a clear sky.
        private WeatherKind Next(WeatherKind kind) => kind switch
        {
            WeatherKind.Clear => _random.NextDouble() < 0.65 ? WeatherKind.Rain : WeatherKind.Hot,
            WeatherKind.Hot => _random.NextDouble() < 0.65 ? WeatherKind.Rain : WeatherKind.Clear,
            WeatherKind.Rain => _random.NextDouble() < 0.55 ? WeatherKind.Storm : WeatherKind.Clear,
            WeatherKind.Storm => WeatherKind.Rain,
            _ => WeatherKind.Clear
        };

        private static float Towards(float value, float target, float step) =>
            Math.Abs(target - value) <= step ? target : value + Math.Sign(target - value) * step;

        private readonly struct Look
        {
            public readonly float Rain, Cloud, Mist, Heat, Wind, Pace, Wetness, Flood;

            private Look(float rain, float cloud, float mist, float heat, float wind, float pace, float wetness, float flood)
            {
                Rain = rain;
                Cloud = cloud;
                Mist = mist;
                Heat = heat;
                Wind = wind;
                Pace = pace;
                Wetness = wetness;
                Flood = flood;
            }

            public static Look Of(WeatherKind kind) => kind switch
            {
                WeatherKind.Hot => new Look(0f, 0f, 0f, 1f, 0f, 1f, 0f, 0f),
                WeatherKind.Rain => new Look(0.6f, 0.8f, 0.15f, 0f, 0.3f, 0.88f, 1f, 1f),
                WeatherKind.Storm => new Look(1f, 1f, 0.35f, 0f, 1f, 0.78f, 1f, 1f),
                WeatherKind.Fog => new Look(0f, 0.35f, 1f, 0f, 0f, 0.85f, 0.25f, 0f),
                _ => new Look(0f, 0f, 0f, 0f, 0f, 1f, 0f, 0f)
            };
        }
    }
}
