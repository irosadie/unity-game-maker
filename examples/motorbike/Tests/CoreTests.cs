using System;
using System.Collections.Generic;
using Example.Core;
using NUnit.Framework;

public class CoreTests
{
    [Test] public void Fare_IsMultipleOf500_AndGrowsWithDistance()
    {
        int last = 0; for (float m = 50; m < 1200; m += 37) { int f = Balance.Fare(m, 1.25f, 1); Assert.AreEqual(0, f % 500); Assert.GreaterOrEqual(f, last); last = f; }
        Assert.AreEqual(16000, Balance.Fare(500, 1.25f, 1)); // (6000 + 2700*2,5) * 1,25 = 15.937
    }
    [Test] public void Stars_StayInRange_AndPunishMistakes()
    {
        Assert.AreEqual(5, Rating.Stars(0, 100, 0, 0)); Assert.AreEqual(1, Rating.Stars(200, 0, 5, 5));
        Assert.Less(Rating.Stars(0, 100, 1, 0), 5); Assert.Less(Rating.Stars(20, 100, 0, 0), 5);
    }
    [Test] public void Cash_ChangeIsAlwaysPayable()
    {
        var r = new Random(1); for (int t = 5000; t < 60000; t += 500) for (int i = 0; i < 5; i++) { int p = Cash.PaidFor(t, r); Assert.GreaterOrEqual(p, t); int n = Cash.FewestNotes(p - t); Assert.GreaterOrEqual(n, 0); Assert.LessOrEqual(n, 8, $"{p}-{t}"); }
    }
    [Test] public void Director_KeepsRules_For5000Shifts()
    {
        var r = new Random(9); string last = "";
        for (int i = 0; i < 5000; i++)
        {
            var p = IncidentDirector.Plan(r, .32f, last, i % 4, false, i % 9 == 0); Assert.LessOrEqual(p.small.Count, 2);
            var t = new List<float>(); foreach (var s in p.small) t.Add(s.at); if (p.big != Big.None) { t.Add(p.bigAt); Assert.LessOrEqual(p.bigAt, Balance.LastBigIncident); Assert.AreNotEqual(last, p.big.ToString()); if (p.big == Big.FallenTree) Assert.IsTrue(p.storm); }
            foreach (var a in t) Assert.GreaterOrEqual(a, IncidentDirector.Start); t.Sort(); for (int k = 1; k < t.Count; k++) Assert.GreaterOrEqual(t[k] - t[k - 1], IncidentDirector.Gap);
            last = p.big.ToString();
        }
    }
    [Test] public void Economy_NeverSoftLocks()
    {
        var r = new Random(4);
        for (int run = 0; run < 400; run++)
        {
            var s = new SaveData();
            for (int d = 0; d < 60; d++)
            {
                if (!Economy.CanRide(s)) { if (!Economy.Service(s)) Economy.Mercy(s); if (s.fuel < 25) { int c = Balance.RefuelCost(s.fuel, 60, false); if (Economy.Pay(s, c)) s.fuel = 60; else Economy.Mercy(s); } }
                Assert.IsTrue(Economy.CanRide(s)); Assert.GreaterOrEqual(s.money, 0); Assert.LessOrEqual(s.debt, Balance.WorkshopCredit);
                Economy.Income(s, r.Next(0, 9000)); s.fuel = Math.Max(0, s.fuel - r.Next(20, 60)); s.engine -= r.Next(5, 25); s.tire -= r.Next(5, 25); s.brakes -= r.Next(5, 25); s.day++;
                if (Economy.InstallmentDue(s) && !Economy.PayInstallment(s)) Economy.Postpone(s);
            }
        }
    }
    [Test] public void Installments_PostponeThenLoaner_ThenRecover()
    {
        var s = new SaveData { day = 7, money = 0, bike = "maxi" }; Assert.IsTrue(Economy.InstallmentDue(s)); Assert.IsFalse(Economy.PayInstallment(s));
        Economy.Postpone(s); Assert.IsFalse(s.loaner); Assert.IsFalse(Economy.InstallmentDue(s)); s.day = 10; Assert.IsTrue(Economy.InstallmentDue(s)); Assert.AreEqual(132000, Economy.InstallmentCost(s));
        Economy.Postpone(s); Assert.IsTrue(s.loaner); Assert.AreEqual("underbone", s.bike); s.day = 13; s.money = 132000; Assert.IsTrue(Economy.PayInstallment(s)); Assert.AreEqual("maxi", s.bike);
    }
    [Test] public void Story_HasThreeEndings()
    {
        Assert.AreEqual(0, Economy.Ending(new SaveData { day = 30, installment = 3 })); Assert.AreEqual(1, Economy.Ending(new SaveData { day = 30, installment = 4, money = 300000 }));
        Assert.AreEqual(2, Economy.Ending(new SaveData { day = 30, installment = 4, money = 10 })); Assert.AreEqual(3, Economy.Ending(new SaveData { day = 30, installment = 4, missed = 1, money = 900000 }));
    }
    [Test] public void Dispatch_FitsHardCap()
    {
        for (float t = 0; t <= Balance.StopOffers; t += 5) { float m = Dispatch.MaxRoute(t, 7.8f); Assert.LessOrEqual(t + 60 + m / 7.8f, Balance.HardCap + .01f); }
        Assert.Greater(Dispatch.MaxRoute(Balance.StopOffers, 7.8f), 350);
    }
}
