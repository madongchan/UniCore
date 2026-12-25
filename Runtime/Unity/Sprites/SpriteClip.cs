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
        [SerializeField] private string _name;
        [SerializeField] private Sprite[] _frames;
        [SerializeField] private float _framesPerSecond;
        [SerializeField] private bool _isLooping;

        public SpriteClip(string name, Sprite[] frames, float framesPerSecond, bool isLooping)
        {
            if (string.IsNullOrEmpty(name))
            {
                throw new ArgumentException("Clip name is empty.", nameof(name));
            }

            _name = name;
            _frames = frames ?? throw new ArgumentNullException(nameof(frames));
            _framesPerSecond = framesPerSecond;
            _isLooping = isLooping;
        }

        public string Name => _name;

        public Sprite[] Frames => _frames;

        public float FramesPerSecond => _framesPerSecond;

        public bool IsLooping => _isLooping;
    }
}
