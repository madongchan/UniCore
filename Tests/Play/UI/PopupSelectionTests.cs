using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.TestTools;
using UnityEngine.TestTools.Constraints;
using UnityEngine.UI;
using Is = UnityEngine.TestTools.Constraints.Is;

namespace UniCore.UI
{
    public class PopupSelectionTests : PopupFixture
    {
        private EventSystem _events;
        private GameObject _behind;

        [SetUp]
        public void CreateScreen()
        {
            _events = Create("EventSystem").AddComponent<EventSystem>();
            _behind = Create("Behind");
            _behind.AddComponent<Button>();
            _events.SetSelectedGameObject(_behind);
        }

        private GameObject Selected => _events.currentSelectedGameObject;

        private GameObject NewButton(Component parent, string name)
        {
            GameObject item = Create(name);
            item.transform.SetParent(parent.transform);
            item.AddComponent<Button>();
            return item;
        }

        private T NewWithFirst<T>(out GameObject first, string name = "Popup") where T : Popup
        {
            T popup = NewPopup<T>(name);
            first = NewButton(popup, name + "First");
            popup._firstSelected = first;
            return popup;
        }

        private IEnumerator Select(GameObject item)
        {
            _events.SetSelectedGameObject(item);
            yield return null;
        }

        [UnityTest]
        public IEnumerator MoveOutOfPopup_ReturnsToFirstSelected()
        {
            PopupProbe popup = NewWithFirst<PopupProbe>(out GameObject first);
            Button button = first.GetComponent<Button>();
            button.navigation = new Navigation { mode = Navigation.Mode.Explicit, selectOnDown = _behind.GetComponent<Button>() };
            Stack.Open(popup);

            ExecuteEvents.Execute(first, new AxisEventData(_events) { moveDir = MoveDirection.Down }, ExecuteEvents.moveHandler);
            Assert.AreSame(_behind, Selected);
            yield return null;

            Assert.AreSame(first, Selected);
        }

        // 자동 내비게이션은 팝업 안의 버튼보다 가까운 뒤의 버튼을 고를 수 있다.
        [UnityTest]
        public IEnumerator AutomaticMovePicksBehind_GoesToPopupButtonThatWay()
        {
            PopupProbe popup = NewWithFirst<PopupProbe>(out GameObject right);
            GameObject left = NewButton(popup, "Left");
            Place(right, new Vector2(130f, 0f));
            Place(left, new Vector2(-130f, 0f));
            Place(_behind, new Vector2(60f, 30f));
            Stack.Open(popup);

            ExecuteEvents.Execute(right, new AxisEventData(_events) { moveDir = MoveDirection.Left }, ExecuteEvents.moveHandler);
            Assert.AreSame(_behind, Selected);
            yield return null;

            Assert.AreSame(left, Selected);
        }

        private static void Place(GameObject item, Vector2 position)
        {
            if (!item.TryGetComponent(out RectTransform rect))
            {
                rect = item.AddComponent<RectTransform>();
            }

            rect.sizeDelta = new Vector2(10f, 10f);
            rect.position = position;
        }

        [UnityTest]
        public IEnumerator Outside_ReturnsToLastSelectionInside()
        {
            PopupProbe popup = NewWithFirst<PopupProbe>(out GameObject first);
            GameObject second = NewButton(popup, "Second");
            Stack.Open(popup);
            yield return Select(second);

            yield return Select(_behind);

            Assert.AreSame(second, Selected);
        }

        [UnityTest]
        public IEnumerator LastSelectionUnusable_ReturnsToFirstSelected()
        {
            PopupProbe popup = NewWithFirst<PopupProbe>(out GameObject first);
            GameObject second = NewButton(popup, "Second");
            Stack.Open(popup);
            yield return Select(second);
            second.GetComponent<Button>().interactable = false;

            yield return Select(_behind);

            Assert.AreSame(first, Selected);
        }

        [UnityTest]
        public IEnumerator Reopened_StartsFromFirstSelected()
        {
            PopupProbe popup = NewWithFirst<PopupProbe>(out GameObject first);
            GameObject second = NewButton(popup, "Second");
            Stack.Open(popup);
            yield return Select(second);
            popup.Close();
            Stack.Open(popup);

            yield return Select(_behind);

            Assert.AreSame(first, Selected);
        }

        [UnityTest]
        public IEnumerator InputFieldInside_IsKept()
        {
            PopupProbe popup = NewWithFirst<PopupProbe>(out _);
            GameObject field = Create("Field");
            field.transform.SetParent(popup.transform);
            field.AddComponent<InputField>();
            Stack.Open(popup);

            yield return Select(field);
            yield return null;

            Assert.AreSame(field, Selected);
        }

        [UnityTest]
        public IEnumerator NoFirstSelected_OutsideIsLeftAlone()
        {
            Stack.Open(NewPopup<PopupProbe>());

            yield return Select(_behind);

            Assert.AreSame(_behind, Selected);
        }

        [UnityTest]
        public IEnumerator NothingSelected_StaysNothing()
        {
            Stack.Open(NewWithFirst<PopupProbe>(out _));

            yield return Select(null);

            Assert.IsNull(Selected);
        }

        [UnityTest]
        public IEnumerator NavigationOff_NotTouchedUntilItReturns()
        {
            PopupProbe popup = NewWithFirst<PopupProbe>(out GameObject first);
            Stack.Open(popup);
            InputBlocker blocker = Create("Blocker").AddComponent<InputBlocker>();
            System.IDisposable block = blocker.Block("시험");

            yield return Select(_behind);
            Assert.AreSame(_behind, Selected);
            block.Dispose();
            yield return null;

            Assert.AreSame(first, Selected);
        }

