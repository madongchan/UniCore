using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace UniCore.UI
{
    /// <summary>
    /// uGUI 입력을 잠시 막습니다. 마우스와 터치는 화면을 덮어 막고, 키보드와 게임패드는 EventSystem의
    /// 이동, Submit, Cancel을 끕니다. 게임 코드가 Input이나 Input System을 직접 읽는 것은 막지 못합니다.
    /// </summary>
    [AddComponentMenu("UniCore/UI/Input Blocker")]
    [DefaultExecutionOrder(-1000)]
    public sealed class InputBlocker : MonoBehaviour
    {
        private const int SortingOrder = short.MaxValue;

        private readonly List<Handle> _handles = new List<Handle>();
        private readonly List<EventSystem> _muted = new List<EventSystem>();
        private GameObject _cover;
        private GameObject _selected;
        private bool _isOn;

        /// <summary>막고 있는지. 뒤로 가기 같은 게임의 입력은 이 값을 보고 직접 건너뛰세요.</summary>
        public bool IsBlocking => _handles.Count > 0;

        /// <summary>아직 풀지 않은 것들의 이유. 풀지 않고 남은 곳을 찾는 데 씁니다. 부를 때마다 새 배열을 만듭니다.</summary>
        public IReadOnlyList<string> Reasons
        {
            get
            {
                var reasons = new string[_handles.Count];
                for (int i = 0; i < reasons.Length; i++)
                {
                    reasons[i] = _handles[i].Reason;
                }

                return reasons;
            }
        }

        /// <summary>입력을 막습니다. 돌려받은 것을 모두 Dispose해야 풀립니다. using으로 쓰면 예외가 나도 풀립니다.</summary>
        public IDisposable Block(string reason)
        {
            if (string.IsNullOrEmpty(reason))
            {
                throw new ArgumentException("막는 이유를 적으세요. 풀지 않은 곳을 찾는 데 씁니다.", nameof(reason));
            }

            if (!enabled || !gameObject.activeInHierarchy)
            {
                throw new InvalidOperationException($"'{name}'의 InputBlocker가 꺼져 있어 막을 수 없습니다. 게임 오브젝트와 컴포넌트를 켜세요.");
            }

            var handle = new Handle(this, reason);
            _handles.Add(handle);
            Apply(true);
            return handle;
        }

        // 막는 동안 새 씬의 EventSystem이 생기거나 게임이 선택을 바꿀 수 있어 다시 확인합니다.
        private void Update()
        {
            if (IsBlocking)
            {
                Mute();
                RememberSelection();
            }
        }

        private void OnEnable()
        {
            Apply(true);
        }

        private void OnDisable()
        {
            Apply(false);
        }

        private void OnDestroy()
        {
            if (IsBlocking)
            {
                Debug.LogWarning($"입력을 풀지 않은 채 InputBlocker가 없어집니다: {string.Join(", ", Reasons)}");
            }
        }

        private void Release(Handle handle)
        {
            // 없어진 뒤에 풀어도 괜찮습니다.
            if (_handles.Remove(handle) && this != null && !IsBlocking)
            {
                Apply(false);
            }
        }

        private void Apply(bool isAlive)
        {
            bool isOn = isAlive && IsBlocking;
            if (isOn && _cover == null)
            {
                _cover = OverlayCanvas.Create(transform, "Input Cover", SortingOrder, Color.clear);
            }

            if (_cover != null)
            {
                _cover.SetActive(isOn);
            }

            bool wasOn = _isOn;
            _isOn = isOn;
            if (isOn)
            {
                Mute();
                RememberSelection();
            }
            else if (wasOn)
            {
                Unmute();
                RestoreSelection();
            }
        }

        // 덮개를 누르면 uGUI가 선택을 비우므로, 마지막으로 선택돼 있던 것을 기억합니다.
        private void RememberSelection()
        {
            EventSystem events = EventSystem.current;
            if (events != null && events.currentSelectedGameObject != null)
            {
                _selected = events.currentSelectedGameObject;
            }
        }

        private void RestoreSelection()
        {
            GameObject target = _selected;
            _selected = null;
            EventSystem events = EventSystem.current;
            if (events == null || events.alreadySelecting || events.currentSelectedGameObject != null)
            {
                return;
            }

            if (target == null || !target.activeInHierarchy
                || (target.TryGetComponent(out Selectable selectable) && !selectable.IsInteractable()))
            {
                return;
            }

            events.SetSelectedGameObject(target);
        }

        // EventSystem을 끄면 current와 선택을 잃으므로 이동과 Submit만 끕니다.
        private void Mute()
        {
            EventSystem events = EventSystem.current;
            if (events != null && events.sendNavigationEvents)
            {
                events.sendNavigationEvents = false;
                _muted.Add(events);
            }
        }

        private void Unmute()
        {
            foreach (EventSystem events in _muted)
            {
                if (events != null)
                {
                    events.sendNavigationEvents = true;
                }
            }

            _muted.Clear();
        }

        private sealed class Handle : IDisposable
        {
            private readonly InputBlocker _blocker;
            public readonly string Reason;

            public Handle(InputBlocker blocker, string reason)
            {
                _blocker = blocker;
                Reason = reason;
            }

            public void Dispose()
            {
                _blocker.Release(this);
            }
        }
    }
}
