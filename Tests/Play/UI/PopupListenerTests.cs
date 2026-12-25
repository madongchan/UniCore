using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace UniCore.UI
{
    public class PopupListenerTests : PopupFixture
    {
        private static void ExpectErrors(int count)
        {
            for (int i = 0; i < count; i++)
            {
                LogAssert.Expect(LogType.Exception, new Regex("boom"));
            }
        }

        private static void Boom(Popup popup)
        {
            throw new InvalidOperationException("boom");
        }

        [Test]
        public void Open_ThrowingListeners_OthersStillHear()
        {
            PopupProbe popup = NewPopup<PopupProbe>();
            var heard = new List<string>();
            popup.WhenOpened = () => Boom(popup);
            popup.Opened += Boom;
            popup.Opened += _ => heard.Add("popup");
            Stack.Opened += Boom;
            Stack.Opened += _ => heard.Add("stack");
            ExpectErrors(3);

            Stack.Open(popup);

            CollectionAssert.AreEqual(new[] { "popup", "stack" }, heard);
        }

        [Test]
        public void CloseAll_ThrowingListeners_EveryPopupClosedAndHeard()
        {
            PopupProbe a = NewPopup<PopupProbe>("A");
            PopupProbe b = NewPopup<PopupProbe>("B");
            Stack.Open(a);
            Stack.Open(b);
            var heard = new List<Popup>();
            b.WhenClosed = () => Boom(b);
            b.Closed += Boom;
            Stack.Closed += Boom;
            Stack.Closed += heard.Add;
            ExpectErrors(4);

            Stack.CloseAll();

            Assert.AreEqual(0, Stack.Count);
            CollectionAssert.AreEqual(new Popup[] { b, a }, heard);
        }

        [Test]
        public void StackDestroyed_ClosesItsPopups()
        {
            PopupProbe popup = NewPopup<PopupProbe>();
            popup.transform.SetParent(null);
            Stack.Open(popup);
            int closed = 0;
            popup.Closed += _ => closed++;

            UnityEngine.Object.DestroyImmediate(Stack.gameObject);

            Assert.AreEqual(1, closed);
            Assert.IsFalse(popup.IsOpen);
        }

        [Test]
        public void StackDestroyed_HandlerCannotReopenOnIt()
        {
            PopupProbe popup = NewPopup<PopupProbe>();
            popup.transform.SetParent(null);
            PopupStack stack = Stack;
            stack.Open(popup);
            popup.Closed += stack.Open;
            LogAssert.Expect(LogType.Exception, new Regex("없어지는 중"));

            UnityEngine.Object.DestroyImmediate(stack.gameObject);

            Assert.IsFalse(popup.IsOpen);
        }

        [Test]
        public void Open_OnStackNeverActivated_Throws()
        {
            GameObject item = Create("Sleeping");
            item.SetActive(false);
            var stack = item.AddComponent<PopupStack>();
            PopupProbe popup = NewPopup<PopupProbe>();

            var error = Assert.Throws<InvalidOperationException>(() => stack.Open(popup));

            StringAssert.Contains("켜진 적", error.Message);
            Assert.IsFalse(popup.gameObject.activeSelf);
        }
    }
}
