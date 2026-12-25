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

        internal void SelectFirst()
        {
            EventSystem events = EventSystem.current;
            if (_firstSelected == null || events == null || events.alreadySelecting)
            {
                return;
            }

            GameObject current = events.currentSelectedGameObject;
            if (current != null && current.transform.IsChildOf(transform))
            {
                return;
            }

            // 다시 맨 위로 올릴 때는 처음 열기 전의 선택을 남깁니다.
            if (_previousSelected == null)
            {
                _previousSelected = current;
            }

            events.SetSelectedGameObject(_firstSelected);
        }

        internal void RestoreSelection()
        {
            GameObject previous = _previousSelected;
            _previousSelected = null;
            EventSystem events = EventSystem.current;
            if (_firstSelected == null || events == null || events.alreadySelecting)
            {
                return;
            }

            // 게임이 선택을 팝업 밖으로 옮겼으면 그대로 둡니다.
            GameObject current = events.currentSelectedGameObject;
            if (current != null && !current.transform.IsChildOf(transform))
            {
                return;
            }

            events.SetSelectedGameObject(previous != null && previous.activeInHierarchy ? previous : null);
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
