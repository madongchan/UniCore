using System;

namespace UniCore.UI
{
    internal sealed class PopupProbe : Popup
    {
        public int OpenedCount;
        public int ClosedCount;
        public Action WhenOpened;
        public Action WhenClosed;

        public static Action<PopupProbe> WhenAwake;

        private void Awake()
        {
            WhenAwake?.Invoke(this);
        }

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
