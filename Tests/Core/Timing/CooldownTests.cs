using System;
using NUnit.Framework;
using UniCore.Timing;

namespace UniCore.Tests.Timing
{
    public class CooldownTests
    {
        [TestCase(0d)]
        [TestCase(-1d)]
        [TestCase(double.NaN)]
        [TestCase(double.PositiveInfinity)]
        public void BadDuration_Throws(double duration)
        {
            Assert.That(() => new Cooldown(duration), Throws.TypeOf<ArgumentOutOfRangeException>());
        }

        [Test]
        public void Unused_IsReady()
        {
            var cooldown = new Cooldown(10);
            Assert.That(cooldown.DurationSeconds, Is.EqualTo(10d));
            Assert.That(cooldown.IsReady(0), Is.True);
            Assert.That(cooldown.GetRemainingSeconds(0), Is.EqualTo(0d));
            Assert.That(cooldown.GetProgress(0), Is.EqualTo(1f));
        }

        [Test]
        public void Used_CountsDown()
        {
            var cooldown = new Cooldown(10);
            Assert.That(cooldown.TryUse(100), Is.True);
            Assert.That(cooldown.IsReady(100), Is.False);
            Assert.That(cooldown.GetProgress(100), Is.EqualTo(0f));
            Assert.That(cooldown.GetRemainingSeconds(104), Is.EqualTo(6d));
            Assert.That(cooldown.GetProgress(104), Is.EqualTo(0.4f).Within(1e-6f));
            Assert.That(cooldown.IsReady(110), Is.True);
            Assert.That(cooldown.GetRemainingSeconds(200), Is.EqualTo(0d));
            Assert.That(cooldown.GetProgress(200), Is.EqualTo(1f));
        }

        [Test]
        public void TryUseWhileCooling_DoesNotRestart()
        {
            var cooldown = new Cooldown(10);
            cooldown.TryUse(100);
            Assert.That(cooldown.TryUse(105), Is.False);
            Assert.That(cooldown.GetRemainingSeconds(105), Is.EqualTo(5d));
            Assert.That(cooldown.TryUse(110), Is.True);
            Assert.That(cooldown.GetRemainingSeconds(110), Is.EqualTo(10d));
        }

        [Test]
        public void Reset_IsReadyAtOnce()
        {
            var cooldown = new Cooldown(10);
            cooldown.TryUse(100);
            cooldown.Reset();
            Assert.That(cooldown.IsReady(100), Is.True);
            Assert.That(cooldown.GetProgress(100), Is.EqualTo(1f));
        }

        [Test]
        public void TimeMovedBackwards_RemainingStaysWithinDuration()
        {
            var cooldown = new Cooldown(10);
            cooldown.TryUse(100);
            Assert.That(cooldown.GetRemainingSeconds(20), Is.EqualTo(10d));
            Assert.That(cooldown.GetProgress(20), Is.EqualTo(0f));
            Assert.That(cooldown.TryUse(20), Is.False);
        }

        [Test]
        public void TimeMovedBackwards_WaitsOneDurationFromTheNewTime()
        {
            var cooldown = new Cooldown(10);
            cooldown.TryUse(100000);
            Assert.That(cooldown.GetRemainingSeconds(20), Is.EqualTo(10d));
            Assert.That(cooldown.GetRemainingSeconds(24), Is.EqualTo(6d));
            Assert.That(cooldown.TryUse(30), Is.True);
        }

        [Test]
        public void LargeClockValue_StaysWithinDuration()
        {
            var cooldown = new Cooldown(0.1);
            cooldown.TryUse(1e9);
            Assert.That(cooldown.GetRemainingSeconds(1e9), Is.LessThanOrEqualTo(0.1));
            Assert.That(cooldown.GetProgress(1e9), Is.GreaterThanOrEqualTo(0f));
        }

        [TestCase(double.NaN)]
        [TestCase(double.PositiveInfinity)]
        [TestCase(double.NegativeInfinity)]
        public void BadNow_Throws(double now)
        {
            var cooldown = new Cooldown(10);
            Assert.That(() => cooldown.IsReady(now), Throws.TypeOf<ArgumentOutOfRangeException>());
            Assert.That(() => cooldown.GetRemainingSeconds(now), Throws.TypeOf<ArgumentOutOfRangeException>());
            Assert.That(() => cooldown.GetProgress(now), Throws.TypeOf<ArgumentOutOfRangeException>());
            Assert.That(() => cooldown.TryUse(now), Throws.TypeOf<ArgumentOutOfRangeException>());
        }
    }
}
