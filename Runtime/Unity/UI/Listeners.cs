using System;
using UnityEngine;

namespace UniCore.UI
{
    // 게임 코드가 던져도 라이브러리의 일과 다른 처리기는 이어지게 하고, 예외는 모두 남깁니다.
    internal static class Listeners
    {
        public static void Call(Action listener, UnityEngine.Object context)
        {
            try
            {
                listener();
            }
            catch (Exception exception)
            {
                Debug.LogException(exception, context);
            }
        }

        public static void Raise(Action<Popup> listeners, Popup popup)
        {
            if (listeners == null)
            {
                return;
            }

            foreach (Delegate listener in listeners.GetInvocationList())
            {
                try
                {
                    ((Action<Popup>)listener)(popup);
                }
                catch (Exception exception)
                {
                    Debug.LogException(exception, popup);
                }
            }
        }
    }
}
