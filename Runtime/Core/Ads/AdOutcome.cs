namespace UniCore.Ads
{
    /// <summary>보상형 광고 한 번의 결과.</summary>
    public enum AdOutcome
    {
        /// <summary>아직 정해지지 않았습니다.</summary>
        Pending,

        /// <summary>보상을 줘야 합니다.</summary>
        Rewarded,

        /// <summary>보상 없이 닫았습니다.</summary>
        Closed,

        /// <summary>광고를 보여 주지 못했습니다.</summary>
        Failed
    }
}
