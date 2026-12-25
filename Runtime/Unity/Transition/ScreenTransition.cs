using System;
using System.Threading;
using UniCore.UI;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace UniCore.Transition
{
    /// <summary>
    /// 화면을 덮고, 일을 하거나 씬을 부른 뒤 다시 엽니다. 그동안 InputBlocker로 입력을 막습니다.
    /// 씬을 부를 때는 게임이 이 오브젝트를 DontDestroyOnLoad로 두어야 합니다.
    /// </summary>
    [AddComponentMenu("UniCore/Transition/Screen Transition")]
    [RequireComponent(typeof(InputBlocker))]
    public sealed class ScreenTransition : MonoBehaviour
    {
        // 무거운 프레임 하나가 페이드를 건너뛰지 않게 한 번에 나아가는 시간을 제한합니다.
        private const float MaxStepSeconds = 0.05f;
        private const int SortingOrder = short.MaxValue - 1;

        [Tooltip("화면을 덮는 색.")]
        [SerializeField] private Color _coverColor = Color.black;

        private GameObject _cover;
        private CanvasGroup _group;

        /// <summary>덮기 시작해서 다 열 때까지 true.</summary>
        public bool IsRunning { get; private set; }

        /// <summary>
        /// 덮고 work를 끝까지 기다린 뒤 엽니다. work가 예외를 던지면 로그를 남기고 연 뒤 false.
        /// 이미 진행 중이거나 도중에 없어져도 false. 부를 때마다 몇 가지 객체를 할당합니다.
        /// </summary>
        public Awaitable<bool> TryRunAsync(Func<Awaitable> work, float fadeSeconds = 0.3f)
        {
            if (work == null)
            {
                throw new ArgumentNullException(nameof(work), "화면을 덮은 동안 할 일을 넣으세요.");
            }

            CheckFade(fadeSeconds);
            return IsRunning ? Refused() : BeginRunAsync(work, fadeSeconds);
        }

        /// <summary>덮은 채 씬을 바꿔 부릅니다. 빌드 목록에 없는 씬이면 덮지 않고 에러를 남긴 뒤 false.</summary>
        public Awaitable<bool> TryLoadAsync(string sceneName, float fadeSeconds = 0.3f)
        {
            if (string.IsNullOrEmpty(sceneName))
            {
                throw new ArgumentException("부를 씬 이름을 적으세요.", nameof(sceneName));
            }

            CheckFade(fadeSeconds);
            if (gameObject.scene.name != "DontDestroyOnLoad")
            {
                throw new InvalidOperationException($"'{name}'은(는) 씬과 함께 없어집니다. 최상위 오브젝트에 DontDestroyOnLoad를 먼저 부르세요.");
            }

            if (IsRunning)
            {
                return Refused();
            }

            if (!Application.CanStreamedLevelBeLoaded(sceneName))
            {
                Debug.LogError($"'{sceneName}' 씬을 부를 수 없습니다. 이름과 빌드 설정의 씬 목록을 확인하세요.", this);
                return Refused();
            }

            return BeginRunAsync(() => LoadAsync(sceneName), fadeSeconds);
        }

        private static void CheckFade(float fadeSeconds)
        {
            if (!(fadeSeconds >= 0f) || float.IsInfinity(fadeSeconds))
            {
                throw new ArgumentOutOfRangeException(nameof(fadeSeconds), "페이드 시간은 0 이상의 초입니다.");
            }
        }

        private static Awaitable<bool> Refused()
        {
            var source = new AwaitableCompletionSource<bool>();
            source.SetResult(false);
            return source.Awaitable;
        }

        private static async Awaitable LoadAsync(string sceneName)
        {
            await SceneManager.LoadSceneAsync(sceneName);
        }

        private Awaitable<bool> BeginRunAsync(Func<Awaitable> work, float fadeSeconds)
        {
            // 막을 수 없으면 여기서 바로 던집니다.
            IDisposable block = GetComponent<InputBlocker>().Block(nameof(ScreenTransition));
            IsRunning = true;
            ShowCover();
            return RunAsync(work, fadeSeconds, block);
        }

        private void ShowCover()
        {
            if (_cover == null)
            {
                _cover = OverlayCanvas.Create(transform, "Cover", SortingOrder, _coverColor);
                _group = _cover.AddComponent<CanvasGroup>();
                _group.alpha = 0f;
            }

            _cover.SetActive(true);
        }

        private async Awaitable<bool> RunAsync(Func<Awaitable> work, float fadeSeconds, IDisposable block)
        {
            CancellationToken destroyed = destroyCancellationToken;
            try
            {
                await FadeAsync(1f, fadeSeconds, destroyed);
                // 덮은 화면이 한 번 그려진 뒤에 무거운 일을 시작합니다.
                await Awaitable.NextFrameAsync(destroyed);
                bool isDone = await DoAsync(work);
                await Awaitable.NextFrameAsync(destroyed);
                await FadeAsync(0f, fadeSeconds, destroyed);
                return isDone;
            }
            catch (OperationCanceledException) when (destroyed.IsCancellationRequested)
            {
                return false;
            }
            finally
            {
                block.Dispose();
                IsRunning = false;
                if (_cover != null)
                {
                    _cover.SetActive(false);
                }
            }
        }

        private async Awaitable<bool> DoAsync(Func<Awaitable> work)
        {
            bool isDone = false;
            try
            {
                await work();
                isDone = true;
            }
            catch (Exception exception)
            {
                Debug.LogException(exception, this);
            }

            // work가 다른 스레드에서 끝났을 수 있습니다.
            await Awaitable.MainThreadAsync();
            return isDone;
        }

        private async Awaitable FadeAsync(float alpha, float seconds, CancellationToken destroyed)
        {
            while (_group.alpha != alpha)
            {
                if (seconds <= 0f)
                {
                    _group.alpha = alpha;
                    return;
                }

                await Awaitable.NextFrameAsync(destroyed);
                float step = Mathf.Min(Time.unscaledDeltaTime, MaxStepSeconds) / seconds;
                _group.alpha = Mathf.MoveTowards(_group.alpha, alpha, step);
            }
        }
    }
}
