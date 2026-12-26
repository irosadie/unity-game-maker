using Example.Core;
using UnityEngine;

namespace Example.Gameplay
{
    /// <summary>Follow camera (PRD 7.4): the angle widens with speed, banks at most 8 degrees.</summary>
    public sealed class ChaseCamera : MonoBehaviour
    {
        Camera cam;
        IGlideReadout target;
        IRouteSurface route;
        Vector3 focus, velocity;
        float yaw, pitch, fov, roll, distance, reveal, shake;
        bool snap;

        enum View { None, Chase, Finish, Home }
        View view;
        Vector3 finishPlayer, finishNpc, homePoint;
        float viewTime, orbit, wardrobe;
        bool wardrobeActive; float wardrobeOrbit;

        public Camera Camera => cam;
        void Awake() { cam = GetComponent<Camera>(); GameEvents.LandmarkSeen += OnLandmark; GameEvents.Landed += OnLanded; }
        void OnDestroy() { GameEvents.LandmarkSeen -= OnLandmark; GameEvents.Landed -= OnLanded; }
        void OnLandmark(Vector3 _) => reveal = 0.8f;
        void OnLanded(LandingEvent e) => shake = e.kind == LandingKind.Splash ? 1f : e.kind == LandingKind.Okay ? 0.35f : 0.1f;

        public void Follow(IGlideReadout readout, IRouteSurface surface) { target = readout; route = surface; view = View.Chase; snap = true; reveal = 0f; shake = 0f; viewTime = 0f; }
        public void Finish(Vector3 player, Vector3 npc) { view = View.Finish; finishPlayer = player; finishNpc = npc; viewTime = 0f; }
        public void Home(Vector3 point) { view = View.Home; homePoint = point; viewTime = 0f; wardrobe = 0f; wardrobeActive = false; }
        public void SetWardrobe(bool active, float degrees) { wardrobeActive = active; wardrobeOrbit = degrees; }

        public void Tick(float dt, bool reducedMotion)
        {
            viewTime += dt;
            if (view == View.Chase) Chase(dt, reducedMotion);
            else if (view == View.Finish) FinishShot(dt);
            else if (view == View.Home) HomeShot(dt);
        }

        void Chase(float dt, bool reduced)
        {
            var s = target.State;
            float k = snap ? 1f : 1f - Mathf.Exp(-dt * 5.5f);
            float speed01 = Mathf.InverseLerp(10f, target.Tuning.diveMaxSpeed, s.speed);
            reveal = Mathf.Max(0f, reveal - dt);
            float pull = Mathf.SmoothStep(0f, 1f, reveal / 0.4f) * 3.5f;

            yaw = snap ? s.yaw : Mathf.LerpAngle(yaw, s.yaw, k * 0.75f);
            float wantPitch = s.Airborne ? Mathf.Lerp(14f, 30f, Mathf.InverseLerp(0f, -45f, s.pitch)) - Mathf.Max(0f, s.pitch) * 0.35f : 15f - Mathf.Clamp(s.pitch, -12f, 12f) * 0.5f;
            pitch = Mathf.Lerp(pitch, wantPitch, snap ? 1f : 1f - Mathf.Exp(-dt * 3f));
            distance = Mathf.Lerp(distance, 7f + s.canopy * 1.8f + speed01 * 0.9f + pull + (s.boost > 0f ? 1.2f : 0f), snap ? 1f : 1f - Mathf.Exp(-dt * 3.2f));

            Vector3 aim = s.position + Vector3.up * Mathf.Lerp(1.5f, 2.1f, s.canopy);
            // Only the height is damped, so waves can be felt without pushing the player out of frame.
            focus = snap ? aim : new Vector3(aim.x, Mathf.SmoothDamp(focus.y, aim.y, ref velocity.y, 0.09f, Mathf.Infinity, Mathf.Max(dt, 1e-4f)), aim.z);
            Quaternion look = Quaternion.Euler(pitch, yaw, 0f);
            Vector3 pos = focus - look * Vector3.forward * distance + Vector3.up * 0.7f;
            float floor = route.SurfaceHeight(pos.x, pos.z) + 1.1f;
            if (pos.y < floor) pos.y = floor;

            roll = Mathf.Lerp(roll, reduced ? 0f : -s.bank / target.Tuning.maxBank * 8f, snap ? 1f : 1f - Mathf.Exp(-dt * 4f));
            fov = Mathf.Lerp(fov, reduced ? 62f : Mathf.Lerp(62f, 80f, speed01) + (s.boost > 0f ? 14f : 0f), snap ? 1f : 1f - Mathf.Exp(-dt * 6f));
            shake = Mathf.MoveTowards(shake, 0f, dt * 2.6f);
            if (s.boost > 0f) shake = Mathf.Max(shake, 0.45f);
            Vector3 jitter = reduced ? Vector3.zero : new Vector3(Mathf.PerlinNoise(viewTime * 22f, 1f) - 0.5f, Mathf.PerlinNoise(2f, viewTime * 22f) - 0.5f, 0f) * (shake * shake * 0.6f);

            Vector3 lookPoint = focus + s.Forward * 5f + Vector3.up * (s.Airborne ? s.pitch * 0.03f : 0f);
            transform.SetPositionAndRotation(pos + look * jitter, Quaternion.LookRotation(lookPoint - pos) * Quaternion.Euler(0f, 0f, roll));
            cam.fieldOfView = fov;
            snap = false;
        }

