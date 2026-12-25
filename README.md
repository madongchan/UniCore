# UniCore

여러 모바일 게임에서 함께 쓰는 작은 Unity 패키지입니다.

| 기능 | 하는 일 | namespace |
|---|---|---|
| 저장 `SaveStore` | 깨진 파일 복구, 데이터 버전 올리기 | `UniCore.Save` |
| 보상형 광고 `RewardedAdSettlement` | 광고 한 번에 결과는 딱 한 번 | `UniCore.Ads` |
| 재사용 대기 시간 `Cooldown` | 남은 시간과 진행률 | `UniCore.Timing` |
| 꺼 둔 시간 `OfflineTimer` | 자리 비운 시간 계산, 기기 시간 되돌림 대응 | `UniCore.Timing` |
| 도트 화면 `PixelGrid` | 화면에 맞는 정수 배율 | `UniCore.Layout` |
| 안전 영역 `SafeArea` | 노치를 피해 UI 맞추기 | `UniCore.Layout` |
| 스프라이트 동작 `SpriteClipPlayer` | 프레임 그림을 차례로 재생 | `UniCore.Sprites` |
| 오브젝트 풀 `PrefabPool` | 미리 만들어 두고 다시 쓰기 | `UniCore.Pooling` |
| 팝업 `PopupStack` | 순서대로 열고 뒤로 가기로 닫기 | `UniCore.UI` |
| 누름 버튼 `PressButton` | 누르는 느낌, 연속 눌림 막기 | `UniCore.UI` |
| 소리 `SoundPlayer` | 배경음 바꾸기, 효과음, 음량 | `UniCore.Sound` |

이름과 코드 규칙은 [CONVENTIONS.md](CONVENTIONS.md)에 있습니다.

## 설치

Unity 6000.3 이상이 필요합니다. Package Manager에서 **Add package from git URL**을 고르고 아래 주소를 넣습니다.

```
https://github.com/madongchan/UniCore.git#v0.2.0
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
    public GameObject updateRequiredPanel;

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
            // 아무것도 저장되지 않으므로 게임을 멈추고 업데이트를 안내합니다.
            Time.timeScale = 0f;
            updateRequiredPanel.SetActive(true);
            return;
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
- 결제처럼 바로 남겨야 하면 `Flush()`를 부릅니다. `false`면 아직 저장 안 된 것이 있습니다. 예외 때문이면 `LastError`에 원인이 있습니다.
- `IsValid`를 주면 불러올 때뿐 아니라 쓰기 직전에도 검사합니다. 통과하지 못한 데이터는 쓰지 않습니다.
- `Load()` 결과: `New`(처음), `Loaded`, `RecoveredFromBackup`(백업으로 살림), `Lost`(쓸 수 있는 파일이 없음), `TooNew`(더 새 버전의 저장. 아무것도 쓰지 않음).
- `Lost`는 다음 저장에 성공할 때까지 실행할 때마다 다시 나올 수 있습니다.
- 파일을 읽을 수 없으면 `Load()`가 예외를 던집니다. 다시 성공하기 전에는 저장할 수 없습니다.
- 깨진 파일은 `.corrupt-1` 같은 이름으로 최대 3개 남깁니다.
- 데이터 모양을 바꾸면 `Version`을 올리고 `Migrations`에 모든 단계를 넣습니다.
- `JsonUtility`는 `Dictionary`나 프로퍼티를 저장하지 않습니다. 필요하면 `ISaveSerializer<T>`를 직접 만듭니다.
- `JsonUtilitySerializer<T>`의 `T`는 `[Serializable]`을 붙인 일반 클래스여야 합니다. `List`를 바로 넣으면 내용이 사라지고, `ScriptableObject`는 불러올 수 없습니다.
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
- 광고 중에 `Time.timeScale`이 0일 수 있으니 `realtimeSinceStartupAsDouble`을 씁니다.

## 재사용 대기 시간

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

`GetProgress`는 방금 썼으면 0, 쓸 수 있으면 1입니다. `Reset`은 바로 쓸 수 있게 되돌립니다. 시각이 뒤로 가도 남은 시간은 `DurationSeconds`를 넘지 않습니다. 다만 시각이 다시 따라올 때까지 그대로 기다리게 되므로, 뒤로 가지 않는 시계를 넣습니다.

## 꺼 둔 시간 재기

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

- 두 시각은 모두 `DateTimeKind.Utc`여야 합니다. 저장한 시각을 다시 읽을 때 `Kind`가 바뀌지 않게 주의합니다(예: `new DateTime(ticks, DateTimeKind.Utc)`).
- 시계가 마지막 시각보다 뒤에 있으면 0초이고 `WasClockTurnedBack`이 참입니다.
- **시계를 앞으로 돌린 것은 오프라인에서 알 수 없습니다.** 막아야 하는 보상이면 서버 시각을 씁니다.

## 도트 화면 크기

```csharp
using UniCore.Layout;
using UnityEngine;

