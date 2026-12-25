using System;
using System.Threading;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace UniCore.UI
{
    /// <summary>PopupStack으로 열고 닫는 팝업. 밖에서 끄거나 없애면 스택에서 빠집니다.</summary>
    [AddComponentMenu("UniCore/UI/Popup")]
    public class Popup : MonoBehaviour
    {
        [Tooltip("켜 두면 PopupStack.HandleBack으로 닫힙니다.")]
        [SerializeField] internal bool _canCloseByBack = true;

        [Tooltip("게임패드와 키보드용. 열릴 때 선택할 것을 넣으면, 맨 위에 있는 동안 선택이 팝업을 벗어나지 않고 닫힐 때 열기 전의 선택으로 돌아갑니다. 비우면 선택을 건드리지 않습니다.")]
        [SerializeField] internal GameObject _firstSelected;

        internal PopupStack Stack;
        internal bool IsLeaving;
        internal int OpenId;
        internal CancellationTokenSource Closing;

        private AwaitableCompletionSource<bool> _result;
        private bool _isConfirmed;
        private CanvasGroup _lockedGroup;
        private bool _wasInteractable;

        private GameObject _previousSelected;
        private GameObject _lastSelected;
        private bool _isCleared;

        /// <summary>스택에 열려 있는지. 부모가 숨겨져 안 보여도 true입니다.</summary>
        public bool IsOpen => Stack != null;

        /// <summary>닫기 애니메이션 중인지. 끝날 때까지 IsOpen도 true입니다.</summary>
        public bool IsClosing => Closing != null;

        /// <summary>뒤로 가기로 닫을 수 있는지.</summary>
        public bool CanCloseByBack => _canCloseByBack;

        /// <summary>열린 뒤에 옵니다. 처리기 안에서 다시 닫을 수 있으므로 지금 상태는 스택의 Count로 확인하세요.</summary>
        public event Action<Popup> Opened;

        /// <summary>닫힌 뒤에 옵니다. 처리기 안에서 다시 열 수 있으므로 지금 상태는 스택의 Count로 확인하세요.</summary>
        public event Action<Popup> Closed;

        /// <summary>열릴 때 불립니다.</summary>
        protected virtual void OnOpened()
        {
        }

        /// <summary>닫힐 때 불립니다.</summary>
        protected virtual void OnClosed()
        {
        }

        /// <summary>열린 스택을 통해 닫습니다. 스택에 없으면 게임 오브젝트만 끕니다.</summary>
        public void Close()
        {
            if (Stack != null)
            {
                Stack.Close(this);
            }
            else if (!IsLeaving && this != null)
            {
                gameObject.SetActive(false);
            }
        }

        /// <summary>
        /// 확인으로 닫습니다. PopupStack.OpenForResultAsync가 true를 받습니다.
        /// Close, 뒤로 가기, CloseAll, 끄기와 없애기는 false입니다.
        /// </summary>
        public void Confirm()
        {
            if (Stack != null && !IsClosing)
            {
                _isConfirmed = true;
            }

            Close();
        }

        /// <summary>
        /// 닫기 애니메이션을 재생합니다. 끝날 때까지 팝업은 켜진 채 스택에 남습니다. null이면 바로 닫습니다.
        /// 그동안 CanvasGroup의 interactable을 꺼서(없으면 붙입니다) 버튼이 눌리지 않고, 닫히면 원래 값으로 돌립니다.
        /// cancel은 닫기가 끝날 때 취소됩니다. 애니메이션이 끝난 직후에도, 기다리지 않고 닫힐 때도 그렇습니다.
        /// 예외를 던지면 로그를 남기고 닫습니다.
        /// 시간이 멈춰도 닫히게 Time.unscaledDeltaTime을 쓰세요.
        /// </summary>
        protected virtual Awaitable PlayCloseAsync(CancellationToken cancel)
        {
            return null;
        }

        /// <summary>재정의하면 base.OnDisable()을 꼭 부르세요.</summary>
        protected virtual void OnDisable()
        {
            // 부모가 숨겨졌거나 컴포넌트만 꺼진 경우에는 열린 채로 둡니다.
            if (Stack != null && !gameObject.activeSelf)
            {
                Stack.Release(this);
            }
        }

        // 하위 클래스가 OnDisable을 덮어도 없어진 팝업이 스택에 남지 않게 합니다.
        private void OnDestroy()
        {
            // 먼저 없어진 스택에 남은 팝업도 기다리는 쪽에 알려야 해서 Unity의 null 비교를 쓰지 않습니다.
            if (!(Stack is null))
            {
                Stack.Release(this);
            }
        }

        internal Awaitable StartCloseAnimation(CancellationToken cancel)
        {
            // 애니메이션 코드가 바꾸기 전의 값을 기억합니다.
            _wasInteractable = !TryGetComponent(out CanvasGroup group) || group.interactable;
            Awaitable animation = null;
            Listeners.Call(() => animation = PlayCloseAsync(cancel), this);
            return animation;
        }

        // Selectable만 막고 덮개 노릇(blocksRaycasts)은 둬서, 클릭이 뒤의 화면으로 새지 않게 합니다.
        internal void LockInput()
        {
            if (!TryGetComponent(out _lockedGroup))
            {
                _lockedGroup = gameObject.AddComponent<CanvasGroup>();
            }

            _lockedGroup.interactable = false;
        }

        internal void StopClosing()
        {
            CancellationTokenSource closing = Closing;
            if (closing == null)
            {
                return;
            }

            Closing = null;
            if (_lockedGroup != null)
            {
                _lockedGroup.interactable = _wasInteractable;
                _lockedGroup = null;
            }

            Listeners.Call(closing.Cancel, this);
            closing.Dispose();
        }

        internal void Await(AwaitableCompletionSource<bool> result)
        {
            if (_result != null)
            {
                throw new InvalidOperationException($"'{name}'의 결과는 이미 다른 곳에서 기다리고 있습니다.");
            }

            _result = result;
        }

        // 선택 규칙: 맨 위에 놓일 때 직전 선택을 기억합니다. 스택에서 자리를 뜰 때는
        // 이 팝업 안을 기억하던 팝업에게 내 기억을 넘겨, 되돌아갈 길이 끊기지 않게 합니다.
        internal void TakeSelection()
        {
            EventSystem events = EventSystem.current;
            if (events == null)
            {
                return;
            }

            GameObject current = events.currentSelectedGameObject;
            if (Owns(current))
            {
                return;
            }

            _previousSelected = current;
            if (_firstSelected != null && !events.alreadySelecting)
            {
                events.SetSelectedGameObject(_firstSelected);
            }
        }

        internal void InheritSelection(Popup leaving)
        {
            if (leaving.Owns(_previousSelected))
            {
                _previousSelected = leaving._previousSelected;
            }
        }

        // 맨 위에 있는 동안 매 프레임 부릅니다. 방향 이동은 덮개를 지나 뒤의 버튼으로 갈 수 있어 되돌립니다.
        internal void KeepSelection()
        {
            if (_firstSelected == null || !gameObject.activeInHierarchy)
            {
                return;
            }

            EventSystem events = EventSystem.current;
            // 방향 이동을 꺼 둔 동안(InputBlocker, ScreenTransition)에는 선택을 건드리지 않습니다.
            if (events == null || events.alreadySelecting || !events.sendNavigationEvents)
            {
                return;
            }

            GameObject current = events.currentSelectedGameObject;
            bool isInside = Owns(current);
            if (current == null)
            {
                // 빈 곳을 눌러 비운 선택은 그대로 둡니다.
                if (!HasLostSelection())
                {
                    return;
                }
            }
            else if (isInside && CanSelect(current))
            {
                _lastSelected = current;
                _isCleared = false;
                return;
            }
            else if (!isInside && IsInOtherStack(current))
            {
                return;
            }

            GameObject target = null;
            if (current != null && !isInside)
            {
                // 열린 뒤 한 프레임이 지나기 전에 움직였으면 First Selected에서 출발한 것입니다.
                GameObject from = Owns(_lastSelected) && CanSelect(_lastSelected) ? _lastSelected : _firstSelected;
                target = StepInside(from, current);
            }

            if (!CanSelect(target))
            {
                target = CanSelect(_firstSelected) ? _firstSelected : FindUsable();
            }

            // 고를 것이 없으면 비웁니다. 뒤의 버튼이 Submit으로 눌리지 않아야 합니다.
            _isCleared = target == null;
            _lastSelected = target;
            events.SetSelectedGameObject(target);
        }

        // uGUI는 선택된 버튼이 꺼지면 선택을 비웁니다. 고를 것이 없어 직접 비운 뒤에는 First Selected를 기다립니다.
        private bool HasLostSelection()
        {
            return _isCleared
                ? CanSelect(_firstSelected)
                : !ReferenceEquals(_lastSelected, null) && !CanSelect(_lastSelected);
        }

        // 배열을 할당하므로 선택을 바꿔야 할 때만 부릅니다.
        private GameObject FindUsable()
        {
            foreach (Selectable item in GetComponentsInChildren<Selectable>())
            {
                if (item.IsInteractable() && item.navigation.mode != Navigation.Mode.None)
                {
                    return item.gameObject;
                }
            }

            return null;
        }

        // Unity의 자동 내비게이션은 팝업 뒤의 버튼을 더 가깝다고 고를 수 있어, 같은 방향의 팝업 안 버튼을 대신 고릅니다.
        // 방향 이동이 아니었거나 그 방향에 없으면 from입니다. 선택이 밖으로 갔을 때만 부릅니다.
        private GameObject StepInside(GameObject from, GameObject to)
        {
            if (from == null || !from.TryGetComponent(out Selectable start) || !TryGetMove(start, to, out Vector3 direction))
            {
                return from;
            }

            GameObject best = from;
            float bestScore = 0f;
            foreach (Selectable item in GetComponentsInChildren<Selectable>())
            {
                Vector3 toward = Center(item) - Center(start);
                float dot = Vector3.Dot(direction, toward);
                if (dot <= 0f || !item.IsInteractable() || item.navigation.mode == Navigation.Mode.None)
                {
                    continue;
                }

                // Unity의 자동 내비게이션처럼 방향이 맞고 가까울수록 높습니다.
                float score = dot / toward.sqrMagnitude;
                if (score > bestScore)
                {
                    best = item.gameObject;
                    bestScore = score;
                }
            }

            return best;
        }

        private static bool TryGetMove(Selectable start, GameObject to, out Vector3 direction)
        {
            direction = default;
            if (!to.TryGetComponent(out Selectable target))
            {
                return false;
            }

            if (start.FindSelectableOnLeft() == target)
            {
                direction = Vector3.left;
            }
            else if (start.FindSelectableOnRight() == target)
            {
                direction = Vector3.right;
            }
            else if (start.FindSelectableOnUp() == target)
            {
                direction = Vector3.up;
            }
            else if (start.FindSelectableOnDown() == target)
            {
                direction = Vector3.down;
            }
            else
            {
                return false;
            }

            direction = start.transform.rotation * direction;
            return true;
        }

        private static Vector3 Center(Selectable item)
        {
            return item.transform is RectTransform rect ? rect.TransformPoint(rect.rect.center) : item.transform.position;
        }

        // 다른 스택의 팝업이 위에 열린 것일 수 있어, 서로 선택을 빼앗지 않게 합니다.
        private bool IsInOtherStack(GameObject item)
        {
            Popup popup = item.GetComponentInParent<Popup>();
            return popup != null && popup.IsOpen && popup.Stack != Stack;
        }

        private static bool CanSelect(GameObject item)
        {
            return item != null && item.activeInHierarchy
                && (!item.TryGetComponent(out Selectable selectable) || selectable.IsInteractable());
        }

        // 닫힌 뒤에 부릅니다. top은 남은 맨 위 팝업이며 없으면 null입니다.
        internal void ReturnSelection(Popup top)
        {
            GameObject target = _previousSelected;
            _previousSelected = null;
            GameObject topFirst = top != null ? top._firstSelected : null;
            EventSystem events = EventSystem.current;
            if ((_firstSelected == null && topFirst == null) || events == null || events.alreadySelecting)
            {
                return;
            }

            // 게임이 선택을 팝업 밖으로 옮겼으면 그대로 둡니다.
            GameObject current = events.currentSelectedGameObject;
            if (current != null && !Owns(current))
            {
                return;
            }

            if (_firstSelected == null || target == null || !target.activeInHierarchy)
            {
                target = null;
            }

            // 남은 팝업 뒤에는 선택을 두지 않습니다.
            if (topFirst != null && !top.Owns(target))
            {
                target = topFirst;
            }

            events.SetSelectedGameObject(target);
        }

        // 없어진 팝업도 물어볼 수 있습니다.
        private bool Owns(GameObject item)
        {
            return item != null && (item == _firstSelected || (this != null && item.transform.IsChildOf(transform)));
        }

        internal void RaiseOpened()
        {
            // 다시 열면 First Selected에서 시작합니다.
            _lastSelected = _firstSelected;
            _isCleared = false;
            Listeners.Call(OnOpened, this);
            Listeners.Raise(Opened, this);
        }

        // 알림 처리기가 다시 열 수 있으므로 답할 것을 먼저 떼어 둡니다.
        internal void RaiseClosed(Action<Popup> stackListeners)
        {
            AwaitableCompletionSource<bool> result = _result;
            bool isConfirmed = _isConfirmed;
            _result = null;
            _isConfirmed = false;

            Listeners.Call(OnClosed, this);
            Listeners.Raise(Closed, this);
            Listeners.Raise(stackListeners, this);
            result?.SetResult(isConfirmed);
        }
    }
}
