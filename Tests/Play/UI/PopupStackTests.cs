using System;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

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
    }
}
