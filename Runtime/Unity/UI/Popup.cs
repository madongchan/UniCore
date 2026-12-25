using System;
using UnityEngine;

namespace UniCore.UI
{
    /// <summary>PopupStack으로 열고 닫는 팝업. 밖에서 끄거나 없애면 스택에서 빠집니다.</summary>
    [AddComponentMenu("UniCore/UI/Popup")]
    public class Popup : MonoBehaviour
    {
        [SerializeField] internal bool _canCloseByBack = true;

        internal PopupStack Stack;
        internal bool IsLeaving;

        public bool IsOpen => Stack != null;

        /// <summary>뒤로 가기로 닫을 수 있는지.</summary>
        public bool CanCloseByBack => _canCloseByBack;

        public event Action<Popup> Opened;
        public event Action<Popup> Closed;

        protected virtual void OnOpened()
        {
        }

        protected virtual void OnClosed()
        {
        }

        /// <summary>자기가 열린 스택을 통해 닫습니다. 열려 있지 않으면 아무 일도 없습니다.</summary>
        public void Close()
        {
            if (Stack != null)
            {
                Stack.Close(this);
            }
        }

        /// <summary>재정의하면 base.OnDisable()을 꼭 부르세요.</summary>
        protected virtual void OnDisable()
        {
            if (Stack != null)
            {
                Stack.Release(this);
            }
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
