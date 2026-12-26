using NUnit.Framework;
using __NS__.Core;
using UnityEngine;

namespace __NS__.Tests
{
    /// <summary>Berlaku untuk semua level, jadi level baru otomatis ikut dites.</summary>
    public class MotorTests
    {
        static float Play(Route route, System.Func<PlayerState, ControlInput> decide, float limit, out float worstEdge)
        {
            var motor = new Motor(route, ScriptableObject.CreateInstance<Tuning>()); float time = 0f; worstEdge = 0f;
            while (!motor.State.finished && time < limit)
            {
                motor.Step(decide(motor.State), Motor.StepSize); time += Motor.StepSize;
                var p = motor.State.position; worstEdge = Mathf.Max(worstEdge, Mathf.Abs(p.x - route.CenterX(p.z)) / route.HalfWidth(p.z));
            }
            return time;
        }

        [Test]
        public void EveryLevelCanBeFinished()
        {
            Assert.That(LevelCatalog.All, Is.Not.Empty);
            foreach (var level in LevelCatalog.All)
            {
                var route = new Route(level); var pilot = new Autopilot(route);
                Assert.That(Play(route, s => pilot.Decide(s), 900f, out _), Is.InRange(20f, 850f), level.id);
            }
        }

        [Test]
        public void SteeringAssistKeepsAHandsOffPlayerOnTheRoute()
        {
            foreach (var level in LevelCatalog.All) { Play(new Route(level), _ => default, 900f, out float edge); Assert.That(edge, Is.LessThan(0.75f), level.id); }
        }

        [Test]
        public void BoostNeedsEnergyAndSpeedsUp()
        {
            var motor = new Motor(new Route(LevelCatalog.All[0]), ScriptableObject.CreateInstance<Tuning>());
            Assert.That(motor.TryBoost(), Is.True); Assert.That(motor.TryBoost(), Is.False);
            for (int i = 0; i < 180; i++) motor.Step(default, Motor.StepSize);
            Assert.That(motor.State.speed, Is.GreaterThan(38f));
        }
    }
}
