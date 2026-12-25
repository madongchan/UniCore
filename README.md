# UniCore

여러 모바일 게임에서 함께 쓰는 작은 Unity 패키지입니다.

- **안전한 저장**: 백업, 파일 검사, 데이터 버전 올리기
- **보상형 광고 결과 확정**: 광고 한 번에 결과는 딱 한 번

## 설치

Unity 6000.3 이상이 필요합니다. Package Manager에서 **Add package from git URL**을 고르고 아래 주소를 넣습니다.

```
https://github.com/madongchan/UniCore.git#v0.1.0
```

## 저장

```csharp
using System;
using UniCore.Save;
using UnityEngine;

[Serializable]
public class GameData
{
    public int gold;
}

public class GameSave : MonoBehaviour
{
    private SaveStore<GameData> _store;

    private void Awake()
    {
        _store = new SaveStore<GameData>(new SaveOptions<GameData>
        {
            Folder = Application.persistentDataPath,
            FileName = "game.sav",
            Version = 1,
            Serializer = new JsonUtilitySerializer<GameData>(),
            CreateDefault = () => new GameData()
        });

        SaveLoadStatus status = _store.Load();
        if (status == SaveLoadStatus.TooNew)
        {
            Debug.LogWarning("더 새 버전에서 만든 저장입니다. 앱 업데이트를 안내하세요.");
        }

        gameObject.AddComponent<SaveRunner>().Add(_store);
    }

    public void AddGold(int amount)
    {
        _store.Data.gold += amount;
        _store.MarkDirty();
    }
}
```

- `Data`를 바꾼 뒤에는 `MarkDirty()`를 부릅니다. 기본으로 1초 뒤에 씁니다.
- 결제처럼 바로 남겨야 하면 `Flush()`를 부르고, `false`면 `LastError`를 확인합니다.
- `Load()` 결과: `New`(처음), `Loaded`, `RecoveredFromBackup`(백업으로 살림), `Lost`(쓸 수 있는 파일이 없음), `TooNew`(더 새 버전의 저장. 아무것도 쓰지 않음).
- 파일을 읽을 수 없으면 `Load()`가 예외를 던집니다. 다시 성공하기 전에는 저장할 수 없습니다.
- 깨진 파일은 `.corrupt-1` 같은 이름으로 최대 3개 남깁니다.
- 데이터 모양을 바꾸면 `Version`을 올리고 `Migrations`에 모든 단계를 넣습니다.
- `JsonUtility`는 `Dictionary`나 프로퍼티를 저장하지 않습니다. 필요하면 `ISaveSerializer<T>`를 직접 만듭니다.
- 메인 스레드에서만 사용합니다.

## 보상형 광고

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
- 광고 중에 `Time.timeScale`이 0일 수 있으니 `realtimeSinceStartupAsDouble`을 씁니다.

## 업데이트와 버전

버전은 git 태그(`v0.1.0`)로 구분합니다. 새 버전을 쓰려면 `Packages/manifest.json`의 주소 끝 태그를 바꿉니다. 태그를 바꾸기 전에는 게임에 변화가 없습니다. 달라진 점은 `CHANGELOG.md`에 적습니다.

## 시험 돌리기

- .NET: `dotnet test Dotnet~`
- Unity: `Dev~` 폴더를 Unity 6000.3.19f1로 열고 Test Runner에서 EditMode 시험을 돌립니다.

## 들어 있지 않은 것

- 광고 SDK 연동
- 저장 암호화와 조작 방지 (검사값은 깨진 파일을 찾는 용도입니다)
- 클라우드 저장, 서버 검증
- 앱이 광고 도중에 종료됐을 때의 보상 복구
