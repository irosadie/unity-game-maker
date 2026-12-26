using System;
using UnityEngine;

namespace Example
{
    public sealed class Powertrain
    {
        public const float IdleRpm = 800;
        public const float StallRpm = 450;
        public const float Redline = 6500;
        const float DrivelineEfficiency = .92f;
        const float RpmToRadians = Mathf.PI / 30;
        readonly VehicleSpec spec;
        float angularSpeed;
        float stallTime;
        float shiftTime;
        float relaxedClutch;
        public Transmission Transmission { get; private set; }
        public Selector Selection { get; private set; }
        public bool Running { get; private set; }
        public int AutomaticGear { get; private set; }
        public float Rpm => angularSpeed / RpmToRadians;
        public float Bite { get; private set; }
        public event Action<StallCause> Stalled;

        public Powertrain(VehicleSpec spec) => this.spec = spec;

        public void Reset(Transmission transmission, bool running)
        {
            Transmission = transmission;
            Selection = transmission == Transmission.Manual ? Selector.Neutral : Selector.Park;
            AutomaticGear = 1;
            Running = running;
            angularSpeed = running ? IdleRpm * RpmToRadians : 0;
            relaxedClutch = 0;
            shiftTime = stallTime = Bite = 0;
        }

        public bool ToggleIgnition(DriverInput input, Assistance aid)
        {
            bool safe = Transmission == Transmission.Manual
                ? Selection == Selector.Neutral || input.Clutch >= .8f || aid == Assistance.Relaxed
                : Selection == Selector.Park || Selection == Selector.Neutral;
            if (!Running && !safe) return false;
            Running = !Running;
            angularSpeed = Running ? IdleRpm * RpmToRadians : 0;
            return true;
        }

        public ShiftResult Shift(Selector target, DriverInput input, float forwardSpeed, Assistance aid)
        {
            if (target == Selection) return ShiftResult.Accepted;
            if (Transmission == Transmission.Manual)
            {
                if (target < Selector.Reverse || target > Selector.Fifth) return ShiftResult.Unavailable;
                if (target == Selector.Reverse && Mathf.Abs(forwardSpeed) > .83f) return ShiftResult.StopFirst;
                if (input.Clutch < .8f && aid != Assistance.Relaxed) return ShiftResult.PressClutch;
                relaxedClutch = 0;
            }
            else
            {
                if (target >= Selector.First && target <= Selector.Fifth || target < Selector.Reverse || target > Selector.Low)
                    return ShiftResult.Unavailable;
                if (target == Selector.Park && Mathf.Abs(forwardSpeed) > .25f ||
                    target == Selector.Reverse && Mathf.Abs(forwardSpeed) > .83f ||
                    (target == Selector.Drive || target == Selector.Low) && forwardSpeed < -.83f)
                    return ShiftResult.StopFirst;
                if ((Selection == Selector.Park || target == Selector.Park) && input.Brake < .25f)
                    return ShiftResult.PressBrake;
                if (target == Selector.Reverse || target == Selector.Park || target == Selector.Neutral)
                    AutomaticGear = 1;
            }

            Selection = target;
            return ShiftResult.Accepted;
        }

