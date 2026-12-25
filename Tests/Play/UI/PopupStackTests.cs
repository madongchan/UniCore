using System;
using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.TestTools;
using UnityEngine.TestTools.Constraints;
using Is = UnityEngine.TestTools.Constraints.Is;

namespace UniCore.UI
{
    public class PopupStackTests
    {
        private PopupStack _stack;
        private readonly List<GameObject> _objects = new List<GameObject>();

        [SetUp]
        public void SetUp()
        {
            _stack = Create("Stack").AddComponent<PopupStack>();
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
            PopupProbe.WhenAwake = null;
        }

        private GameObject Create(string name)
        {
            var item = new GameObject(name);
            _objects.Add(item);
            return item;
        }

        private PopupProbe NewPopup(string name = "Popup")
        {
            GameObject item = Create(name);
            item.transform.SetParent(_stack.transform);
            item.SetActive(false);
            return item.AddComponent<PopupProbe>();
        }

        [Test]
        public void Open_ActivatesAndRaisesOnce()
        {
            PopupProbe popup = NewPopup();
            var order = new List<string>();
            popup.WhenOpened = () => order.Add("virtual");
            popup.Opened += _ => order.Add("popup");
            _stack.Opened += _ => order.Add("stack");

            _stack.Open(popup);

            Assert.IsTrue(popup.IsOpen);
            Assert.IsTrue(popup.gameObject.activeSelf);
            Assert.IsTrue(popup.CanCloseByBack);
            Assert.AreSame(popup, _stack.Top);
            Assert.AreEqual(1, _stack.Count);
            CollectionAssert.AreEqual(new[] { "virtual", "popup", "stack" }, order);
        }

        [Test]
        public void Open_AlreadyOpen_BringsToTopWithoutSecondOpened()
        {
            PopupProbe a = NewPopup("A");
            PopupProbe b = NewPopup("B");
            _stack.Open(a);
            _stack.Open(b);

            _stack.Open(a);

            Assert.AreSame(a, _stack.Top);
            Assert.AreEqual(2, _stack.Count);
            Assert.AreEqual(1, a.OpenedCount);
            Assert.AreEqual(1, a.transform.GetSiblingIndex());
        }

        [Test]
        public void Open_NullOrOtherStack_Throws()
        {
            PopupProbe popup = NewPopup();
            PopupStack other = Create("Other").AddComponent<PopupStack>();
            _stack.Open(popup);

            Assert.Throws<ArgumentNullException>(() => _stack.Open(null));
            Assert.Throws<InvalidOperationException>(() => other.Open(popup));
        }

        [Test]
        public void Open_UnderInactiveParent_ThrowsAndStaysClosed()
        {
            PopupProbe popup = NewPopup();
            _stack.gameObject.SetActive(false);

            Assert.Throws<InvalidOperationException>(() => _stack.Open(popup));
            Assert.AreEqual(0, _stack.Count);
            Assert.IsFalse(popup.gameObject.activeSelf);
        }

        [Test]
        public void Close_AnyPosition()
        {
            PopupProbe a = NewPopup("A");
            PopupProbe b = NewPopup("B");
            Popup closed = null;
            _stack.Closed += popup => closed = popup;
            _stack.Open(a);
            _stack.Open(b);

            Assert.IsTrue(_stack.Close(a));

            Assert.AreSame(a, closed);
            Assert.AreEqual(1, a.ClosedCount);
            Assert.IsFalse(a.IsOpen);
            Assert.IsFalse(a.gameObject.activeSelf);
            Assert.AreSame(b, _stack.Top);
            Assert.IsFalse(_stack.Close(a));
            Assert.IsFalse(_stack.Close(null));
        }

        [Test]
        public void PopupClose_GoesThroughStack()
        {
            PopupProbe popup = NewPopup();
            _stack.Open(popup);

            popup.Close();
            popup.Close();

            Assert.AreEqual(0, _stack.Count);
            Assert.AreEqual(1, popup.ClosedCount);
        }

