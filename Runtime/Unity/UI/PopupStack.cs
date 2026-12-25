using System;
using System.Collections.Generic;
using System.Threading;
using UnityEngine;

namespace UniCore.UI
{
    /// <summary>열린 팝업을 순서대로 관리합니다. 입력은 읽지 않으므로 뒤로 가기에서 HandleBack을 부르세요.</summary>
    [AddComponentMenu("UniCore/UI/Popup Stack")]
    public sealed class PopupStack : MonoBehaviour
    {
        private readonly List<Popup> _popups = new List<Popup>();
        private bool _isDestroyed;
        private bool _isAwake;

        /// <summary>열려 있는 팝업 수.</summary>
        public int Count => _popups.Count;

        /// <summary>맨 위 팝업. 없으면 null.</summary>
        public Popup Top => _popups.Count > 0 ? _popups[_popups.Count - 1] : null;

        /// <summary>팝업이 열린 뒤에 옵니다. 지금 상태는 Count로 확인하세요.</summary>
        public event Action<Popup> Opened;

        /// <summary>팝업이 닫힌 뒤에 옵니다. 지금 상태는 Count로 확인하세요.</summary>
        public event Action<Popup> Closed;

        internal void LateUpdate()
        {
            ReleaseHidden();
            Popup top = Top;
            if (top != null && !top.IsClosing)
            {
                top.KeepSelection();
            }
        }

        // 부모가 숨겨진 동안 꺼지거나 없어진 팝업은 Unity 알림이 없을 수 있어 확인합니다.
        private void ReleaseHidden()
        {
            for (int i = _popups.Count - 1; i >= 0; i--)
            {
                // 닫힘 알림 처리기가 목록을 바꿀 수 있습니다.
                if (i < _popups.Count && (_popups[i] == null || !_popups[i].gameObject.activeSelf))
                {
                    Release(_popups[i]);
                }
            }
        }

        private void Awake()
        {
            _isAwake = true;
        }

        private void OnDestroy()
        {
            _isDestroyed = true;
            ForEachOpen(Release);
        }

        /// <summary>씬에 있는 팝업을 켜고 맨 위로 올립니다. 닫기 애니메이션 중이면 마저 닫고 다시 엽니다.</summary>
        public void Open(Popup popup)
        {
            Open(popup, null);
        }

        /// <summary>
        /// 팝업을 열고 닫힐 때까지 기다립니다. Popup.Confirm으로 닫으면 true, 그 밖에는 false입니다.
        /// 씬이 바뀌어 없어질 때도 답하므로, 기다린 뒤에는 자신이 남아 있는지 확인하세요.
        /// 부를 때마다 객체를 할당합니다.
        /// </summary>
        public Awaitable<bool> OpenForResultAsync(Popup popup)
        {
            var result = new AwaitableCompletionSource<bool>();
            Open(popup, result);
            return result.Awaitable;
        }

        private void Open(Popup popup, AwaitableCompletionSource<bool> result)
        {
            if (popup == null)
            {
                throw new ArgumentNullException(nameof(popup), "열 팝업을 넣으세요. Inspector 연결을 확인하세요.");
            }

            if (!popup.gameObject.scene.IsValid())
            {
                throw new ArgumentException($"'{popup.name}'은(는) 씬에 없는 프리팹입니다.", nameof(popup));
            }

            if (_isDestroyed)
            {
                throw new InvalidOperationException($"'{popup.name}'을(를) 열 PopupStack이 없어지는 중입니다. 다른 스택에 여세요.");
            }

            // 켜진 적이 없는 오브젝트에는 OnDestroy가 오지 않습니다. 켜져 있으면 Awake가 곧 옵니다.
            if (!_isAwake && !gameObject.activeInHierarchy)
            {
                throw new InvalidOperationException($"'{name}'의 PopupStack은 켜진 적이 없어 없어질 때 팝업을 정리할 수 없습니다. 스택 오브젝트를 먼저 켜세요.");
            }

            ReleaseHidden();
            // 부모가 숨겨진 동안 꺼진 팝업은 다른 스택에 아직 남아 있을 수 있습니다.
            if (popup.Stack != null && popup.Stack != this)
            {
                popup.Stack.ReleaseHidden();
            }

            if (popup.Stack == this && popup.IsClosing)
            {
                FinishClose(popup);
            }

            if (popup.Stack == this)
            {
                Raise(popup, result);
                return;
            }

            if (popup.Stack != null)
            {
                throw new InvalidOperationException($"'{popup.name}'은(는) 다른 스택에 열려 있습니다.");
            }

            if (popup.IsLeaving)
            {
                throw new InvalidOperationException($"'{popup.name}'은(는) 밖에서 꺼지는 중이라 지금은 열 수 없습니다.");
            }

            popup.enabled = true;
            popup.gameObject.SetActive(true);

            // Awake나 OnEnable 안에서 이미 열었을 수 있습니다.
            if (popup.Stack == this)
            {
                Await(popup, result);
                return;
            }

            if (popup.Stack != null)
            {
                throw new InvalidOperationException($"'{popup.name}'은(는) 켜지는 중에 다른 스택에 열렸습니다.");
            }

            if (!popup.gameObject.activeSelf)
            {
                throw new InvalidOperationException($"'{popup.name}'이(가) 켜지자마자 스스로 꺼졌습니다. Awake, OnEnable의 SetActive(false)나 Close를 확인하세요.");
            }

            if (!popup.gameObject.activeInHierarchy)
            {
                popup.gameObject.SetActive(false);
                throw new InvalidOperationException($"'{popup.name}'을(를) 켤 수 없습니다. 부모가 꺼져 있는지 확인하세요.");
            }

            popup.transform.SetAsLastSibling();
            popup.Stack = this;
            popup.OpenId++;
            _popups.Add(popup);
            popup.TakeSelection();
            Await(popup, result);
            popup.RaiseOpened();
            Listeners.Raise(Opened, popup);
        }

