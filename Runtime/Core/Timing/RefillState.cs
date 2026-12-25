using System;

namespace UniCore.Timing
{
    /// <summary>
    /// <see cref="RefillTimer"/>의 저장할 값입니다. 저장 데이터에 필드로 넣습니다. 처음 값(default)은 첫 계산에서 가득 찹니다.
    /// </summary>
    [Serializable]
    public struct RefillState
    {
        /// <summary>지금 가진 개수입니다. 보상으로 최대보다 많아질 수 있습니다.</summary>
        public int Count;

        /// <summary>다음 하나를 세기 시작한 UTC 시각(<see cref="DateTime.Ticks"/>)입니다.</summary>
        public long SinceUtcTicks;
    }
}
