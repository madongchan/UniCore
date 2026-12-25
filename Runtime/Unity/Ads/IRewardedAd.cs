using System;

namespace UniCore.Ads
{
    /// <summary>모바일에서 씁니다. 게임이 광고 SDK를 몰라도 되게 하는 보상형 광고.</summary>
    public interface IRewardedAd
    {
        bool IsReady { get; }
        bool IsShowing { get; }
        void Load();

        /// <summary>준비가 안 됐거나 이미 보여 주는 중이면 false이며 콜백은 불리지 않습니다.</summary>
        bool TryShow(Action<AdOutcome> onSettled);
    }
}
