using System;
using UnityEngine;

namespace UniCore.Sound
{
    /// <summary>이름으로 재생하는 소리 하나의 설정.</summary>
    [Serializable]
    public sealed class SoundEntry
    {
        public string Name;
        public AudioClip Clip;

        [Range(0f, 1f)]
        public float Volume = 1f;

        /// <summary>효과음을 동시에 낼 수 있는 수. 0이면 제한하지 않습니다.</summary>
        [Min(0)]
        public int MaxSimultaneous;
    }
}
