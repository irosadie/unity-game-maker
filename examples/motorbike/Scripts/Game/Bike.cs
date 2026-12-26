using System;
using Example.Core;
using UnityEngine;

namespace Example.Game
{
    /// <summary>Kinematic motorbike: position is computed here, the ground is read by raycast. Stable on weak phones and easy to tune.</summary>
    public class Bike : MonoBehaviour
    {
        public const int GroundMask = 1 << 8 | 1 << 9, SolidMask = 1 << 10 | 1 << 11;
        public MapData map; public BikeInfo info; public SaveData save;
        [NonSerialized] public float speed, yaw, lean, pitch, steerAngle, throttle, brake, steerIn, heat, flatMeters, odo, wet, windPush, load, stamina = 100;
        [NonSerialized] public Nav guide; [NonSerialized] public float water; [NonSerialized] public bool pushing, flat, stalled, locked, onRoad = true, fallen, assist = true, crushed, flatDone; [NonSerialized] public RoadPos road; [NonSerialized] public int roadDir = 1;
        public event Action<float, string> Jolt; public event Action<float> Crash; public event Action NearMiss, OutOfFuel;
        public Transform visual, steering, wheelF, wheelR; public RiderRig rider; public Vector3 seat, seatBack, gripL, gripR, pegF, pegB;
        float idleT, fallT, slip, bob, bobV, roll, invul, yawRate, lastSpeed, hardT, nearT, stuckT; Quaternion steerBase; readonly Collider[] hits = new Collider[12];
        float frontRadius, rearRadius;
        public float Kmh => speed * 3.6f; public float StuckTime => stuckT; public float YawRate => yawRate; public float Decel { get; private set; }
        public Vector3 Forward => new Vector3(Mathf.Sin(yaw), 0, Mathf.Cos(yaw));
        [NonSerialized] public bool reverse;
        public bool BackingUp { get; private set; }
        float TravelSpeed => BackingUp ? -speed : speed;
        public Vector3 Velocity => Forward * TravelSpeed;
        public float FootSupport => fallen ? 0 : BackingUp ? 1 :
            1 - Mathf.InverseLerp(.2f, throttle > .1f && !locked && !stalled ? .85f : 2.1f, speed);

