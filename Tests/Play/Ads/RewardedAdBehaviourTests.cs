using System;
using System.Collections;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using System.Threading;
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

        private static void OnWorker(Action notify)
        {
            var thread = new Thread(() => notify());
            thread.Start();
            thread.Join();
        }

        [UnityTest]
        public IEnumerator NotifyFromWorker_AppliedOnMainThread()
        {
            int mainThread = Thread.CurrentThread.ManagedThreadId;
            int calledOn = 0;
            _ad.TryShow(outcome =>
            {
                calledOn = Thread.CurrentThread.ManagedThreadId;
                _outcomes.Add(outcome);
            });

            OnWorker(() =>
            {
                _ad.Earn();
                _ad.Close();
            });
            CollectionAssert.IsEmpty(_outcomes);
            yield return null;

            CollectionAssert.AreEqual(new[] { AdOutcome.Rewarded }, _outcomes);
            Assert.AreEqual(mainThread, calledOn);
        }

        [UnityTest]
        public IEnumerator WorkerRewardDuringLongFrameAfterClose_Rewarded()
        {
            _ad.TryShow(_outcomes.Add);
            _ad.Close();
            yield return null;

            Thread.Sleep(1300);
            OnWorker(() =>
            {
                _ad.Earn();
                _ad.Close();
            });
            yield return null;
            yield return null;

            CollectionAssert.AreEqual(new[] { AdOutcome.Rewarded }, _outcomes);
        }

        [Test]
        public void MainThreadCall_AppliesQueuedOnesFirst()
        {
            _ad.TryShow(_outcomes.Add);

            OnWorker(_ad.Earn);
            _ad.Fail();

            CollectionAssert.AreEqual(new[] { AdOutcome.Rewarded }, _outcomes);
        }

        [Test]
        public void DestroyedWithQueuedReward_Rewarded()
        {
            _ad.TryShow(_outcomes.Add);
            OnWorker(_ad.Earn);

            UnityEngine.Object.DestroyImmediate(_ad.gameObject);

            CollectionAssert.AreEqual(new[] { AdOutcome.Rewarded }, _outcomes);
        }

        [UnityTest]
        public IEnumerator ShownAgainBeforeQueueEmptied_OldCallsIgnored()
        {
            _ad.TryShow(first =>
            {
                _outcomes.Add(first);
                _ad.TryShow(_outcomes.Add);
            });

            OnWorker(() =>
            {
                _ad.Fail();
                _ad.Earn();
                _ad.Close();
            });
            yield return null;

            CollectionAssert.AreEqual(new[] { AdOutcome.Failed }, _outcomes);
            Assert.IsTrue(_ad.IsShowing);
        }

        [Test]
        public void ShowAdThrowsAfterQueuedReward_Rewarded()
        {
            _ad.WhenShown = () =>
            {
                OnWorker(_ad.Earn);
                throw new InvalidOperationException("sdk");
            };
            LogAssert.Expect(LogType.Exception, new Regex("sdk"));

            _ad.TryShow(_outcomes.Add);

            CollectionAssert.AreEqual(new[] { AdOutcome.Rewarded }, _outcomes);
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
