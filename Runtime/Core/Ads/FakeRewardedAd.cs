using System;

namespace UniCore.Ads
{
    /// <summary>모바일에서 씁니다. 광고 SDK 없이 시험할 때 쓰는 가짜 광고. 정해 둔 결과를 바로 돌려줍니다.</summary>
    public sealed class FakeRewardedAd : IRewardedAd
    {
        private readonly AdOutcome _outcome;

        /// <summary>돌려줄 결과를 정합니다. Pending은 안 됩니다.</summary>
        public FakeRewardedAd(AdOutcome outcome = AdOutcome.Rewarded)
        {
            if (outcome != AdOutcome.Rewarded && outcome != AdOutcome.Closed && outcome != AdOutcome.Failed)
            {
                throw new ArgumentOutOfRangeException(nameof(outcome), "Rewarded, Closed, Failed 가운데 하나를 넣으세요.");
            }

            _outcome = outcome;
        }

        /// <summary>false로 두면 광고가 아직 준비 안 된 상황을 시험할 수 있습니다.</summary>
        public bool IsReady { get; set; } = true;

        /// <summary>콜백을 부르기 전까지만 true입니다.</summary>
        public bool IsShowing { get; private set; }

        /// <summary>IsReady를 true로 둡니다.</summary>
        public void Load()
        {
            IsReady = true;
        }

        /// <summary>준비됐으면 TryShow가 돌아오기 전에 콜백을 부릅니다. 실제 광고는 나중에 부릅니다.</summary>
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
            settlement.Tick(double.MaxValue);
            return true;
        }
    }
}
