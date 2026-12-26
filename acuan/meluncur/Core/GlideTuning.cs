using UnityEngine;

namespace Acuan.Core
{
    /// <summary>Semua angka rasa gerak (PRD bagian 7). Ubah lewat Inspector, bukan lewat kode.</summary>
    [CreateAssetMenu(menuName = "Acuan/Glide Tuning", fileName = "GlideTuning")]
    public sealed class GlideTuning : ScriptableObject
    {
        [Header("Umum")]
        public float gravity = 14f;
        public float minSpeed = 5f;
        [Tooltip("Derajat per detik pada kemudi penuh.")]
        public float turnRate = 68f;
        [Tooltip("Kecepatan meluruskan diri ke arah jalur saat tidak disentuh, derajat per detik.")]
        public float alignRate = 16f;
        public float steerResponse = 9f;
        public float maxBank = 40f;

        [Header("Selancar")]
        public float surfCruise = 17f;
        public float surfMax = 36f;
        [Tooltip("Pengali gravitasi saat menekan papan di turunan.")]
        public float pressGravity = 2.2f;
        [Tooltip("Bagian gravitasi yang menjadi laju di lereng ombak.")]
        public float slopePull = 1f;
        [Tooltip("Hambatan air di atas kecepatan jelajah, per detik.")]
        public float surfDrag = 0.06f;
        [Tooltip("Dorongan vertikal saat dilepas di puncak ombak pada 20 m/dtk; mengecil bila lambat, membesar bila kencang.")]
        public float jumpBoost = 6.5f;
        [Tooltip("Toleransi waktu lompat di sekitar puncak ombak, detik.")]
        public float jumpWindow = 0.15f;
        [Tooltip("Lepas terlalu awal di tanjakan diingat selama ini, lalu lompat di puncak, detik.")]
        public float jumpBuffer = 0.3f;

        [Header("Paralayang")]
        public float glideSpeed = 18f;
        public float glideSink = 1.2f;
        public float diveMaxSpeed = 44f;
        public float diveAngle = 48f;
        public float climbAngle = 42f;
        [Range(0.1f, 1f)] public float swoopEfficiency = 0.7f;
        public float pitchRate = 85f;
        [Tooltip("Paralayang hanya terbuka bila perkiraan waktu di udara melebihi ini.")]
        public float canopyMinAirTime = 1.2f;
        [Tooltip("Lompatan ombak tidak membuka paralayang kecuali jatuhnya lebih dalam dari ini (meter)...")]
        public float canopyMinDrop = 7f;
        [Tooltip("...atau perkiraan waktu di udara melebihi ini.")]
        public float canopyLongAirTime = 2.1f;
        public float canopyDeployTime = 0.35f;
        [Tooltip("Tinggi maksimum di atas air sebelum angin naik melemah.")]
        public float ceiling = 95f;

        [Header("Pendaratan")]
        public float smoothAngle = 20f;
        public float splashAngle = 45f;
        public float smoothKeep = 0.95f;
        public float okayKeep = 0.8f;
        public float splashKeep = 0.6f;
        public float splashStun = 0.6f;

        [Header("Boost dan rintangan")]
        public float boostSpeed = 48f;
        [Tooltip("Lama boost bila energi penuh, detik.")]
        public float boostSeconds = 4f;
        public float ringSeconds = 1.6f;
        public float boostMinEnergy = 0.25f;
        public float startEnergy = 0.5f;
        public float fishEnergy = 0.025f;
        public float landingEnergy = 0.12f;
        public float smashEnergy = 0.08f;
        public int lives = 6;
        [Tooltip("Sisa laju setelah menyentuh rintangan lunak.")]
        public float softKeep = 0.55f;
        public float crashStun = 0.9f;
        [Tooltip("Dorongan vertikal papan loncat.")]
        public float rampLift = 15f;

        public GlideTuning WithModifiers(in GlideModifiers m)
        {
            var copy = Instantiate(this);
            copy.surfCruise *= 1f + m.cruiseBonus;
            copy.glideSink = Mathf.Max(0.3f, glideSink - m.sinkReduction);
            copy.swoopEfficiency = Mathf.Min(0.95f, swoopEfficiency + m.swoopBonus);
            return copy;
        }
    }

    /// <summary>Efek peningkatan alat (PRD bagian 12). Nol berarti tanpa peningkatan.</summary>
    [System.Serializable]
    public struct GlideModifiers
    {
        public float cruiseBonus;    // 0..0.15
        public float sinkReduction;  // 0..0.3 m/dtk
        public float swoopBonus;     // 0..0.10
        public float magnetRadius;   // 2..5 m
    }
}
