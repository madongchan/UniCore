using System;
using UnityEngine;

namespace UniCore.Sprites
{
    /// <summary>
    /// 스프라이트를 순서대로 보여 주는 동작 하나입니다.
    /// </summary>
    [Serializable]
    public sealed class SpriteClip
    {
        [Tooltip("Play에서 부르는 이름.")]
        [SerializeField] private string _name;
        [Tooltip("보여 줄 순서대로 놓은 스프라이트.")]
        [SerializeField] private Sprite[] _frames;
        [Tooltip("초당 프레임 수. 0보다 커야 재생됩니다.")]
        [SerializeField] private float _framesPerSecond;
        [Tooltip("끝나면 처음부터 다시 보여 줍니다.")]
        [SerializeField] private bool _isLooping;

        /// <summary>코드에서 동작을 만듭니다. 프레임과 초당 프레임 수는 Play할 때 검사합니다.</summary>
        public SpriteClip(string name, Sprite[] frames, float framesPerSecond, bool isLooping)
        {
            if (string.IsNullOrEmpty(name))
            {
                throw new ArgumentException("동작 이름이 비어 있습니다.", nameof(name));
            }

            _name = name;
            _frames = frames ?? throw new ArgumentNullException(nameof(frames), "동작의 Sprite 배열을 넣으세요.");
            _framesPerSecond = framesPerSecond;
            _isLooping = isLooping;
        }

        internal void FillBlank()
        {
            if (string.IsNullOrEmpty(_name) && (_frames == null || _frames.Length == 0) && _framesPerSecond == 0f)
            {
                _framesPerSecond = 12f;
            }
        }

        /// <summary>묶음에서 찾는 이름입니다.</summary>
        public string Name => _name;

        /// <summary>보여 줄 순서대로 놓은 스프라이트입니다.</summary>
        public Sprite[] Frames => _frames;

        /// <summary>초당 프레임 수입니다.</summary>
        public float FramesPerSecond => _framesPerSecond;

        /// <summary>끝나면 처음부터 다시 보여 주는지 알려 줍니다.</summary>
        public bool IsLooping => _isLooping;
    }
}
