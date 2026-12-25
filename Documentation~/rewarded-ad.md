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

`IRewardedAd`, `FakeRewardedAd`는 엔진을 참조하지 않는 `UniCore` 어셈블리에 있습니다. asmdef를 쓰면 `UniCore`를 참조에 넣습니다.

## 실제 SDK 붙이기

`RewardedAdBehaviour`(`UniCore.Unity`)를 상속합니다. 결과를 한 번만 정하는 일과 매 프레임 대기 시간을 재는 일은 부모가 합니다. 아래의 `_sdk`는 쓰는 광고 SDK의 객체입니다.

```csharp
using UniCore.Ads;

public class SdkRewardedAd : RewardedAdBehaviour
{
    public override bool IsReady => _sdk.IsLoaded;

    public override void Load() => _sdk.Load();

    protected override void ShowAd()
    {
        _sdk.Show(
            onReward: NotifyRewardEarned,
            onClose: NotifyClosed,
            onShowFailed: NotifyFailed);
    }
}
```

- 게임 오브젝트에 붙여 씁니다. 씬이 바뀌어도 남겨야 하면 `DontDestroyOnLoad`를 씁니다.
- 광고를 보여 주는 동안 켜 둡니다. 꺼져 있으면 `TryShow`가 예외를 던지고, 보여 주는 중에 끄면 켤 때까지 `Closed`가 정해지지 않습니다.
- 보여 주는 중에 없어지면 보상 알림을 받았으면 `Rewarded`, 아니면 `Failed`로 알립니다.
- `Update`, `OnDestroy`를 상속한 클래스에 새로 선언하면 부모 것이 불리지 않습니다. `OnDestroy`는 `override`하고 `base.OnDestroy()`를 부릅니다.
- `Notify` 메서드는 SDK가 다른 스레드에서 불러도 됩니다. 다음 `Update`에서 메인 스레드로 옮겨 순서대로 적용하고, 결과 콜백도 메인 스레드에서 불립니다.
- SDK가 닫힘도 실패도 알리지 않으면 결과는 계속 `Pending`입니다. 시간 제한은 없습니다. 광고를 기다리며 화면을 막는다면 나갈 방법을 둡니다.
- 결과가 정해진 뒤에 온 알림은 무시합니다. `Closed`로 정해진 뒤에 온 보상도 마찬가지입니다.
- 다음 광고를 보여 주는 동안 늦게 온 이전 광고의 알림은 구별하지 못합니다. SDK가 광고마다 다른 객체나 식별자를 주면, `ShowAd`에서 번호를 올려 두고 콜백에서 같은 번호일 때만 `Notify`를 부릅니다.

```csharp
private int _showId;

protected override void ShowAd()
{
    int showId = ++_showId;
    _sdk.Show(
        onReward: () => { if (showId == _showId) NotifyRewardEarned(); },
        onClose: () => { if (showId == _showId) NotifyClosed(); },
        onShowFailed: () => { if (showId == _showId) NotifyFailed(); });
}
```

## 부모 클래스를 쓸 수 없을 때

`IRewardedAd`를 직접 구현하고, 광고를 보여 줄 때마다 `RewardedAdSettlement`를 새로 만듭니다.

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

- `RewardedAdSettlement`를 직접 쓰면 알림은 모두 메인 스레드에서 넘깁니다. SDK가 다른 스레드로 알려 주면 옮겨서 부릅니다.
- `Tick`을 부르지 않으면 보상 없이 닫힌 광고가 끝나지 않습니다. `RewardedAdBehaviour`는 알아서 부릅니다.
- `Closed`는 닫힌 지 1초가 지난 것을 `Tick`이 두 번 확인해야 정해집니다. 긴 프레임 직후에 늦게 전달된 보상을 놓치지 않기 위해서입니다.
- `Settled` 처리기 하나가 예외를 던져도 나머지는 모두 불립니다. 예외는 그 뒤에 알림을 넘긴 쪽으로 다시 던집니다.
- SDK가 닫힘도 실패도 알리지 않는 경우는 위의 주의와 같습니다.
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
    Closing --> Closed: 닫힌 지 1초 뒤의 두 번째 Tick
```

## 함께 보기

[저장](save.md)
