using System;

namespace UniCore.Ads
{
    /// <summary>모바일에서 씁니다. 광고 SDK 없이 시험할 때 쓰는 가짜 광고. 정해 둔 결과를 바로 돌려줍니다.</summary>
    public sealed class FakeRewardedAd : IRewardedAd
    {
        private readonly AdOutcome _outcome;

        public FakeRewardedAd(AdOutcome outcome = AdOutcome.Rewarded)
        {
            if (outcome != AdOutcome.Rewarded && outcome != AdOutcome.Closed && outcome != AdOutcome.Failed)
            {
                throw new ArgumentOutOfRangeException(nameof(outcome));
            }

            _outcome = outcome;
        }

        /// <summary>false로 두면 광고가 아직 준비 안 된 상황을 시험할 수 있습니다.</summary>
        public bool IsReady { get; set; } = true;

        public bool IsShowing { get; private set; }

        public void Load()
        {
            IsReady = true;
        }

        public bool TryShow(Action<AdOutcome> onSettled)
        {
            if (!IsReady || IsShowing)
            {
                return false;
            }

            IsShowing = true;
            var settlement = new RewardedAdSettlement();
            settlement.Settled += outcome =>
            {
                // 콜백 안에서 다시 보여 줄 수 있게 먼저 끝냅니다.
                IsShowing = false;
                onSettled?.Invoke(outcome);
            };

            if (_outcome == AdOutcome.Failed)
            {
                settlement.OnFailed();
                return true;
            }

            if (_outcome == AdOutcome.Rewarded)
            {
                settlement.OnRewardEarned();
            }

            settlement.OnClosed(0);
            settlement.Tick(double.MaxValue);
            return true;
        }
    }
}
