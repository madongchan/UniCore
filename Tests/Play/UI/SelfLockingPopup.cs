using System.Threading;
using UnityEngine;

namespace UniCore.UI
{
    // 애니메이션 코드가 스스로 CanvasGroup을 잠가도 다시 연 팝업은 눌려야 합니다.
    internal sealed class SelfLockingPopup : Popup
    {
        public readonly AwaitableCompletionSource Animation = new AwaitableCompletionSource();

        protected override Awaitable PlayCloseAsync(CancellationToken cancel)
        {
            GetComponent<CanvasGroup>().interactable = false;
            Animation.Reset();
            return Animation.Awaitable;
        }
    }
}
