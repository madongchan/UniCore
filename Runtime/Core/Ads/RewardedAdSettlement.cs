using System;

namespace UniCore.Ads
{
    /// <summary>
    /// 광고 한 번 보여 줄 때의 결과를 딱 한 번 확정합니다. 보여 줄 때마다 새로 만드세요.
    /// 모바일에서 씁니다.
    /// 한 스레드(Unity 메인 스레드)에서만 사용하세요.
    /// </summary>
    public sealed class RewardedAdSettlement
    {
        private const double LateRewardSeconds = 1;

        private bool _rewardEarned;
        private bool _closed;
        private double _closeDeadline;

        /// <summary>정해진 결과. 정해지기 전에는 Pending입니다.</summary>
        public AdOutcome Outcome { get; private set; }

        /// <summary>
        /// 결과가 확정될 때 한 번만 불립니다. 처리기가 예외를 던지면 뒤에 붙인 처리기는 불리지 않고 다시 불리지도 않으니,
        /// 처리기를 하나만 두거나 그 안에서 보상 지급을 가장 먼저 하세요.
        /// </summary>
        public event Action<AdOutcome> Settled;

        /// <summary>광고 SDK가 보상 조건을 채웠다고 알릴 때 부릅니다.</summary>
        public void OnRewardEarned()
        {
            _rewardEarned = true;
            if (_closed)
            {
                Settle(AdOutcome.Rewarded);
            }
        }

        /// <summary>광고가 닫혔을 때 부릅니다. 보상이 아직이면 1초 더 기다립니다.</summary>
        public void OnClosed(double now)
        {
            if (_rewardEarned)
            {
                Settle(AdOutcome.Rewarded);
            }
            else if (!_closed)
            {
                _closed = true;
                _closeDeadline = now + LateRewardSeconds;
            }
        }

        /// <summary>광고 표시가 실패했을 때 부릅니다.</summary>
        public void OnFailed()
        {
            // 보상 알림까지 받았다면 플레이어는 광고를 본 것입니다.
            Settle(_rewardEarned ? AdOutcome.Rewarded : AdOutcome.Failed);
        }

        /// <summary>닫힌 뒤의 대기 시간을 잽니다. OnClosed와 같은 시계의 시간을 넘기세요.</summary>
        public void Tick(double now)
        {
            if (_closed && now >= _closeDeadline)
            {
                Settle(AdOutcome.Closed);
            }
        }

        private void Settle(AdOutcome outcome)
        {
            if (Outcome != AdOutcome.Pending)
            {
                return;
            }

            // 처리기가 예외를 던지거나 안에서 다시 알림이 와도 두 번 확정되지 않게 먼저 기록합니다.
            Outcome = outcome;
            Settled?.Invoke(outcome);
        }
    }
}
