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

        public int Count => _popups.Count;
        public Popup Top => _popups.Count > 0 ? _popups[_popups.Count - 1] : null;

        public event Action<Popup> Opened;
        public event Action<Popup> Closed;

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

            if (popup.Stack == this)
            {
                _popups.Remove(popup);
                _popups.Add(popup);
                popup.transform.SetAsLastSibling();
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

            if (!popup.isActiveAndEnabled)
            {
                popup.gameObject.SetActive(false);
                throw new InvalidOperationException($"'{popup.name}'을(를) 켤 수 없습니다. 부모가 꺼져 있는지 확인하세요.");
            }

            popup.transform.SetAsLastSibling();
            popup.Stack = this;
            _popups.Add(popup);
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
            popup.gameObject.SetActive(false);
            RaiseClosed(popup);
            return true;
        }

        public bool CloseTop()
        {
            return Close(Top);
        }

        /// <summary>지금 열려 있는 팝업을 위에서부터 닫습니다. 닫는 중에 새로 연 팝업은 남습니다.</summary>
        public void CloseAll()
        {
            Popup[] popups = _popups.ToArray();
            for (int i = popups.Length - 1; i >= 0; i--)
            {
                Close(popups[i]);
            }
        }

        /// <summary>뒤로 가기를 썼으면 true. 맨 위 팝업이 닫기를 거절해도 true입니다.</summary>
        public bool HandleBack()
        {
            Popup top = Top;
            if (top == null)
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
            popup.IsLeaving = true;
            try
            {
                RaiseClosed(popup);
            }
            finally
            {
                popup.IsLeaving = false;
            }
        }

        private void RaiseClosed(Popup popup)
        {
            popup.RaiseClosed();
            Closed?.Invoke(popup);
        }
    }
}
