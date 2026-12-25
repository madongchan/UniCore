[← UniCore](../README.md)

# 안전 영역 (SafeArea)

`namespace UniCore.Layout`. 노치를 피해 UI를 맞춥니다. 모바일에서 씁니다. 안전 영역이 화면 전체인 PC에서는 붙여 두어도 화면 전체에 맞을 뿐입니다.

UI의 RectTransform에 **UniCore > Layout > Safe Area**를 붙입니다. 실행 중에는 앵커만 바꾸므로 Left, Top, Right, Bottom 값은 0으로 둡니다. Inspector에서 붙일 때는 자동으로 0이 됩니다(코드로 붙이면 직접 맞춥니다). 화면을 돌리면 다음 프레임에 다시 맞춥니다. 네 방향은 Inspector에서 따로 끌 수 있습니다. 화면 전체를 덮는 부모 바로 아래에 두고, SafeArea 안에 SafeArea를 겹쳐 넣지 않습니다.

```csharp
using UniCore.Layout;
using UnityEngine;

public static class SafeAreaSetup
{
    public static void AddTo(RectTransform panel)
    {
        panel.offsetMin = Vector2.zero;
        panel.offsetMax = Vector2.zero;
        panel.gameObject.AddComponent<SafeArea>();
    }
}
```

## 함께 보기

[도트 화면 크기](pixel-grid.md) · [팝업](popup.md)

- Unity 6000.7의 uGUI에도 `UnityEngine.UI.SafeArea`가 있습니다. `using UniCore.Layout;`과 `using UnityEngine.UI;`를 함께 쓰는 파일에서는 이름이 겹쳐 컴파일되지 않으므로 `using SafeArea = UniCore.Layout.SafeArea;`를 적습니다. Component 메뉴에서는 **UniCore > Layout** 아래의 것을 고릅니다.
