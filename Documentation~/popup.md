[← UniCore](../README.md)

# 팝업 (PopupStack)

`namespace UniCore.UI`. 순서대로 열고 뒤로 가기로 닫습니다. 모든 플랫폼에서 씁니다.

씬에 있는 팝업에 `Popup`을 붙이고 `PopupStack`으로 엽니다. 라이브러리는 입력을 읽지 않으므로 뒤로 가기는 게임에서 `HandleBack`을 부릅니다. 어떤 입력이 뒤로 가기인지는 게임이 정합니다. 보통 Android의 뒤로 버튼과 PC의 Esc(둘 다 `escapeKey`), 게임패드의 B(`buttonEast`)를 씁니다. 아래 예제는 Input System 패키지가 필요합니다.

```csharp
using UniCore.UI;
using UnityEngine;
using UnityEngine.InputSystem;

public class Menu : MonoBehaviour
{
    [SerializeField] private PopupStack _stack;
    [SerializeField] private Popup _settings;

    public void OpenSettings()
    {
        _stack.Open(_settings);
    }

    private void Update()
    {
        bool isBack = (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
            || (Gamepad.current != null && Gamepad.current.buttonEast.wasPressedThisFrame);
        if (isBack && !_stack.HandleBack())
        {
            // 닫을 팝업이 없을 때 할 일은 게임이 정합니다. 여기서는 종료합니다.
            Application.Quit();
        }
    }
}
```

- 팝업을 상속하면 `OnOpened`, `OnClosed`를 재정의할 수 있습니다. `OnDisable`을 재정의하면 `base.OnDisable()`을 꼭 부르세요.
- 팝업의 게임 오브젝트를 끄거나 없애면 스택에서 빠지고 `Closed`가 옵니다. 부모가 숨겨진 동안 끈 팝업은 다음 `LateUpdate`에 빠집니다.
- 부모(캔버스)만 숨기거나 `Popup` 컴포넌트만 끄면 열린 채로 남습니다. 맨 위 팝업이 숨겨져 있으면 `HandleBack`은 `false`입니다. 위 예제에서는 이때 앱 종료로 넘어가므로, 패널을 숨기는 게임은 그 경우를 따로 처리하세요.
- `Close()`는 스택에 없는 팝업이면 게임 오브젝트만 끕니다.
- `CloseAll`은 부를 때 열려 있던 팝업만 닫습니다. 닫는 중에 다시 연 팝업은 남습니다.
- `Opened`, `Closed` 처리기 안에서 팝업을 다시 열거나 닫으면 남은 처리기는 지난 알림을 받을 수 있습니다. 지금 상태는 `Count`로 확인하세요.
- 팝업은 한 번에 한 스택에만 열 수 있습니다.

## 게임패드와 키보드의 선택

`Popup`의 **First Selected**에 팝업 안의 버튼을 넣으면, 열 때 그 버튼을 선택하고 닫을 때 열기 전의 선택으로 돌아갑니다. 겹쳐 연 팝업은 어느 것을 먼저 닫거나 다시 맨 위로 올려도 되돌아갈 곳이 이어지고, 선택이 남은 맨 위 팝업 뒤에 남지 않습니다. 게임이 선택을 팝업 밖으로 옮긴 뒤에 닫으면 그대로 둡니다. 비워 두면 선택을 건드리지 않으므로, 뒤에 있는 버튼이 선택된 채 남아 Submit으로 눌릴 수 있습니다. 뒤의 화면으로 방향키 이동이 되지 않게 하려면 버튼의 Navigation을 직접 정합니다.

닫는 애니메이션을 게임에서 넣어 `Close`를 늦게 부르면, 그동안 `HandleBack`은 그 팝업을 다시 닫으려 합니다. 애니메이션 중의 뒤로 가기는 게임에서 무시하세요.

## 함께 보기

[누름 버튼](press-button.md) · [안전 영역](safe-area.md)
