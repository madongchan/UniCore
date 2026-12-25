using System;
using System.Collections.Generic;
using NUnit.Framework;
using UniCore.Ads;

namespace UniCore.Unity.Tests
{
    public class FakeRewardedAdTests
    {
        [TestCase(AdOutcome.Rewarded)]
        [TestCase(AdOutcome.Closed)]
        [TestCase(AdOutcome.Failed)]
        public void TryShow_ReturnsPresetOutcomeOnce(AdOutcome preset)
        {
            var ad = new FakeRewardedAd(preset);
            var outcomes = new List<AdOutcome>();
            Assert.That(ad.TryShow(outcomes.Add), Is.True);
            Assert.That(outcomes, Is.EqualTo(new[] { preset }));
            Assert.That(ad.IsShowing, Is.False);
        }

        [Test]
        public void NotReady_ReturnsFalseWithoutCallback()
        {
            var ad = new FakeRewardedAd { IsReady = false };
            Assert.That(ad.TryShow(_ => Assert.Fail("called")), Is.False);
            ad.Load();
            Assert.That(ad.IsReady, Is.True);
        }

        [Test]
        public void Callback_MayShowAgain()
        {
            var ad = new FakeRewardedAd();
            int calls = 0;
            ad.TryShow(_ =>
            {
                calls++;
                Assert.That(ad.IsShowing, Is.False);
                Assert.That(ad.TryShow(second => calls++), Is.True);
            });
            Assert.That(calls, Is.EqualTo(2));
        }

        [Test]
        public void PendingPreset_IsRejected()
        {
            Assert.That(() => new FakeRewardedAd(AdOutcome.Pending), Throws.InstanceOf<ArgumentOutOfRangeException>());
        }
    }
}
