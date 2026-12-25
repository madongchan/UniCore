using System.Threading;
using UnityEngine;

namespace UniCore.UI
{
    internal sealed class FramePopup : Popup
    {
        protected override async Awaitable PlayCloseAsync(CancellationToken cancel)
        {
            await Awaitable.NextFrameAsync(cancel);
            await Awaitable.NextFrameAsync(cancel);
        }
    }
}
