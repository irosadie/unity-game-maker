using UnityEngine;

namespace __NS__.Core
{
    /// <summary>Semua angka rasa gerak. Disimpan sebagai aset supaya bisa disetel tanpa mengubah kode.</summary>
    [CreateAssetMenu(menuName = "Game/Tuning")]
    public sealed class Tuning : ScriptableObject
    {
        public float cruise = 17f;
        [Tooltip("Laju saat menahan jari.")] public float fast = 36f;
        [Tooltip("Seberapa cepat laju menyusul targetnya, per detik.")] public float accelerate = 1.6f;
        public float turnRate = 68f;
        [Tooltip("Meluruskan diri ke jalur saat tidak disentuh, derajat per detik.")] public float alignRate = 32f;
        public float steerResponse = 9f;
        public float boostSpeed = 48f, boostSeconds = 4f, boostMinEnergy = 0.25f, startEnergy = 0.5f;
        public int lives = 6;
    }
}
