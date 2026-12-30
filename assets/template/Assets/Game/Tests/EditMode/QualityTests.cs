using System;
using __NS__.Core;
using NUnit.Framework;
using UnityEngine;

namespace __NS__.Tests
{
    public sealed class QualityTests
    {
        static bool Run(AutoQuality q, float seconds, float frame, float busy = 0f, bool mayRaise = true)
        {
            bool moved = false; for (float t = 0f; t < seconds; t += frame / 1000f) moved |= q.Tick(frame, busy, mayRaise); return moved;
        }

        [Test] public void EveryTierCostsAtLeastAsMuchAsTheOneBelow()
        {
            var s = ScriptableObject.CreateInstance<EffectSettings>(); Assert.AreEqual(4, s.tiers.Length);
            for (int i = 1; i < 4; i++)
            {
                TierSettings a = s.tiers[i - 1], b = s.tiers[i];
                Assert.That(b.renderScale >= a.renderScale && b.msaa >= a.msaa && b.shadowDistance >= a.shadowDistance && b.shadowResolution >= a.shadowResolution && b.softShadows >= a.softShadows
                    && b.reflectionSteps >= a.reflectionSteps && b.planarSize >= a.planarSize && b.depthOfField >= a.depthOfField && b.motionBlur >= a.motionBlur && b.detailDensity >= a.detailDensity && b.textureMipLimit <= a.textureMipLimit && b.lodBias >= a.lodBias && b.meshLodThreshold <= a.meshLodThreshold && b.meshLodThreshold > 0f, "tier " + i);
            }
        }

        [TestCase(true, 3700, 0, QualityTier.Low)] [TestCase(true, 5600, 0, QualityTier.Medium)] [TestCase(true, 11500, 0, QualityTier.High)]
        [TestCase(false, 16000, 1000, QualityTier.Low)] [TestCase(false, 16000, 12000, QualityTier.XHigh)]
        public void FirstGuess(bool mobile, int memory, int graphics, QualityTier expected) => Assert.AreEqual(expected, AutoQuality.Guess(mobile, memory, graphics));

        [Test] public void SlowFramesGoDownToLowAndStop()
        {
            var q = new AutoQuality(QualityTier.XHigh, 60); Run(q, 120f, 30f, 28f); Assert.AreEqual(QualityTier.Low, q.Tier);
        }

        [Test] public void OneHitchOrALoadingScreenChangesNothing()
        {
            var q = new AutoQuality(QualityTier.High, 60); Run(q, 10f, 16.7f, 12f); q.Tick(900f, 900f, true); Run(q, 0.5f, 40f, 38f); Run(q, 10f, 16.7f, 12f);
            Assert.AreEqual(QualityTier.High, q.Tier);
        }

        [Test] public void GoesUpOnlyWithMeasuredHeadroomAndOutsidePlay()
        {
            var blind = new AutoQuality(QualityTier.Medium, 60); Run(blind, 200f, 16.7f); Assert.AreEqual(QualityTier.Medium, blind.Tier, "no measurement, no raise");
            var q = new AutoQuality(QualityTier.Medium, 60); Assert.IsFalse(Run(q, 60f, 16.7f, 5f, false)); Assert.IsTrue(q.Tick(16.7f, 5f, true)); Assert.AreEqual(QualityTier.High, q.Tier);
        }

        [Test] public void NeverSwingsBackToATierThatWasTooHeavy()
        {
            var q = new AutoQuality(QualityTier.High, 60); int moves = 0;
            for (int i = 0; i < 60 * 600; i++) { bool heavy = q.Tier >= QualityTier.High; if (q.Tick(heavy ? 25f : 16.7f, heavy ? 24f : 6f, true)) moves++; }
            Assert.AreEqual(QualityTier.Medium, q.Tier); Assert.AreEqual(1, moves);
        }

        [Test] public void StatsShowTheSlowestFrames()
        {
            var s = new FrameStats(1000); for (int i = 0; i < 980; i++) s.Add(10f); for (int i = 0; i < 20; i++) s.Add(50f);
            var r = s.Read(); Assert.AreEqual(10.8f, r.average, 0.01f); Assert.AreEqual(50f, r.p99); Assert.AreEqual(50f, r.worst);
        }

        [Test] public void EffectsAreFoundByNumberAndNameAndTyposFail()
        {
            Assert.AreEqual(25, Effects.All.Length);
            Assert.AreEqual(Effect.ScreenSpaceReflection, Effects.Parse("12")); Assert.AreEqual(Effect.Bloom, Effects.Parse(" bloom "));
            foreach (string bad in new[] { "0", "26", "blom", "" }) Assert.Throws<ArgumentException>(() => Effects.Parse(bad), bad);
        }
    }
}
