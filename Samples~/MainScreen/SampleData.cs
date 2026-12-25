using System;
using UniCore.Timing;

namespace UniCore.Samples
{
    // JsonUtility가 저장하는 것은 public 필드입니다.
    [Serializable]
    public class SampleData
    {
        public long coins;
        public int carrots;
        public int seeds;
        public RefillState hearts;
        public RefillState gift;
        public long lastSeenUtcTicks;
    }
}
