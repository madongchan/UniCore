using System;
using System.Collections.Generic;
using System.Runtime.ExceptionServices;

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
        private bool _isDeadlinePassed;
        private double _closeDeadline;

        /// <summary>정해진 결과. 정해지기 전에는 Pending입니다.</summary>
        public AdOutcome Outcome { get; private set; }

        /// <summary>
        /// 결과가 확정될 때 한 번만 불립니다. 처리기 하나가 예외를 던져도 나머지는 모두 불리고,
        /// 그 뒤에 예외를 다시 던집니다. 둘 이상이면 AggregateException으로 묶습니다. 던진 처리기가 다시 불리지는 않습니다.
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

        /// <summary>
        /// 닫힌 뒤의 대기 시간을 잽니다. 매 프레임 부르고, OnClosed와 같은 시계의 시간을 넘기세요.
        /// 대기 시간이 지난 것을 두 번 확인해야 Closed로 확정합니다.
        /// </summary>
        public void Tick(double now)
        {
            if (!_closed || now < _closeDeadline)
            {
                return;
            }

            // 긴 프레임 직후에는 보상 알림이 아직 전달 전일 수 있어 한 번 더 기다립니다.
            if (_isDeadlinePassed)
            {
                Settle(AdOutcome.Closed);
            }

            _isDeadlinePassed = true;
        }

        private void Settle(AdOutcome outcome)
        {
            if (Outcome != AdOutcome.Pending)
            {
                return;
            }

            // 처리기가 예외를 던지거나 안에서 다시 알림이 와도 두 번 확정되지 않게 먼저 기록합니다.
            Outcome = outcome;
            Notify(outcome);
        }

        // 일시정지를 푸는 처리기가 앞의 예외 때문에 빠지지 않도록 하나씩 부릅니다.
        private void Notify(AdOutcome outcome)
        {
            if (Settled == null)
            {
                return;
            }

            List<Exception> failures = null;
            foreach (Action<AdOutcome> listener in Settled.GetInvocationList())
            {
                try
                {
                    listener(outcome);
                }
                catch (Exception exception)
                {
                    failures ??= new List<Exception>();
                    failures.Add(exception);
                }
            }

            if (failures == null)
            {
                return;
            }

            if (failures.Count == 1)
            {
                ExceptionDispatchInfo.Capture(failures[0]).Throw();
            }

            throw new AggregateException("광고 결과 처리기 여러 개가 예외를 던졌습니다.", failures);
        }
    }
}
