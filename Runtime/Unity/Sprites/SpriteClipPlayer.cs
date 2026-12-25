using System;
using UniCore.Pooling;
using UnityEngine;

namespace UniCore.Sprites
{
    /// <summary>
    /// SpriteClipSet의 동작을 SpriteRenderer에 재생합니다.
    /// PrefabPool로 다시 꺼내거나 끝난 시작 동작을 다시 켜면 시작 동작을 처음부터 재생합니다.
    /// </summary>
    [AddComponentMenu("UniCore/Sprites/Sprite Clip Player")]
    [RequireComponent(typeof(SpriteRenderer))]
    public sealed class SpriteClipPlayer : MonoBehaviour, IPoolable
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
        private bool _isRestartNeeded;
        private bool _isStartPending;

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
                _isRestartNeeded = false;
                Current = null;
            }
        }

        /// <summary>마지막으로 재생을 시작한 동작 이름입니다. 재생한 적이 없거나 풀에 돌려줬으면 null입니다.</summary>
        public string Current { get; private set; }

        /// <summary>반복하지 않는 동작이 끝나면 그 이름으로 한 번 알립니다.</summary>
        public event Action<string> Finished;

        /// <summary>동작을 처음부터 재생합니다. 이미 재생 중인 동작이면 그대로 둡니다.</summary>
        public void Play(string clipName)
        {
            if (clipName == null)
            {
                throw new ArgumentNullException(nameof(clipName), "재생할 동작 이름을 넣으세요.");
            }

            if (_isPlaying && clipName == Current)
            {
                return;
            }

            if (_clipSet == null)
            {
                throw new InvalidOperationException($"'{name}'의 SpriteClipPlayer에 SpriteClipSet이 없습니다.");
            }

            SpriteClip clip = _clipSet.Find(clipName);
            string problem = FindProblem(clip);
            if (problem != null)
            {
                throw new InvalidOperationException($"'{_clipSet.name}'의 '{clipName}' 동작{problem}.");
            }

            _clip = clip;
            Current = clipName;
            _timeSeconds = 0;
            _isPlaying = true;
            _isRestartNeeded = false;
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
                throw new ArgumentOutOfRangeException(nameof(deltaTime), "deltaTime은 0 이상의 유한한 수여야 합니다.");
            }

            if (!_isPlaying)
            {
                return;
            }

            string problem = FindProblem(_clip);
            if (problem != null)
            {
                _isPlaying = false;
                Debug.LogError($"'{name}'의 SpriteClipPlayer를 멈췄습니다. '{Current}' 동작{problem}.", this);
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
                // 시작 동작만 다시 틉니다. 쓰러진 자세처럼 끝에 머물러야 하는 다른 동작은 그대로 둡니다.
                _isRestartNeeded = Current == _startClip;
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

        void IPoolable.OnTaken()
        {
        }

        void IPoolable.OnReturned()
        {
            _isPlaying = false;
            _isRestartNeeded = true;
            Current = null;
        }

        // OnTaken보다 먼저 불려서, 게임이 OnTaken에서 고른 동작이 남습니다.
        internal void OnEnable()
        {
            if (_isRestartNeeded && !string.IsNullOrEmpty(_startClip))
            {
                // 처음 생길 때의 Start처럼, OnTaken에서 ClipSet을 바꾸면 첫 Update에서 새 묶음으로 틉니다.
                _isStartPending = true;
                Play(_startClip);
            }
        }

        internal void Start()
        {
            PlayStartClipIfIdle();
        }

        internal void Update()
        {
            if (_isStartPending)
            {
                _isStartPending = false;
                PlayStartClipIfIdle();
            }

            Tick(SelectDelta(Time.deltaTime, Time.unscaledDeltaTime));
        }

        private void PlayStartClipIfIdle()
        {
            if (Current == null && !string.IsNullOrEmpty(_startClip))
            {
                Play(_startClip);
            }
        }

        internal float SelectDelta(float deltaTime, float unscaledDeltaTime)
        {
            return _isUnscaled ? unscaledDeltaTime : deltaTime;
        }

        private static string FindProblem(SpriteClip clip)
        {
            if (clip.Frames == null || clip.Frames.Length == 0)
            {
                return "에 프레임이 없습니다";
            }

            if (!(clip.FramesPerSecond > 0) || float.IsPositiveInfinity(clip.FramesPerSecond))
            {
                return "의 초당 프레임 수는 0보다 커야 합니다";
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