        private void Raise(Popup popup, AwaitableCompletionSource<bool> result)
        {
            Await(popup, result);
            _popups.Remove(popup);
            HandOverSelection(popup);
            _popups.Add(popup);
            popup.transform.SetAsLastSibling();
            popup.TakeSelection();
        }

        private static void Await(Popup popup, AwaitableCompletionSource<bool> result)
        {
            if (result != null)
            {
                popup.Await(result);
            }
        }

        /// <summary>
        /// 어느 위치에 있든 닫습니다. 닫기 애니메이션이 있으면 끝난 뒤에 닫힙니다.
        /// 이 스택에 없거나 이미 닫는 중이면 false.
        /// </summary>
        public bool Close(Popup popup)
        {
            if (popup == null || popup.Stack != this || popup.IsClosing)
            {
                return false;
            }

            var closing = new CancellationTokenSource();
            popup.Closing = closing;
            Awaitable animation = popup.StartCloseAnimation(closing.Token);
            // 애니메이션을 시작하는 코드가 팝업을 끄거나 없앴을 수 있습니다.
            if (popup.Closing != closing)
            {
                return true;
            }

            if (animation == null)
            {
                FinishClose(popup);
            }
            else
            {
                popup.LockInput();
                _ = FinishAfterAsync(animation, popup, closing);
            }

            return true;
        }

        private async Awaitable FinishAfterAsync(Awaitable animation, Popup popup, CancellationTokenSource closing)
        {
            try
            {
                await animation;
            }
            catch (OperationCanceledException)
            {
                // 취소된 애니메이션도 닫기는 마칩니다.
            }
            catch (Exception exception)
            {
                Debug.LogException(exception, popup);
            }

            // 애니메이션이 다른 스레드에서 끝났거나 실패했을 수 있습니다.
            await Awaitable.MainThreadAsync();

            // 그사이 밖에서 빠졌거나 다시 열렸으면 지난 닫기입니다.
            if (popup.Closing == closing)
            {
                FinishClose(popup);
            }
        }

        private void FinishClose(Popup popup)
        {
            Remove(popup);
            popup.gameObject.SetActive(false);
            popup.ReturnSelection(Top);
            popup.RaiseClosed(Closed);
        }

        private void Remove(Popup popup)
        {
            popup.Stack = null;
            _popups.Remove(popup);
            popup.StopClosing();
            HandOverSelection(popup);
        }

        /// <summary>맨 위 팝업을 닫습니다. 없으면 false.</summary>
        public bool CloseTop()
        {
            ReleaseHidden();
            return Close(Top);
        }

        /// <summary>
        /// 부를 때 열려 있던 팝업을 위에서부터 한 번씩 닫습니다. 닫기 애니메이션 중인 팝업은 기다리지 않고 마저 닫습니다.
        /// 닫는 중에 새로 열거나 다시 연 팝업은 남습니다.
        /// </summary>
        public void CloseAll()
        {
            ForEachOpen(popup =>
            {
                if (popup.IsClosing)
                {
                    FinishClose(popup);
                }
                else
                {
                    Close(popup);
                }
            });
        }

        // 부를 때 열려 있던 것만 위에서부터 한 번씩 다룹니다.
        private void ForEachOpen(Action<Popup> action)
        {
            Popup[] popups = _popups.ToArray();
            var openIds = new int[popups.Length];
            for (int i = 0; i < popups.Length; i++)
            {
                openIds[i] = popups[i].OpenId;
            }

            for (int i = popups.Length - 1; i >= 0; i--)
            {
                // 없어진 스택에서도 같은 객체인지 봐야 해서 참조를 비교합니다.
                if (ReferenceEquals(popups[i].Stack, this) && popups[i].OpenId == openIds[i])
                {
                    action(popups[i]);
                }
            }
        }

        /// <summary>
        /// 뒤로 가기를 썼으면 true. 맨 위 팝업이 닫기를 거절해도 true입니다.
        /// 열린 팝업이 없거나 맨 위 팝업이 숨겨져 있으면 false. 맨 위가 닫기 애니메이션 중이면 아무것도 하지 않고 true.
        /// </summary>
        public bool HandleBack()
        {
            ReleaseHidden();
            Popup top = Top;
            if (top == null || !top.gameObject.activeInHierarchy)
            {
                return false;
            }

            if (top.CanCloseByBack)
            {
                Close(top);
            }

            return true;
        }

        // 밖에서 꺼지거나 없어지는 중이라 SetActive를 부르지 않습니다.
        internal void Release(Popup popup)
        {
            Remove(popup);
            popup.IsLeaving = true;
            try
            {
                popup.ReturnSelection(Top);
                popup.RaiseClosed(Closed);
            }
            finally
            {
                popup.IsLeaving = false;
            }
        }

        private void HandOverSelection(Popup leaving)
        {
            for (int i = 0; i < _popups.Count; i++)
            {
                _popups[i].InheritSelection(leaving);
            }
        }
    }
}