        [Test]
        public void CloseTop_And_CloseAll()
        {
            Assert.IsFalse(_stack.CloseTop());
            PopupProbe a = NewPopup("A");
            PopupProbe b = NewPopup("B");
            PopupProbe c = NewPopup("C");
            _stack.Open(a);
            _stack.Open(b);
            _stack.Open(c);

            Assert.IsTrue(_stack.CloseTop());
            _stack.CloseAll();

            Assert.AreEqual(0, _stack.Count);
            Assert.IsNull(_stack.Top);
            Assert.IsFalse(a.gameObject.activeSelf);
            Assert.IsFalse(b.gameObject.activeSelf);
        }

        [Test]
        public void CloseAll_PopupOpenedByHandlerStays()
        {
            PopupProbe a = NewPopup("A");
            PopupProbe next = NewPopup("Next");
            a.WhenClosed = () => _stack.Open(next);
            _stack.Open(a);

            _stack.CloseAll();

            Assert.AreSame(next, _stack.Top);
            Assert.AreEqual(1, _stack.Count);
        }

        [Test]
        public void HandleBack_UsesPressWhileNotEmpty()
        {
            Assert.IsFalse(_stack.HandleBack());
            PopupProbe popup = NewPopup();
            _stack.Open(popup);
            popup._canCloseByBack = false;

            Assert.IsTrue(_stack.HandleBack());
            Assert.AreEqual(1, _stack.Count);

            popup._canCloseByBack = true;
            Assert.IsTrue(_stack.HandleBack());
            Assert.AreEqual(0, _stack.Count);
        }

        [Test]
        public void Handlers_MayReopenAndClose()
        {
            PopupProbe popup = NewPopup();
            popup.WhenClosed = () =>
            {
                popup.WhenClosed = null;
                _stack.Open(popup);
            };
            _stack.Open(popup);

            _stack.Close(popup);

            Assert.IsTrue(popup.IsOpen);
            Assert.IsTrue(popup.gameObject.activeSelf);

            popup.WhenOpened = popup.Close;
            _stack.Close(popup);
            _stack.Open(popup);

            Assert.IsFalse(popup.IsOpen);
            Assert.AreEqual(0, _stack.Count);
            Assert.AreEqual(popup.OpenedCount, popup.ClosedCount);
        }

        [Test]
        public void DeactivatedOutside_LeavesStack()
        {
            PopupProbe a = NewPopup("A");
            PopupProbe next = NewPopup("Next");
            _stack.Open(a);
            a.WhenClosed = () => _stack.Open(next);

            a.gameObject.SetActive(false);

            Assert.IsFalse(a.IsOpen);
            Assert.AreEqual(1, a.ClosedCount);
            Assert.AreSame(next, _stack.Top);
            Assert.AreEqual(1, _stack.Count);
        }

        [Test]
        public void DestroyedOutside_LeavesStack()
        {
            PopupProbe a = NewPopup("A");
            PopupProbe b = NewPopup("B");
            _stack.Open(a);
            _stack.Open(b);

            UnityEngine.Object.DestroyImmediate(b.gameObject);

            Assert.AreEqual(1, _stack.Count);
            Assert.AreSame(a, _stack.Top);
            Assert.IsTrue(_stack.HandleBack());
        }

        [Test]
        public void DestroyedOutside_HandlerMayOpenAnother()
        {
            PopupProbe a = NewPopup("A");
            PopupProbe next = NewPopup("Next");
            _stack.Open(a);
            a.WhenClosed = () => _stack.Open(next);

            UnityEngine.Object.DestroyImmediate(a.gameObject);

            Assert.AreSame(next, _stack.Top);
            Assert.AreEqual(1, _stack.Count);
        }

        [Test]
        public void DeactivatedOutside_ReopeningSamePopupThrows()
        {
            PopupProbe popup = NewPopup();
            Exception thrown = null;
            _stack.Open(popup);
            popup.WhenClosed = () => thrown = Assert.Throws<InvalidOperationException>(() => _stack.Open(popup));

            popup.gameObject.SetActive(false);

            Assert.IsNotNull(thrown);
            Assert.AreEqual(0, _stack.Count);
        }

