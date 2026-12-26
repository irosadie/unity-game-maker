using System.Collections.Generic;
using UnityEngine;

namespace Example.Core
{
    /// <summary>Fish belonging to one jump ramp or portal. item = its index in CourseField.</summary>
    public struct RewardPoint
    {
        public Vector3 position;
        public int item;
    }

    /// <summary>
    /// Reward fish placed from the start of the mission: an arc above jump ramps and a row after portals.
    /// Positions are predicted by sending an untouched player through that object.
    /// </summary>
    public static class RewardFish
    {
        const float LaneGap = 1.5f;
        /// <summary>The arrival speed assumed as typical when predicting a jump arc.</summary>
        const float JumpApproach = 25f;

        public static List<RewardPoint> Plan(RouteProfile route, GlideTuning tuning, CourseField course)
        {
            var fish = new List<RewardPoint>();
            var motor = new GlideMotor(route, tuning);
            bool entered = false;
            motor.Ramped += _ => entered = true;
            motor.Ringed += _ => entered = true;
            float finish = route.Length - route.FinishZone - 10f;
            var items = course.Items;
            for (int i = 0; i < items.Count; i++)
            {
                var item = items[i];
                bool ramp = item.kind == CourseKind.Ramp;
                if (!ramp && item.kind != CourseKind.Ring) continue;

                // The row stops before the next ramp or portal so they do not overlap.
                float end = finish;
                for (int n = i + 1; n < items.Count; n++)
                    if (items[n].kind == CourseKind.Ramp || items[n].kind == CourseKind.Ring) { end = Mathf.Min(end, items[n].position.z - 4f); break; }

                Vector3 forward = Quaternion.Euler(0f, item.yaw, 0f) * Vector3.forward;
                Vector3 start = item.position - forward * 2f - (ramp ? Vector3.zero : Vector3.up * 1.2f);
                motor.Course = new CourseField(new[] { item });
                motor.Place(start, item.yaw, ramp ? JumpApproach : tuning.boostSpeed);
                entered = false;

                float spacing = ramp ? 4.2f : 6f, after = 0f;
                int rows = ramp ? 7 : 8;
                Vector3 last = start;
                for (int step = 0; step < 300 && rows > 0; step++)
                {
                    motor.Step(default, GlideMotor.StepSize);
                    if (!entered) continue;
                    after += GlideMotor.StepSize;
                    var s = motor.State;
                    if (after > 1.8f || s.position.z > end || (ramp && !s.Airborne)) break;
                    if (after < 0.1f || (s.position - last).sqrMagnitude < spacing * spacing) continue;
                    last = s.position;
                    rows--;
                    Vector3 side = Vector3.Cross(Vector3.up, s.Forward).normalized;
                    for (int lane = -1; lane <= 1; lane++)
                        Add(fish, route, course, s.position + Vector3.up * 1.1f + side * (lane * LaneGap), i);
                }
            }
            return fish;
        }

        /// <summary>Removes ordinary fish in the reward area, so the arrangement reads clearly.</summary>
        public static void Clear(List<Vector3> plain, List<RewardPoint> rewards)
        {
            var spans = new Dictionary<int, Vector2>();
            foreach (var r in rewards)
            {
                var span = spans.TryGetValue(r.item, out var found) ? found : new Vector2(r.position.z, r.position.z);
                spans[r.item] = new Vector2(Mathf.Min(span.x, r.position.z), Mathf.Max(span.y, r.position.z));
            }
            plain.RemoveAll(p =>
            {
                foreach (var span in spans.Values)
                    if (p.z > span.x - 8f && p.z < span.y + 4f) return true;
                return false;
            });
        }

        /// <summary>Fish must never lure the player into a hard object.</summary>
        static void Add(List<RewardPoint> fish, RouteProfile route, CourseField course, Vector3 p, int owner)
        {
            p.y = Mathf.Max(p.y, route.SurfaceHeight(p.x, p.z) + 0.7f);
            for (int i = course.FirstAt(p.z - 8f); i < course.Items.Count && course.Items[i].position.z < p.z + 8f; i++)
            {
                var item = course.Items[i];
                Vector3 feet = p - Vector3.up * 1.1f;
                if (item.Solid && item.Reaches(feet)) return;
            }
            fish.Add(new RewardPoint { position = p, item = owner });
        }
    }
}