        void FinishShot(float dt)
        {
            const float Fov = 50f, Angle = 52f; // degrees from the Hero-receiver axis, on the Hero's front side
            Vector3 mid = Vector3.Lerp(finishPlayer, finishNpc, 0.5f) + Vector3.up * 1.1f;
            Vector3 axis = finishNpc - finishPlayer; axis.y = 0f;
            float gap = Mathf.Max(1f, axis.magnitude); axis = axis.sqrMagnitude > 0.01f ? axis.normalized : Vector3.forward;
            // The distance is computed so both fit the width of a portrait screen.
            float halfTan = Mathf.Tan(Fov * 0.5f * Mathf.Deg2Rad) * cam.aspect;
            float dist = (gap * 0.5f * Mathf.Sin(Angle * Mathf.Deg2Rad) + 1.1f) / halfTan;
            Vector3 dir = Quaternion.Euler(0f, -Angle + Mathf.Sin(viewTime * 0.35f) * 3f, 0f) * axis;
            Vector3 pos = mid + dir * dist + Vector3.up * (dist * 0.2f);
            if (route != null) pos.y = Mathf.Max(pos.y, route.SurfaceHeight(pos.x, pos.z) + 1f);
            float k = 1f - Mathf.Exp(-dt * 2.6f);
            transform.position = Vector3.Lerp(transform.position, pos, k);
            // Aimed downwards so the pair sits above the result panel.
            transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(mid + Vector3.down * (dist * 0.17f) - transform.position), k);
            cam.fieldOfView = Mathf.Lerp(cam.fieldOfView, Fov, k);
        }

        void HomeShot(float dt)
        {
            wardrobe = Mathf.MoveTowards(wardrobe, wardrobeActive ? 1f : 0f, dt * 2.2f);
            orbit = Mathf.LerpAngle(orbit, wardrobeActive ? wardrobeOrbit : 0f, 1f - Mathf.Exp(-dt * 8f));
            float w = Mathf.SmoothStep(0f, 1f, wardrobe);
            Vector3 from = Vector3.Lerp(new Vector3(0.9f + Mathf.Sin(viewTime * 0.22f) * 0.25f, 2.3f, -7.6f), new Vector3(0f, 1.7f, -5.4f), w);
            Vector3 aim = Vector3.Lerp(new Vector3(0f, 1.5f, 0f), new Vector3(0f, 0.15f, 0f), w);
            Vector3 pos = homePoint + Quaternion.Euler(0f, orbit, 0f) * from;
            transform.SetPositionAndRotation(pos, Quaternion.LookRotation(homePoint + aim - pos));
            cam.fieldOfView = Mathf.Lerp(54f, 50f, w);
        }
    }
}
