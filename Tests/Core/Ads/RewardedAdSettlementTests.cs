using System;
using System.Collections.Generic;
using NUnit.Framework;
using UniCore.Ads;

namespace UniCore.Tests.Ads
{
    public class RewardedAdSettlementTests
    {
        private RewardedAdSettlement _ad;
        private List<AdOutcome> _settled;

        [SetUp]
        public void SetUp()
        {
            _ad = new RewardedAdSettlement();
            _settled = new List<AdOutcome>();
            _ad.Settled += _settled.Add;
        }

        private void AssertSettledOnce(AdOutcome expected)
        {
            Assert.That(_ad.Outcome, Is.EqualTo(expected));
            Assert.That(_settled, Is.EqualTo(new[] { expected }));
        }

        private void AssertPending()
        {
            Assert.That(_ad.Outcome, Is.EqualTo(AdOutcome.Pending));
            Assert.That(_settled, Is.Empty);
        }

        [Test]
        public void RewardThenClose_RewardedOnce()
        {
            _ad.OnRewardEarned();
            AssertPending();
            _ad.OnClosed(10);
            _ad.OnClosed(11);
            _ad.Tick(20);
            AssertSettledOnce(AdOutcome.Rewarded);
        }

        [Test]
        public void LateReward_RewardedAtOnce()
        {
            _ad.OnClosed(10);
            _ad.Tick(10.5);
            _ad.OnRewardEarned();
            AssertSettledOnce(AdOutcome.Rewarded);
            _ad.Tick(12);
            AssertSettledOnce(AdOutcome.Rewarded);
        }

        [Test]
        public void CloseWithoutReward_ClosedOnSecondTickAfterOneSecond()
        {
            _ad.OnClosed(10);
            _ad.Tick(10.9);
            AssertPending();
            _ad.Tick(11.0);
            AssertPending();
            _ad.Tick(11.0);
            AssertSettledOnce(AdOutcome.Closed);
            _ad.OnRewardEarned();
            AssertSettledOnce(AdOutcome.Closed);
        }

        [Test]
        public void LongFrame_RewardDispatchedAfterTick_StillRewarded()
        {
            _ad.OnClosed(10);
            _ad.Tick(10.02);
            _ad.Tick(13);
            _ad.OnRewardEarned();
            AssertSettledOnce(AdOutcome.Rewarded);
        }

        [Test]
        public void RepeatedClose_DoesNotPostpone()
        {
            _ad.OnClosed(10);
            _ad.OnClosed(10.9);
            _ad.Tick(11.0);
            _ad.Tick(11.0);
            AssertSettledOnce(AdOutcome.Closed);
        }

        [Test]
        public void RewardAfterDeadlineBeforeTick_StillRewarded()
        {
            _ad.OnClosed(10);
            _ad.OnRewardEarned();
            AssertSettledOnce(AdOutcome.Rewarded);
        }

        [Test]
        public void Failed_LaterNoticesIgnored()
        {
            _ad.OnFailed();
            _ad.OnRewardEarned();
            _ad.OnClosed(10);
            _ad.Tick(20);
            _ad.OnFailed();
            AssertSettledOnce(AdOutcome.Failed);
        }

        [Test]
        public void RewardThenFailed_RewardedOnce()
        {
            _ad.OnRewardEarned();
            _ad.OnFailed();
            _ad.OnClosed(10);
            AssertSettledOnce(AdOutcome.Rewarded);
        }

        [Test]
        public void CloseThenFailedWithoutReward_Failed()
        {
            _ad.OnClosed(10);
            _ad.OnFailed();
            _ad.Tick(20);
            AssertSettledOnce(AdOutcome.Failed);
        }

        [Test]
        public void TickBeforeClose_DoesNothing()
        {
            _ad.Tick(1000);
            AssertPending();
        }

        [Test]
        public void ThrowingHandler_StaysSettled()
        {
            var ad = new RewardedAdSettlement();
            int calls = 0;
            ad.Settled += _ =>
            {
                calls++;
                throw new InvalidOperationException("handler");
            };
            ad.OnRewardEarned();
            Assert.That(() => ad.OnClosed(1), Throws.InvalidOperationException);
            Assert.That(ad.Outcome, Is.EqualTo(AdOutcome.Rewarded));
            ad.OnClosed(2);
            ad.OnFailed();
            ad.Tick(10);
            Assert.That(calls, Is.EqualTo(1));
        }

        [Test]
        public void ThrowingHandler_OthersStillCalled()
        {
            bool isPaused = true;
            var ad = new RewardedAdSettlement();
            ad.Settled += _ => throw new InvalidOperationException("first");
            ad.Settled += _ => isPaused = false;

            ad.OnRewardEarned();

            Assert.That(() => ad.OnClosed(1), Throws.InvalidOperationException.With.Message.EqualTo("first"));
            Assert.That(isPaused, Is.False);
        }

        [Test]
        public void SeveralThrowingHandlers_AllReported()
        {
            var ad = new RewardedAdSettlement();
            ad.Settled += _ => throw new InvalidOperationException("first");
            ad.Settled += _ => throw new ArgumentException("second");

            var thrown = Assert.Throws<AggregateException>(() => ad.OnFailed());

            Assert.That(thrown.InnerExceptions.Count, Is.EqualTo(2));
        }

        [Test]
        public void NoticeInsideHandler_Ignored()
        {
            _ad.Settled += _ => _ad.OnFailed();
            _ad.OnRewardEarned();
            _ad.OnClosed(1);
            AssertSettledOnce(AdOutcome.Rewarded);
        }
    }
}
