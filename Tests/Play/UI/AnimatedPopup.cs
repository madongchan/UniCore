using System.Threading;
using UnityEngine;

namespace UniCore.UI
{
    // 닫기 애니메이션이 끝나는 때를 시험이 정합니다.
    internal sealed class AnimatedPopup : Popup
    {
        public readonly AwaitableCompletionSource Animation = new AwaitableCompletionSource();
        public CancellationToken Token;
        public int PlayCount;
        public int ClosedCount;

        protected override Awaitable PlayCloseAsync(CancellationToken cancel)
        {
            Token = cancel;
            PlayCount++;
            Animation.Reset();
            return Animation.Awaitable;
        }

        protected override void OnClosed()
        {
            ClosedCount++;
        }
    }
}
