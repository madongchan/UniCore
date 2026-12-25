[← UniCore](../README.md)

# 꺼 둔 시간 (OfflineTimer)

`namespace UniCore.Timing`. 자리를 비운 시간을 계산하고, 기기 시간을 뒤로 돌린 경우를 알려 줍니다. 모든 플랫폼에서 씁니다. PC는 사용자가 시계를 쉽게 바꿀 수 있으므로 아래 주의를 확인하세요.

```csharp
using System;
using UniCore.Timing;
using UnityEngine;

public class OfflineReward : MonoBehaviour
{
    private readonly OfflineTimer _timer = new OfflineTimer(8 * 60 * 60);

    // lastSeenTicks는 저장 데이터의 long 필드입니다. 처음이면 0입니다.
    public long Claim(long lastSeenTicks)
    {
        DateTime nowUtc = DateTime.UtcNow;
        OfflineResult result = _timer.Measure(lastSeenTicks, nowUtc);
        Debug.Log($"{result.ElapsedSeconds}초 (시계 뒤로: {result.WasClockTurnedBack}, 상한: {result.WasCapped})");
        return nowUtc.Ticks; // 어떤 결과든 이 값을 새 lastSeen으로 저장합니다.
    }
}
```

- `JsonUtility`는 `DateTime`을 저장하지 않습니다. 저장 데이터에는 `DateTime.UtcNow.Ticks`를 `long` 필드로 남깁니다.
- `long`을 받는 `Measure`는 0이면 저장한 적이 없다고 보고 0초입니다. `DateTime`을 받는 `Measure`에는 처음 실행 때 부르지 않습니다. `default`는 `Kind`가 UTC가 아니라 예외가 납니다.
- 게임을 켤 때뿐 아니라 앱이 뒤로 갔다 돌아올 때(`OnApplicationPause(false)`)도 잽니다. 뒤로 갈 때 지금 시각은 [SaveRunner의 `BeforeFlush`](save.md#saverunner)에서 저장합니다.
- `DateTime`으로 넘기는 시각은 `DateTimeKind.Utc`여야 합니다.
- 시계가 마지막 시각보다 뒤에 있으면 0초이고 `WasClockTurnedBack`이 참입니다.
- **시계를 앞으로 돌린 것은 오프라인에서 알 수 없습니다.** 막아야 하는 보상이면 서버 시각을 씁니다.

## 함께 보기

[재사용 대기 시간](cooldown.md) · [저장](save.md)
