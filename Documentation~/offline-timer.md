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

    public DateTime Claim(DateTime lastSeenUtc)
    {
        DateTime nowUtc = DateTime.UtcNow;
        OfflineResult result = _timer.Measure(lastSeenUtc, nowUtc);
        Debug.Log($"{result.ElapsedSeconds}초 (시계 뒤로: {result.WasClockTurnedBack}, 상한: {result.WasCapped})");
        return nowUtc; // 어떤 결과든 이 값을 새 lastSeen으로 저장합니다.
    }
}
```

- 처음 실행해 저장한 시각이 없으면 `Measure`를 부르지 않습니다. 빈 값(`default`)은 `Kind`가 UTC가 아니라 예외가 나고, `new DateTime(0, DateTimeKind.Utc)`는 최대 시간만큼 인정됩니다.
- 게임을 켤 때뿐 아니라 앱이 뒤로 갔다 돌아올 때(`OnApplicationPause(false)`)도 잽니다. 뒤로 갈 때 지금 시각을 저장합니다.
- 두 시각은 모두 `DateTimeKind.Utc`여야 합니다. 저장한 시각을 다시 읽을 때 `Kind`가 바뀌지 않게 주의합니다(예: `new DateTime(ticks, DateTimeKind.Utc)`).
- 시계가 마지막 시각보다 뒤에 있으면 0초이고 `WasClockTurnedBack`이 참입니다.
- **시계를 앞으로 돌린 것은 오프라인에서 알 수 없습니다.** 막아야 하는 보상이면 서버 시각을 씁니다.

## 함께 보기

[재사용 대기 시간](cooldown.md) · [저장](save.md)
