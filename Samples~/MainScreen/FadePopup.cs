using System.Threading;
using UniCore.UI;
using UnityEngine;

namespace UniCore.Samples
{
    /// <summary>흐려지며 닫히는 팝업.</summary>
    [RequireComponent(typeof(CanvasGroup))]
    public sealed class FadePopup : Popup
    {
        private const float FadeSeconds = 0.15f;

        protected override void OnOpened() => GetComponent<CanvasGroup>().alpha = 1f;

        protected override async Awaitable PlayCloseAsync(CancellationToken cancel)
        {
            var group = GetComponent<CanvasGroup>();
            while (group.alpha > 0f)
            {
                await Awaitable.NextFrameAsync(cancel);
                group.alpha -= Time.unscaledDeltaTime / FadeSeconds;
            }
        }
    }
}
