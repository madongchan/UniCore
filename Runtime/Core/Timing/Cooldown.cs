using System;

namespace UniCore.Timing
{
    /// <summary>
    /// 다시 쓰기까지 기다리는 시간입니다. 지금 시각(초)은 밖에서 넣고, 모든 호출에 같은 시계를 씁니다.
    /// </summary>
    public sealed class Cooldown
    {
        private double _readyAtSeconds;
        private bool _isUsed;

        /// <summary>기다리는 시간(초)을 정합니다. 0보다 큰 유한한 값이어야 합니다.</summary>
        public Cooldown(double durationSeconds)
        {
            if (!(durationSeconds > 0) || double.IsPositiveInfinity(durationSeconds))
            {
                throw new ArgumentOutOfRangeException(nameof(durationSeconds), "Duration must be a finite number above 0.");
            }

            DurationSeconds = durationSeconds;
        }

        /// <summary>한 번 쓴 뒤 기다리는 시간(초)입니다.</summary>
        public double DurationSeconds { get; }

        /// <summary>지금 쓸 수 있는지 알려 줍니다.</summary>
        public bool IsReady(double now)
        {
            return GetRemainingSeconds(now) <= 0;
        }

        /// <summary>남은 시간(초)입니다. 0 이상, DurationSeconds 이하입니다.</summary>
        public double GetRemainingSeconds(double now)
        {
            if (double.IsNaN(now) || double.IsInfinity(now))
            {
                throw new ArgumentOutOfRangeException(nameof(now), "Time must be a finite number.");
            }

            if (!_isUsed)
            {
                return 0;
            }

            // 시계가 뒤로 갔을 때 옛 시각까지 기다리게 하지 않고, 지금부터 한 번만 다시 기다리게 한다.
            _readyAtSeconds = Math.Min(_readyAtSeconds, now + DurationSeconds);
            // now가 크면 더하고 빼는 오차로 차이가 DurationSeconds를 살짝 넘을 수 있다.
            return Math.Max(0, Math.Min(DurationSeconds, _readyAtSeconds - now));
        }

        /// <summary>진행 정도입니다. 방금 썼으면 0, 쓸 수 있으면 1입니다.</summary>
        public float GetProgress(double now)
        {
            return (float)(1 - GetRemainingSeconds(now) / DurationSeconds);
        }

        /// <summary>쓸 수 있으면 쓰고 다시 기다리기 시작합니다.</summary>
        public bool TryUse(double now)
        {
            if (!IsReady(now))
            {
                return false;
            }

            _readyAtSeconds = now + DurationSeconds;
            _isUsed = true;
            return true;
        }

        /// <summary>바로 쓸 수 있게 되돌립니다.</summary>
        public void Reset()
        {
            _isUsed = false;
        }
    }
}
