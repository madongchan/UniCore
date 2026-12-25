[← UniCore](../README.md)

# 오브젝트 풀 (PrefabPool)

`namespace UniCore.Pooling`. 모든 플랫폼에서 씁니다.

프리팹을 만들어 두고 다시 씁니다.

```csharp
using UniCore.Pooling;
using UnityEngine;

public class Bullet : MonoBehaviour, IPoolable
{
    public void OnTaken() { }
    public void OnReturned() { }
}

public class Gun : MonoBehaviour
{
    [SerializeField] private Bullet _prefab;
    private PrefabPool<Bullet> _pool;

    private void Awake()
    {
        _pool = new PrefabPool<Bullet>(_prefab, transform, prewarmCount: 10);
    }

    public void Fire()
    {
        Bullet bullet = _pool.Get();
        // 다 쓰면 _pool.Return(bullet);
    }

    private void OnDestroy()
    {
        _pool.Dispose();
    }
}
```

- `IPoolable`은 `Bullet`과 같은 게임 오브젝트에 붙은 컴포넌트만 알림을 받습니다. 자식 오브젝트는 받지 않습니다.
- 두 번 돌려주거나 다른 곳에서 만든 것을 돌려주면 `InvalidOperationException`이 납니다.
- 쉬는 오브젝트가 `maxInactiveCount`(기본 100)를 넘으면 없앱니다.
- `OnEnable`이나 `OnTaken` 안에서 바로 돌려주면 `Get`이 `InvalidOperationException`을 냅니다. 다음 프레임에 돌려주세요.
- `T` 컴포넌트만 없애면 풀은 그 게임 오브젝트도 없앱니다.
- `OnTaken`에서 예외가 나면 `Get`이 오브젝트를 주지 못하고, 그 오브젝트는 켜진 채 `Dispose`할 때까지 남습니다. 예외 전에 `Return`했으면 정상으로 돌려받습니다.
- 씬을 내리면 그 씬의 풀 오브젝트는 함께 없어집니다. 풀은 없어진 것을 건너뛰고 새로 만듭니다. `Dispose`한 뒤의 `Return`은 아무 일도 하지 않으므로, 씬이 내려갈 때 순서를 맞추지 않아도 됩니다.

## 함께 보기

[스프라이트 동작](sprite-clip.md) · [팝업](popup.md)
