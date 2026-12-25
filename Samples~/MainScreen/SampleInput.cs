using UniCore.UI;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
#if ENABLE_INPUT_SYSTEM && !ENABLE_LEGACY_INPUT_MANAGER
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
#endif

namespace UniCore.Samples
{
    /// <summary>
    /// 마우스, 터치, 게임패드 입력을 받습니다. 라이브러리는 입력을 읽지 않으므로 게임이 할 일입니다.
    /// 두 입력 방식(Input Manager, Input System) 어느 설정에서도 돕니다.
    /// </summary>
    public sealed class SampleInput : MonoBehaviour
    {
        [SerializeField] private PopupStack _stack;
        [SerializeField] private InputBlocker _blocker;
        [SerializeField] private CanvasGroup _main;
        [SerializeField] private CanvasGroup[] _popups;

        private GameObject _lastSelected;

        private void Awake()
        {
#if ENABLE_INPUT_SYSTEM && !ENABLE_LEGACY_INPUT_MANAGER
            gameObject.AddComponent<InputSystemUIInputModule>();
#else
            gameObject.AddComponent<StandaloneInputModule>();
#endif
            _stack.Opened += _ => LetOnlyTopBePressed();
            _stack.Closed += _ => LetOnlyTopBePressed();
        }

        private void Update()
        {
            if (_blocker.IsBlocking)
            {
                return;
            }

            if (IsBackPressed())
            {
                _stack.HandleBack();
            }

            KeepSelection();
        }

        // 게임패드와 키보드는 덮개를 지나 뒤의 버튼으로 옮겨 갈 수 있어 CanvasGroup으로 끕니다.
        private void LetOnlyTopBePressed()
        {
            _main.interactable = _stack.Count == 0;
            foreach (CanvasGroup popup in _popups)
            {
                popup.interactable = _stack.Top != null && popup.gameObject == _stack.Top.gameObject;
            }
        }

        // 빈 곳을 클릭하면 선택이 사라져 게임패드로 움직일 수 없으므로 되돌립니다.
        private void KeepSelection()
        {
            EventSystem events = EventSystem.current;
            GameObject selected = events.currentSelectedGameObject;
            if (selected != null)
            {
                _lastSelected = selected;
            }
            else if (_lastSelected != null && _lastSelected.activeInHierarchy
                && _lastSelected.GetComponent<Selectable>().IsInteractable())
            {
                events.SetSelectedGameObject(_lastSelected);
            }
        }

        private static bool IsBackPressed()
        {
#if ENABLE_INPUT_SYSTEM && !ENABLE_LEGACY_INPUT_MANAGER
            return (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
                || (Gamepad.current != null && Gamepad.current.buttonEast.wasPressedThisFrame);
#else
            // Esc, Android 뒤로, 게임패드 B가 기본 설정에서 Cancel입니다.
            return Input.GetButtonDown("Cancel");
#endif
        }
    }
}
