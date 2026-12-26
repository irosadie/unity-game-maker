using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Example.Game
{
    /// <summary>Seated pose with IK from the hands to the handlebars and the feet to the pegs or the road surface.</summary>
    public class RiderRig : MonoBehaviour
    {
        public readonly Dictionary<string, Transform> b = new Dictionary<string, Transform>(); public Renderer headRenderer; public bool driver; public float headTurn, headNod; Quaternion headBase, spineBase; Transform holder; readonly Dictionary<Transform, Quaternion> restRot = new Dictionary<Transform, Quaternion>(); readonly Dictionary<string, Vector3> restPos = new Dictionary<string, Vector3>();
        const float ReverseStride = .64f;
        public const float ShoeSoleDepth = .096f;
        float feetOnGround, stepDistance;
        Vector3 seatedPosition;
        Quaternion leftShoe, rightShoe;
        Renderer visorRenderer;
        public Transform Head => b["head"];

        public static RiderRig Attach(GameObject prefab, Transform parent, SitPose pose, Vector3 seat, bool driver)
        {
            var g = Instantiate(prefab, parent); var r = g.AddComponent<RiderRig>(); r.driver = driver; r.Init(); var an = g.GetComponentInChildren<Animation>(); if (an) an.enabled = false; r.Sit(pose, seat); return r;
        }
        void Init()
        {
            foreach (var t in GetComponentsInChildren<Transform>())
            {
                b[t.name] = t;
                if (t.name.StartsWith("lowerarm") || t.name.StartsWith("hand_") || t.name.StartsWith("calf_") || t.name.StartsWith("foot_")) restPos[t.name] = t.localPosition;
            }
            var head = transform.Find("head");
            if (head) headRenderer = head.GetComponent<Renderer>();
            holder = transform.Find("frame");
            if (!driver) return;
            leftShoe = ShoeFrame(b["foot_l"], b["ball_l"], transform.up);
            rightShoe = ShoeFrame(b["foot_r"], b["ball_r"], transform.up);
            var visor = Head.Find("visor");
            if (visor) visorRenderer = visor.GetComponent<Renderer>();
        }

        public static Quaternion ShoeFrame(Transform foot, Transform ball, Vector3 up)
        {
            var forward = Vector3.ProjectOnPlane(ball.position - foot.position, up);
            return Quaternion.Inverse(foot.rotation) * Quaternion.LookRotation(forward, up);
        }

        public void ShowHead(bool visible)
        {
            if (headRenderer) headRenderer.shadowCastingMode = visible ? ShadowCastingMode.On : ShadowCastingMode.ShadowsOnly;
            if (visorRenderer) visorRenderer.enabled = visible;
        }
        void Sit(SitPose p, Vector3 seat)
        {
            for (int i = 0; i < p.bones.Length; i++) if (b.TryGetValue(p.bones[i], out var t) && t != holder && t != transform) t.localRotation = p.rotations[i];
            var pel = b["pelvis"]; transform.localRotation = Quaternion.identity; transform.localPosition = Vector3.zero; var off = transform.parent.InverseTransformPoint(pel.position); transform.localPosition = seat - off; headBase = b["head"].localRotation; spineBase = b["spine_02"].localRotation; foreach (var n in new[] { "upperarm", "lowerarm", "hand", "thigh", "calf", "foot" }) foreach (var s in new[] { "_l", "_r" }) if (b.TryGetValue(n + s, out var q)) restRot[q] = q.localRotation;
            seatedPosition = transform.localPosition;
        }
        public void Solve(Bike k, float dt = 0)
        {
            if (b.Count == 0) return; foreach (var r in restPos) b[r.Key].localPosition = r.Value; foreach (var r in restRot) r.Key.localRotation = r.Value; b["spine_02"].localRotation = spineBase; b["head"].localRotation = headBase; var up = k.visual.up; var fw = k.visual.forward; var rt = k.visual.right;
            if (driver)
            {
                feetOnGround = Mathf.MoveTowards(feetOnGround, k.FootSupport, dt * 7);
                transform.localPosition = seatedPosition + new Vector3(0, -.045f, .025f) * feetOnGround;
                stepDistance = k.BackingUp ? Mathf.Repeat(stepDistance + k.speed * dt, ReverseStride) : 0;
                b["spine_02"].Rotate(rt, 17, Space.World); b["head"].Rotate(rt, -15, Space.World); b["spine_02"].Rotate(fw, k.lean * .12f, Space.World);
                b["head"].Rotate(fw, k.lean * .55f, Space.World); b["head"].Rotate(up, headTurn, Space.World); b["head"].Rotate(rt, headNod, Space.World);
                for (int s = 0; s < 2; s++) { bool left = s == 0; string x = left ? "_l" : "_r"; float sg = left ? -1 : 1; var rel = b["hand" + x].rotation; Limb(b["upperarm" + x], b["lowerarm" + x], b["hand" + x], k.GripWorld(left) - k.steering.forward * .085f + up * .03f, -up * 1.1f + rt * sg * .8f - fw * .3f, true); b["hand" + x].rotation = Quaternion.AngleAxis(k.steerAngle, up) * rel; Leg(k, x, sg, k.pegF); }
            }
            else for (int s = 0; s < 2; s++) { string x = s == 0 ? "_l" : "_r"; float sg = s == 0 ? -1 : 1; Limb(b["upperarm" + x], b["lowerarm" + x], b["hand" + x], k.visual.TransformPoint(new Vector3(sg * .17f, .98f, -.36f)), -up + rt * sg); Leg(k, x, sg, k.pegB); }
        }
        void Leg(Bike k, string x, float sg, Vector3 peg)
        {
            if (!b.TryGetValue("thigh" + x, out var thigh)) return;
            var foot = b["foot" + x];
            peg.x = Mathf.Abs(peg.x) * sg;
            var target = k.visual.TransformPoint(peg + new Vector3(0, .07f, -.06f));
            var rotation = k.visual.rotation * Quaternion.Euler(0, sg * 8, 0) * Quaternion.Inverse(transform.rotation) * foot.rotation;
            bool groundedFoot = false;
            if (driver && feetOnGround > 0)
            {
                float z = 0, lift = 0;
                if (k.BackingUp)
                {
                    // The planted foot moves forward relative to the motorbike, then lifts to step backward.
                    const float stance = .62f;
                    float phase = Mathf.Repeat(stepDistance / ReverseStride + (sg > 0 ? .5f : 0), 1);
                    float swing = Mathf.InverseLerp(stance, 1, phase);
                    float amount = Mathf.InverseLerp(.04f, .55f, k.speed);
                    z = ReverseStride * Mathf.Lerp(Mathf.Min(phase, stance) - stance / 2, -stance / 2, swing) * amount;
                    lift = Mathf.Sin(Mathf.PI * swing) * .12f * amount;
                }
                var footprint = k.transform.TransformPoint(new Vector3(sg * .31f, 0, k.seat.z + .16f + z));
                if (Physics.Raycast(footprint + Vector3.up * .6f, Vector3.down, out var hit, 1.2f, Bike.GroundMask, QueryTriggerInteraction.Ignore))
                {
                    groundedFoot = true;
                    target = Vector3.Lerp(target, hit.point + hit.normal * (ShoeSoleDepth + .002f + lift), feetOnGround);
                    var along = Quaternion.AngleAxis(sg * 10, hit.normal) * Vector3.ProjectOnPlane(k.Forward, hit.normal).normalized;
                    var grounded = Quaternion.LookRotation(along, hit.normal) * Quaternion.Inverse(sg < 0 ? leftShoe : rightShoe);
                    rotation = Quaternion.Slerp(rotation, grounded, feetOnGround);
                }
            }
            float kneeOut = groundedFoot ? Mathf.Lerp(.35f, .65f, feetOnGround) : .35f;
            Limb(thigh, b["calf" + x], foot, target, k.visual.forward * 1.2f + k.visual.up * .7f + k.visual.right * sg * kneeOut, groundedFoot);
            foot.rotation = rotation;
        }
        public static void Limb(Transform a, Transform m, Transform e, Vector3 target, Vector3 pole, bool stretch = false)
        {
            // Allow a little reach tolerance for the grips and pegs on sloped terrain.
            float need = Vector3.Distance(a.position, target) * 1.015f, have = Vector3.Distance(a.position, m.position) + Vector3.Distance(m.position, e.position); if (stretch) { float k = Mathf.Clamp(need / Mathf.Max(.01f, have), 1, 1.22f); var ep = e.localPosition; m.position = a.position + (m.position - a.position) * k; e.localPosition = ep * k; }
            float l1 = Vector3.Distance(a.position, m.position), l2 = Vector3.Distance(m.position, e.position); var to = target - a.position; float d = Mathf.Clamp(to.magnitude, .05f, (l1 + l2) * .998f); var dir = to.normalized; float c = Mathf.Clamp((l1 * l1 + d * d - l2 * l2) / (2 * l1 * d), -1, 1); var pp = Vector3.ProjectOnPlane(pole, dir).normalized; var mid = a.position + dir * (l1 * c) + pp * (l1 * Mathf.Sqrt(1 - c * c));
            a.rotation = Quaternion.FromToRotation(m.position - a.position, mid - a.position) * a.rotation; m.rotation = Quaternion.FromToRotation(e.position - m.position, a.position + dir * d - m.position) * m.rotation;
        }
    }
}
