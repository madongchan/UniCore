namespace UniCore.Timing
{
    /// <summary>
    /// 앱을 꺼 둔 시간을 잰 결과입니다.
    /// </summary>
    public readonly struct OfflineResult
    {
        internal OfflineResult(double elapsedSeconds, bool wasClockTurnedBack, bool wasCapped)
        {
            ElapsedSeconds = elapsedSeconds;
            WasClockTurnedBack = wasClockTurnedBack;
            WasCapped = wasCapped;
        }

        /// <summary>인정하는 시간(초)입니다.</summary>
        public double ElapsedSeconds { get; }

        /// <summary>기기 시계가 마지막으로 본 시각보다 뒤에 있었는지 알려 줍니다.</summary>
        public bool WasClockTurnedBack { get; }

        /// <summary>최대 시간을 넘어 잘렸는지 알려 줍니다.</summary>
        public bool WasCapped { get; }
    }
}
