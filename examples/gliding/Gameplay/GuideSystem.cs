using Example.Core;
using UnityEngine;

namespace Example.Gameplay
{
    /// <summary>Layered direction guidance (PRD 8.1): fireflies after 4 seconds, marker after 8 seconds.</summary>
    public sealed class GuideSystem
    {
        readonly RouteProfile route;
        float lost;
        public int Level { get; private set; }
        public GuideSystem(RouteProfile route) { this.route = route; }

        public void Tick(in GlideState s, float dt)
        {
            float z = s.position.z;
            float offset = Mathf.Abs(s.position.x - route.CenterX(z)) / Mathf.Max(1f, route.HalfWidth(z));
            bool away = offset > 0.92f || Mathf.Abs(Mathf.DeltaAngle(s.yaw, route.TangentYaw(z))) > 50f;
            lost = away ? lost + dt : Mathf.Max(0f, lost - dt * 3f);
            int level = lost > 8f ? 2 : lost > 4f ? 1 : 0;
            if (level == Level) return;
            Level = level;
            Vector3 aim = new Vector3(route.CenterX(z + 40f), s.position.y, z + 40f) - s.position;
            GameEvents.RaiseGuideChanged(level, aim.normalized);
        }
    }
}
