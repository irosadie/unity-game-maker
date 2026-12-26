using UnityEngine;

namespace Acuan.Characters
{
    /// <summary>Anak kucing: melambai minta dijemput, atau duduk manis sebagai penumpang papan.</summary>
    public sealed class KittenView : MonoBehaviour
    {
        Rig rig; Mesh accessory;
        int body, head, earL, earR, arm, tail, eyeL, eyeR;
        Vector3 armRest; Quaternion armBind;
        float time, phase, blinkAt, excite; bool passenger;

        internal void Build(string id)
        {
            var look = Coats.Kitten(id);
            rig = new Rig("anak_kucing", transform, look.palette);
            body = rig.Index("body"); head = rig.Index("head"); earL = rig.Index("earL"); earR = rig.Index("earR"); arm = rig.Index("armR"); tail = rig.Index("tail"); eyeL = rig.Index("eyeL"); eyeR = rig.Index("eyeR");
            armBind = rig.RestRotation(arm); armRest = armBind * Vector3.forward;
            var source = CharacterFactory.Load<Mesh>("acc_" + look.accessory);
            if (source != null)
            {
                accessory = Instantiate(source); MeshPainter.Paint(accessory, look.palette);
                int bone = look.accessory == "syal" || look.accessory == "lonceng" ? body : head;
                CharacterFactory.Prop("Aksesori", rig[bone], accessory, "Bulu").transform.localPosition = -rig.BindPosition(bone);
            }
            int h = 7; foreach (char c in id ?? "") h = h * 31 + c;
            phase = (h & 1023) / 1023f * 6.28f; blinkAt = 1f + phase * 0.4f;
            Tick(0f);
        }

        /// <summary>Penumpang tidak melambai terus; sesekali saja saat senang.</summary>
        internal void RideAlong() { passenger = true; excite = 1.4f; }
        internal void Cheer() => excite = 1.5f;

        void LateUpdate() => Tick(Time.deltaTime);

        internal void Tick(float dt)
        {
            time += dt; excite = Mathf.Max(0f, excite - dt);
            float t = time + phase, cycle = Mathf.Repeat(t, 5.2f);
            float wave = passenger ? Ease.Smooth(excite * 3f) : Ease.Window(cycle, 3.9f, 0.3f, 0.35f);
            float hop = Mathf.Abs(Mathf.Sin(t * 5.4f)) * wave;
            float squash = 1f + 0.045f * Mathf.Sin(t * 10.8f - 1.2f) * wave + 0.012f * Mathf.Sin(t * 2.6f);
            rig[body].localPosition = rig.RestPosition(body) + Vector3.up * (hop * (passenger ? 0.04f : 0.075f));
            rig[body].localScale = new Vector3(2f - squash, squash, 2f - squash);
            rig[body].localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(t * 5.4f) * 4f * wave);
            rig[head].localRotation = Quaternion.Euler(Mathf.Sin(t * 1.3f) * 3f - wave * 5f, Mathf.Sin(t * 0.7f) * 9f, Mathf.Sin(t * 1.9f) * 5f + wave * 7f * Mathf.Sin(t * 5.4f + 0.6f));
            Vector3 up = Quaternion.Euler(0f, 0f, 20f * Mathf.Sin(t * 11f)) * new Vector3(0.45f, 0.85f, 0.10f);
            Vector3 rest = new Vector3(0.18f, -0.75f, 0.45f);
            rig[arm].localRotation = Quaternion.FromToRotation(armRest, Vector3.Slerp(rest, up, wave)) * armBind;
            rig[tail].localRotation = Quaternion.Euler(0f, Mathf.Sin(t * 3.1f) * 10f, 0f);
            float flick = Mathf.Max(0f, Mathf.Sin(t * 1.1f) - 0.93f) * 9f * Mathf.Sin(t * 40f);
            rig[earL].localRotation = Quaternion.Euler(0f, 0f, 5f * hop + flick * 14f); rig[earR].localRotation = Quaternion.Euler(0f, 0f, -5f * hop);
            blinkAt -= dt; if (blinkAt < -0.13f) blinkAt = 2.2f + Mathf.Repeat(t * 1.7f, 2.4f);
            var open = new Vector3(1f, blinkAt < 0f ? 0.12f : 1f, 1f); rig[eyeL].localScale = open; rig[eyeR].localScale = open;
        }

        void OnDestroy() { rig?.Dispose(); CharacterFactory.Discard(accessory); }
    }
}
