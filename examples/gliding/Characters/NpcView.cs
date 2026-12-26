using Example.Core;
using UnityEngine;

namespace Example.Characters
{
    /// <summary>Package receiver: breathes, waves, then jumps with joy when the delivery arrives.</summary>
    public sealed class NpcView : MonoBehaviour, INpcView
    {
        const float CatchAt = 0.34f, JoyLength = 2.3f;
        Rig rig; Transform parcel; bool swims;
        int body, head, extra, eyeL, eyeR; readonly int[] arm = new int[2]; readonly Quaternion[] armBind = new Quaternion[2]; readonly Vector3[] armRest = new Vector3[2];
        readonly Vector3[] reach = new Vector3[2];
        float time, wave, joy = -1f, blinkAt = 2f; bool holding; Spring squash;

        public Transform Root => transform;

        internal void Build(string id)
        {
            rig = new Rig("npc_" + id, transform); swims = id == NpcIds.Dolphin;
            body = rig.Index("body"); head = rig.Index("head"); extra = rig.Index("extra"); eyeL = rig.Index("eyeL"); eyeR = rig.Index("eyeR");
            for (int i = 0; i < 2; i++) { arm[i] = rig.Index(i == 0 ? "armL" : "armR"); armBind[i] = rig.RestRotation(arm[i]); armRest[i] = armBind[i] * Vector3.forward; reach[i] = armRest[i]; }
            squash.Set(1f); Tick(0f);
        }

        public void Wave() { if (joy < 0f) wave = 7f; }

        public void ReceivePackage()
        {
            joy = 0f; wave = 0f; holding = false;
            if (parcel == null) { parcel = CharacterFactory.Prop("Package", transform, CharacterFactory.Load<Mesh>("package"), "Fur").transform; }
            parcel.gameObject.SetActive(false);
        }

        void LateUpdate() => Tick(Time.deltaTime);

        internal void Tick(float dt)
        {
            time += dt; wave = Mathf.Max(0f, wave - dt);
            float waving = Ease.Smooth(Mathf.Min(wave, 7f - wave) * 3f), hop = 0f, tilt = Mathf.Sin(time * 1.3f) * 1.5f, lift = 0f, reachOut = 0f, happy = 0f;
            if (joy >= 0f)
            {
                joy += dt; reachOut = Ease.Smooth(joy / 0.28f);
                if (!holding && joy >= CatchAt) { holding = true; parcel.gameObject.SetActive(true); squash.v = -5.5f; }
                float j = joy - 0.62f;
                if (j > 0f && joy < JoyLength) { float beat = Mathf.Repeat(j, 0.52f) / 0.52f; hop = Ease.Hump(beat) * 0.34f * (1f - 0.25f * Mathf.Floor(j / 0.52f)); if (j < 1.56f && Mathf.Repeat(j, 0.52f) < dt) squash.v = -3f; tilt += Mathf.Sin(j * 6f) * 7f; }
                happy = Ease.Smooth(j * 4f); lift = Ease.Window(j, JoyLength - 0.5f, 0.2f, 0.4f);
            }
            float s = squash.Step(1f + Mathf.Sin(time * 2.4f) * 0.014f, 3.4f, 0.32f, dt);
            float sink = swims ? Mathf.Sin(time * 1.7f) * 0.05f - 0.02f : 0f;
            rig[body].localPosition = rig.RestPosition(body) + Vector3.up * (hop + sink + waving * Mathf.Abs(Mathf.Sin(time * 5f)) * 0.05f);
            rig[body].localScale = new Vector3(1f + (1f - s) * 0.6f, s, 1f + (1f - s) * 0.6f);
            rig[body].localRotation = Quaternion.Euler(happy * -3f, 0f, tilt + waving * Mathf.Sin(time * 5f) * 3f);
            rig[head].localRotation = Quaternion.Euler(Mathf.Sin(time * 1.1f) * 2f - lift * 14f, Mathf.Sin(time * 0.6f) * 6f * (1f - reachOut), Mathf.Sin(time * 0.9f) * 3f + waving * 6f + happy * Mathf.Sin(time * 4f) * 4f);
            rig[extra].localRotation = Quaternion.Euler(Mathf.Sin(time * 2.1f) * 4f, Mathf.Sin(time * (happy > 0f ? 9f : 2.2f)) * (6f + happy * 10f), 0f) * rig.RestRotation(extra);

            for (int i = 0; i < 2; i++)
            {
                float side = i == 0 ? -1f : 1f;
                Vector3 want = armRest[i] + new Vector3(0f, Mathf.Sin(time * 1.6f + i) * 0.04f, 0f);
                want = Vector3.Slerp(want, Vector3.Lerp(new Vector3(0.16f * side, 0.02f, 1f), new Vector3(0.42f * side, 1f, 0.42f), lift), reachOut);
                if (i == 1 && waving > 0f) want = Vector3.Slerp(want, Quaternion.Euler(0f, 0f, 24f * Mathf.Sin(time * 9f)) * new Vector3(0.55f, 0.85f, 0.2f), waving);
                reach[i] = Vector3.Slerp(reach[i], want.normalized, Ease.Follow(16f, dt));
                if (dt <= 0f) reach[i] = want.normalized;
                rig[arm[i]].localRotation = Quaternion.FromToRotation(armRest[i], reach[i]) * armBind[i];
            }
            if (holding)
            {
                // The package always sits between both hands.
                Vector3 l = rig[arm[0]].TransformPoint(Vector3.forward * 0.42f), r = rig[arm[1]].TransformPoint(Vector3.forward * 0.42f);
                parcel.SetPositionAndRotation((l + r) * 0.5f + rig[body].TransformDirection(new Vector3(0f, 0.10f + lift * 0.12f, 0.10f * (1f - lift))), rig[body].rotation * Quaternion.Euler(0f, 0f, Mathf.Sin(time * 5f) * 6f * lift));
                parcel.localScale = Vector3.one * Mathf.Min(1f, 0.6f + (joy - CatchAt) * 4f);
            }
            blinkAt -= dt; if (blinkAt < -0.14f) blinkAt = 2.4f + Mathf.Repeat(time * 1.3f, 2.2f);
            var eyes = new Vector3(1f, blinkAt < 0f ? 0.1f : Mathf.Lerp(1f, 0.32f, lift), 1f); rig[eyeL].localScale = eyes; rig[eyeR].localScale = eyes;
        }

        void OnDestroy() => rig?.Dispose();
    }
}
