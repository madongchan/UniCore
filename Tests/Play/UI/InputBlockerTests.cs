using System;
using System.Collections;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace UniCore.UI
{
    public class InputBlockerTests
    {
        private readonly List<GameObject> _objects = new List<GameObject>();
        private InputBlocker _blocker;
        private EventSystem _events;
        private FakeInput _input;
        private int _clicks;

        [SetUp]
        public void SetUp()
        {
            _events = Create("Events", typeof(EventSystem), typeof(StandaloneInputModule)).GetComponent<EventSystem>();
            _input = FakeInput.AddTo(_events);
            _blocker = Create("Blocker").AddComponent<InputBlocker>();

            GameObject canvas = Create("Canvas", typeof(Canvas), typeof(GraphicRaycaster));
            canvas.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            GameObject button = Create("Button", typeof(RectTransform), typeof(Image), typeof(Button));
            button.transform.SetParent(canvas.transform, false);
            _clicks = 0;
            button.GetComponent<Button>().onClick.AddListener(() => _clicks++);
            _events.SetSelectedGameObject(button);
        }

        [TearDown]
        public void TearDown()
        {
            foreach (GameObject item in _objects)
            {
                if (item != null)
                {
                    UnityEngine.Object.DestroyImmediate(item);
                }
            }

            _objects.Clear();
        }

        private GameObject Create(string name, params Type[] components)
        {
            var item = new GameObject(name, components);
            _objects.Add(item);
            return item;
        }

        private GameObject TopAtCenter()
        {
            var pointer = new PointerEventData(_events) { position = new Vector2(Screen.width * 0.5f, Screen.height * 0.5f) };
            var hits = new List<RaycastResult>();
            _events.RaycastAll(pointer, hits);
            return hits.Count > 0 ? hits[0].gameObject : null;
        }

        [UnityTest]
        public IEnumerator Blocked_SubmitDoesNotClick_UntilLastHandleDisposed()
        {
            yield return _input.Submit();
            Assert.AreEqual(1, _clicks, "막기 전에는 눌려야 합니다.");

            IDisposable first = _blocker.Block("first");
            IDisposable second = _blocker.Block("second");
            first.Dispose();
            first.Dispose();
            yield return _input.Submit();

            Assert.IsTrue(_blocker.IsBlocking);
            CollectionAssert.AreEqual(new[] { "second" }, _blocker.Reasons);
            Assert.AreEqual(1, _clicks);

            second.Dispose();
            yield return _input.Submit();

            Assert.IsFalse(_blocker.IsBlocking);
            Assert.AreEqual(2, _clicks);
        }

        [UnityTest]
        public IEnumerator Blocked_PointerHitsCoverOnly()
        {
            yield return null;
            GameObject before = TopAtCenter();
            Assert.AreEqual("Button", before != null ? before.name : null);

            IDisposable block = _blocker.Block("pointer");
            yield return null;
            Assert.IsTrue(TopAtCenter().transform.IsChildOf(_blocker.transform));

            block.Dispose();
            yield return null;
            Assert.AreEqual("Button", TopAtCenter().name);
        }

        [UnityTest]
        public IEnumerator EventSystemCreatedWhileBlocked_IsBlockedToo()
        {
            _events.gameObject.SetActive(false);
            IDisposable block = _blocker.Block("load");
            EventSystem next = Create("Next", typeof(EventSystem)).GetComponent<EventSystem>();
            yield return null;

            Assert.IsFalse(next.sendNavigationEvents);

            block.Dispose();
            Assert.IsTrue(next.sendNavigationEvents);
        }

        [UnityTest]
        public IEnumerator DisabledOrHiddenWhileBlocking_LetsInputThrough_AndBlocksAgainLater()
        {
            IDisposable block = _blocker.Block("panel");
            yield return null;

            _blocker.enabled = false;
            Assert.IsTrue(_events.sendNavigationEvents);
            Assert.AreEqual("Button", TopAtCenter().name);

            _blocker.enabled = true;
            _blocker.gameObject.SetActive(false);
            Assert.IsTrue(_events.sendNavigationEvents);

            _blocker.gameObject.SetActive(true);
            yield return null;

            Assert.IsFalse(_events.sendNavigationEvents);
            Assert.IsTrue(TopAtCenter().transform.IsChildOf(_blocker.transform));
            block.Dispose();
        }

        [UnityTest]
        public IEnumerator ClickOnCover_SelectionComesBackAfterLastRelease()
        {
            GameObject button = _events.currentSelectedGameObject;
            IDisposable first = _blocker.Block("first");
            IDisposable second = _blocker.Block("second");
            yield return _input.Click();
            Assert.IsNull(_events.currentSelectedGameObject, "덮개 클릭은 선택을 비웁니다.");

            first.Dispose();
            Assert.IsNull(_events.currentSelectedGameObject);
            second.Dispose();

            Assert.AreSame(button, _events.currentSelectedGameObject);
        }

        [UnityTest]
        public IEnumerator SelectedWhileBlocked_IsTheOneKept()
        {
            GameObject other = Create("Other");
            IDisposable block = _blocker.Block("x");
            _events.SetSelectedGameObject(other);
            yield return _input.Click();

            block.Dispose();

            Assert.AreSame(other, _events.currentSelectedGameObject);
        }

        [Test]
        public void SelectedAtRelease_IsNotReplaced()
        {
            GameObject other = Create("Other");
            IDisposable block = _blocker.Block("x");
            _events.SetSelectedGameObject(other);

            block.Dispose();

            Assert.AreSame(other, _events.currentSelectedGameObject);
        }

        [TestCase(false)]
        [TestCase(true)]
        public void UnusableAtRelease_IsNotSelectedAgain(bool isHidden)
        {
            GameObject button = _events.currentSelectedGameObject;
            IDisposable block = _blocker.Block("x");
            _events.SetSelectedGameObject(null);
            if (isHidden)
            {
                button.SetActive(false);
            }
            else
            {
                button.GetComponent<Button>().interactable = false;
            }

            block.Dispose();

            Assert.IsNull(_events.currentSelectedGameObject);
        }

        [Test]
        public void NavigationAlreadyOff_StaysOff()
        {
            _events.sendNavigationEvents = false;

            _blocker.Block("x").Dispose();

            Assert.IsFalse(_events.sendNavigationEvents);
        }

        [Test]
        public void BadUse_Throws()
        {
            Assert.Throws<ArgumentException>(() => _blocker.Block(""));
            _blocker.gameObject.SetActive(false);
            Assert.Throws<InvalidOperationException>(() => _blocker.Block("off"));
            Assert.IsFalse(_blocker.IsBlocking);
        }

        [Test]
        public void DestroyedWhileBlocking_WarnsReason_RestoresInput_DisposeSafe()
        {
            IDisposable block = _blocker.Block("forgotten");
            LogAssert.Expect(LogType.Warning, new Regex("forgotten"));

            UnityEngine.Object.DestroyImmediate(_blocker.gameObject);

            Assert.IsTrue(_events.sendNavigationEvents);
            Assert.DoesNotThrow(block.Dispose);
        }
    }
}
