[← UniCore](../README.md)

# 누름 버튼 (PressButton)

`namespace UniCore.UI`. 누르는 느낌을 주고 연속 눌림을 막습니다. 모든 플랫폼에서 씁니다.

`Button` 대신 붙입니다. 다른 크기 애니메이션이 도는 중에 누르면 그때 크기를 원래 크기로 보고 되돌리므로, 크기 애니메이션은 버튼의 자식에 거는 편이 안전합니다. `onClick`은 그대로 씁니다. 누르는 동안 작아지고(Pressed Scale 0.94, Scale Seconds 0.08), 누름을 받은 뒤 0.3초 동안은 다시 눌러도 무시합니다(Repeat Block Seconds, 0이면 끔). 시간은 `Time.timeScale`의 영향을 받지 않습니다.

```csharp
using UniCore.UI;
using UnityEngine;

public class BuyScreen : MonoBehaviour
{
    [SerializeField] private PressButton _buy;

    private void Awake()
    {
        _buy.RepeatBlockSeconds = 1f;
        _buy.onClick.AddListener(() => Debug.Log("구매"));
    }
}
```

- 마우스, 터치, 키보드와 게임패드의 Submit이 모두 `onClick`을 부르고, 연속 눌림 막기도 똑같이 적용됩니다.
- 누르는 동안 작아지는 표현은 마우스와 터치에만 있습니다. Submit으로 누를 때는 `Button`의 색 전환만 보입니다.

## 함께 보기

[팝업](popup.md) · [소리](sound.md)
