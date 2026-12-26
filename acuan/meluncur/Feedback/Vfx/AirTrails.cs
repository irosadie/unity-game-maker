using Acuan.Core;
using UnityEngine;

namespace Acuan.Feedback
{
    /// <summary>Jejak spiral dari ujung kanopi saat mengayun atau miring tajam, dan pita pelangi di belakang papan.</summary>
    public sealed class AirTrails
    {
        readonly TrailRenderer[] tips = new TrailRenderer[4];   // 0-1 inti kiri/kanan, 2-3 heliks kiri/kanan
        readonly TrailRenderer rainbow;
        float power, phase, ribbon, coil;

        public AirTrails(Transform host)
        {
            var soft = Fx.Load("Trail");
            for (int i = 0; i < 4; i++) tips[i] = Make(host, "Ujung kanopi " + i, soft, i < 2 ? 0.55f : 0.9f, i < 2 ? 0.16f : 0.13f);
            rainbow = Make(host, "Pita pelangi", Fx.Load("Rainbow"), 1.15f, 0.95f);
            rainbow.alignment = LineAlignment.TransformZ;
        }

        static TrailRenderer Make(Transform host, string name, Material m, float time, float width)
        {
            var go = new GameObject(name); go.transform.SetParent(host, false);
            var t = go.AddComponent<TrailRenderer>();
            t.sharedMaterial = m; t.time = time; t.minVertexDistance = 0.12f; t.numCapVertices = 0; t.numCornerVertices = 0;
            t.widthCurve = new AnimationCurve(new Keyframe(0f, 0.55f), new Keyframe(0.25f, 1f), new Keyframe(1f, 0.15f)); t.widthMultiplier = width;
            t.startColor = new Color(1f, 1f, 1f, 0f); t.endColor = new Color(1f, 1f, 1f, 0f); t.emitting = false; Fx.Quiet(t);
            return t;
        }

        public void Kick() => power = 1f;

        public void Tick(float dt, in GlideState s, ICharacterView view, TrailStyle style)
        {
            Transform left = view?.LeftTip, right = view?.RightTip;
            bool open = s.Airborne && s.canopy > 0.6f && left != null && right != null;
            float bank = Mathf.InverseLerp(16f, 34f, Mathf.Abs(s.bank)) * 0.8f, dive = s.mode == GlideMode.Dive ? 0.55f * Mathf.InverseLerp(20f, 30f, s.speed) : 0f;
            float want = !open ? 0f : s.mode == GlideMode.Swoop ? 1f : Mathf.Max(bank, dive);
            power = Mathf.MoveTowards(power, want, dt * (want > power ? 6f : 1.3f));
            // Saat mengayun, heliks meninggalkan ujung kanopi lalu melilit lintasan terbang, sehingga terlihat di layar potret yang sempit.
            bool swoop = s.mode == GlideMode.Swoop;
            coil = Mathf.MoveTowards(coil, swoop ? 1f : 0f, dt * (swoop ? 4.5f : 2.2f));
            phase += dt * Mathf.Lerp(17f, 21f, coil);
            bool emit = open && power > 0.05f;
            for (int i = 0; i < 4; i++)
            {
                var t = tips[i];
                if (emit)
                {
                    Transform tip = i % 2 == 0 ? left : right;
                    Vector3 p = tip.position;
                    if (i >= 2)
                    {
                        float a = (i == 2 ? phase : -phase + 1.2f), r = 0.27f * power;
                        Vector3 f = s.Velocity.normalized, side = Vector3.Cross(Vector3.up, f).normalized, up = Vector3.Cross(f, side);
                        p += (side * Mathf.Cos(a) + up * Mathf.Sin(a)) * r;
                        float w = coil * coil * (3f - 2f * coil), b = phase * 0.5f + (i == 2 ? Mathf.PI : 0f);
                        Vector3 around = s.position + Vector3.up * 1.3f - f * 0.6f + (side * Mathf.Cos(b) + up * Mathf.Sin(b)) * 1.55f;
                        p = Vector3.Lerp(p, around, w);
                    }
                    if (!t.emitting) { t.transform.position = p; t.Clear(); }
                    t.transform.position = p;
                }
                t.emitting = emit;
                t.startColor = new Color(1f, 1f, 1f, (i < 2 ? 0.50f : 0.72f) * power);
            }

            bool showRibbon = style == TrailStyle.Rainbow && s.Airborne && s.altitude > 0.5f;
            ribbon = Mathf.MoveTowards(ribbon, showRibbon ? 1f : 0f, dt * 2.5f);
            if (showRibbon)
            {
                Vector3 p = s.position - s.Forward * 1.15f + Vector3.up * 0.05f;
                if (!rainbow.emitting) { rainbow.transform.position = p; rainbow.Clear(); }
                // Pita rebah datar mengikuti kemiringan; sumbu Z transform adalah arah hadap pita.
                rainbow.transform.SetPositionAndRotation(p, Quaternion.LookRotation(Quaternion.Euler(0f, s.yaw, -s.bank) * Vector3.up, s.Forward));
            }
            rainbow.emitting = showRibbon; rainbow.startColor = new Color(1f, 1f, 1f, 0.9f * ribbon);
        }

        public void Reset()
        {
            power = 0f; ribbon = 0f; coil = 0f;
            foreach (var t in tips) { t.emitting = false; t.Clear(); }
            rainbow.emitting = false; rainbow.Clear();
        }
    }
}
