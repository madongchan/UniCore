using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;

namespace UniCore.UI
{
    // 게임패드나 키보드의 Submit과 화면 가운데의 마우스 클릭을 흉내 냅니다.
    internal sealed class FakeInput : BaseInput
    {
        private bool _isSubmitDown;
        private bool _isMouseDown;
        private bool _isMouseUp;
        private bool _hasMouse;

        public static FakeInput AddTo(EventSystem events)
        {
            var input = events.gameObject.AddComponent<FakeInput>();
            events.GetComponent<StandaloneInputModule>().inputOverride = input;
            return input;
        }

        public IEnumerator Submit()
        {
            yield return null;
            _isSubmitDown = true;
            yield return null;
            _isSubmitDown = false;
        }

        public IEnumerator Click()
        {
            yield return null;
            _hasMouse = true;
            _isMouseDown = true;
            yield return null;
            _isMouseDown = false;
            _isMouseUp = true;
            yield return null;
            _isMouseUp = false;
            _hasMouse = false;
        }

        public override bool GetButtonDown(string buttonName)
        {
            return _isSubmitDown && buttonName == "Submit";
        }

        public override float GetAxisRaw(string axisName)
        {
            return 0f;
        }

        public override bool GetMouseButtonDown(int button)
        {
            return _isMouseDown && button == 0;
        }

        public override bool GetMouseButtonUp(int button)
        {
            return _isMouseUp && button == 0;
        }

        public override Vector2 mousePosition => new Vector2(Screen.width * 0.5f, Screen.height * 0.5f);

        public override bool mousePresent => _hasMouse;

        public override int touchCount => 0;
    }
}
