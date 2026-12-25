[← UniCore](../README.md)

# 스프라이트 동작 (SpriteClipPlayer)

`namespace UniCore.Sprites`. 프레임 그림을 차례로 재생합니다. 모든 플랫폼에서 씁니다.

1. **Create > UniCore > Sprites > Sprite Clip Set**을 만들고 동작마다 이름, 프레임, 초당 프레임 수, 반복 여부를 넣습니다. 새로 추가한 빈 동작의 초당 프레임 수는 12입니다.
2. SpriteRenderer가 있는 오브젝트에 **UniCore > Sprites > Sprite Clip Player**를 붙이고 SpriteClipSet을 연결합니다. 시작 동작 이름과 `timeScale`을 무시할지(Is Unscaled)도 여기서 정합니다.

```csharp
using UniCore.Sprites;
using UnityEngine;

public class Hero : MonoBehaviour
{
    [SerializeField] private SpriteClipPlayer _player;

    private void OnEnable() => _player.Finished += OnFinished;

    private void OnDisable() => _player.Finished -= OnFinished;

    public void Hit() => _player.Play("hit");

    private void OnFinished(string clipName)
    {
        if (clipName == "hit")
        {
            _player.Play("idle");
        }
    }
}
```

- 재생 중인 동작을 다시 `Play`해도 처음으로 돌아가지 않습니다. 처음부터 보여 주려면 `Play("hit", true)`를 씁니다.
- 반복하지 않는 동작은 끝나면 마지막 프레임에 멈추고 `Finished`를 한 번 알립니다.
- 없는 이름, 빈 프레임, 0 이하의 초당 프레임 수는 `Play`에서 예외가 납니다. 없는 이름이면 있는 이름들을 함께 알려 줍니다.
- 재생 중에 프레임이 비거나 초당 프레임 수가 0 이하가 되면 오류를 한 번 남기고 멈춥니다.
- 재생 중에 껐다 켜면 하던 동작을 이어서 합니다. 시작 동작이 끝까지 재생된 뒤 껐다 켜면 처음부터 다시 재생합니다. 다른 동작이 끝난 상태는 그대로 둡니다.
- `PrefabPool<T>`의 `T`와 같은 게임 오브젝트에 붙어 있으면, 돌려줄 때 `Current`를 비우고 다음에 꺼낼 때 시작 동작을 처음부터 재생합니다. 그래서 한 번 터지고 돌아가는 효과를 그대로 다시 쓸 수 있습니다. 시작 동작이 없으면 `OnTaken`이나 꺼낸 뒤에 `Play`를 부릅니다. 자식 오브젝트의 플레이어는 돌려준 알림을 받지 못하므로, 재생 중에 돌려줬으면 이어서 재생합니다. 처음부터 보여 주려면 `Play(이름, true)`를 씁니다.

```csharp
using UniCore.Pooling;
using UniCore.Sprites;
using UnityEngine;

public class Explosions : MonoBehaviour
{
    [SerializeField] private SpriteClipPlayer _prefab; // Start Clip: boom (반복 끔)
    private PrefabPool<SpriteClipPlayer> _pool;

    private void Awake() => _pool = new PrefabPool<SpriteClipPlayer>(_prefab, transform);

    public void Show(Vector3 position)
    {
        SpriteClipPlayer effect = _pool.Get(position, Quaternion.identity);
        effect.Finished += Release;

        void Release(string _)
        {
            effect.Finished -= Release;
            _pool.Return(effect);
        }
    }

    private void OnDestroy() => _pool.Dispose();
}
```

실행 중에 만드는 캐릭터는 `SpriteClipSet.Create`로 묶음을 만들어 `ClipSet`에 넣습니다.

```csharp
using UniCore.Sprites;
using UnityEngine;

public class MonsterSpawner : MonoBehaviour
{
    [SerializeField] private Sprite[] _walkFrames;

    private SpriteClipSet _clips;

    private void Awake() => _clips = SpriteClipSet.Create(new[] { new SpriteClip("walk", _walkFrames, 8f, true) });

    private void OnDestroy() => Destroy(_clips);

    public void Spawn()
    {
        var monster = new GameObject("Monster", typeof(SpriteRenderer));
        monster.transform.SetParent(transform, false);
        SpriteClipPlayer player = monster.AddComponent<SpriteClipPlayer>();
        player.ClipSet = _clips;
        player.Play("walk");
    }
}
```

몬스터는 스포너의 자식으로 둡니다. 스포너가 없어질 때 `_clips`를 `Destroy`하므로, 스포너보다 오래 남은 몬스터는 묶음을 잃고 `Play`를 다시 부르면 예외가 납니다. 몬스터가 더 오래 살아야 하면 묶음을 더 오래 사는 객체에서 만들고 없앱니다.

## 함께 보기

[오브젝트 풀](prefab-pool.md) · [도트 화면 크기](pixel-grid.md)
