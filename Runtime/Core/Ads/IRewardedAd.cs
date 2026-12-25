using System;

namespace UniCore.Ads
{
    /// <summary>모바일에서 씁니다. 게임이 광고 SDK를 몰라도 되게 하는 보상형 광고.</summary>
    public interface IRewardedAd
    {
        /// <summary>지금 보여 줄 광고가 준비됐는지 알려 줍니다.</summary>
        bool IsReady { get; }

        /// <summary>광고를 보여 주는 중이라 결과가 아직인지 알려 줍니다.</summary>
        bool IsShowing { get; }

        /// <summary>다음에 보여 줄 광고를 불러옵니다.</summary>
        void Load();

        /// <summary>준비가 안 됐거나 이미 보여 주는 중이면 false이며 콜백은 불리지 않습니다.</summary>
        bool TryShow(Action<AdOutcome> onSettled);
    }
}
