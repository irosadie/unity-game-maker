using System.Collections.Generic;
using UnityEngine;

namespace Example
{
    public enum Fault { Contact, RedLight, WrongSide, Speed, Signal, OffRoad, Belt, Stall }

    /// Collects what happened in a run and turns it into one strength, up to three fixes and one next step.
    public sealed class DrivingReport
    {
        readonly int[] counts = new int[8];
        public float Metres { get; set; }
        public float Seconds { get; set; }
        public int this[Fault fault] => counts[(int)fault];
        public int Violations => this[Fault.RedLight] + this[Fault.WrongSide] + this[Fault.Speed] + this[Fault.Signal] + this[Fault.OffRoad];

        public void Clear()
        {
            System.Array.Clear(counts, 0, counts.Length);
            Metres = Seconds = 0;
        }

        public void Add(Fault fault) => counts[(int)fault]++;

        public string Strength(Activity activity, int mirrors, bool manual)
        {
            if (activity == Activity.Parking && this[Fault.Contact] == 0)
                return mirrors == 3 ? "All three mirrors were checked and nothing was touched." : "The car entered the bay without touching anything.";
            if (activity == Activity.FreeDrive && Metres < 25) return "The session is still short. Not enough distance to judge.";
            if (activity == Activity.Basics && this[Fault.Stall] + this[Fault.Contact] == 0) return "Drove straight and stopped on the line under control.";
            if (activity == Activity.FreeDrive && Violations == 0) return "Signs, lights, and speed limits were obeyed throughout the session.";
            if (manual && this[Fault.Stall] == 0) return "Good clutch control. The engine never stalled.";
            if (this[Fault.Contact] == 0) return "Distances were kept. Nothing was touched.";
            if (this[Fault.RedLight] == 0 && activity == Activity.FreeDrive) return "Red lights were always obeyed.";
            if (this[Fault.Belt] == 0) return "The seat belt was on from the start.";
            return $"You still completed {Metres:0} meters of practice.";
        }

        public List<string> Improvements(Activity activity, int mirrors, int manoeuvres)
        {
            var list = new List<string>();
            for (int i = 0; i < counts.Length && list.Count < 3; i++)
                if (counts[i] > 0) list.Add(Describe((Fault)i, counts[i]));
            if (activity == Activity.Parking && list.Count < 3 && mirrors < 3) list.Add($"Only {mirrors} of 3 mirrors were checked before moving.");
            if (activity == Activity.Parking && list.Count < 3 && manoeuvres > 3) list.Add($"{manoeuvres} direction changes. Aim for a straighter starting position.");
            return list;
        }

        static string Describe(Fault fault, int count) => fault switch
        {
            Fault.Contact => $"{count}× touched an obstacle. Go slowly, and check the car's sides in the mirrors.",
            Fault.RedLight => $"{count}× crossed the line on red. Start braking earlier.",
            Fault.WrongSide => $"{count}× entered the right lane. Keep the car left of the center line.",
            Fault.Speed => $"{count}× over the speed limit. Watch the signs when the zone changes.",
            Fault.Signal => $"{count}× turned without a signal. Signal before turning the wheel.",
            Fault.OffRoad => $"{count}× a wheel left the road. Look farther ahead.",
            Fault.Belt => "The car moved before the belt was fastened.",
            _ => $"{count}× stalled. Hold the clutch briefly at the bite point."
        };

        public string NextStep(Activity activity, bool manual)
        {
            if (this[Fault.Contact] > 0) return activity == Activity.Parking ? "Watch the Demo for this bay, then repeat it in Guided mode." : "Practice slow control in Perpendicular parking, forward.";
            if (manual && this[Fault.Stall] > 1) return "Repeat the Basics lesson to find the clutch bite point.";
            if (Violations > 0) return "Repeat this zone with Quiet traffic.";
            return activity switch
            {
                Activity.Basics => "Continue to Perpendicular parking, forward.",
                Activity.Parking => "Try the next bay, or repeat it in Solo mode.",
                _ => manual ? "Try Busy traffic or the Real clutch setting." : "Try Busy traffic, or drive a manual car."
            };
        }
    }
}
