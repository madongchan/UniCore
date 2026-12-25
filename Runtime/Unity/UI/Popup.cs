using System;
using UnityEngine;
using UnityEngine.EventSystems;

namespace UniCore.UI
{
    /// <summary>PopupStack으로 열고 닫는 팝업. 밖에서 끄거나 없애면 스택에서 빠집니다.</summary>
    [AddComponentMenu("UniCore/UI/Popup")]
    public class Popup : MonoBehaviour
    {
        [Tooltip("켜 두면 PopupStack.HandleBack으로 닫힙니다.")]
        [SerializeField] internal bool _canCloseByBack = true;

        [Tooltip("게임패드와 키보드용. 열릴 때 선택할 것을 넣으면, 닫힐 때 열기 전의 선택으로 돌아갑니다. 비우면 선택을 건드리지 않습니다.")]
        [SerializeField] internal GameObject _firstSelected;

        internal PopupStack Stack;
        internal bool IsLeaving;
        internal int OpenId;

        private GameObject _previousSelected;

        /// <summary>스택에 열려 있는지. 부모가 숨겨져 안 보여도 true입니다.</summary>
        public bool IsOpen => Stack != null;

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
            if (Stack != null)
            {
                Stack.Release(this);
            }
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
            OnOpened();
            Opened?.Invoke(this);
        }

        internal void RaiseClosed()
        {
            OnClosed();
            Closed?.Invoke(this);
        }
    }
}
