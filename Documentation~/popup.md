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

`Popup`의 **First Selected**에 팝업 안의 버튼을 넣으면, 열 때 그 버튼을 선택하고 닫을 때 열기 전의 선택으로 돌아갑니다. 겹쳐 연 팝업은 어느 것을 먼저 닫거나 다시 맨 위로 올려도 되돌아갈 곳이 이어지고, 선택이 남은 맨 위 팝업 뒤에 남지 않습니다. 비워 두면 선택을 건드리지 않으므로, 뒤에 있는 버튼이 선택된 채 남아 Submit으로 눌릴 수 있습니다.

First Selected가 있는 팝업이 맨 위에 있는 동안에는 방향키나 게임패드로 팝업 밖에 나가지 않습니다. 선택이 밖으로 가면 그 프레임의 `LateUpdate`에서 팝업 안의 마지막 선택(쓸 수 없으면 First Selected)으로 되돌립니다. 방향 이동이 뒤의 버튼을 골랐을 때(Unity의 자동 내비게이션은 뒤의 버튼을 더 가깝다고 볼 수 있습니다) 팝업 안 같은 방향에 버튼이 있으면 그것을 고릅니다.

- 되돌리기 전에 밖의 버튼이 잠깐 선택되므로 그 버튼의 `OnSelect`는 불립니다.
- 선택할 버튼이 꺼져 있거나 눌리지 않는 상태면 팝업 안의 다른 버튼을 고르고, 하나도 없으면 선택을 비웁니다.
- 팝업 밖의 입력 칸(`InputField`, `TMP_InputField`)은 팝업이 열린 동안 포커스를 유지하지 못합니다.
- 게임이 코드로 선택을 밖에 옮겨도 되돌립니다. 팝업이 열린 동안 선택해야 하는 것은 팝업 안에 두거나 `Popup`을 붙여 엽니다.
- 아무것도 선택되지 않은 상태, `sendNavigationEvents`를 끈 동안(`InputBlocker`, `ScreenTransition`), 닫기 애니메이션 중, 다른 스택의 팝업 안에 있는 선택은 건드리지 않습니다.

## 닫기 애니메이션

`PlayCloseAsync`를 재정의하면 애니메이션이 끝난 뒤에 팝업이 꺼집니다. 그동안 팝업은 스택에 남고 `IsClosing`이 true입니다. `Closed`와 선택 되돌리기는 다 닫힌 뒤입니다.

```csharp
using System.Threading;
using UniCore.UI;
using UnityEngine;

[RequireComponent(typeof(CanvasGroup))]
public class FadePopup : Popup
{
    protected override void OnOpened()
    {
        var group = GetComponent<CanvasGroup>();
        group.alpha = 1f;
    }

    protected override async Awaitable PlayCloseAsync(CancellationToken cancel)
    {
        var group = GetComponent<CanvasGroup>();
        while (group.alpha > 0f)
        {
            group.alpha -= Time.unscaledDeltaTime / 0.2f;
            await Awaitable.NextFrameAsync(cancel);
        }
    }
}
```

| 애니메이션 중에 | 일어나는 일 |
|---|---|
| 뒤로 가기 | `HandleBack`은 true. 아래 팝업도 닫지 않습니다 |
| `Close`, `CloseTop`을 다시 부름 | 그 팝업은 그대로 끝까지 닫힙니다 |
| `CloseAll` | 애니메이션 중인 팝업은 바로 마저 닫고, 나머지를 닫습니다 |
| 같은 팝업을 다시 `Open` | 바로 마저 닫고(`Closed`) 새로 엽니다. `cancel`이 취소됩니다 |
| 씬 전환, 끄기, 없애기 | 바로 스택에서 빠지고 `cancel`이 취소됩니다 |
| 애니메이션이 예외를 던짐 | 로그를 남기고 닫습니다 |

- 닫히는 동안 라이브러리가 팝업의 `CanvasGroup.interactable`을 꺼서(없으면 붙입니다) 버튼, 토글 같은 `Selectable`이 마우스, 터치, Submit으로 눌리지 않습니다. 닫히면 원래 값으로 돌립니다. 클릭은 뒤의 화면으로 새지 않습니다. `Selectable`이 아닌 `IPointerClickHandler`, `EventTrigger`와 `ignoreParentGroups`를 켠 아래쪽 `CanvasGroup`은 막지 못합니다. 이런 처리기는 첫 줄에서 `popup.IsClosing`을 확인해 닫는 중이면 아무것도 하지 않아야 합니다.
- `cancel`은 애니메이션이 끝난 직후에도 취소됩니다.
- 애니메이션이 끝나지 않으면 닫히지 않습니다. `CloseAll`로는 마저 닫을 수 있습니다. 시간이 멈춘 동안 여는 팝업은 `Time.unscaledDeltaTime`을 쓰세요.
- 다시 열 때 모습을 되돌리는 일은 `OnOpened`에서 합니다.
- `cancel`을 기다림에 넘기지 않으면 늦게 깨어난 코드가 다시 연 팝업을 건드릴 수 있습니다.

## 확인과 취소 결과

확인 버튼에 `Popup.Confirm`, 취소 버튼에 `Popup.Close`를 연결하고 `OpenForResultAsync`로 엽니다.

```csharp
using UniCore.UI;
using UnityEngine;

public class SaveMenu : MonoBehaviour
{
    [SerializeField] private PopupStack _stack;
    [SerializeField] private Popup _confirmDelete;

    public async void AskDelete()
    {
        bool isConfirmed = await _stack.OpenForResultAsync(_confirmDelete);
        if (this == null || !gameObject.scene.isLoaded || !isConfirmed)
        {
            return;
        }

        Debug.Log("지웁니다.");
    }
}
```

- `Confirm`만 true입니다. `Close`, 뒤로 가기, `CloseAll`, 끄기, 없애기, 스택이 없어짐은 모두 false입니다. `Confirm` 뒤 애니메이션 중에 없어지면 이미 눌렀으므로 true입니다.
- 씬이 바뀌어 없어질 때도 답합니다. 씬이 내려가는 도중에 깨어날 수 있으니 기다린 뒤에 `if (this == null || !gameObject.scene.isLoaded) return;`으로 확인하고, 그때는 새 팝업을 열지 마세요.
- 한 팝업의 결과는 한 곳만 기다립니다. 두 번째는 `InvalidOperationException`입니다.
- 고른 항목 같은 더 많은 값은 팝업의 필드에 담고 기다린 뒤에 읽습니다.

## 예외와 없어짐

- 한 번도 켜진 적 없는 오브젝트의 `PopupStack`은 `Open`이 예외입니다. 없어질 때 알 수 없기 때문입니다.
- `OnOpened`, `OnClosed`, `Opened`, `Closed` 처리기가 던진 예외는 로그로 남기고, 다른 처리기와 팝업 처리는 이어집니다.
- `PopupStack`이 없어지면 열린 팝업은 모두 `Closed`를 받고 스택에서 빠집니다. 따로 살아남은 팝업은 켜진 채 남으므로 다른 스택에 열거나 `Close()`로 끄세요.

## 함께 보기

[입력 막기](input-blocker.md) · [화면 전환](screen-transition.md) · [누름 버튼](press-button.md) · [안전 영역](safe-area.md)
