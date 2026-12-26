using System;
using System.Collections.Generic;

namespace Example.Core
{
    /// <summary>All balance numbers. Reference: examples/prd/timed-sessions-and-economy.md chapters 5, 7, 12, 13, 14.</summary>
    public static class Balance
    {
        // Session length (shift seconds)
        public const float StopOffers = 225, HardCap = 379, LastBigIncident = 180, GraceAfterDeadline = 30;
        // Fares
        public const float Scale = 5; public const int FareBase = 6000, FarePerKm = 2700;
        // Motorbike
        public const float FuelPerKm = 3.2f; public const int TankPrice = 30000; public const float BottleMarkup = 1.25f;
        public const int ServicePerPoint = 600, TirePerPoint = 250, PatchDiy = 4000, PatchShop = 12000, FriendFuel = 15000;
        public const float ServiceWarn = 45, ServiceBlock = 25; public const int WorkshopCredit = 50000; public const float CreditCut = .25f;
        public static readonly int[] InstallmentDays = { 7, 14, 21, 28 }, InstallmentCost = { 120000, 180000, 240000, 300000 };
        public const int StoryDays = 30, MissionPay = 15000, StartMoney = 50000;

        public static float Km(float meters) => meters * Scale / 1000f;
        public static int Round500(double v) => (int)(Math.Round(v / 500.0) * 500);
        public static int Fare(float meters, float map, float type) => Math.Max(5000, Round500((FareBase + FarePerKm * Km(meters)) * map * type));
        public static int RefuelCost(float from, float to, bool bottle) => (int)(Math.Ceiling(Math.Max(0, to - from) / 100.0 * TankPrice * (bottle ? BottleMarkup : 1) / 100) * 100);
        public static float FuelUse(float meters, float grade, float throttle, float bike) => Km(meters) * FuelPerKm * bike * (.75f + .35f * throttle + Math.Max(0, grade) * 3.2f);
    }

    public enum OrderKind { Passenger, Food, Package }

    public class CustomerType
    {
        public string id, label, chat, note = ""; public OrderKind kind; public float weight = 1, sens = 1, time = 1, tip = .3f, fare = 1, slowKmh; public bool heavy; public string[] lines = new string[0], items = new string[0];
    }

    public static class Rating
    {
        /// <summary>1..5 stars from lateness, comfort/contents (0..100), and interaction mistakes.</summary>
        public static int Stars(float lateSec, float condition, int mistakes, int violations)
        {
            double s = 5; if (lateSec > 0) s -= .6 + lateSec / 25.0; s -= Math.Max(0, 88 - condition) / 22.0; s -= mistakes * .8; s -= violations * .35;
            return (int)Math.Clamp(Math.Round(s), 1, 5);
        }
        public static float Average(List<int> r) { if (r.Count == 0) return 5; float t = 0; foreach (var x in r) t += x; return t / r.Count; }
    }

    /// <summary>Cash change in rupiah denominations.</summary>
    public static class Cash
    {
        public static readonly int[] Notes = { 20000, 10000, 5000, 2000, 1000, 500 };
        public static int PaidFor(int total, Random r)
        {
            var o = new List<int>(); foreach (var n in new[] { 10000, 20000, 50000, 100000 }) { int p = (total + n - 1) / n * n; if (p > total && p - total <= 60000 && !o.Contains(p)) o.Add(p); }
            return o.Count == 0 ? total : o[r.Next(o.Count)];
        }
        public static int FewestNotes(int change) { int c = 0; foreach (var n in Notes) { c += change / n; change %= n; } return change == 0 ? c : -1; }
    }

    [Serializable] public class SaveData
    {
        public int version = 1, day = 1, money = Balance.StartMoney, debt, xp, shiftsBad, seed = 1; public string name = "", plate = "B 4321 NRK"; public int jacket;
        public float fuel = 70, tire = 100, engine = 100, brakes = 100; public string bike = "underbone"; public List<string> owned = new List<string> { "underbone" };
        public int[] upgrades = new int[4]; public bool rainSuit, thermal, patchKit, windJacket;
        public List<int> ratings = new List<int>(); public int offers, accepted, totalOrders, totalEarned; public string lastBig = "";
        public int installment, postponeDay, missed; public bool loaner, ended, tutorialDone, registered; public string loanedFrom = "";
        public int control, quality = -1, camera; public float volume = .8f; public bool leftHanded, noShake;
        // Interrupted shift
        public bool inShift; public float shiftTime; public int shiftEarned, shiftDone, shiftSpent; public int shiftSlot; public long shiftStamp;
        public float Stars => Rating.Average(ratings);
        public float AcceptRate => offers == 0 ? 1 : (float)accepted / offers;
        public int Level => 1 + (int)Math.Sqrt(xp / 45.0);
        public void Rate(int s) { ratings.Add(s); if (ratings.Count > 20) ratings.RemoveAt(0); }
    }

    public static class Economy
    {
        public static bool Pay(SaveData s, int cost) { if (s.money < cost) return false; s.money -= cost; return true; }
        /// <summary>Pay with money, the rest becomes workshop debt (max Rp50,000).</summary>
        public static bool PayOrOwe(SaveData s, int cost)
        {
            if (s.money >= cost) { s.money -= cost; return true; }
            int owe = cost - s.money; if (s.debt + owe > Balance.WorkshopCredit) return false; s.money = 0; s.debt += owe; return true;
        }
        /// <summary>Shift income arrives; 25% is deducted while there is still debt.</summary>
        public static int Income(SaveData s, int amount) { int cut = Math.Min(s.debt, (int)(amount * Balance.CreditCut)); s.debt -= cut; s.money += amount - cut; s.totalEarned += amount; return cut; }