        private PopupProbe NewPopupUnder(Transform parent)
        {
            PopupProbe popup = NewPopup();
            popup.transform.SetParent(parent);
            return popup;
        }

        private Transform NewPanel()
        {
            Transform panel = Create("Panel").transform;
            panel.SetParent(_stack.transform);
            return panel;
        }

        [Test]
        public void ParentHidden_StaysOpen_BackIgnoredUntilShown()
        {
            Transform panel = NewPanel();
            PopupProbe popup = NewPopupUnder(panel);
            _stack.Open(popup);

            panel.gameObject.SetActive(false);

            Assert.IsTrue(popup.IsOpen);
            Assert.AreEqual(1, _stack.Count);
            Assert.AreEqual(0, popup.ClosedCount);
            Assert.IsFalse(_stack.HandleBack());

            panel.gameObject.SetActive(true);

            Assert.IsTrue(popup.gameObject.activeInHierarchy);
            Assert.IsTrue(_stack.HandleBack());
            Assert.AreEqual(1, popup.ClosedCount);

            _stack.Open(popup);
            panel.gameObject.SetActive(false);
            panel.gameObject.SetActive(true);
            popup.Close();
            Assert.AreEqual(0, _stack.Count);
            Assert.IsFalse(popup.gameObject.activeSelf);
        }

        [Test]
        public void ComponentDisabled_StaysOpen()
        {
            PopupProbe popup = NewPopup();
            _stack.Open(popup);

            popup.enabled = false;

            Assert.IsTrue(popup.IsOpen);
            Assert.AreEqual(1, _stack.Count);
        }

        [UnityTest]
        public IEnumerator DeactivatedUnderHiddenParent_LeavesStackNextFrame()
        {
            Transform panel = NewPanel();
            PopupProbe popup = NewPopupUnder(panel);
            _stack.Open(popup);
            panel.gameObject.SetActive(false);

            popup.gameObject.SetActive(false);
            yield return null;

            Assert.AreEqual(0, _stack.Count);
            Assert.AreEqual(1, popup.ClosedCount);
        }

        [Test]
        public void SubclassHidingOnDisable_DestroyedStillLeaves()
        {
            GameObject item = Create("Hiding");
            item.SetActive(false);
            HidingPopup popup = item.AddComponent<HidingPopup>();
            _stack.Open(popup);

            UnityEngine.Object.DestroyImmediate(item);

            Assert.AreEqual(0, _stack.Count);
        }

        [Test]
        public void Close_NotInStack_Deactivates()
        {
            PopupProbe popup = NewPopup();
            popup.gameObject.SetActive(true);

            popup.Close();

            Assert.IsFalse(popup.gameObject.activeSelf);
            Assert.AreEqual(0, popup.ClosedCount);
        }

        [Test]
        public void CloseAll_HandlerReopensLowerPopup_ItStays()
        {
            PopupProbe a = NewPopup("A");
            PopupProbe b = NewPopup("B");
            _stack.Open(a);
            _stack.Open(b);
            b.WhenClosed = () =>
            {
                _stack.Close(a);
                _stack.Open(a);
            };

            _stack.CloseAll();

            Assert.AreSame(a, _stack.Top);
            Assert.AreEqual(1, _stack.Count);
            Assert.AreEqual(1, a.ClosedCount);
        }

        [Test]
        public void Open_AwakeDeactivatesItself_SaysSo()
        {
            PopupProbe.WhenAwake = probe => probe.gameObject.SetActive(false);
            PopupProbe popup = NewPopup();

            var exception = Assert.Throws<InvalidOperationException>(() => _stack.Open(popup));

            StringAssert.Contains("Awake", exception.Message);
            Assert.AreEqual(0, _stack.Count);
            _stack.Open(popup);
            Assert.AreEqual(1, _stack.Count);
        }

