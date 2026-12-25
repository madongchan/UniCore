using System;
using System.Collections;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace UniCore.UI
{
    public class PopupCloseAnimationTests : PopupFixture
    {
        private AnimatedPopup Open(string name = "Popup")
        {
            AnimatedPopup popup = NewPopup<AnimatedPopup>(name);
            Stack.Open(popup);
            return popup;
        }

        private static void AssertClosed(AnimatedPopup popup)
        {
            Assert.IsFalse(popup.IsOpen);
            Assert.IsFalse(popup.IsClosing);
            Assert.IsFalse(popup.gameObject.activeSelf);
            Assert.AreEqual(1, popup.ClosedCount);
        }

        [Test]
        public void Close_WaitsForAnimation()
        {
            AnimatedPopup popup = Open();

            Assert.IsTrue(Stack.Close(popup));

            Assert.IsTrue(popup.IsClosing);
            Assert.IsTrue(popup.IsOpen);
            Assert.IsTrue(popup.gameObject.activeSelf);
            Assert.AreEqual(0, popup.ClosedCount);

            popup.Animation.SetResult();

            AssertClosed(popup);
        }

        [Test]
        public void WhileClosing_BackAndCloseAgainDoNothing()
        {
            PopupProbe below = NewPopup<PopupProbe>("Below");
            Stack.Open(below);
            AnimatedPopup popup = Open();
            popup.Close();

            Assert.IsTrue(Stack.HandleBack());
            Assert.IsFalse(Stack.Close(popup));
            Assert.IsFalse(Stack.CloseTop());
            popup.Close();

            Assert.AreEqual(1, popup.PlayCount);
            Assert.IsTrue(below.IsOpen);
        }

        [Test]
        public void CloseAll_FinishesClosingPopupAtOnce_OthersAnimate()
        {
            AnimatedPopup below = Open("Below");
            AnimatedPopup popup = Open();
            popup.Close();

            Stack.CloseAll();

            AssertClosed(popup);
            Assert.IsTrue(popup.Token.IsCancellationRequested);
            Assert.IsTrue(below.IsClosing);
            below.Animation.SetResult();
            Assert.AreEqual(0, Stack.Count);
        }

        [Test]
        public void Finished_DisposesCancelSource()
        {
            AnimatedPopup popup = Open();
            popup.Close();

            popup.Animation.SetResult();

            Assert.IsTrue(popup.Token.IsCancellationRequested);
            Assert.Throws<ObjectDisposedException>(() => _ = popup.Token.WaitHandle);
        }

        [UnityTest]
        public IEnumerator AnimationFailedFromAnotherThread_StillCloses()
        {
            AnimatedPopup popup = Open();
            popup.Close();
            LogAssert.Expect(LogType.Exception, new Regex("boom"));

            System.Threading.Tasks.Task.Run(() => popup.Animation.SetException(new InvalidOperationException("boom")));
            float deadline = Time.realtimeSinceStartup + 5f;
            while (popup.IsOpen && Time.realtimeSinceStartup < deadline)
            {
                yield return null;
            }

            AssertClosed(popup);
        }

        [UnityTest]
        public IEnumerator AnimationThrowsOnBackgroundThread_StillCloses()
        {
            BackgroundThrowPopup popup = NewPopup<BackgroundThrowPopup>();
            Stack.Open(popup);
            LogAssert.Expect(LogType.Exception, new Regex("boom"));

            popup.Close();
            float deadline = Time.realtimeSinceStartup + 5f;
            while (popup.IsOpen && Time.realtimeSinceStartup < deadline)
            {
                yield return null;
            }

            Assert.IsFalse(popup.IsOpen);
            Assert.IsFalse(popup.gameObject.activeSelf);
        }

        [Test]
        public void Open_WhileClosing_FinishesThenOpensAgain()
        {
            AnimatedPopup popup = Open();
            popup.Close();

            Stack.Open(popup);

            Assert.IsTrue(popup.Token.IsCancellationRequested);
            Assert.IsTrue(popup.IsOpen);
            Assert.IsFalse(popup.IsClosing);
            Assert.IsTrue(popup.gameObject.activeSelf);
            Assert.AreEqual(1, popup.ClosedCount);

            popup.Animation.SetResult();

            Assert.IsTrue(popup.IsOpen);
        }

        [Test]
        public void DeactivatedOrDestroyedWhileClosing_LeavesStackAndCancels()
        {
            AnimatedPopup hidden = Open("Hidden");
            AnimatedPopup destroyed = Open("Destroyed");
            hidden.Close();
            destroyed.Close();
            var destroyedToken = destroyed.Token;

            hidden.gameObject.SetActive(false);
            UnityEngine.Object.DestroyImmediate(destroyed.gameObject);

            Assert.IsTrue(hidden.Token.IsCancellationRequested);
            Assert.IsTrue(destroyedToken.IsCancellationRequested);
            Assert.AreEqual(0, Stack.Count);
            hidden.Animation.SetResult();
            destroyed.Animation.SetResult();
            AssertClosed(hidden);
        }

        [Test]
        public void AnimationThrows_StillCloses()
        {
            AnimatedPopup popup = Open();
            popup.Close();
            LogAssert.Expect(LogType.Exception, new Regex("boom"));

            popup.Animation.SetException(new InvalidOperationException("boom"));

            AssertClosed(popup);
        }

        [UnityTest]
        public IEnumerator AnimationUsingFrames_ClosesWithTimeStopped()
        {
            FramePopup popup = NewPopup<FramePopup>();
            Stack.Open(popup);
            Time.timeScale = 0f;
            popup.Close();
            for (int i = 0; i < 5 && popup.IsOpen; i++)
            {
                yield return null;
            }

            Time.timeScale = 1f;
            Assert.IsFalse(popup.IsOpen);
            Assert.IsFalse(popup.gameObject.activeSelf);
        }
    }
}
