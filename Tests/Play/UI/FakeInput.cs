using UnityEngine;
using UnityEngine.EventSystems;

namespace UniCore.UI
{
    // 게임패드나 키보드의 Submit을 흉내 냅니다.
    internal sealed class FakeInput : BaseInput
    {
        public bool SubmitDown;

        public override bool GetButtonDown(string buttonName)
        {
            return SubmitDown && buttonName == "Submit";
        }

        public override float GetAxisRaw(string axisName)
        {
            return 0f;
        }

        public override bool GetMouseButtonDown(int button)
        {
            return false;
        }

        public override bool GetMouseButtonUp(int button)
        {
            return false;
        }

        public override Vector2 mousePosition => Vector2.zero;

        public override bool mousePresent => false;

        public override int touchCount => 0;
    }
}
