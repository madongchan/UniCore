using System;
using System.Collections;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace UniCore.Ads
{
    public class RewardedAdBehaviourTests
    {
        private TestAd _ad;
        private List<AdOutcome> _outcomes;

        [SetUp]
        public void SetUp()
        {
            _ad = new GameObject("Ad").AddComponent<TestAd>();
            _outcomes = new List<AdOutcome>();
        }

        [TearDown]
        public void TearDown()
        {
            Time.timeScale = 1f;
            if (_ad != null)
            {
                UnityEngine.Object.DestroyImmediate(_ad.gameObject);
            }
        }

        [Test]
        public void RewardThenClose_RewardedOnce()
        {
            Assert.IsTrue(_ad.TryShow(_outcomes.Add));
            Assert.IsTrue(_ad.IsShowing);
            Assert.IsFalse(_ad.TryShow(_outcomes.Add));

            _ad.Earn();
            _ad.Close();
            _ad.Earn();
            _ad.Fail();

            CollectionAssert.AreEqual(new[] { AdOutcome.Rewarded }, _outcomes);
            Assert.IsFalse(_ad.IsShowing);
        }

        [UnityTest]
        public IEnumerator ClosedWithoutReward_SettlesByItselfWhilePaused()
        {
            Time.timeScale = 0f;
            _ad.TryShow(_outcomes.Add);
            _ad.Close();

            yield return new WaitForSecondsRealtime(1.2f);
            yield return null;
            yield return null;

            CollectionAssert.AreEqual(new[] { AdOutcome.Closed }, _outcomes);
        }

        [Test]
        public void NotReady_ReturnsFalse()
        {
            _ad.IsLoaded = false;

            Assert.IsFalse(_ad.TryShow(_outcomes.Add));
            Assert.IsFalse(_ad.IsShowing);
        }

        [Test]
        public void ShowAdThrows_Failed()
        {
            _ad.WhenShown = () => throw new InvalidOperationException("sdk");
            LogAssert.Expect(LogType.Exception, new Regex("sdk"));

            Assert.IsTrue(_ad.TryShow(_outcomes.Add));

            CollectionAssert.AreEqual(new[] { AdOutcome.Failed }, _outcomes);
            Assert.IsFalse(_ad.IsShowing);
        }

        [Test]
        public void DestroyedWhileShowing_Failed()
        {
            _ad.TryShow(_outcomes.Add);

            UnityEngine.Object.DestroyImmediate(_ad.gameObject);

            CollectionAssert.AreEqual(new[] { AdOutcome.Failed }, _outcomes);
        }

        [Test]
        public void SwitchedOff_TryShowThrows()
        {
            _ad.enabled = false;

            Assert.Throws<InvalidOperationException>(() => _ad.TryShow(_outcomes.Add));
        }
    }
}
