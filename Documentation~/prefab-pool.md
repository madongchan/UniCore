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

## 위치를 정해 꺼내기

```csharp
Bullet bullet = _pool.Get(muzzle.position, muzzle.rotation);
```

꺼낸 뒤에 옮기면 `OnEnable`, `OnTaken`, 파티클, 트레일이 이전 자리에서 시작합니다. `Get(위치, 회전)`은 월드 위치와 회전을 먼저 정하고 켭니다. 다시 쓰는 `TrailRenderer`에 이전 궤적이 남으면 `OnTaken`에서 `Clear()`를 부릅니다. 인자 없는 `Get()`은 마지막으로 돌려줄 때의 위치에 둡니다. 다른 부모가 필요하면 꺼낸 뒤 `transform.SetParent(부모, true)`를 씁니다. 그 부모는 돌려줘도 그대로 남습니다.

## 나눠서 미리 만들기

생성자의 `prewarmCount`는 한 프레임에 모두 만듭니다. 그 프레임이 끊기면 `Prewarm`을 나눠 부릅니다.

```csharp
private IEnumerator Start()
{
    while (_pool.InactiveCount < 50)
    {
        _pool.Prewarm(5);
        yield return null;
    }
}
```

`Prewarm(n)`은 n개를 더 만들고, 쉬는 수가 `maxInactiveCount`에 차면 멈춥니다. 반복 조건의 목표는 `maxInactiveCount` 이하로 둡니다. 더 크면 끝나지 않습니다. 프리팹이 켜져 있으면 만드는 오브젝트가 잠깐 켜졌다 꺼지므로 `Awake`, `OnEnable`이 한 번 불립니다. 꺼 둔 프리팹은 불리지 않습니다. `OnTaken`, `OnReturned`는 불리지 않습니다.

## 주의

- `IPoolable`은 `Bullet`과 같은 게임 오브젝트에 붙은 컴포넌트만 알림을 받습니다. 자식 오브젝트는 받지 않습니다.
- 두 번 돌려주거나 다른 곳에서 만든 것을 돌려주면 `InvalidOperationException`이 납니다.
- 쉬는 오브젝트가 `maxInactiveCount`(기본 100)를 넘으면 없앱니다.
- `OnEnable`이나 `OnTaken` 안에서 바로 돌려주면 `Get`이 `InvalidOperationException`을 냅니다. 다음 프레임에 돌려주세요.
- `T` 컴포넌트만 없애면 풀은 그 게임 오브젝트도 없앱니다.
- `OnTaken`에서 예외가 나면 `Get`은 그 오브젝트를 없애고 예외를 그대로 던집니다. 예외 전에 `Return`했으면 없애지 않고 돌려받습니다.
- `OnReturned`에서 예외가 나면 콘솔에 남기고, 나머지 알림과 반납은 마칩니다. `Return`은 예외를 던지지 않습니다.
- 씬을 내리면 그 씬의 풀 오브젝트는 함께 없어집니다. 풀은 없어진 것을 건너뛰고 새로 만듭니다. `Dispose`한 뒤의 `Return`은 아무 일도 하지 않으므로, 씬이 내려갈 때 순서를 맞추지 않아도 됩니다.

## 함께 보기

[스프라이트 동작](sprite-clip.md) · [팝업](popup.md)
