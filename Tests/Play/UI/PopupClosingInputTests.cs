using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace UniCore.UI
{
    public class PopupClosingInputTests : PopupFixture
    {
        private EventSystem _events;
        private FakeInput _input;
        private Transform _canvas;
        private int _clicks;
        private int _behindClicks;

        [SetUp]
        public void CreateScreen()
        {
            _events = Create("Events").AddComponent<EventSystem>();
            _events.gameObject.AddComponent<StandaloneInputModule>();
            _input = FakeInput.AddTo(_events);
            GameObject canvas = Create("Canvas");
            canvas.AddComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.AddComponent<GraphicRaycaster>();
            _canvas = canvas.transform;
            _clicks = 0;
            _behindClicks = 0;
            NewButton("Behind", _canvas).onClick.AddListener(() => _behindClicks++);
        }

        private Button NewButton(string name, Transform parent)
        {
            var item = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
            item.transform.SetParent(parent, false);
            return item.GetComponent<Button>();
        }

        private T NewButtonPopup<T>(out Button button) where T : Popup
        {
            var item = new GameObject("Popup", typeof(RectTransform));
            item.transform.SetParent(_canvas, false);
            item.SetActive(false);
            button = NewButton("Buy", item.transform);
            button.onClick.AddListener(() => _clicks++);
            T popup = item.AddComponent<T>();
            popup._firstSelected = button.gameObject;
            return popup;
        }

        private IEnumerator ClickAndSubmit(Button button)
        {
            yield return _input.Click();
            _events.SetSelectedGameObject(button.gameObject);
            yield return _input.Submit();
        }

        [UnityTest]
        public IEnumerator WhileClosing_NothingIsPressed_ReopenedWorksAgain()
        {
            AnimatedPopup popup = NewButtonPopup<AnimatedPopup>(out Button button);
            Stack.Open(popup);
            yield return ClickAndSubmit(button);
            Assert.AreEqual(2, _clicks, "닫기 전에는 눌려야 합니다.");

            popup.Close();
            yield return ClickAndSubmit(button);

            Assert.AreEqual(2, _clicks);
            Assert.AreEqual(0, _behindClicks, "뒤의 버튼으로 새면 안 됩니다.");

            popup.Animation.SetResult();
            Stack.Open(popup);
            yield return ClickAndSubmit(button);

            Assert.AreEqual(4, _clicks);
        }

        [UnityTest]
        public IEnumerator WhileClosing_FocusStillReturns()
        {
            Button menu = NewButton("Menu", _canvas);
            menu.transform.SetAsFirstSibling();
            _events.SetSelectedGameObject(menu.gameObject);
            AnimatedPopup popup = NewButtonPopup<AnimatedPopup>(out Button button);
            Stack.Open(popup);
            popup.Close();
            yield return ClickAndSubmit(button);

            popup.Animation.SetResult();

            Assert.AreSame(menu.gameObject, _events.currentSelectedGameObject);
        }

        [TestCase(true)]
        [TestCase(false)]
        public void ExistingCanvasGroup_KeepsItsValues(bool interactable)
        {
            AnimatedPopup popup = NewButtonPopup<AnimatedPopup>(out _);
            var group = popup.gameObject.AddComponent<CanvasGroup>();
            group.alpha = 0.5f;
            group.interactable = interactable;
            Stack.Open(popup);

            popup.Close();
            Assert.IsFalse(group.interactable);
            Assert.IsTrue(group.blocksRaycasts);
            popup.Animation.SetResult();

            Assert.AreEqual(interactable, group.interactable);
            Assert.AreEqual(0.5f, group.alpha);
        }

        [Test]
        public void DeactivatedOrDestroyedMidway_Restored()
        {
            AnimatedPopup hidden = NewButtonPopup<AnimatedPopup>(out _);
            AnimatedPopup destroyed = NewButtonPopup<AnimatedPopup>(out _);
            Stack.Open(hidden);
            Stack.Open(destroyed);
            hidden.Close();
            destroyed.Close();

            hidden.gameObject.SetActive(false);
            Object.DestroyImmediate(destroyed.gameObject);

            Assert.IsTrue(hidden.GetComponent<CanvasGroup>().interactable);
            Assert.AreEqual(0, Stack.Count);
        }

        [Test]
        public void OverrideLocksItself_ReopenedIsStillUsable()
        {
            SelfLockingPopup popup = NewButtonPopup<SelfLockingPopup>(out Button button);
            popup.gameObject.AddComponent<CanvasGroup>();
            Stack.Open(popup);
            popup.Close();
            popup.Animation.SetResult();

            Stack.Open(popup);

            Assert.IsTrue(button.IsInteractable());
        }
    }
}
