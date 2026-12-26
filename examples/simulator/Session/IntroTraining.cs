using UnityEngine;

namespace Example
{
    public enum IntroTask { Steering, Gas, Brake, Clutch, Gears, Handbrake, Mirrors, Signals, Panel, Prepare }

    public sealed class IntroTraining
    {
        int index;
        float firstReachedAt;
        bool partial;
        int flags;
        public IntroTask Task => (IntroTask)index;
        public bool Finished => index > (int)IntroTask.Prepare;
        public int Number(bool manual) => index + 1 - (!manual && index > (int)IntroTask.Clutch ? 1 : 0);
        public float Seconds => Time.unscaledTime - firstReachedAt;
        public string Title(bool manual) => Task switch
        {
            IntroTask.Steering => "SteeringWheel",
            IntroTask.Gas => "Gas pedal",
            IntroTask.Brake => "Brake pedal",
            IntroTask.Clutch => "Clutch and bite point",
            IntroTask.Gears => manual ? "Manual gear lever" : "Automatic lever",
            IntroTask.Handbrake => "Handbrake",
            IntroTask.Mirrors => "Three mirrors",
            IntroTask.Signals => "Signals and equipment",
            IntroTask.Panel => "Instrument panel",
            IntroTask.Prepare => "Getting ready",
            _ => ""
        };

        public string Instruction(bool manual) => Task switch
        {
            IntroTask.Steering => "The steering wheel points the front wheels. Turn it left, then right.",
            IntroTask.Gas => "The gas adds engine power. Try raising it to 2,000 rpm.",
            IntroTask.Brake => "The brake slows the car. Press it halfway, then fully.",
            IntroTask.Clutch => "The clutch cuts power to the wheels. Press it fully, then release slowly until the two plates begin to meet.",
            IntroTask.Gears => manual ? "Press the clutch, then try gears 1, 2, neutral, and R. Hold R briefly." :
                "P holds the car, R is reverse, N is neutral, D is drive, L keeps a low gear. Hold the brake, then select D and R.",
            IntroTask.Handbrake => "The handbrake holds the car when parked. Release it, then pull it again.",
            IntroTask.Mirrors => "Check the area behind and beside you. Tap all three mirrors on the screen.",
            IntroTask.Signals => "Signals show which way you will turn. Turn on the left and right signals. Try the lights, horn, and wipers too.",
            IntroTask.Panel => "RPM shows how fast the engine turns. Pick the RPM number on the panel.",
            IntroTask.Prepare => manual ? "Fasten your belt, set the handbrake, select N, then start the engine." :
                "Fasten your belt, set the handbrake, select P while holding the brake, then start the engine.",
            _ => ""
        };

        public void Reset()
        {
            index = flags = 0;
            partial = false;
            firstReachedAt = Time.unscaledTime;
        }

        public void Advance(bool manual)
        {
            index++;
            if (!manual && Task == IntroTask.Clutch) index++;
            flags = 0;
            partial = false;
            firstReachedAt = Time.unscaledTime;
        }

        public void Mirror(int mirror)
        {
            if (Task == IntroTask.Mirrors) flags |= 1 << mirror;
        }

        public void Panel()
        {
            if (Task == IntroTask.Panel) flags = 1;
        }

        public bool Evaluate(IVehicle car, bool belt, bool relaxed)
        {
            DriverInput input = car.Input;
            switch (Task)
            {
                case IntroTask.Steering:
                    if (input.Steer < -.69f) flags |= 1;
                    if (input.Steer > .69f) flags |= 2;
                    return flags == 3;
                case IntroTask.Gas:
                    return car.EngineRpm >= 1950;
                case IntroTask.Brake:
                    partial |= input.Brake >= .42f;
                    return partial && input.Brake >= .91f;
                case IntroTask.Clutch:
                    partial |= input.Clutch > .90f;
                    return (relaxed || partial) && input.Clutch >= .32f && input.Clutch <= .64f;
                case IntroTask.Gears:
                    if (car.Transmission == Transmission.Manual)
                    {
                        if (car.Selection == Selector.First) flags |= 1;
                        if (car.Selection == Selector.Second) flags |= 2;
                        if (car.Selection == Selector.Neutral && (flags & 3) == 3) flags |= 4;
                        if (car.Selection == Selector.Reverse) flags |= 8;
                        return flags == 15;
                    }
                    if (car.Selection == Selector.Drive) flags |= 1;
                    if (car.Selection == Selector.Reverse) flags |= 2;
                    return flags == 3;
                case IntroTask.Handbrake:
                    partial |= !car.Handbrake;
                    return partial && car.Handbrake;
                case IntroTask.Mirrors:
                    return flags == 7;
                case IntroTask.Signals:
                    if (car.Signal < 0) flags |= 1;
                    if (car.Signal > 0) flags |= 2;
                    return flags == 3;
                case IntroTask.Panel:
                    return flags == 1;
                case IntroTask.Prepare:
                    return belt && car.Handbrake && car.EngineRunning &&
                           car.Selection == (car.Transmission == Transmission.Manual ? Selector.Neutral : Selector.Park);
                default:
                    return false;
            }
        }
    }
}
