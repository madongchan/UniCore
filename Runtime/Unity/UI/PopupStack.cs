using System;
using System.Collections.Generic;
using UnityEngine;

namespace UniCore.UI
{
    /// <summary>열린 팝업을 순서대로 관리합니다. 입력은 읽지 않으므로 뒤로 가기에서 HandleBack을 부르세요.</summary>
    [AddComponentMenu("UniCore/UI/Popup Stack")]
    public sealed class PopupStack : MonoBehaviour
    {
        private readonly List<Popup> _popups = new List<Popup>();

        /// <summary>열려 있는 팝업 수.</summary>
        public int Count => _popups.Count;

        /// <summary>맨 위 팝업. 없으면 null.</summary>
        public Popup Top => _popups.Count > 0 ? _popups[_popups.Count - 1] : null;

        /// <summary>팝업이 열린 뒤에 옵니다. 지금 상태는 Count로 확인하세요.</summary>
        public event Action<Popup> Opened;

        /// <summary>팝업이 닫힌 뒤에 옵니다. 지금 상태는 Count로 확인하세요.</summary>
        public event Action<Popup> Closed;

        // 부모가 숨겨진 동안 꺼지거나 없어진 팝업은 Unity 알림이 없을 수 있어 확인합니다.
        internal void LateUpdate()
        {
            for (int i = _popups.Count - 1; i >= 0; i--)
            {
                // 닫힘 알림 처리기가 목록을 바꿀 수 있습니다.
                if (i < _popups.Count && (_popups[i] == null || !_popups[i].gameObject.activeSelf))
                {
                    Release(_popups[i]);
                }
            }
        }

        /// <summary>씬에 있는 팝업을 켜고 맨 위로 올립니다.</summary>
        public void Open(Popup popup)
        {
            if (popup == null)
            {
                throw new ArgumentNullException(nameof(popup));
            }

            if (!popup.gameObject.scene.IsValid())
            {
                throw new ArgumentException($"'{popup.name}'은(는) 씬에 없는 프리팹입니다.", nameof(popup));
            }

            LateUpdate();
            // 부모가 숨겨진 동안 꺼진 팝업은 다른 스택에 아직 남아 있을 수 있습니다.
            if (popup.Stack != null && popup.Stack != this)
            {
                popup.Stack.LateUpdate();
            }

            if (popup.Stack == this)
            {
                _popups.Remove(popup);
                HandOverSelection(popup);
                _popups.Add(popup);
                popup.transform.SetAsLastSibling();
                popup.TakeSelection();
                return;
            }

            if (popup.Stack != null)
            {
                throw new InvalidOperationException($"'{popup.name}'은(는) 다른 스택에 열려 있습니다.");
            }

            if (popup.IsLeaving)
            {
                throw new InvalidOperationException($"'{popup.name}'은(는) 밖에서 꺼지는 중이라 지금은 열 수 없습니다.");
            }

            popup.enabled = true;
            popup.gameObject.SetActive(true);

            // Awake나 OnEnable 안에서 이미 열었을 수 있습니다.
            if (popup.Stack == this)
            {
                return;
            }

            if (popup.Stack != null)
            {
                throw new InvalidOperationException($"'{popup.name}'은(는) 켜지는 중에 다른 스택에 열렸습니다.");
            }

            if (!popup.gameObject.activeSelf)
            {
                throw new InvalidOperationException($"'{popup.name}'이(가) 켜지자마자 스스로 꺼졌습니다. Awake, OnEnable의 SetActive(false)나 Close를 확인하세요.");
            }

            if (!popup.gameObject.activeInHierarchy)
            {
                popup.gameObject.SetActive(false);
                throw new InvalidOperationException($"'{popup.name}'을(를) 켤 수 없습니다. 부모가 꺼져 있는지 확인하세요.");
            }

            popup.transform.SetAsLastSibling();
            popup.Stack = this;
            popup.OpenId++;
            _popups.Add(popup);
            popup.TakeSelection();
            popup.RaiseOpened();
            Opened?.Invoke(popup);
        }

        /// <summary>어느 위치에 있든 닫습니다. 이 스택에 없으면 false.</summary>
        public bool Close(Popup popup)
        {
            if (popup == null || popup.Stack != this)
            {
                return false;
            }

            popup.Stack = null;
            _popups.Remove(popup);
            HandOverSelection(popup);
            popup.gameObject.SetActive(false);
            popup.ReturnSelection(Top);
            RaiseClosed(popup);
            return true;
        }

        /// <summary>맨 위 팝업을 닫습니다. 없으면 false.</summary>
        public bool CloseTop()
        {
            LateUpdate();
            return Close(Top);
        }

        /// <summary>부를 때 열려 있던 팝업을 위에서부터 한 번씩 닫습니다. 닫는 중에 새로 열거나 다시 연 팝업은 남습니다.</summary>
        public void CloseAll()
        {
            Popup[] popups = _popups.ToArray();
            var openIds = new int[popups.Length];
            for (int i = 0; i < popups.Length; i++)
            {
                openIds[i] = popups[i].OpenId;
            }

            for (int i = popups.Length - 1; i >= 0; i--)
            {
                if (popups[i].OpenId == openIds[i])
                {
                    Close(popups[i]);
                }
            }
        }

        /// <summary>
        /// 뒤로 가기를 썼으면 true. 맨 위 팝업이 닫기를 거절해도 true입니다.
        /// 열린 팝업이 없거나 맨 위 팝업이 숨겨져 있으면 false.
        /// </summary>
        public bool HandleBack()
        {
            LateUpdate();
            Popup top = Top;
            if (top == null || !top.gameObject.activeInHierarchy)
            {
                return false;
            }

            if (top.CanCloseByBack)
            {
                Close(top);
            }

            return true;
        }

        // 밖에서 꺼지거나 없어지는 중이라 SetActive를 부르지 않습니다.
        internal void Release(Popup popup)
        {
            popup.Stack = null;
            _popups.Remove(popup);
            HandOverSelection(popup);
            popup.IsLeaving = true;
            try
            {
                popup.ReturnSelection(Top);
                RaiseClosed(popup);
            }
            finally
            {
                popup.IsLeaving = false;
            }
        }

        private void HandOverSelection(Popup leaving)
        {
            for (int i = 0; i < _popups.Count; i++)
            {
                _popups[i].InheritSelection(leaving);
            }
        }

        private void RaiseClosed(Popup popup)
        {
            popup.RaiseClosed();
            Closed?.Invoke(popup);
        }
    }
}
