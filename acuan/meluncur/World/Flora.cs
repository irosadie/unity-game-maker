using Acuan.Core;

namespace Acuan.World
{
    /// <summary>Daftar tumbuhan per dunia. Pohon mulai beberapa meter dari tepi air sehingga jalur selalu bersih.</summary>
    static class Flora
    {
        public static Species[] Of(int world, bool home) => home ? Home : world == WorldIds.DanauAwan ? Awan : world == WorldIds.TelukSenja ? Senja : Sungai;

        static readonly Species[] Sungai =
        {
            new Species { mesh = "teratai_hias", scan = "teratai", floating = true, lods = 2, cell = 11f, offMin = -5f, offMax = -1.2f, scaleMin = 1f, scaleMax = 1.7f, d0 = 70f, d1 = 260f, chance = .6f, patch = .4f },
            new Species { mesh = "teratai_daun", scan = "teratai", floating = true, lods = 2, cell = 11f, offMin = -6f, offMax = -.8f, scaleMin = .9f, scaleMax = 1.6f, d0 = 60f, d1 = 220f, chance = .6f, patch = .4f },
            new Species { mesh = "tunggul", scan = "tunggul", lods = 2, cell = 19f, offMin = .8f, offMax = 9f, aboveMin = .1f, aboveMax = 3f, scaleMin = .7f, scaleMax = 1.4f, d0 = 50f, d1 = 170f, chance = .5f, shadow = true, flat = .55f, sink = .2f },
            new Species { mesh = "emergent", cell = 15f, offMin = 9f, offMax = 78f, scaleMin = .8f, scaleMax = 1.3f, sink = .5f, tilt = 4f, lean = 7f, d0 = 46f, d1 = 105f, d2 = 400f, shadow = true, flat = .5f },
            new Species { mesh = "emergent2", cell = 16f, offMin = 11f, offMax = 78f, scaleMin = .8f, scaleMax = 1.3f, sink = .5f, tilt = 5f, lean = 8f, d0 = 46f, d1 = 105f, d2 = 400f, shadow = true, flat = .5f },
            new Species { mesh = "broad", cell = 9.5f, offMin = 5.5f, offMax = 52f, scaleMin = .65f, scaleMax = 1.15f, sink = .5f, tilt = 6f, lean = 10f, d0 = 42f, d1 = 95f, d2 = 330f, shadow = true, flat = .5f, chance = .8f },
            new Species { mesh = "broad2", cell = 10f, offMin = 7f, offMax = 62f, scaleMin = .7f, scaleMax = 1.2f, sink = .5f, tilt = 6f, lean = 8f, d0 = 42f, d1 = 95f, d2 = 330f, shadow = true, flat = .5f, chance = .75f },
            new Species { mesh = "nibung", cell = 12f, offMin = 4f, offMax = 34f, scaleMin = .6f, scaleMax = 1.15f, tilt = 7f, lean = 12f, d0 = 70f, d1 = 150f, d2 = 300f, shadow = true, island = true, chance = .8f },
            new Species { mesh = "mangrove", lods = 2, cell = 9f, offMin = 3f, offMax = 7.5f, aboveMin = -.2f, aboveMax = 2f, scaleMin = .55f, scaleMax = 1f, sink = 0f, d0 = 75f, d1 = 260f, shadow = true, patch = .42f, flat = .2f },
            new Species { mesh = "treefern", lods = 2, cell = 7f, offMin = 3f, offMax = 24f, scaleMin = .7f, scaleMax = 1.25f, tilt = 10f, lean = 8f, d0 = 60f, d1 = 190f, island = true, chance = .75f },
            new Species { mesh = "banana", lods = 2, cell = 7.5f, offMin = 2.6f, offMax = 18f, scaleMin = .7f, scaleMax = 1.3f, d0 = 60f, d1 = 180f, island = true, chance = .7f, patch = .4f },
            new Species { mesh = "bush", lods = 2, cell = 5f, offMin = 3f, offMax = 30f, scaleMin = .6f, scaleMax = 1.35f, d0 = 50f, d1 = 170f, chance = .7f, island = true, flat = .45f },
            new Species { mesh = "fern", lods = 2, cell = 2.7f, offMin = 1.6f, offMax = 14f, aboveMin = .5f, scaleMin = .7f, scaleMax = 1.5f, d0 = 38f, d1 = 95f, island = true, chance = .8f, flat = .4f, sink = .05f },
            new Species { mesh = "grass", lods = 1, cell = 2.4f, offMin = 1f, offMax = 12f, aboveMin = .25f, scaleMin = .6f, scaleMax = 1.4f, d0 = 85f, island = true, patch = .34f, flat = .4f, sink = .05f },
            new Species { mesh = "reed", lods = 1, cell = 2.6f, offMin = .4f, offMax = 4.5f, aboveMin = -.12f, aboveMax = 1f, scaleMin = .6f, scaleMax = 1.2f, d0 = 120f, island = true, patch = .47f, sink = .1f, flat = .4f },
            new Species { mesh = "batu_tepi", scan = "batu", lods = 2, cell = 8f, offMin = -.5f, offMax = 9f, aboveMin = -.7f, scaleMin = .45f, scaleMax = 1.5f, tilt = 20f, d0 = 60f, d1 = 200f, landmark = true, patch = .4f, shadow = true, flat = .3f, sink = .25f },
            new Species { mesh = "batu_tinggi", scan = "batu", lods = 2, cell = 13f, offMin = 0f, offMax = 14f, aboveMin = -.7f, scaleMin = .5f, scaleMax = 1.6f, tilt = 20f, d0 = 60f, d1 = 200f, landmark = true, patch = .42f, shadow = true, flat = .3f, sink = .25f },
            new Species { mesh = "batang_tepi", scan = "batang", lods = 1, cell = 22f, offMin = .5f, offMax = 4f, aboveMin = -.3f, aboveMax = 1.2f, scaleMin = .7f, scaleMax = 1.2f, d0 = 150f, chance = .7f, shadow = true, sink = .15f },
            new Species { mesh = "clump", lods = 2, cell = 17f, offMin = 62f, offMax = 300f, scaleMin = .8f, scaleMax = 1.5f, sink = 1.5f, d0 = 130f, d1 = 560f, flat = .2f },
        };
        static readonly Species[] Awan =
        {
            new Species { mesh = "teratai_hias", scan = "teratai", floating = true, lods = 2, cell = 13f, offMin = -5f, offMax = -1.2f, scaleMin = 1f, scaleMax = 1.7f, d0 = 70f, d1 = 260f, chance = .45f, patch = .45f },
            new Species { mesh = "teratai_daun", scan = "teratai", floating = true, lods = 2, cell = 13f, offMin = -6f, offMax = -.8f, scaleMin = .9f, scaleMax = 1.6f, d0 = 60f, d1 = 220f, chance = .45f, patch = .45f },
            new Species { mesh = "pine", cell = 10f, offMin = 6f, offMax = 60f, scaleMin = .55f, scaleMax = 1.15f, sink = .4f, tilt = 9f, lean = 12f, d0 = 70f, d1 = 160f, d2 = 420f, shadow = true, island = true, flat = .32f, chance = .85f },
            new Species { mesh = "broad2", cell = 16f, offMin = 8f, offMax = 56f, scaleMin = .5f, scaleMax = .85f, sink = .5f, tilt = 6f, lean = 6f, d0 = 42f, d1 = 95f, d2 = 320f, shadow = true, flat = .5f, chance = .5f },
            new Species { mesh = "bush", lods = 2, cell = 5.5f, offMin = 2f, offMax = 56f, scaleMin = .5f, scaleMax = 1.2f, d0 = 50f, d1 = 230f, chance = .65f, island = true, flat = .32f, patch = .35f },
            new Species { mesh = "flowerbush", lods = 2, cell = 8f, offMin = 1.8f, offMax = 22f, scaleMin = .5f, scaleMax = 1f, d0 = 50f, d1 = 190f, chance = .6f, island = true, flat = .4f, patch = .45f },
            new Species { mesh = "fern", lods = 2, cell = 3.6f, offMin = 1.2f, offMax = 14f, aboveMin = .4f, scaleMin = .5f, scaleMax = 1.1f, d0 = 38f, d1 = 90f, island = true, chance = .6f, flat = .4f, sink = .05f },
            new Species { mesh = "grass", lods = 1, cell = 2.7f, offMin = .8f, offMax = 13f, aboveMin = .3f, scaleMin = .6f, scaleMax = 1.3f, d0 = 80f, island = true, patch = .38f, flat = .45f, sink = .05f },
            new Species { mesh = "batu_tepi", scan = "batu", lods = 2, cell = 6f, offMin = -1f, offMax = 12f, aboveMin = -.8f, scaleMin = .45f, scaleMax = 2f, tilt = 25f, d0 = 60f, d1 = 240f, landmark = true, patch = .36f, shadow = true, flat = .2f, sink = .25f },
            new Species { mesh = "batu_tinggi", scan = "batu", lods = 2, cell = 9f, offMin = -.5f, offMax = 16f, aboveMin = -.8f, scaleMin = .6f, scaleMax = 2.4f, tilt = 16f, d0 = 60f, d1 = 240f, landmark = true, patch = .4f, shadow = true, flat = .2f, sink = .25f },
            new Species { mesh = "tower1", cell = 74f, offMin = 105f, offMax = 330f, aboveMin = -500f, scaleMin = .75f, scaleMax = 1.35f, sink = -4f, d0 = 120f, d1 = 260f, d2 = 1000f, landmark = true, flat = 0f, chance = .55f },
            new Species { mesh = "tower2", cell = 62f, offMin = 92f, offMax = 300f, aboveMin = -500f, scaleMin = .7f, scaleMax = 1.3f, sink = 0f, d0 = 120f, d1 = 260f, d2 = 1000f, landmark = true, flat = 0f, chance = .5f },
            new Species { mesh = "tower3", cell = 70f, offMin = 98f, offMax = 330f, aboveMin = -500f, scaleMin = .7f, scaleMax = 1.4f, sink = -2f, d0 = 120f, d1 = 260f, d2 = 1000f, landmark = true, flat = 0f, chance = .5f },
        };
        static readonly Species[] Senja =
        {
            new Species { mesh = "teratai_hias", scan = "teratai", floating = true, lods = 2, cell = 14f, offMin = -5f, offMax = -1.2f, scaleMin = 1f, scaleMax = 1.7f, d0 = 70f, d1 = 260f, chance = .35f, patch = .5f },
            new Species { mesh = "teratai_daun", scan = "teratai", floating = true, lods = 2, cell = 14f, offMin = -6f, offMax = -.8f, scaleMin = .9f, scaleMax = 1.6f, d0 = 60f, d1 = 220f, chance = .35f, patch = .5f },
            new Species { mesh = "tunggul", scan = "tunggul", lods = 2, cell = 26f, offMin = .8f, offMax = 9f, aboveMin = .1f, aboveMax = 3f, scaleMin = .7f, scaleMax = 1.4f, d0 = 50f, d1 = 170f, chance = .5f, shadow = true, flat = .55f, sink = .2f },
            new Species { mesh = "coconut", cell = 9.5f, offMin = 6f, offMax = 70f, aboveMin = 1.3f, scaleMin = .8f, scaleMax = 1.35f, tilt = 6f, lean = 12f, d0 = 80f, d1 = 180f, d2 = 460f, shadow = true, island = true, chance = .6f, flat = .55f },
            new Species { mesh = "coconut2", cell = 11f, offMin = 5f, offMax = 60f, aboveMin = 1.1f, scaleMin = .75f, scaleMax = 1.2f, tilt = 6f, lean = 16f, d0 = 80f, d1 = 180f, d2 = 420f, shadow = true, island = true, chance = .6f, flat = .55f },
            new Species { mesh = "broad", cell = 13f, offMin = 24f, offMax = 100f, aboveMin = 3f, scaleMin = .6f, scaleMax = 1.05f, sink = .5f, tilt = 6f, d0 = 42f, d1 = 95f, d2 = 420f, shadow = true, flat = .45f, chance = .7f },
            new Species { mesh = "pandan", lods = 2, cell = 5f, offMin = 4f, offMax = 28f, aboveMin = 1.2f, scaleMin = .6f, scaleMax = 1.3f, d0 = 55f, d1 = 170f, island = true, chance = .6f, patch = .36f },
            new Species { mesh = "flowerbush", lods = 2, cell = 7f, offMin = 8f, offMax = 40f, aboveMin = 1.8f, scaleMin = .6f, scaleMax = 1.2f, d0 = 50f, d1 = 190f, chance = .6f, island = true, patch = .42f },
            new Species { mesh = "bush", lods = 2, cell = 6f, offMin = 9f, offMax = 48f, aboveMin = 2f, scaleMin = .6f, scaleMax = 1.4f, d0 = 50f, d1 = 210f, chance = .7f, flat = .45f },
            new Species { mesh = "grass", lods = 1, cell = 2.8f, offMin = 4f, offMax = 18f, aboveMin = 1.2f, scaleMin = .7f, scaleMax = 1.5f, d0 = 95f, island = true, patch = .42f, sink = .05f },
            new Species { mesh = "batu_kecil0", scan = "kerikil", lods = 1, cell = 5f, offMin = .5f, offMax = 7f, aboveMin = .02f, aboveMax = 1.6f, scaleMin = .3f, scaleMax = .8f, d0 = 80f, island = true, patch = .46f, landmark = true, sink = 0f },
            new Species { mesh = "batu_tepi", scan = "batu", lods = 2, cell = 11f, offMin = -2f, offMax = 9f, aboveMin = -1f, scaleMin = .7f, scaleMax = 2.6f, tilt = 25f, d0 = 70f, d1 = 260f, landmark = true, patch = .43f, shadow = true, flat = .3f, sink = .3f },
            new Species { mesh = "batu_tinggi", scan = "batu", lods = 2, cell = 16f, offMin = -1f, offMax = 14f, aboveMin = -1f, scaleMin = .7f, scaleMax = 2.8f, tilt = 18f, d0 = 70f, d1 = 260f, landmark = true, patch = .45f, shadow = true, flat = .3f, sink = .3f },
            new Species { mesh = "batang_tepi", scan = "batang", lods = 1, cell = 30f, offMin = 1.5f, offMax = 6f, aboveMin = .1f, aboveMax = 1.5f, scaleMin = .5f, scaleMax = .9f, d0 = 130f, chance = .6f, shadow = true, sink = .1f },
            new Species { mesh = "clump", lods = 2, cell = 19f, offMin = 80f, offMax = 230f, aboveMin = 4f, scaleMin = .6f, scaleMax = 1.1f, sink = 1.5f, d0 = 130f, d1 = 620f, flat = .3f },
        };
        static readonly Species[] Home =
        {
            new Species { mesh = "teratai_hias", scan = "teratai", floating = true, lods = 2, cell = 8f, offMin = -5f, offMax = -1.2f, scaleMin = 1f, scaleMax = 1.7f, d0 = 70f, d1 = 260f, chance = .7f, patch = .3f },
            new Species { mesh = "teratai_daun", scan = "teratai", floating = true, lods = 2, cell = 8f, offMin = -6f, offMax = -.8f, scaleMin = .9f, scaleMax = 1.6f, d0 = 60f, d1 = 220f, chance = .7f, patch = .3f },
            new Species { mesh = "tunggul", scan = "tunggul", lods = 2, cell = 17f, offMin = .8f, offMax = 9f, aboveMin = .1f, aboveMax = 3f, scaleMin = .7f, scaleMax = 1.4f, d0 = 50f, d1 = 170f, chance = .5f, shadow = true, flat = .55f, sink = .2f },
            new Species { mesh = "broad", cell = 9f, offMin = 7f, offMax = 60f, scaleMin = .7f, scaleMax = 1.2f, sink = .5f, tilt = 5f, d0 = 90f, d1 = 150f, d2 = 330f, shadow = true, flat = .5f, chance = .8f },
            new Species { mesh = "emergent", cell = 15f, offMin = 13f, offMax = 78f, scaleMin = .75f, scaleMax = 1.15f, sink = .5f, d0 = 80f, d1 = 170f, d2 = 400f, shadow = true, flat = .5f, chance = .8f },
            new Species { mesh = "coconut", cell = 11f, offMin = 4f, offMax = 24f, scaleMin = .8f, scaleMax = 1.2f, tilt = 5f, lean = 14f, d0 = 100f, d1 = 180f, d2 = 320f, shadow = true, chance = .7f },
            new Species { mesh = "banana", lods = 2, cell = 7f, offMin = 3f, offMax = 18f, scaleMin = .7f, scaleMax = 1.2f, d0 = 80f, d1 = 180f, chance = .6f },
            new Species { mesh = "flowerbush", lods = 2, cell = 5f, offMin = 2.4f, offMax = 16f, scaleMin = .6f, scaleMax = 1.2f, d0 = 80f, d1 = 180f, chance = .7f },
            new Species { mesh = "fern", lods = 2, cell = 2.8f, offMin = 1.6f, offMax = 12f, aboveMin = .4f, scaleMin = .7f, scaleMax = 1.4f, d0 = 60f, d1 = 110f, chance = .8f, sink = .05f },
            new Species { mesh = "reed", lods = 1, cell = 2.5f, offMin = .3f, offMax = 4f, aboveMin = -.12f, aboveMax = 1f, scaleMin = .6f, scaleMax = 1.2f, d0 = 110f, patch = .42f, sink = .1f, flat = .4f },
            new Species { mesh = "batu_tepi", scan = "batu", lods = 2, cell = 7f, offMin = -1f, offMax = 7f, aboveMin = -.8f, scaleMin = .5f, scaleMax = 1.6f, tilt = 20f, d0 = 70f, d1 = 200f, landmark = true, patch = .4f, shadow = true, flat = .3f, sink = .25f },
            new Species { mesh = "clump", lods = 2, cell = 17f, offMin = 62f, offMax = 290f, scaleMin = .8f, scaleMax = 1.4f, sink = 1.5f, d0 = 140f, d1 = 520f, flat = .2f },
        };
    }
}
