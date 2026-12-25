[← UniCore](../README.md)

# 입력 막기 (InputBlocker)

`namespace UniCore.UI`. 연출, 저장, 결제처럼 기다리는 동안 UI를 누르지 못하게 합니다. 모든 플랫폼에서 씁니다.

씬 최상위의 빈 오브젝트에 **UniCore > UI > Input Blocker**를 붙입니다. `Block`이 돌려주는 것을 `Dispose`하면 풀립니다. 여러 곳에서 겹쳐 막으면 모두 풀 때까지 막힙니다.

```csharp
using System;
using UniCore.UI;
using UnityEngine;

public class Shop : MonoBehaviour
{
    [SerializeField] private InputBlocker _blocker;
    [SerializeField] private PopupStack _stack;

    public async void Buy()
    {
        using (_blocker.Block("상점 결제"))
        {
            await Awaitable.WaitForSecondsAsync(1f); // 여기에 기다릴 일을 넣습니다.
        }
    }

    // 뒤로 가기는 게임이 읽으므로 게임에서 건너뜁니다.
    public void Back()
    {
        if (!_blocker.IsBlocking)
        {
            _stack.HandleBack();
        }
    }
}
```

## 막는 것

- 마우스와 터치: 가장 위에 투명한 캔버스를 덮습니다.
- 키보드와 게임패드: `EventSystem.sendNavigationEvents`를 꺼 방향 이동, Submit, Cancel을 막습니다. 선택과 `EventSystem.current`는 그대로입니다. 원래 꺼 두었던 EventSystem은 풀어도 켜지 않습니다.
- 덮개를 누르면 uGUI가 선택을 비웁니다. 마지막 막기가 풀릴 때 아무것도 선택돼 있지 않으면, 마지막으로 선택돼 있던 것을 다시 선택합니다(켜져 있고 누를 수 있을 때).
- 막는 동안 씬과 함께 새로 생긴 EventSystem도 막습니다.

## 막지 못하는 것

- 게임 코드가 `Input`이나 Input System을 직접 읽는 것. `IsBlocking`을 보고 건너뛰세요.
- 선택된 입력란(InputField)의 글자 입력. 필요하면 막기 전에 선택을 비우세요.
- 막기 전에 시작한 드래그.
- `OnMouseDown`처럼 uGUI를 거치지 않는 처리.

## 흔한 실수

- `Dispose`를 빠뜨리면 계속 막힙니다. `using`을 쓰세요. 남은 것은 `Reasons`로 확인하고, 막힌 채 블로커가 없어지면 경고에 이유가 남습니다.
- 꺼진 오브젝트의 `Block`은 예외입니다. 막는 중에 블로커를 끄면 입력이 통하고, 다시 켜면 다시 막힙니다.
- 다른 캔버스 아래에 두면 그 영역만 덮을 수 있습니다. 최상위에 두세요.
- 씬을 넘겨 막으려면 게임에서 `DontDestroyOnLoad`를 부릅니다.
- 막는 동안 게임이 `sendNavigationEvents`를 바꾸지 마세요. 다시 끄거나 켜집니다.

`Block`과 `Reasons`는 부를 때마다 할당합니다. 막지 않을 때는 프레임마다 하는 일이 없습니다.

## 함께 보기

[화면 전환](screen-transition.md) · [팝업](popup.md)
