using System;
using NUnit.Framework;
using UniCore.Timing;

namespace UniCore.Tests.Timing
{
    public class RefillTimerTests
    {
        private static readonly DateTime Start = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);
        private readonly RefillTimer _timer = new RefillTimer(5, 60);

        private static DateTime At(double seconds) => Start.AddSeconds(seconds);

        private static RefillState State(int count, double seconds = 0)
        {
            return new RefillState { Count = count, SinceUtcTicks = At(seconds).Ticks };
        }

        [Test]
        public void Remainder_IsKeptAcrossCalls()
        {
            RefillState state = State(0);
            _timer.Refill(ref state, At(90));
            Assert.That(state.Count, Is.EqualTo(1));
            _timer.Refill(ref state, At(119));
            Assert.That(state.Count, Is.EqualTo(1));
            _timer.Refill(ref state, At(120));
            Assert.That(state.Count, Is.EqualTo(2));
        }

        [Test]
        public void HoursAway_StopsAtCapacityAndBanksNothing()
        {
            RefillState state = State(1);
            _timer.Refill(ref state, At(36000));
            Assert.That(state.Count, Is.EqualTo(5));

            Assert.That(_timer.TrySpend(ref state, 1, At(36030)), Is.True);
            _timer.Refill(ref state, At(36089));
            Assert.That(state.Count, Is.EqualTo(4));
            _timer.Refill(ref state, At(36090));
            Assert.That(state.Count, Is.EqualTo(5));
        }

        [Test]
        public void DefaultState_IsFull()
        {
            RefillState state = default;
            _timer.Refill(ref state, Start);
            Assert.That(state.Count, Is.EqualTo(5));
            Assert.That(state.SinceUtcTicks, Is.EqualTo(Start.Ticks));
        }

        [Test]
        public void ClockMovedBack_KeepsCountAndWaitsAFullIntervalFromNow()
        {
            RefillState state = State(2, 1000);
            _timer.Refill(ref state, At(10));
            Assert.That(state.Count, Is.EqualTo(2));
            _timer.Refill(ref state, At(69));
            Assert.That(state.Count, Is.EqualTo(2));
            _timer.Refill(ref state, At(70));
            Assert.That(state.Count, Is.EqualTo(3));
        }

        [Test]
        public void AboveCapacity_IsKeptAndClockStartsWhenSpentBelow()
        {
            RefillState state = State(8);
            Assert.That(_timer.TrySpend(ref state, 2, At(500)), Is.True);
            Assert.That(state.Count, Is.EqualTo(6));
            Assert.That(_timer.TrySpend(ref state, 3, At(900)), Is.True);
            Assert.That(state.Count, Is.EqualTo(3));
            Assert.That(_timer.GetSecondsToNext(ref state, At(900)), Is.EqualTo(60d));
        }

        [Test]
        public void NotEnough_SpendsNothingButRefills()
        {
            RefillState state = State(0);
            Assert.That(_timer.TrySpend(ref state, 2, At(60)), Is.False);
            Assert.That(state.Count, Is.EqualTo(1));
        }

        [Test]
        public void SecondsToNext_CountsDownAndIsZeroWhenFull()
        {
            RefillState state = State(3);
            Assert.That(_timer.GetSecondsToNext(ref state, At(0)), Is.EqualTo(60d));
            Assert.That(_timer.GetSecondsToNext(ref state, At(45)), Is.EqualTo(15d));
            Assert.That(_timer.GetSecondsToNext(ref state, At(60)), Is.EqualTo(60d));
            Assert.That(state.Count, Is.EqualTo(4));
            Assert.That(_timer.GetSecondsToNext(ref state, At(120)), Is.EqualTo(0d));
        }

        [Test]
        public void BrokenSavedNumbers_DoNotOverflow()
        {
            var state = new RefillState { Count = int.MinValue, SinceUtcTicks = long.MinValue };
            _timer.Refill(ref state, Start);
            Assert.That(state.Count, Is.LessThanOrEqualTo(5));
            Assert.That(state.SinceUtcTicks, Is.InRange(0, Start.Ticks));

            state.SinceUtcTicks = long.MaxValue;
            state.Count = 1;
            _timer.Refill(ref state, Start);
            Assert.That(state.Count, Is.EqualTo(1));
            Assert.That(state.SinceUtcTicks, Is.EqualTo(Start.Ticks));
        }

        [TestCase(0, 60d)]
        [TestCase(5, 0d)]
        [TestCase(5, -1d)]
        [TestCase(5, double.NaN)]
        [TestCase(5, double.PositiveInfinity)]
        [TestCase(5, 1e-12)]
        public void BadSettings_Throw(int capacity, double interval)
        {
            Assert.That(() => new RefillTimer(capacity, interval), Throws.TypeOf<ArgumentOutOfRangeException>());
        }

        [Test]
        public void BadCalls_Throw()
        {
            RefillState state = State(3);
            Assert.That(() => _timer.Refill(ref state, DateTime.Now), Throws.TypeOf<ArgumentException>());
            Assert.That(() => _timer.TrySpend(ref state, 0, Start), Throws.TypeOf<ArgumentOutOfRangeException>());
            Assert.That(() => _timer.TrySpend(ref state, -1, Start), Throws.TypeOf<ArgumentOutOfRangeException>());
        }
    }
}
