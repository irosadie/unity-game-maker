using UnityEngine;

namespace Acuan.Core
{
    /// <summary>
    /// Satu jempol untuk dua hal. Menahan diam = menukik. Menggeser menyamping = belok tanpa menukik;
    /// menarik ke bawah menambah tukikan saat sedang belok. Semua jarak dalam pecahan lebar layar.
    /// </summary>
    public sealed class GestureReader
    {
        const float HoldDelay = 0.11f;
        const float SideThreshold = 0.022f;
        const float DownThreshold = 0.07f;
        const float FullSteer = 0.20f;
        const float DeadZone = 0.012f;

        Vector2 origin, start;
        float held;
        bool touching, sideFirst, dive, latched, moved;

        public bool TapToHold;
        public float Sensitivity = 1f;

        public GlideInput Update(bool down, Vector2 position, float dt)
        {
            if (!down)
            {
                if (touching && TapToHold && !moved && held < 0.3f) latched = !latched;
                touching = false; dive = false; sideFirst = false; held = 0f;
                return new GlideInput { dive = TapToHold && latched };
            }
            if (!touching)
            {
                touching = true; origin = start = position; held = 0f; sideFirst = false; dive = false; moved = false;
            }
            held += dt;
            Vector2 d = position - origin;
            float travelX = Mathf.Abs(position.x - start.x);
            if (travelX > SideThreshold || Mathf.Abs(position.y - start.y) > SideThreshold) moved = true;

            if (!dive && !sideFirst)
            {
                if (travelX > SideThreshold) sideFirst = true;
                else if (held >= HoldDelay) dive = true;
            }
            if (sideFirst)
            {
                if (d.y < -DownThreshold) dive = true;
                else if (d.y > -DownThreshold * 0.5f) dive = false;
            }

            // Titik asal ikut terseret supaya jempol tidak pernah kehabisan ruang.
            float full = FullSteer / Mathf.Max(0.25f, Sensitivity);
            if (Mathf.Abs(d.x) > full) origin.x = position.x - Mathf.Sign(d.x) * full;
            if (d.y > 0f) origin.y = position.y;
            else if (d.y < -DownThreshold * 1.8f) origin.y = position.y + DownThreshold * 1.8f;

            float x = position.x - origin.x;
            float steer = Mathf.Abs(x) < DeadZone ? 0f : Mathf.Sign(x) * (Mathf.Abs(x) - DeadZone) / (full - DeadZone);
            return new GlideInput { steer = Mathf.Clamp(steer, -1f, 1f), dive = TapToHold ? latched || (sideFirst && dive) : dive };
        }

        public void Reset() { touching = false; latched = false; dive = false; sideFirst = false; held = 0f; }
    }
}