        public float Step(DriverInput input, float drivenWheelRpm, float forwardSpeed, bool handbrake, Assistance aid, float delta)
        {
            float speedKph = Mathf.Abs(forwardSpeed) * 3.6f;
            if (Transmission == Transmission.Automatic) SelectAutomaticGear(input.Throttle, speedKph, delta);
            float ratio = Transmission == Transmission.Automatic && (Selection == Selector.Drive || Selection == Selector.Low)
                ? spec.Ratio((Selector)AutomaticGear) * spec.finalDrive
                : spec.Ratio(Selection) * spec.finalDrive;
            float shaftSpeed = drivenWheelRpm * RpmToRadians * ratio;
            float capacity = ClutchCapacity(input, forwardSpeed, handbrake, aid, delta);
            Bite = ratio == 0 || !Running ? 0 :
                Mathf.Clamp01(capacity / 53f) * Mathf.InverseLerp(3, 30, Mathf.Abs(angularSpeed - shaftSpeed));

            int substeps = Mathf.CeilToInt(delta / .0025f);
            float substep = delta / substeps;
            float output = 0;
            for (int i = 0; i < substeps; i++)
            {
                if (Running)
                {
                    float drag = 8 + angularSpeed * .055f;
                    float idleTarget = IdleRpm * RpmToRadians;
                    float idle = Mathf.Clamp(drag + (idleTarget - angularSpeed) * 1.72f, 0, 70);
                    float throttle = input.Throttle * (spec.engineTorque.Evaluate(Rpm) + drag) *
                                     (1 - Mathf.InverseLerp(Redline - 180, Redline, Rpm));
                    float wheelTorque;
                    float coupledTorque;
                    if (ratio == 0)
                    {
                        coupledTorque = wheelTorque = 0;
                    }
                    else if (Transmission == Transmission.Automatic)
                    {
                        coupledTorque = Converter(shaftSpeed, out wheelTorque);
                    }
                    else
                    {
                        coupledTorque = Mathf.Clamp((angularSpeed - shaftSpeed) * 6, -capacity, capacity);
                        wheelTorque = coupledTorque;
                    }

                    float net = idle + throttle - drag - coupledTorque;
                    angularSpeed = Mathf.Clamp(angularSpeed + net * substep / spec.engineInertia, 0, Redline * RpmToRadians * 1.13f);
                    output += wheelTorque * ratio * DrivelineEfficiency;

                    bool canStall = Transmission == Transmission.Manual && aid != Assistance.Relaxed;
                    stallTime = canStall && Rpm < StallRpm ? stallTime + substep : 0;
                    if (stallTime > (aid == Assistance.Realistic ? .043f : .115f))
                    {
                        Running = false;
                        angularSpeed = 0;
                        StallCause cause = input.Brake > .18f ? StallCause.Braking :
                            Selection >= Selector.Second ? StallCause.HighGear : StallCause.Clutch;
                        Stalled?.Invoke(cause);
                    }
                    if (!canStall) angularSpeed = Mathf.Max(angularSpeed, 510 * RpmToRadians);
                }
                else if (Transmission == Transmission.Manual && ratio != 0)
                {
                    // A stopped engine still resists being turned by the wheels.
                    float compression = Mathf.Clamp(shaftSpeed * 4, -31, 31);
                    output -= Mathf.Clamp(compression, -capacity, capacity) * ratio * DrivelineEfficiency;
                }
            }

            return output / substeps;
        }

        float ClutchCapacity(DriverInput input, float speed, bool handbrake, Assistance aid, float delta)
        {
            float pedal = input.Clutch;
            if (aid == Assistance.Relaxed && Transmission == Transmission.Manual)
            {
                float demand = Mathf.InverseLerp(0, 2.1f, Mathf.Abs(speed));
                if (input.Brake < .08f && !handbrake)
                    demand = Mathf.Max(demand, Mathf.Lerp(.35f, .90f, input.Throttle));
                else if (Mathf.Abs(speed) < 2.0f)
                    demand = 0;
                relaxedClutch = Mathf.MoveTowards(relaxedClutch, demand, delta * 1.8f);
                pedal = 1 - relaxedClutch;
            }

            float engagement = Mathf.InverseLerp(aid == Assistance.Learning ? .73f : .69f, 0, pedal);
            return Mathf.Pow(engagement, 2.35f) * spec.clutchCapacity;
        }

        float Converter(float shaftSpeed, out float wheelTorque)
        {
            float speedRatio = shaftSpeed / Mathf.Max(angularSpeed, 20);
            float pump = Mathf.Min(140, 35 * Mathf.Pow(angularSpeed / (IdleRpm * RpmToRadians), 2));
            float torque = pump * Mathf.Clamp(1 - speedRatio, -.4f, 1.2f);
            float multiplication = Mathf.Lerp(1.72f, 1, Mathf.InverseLerp(0, .82f, speedRatio));
            float coupling = AutomaticGear >= 2 && speedRatio > .82f
                ? Mathf.Clamp((angularSpeed - shaftSpeed) * 4, -110, 110) * Mathf.InverseLerp(.82f, .96f, speedRatio)
                : 0;
            float shiftBlend = Mathf.Lerp(.38f, 1, 1 - Mathf.Clamp01(shiftTime / .31f));
            wheelTorque = (torque * multiplication + coupling) * shiftBlend;
            return (torque + coupling) * shiftBlend;
        }

        void SelectAutomaticGear(float throttle, float kph, float delta)
        {
            shiftTime = Mathf.Max(0, shiftTime - delta);
            if (Selection != Selector.Drive && Selection != Selector.Low || shiftTime > 0) return;
            int previous = AutomaticGear;
            int limit = Selection == Selector.Low ? 2 : 5;
            float up = Mathf.Lerp(14, 39, throttle) + (AutomaticGear - 1) * Mathf.Lerp(16, 24, throttle);
            float down = Mathf.Lerp(14, 29, throttle) + (AutomaticGear - 2) * Mathf.Lerp(14, 21, throttle) - 5;
            if (AutomaticGear > limit) AutomaticGear = limit;
            else if (AutomaticGear < limit && kph > up) AutomaticGear++;
            else if (AutomaticGear > 1 && kph < down) AutomaticGear--;
            if (previous != AutomaticGear) shiftTime = .31f;
        }
    }
}
