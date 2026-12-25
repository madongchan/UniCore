using System;
using NUnit.Framework;
using UniCore.Timing;

namespace UniCore.Tests.Timing
{
    public class OfflineTimerTests
    {
        private static readonly DateTime Seen = new DateTime(2030, 1, 1, 12, 0, 0, DateTimeKind.Utc);

        [TestCase(0d)]
        [TestCase(-1d)]
        [TestCase(double.NaN)]
        public void BadMax_Throws(double max)
        {
            Assert.That(() => new OfflineTimer(max), Throws.TypeOf<ArgumentOutOfRangeException>());
        }

        [Test]
        public void WithinMax_ReportsElapsed()
        {
            OfflineResult result = new OfflineTimer(3600).Measure(Seen, Seen.AddSeconds(90));
            Assert.That(result.ElapsedSeconds, Is.EqualTo(90d));
            Assert.That(result.WasClockTurnedBack, Is.False);
            Assert.That(result.WasCapped, Is.False);
        }

        [Test]
        public void ExactlyMax_IsNotCapped()
        {
            OfflineResult result = new OfflineTimer(60).Measure(Seen, Seen.AddSeconds(60));
            Assert.That(result.ElapsedSeconds, Is.EqualTo(60d));
            Assert.That(result.WasCapped, Is.False);
        }

        [Test]
        public void MoreThanMax_IsCapped()
        {
            OfflineResult result = new OfflineTimer(60).Measure(Seen, Seen.AddDays(2));
            Assert.That(result.ElapsedSeconds, Is.EqualTo(60d));
            Assert.That(result.WasCapped, Is.True);
            Assert.That(result.WasClockTurnedBack, Is.False);
        }

        [Test]
        public void ClockBehindLastSeen_IsZeroAndTurnedBack()
        {
            OfflineResult result = new OfflineTimer(60).Measure(Seen, Seen.AddSeconds(-1));
            Assert.That(result.ElapsedSeconds, Is.EqualTo(0d));
            Assert.That(result.WasClockTurnedBack, Is.True);
            Assert.That(result.WasCapped, Is.False);
        }

        [Test]
        public void SavedTicks_MeasureLikeTheTime()
        {
            OfflineResult result = new OfflineTimer(3600).Measure(Seen.Ticks, Seen.AddSeconds(90));
            Assert.That(result.ElapsedSeconds, Is.EqualTo(90d));
            Assert.That(new OfflineTimer(60).Measure(Seen.Ticks, Seen.AddDays(2)).WasCapped, Is.True);
            Assert.That(new OfflineTimer(60).Measure(Seen.Ticks, Seen.AddDays(-2)).WasClockTurnedBack, Is.True);
        }

        [Test]
        public void ZeroTicks_MeansNeverSeen()
        {
            OfflineResult result = new OfflineTimer(60).Measure(0L, Seen);
            Assert.That(result.ElapsedSeconds, Is.EqualTo(0d));
            Assert.That(result.WasCapped, Is.False);
            Assert.That(result.WasClockTurnedBack, Is.False);
        }

        [Test]
        public void Ticks_WithNowNotUtc_Throws()
        {
            var timer = new OfflineTimer(60);
            Assert.That(() => timer.Measure(0L, DateTime.SpecifyKind(Seen, DateTimeKind.Local)), Throws.ArgumentException);
        }

        [TestCase(DateTimeKind.Local)]
        [TestCase(DateTimeKind.Unspecified)]
        public void NotUtc_Throws(DateTimeKind kind)
        {
            var timer = new OfflineTimer(60);
            DateTime other = DateTime.SpecifyKind(Seen, kind);
            Assert.That(() => timer.Measure(other, Seen), Throws.ArgumentException);
            Assert.That(() => timer.Measure(Seen, other), Throws.ArgumentException);
        }
    }
}
