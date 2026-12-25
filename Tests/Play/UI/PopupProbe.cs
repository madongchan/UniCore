using System;

namespace UniCore.UI
{
    internal sealed class PopupProbe : Popup
    {
        public int OpenedCount;
        public int ClosedCount;
        public Action WhenOpened;
        public Action WhenClosed;

        protected override void OnOpened()
        {
            OpenedCount++;
            WhenOpened?.Invoke();
        }

        protected override void OnClosed()
        {
            ClosedCount++;
            WhenClosed?.Invoke();
        }
    }
}
