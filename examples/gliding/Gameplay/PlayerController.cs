using System;
using Example.Core;
using UnityEngine;

namespace Example.Gameplay
{
    /// <summary>Runs the simulation in fixed steps, then interpolates it for drawing.</summary>
    public sealed class PlayerController : MonoBehaviour, IGlideReadout
    {
        GlideMotor motor;
        RouteProfile route;
        GlideState previous, current, shown;
        float accumulator;

        public Func<float, GlideInput> ReadInput;
        public ComboTracker ComboState { get; private set; }
        public int FishCount;
        /// <summary>The part of FishCount that comes from jump ramp and portal reward fish.</summary>
        public int BonusFish;
        public GlideMotor Motor => motor;

        public GlideState State => shown;
        public GlideTuning Tuning { get; private set; }
        public float Progress => route == null ? 0f : Mathf.Clamp01(shown.position.z / route.Length);
        public int Combo => ComboState?.Value ?? 0;
        public int Fish => FishCount;
        public bool Paused { get; set; }

        public void Begin(RouteProfile newRoute, GlideTuning tuning)
        {
            route = newRoute; Tuning = tuning;
            motor = new GlideMotor(route, tuning);
            ComboState = new ComboTracker();
            FishCount = 0; BonusFish = 0; accumulator = 0f; Paused = false;
            previous = current = shown = motor.State;
            Apply();
        }

        public void Resync() { previous = current = shown = motor.State; accumulator = 0f; Apply(); }

        public void Tick(float dt)
        {
            if (motor == null || Paused) return;
            var input = ReadInput != null ? ReadInput(dt) : default;
            accumulator += Mathf.Min(dt, 0.1f);
            while (accumulator >= GlideMotor.StepSize)
            {
                previous = current;
                motor.Step(input, GlideMotor.StepSize);
                current = motor.State;
                accumulator -= GlideMotor.StepSize;
            }
            ComboState.Tick(dt);
            float a = accumulator / GlideMotor.StepSize;
            shown = current;
            shown.position = Vector3.Lerp(previous.position, current.position, a);
            shown.yaw = Mathf.LerpAngle(previous.yaw, current.yaw, a);
            shown.pitch = Mathf.LerpAngle(previous.pitch, current.pitch, a);
            shown.bank = Mathf.Lerp(previous.bank, current.bank, a);
            Apply();
        }

        /// <summary>The player root only carries position and heading; dive, bank and pose are up to ICharacterView.</summary>
        void Apply()
        {
            transform.SetPositionAndRotation(shown.position, Quaternion.Euler(0f, shown.yaw, 0f));
        }
    }
}
