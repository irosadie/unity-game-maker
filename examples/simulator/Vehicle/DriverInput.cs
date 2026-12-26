using UnityEngine;

namespace Example
{
    public enum Transmission { Manual, Automatic }
    public enum Assistance { Relaxed, Learning, Realistic }
    public enum SteeringMode { Wheel, Tilt }
    public enum Selector { Reverse = -1, Neutral, First, Second, Third, Fourth, Fifth, Park, Drive, Low }
    public enum ShiftResult { Accepted, PressClutch, PressBrake, StopFirst, Unavailable }
    public enum StallCause { None, Clutch, HighGear, Braking }
    public enum Surface { Asphalt, Concrete, Dirt, Gravel, Mud, Grass, Sidewalk }

    public readonly struct DriverInput
    {
        public readonly float Steer;
        public readonly float Throttle;
        public readonly float Brake;
        public readonly float Clutch;

        public DriverInput(float steer, float throttle, float brake, float clutch)
        {
            Steer = Mathf.Clamp(steer, -1, 1);
            Throttle = Mathf.Clamp01(throttle);
            Brake = Mathf.Clamp01(brake);
            Clutch = Mathf.Clamp01(clutch);
        }
    }

    public interface IVehicle
    {
        Transmission Transmission { get; }
        Assistance Assistance { get; set; }
        Selector Selection { get; }
        int AutomaticGear { get; }
        bool EngineRunning { get; }
        bool Handbrake { get; }
        int Signal { get; }
        float EngineRpm { get; }
        float SpeedKph { get; }
        float ForwardSpeed { get; }
        float Bite { get; }
        float RoadWheelAngle { get; }
        DriverInput Input { get; set; }
        event System.Action<StallCause> Stalled;
        ShiftResult Shift(Selector selection);
        bool ToggleIgnition();
        void ToggleHandbrake();
    }
}