        public static int ServiceCost(SaveData s) => (int)Math.Ceiling(100 - s.engine) * Balance.ServicePerPoint / 2 + (int)Math.Ceiling(100 - s.brakes) * Balance.ServicePerPoint / 2 + (int)Math.Ceiling(100 - s.tire) * Balance.TirePerPoint;
        public static bool Service(SaveData s) { if (!PayOrOwe(s, ServiceCost(s))) return false; s.engine = s.brakes = s.tire = 100; return true; }
        /// <summary>Free emergency repair so the player is never stuck.</summary>
        public static void Mercy(SaveData s) { s.engine = Math.Max(s.engine, 35); s.brakes = Math.Max(s.brakes, 35); s.tire = Math.Max(s.tire, 35); s.fuel = Math.Max(s.fuel, 25); }
        public static bool CanRide(SaveData s) => s.engine >= Balance.ServiceBlock && s.brakes >= Balance.ServiceBlock && s.tire >= Balance.ServiceBlock && s.fuel >= 5;

        public static int UpgradeCost(int kind, int level) { int[][] c = { new[] { 35000, 50000, 70000 }, new[] { 25000, 40000, 55000 }, new[] { 25000, 40000, 55000 }, new[] { 30000, 45000, 60000 } }; return level >= 3 ? -1 : c[kind][level]; }

        // ---- installments ----
        public static bool InstallmentDue(SaveData s) => s.installment < 4 && s.day >= Math.Max(Balance.InstallmentDays[s.installment], s.postponeDay);
        public static int InstallmentCost(SaveData s) => s.installment >= 4 ? 0 : (int)(Balance.InstallmentCost[s.installment] * (s.postponeDay > 0 ? 1.1 : 1));
        public static bool PayInstallment(SaveData s)
        {
            if (!Pay(s, InstallmentCost(s))) return false; s.installment++; s.postponeDay = 0;
            if (s.loaner) { s.loaner = false; if (s.loanedFrom != "") s.bike = s.loanedFrom; s.loanedFrom = ""; }
            return true;
        }
        /// <summary>Postpone 3 days with a 10% penalty. Failing again: the motorbike is swapped for a loaner until paid off.</summary>
        public static void Postpone(SaveData s) { if (s.postponeDay > 0 && !s.loaner) { s.loaner = true; s.loanedFrom = s.bike; s.bike = "underbone"; } s.missed++; s.postponeDay = s.day + 3; }
        /// <summary>0 not finished, 1 paid off with savings, 2 paid off on time, 3 paid off late.</summary>
        public static int Ending(SaveData s) => s.installment < 4 || s.day < Balance.StoryDays ? 0 : s.missed > 0 ? 3 : s.money >= 200000 ? 1 : 2;
    }

    public enum Big { None, FlatTire, FallenTree, Landslide, Accident }
    public enum Small { WaitingMinibus, Roadworks, PoliceCheck, WrongPin }

    public class ShiftPlan { public Big big; public float bigAt; public List<(float at, Small kind)> small = new List<(float, Small)>(); public bool storm; public float stormAt; public bool fog; }

    /// <summary>Schedules the incidents of a shift according to rules I-1 to I-6.</summary>
    public static class IncidentDirector
    {
        public const float Gap = 35, Start = 20;
        public static ShiftPlan Plan(Random r, float chance, string lastBig, int badShifts, bool tutorial, bool forceStorm)
        {
            var p = new ShiftPlan(); if (tutorial) return p;
            p.storm = forceStorm || r.NextDouble() < .4; p.stormAt = 45 + (float)r.NextDouble() * 75; p.fog = !p.storm && r.NextDouble() < .2;
            if (badShifts >= 2) chance *= .5f;
            if (r.NextDouble() < chance)
            {
                var o = new List<Big> { Big.FlatTire, Big.Landslide, Big.Accident }; if (p.storm) o.Add(Big.FallenTree);
                o.RemoveAll(b => b.ToString() == lastBig); p.big = o[r.Next(o.Count)];
                p.bigAt = p.big == Big.FallenTree ? Math.Min(p.stormAt + 25, Balance.LastBigIncident) : Start + (float)r.NextDouble() * (Balance.LastBigIncident - Start);
            }
            var used = new List<float>(); if (p.big != Big.None) used.Add(p.bigAt); int want = r.Next(0, 3); var kinds = new List<Small> { Small.WaitingMinibus, Small.Roadworks, Small.PoliceCheck, Small.WrongPin };
            for (int tries = 0; tries < 40 && p.small.Count < want; tries++)
            {
                float t = Start + (float)r.NextDouble() * (Balance.StopOffers - Start); bool ok = true; foreach (var u in used) if (Math.Abs(u - t) < Gap) ok = false; if (!ok) continue;
                int k = r.Next(kinds.Count); p.small.Add((t, kinds[k])); kinds.RemoveAt(k); used.Add(t);
            }
            p.small.Sort((a, b) => a.at.CompareTo(b.at)); return p;
        }
    }

    /// <summary>Makes sure an order fits in the remaining time (rule S-2).</summary>
    public static class Dispatch
    {
        public static float MaxRoute(float shiftTime, float avgSpeed) => Math.Max(0, (Balance.HardCap - shiftTime - 60) * avgSpeed * .8f);
        public static float Deadline(float meters, float avgSpeed, float mul) => (meters / avgSpeed * 1.25f + 14) * mul;
    }
}
