using System;
using System.Threading;
using UnityEngine;

namespace UniCore.UI
{
    internal sealed class BackgroundThrowPopup : Popup
    {
        protected override async Awaitable PlayCloseAsync(CancellationToken cancel)
        {
            await Awaitable.BackgroundThreadAsync();
            throw new InvalidOperationException("boom");
        }
    }
}
