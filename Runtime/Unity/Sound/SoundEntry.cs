using System;
using UnityEngine;

namespace UniCore.Sound
{
    /// <summary>이름으로 재생하는 소리 하나의 설정.</summary>
    [Serializable]
    public sealed class SoundEntry
    {
        /// <summary>재생할 때 부르는 이름.</summary>
        public string Name;

        /// <summary>재생할 소리.</summary>
        public AudioClip Clip;

        /// <summary>이 소리의 음량 (0~1). 효과음, 배경음 음량과 곱합니다.</summary>
        [Range(0f, 1f)]
        public float Volume = 1f;

        /// <summary>효과음을 동시에 낼 수 있는 수. 0이면 제한하지 않습니다.</summary>
        [Min(0)]
        public int MaxSimultaneous;
    }
}
