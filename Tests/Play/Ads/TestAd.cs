using System;

namespace UniCore.Ads
{
    internal sealed class TestAd : RewardedAdBehaviour
    {
        public bool IsLoaded = true;
        public Action WhenShown;

        public override bool IsReady => IsLoaded;

        public override void Load()
        {
            IsLoaded = true;
        }

        protected override void ShowAd()
        {
            WhenShown?.Invoke();
        }

        public void Earn() => NotifyRewardEarned();

        public void Close() => NotifyClosed();

        public void Fail() => NotifyFailed();
    }
}