public class PixelCamera : MonoBehaviour
{
    [SerializeField] private Camera _camera;

    private void Start()
    {
        const float PixelsPerUnit = 16f;
        PixelGrid grid = PixelGrid.Fit(Screen.width, Screen.height, 180, 320);
        _camera.orthographicSize = Screen.height / (2f * grid.Scale * PixelsPerUnit);
        transform.position = new Vector3(PixelGrid.Snap(transform.position.x, PixelsPerUnit), transform.position.y, transform.position.z);
    }
}
```

`Scale`은 최소 크기가 들어가는 가장 큰 정수 배율이고 1보다 작아지지 않습니다. `Width`, `Height`는 화면 크기를 배율로 나눈 값(버림)입니다.

## 안전 영역

UI의 RectTransform에 **UniCore > Layout > SafeArea**를 붙입니다. 앵커만 바꾸므로 Left, Top, Right, Bottom 값은 0으로 둡니다. 네 방향은 Inspector에서 따로 끌 수 있습니다. 화면 전체를 덮는 부모 바로 아래에 두고, SafeArea 안에 SafeArea를 겹쳐 넣지 않습니다.

```csharp
using UniCore.Layout;
using UnityEngine;

public static class SafeAreaSetup
{
    public static void AddTo(RectTransform panel)
    {
        panel.offsetMin = Vector2.zero;
        panel.offsetMax = Vector2.zero;
        panel.gameObject.AddComponent<SafeArea>();
    }
}
```

## 스프라이트 동작

1. **Create > UniCore > SpriteClipSet**을 만들고 동작마다 이름, 프레임, 초당 프레임 수, 반복 여부를 넣습니다.
2. SpriteRenderer가 있는 오브젝트에 **UniCore > Sprites > SpriteClipPlayer**를 붙이고 SpriteClipSet을 연결합니다. 시작 동작 이름과 `timeScale`을 무시할지(Is Unscaled)도 여기서 정합니다.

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

- 재생 중인 동작을 다시 `Play`해도 처음으로 돌아가지 않습니다.
- 반복하지 않는 동작은 끝나면 마지막 프레임에 멈추고 `Finished`를 한 번 알립니다.
- 없는 이름, 빈 프레임, 0 이하의 초당 프레임 수는 `Play`에서 예외가 납니다.
- 재생 중에 프레임이 비거나 초당 프레임 수가 0 이하가 되면 오류를 한 번 남기고 멈춥니다.
- 껐다 켜면 하던 동작을 이어서 합니다. 풀에서 다시 쓰는 오브젝트는 `Play`를 다시 부릅니다. 같은 동작이 재생 중이면 `Play`가 그대로 두므로, 처음부터 보여 주려면 다른 동작을 먼저 부르거나 `ClipSet`을 `null`로 했다가 다시 넣습니다.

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
        SpriteClipPlayer player = monster.AddComponent<SpriteClipPlayer>();
        player.ClipSet = _clips;
        player.Play("walk");
    }
}
```

## 오브젝트 풀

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

## 팝업

씬에 있는 팝업에 `Popup`을 붙이고 `PopupStack`으로 엽니다. 라이브러리는 입력을 읽지 않으므로 뒤로 가기는 게임에서 `HandleBack`을 부릅니다. 아래 예제는 Input System 패키지가 필요합니다.

```csharp
using UniCore.UI;
using UnityEngine;
using UnityEngine.InputSystem;

public class Menu : MonoBehaviour
{
    [SerializeField] private PopupStack _stack;
    [SerializeField] private Popup _settings;

    public void OpenSettings()
    {
        _stack.Open(_settings);
    }

    private void Update()
    {
        if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame && !_stack.HandleBack())
        {
            Application.Quit();
        }
    }
}
```

- 팝업을 상속하면 `OnOpened`, `OnClosed`를 재정의할 수 있습니다. `OnDisable`을 재정의하면 `base.OnDisable()`을 꼭 부르세요.
- 팝업의 게임 오브젝트를 끄거나 없애면 스택에서 빠지고 `Closed`가 옵니다. 부모가 숨겨진 동안 끈 팝업은 다음 `LateUpdate`에 빠집니다.
- 부모(캔버스)만 숨기거나 `Popup` 컴포넌트만 끄면 열린 채로 남습니다. 맨 위 팝업이 숨겨져 있으면 `HandleBack`은 `false`입니다. 위 예제에서는 이때 앱 종료로 넘어가므로, 패널을 숨기는 게임은 그 경우를 따로 처리하세요.
- `Close()`는 스택에 없는 팝업이면 게임 오브젝트만 끕니다.
- `CloseAll`은 부를 때 열려 있던 팝업만 닫습니다. 닫는 중에 다시 연 팝업은 남습니다.
- `Opened`, `Closed` 처리기 안에서 팝업을 다시 열거나 닫으면 남은 처리기는 지난 알림을 받을 수 있습니다. 지금 상태는 `Count`로 확인하세요.
- 팝업은 한 번에 한 스택에만 열 수 있습니다.