        [Test]
        public void Open_AwakeOpensOnAnotherStack_OnlyInThatStack()
        {
            PopupStack other = Create("Other").AddComponent<PopupStack>();
            PopupProbe.WhenAwake = probe => other.Open(probe);
            PopupProbe popup = NewPopup();

            Assert.Throws<InvalidOperationException>(() => _stack.Open(popup));

            Assert.AreEqual(0, _stack.Count);
            Assert.AreEqual(1, other.Count);
        }

        [UnityTest]
        public IEnumerator LateUpdate_AllocatesNothing()
        {
            PopupProbe popup = NewPopup();
            _stack.Open(popup);
            yield return null;
            TestDelegate frame = _stack.LateUpdate;
            frame();

            Assert.That(frame, Is.Not.AllocatingGCMemory());
        }

        [Test]
        public void StackDestroyed_PopupCanJoinAnother()
        {
            PopupProbe popup = NewPopup();
            popup.transform.SetParent(null);
            _stack.Open(popup);

            UnityEngine.Object.DestroyImmediate(_stack.gameObject);

            Assert.IsFalse(popup.IsOpen);
            Assert.DoesNotThrow(popup.Close);
            PopupStack other = Create("Other").AddComponent<PopupStack>();
            other.Open(popup);
            Assert.AreSame(popup, other.Top);
        }

        [Test]
        public void Open_DeactivatedOnOtherStackUnderHiddenParent_MovesHere()
        {
            PopupStack other = Create("Other").AddComponent<PopupStack>();
            GameObject parent = Create("Parent");
            PopupProbe popup = NewPopup();
            popup.transform.SetParent(parent.transform);
            _stack.Open(popup);
            parent.SetActive(false);
            popup.gameObject.SetActive(false);
            parent.SetActive(true);

            other.Open(popup);

            Assert.AreEqual(0, _stack.Count);
            Assert.AreSame(popup, other.Top);
            Assert.AreEqual(1, popup.ClosedCount);
        }

        private EventSystem NewEventSystem()
        {
            return Create("EventSystem").AddComponent<EventSystem>();
        }

        private PopupProbe NewPopupWithFirst(string name, out GameObject first)
        {
            PopupProbe popup = NewPopup(name);
            first = Create(name + "First");
            first.transform.SetParent(popup.transform);
            popup._firstSelected = first;
            return popup;
        }

        [Test]
        public void FirstSelected_SelectsOnOpen_RestoresOnClose()
        {
            EventSystem events = NewEventSystem();
            GameObject menu = Create("Menu");
            events.SetSelectedGameObject(menu);
            PopupProbe a = NewPopupWithFirst("A", out GameObject firstA);
            PopupProbe b = NewPopupWithFirst("B", out GameObject firstB);

            _stack.Open(a);
            Assert.AreSame(firstA, events.currentSelectedGameObject);
            _stack.Open(b);
            Assert.AreSame(firstB, events.currentSelectedGameObject);
            _stack.HandleBack();
            Assert.AreSame(firstA, events.currentSelectedGameObject);
            a.Close();
            Assert.AreSame(menu, events.currentSelectedGameObject);
        }

        [Test]
        public void FirstSelected_CloseAllAndOutsideDeactivate_Restore()
        {
            EventSystem events = NewEventSystem();
            GameObject menu = Create("Menu");
            events.SetSelectedGameObject(menu);
            PopupProbe a = NewPopupWithFirst("A", out _);
            PopupProbe b = NewPopupWithFirst("B", out _);
            _stack.Open(a);
            _stack.Open(b);

            _stack.CloseAll();
            Assert.AreSame(menu, events.currentSelectedGameObject);

            _stack.Open(a);
            a.gameObject.SetActive(false);
            Assert.AreSame(menu, events.currentSelectedGameObject);
        }

