using System;

namespace UniCore.Timing
{
    /// <summary>
    /// 시간이 지나면 하나씩 차는 값(행동력, 우편함)을 계산합니다. 꺼 둔 동안도 계산하고, 최대를 넘겨 채우지 않습니다.
    /// </summary>
    public sealed class RefillTimer
    {
        private readonly int _capacity;
        private readonly long _intervalTicks;

        /// <summary>자연히 차는 최대 개수와 하나가 차는 시간(초)을 정합니다.</summary>
        public RefillTimer(int capacity, double intervalSeconds)
        {
            if (capacity <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(capacity), "최대 개수는 1 이상이어야 합니다.");
            }

            double ticks = Math.Round(intervalSeconds * TimeSpan.TicksPerSecond);
            if (!(ticks >= 1 && ticks <= DateTime.MaxValue.Ticks))
            {
                throw new ArgumentOutOfRangeException(nameof(intervalSeconds), "차는 시간은 0보다 큰 초 값이어야 합니다.");
            }

            _capacity = capacity;
            _intervalTicks = (long)ticks;
        }

        /// <summary>지난 시간만큼 채웁니다. 남는 시간은 다음으로 넘깁니다. 개수를 보여 주거나 더하기 전에 부릅니다.</summary>
        public void Refill(ref RefillState state, DateTime nowUtc)
        {
            if (nowUtc.Kind != DateTimeKind.Utc)
            {
                throw new ArgumentException("DateTime.UtcNow처럼 UTC 시각을 넣으세요.", nameof(nowUtc));
            }

            long now = nowUtc.Ticks;
            long since = Math.Max(0, state.SinceUtcTicks);

            // 가득 찼으면 시간을 모으지 않는다. 시계가 뒤로 갔으면 주지도 빼지도 않고 지금부터 다시 센다.
            if (state.Count >= _capacity || now < since)
            {
                state.SinceUtcTicks = now;
                return;
            }

            long gained = (now - since) / _intervalTicks;
            if (gained >= (long)_capacity - state.Count)
            {
                state.Count = _capacity;
                state.SinceUtcTicks = now;
                return;
            }

            state.Count += (int)gained;
            state.SinceUtcTicks = since + gained * _intervalTicks;
        }

        /// <summary>채운 뒤 충분하면 쓰고 true를 돌려줍니다.</summary>
        public bool TrySpend(ref RefillState state, int amount, DateTime nowUtc)
        {
            if (amount <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(amount), "쓰는 개수는 1 이상이어야 합니다.");
            }

            Refill(ref state, nowUtc);
            if (state.Count < amount)
            {
                return false;
            }

            state.Count -= amount;
            return true;
        }

        /// <summary>채운 뒤 다음 하나까지 남은 시간(초)을 알려 줍니다. 가득 찼으면 0입니다.</summary>
        public double GetSecondsToNext(ref RefillState state, DateTime nowUtc)
        {
            Refill(ref state, nowUtc);
            if (state.Count >= _capacity)
            {
                return 0;
            }

            return (double)(_intervalTicks - (nowUtc.Ticks - state.SinceUtcTicks)) / TimeSpan.TicksPerSecond;
        }
    }
}
