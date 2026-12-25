[← UniCore](../README.md)

# 알림 점 (RedDotTree)

`namespace UniCore.Badges`. 메뉴마다 붙는 빨간 점의 개수를 나무로 관리합니다. 끝 항목의 개수를 넣으면 부모 메뉴의 합계가 따라 바뀝니다. 모든 플랫폼에서 씁니다.

```csharp
using System;
using UniCore.Badges;
using UnityEngine;

public static class Dots
{
    public static RedDotTree CreateTree() => new RedDotTree("shop/furniture", "shop/food", "mail");
}

public class ShopDot : MonoBehaviour
{
    [SerializeField] private GameObject _dot;
    private IDisposable _watch;

    public void Bind(RedDotTree tree)
    {
        _watch = tree.Watch("shop", count => _dot.SetActive(count > 0));
    }

    private void OnDestroy() => _watch?.Dispose();
}
```

새 항목이 생기면 `tree.Set("shop/food", 2)`, 상점을 열어 모두 봤으면 `tree.Clear("shop")`을 부릅니다. `Watch`는 지금 개수를 바로 알리므로 처음 한 번 따로 읽을 필요가 없습니다.

## 자주 하는 실수

- 생성자에 없는 경로를 쓰면 예외가 납니다. 오타를 바로 찾기 위해서입니다.
- `"shop"`과 `"shop/food"`를 함께 넣으면 생성자에서 예외가 납니다. 끝 경로만 넣습니다.
- 부모 경로(`shop`)에는 `Set`을 할 수 없습니다. 합계로 정해집니다.
- 화면이 사라질 때 `Dispose`하지 않으면 없어진 오브젝트가 계속 알림을 받습니다.

## 동작과 한계

- 바뀐 경로만 알립니다. 알림이 불릴 때는 모든 부모의 합계가 이미 반영돼 있습니다.
- 알림 함수가 예외를 던져도 나머지는 모두 불립니다. 그 뒤 맨 처음 부른 `Set`이나 `Clear`가 알려 줍니다. 예외가 하나면 그대로, 여럿이면 `AggregateException`에 모아 던집니다. 알림 안에서 부른 `Set`은 다른 알림의 예외를 던지지 않습니다.
- 알림 안에서 `Set`을 불러도 됩니다. 각 알림은 마지막 값을 받습니다. 서로 끝없이 바꾸면 32번 겹친 뒤의 변경은 거절되고 예외 하나로 알려 줍니다.
- 실행 중에 새 경로를 더할 수는 없습니다. 우편처럼 늘어나는 것은 `mail` 하나에 개수를 넣습니다.
- 개수는 저장하지 않습니다. 게임을 시작할 때 게임 데이터에서 다시 넣습니다.
- 프레임마다 하는 일이 없습니다. 메인 스레드에서만 씁니다.
