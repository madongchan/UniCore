[← UniCore](../README.md)

# 보상형 광고 (RewardedAdSettlement)

`namespace UniCore.Ads`. 광고 한 번에 결과는 딱 한 번만 정해집니다. 모바일에서 씁니다.

게임 코드는 `IRewardedAd`만 알면 됩니다. 광고 SDK가 없을 때는 `FakeRewardedAd`로 시험합니다.

```csharp
using UniCore.Ads;
using UnityEngine;

public class Shop : MonoBehaviour
{
    private readonly IRewardedAd _ad = new FakeRewardedAd(AdOutcome.Rewarded);

    public void WatchAd()
    {
        bool shown = _ad.TryShow(outcome =>
        {
            if (outcome == AdOutcome.Rewarded)
            {
                Debug.Log("보상 지급");
            }
        });

        if (!shown)
        {
            _ad.Load();
        }
    }
}
```

`Settled`에는 처리기를 하나만 붙이거나 처리기 안에서 보상 지급을 가장 먼저 합니다. 처리기가 예외를 던지면 뒤의 처리기는 불리지 않습니다.

실제 SDK를 붙일 때는 `IRewardedAd`를 구현하고, 광고를 보여 줄 때마다 `RewardedAdSettlement`를 새로 만듭니다.

```csharp
using System;
using UniCore.Ads;

public static class SdkAdShowing
{
    public static RewardedAdSettlement Create(Action<AdOutcome> onSettled)
    {
        var settlement = new RewardedAdSettlement();
        settlement.Settled += onSettled;
        // SDK의 보상 알림 -> settlement.OnRewardEarned()
        // SDK의 닫힘 알림 -> settlement.OnClosed(Time.realtimeSinceStartupAsDouble)
        // SDK의 표시 실패 -> settlement.OnFailed()
        // 매 프레임      -> settlement.Tick(Time.realtimeSinceStartupAsDouble)
        return settlement;
    }
}
```

- 알림은 모두 메인 스레드에서 넘깁니다. SDK가 다른 스레드로 알려 주면 옮겨서 부릅니다.
- `Tick`을 부르지 않으면 보상 없이 닫힌 광고가 끝나지 않습니다.
- SDK가 닫힘도 실패도 알리지 않으면 결과는 계속 `Pending`입니다. 시간 제한은 없습니다. 광고를 기다리며 화면을 막는다면 나갈 방법을 둡니다.
- `FakeRewardedAd`는 `TryShow` 안에서 바로 콜백을 부릅니다. 실제 광고는 나중에 부르므로 `TryShow` 다음 줄에서 결과를 쓰지 않습니다.
- 광고 중에 `Time.timeScale`이 0일 수 있으니 `realtimeSinceStartupAsDouble`을 씁니다.

## 결과가 정해지는 순서

`RewardedAdSettlement`는 SDK 알림이 어떤 순서로 와도 결과를 한 번만 정합니다. 결과가 정해진 뒤에 오는 알림은 무시합니다.

```mermaid
stateDiagram-v2
    state "알림 없음" as Waiting
    state "보상 알림만 받음" as Earned
    state "닫힘, 보상 대기" as Closing
    [*] --> Waiting
    Waiting --> Earned: OnRewardEarned
    Waiting --> Closing: OnClosed
    Waiting --> Failed: OnFailed
    Earned --> Rewarded: OnClosed 또는 OnFailed
    Closing --> Rewarded: OnRewardEarned
    Closing --> Failed: OnFailed
    Closing --> Closed: Tick, 닫힌 지 1초 뒤
```

## 함께 보기

[저장](save.md)
