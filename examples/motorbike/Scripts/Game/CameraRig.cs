using UnityEngine;

namespace Example.Game
{
    public enum View { Drone, Eye }
    /// <summary>The two main views: a drone following from the air, and the driver's eyes behind the handlebars.</summary>
    public class CameraRig : MonoBehaviour
    {
        public Bike bike; public Camera cam; public View view = View.Drone; public float zoom = 1, shake; public bool noShake, menu; /// <summary>Shifts the frame in menus: + motorbike on the left, - motorbike on the right.</summary>
        public float menuSide = .98f; float sideNow = .98f;
        float orbit, orbitHold, yaw, blend, tilt; Vector3 pos; Quaternion rot; Vector3 look; float menuA, eyeYaw, eyeNod;
        public void Drag(Vector2 d) { orbit += d.x * .22f; tilt = Mathf.Clamp(tilt - d.y * .1f, -14, 26); orbitHold = 2.2f; eyeYaw = Mathf.Clamp(eyeYaw + d.x * .16f, -75, 75); eyeNod = Mathf.Clamp(eyeNod - d.y * .1f, -24, 26); }
        public void Zoom(float k) { zoom = Mathf.Clamp(zoom * k, .55f, 2.6f); }
        public void Set(View v) { view = v; orbit = tilt = eyeYaw = eyeNod = 0; if (bike.rider) bike.rider.ShowHead(v != View.Eye || menu); }
        public void Cut() { yaw = bike.yaw * Mathf.Rad2Deg; look = bike.transform.position + Vector3.up; blend = view == View.Eye && !menu ? 1 : 0; pos = Vector3.zero; }

        public void Tick(float dt)
        {
            if (!bike || !bike.visual) return; var t = bike.transform; if (orbitHold > 0) orbitHold -= dt; else { float k = 1 - Mathf.Exp(-2.4f * dt); orbit = Mathf.LerpAngle(orbit, 0, k); tilt = Mathf.Lerp(tilt, 0, k); eyeYaw = Mathf.Lerp(eyeYaw, 0, k * 1.4f); eyeNod = Mathf.Lerp(eyeNod, 0, k * 1.4f); } shake = Mathf.Max(0, shake - dt * 2.4f);
            if (menu) { menuA += dt * 5; sideNow = Mathf.Lerp(sideNow, menuSide, 1 - Mathf.Exp(-6 * dt)); look = t.position + Vector3.up * .78f; float a = (bike.yaw * Mathf.Rad2Deg + 62 + Mathf.Sin(menuA * .02f) * 24) * Mathf.Deg2Rad; pos = look + new Vector3(Mathf.Sin(a) * 3.5f, .62f, Mathf.Cos(a) * 3.5f); cam.fieldOfView = 38; var rgt = Vector3.Cross(Vector3.up, (look - pos).normalized); transform.SetPositionAndRotation(pos, Quaternion.LookRotation(look + rgt * sideNow - pos)); cam.nearClipPlane = .15f; return; }
            // --- drone ---
            float v = bike.speed; yaw = Mathf.LerpAngle(yaw, bike.yaw * Mathf.Rad2Deg + Mathf.Clamp(bike.YawRate * 14, -16, 16), 1 - Mathf.Exp(-(1.9f + v * .07f) * dt)); look = Vector3.Lerp(look, t.position + bike.Forward * (1.2f + v * .24f) + Vector3.up * .9f, 1 - Mathf.Exp(-9 * dt)); if ((look - t.position).sqrMagnitude > 900) look = t.position;
            float elev = Mathf.Clamp(36 + tilt + (zoom - 1) * 11, 14, 74) * Mathf.Deg2Rad, dist = (11.5f + v * .17f) * zoom, ya = (yaw + orbit + 180) * Mathf.Deg2Rad; var want = look + new Vector3(Mathf.Sin(ya) * Mathf.Cos(elev), Mathf.Sin(elev), Mathf.Cos(ya) * Mathf.Cos(elev)) * dist; var from = t.position + Vector3.up * 1.3f;
            if (Physics.SphereCast(from, .35f, (want - from).normalized, out var hit, (want - from).magnitude, 1 << 9 | 1 << 10)) want = from + (want - from).normalized * Mathf.Max(3.2f, hit.distance - .2f); pos = pos == Vector3.zero ? want : Vector3.Lerp(pos, want, 1 - Mathf.Exp(-6.5f * dt)); var dRot = Quaternion.LookRotation(look - pos);
            // --- rider's eye ---
            var vis = bike.visual; Vector3 eye = vis.TransformPoint(bike.seat + new Vector3(0, .69f, .15f)); float turn = Mathf.Clamp(bike.YawRate * 17, -17, 17); if (bike.rider) { bike.rider.headTurn = turn; bike.rider.headNod = 0; }
            var eRot = Quaternion.Euler(-bike.pitch * Mathf.Rad2Deg * .55f + 17 + eyeNod, bike.yaw * Mathf.Rad2Deg + turn + eyeYaw, -bike.lean * .55f - (bike.fallen ? 40 : 0));
            blend = Mathf.MoveTowards(blend, view == View.Eye ? 1 : 0, dt * 2.6f); float e = blend * blend * (3 - 2 * blend); var P = Vector3.Lerp(pos, eye, e); var Q = Quaternion.Slerp(dRot, eRot, e);
            if (!noShake && shake > 0) { float s = shake * (view == View.Eye ? .035f : .14f); P += new Vector3(Mathf.PerlinNoise(Time.time * 31, 0) - .5f, Mathf.PerlinNoise(0, Time.time * 29) - .5f, Mathf.PerlinNoise(Time.time * 27, 5) - .5f) * s; }
            cam.fieldOfView = Mathf.Lerp(50 + v * .28f, 82 + v * .22f, e); cam.nearClipPlane = Mathf.Lerp(.3f, .1f, e); transform.SetPositionAndRotation(P, Q);
        }
    }
}