        [Test]
        public void FirstSelected_SelectionMovedElsewhere_IsKept()
        {
            EventSystem events = NewEventSystem();
            GameObject menu = Create("Menu");
            GameObject other = Create("Elsewhere");
            events.SetSelectedGameObject(menu);
            PopupProbe a = NewPopupWithFirst("A", out _);
            _stack.Open(a);
            events.SetSelectedGameObject(other);

            a.Close();

            Assert.AreSame(other, events.currentSelectedGameObject);
        }

        [Test]
        public void NoFirstSelected_SelectionUntouched()
        {
            EventSystem events = NewEventSystem();
            GameObject menu = Create("Menu");
            events.SetSelectedGameObject(menu);
            PopupProbe a = NewPopup("A");

            _stack.Open(a);
            Assert.AreSame(menu, events.currentSelectedGameObject);
            a.Close();
            Assert.AreSame(menu, events.currentSelectedGameObject);
        }

        private EventSystem OpenTwo(out GameObject menu, out PopupProbe a, out GameObject firstA, out PopupProbe b, out GameObject firstB)
        {
            EventSystem events = NewEventSystem();
            menu = Create("Menu");
            events.SetSelectedGameObject(menu);
            a = NewPopupWithFirst("A", out firstA);
            b = NewPopupWithFirst("B", out firstB);
            _stack.Open(a);
            _stack.Open(b);
            return events;
        }

        [Test]
        public void FirstSelected_LowerClosedFirst_ChainReachesMenu()
        {
            EventSystem events = OpenTwo(out GameObject menu, out PopupProbe a, out _, out PopupProbe b, out GameObject firstB);

            a.Close();
            Assert.AreSame(firstB, events.currentSelectedGameObject);
            b.Close();

            Assert.AreSame(menu, events.currentSelectedGameObject);
        }

        [Test]
        public void FirstSelected_RaisedThenClosed_ReturnsToPopupBelow()
        {
            EventSystem events = OpenTwo(out GameObject menu, out PopupProbe a, out GameObject firstA, out PopupProbe b, out GameObject firstB);
            GameObject secondB = Create("BSecond");
            secondB.transform.SetParent(b.transform);
            events.SetSelectedGameObject(secondB);

            _stack.Open(a);
            Assert.AreSame(firstA, events.currentSelectedGameObject);
            a.Close();
            Assert.AreSame(secondB, events.currentSelectedGameObject);
            b.Close();

            Assert.AreSame(menu, events.currentSelectedGameObject);
        }

        [Test]
        public void FirstSelected_LowerClosedWithNothingSelected_SelectsTop()
        {
            EventSystem events = OpenTwo(out _, out PopupProbe a, out _, out _, out GameObject firstB);
            events.SetSelectedGameObject(null);

            a.Close();

            Assert.AreSame(firstB, events.currentSelectedGameObject);
        }

        [Test]
        public void FirstSelected_LowerWithoutFirst_DoesNotBreakChain()
        {
            EventSystem events = NewEventSystem();
            GameObject menu = Create("Menu");
            events.SetSelectedGameObject(menu);
            PopupProbe a = NewPopup("A");
            var inA = Create("InA");
            inA.transform.SetParent(a.transform);
            PopupProbe b = NewPopupWithFirst("B", out _);
            _stack.Open(a);
            events.SetSelectedGameObject(inA);
            _stack.Open(b);

            a.Close();
            b.Close();

            Assert.AreSame(menu, events.currentSelectedGameObject);
        }

        [Test]
        public void FirstSelected_DestroyedWithoutRelease_Safe()
        {
            EventSystem events = NewEventSystem();
            GameObject menu = Create("Menu");
            GameObject outside = Create("Outside");
            events.SetSelectedGameObject(menu);
            GameObject item = Create("Popup");
            item.transform.SetParent(_stack.transform);
            item.SetActive(false);
            UnreleasedPopup popup = item.AddComponent<UnreleasedPopup>();
            popup._firstSelected = outside;
            _stack.Open(popup);

            UnityEngine.Object.DestroyImmediate(item);
            _stack.LateUpdate();

            Assert.AreEqual(0, _stack.Count);
            Assert.AreSame(menu, events.currentSelectedGameObject);
        }
    }
}
