using System;
using System.Collections;
using System.Text.RegularExpressions;
using System.Threading;
using NUnit.Framework;
using UniCore.UI;
using UnityEngine;
using UnityEngine.TestTools;

namespace UniCore.Transition
{
    public class ScreenTransitionTests
    {
        private ScreenTransition _transition;
        private AwaitableCompletionSource _work;
        private int _workCount;

        [SetUp]
        public void SetUp()
        {
            _transition = new GameObject("Transition").AddComponent<ScreenTransition>();
            _work = new AwaitableCompletionSource();
            _workCount = 0;
        }

        [TearDown]
        public void TearDown()
        {
            Time.timeScale = 1f;
            if (_transition != null)
            {
                UnityEngine.Object.DestroyImmediate(_transition.gameObject);
            }
        }

        private Awaitable Work()
        {
            _workCount++;
            return _work.Awaitable;
        }

        private InputBlocker Blocker => _transition.GetComponent<InputBlocker>();

        private float Alpha => _transition.GetComponentInChildren<CanvasGroup>(true).alpha;

        private static IEnumerator Until(Func<bool> condition)
        {
            // 화면 없는 실행은 프레임이 아주 짧아 프레임 수가 아니라 실제 시간으로 기다립니다.
            float deadline = Time.realtimeSinceStartup + 10f;
            while (!condition() && Time.realtimeSinceStartup < deadline)
            {
                yield return null;
            }

            Assert.IsTrue(condition(), "조건이 채워지지 않았습니다.");
        }

        [UnityTest]
        public IEnumerator Run_CoversWorksUncovers_WithTimeStopped()
        {
            Time.timeScale = 0f;
            Awaitable<bool>.Awaiter run = _transition.TryRunAsync(Work, 0.1f).GetAwaiter();
            Assert.IsTrue(_transition.IsRunning);
            Assert.IsTrue(Blocker.IsBlocking);

            yield return Until(() => _workCount == 1);
            Assert.AreEqual(1f, Alpha);
            _work.SetResult();
            yield return Until(() => run.IsCompleted);

            Assert.IsTrue(run.GetResult());
            Assert.AreEqual(0f, Alpha);
            Assert.IsFalse(_transition.IsRunning);
            Assert.IsFalse(Blocker.IsBlocking);
        }

        [UnityTest]
        public IEnumerator SecondCallWhileRunning_ReturnsFalse()
        {
            _transition.TryRunAsync(Work, 0f);

            Awaitable<bool>.Awaiter second = _transition.TryRunAsync(Work, 0f).GetAwaiter();

            Assert.IsTrue(second.IsCompleted);
            Assert.IsFalse(second.GetResult());
            yield return Until(() => _workCount == 1);
            _work.SetResult();
            yield return Until(() => !_transition.IsRunning);
            Assert.AreEqual(1, _workCount);
        }

        [UnityTest]
        public IEnumerator WorkThrows_UncoversAndReturnsFalse()
        {
            LogAssert.Expect(LogType.Exception, new Regex("boom"));

            Awaitable<bool>.Awaiter run = _transition.TryRunAsync(() => throw new InvalidOperationException("boom"), 0f).GetAwaiter();
            yield return Until(() => run.IsCompleted);

            Assert.IsFalse(run.GetResult());
            Assert.AreEqual(0f, Alpha);
            Assert.IsFalse(Blocker.IsBlocking);
        }

        [UnityTest]
        public IEnumerator DestroyedDuringWork_ReturnsFalse()
        {
            Awaitable<bool>.Awaiter run = _transition.TryRunAsync(Work, 0f).GetAwaiter();
            yield return Until(() => _workCount == 1);

            UnityEngine.Object.DestroyImmediate(_transition.gameObject);
            _work.SetResult();
            yield return Until(() => run.IsCompleted);

            Assert.IsFalse(run.GetResult());
        }

        [UnityTest]
        public IEnumerator DestroyedDuringFade_ReturnsFalse()
        {
            Awaitable<bool>.Awaiter run = _transition.TryRunAsync(Work, 10f).GetAwaiter();
            yield return null;

            UnityEngine.Object.DestroyImmediate(_transition.gameObject);
            yield return Until(() => run.IsCompleted);

            Assert.IsFalse(run.GetResult());
            Assert.AreEqual(0, _workCount);
        }

        [UnityTest]
        public IEnumerator LongFrameInWork_DoesNotSwallowFadeOut()
        {
            _transition.TryRunAsync(SlowWork, 0.5f);
            yield return Until(() => Alpha == 1f && _workCount == 1);
            yield return Until(() => Alpha < 1f);

            Assert.Greater(Alpha, 0.8f);
        }

        private async Awaitable SlowWork()
        {
            await Awaitable.NextFrameAsync();
            Thread.Sleep(700);
            _workCount++;
        }

        [Test]
        public void BadArguments_Throw()
        {
            Assert.Throws<ArgumentNullException>(() => _transition.TryRunAsync(null));
            Assert.Throws<ArgumentOutOfRangeException>(() => _transition.TryRunAsync(Work, -1f));
            Assert.Throws<ArgumentOutOfRangeException>(() => _transition.TryRunAsync(Work, float.NaN));
            Assert.Throws<ArgumentException>(() => _transition.TryLoadAsync(""));
            Assert.Throws<InvalidOperationException>(() => _transition.TryLoadAsync("Any"), "씬과 함께 없어지는 위치");
            Assert.IsFalse(_transition.IsRunning);
        }

        [Test]
        public void UnknownScene_ReturnsFalseWithoutCovering()
        {
            UnityEngine.Object.DontDestroyOnLoad(_transition.gameObject);
            LogAssert.Expect(LogType.Error, new Regex("NoSuchScene"));

            Awaitable<bool>.Awaiter load = _transition.TryLoadAsync("NoSuchScene").GetAwaiter();

            Assert.IsTrue(load.IsCompleted);
            Assert.IsFalse(load.GetResult());
            Assert.IsFalse(Blocker.IsBlocking);
        }
    }
}
