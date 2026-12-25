[← UniCore](../README.md)

# 재사용 대기 시간 (Cooldown)

`namespace UniCore.Timing`. 남은 시간과 진행률을 계산합니다. 모든 플랫폼에서 씁니다.

`Cooldown`은 지금 시각(초)을 밖에서 받습니다. 한 객체에는 늘 같은 시계를 넣습니다.

```csharp
using UniCore.Timing;
using UnityEngine;

public class Attack : MonoBehaviour
{
    private readonly Cooldown _cooldown = new Cooldown(1.5);

    public void Press()
    {
        if (_cooldown.TryUse(Time.timeAsDouble))
        {
            Debug.Log("공격");
        }
    }

    public float ButtonFill => _cooldown.GetProgress(Time.timeAsDouble);
}
```

`GetProgress`는 방금 썼으면 0, 쓸 수 있으면 1입니다. `Reset`은 바로 쓸 수 있게 되돌립니다. 시각이 뒤로 간 것을 알게 되면(남은 시간이나 사용 가능 여부를 물을 때) 그 시각부터 `DurationSeconds`를 한 번 더 기다립니다. 바로 쓸 수 있게 되지도, 옛 시각이 다시 올 때까지 막히지도 않습니다. 그 뒤에 시계를 원래대로 되돌리면 시간이 훌쩍 지난 것이 되어 기다림이 바로 끝날 수 있습니다. 막아야 하면 기기 시계를 쓰지 않습니다. `Time.timeAsDouble`은 `timeScale`이 0이면 멈추고, `DateTime`처럼 기기 시계에서 온 값은 사용자가 바꿀 수 있습니다.

## 함께 보기

[꺼 둔 시간](offline-timer.md)
