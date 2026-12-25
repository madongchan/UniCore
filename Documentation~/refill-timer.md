[← UniCore](../README.md)

# 시간 충전 (RefillTimer)

`namespace UniCore.Timing`. 행동력처럼 시간이 지나면 하나씩 차는 값을 계산합니다. 모든 플랫폼에서 씁니다.

```csharp
using System;
using UniCore.Timing;

[Serializable]
public class PlayerData
{
    public RefillState Energy;
}

public class EnergySystem
{
    private readonly RefillTimer _timer = new RefillTimer(capacity: 5, intervalSeconds: 600);

    public bool TryEnterStage(PlayerData data)
    {
        return _timer.TrySpend(ref data.Energy, 1, DateTime.UtcNow);
    }

    public double SecondsToNext(PlayerData data)
    {
        return _timer.GetSecondsToNext(ref data.Energy, DateTime.UtcNow);
    }
}
```

`RefillState`는 `int`와 `long` 두 값이라 `JsonUtility`로 그대로 저장됩니다. 타이머는 저장하지 않습니다. 쓰거나 보상을 더한 뒤에 저장을 요청합니다. `state`가 바뀔 때마다 저장하지는 않습니다. 가득 찬 동안에는 물어볼 때마다 `SinceUtcTicks`가 움직입니다.

## 자주 하는 실수

- `DateTime.Now`를 넣으면 예외가 납니다. `DateTime.UtcNow`를 씁니다.
- 보상을 더할 때는 `Refill`을 먼저 부르고 `Count`에 더합니다. 순서가 바뀌면 그동안 찼어야 할 몫이 최대에 걸려 사라질 수 있습니다.
- 최대 개수를 늘릴 때는 먼저 옛 최대의 타이머로 `Refill`을 부르고 새 타이머를 씁니다. 그냥 바꾸면 가득 차 있던 동안의 시간까지 채워질 수 있습니다.
- 처음 값(`default`)은 가득 찬 상태가 됩니다. 비운 채 시작하려면 `SinceUtcTicks`를 `DateTime.UtcNow.Ticks`로 넣습니다.

## 동작과 한계

- 남은 시간(예: 10분 중 7분)은 다음으로 넘깁니다. 가득 찬 동안의 시간은 모으지 않습니다.
- 보상으로 최대보다 많아진 개수는 그대로 두고, 최대 아래로 쓰면 그때부터 셉니다.
- 시계가 뒤로 간 것을 보면 개수는 그대로 두고 그 시각부터 한 칸을 다시 셉니다.
- 시계를 앞으로 돌린 것(뒤로 돌렸다가 되돌린 것 포함)은 오프라인에서 알 수 없습니다. 돈이 걸린 값은 서버 시각을 넣습니다.
- 차는 시간을 바꾸면(이벤트 등) 이미 기다린 시간에도 새 값이 적용됩니다.
