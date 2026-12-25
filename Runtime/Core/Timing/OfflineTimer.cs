using System;

namespace UniCore.Timing
{
    /// <summary>
    /// 마지막으로 본 시각부터 지금까지를 최대 시간 안에서 잽니다. 시계를 앞으로 돌린 것은 오프라인에서 알 수 없습니다.
    /// </summary>
    public sealed class OfflineTimer
    {
        private readonly double _maxSeconds;

        /// <summary>인정하는 최대 시간(초)을 정합니다. 0보다 커야 합니다.</summary>
        public OfflineTimer(double maxSeconds)
        {
            if (!(maxSeconds > 0))
            {
                throw new ArgumentOutOfRangeException(nameof(maxSeconds), "최대 시간은 0보다 큰 초 값을 넣으세요.");
            }

            _maxSeconds = maxSeconds;
        }

        /// <summary>
        /// 저장해 둔 <see cref="DateTime.Ticks"/>(UTC)로 잽니다. JsonUtility는 DateTime을 저장하지 않으므로 long 필드로 남기세요.
        /// 0은 저장한 적이 없다는 뜻이라 0초입니다. 결과와 상관없이 게임은 nowUtc.Ticks를 새 값으로 저장하세요.
        /// </summary>
        public OfflineResult Measure(long lastSeenUtcTicks, DateTime nowUtc)
        {
            return Measure(
                lastSeenUtcTicks == 0 ? nowUtc : new DateTime(lastSeenUtcTicks, DateTimeKind.Utc), nowUtc);
        }

        /// <summary>
        /// 두 시각은 모두 UTC여야 합니다. 결과와 상관없이 게임은 nowUtc를 새 lastSeenUtc로 저장하세요.
        /// </summary>
        public OfflineResult Measure(DateTime lastSeenUtc, DateTime nowUtc)
        {
            if (lastSeenUtc.Kind != DateTimeKind.Utc)
            {
                throw new ArgumentException("DateTime.UtcNow처럼 UTC 시각을 넣으세요.", nameof(lastSeenUtc));
            }

            if (nowUtc.Kind != DateTimeKind.Utc)
            {
                throw new ArgumentException("DateTime.UtcNow처럼 UTC 시각을 넣으세요.", nameof(nowUtc));
            }

            double elapsed = (nowUtc - lastSeenUtc).TotalSeconds;
            if (elapsed < 0)
            {
                return new OfflineResult(0, true, false);
            }

            return elapsed > _maxSeconds
                ? new OfflineResult(_maxSeconds, false, true)
                : new OfflineResult(elapsed, false, false);
        }
    }
}
