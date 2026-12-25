using System;
using UnityEngine;

namespace UniCore.Sound
{
    /// <summary>이름으로 재생하는 소리 하나의 설정.</summary>
    [Serializable]
    public sealed class SoundEntry
    {
        /// <summary>재생할 때 부르는 이름.</summary>
        [Tooltip("코드에서 부르는 이름. 대소문자를 구분하고, 같은 이름이 둘이면 앞의 것을 씁니다.")]
        public string Name;

        /// <summary>재생할 소리.</summary>
        [Tooltip("재생할 소리.")]
        public AudioClip Clip;

        /// <summary>이 소리의 음량 (0~1). 효과음, 배경음 음량과 곱합니다.</summary>
        [Tooltip("이 소리의 음량. 효과음, 배경음 음량과 곱합니다.")]
        [Range(0f, 1f)]
        public float Volume = 1f;

        /// <summary>효과음을 동시에 낼 수 있는 수. 0이면 제한하지 않습니다.</summary>
        [Tooltip("효과음을 동시에 낼 수 있는 수. 0이면 제한하지 않습니다.")]
        [Min(0)]
        public int MaxSimultaneous;
    }
}
