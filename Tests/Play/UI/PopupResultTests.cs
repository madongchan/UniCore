using System;
using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace UniCore.UI
{
    public class PopupResultTests : PopupFixture
    {
        private readonly List<bool> _results = new List<bool>();

        [SetUp]
        public void ClearResults()
        {
            _results.Clear();
        }

        private IEnumerator Answer(Action<PopupProbe> close, bool expected)
        {
            PopupProbe popup = NewPopup<PopupProbe>();
            Awaitable<bool> result = Stack.OpenForResultAsync(popup);

            close(popup);

            yield return Finish(result, _results);
            CollectionAssert.AreEqual(new[] { expected }, _results);
        }

        [UnityTest]
        public IEnumerator Confirm_AnswersTrue()
        {
            return Answer(popup => popup.Confirm(), true);
        }

        [UnityTest]
        public IEnumerator Close_AnswersFalse()
        {
            return Answer(popup => popup.Close(), false);
        }

        [UnityTest]
        public IEnumerator Back_AnswersFalse()
        {
            return Answer(popup => Stack.HandleBack(), false);
        }

        [UnityTest]
        public IEnumerator CloseAll_AnswersFalse()
        {
            return Answer(popup => Stack.CloseAll(), false);
        }

        [UnityTest]
        public IEnumerator Destroyed_AnswersFalse()
        {
            return Answer(popup => UnityEngine.Object.DestroyImmediate(popup.gameObject), false);
        }

        [UnityTest]
        public IEnumerator StackDestroyed_AnswersFalse()
        {
            return Answer(popup => UnityEngine.Object.DestroyImmediate(Stack.gameObject), false);
        }

        [UnityTest]
        public IEnumerator ClosedInsideOnOpened_StillAnswers()
        {
            PopupProbe popup = NewPopup<PopupProbe>();
            popup.WhenOpened = popup.Confirm;

            yield return Finish(Stack.OpenForResultAsync(popup), _results);

            CollectionAssert.AreEqual(new[] { true }, _results);
        }

        [UnityTest]
        public IEnumerator Reopened_DoesNotKeepOldConfirm()
        {
            PopupProbe popup = NewPopup<PopupProbe>();
            Awaitable<bool> first = Stack.OpenForResultAsync(popup);
            popup.Confirm();
            yield return Finish(first, _results);

            Awaitable<bool> second = Stack.OpenForResultAsync(popup);
            popup.Close();
            yield return Finish(second, _results);

            CollectionAssert.AreEqual(new[] { true, false }, _results);
        }

        [UnityTest]
        public IEnumerator ConfirmThenBackDuringAnimation_KeepsTrue()
        {
            AnimatedPopup popup = NewPopup<AnimatedPopup>();
            Awaitable<bool> result = Stack.OpenForResultAsync(popup);
            popup.Confirm();
            Stack.HandleBack();
            popup.Close();

            popup.Animation.SetResult();

            yield return Finish(result, _results);
            CollectionAssert.AreEqual(new[] { true }, _results);
        }

        // popup.md가 알려 주는 확인 방법이 맞는지 봅니다.
        [UnityTest]
        public IEnumerator SceneUnload_WaiterSeesSceneNotLoaded()
        {
            Scene scene = SceneManager.CreateScene("UniCoreUnload");
            PopupProbe popup = NewPopup<PopupProbe>();
            popup.transform.SetParent(null);
            SceneManager.MoveGameObjectToScene(popup.gameObject, scene);
            SceneManager.MoveGameObjectToScene(Stack.gameObject, scene);
            GameObject waiter = Stack.gameObject;
            var loaded = new List<bool>();
            Awaitable<bool>.Awaiter result = Stack.OpenForResultAsync(popup).GetAwaiter();
            result.OnCompleted(() => loaded.Add(waiter.scene.isLoaded));

            yield return SceneManager.UnloadSceneAsync(scene);

            CollectionAssert.AreEqual(new[] { false }, loaded);
        }

        [Test]
        public void SecondWaiter_Throws()
        {
            PopupProbe popup = NewPopup<PopupProbe>();
            Stack.OpenForResultAsync(popup);

            Assert.Throws<InvalidOperationException>(() => Stack.OpenForResultAsync(popup));
            Assert.AreEqual(1, Stack.Count);
        }
    }
}
