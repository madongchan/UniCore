using System;
using System.Collections.Generic;
using System.Runtime.ExceptionServices;

namespace UniCore.Save
{
    /// <summary>구독자 하나가 예외를 던져도 나머지를 모두 부른 뒤, 난 예외를 다시 던집니다.</summary>
    internal static class ListenerCalls
    {
        public static void Invoke<TListener>(TListener listeners, Action<TListener> invoke) where TListener : Delegate
        {
            if (listeners == null)
            {
                return;
            }

            List<Exception> errors = null;
            foreach (Delegate listener in listeners.GetInvocationList())
            {
                try
                {
                    invoke((TListener)listener);
                }
                catch (Exception exception)
                {
                    (errors ?? (errors = new List<Exception>())).Add(exception);
                }
            }

            if (errors == null)
            {
                return;
            }

            if (errors.Count == 1)
            {
                ExceptionDispatchInfo.Capture(errors[0]).Throw();
            }

            throw new AggregateException(errors);
        }
    }
}