        [UnityTest]
        public IEnumerator ClosingTop_IsNotTouched()
        {
            AnimatedPopup popup = NewWithFirst<AnimatedPopup>(out _);
            Stack.Open(popup);
            popup.Close();

            yield return Select(_behind);

            Assert.AreSame(_behind, Selected);
        }

        [UnityTest]
        public IEnumerator PopupOnTop_KeepsSelection_ThenBelowTakesOver()
        {
            PopupProbe lower = NewWithFirst<PopupProbe>(out _, "Lower");
            GameObject second = NewButton(lower, "Second");
            PopupProbe upper = NewWithFirst<PopupProbe>(out GameObject upperFirst, "Upper");
            Stack.Open(lower);
            yield return Select(second);
            Stack.Open(upper);
            yield return null;
            Assert.AreSame(upperFirst, Selected);

            upper.Close();
            Assert.AreSame(second, Selected);
            yield return Select(_behind);

            Assert.AreSame(second, Selected);
        }

        [UnityTest]
        public IEnumerator PopupOfOtherStack_IsNotFought()
        {
            PopupStack other = Create("OtherStack").AddComponent<PopupStack>();
            PopupProbe mine = NewWithFirst<PopupProbe>(out _, "Mine");
            PopupProbe theirs = NewWithFirst<PopupProbe>(out GameObject theirsFirst, "Theirs");
            theirs.transform.SetParent(other.transform);
            Stack.Open(mine);
            other.Open(theirs);

            yield return null;
            yield return null;

            Assert.AreSame(theirsFirst, Selected);
        }

        private PopupProbe OpenBuyAndClose(out Button buy, out GameObject close, bool isBuyEnabled = true)
        {
            PopupProbe popup = NewWithFirst<PopupProbe>(out GameObject first);
            close = NewButton(popup, "Close");
            buy = first.GetComponent<Button>();
            buy.interactable = isBuyEnabled;
            Stack.Open(popup);
            return popup;
        }

        [UnityTest]
        public IEnumerator FirstSelectedDisabled_OutsideGoesToAnotherButton()
        {
            OpenBuyAndClose(out Button buy, out GameObject close);
            buy.interactable = false;

            yield return Select(_behind);

            Assert.AreSame(close, Selected);
        }

        [UnityTest]
        public IEnumerator FirstSelectedDisabledWhileSelected_MovesToAnotherButton()
        {
            OpenBuyAndClose(out Button buy, out GameObject close);
            yield return null;

            buy.interactable = false;
            yield return null;

            Assert.AreSame(close, Selected);
        }

        [UnityTest]
        public IEnumerator OpenedWithFirstSelectedDisabled_SelectsAnotherButton()
        {
            OpenBuyAndClose(out _, out GameObject close, isBuyEnabled: false);

            yield return null;

            Assert.AreSame(close, Selected);
        }

        [UnityTest]
        public IEnumerator NoUsableButton_ClearsSelection_AndReturnsWhenFirstIsUsable()
        {
            OpenBuyAndClose(out Button buy, out GameObject close);
            buy.interactable = false;
            close.GetComponent<Button>().interactable = false;

            yield return Select(_behind);
            Assert.IsNull(Selected);
            TestDelegate frame = Stack.LateUpdate;
            frame();
            Assert.That(frame, Is.Not.AllocatingGCMemory());

            buy.interactable = true;
            yield return null;
            Assert.AreSame(buy.gameObject, Selected);
        }

        [UnityTest]
        public IEnumerator Dropdown_OpenMoveChoose_StaysInside()
        {
            Stack.gameObject.AddComponent<Canvas>();
            PopupProbe popup = NewPopup<PopupProbe>();
            GameObject item = DefaultControls.CreateDropdown(new DefaultControls.Resources());
            item.transform.SetParent(popup.transform, false);
            popup._firstSelected = item;
            Dropdown dropdown = item.GetComponent<Dropdown>();
            Stack.Open(popup);
            yield return null;

            ExecuteEvents.Execute(item, new BaseEventData(_events), ExecuteEvents.submitHandler);
            yield return null;
            yield return null;
            GameObject option = Selected;
            Assert.AreNotSame(item, option);
            Assert.IsTrue(option.GetComponent<Toggle>() != null && option.transform.IsChildOf(item.transform));

            ExecuteEvents.Execute(option, new AxisEventData(_events) { moveDir = MoveDirection.Down }, ExecuteEvents.moveHandler);
            yield return null;
            GameObject next = Selected;
            Assert.AreNotSame(option, next);
            Assert.IsTrue(next.transform.IsChildOf(item.transform));

            ExecuteEvents.Execute(next, new BaseEventData(_events), ExecuteEvents.submitHandler);
            yield return new WaitForSecondsRealtime(0.4f);

            Assert.AreEqual(1, dropdown.value);
            Assert.AreSame(item, Selected);
        }

        [UnityTest]
        public IEnumerator LateUpdate_WithFirstSelected_AllocatesNothing()
        {
            Stack.Open(NewWithFirst<PopupProbe>(out _));
            yield return null;
            TestDelegate frame = Stack.LateUpdate;
            frame();

            Assert.That(frame, Is.Not.AllocatingGCMemory());
        }
    }
}
