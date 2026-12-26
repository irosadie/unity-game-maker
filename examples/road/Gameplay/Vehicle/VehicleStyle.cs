using System;
using Example.Gameplay.Delivery;
using UnityEngine;

namespace Example.Gameplay.Vehicle
{
    /// <summary>The look and sound chosen in the garage: paint, driver and horn.</summary>
    public sealed class VehicleStyle : MonoBehaviour
    {
        private static readonly int PaintColour = Shader.PropertyToID("_PaintColor");

        [Serializable]
        private struct Paint
        {
            public string id;
            public Color colour;
        }

        [Serializable]
        private struct Horn
        {
            public string id;
            public AudioClip clip;
        }

        [SerializeField] private Paint[] paints;
        [SerializeField] private Horn[] horns;
        [SerializeField] private DriverSeat driverSeat;
        [SerializeField] private DeliveryAudio sounds;

        public string PaintId { get; private set; }
        public string HornId { get; private set; }

        /// <summary>Unknown ids leave that part as it is.</summary>
        public void Use(string paint, string driver, string horn)
        {
            foreach (var entry in paints)
                if (entry.id == paint) Apply(entry);
            foreach (var entry in horns)
                if (entry.id == horn)
                {
                    HornId = horn;
                    sounds.Horn = entry.clip;
                }
            driverSeat.Use(driver);
        }

        // Only materials with a paint mask take colour, so glass, tyres and lettering stay as they are.
        private void Apply(Paint paint)
        {
            PaintId = paint.id;
            var block = new MaterialPropertyBlock();
            foreach (var body in GetComponentsInChildren<Renderer>(true))
            {
                if (!body.sharedMaterial || !body.sharedMaterial.IsKeywordEnabled("_PAINT")) continue;
                body.GetPropertyBlock(block);
                block.SetColor(PaintColour, paint.colour);
                body.SetPropertyBlock(block);
            }
        }
    }
}
