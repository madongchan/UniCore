using System;
using UnityEngine;

namespace UniCore.Sprites
{
    /// <summary>
    /// SpriteClipSet의 동작을 SpriteRenderer에 재생합니다.
    /// </summary>
    [AddComponentMenu("UniCore/Sprites/SpriteClipPlayer")]
    [RequireComponent(typeof(SpriteRenderer))]
    public sealed class SpriteClipPlayer : MonoBehaviour
    {
        [SerializeField] private SpriteClipSet _clipSet;
        [SerializeField] private string _startClip;
        [SerializeField] private bool _isUnscaled;

        private SpriteRenderer _renderer;
        private SpriteClip _clip;
        private double _time;
        private int _frame;
        private bool _isPlaying;

        /// <summary>마지막으로 재생을 시작한 동작 이름입니다. 재생한 적이 없으면 null입니다.</summary>
        public string Current { get; private set; }

        /// <summary>반복하지 않는 동작이 끝나면 그 이름으로 한 번 알립니다.</summary>
        public event Action<string> Finished;

        /// <summary>동작을 처음부터 재생합니다. 이미 재생 중인 동작이면 그대로 둡니다.</summary>
        public void Play(string clipName)
        {
            if (clipName == null)
            {
                throw new ArgumentNullException(nameof(clipName));
            }

            if (_isPlaying && clipName == Current)
            {
                return;
            }

            if (_clipSet == null)
            {
                throw new InvalidOperationException($"SpriteClipPlayer '{name}' has no SpriteClipSet.");
            }

            SpriteClip clip = _clipSet.Find(clipName);
            if (clip.Frames == null || clip.Frames.Length == 0)
            {
                throw new InvalidOperationException($"Clip '{clipName}' in '{_clipSet.name}' has no frames.");
            }

            if (!(clip.FramesPerSecond > 0) || float.IsPositiveInfinity(clip.FramesPerSecond))
            {
                throw new InvalidOperationException($"Clip '{clipName}' in '{_clipSet.name}' needs FramesPerSecond above 0.");
            }

            _clip = clip;
            Current = clipName;
            _time = 0;
            _isPlaying = true;
            Show(0);
        }

        /// <summary>시간을 흘려보냅니다. Update가 부릅니다.</summary>
        public void Tick(float deltaTime)
        {
            if (!(deltaTime >= 0) || float.IsPositiveInfinity(deltaTime))
            {
                throw new ArgumentOutOfRangeException(nameof(deltaTime), "Delta time must be a finite number, 0 or more.");
            }

            if (!_isPlaying)
            {
                return;
            }

            int count = _clip.Frames.Length;
            double length = count / (double)_clip.FramesPerSecond;
            _time += deltaTime;
            if (_clip.IsLooping)
            {
                _time %= length;
            }

            double position = _time * _clip.FramesPerSecond;
            if (!_clip.IsLooping && position >= count)
            {
                _isPlaying = false;
                Show(count - 1);
                // 처리기가 Play를 부를 수 있으므로 알림은 마지막에 보냅니다.
                Finished?.Invoke(Current);
                return;
            }

            int frame = (int)position % count;
            if (frame != _frame)
            {
                Show(frame);
            }
        }

        internal void Start()
        {
            if (Current == null && !string.IsNullOrEmpty(_startClip))
            {
                Play(_startClip);
            }
        }

        internal void Update()
        {
            Tick(_isUnscaled ? Time.unscaledDeltaTime : Time.deltaTime);
        }

        private void Show(int frame)
        {
            // Awake보다 Play가 먼저 올 수 있어 처음 쓸 때 찾습니다.
            if (_renderer == null)
            {
                _renderer = GetComponent<SpriteRenderer>();
            }

            _frame = frame;
            _renderer.sprite = _clip.Frames[frame];
        }
    }
}