## 누름 버튼

`Button` 대신 붙입니다. 다른 크기 애니메이션이 도는 중에 누르면 그때 크기를 원래 크기로 보고 되돌리므로, 크기 애니메이션은 버튼의 자식에 거는 편이 안전합니다. `onClick`은 그대로 씁니다. 누르는 동안 작아지고(Pressed Scale 0.94, Scale Seconds 0.08), 누름을 받은 뒤 0.3초 동안은 다시 눌러도 무시합니다(Repeat Block Seconds, 0이면 끔). 시간은 `Time.timeScale`의 영향을 받지 않습니다.

```csharp
using UniCore.UI;
using UnityEngine;

public class BuyScreen : MonoBehaviour
{
    [SerializeField] private PressButton _buy;

    private void Awake()
    {
        _buy.RepeatBlockSeconds = 1f;
        _buy.onClick.AddListener(() => Debug.Log("구매"));
    }
}
```

## 소리

`Create > UniCore > Sound Settings`로 에셋을 만들고 이름, 클립, 음량, 동시 재생 수(0이면 제한 없음)를 적은 뒤 `SoundPlayer`에 넣습니다. 목록에 새 항목을 추가하면 음량이 0이 아닌지 확인하세요.

```csharp
using UniCore.Sound;
using UnityEngine;

public class Title : MonoBehaviour
{
    [SerializeField] private SoundPlayer _sound;

    private void Start()
    {
        _sound.MusicVolume = PlayerPrefs.GetFloat("music", 1f);
        _sound.PlayMusic("title");
    }

    public void OnTap()
    {
        _sound.PlayEffect("tap");
    }
}
```

- 음량은 게임에서 저장합니다. 최종 음량은 항목 음량 × `MusicVolume` 또는 `EffectVolume`입니다.
- 효과음 자리(기본 8)가 다 차면 가장 오래된 소리를 바꿉니다.
- `SoundPlayer`가 꺼져 있으면 `PlayEffect`는 아무것도 하지 않습니다. `PlayMusic`, `StopMusic`은 곡 이름만 기억했다가 켜질 때 처음부터 틉니다.
- 배경음은 겹치며 넘어갑니다. 전환 중에 세 번째 곡을 틀면 둘 중 작게 들리던 곡이 바로 꺼집니다.

## 업데이트와 버전

버전은 git 태그(`v0.2.0`)로 구분합니다. 새 버전을 쓰려면 `Packages/manifest.json`의 주소 끝 태그를 바꿉니다. 태그를 바꾸기 전에는 게임에 변화가 없습니다. 달라진 점은 `CHANGELOG.md`에 적습니다.

## 시험 돌리기

- .NET: `dotnet test Dotnet~` (.NET 11 SDK 필요)
- Unity: `Dev~` 폴더를 Unity 6000.3.19f1로 열고 Test Runner에서 EditMode 시험을 돌립니다.

`Dev~` 폴더 안에서는 PlayMode 시험이 시작되지 않고 Editor가 끝나지 않습니다. 이름에 `~`가 없는 폴더에 빈 프로젝트를 만들어 돌립니다.

1. 새 폴더에 `Assets`, `Packages`, `ProjectSettings`를 만듭니다.
2. `Dev~/ProjectSettings/ProjectVersion.txt`를 `ProjectSettings`에 복사합니다.
3. `Dev~/Packages/manifest.json`을 `Packages`에 복사하고 `file:../..`를 패키지 폴더의 절대 경로로 바꿉니다.
4. `Unity -batchmode -nographics -projectPath <폴더> -runTests -testPlatform PlayMode -testResults <xml> -logFile <log>` (`-quit` 없이)

`Dev~`에서 EditMode를 돌릴 때도 빈 `Dev~/Assets` 폴더가 있어야 합니다.

## 들어 있지 않은 것

- 광고 SDK 연동
- 저장 암호화와 조작 방지 (검사값은 깨진 파일을 찾는 용도입니다)
- 클라우드 저장, 서버 검증
- 앱이 광고 도중에 종료됐을 때의 보상 복구

## 라이선스

[MIT](LICENSE.md)