        public void Setup(GameObject model, BikeInfo i, MapData m, SaveData s, bool maxi)
        {
            info = i; map = m; save = s; if (visual) Destroy(visual.gameObject); var lp = new GameObject("lean").transform; lp.SetParent(transform, false); visual = lp;
            var g = Instantiate(model, lp); steering = g.transform.Find("steering"); wheelF = g.transform.Find("wheel_front"); wheelR = g.transform.Find("wheel_rear"); wheelF.SetParent(steering, true); steerBase = steering.localRotation;
            frontRadius = wheelF.GetComponent<MeshFilter>().sharedMesh.bounds.extents.y;
            rearRadius = wheelR.GetComponent<MeshFilter>().sharedMesh.bounds.extents.y;
            foreach (var r in g.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
            seat = maxi ? new Vector3(0, .87f, -.2f) : new Vector3(0, .87f, -.26f); seatBack = maxi ? new Vector3(0, .93f, -.62f) : new Vector3(0, .9f, -.62f);
            gripL = maxi ? new Vector3(-.345f, 1.04f, .335f) : new Vector3(-.325f, 1.03f, .32f); gripR = Vector3.Scale(gripL, new Vector3(-1, 1, 1)); pegF = maxi ? new Vector3(.17f, .36f, .14f) : new Vector3(.2f, .33f, .1f); pegB = new Vector3(.2f, .36f, -.34f);
        }
        public void Place(Vector3 p, float yawRad) { yaw = yawRad; speed = lean = steerIn = yawRate = 0; reverse = BackingUp = false; transform.position = p; Snap(1); AlignToRoad(); road = map.Nearest(p); fallen = false; visual.localRotation = Quaternion.identity; lastSpeed = 0; stuckT = 0; }

        void AlignToRoad() => transform.rotation = Quaternion.Euler(-pitch * Mathf.Rad2Deg, yaw * Mathf.Rad2Deg, 0);

        float Mul(int k) => save == null || save.upgrades == null ? 0 : save.upgrades[k];
        public float Grip => (onRoad ? 1 : .68f) * Mathf.Lerp(1, .64f + .06f * Mul(2), wet) * (flat ? .7f : 1);

        bool Ground(Vector3 p, out RaycastHit h) => Physics.Raycast(p + Vector3.up * 2.2f, Vector3.down, out h, 9, GroundMask);
        void Snap(float dt)
        {
            var f = Forward; var p = transform.position; if (!Ground(p + f * .62f, out var a)) a.point = p; if (!Ground(p - f * .62f, out var b)) b.point = p; float y = (a.point.y + b.point.y) / 2; var q = p; q.y = dt >= 1 ? y : Mathf.Lerp(p.y, y, 1 - Mathf.Exp(-26 * dt)); if (Mathf.Abs(q.y - y) > .5f) q.y = y; transform.position = q;
            pitch = Mathf.Atan2(a.point.y - b.point.y, 1.24f); if (a.collider && b.collider) onRoad = a.collider.gameObject.layer == 8 || b.collider.gameObject.layer == 8;
        }

        public void Tick(float dt)
        {
            if (dt <= 0) return; if (invul > 0) invul -= dt; if (nearT > 0) nearT -= dt;
            if (fallT > 0) { fallT -= dt; speed = Mathf.MoveTowards(speed, 0, 9 * dt); transform.position += Velocity * dt; Snap(dt); roll = Mathf.Lerp(roll, fallT > .7f ? 74 : 0, 1 - Mathf.Exp(-7 * dt)); if (fallT <= 0) { fallen = BackingUp = false; invul = 1.6f; roll = 0; var rp = map.Nearest(transform.position); if (rp.ok) { var d = map.Dir(rp.edge, rp.s) * roadDir; Place(map.Lane(rp.edge, rp.s, roadDir, MapData.LaneLat(map.edges[rp.edge].kind)), Mathf.Atan2(d.x, d.z)); } } Pose(dt); return; }
            bool walkBack = reverse && !locked && !fallen;
            if (BackingUp || (walkBack && speed <= .2f))
            {
                TickBackingUp(dt, walkBack);
                return;
            }
            float th = locked || walkBack || stalled || (save.fuel <= 0 && !pushing) ? 0 : throttle, br = locked || walkBack ? 1 : brake; if (stamina < 20) th *= .85f;
            float eng = Mathf.Lerp(.72f, 1, Mathf.InverseLerp(20, 70, save.engine)), power = info.power * (1 + .08f * Mul(0)) * eng * (1 - load), g = Mathf.Sin(pitch), v = Mathf.Max(speed, .1f);
            float fade = 1 - .6f * Mathf.InverseLerp(.45f, 1, heat), aBrake = info.brake * (1 + .1f * Mul(1)) * Mathf.Lerp(.6f, 1, Mathf.InverseLerp(20, 70, save.brakes)) * fade * Mathf.Min(1, Grip + .12f);
            if (pushing && save.fuel > 0) pushing = false; float acc = th * Mathf.Min(4.3f, power / v) - .14f - (power / info.top / info.top / info.top) * v * v; if (th < .05f) acc -= .55f; acc -= 9.8f * g * (g > 0 ? 1.45f : 1.0f); if (!onRoad) acc -= .35f * v; if (pushing) acc = th > .05f ? Mathf.Clamp((2.3f - v) * 3, -3, 2) : -2; if (water > .08f) acc -= water * v * 1.6f; if (flat && v > 5.5f) acc -= (v - 5.5f) * 2.2f; if (locked && speed < .3f) acc = Mathf.Max(acc, 0);
            if (br > .02f) { acc -= br * aBrake; heat += br * v * (.0042f + Mathf.Max(0, -g) * .11f) * (1 - .15f * Mul(1)) * dt; } else heat -= dt * (.05f + v * .004f); heat = Mathf.Clamp01(heat);
            float ns = speed + acc * dt; if (br > .02f && ns < 0 || g > 0 && th < .05f && ns < 0) ns = 0; if (br > .5f && speed < .4f) ns = 0; speed = Mathf.Clamp(ns, 0, info.top * 1.25f); Decel = Mathf.Lerp(Decel, (lastSpeed - speed) / dt, .3f); lastSpeed = speed;
            if (Decel > 5.6f * (wet > .5f ? .8f : 1)) { hardT += dt; if (hardT > .22f) { Jolt?.Invoke(5, "Hard braking"); hardT = -.9f; } } else hardT = Mathf.Min(0, hardT + dt);

            // Steering, limited by the sideways force so the motorbike cannot spin on the spot at speed
            road = map.Nearest(transform.position); float si = Mathf.Clamp(steerIn, -1, 1); float latMax = 6.6f * Grip * info.turn, yMax = Mathf.Min(v / 2.1f, latMax / v), target = si * yMax; bool foot = throttle > .2f && v < 1.2f; if (foot) target = si * .57f; // feet down: can still turn when stuck against something
            if (road.ok && road.dist < map.edges[road.edge].half + 1.5f)
            {
                var d = map.Dir(road.edge, road.s); float al = Vector3.Dot(d, Forward); if (Mathf.Abs(al) > .35f) roadDir = al > 0 ? 1 : -1;
                if (assist && Mathf.Abs(al) > .5f)
                { // light assist: follows the road direction while the player is not steering
                    float look = Mathf.Clamp(v * .75f, 3, 11), s2 = road.s + look * roadDir; var E = map.edges[road.edge]; bool route = guide != null && guide.lane.Count > 3 && !guide.uturn; if (route || (s2 > 1 && s2 < E.len - 1)) { var d2 = route ? guide.DirAhead(look) : map.Dir(road.edge, s2) * roadDir; float curve = Mathf.DeltaAngle(yaw * Mathf.Rad2Deg, Mathf.Atan2(d2.x, d2.z) * Mathf.Rad2Deg) * Mathf.Deg2Rad; float w = .82f * (1 - Mathf.Abs(si)); target += Mathf.Clamp(curve * 1.7f, -yMax, yMax) * w; }
                    // steering released > 0.6 s: slowly returns to the left lane
                    idleT = Mathf.Abs(si) < .08f ? idleT + dt : 0; if (idleT > .6f && Mathf.Abs(al) > .8f && road.dist < E.half + .5f) { float err = MapData.LaneLat(E.kind) - road.lat * roadDir; target -= Mathf.Clamp(err * .11f, -.16f, .16f) * Mathf.Clamp01(v / 6) * Mathf.Clamp01((idleT - .6f) * 1.5f); }
                }
            }
            target += windPush * .06f * Mathf.Clamp01(v / 8); if (flat) target += Mathf.Sin(Time.time * 7) * .05f; { float lim = Mathf.Max(yMax * 1.1f, foot ? .57f : 0); target = Mathf.Clamp(target, -lim, lim); }
            yawRate = Mathf.Lerp(yawRate, target, 1 - Mathf.Exp(-(7.5f - Mathf.Min(3, v * .13f)) * dt)); if (br > .75f && wet > .5f && v > 8) { slip = Mathf.Lerp(slip, Mathf.Sin(Time.time * 5) * .5f, dt * 3); } else slip = Mathf.Lerp(slip, 0, dt * 5);
            yaw += (yawRate + slip * .4f) * dt; steerAngle = Mathf.Lerp(steerAngle, Mathf.Clamp(Mathf.Atan(1.25f * yawRate / Mathf.Max(v, 1.8f)) * Mathf.Rad2Deg * 1.5f + si * 3, -32, 32), 1 - Mathf.Exp(-12 * dt)); lean = Mathf.Lerp(lean, Mathf.Clamp(Mathf.Atan(v * yawRate / 9.8f) * Mathf.Rad2Deg * 1.12f + slip * 9, -44, 44), 1 - Mathf.Exp(-9 * dt));

            var p = transform.position; var step = Forward * speed * dt - MapData.Right(Forward) * (-windPush * .16f * dt * Mathf.Clamp01(v / 6)); 
            if (!onRoad && Ground(p + Forward * 1.6f, out var ah) && ah.point.y - p.y > 1.0f) { speed = Mathf.Min(speed, 1.2f); step *= .25f; }
            p += step; transform.position = p; Collide(); Snap(dt);
            float moved = speed * dt; odo += moved; if (flat) flatMeters += moved; bool had = save.fuel > 0; if (!locked && !stalled) { save.fuel = Mathf.Max(0, save.fuel - Balance.FuelUse(moved, Mathf.Sin(pitch), th, info.fuel) - (th > 0 ? .0012f * dt : 0)); if (had && save.fuel <= 0) OutOfFuel?.Invoke(); }
            stuckT = !locked && throttle > .3f && speed < .5f && save.fuel > 0 && !stalled ? stuckT + dt : 0; Potholes(); Pose(dt);
        }

        void TickBackingUp(float dt, bool walkBack)
        {
            if (!BackingUp) speed = 0;
            BackingUp = true;
            speed = locked ? 0 : Mathf.MoveTowards(speed, walkBack ? 1.15f : 0, (walkBack ? 2.8f : 9) * dt);
            Decel = lastSpeed = hardT = idleT = stuckT = 0;
            heat = Mathf.Max(0, heat - .05f * dt);
            float steer = Mathf.Clamp(steerIn, -1, 1);
            yawRate = -steer * speed * .47f;
            yaw += yawRate * dt;
            steerAngle = Mathf.Lerp(steerAngle, steer * 26, 1 - Mathf.Exp(-12 * dt));
            lean = Mathf.Lerp(lean, steer * speed * 1.6f, 1 - Mathf.Exp(-9 * dt));
            var start = transform.position;
            var next = start + Velocity * dt;
            if (speed > 0 && Ground(next - Forward * .65f, out var rear) &&
                Mathf.Abs(rear.point.y - start.y) < .55f)
            {
                transform.position = next;
                Collide();
                Snap(dt);
                road = map.Nearest(transform.position);
                var delta = transform.position - start;
                delta.y = 0;
                odo += delta.magnitude;
                if (flat) flatMeters += delta.magnitude;
            }
            else speed = 0;
            Pose(dt);
            if (!walkBack && speed == 0) BackingUp = false;
        }

        int lastHaz = -1; float hazT;
        void Potholes()
        {
            if (hazT > 0) { hazT -= Time.deltaTime; if (hazT <= 0) lastHaz = -1; } var p = transform.position; for (int i = 0; i < map.hazards.Count; i++)
            {
                var h = map.hazards[i]; float dx = h.pos.x - p.x, dz = h.pos.z - p.z; if (i == lastHaz || dx * dx + dz * dz > (h.bump ? 5 : 1.1f)) continue; if (h.bump) { if (Mathf.Abs(Vector3.Dot(h.pos - p, map.Dir(h.edge, h.s))) > .35f) continue; } else if (Mathf.Sqrt(dx * dx + dz * dz) > h.size * .8f + .12f) continue;
                lastHaz = i; hazT = 1.2f; float k = Mathf.InverseLerp(h.bump ? 4 : 2.5f, 13, speed); if (k <= 0) continue; float soft = 1 - .12f * Mul(3); bobV += 1.6f * k; Jolt?.Invoke((4 + 15 * k) * soft * (h.bump ? .8f : 1), h.bump ? "Speed bump" : "Pothole"); speed *= 1 - .16f * k; save.tire = Mathf.Max(0, save.tire - 1.1f * k);
                if (!h.bump && !flat && !flatDone && k > .45f && UnityEngine.Random.value < .045f * (1 - .2f * Mul(2)) * (save.tire < 45 ? 2 : 1)) { flat = flatDone = true; flatMeters = 0; Jolt?.Invoke(0, "Flat tire"); }
            }
        }

        void Collide()
        {
            for (int c = 0; c < 2; c++)
            {
                var o = transform.position + Forward * (c == 0 ? .55f : -.45f) + Vector3.up * .75f; int n = Physics.OverlapSphereNonAlloc(o, .85f, hits, SolidMask, QueryTriggerInteraction.Ignore);
                for (int i = 0; i < n; i++)
                {
                    var col = hits[i]; var cp = col.ClosestPoint(o); var d = o - cp; d.y = 0; float dist = d.magnitude; var ag = col.GetComponentInParent<Agent>(); if (dist > .36f) { if (ag && nearT <= 0 && speed > 7.5f && dist < .62f && !locked) { nearT = 2.5f; NearMiss?.Invoke(); } continue; }
                    if (dist < .001f) { d = o - col.bounds.center; d.y = 0; dist = d.magnitude; if (dist < .01f) d = BackingUp ? Forward : -Forward; } var nrm = d.normalized; var rel = Velocity - (ag ? ag.Velocity : Vector3.zero); float hit = -Vector3.Dot(rel, nrm); transform.position += nrm * Mathf.Min(.4f, .37f - Mathf.Min(.36f, Vector3.Distance(new Vector3(o.x, 0, o.z), new Vector3(cp.x, 0, cp.z))));
                    if (hit > .5f) { if (ag && ag.nudge > 0 && speed < 2) continue; if (ag) ag.Hit(); float along = 1 - Mathf.Abs(Vector3.Dot(Forward, nrm)); if (hit > 5.2f && invul <= 0) { fallT = 2.7f; fallen = true; Crash?.Invoke(hit); speed *= .35f; } else { speed *= Mathf.Lerp(.25f, .92f, along); if (invul <= 0 && hit > 1.6f) { Crash?.Invoke(hit); invul = 1; } } }
                }
            }
        }

        void Pose(float dt)
        {
            bobV += (-bob * 170 - bobV * 13) * dt; bob += bobV * dt; bob = Mathf.Clamp(bob, -.09f, .09f); AlignToRoad();
            float dive = Mathf.Clamp(Decel * .35f, -1.5f, 3); visual.localRotation = Quaternion.Euler(dive, 0, -lean - (fallen ? roll : 0)); visual.localPosition = new Vector3(0, bob * .5f + (fallen ? .12f * roll / 74 : 0), 0);
            steering.localRotation = steerBase * Quaternion.Euler(0, steerAngle, 0);
            float travel = TravelSpeed * dt * Mathf.Rad2Deg;
            wheelF.Rotate(travel / frontRadius, 0, 0, Space.Self);
            wheelR.Rotate(travel / rearRadius, 0, 0, Space.Self);
        }
        public Vector3 GripWorld(bool left) => steering.TransformPoint((left ? gripL : gripR) - steering.localPosition);
    }
}
