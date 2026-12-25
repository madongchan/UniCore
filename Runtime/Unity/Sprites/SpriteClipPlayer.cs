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
        [Tooltip("재생할 동작 묶음.")]
        [SerializeField] private SpriteClipSet _clipSet;
        [Tooltip("켜지면 재생할 동작 이름. 비우면 Play를 부를 때까지 기다립니다.")]
        [SerializeField] private string _startClip;
        [Tooltip("켜면 timeScale을 무시합니다. 일시정지 화면의 애니메이션에 씁니다.")]
        [SerializeField] private bool _isUnscaled;

        private SpriteRenderer _renderer;
        private SpriteClip _clip;
        private double _timeSeconds;
        private int _frame;
        private bool _isPlaying;

        /// <summary>재생할 동작 묶음입니다. 다른 묶음으로 바꾸면 Finished 없이 멈추고 Current를 비웁니다.</summary>
        public SpriteClipSet ClipSet
        {
            get => _clipSet;
            set
            {
                if (ReferenceEquals(value, _clipSet))
                {
                    return;
                }

                _clipSet = value;
                _clip = null;
                _isPlaying = false;
                Current = null;
            }
        }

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
            string problem = FindProblem(clip);
            if (problem != null)
            {
                throw new InvalidOperationException($"Clip '{clipName}' in '{_clipSet.name}' {problem}.");
            }

            _clip = clip;
            Current = clipName;
            _timeSeconds = 0;
            _isPlaying = true;
            Show(0);
        }

        /// <summary>isRestart가 true면 이미 재생 중인 동작도 처음부터 다시 재생합니다.</summary>
        public void Play(string clipName, bool isRestart)
        {
            if (isRestart && clipName == Current)
            {
                _isPlaying = false;
            }

            Play(clipName);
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

            string problem = FindProblem(_clip);
            if (problem != null)
            {
                _isPlaying = false;
                Debug.LogError($"SpriteClipPlayer '{name}' stopped: clip '{Current}' {problem}.", this);
                return;
            }

            int count = _clip.Frames.Length;
            double length = count / (double)_clip.FramesPerSecond;
            _timeSeconds += deltaTime;
            if (_clip.IsLooping)
            {
                _timeSeconds %= length;
            }

            double position = _timeSeconds * _clip.FramesPerSecond;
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
            Tick(SelectDelta(Time.deltaTime, Time.unscaledDeltaTime));
        }

        internal float SelectDelta(float deltaTime, float unscaledDeltaTime)
        {
            return _isUnscaled ? unscaledDeltaTime : deltaTime;
        }

        private static string FindProblem(SpriteClip clip)
        {
            if (clip.Frames == null || clip.Frames.Length == 0)
            {
                return "has no frames";
            }

            if (!(clip.FramesPerSecond > 0) || float.IsPositiveInfinity(clip.FramesPerSecond))
            {
                return "needs FramesPerSecond above 0";
            }

            return null;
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
